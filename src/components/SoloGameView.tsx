'use client';

import { useState } from 'react';
import { MotionConfig, motion } from 'motion/react';
import { ArrowRight, Sparkles } from 'lucide-react';
import { audioEngine } from '@/src/lib/audio';
import { normalizePinnedIds, pinEvidenceAt, unpinEvidence } from '@/src/lib/evidence-board';
import {
  computeNoirStages,
  type InterrogationEval,
} from '@/src/lib/game-stages';
import { computeInvestigationProgress } from '@/src/lib/solo-mechanics';
import { generateCaseEvent, getCaseEventRevealIds } from '@/src/lib/case-events';
import { useSoloActions } from '@/src/lib/use-solo-actions';
import { useSoloTimers } from '@/src/lib/use-solo-timers';
import {
  SoloActionToolbar,
  SoloCaseHeroBanner,
  SoloErrorBanner,
  SoloPhaseTabs,
  type SoloTabId,
} from './SoloCaseChrome';
import { SoloDossierBoard } from './SoloDossierBoard';
import { SoloNotesPanel, SoloSuspectsPanel, type SuspectMark } from './SoloNoirPanels';
import { SoloVerdictPanel } from './SoloVerdictPanel';
import { SoloActionView } from './SoloSubModes';
import { SoloInterrogateView } from './SoloInterrogateView';
import { StingerOverlay } from './StingerOverlay';
import { CaseEventPanel } from './CaseEventPanel';
import { Teleprompter } from './Teleprompter';
import { TensionMeter } from './TensionMeter';
import type { FinaleResponse, InterrogationApproach, SoloActiveState } from '@/src/types/game';

interface SoloGameViewProps {
  active: SoloActiveState;
  onUpdate: (next: SoloActiveState) => void;
  onFinished: (finale: FinaleResponse) => void;
  onExit: () => void;
}

export function SoloGameView({ active, onUpdate, onFinished, onExit }: SoloGameViewProps) {
  const { caseData, settings } = active;
  const [tab, setTab] = useState<SoloTabId>('akta');
  const [culpritId, setCulpritId] = useState(caseData.suspects[0]?.id ?? '');
  const [motive, setMotive] = useState(caseData.motiveOptions[0] ?? '');
  const [method, setMethod] = useState(caseData.methodOptions[0] ?? '');
  const [askNpcId, setAskNpcId] = useState(caseData.suspects[0]?.id ?? '');
  const [askText, setAskText] = useState('');
  const [askApproach, setAskApproach] = useState<InterrogationApproach>('calm');
  const [confrontEvId, setConfrontEvId] = useState(caseData.evidence.find((item) => item.isRevealed)?.id ?? '');
  const [suspectMarks, setSuspectMarks] = useState<Record<string, SuspectMark>>({});
  const [eventModalOpen, setEventModalOpen] = useState(false);

  // Wyłap kłamstwo (solo_interrogate) interactive round feedback + 50/50 hint
  const [pendingInterroEval, setPendingInterroEval] = useState<InterrogationEval | null>(null);
  const [interroHintUsed, setInterroHintUsed] = useState(false);
  const [interroEliminatedMap, setInterroEliminatedMap] = useState<Record<number, number>>({});
  const [interroChecking, setInterroChecking] = useState(false);
  const [interroScore, setInterroScore] = useState(0);

  const handleSetSuspectMark = (npcId: string, mark: SuspectMark) => {
    setSuspectMarks((prev) => ({
      ...prev,
      [npcId]: prev[npcId] === mark ? 'none' : mark,
    }));
  };

  const tension = active.tension ?? settings.intensity * 8;
  const {
    autoplayBlocked,
    setAutoplayBlocked,
    interroTimer,
    hotSeatLeft,
    setHotSeatLeft,
    roundSecondsLeft,
  } = useSoloTimers(active, tension, {
    pauseTimers: eventModalOpen || Boolean(pendingInterroEval) || interroChecking,
    onInterroExpired: () => {
      if (pendingInterroEval || interroChecking) return;
      void verifyInterrogationChoice(-1, 0);
    },
  });

  const {
    busy,
    portraitBusyId,
    portraitError,
    setPortraitError,
    errorMsg,
    setErrorMsg,
    stinger,
    setStinger,
    shaking,
    confrontNote,
    confrontTone,
    submitFinale,
    triggerTwist,
    confrontNpc,
    scanNpc,
    askDynamicNpc,
    upgradeSuspectPortrait,
    upgradeAllPortraits,
  } = useSoloActions({
    active,
    culpritId,
    motive,
    method,
    askNpcId,
    confrontEvId,
    askText,
    askApproach,
    onUpdate,
    onFinished,
    setAskText,
    setAutoplayBlocked,
    setHotSeatLeft,
  });

  const errorAlert = <SoloErrorBanner errorMsg={errorMsg} onDismiss={() => setErrorMsg('')} />;

  const resolveSoloEvent = (choiceId: string) => {
    const event = active.activeEvent;
    const option = event?.options.find((candidate) => candidate.id === choiceId);
    if (!event || !option || busy) return;
    const effects = option.effects;
    const newlyRevealed = getCaseEventRevealIds(
      caseData.evidence,
      option,
      event.round,
      active.revealedEvidenceIds,
      active.burnedEvidenceIds
    );
    const revealedSet = new Set([...active.revealedEvidenceIds, ...newlyRevealed]);
    const nextEvidence = caseData.evidence.map((item) =>
      revealedSet.has(item.id) ? { ...item, isRevealed: true } : item
    );
    const clamp = (value: number) => Math.max(0, Math.min(100, value));
    audioEngine.playSfx('stampSlam', settings.sfxEnabled);
    audioEngine.vibrate(45);
    setEventModalOpen(false);
    const revealedTitles = caseData.evidence
      .filter((item) => newlyRevealed.includes(item.id))
      .map((item) => item.title);
    const outcome =
      event.title +
      ': ' +
      option.consequence +
      (revealedTitles.length ? ' Odtajniono: ' + revealedTitles.join(', ') + '.' : '');
    onUpdate({
      ...active,
      caseData: { ...caseData, evidence: nextEvidence },
      activeEvent: null,
      caseEventIndex: event.round,
      caseEventLog: [outcome, ...(active.caseEventLog ?? [])].slice(0, 8),
      revealedEvidenceIds: Array.from(revealedSet),
      tension: clamp(tension + effects.tensionDelta),
      nerves: clamp(active.nerves + effects.nervesDelta),
      suspicion: clamp(active.suspicion + effects.suspicionDelta),
      actionScore: Math.max(0, active.actionScore + effects.scoreDelta),
      startedAt: active.startedAt + effects.timeDeltaSeconds * 1000,
      actionLog: [outcome, ...active.actionLog].slice(0, 12),
    });
  };

  const eventBanner = active.activeEvent ? (
    <button
      type="button"
      onClick={() => setEventModalOpen(true)}
      className="flex w-full items-center justify-between gap-3 rounded-xl border border-[var(--accent)]/60 bg-amber-950/20 px-3.5 py-2.5 text-left transition hover:border-[var(--accent)] hover:bg-amber-950/35"
    >
      <div className="flex min-w-0 items-center gap-2.5">
        <Sparkles className="h-4 w-4 shrink-0 text-[var(--accent)]" aria-hidden="true" />
        <div className="min-w-0">
          <div className="font-mono-dossier text-[10px] uppercase tracking-wider text-[var(--accent)]">
            Opcjonalne zdarzenie · Runda {active.activeEvent.round}
          </div>
          <div className="truncate text-sm font-semibold text-zinc-100">
            {active.activeEvent.title}
          </div>
        </div>
      </div>
      <span className="inline-flex shrink-0 items-center gap-1 font-mono-dossier text-[11px] font-bold text-[var(--accent)]">
        Rozstrzygnij <ArrowRight className="h-3.5 w-3.5" aria-hidden="true" />
      </span>
    </button>
  ) : active.caseEventLog?.[0] ? (
    <CaseEventPanel lastOutcome={active.caseEventLog[0]} />
  ) : null;

  const eventModal =
    eventModalOpen && active.activeEvent ? (
      <CaseEventPanel
        event={active.activeEvent}
        onChoose={resolveSoloEvent}
        onDismiss={() => setEventModalOpen(false)}
      />
    ) : null;

  const verifyInterrogationChoice = async (idx: number, secondsLeft: number) => {
    if (busy || interroChecking || pendingInterroEval) return;
    const currentRound = caseData.interrogationRounds[active.interrogationIndex];
    if (!currentRound) return;
    setInterroChecking(true);
    try {
      const res = await fetch('/api/gm/interrogate-check', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          action: 'check',
          gameId: active.gameId,
          solutionBlob: caseData.solutionBlob,
          round: currentRound.round,
          pickedIndex: idx,
          currentStreak: active.interrogationStreak ?? 0,
          secondsLeft,
          statementCount: currentRound.statements.length,
        }),
      });
      const payload = (await res.json()) as { evalResult?: InterrogationEval; error?: string };
      if (!res.ok || !payload.evalResult) {
        setErrorMsg(payload.error || 'Nie udało się sprawdzić odpowiedzi.');
        return;
      }
      audioEngine.playSfx(
        payload.evalResult.correct ? 'stampSlam' : 'sabotageGlitch',
        settings.sfxEnabled
      );
      setInterroScore((prev) => prev + payload.evalResult!.pointsAwarded);
      setPendingInterroEval(payload.evalResult);
    } catch {
      setErrorMsg('Błąd połączenia podczas sprawdzania odpowiedzi.');
    } finally {
      setInterroChecking(false);
    }
  };

  const requestInterrogationHint = async () => {
    if (busy || interroChecking || interroHintUsed || pendingInterroEval) return;
    const currentRound = caseData.interrogationRounds[active.interrogationIndex];
    if (!currentRound) return;
    setInterroChecking(true);
    try {
      const res = await fetch('/api/gm/interrogate-check', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          action: 'hint',
          gameId: active.gameId,
          solutionBlob: caseData.solutionBlob,
          round: currentRound.round,
          statementCount: currentRound.statements.length,
        }),
      });
      const payload = (await res.json()) as { eliminatedIndex?: number | null; error?: string };
      if (!res.ok || typeof payload.eliminatedIndex !== 'number') {
        setErrorMsg(payload.error || 'Nie udało się pobrać podpowiedzi 50/50.');
        return;
      }
      setInterroEliminatedMap((prev) => ({
        ...prev,
        [active.interrogationIndex]: payload.eliminatedIndex!,
      }));
      setInterroHintUsed(true);
    } catch {
      setErrorMsg('Błąd połączenia podczas pobierania podpowiedzi.');
    } finally {
      setInterroChecking(false);
    }
  };

  const selectInterrogationChoice = (idx: number) => {
    void verifyInterrogationChoice(idx, interroTimer);
  };

  const advanceInterrogationRound = () => {
    if (!pendingInterroEval || busy) return;
    const nextChoices = [...active.interrogationChoices, pendingInterroEval.pickedIndex];
    const nextHits = (active.interrogationHits ?? 0) + (pendingInterroEval.correct ? 1 : 0);
    const nextStreak = pendingInterroEval.nextStreak;
    const nextMaxStreak = Math.max(active.maxStreak ?? 0, nextStreak);
    const nextIndex = active.interrogationIndex + 1;
    setPendingInterroEval(null);

    if (nextIndex >= caseData.interrogationRounds.length) {
      void submitFinale({ interrogationChoices: nextChoices });
      return;
    }

    const nextEventIndex = (active.caseEventIndex ?? 0) + 1;
    onUpdate({
      ...active,
      interrogationIndex: nextIndex,
      interrogationChoices: nextChoices,
      interrogationHits: nextHits,
      interrogationStreak: nextStreak,
      maxStreak: nextMaxStreak,
      interrogationFeedback: '',
      tension: Math.max(0, Math.min(100, tension + (pendingInterroEval.correct ? -4 : 10))),
      activeEvent: active.activeEvent ?? generateCaseEvent(active.gameId, nextEventIndex, 'solo', {
        caseTitle: caseData.title,
        theme: settings.theme,
        settingLabel: caseData.settingLabel,
        suspects: caseData.suspects,
        evidence: caseData.evidence,
        revealedEvidenceIds: active.revealedEvidenceIds,
        burnedEvidenceIds: active.burnedEvidenceIds,
      }),
      caseEventIndex: active.activeEvent ? (active.caseEventIndex ?? 1) : nextEventIndex,
    });
  };

  if (settings.mode === 'solo_action') {
    return (
      <div className="noir-investigation-shell mx-auto max-w-5xl space-y-3 rounded-xl px-2 py-3 sm:px-3">
        {errorAlert}
        {eventModal}
        {eventBanner}
        <SoloActionView
          interactionLocked={eventModalOpen}
          active={active}
          tension={tension}
          shaking={shaking}
          busy={busy}
          onUpdate={onUpdate}
          onSubmitFinale={(o) => void submitFinale(o)}
          onExit={onExit}
        />
      </div>
    );
  }

  if (settings.mode === 'solo_interrogate') {
    return (
      <div className="noir-investigation-shell mx-auto max-w-5xl space-y-3 rounded-xl px-2 py-3 sm:px-3">
        {errorAlert}
        {eventModal}
        {eventBanner}
        <SoloInterrogateView
          interactionLocked={eventModalOpen}
          active={active}
          tension={tension}
          interroTimer={interroTimer}
          busy={busy}
          pendingEval={pendingInterroEval}
          hintUsed={interroHintUsed}
          eliminatedIdx={interroEliminatedMap[active.interrogationIndex] ?? null}
          checking={interroChecking}
          roundScore={interroScore}
          portraitBusyId={portraitBusyId}
          portraitError={portraitError}
          onUseHint={() => void requestInterrogationHint()}
          onUpgradePortrait={(id) => void upgradeSuspectPortrait(id)}
          onDismissPortraitError={() => setPortraitError('')}
          onSelectChoice={selectInterrogationChoice}
          onAdvanceRound={advanceInterrogationRound}
          onSubmitFinale={() => void submitFinale()}
          onExit={onExit}
        />
      </div>
    );
  }

  const revealEvidence = (evId: string) => {
    if (active.lupyLeft <= 0 || active.revealedEvidenceIds.includes(evId)) return;
    audioEngine.playSfx('click', settings.sfxEnabled);
    audioEngine.vibrate(25);
    setConfrontEvId(evId);
    onUpdate({
      ...active,
      lupyLeft: active.lupyLeft - 1,
      revealedEvidenceIds: [...active.revealedEvidenceIds, evId],
    });
  };

  const pinnedIds = normalizePinnedIds(
    active.pinnedEvidenceIds ?? [],
    caseData.evidence,
    active.burnedEvidenceIds
  );

  const handlePinEvidence = (evId: string) => {
    const nextPinned = pinEvidenceAt(pinnedIds, evId, undefined, active.burnedEvidenceIds);
    onUpdate({ ...active, pinnedEvidenceIds: nextPinned });
  };

  const handleUnpinEvidence = (evId: string) => {
    const nextPinned = unpinEvidence(pinnedIds, evId);
    onUpdate({
      ...active,
      pinnedEvidenceIds: nextPinned,
      protectedEvidenceId: active.protectedEvidenceId === evId ? undefined : active.protectedEvidenceId,
    });
  };

  const handleToggleProtectEvidence = (evId: string) => {
    if (!pinnedIds.includes(evId)) return;
    onUpdate({
      ...active,
      protectedEvidenceId: active.protectedEvidenceId === evId ? undefined : evId,
    });
  };

  const handleReorderPinned = (nextOrder: string[]) => {
    const normalized = normalizePinnedIds(nextOrder, caseData.evidence, active.burnedEvidenceIds);
    onUpdate({ ...active, pinnedEvidenceIds: normalized });
  };

  const handleConfrontWithEvidence = (evId: string) => {
    setConfrontEvId(evId);
    setTab('podejrzani');
  };

  const totalActiveEvidence = caseData.evidence.filter(
    (item) => !active.burnedEvidenceIds.includes(item.id) && !item.burned
  ).length;
  const revealedActiveCount = caseData.evidence.filter(
    (item) =>
      (active.revealedEvidenceIds.includes(item.id) || item.isRevealed) &&
      !active.burnedEvidenceIds.includes(item.id) &&
      !item.burned
  ).length;
  const testedPairs = active.testedPairs ?? [];
  const crackedCount = testedPairs.filter((p) => p.outcome === 'hit').length;

  const investigationProgress = computeInvestigationProgress({
    totalEvidence: totalActiveEvidence,
    revealedCount: revealedActiveCount,
    pinnedCount: pinnedIds.length,
    testedPairs,
    abilityUsed: Boolean(active.abilityUsed),
    abilityAvailable: settings.mechanics.specialAbility,
  });

  const stageSummary = computeNoirStages({
    totalEvidence: totalActiveEvidence,
    revealedCount: revealedActiveCount,
    pinnedCount: pinnedIds.length,
    testedCount: testedPairs.length,
    crackedCount,
    notesLength: active.notes.trim().length,
    twistCount: active.twistHistory.length,
    eventsResolved: (active.caseEventLog ?? []).length,
    currentTab: tab,
  });

  const hiddenCount = Math.max(0, totalActiveEvidence - revealedActiveCount);
  const nextObjective =
    active.lupyLeft > 0 && hiddenCount > 0
      ? `Odtajnij kolejny trop lupą na etapie Oględziny (zostało lup: ${active.lupyLeft}).`
      : crackedCount === 0
        ? 'Przejdź do etapu Przesłuchanie i uderz dowodem w alibi świadka.'
        : investigationProgress.readinessPct < 70
          ? 'Sprawdź pozostałych świadków i oznacz ich status (Podejrzany / Oczyszczony / Główny cel).'
          : 'Materiał jest mocny — przejdź do Werdyktu i porównaj Matrycę dedukcji.';

  const boardEase = [0.16, 1, 0.3, 1] as const;

  return (
    <MotionConfig reducedMotion={settings.reducedMotion ? 'always' : 'user'}>
      <motion.div
        key={active.gameId}
        initial={{ opacity: 0, y: 12 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.24, ease: boardEase }}
        className={`noir-investigation-shell mx-auto max-w-5xl space-y-4 pb-20 ${shaking ? 'screen-shake' : ''}`}
      >
        <StingerOverlay label={stinger?.label ?? null} subtext={stinger?.sub} onDismiss={() => setStinger(null)} />
        {errorAlert}
        {eventModal}

        <SoloCaseHeroBanner
          settings={settings}
          caseData={caseData}
          roundSecondsLeft={roundSecondsLeft}
          lupyLeft={active.lupyLeft}
          readinessPct={investigationProgress.readinessPct}
          round={active.round}
          maxRounds={settings.rounds}
        />

        <motion.div
          initial={{ opacity: 0, y: 8 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.22, delay: 0.05, ease: boardEase }}
          className="space-y-4"
        >
          <TensionMeter value={tension} />

          <Teleprompter
            headline={`Runda ${active.round}/${settings.rounds}`}
            text={active.twistHistory[0]?.narration || caseData.narration}
            subtitlesOnly={settings.subtitlesOnly}
            sfxEnabled={settings.sfxEnabled}
            autoplayBlocked={autoplayBlocked}
            onReplay={() => {
              setAutoplayBlocked(false);
              audioEngine.speak(
                active.twistHistory[0]?.narration || caseData.narration,
                settings.subtitlesOnly,
                () => setAutoplayBlocked(true),
                settings.speechRate,
                settings.narrator
              );
            }}
          />
        </motion.div>

        <SoloActionToolbar
          busy={busy}
          twistCount={active.twistHistory.length}
          maxRounds={settings.rounds}
          showHotSeat={settings.mechanics.hotSeat && caseData.hotSeatQuestions.length > 0}
          hotSeatLeft={hotSeatLeft}
          hotSeatQuestion={
            caseData.hotSeatQuestions.length > 0
              ? caseData.hotSeatQuestions[active.twistHistory.length % caseData.hotSeatQuestions.length]
              : undefined
          }
          onTriggerTwist={() => {
            if (active.activeEvent) setEventModalOpen(true);
            else void triggerTwist(false);
          }}
          onTriggerHotSeat={() => {
            setHotSeatLeft(20);
            audioEngine.playSfx('gong', settings.sfxEnabled);
          }}
          onExit={onExit}
        />

        <SoloPhaseTabs
          tab={tab}
          evidenceCount={totalActiveEvidence}
          stages={stageSummary.stages}
          onSelect={setTab}
        />

        {eventBanner}

        <div className="rounded-lg border border-zinc-800 bg-zinc-950/85 px-3.5 py-2 text-xs text-zinc-300">
          <span className="font-mono-dossier text-[10px] font-bold uppercase tracking-[0.14em] text-[var(--accent)]">
            Cel etapu:{' '}
          </span>
          {nextObjective}
        </div>

        <motion.div
          key={tab}
          initial={{ opacity: 0, y: 8 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.2, ease: boardEase }}
        >
          {tab === 'akta' && (
            <SoloDossierBoard
              evidence={caseData.evidence}
              revealedEvidenceIds={active.revealedEvidenceIds}
              burnedEvidenceIds={active.burnedEvidenceIds}
              pinnedEvidenceIds={pinnedIds}
              protectedEvidenceId={active.protectedEvidenceId}
              canProtectEvidence={pinnedIds.length > 0}
              leaksUnlocked={active.leaksUnlocked ?? []}
              lupyLeft={active.lupyLeft}
              sfxEnabled={settings.sfxEnabled}
              onRevealEvidence={revealEvidence}
              onPinEvidence={handlePinEvidence}
              onUnpinEvidence={handleUnpinEvidence}
              onReorderPinned={handleReorderPinned}
              onToggleProtect={handleToggleProtectEvidence}
              onConfrontWithEvidence={handleConfrontWithEvidence}
            />
          )}
          {tab === 'podejrzani' && (
            <SoloSuspectsPanel
              active={active}
              askNpcId={askNpcId}
              confrontEvId={confrontEvId}
              askText={askText}
              askApproach={askApproach}
              confrontNote={confrontNote}
              confrontTone={confrontTone}
              busy={busy}
              portraitBusyId={portraitBusyId}
              portraitError={portraitError}
              suspectMarks={suspectMarks}
              onSetSuspectMark={handleSetSuspectMark}
              onAskNpcChange={setAskNpcId}
              onConfrontEvChange={setConfrontEvId}
              onAskTextChange={setAskText}
              onAskApproachChange={setAskApproach}
              onConfront={() => void confrontNpc()}
              onScanNpc={() => void scanNpc()}
              onAskDynamic={() => void askDynamicNpc()}
              onUpgradePortrait={(id) => void upgradeSuspectPortrait(id)}
              onUpgradeAllPortraits={() => void upgradeAllPortraits()}
              onDismissPortraitError={() => setPortraitError('')}
            />
          )}
          {tab === 'notatka' && (
            <SoloNotesPanel active={active} onUpdateNotes={(notes) => onUpdate({ ...active, notes })} />
          )}
          {tab === 'werdykt' && (
            <SoloVerdictPanel
              active={active}
              pinnedIds={pinnedIds}
              suspectMarks={suspectMarks}
              culpritId={culpritId}
              motive={motive}
              method={method}
              busy={busy}
              onCulpritChange={setCulpritId}
              onMotiveChange={setMotive}
              onMethodChange={setMethod}
              onSubmit={() => void submitFinale()}
            />
          )}
        </motion.div>

        {stageSummary.nextTarget && (
          <div className="flex justify-end pt-1">
            <button
              type="button"
              onClick={() => setTab(stageSummary.nextTarget!)}
              className="inline-flex min-h-[46px] items-center gap-2 rounded-lg bg-[var(--accent)] px-5 font-display text-sm font-bold uppercase tracking-wider text-[var(--accent-ink)] transition hover:brightness-110"
            >
              {stageSummary.nextCtaLabel}
              <ArrowRight className="h-4 w-4" aria-hidden="true" />
            </button>
          </div>
        )}
      </motion.div>
    </MotionConfig>
  );
}
