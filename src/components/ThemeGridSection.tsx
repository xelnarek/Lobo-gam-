'use client';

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

        <div className="grid grid-flow-col auto-cols-[minmax(196px,1fr)] gap-2 overflow-x-auto pb-1 sm:grid-flow-row sm:grid-cols-2 lg:grid-cols-4">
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
      <section className="space-y-2">
        <h2 className="font-mono-dossier text-[11px] font-bold uppercase tracking-[0.16em] text-zinc-400">
          Tryb rozgrywki solo
        </h2>
        <div className="grid grid-cols-3 gap-2">
          {soloModes.map((m) => {
            const active = settings.mode === m.id;
            return (
              <button
                key={m.id}
                type="button"
                onClick={() => onSettingsChange({ ...settings, mode: m.id })}
                className={`flex min-h-[68px] flex-col items-start justify-between rounded-lg border p-2.5 text-left transition sm:p-3 ${
                  active
                    ? 'border-[var(--accent)] bg-[var(--surface-2)] text-[var(--accent)]'
                    : 'border-zinc-800 bg-zinc-950/85 text-zinc-400 hover:border-zinc-600'
                }`}
              >
                <ModeIcon id={m.id} />
                <span className="mt-1.5 font-display text-xs font-bold uppercase leading-tight tracking-wide text-zinc-100 sm:text-sm">
                  {m.label}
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

        <div className="grid grid-cols-2 gap-2.5 sm:grid-cols-3 lg:grid-cols-4">
          {filteredThemes.map((t) => {
            const active = settings.theme === t.slug;
            return (
              <button
                key={t.slug}
                type="button"
                onClick={() =>
                  onSettingsChange({ ...settings, theme: t.slug, intensity: t.intensityDefault })
                }
                className={`group relative aspect-[4/5] overflow-hidden rounded-xl border text-left transition active:scale-[0.985] ${
                  active
                    ? 'border-[var(--accent)] ring-1 ring-[var(--accent)]/60'
                    : 'border-zinc-800/90 hover:border-zinc-600'
                }`}
              >
                <ThemeArtwork slug={t.slug} className="h-full w-full" />

                <div className="absolute inset-x-0 top-0 flex items-center justify-between px-3.5 pt-3">
                  <span className="font-mono-dossier text-[9px] font-bold uppercase tracking-wider text-zinc-200/95">
                    {active ? 'WYBRANO' : ''}
                  </span>
                  <span className="font-mono-dossier text-[9px] font-bold uppercase tracking-wider text-[var(--accent)]">
                    {t.intensityBadge}
                  </span>
                </div>

                <div className="absolute inset-x-0 bottom-0 p-3">
                  <div className="font-display text-lg font-bold uppercase leading-tight tracking-wide text-zinc-100">
                    {t.label}
                  </div>
                  <p className="mt-1 line-clamp-2 text-[11px] leading-snug text-zinc-300/90">
                    {t.slogan}
                  </p>
                </div>
              </button>
            );
          })}
        </div>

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
