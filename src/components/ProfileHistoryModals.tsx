'use client';

import { X } from 'lucide-react';
import { AvatarStudio } from './AvatarStudio';
import type { SoloHistoryEntry, SoloStats } from '@/src/types/game';

interface ProfileModalProps {
  open: boolean;
  nick: string;
  color: string;
  avatar: string;
  onChange: (patch: { nick?: string; color?: string; avatar?: string }) => void;
  onClose: () => void;
}

export function ProfileModal({ open, nick, color, avatar, onChange, onClose }: ProfileModalProps) {
  if (!open) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/85 p-4 backdrop-blur-[2px]">
      <div className="w-full max-w-sm space-y-4 rounded-xl border border-zinc-700 bg-zinc-950 p-5">
        <div className="flex items-center justify-between border-b border-zinc-800 pb-3">
          <h2 className="font-display text-xl font-bold uppercase tracking-wide text-zinc-100">
            Twój profil śledczego
          </h2>
          <button
            type="button"
            onClick={onClose}
            aria-label="Zamknij profil"
            className="flex h-10 w-10 items-center justify-center rounded border border-zinc-800 bg-zinc-900 text-zinc-300"
          >
            <X className="h-4 w-4" />
          </button>
        </div>
        <input
          value={nick}
          onChange={(e) => onChange({ nick: e.target.value.slice(0, 24) })}
          placeholder="Pseudonim..."
          className="min-h-[46px] w-full rounded-lg border border-zinc-700 bg-zinc-900 px-3 text-sm text-zinc-100 focus:border-[var(--accent)] focus:outline-none"
        />
        <AvatarStudio nick={nick} color={color} avatar={avatar} onChange={onChange} />
        <button
          type="button"
          onClick={onClose}
          className="min-h-[46px] w-full rounded-lg bg-[var(--accent)] font-display text-base font-bold uppercase tracking-widest text-[var(--accent-ink)]"
        >
          Zapisz i wróć
        </button>
      </div>
    </div>
  );
}

interface HistoryModalProps {
  open: boolean;
  stats: SoloStats;
  history: SoloHistoryEntry[];
  onClose: () => void;
}

export function HistoryModal({ open, stats, history, onClose }: HistoryModalProps) {
  if (!open) return null;
  const winRate = stats.played > 0 ? Math.round((stats.won / stats.played) * 100) : 0;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/85 p-4 backdrop-blur-[2px]">
      <div className="flex max-h-[82dvh] w-full max-w-lg flex-col rounded-xl border border-[var(--border-strong)] bg-[var(--surface)]">
        <div className="flex items-center justify-between border-b border-[var(--border)] px-4 py-3">
          <h2 className="font-display text-xl font-bold uppercase tracking-wide text-[var(--ink)]">
            Archiwum spraw solo
          </h2>
          <button
            type="button"
            onClick={onClose}
            aria-label="Zamknij archiwum"
            className="flex h-10 w-10 items-center justify-center rounded border border-zinc-800 bg-zinc-900 text-zinc-300"
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        <div className="flex-1 space-y-3 overflow-y-auto p-4">
          <div className="rounded-lg border border-zinc-800 bg-[#0b0b0f] p-3">
            <div className="grid grid-cols-3 gap-2 text-center font-mono-dossier">
              <div>
                <div className="text-[10px] uppercase text-zinc-500">Gry</div>
                <div className="text-lg font-bold text-zinc-100">{stats.played}</div>
              </div>
              <div>
                <div className="text-[10px] uppercase text-zinc-500">Wygrane</div>
                <div className="text-lg font-bold text-[var(--accent)]">{stats.won}</div>
              </div>
              <div>
                <div className="text-[10px] uppercase text-zinc-500">Rekord</div>
                <div className="text-lg font-bold text-zinc-100">{stats.bestScore}</div>
              </div>
            </div>
            <div className="mt-3">
              <div className="mb-1 flex justify-between font-mono-dossier text-[10px] text-zinc-400">
                <span>Skuteczność</span>
                <span className="text-[var(--accent)]">{winRate}%</span>
              </div>
              <div className="h-1.5 w-full overflow-hidden rounded-full bg-zinc-900">
                <div className="h-full bg-[var(--accent)] transition-all" style={{ width: `${winRate}%` }} />
              </div>
            </div>
          </div>

          {history.length === 0 ? (
            <p className="py-8 text-center text-xs text-zinc-400">
              Brak zamkniętych spraw. Rozpocznij pierwsze śledztwo solo.
            </p>
          ) : (
            history.map((h) => (
              <div key={h.id} className="rounded-lg border border-zinc-800 bg-[#0b0b0f] p-3 text-xs">
                <div className="flex items-start justify-between gap-2 font-semibold text-zinc-100">
                  <span>{h.title}</span>
                  <span className="shrink-0 font-mono-dossier text-[var(--accent)]">{h.score} pkt</span>
                </div>
                <div className="mt-1 font-mono-dossier text-[10px] text-zinc-400">
                  <span className={h.won ? 'text-emerald-400' : 'text-red-400'}>
                    {h.won ? 'ROZWIĄZANA' : 'PORAŻKA'}
                  </span>
                  {' · '}
                  {h.rankTitle} · {h.culpritName}
                </div>
              </div>
            ))
          )}
        </div>
      </div>
    </div>
  );
}
