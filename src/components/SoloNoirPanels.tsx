'use client';

import { CheckCircle2, ScanSearch, Send, Swords } from 'lucide-react';
import { computeInvestigationProgress, getTestedForNpc, isPairTested } from '@/src/lib/solo-mechanics';
import { NpcPortrait } from './NpcPortrait';
import type { SoloActiveState } from '@/src/types/game';

interface SuspectsPanelProps {
  active: SoloActiveState;
  askNpcId: string;
  confrontEvId: string;
  askText: string;
  confrontNote: string;
  confrontTone: 'hit' | 'miss' | null;
  busy: boolean;
  onAskNpcChange: (id: string) => void;
  onConfrontEvChange: (id: string) => void;
  onAskTextChange: (val: string) => void;
  onConfront: () => void;
  onScanNpc: () => void;
  onAskDynamic: () => void;
}

export function SoloSuspectsPanel({
  active,
  askNpcId,
  confrontEvId,
  askText,
  confrontNote,
  confrontTone,
  busy,
  onAskNpcChange,
  onConfrontEvChange,
  onAskTextChange,
  onConfront,
  onScanNpc,
  onAskDynamic,
}: SuspectsPanelProps) {
  const { caseData, settings } = active;
  const availableEv = caseData.evidence.filter((e) => !active.burnedEvidenceIds.includes(e.id));
  const testedPairs = active.testedPairs ?? [];
  const alreadyTested = isPairTested(testedPairs, askNpcId, confrontEvId);
  const canUseScan = settings.mechanics.specialAbility && !active.abilityUsed;
  const activeNpc = caseData.suspects.find((s) => s.id === askNpcId);

  return (
    <div className="space-y-4">
      <div className="grid gap-3 sm:grid-cols-2">
        {caseData.suspects.map((npc) => {
          const memory = active.npcMemory[npc.id] ?? [];
          const selected = npc.id === askNpcId;
          const npcTests = getTestedForNpc(testedPairs, npc.id);
          return (
            <div
              key={npc.id}
              role="button"
              tabIndex={0}
              aria-pressed={selected}
              onClick={() => onAskNpcChange(npc.id)}
              onKeyDown={(e) => {
                if (e.key === 'Enter' || e.key === ' ') {
                  e.preventDefault();
                  onAskNpcChange(npc.id);
                }
              }}
              className={`flex cursor-pointer flex-col gap-2.5 rounded-xl border p-3.5 text-left transition ${
                selected
                  ? 'border-[var(--accent)] bg-[var(--surface)] ring-1 ring-[var(--accent)]/60'
                  : 'border-zinc-800 bg-[var(--surface)]/95 hover:border-zinc-600'
              }`}
            >
              <div className="flex gap-3">
                <NpcPortrait suspect={npc} state={active.npcStates[npc.id] ?? 'calm'} />
                <div className="min-w-0 flex-1 space-y-1">
                  <div className="flex items-center justify-between gap-1.5">
                    <h3 className="truncate font-display text-lg font-bold uppercase tracking-wide text-zinc-100">
                      {npc.name}
                    </h3>
                    {selected && (
                      <span className="shrink-0 rounded border border-[var(--accent)]/70 bg-zinc-950 px-1.5 py-0.5 font-mono-dossier text-[9px] uppercase text-[var(--accent)]">
                        Wybrany
                      </span>
                    )}
                  </div>
                  <p className="font-mono-dossier text-[10px] uppercase text-[var(--accent)]">
                    {npc.role}
                  </p>
                  <p className="text-xs leading-snug text-zinc-300">
                    <strong className="text-zinc-100">Alibi:</strong> {npc.alibi}
                  </p>
                  <p className="text-xs italic leading-snug text-zinc-400">„{npc.testimony}”</p>
                </div>
              </div>
              {npcTests.length > 0 && (
                <div className="flex flex-wrap gap-1.5 pt-0.5">
                  {npcTests.map((t) => (
                    <span
                      key={`${t.npcId}-${t.evidenceId}`}
                      className={`rounded border px-2 py-0.5 font-mono-dossier text-[9px] uppercase ${
                        t.outcome === 'hit'
                          ? 'border-amber-600/80 bg-amber-950/50 text-amber-200'
                          : 'border-zinc-700 bg-zinc-950 text-zinc-400'
                      }`}
                    >
                      {t.outcome === 'hit' ? 'Złamane alibi' : 'Brak sprzeczności'}
                    </span>
                  ))}
                </div>
              )}
              {memory.length > 0 && (
                <div className="space-y-1 border-t border-zinc-800/80 pt-2 font-mono-dossier text-[10px] text-amber-300/90">
                  {memory.slice(-2).map((line, i) => (
                    <div key={i}>
                      <span className="text-zinc-500">Pamięć: </span>
                      {line}
                    </div>
                  ))}
                </div>
              )}
            </div>
          );
        })}
      </div>

      {/* Confrontation & Ability panel */}
      <div className="space-y-2.5 rounded-xl border border-red-800/70 bg-red-950/20 p-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h3 className="flex items-center gap-1.5 font-mono-dossier text-xs font-bold uppercase text-red-400">
            <Swords className="h-4 w-4" />
            Przyciśnij NPC (konfrontacja)
          </h3>
          <span className="font-mono-dossier text-[10px] text-zinc-400">
            Pudła: {active.confrontMistakes}
            {settings.hardcoreLimit ? '/2' : ''} · Bonus: +{active.confrontBonus}
          </span>
        </div>
        <div className="grid gap-2 sm:grid-cols-2">
          <select
            aria-label="Wybierz podejrzanego"
            value={askNpcId}
            onChange={(e) => onAskNpcChange(e.target.value)}
            className="min-h-[44px] rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100 focus:border-red-500 focus:outline-none"
          >
            {caseData.suspects.map((s) => (
              <option key={s.id} value={s.id}>
                {s.name}
              </option>
            ))}
          </select>
          <select
            aria-label="Wybierz dowód do konfrontacji"
            value={confrontEvId}
            onChange={(e) => onConfrontEvChange(e.target.value)}
            className="min-h-[44px] rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100 focus:border-red-500 focus:outline-none"
          >
            {availableEv.map((e) => (
              <option key={e.id} value={e.id}>
                {e.title}
              </option>
            ))}
          </select>
        </div>
        <div className="flex flex-wrap gap-2">
          <button
            type="button"
            disabled={busy || availableEv.length === 0 || alreadyTested}
            onClick={onConfront}
            className="min-h-[46px] flex-1 rounded-lg bg-red-700 px-3 font-display text-base font-bold uppercase tracking-widest text-zinc-100 transition hover:bg-red-600 disabled:opacity-50"
          >
            {busy
              ? 'Analiza sprzeczności…'
              : alreadyTested
              ? 'Para już sprawdzona'
              : 'Uderz dowodem w alibi'}
          </button>
          {settings.mechanics.specialAbility && (
            <button
              type="button"
              disabled={busy || !canUseScan || !activeNpc}
              onClick={onScanNpc}
              className="inline-flex min-h-[46px] shrink-0 items-center gap-1.5 rounded-lg border border-[var(--accent)]/70 bg-zinc-950 px-3 font-mono-dossier text-[11px] font-bold uppercase text-[var(--accent)] transition hover:bg-zinc-900 disabled:opacity-45"
            >
              <ScanSearch className="h-4 w-4" />
              {active.abilityUsed ? 'Prześwietlono (0/1)' : 'Prześwietl alibi (1/1)'}
            </button>
          )}
        </div>
        {confrontNote && (
          <div
            className={`rounded-lg border p-3 text-xs leading-relaxed ${
              confrontTone === 'hit'
                ? 'border-amber-500/70 bg-amber-950/30 text-amber-100'
                : 'border-red-800/70 bg-zinc-950 text-zinc-200'
            }`}
          >
            {confrontNote}
          </div>
        )}
      </div>

      {/* Custom questions (max 5) */}
      <div className="space-y-2.5 rounded-xl border border-zinc-800 bg-[var(--surface)] p-4">
        <div className="flex items-center justify-between font-mono-dossier text-[10px] uppercase text-[var(--accent)]">
          <span>Własne pytanie do świadka</span>
          <span>{active.customQuestionsUsed}/5</span>
        </div>
        <div className="flex gap-2">
          <input
            value={askText}
            onChange={(e) => onAskTextChange(e.target.value.slice(0, 140))}
            onKeyDown={(e) => e.key === 'Enter' && onAskDynamic()}
            placeholder="Np. Gdzie byłeś o 21:10?"
            className="min-h-[44px] min-w-0 flex-1 rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100 placeholder:text-zinc-500 focus:border-[var(--accent)] focus:outline-none"
          />
          <button
            type="button"
            disabled={busy || !askText.trim() || active.customQuestionsUsed >= 5}
            onClick={onAskDynamic}
            aria-label="Wyślij pytanie"
            className="flex min-h-[44px] min-w-[44px] shrink-0 items-center justify-center rounded-lg bg-[var(--accent)] px-3 text-[var(--accent-ink)] disabled:opacity-40"
          >
            <Send className="h-4 w-4" />
          </button>
        </div>
        {active.dynamicAnswers.map((qa, i) => (
          <div key={i} className="border-t border-zinc-800 pt-2 text-xs leading-relaxed">
            <span className="font-mono-dossier font-bold text-[var(--accent)]">{qa.npcName}: </span>
            <span className="text-zinc-200">{qa.answer}</span>
          </div>
        ))}
      </div>
    </div>
  );
}

export function SoloNotesPanel({
  active,
  onUpdateNotes,
}: {
  active: SoloActiveState;
  onUpdateNotes: (notes: string) => void;
}) {
  return (
    <div className="space-y-3 rounded-xl border border-zinc-800 bg-[var(--surface)] p-4">
      <textarea
        value={active.notes}
        onChange={(e) => onUpdateNotes(e.target.value)}
        rows={5}
        placeholder="Notuj godziny i sprzeczności…"
        className="w-full rounded-lg border border-zinc-700 bg-zinc-950 p-3 text-sm text-zinc-100 placeholder:text-zinc-500 focus:border-[var(--accent)] focus:outline-none"
      />
      {active.twistHistory.map((tw, i) => (
        <div key={i} className="rounded-lg border border-zinc-800 bg-zinc-950 p-3 text-xs">
          <div className="font-mono-dossier font-bold text-red-400">
            {tw.stamp} · {tw.headline}
          </div>
          <p className="mt-1 text-zinc-300">{tw.narration}</p>
        </div>
      ))}
    </div>
  );
}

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
