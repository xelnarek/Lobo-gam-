'use client';

import { useEffect, useRef, useState } from 'react';
import { audioEngine } from '@/src/lib/audio';
import type { SoloActiveState } from '@/src/types/game';

interface UseSoloTimersOptions {
  onRoundExpired?: () => void;
  onInterroExpired?: () => void;
}

export function useSoloTimers(
  active: SoloActiveState,
  tension: number,
  options?: UseSoloTimersOptions
) {
  const { caseData, settings } = active;
  const [autoplayBlocked, setAutoplayBlocked] = useState(false);
  const [interroTimer, setInterroTimer] = useState(25);
  const [hotSeatLeft, setHotSeatLeft] = useState(0);
  const [roundSecondsLeft, setRoundSecondsLeft] = useState<number>(
    settings.roundMinutes > 0 ? settings.roundMinutes * 60 : 0
  );

  const onRoundExpiredRef = useRef(options?.onRoundExpired);
  const onInterroExpiredRef = useRef(options?.onInterroExpired);
  const roundFiredForRef = useRef<number | null>(null);
  const interroFiredForRef = useRef<number | null>(null);

  useEffect(() => {
    onRoundExpiredRef.current = options?.onRoundExpired;
  }, [options?.onRoundExpired]);

  useEffect(() => {
    onInterroExpiredRef.current = options?.onInterroExpired;
  }, [options?.onInterroExpired]);

  useEffect(() => {
    if (settings.subtitlesOnly || !caseData.narration) return;
    audioEngine.speak(
      caseData.narration,
      settings.subtitlesOnly,
      () => setAutoplayBlocked(true),
      settings.speechRate,
      settings.narrator
    );
    // Narrator/rate changes intentionally replay the current case narration.
  }, [caseData.caseId, settings.narrator, settings.speechRate]);

  useEffect(() => {
    audioEngine.updateTensionHeartbeat(tension, settings.sfxEnabled && tension >= 68);
    return () => audioEngine.stopHeartbeatPulse();
  }, [tension, settings.sfxEnabled]);

  useEffect(() => {
    if (settings.mode !== 'solo_interrogate') return;
    interroFiredForRef.current = null;
    queueMicrotask(() => setInterroTimer(25));
  }, [settings.mode, active.interrogationIndex]);

  useEffect(() => {
    if (settings.mode !== 'solo_interrogate' || active.activeEvent) return;
    const id = window.setInterval(() => setInterroTimer((t) => (t <= 1 ? 0 : t - 1)), 1000);
    return () => window.clearInterval(id);
  }, [settings.mode, Boolean(active.activeEvent)]);

  useEffect(() => {
    if (settings.mode !== 'solo_interrogate' || active.activeEvent) return;
    if (interroTimer === 0 && interroFiredForRef.current !== active.interrogationIndex) {
      interroFiredForRef.current = active.interrogationIndex;
      onInterroExpiredRef.current?.();
    }
  }, [settings.mode, interroTimer, active.interrogationIndex, Boolean(active.activeEvent)]);

  useEffect(() => {
    if (hotSeatLeft <= 0) return;
    const id = window.setInterval(() => setHotSeatLeft((s) => (s <= 1 ? 0 : s - 1)), 1000);
    return () => window.clearInterval(id);
  }, [hotSeatLeft]);

  useEffect(() => {
    if (settings.roundMinutes <= 0 || settings.mode !== 'solo_noir') return;
    roundFiredForRef.current = null;
    queueMicrotask(() => setRoundSecondsLeft(settings.roundMinutes * 60));
  }, [settings.roundMinutes, settings.mode, active.round]);

  useEffect(() => {
    if (settings.roundMinutes <= 0 || settings.mode !== 'solo_noir' || active.activeEvent) return;
    const id = window.setInterval(() => {
      setRoundSecondsLeft((s) => (s <= 1 ? 0 : s - 1));
    }, 1000);
    return () => window.clearInterval(id);
  }, [settings.roundMinutes, settings.mode, Boolean(active.activeEvent)]);

  useEffect(() => {
    if (settings.roundMinutes <= 0 || settings.mode !== 'solo_noir' || active.activeEvent) return;
    if (roundSecondsLeft === 0 && roundFiredForRef.current !== active.round) {
      roundFiredForRef.current = active.round;
      onRoundExpiredRef.current?.();
    }
  }, [settings.roundMinutes, settings.mode, roundSecondsLeft, active.round, Boolean(active.activeEvent)]);

  return {
    autoplayBlocked,
    setAutoplayBlocked,
    interroTimer,
    hotSeatLeft,
    setHotSeatLeft,
    roundSecondsLeft,
  };
}
