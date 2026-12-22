'use client';

import { Send, Swords } from 'lucide-react';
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
  onAskDynamic,
}: SuspectsPanelProps) {
  const { caseData, settings } = active;
  const availableEv = caseData.evidence.filter((e) => !active.burnedEvidenceIds.includes(e.id));

  return (
    <div className="space-y-4">
      <div className="grid gap-3 sm:grid-cols-2">
        {caseData.suspects.map((npc) => {
          const memory = active.npcMemory[npc.id] ?? [];
          return (
            <div
              key={npc.id}
              className="flex flex-col gap-2.5 rounded-xl border border-zinc-800 bg-[var(--surface)]/95 p-3.5"
            >
              <div className="flex gap-3">
                <NpcPortrait suspect={npc} state={active.npcStates[npc.id] ?? 'calm'} />
                <div className="min-w-0 flex-1 space-y-1">
                  <h3 className="font-display text-lg font-bold uppercase tracking-wide text-zinc-100">
                    {npc.name}
                  </h3>
                  <p className="font-mono-dossier text-[10px] uppercase text-[var(--accent)]">
                    {npc.role}
                  </p>
                  <p className="text-xs leading-snug text-zinc-300">
                    <strong className="text-zinc-100">Alibi:</strong> {npc.alibi}
                  </p>
                  <p className="text-xs italic leading-snug text-zinc-400">„{npc.testimony}”</p>
                </div>
              </div>
              {memory.length > 0 && (
                <div className="border-t border-zinc-800/80 pt-2 font-mono-dossier text-[10px] text-amber-300/90">
                  <span className="text-zinc-500">Pamięć śledztwa: </span>
                  {memory[memory.length - 1]}
                </div>
              )}
            </div>
          );
        })}
      </div>

      {/* Confrontation panel */}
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
        <button
          type="button"
          disabled={busy || availableEv.length === 0}
          onClick={onConfront}
          className="min-h-[46px] w-full rounded-lg bg-red-700 font-display text-base font-bold uppercase tracking-widest text-zinc-100 transition hover:bg-red-600 disabled:opacity-50"
        >
          {busy ? 'Analiza sprzeczności…' : 'Uderz dowodem w alibi'}
        </button>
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

interface SoloNotesPanelProps {
  active: SoloActiveState;
  onUpdateNotes: (notes: string) => void;
}

export function SoloNotesPanel({ active, onUpdateNotes }: SoloNotesPanelProps) {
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
  culpritId,
  motive,
  method,
  busy,
  onCulpritChange,
  onMotiveChange,
  onMethodChange,
  onSubmit,
}: SoloVerdictPanelProps) {
  const { caseData } = active;
  return (
    <div className="space-y-4 rounded-xl border border-[var(--accent)]/60 bg-[var(--surface)] p-4">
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

