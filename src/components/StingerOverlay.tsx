'use client';

import { AnimatePresence, motion } from 'motion/react';
import type { StingerLabel } from '@/src/types/game';

interface StingerOverlayProps {
  label: StingerLabel | string | null;
  subtext?: string;
  onDismiss?: () => void;
}

const COLOR_MAP: Record<string, string> = {
  ZDRADA: 'border-red-500 text-red-500 shadow-[0_0_50px_rgba(239,68,68,0.45)]',
  'KŁAMSTWO!': 'border-amber-500 text-amber-400 shadow-[0_0_50px_rgba(245,158,11,0.45)]',
  SPALONE: 'border-orange-500 text-orange-400 shadow-[0_0_50px_rgba(249,115,22,0.45)]',
  AMBUSH: 'border-red-600 text-red-500 shadow-[0_0_50px_rgba(220,38,38,0.5)]',
  EGZEKUCJA: 'border-red-500 text-red-400 shadow-[0_0_60px_rgba(220,38,38,0.55)]',
  WERDYKT: 'border-amber-400 text-amber-300 shadow-[0_0_50px_rgba(245,158,11,0.4)]',
};

export function StingerOverlay({ label, subtext, onDismiss }: StingerOverlayProps) {
  const tone = (label && COLOR_MAP[label]) || COLOR_MAP.AMBUSH;

  return (
    <AnimatePresence>
      {label && (
        <motion.div
          key={`${label}-${subtext ?? ''}`}
          initial={{ opacity: 0 }}
          animate={{ opacity: 1 }}
          exit={{ opacity: 0 }}
          transition={{ duration: 0.16 }}
          onClick={onDismiss}
          className="stinger-overlay fixed inset-0 z-50 flex cursor-pointer items-center justify-center bg-black/75 p-4 backdrop-blur-[2px]"
        >
          <motion.div
            initial={{ scale: 2.3, rotate: -14, opacity: 0 }}
            animate={{ scale: 1, rotate: -6, opacity: 1 }}
            exit={{ scale: 0.85, opacity: 0 }}
            transition={{ type: 'spring', stiffness: 460, damping: 24 }}
            className={`max-w-sm border-4 bg-zinc-950/95 px-6 py-4 text-center ${tone}`}
          >
            <div className="font-display text-4xl font-black uppercase tracking-[0.16em] sm:text-5xl">
              {label}
            </div>
            {subtext && (
              <p className="mt-2 font-mono text-xs uppercase tracking-wider text-zinc-200">
                {subtext}
              </p>
            )}
          </motion.div>
        </motion.div>
      )}
    </AnimatePresence>
  );
}
