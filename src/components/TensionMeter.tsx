'use client';

interface TensionMeterProps {
  value: number;
  label?: string;
}

export function TensionMeter({ value, label = 'NAPIĘCIE' }: TensionMeterProps) {
  const clamped = Math.max(0, Math.min(100, Math.round(value)));
  const isCritical = clamped >= 70;
  const isBreaking = clamped >= 90;

  return (
    <div className="rounded-lg border border-zinc-800 bg-zinc-950/90 px-3 py-2">
      <div className="mb-1.5 flex items-center justify-between font-mono text-[10px] font-bold uppercase tracking-widest">
        <span className={isCritical ? 'text-red-400' : 'text-amber-400'}>
          {label} {isBreaking ? '· KRYTYCZNE' : isCritical ? '· ALARM' : ''}
        </span>
        <span className={isCritical ? 'text-red-400' : 'text-zinc-300'}>{clamped}%</span>
      </div>
      <div className="h-2.5 w-full overflow-hidden rounded-full bg-zinc-900 ring-1 ring-inset ring-zinc-800">
        <div
          className={`h-full rounded-full transition-all duration-500 ${
            isCritical
              ? 'bg-gradient-to-r from-orange-600 via-red-600 to-red-500'
              : 'bg-gradient-to-r from-amber-700 via-amber-500 to-orange-500'
          } ${isCritical ? 'animate-[tensionPulse_1.1s_ease-in-out_infinite]' : ''}`}
          style={{ width: `${clamped}%` }}
        />
      </div>
    </div>
  );
}
