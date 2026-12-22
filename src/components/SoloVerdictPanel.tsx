'use client';

import { CheckCircle2 } from 'lucide-react';
import { computeInvestigationProgress } from '@/src/lib/solo-mechanics';
import { NpcPortrait } from './NpcPortrait';
import type { SoloActiveState } from '@/src/types/game';

interface SoloVerdictPanelProps {
  active: SoloActiveState;
  pinnedIds?: string[];
  culpritId: string;
  motive: string;
  method: string;
  busy: boolean;
  onCulpritChange: (id: string) => void;
  onMotiveChange: (val: string) => void;
  onMethodChange: (val: string) => void;
  onSubmit: () => void;
}

export function SoloVerdictPanel({
  active,
  pinnedIds = [],
  culpritId,
  motive,
  method,
  busy,
  onCulpritChange,
  onMotiveChange,
  onMethodChange,
  onSubmit,
}: SoloVerdictPanelProps) {
  const { caseData, settings } = active;
  const testedPairs = active.testedPairs ?? [];
  const crackedHits = testedPairs.filter((p) => p.outcome === 'hit');
  const pinnedCards = caseData.evidence.filter((e) => pinnedIds.includes(e.id));
  const selectedSuspect = caseData.suspects.find((s) => s.id === culpritId) ?? caseData.suspects[0];
  const progress = computeInvestigationProgress({
    totalEvidence: caseData.evidence.length,
    revealedCount: active.revealedEvidenceIds.length,
    pinnedCount: pinnedCards.length,
    testedPairs,
    abilityUsed: Boolean(active.abilityUsed),
    abilityAvailable: settings.mechanics.specialAbility,
  });

  return (
    <div className="space-y-4 rounded-xl border border-[var(--accent)]/60 bg-[var(--surface)] p-4">
      <div className="space-y-2 rounded-lg border border-zinc-800 bg-zinc-950/90 p-3">
        <div className="flex items-center justify-between font-mono-dossier text-[10px] uppercase">
          <span className="text-zinc-400">Gotowość materiału dowodowego</span>
          <span className="font-bold text-[var(--accent)]">{progress.readinessPct}%</span>
        </div>
        <div className="h-1.5 w-full overflow-hidden rounded-full bg-zinc-900">
          <div
            className="h-full bg-[var(--accent)] transition-all duration-300"
            style={{ width: `${progress.readinessPct}%` }}
          />
        </div>
        <p className="text-xs text-zinc-300">{progress.coachingTip}</p>
        {(pinnedCards.length > 0 || crackedHits.length > 0) && (
          <div className="flex flex-wrap gap-1.5 pt-1">
            {pinnedCards.map((ev) => (
              <span
                key={ev.id}
                className="rounded border border-zinc-700 bg-zinc-900 px-2 py-0.5 font-mono-dossier text-[10px] text-zinc-200"
              >
                Trop: {ev.title}
              </span>
            ))}
            {crackedHits.map((hit) => {
              const who = caseData.suspects.find((s) => s.id === hit.npcId)?.name ?? hit.npcId;
              return (
                <span
                  key={`${hit.npcId}-${hit.evidenceId}`}
                  className="inline-flex items-center gap-1 rounded border border-amber-600/80 bg-amber-950/50 px-2 py-0.5 font-mono-dossier text-[10px] text-amber-200"
                >
                  <CheckCircle2 className="h-3 w-3" /> {who}: {hit.note}
                </span>
              );
            })}
          </div>
        )}
      </div>

      <h2 className="font-display text-2xl font-bold uppercase text-[var(--ink)]">Wydaj werdykt</h2>

      {selectedSuspect && (
        <div className="flex items-center gap-3.5 rounded-lg border border-zinc-800 bg-zinc-950/95 p-3">
          <NpcPortrait
            suspect={selectedSuspect}
            state={active.npcStates[selectedSuspect.id] ?? 'calm'}
            size="md"
          />
          <div className="min-w-0 flex-1 space-y-1">
            <div className="font-mono-dossier text-[10px] uppercase text-[var(--accent)]">
              Typowany sprawca · {selectedSuspect.role}
            </div>
            <div className="truncate font-display text-lg font-bold uppercase text-zinc-100">
              {selectedSuspect.name}
            </div>
            <p className="line-clamp-2 text-xs text-zinc-400">
              <strong className="text-zinc-200">Alibi:</strong> {selectedSuspect.alibi}
            </p>
          </div>
        </div>
      )}

      <div className="grid gap-3 sm:grid-cols-3">
        <select
          aria-label="Sprawca"
          value={culpritId}
          onChange={(e) => onCulpritChange(e.target.value)}
          className="min-h-[46px] rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100"
        >
          {caseData.suspects.map((s) => (
            <option key={s.id} value={s.id}>
              {s.name}
            </option>
          ))}
        </select>
        <select
          aria-label="Motyw"
          value={motive}
          onChange={(e) => onMotiveChange(e.target.value)}
          className="min-h-[46px] rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100"
        >
          {caseData.motiveOptions.map((o) => (
            <option key={o} value={o}>
              {o}
            </option>
          ))}
        </select>
        <select
          aria-label="Metoda"
          value={method}
          onChange={(e) => onMethodChange(e.target.value)}
          className="min-h-[46px] rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100"
        >
          {caseData.methodOptions.map((o) => (
            <option key={o} value={o}>
              {o}
            </option>
          ))}
        </select>
      </div>
      <button
        type="button"
        disabled={busy}
        onClick={onSubmit}
        className="min-h-[52px] w-full rounded-lg bg-red-700 font-display text-lg font-bold uppercase tracking-widest text-zinc-100 transition hover:bg-red-600 disabled:opacity-50"
      >
        {busy ? 'Pieczętowanie akt…' : 'Zamknij sprawę'}
      </button>
    </div>
  );
}
