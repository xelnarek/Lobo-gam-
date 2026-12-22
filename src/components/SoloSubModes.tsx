'use client';

import { motion } from 'motion/react';
import { Timer, Zap } from 'lucide-react';
import { audioEngine } from '@/src/lib/audio';
import { generateCaseEvent } from '@/src/lib/case-events';
import { generateCaseEvent } from '@/src/lib/case-events';
import { Teleprompter } from './Teleprompter';
import { TensionMeter } from './TensionMeter';
import { ThemeArtwork } from './ThemeArtwork';
import type { SoloActiveState } from '@/src/types/game';

interface SoloActionViewProps {
  active: SoloActiveState;
  tension: number;
  shaking: boolean;
  busy: boolean;
  interactionLocked?: boolean;
  onUpdate: (next: SoloActiveState) => void;
  onSubmitFinale: (override?: {
    actionScore?: number;
    nerves?: number;
    suspicion?: number;
  }) => void;
  onExit: () => void;
}

export function SoloActionView({
  active,
  tension,
  shaking,
  busy,
  interactionLocked = false,
  onUpdate,
  onSubmitFinale,
  onExit,
}: SoloActionViewProps) {
  const { caseData, settings } = active;
  const scene = caseData.actionScenes[active.sceneIndex];

  if (!scene) {
    return (
      <div className="mx-auto max-w-2xl space-y-4 rounded-xl border border-[var(--accent)]/60 bg-[var(--surface)] p-6 text-center">
        <h2 className="font-display text-2xl font-bold uppercase text-[var(--ink)]">
          Koniec scenariusza akcji
        </h2>
        <button
          type="button"
          disabled={busy || interactionLocked}
          onClick={() => onSubmitFinale()}
          className="min-h-[50px] w-full rounded-lg bg-[var(--accent)] font-display text-lg font-bold uppercase tracking-widest text-[var(--accent-ink)]"
        >
          {busy ? 'Podliczanie…' : 'Pokaż raport finałowy'}
        </button>
      </div>
    );
  }

  return (
    <div className={`mx-auto max-w-3xl space-y-4 pb-16 ${shaking ? 'screen-shake' : ''}`}>
      <div className="relative overflow-hidden rounded-xl border border-zinc-800">
        <ThemeArtwork slug={settings.theme} className="h-32 w-full sm:h-40" />
        <div className="absolute inset-x-0 bottom-0 p-3.5">
          <div className="font-mono-dossier text-[10px] uppercase tracking-wider text-[var(--accent)]">
            Scena {active.sceneIndex + 1}/{caseData.actionScenes.length}
          </div>
          <h1 className="font-display text-2xl font-bold uppercase tracking-wide text-zinc-100">
            {scene.title}
          </h1>
        </div>
      </div>

      <div className="grid grid-cols-3 gap-2">
        <div className="rounded-lg border border-zinc-800 bg-zinc-950/90 px-3 py-2 font-mono-dossier">
          <div className="text-[9px] uppercase text-zinc-500">Nerwy</div>
          <div className="mt-0.5 text-sm font-bold text-amber-400">{active.nerves}%</div>
        </div>
        <div className="rounded-lg border border-zinc-800 bg-zinc-950/90 px-3 py-2 font-mono-dossier">
          <div className="text-[9px] uppercase text-zinc-500">Podejrzenie</div>
          <div className="mt-0.5 text-sm font-bold text-red-400">{active.suspicion}%</div>
        </div>
        <div className="rounded-lg border border-zinc-800 bg-zinc-950/90 px-3 py-2 font-mono-dossier">
          <div className="text-[9px] uppercase text-zinc-500">Punkty</div>
          <div className="mt-0.5 text-sm font-bold text-zinc-100">{active.actionScore}</div>
        </div>
      </div>

      <TensionMeter value={tension} />

      {active.actionLog[0] && (
        <div className="rounded-lg border border-[var(--accent)]/45 bg-[var(--surface)] px-3.5 py-3">
          <div className="mb-1 font-mono-dossier text-[9px] font-bold uppercase tracking-wider text-[var(--accent)]">
            Skutek poprzedniej decyzji
          </div>
          <p className="text-xs leading-relaxed text-zinc-200">{active.actionLog[0]}</p>
        </div>
      )}

      <Teleprompter
        headline={`Scena ${active.sceneIndex + 1}/${caseData.actionScenes.length}`}
        text={scene.narration}
        subtitlesOnly={settings.subtitlesOnly}
        sfxEnabled={settings.sfxEnabled}
        onReplay={() => audioEngine.speak(scene.narration, settings.subtitlesOnly, undefined, settings.speechRate, settings.narrator)}
      />

      <motion.div
        key={scene.id}
        initial={{ opacity: 0, y: 8 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.22 }}
        className="grid gap-2.5"
      >
        {scene.choices.map((ch) => (
          <button
            key={ch.id}
            type="button"
            disabled={busy || interactionLocked}
            onClick={() => {
              if (busy || interactionLocked) return;
              audioEngine.playSfx('click', settings.sfxEnabled);
              const nextTension = Math.max(0, Math.min(100, tension + (ch.tensionDelta ?? 8)));
              const nextNerves = Math.max(0, Math.min(100, active.nerves + ch.nervesDelta));
              const nextSuspicion = Math.max(0, Math.min(100, active.suspicion + ch.suspicionDelta));
              const nextScore = active.actionScore + ch.scoreDelta;
              const nextIdx = active.sceneIndex + 1;
              if (nextIdx >= caseData.actionScenes.length) {
                onSubmitFinale({
                  actionScore: nextScore,
                  nerves: nextNerves,
                  suspicion: nextSuspicion,
                });
              } else {
                const nextEventIndex = (active.caseEventIndex ?? active.sceneIndex) + 1;
                onUpdate({
                  ...active,
                  sceneIndex: nextIdx,
                  activeEvent: generateCaseEvent(active.gameId, nextEventIndex, 'solo', {
                    caseTitle: caseData.title,
                    settingLabel: caseData.settingLabel,
                    suspects: caseData.suspects,
                    evidence: caseData.evidence,
                    revealedEvidenceIds: active.revealedEvidenceIds,
                    burnedEvidenceIds: active.burnedEvidenceIds,
                  }),
                  caseEventIndex: nextEventIndex,
                  tension: nextTension,
                  nerves: nextNerves,
                  suspicion: nextSuspicion,
                  actionScore: nextScore,
                  actionLog: [`${scene.title} [${ch.id}]: ${ch.consequence}`, ...active.actionLog],
                });
              }
            }}
            className="flex min-h-[54px] items-start gap-2.5 rounded-lg border border-zinc-800 bg-[var(--surface)] p-4 text-left transition hover:border-[var(--accent)] disabled:cursor-not-allowed disabled:opacity-50"
          >
            <Zap className="mt-0.5 h-4 w-4 shrink-0 text-[var(--accent)]" />
            <span className="text-sm font-semibold text-zinc-100">
              <span className="mr-1.5 font-mono-dossier text-xs text-[var(--accent)]">{ch.id}.</span>
              {ch.label}
            </span>
          </button>
        ))}
      </motion.div>

      <button
        type="button"
        onClick={onExit}
        className="min-h-[42px] rounded-lg border border-zinc-800 bg-zinc-950 px-4 font-mono-dossier text-xs text-zinc-400 hover:border-zinc-600"
      >
        Wróć do menu
      </button>
    </div>
  );
}

interface SoloInterrogateViewProps {
  active: SoloActiveState;
  interroTimer: number;
  busy: boolean;
  onUpdate: (next: SoloActiveState) => void;
  onSubmitFinale: (override?: { interrogationChoices?: number[] }) => void;
  onExit: () => void;
}

export function SoloInterrogateView({
  active,
  interroTimer,
  busy,
  onUpdate,
  onSubmitFinale,
  onExit,
}: SoloInterrogateViewProps) {
  const { caseData, settings } = active;
  const item = caseData.interrogationRounds[active.interrogationIndex];

  if (!item) {
    return (
      <div className="mx-auto max-w-xl space-y-4 rounded-xl border border-[var(--accent)]/60 bg-[var(--surface)] p-6 text-center">
        <h2 className="font-display text-2xl font-bold uppercase text-[var(--ink)]">
          Przesłuchanie zamknięte
        </h2>
        <button
          type="button"
          disabled={busy}
          onClick={() => onSubmitFinale()}
          className="min-h-[50px] w-full rounded-lg bg-[var(--accent)] font-display text-lg font-bold uppercase tracking-widest text-[var(--accent-ink)]"
        >
          Pokaż wynik
        </button>
      </div>
    );
  }

  const pct = Math.max(0, Math.min(100, (interroTimer / 25) * 100));
  const urgent = interroTimer <= 7;

  return (
    <div className="mx-auto max-w-3xl space-y-4 pb-16">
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
              if (busy) return;
              audioEngine.playSfx('click', settings.sfxEnabled);
              const nextChoices = [...active.interrogationChoices, idx];
              const nextIdx = active.interrogationIndex + 1;
              if (nextIdx >= caseData.interrogationRounds.length) {
                onSubmitFinale({ interrogationChoices: nextChoices });
              } else {
                onUpdate({
                  ...active,
                  interrogationIndex: nextIdx,
                  interrogationChoices: nextChoices,
                });
              }
            }}
            className="min-h-[54px] rounded-lg border border-zinc-800 bg-[var(--surface)] p-4 text-left text-sm leading-snug text-zinc-100 transition hover:border-[var(--accent)] disabled:cursor-not-allowed disabled:opacity-50"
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
