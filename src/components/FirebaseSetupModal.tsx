'use client';

import { Flame, KeyRound, X } from 'lucide-react';

interface FirebaseSetupModalProps {
  open: boolean;
  onClose: () => void;
  onPlaySolo: () => void;
}

export function FirebaseSetupModal({ open, onClose, onPlaySolo }: FirebaseSetupModalProps) {
  if (!open) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/85 p-4">
      <div className="w-full max-w-lg border border-[var(--accent)] bg-[var(--surface)] p-5 sm:p-6">
        <div className="flex items-start justify-between gap-3">
          <div className="flex items-center gap-2.5">
            <Flame className="h-5 w-5 text-[var(--accent)]" />
            <h2 className="font-display text-2xl font-bold tracking-wide text-[var(--ink)]">
              Tryb Multi wymaga Firebase Spark
            </h2>
          </div>
          <button
            type="button"
            onClick={onClose}
            aria-label="Zamknij"
            className="flex min-h-[44px] min-w-[44px] items-center justify-center border border-[var(--border-strong)] bg-[var(--surface-2)] text-[var(--ink)]"
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        <p className="mt-3 text-sm leading-relaxed text-[var(--ink-muted)]">
          Brakuje zmiennych <span className="font-mono-dossier text-[var(--ink)]">NEXT_PUBLIC_FIREBASE_*</span>. Tryb
          solo (1 gracz) działa od razu w 100% lokalnie bez żadnej bazy. Aby włączyć pokoje 2–12 graczy na darmowym
          planie Spark:
        </p>

        <ol className="mt-4 space-y-2 border border-[var(--border)] bg-[#0b0b0f] p-4 font-mono-dossier text-xs text-[var(--ink)]">
          <li>1. Utwórz darmowy projekt Firebase (plan Spark).</li>
          <li>2. Włącz Authentication → Anonymous.</li>
          <li>3. Utwórz Firestore i wklej reguły z pliku firestore.rules.</li>
          <li>4. Uzupełnij NEXT_PUBLIC_FIREBASE_* w .env.local / Vercel.</li>
        </ol>

        <div className="mt-4 flex items-center gap-2 text-xs text-[var(--ink-muted)]">
          <KeyRound className="h-4 w-4 shrink-0 text-[var(--accent)]" />
          Szczegóły znajdziesz w pliku README.md oraz .env.example.
        </div>

        <div className="mt-5 flex flex-col gap-2 sm:flex-row">
          <button
            type="button"
            onClick={() => {
              onClose();
              onPlaySolo();
            }}
            className="min-h-[48px] flex-1 bg-[var(--accent)] px-4 text-sm font-bold text-[var(--accent-ink)] hover:bg-[var(--accent-strong)]"
          >
            Zagraj teraz Solo
          </button>
          <button
            type="button"
            onClick={onClose}
            className="min-h-[48px] border border-[var(--border-strong)] bg-[var(--surface-2)] px-4 text-sm font-semibold text-[var(--ink)]"
          >
            Wróć do menu
          </button>
        </div>
      </div>
    </div>
  );
}
