# Lobo game — Tajne Akta Neo-Noir

Mroczna gra śledcza i imprezowa bez kart dla 1–12 graczy (PL). Aplikacja używa Next.js App Router, Gemini API i OpenAI API po stronie serwera, szyfrowania AES-256-GCM, Web Audio / Web Speech API, Canvas i opcjonalnego Firebase Firestore.

## Uruchom aplikację

**[LOBO GAME — otwórz działającą aplikację](https://lobo-gam.vercel.app)**

Aplikacja jest uruchomiona produkcyjnie na Vercel. Repozytorium GitHub przechowuje kod źródłowy; właściwy adres gry to powyższy link Vercel (nie GitHub Pages).

## Hosting — ważne

**Pełna wersja wymaga hostingu uruchamiającego Next.js i endpointy serwerowe. Rekomendowany hosting: Vercel.**

GitHub Pages obsługuje wyłącznie statyczne pliki. Nie uruchamia endpointów `POST /api/gm/*`, więc nie może obsłużyć generowania spraw przez AI ani serwerowego odszyfrowywania akt. GitHub pozostaje repozytorium kodu i miejscem kontroli zmian; Vercel buduje i uruchamia aplikację.

### Wdrożenie na Vercel

1. Połącz konto GitHub z Vercel i zaimportuj repozytorium `xelnarek/Lobo-gam-`.
2. Pozostaw wykryty framework **Next.js** oraz komendę budowania `npm run build`.
3. Ustaw wymagane zmienne środowiskowe dla Production (i Preview, jeśli potrzebujesz testowych wdrożeń).
4. Po wdrożeniu sprawdź adres `/api/health`. Endpoint zwraca wyłącznie stan konfiguracji, nigdy wartości sekretów.

## Klucze AI — synchronizacja GitHub → Vercel

Gra obsługuje dwóch dostawców po stronie serwera:
- `GEMINI_API_KEY` — podstawowy dostawca domyślny.
- `OPENAI_API_KEY` — drugi dostawca i automatyczny fallback.

Kod nigdy nie odczytuje kluczy z przeglądarki i nie używa prefiksu `NEXT_PUBLIC_`. Przy błędzie lub braku klucza pierwszego dostawcy próbuje drugiego. Zmienna `AI_PROVIDER` może ustawić kolejność: `gemini` albo `openai`. Modele można zmienić przez `GEMINI_MODEL` i `OPENAI_MODEL`.

### Sekrety repozytorium GitHub

W **Settings → Secrets and variables → Actions → Repository secrets** muszą istnieć dokładnie nazwane sekrety:
- `GEMINI_API_KEY`
- `OPENAI_API_KEY`
- `VERCEL_TOKEN` — token dostępu Vercel używany wyłącznie przez workflow synchronizacji.

Workflow `.github/workflows/sync-vercel-secrets.yml` kopiuje oba klucze jako sekrety do środowisk **Production** i **Preview** projektu Vercel, a następnie wykonuje produkcyjny deploy. Workflow jest uruchamiany ręcznie z zakładki **Actions → Sync AI secrets to Vercel & deploy → Run workflow**. Wartości kluczy nie są wypisywane w logach.

Po zmianie któregokolwiek klucza uruchom ten workflow ponownie. Nie umieszczaj kluczy w kodzie, plikach `.env.example`, logach, zrzutach ekranu ani zmiennych z prefiksem `NEXT_PUBLIC_`.

## Zmienne środowiskowe

Skopiuj `.env.example` do `.env.local` podczas pracy lokalnej. Na Vercel możesz ustawić zmienne bezpośrednio w **Project Settings → Environment Variables**.

- `GEMINI_API_KEY` — klucz Gemini (serwer).
- `GEMINI_MODEL` — opcjonalny identyfikator modelu Gemini, domyślnie `gemini-helium`.
- `OPENAI_API_KEY` — klucz OpenAI (serwer).
- `OPENAI_MODEL` — opcjonalny identyfikator modelu OpenAI, domyślnie `gpt-4.1-mini`.
- `AI_PROVIDER` — preferowany dostawca: `gemini` lub `openai`; domyślnie `gemini`.
- `APP_SECRET` — wymagany, stały i losowy sekret AES-256-GCM. Zmiana klucza uniemożliwia odszyfrowanie danych zaszyfrowanych poprzednim kluczem. Wygeneruj np. poleceniem `openssl rand -base64 32`.
- `UPSTASH_REDIS_REST_URL` i `UPSTASH_REDIS_REST_TOKEN` — zalecane w produkcji dla współdzielonego, atomowego limitowania zapytań AI pomiędzy instancjami Vercel.
- `NEXT_PUBLIC_FIREBASE_*` — opcjonalna konfiguracja Firebase dla trybu Multi (2–12 graczy). Są to dane konfiguracyjne klienta Firebase, nie klucze AI.

Bez Firebase tryb Multi (pokoje online) jest niedostępny; Solo i Pass & Play zapisują lokalne postępy w przeglądarce. Tryb awaryjny Solo jest generowany po stronie serwera i wymaga `APP_SECRET`.

Tryb Multi wymaga Firebase Authentication (Anonymous) i Cloud Firestore. Serwer weryfikuje podpis ID tokenu Firebase, a żądania tworzenia spraw, zwrotów akcji i finału dla pokoju dodatkowo sprawdzają, czy token należy do gospodarza wskazanego przez dokument pokoju. Reguły Firestore ograniczają zapis działań i zdarzeń do aktywnych uczestników; prywatne dokumenty `secrets` są czytelne tylko przez właściciela UID. Lista pokoi nie jest dostępna do enumeracji. Głosy trafiają do podkolekcji `votes`: w trybie tajnym widzi je gospodarz i właściciel, a w trybie jawnym uczestnicy pokoju.

## Konfiguracja Firebase (plan Spark)

1. Utwórz projekt w [Firebase Console](https://console.firebase.google.com/) na darmowym planie Spark.
2. Włącz **Authentication → Sign-in method → Anonymous**.
3. Utwórz bazę **Cloud Firestore**.
4. Opublikuj aktualną zawartość pliku `firestore.rules` w zakładce **Firestore → Rules**. Po każdej późniejszej zmianie reguł w repozytorium opublikuj je ponownie w Firebase Console — sam commit nie aktualizuje reguł działającej bazy.
5. Ustaw w Vercel lub `.env.local`:
   - `NEXT_PUBLIC_FIREBASE_API_KEY`
   - `NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN`
   - `NEXT_PUBLIC_FIREBASE_PROJECT_ID`
   - `NEXT_PUBLIC_FIREBASE_STORAGE_BUCKET`
   - `NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID`
   - `NEXT_PUBLIC_FIREBASE_APP_ID`

## Lokalne uruchomienie

Wymagany Node.js 24.x.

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
3. Testy regresji silnika: konfiguracja i podpis Firebase, archiwum lokalne, szyfrowanie AES-GCM/AAD, przejścia faz gry, punktacja, konfrontacje, Pass & Play, katalog spraw awaryjnych i zwroty akcji.
4. Testy jednostkowe.
5. Produkcyjny build Next.js.

Zielony pipeline potwierdza testy i kompilację. Nie zastępuje testu na żywo z prawdziwymi kluczami AI, skonfigurowanym projektem Firebase, opublikowanymi regułami Firestore i dwoma urządzeniami.
