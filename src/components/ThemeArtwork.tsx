'use client';

import type { ThemeSlug } from '@/src/types/game';
import { getThemeMeta } from '@/src/lib/constants';
import { BiuroScene, ClassicScene, PrlScene, RodScene, SpyScene, WeseleScene } from './ThemeScenesA';
import {
  CustomScene,
  CyberScene,
  FantasyScene,
  HorrorScene,
  HotelScene,
  OccultScene,
  ScifiScene,
} from './ThemeScenesB';

interface ThemeArtworkProps {
  slug: ThemeSlug;
  className?: string;
}

function renderScene(slug: ThemeSlug, accent: string) {
  switch (slug) {
    case 'prl':
      return <PrlScene accent={accent} />;
    case 'classic':
      return <ClassicScene accent={accent} />;
    case 'spy':
      return <SpyScene accent={accent} />;
    case 'wesele':
      return <WeseleScene accent={accent} />;
    case 'biuro':
      return <BiuroScene accent={accent} />;
    case 'rod':
      return <RodScene accent={accent} />;
    case 'hotel':
      return <HotelScene accent={accent} />;
    case 'horror':
      return <HorrorScene accent={accent} />;
    case 'occult':
      return <OccultScene accent={accent} />;
    case 'scifi':
      return <ScifiScene accent={accent} />;
    case 'cyber':
      return <CyberScene accent={accent} />;
    case 'fantasy':
      return <FantasyScene accent={accent} />;
    case 'custom':
    default:
      return <CustomScene accent={accent} />;
  }
}

export function ThemeArtwork({ slug, className = '' }: ThemeArtworkProps) {
  const meta = getThemeMeta(slug);
  const gradId = `lobo-sky-${slug}`;
  const beamId = `lobo-beam-${slug}`;

  return (
    <div className={`relative overflow-hidden bg-zinc-950 ${className}`}>
      <svg
        viewBox="0 0 240 300"
        className="h-full w-full transition-transform duration-300 group-hover:scale-[1.04]"
        preserveAspectRatio="xMidYMid slice"
        role="img"
        aria-label={meta.label}
      >
        <defs>
          <linearGradient id={gradId} x1="0" y1="0" x2="0" y2="1">
            <stop offset="0%" stopColor={meta.bgHex} />
            <stop offset="58%" stopColor="#09090d" />
            <stop offset="100%" stopColor="#040406" />
          </linearGradient>
          <linearGradient id={beamId} x1="0" y1="0" x2="1" y2="1">
            <stop offset="0%" stopColor={meta.accentHex} stopOpacity="0.28" />
            <stop offset="55%" stopColor={meta.accentHex} stopOpacity="0.06" />
            <stop offset="100%" stopColor={meta.accentHex} stopOpacity="0" />
          </linearGradient>
        </defs>

        <rect width="240" height="300" fill={`url(#${gradId})`} />
        <circle cx="178" cy="60" r="44" fill={meta.accentHex} fillOpacity="0.1" />
        <circle cx="178" cy="60" r="20" fill={meta.accentHex} fillOpacity="0.16" />

        {renderScene(slug, meta.accentHex)}

        {/* Diagonal volumetric light shaft */}
        <polygon points="10,0 120,0 240,264 132,300" fill={`url(#${beamId})`} />

        {/* Deep noir bottom silhouette */}
        <path d="M0,300 L0,256 Q68,244 126,260 Q186,274 240,250 L240,300 Z" fill="#050507" fillOpacity="0.88" />

        {/* Viewfinder corner ticks (subtle on bottom edge behind typography) */}
        <g stroke={meta.accentHex} strokeOpacity="0.46" strokeWidth="1.2" fill="none">
          <path d="M8,22 L8,8 L22,8" />
          <path d="M218,8 L232,8 L232,22" />
        </g>
        <g stroke={meta.accentHex} strokeOpacity="0.22" strokeWidth="1" fill="none">
          <path d="M8,278 L8,292 L22,292" />
          <path d="M218,292 L232,292 L232,278" />
        </g>
      </svg>

      {/* High-contrast readability scrim */}
      <div className="pointer-events-none absolute inset-0 bg-gradient-to-t from-zinc-950 via-zinc-950/35 to-zinc-950/10" />
    </div>
  );
}
