# Lobo game — Tajne Akta Neo-Noir

Mroczna gra śledcza i imprezowa bez kart dla 1–12 graczy (PL). Zaprojektowana w 100% na darmowym stosie (Next.js App Router, Gemini API po stronie serwera, lokalny AES-256-GCM, Web Audio, Web Speech API, Canvas PNG, opcjonalny Firebase Spark).

## Zmienne środowiskowe (`.env.local`)

Skopiuj `.env.example` do `.env.local` i uzupełnij:

- `GEMINI_API_KEY` — klucz API Gemini (wyłącznie na serwerze, nigdy z `NEXT_PUBLIC_`).
- `GEMINI_MODEL` — opcjonalna nazwa modelu tekstowego (domyślnie `gemini-helium`).
- `APP_SECRET` — opcjonalny sekret do szyfrowania `AES-256-GCM` (fallback: SHA-256 z `GEMINI_API_KEY` + salt).
- `NEXT_PUBLIC_FIREBASE_*` — opcjonalne dane projektu Firebase (plan Spark), potrzebne **wyłącznie** do trybu Multi (2–12 graczy).

Gdy zmienne Firebase nie są ustawione, tryb **Solo (1 gracz)** działa w pełni lokalnie (`localStorage`), a przyciski Multi pokazują instrukcję konfiguracji.

## Konfiguracja Firebase (plan Spark)

1. Utwórz projekt w [Firebase Console](https://console.firebase.google.com/) na darmowym planie **Spark**.
2. Włącz **Authentication → Anonymous**.
3. Utwórz bazę **Cloud Firestore** w trybie produkcyjnym.
4. Wklej reguły z pliku `firestore.rules` w zakładce **Firestore → Rules** i opublikuj.
5. Ustaw w `.env.local` (lub w ustawieniach Vercel):
   - `NEXT_PUBLIC_FIREBASE_API_KEY`
   - `NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN`
   - `NEXT_PUBLIC_FIREBASE_PROJECT_ID`
   - `NEXT_PUBLIC_FIREBASE_STORAGE_BUCKET`
   - `NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID`
   - `NEXT_PUBLIC_FIREBASE_APP_ID`

## Uruchomienie i deploy na Vercel

```bash
npm install
npm run build
npm start
```

Na Vercel wskaż repozytorium, dodaj powyższe zmienne środowiskowe w **Project Settings → Environment Variables** i wykonaj deploy. Tryb Multi wymaga HTTPS (Vercel zapewnia go automatycznie) ze względu na kamerę selfie, WakeLock, haptykę i instalację PWA.
