'use client';

import { motion } from 'motion/react';
import { Play, QrCode, RotateCcw, Smartphone, Sparkles } from 'lucide-react';
import { getIntensityMeta, getThemeMeta, NARRATORS } from '@/src/lib/constants';
import { StampBadge } from './DossierSvg';
import { ThemeArtwork } from './ThemeArtwork';
import type { GameSettings, PassPlayActiveState, SoloActiveState } from '@/src/types/game';

interface HomeHeroProps {
  settings: GameSettings;
  mounted: boolean;
  savedSolo: SoloActiveState | null;
  savedPassPlay: PassPlayActiveState | null;
  joinCode: string;
  onJoinCodeChange: (val: string) => void;
  onStartSolo: () => void;
  onResumeSolo: () => void;
  onOpenPassPlay: () => void;
  onCreateMulti: () => void;
  onJoinMulti: () => void;
}

export function HomeHero({
  settings,
  mounted,
  savedSolo,
  savedPassPlay,
  joinCode,
  onJoinCodeChange,
  onStartSolo,
  onResumeSolo,
  onOpenPassPlay,
  onCreateMulti,
  onJoinMulti,
}: HomeHeroProps) {
  const themeMeta = getThemeMeta(settings.theme);
  const intensityMeta = getIntensityMeta(settings.intensity);
  const narratorMeta = NARRATORS.find((n) => n.id === settings.narrator) ?? NARRATORS[0];
  const activeMechanics = Object.values(settings.mechanics).filter(Boolean).length;

  return (
    <section className="grid gap-4 lg:grid-cols-12 lg:items-stretch">
      {/* Main action column */}
      <motion.div
        initial={{ opacity: 0, y: 10 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.28 }}
        className="flex flex-col justify-between rounded-xl border border-[var(--border-strong)] bg-[var(--surface)]/95 p-4 sm:p-6 lg:col-span-7"
      >
        <div>
          <div className="flex flex-wrap items-center justify-between gap-2">
            <StampBadge label="ŚCIŚLE TAJNE" tone="crimson" />
            <span className="font-mono-dossier text-[10px] font-bold uppercase tracking-wider text-zinc-400">
              <span style={{ color: intensityMeta.color }}>POZIOM {settings.intensity}/4</span>
              {' · '}
              {intensityMeta.label}
            </span>
          </div>

          <h1 className="mt-3 text-balance font-display text-[clamp(1.75rem,4vw,3rem)] font-bold uppercase leading-[1.04] tracking-wide text-[var(--ink)]">
            Rozpracuj spisek, zanim spłoną dowody
          </h1>

          <p className="mt-2.5 max-w-xl text-xs leading-relaxed text-zinc-400 sm:text-sm">
            Solo z AI lub sprawami rezerwowymi. Pass &amp; Play dla 3–8 osób na jednym telefonie albo pokój QR dla 2–12 graczy.
          </p>

          <dl className="mt-4 hidden grid-cols-3 gap-3 border-t border-zinc-800/80 pt-3.5 font-mono-dossier lg:grid">
            <div>
              <dt className="text-[9px] uppercase tracking-wider text-zinc-500">Klimaty akt</dt>
              <dd className="mt-0.5 text-sm font-bold text-zinc-100">13 scenerii</dd>
            </div>
            <div>
              <dt className="text-[9px] uppercase tracking-wider text-zinc-500">Lektorzy MG</dt>
              <dd className="mt-0.5 text-sm font-bold text-[var(--accent)]">5 głosów</dd>
            </div>
            <div>
              <dt className="text-[9px] uppercase tracking-wider text-zinc-500">Ochrona ról</dt>
              <dd className="mt-0.5 text-sm font-bold text-zinc-100">AES-256-GCM</dd>
            </div>
          </dl>
        </div>

        <div className="mt-5 space-y-2.5">
          <button
            type="button"
            data-start="true"
            onClick={onStartSolo}
            className="flex min-h-[52px] w-full items-center justify-center gap-2 rounded-lg bg-[var(--accent)] font-display text-lg font-bold uppercase tracking-[0.14em] text-[var(--accent-ink)] shadow-[0_8px_28px_-8px_rgba(217,119,6,0.55)] transition hover:brightness-110 active:scale-[0.99]"
          >
            <Play className="h-4 w-4 fill-current" />
            GRAJ SOLO
          </button>

          {mounted && (savedSolo || (savedPassPlay && !savedPassPlay.finale)) && (
            <div className={`grid gap-2 ${savedSolo && savedPassPlay && !savedPassPlay.finale ? 'sm:grid-cols-2' : ''}`}>
              {savedSolo && (
                <button
                  type="button"
                  onClick={onResumeSolo}
                  className="flex min-h-[44px] w-full items-center justify-center gap-2 rounded-lg border border-amber-500/60 bg-amber-950/25 px-3 font-mono-dossier text-[11px] font-bold uppercase tracking-wider text-amber-300 transition hover:bg-amber-950/45"
                >
                  <RotateCcw className="h-3.5 w-3.5 shrink-0" />
                  <span className="truncate">Kontynuuj: {savedSolo.caseData.title}</span>
                </button>
              )}
              {savedPassPlay && !savedPassPlay.finale && (
                <button
                  type="button"
                  onClick={onOpenPassPlay}
                  className="flex min-h-[44px] w-full items-center justify-center gap-2 rounded-lg border border-amber-500/60 bg-amber-950/25 px-3 font-mono-dossier text-[11px] font-bold uppercase tracking-wider text-amber-300 transition hover:bg-amber-950/45"
                >
                  <RotateCcw className="h-3.5 w-3.5 shrink-0" />
                  <span className="truncate">Wznów Pass &amp; Play</span>
                </button>
              )}
            </div>
          )}

          <div className="grid grid-cols-2 gap-2">
            <button
              type="button"
              onClick={onOpenPassPlay}
              className="flex min-h-[52px] flex-col items-center justify-center rounded-lg border border-zinc-700 bg-zinc-900/95 px-2 transition hover:border-[var(--accent)]"
            >
              <span className="flex items-center gap-1.5 whitespace-nowrap font-display text-sm font-bold uppercase tracking-wider text-zinc-100 sm:text-base">
                <Smartphone className="h-3.5 w-3.5 shrink-0 text-[var(--accent)]" />
                PASS &amp; PLAY
              </span>
              <span className="font-mono-dossier text-[10px] text-zinc-500">1 telefon · bez konta</span>
            </button>
            <button
              type="button"
              onClick={onCreateMulti}
              className="flex min-h-[52px] flex-col items-center justify-center rounded-lg border border-[var(--accent)]/60 bg-zinc-900/95 px-2 transition hover:border-[var(--accent)]"
            >
              <span className="flex items-center gap-1.5 whitespace-nowrap font-display text-sm font-bold uppercase tracking-wider text-[var(--accent)] sm:text-base">
                <QrCode className="h-3.5 w-3.5 shrink-0" />
                POKÓJ QR
              </span>
              <span className="font-mono-dossier text-[10px] text-zinc-500">2–12 graczy</span>
            </button>
          </div>

          <div className="flex gap-2">
            <input
              value={joinCode}
              onChange={(e) => onJoinCodeChange(e.target.value.toUpperCase().slice(0, 5))}
              onKeyDown={(e) => e.key === 'Enter' && onJoinMulti()}
              placeholder="KOD (NP. K7M4P)"
              aria-label="Kod pokoju"
              className="min-h-[44px] min-w-0 flex-1 rounded-lg border border-zinc-800 bg-[#0b0b0f] px-3 font-mono-dossier text-xs uppercase tracking-[0.18em] text-zinc-100 placeholder:text-zinc-600 focus:border-[var(--accent)] focus:outline-none"
            />
            <button
              type="button"
              onClick={onJoinMulti}
              className="min-h-[44px] shrink-0 whitespace-nowrap rounded-lg border border-zinc-700 bg-zinc-900 px-4 font-mono-dossier text-xs font-bold uppercase tracking-wider text-zinc-200 transition hover:border-[var(--accent)] hover:text-[var(--accent)]"
            >
              DOŁĄCZ
            </button>
          </div>
        </div>
      </motion.div>

      {/* Desktop live dossier preview card */}
      <motion.aside
        initial={{ opacity: 0, y: 12 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.34, delay: 0.05 }}
        className="group relative hidden overflow-hidden rounded-xl border border-[var(--border-strong)] bg-zinc-950 lg:col-span-5 lg:flex lg:flex-col"
      >
        <div className="relative flex-1 min-h-[280px]">
          <ThemeArtwork slug={settings.theme} className="h-full w-full" />
          <div className="absolute inset-x-0 top-0 flex items-center justify-between px-5 pt-4">
            <span className="font-mono-dossier text-[10px] font-bold uppercase tracking-[0.16em] text-[var(--accent)]">
              AKTYWNE AKTA
            </span>
            <span className="font-mono-dossier text-[10px] uppercase text-zinc-300">
              {themeMeta.intensityBadge}
            </span>
          </div>
          <div className="absolute inset-x-0 bottom-0 space-y-2 px-5 pb-5">
            <div className="font-display text-3xl font-bold uppercase tracking-wide text-zinc-100">
              {settings.theme === 'custom' && settings.customTheme.trim()
                ? settings.customTheme
                : themeMeta.label}
            </div>
            <p className="text-xs leading-relaxed text-zinc-300">{themeMeta.slogan}</p>
            <div className="flex flex-wrap items-center gap-x-2 gap-y-1 border-t border-zinc-800/80 pt-2.5 font-mono-dossier text-[10px] uppercase tracking-wider text-zinc-400">
              <span className="inline-flex items-center gap-1 text-[var(--accent)]">
                <Sparkles className="h-3 w-3" /> {narratorMeta.label}
              </span>
              <span>·</span>
              <span>{activeMechanics}/8 mechanik</span>
              <span>·</span>
              <span>{settings.roundMinutes > 0 ? `${settings.roundMinutes} min/r.` : 'bez limitu'}</span>
            </div>
          </div>
        </div>
      </motion.aside>
    </section>
  );
}
