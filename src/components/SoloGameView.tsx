'use client';

import { useEffect, useState } from 'react';
import { motion } from 'motion/react';
import { Clock, Flame, Search, ShieldAlert } from 'lucide-react';
import { audioEngine } from '@/src/lib/audio';
import { computeTension, shouldArmAmbush } from '@/src/lib/escalation';
import { EvidenceCard } from './EvidenceCard';
import { StampBadge } from './DossierSvg';
import { SoloSuspectsPanel } from './SoloNoirPanels';
import { SoloActionView, SoloInterrogateView } from './SoloSubModes';
import { StingerOverlay } from './StingerOverlay';
import { Teleprompter } from './Teleprompter';
import { TensionMeter } from './TensionMeter';
import { ThemeArtwork } from './ThemeArtwork';
import type { FinaleResponse, SoloActiveState, TwistResponse } from '@/src/types/game';

interface SoloGameViewProps {
  active: SoloActiveState;
  onUpdate: (next: SoloActiveState) => void;
  onFinished: (finale: FinaleResponse) => void;
  onExit: () => void;
}

async function readApiJson<T>(response: Response): Promise<T> {
  const payload: unknown = await response.json().catch(() => null);
  if (!response.ok) {
    const serverMessage =
      payload &&
      typeof payload === 'object' &&
      'error' in payload &&
      typeof payload.error === 'string'
        ? payload.error
        : `Serwer zwrócił błąd HTTP ${response.status}.`;
    throw new Error(serverMessage);
  }
  if (!payload || typeof payload !== 'object') {
    throw new Error('Serwer zwrócił nieprawidłową odpowiedź. Spróbuj ponownie.');
  }
  return payload as T;
}

export function SoloGameView({ active, onUpdate, onFinished, onExit }: SoloGameViewProps) {
  const { caseData, settings } = active;
  const [tab, setTab] = useState<'akta' | 'podejrzani' | 'notatka' | 'werdykt'>('akta');
  const [culpritId, setCulpritId] = useState(caseData.suspects[0]?.id ?? '');
  const [motive, setMotive] = useState(caseData.motiveOptions[0] ?? '');
  const [method, setMethod] = useState(caseData.methodOptions[0] ?? '');
  const [busy, setBusy] = useState(false);
  const [errorMsg, setErrorMsg] = useState('');
  const errorAlert = errorMsg ? (
    <div
      role="alert"
      aria-live="assertive"
      className="flex items-start justify-between gap-3 rounded-xl border border-red-800/80 bg-red-950/70 px-3.5 py-3 text-sm text-red-100"
    >
      <p className="min-w-0 leading-relaxed">{errorMsg}</p>
      <button
        type="button"
        onClick={() => setErrorMsg('')}
        aria-label="Zamknij komunikat"
        className="shrink-0 rounded px-2 py-1 font-mono-dossier text-xs text-red-200 hover:bg-red-900/70"
      >
        Zamknij
      </button>
    </div>
  ) : null;
  const [autoplayBlocked, setAutoplayBlocked] = useState(false);
  const [askNpcId, setAskNpcId] = useState(caseData.suspects[0]?.id ?? '');
  const [askText, setAskText] = useState('');
  const [confrontEvId, setConfrontEvId] = useState(caseData.evidence[0]?.id ?? '');
  const [stinger, setStinger] = useState<{ label: string; sub?: string } | null>(null);
  const [shaking, setShaking] = useState(false);
  const [interroTimer, setInterroTimer] = useState(25);
  const [hotSeatLeft, setHotSeatLeft] = useState(0);
  const [confrontNote, setConfrontNote] = useState('');
  const [confrontTone, setConfrontTone] = useState<'hit' | 'miss' | null>(null);
  const [roundSecondsLeft, setRoundSecondsLeft] = useState<number>(
    settings.roundMinutes > 0 ? settings.roundMinutes * 60 : 0
  );

  const tension = active.tension ?? settings.intensity * 8;

  const fireStinger = (label: string, sub?: string) => {
    setStinger({ label, sub });
    setShaking(true);
    setTimeout(() => setShaking(false), 380);
    setTimeout(() => setStinger(null), 1150);
  };

  useEffect(() => {
    if (settings.subtitlesOnly || !caseData.narration) return;
    audioEngine.speak(caseData.narration, settings.subtitlesOnly, () => setAutoplayBlocked(true), settings.speechRate);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [caseData.caseId]);

  useEffect(() => {
    audioEngine.updateTensionHeartbeat(tension, settings.sfxEnabled && tension >= 68);
    return () => audioEngine.stopHeartbeatPulse();
  }, [tension, settings.sfxEnabled]);

  useEffect(() => {
    if (settings.mode !== 'solo_interrogate') return;
    queueMicrotask(() => setInterroTimer(25));
    const id = window.setInterval(() => setInterroTimer((t) => (t <= 1 ? 0 : t - 1)), 1000);
    return () => window.clearInterval(id);
  }, [settings.mode, active.interrogationIndex]);

  useEffect(() => {
    if (hotSeatLeft <= 0) return;
    const id = window.setInterval(() => setHotSeatLeft((s) => (s <= 1 ? 0 : s - 1)), 1000);
    return () => window.clearInterval(id);
  }, [hotSeatLeft]);

  useEffect(() => {
    if (settings.roundMinutes <= 0 || settings.mode !== 'solo_noir') return;
    queueMicrotask(() => setRoundSecondsLeft(settings.roundMinutes * 60));
    const id = window.setInterval(() => {
      setRoundSecondsLeft((s) => (s <= 1 ? 0 : s - 1));
    }, 1000);
    return () => window.clearInterval(id);
  }, [settings.roundMinutes, settings.mode, active.round]);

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
      const elapsedSeconds = Math.max(1, Math.round((Date.now() - active.startedAt) / 1000));
      const res = await fetch('/api/gm/finale', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          gameId: active.gameId,
          settings,
          caseTitle: caseData.title,
          solutionBlob: caseData.solutionBlob,
          verdict: {
            culpritId: override?.culpritId ?? culpritId,
            motive: override?.motive ?? motive,
            method: override?.method ?? method,
            cluesUsed: 3 - active.lupyLeft,
            elapsedSeconds,
            nerves: override?.nerves ?? active.nerves,
            suspicion: override?.suspicion ?? active.suspicion,
            actionScore: override?.actionScore ?? active.actionScore,
            interrogationChoices: override?.interrogationChoices ?? active.interrogationChoices,
            interrogationHits: active.interrogationHits,
            maxStreak: active.maxStreak,
            confrontBonus: active.confrontBonus,
            hardcoreFailed: Boolean(override?.hardcoreFailed),
          },
          reports: active.notes ? [active.notes.slice(0, 200)] : [],
          players: [],
          votes: {},
          actionNotes: active.actionLog,
        }),
      });
      onFinished(await readApiJson<FinaleResponse>(res));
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

  const triggerTwist = async (isAmbush = false) => {
    if (busy) return;
    setErrorMsg('');
    setBusy(true);
    try {
      const nextRound = Math.min(settings.rounds, active.twistHistory.length + 1);
      const existingTwist = caseData.twists[nextRound - 1];
      const availableEvIds = caseData.evidence
        .map((e) => e.id)
        .filter((id) => !active.burnedEvidenceIds.includes(id));
      const res = await fetch('/api/gm/twist', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          type: 'twist',
          gameId: active.gameId,
          settings,
          caseTitle: caseData.title,
          round: nextRound,
          solutionBlob: caseData.solutionBlob,
          reports: active.notes ? [active.notes.slice(0, 200)] : [],
          evidenceIds: availableEvIds,
          mistakes: active.confrontMistakes,
          burnedCount: active.burnedEvidenceIds.length,
          existingTwist,
        }),
      });
      const twist = await readApiJson<TwistResponse>(res);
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
      const res = await fetch('/api/gm/twist', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          type: 'confront',
          gameId: active.gameId,
          settings,
          caseTitle: caseData.title,
          round: active.round,
          solutionBlob: caseData.solutionBlob,
          npcId: npc.id,
          npcName: npc.name,
          evidenceId: confrontEvId,
          mistakes: active.confrontMistakes,
          npcMemory: (active.npcMemory[npc.id] ?? []).slice(-3),
        }),
      });
      const data = await readApiJson<TwistResponse>(res);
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
      const res = await fetch('/api/gm/twist', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          type: 'interrogate',
          gameId: active.gameId,
          settings,
          caseTitle: caseData.title,
          round: active.round,
          solutionBlob: caseData.solutionBlob,
          npcId: npc.id,
          npcName: npc.name,
          npcMemory: (active.npcMemory[npc.id] ?? []).slice(-3),
          question: askText.trim().slice(0, 140),
          previousQuestions: active.dynamicAnswers.map((a) => a.question.slice(0, 140)).slice(0, 5),
        }),
      });
      const data = await readApiJson<TwistResponse>(res);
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

  const timerText = `${Math.floor(roundSecondsLeft / 60)}:${String(roundSecondsLeft % 60).padStart(2, '0')}`;

  return (
    <div className={`mx-auto max-w-5xl space-y-4 pb-20 ${shaking ? 'screen-shake' : ''}`}>
      <StingerOverlay label={stinger?.label ?? null} subtext={stinger?.sub} onDismiss={() => setStinger(null)} />
      {errorAlert}

      <div className="relative overflow-hidden rounded-xl border border-zinc-800">
        <ThemeArtwork slug={settings.theme} className="h-40 w-full sm:h-48" />
        <div className="absolute inset-x-0 top-0 flex items-center justify-between gap-2 px-3.5 pt-3">
          {caseData.fallbackUsed ? <StampBadge label="OFFLINE" tone="muted" /> : <span />}
          <div className="flex items-center gap-1.5 font-mono-dossier text-[11px] font-bold">
            {settings.roundMinutes > 0 && (
              <span
                className={`inline-flex items-center gap-1 rounded border px-2 py-0.5 ${
                  roundSecondsLeft <= 20
                    ? 'border-red-600 bg-red-950/85 text-red-300 tension-pulse'
                    : 'border-zinc-700 bg-zinc-950/90 text-zinc-200'
                }`}
              >
                <Clock className="h-3 w-3" /> {timerText}
              </span>
            )}
            <span className="inline-flex items-center gap-1 rounded border border-[var(--accent)]/70 bg-zinc-950/90 px-2 py-0.5 text-[var(--accent)]">
              <Search className="h-3 w-3" /> {active.lupyLeft}/3
            </span>
          </div>
        </div>
        <div className="absolute inset-x-0 bottom-0 p-3.5 sm:p-4">
          <div className="truncate font-mono-dossier text-[10px] uppercase tracking-wider text-[var(--accent)]">
            {caseData.settingLabel}
          </div>
          <h1 className="mt-0.5 font-display text-2xl font-bold uppercase leading-tight tracking-wide text-zinc-100 sm:text-3xl">
            {caseData.title}
          </h1>
        </div>
      </div>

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

      <div className="flex items-center gap-1.5 sm:gap-2">
        <button
          type="button"
          disabled={busy}
          onClick={() => void triggerTwist(false)}
          className="inline-flex min-h-[42px] shrink-0 items-center gap-1.5 whitespace-nowrap rounded-lg border border-red-700/70 bg-red-950/40 px-2.5 font-mono-dossier text-[11px] font-bold uppercase text-red-300 transition hover:bg-red-950/70 disabled:opacity-50 sm:px-3"
        >
          <ShieldAlert className="h-3.5 w-3.5 shrink-0" /> Zwrot ({active.twistHistory.length}/{settings.rounds})
        </button>
        {settings.mechanics.hotSeat && caseData.hotSeatQuestions.length > 0 && (
          <button
            type="button"
            onClick={() => {
              setHotSeatLeft(20);
              audioEngine.playSfx('gong', settings.sfxEnabled);
            }}
            className="inline-flex min-h-[42px] shrink-0 items-center gap-1.5 whitespace-nowrap rounded-lg border border-zinc-700 bg-zinc-900 px-2.5 font-mono-dossier text-[11px] text-[var(--accent)] transition hover:border-[var(--accent)] sm:px-3"
          >
            <Flame className="h-3.5 w-3.5 shrink-0" />
            <span className="sm:hidden">{hotSeatLeft > 0 ? `${hotSeatLeft}s` : 'Krzesło'}</span>
            <span className="hidden sm:inline">{hotSeatLeft > 0 ? `${hotSeatLeft}s` : 'Gorące krzesło'}</span>
          </button>
        )}
        <button
          type="button"
          onClick={onExit}
          className="ml-auto min-h-[42px] shrink-0 whitespace-nowrap rounded-lg border border-zinc-800 bg-zinc-950 px-3 font-mono-dossier text-[11px] text-zinc-400 hover:border-zinc-600"
        >
          Menu
        </button>
      </div>

      {hotSeatLeft > 0 && (
        <div className="rounded-xl border border-[var(--accent)] bg-[var(--surface)] p-3.5">
          <p className="font-mono-dossier text-[10px] uppercase text-[var(--accent)]">Reflektor · {hotSeatLeft}s</p>
          <p className="mt-1 font-display text-lg text-zinc-100">
            {caseData.hotSeatQuestions[active.twistHistory.length % caseData.hotSeatQuestions.length]}
          </p>
        </div>
      )}

      <div className="grid grid-cols-4 overflow-hidden rounded-lg border border-zinc-800 bg-zinc-950 text-[9.5px] font-bold uppercase tracking-wider sm:text-[10px]">
        {([
          ['akta', `Dowody (${caseData.evidence.length - active.burnedEvidenceIds.length})`],
          ['podejrzani', 'Świadkowie'],
          ['notatka', 'Notatki'],
          ['werdykt', 'Werdykt'],
        ] as const).map(([id, label]) => (
          <button
            key={id}
            type="button"
            onClick={() => setTab(id)}
            className={`min-h-[46px] px-1 font-mono-dossier transition ${
              tab === id ? 'bg-[var(--accent)] text-[var(--accent-ink)]' : 'text-zinc-400 hover:text-zinc-200'
            }`}
          >
            {label}
          </button>
        ))}
      </div>

      <motion.div
        key={tab}
        initial={{ opacity: 0, y: 6 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.18 }}
      >
        {tab === 'akta' && (
          <div className="grid gap-3.5 sm:grid-cols-2">
            {caseData.evidence.map((card) => {
              const burned = active.burnedEvidenceIds.includes(card.id);
              const revealed = active.revealedEvidenceIds.includes(card.id) || card.isRevealed;
              return (
                <EvidenceCard
                  key={card.id}
                  card={revealed ? card : { ...card, description: 'Dotknij, aby użyć lupy i odtajnić trop.' }}
                  burned={burned}
                  onSelect={!revealed && !burned && active.lupyLeft > 0 ? () => revealEvidence(card.id) : undefined}
                />
              );
            })}
          </div>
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
          <div className="space-y-3 rounded-xl border border-zinc-800 bg-[var(--surface)] p-4">
            <textarea
              value={active.notes}
              onChange={(e) => onUpdate({ ...active, notes: e.target.value })}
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
        )}

        {tab === 'werdykt' && (
          <div className="space-y-4 rounded-xl border border-[var(--accent)]/60 bg-[var(--surface)] p-4">
            <h2 className="font-display text-2xl font-bold uppercase text-[var(--ink)]">Wydaj werdykt</h2>
            <div className="grid gap-3 sm:grid-cols-3">
              <select value={culpritId} onChange={(e) => setCulpritId(e.target.value)} className="min-h-[46px] rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100">
                {caseData.suspects.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
              </select>
              <select value={motive} onChange={(e) => setMotive(e.target.value)} className="min-h-[46px] rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100">
                {caseData.motiveOptions.map((o) => <option key={o} value={o}>{o}</option>)}
              </select>
              <select value={method} onChange={(e) => setMethod(e.target.value)} className="min-h-[46px] rounded-lg border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100">
                {caseData.methodOptions.map((o) => <option key={o} value={o}>{o}</option>)}
              </select>
            </div>
            <button
              type="button"
              disabled={busy}
              onClick={() => void submitFinale()}
              className="min-h-[52px] w-full rounded-lg bg-red-700 font-display text-lg font-bold uppercase tracking-widest text-zinc-100 transition hover:bg-red-600 disabled:opacity-50"
            >
              {busy ? 'Pieczętowanie akt…' : 'Zamknij sprawę'}
            </button>
          </div>
        )}
      </motion.div>
    </div>
  );
}
