'use client';

import { useRef, useState } from 'react';
import { AnimatePresence, motion, Reorder } from 'motion/react';
import { Crosshair, Pin, Search } from 'lucide-react';
import { audioEngine } from '@/src/lib/audio';
import {
  isPointInsideRect,
  MAX_PINNED_EVIDENCE,
  normalizePinnedIds,
  partitionEvidenceForBoard,
} from '@/src/lib/evidence-board';
import { DraggablePoolCard, PinnedBoardCard } from './SoloBoardCards';
import type { EvidenceCard as EvidenceCardType } from '@/src/types/game';

interface SoloDossierBoardProps {
  evidence: EvidenceCardType[];
  revealedEvidenceIds: string[];
  burnedEvidenceIds: string[];
  pinnedEvidenceIds: string[];
  lupyLeft: number;
  sfxEnabled: boolean;
  onRevealEvidence: (evId: string) => void;
  onPinEvidence: (evId: string) => void;
  onUnpinEvidence: (evId: string) => void;
  onReorderPinned: (nextIds: string[]) => void;
  onConfrontWithEvidence: (evId: string) => void;
}

export function SoloDossierBoard({
  evidence,
  revealedEvidenceIds,
  burnedEvidenceIds,
  pinnedEvidenceIds,
  lupyLeft,
  sfxEnabled,
  onRevealEvidence,
  onPinEvidence,
  onUnpinEvidence,
  onReorderPinned,
  onConfrontWithEvidence,
}: SoloDossierBoardProps) {
  const dropZoneRef = useRef<HTMLDivElement>(null);
  const [draggingId, setDraggingId] = useState<string | null>(null);
  const [isDropOver, setIsDropOver] = useState(false);

  const normalizedPinnedIds = normalizePinnedIds(pinnedEvidenceIds, evidence, burnedEvidenceIds);
  const { pinnedCards, poolCards, activeCount, burnedCount } = partitionEvidenceForBoard(
    evidence,
    normalizedPinnedIds,
    burnedEvidenceIds
  );

  const isPointInDropZone = (pagePoint: { x: number; y: number }): boolean => {
    const el = dropZoneRef.current;
    if (!el || typeof window === 'undefined') return false;
    const rect = el.getBoundingClientRect();
    const clientPoint = {
      x: pagePoint.x - window.scrollX,
      y: pagePoint.y - window.scrollY,
    };
    return isPointInsideRect(clientPoint, rect, 18);
  };

  const handleDragMove = (point: { x: number; y: number }) => {
    setIsDropOver(isPointInDropZone(point));
  };

  const handleDragEnd = (evId: string, point: { x: number; y: number }) => {
    const droppedInside = isPointInDropZone(point);
    setDraggingId(null);
    setIsDropOver(false);
    if (droppedInside) {
      audioEngine.playSfx('click', sfxEnabled);
      audioEngine.vibrate(20);
      onPinEvidence(evId);
    }
  };

  return (
    <motion.section
      initial={{ opacity: 0, y: 10 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.24, ease: [0.16, 1, 0.3, 1] }}
      aria-label="Tablica śledcza i akta dowodowe"
      className="grid gap-4 lg:grid-cols-12 lg:items-start"
    >
      {/* Pinned Investigation Board Drop Zone */}
      <motion.div
        ref={dropZoneRef}
        data-testid="dossier-pin-board"
        data-drop-active={isDropOver ? 'true' : 'false'}
        animate={{ scale: isDropOver ? 1.012 : 1 }}
        transition={{ duration: 0.16, ease: [0.16, 1, 0.3, 1] }}
        className={`relative rounded-xl border p-3.5 transition-colors duration-200 lg:col-span-5 ${
          isDropOver
            ? 'border-[var(--accent)] bg-amber-950/20 shadow-[0_0_28px_rgba(217,119,6,0.18)]'
            : draggingId
            ? 'border-dashed border-[var(--accent)]/65 bg-[var(--surface)]'
            : 'border-zinc-800 bg-[var(--surface)]/95'
        }`}
      >
        <div className="mb-3 flex flex-wrap items-center justify-between gap-2 border-b border-zinc-800/80 pb-2.5">
          <div className="flex items-center gap-2">
            <Crosshair className="h-4 w-4 text-[var(--accent)]" aria-hidden="true" />
            <h2 className="font-display text-base font-bold uppercase tracking-wider text-zinc-100">
              Tablica śledcza
            </h2>
          </div>
          <span
            data-testid="pinned-count"
            className="font-mono-dossier text-[11px] font-bold text-[var(--accent)]"
          >
            {pinnedCards.length}/{MAX_PINNED_EVIDENCE} przypięte
          </span>
        </div>

        <p className="mb-3 text-xs leading-relaxed text-zinc-400">
          {isDropOver
            ? 'Puść kartę tutaj, aby przypiąć trop do tablicy.'
            : 'Przeciągnij dowody z akt lub użyj przycisku Przypnij, aby zestawić kluczowe tropy.'}
        </p>

        {pinnedCards.length === 0 ? (
          <div
            data-testid="pin-board-empty"
            className={`flex min-h-[148px] flex-col items-center justify-center gap-2 rounded-xl border border-dashed p-5 text-center transition-colors ${
              isDropOver
                ? 'border-[var(--accent)] bg-amber-950/15 text-amber-200'
                : 'border-zinc-700/80 bg-zinc-950/60 text-zinc-400'
            }`}
          >
            <Pin className="h-5 w-5 text-[var(--accent)]/80" aria-hidden="true" />
            <p className="max-w-xs text-xs leading-relaxed">
              {isDropOver
                ? 'Upuść trop teraz!'
                : 'Tablica jest pusta. Przypnij podejrzane tropy, by przygotować konfrontację.'}
            </p>
          </div>
        ) : (
          <Reorder.Group
            axis="y"
            values={normalizedPinnedIds}
            onReorder={onReorderPinned}
            className="space-y-2.5"
          >
            <AnimatePresence initial={false}>
              {pinnedCards.map((card, index) => {
                const revealed = revealedEvidenceIds.includes(card.id) || card.isRevealed;
                return (
                  <PinnedBoardCard
                    key={card.id}
                    card={card}
                    index={index}
                    revealed={revealed}
                    lupyLeft={lupyLeft}
                    onReveal={() => onRevealEvidence(card.id)}
                    onUnpin={() => {
                      audioEngine.playSfx('click', sfxEnabled);
                      onUnpinEvidence(card.id);
                    }}
                    onConfront={() => onConfrontWithEvidence(card.id)}
                  />
                );
              })}
            </AnimatePresence>
          </Reorder.Group>
        )}
      </motion.div>

      {/* Available Evidence Pool */}
      <div className="space-y-3 lg:col-span-7" data-testid="dossier-evidence-pool">
        <div className="flex flex-wrap items-center justify-between gap-2 px-0.5 font-mono-dossier text-[11px] text-zinc-400">
          <span className="uppercase tracking-wider text-zinc-300">
            Akta sprawy · Tropy ({poolCards.length})
          </span>
          <span className="inline-flex items-center gap-1.5 text-[var(--accent)]">
            <Search className="h-3.5 w-3.5" aria-hidden="true" />
            Lupy: {lupyLeft}/3 · Aktywne: {activeCount}
            {burnedCount > 0 ? ` · Spalone: ${burnedCount}` : ''}
          </span>
        </div>

        {poolCards.length === 0 ? (
          <div className="rounded-xl border border-zinc-800 bg-[var(--surface)]/80 p-5 text-center text-xs text-zinc-400">
            Wszystkie aktywne dowody z akt zostały przypięte na tablicę śledczą.
          </div>
        ) : (
          <div className="grid gap-3.5 sm:grid-cols-2">
            {poolCards.map((card, index) => {
              const burned = burnedEvidenceIds.includes(card.id) || Boolean(card.burned);
              const revealed = revealedEvidenceIds.includes(card.id) || card.isRevealed;
              return (
                <DraggablePoolCard
                  key={card.id}
                  card={card}
                  index={index}
                  burned={burned}
                  revealed={revealed}
                  lupyLeft={lupyLeft}
                  onReveal={() => onRevealEvidence(card.id)}
                  onPin={() => {
                    audioEngine.playSfx('click', sfxEnabled);
                    onPinEvidence(card.id);
                  }}
                  onDragStartCard={setDraggingId}
                  onDragMoveCard={handleDragMove}
                  onDragEndCard={handleDragEnd}
                />
              );
            })}
          </div>
        )}
      </div>
    </motion.section>
  );
}
