'use client';

import { useEffect, useState } from 'react';
import {
  BookOpen,
  Cpu,
  Download,
  Flame,
  Mic,
  Play,
  Radio,
  ShieldAlert,
  Trash2,
  Upload,
  Volume2,
  X,
} from 'lucide-react';
import { audioEngine } from '@/src/lib/audio';
import { INTENSITY_META, NARRATORS } from '@/src/lib/constants';
import { exportArchiveJson, importArchiveJson, resetArchive } from '@/src/lib/storage';
import type {
  ApiUsageMode,
  GameSettings,
  IntensityLevel,
  MechanicsConfig,
  TempoPreset,
} from '@/src/types/game';

interface SettingsDrawerProps {
  open: boolean;
  settings: GameSettings;
  isMulti: boolean;
  playerCount?: number;
  onChange: (next: GameSettings) => void;
  onArchiveChanged?: () => void;
  onClose: () => void;
}

type SettingsTab = 'intensity' | 'audio' | 'mechanics' | 'system';

const API_MODES: Array<{ id: ApiUsageMode; label: string; desc: string }> = [
  { id: 'ultra', label: 'ULTRA-OSZCZĘDNY', desc: '1 req / grę (intro; finał lokalny)' },
  { id: 'eco', label: 'OSZCZĘDNY', desc: '2 req / grę (intro + finał)' },
  { id: 'dynamic', label: 'DYNAMICZNY', desc: 'Osobne zwroty + pytania do NPC' },
];

const TEMPO_OPTIONS: Array<{ id: TempoPreset; label: string; minutes: number }> = [
  { id: 'blitz60', label: 'Blitz 60s', minutes: 1 },
  { id: 'blitz90', label: 'Blitz 90s', minutes: 1.5 },
  { id: 'normal', label: '2–7 min', minutes: 3 },
  { id: 'none', label: 'Brak limitu', minutes: 0 },
];

const MECHANIC_ITEMS: Array<{ key: keyof MechanicsConfig; label: string; multiOnly?: boolean }> = [
  { key: 'evidenceAndItems', label: 'Dowody i przedmioty' },
  { key: 'specialAbility', label: 'Zdolność specjalna (1x)' },
  { key: 'silentReport', label: 'Cichy donos / notatka' },
  { key: 'secretLeaks', label: 'Tajne przecieki + wibracja' },
  { key: 'hotSeat', label: 'Gorące krzesło (20 s)' },
  { key: 'redHerrings', label: 'Fałszywe tropy (1 zmyłka)' },
  { key: 'forbiddenWord', label: 'Zakazane słowo', multiOnly: true },
  { key: 'silentSabotage', label: 'Cichy sabotaż', multiOnly: true },
];

function NarratorIcon({ id }: { id: string }) {
  if (id === 'kronikarz') return <BookOpen className="h-4 w-4 text-amber-400" />;
  if (id === 'reporter') return <Radio className="h-4 w-4 text-amber-400" />;
  if (id === 'wujek') return <Flame className="h-4 w-4 text-red-400" />;
  return <Mic className="h-4 w-4 text-amber-400" />;
}

export function SettingsDrawer({
  open,
  settings,
  isMulti,
  playerCount = 1,
  onChange,
  onArchiveChanged,
  onClose,
}: SettingsDrawerProps) {
  const [tab, setTab] = useState<SettingsTab>('intensity');
  const [sysMsg, setSysMsg] = useState('');
  const [polishVoices, setPolishVoices] = useState<SpeechSynthesisVoice[]>([]);
  const [selectedVoiceURI, setSelectedVoiceURI] = useState('');

  useEffect(() => {
    if (!open) return;
    const syncVoices = () => {
      setPolishVoices(audioEngine.getPolishVoices());
      setSelectedVoiceURI(audioEngine.getPreferredVoiceURI());
    };
    const unsubscribe = audioEngine.initVoicesListener(syncVoices);
    syncVoices();
    return unsubscribe;
  }, [open]);

  if (!open) return null;

  const update = <K extends keyof GameSettings>(key: K, value: GameSettings[K]) => {
    const next = { ...settings, [key]: value };
    if (key === 'sfxVolume' || key === 'ambientVolume') {
      audioEngine.setVolumes(next.sfxVolume, next.ambientVolume);
    }
    onChange(next);
  };

  const toggleMechanic = (key: keyof MechanicsConfig) => {
    onChange({
      ...settings,
      mechanics: { ...settings.mechanics, [key]: !settings.mechanics[key] },
    });
  };

  const selectedIntensity =
    INTENSITY_META.find((i) => i.level === settings.intensity) ?? INTENSITY_META[2];

  const handleExport = () => {
    try {
      const json = exportArchiveJson();
      const blob = new Blob([json], { type: 'application/json' });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'lobo-game-archiwum.json';
      a.click();
      window.setTimeout(() => URL.revokeObjectURL(url), 30_000);
      setSysMsg('Wyeksportowano plik JSON.');
    } catch {
      setSysMsg('Nie udało się przygotować eksportu. Sprawdź dostęp do pamięci przeglądarki.');
    }
  };

  const handleImport = async (file: File | undefined) => {
    if (!file) return;
    if (file.size > 1_000_000) {
      setSysMsg('Plik archiwum przekracza limit 1 MB.');
      return;
    }
    try {
      const text = await file.text();
      const res = importArchiveJson(text);
      setSysMsg(res.message);
      if (res.ok) onArchiveChanged?.();
    } catch {
      setSysMsg('Nie udało się odczytać pliku. Sprawdź, czy to poprawny plik JSON.');
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-black/85">
      <div className="flex h-dvh w-full max-w-md flex-col border-l border-[var(--border-strong)] bg-[var(--surface)]">
        {/* Header */}
        <div className="flex items-center justify-between border-b border-[var(--border)] px-4 py-3">
          <h2 className="font-display text-xl font-bold uppercase tracking-wide text-[var(--ink)]">
            Ustawienia sprawy
          </h2>
          <button
            type="button"
            onClick={onClose}
            aria-label="Zamknij ustawienia"
            className="flex h-10 w-10 items-center justify-center rounded border border-[var(--border-strong)] bg-[var(--surface-2)] text-[var(--ink)]"
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        {/* 4 Tabs */}
        <div className="grid grid-cols-4 border-b border-[var(--border)] bg-[#0b0b0f] text-[10px] font-bold uppercase tracking-wider">
          {(
            [
              ['intensity', 'Ostrość', Flame],
              ['audio', 'Lektor', Volume2],
              ['mechanics', 'Mechaniki', ShieldAlert],
              ['system', 'System', Cpu],
            ] as const
          ).map(([id, label, Icon]) => (
            <button
              key={id}
              type="button"
              onClick={() => setTab(id)}
              className={`flex flex-col items-center gap-1 py-2.5 font-mono ${
                tab === id
                  ? 'border-b-2 border-[var(--accent)] bg-[var(--surface)] text-[var(--accent)]'
                  : 'text-[var(--ink-muted)]'
              }`}
            >
              <Icon className="h-3.5 w-3.5" />
              {label}
            </button>
          ))}
        </div>

        {/* Scrollable Content */}
        <div className="flex-1 space-y-5 overflow-y-auto px-4 py-4">
          {tab === 'intensity' && (
            <>
              <div className="space-y-2.5">
                <div className="flex items-center justify-between font-mono text-xs uppercase text-[var(--accent)]">
                  <span>Poziom gwałtowności</span>
                  <span>{settings.intensity}/4</span>
                </div>
                <div className="grid grid-cols-4 gap-1.5">
                  {INTENSITY_META.map((item) => (
                    <button
                      key={item.level}
                      type="button"
                      onClick={() => update('intensity', item.level as IntensityLevel)}
                      className={`rounded border px-2 py-2.5 text-center font-mono text-[10px] font-bold ${
                        settings.intensity === item.level
                          ? 'border-[var(--accent)] bg-zinc-900 text-zinc-100'
                          : 'border-zinc-800 bg-[#0b0b0f] text-zinc-500'
                      }`}
                    >
                      <div
                        className="mx-auto mb-1.5 h-1.5 w-full rounded-full"
                        style={{ backgroundColor: item.color }}
                      />
                      {item.level}
                    </button>
                  ))}
                </div>
                <div
                  className="rounded border p-3 text-xs"
                  style={{ borderColor: selectedIntensity.color, backgroundColor: '#101014' }}
                >
                  <div className="font-mono font-bold" style={{ color: selectedIntensity.color }}>
                    {selectedIntensity.label}
                  </div>
                  <p className="mt-1 text-zinc-300">{selectedIntensity.desc}</p>
                </div>
              </div>

              <div className="space-y-2">
                {(
                  [
                    ['ambushEnabled', 'Ambush w środku rundy'],
                    ['aiDeception', 'Oszustwo AI (sprytne kluczenie NPC)'],
                    ['hardcoreLimit', 'Limit błędów (Hardcore — 2 pudła = koniec)'],
                  ] as const
                ).map(([key, label]) => (
                  <button
                    key={key}
                    type="button"
                    onClick={() => update(key, !settings[key])}
                    className="flex min-h-[46px] w-full items-center justify-between rounded border border-[var(--border)] bg-[#0c0c10] px-3 text-left"
                  >
                    <span className="text-xs text-[var(--ink)]">{label}</span>
                    <span className={`font-mono text-xs font-bold ${settings[key] ? 'text-[var(--accent)]' : 'text-zinc-500'}`}>
                      {settings[key] ? 'WŁ.' : 'WYŁ.'}
                    </span>
                  </button>
                ))}
              </div>

              <div className="space-y-2">
                <span className="font-mono text-xs uppercase text-[var(--accent)]">Tempo rozgrywki</span>
                <div className="grid grid-cols-2 gap-2">
                  {TEMPO_OPTIONS.map((t) => (
                    <button
                      key={t.id}
                      type="button"
                      onClick={() =>
                        onChange({ ...settings, tempoPreset: t.id, roundMinutes: t.minutes })
                      }
                      className={`min-h-[42px] rounded border px-3 font-mono text-xs ${
                        settings.tempoPreset === t.id
                          ? 'border-[var(--accent)] bg-[var(--surface-2)] text-[var(--accent)]'
                          : 'border-zinc-800 bg-[#0c0c10] text-zinc-400'
                      }`}
                    >
                      {t.label}
                    </button>
                  ))}
                </div>
              </div>
            </>
          )}

          {tab === 'audio' && (
            <>
              <div className="space-y-2 border border-zinc-800 bg-[#0c0c10] p-3 text-xs">
                <div className="font-mono text-[10px] uppercase tracking-wider text-[var(--accent)]">Bezpłatny polski TTS — głos urządzenia</div>
                <p className="mt-1 text-zinc-300">
                  Synteza działa przez silnik mowy telefonu lub przeglądarki. Nie wymaga Gemini, klucza API ani płatnego limitu.
                </p>
                {polishVoices.length > 0 ? (
                  <p className="mt-1 text-emerald-300">Wykryto {polishVoices.length} polskich głosów. Najwyżej oceniony głos jest wybierany automatycznie.</p>
                ) : (
                  <p className="mt-1 text-amber-300">
                    Nie wykryto polskiego głosu. W ustawieniach Androida pobierz polski głos dla używanego silnika syntezy mowy (np. Usługi mowy Google), a następnie wróć do gry.
                  </p>
                )}
                <label className="mt-2 block space-y-1">
                  <span className="font-mono text-[10px] uppercase text-zinc-400">Głos polski</span>
                  <select
                    value={selectedVoiceURI}
                    onChange={(event) => {
                      audioEngine.setPreferredVoiceURI(event.target.value);
                      setSelectedVoiceURI(event.target.value);
                    }}
                    className="min-h-[42px] w-full rounded border border-zinc-700 bg-[#15151a] px-2 text-xs text-zinc-100"
                  >
                    <option value="">Automatycznie — najlepszy dostępny</option>
                    {polishVoices.map((voice) => (
                      <option key={voice.voiceURI || voice.name} value={voice.voiceURI}>
                        {voice.name} · {voice.lang} · {voice.localService ? 'lokalny' : 'sieciowy'}
                      </option>
                    ))}
                  </select>
                </label>
              </div>
              <div className="space-y-2">
                <h3 className="font-mono text-xs uppercase text-[var(--accent)]">5 profili narracji</h3>
                <p className="text-[11px] text-zinc-500">
                  Profile zmieniają tempo i wysokość głosu. Konkretna barwa zależy od głosu dostępnego w telefonie.
                </p>
                {NARRATORS.map((n) => (
                  <div
                    key={n.id}
                    className={`rounded border p-3 ${
                      settings.narrator === n.id
                        ? 'border-[var(--accent)] bg-[var(--surface-2)]'
                        : 'border-[var(--border)] bg-[#0c0c10]'
                    }`}
                  >
                    <div className="flex items-start justify-between gap-2">
                      <button
                        type="button"
                        onClick={() => update('narrator', n.id)}
                        className="flex flex-1 items-start gap-2 text-left"
                      >
                        <NarratorIcon id={n.id} />
                        <div>
                          <div className="flex items-center gap-2 text-sm font-semibold text-[var(--ink)]">
                            {n.label}
                            <span className="rounded border border-zinc-700 px-1.5 py-0.5 font-mono text-[9px] text-amber-400">
                              {n.sharpness}
                            </span>
                          </div>
                          <p className="mt-1 text-xs italic text-zinc-400">„{n.sample}”</p>
                        </div>
                      </button>
                      <button
                        type="button"
                        onClick={() => audioEngine.previewSample(n.sample, settings.speechRate, n.id)}
                        className="flex shrink-0 items-center gap-1 rounded border border-amber-500/50 bg-amber-950/30 px-2.5 py-1.5 font-mono text-[10px] font-bold text-amber-400"
                      >
                        <Play className="h-3 w-3" /> Odsłuchaj
                      </button>
                    </div>
                  </div>
                ))}
              </div>

              <div className="space-y-3 rounded border border-zinc-800 bg-[#0c0c10] p-3">
                <label className="block space-y-1">
                  <div className="flex justify-between font-mono text-[11px]">
                    <span className="text-zinc-400">Tempo mowy</span>
                    <span className="text-amber-400">{settings.speechRate.toFixed(2)}x</span>
                  </div>
                  <input
                    type="range"
                    min={0.75}
                    max={1.35}
                    step={0.05}
                    value={settings.speechRate}
                    onChange={(e) => update('speechRate', Number(e.target.value))}
                    className="w-full accent-amber-500"
                  />
                </label>

                <label className="block space-y-1">
                  <div className="flex justify-between font-mono text-[11px]">
                    <span className="text-zinc-400">Efekty SFX</span>
                    <span className="text-amber-400">{Math.round(settings.sfxVolume * 100)}%</span>
                  </div>
                  <input
                    type="range"
                    min={0}
                    max={1}
                    step={0.05}
                    value={settings.sfxVolume}
                    onChange={(e) => update('sfxVolume', Number(e.target.value))}
                    className="w-full accent-amber-500"
                  />
                </label>

                <label className="block space-y-1">
                  <div className="flex justify-between font-mono text-[11px]">
                    <span className="text-zinc-400">Ambient</span>
                    <span className="text-amber-400">{Math.round(settings.ambientVolume * 100)}%</span>
                  </div>
                  <input
                    type="range"
                    min={0}
                    max={1}
                    step={0.05}
                    value={settings.ambientVolume}
                    onChange={(e) => update('ambientVolume', Number(e.target.value))}
                    className="w-full accent-amber-500"
                  />
                </label>

                <button
                  type="button"
                  onClick={() => update('subtitlesOnly', !settings.subtitlesOnly)}
                  className="flex min-h-[42px] w-full items-center justify-between border-t border-zinc-800 pt-2 text-left"
                >
                  <span className="text-xs text-zinc-200">Tylko napisy (bez TTS)</span>
                  <span className={`font-mono text-xs font-bold ${settings.subtitlesOnly ? 'text-amber-400' : 'text-zinc-500'}`}>
                    {settings.subtitlesOnly ? 'WŁ.' : 'WYŁ.'}
                  </span>
                </button>
              </div>
            </>
          )}

          {tab === 'mechanics' && (
            <div className="space-y-2">
              {MECHANIC_ITEMS.map((m) => (
                <button
                  key={m.key}
                  type="button"
                  onClick={() => toggleMechanic(m.key)}
                  className="flex min-h-[46px] w-full items-center justify-between rounded border border-[var(--border)] bg-[#0c0c10] px-3 text-left"
                >
                  <span className="text-xs text-[var(--ink)]">
                    {m.label}
                    {m.multiOnly && <span className="ml-1.5 font-mono text-[9px] text-zinc-500">(multi)</span>}
                  </span>
                  <span className={`font-mono text-xs font-bold ${settings.mechanics[m.key] ? 'text-[var(--accent)]' : 'text-zinc-500'}`}>
                    {settings.mechanics[m.key] ? 'WŁ.' : 'WYŁ.'}
                  </span>
                </button>
              ))}
              {isMulti && (
                <>
                  <button
                    type="button"
                    onClick={() => update('voteStyle', settings.voteStyle === 'tajne' ? 'jawne' : 'tajne')}
                    className="flex min-h-[46px] w-full items-center justify-between rounded border border-[var(--border)] bg-[#0c0c10] px-3 text-left"
                  >
                    <span className="text-xs text-[var(--ink)]">Styl głosowania</span>
                    <span className="font-mono text-xs font-bold uppercase text-[var(--accent)]">
                      {settings.voteStyle}
                    </span>
                  </button>
                  <button
                    type="button"
                    onClick={() => update('penaltiesEnabled', !settings.penaltiesEnabled)}
                    className="flex min-h-[46px] w-full items-center justify-between rounded border border-[var(--border)] bg-[#0c0c10] px-3 text-left"
                  >
                    <span className="text-xs text-[var(--ink)]">Kary i fanty na finał</span>
                    <span className={`font-mono text-xs font-bold ${settings.penaltiesEnabled ? 'text-[var(--accent)]' : 'text-zinc-500'}`}>
                      {settings.penaltiesEnabled ? 'WŁ.' : 'WYŁ.'}
                    </span>
                  </button>
                </>
              )}
            </div>
          )}

          {tab === 'system' && (
            <div className="space-y-4">
              <div className="space-y-2">
                <h3 className="font-mono text-xs uppercase text-[var(--accent)]">Zużycie Gemini API</h3>
                {API_MODES.map((m) => (
                  <button
                    key={m.id}
                    type="button"
                    onClick={() => update('apiUsage', m.id)}
                    className={`flex min-h-[46px] w-full flex-col items-start justify-center rounded border px-3 py-2 text-left ${
                      settings.apiUsage === m.id
                        ? 'border-[var(--accent)] bg-[var(--surface-2)]'
                        : 'border-[var(--border)] bg-[#0c0c10]'
                    }`}
                  >
                    <span className="font-mono text-xs font-bold text-[var(--accent)]">{m.label}</span>
                    <span className="text-[11px] text-zinc-400">{m.desc}</span>
                  </button>
                ))}
                {playerCount >= 7 && settings.apiUsage === 'ultra' && (
                  <p className="rounded border border-amber-500/60 bg-amber-950/30 p-2 text-xs text-amber-200">
                    Przy 7+ graczach automatycznie podnosimy tryb do OSZCZĘDNY (2 req).
                  </p>
                )}
              </div>

              <button
                type="button"
                onClick={() => update('reducedMotion', !settings.reducedMotion)}
                className="flex min-h-[46px] w-full items-center justify-between rounded border border-[var(--border)] bg-[#0c0c10] px-3 text-left"
              >
                <span className="text-xs text-[var(--ink)]">Ogranicz animacje (Reduced Motion)</span>
                <span className={`font-mono text-xs font-bold ${settings.reducedMotion ? 'text-[var(--accent)]' : 'text-zinc-500'}`}>
                  {settings.reducedMotion ? 'WŁ.' : 'WYŁ.'}
                </span>
              </button>

              <div className="grid grid-cols-2 gap-2">
                <button
                  type="button"
                  onClick={handleExport}
                  className="flex min-h-[44px] items-center justify-center gap-1.5 rounded border border-zinc-700 bg-[#0c0c10] font-mono text-xs text-zinc-200"
                >
                  <Download className="h-3.5 w-3.5 text-amber-400" /> Eksport JSON
                </button>
                <label className="flex min-h-[44px] cursor-pointer items-center justify-center gap-1.5 rounded border border-zinc-700 bg-[#0c0c10] font-mono text-xs text-zinc-200">
                  <Upload className="h-3.5 w-3.5 text-amber-400" /> Import JSON
                  <input
                    type="file"
                    accept="application/json"
                    className="hidden"
                    onChange={(e) => {
                      const file = e.currentTarget.files?.[0];
                      e.currentTarget.value = '';
                      void handleImport(file);
                    }}
                  />
                </label>
              </div>

              <button
                type="button"
                onClick={() => {
                  resetArchive();
                  onArchiveChanged?.();
                  setSysMsg('Archiwum lokalne zostało wyczyszczone.');
                }}
                className="flex min-h-[44px] w-full items-center justify-center gap-1.5 rounded border border-red-900/70 bg-red-950/30 font-mono text-xs text-red-300"
              >
                <Trash2 className="h-3.5 w-3.5" /> Resetuj archiwum lokalne
              </button>

              {sysMsg && <p className="font-mono text-[11px] text-amber-400">{sysMsg}</p>}
            </div>
          )}
        </div>

        {/* Sticky Footer with safe-area padding */}
        <div
          className="border-t border-[var(--border)] bg-[var(--surface)] px-4 pt-3"
          style={{ paddingBottom: 'max(0.9rem, env(safe-area-inset-bottom))' }}
        >
          <button
            type="button"
            onClick={onClose}
            className="min-h-[48px] w-full rounded bg-[var(--accent)] font-display text-base font-bold uppercase tracking-widest text-[var(--accent-ink)]"
          >
            Zastosuj ustawienia
          </button>
        </div>
      </div>
    </div>
  );
}
