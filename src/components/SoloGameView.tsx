'use client';

import { useState } from 'react';
import { MotionConfig, motion } from 'motion/react';
import { audioEngine } from '@/src/lib/audio';
import { normalizePinnedIds, pinEvidenceAt, unpinEvidence } from '@/src/lib/evidence-board';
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
  } = useSoloTimers(active, tension);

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
    const nextEvidence = caseData.evidence.map((item) => revealedSet.has(item.id) ? { ...item, isRevealed: true } : item);
    const clamp = (value: number) => Math.max(0, Math.min(100, value));
    audioEngine.playSfx('stampSlam', settings.sfxEnabled);
    audioEngine.vibrate(45);
    const revealedTitles = caseData.evidence
      .filter((item) => newlyRevealed.includes(item.id))
      .map((item) => item.title);
    const outcome = event.title + ': ' + option.consequence
      + (revealedTitles.length ? ' Odtajniono: ' + revealedTitles.join(', ') + '.' : '');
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

  const selectInterrogationChoice = (idx: number) => {
    if (busy) return;
    const nextChoices = [...active.interrogationChoices, idx];
    const nextIndex = active.interrogationIndex + 1;
    if (nextIndex >= caseData.interrogationRounds.length) {
      void submitFinale({ interrogationChoices: nextChoices });
      return;
    }
    const nextEventIndex = (active.caseEventIndex ?? 0) + 1;
    onUpdate({
      ...active,
      interrogationIndex: nextIndex,
      interrogationChoices: nextChoices,
      activeEvent: generateCaseEvent(active.gameId, nextEventIndex, 'solo', {
        caseTitle: caseData.title,
        theme: settings.theme,
        settingLabel: caseData.settingLabel,
        suspects: caseData.suspects,
        evidence: caseData.evidence,
        revealedEvidenceIds: active.revealedEvidenceIds,
        burnedEvidenceIds: active.burnedEvidenceIds,
      }),
      caseEventIndex: nextEventIndex,
    });
  };

  if (settings.mode === 'solo_action') {
    return (
      <div className="noir-investigation-shell mx-auto max-w-5xl space-y-3 rounded-xl px-2 py-3 sm:px-3">
        {errorAlert}
        <CaseEventPanel event={active.activeEvent} lastOutcome={active.caseEventLog?.[0]} onChoose={resolveSoloEvent} />
        <SoloActionView
          interactionLocked={Boolean(active.activeEvent)}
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
        <CaseEventPanel event={active.activeEvent} lastOutcome={active.caseEventLog?.[0]} onChoose={resolveSoloEvent} />
        <SoloInterrogateView
          interactionLocked={Boolean(active.activeEvent)}
          active={active}
          tension={tension}
          interroTimer={interroTimer}
          busy={busy}
          portraitBusyId={portraitBusyId}
          portraitError={portraitError}
          onUpgradePortrait={(id) => void upgradeSuspectPortrait(id)}
          onDismissPortraitError={() => setPortraitError('')}
          onSelectChoice={selectInterrogationChoice}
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

  const investigationProgress = computeInvestigationProgress({
    totalEvidence: caseData.evidence.filter(
      (item) => !active.burnedEvidenceIds.includes(item.id) && !item.burned
    ).length,
    revealedCount: caseData.evidence.filter(
      (item) => active.revealedEvidenceIds.includes(item.id) || item.isRevealed
    ).length,
    pinnedCount: pinnedIds.length,
    testedPairs: active.testedPairs ?? [],
    abilityUsed: Boolean(active.abilityUsed),
    abilityAvailable: settings.mechanics.specialAbility,
  });

  const crackedCount = (active.testedPairs ?? []).filter((p) => p.outcome === 'hit').length;
  const hiddenCount = caseData.evidence.filter(
    (item) => !active.revealedEvidenceIds.includes(item.id) && !item.isRevealed && !active.burnedEvidenceIds.includes(item.id) && !item.burned
  ).length;
  const nextObjective =
    active.lupyLeft > 0 && hiddenCount > 0
      ? `Odtajnij kolejny dowód w zakładce Akta (zostało lup: ${active.lupyLeft}).`
      : crackedCount === 0
        ? 'Przejdź do Podejrzanych i uderz dowodem w alibi, żeby złapać pierwszą sprzeczność.'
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
        <CaseEventPanel event={active.activeEvent} lastOutcome={active.caseEventLog?.[0]} onChoose={resolveSoloEvent} />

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
              audioEngine.speak(active.twistHistory[0]?.narration || caseData.narration, settings.subtitlesOnly, () => setAutoplayBlocked(true), settings.speechRate, settings.narrator);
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
          onTriggerTwist={() => void triggerTwist(false)}
          onTriggerHotSeat={() => {
            setHotSeatLeft(20);
            audioEngine.playSfx('gong', settings.sfxEnabled);
          }}
          onExit={onExit}
        />

        <div className="rounded-lg border border-zinc-800 bg-zinc-950/85 px-3.5 py-2 text-xs text-zinc-300">
          <span className="font-mono-dossier text-[10px] font-bold uppercase tracking-[0.14em] text-[var(--accent)]">
            Twój krok:{' '}
          </span>
          {nextObjective}
        </div>

        <SoloPhaseTabs
          tab={tab}
          evidenceCount={caseData.evidence.length - active.burnedEvidenceIds.length}
          onSelect={setTab}
        />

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
      </motion.div>
    </MotionConfig>
  );
}
