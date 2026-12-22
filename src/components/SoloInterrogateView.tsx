'use client';

import { useEffect } from 'react';
import { motion } from 'motion/react';
import { Camera, Timer } from 'lucide-react';
import { audioEngine } from '@/src/lib/audio';
import { NpcPortrait } from './NpcPortrait';
import { TensionMeter } from './TensionMeter';
import type { SoloActiveState } from '@/src/types/game';

interface SoloInterrogateViewProps {
  active: SoloActiveState;
  tension: number;
  interroTimer: number;
  busy: boolean;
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
    if (!item || busy) return;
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
  }, [item, busy, settings.sfxEnabled, onSelectChoice]);

  if (!item) {
    return (
      <div className="mx-auto max-w-xl space-y-4 rounded-xl border border-[var(--accent)]/60 bg-[var(--surface)] p-6 text-center">
        <h2 className="font-display text-2xl font-bold uppercase text-[var(--ink)]">
          Przesłuchanie zamknięte
        </h2>
        <button
          type="button"
          disabled={busy}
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
      <div className="space-y-2 rounded-xl border border-zinc-800 bg-[var(--surface)] p-4">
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
        <div className="h-1.5 w-full overflow-hidden rounded-full bg-zinc-900">
          <div
            className={`h-full transition-all duration-700 ${urgent ? 'bg-red-500' : 'bg-[var(--accent)]'}`}
            style={{ width: `${pct}%` }}
          />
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

      <div className="rounded-xl border border-[var(--accent)]/50 bg-[var(--surface)] p-4 text-sm font-semibold leading-relaxed text-zinc-100">
        {item.evidenceHint}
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
            disabled={busy}
            onClick={() => {
              audioEngine.playSfx('click', settings.sfxEnabled);
              onSelectChoice(idx);
            }}
            className="min-h-[54px] rounded-lg border border-zinc-800 bg-[var(--surface)] p-4 text-left text-sm leading-snug text-zinc-100 transition hover:border-[var(--accent)] disabled:opacity-50"
          >
            <span className="mr-2 font-mono-dossier font-bold text-[var(--accent)]">#{idx + 1}</span>
            {st}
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
