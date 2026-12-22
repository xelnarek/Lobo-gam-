# Lobo game — Tajne Akta Neo-Noir

Mroczna gra śledcza i imprezowa bez kart dla 1–12 graczy (PL). Aplikacja używa Next.js App Router, Gemini API i OpenAI API po stronie serwera, szyfrowania AES-256-GCM, Web Audio / Web Speech API, Canvas i Firebase Firestore w trybie pokoi sieciowych.

## Uruchom aplikację

**[LOBO GAME — otwórz działającą aplikację](https://lobo-gam.vercel.app)**

Aplikacja jest wdrożona produkcyjnie na Vercel. Repozytorium GitHub przechowuje kod źródłowy; właściwy adres gry to powyższy link Vercel (nie GitHub Pages).

## Co wymaga konfiguracji online

Strona i serwer Next.js mogą działać bez Firebase. Bez konfiguracji Firebase wyłączone są jednak pokoje sieciowe dla 2–12 graczy. Bez kluczy Gemini/OpenAI aplikacja używa wbudowanych spraw rezerwowych zamiast generowania AI.

Sprawdź `/api/health`. Endpoint zwraca status AI, Firebase, dostępności multiplayer i nazwy brakujących zmiennych — nigdy wartości kluczy.

## Hosting

Pełna wersja wymaga hostingu uruchamiającego Next.js i endpointy serwerowe. Rekomendowany hosting: Vercel.

GitHub Pages obsługuje wyłącznie statyczne pliki. Nie uruchamia endpointów `POST /api/gm/*`, więc nie może obsłużyć generowania spraw przez AI ani serwerowego odszyfrowywania akt.

## Klucze AI — synchronizacja GitHub → Vercel

Gra obsługuje dwóch dostawców po stronie serwera:
- `GEMINI_API_KEY` — podstawowy dostawca domyślny.
- `OPENAI_API_KEY` — drugi dostawca i automatyczny fallback.

Kod nie odczytuje kluczy z przeglądarki i nie używa prefiksu `NEXT_PUBLIC_`. Przy błędzie lub braku klucza pierwszego dostawcy próbuje drugiego. `AI_PROVIDER` może ustawić kolejność: `gemini` albo `openai`. Modele można zmienić przez `GEMINI_MODEL` i `OPENAI_MODEL`.

## Włączenie pełnego trybu online

### 1. Skonfiguruj Firebase

1. Utwórz projekt w [Firebase Console](https://console.firebase.google.com/) na darmowym planie Spark.
2. Włącz **Authentication → Sign-in method → Anonymous**.
3. Utwórz bazę **Cloud Firestore**.
4. Opublikuj aktualną zawartość pliku `firestore.rules` w zakładce **Firestore → Rules**.
5. W ustawieniach projektu Firebase skopiuj konfigurację aplikacji Web.

### 2. Dodaj sekrety w GitHub

W **Settings → Secrets and variables → Actions → Repository secrets** dodaj:

**Wymagane klucze AI i token wdrożenia**
- `GEMINI_API_KEY`
- `OPENAI_API_KEY`
- `VERCEL_TOKEN` — token Vercel z uprawnieniami do projektu `lobo-gam-`.

**Wymagana konfiguracja Firebase dla pokoi sieciowych**
- `NEXT_PUBLIC_FIREBASE_API_KEY`
- `NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN`
- `NEXT_PUBLIC_FIREBASE_PROJECT_ID`
- `NEXT_PUBLIC_FIREBASE_STORAGE_BUCKET`
- `NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID`
- `NEXT_PUBLIC_FIREBASE_APP_ID`

Wartości `NEXT_PUBLIC_FIREBASE_*` są konfiguracją aplikacji webowej Firebase i będą widoczne w przeglądarce po kompilacji, zgodnie z konwencją Next.js. Nie są kluczami Gemini/OpenAI. Zasady dostępu do danych zabezpiecza Firestore Security Rules.

### 3. Zsynchronizuj i wdroż

Otwórz **Actions → Sync app configuration to Vercel & deploy → Run workflow** na gałęzi `main`.

Workflow:
- przekazuje klucze Gemini i OpenAI do Vercel jako sekrety;
- przekazuje komplet 6 zmiennych Firebase do Vercel;
- odrzuca częściową konfigurację Firebase;
- uruchamia nowy produkcyjny deploy.

Jeżeli nie dodasz konfiguracji Firebase, aplikacja nadal się wdroży, ale pokoje sieciowe pozostaną wyłączone. Po dodaniu lub zmianie któregokolwiek klucza uruchom workflow ponownie. Nie umieszczaj kluczy w kodzie, plikach `.env.example`, logach ani zrzutach ekranu.

## Zmienne środowiskowe

Skopiuj `.env.example` do `.env.local` podczas pracy lokalnej. Na Vercel możesz też ustawić zmienne bezpośrednio w **Project Settings → Environment Variables**.

- `GEMINI_API_KEY` — klucz Gemini (serwer).
- `GEMINI_MODEL` — opcjonalny identyfikator modelu Gemini, domyślnie `gemini-helium`.
- `OPENAI_API_KEY` — klucz OpenAI (serwer).
- `OPENAI_MODEL` — opcjonalny identyfikator modelu OpenAI, domyślnie `gpt-4.1-mini`.
- `AI_PROVIDER` — preferowany dostawca: `gemini` lub `openai`; domyślnie `gemini`.
- `APP_SECRET` — wymagany, stały i losowy sekret AES-256-GCM. Zmiana klucza uniemożliwia odszyfrowanie danych zaszyfrowanych poprzednim kluczem. Wygeneruj np. poleceniem `openssl rand -base64 32`.
- `UPSTASH_REDIS_REST_URL` i `UPSTASH_REDIS_REST_TOKEN` — zalecane dla współdzielonego, atomowego limitowania zapytań AI pomiędzy instancjami Vercel.
- `NEXT_PUBLIC_FIREBASE_*` — konfiguracja Firebase dla trybu Multi (2–12 graczy).

Tryby Solo i Pass & Play nie wymagają Firebase. Generowanie spraw przez AI wymaga co najmniej jednego klucza AI; bez niego wykorzystywany jest katalog spraw rezerwowych. Tryb Multi wymaga Firebase Authentication (Anonymous) i Cloud Firestore.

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

## Automatyczne kontrole

GitHub Actions (`.github/workflows/quality.yml`) uruchamia na każdym pushu i pull requeście ESLint, TypeScript, testy regresji silnika, testy jednostkowe i produkcyjny build Next.js.

Zielony pipeline potwierdza testy i kompilację. Nie zastępuje testu na żywo z prawdziwymi kluczami AI, skonfigurowanym projektem Firebase, opublikowanymi regułami Firestore i dwoma urządzeniami.
