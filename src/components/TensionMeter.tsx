'use client';

interface TensionMeterProps {
  value: number;
  label?: string;
}

export function TensionMeter({ value, label = 'NAPIĘCIE' }: TensionMeterProps) {
  const clamped = Math.max(0, Math.min(100, Math.round(value)));
  const isCritical = clamped >= 70;
  const isBreaking = clamped >= 90;
  const level = isBreaking ? 'PUNKT KRYTYCZNY' : isCritical ? 'ALARM' : clamped >= 35 ? 'PODWYŻSZONE' : 'STABILNIE';
  const tone = isCritical ? 'text-red-400' : clamped >= 35 ? 'text-amber-300' : 'text-zinc-400';
  const fillTone = isCritical ? 'bg-gradient-to-r from-orange-600 via-red-600 to-red-500' : clamped >= 35 ? 'bg-gradient-to-r from-amber-800 via-amber-500 to-orange-500' : 'bg-gradient-to-r from-zinc-600 via-amber-700 to-amber-500';

  return (
    <div
      className={'tension-console rounded-lg border border-zinc-800 bg-zinc-950/95 px-3.5 py-3' + (isBreaking ? ' tension-console--critical' : '')}
      role="progressbar"
      aria-label={label}
      aria-valuemin={0}
      aria-valuemax={100}
      aria-valuenow={clamped}
      aria-valuetext={clamped + ' procent, ' + level.toLowerCase()}
    >
      <div className="mb-2 flex items-center justify-between gap-3 font-mono-dossier text-[10px] font-bold uppercase tracking-[0.16em]">
        <span className={tone}>{label} <span className="text-zinc-600">/</span> {level}</span>
        <span className={tone}>{clamped}%</span>
      </div>
      <div className="relative h-3 w-full overflow-hidden rounded-sm bg-zinc-900 ring-1 ring-inset ring-zinc-700/80">
        <div className={'h-full rounded-sm transition-[width] duration-500 ' + fillTone + (isCritical ? ' tension-pulse' : '')} style={{ width: clamped + '%' }} />
        <span className="pointer-events-none absolute inset-0 grid grid-cols-4">
          {[25, 50, 75].map((tick) => <span key={tick} className="relative border-r border-zinc-950/90" />)}
          <span />
        </span>
      </div>
      <div className="mt-1.5 flex justify-between font-mono-dossier text-[8px] uppercase tracking-[0.12em] text-zinc-600">
        <span>Opanowanie</span><span>Presja</span><span>Załamanie</span>
      </div>
    </div>
  );
}
