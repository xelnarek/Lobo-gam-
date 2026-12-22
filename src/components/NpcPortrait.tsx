'use client';

import type { NpcState, NpcSuspect } from '@/src/types/game';

interface NpcPortraitProps {
  suspect: NpcSuspect;
  state?: NpcState;
  size?: 'sm' | 'md' | 'lg';
}

const STATE_META: Record<NpcState, { label: string; ring: string; text: string }> = {
  calm: { label: 'SPOKOJNY', ring: '#52525b', text: 'text-zinc-400 border-zinc-700 bg-zinc-900' },
  defensive: { label: 'NERWOWY', ring: '#d97706', text: 'text-amber-400 border-amber-700/70 bg-amber-950/50' },
  hostile: { label: 'PĘKA', ring: '#ea580c', text: 'text-orange-400 border-orange-700/70 bg-orange-950/50' },
  breaking: { label: 'PĘKA', ring: '#ef4444', text: 'text-red-400 border-red-700/70 bg-red-950/60' },
  cornered: { label: 'PRZYCIŚNIĘTY', ring: '#dc2626', text: 'text-red-400 border-red-600 bg-red-950/75' },
};

export function NpcPortrait({ suspect, state = 'calm', size = 'md' }: NpcPortraitProps) {
  const meta = STATE_META[state] ?? STATE_META.calm;
  const dim = size === 'sm' ? 'h-12 w-12' : size === 'lg' ? 'h-20 w-20' : 'h-16 w-16';
  const acc = suspect.accessory ?? 'collar';
  const rim = state === 'calm' ? suspect.color || '#f59e0b' : meta.ring;

  return (
    <div className="flex flex-col items-center gap-1">
      <div
        className={`relative ${dim} overflow-hidden rounded-lg border-2 bg-zinc-950`}
        style={{ borderColor: meta.ring }}
      >
        <svg viewBox="0 0 80 80" className="h-full w-full" aria-hidden="true">
          <defs>
            <radialGradient id={`rim-${suspect.id}`} cx="70%" cy="24%" r="65%">
              <stop offset="0%" stopColor={rim} stopOpacity="0.45" />
              <stop offset="100%" stopColor="#09090b" stopOpacity="0" />
            </radialGradient>
          </defs>
          <rect width="80" height="80" fill="#09090b" />
          <rect width="80" height="80" fill={`url(#rim-${suspect.id})`} />

          {/* Rim-lit silhouette */}
          <path d="M12,80 Q40,46 68,80 Z" fill="#141418" stroke={rim} strokeOpacity="0.65" strokeWidth="1.5" />
          <circle cx="40" cy="31" r="15" fill="#141418" stroke={rim} strokeOpacity="0.8" strokeWidth="1.5" />

          {/* Theme accessory */}
          {acc === 'glasses' && (
            <g stroke="#e4e4e7" strokeWidth="1.6" fill="none">
              <rect x="29" y="27" width="9" height="6" rx="1" />
              <rect x="42" y="27" width="9" height="6" rx="1" />
              <line x1="38" y1="30" x2="42" y2="30" />
            </g>
          )}
          {acc === 'scar' && (
            <path d="M46,24 L50,35 M45,29 L51,29" stroke="#ef4444" strokeWidth="1.6" strokeLinecap="round" />
          )}
          {acc === 'hood' && (
            <path
              d="M22,42 Q20,10 40,10 Q60,10 58,42"
              fill="none"
              stroke={rim}
              strokeWidth="2.5"
              strokeOpacity="0.9"
            />
          )}
          {acc === 'tie' && (
            <polygon points="40,51 44,64 40,74 36,64" fill={rim} fillOpacity="0.85" />
          )}
          {acc === 'collar' && (
            <path d="M27,54 L40,66 L53,54" fill="none" stroke={rim} strokeWidth="2.2" />
          )}
        </svg>
      </div>
      <span
        className="font-mono-dossier text-[9px] font-bold uppercase tracking-[0.14em]"
        style={{ color: meta.ring === '#52525b' ? '#a1a1aa' : meta.ring }}
      >
        {meta.label}
      </span>
    </div>
  );
}
