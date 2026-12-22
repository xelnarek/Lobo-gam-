'use client';

interface StampBadgeProps {
  label: string;
  tone?: 'crimson' | 'accent' | 'muted';
  animate?: boolean;
  className?: string;
}

export function StampBadge({ label, tone = 'crimson', animate = false, className = '' }: StampBadgeProps) {
  const color =
    tone === 'accent'
      ? 'var(--accent)'
      : tone === 'muted'
      ? 'var(--ink-muted)'
      : '#dc2626';

  return (
    <span
      className={`inline-flex items-center justify-center border-2 px-2.5 py-0.5 font-mono-dossier text-[11px] font-bold tracking-[0.14em] uppercase ${
        animate ? 'stamp-animate' : '-rotate-3'
      } ${className}`}
      style={{
        borderColor: color,
        color,
        backgroundColor: 'rgba(9, 9, 11, 0.72)',
      }}
    >
      {label}
    </span>
  );
}

export function LoboTitleEmblem() {
  return (
    <svg
      viewBox="0 0 390 68"
      className="h-12 w-auto sm:h-14"
      role="img"
      aria-label="Lobo game"
    >
      <rect x="2" y="8" width="52" height="52" fill="#121216" stroke="var(--accent)" strokeWidth="2.5" />
      <circle cx="28" cy="34" r="16" fill="none" stroke="var(--accent)" strokeWidth="2.5" strokeDasharray="6 3" />
      <circle cx="28" cy="34" r="6" fill="#dc2626" />
      <line x1="28" y1="12" x2="28" y2="20" stroke="var(--accent)" strokeWidth="2" />
      <line x1="28" y1="48" x2="28" y2="56" stroke="var(--accent)" strokeWidth="2" />
      <text
        x="68"
        y="43"
        fill="var(--ink)"
        fontFamily="var(--font-oswald), Oswald, sans-serif"
        fontWeight="700"
        fontSize="40"
        letterSpacing="4"
      >
        LOBO GAME
      </text>
      <text
        x="69"
        y="60"
        fill="var(--accent)"
        fontFamily="var(--font-jetbrains-mono), monospace"
        fontWeight="600"
        fontSize="10.5"
        letterSpacing="1.8"
      >
        TAJNE AKTA NEO-NOIR · 1–12 GRACZY
      </text>
    </svg>
  );
}
