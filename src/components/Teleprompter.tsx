'use client';

import { useEffect, useState } from 'react';
import { Maximize2, Minimize2, Volume2, VolumeX } from 'lucide-react';
import { audioEngine } from '@/src/lib/audio';

interface TeleprompterProps {
  headline?: string;
  text: string;
  subtitlesOnly: boolean;
  sfxEnabled: boolean;
  allowFullscreen?: boolean;
  onReplay?: () => void;
  autoplayBlocked?: boolean;
}

export function Teleprompter({
  headline,
  text,
  subtitlesOnly,
  sfxEnabled,
  allowFullscreen = false,
  onReplay,
  autoplayBlocked = false,
}: TeleprompterProps) {
  const [state, setState] = useState({ text: '', count: 0 });
  const [tvMode, setTvMode] = useState(false);

  useEffect(() => {
    if (!text) return;
    const reduced =
      typeof window !== 'undefined' &&
      window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (reduced) {
      queueMicrotask(() => setState({ text, count: text.length }));
      return;
    }
    let idx = 0;
    const timer = window.setInterval(() => {
      idx += 2;
      setState({ text, count: Math.min(text.length, idx) });
      if (idx < text.length && idx % 6 === 0 && sfxEnabled) {
        audioEngine.playSfx('typewriter', sfxEnabled);
      }
      if (idx >= text.length) {
        window.clearInterval(timer);
      }
    }, 26);
    return () => window.clearInterval(timer);
  }, [text, sfxEnabled]);

  const shownCount = state.text === text ? state.count : 0;

  const bars = [0.35, 0.72, 0.5, 0.9, 0.42, 0.68, 0.3];
  const speakingNow = shownCount < text.length;

  const content = (
    <div
      className={`border border-[var(--border-strong)] bg-[var(--surface)] ${
        tvMode ? 'flex min-h-dvh flex-col justify-center p-8 sm:p-16' : 'p-4 sm:p-5'
      }`}
    >
      <div className="flex flex-wrap items-center justify-between gap-2 pb-3">
        <div className="flex items-center gap-3">
          <div className="flex h-5 items-end gap-0.5" aria-hidden="true">
            {bars.map((h, i) => (
              <span
                key={i}
                className="w-1 bg-[var(--accent)] transition-all duration-150"
                style={{
                  height: speakingNow ? `${Math.round(h * 100)}%` : '22%',
                  opacity: speakingNow ? 0.95 : 0.4,
                }}
              />
            ))}
          </div>
          <span className="font-mono-dossier text-xs uppercase tracking-wider text-[var(--accent)]">
            {headline || 'Głos Mistrza Gry'}
          </span>
        </div>

        <div className="flex items-center gap-2">
          {onReplay && !subtitlesOnly && (
            <button
              type="button"
              onClick={onReplay}
              className="inline-flex min-h-[40px] items-center gap-1.5 border border-[var(--border-strong)] bg-[var(--surface-2)] px-3 text-xs font-semibold text-[var(--ink)] hover:border-[var(--accent)]"
            >
              {autoplayBlocked ? <VolumeX className="h-4 w-4 text-[#ef4444]" /> : <Volume2 className="h-4 w-4 text-[var(--accent)]" />}
              {autoplayBlocked ? 'Odtwórz lektora' : 'Czytaj'}
            </button>
          )}
          {allowFullscreen && (
            <button
              type="button"
              onClick={() => setTvMode((v) => !v)}
              aria-label={tvMode ? 'Zamknij tryb TV' : 'Tryb TV pełny ekran'}
              className="inline-flex min-h-[40px] min-w-[40px] items-center justify-center border border-[var(--border-strong)] bg-[var(--surface-2)] text-[var(--ink)] hover:border-[var(--accent)]"
            >
              {tvMode ? <Minimize2 className="h-4 w-4" /> : <Maximize2 className="h-4 w-4" />}
            </button>
          )}
        </div>
      </div>

      <p
        className={`leading-relaxed text-[var(--ink)] ${
          tvMode ? 'font-display text-3xl sm:text-5xl' : 'text-base sm:text-lg'
        }`}
      >
        {text.slice(0, shownCount)}
        {speakingNow && <span className="ml-0.5 inline-block h-4 w-1.5 bg-[var(--accent)] align-middle" />}
      </p>

      {autoplayBlocked && !subtitlesOnly && (
        <button
          type="button"
          onClick={onReplay}
          className="mt-3 flex min-h-[48px] w-full items-center justify-center gap-2 bg-[var(--accent)] px-4 text-sm font-bold text-[var(--accent-ink)]"
        >
          <Volume2 className="h-4 w-4" />
          Odtwórz lektora (autoplay zablokowany)
        </button>
      )}
    </div>
  );

  if (tvMode) {
    return <div className="fixed inset-0 z-50 bg-[#09090b]">{content}</div>;
  }
  return content;
}
