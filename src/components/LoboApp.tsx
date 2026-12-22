'use client';

import { useEffect, useState } from 'react';
import {
  Crosshair,
  Dice5,
  History,
  Play,
  QrCode,
  Settings,
  Smartphone,
  Volume2,
  VolumeX,
  X,
} from 'lucide-react';
import { AtmosphereCanvas } from './AtmosphereCanvas';
import { AvatarStudio } from './AvatarStudio';
import { StampBadge } from './DossierSvg';
import { FinaleView } from './FinaleView';
import { FirebaseSetupModal } from './FirebaseSetupModal';
import { MultiRoomView } from './MultiRoomView';
import { PassPlayView } from './PassPlayView';
import { SettingsDrawer } from './SettingsDrawer';
import { SoloGameView } from './SoloGameView';
import { ThemeArtwork } from './ThemeArtwork';
import { audioEngine } from '@/src/lib/audio';
import { createSvgAvatarDataUrl } from '@/src/lib/avatar';
import {
  CUSTOM_MOOD_CHIPS,
  DEFAULT_SETTINGS,
  GAME_MODES,
  QUICK_SCENARIOS,
  THEMES,
} from '@/src/lib/constants';
import {
  createRoomInFirestore,
  ensureAnonymousUid,
  isFirebaseConfigured,
  joinRoomInFirestore,
} from '@/src/lib/firebase';
import { isValidRoomCode } from '@/src/lib/rules';
import {
  loadPassPlay,
  loadPastThemes,
  loadProfile,
  loadSoloActive,
  loadSoloHistory,
  loadSoloStats,
  pushPastTheme,
  pushSoloHistory,
  saveProfile,
  saveSoloActive,
  updateSoloStats,
} from '@/src/lib/storage';
import {
  SCHEMA_VERSION,
  type FinaleResponse,
  type GameSettings,
  type IntroResponse,
  type PassPlayActiveState,
  type SoloActiveState,
  type SoloHistoryEntry,
  type SoloStats,
  type ThemeCategory,
} from '@/src/types/game';

const FILTER_CATS: Array<{ id: 'all' | ThemeCategory; label: string }> = [
  { id: 'all', label: 'Wszystkie' },
  { id: 'crime', label: 'Kryminał' },
  { id: 'unhinged', label: 'Bez hamulców' },
  { id: 'horror', label: 'Groza' },
  { id: 'scifi', label: 'Sci-Fi' },
];

export function LoboApp() {
  const [mounted, setMounted] = useState(false);
  const [settings, setSettings] = useState<GameSettings>(DEFAULT_SETTINGS);
  const [nick, setNick] = useState('');
  const [trait, setTrait] = useState('Trzyma pokerową twarz');
  const [color, setColor] = useState('#d97706');
  const [avatar, setAvatar] = useState('');
  const [joinCode, setJoinCode] = useState('');
  const [categoryFilter, setCategoryFilter] = useState<'all' | ThemeCategory>('all');
  const [settingsOpen, setSettingsOpen] = useState(false);
  const [historyOpen, setHistoryOpen] = useState(false);
  const [profileOpen, setProfileOpen] = useState(false);
  const [firebaseModalOpen, setFirebaseModalOpen] = useState(false);
  const [passPlayOpen, setPassPlayOpen] = useState(false);
  const [savedPassPlay, setSavedPassPlay] = useState<PassPlayActiveState | null>(null);
  const [loading, setLoading] = useState(false);
  const [errorMsg, setErrorMsg] = useState('');

  const [soloActive, setSoloActive] = useState<SoloActiveState | null>(null);
  const [soloHistory, setSoloHistory] = useState<SoloHistoryEntry[]>([]);
  const [soloStats, setSoloStats] = useState<SoloStats>({
    schemaVersion: SCHEMA_VERSION,
    played: 0,
    won: 0,
    bestScore: 0,
    totalScore: 0,
    currentStreak: 0,
    bestStreak: 0,
  });
  const [multiSession, setMultiSession] = useState<{ roomCode: string; uid: string } | null>(null);

  const syncArchive = () => {
    setSoloHistory(loadSoloHistory());
    setSoloStats(loadSoloStats());
    setSoloActive(loadSoloActive());
    setSavedPassPlay(loadPassPlay());
  };

  const startSoloCase = async (overrideSettings?: GameSettings) => {
    if (loading) return;
    const cfg = overrideSettings ?? settings;
    setLoading(true);
    setErrorMsg('');
    try {
      const res = await fetch('/api/gm/intro', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ settings: cfg, players: [], pastThemes: loadPastThemes() }),
      });
      if (!res.ok) throw new Error('Nie udało się przygotować akt sprawy.');
      const intro = (await res.json()) as IntroResponse;
      pushPastTheme(intro.themeKey);
      const nextState: SoloActiveState = {
        schemaVersion: SCHEMA_VERSION,
        gameId: intro.gameId,
        caseData: intro,
        settings: cfg,
        phase: 'round',
        startedAt: Date.now(),
        round: 1,
        lupyLeft: 3,
        revealedEvidenceIds: [],
        revealedNpcIds: [],
        notes: '',
        dossierOpened: false,
        dynamicAnswers: [],
        twistHistory: [],
        sceneIndex: 0,
        nerves: 20,
        suspicion: 15,
        actionScore: 0,
        actionLog: [],
        interrogationIndex: 0,
        interrogationChoices: [],
        interrogationHits: 0,
        interrogationStreak: 0,
        maxStreak: 0,
        interrogationFeedback: '',
        tension: cfg.intensity * 8,
        npcStates: {},
        npcMemory: {},
        burnedEvidenceIds: [],
        confrontMistakes: 0,
        confrontBonus: 0,
        customQuestionsUsed: 0,
        ambushFired: false,
        finale: null,
      };
      setSoloActive(nextState);
      saveSoloActive(nextState);
      void audioEngine.requestWakeLock();
      audioEngine.playSfx('stampSlam', cfg.sfxEnabled);
    } catch (e) {
      setErrorMsg(e instanceof Error ? e.message : 'Błąd ładowania akt.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    const savedProfile = loadProfile();
    const savedActive = loadSoloActive();
    const savedPp = loadPassPlay();
    const params = new URLSearchParams(window.location.search);
    const roomParam = params.get('room');
    const shouldAutoStart = params.get('autostart') === '1' && !savedActive;

    queueMicrotask(() => {
      setMounted(true);
      setNick(savedProfile.nick);
      setTrait(savedProfile.trait);
      setColor(savedProfile.color);
      setAvatar(savedProfile.avatar);
      if (savedActive) setSoloActive(savedActive);
      if (savedPp) setSavedPassPlay(savedPp);
      setSoloHistory(loadSoloHistory());
      setSoloStats(loadSoloStats());
      if (roomParam) setJoinCode(roomParam.toUpperCase().slice(0, 5));
    });

    const unbindVoices = audioEngine.initVoicesListener();
    const unbindWake = audioEngine.bindWakeLockResume();
    if (shouldAutoStart) queueMicrotask(() => void startSoloCase(DEFAULT_SETTINGS));
    return () => {
      unbindVoices();
      unbindWake();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    if (typeof document !== 'undefined') {
      document.documentElement.setAttribute('data-theme', settings.theme);
    }
  }, [settings.theme]);

  useEffect(() => {
    if (typeof document !== 'undefined') {
      if (loading) document.body.dataset.state = 'loading';
      else if (soloActive?.finale) document.body.dataset.state = 'gameover';
      else if (soloActive || multiSession || passPlayOpen) document.body.dataset.state = 'playing';
      else document.body.dataset.state = 'title';
    }
  }, [loading, soloActive, multiSession, passPlayOpen]);

  const persistProfile = (next: { nick?: string; trait?: string; color?: string; avatar?: string }) => {
    const merged = {
      nick: next.nick ?? nick,
      trait: next.trait ?? trait,
      color: next.color ?? color,
      avatar: next.avatar ?? avatar,
    };
    setNick(merged.nick);
    setTrait(merged.trait);
    setColor(merged.color);
    setAvatar(merged.avatar);
    saveProfile(merged);
  };

  const handleSoloFinished = (finale: FinaleResponse) => {
    if (!soloActive) return;
    setSoloActive({ ...soloActive, phase: 'finale', finale });
    saveSoloActive(null);
    setSoloHistory(
      pushSoloHistory({
        schemaVersion: SCHEMA_VERSION,
        id: soloActive.gameId,
        dateIso: new Date().toISOString(),
        title: finale.caseTitle,
        theme: soloActive.settings.theme,
        mode: soloActive.settings.mode,
        won: finale.won,
        score: finale.score,
        rankTitle: finale.rankTitle,
        culpritName: finale.culpritName,
      })
    );
    setSoloStats(updateSoloStats(finale.won, finale.score));
  };

  const handleCreateMulti = async () => {
    if (!isFirebaseConfigured()) {
      setFirebaseModalOpen(true);
      return;
    }
    const cleanNick = nick.trim() || 'Śledczy';
    setLoading(true);
    setErrorMsg('');
    try {
      const uid = await ensureAnonymousUid();
      const chosenAvatar = avatar || createSvgAvatarDataUrl(cleanNick, color);
      const code = await createRoomInFirestore(uid, settings, {
        nick: cleanNick, trait, color, avatar: chosenAvatar, isSpectator: false,
        score: 0, voteTarget: '', voteAnswers: {}, hasVoted: false, itemUsed: false, abilityUsed: false,
      });
      setMultiSession({ roomCode: code, uid });
    } catch (e) {
      setErrorMsg(e instanceof Error ? e.message : 'Błąd tworzenia pokoju.');
    } finally {
      setLoading(false);
    }
  };

  const handleJoinMulti = async () => {
    if (!isFirebaseConfigured()) {
      setFirebaseModalOpen(true);
      return;
    }
    const code = joinCode.trim().toUpperCase();
    if (!isValidRoomCode(code)) {
      setErrorMsg('Kod pokoju: 5 znaków bez 0/O/1/I/L.');
      return;
    }
    const cleanNick = nick.trim() || 'Gracz';
    setLoading(true);
    setErrorMsg('');
    try {
      const uid = await ensureAnonymousUid();
      const chosenAvatar = avatar || createSvgAvatarDataUrl(cleanNick, color);
      await joinRoomInFirestore(code, uid, {
        nick: cleanNick, trait, color, avatar: chosenAvatar,
        score: 0, voteTarget: '', voteAnswers: {}, hasVoted: false, itemUsed: false, abilityUsed: false,
      });
      setMultiSession({ roomCode: code, uid });
    } catch (e) {
      setErrorMsg(e instanceof Error ? e.message : 'Błąd dołączania do pokoju.');
    } finally {
      setLoading(false);
    }
  };

  const rollHell = () => {
    const pool = THEMES.filter((t) => t.slug !== 'custom');
    const chosen = pool[Math.floor(Math.random() * pool.length)];
    const nextSettings: GameSettings = {
      ...settings,
      theme: chosen.slug,
      intensity: Math.random() > 0.45 ? 4 : 3,
      ambushEnabled: true,
      mode: settings.mode.startsWith('solo') ? settings.mode : 'solo_noir',
    };
    setSettings(nextSettings);
    void startSoloCase(nextSettings);
  };

  const isSelectedMulti = !settings.mode.startsWith('solo');
  const filteredThemes =
    categoryFilter === 'all' ? THEMES : THEMES.filter((t) => t.category === categoryFilter || t.slug === 'custom');
  const soloModes = GAME_MODES.filter((m) => m.group === 'solo');
  const displayAvatar = avatar || createSvgAvatarDataUrl(nick || 'Lobo', color);
  const currentTension = soloActive?.tension ?? settings.intensity * 8;

  if (passPlayOpen) {
    return (
      <div className="relative min-h-dvh bg-[var(--bg)] text-[var(--ink)]">
        <AtmosphereCanvas theme={settings.theme} tension={savedPassPlay?.tension ?? 24} reducedMotion={settings.reducedMotion} />
        <div className="relative z-10">
          <PassPlayView
            settings={settings}
            initialSession={savedPassPlay}
            onExit={() => {
              setPassPlayOpen(false);
              setSavedPassPlay(loadPassPlay());
            }}
          />
        </div>
      </div>
    );
  }

  return (
    <div className="relative min-h-dvh bg-[var(--bg)] text-[var(--ink)]">
      <AtmosphereCanvas theme={settings.theme} tension={currentTension} reducedMotion={settings.reducedMotion} />

      <main className="relative z-10 mx-auto w-full max-w-5xl px-3.5 pb-14 pt-2.5 sm:px-6 sm:pt-5">
        {loading && (
          <div className="fixed inset-0 z-50 flex flex-col items-center justify-center gap-4 bg-[#09090b] p-6 text-center">
            <StampBadge label="ŚCIŚLE TAJNE" tone="crimson" animate />
            <h2 className="font-display text-3xl font-bold tracking-widest text-[var(--ink)]">DRUKOWANIE AKT…</h2>
            <p className="font-mono text-xs text-[var(--accent)]">Szyfrowanie AES-256-GCM · przygotowanie poszlak</p>
          </div>
        )}

        {multiSession ? (
          <MultiRoomView roomCode={multiSession.roomCode} myUid={multiSession.uid} onLeave={() => setMultiSession(null)} />
        ) : soloActive?.finale ? (
          <FinaleView
            finale={soloActive.finale}
            theme={soloActive.settings.theme}
            subtitlesOnly={soloActive.settings.subtitlesOnly}
            sfxEnabled={soloActive.settings.sfxEnabled}
            fallbackBadge={soloActive.caseData.fallbackUsed}
            onNewCase={() => void startSoloCase(soloActive.settings)}
            onBackHome={() => setSoloActive(null)}
          />
        ) : soloActive ? (
          <SoloGameView
            active={soloActive}
            onUpdate={(next) => {
              setSoloActive(next);
              saveSoloActive(next);
            }}
            onFinished={handleSoloFinished}
            onExit={() => {
              saveSoloActive(soloActive);
              setSoloActive(null);
            }}
          />
        ) : (
          <div className="space-y-5">
            {/* Compact 1-line Mobile Header (fits 360x780 easily) */}
            <header className="flex items-center justify-between gap-2 border-b border-[var(--border)] pb-2.5">
              <div className="flex items-center gap-1.5 min-w-0">
                <Crosshair className="h-5 w-5 shrink-0 text-[var(--accent)]" />
                <span className="truncate font-display text-lg font-bold tracking-wider uppercase text-[var(--ink)]">
                  LOBO GAME
                </span>
              </div>
              <div className="flex items-center gap-1.5 shrink-0">
                <button
                  type="button"
                  onClick={() => setProfileOpen(true)}
                  className="flex h-9 items-center gap-1.5 rounded-full border border-zinc-800 bg-zinc-900 pl-1 pr-2.5 text-[11px] font-medium text-zinc-200"
                >
                  {/* eslint-disable-next-line @next/next/no-img-element */}
                  <img src={displayAvatar} alt="Profil" className="h-6 w-6 rounded-full object-cover" />
                  <span className="max-w-[68px] truncate">{nick || 'Gracz'}</span>
                </button>
                <button
                  type="button"
                  onClick={() => {
                    const nextMuted = !settings.subtitlesOnly;
                    setSettings((p) => ({ ...p, subtitlesOnly: nextMuted }));
                    if (nextMuted) audioEngine.stopSpeech();
                    else audioEngine.unlockAndTest(settings.ambientEnabled, false);
                  }}
                  aria-label="Audio"
                  className="flex h-9 w-9 items-center justify-center rounded border border-zinc-800 bg-zinc-900 text-zinc-300"
                >
                  {settings.subtitlesOnly ? <VolumeX className="h-4 w-4 text-zinc-500" /> : <Volume2 className="h-4 w-4 text-amber-400" />}
                </button>
                <button
                  type="button"
                  onClick={() => setHistoryOpen(true)}
                  className="flex h-9 items-center gap-1 rounded border border-zinc-800 bg-zinc-900 px-2 font-mono text-[11px] text-zinc-200"
                >
                  <History className="h-3.5 w-3.5 text-amber-400" />
                  {soloStats.played}
                </button>
                <button
                  type="button"
                  onClick={() => setSettingsOpen(true)}
                  aria-label="Ustawienia"
                  className="flex h-9 w-9 items-center justify-center rounded border border-amber-500/40 bg-zinc-900 text-amber-400"
                >
                  <Settings className="h-4 w-4" />
                </button>
              </div>
            </header>

            {errorMsg && (
              <div className="rounded border border-red-700 bg-red-950/50 px-3 py-2 text-xs text-red-200">{errorMsg}</div>
            )}

            {/* Compact Hero Card (all CTAs fit above fold on 360x780!) */}
            <section className="rounded-xl border border-[var(--border-strong)] bg-[var(--surface)]/95 p-4 sm:p-6">
              <div className="flex items-center justify-between gap-2">
                <StampBadge label="ŚCIŚLE TAJNE" tone="crimson" />
                <span className="font-mono text-[10px] uppercase tracking-wider text-amber-400">
                  POZIOM {settings.intensity}/4
                </span>
              </div>
              <h1 className="mt-2.5 font-display text-3xl font-bold leading-[1.06] tracking-wide text-[var(--ink)] sm:text-5xl">
                Rozpracuj spisek, zanim spłoną dowody
              </h1>
              <p className="mt-2 text-xs leading-relaxed text-zinc-400 sm:text-sm">
                Solo z AI lub trybem awaryjnym offline. Albo 1 telefon w kółko (Pass & Play) i pokój 2–12 osób.
              </p>

              {/* CTA Hierarchy */}
              <div className="mt-4 space-y-2.5">
                <button
                  type="button"
                  data-start="true"
                  onClick={() => void startSoloCase({ ...settings, mode: settings.mode.startsWith('solo') ? settings.mode : 'solo_noir' })}
                  className="flex min-h-[50px] w-full items-center justify-center gap-2 rounded-lg bg-amber-600 font-display text-lg font-bold uppercase tracking-widest text-zinc-950 transition hover:bg-amber-500"
                >
                  <Play className="h-4 w-4 fill-current" /> GRAJ SOLO
                </button>

                {mounted && savedPassPlay && !savedPassPlay.finale && (
                  <button
                    type="button"
                    onClick={() => setPassPlayOpen(true)}
                    className="flex min-h-[44px] w-full items-center justify-center gap-2 rounded-lg border border-amber-500/70 bg-amber-950/30 font-mono text-xs font-bold uppercase tracking-wider text-amber-300"
                  >
                    KONTYNUUJ SPRAWĘ (PASS & PLAY)
                  </button>
                )}

                <div className="grid grid-cols-2 gap-2">
                  <button
                    type="button"
                    onClick={() => setPassPlayOpen(true)}
                    className="flex min-h-[48px] items-center justify-center gap-1.5 rounded-lg border border-zinc-700 bg-zinc-900 px-2 text-xs font-bold uppercase text-zinc-100 hover:border-amber-500"
                  >
                    <Smartphone className="h-4 w-4 shrink-0 text-amber-400" />
                    <span className="truncate">PASS & PLAY (1 tel.)</span>
                  </button>
                  <button
                    type="button"
                    onClick={() => void handleCreateMulti()}
                    className="flex min-h-[48px] items-center justify-center gap-1.5 rounded-lg border border-amber-600/60 bg-zinc-900 px-2 text-xs font-bold uppercase text-amber-400 hover:border-amber-400"
                  >
                    <QrCode className="h-4 w-4 shrink-0" />
                    <span className="truncate">POKÓJ QR (2–12)</span>
                  </button>
                </div>

                <div className="flex gap-2">
                  <input
                    value={joinCode}
                    onChange={(e) => setJoinCode(e.target.value.toUpperCase().slice(0, 5))}
                    placeholder="KOD (NP. K7M4P)"
                    aria-label="Kod pokoju"
                    className="min-h-[44px] flex-1 rounded-lg border border-zinc-800 bg-[#0c0c10] px-3 font-mono text-xs uppercase tracking-widest text-zinc-100"
                  />
                  <button
                    type="button"
                    onClick={() => void handleJoinMulti()}
                    className="min-h-[44px] rounded-lg border border-zinc-700 bg-zinc-900 px-4 font-mono text-xs font-bold uppercase text-zinc-200 hover:border-amber-500"
                  >
                    DOŁĄCZ
                  </button>
                </div>
              </div>
            </section>

            {/* Quick Scenarios + Losuj Piekło */}
            <section className="space-y-2">
              <div className="flex items-center justify-between gap-2">
                <h2 className="font-mono text-[11px] font-bold uppercase tracking-widest text-amber-400">
                  GOTOWE SCENARIUSZE
                </h2>
                <button
                  type="button"
                  onClick={rollHell}
                  className="flex items-center gap-1 rounded border border-red-700/70 bg-red-950/40 px-2.5 py-1 font-mono text-[10px] font-bold uppercase text-red-300"
                >
                  <Dice5 className="h-3.5 w-3.5" /> LOSUJ PIEKŁO
                </button>
              </div>
              <div className="flex gap-2 overflow-x-auto pb-1">
                {QUICK_SCENARIOS.map((sc) => (
                  <button
                    key={sc.id}
                    type="button"
                    onClick={() => {
                      const next: GameSettings = {
                        ...settings,
                        theme: sc.theme,
                        mode: sc.mode,
                        intensity: sc.intensity,
                        ambushEnabled: sc.intensity >= 3,
                      };
                      setSettings(next);
                      if (sc.mode === 'pass_play') setPassPlayOpen(true);
                      else void startSoloCase(next);
                    }}
                    className="shrink-0 rounded-lg border border-zinc-800 bg-zinc-900 px-3 py-2 text-left hover:border-amber-500"
                  >
                    <div className="font-display text-sm font-bold uppercase text-zinc-100">{sc.label}</div>
                    <div className="font-mono text-[10px] text-amber-400">POZIOM {sc.intensity}/4</div>
                  </button>
                ))}
              </div>
            </section>

            {/* Solo Mode Pills */}
            <section className="grid grid-cols-3 gap-2">
              {soloModes.map((m) => (
                <button
                  key={m.id}
                  type="button"
                  onClick={() => setSettings((p) => ({ ...p, mode: m.id }))}
                  className={`rounded-lg border p-2.5 text-left transition ${
                    settings.mode === m.id
                      ? 'border-amber-500 bg-zinc-900 text-amber-400'
                      : 'border-zinc-800 bg-zinc-950/80 text-zinc-400'
                  }`}
                >
                  <div className="font-display text-sm font-bold uppercase leading-tight">{m.label}</div>
                </button>
              ))}
            </section>

            {/* 12+1 Poster Grid with Category Filters */}
            <section className="space-y-3">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <h2 className="font-display text-xl font-bold uppercase tracking-wide text-zinc-100">
                  Klimat akt ({THEMES.length})
                </h2>
                <div className="flex gap-1 overflow-x-auto">
                  {FILTER_CATS.map((cat) => (
                    <button
                      key={cat.id}
                      type="button"
                      onClick={() => setCategoryFilter(cat.id)}
                      className={`shrink-0 rounded border px-2 py-1 font-mono text-[10px] font-bold uppercase ${
                        categoryFilter === cat.id
                          ? 'border-amber-500 bg-amber-950/40 text-amber-400'
                          : 'border-zinc-800 bg-zinc-950 text-zinc-500'
                      }`}
                    >
                      {cat.label}
                    </button>
                  ))}
                </div>
              </div>

              <div className="grid grid-cols-2 gap-2.5 sm:grid-cols-3 lg:grid-cols-4">
                {filteredThemes.map((t) => {
                  const active = settings.theme === t.slug;
                  return (
                    <button
                      key={t.slug}
                      type="button"
                      onClick={() => setSettings((p) => ({ ...p, theme: t.slug, intensity: t.intensityDefault }))}
                      className={`group relative aspect-[4/5] overflow-hidden rounded-lg border text-left transition ${
                        active ? 'border-amber-500 ring-1 ring-amber-500/60' : 'border-zinc-800 hover:border-zinc-600'
                      }`}
                    >
                      <ThemeArtwork slug={t.slug} className="h-full w-full" />
                      <span className="absolute right-2 top-2 rounded border border-zinc-700 bg-zinc-950/90 px-1.5 py-0.5 font-mono text-[9px] font-bold text-amber-400">
                        {t.intensityBadge}
                      </span>
                      <div className="absolute inset-x-0 bottom-0 p-2.5">
                        <div className="font-display text-base font-bold uppercase leading-tight text-zinc-100">
                          {t.label}
                        </div>
                        <p className="mt-0.5 line-clamp-2 text-[10px] leading-snug text-zinc-300">{t.slogan}</p>
                      </div>
                    </button>
                  );
                })}
              </div>

              {settings.theme === 'custom' && (
                <div className="space-y-2 rounded-lg border border-amber-500/50 bg-zinc-900 p-3">
                  <input
                    value={settings.customTheme}
                    onChange={(e) => setSettings((p) => ({ ...p, customTheme: e.target.value.slice(0, 80) }))}
                    placeholder="Wpisz własne miejsce akcji..."
                    className="min-h-[44px] w-full rounded border border-zinc-700 bg-[#0c0c10] px-3 text-sm text-zinc-100"
                  />
                  <div className="flex flex-wrap gap-1.5">
                    {CUSTOM_MOOD_CHIPS.map((chip) => (
                      <button
                        key={chip}
                        type="button"
                        onClick={() => setSettings((p) => ({ ...p, customTheme: chip }))}
                        className="rounded border border-zinc-700 bg-zinc-950 px-2.5 py-1 font-mono text-[10px] text-amber-400"
                      >
                        {chip}
                      </button>
                    ))}
                  </div>
                </div>
              )}
            </section>
          </div>
        )}
      </main>

      <SettingsDrawer
        open={settingsOpen}
        settings={settings}
        isMulti={isSelectedMulti}
        onChange={setSettings}
        onArchiveChanged={syncArchive}
        onClose={() => setSettingsOpen(false)}
      />

      <FirebaseSetupModal
        open={firebaseModalOpen}
        onClose={() => setFirebaseModalOpen(false)}
        onPlaySolo={() => void startSoloCase({ ...settings, mode: 'solo_noir' })}
      />

      {profileOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/85 p-4">
          <div className="w-full max-w-sm space-y-4 rounded-xl border border-zinc-700 bg-zinc-950 p-4">
            <div className="flex items-center justify-between border-b border-zinc-800 pb-2.5">
              <h2 className="font-display text-xl font-bold uppercase text-zinc-100">Twój profil</h2>
              <button type="button" onClick={() => setProfileOpen(false)} className="text-zinc-400">
                <X className="h-5 w-5" />
              </button>
            </div>
            <input
              value={nick}
              onChange={(e) => persistProfile({ nick: e.target.value.slice(0, 24) })}
              placeholder="Pseudonim..."
              className="min-h-[44px] w-full rounded border border-zinc-700 bg-zinc-900 px-3 text-sm text-zinc-100"
            />
            <AvatarStudio nick={nick} color={color} avatar={avatar} onChange={(patch) => persistProfile(patch)} />
            <button
              type="button"
              onClick={() => setProfileOpen(false)}
              className="min-h-[44px] w-full rounded bg-amber-600 font-display text-base font-bold uppercase text-zinc-950"
            >
              Gotowe
            </button>
          </div>
        </div>
      )}

      {historyOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/85 p-4">
          <div className="flex max-h-[82dvh] w-full max-w-lg flex-col rounded-xl border border-[var(--border-strong)] bg-[var(--surface)]">
            <div className="flex items-center justify-between border-b border-[var(--border)] px-4 py-3">
              <h2 className="font-display text-xl font-bold uppercase text-[var(--ink)]">Archiwum spraw solo</h2>
              <button type="button" onClick={() => setHistoryOpen(false)} className="text-zinc-400">
                <X className="h-5 w-5" />
              </button>
            </div>
            <div className="flex-1 space-y-2.5 overflow-y-auto p-4">
              <div className="grid grid-cols-3 gap-2 rounded border border-zinc-800 bg-[#0c0c10] p-2.5 text-center font-mono">
                <div><div className="text-[10px] text-zinc-500">Gry</div><div className="text-base font-bold">{soloStats.played}</div></div>
                <div><div className="text-[10px] text-zinc-500">Wygrane</div><div className="text-base font-bold text-amber-400">{soloStats.won}</div></div>
                <div><div className="text-[10px] text-zinc-500">Rekord</div><div className="text-base font-bold">{soloStats.bestScore}</div></div>
              </div>
              {soloHistory.length === 0 ? (
                <p className="py-6 text-center text-xs text-zinc-400">Brak zapisanych spraw.</p>
              ) : (
                soloHistory.map((h) => (
                  <div key={h.id} className="rounded border border-zinc-800 bg-[#0c0c10] p-3 text-xs">
                    <div className="flex justify-between gap-2 font-semibold text-zinc-100">
                      <span>{h.title}</span>
                      <span className="font-mono text-amber-400">{h.score} pkt</span>
                    </div>
                    <div className="mt-1 text-zinc-400">{h.won ? 'Wygrana' : 'Porażka'} · {h.rankTitle} · {h.culpritName}</div>
                  </div>
                ))
              )}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
