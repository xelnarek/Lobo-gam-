'use client';

import { useEffect, useState } from 'react';
import { Flame, Search, Send, ShieldAlert, Swords, Timer } from 'lucide-react';
import { audioEngine } from '@/src/lib/audio';
import { computeTension, shouldArmAmbush } from '@/src/lib/escalation';
import { EvidenceCard } from './EvidenceCard';
import { NpcPortrait } from './NpcPortrait';
import { StampBadge } from './DossierSvg';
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

export function SoloGameView({ active, onUpdate, onFinished, onExit }: SoloGameViewProps) {
  const { caseData, settings } = active;
  const [tab, setTab] = useState<'akta' | 'podejrzani' | 'notatka' | 'werdykt'>('akta');
  const [culpritId, setCulpritId] = useState(caseData.suspects[0]?.id ?? '');
  const [motive, setMotive] = useState(caseData.motiveOptions[0] ?? '');
  const [method, setMethod] = useState(caseData.methodOptions[0] ?? '');
  const [busy, setBusy] = useState(false);
  const [autoplayBlocked, setAutoplayBlocked] = useState(false);
  const [askNpcId, setAskNpcId] = useState(caseData.suspects[0]?.id ?? '');
  const [askText, setAskText] = useState('');
  const [confrontEvId, setConfrontEvId] = useState(caseData.evidence[0]?.id ?? '');
  const [stinger, setStinger] = useState<{ label: string; sub?: string } | null>(null);
  const [shaking, setShaking] = useState(false);
  const [interroTimer, setInterroTimer] = useState(25);
  const [hotSeatLeft, setHotSeatLeft] = useState(0);
  const [confrontNote, setConfrontNote] = useState('');

  const isAction = settings.mode === 'solo_action';
  const isInterrogate = settings.mode === 'solo_interrogate';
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
    if (!isInterrogate) return;
    queueMicrotask(() => setInterroTimer(25));
    const id = window.setInterval(() => {
      setInterroTimer((t) => (t <= 1 ? 0 : t - 1));
    }, 1000);
    return () => window.clearInterval(id);
  }, [isInterrogate, active.interrogationIndex]);

  useEffect(() => {
    if (hotSeatLeft <= 0) return;
    const id = window.setInterval(() => setHotSeatLeft((s) => (s <= 1 ? 0 : s - 1)), 1000);
    return () => window.clearInterval(id);
  }, [hotSeatLeft]);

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
      if (!res.ok) throw new Error('Błąd finału');
      onFinished((await res.json()) as FinaleResponse);
    } finally {
      setBusy(false);
    }
  };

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
      const twist = (await res.json()) as TwistResponse;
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
    } finally {
      setBusy(false);
    }
  };

  const confrontNpc = async () => {
    if (busy || !askNpcId || !confrontEvId) return;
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
      const data = (await res.json()) as TwistResponse;
      const isHit = data.confrontOutcome === 'hit';
      const nextMistakes = isHit ? active.confrontMistakes : active.confrontMistakes + 1;
      const nextBonus = active.confrontBonus + (data.bonusPoints ?? 0);
      const nextTension = Math.max(0, Math.min(100, tension + (data.tensionDelta ?? 0)));
      const nextStates = data.npcNewState ? { ...active.npcStates, [npc.id]: data.npcNewState } : active.npcStates;
      const prevNotes = active.npcMemory[npc.id] ?? [];
      const nextMem: Record<string, string[]> = data.npcMemoryNote
        ? { ...active.npcMemory, [npc.id]: [...prevNotes, data.npcMemoryNote].slice(-4) }
        : active.npcMemory;

      audioEngine.playSfx(isHit ? 'stampSlam' : 'sabotageGlitch', settings.sfxEnabled);
      fireStinger(data.stamp || (isHit ? 'KŁAMSTWO!' : 'SPALONE'), data.headline);
      setConfrontNote(`${npc.name}: ${data.npcAnswer || data.narration}`);

      const updated: SoloActiveState = {
        ...active,
        confrontMistakes: nextMistakes,
        confrontBonus: nextBonus,
        tension: nextTension,
        npcStates: nextStates,
        npcMemory: nextMem,
      };
      onUpdate(updated);

      if (data.hardcoreFail) {
        setTimeout(() => void submitFinale({ hardcoreFailed: true }), 900);
      } else if (!active.ambushFired && shouldArmAmbush(nextTension, settings.intensity, settings.ambushEnabled)) {
        setTimeout(() => void triggerTwist(true), 1200);
      }
    } finally {
      setBusy(false);
    }
  };

  const askDynamicNpc = async () => {
    if (busy || !askText.trim() || active.customQuestionsUsed >= 5) return;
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
      const data = (await res.json()) as TwistResponse;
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
    } finally {
      setBusy(false);
    }
  };

  // --- Mode 2: solo_action ---
  if (isAction) {
    const scene = caseData.actionScenes[active.sceneIndex];
    if (!scene) {
      return (
        <div className="mx-auto max-w-2xl space-y-4 rounded-xl border border-amber-500/60 bg-zinc-900 p-6 text-center">
          <h2 className="font-display text-2xl font-bold uppercase">Koniec scenariusza akcji</h2>
          <button type="button" disabled={busy} onClick={() => void submitFinale()} className="min-h-[48px] w-full rounded-lg bg-amber-600 font-bold text-zinc-950">
            {busy ? 'Podliczanie…' : 'Pokaż raport finałowy'}
          </button>
        </div>
      );
    }
    return (
      <div className={`mx-auto max-w-3xl space-y-4 pb-16 ${shaking ? 'animate-[screenShake_0.35s_ease-in-out]' : ''}`}>
        <div className="overflow-hidden rounded-lg border border-zinc-800"><ThemeArtwork slug={settings.theme} className="h-28 w-full" /></div>
        <TensionMeter value={tension} />
        <h1 className="font-display text-2xl font-bold uppercase">{scene.title}</h1>
        <Teleprompter headline={`SCENA ${active.sceneIndex + 1}/${caseData.actionScenes.length}`} text={scene.narration} subtitlesOnly={settings.subtitlesOnly} sfxEnabled={settings.sfxEnabled} onReplay={() => audioEngine.speak(scene.narration, settings.subtitlesOnly)} />
        <div className="grid gap-2.5">
          {scene.choices.map((ch) => (
            <button
              key={ch.id}
              type="button"
              onClick={() => {
                const nextTension = Math.max(0, Math.min(100, tension + (ch.tensionDelta ?? 8)));
                const nextIdx = active.sceneIndex + 1;
                if (nextIdx >= caseData.actionScenes.length) {
                  void submitFinale({ actionScore: active.actionScore + ch.scoreDelta, nerves: Math.max(0, Math.min(100, active.nerves + ch.nervesDelta)), suspicion: Math.max(0, Math.min(100, active.suspicion + ch.suspicionDelta)) });
                } else {
                  onUpdate({
                    ...active,
                    sceneIndex: nextIdx,
                    tension: nextTension,
                    nerves: Math.max(0, Math.min(100, active.nerves + ch.nervesDelta)),
                    suspicion: Math.max(0, Math.min(100, active.suspicion + ch.suspicionDelta)),
                    actionScore: active.actionScore + ch.scoreDelta,
                    actionLog: [`${scene.title} [${ch.id}]: ${ch.consequence}`, ...active.actionLog],
                  });
                }
              }}
              className="rounded-lg border border-zinc-800 bg-zinc-900 p-4 text-left hover:border-amber-500"
            >
              <span className="font-mono text-xs font-bold text-amber-400">{ch.id}. </span>
              <span className="text-sm font-semibold text-zinc-100">{ch.label}</span>
            </button>
          ))}
        </div>
        <button type="button" onClick={onExit} className="rounded border border-zinc-800 px-4 py-2 font-mono text-xs text-zinc-400">Wróć</button>
      </div>
    );
  }

  // --- Mode 3: solo_interrogate ---
  if (isInterrogate) {
    const item = caseData.interrogationRounds[active.interrogationIndex];
    if (!item) {
      return (
        <div className="mx-auto max-w-xl space-y-4 rounded-xl border border-amber-500/60 bg-zinc-900 p-6 text-center">
          <h2 className="font-display text-2xl font-bold uppercase">Przesłuchanie zamknięte</h2>
          <button type="button" disabled={busy} onClick={() => void submitFinale()} className="min-h-[48px] w-full rounded-lg bg-amber-600 font-bold text-zinc-950">Pokaż wynik</button>
        </div>
      );
    }
    return (
      <div className="mx-auto max-w-3xl space-y-4 pb-16">
        <div className="flex items-center justify-between">
          <span className="font-mono text-xs text-amber-400">SERIA {active.interrogationIndex + 1}/{caseData.interrogationRounds.length}</span>
          <span className="flex items-center gap-1 font-mono text-sm font-bold text-amber-400"><Timer className="h-4 w-4" />{interroTimer}s</span>
        </div>
        <div className="rounded-lg border border-amber-500/60 bg-zinc-900 p-4 text-sm font-semibold text-zinc-100">{item.evidenceHint}</div>
        <div className="grid gap-2.5">
          {item.statements.map((st, idx) => (
            <button
              key={idx}
              type="button"
              onClick={() => {
                const nextChoices = [...active.interrogationChoices, idx];
                const nextIdx = active.interrogationIndex + 1;
                if (nextIdx >= caseData.interrogationRounds.length) void submitFinale({ interrogationChoices: nextChoices });
                else onUpdate({ ...active, interrogationIndex: nextIdx, interrogationChoices: nextChoices });
              }}
              className="rounded-lg border border-zinc-800 bg-zinc-900 p-4 text-left text-sm text-zinc-100 hover:border-amber-500"
            >
              <span className="mr-2 font-mono text-amber-400">#{idx + 1}</span>{st}
            </button>
          ))}
        </div>
        <button type="button" onClick={onExit} className="rounded border border-zinc-800 px-4 py-2 font-mono text-xs text-zinc-400">Wróć</button>
      </div>
    );
  }

  // --- Mode 1: solo_noir ---
  return (
    <div className={`mx-auto max-w-5xl space-y-4 pb-20 ${shaking ? 'animate-[screenShake_0.35s_ease-in-out]' : ''}`}>
      <StingerOverlay label={stinger?.label ?? null} subtext={stinger?.sub} onDismiss={() => setStinger(null)} />

      <div className="relative overflow-hidden rounded-xl border border-zinc-800">
        <ThemeArtwork slug={settings.theme} className="h-36 w-full sm:h-44" />
        <div className="absolute inset-x-0 bottom-0 flex flex-wrap items-end justify-between gap-2 p-3.5">
          <div>
            <div className="flex items-center gap-2">
              <span className="font-mono text-[10px] uppercase text-amber-400">{caseData.settingLabel}</span>
              {caseData.fallbackUsed && <StampBadge label="OFFLINE" tone="muted" />}
            </div>
            <h1 className="font-display text-2xl font-bold uppercase text-zinc-100 sm:text-3xl">{caseData.title}</h1>
          </div>
          <span className="inline-flex items-center gap-1 rounded border border-amber-500/70 bg-zinc-950/90 px-2.5 py-1 font-mono text-[11px] font-bold text-amber-400">
            <Search className="h-3.5 w-3.5" /> {active.lupyLeft}/3
          </span>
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

      <div className="flex flex-wrap gap-2">
        <button type="button" disabled={busy} onClick={() => void triggerTwist(false)} className="inline-flex min-h-[42px] items-center gap-1.5 rounded border border-red-700/70 bg-red-950/40 px-3 font-mono text-[11px] font-bold uppercase text-red-300 disabled:opacity-50">
          <ShieldAlert className="h-4 w-4" /> Zwrot ({active.twistHistory.length}/{settings.rounds})
        </button>
        {settings.mechanics.hotSeat && caseData.hotSeatQuestions.length > 0 && (
          <button type="button" onClick={() => { setHotSeatLeft(20); audioEngine.playSfx('gong', settings.sfxEnabled); }} className="inline-flex min-h-[42px] items-center gap-1.5 rounded border border-zinc-700 bg-zinc-900 px-3 font-mono text-[11px] text-amber-400">
            <Flame className="h-4 w-4" /> {hotSeatLeft > 0 ? `${hotSeatLeft}s` : 'Gorące krzesło'}
          </button>
        )}
        <button type="button" onClick={onExit} className="ml-auto rounded border border-zinc-800 px-3 py-2 font-mono text-[11px] text-zinc-400">Menu</button>
      </div>

      {hotSeatLeft > 0 && (
        <div className="rounded-lg border border-amber-500 bg-zinc-900 p-3">
          <p className="font-mono text-[10px] text-amber-400">REFLEKTOR · {hotSeatLeft}s</p>
          <p className="mt-1 font-display text-lg text-zinc-100">{caseData.hotSeatQuestions[active.twistHistory.length % caseData.hotSeatQuestions.length]}</p>
        </div>
      )}

      <div className="grid grid-cols-4 overflow-hidden rounded-lg border border-zinc-800 bg-zinc-950 text-[10px] font-bold uppercase tracking-wider">
        {([['akta', 'Dowody'], ['podejrzani', 'Świadkowie'], ['notatka', 'Notatki'], ['werdykt', 'Werdykt']] as const).map(([id, label]) => (
          <button key={id} type="button" onClick={() => setTab(id)} className={`min-h-[44px] font-mono ${tab === id ? 'bg-amber-600 text-zinc-950' : 'text-zinc-400'}`}>
            {label}
          </button>
        ))}
      </div>

      {tab === 'akta' && (
        <div className="grid gap-3 sm:grid-cols-2">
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
        <div className="space-y-4">
          <div className="grid gap-3 sm:grid-cols-2">
            {caseData.suspects.map((npc) => (
              <div key={npc.id} className="flex gap-3 rounded-lg border border-zinc-800 bg-zinc-900/90 p-3.5">
                <NpcPortrait suspect={npc} state={active.npcStates[npc.id] ?? 'calm'} />
                <div className="min-w-0 flex-1 space-y-1">
                  <h3 className="font-display text-lg font-bold uppercase text-zinc-100">{npc.name}</h3>
                  <p className="font-mono text-[10px] text-amber-400">{npc.role}</p>
                  <p className="text-xs text-zinc-300"><strong className="text-zinc-100">Alibi:</strong> {npc.alibi}</p>
                  <p className="text-xs italic text-zinc-400">„{npc.testimony}”</p>
                </div>
              </div>
            ))}
          </div>

          {/* CONFRONTATION: PRZYCIŚNIJ NPC */}
          <div className="space-y-2.5 rounded-xl border border-red-800/70 bg-red-950/20 p-4">
            <div className="flex items-center justify-between">
              <h3 className="flex items-center gap-1.5 font-mono text-xs font-bold uppercase text-red-400">
                <Swords className="h-4 w-4" /> PRZYCIŚNIJ NPC (Konfrontacja)
              </h3>
              <span className="font-mono text-[10px] text-zinc-400">
                Pudła: {active.confrontMistakes}{settings.hardcoreLimit ? '/2' : ''} · Bonus: +{active.confrontBonus}
              </span>
            </div>
            <div className="grid gap-2 sm:grid-cols-2">
              <select value={askNpcId} onChange={(e) => setAskNpcId(e.target.value)} className="min-h-[42px] rounded border border-zinc-700 bg-zinc-950 px-2.5 text-xs text-zinc-100">
                {caseData.suspects.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
              </select>
              <select value={confrontEvId} onChange={(e) => setConfrontEvId(e.target.value)} className="min-h-[42px] rounded border border-zinc-700 bg-zinc-950 px-2.5 text-xs text-zinc-100">
                {caseData.evidence.filter((e) => !active.burnedEvidenceIds.includes(e.id)).map((e) => (
                  <option key={e.id} value={e.id}>{e.title}</option>
                ))}
              </select>
            </div>
            <button type="button" disabled={busy} onClick={() => void confrontNpc()} className="min-h-[44px] w-full rounded bg-red-700 font-display text-base font-bold uppercase tracking-wider text-zinc-100 hover:bg-red-600 disabled:opacity-50">
              UDERZ DOWODEM W ALIBI
            </button>
            {confrontNote && <p className="rounded border border-zinc-800 bg-zinc-950 p-2.5 text-xs text-zinc-200">{confrontNote}</p>}
          </div>

          {/* Max 5 custom questions */}
          <div className="space-y-2 rounded-xl border border-zinc-800 bg-zinc-900 p-4">
            <div className="flex items-center justify-between font-mono text-[10px] uppercase text-amber-400">
              <span>Własne pytanie do świadka</span>
              <span>{active.customQuestionsUsed}/5</span>
            </div>
            <div className="flex gap-2">
              <input value={askText} onChange={(e) => setAskText(e.target.value.slice(0, 140))} placeholder="Np. Gdzie byłeś o 21:10?" className="min-h-[42px] flex-1 rounded border border-zinc-700 bg-zinc-950 px-3 text-xs text-zinc-100" />
              <button type="button" disabled={busy || !askText.trim() || active.customQuestionsUsed >= 5} onClick={() => void askDynamicNpc()} className="flex items-center gap-1 rounded bg-amber-600 px-3 text-xs font-bold text-zinc-950 disabled:opacity-40">
                <Send className="h-3.5 w-3.5" />
              </button>
            </div>
            {active.dynamicAnswers.map((qa, i) => (
              <div key={i} className="border-t border-zinc-800 pt-2 text-xs">
                <span className="font-mono text-amber-400">{qa.npcName}: </span>
                <span className="text-zinc-200">{qa.answer}</span>
              </div>
            ))}
          </div>
        </div>
      )}

      {tab === 'notatka' && (
        <div className="space-y-3 rounded-xl border border-zinc-800 bg-zinc-900 p-4">
          <textarea value={active.notes} onChange={(e) => onUpdate({ ...active, notes: e.target.value })} rows={5} placeholder="Notuj godziny i sprzeczności…" className="w-full rounded border border-zinc-700 bg-zinc-950 p-3 text-sm text-zinc-100" />
          {active.twistHistory.map((tw, i) => (
            <div key={i} className="rounded border border-zinc-800 bg-zinc-950 p-3 text-xs">
              <div className="font-mono font-bold text-red-400">{tw.stamp} · {tw.headline}</div>
              <p className="mt-1 text-zinc-300">{tw.narration}</p>
            </div>
          ))}
        </div>
      )}

      {tab === 'werdykt' && (
        <div className="space-y-4 rounded-xl border border-amber-500/60 bg-zinc-900 p-4">
          <h2 className="font-display text-2xl font-bold uppercase">Wydaj werdykt</h2>
          <div className="grid gap-3 sm:grid-cols-3">
            <select value={culpritId} onChange={(e) => setCulpritId(e.target.value)} className="min-h-[44px] rounded border border-zinc-700 bg-zinc-950 px-3 text-xs">
              {caseData.suspects.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
            </select>
            <select value={motive} onChange={(e) => setMotive(e.target.value)} className="min-h-[44px] rounded border border-zinc-700 bg-zinc-950 px-3 text-xs">
              {caseData.motiveOptions.map((o) => <option key={o} value={o}>{o}</option>)}
            </select>
            <select value={method} onChange={(e) => setMethod(e.target.value)} className="min-h-[44px] rounded border border-zinc-700 bg-zinc-950 px-3 text-xs">
              {caseData.methodOptions.map((o) => <option key={o} value={o}>{o}</option>)}
            </select>
          </div>
          <button type="button" disabled={busy} onClick={() => void submitFinale()} className="min-h-[50px] w-full rounded-lg bg-red-700 font-display text-lg font-bold uppercase tracking-widest text-zinc-100 hover:bg-red-600 disabled:opacity-50">
            {busy ? 'Pieczętowanie akt…' : 'ZAMKNIJ SPRAWĘ'}
          </button>
        </div>
      )}
    </div>
  );
}
