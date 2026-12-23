'use client';

import { useEffect, useRef, useState } from 'react';
import { BookOpen, EyeOff, Fingerprint, Plus, RotateCcw, ShieldAlert, Trash2, Users } from 'lucide-react';
import {
  type FinaleResponse,
  type GameSettings,
  type PassPlayActiveState,
} from '@/src/types/game';
import { audioEngine } from '@/src/lib/audio';
import { getIntensityMeta, getThemeMeta } from '@/src/lib/constants';
import { buildPassPlaySession } from '@/src/lib/pass-play';
import { generateFinalePosterPng } from '@/src/lib/poster';
import { scorePassPlayVotes } from '@/src/lib/scoring';
import { savePassPlay } from '@/src/lib/storage';
import { StingerOverlay } from './StingerOverlay';
import { TensionMeter } from './TensionMeter';
import { ThemeArtwork } from './ThemeArtwork';

interface PassPlayViewProps {
  settings: GameSettings;
  initialSession?: PassPlayActiveState | null;
  onExit: () => void;
}

export function PassPlayView({ settings, initialSession, onExit }: PassPlayViewProps) {
  const [session, setSession] = useState<PassPlayActiveState | null>(initialSession ?? null);
  const [nickDraft, setNickDraft] = useState('');
  const [nicks, setNicks] = useState<string[]>(['Gracz 1', 'Gracz 2', 'Gracz 3']);
  const [curtainOpen, setCurtainOpen] = useState(true);
  const [holding, setHolding] = useState(false);
  const [holdProgress, setHoldProgress] = useState(0);
  const [revealed, setRevealed] = useState(false);
  const [stinger, setStinger] = useState<string | null>(null);
  const [posterUrl, setPosterUrl] = useState<string | null>(null);
  const [notice, setNotice] = useState('');
  const holdRafRef = useRef<number | null>(null);
  const holdStartRef = useRef<number>(0);

  // Instant curtain lock on tab switch / app blur
  useEffect(() => {
    const lock = () => {
      if (holdRafRef.current !== null) cancelAnimationFrame(holdRafRef.current);
      setHolding(false);
      setHoldProgress(0);
      setRevealed(false);
      setCurtainOpen(true);
    };
    const onVis = () => {
      if (document.visibilityState === 'hidden') lock();
    };
    document.addEventListener('visibilitychange', onVis);
    window.addEventListener('blur', lock);
    return () => {
      document.removeEventListener('visibilitychange', onVis);
      window.removeEventListener('blur', lock);
    };
  }, []);

  // Guard hardware/browser back gesture during active Pass & Play session
  useEffect(() => {
    if (!session) return;
    window.history.pushState({ loboPassPlay: true }, '');
    const onPop = () => {
      setNotice('Użyj przycisku wyjścia, aby bezpiecznie przerwać rozgrywkę.');
      window.history.pushState({ loboPassPlay: true }, '');
    };
    window.addEventListener('popstate', onPop);
    return () => window.removeEventListener('popstate', onPop);
  }, [session]);

  useEffect(() => {
    let cancelled = false;
    const result = savePassPlay(session);
    if (session && !result.ok) {
      queueMicrotask(() => {
        if (cancelled) return;
        setNotice(
          result.quotaExceeded
            ? 'Pamięć przeglądarki jest pełna — bieżący postęp nie został zapisany. Zwolnij miejsce lub wyeksportuj archiwum.'
            : 'Przeglądarka zablokowała zapis postępu tej partii.'
        );
      });
    }
    return () => {
      cancelled = true;
    };
  }, [session]);

  useEffect(() => {
    return () => {
      if (posterUrl) URL.revokeObjectURL(posterUrl);
      if (holdRafRef.current !== null) cancelAnimationFrame(holdRafRef.current);
    };
  }, [posterUrl]);

  const startHold = () => {
    setHolding(true);
    setHoldProgress(0);
    holdStartRef.current = performance.now();
    if (holdRafRef.current !== null) cancelAnimationFrame(holdRafRef.current);
    const tick = (now: number) => {
      const pct = Math.min(1, (now - holdStartRef.current) / 350);
      setHoldProgress(pct);
      if (pct >= 1) {
        setRevealed(true);
        audioEngine.playSfx('click', settings.sfxEnabled);
        holdRafRef.current = null;
        return;
      }
      holdRafRef.current = requestAnimationFrame(tick);
    };
    holdRafRef.current = requestAnimationFrame(tick);
  };

  const endHold = () => {
    if (holdRafRef.current !== null) cancelAnimationFrame(holdRafRef.current);
    holdRafRef.current = null;
    setHolding(false);
    setHoldProgress(0);
    setRevealed(false);
  };

  const addNick = () => {
    const clean = nickDraft.trim();
    if (!clean || nicks.length >= 8) return;
    if (nicks.some((nick) => nick.toLocaleLowerCase() === clean.toLocaleLowerCase())) {
      setNotice('Każdy gracz musi mieć inny nick.');
      return;
    }
    setNicks((prev) => [...prev, clean.slice(0, 18)]);
    setNickDraft('');
    setNotice('');
  };

  const startGame = () => {
    const clean = nicks.map((n) => n.trim()).filter(Boolean);
    if (clean.length < 3) {
      setNotice('Dodaj minimum 3 różnych graczy.');
      return;
    }
    const created = buildPassPlaySession(settings, clean);
    setSession(created);
    setCurtainOpen(true);
    setRevealed(false);
    setNotice('');
    audioEngine.playSfx('stampSlam', settings.sfxEnabled);
    setStinger('WERDYKT');
    setTimeout(() => setStinger(null), 900);
  };

  const finishPlayerDeal = () => {
    if (!session) return;
    endHold();
    const nextIdx = session.currentIndex + 1;
    if (nextIdx >= session.players.length) {
      setSession({ ...session, stage: 'play', currentIndex: 0 });
    } else {
      setSession({ ...session, currentIndex: nextIdx });
    }
    setCurtainOpen(true);
  };

  const triggerNextTwist = () => {
    if (!session || session.activeTwistIndex >= Math.min(2, session.twists.length - 1)) return;
    const nextIdx = session.activeTwistIndex + 1;
    const actNumber = nextIdx + 1;
    const beat = session.twists[nextIdx];
    const revealed = new Set(session.revealedEvidenceIds ?? []);
    const evidence = session.publicEvidence ?? [];
    const nextEvidence =
      evidence.find((item) => item.unlockRound <= actNumber && !revealed.has(item.id)) ??
      evidence.find((item) => !revealed.has(item.id));
    if (nextEvidence) revealed.add(nextEvidence.id);

    audioEngine.playSfx('twistDrop', settings.sfxEnabled);
    setStinger(beat?.stamp || 'AMBUSH');
    setTimeout(() => setStinger(null), 1000);
    setSession({
      ...session,
      activeTwistIndex: nextIdx,
      revealedEvidenceIds: [...revealed],
      tension: Math.min(100, session.tension + (beat?.tensionDelta ?? 15)),
    });
  };

  const castVote = (targetId: string) => {
    if (!session) return;
    const updatedPlayers = session.players.map((p, i) =>
      i === session.currentIndex ? { ...p, voteTarget: targetId } : p
    );
    const nextIdx = session.currentIndex + 1;
    if (nextIdx >= session.players.length) {
      const scored = scorePassPlayVotes(updatedPlayers, session.culpritId);
      const finale: FinaleResponse = {
        gameId: session.gameId,
        caseTitle: session.caseTitle,
        won: scored.culpritCaught,
        voteTied: scored.isTie,
        score: scored.culpritCaught ? 180 : scored.isTie ? 90 : 60,
        maxScore: 220,
        rankTitle: scored.isTie ? 'Mistrz Półprawdy' : scored.culpritCaught ? 'Komisarz Bez Litości' : 'Duch Bez Odcisków',
        culpritName: session.culpritName,
        motive: session.motive,
        method: session.method,
        contradiction: session.contradiction || 'Sprzeczność wyszła podczas przesłuchania przy stole.',
        falseLeadReveal: session.falseLeadReveal || '',
        timelineBullets: session.timeline || [],
        truthSummary: session.truthSummary,
        epilogueNarration: scored.isTie
          ? `REMIS. Stół nie wskazał jednego podejrzanego. Sabotażystą był ${session.culpritName}.`
          : scored.culpritCaught
            ? `Ekipa trafiła! Sabotażysta: ${session.culpritName}.`
            : `Sabotażysta przechytrzył ekipę. To był ${session.culpritName}!`,
        penaltySuggestion: session.penaltySuggestion,
        chronicleText: `${session.caseTitle} — ${scored.isTie ? 'remis w głosowaniu' : scored.culpritCaught ? 'sabotażysta wykryty' : 'sabotażysta uniknął wykrycia'}: ${session.culpritName}.`,
        breakdown: scored.awards.map((a) => ({ label: `${a.nick} (${a.votes} gł.)`, points: a.points })),
        awards: scored.awards,
        interrogationFeedback: [],
        intensity: session.settings.intensity,
        fallbackUsed: true,
      };
      audioEngine.playSfx('stampSlam', settings.sfxEnabled);
      setStinger('WERDYKT');
      setTimeout(() => setStinger(null), 1000);
      setSession({ ...session, players: updatedPlayers, stage: 'finale', finale });
    } else {
      setSession({ ...session, players: updatedPlayers, currentIndex: nextIdx });
      setCurtainOpen(true);
    }
  };

  const makePoster = async () => {
    if (!session?.finale) return;
    try {
      const blob = await generateFinalePosterPng(session.finale, session.settings.theme);
      if (posterUrl) URL.revokeObjectURL(posterUrl);
      setPosterUrl(URL.createObjectURL(blob));
    } catch {
      setNotice('Nie udało się wygenerować plakatu PNG.');
    }
  };

  const theme = getThemeMeta(session?.settings.theme ?? settings.theme);
  const intensity = getIntensityMeta(session?.settings.intensity ?? settings.intensity);

  // Setup screen
  if (!session) {
    return (
      <div className="pass-play-shell mx-auto flex min-h-[100dvh] w-full max-w-3xl flex-col bg-zinc-950/95 px-4 pb-8 pt-4 text-zinc-100">
        <div className="flex items-center justify-between border-b border-zinc-800 pb-3">
          <div className="flex items-center gap-2">
            <Users className="h-5 w-5 text-amber-500" />
            <h1 className="font-display text-xl font-bold uppercase tracking-wider">Pass & Play</h1>
          </div>
          <button
            type="button"
            onClick={onExit}
            className="rounded border border-zinc-800 bg-zinc-900 px-3 py-1.5 font-mono text-xs text-zinc-300"
          >
            WRÓĆ
          </button>
        </div>

        <p className="mt-3 max-w-2xl text-sm leading-relaxed text-zinc-400">
          Jeden telefon, 3–8 osób, bez kont i internetu. Jedna osoba jest sabotażystą; pozostali wcielają się w świadków z różnymi informacjami. Sprawa rozwija się w trzech aktach, a na końcu każdy oddaje tajny głos.
        </p>

        <div className="mt-4 overflow-hidden rounded-lg border border-zinc-800">
          <ThemeArtwork slug={settings.theme} className="h-28 w-full" />
          <div className="flex items-center justify-between bg-zinc-900 px-3 py-2 font-mono text-[11px]">
            <span className="text-amber-400">{theme.label}</span>
            <span className="text-red-400">
              {intensity.level}/4 · {intensity.label}
            </span>
          </div>
        </div>

        <div className="mt-4 grid gap-2 rounded-xl border border-amber-900/50 bg-amber-950/20 p-3 sm:grid-cols-3">
          <div>
            <p className="font-mono text-[10px] font-bold uppercase tracking-wider text-amber-400">01 · Rozdanie</p>
            <p className="mt-1 text-xs leading-relaxed text-zinc-400">Każdy dostaje prywatną postać, sekret i własny ślad. Ekran zasłania kartę po puszczeniu palca.</p>
          </div>
          <div>
            <p className="font-mono text-[10px] font-bold uppercase tracking-wider text-amber-400">02 · Dochodzenie</p>
            <p className="mt-1 text-xs leading-relaxed text-zinc-400">Rozmawiacie, porównujecie wersje i otwieracie kolejne akta. Dowody pojawiają się stopniowo.</p>
          </div>
          <div>
            <p className="font-mono text-[10px] font-bold uppercase tracking-wider text-amber-400">03 · Werdykt</p>
            <p className="mt-1 text-xs leading-relaxed text-zinc-400">Każdy wskazuje gracza albo wstrzymuje głos. Remis oznacza nierozstrzygniętą sprawę. Minimum 3 osoby pozwalają na sensowne głosowanie.</p>
          </div>
        </div>

        <div className="mt-4 flex gap-2">
          <input
            value={nickDraft}
            onChange={(e) => setNickDraft(e.target.value)}
            onKeyDown={(e) => e.key === 'Enter' && addNick()}
            placeholder="Imię / nick gracza..."
            maxLength={18}
            className="flex-1 rounded-lg border border-zinc-800 bg-zinc-900 px-3 py-2.5 text-sm text-zinc-100 outline-none focus:border-amber-500"
          />
          <button
            type="button"
            onClick={addNick}
            disabled={nicks.length >= 8}
            className="rounded-lg border border-amber-500/60 bg-amber-600/20 px-3 py-2.5 text-amber-400 disabled:opacity-40"
          >
            <Plus className="h-5 w-5" />
          </button>
        </div>

        <div className="mt-3 flex flex-col gap-2">
          {nicks.map((n, i) => (
            <div key={`${n}-${i}`} className="flex items-center justify-between rounded-lg border border-zinc-800 bg-zinc-900/90 px-3 py-2">
              <span className="font-mono text-xs text-zinc-200">
                #{i + 1} · {n}
              </span>
              {nicks.length > 2 && (
                <button
                  type="button"
                  onClick={() => setNicks((prev) => prev.filter((_, idx) => idx !== i))}
                  className="text-zinc-500 hover:text-red-400"
                >
                  <Trash2 className="h-4 w-4" />
                </button>
              )}
            </div>
          ))}
        </div>

        {notice && <p className="mt-3 font-mono text-xs text-red-400">{notice}</p>}

        <button
          type="button"
          onClick={startGame}
          className="mt-auto w-full rounded-lg bg-amber-600 py-3.5 font-display text-lg font-bold uppercase tracking-widest text-zinc-950 transition hover:bg-amber-500"
        >
          ROZDAJ TAJNE AKTA ({nicks.length})
        </button>
      </div>
    );
  }

  const currentPlayer = session.players[session.currentIndex];
  const activeTwist = session.activeTwistIndex >= 0 ? session.twists[session.activeTwistIndex] : null;
  const visibleEvidence = (session.publicEvidence ?? []).filter((item) =>
    (session.revealedEvidenceIds ?? []).includes(item.id)
  );
  const actLabels = ['AKT I · PIERWSZA WERSJA', 'AKT II · SPRZECZNOŚCI', 'AKT III · MOTYW I METODA'];
  const currentActLabel = actLabels[Math.max(0, Math.min(2, session.activeTwistIndex))];
  const canAdvanceAct = session.activeTwistIndex < Math.min(2, session.twists.length - 1);

  return (
    <div className="pass-play-shell mx-auto flex min-h-[100dvh] w-full max-w-3xl flex-col bg-zinc-950/95 px-4 pb-8 pt-4 text-zinc-100">
      <StingerOverlay label={stinger} onDismiss={() => setStinger(null)} />

      <div className="mb-3 flex items-center justify-between border-b border-zinc-800 pb-2.5">
        <div className="min-w-0">
          <p className="truncate font-display text-base font-bold uppercase text-amber-400">{session.caseTitle}</p>
          <p className="font-mono text-[10px] uppercase tracking-wider text-zinc-500">
            PASS & PLAY · {session.players.length} GRACZY
          </p>
        </div>
        <button
          type="button"
          onClick={() => {
            savePassPlay(null);
            setSession(null);
            onExit();
          }}
          className="rounded border border-zinc-800 bg-zinc-900 px-2.5 py-1 font-mono text-[10px] text-zinc-400"
        >
          WYJDŹ
        </button>
      </div>

      {notice && <p className="mb-2 rounded border border-red-900/60 bg-red-950/40 px-3 py-1.5 font-mono text-[11px] text-red-300">{notice}</p>}

      {/* DEAL OR VOTE CURTAIN */}
      {(session.stage === 'deal' || session.stage === 'vote') && curtainOpen && (
        <div className="flex flex-1 flex-col items-center justify-center rounded-xl border border-amber-500/40 bg-zinc-900/90 p-6 text-center">
          <EyeOff className="mb-3 h-10 w-10 text-amber-500" />
          <p className="font-mono text-xs uppercase tracking-widest text-zinc-400">
            {session.stage === 'deal' ? 'TAJNE ROZDANIE' : 'TAJNE GŁOSOWANIE'}
          </p>
          <h2 className="mt-2 font-display text-2xl font-bold uppercase text-zinc-100">
            ODDAJ TELEFON → <span className="text-amber-400">{currentPlayer.nick}</span>
          </h2>
          <p className="mt-2 text-xs text-zinc-400">Upewnij się, że nikt nie patrzy w ekran.</p>
          <button
            type="button"
            onClick={() => setCurtainOpen(false)}
            className="mt-6 w-full rounded-lg bg-amber-600 py-3.5 font-display text-lg font-bold uppercase tracking-widest text-zinc-950"
          >
            TO JA — {currentPlayer.nick}
          </button>
        </div>
      )}

      {/* ANTI-PEEK DEAL CARD */}
      {session.stage === 'deal' && !curtainOpen && (
        <div className="flex flex-1 flex-col gap-4">
          <button
            type="button"
            onPointerDown={startHold}
            onPointerUp={endHold}
            onPointerLeave={endHold}
            onPointerCancel={endHold}
            onContextMenu={(e) => e.preventDefault()}
            style={{ WebkitTouchCallout: 'none' }}
            className="flex min-h-[260px] touch-none select-none flex-col items-center justify-center rounded-xl border-2 border-dashed border-amber-500/60 bg-zinc-900 p-5 text-center"
          >
            {!revealed ? (
              <>
                <div className="relative mb-3 flex h-24 w-24 items-center justify-center">
                  <svg viewBox="0 0 88 88" className="absolute inset-0 -rotate-90" aria-hidden="true">
                    <circle cx="44" cy="44" r="38" fill="none" stroke="#27272a" strokeWidth="4" />
                    <circle
                      cx="44"
                      cy="44"
                      r="38"
                      fill="none"
                      stroke="#f59e0b"
                      strokeWidth="4"
                      strokeDasharray={2 * Math.PI * 38}
                      strokeDashoffset={2 * Math.PI * 38 * (1 - holdProgress)}
                    />
                  </svg>
                  <Fingerprint className={`h-11 w-11 transition-colors ${holding ? 'text-amber-400' : 'text-zinc-500'}`} />
                </div>
                <p className="font-display text-xl font-bold uppercase tracking-wider text-amber-400">
                  {holding ? 'ODPIECZĘTOWUJĘ…' : 'PRZYTRZYMAJ ABY PODEJRZEĆ'}
                </p>
                <p className="mt-1 font-mono-dossier text-[11px] text-zinc-500">
                  Puść palec, żeby natychmiast zakryć akta.
                </p>
              </>
            ) : (
              <div className="w-full text-left">
                <span className={`inline-block rounded px-2 py-0.5 font-mono text-[10px] font-bold uppercase ${currentPlayer.isCulprit ? 'bg-red-950 text-red-400 border border-red-700' : 'bg-amber-950 text-amber-400 border border-amber-700'}`}>
                  {currentPlayer.roleTitle}
                </span>
                <p className="mt-3 text-sm font-semibold text-zinc-100">{currentPlayer.secret}</p>
                <p className="mt-2 text-xs text-zinc-300">Cel: {currentPlayer.objective}</p>
                {currentPlayer.item && (
                  <p className="mt-2 font-mono text-[11px] text-amber-300">Przedmiot: {currentPlayer.item}</p>
                )}
                {currentPlayer.forbiddenWord && (
                  <p className="mt-1 font-mono text-[11px] text-red-400">
                    Zakazane słowo: „{currentPlayer.forbiddenWord}”
                  </p>
                )}
              </div>
            )}
          </button>

          <button
            type="button"
            onClick={finishPlayerDeal}
            className="mt-auto w-full rounded-lg border border-amber-500/60 bg-zinc-900 py-3 font-display text-base font-bold uppercase tracking-wider text-amber-400"
          >
            ZAKRYJ I PRZEKAŻ DALEJ
          </button>
        </div>
      )}

      {/* DISCUSSION */}
      {session.stage === 'play' && (
        <div className="flex flex-1 flex-col gap-3">
          <TensionMeter value={session.tension} />
          <div className="rounded-xl border border-amber-700/50 bg-amber-950/15 px-4 py-2.5">
            <div className="flex items-center justify-between gap-3">
              <p className="font-mono text-[10px] font-bold uppercase tracking-[0.16em] text-amber-400">{currentActLabel}</p>
              <p className="font-mono text-[10px] tabular-nums text-zinc-500">{Math.max(1, session.activeTwistIndex + 1)}/{session.twists.length} AKTÓW</p>
            </div>
            <div className="mt-2 grid grid-cols-3 gap-1" aria-hidden="true">
              {session.twists.map((beat, index) => (
                <span key={beat.round} className={index <= session.activeTwistIndex ? 'h-1 rounded-full bg-amber-500' : 'h-1 rounded-full bg-zinc-800'} />
              ))}
            </div>
          </div>
          <div className="rounded-xl border border-zinc-800 bg-zinc-900/90 p-4">
            <p className="font-mono text-[10px] uppercase tracking-widest text-amber-500">{session.settingLabel}</p>
            <p className="mt-1 text-sm font-semibold text-zinc-100">{session.spark}</p>
            <p className="mt-2 text-xs leading-relaxed text-zinc-300">{session.narration}</p>
          </div>

          {visibleEvidence.length > 0 && (
            <section className="rounded-xl border border-emerald-900/60 bg-emerald-950/15 p-3.5">
              <div className="mb-2 flex items-center justify-between gap-2">
                <p className="inline-flex items-center gap-1.5 font-mono text-[10px] font-bold uppercase tracking-wider text-emerald-300">
                  <BookOpen className="h-3.5 w-3.5" /> Dowody dostępne dla stołu
                </p>
                <span className="font-mono text-[10px] text-zinc-500">{visibleEvidence.length}/{session.publicEvidence?.length ?? visibleEvidence.length}</span>
              </div>
              <div className="grid gap-2 sm:grid-cols-2">
                {visibleEvidence.map((item) => (
                  <article key={item.id} className="rounded-lg border border-emerald-900/40 bg-zinc-950/70 p-3">
                    <p className="font-display text-sm font-bold uppercase text-zinc-100">{item.title}</p>
                    <p className="mt-1 text-xs leading-relaxed text-zinc-300">{item.description}</p>
                    {item.foundAt && <p className="mt-1 font-mono text-[9px] uppercase tracking-wider text-zinc-500">Miejsce: {item.foundAt}</p>}
                  </article>
                ))}
              </div>
            </section>
          )}

          {activeTwist && (
            <div className="rounded-xl border border-red-900/70 bg-red-950/30 p-4">
              <div className="flex items-center gap-2 font-mono text-[10px] font-bold uppercase text-red-400">
                <ShieldAlert className="h-4 w-4" />
                {activeTwist.stamp} · {activeTwist.headline}
              </div>
              <p className="mt-1.5 text-xs text-zinc-200">{activeTwist.narration}</p>
              {activeTwist.hotSeatQuestion && (
                <p className="mt-2 font-mono text-[11px] text-amber-300">
                  Gorące krzesło: {activeTwist.hotSeatQuestion}
                </p>
              )}
            </div>
          )}

          <div className="mt-auto flex flex-col gap-2">
            <button
              type="button"
              onClick={triggerNextTwist}
              disabled={!canAdvanceAct}
              className="w-full rounded-lg border border-red-700/70 bg-red-950/50 py-3 font-display text-base font-bold uppercase tracking-wider text-red-300 transition hover:bg-red-950/80 disabled:cursor-not-allowed disabled:opacity-40"
            >
              {canAdvanceAct ? `OTWÓRZ AKT ${session.activeTwistIndex + 2} · UJAWNIJ ŚLAD` : 'WSZYSTKIE TRZY AKTA OTWARTE'}
            </button>
            <button
              type="button"
              onClick={() => {
                setSession({ ...session, stage: 'vote', currentIndex: 0 });
                setCurtainOpen(true);
              }}
              className="w-full rounded-lg bg-amber-600 py-3.5 font-display text-lg font-bold uppercase tracking-widest text-zinc-950"
            >
              PRZEJDŹ DO GŁOSOWANIA
            </button>
          </div>
        </div>
      )}

      {/* VOTE */}
      {session.stage === 'vote' && !curtainOpen && (
        <div className="flex flex-1 flex-col gap-3">
          <p className="font-mono text-xs uppercase tracking-wider text-amber-400">
            {currentPlayer.nick}: kogo oskarżasz?
          </p>
          <div className="flex flex-col gap-2">
            {session.players
              .filter((p) => p.id !== currentPlayer.id)
              .map((p) => (
                <button
                  key={p.id}
                  type="button"
                  onClick={() => castVote(p.id)}
                  className="rounded-lg border border-zinc-800 bg-zinc-900 px-4 py-3 text-left font-display text-lg font-bold uppercase text-zinc-100 hover:border-amber-500 hover:text-amber-400"
                >
                  {p.nick}
                </button>
              ))}
          </div>
          <button
            type="button"
            onClick={() => castVote('')}
            className="mt-auto w-full rounded-lg border border-zinc-700 bg-zinc-900 py-3 font-mono text-xs font-bold uppercase tracking-wider text-zinc-300 transition hover:border-amber-500 hover:text-amber-300"
          >
            WSTRZYMUJĘ SIĘ OD GŁOSU
          </button>
          <p className="text-center font-mono text-[10px] text-zinc-500">Puste głosy nie liczą się do werdyktu. Pozwala to rozstrzygnąć partię także przy dwóch osobach.</p>
        </div>
      )}

      {/* FINALE */}
      {session.stage === 'finale' && session.finale && (
        <div className="flex flex-1 flex-col gap-3">
          <div className="rounded-xl border border-amber-500/50 bg-zinc-900 p-4">
            <p className="font-mono text-[10px] uppercase tracking-widest text-amber-400">
              {session.finale.voteTied ? 'REMIS · BRAK WERDYKTU' : session.finale.won ? 'SABOTAŻYSTA WYKRYTY' : 'SABOTAŻYSTA PRZECHYTRZYŁ EKIPĘ'}
            </p>
            <h2 className="mt-1 font-display text-2xl font-bold uppercase text-zinc-100">
              SABOTAŻYSTA: {session.finale.culpritName}
            </h2>
            <p className="mt-2 text-xs leading-relaxed text-zinc-300">{session.finale.truthSummary}</p>
            {session.finale.contradiction && (
              <p className="mt-2 border-t border-zinc-800 pt-2 text-xs leading-relaxed text-amber-200">Kluczowa sprzeczność: {session.finale.contradiction}</p>
            )}
            {session.finale.falseLeadReveal && (
              <p className="mt-2 text-xs leading-relaxed text-zinc-400">Obalony fałszywy trop: {session.finale.falseLeadReveal}</p>
            )}
            {session.finale.timelineBullets.length > 0 && (
              <ol className="mt-2 list-inside list-decimal space-y-1 border-t border-zinc-800 pt-2 text-xs leading-relaxed text-zinc-400">
                {session.finale.timelineBullets.map((item) => <li key={item}>{item}</li>)}
              </ol>
            )}
            <p className="mt-2 font-mono text-[11px] text-red-400">Konsekwencja wieczoru: {session.finale.penaltySuggestion}</p>
          </div>

          <div className="rounded-xl border border-zinc-800 bg-zinc-900/80 p-3">
            <p className="mb-2 font-mono text-[10px] uppercase tracking-wider text-zinc-400">Wyniki głosowania</p>
            {session.finale.awards.map((a) => (
              <div key={a.uid} className="flex items-center justify-between border-b border-zinc-800/70 py-1.5 text-xs last:border-0">
                <span className="text-zinc-200">{a.nick} · <span className="text-amber-400">{a.titleAward}</span></span>
                <span className="font-mono text-zinc-400">{a.points} pkt</span>
              </div>
            ))}
          </div>

          {posterUrl && (
            // eslint-disable-next-line @next/next/no-img-element
            <img src={posterUrl} alt="Plakat sprawy" className="mx-auto max-h-64 rounded-lg border border-zinc-800" />
          )}

          <div className="mt-auto flex flex-col gap-2">
            <button
              type="button"
              onClick={makePoster}
              className="w-full rounded-lg border border-amber-500/60 bg-zinc-900 py-3 font-mono text-xs font-bold uppercase tracking-wider text-amber-400"
            >
              POBIERZ / POKAŻ PLAKAT PNG
            </button>
            <button
              type="button"
              onClick={() => {
                savePassPlay(null);
                setPosterUrl(null);
                setSession(null);
              }}
              className="flex w-full items-center justify-center gap-2 rounded-lg bg-amber-600 py-3 font-display text-base font-bold uppercase tracking-wider text-zinc-950"
            >
              <RotateCcw className="h-4 w-4" /> NOWA PARTIA PASS & PLAY
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
