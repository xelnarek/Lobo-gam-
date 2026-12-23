'use client';

import { Camera, ScanSearch, Send, Swords } from 'lucide-react';
import {
  getConfrontableEvidence,
  getTestedForNpc,
  INTERROGATION_APPROACHES,
  isPairTested,
} from '@/src/lib/solo-mechanics';
import type { InterrogationApproach } from '@/src/types/game';
import { NpcPortrait } from './NpcPortrait';
import type { SoloActiveState } from '@/src/types/game';

export type SuspectMark = 'none' | 'suspect' | 'cleared' | 'prime';

const SUSPECT_MARK_OPTIONS: Array<{ id: Exclude<SuspectMark, 'none'>; label: string; activeClass: string }> = [
  { id: 'suspect', label: 'Podejrzany', activeClass: 'border-amber-500/80 bg-amber-950/60 text-amber-200' },
  { id: 'cleared', label: 'Oczyszczony', activeClass: 'border-emerald-500/80 bg-emerald-950/50 text-emerald-200' },
  { id: 'prime', label: 'Główny cel', activeClass: 'border-red-500/80 bg-red-950/60 text-red-200' },
];

interface SuspectsPanelProps {
  active: SoloActiveState;
  askNpcId: string;
  confrontEvId: string;
  askText: string;
  askApproach: InterrogationApproach;
  confrontNote: string;
  confrontTone: 'hit' | 'miss' | null;
  busy: boolean;
  portraitBusyId: string | null;
  portraitError?: string;
  suspectMarks?: Record<string, SuspectMark>;
  onSetSuspectMark?: (npcId: string, mark: SuspectMark) => void;
  onAskNpcChange: (id: string) => void;
  onConfrontEvChange: (id: string) => void;
  onAskTextChange: (val: string) => void;
  onAskApproachChange: (val: InterrogationApproach) => void;
  onConfront: () => void;
  onScanNpc: () => void;
  onAskDynamic: () => void;
  onUpgradePortrait: (npcId: string) => void;
  onUpgradeAllPortraits: () => void;
  onDismissPortraitError?: () => void;
}

export function SoloSuspectsPanel({
  active,
  askNpcId,
  confrontEvId,
  askText,
  askApproach,
  confrontNote,
  confrontTone,
  busy,
  portraitBusyId,
  portraitError,
  suspectMarks = {},
  onSetSuspectMark,
  onAskNpcChange,
  onConfrontEvChange,
  onAskTextChange,
  onAskApproachChange,
  onConfront,
  onScanNpc,
  onAskDynamic,
  onUpgradePortrait,
  onUpgradeAllPortraits,
  onDismissPortraitError,
}: SuspectsPanelProps) {
  const { caseData, settings } = active;
  const availableEv = getConfrontableEvidence(
    caseData.evidence,
    active.revealedEvidenceIds,
    active.burnedEvidenceIds
  );
  const testedPairs = active.testedPairs ?? [];
  const alreadyTested = isPairTested(testedPairs, askNpcId, confrontEvId);
  const canUseScan = settings.mechanics.specialAbility && !active.abilityUsed;
  const activeNpc = caseData.suspects.find((s) => s.id === askNpcId);
  const missingAiCount = caseData.suspects.filter((s) => !s.portraitUrl).length;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-zinc-800 bg-[var(--surface)]/95 px-3.5 py-2.5">
        <div className="font-mono-dossier text-[11px] uppercase text-zinc-300">
          Kartoteka podejrzanych ({caseData.suspects.length - missingAiCount}/{caseData.suspects.length} AI)
        </div>
        <button
          type="button"
          disabled={Boolean(portraitBusyId) || missingAiCount === 0}
          onClick={onUpgradeAllPortraits}
          className="inline-flex min-h-[38px] items-center gap-1.5 rounded-lg border border-[var(--accent)]/60 bg-zinc-950 px-3 font-mono-dossier text-[11px] font-bold uppercase text-[var(--accent)] transition hover:bg-zinc-900 disabled:opacity-45"
        >
          <Camera className="h-3.5 w-3.5" />
          {portraitBusyId === 'all'
            ? 'Wywoływanie zdjęć…'
            : missingAiCount === 0
              ? 'Komplet zdjęć AI'
              : 'Portrety AI'}
        </button>
      </div>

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

      <div className="grid gap-3 sm:grid-cols-2">
        {caseData.suspects.map((npc) => {
          const memory = active.npcMemory[npc.id] ?? [];
          const selected = npc.id === askNpcId;
          const npcTests = getTestedForNpc(testedPairs, npc.id);
          const isPortraitBusy = portraitBusyId === npc.id || (portraitBusyId === 'all' && !npc.portraitUrl);

          return (
            <article
              key={npc.id}
              className={`flex flex-col gap-2.5 rounded-xl border p-3.5 text-left transition ${
                selected
                  ? 'border-[var(--accent)] bg-[var(--surface)] ring-1 ring-[var(--accent)]/60'
                  : 'border-zinc-800 bg-[var(--surface)]/95 hover:border-zinc-600'
              }`}
            >
              <div className="flex gap-3">
                <button
                  type="button"
                  onClick={() => onAskNpcChange(npc.id)}
                  aria-label={`Wybierz podejrzanego: ${npc.name}`}
                  aria-pressed={selected}
                  className="shrink-0 rounded-lg text-left focus:outline-none focus-visible:ring-2 focus-visible:ring-[var(--accent)]"
                >
                  <NpcPortrait
                    suspect={npc}
                    state={active.npcStates[npc.id] ?? 'calm'}
                    size="md"
                    loading={isPortraitBusy}
                  />
                </button>
                <div className="min-w-0 flex-1 space-y-1">
                  <div className="flex items-start justify-between gap-1.5">
                    <button
                      type="button"
                      onClick={() => onAskNpcChange(npc.id)}
                      aria-pressed={selected}
                      className="min-w-0 text-left focus:outline-none"
                    >
                      <h3 className="truncate font-display text-lg font-bold uppercase tracking-wide text-zinc-100">
                        {npc.name}
                      </h3>
                    </button>
                    <button
                      type="button"
                      disabled={Boolean(portraitBusyId)}
                      onClick={() => onUpgradePortrait(npc.id)}
                      aria-label={`Wygeneruj portret AI: ${npc.name}`}
                      className="inline-flex min-h-[28px] shrink-0 items-center gap-1 rounded border border-zinc-700 bg-zinc-950 px-2 font-mono-dossier text-[9px] uppercase text-zinc-300 transition hover:border-[var(--accent)] hover:text-[var(--accent)] disabled:opacity-45"
                    >
                      <Camera className="h-3 w-3" />
                      {npc.portraitUrl ? 'Odśwież AI' : 'Portret AI'}
                    </button>
                  </div>
                  <div className="flex items-center gap-2 font-mono-dossier text-[10px] uppercase">
                    <span className="text-[var(--accent)]">{npc.role}</span>
                    {selected && <span className="text-zinc-400">· Wybrany</span>}
                  </div>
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
              {onSetSuspectMark && (
                <div className="flex flex-wrap gap-1.5 border-t border-zinc-800/80 pt-2">
                  {SUSPECT_MARK_OPTIONS.map((opt) => {
                    const isActive = (suspectMarks[npc.id] ?? 'none') === opt.id;
                    return (
                      <button
                        key={opt.id}
                        type="button"
                        aria-pressed={isActive}
                        onClick={() => onSetSuspectMark(npc.id, opt.id)}
                        className={`min-h-[28px] rounded-md border px-2 py-0.5 font-mono-dossier text-[9px] uppercase transition ${
                          isActive
                            ? opt.activeClass
                            : 'border-zinc-800 bg-zinc-950 text-zinc-400 hover:border-zinc-600 hover:text-zinc-200'
                        }`}
                      >
                        {opt.label}
                      </button>
                    );
                  })}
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
            </article>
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
        <div className="space-y-1.5">
          <label htmlFor="interrogation-approach" className="font-mono-dossier text-[10px] uppercase text-zinc-400">
            Taktyka przesłuchania
          </label>
          <select
            id="interrogation-approach"
            aria-label="Taktyka przesłuchania"
            value={askApproach}
            onChange={(e) => onAskApproachChange(e.target.value as InterrogationApproach)}
            className="min-h-[42px] w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100 focus:border-[var(--accent)] focus:outline-none"
          >
            {Object.entries(INTERROGATION_APPROACHES).map(([id, approach]) => (
              <option key={id} value={id}>{approach.label} · +{approach.tensionDelta} napięcia</option>
            ))}
          </select>
          <p className="text-[11px] leading-relaxed text-zinc-400">{INTERROGATION_APPROACHES[askApproach].description}</p>
        </div>
        <div className="flex flex-wrap gap-1.5">
          {[
            activeNpc ? `Kto może potwierdzić Twoje alibi, ${activeNpc.name.split(' ')[0]}?` : 'Kto może potwierdzić Twoje alibi?',
            availableEv[0] ? `Co wiesz o śladzie: „${availableEv[0].title}”?` : 'Co ukrywasz w tej sprawie?',
            'Dlaczego zatajasz powód swojej nerwowości?',
          ].map((prompt) => (
            <button
              key={prompt}
              type="button"
              disabled={busy || active.customQuestionsUsed >= 5}
              onClick={() => onAskTextChange(prompt.slice(0, 140))}
              className="rounded-md border border-zinc-700/90 bg-zinc-950 px-2.5 py-1 text-left text-[11px] text-zinc-300 transition hover:border-[var(--accent)] hover:text-zinc-100 disabled:opacity-45"
            >
              {prompt}
            </button>
          ))}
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
            <div className="mb-1 font-mono-dossier text-[9px] uppercase text-zinc-500">
              {INTERROGATION_APPROACHES[qa.approach ?? 'calm'].label} · „{qa.question}”
            </div>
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
      {active.twistHistory.length > 0 && (
        <div className="flex items-center justify-between border-b border-zinc-800 pb-2 font-mono-dossier text-[9px] uppercase tracking-[0.16em] text-zinc-500">
          <span>Dziennik zdarzeń / raporty</span>
          <span>{String(active.twistHistory.length).padStart(2, "0")} wpisów</span>
        </div>
      )}
      {active.twistHistory.map((tw, i) => (
        <article key={i} className="relative pl-6">
          <span className="absolute bottom-0 left-[7px] top-0 w-px bg-zinc-800" />
          <span className="absolute left-0 top-3 h-3.5 w-3.5 rounded-full border-2 border-[var(--accent)] bg-zinc-950 shadow-[0_0_10px_var(--glow)]" />
          <div className="rounded-lg border border-zinc-800 bg-zinc-950/95 p-3.5 text-xs shadow-[0_8px_20px_rgba(0,0,0,.18)]">
            <div className="mb-1.5 flex flex-wrap items-center justify-between gap-2 font-mono-dossier text-[9px] uppercase tracking-[0.12em]">
              <span className="font-bold text-red-400">{tw.stamp || "RAPORT"} · {tw.headline}</span>
              <span className="text-zinc-600">Zdarzenie {String(active.twistHistory.length - i).padStart(2, "0")}</span>
            </div>
            <p className="leading-relaxed text-zinc-300">{tw.narration}</p>
            {tw.detail && <p className="mt-2 border-t border-zinc-800 pt-2 text-[11px] leading-relaxed text-zinc-500">{tw.detail}</p>}
          </div>
        </article>
      ))}
    </div>
  );
}
