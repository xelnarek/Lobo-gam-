'use client';

import { useState } from 'react';
import type { ThemeSlug } from '@/src/types/game';
import { getThemeMeta } from '@/src/lib/constants';

interface ThemeArtworkProps {
  slug: ThemeSlug;
  className?: string;
}

function SceneSvg({ slug, accent, bg }: { slug: ThemeSlug; accent: string; bg: string }) {
  const gradId = `sky-${slug}`;
  const beamId = `beam-${slug}`;

  return (
    <svg
      viewBox="0 0 240 300"
      className="h-full w-full"
      preserveAspectRatio="xMidYMid slice"
      aria-hidden="true"
    >
      <defs>
        <linearGradient id={gradId} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stopColor={bg} />
          <stop offset="65%" stopColor="#09090d" />
          <stop offset="100%" stopColor="#040406" />
        </linearGradient>
        <linearGradient id={beamId} x1="0" y1="0" x2="1" y2="1">
          <stop offset="0%" stopColor={accent} stopOpacity="0.42" />
          <stop offset="65%" stopColor={accent} stopOpacity="0.06" />
          <stop offset="100%" stopColor={accent} stopOpacity="0" />
        </linearGradient>
      </defs>

      {/* Layer 1: Backdrop & moon/horizon glow */}
      <rect width="240" height="300" fill={`url(#${gradId})`} />
      <circle cx="176" cy="64" r="34" fill={accent} fillOpacity="0.14" />
      <circle cx="176" cy="64" r="18" fill={accent} fillOpacity="0.22" />

      {/* Layer 2: Theme architecture silhouettes */}
      {slug === 'prl' && (
        <g fill="#0c0e12" stroke={accent} strokeOpacity="0.22" strokeWidth="1">
          <rect x="12" y="96" width="66" height="190" />
          <rect x="86" y="72" width="76" height="214" />
          <rect x="170" y="108" width="60" height="178" />
          <rect x="26" y="114" width="12" height="16" fill={accent} fillOpacity="0.45" />
          <rect x="104" y="94" width="14" height="18" fill={accent} fillOpacity="0.55" />
          <rect x="132" y="136" width="14" height="18" fill={accent} fillOpacity="0.32" />
          <rect x="190" y="148" width="12" height="16" fill={accent} fillOpacity="0.38" />
        </g>
      )}
      {slug === 'classic' && (
        <g fill="#100d0b" stroke={accent} strokeOpacity="0.28" strokeWidth="1">
          <polygon points="120,62 34,116 206,116" />
          <rect x="44" y="116" width="152" height="168" />
          <rect x="100" y="182" width="40" height="102" fill="#060505" />
          <circle cx="120" cy="144" r="14" fill={accent} fillOpacity="0.26" />
        </g>
      )}
      {slug === 'spy' && (
        <g fill="#0b1014" stroke={accent} strokeOpacity="0.3" strokeWidth="1">
          <rect x="20" y="104" width="94" height="180" />
          <rect x="130" y="88" width="90" height="196" />
          <line x1="0" y1="210" x2="240" y2="210" stroke={accent} strokeOpacity="0.4" />
          <path d="M12,240 Q120,170 228,240" fill="none" stroke={accent} strokeOpacity="0.35" strokeWidth="2" />
        </g>
      )}
      {slug === 'wesele' && (
        <g fill="#130a0c" stroke={accent} strokeOpacity="0.28" strokeWidth="1">
          <path d="M0,78 Q60,118 120,78 Q180,118 240,78" fill="none" stroke={accent} strokeOpacity="0.65" strokeWidth="2" />
          <circle cx="44" cy="96" r="4" fill={accent} />
          <circle cx="96" cy="90" r="4" fill={accent} />
          <circle cx="144" cy="90" r="4" fill={accent} />
          <circle cx="196" cy="96" r="4" fill={accent} />
          <rect x="24" y="148" width="192" height="136" />
          <rect x="88" y="182" width="64" height="102" fill={accent} fillOpacity="0.16" />
        </g>
      )}
      {slug === 'biuro' && (
        <g fill="#090d14" stroke={accent} strokeOpacity="0.26" strokeWidth="1">
          <rect x="16" y="76" width="58" height="208" />
          <rect x="88" y="52" width="68" height="232" />
          <rect x="170" y="96" width="54" height="188" />
          <line x1="88" y1="100" x2="156" y2="100" />
          <line x1="88" y1="130" x2="156" y2="130" />
          <line x1="88" y1="160" x2="156" y2="160" />
          <line x1="88" y1="190" x2="156" y2="190" />
          <rect x="108" y="106" width="28" height="18" fill={accent} fillOpacity="0.34" />
        </g>
      )}
      {slug === 'rod' && (
        <g fill="#09100b" stroke={accent} strokeOpacity="0.28" strokeWidth="1">
          <polygon points="118,120 52,164 184,164" />
          <rect x="64" y="164" width="108" height="116" />
          <rect x="104" y="196" width="28" height="44" fill={accent} fillOpacity="0.3" />
          <path d="M0,248 L240,248" stroke={accent} strokeOpacity="0.3" strokeWidth="2" />
          <path d="M22,248 L22,212 M42,248 L42,212 M198,248 L198,212 M218,248 L218,212" strokeWidth="2" />
        </g>
      )}
      {slug === 'hotel' && (
        <g fill="#0d0b14" stroke={accent} strokeOpacity="0.28" strokeWidth="1">
          <rect x="44" y="54" width="152" height="232" />
          <rect x="86" y="196" width="68" height="90" fill={accent} fillOpacity="0.18" />
          <path d="M76,196 Q120,164 164,196" fill="none" stroke={accent} strokeWidth="2" />
          <rect x="64" y="78" width="16" height="22" fill={accent} fillOpacity="0.32" />
          <rect x="160" y="118" width="16" height="22" fill={accent} fillOpacity="0.32" />
          <rect x="112" y="118" width="16" height="22" fill={accent} fillOpacity="0.22" />
        </g>
      )}
      {slug === 'horror' && (
        <g fill="#09090b" stroke={accent} strokeOpacity="0.26" strokeWidth="1">
          <path d="M0,220 L38,144 L54,220 L92,118 L112,220 L158,136 L186,220 L214,154 L240,220 Z" />
          <rect x="88" y="168" width="64" height="114" fill="#0d0507" />
          <rect x="112" y="192" width="16" height="26" fill={accent} fillOpacity="0.45" />
        </g>
      )}
      {slug === 'occult' && (
        <g fill="#12090d" stroke={accent} strokeOpacity="0.4" strokeWidth="1.2">
          <circle cx="120" cy="158" r="68" fill="none" />
          <circle cx="120" cy="158" r="52" fill="none" strokeDasharray="4 4" />
          <polygon points="120,96 172,188 68,188" fill="none" />
          <polygon points="120,218 68,128 172,128" fill="none" />
        </g>
      )}
      {slug === 'scifi' && (
        <g fill="#061016" stroke={accent} strokeOpacity="0.36" strokeWidth="1.2">
          <circle cx="120" cy="154" r="76" fill="#08161f" />
          <circle cx="120" cy="154" r="52" fill="none" />
          <line x1="20" y1="154" x2="220" y2="154" />
          <line x1="120" y1="54" x2="120" y2="254" />
          <rect x="84" y="128" width="72" height="52" fill={accent} fillOpacity="0.16" />
        </g>
      )}
      {slug === 'cyber' && (
        <g fill="#0c0716" stroke={accent} strokeOpacity="0.4" strokeWidth="1.2">
          <rect x="16" y="72" width="52" height="212" />
          <rect x="78" y="42" width="84" height="242" />
          <rect x="172" y="88" width="52" height="196" />
          <line x1="0" y1="224" x2="240" y2="224" stroke="#22d3ee" strokeOpacity="0.45" />
          <rect x="92" y="96" width="56" height="14" fill="#22d3ee" fillOpacity="0.3" />
          <rect x="92" y="124" width="38" height="10" fill={accent} fillOpacity="0.55" />
        </g>
      )}
      {slug === 'fantasy' && (
        <g fill="#110b07" stroke={accent} strokeOpacity="0.34" strokeWidth="1.2">
          <path d="M52,286 L52,132 L78,86 L104,132 L136,132 L162,86 L188,132 L188,286 Z" />
          <path d="M98,286 L98,214 Q120,186 142,214 L142,286 Z" fill={accent} fillOpacity="0.22" />
        </g>
      )}
      {slug === 'custom' && (
        <g fill="#0b0b0f" stroke={accent} strokeOpacity="0.35" strokeWidth="1.2">
          <rect x="34" y="84" width="172" height="184" fill="none" strokeDasharray="6 6" />
          <circle cx="120" cy="176" r="56" fill="none" />
          <line x1="120" y1="96" x2="120" y2="256" />
          <line x1="40" y1="176" x2="200" y2="176" />
        </g>
      )}

      {/* Layer 3: Sharp diagonal spotlight & smoke bands */}
      <polygon points="18,0 132,0 240,260 120,300" fill={`url(#${beamId})`} />
      <ellipse cx="120" cy="248" rx="135" ry="38" fill="#000" fillOpacity="0.55" />
      <ellipse cx="90" cy="232" rx="90" ry="20" fill={accent} fillOpacity="0.08" />

      {/* Layer 4: Foreground noir silhouette & props */}
      <g fill="#050507">
        <path d="M0,300 L0,254 Q60,242 120,258 Q180,270 240,248 L240,300 Z" />
        <ellipse cx="62" cy="196" rx="14" ry="18" />
        <path d="M36,272 Q62,214 88,272 Z" />
        <rect x="44" y="184" width="36" height="5" rx="2" />
      </g>

      {/* Layer 5: Subtle dossier viewfinder frame */}
      <g stroke={accent} strokeOpacity="0.55" strokeWidth="1.5" fill="none">
        <path d="M12,28 L12,12 L28,12" />
        <path d="M212,12 L228,12 L228,28" />
        <path d="M12,272 L12,288 L28,288" />
        <path d="M212,288 L228,288 L228,272" />
      </g>
    </svg>
  );
}

export function ThemeArtwork({ slug, className = '' }: ThemeArtworkProps) {
  const [imgFailed, setImgFailed] = useState(false);
  const meta = getThemeMeta(slug);

  return (
    <div className={`relative overflow-hidden bg-zinc-950 ${className}`}>
      <SceneSvg slug={slug} accent={meta.accentHex} bg={meta.bgHex} />
      {!imgFailed && slug !== 'custom' && (
        // eslint-disable-next-line @next/next/no-img-element
        <img
          src={`/themes/${slug}.jpg`}
          alt={meta.label}
          className="absolute inset-0 h-full w-full object-cover opacity-85"
          loading="lazy"
          onError={() => setImgFailed(true)}
        />
      )}
      <div className="pointer-events-none absolute inset-0 bg-gradient-to-t from-zinc-950 via-zinc-950/35 to-transparent" />
    </div>
  );
}
