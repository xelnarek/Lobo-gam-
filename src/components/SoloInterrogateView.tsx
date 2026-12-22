'use client';

import { useEffect } from 'react';
import { motion } from 'motion/react';
import { Camera, Timer } from 'lucide-react';
import { audioEngine } from '@/src/lib/audio';
import { NpcPortrait } from './NpcPortrait';
import { ThemeArtwork } from './ThemeArtwork';
import { TensionMeter } from './TensionMeter';
import type { SoloActiveState } from '@/src/types/game';

interface SoloInterrogateViewProps {
  active: SoloActiveState;
  tension: number;
  interroTimer: number;
  busy: boolean;
  interactionLocked?: boolean;
  portraitBusyId?: string | null;
  portraitError?: string;
  onUpgradePortrait?: (npcId: string) => void;
  onDismissPortraitError?: () => void;
  onSelectChoice: (idx: number) => void;
  onSubmitFinale: () => void;
  onExit: () => void;
}

export function SoloInterrogateView({
  active,
  tension,
  interroTimer,
  busy,
  interactionLocked = false,
  portraitBusyId = null,
  portraitError,
  onUpgradePortrait,
  onDismissPortraitError,
  onSelectChoice,
  onSubmitFinale,
  onExit,
}: SoloInterrogateViewProps) {
  const { caseData, settings } = active;
  const item = caseData.interrogationRounds[active.interrogationIndex];
  const witness =
    caseData.suspects.length > 0
      ? caseData.suspects[active.interrogationIndex % caseData.suspects.length]
      : null;

  useEffect(() => {
    if (!item || busy || interactionLocked) return;
    const onKeyDown = (e: KeyboardEvent) => {
      const tag = (e.target as HTMLElement | null)?.tagName;
      if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') return;
      const idx = ['1', '2', '3', '4'].indexOf(e.key);
      if (idx !== -1 && idx < item.statements.length) {
        e.preventDefault();
        audioEngine.playSfx('click', settings.sfxEnabled);
        onSelectChoice(idx);
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [item, busy, interactionLocked, settings.sfxEnabled, onSelectChoice]);

  if (!item) {
    return (
      <div className="mx-auto max-w-xl space-y-4 rounded-xl border border-[var(--accent)]/60 bg-[var(--surface)] p-6 text-center">
        <h2 className="font-display text-2xl font-bold uppercase text-[var(--ink)]">
          Przesłuchanie zamknięte
        </h2>
        <button
          type="button"
          disabled={busy || interactionLocked}
          onClick={onSubmitFinale}
          className="min-h-[50px] w-full rounded-lg bg-[var(--accent)] font-display text-lg font-bold uppercase tracking-widest text-[var(--accent-ink)]"
        >
          {busy ? 'Podliczanie…' : 'Pokaż wynik'}
        </button>
      </div>
    );
  }

  const pct = Math.max(0, Math.min(100, (interroTimer / 25) * 100));
  const urgent = interroTimer <= 7;

  return (
    <div className="noir-investigation-shell interrogation-room mx-auto max-w-3xl space-y-4 pb-16 rounded-xl px-2 py-3 sm:px-3">
      <div className="relative overflow-hidden rounded-xl border border-zinc-800 bg-[var(--surface)] p-4 shadow-[0_16px_34px_rgba(0,0,0,.3)]">
        <ThemeArtwork slug={settings.theme} className="absolute inset-0 h-full w-full opacity-55" />
        <div className="pointer-events-none absolute inset-0 bg-gradient-to-r from-zinc-950/95 via-zinc-950/80 to-zinc-950/55" />
        <div className="relative z-10 mb-3 flex items-center justify-between gap-2 font-mono-dossier text-[9px] uppercase tracking-[0.18em] text-zinc-500">
          <span>LOBO / Protokół przesłuchania</span>
          <span>Materiał poufny</span>
        </div>
        <div className="relative z-10 space-y-2">
          <div className="flex items-center justify-between font-mono-dossier">
            <span className="text-xs font-bold uppercase text-[var(--accent)]">
              Seria {active.interrogationIndex + 1}/{caseData.interrogationRounds.length}
            </span>
            <span
              className={`flex items-center gap-1.5 text-sm font-bold ${
                urgent ? 'text-red-400 tension-pulse' : 'text-[var(--accent)]'
              }`}
            >
              <Timer className="h-4 w-4" />
              {interroTimer}s
            </span>
          </div>
          <div className="h-2 w-full overflow-hidden rounded-sm bg-zinc-900 ring-1 ring-inset ring-zinc-700/80">
            <div
              className={`h-full transition-all duration-700 ${urgent ? 'bg-red-500' : 'bg-[var(--accent)]'}`}
              style={{ width: `${pct}%` }}
            />
          </div>
          <div className="flex justify-between font-mono-dossier text-[8px] uppercase tracking-[0.14em] text-zinc-600">
            <span>Czas na zeznanie</span><span>{urgent ? 'Ostatnie sekundy' : 'Aktywna runda'}</span>
          </div>
        </div>
      </div>

      <TensionMeter value={tension} />

      {witness && (
        <div className="flex items-center justify-between gap-3 rounded-xl border border-zinc-800 bg-[var(--surface)]/95 p-3.5">
          <div className="flex min-w-0 items-center gap-3.5">
            <NpcPortrait
              suspect={witness}
              state={urgent ? 'cornered' : tension >= 60 ? 'breaking' : 'defensive'}
              size="lg"
              loading={portraitBusyId === witness.id}
            />
            <div className="min-w-0">
              <div className="font-mono-dossier text-[10px] uppercase text-[var(--accent)]">
                Przesłuchiwany świadek · {witness.role}
              </div>
              <div className="truncate font-display text-xl font-bold uppercase text-zinc-100">
                {witness.name}
              </div>
            </div>
          </div>
          {onUpgradePortrait && (
            <button
              type="button"
              disabled={Boolean(portraitBusyId)}
              onClick={() => onUpgradePortrait(witness.id)}
              aria-label={`Wygeneruj portret AI: ${witness.name}`}
              className="inline-flex min-h-[38px] shrink-0 items-center gap-1.5 rounded-lg border border-zinc-700 bg-zinc-950 px-2.5 font-mono-dossier text-[10px] uppercase text-zinc-300 transition hover:border-[var(--accent)] hover:text-[var(--accent)] disabled:opacity-45"
            >
              <Camera className="h-3.5 w-3.5" />
              {witness.portraitUrl ? 'Odśwież AI' : 'Portret AI'}
            </button>
          )}
        </div>
      )}

      {portraitError && (
        <div
          role="status"
          className="flex items-center justify-between gap-2 rounded-lg border border-amber-700/70 bg-amber-950/35 px-3 py-2 font-mono-dossier text-xs text-amber-200"
        >
          <span>{portraitError}</span>
          {onDismissPortraitError && (
            <button
              type="button"
              onClick={onDismissPortraitError}
              className="shrink-0 text-[11px] underline hover:text-zinc-100"
            >
              OK
            </button>
          )}
        </div>
      )}

      {active.interrogationFeedback && (
        <div className="rounded-lg border border-red-800/70 bg-red-950/30 px-3.5 py-2 font-mono-dossier text-xs text-red-200">
          {active.interrogationFeedback}
        </div>
      )}

      <div className="evidence-document relative overflow-hidden rounded-xl border border-[var(--accent)]/55 bg-[var(--surface)] p-4">
        <div className="mb-2 flex items-center justify-between gap-2 border-b border-zinc-800 pb-2 font-mono-dossier text-[9px] uppercase tracking-[0.18em] text-[var(--accent)]">
          <span>Fragment akt / wskazówka</span>
          <span className="text-zinc-600">Dowód kontekstowy</span>
        </div>
        <p className="relative z-10 text-sm font-semibold leading-relaxed text-zinc-100">{item.evidenceHint}</p>
      </div>

      <motion.div
        key={active.interrogationIndex}
        initial={{ opacity: 0, y: 8 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.22 }}
        className="grid gap-2.5"
      >
        {item.statements.map((st, idx) => (
          <button
            key={idx}
            type="button"
            disabled={busy || interactionLocked}
            onClick={() => {
              audioEngine.playSfx('click', settings.sfxEnabled);
              onSelectChoice(idx);
            }}
            className="group flex min-h-[62px] items-start gap-3 rounded-lg border border-zinc-800 bg-[var(--surface)]/95 p-3.5 text-left text-sm leading-snug text-zinc-100 shadow-[0_8px_18px_rgba(0,0,0,.16)] transition duration-200 hover:-translate-y-0.5 hover:border-[var(--accent)] hover:bg-[var(--surface-2)] disabled:translate-y-0 disabled:opacity-50"
          >
            <span className="flex h-7 w-7 shrink-0 items-center justify-center border border-[var(--accent)]/55 bg-zinc-950 font-mono-dossier text-xs font-bold text-[var(--accent)] transition group-hover:bg-[var(--accent)] group-hover:text-[var(--accent-ink)]">{String(idx + 1).padStart(2, '0')}</span>
            <span className="pt-1">{st}</span>
          </button>
        ))}
      </motion.div>

      <button
        type="button"
        onClick={onExit}
        className="min-h-[42px] rounded-lg border border-zinc-800 bg-zinc-950 px-4 font-mono-dossier text-xs text-zinc-400"
      >
        Wróć do menu
      </button>
    </div>
  );
}
