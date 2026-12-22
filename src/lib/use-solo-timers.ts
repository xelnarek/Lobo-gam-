'use client';

import { useEffect, useState } from 'react';
import { audioEngine } from '@/src/lib/audio';
import type { SoloActiveState } from '@/src/types/game';

export function useSoloTimers(active: SoloActiveState, tension: number) {
  const { caseData, settings } = active;
  const [autoplayBlocked, setAutoplayBlocked] = useState(false);
  const [interroTimer, setInterroTimer] = useState(25);
  const [hotSeatLeft, setHotSeatLeft] = useState(0);
  const [roundSecondsLeft, setRoundSecondsLeft] = useState<number>(
    settings.roundMinutes > 0 ? settings.roundMinutes * 60 : 0
  );

  useEffect(() => {
    if (settings.subtitlesOnly || !caseData.narration) return;
    audioEngine.speak(
      caseData.narration,
      settings.subtitlesOnly,
      () => setAutoplayBlocked(true),
      settings.speechRate
    );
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

  return {
    autoplayBlocked,
    setAutoplayBlocked,
    interroTimer,
    hotSeatLeft,
    setHotSeatLeft,
    roundSecondsLeft,
  };
}
