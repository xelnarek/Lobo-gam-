'use client';

import { useState } from 'react';
import { MotionConfig, motion } from 'motion/react';
import { audioEngine } from '@/src/lib/audio';
import { computeTension, shouldArmAmbush } from '@/src/lib/escalation';
import { normalizePinnedIds, pinEvidenceAt, unpinEvidence } from '@/src/lib/evidence-board';
import {
  requestSoloConfront,
  requestSoloFinale,
  requestSoloInterrogate,
  requestSoloTwist,
} from '@/src/lib/solo-api';
import { useSoloTimers } from '@/src/lib/use-solo-timers';
import {
  SoloActionToolbar,
  SoloCaseHeroBanner,
  SoloErrorBanner,
  SoloPhaseTabs,
  type SoloTabId,
} from './SoloCaseChrome';
import { SoloDossierBoard } from './SoloDossierBoard';
import { SoloNotesPanel, SoloSuspectsPanel, SoloVerdictPanel } from './SoloNoirPanels';
import { SoloActionView, SoloInterrogateView } from './SoloSubModes';
import { StingerOverlay } from './StingerOverlay';
import { Teleprompter } from './Teleprompter';
import { TensionMeter } from './TensionMeter';
import type { FinaleResponse, SoloActiveState } from '@/src/types/game';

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
  const [busy, setBusy] = useState(false);
  const [errorMsg, setErrorMsg] = useState('');
  const errorAlert = <SoloErrorBanner errorMsg={errorMsg} onDismiss={() => setErrorMsg('')} />;
  const [askNpcId, setAskNpcId] = useState(caseData.suspects[0]?.id ?? '');
  const [askText, setAskText] = useState('');
  const [confrontEvId, setConfrontEvId] = useState(caseData.evidence[0]?.id ?? '');
  const [stinger, setStinger] = useState<{ label: string; sub?: string } | null>(null);
  const [shaking, setShaking] = useState(false);
  const [confrontNote, setConfrontNote] = useState('');
  const [confrontTone, setConfrontTone] = useState<'hit' | 'miss' | null>(null);

  const tension = active.tension ?? settings.intensity * 8;
  const {
    autoplayBlocked,
    setAutoplayBlocked,
    interroTimer,
    hotSeatLeft,
    setHotSeatLeft,
    roundSecondsLeft,
  } = useSoloTimers(active, tension);

  const fireStinger = (label: string, sub?: string) => {
    setStinger({ label, sub });
    setShaking(true);
    setTimeout(() => setShaking(false), 380);
    setTimeout(() => setStinger(null), 1150);
  };

  const submitFinale = async (override?: {
    culpritId?: string;
    motive?: string;
    method?: string;
    actionScore?: number;
    nerves?: number;
    suspicion?: number;
    interrogationChoices?: number[];
    hardcoreFailed?: boolean;
  }) => {
    if (busy) return;
    setErrorMsg('');
    setBusy(true);
    try {
      const finale = await requestSoloFinale(active, {
        culpritId: override?.culpritId ?? culpritId,
        motive: override?.motive ?? motive,
        method: override?.method ?? method,
        actionScore: override?.actionScore,
        nerves: override?.nerves,
        suspicion: override?.suspicion,
        interrogationChoices: override?.interrogationChoices,
        hardcoreFailed: override?.hardcoreFailed,
      });
      onFinished(finale);
    } catch (error) {
      setErrorMsg(error instanceof Error ? error.message : 'Nie udało się zamknąć sprawy.');
    } finally {
      setBusy(false);
    }
  };

  if (settings.mode === 'solo_action') {
    return (
      <div className="space-y-3">
        {errorAlert}
        <SoloActionView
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
      <div className="space-y-3">
        {errorAlert}
        <SoloInterrogateView
          active={active}
          interroTimer={interroTimer}
          busy={busy}
          onUpdate={onUpdate}
          onSubmitFinale={(o) => void submitFinale(o)}
          onExit={onExit}
        />
      </div>
    );
  }

  const revealEvidence = (evId: string) => {
    if (active.lupyLeft <= 0 || active.revealedEvidenceIds.includes(evId)) return;
    audioEngine.playSfx('click', settings.sfxEnabled);
    audioEngine.vibrate(25);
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
    onUpdate({ ...active, pinnedEvidenceIds: nextPinned });
  };

  const handleReorderPinned = (nextOrder: string[]) => {
    const normalized = normalizePinnedIds(nextOrder, caseData.evidence, active.burnedEvidenceIds);
    onUpdate({ ...active, pinnedEvidenceIds: normalized });
  };

  const handleConfrontWithEvidence = (evId: string) => {
    setConfrontEvId(evId);
    setTab('podejrzani');
  };

  const triggerTwist = async (isAmbush = false) => {
    if (busy) return;
    if (active.twistHistory.length >= settings.rounds) {
      setErrorMsg('Wykorzystano limit zwrotów akcji w tej sprawie.');
      return;
    }
    setErrorMsg('');
    setBusy(true);
    try {
      const { nextRound, twist } = await requestSoloTwist(active);
      const nextBurned = twist.burnedEvidenceId
        ? Array.from(new Set([...active.burnedEvidenceIds, twist.burnedEvidenceId]))
        : active.burnedEvidenceIds;
      const nextTension = Math.max(
        computeTension({
          elapsedSeconds: Math.round((Date.now() - active.startedAt) / 1000),
          mistakes: active.confrontMistakes,
          burnedCount: nextBurned.length,
          intensity: settings.intensity,
          ambushActive: isAmbush,
        }),
        Math.min(100, tension + (twist.tensionDelta ?? 12))
      );

      audioEngine.playSfx(twist.burnedEvidenceId ? 'sabotageGlitch' : 'twistDrop', settings.sfxEnabled);
      fireStinger(twist.burnedEvidenceId ? 'SPALONE' : twist.stamp || 'AMBUSH', twist.headline);
      audioEngine.speak(twist.narration, settings.subtitlesOnly, () => setAutoplayBlocked(true), settings.speechRate);
      if (twist.spotlightSeconds > 0) setHotSeatLeft(twist.spotlightSeconds);

      onUpdate({
        ...active,
        round: nextRound,
        twistHistory: [twist, ...active.twistHistory],
        burnedEvidenceIds: nextBurned,
        pinnedEvidenceIds: normalizePinnedIds(pinnedIds, caseData.evidence, nextBurned),
        tension: nextTension,
        ambushFired: active.ambushFired || isAmbush,
      });
    } catch (error) {
      setErrorMsg(error instanceof Error ? error.message : 'Nie udało się wygenerować zwrotu akcji.');
    } finally {
      setBusy(false);
    }
  };

  const confrontNpc = async () => {
    if (busy || !askNpcId || !confrontEvId) return;
    setErrorMsg('');
    const npc = caseData.suspects.find((s) => s.id === askNpcId);
    if (!npc) return;
    setBusy(true);
    try {
      const data = await requestSoloConfront(active, npc.id, npc.name, confrontEvId);
      const isHit = data.confrontOutcome === 'hit';
      const nextMistakes = isHit ? active.confrontMistakes : active.confrontMistakes + 1;
      const nextBonus = active.confrontBonus + (data.bonusPoints ?? 0);
      const nextTension = Math.max(0, Math.min(100, tension + (data.tensionDelta ?? 0)));
      const nextStates = data.npcNewState ? { ...active.npcStates, [npc.id]: data.npcNewState } : active.npcStates;
      const prevNotes = active.npcMemory[npc.id] ?? [];
      const nextMem = data.npcMemoryNote
        ? { ...active.npcMemory, [npc.id]: [...prevNotes, data.npcMemoryNote].slice(-4) }
        : active.npcMemory;

      audioEngine.playSfx(isHit ? 'stampSlam' : 'sabotageGlitch', settings.sfxEnabled);
      fireStinger(data.stamp || (isHit ? 'KŁAMSTWO!' : 'SPALONE'), data.headline);
      setConfrontTone(isHit ? 'hit' : 'miss');
      setConfrontNote(`${npc.name}: ${data.npcAnswer || data.narration}`);

      onUpdate({
        ...active,
        confrontMistakes: nextMistakes,
        confrontBonus: nextBonus,
        tension: nextTension,
        npcStates: nextStates,
        npcMemory: nextMem,
      });

      if (data.hardcoreFail) {
        setTimeout(() => void submitFinale({ hardcoreFailed: true }), 900);
      } else if (!active.ambushFired && shouldArmAmbush(nextTension, settings.intensity, settings.ambushEnabled)) {
        setTimeout(() => void triggerTwist(true), 1200);
      }
    } catch (error) {
      setErrorMsg(error instanceof Error ? error.message : 'Nie udało się skonfrontować świadka.');
    } finally {
      setBusy(false);
    }
  };

  const askDynamicNpc = async () => {
    if (busy || !askText.trim() || active.customQuestionsUsed >= 5) return;
    setErrorMsg('');
    const npc = caseData.suspects.find((s) => s.id === askNpcId);
    if (!npc) return;
    setBusy(true);
    try {
      const data = await requestSoloInterrogate(active, npc.id, npc.name, askText);
      audioEngine.playSfx('leakRadio', settings.sfxEnabled);
      onUpdate({
        ...active,
        customQuestionsUsed: active.customQuestionsUsed + 1,
        tension: Math.min(100, tension + 6),
        dynamicAnswers: [
          { npcName: npc.name, question: askText.trim(), answer: data.npcAnswer || data.narration },
          ...active.dynamicAnswers,
        ],
      });
      setAskText('');
    } catch (error) {
      setErrorMsg(error instanceof Error ? error.message : 'Nie udało się uzyskać odpowiedzi świadka.');
    } finally {
      setBusy(false);
    }
  };

  const boardEase = [0.16, 1, 0.3, 1] as const;

  return (
    <MotionConfig reducedMotion={settings.reducedMotion ? 'always' : 'user'}>
      <motion.div
        key={active.gameId}
        initial={{ opacity: 0, y: 12 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.24, ease: boardEase }}
        className={`mx-auto max-w-5xl space-y-4 pb-20 ${shaking ? 'screen-shake' : ''}`}
      >
        <StingerOverlay label={stinger?.label ?? null} subtext={stinger?.sub} onDismiss={() => setStinger(null)} />
        {errorAlert}

        <SoloCaseHeroBanner
          settings={settings}
          caseData={caseData}
          roundSecondsLeft={roundSecondsLeft}
          lupyLeft={active.lupyLeft}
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
              audioEngine.speak(active.twistHistory[0]?.narration || caseData.narration, settings.subtitlesOnly, () => setAutoplayBlocked(true), settings.speechRate);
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
              lupyLeft={active.lupyLeft}
              sfxEnabled={settings.sfxEnabled}
              onRevealEvidence={revealEvidence}
              onPinEvidence={handlePinEvidence}
              onUnpinEvidence={handleUnpinEvidence}
              onReorderPinned={handleReorderPinned}
              onConfrontWithEvidence={handleConfrontWithEvidence}
            />
          )}
          {tab === 'podejrzani' && (
            <SoloSuspectsPanel
              active={active}
              askNpcId={askNpcId}
              confrontEvId={confrontEvId}
              askText={askText}
              confrontNote={confrontNote}
              confrontTone={confrontTone}
              busy={busy}
              onAskNpcChange={setAskNpcId}
              onConfrontEvChange={setConfrontEvId}
              onAskTextChange={setAskText}
              onConfront={() => void confrontNpc()}
              onAskDynamic={() => void askDynamicNpc()}
            />
          )}
          {tab === 'notatka' && (
            <SoloNotesPanel active={active} onUpdateNotes={(notes) => onUpdate({ ...active, notes })} />
          )}
          {tab === 'werdykt' && (
            <SoloVerdictPanel
              active={active}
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
