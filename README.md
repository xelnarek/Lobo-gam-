# Lobo game — Tajne Akta Neo-Noir

Mroczna gra śledcza i imprezowa bez kart dla 1–12 graczy (PL). Aplikacja używa Next.js App Router, Gemini API po stronie serwera, szyfrowania AES-256-GCM, Web Audio / Web Speech API, Canvas i opcjonalnego Firebase Firestore.

## Uruchom aplikację

**[LOBO GAME — otwórz działającą aplikację](https://lobo-gam.vercel.app)**

Aplikacja jest uruchomiona produkcyjnie na Vercel. Repozytorium GitHub przechowuje kod źródłowy; właściwy adres gry to powyższy link Vercel (nie GitHub Pages).

## Hosting — ważne

**Pełna wersja wymaga hostingu uruchamiającego Next.js i endpointy serwerowe. Rekomendowany hosting: Vercel.**

GitHub Pages obsługuje wyłącznie statyczne pliki. Nie uruchamia endpointów `POST /api/gm/*`, więc nie może obsłużyć generowania spraw przez Gemini ani serwerowego odszyfrowywania akt. GitHub pozostaje repozytorium kodu i miejscem kontroli zmian; Vercel buduje i uruchamia aplikację.

### Wdrożenie na Vercel

1. Połącz konto GitHub z Vercel i zaimportuj repozytorium `xelnarek/Lobo-gam-`.
2. Pozostaw wykryty framework **Next.js** oraz domyślną komendę budowania `npm run build`.
3. Dodaj zmienne środowiskowe opisane niżej dla Production (i Preview, jeśli potrzebujesz testowych wdrożeń).
4. Wykonaj deploy. Po wdrożeniu sprawdź adres `/api/health`. Endpoint zwraca wyłącznie informacje o stanie konfiguracji, nigdy wartości sekretów.

## Zmienne środowiskowe

Skopiuj `.env.example` do `.env.local` podczas pracy lokalnej. Na Vercel dodaj je w **Project Settings → Environment Variables**.

- `GEMINI_API_KEY` — klucz Gemini, wymagany do generowania nowych spraw przez AI. Tylko po stronie serwera; nigdy jako `NEXT_PUBLIC_*`.
- `GEMINI_MODEL` — opcjonalny identyfikator modelu tekstowego (domyślnie `gemini-helium`).
- `APP_SECRET` — wymagany, stały i losowy sekret AES-256-GCM. Zmiana klucza uniemożliwia odszyfrowanie danych zaszyfrowanych poprzednim kluczem. Wygeneruj np. poleceniem `openssl rand -base64 32`.
- `UPSTASH_REDIS_REST_URL` i `UPSTASH_REDIS_REST_TOKEN` — zalecane w produkcji dla współdzielonego, atomowego limitowania zapytań Gemini pomiędzy instancjami Vercel. Bez nich działa tylko ograniczenie pamięciowe pojedynczej instancji.
- `NEXT_PUBLIC_FIREBASE_*` — opcjonalna konfiguracja Firebase dla trybu Multi (2–12 graczy). Są to dane konfiguracyjne klienta Firebase, nie klucz Gemini.

Nie umieszczaj `GEMINI_API_KEY` ani `APP_SECRET` w kodzie, repozytorium, zrzutach ekranu ani zmiennych z prefiksem `NEXT_PUBLIC_`.

Bez Firebase tryb Multi (pokoje online) jest niedostępny; Solo i Pass & Play zapisują lokalne postępy w przeglądarce. Tryb awaryjny Solo jest generowany po stronie serwera i nie działa bez połączenia z aplikacją. Generowanie akt w trybie Solo nadal korzysta z endpointu serwerowego: ustaw `GEMINI_API_KEY` dla generowania przez AI albo `APP_SECRET` dla bezpiecznego trybu awaryjnego opartego na sprawach wbudowanych.

Tryb Multi wymaga Firebase Authentication (Anonymous) i Cloud Firestore. Serwer weryfikuje podpis ID tokenu Firebase, a żądania tworzenia spraw, zwrotów akcji i finału dla pokoju dodatkowo sprawdzają, czy token należy do gospodarza wskazanego przez dokument pokoju. Reguły Firestore ograniczają zapis działań i zdarzeń do aktywnych uczestników; prywatne dokumenty `secrets` są czytelne tylko przez właściciela UID. Lista pokoi nie jest dostępna do enumeracji. Głosy trafiają do podkolekcji `votes`: w trybie tajnym widzi je gospodarz i właściciel, a w trybie jawnym uczestnicy pokoju.

## Konfiguracja Firebase (plan Spark)

1. Utwórz projekt w [Firebase Console](https://console.firebase.google.com/) na darmowym planie Spark.
2. Włącz **Authentication → Sign-in method → Anonymous**.
3. Utwórz bazę **Cloud Firestore**.
4. Opublikuj aktualną zawartość pliku `firestore.rules` w zakładce **Firestore → Rules**. Po każdej późniejszej zmianie reguł w repozytorium opublikuj je ponownie w Firebase Console — sam commit nie aktualizuje reguł działającej bazy.
5. Ustaw w Vercel lub `.env.local`. Dla produkcji dodaj także stały `APP_SECRET` i (zalecane) zmienne Upstash Redis:
   - `NEXT_PUBLIC_FIREBASE_API_KEY`
   - `NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN`
   - `NEXT_PUBLIC_FIREBASE_PROJECT_ID`
   - `NEXT_PUBLIC_FIREBASE_STORAGE_BUCKET`
   - `NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID`
   - `NEXT_PUBLIC_FIREBASE_APP_ID`

## Lokalne uruchomienie

Wymagany Node.js 24.x (Vercel i CI są ustawione na tę samą główną wersję).

```bash
npm ci
npm run dev
```

Kontrole przed wdrożeniem:

```bash
npm run lint
npm run typecheck
npm run build
```

Po uruchomieniu sprawdź `http://localhost:3000/api/health`.

## Automatyczne kontrole

GitHub Actions (`.github/workflows/quality.yml`) uruchamia na każdym pushu i pull requeście:

1. ESLint.
2. Kontrolę typów TypeScript.
3. `scripts/verify-engine.ts`: testy podpisu i konfiguracji Firebase, odporności lokalnego archiwum, szyfrowania AES-GCM/AAD, przejść faz gry, punktacji, konfrontacji, Pass & Play, 13 spraw awaryjnych i 30 zwrotów akcji.
4. Produkcyjny build Next.js.

Zielony pipeline potwierdza te testy i kompilację. Nie zastępuje testu na żywo z prawdziwym kluczem Gemini, skonfigurowanym projektem Firebase, opublikowanymi regułami Firestore i dwoma urządzeniami.
