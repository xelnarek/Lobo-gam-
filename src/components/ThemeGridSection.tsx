'use client';

import type { CSSProperties } from 'react';
import { MotionConfig, motion } from 'motion/react';
import { Dice5, Fingerprint, Search, Zap } from 'lucide-react';
import {
  CUSTOM_MOOD_CHIPS,
  GAME_MODES,
  QUICK_SCENARIOS,
  THEMES,
} from '@/src/lib/constants';
import type { GameMode, GameSettings, ThemeCategory } from '@/src/types/game';
import { ThemeArtwork } from './ThemeArtwork';

const FILTER_CATS: Array<{ id: 'all' | ThemeCategory; label: string }> = [
  { id: 'all', label: 'Wszystkie' },
  { id: 'crime', label: 'Kryminał' },
  { id: 'unhinged', label: 'Bez hamulców' },
  { id: 'horror', label: 'Groza' },
  { id: 'scifi', label: 'Sci-Fi' },
];

function ModeIcon({ id }: { id: GameMode }) {
  if (id === 'solo_action') return <Zap className="h-4 w-4 shrink-0" />;
  if (id === 'solo_interrogate') return <Fingerprint className="h-4 w-4 shrink-0" />;
  return <Search className="h-4 w-4 shrink-0" />;
}

interface ThemeGridSectionProps {
  settings: GameSettings;
  categoryFilter: 'all' | ThemeCategory;
  onCategoryChange: (cat: 'all' | ThemeCategory) => void;
  onSettingsChange: (next: GameSettings) => void;
  onRollHell: () => void;
  onQuickLaunch: (next: GameSettings) => void;
}

export function ThemeGridSection({
  settings,
  categoryFilter,
  onCategoryChange,
  onSettingsChange,
  onRollHell,
  onQuickLaunch,
}: ThemeGridSectionProps) {
  const soloModes = GAME_MODES.filter((m) => m.group === 'solo');
  const filteredThemes =
    categoryFilter === 'all'
      ? THEMES
      : THEMES.filter((t) => t.category === categoryFilter || t.slug === 'custom');

  return (
    <div className="space-y-6">
      {/* Quick Scenarios */}
      <section className="space-y-2.5">
        <div className="flex items-center justify-between gap-2">
          <h2 className="font-mono-dossier text-[11px] font-bold uppercase tracking-[0.16em] text-[var(--accent)]">
            Gotowe scenariusze
          </h2>
          <button
            type="button"
            onClick={onRollHell}
            className="inline-flex min-h-[36px] shrink-0 items-center gap-1.5 whitespace-nowrap rounded border border-red-800/80 bg-red-950/35 px-2.5 font-mono-dossier text-[10px] font-bold uppercase tracking-wider text-red-300 transition hover:border-red-500 hover:bg-red-950/60"
          >
            <Dice5 className="h-3.5 w-3.5" />
            Losuj piekło
          </button>
        </div>

        <div className="grid grid-flow-col auto-cols-[minmax(196px,1fr)] gap-2 overflow-x-auto pb-1 sm:grid-flow-row sm:grid-cols-2 lg:grid-cols-4 2xl:grid-cols-5">
          {QUICK_SCENARIOS.map((sc) => (
            <button
              key={sc.id}
              type="button"
              onClick={() =>
                onQuickLaunch({
                  ...settings,
                  theme: sc.theme,
                  mode: sc.mode,
                  intensity: sc.intensity,
                  ambushEnabled: sc.intensity >= 3,
                })
              }
              className="group flex flex-col items-start rounded-lg border border-zinc-800 bg-[var(--surface)]/95 px-3.5 py-2.5 text-left transition hover:border-[var(--accent)]"
            >
              <span className="font-display text-sm font-bold uppercase tracking-wide text-zinc-100 group-hover:text-[var(--accent)]">
                {sc.label}
              </span>
              <span className="mt-0.5 font-mono-dossier text-[10px] text-zinc-400">
                Poziom {sc.intensity}/4 · szybki start
              </span>
            </button>
          ))}
        </div>
      </section>

      {/* Solo Mode Selector */}
      <section className="space-y-2.5">
        <div className="flex flex-wrap items-baseline justify-between gap-2">
          <h2 className="font-mono-dossier text-[11px] font-bold uppercase tracking-[0.16em] text-zinc-400">
            Forma rozgrywki solo
          </h2>
          <span className="font-mono-dossier text-[10px] text-zinc-500">
            Wybierz styl, tempo i strukturę etapów
          </span>
        </div>
        <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-3">
          {soloModes.map((m) => {
            const active = settings.mode === m.id;
            const meta =
              m.id === 'solo_action'
                ? {
                    stages: '3–4 sceny · 6–8 min',
                    loop: 'Decyzje ryzyko/zysk z podglądem skutków dla nerwów, podejrzenia i punktów.',
                    tags: 'Wybory · Konsekwencje',
                  }
                : m.id === 'solo_interrogate'
                  ? {
                      stages: '3–4 serie · 4–6 min',
                      loop: 'Wskaż fałszywe zdanie pod presją czasu. Buduj serię trafień i użyj podpowiedzi 50/50.',
                      tags: 'Czas · Seria · 50/50',
                    }
                  : {
                      stages: '4 etapy · 10–15 min',
                      loop: 'Oględziny dowodów, przesłuchanie świadków, analiza akt i matryca dedukcji przed werdyktem.',
                      tags: 'Tablica · Alibi · Werdykt',
                    };
            return (
              <button
                key={m.id}
                type="button"
                aria-pressed={active}
                onClick={() => onSettingsChange({ ...settings, mode: m.id })}
                className={`flex min-h-[116px] flex-col items-start justify-between rounded-xl border p-3.5 text-left transition ${
                  active
                    ? 'border-[var(--accent)] bg-[var(--surface-2)] text-zinc-100'
                    : 'border-zinc-800 bg-zinc-950/85 text-zinc-300 hover:border-zinc-600'
                }`}
              >
                <div className="w-full space-y-1.5">
                  <div className="flex items-center justify-between gap-2">
                    <span className={active ? 'text-[var(--accent)]' : 'text-zinc-400'}>
                      <ModeIcon id={m.id} />
                    </span>
                    <span className="font-mono-dossier text-[10px] uppercase tracking-wider text-zinc-400">
                      {meta.stages}
                    </span>
                  </div>
                  <div className="font-display text-sm font-bold uppercase leading-tight tracking-wide text-zinc-100 sm:text-base">
                    {m.label}
                  </div>
                  <p className="text-xs leading-relaxed text-zinc-400">{meta.loop}</p>
                </div>
                <span
                  className={`mt-2.5 font-mono-dossier text-[10px] font-semibold uppercase tracking-wider ${
                    active ? 'text-[var(--accent)]' : 'text-zinc-500'
                  }`}
                >
                  {active ? 'Wybrano · ' : ''}
                  {meta.tags}
                </span>
              </button>
            );
          })}
        </div>
      </section>

      {/* Poster Grid */}
      <section className="space-y-3">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 className="font-display text-2xl font-bold uppercase tracking-wide text-zinc-100">
            Klimat akt <span className="font-mono-dossier text-sm font-normal text-zinc-500">({THEMES.length})</span>
          </h2>
          <div className="flex gap-1.5 overflow-x-auto pb-0.5">
            {FILTER_CATS.map((cat) => (
              <button
                key={cat.id}
                type="button"
                onClick={() => onCategoryChange(cat.id)}
                className={`min-h-[34px] shrink-0 whitespace-nowrap rounded border px-2.5 font-mono-dossier text-[10px] font-bold uppercase tracking-wider transition ${
                  categoryFilter === cat.id
                    ? 'border-[var(--accent)] bg-[var(--accent)]/15 text-[var(--accent)]'
                    : 'border-zinc-800 bg-zinc-950 text-zinc-500 hover:text-zinc-300'
                }`}
              >
                {cat.label}
              </button>
            ))}
          </div>
        </div>

        <MotionConfig reducedMotion={settings.reducedMotion ? 'always' : 'user'}>
          <div className="grid grid-cols-2 gap-2.5 sm:grid-cols-3 lg:grid-cols-4 2xl:grid-cols-5">
            {filteredThemes.map((t) => {
              const active = settings.theme === t.slug;
              const cardStyle = {
                '--card-glow': `${t.accentHex}59`,
                borderColor: active ? t.accentHex : undefined,
              } as CSSProperties;

              return (
                <motion.button
                  key={t.slug}
                  type="button"
                  layout="position"
                  data-testid={`theme-card-${t.slug}`}
                  data-reduced={settings.reducedMotion ? 'true' : 'false'}
                  aria-pressed={active}
                  onClick={() =>
                    onSettingsChange({ ...settings, theme: t.slug, intensity: t.intensityDefault })
                  }
                  whileHover={{ scale: 1.022, y: -2 }}
                  whileTap={{ scale: 0.985, y: 0 }}
                  transition={{ duration: 0.18, ease: [0.16, 1, 0.3, 1] }}
                  style={cardStyle}
                  className={`group relative aspect-[4/5] overflow-hidden rounded-xl border text-left transition-[border-color,box-shadow] duration-200 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[var(--accent)] ${
                    active
                      ? 'shadow-[0_14px_32px_-12px_var(--card-glow)] ring-1 ring-[var(--accent)]/60'
                      : 'border-zinc-800/90 hover:border-zinc-500/80 hover:shadow-[0_14px_34px_-10px_var(--card-glow)] focus-visible:shadow-[0_14px_34px_-10px_var(--card-glow)]'
                  }`}
                >
                  <ThemeArtwork slug={t.slug} className="h-full w-full" />

                  {/* Ambient per-theme spotlight & inner edge glow (compositor opacity only) */}
                  <div
                    aria-hidden="true"
                    style={{
                      background: `radial-gradient(circle at 76% 18%, ${t.accentHex}38, transparent 62%)`,
                      boxShadow: `inset 0 0 0 1px ${t.accentHex}70, inset 0 0 26px ${t.accentHex}24`,
                    }}
                    className={`pointer-events-none absolute inset-0 rounded-xl transition-opacity duration-200 ease-out ${
                      active
                        ? 'opacity-100'
                        : 'opacity-0 group-hover:opacity-100 group-focus-visible:opacity-100'
                    }`}
                  />

                  <div className="absolute inset-0 z-10 flex flex-col justify-between p-3 sm:p-3.5">
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-mono-dossier text-[9px] font-bold uppercase tracking-wider text-zinc-200/95">
                        {active ? 'WYBRANO' : ''}
                      </span>
                      <span
                        style={{ color: t.accentHex }}
                        className="font-mono-dossier text-[9px] font-bold uppercase tracking-wider transition-transform duration-200 group-hover:translate-x-0.5"
                      >
                        {t.intensityBadge}
                      </span>
                    </div>

                    <div>
                      <div className="font-display text-lg font-bold uppercase leading-tight tracking-wide text-zinc-100 transition-colors duration-200 group-hover:text-white">
                        {t.label}
                      </div>
                      <span
                        aria-hidden="true"
                        style={{ backgroundColor: t.accentHex }}
                        className={`mt-1 block h-[2px] w-10 origin-left transition-transform duration-200 ease-[cubic-bezier(0.16,1,0.3,1)] ${
                          active
                            ? 'scale-x-100'
                            : 'scale-x-0 group-hover:scale-x-100 group-focus-visible:scale-x-100'
                        }`}
                      />
                      <p className="mt-1 line-clamp-2 text-[11px] leading-snug text-zinc-300/90">
                        {t.slogan}
                      </p>
                    </div>
                  </div>
                </motion.button>
              );
            })}
          </div>
        </MotionConfig>

        {settings.theme === 'custom' && (
          <div className="space-y-2.5 rounded-xl border border-[var(--accent)]/60 bg-[var(--surface)] p-4">
            <input
              value={settings.customTheme}
              onChange={(e) =>
                onSettingsChange({ ...settings, customTheme: e.target.value.slice(0, 80) })
              }
              placeholder="Wpisz własne miejsce akcji (np. Nocny pociąg do Zakopanego)..."
              className="min-h-[46px] w-full rounded-lg border border-zinc-700 bg-[#0b0b0f] px-3 text-sm text-zinc-100 placeholder:text-zinc-500 focus:border-[var(--accent)] focus:outline-none"
            />
            <div className="flex flex-wrap gap-1.5">
              {CUSTOM_MOOD_CHIPS.map((chip) => (
                <button
                  key={chip}
                  type="button"
                  onClick={() => onSettingsChange({ ...settings, customTheme: chip })}
                  className="min-h-[34px] rounded border border-zinc-700 bg-zinc-950 px-2.5 font-mono-dossier text-[10px] text-[var(--accent)] transition hover:border-[var(--accent)]"
                >
                  {chip}
                </button>
              ))}
            </div>
          </div>
        )}
      </section>
    </div>
  );
}
