# Lobo game — Tajne Akta Neo-Noir

Mroczna gra śledcza i imprezowa bez kart dla 1–12 graczy (PL). Aplikacja używa Next.js App Router, Gemini API i OpenAI API po stronie serwera, szyfrowania AES-256-GCM, Web Audio / Web Speech API, Canvas i Firebase Firestore w trybie pokoi sieciowych.

## Uruchom aplikację

**[LOBO GAME — otwórz działającą aplikację](https://lobo-gam.vercel.app)**

Aplikacja jest wdrożona produkcyjnie na Vercel. Repozytorium GitHub przechowuje kod źródłowy; właściwy adres gry to powyższy link Vercel (nie GitHub Pages).

Lektor używany obecnie w interfejsie gry nadal korzysta z bezpłatnych polskich głosów systemowych/przeglądarkowych (`SpeechSynthesis`). W repozytorium jest też nowy serwerowy endpoint `POST /api/tts` oparty na Gemini TTS (`GEMINI_API_KEY` i opcjonalnie `GEMINI_TTS_MODEL`). Endpoint jest dostępny dla integracji, ale interfejs nie przełącza jeszcze automatycznie lektora na AI — domyślny głos systemowy pozostaje bezpłatny i nie generuje opłat API.

## Co wymaga konfiguracji online

Strona i serwer Next.js mogą działać bez Firebase. Bez konfiguracji Firebase wyłączone są jednak pokoje sieciowe dla 2–12 graczy. Bez kluczy Gemini/OpenAI aplikacja używa wbudowanych spraw rezerwowych zamiast generowania AI.

Sprawdź `/api/health`. Endpoint zwraca status AI, Firebase, dostępności multiplayer i nazwy brakujących zmiennych — nigdy wartości kluczy. Dla archiwum w chmurze dodano `/api/archive`; ta funkcja wymaga zewnętrznej bazy PostgreSQL i zmiennych `SQL_HOST`, `SQL_USER`, `SQL_PASSWORD`, `SQL_DB_NAME`. Bez nich lokalne archiwum przeglądarki działa dalej, ale zapis/odczyt archiwum konta w PostgreSQL pozostaje niedostępny.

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

1. Otwórz projekt Google AI Studio/Firebase o ID `gen-lang-client-0740045763`. Nie twórz nowego projektu ani nowej bazy.
2. W Firebase Console przejdź do **Authentication → Sign-in method → Anonymous** i włącz logowanie anonimowe.
3. W **Firestore** wybierz bazę o ID `ai-studio-lobogame-62531563-a326-4b04-b2c9-73a20b56b9e3` (AI Studio tworzy osobną bazę dla aplikacji).
4. W tej konkretnej bazie otwórz **Rules**, wklej zawartość pliku `firestore.rules` z repozytorium i kliknij **Publish**.
5. W **Project settings → General → Your apps** wybierz lub zarejestruj aplikację Web i skopiuj jej obiekt `firebaseConfig`.

### 2. Dodaj sekrety w GitHub

W **Settings → Secrets and variables → Actions → Repository secrets** dodaj:

**Wymagane klucze AI i token wdrożenia**
- `GEMINI_API_KEY`
- `OPENAI_API_KEY`
- `VERCEL_TOKEN` — token Vercel z uprawnieniami do projektu `lobo-gam-`.

**Wymagana konfiguracja Firebase dla pokoi sieciowych**
- `NEXT_PUBLIC_FIREBASE_API_KEY`
- `NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN`
- `NEXT_PUBLIC_FIREBASE_STORAGE_BUCKET`
- `NEXT_PUBLIC_FIREBASE_MESSAGING_SENDER_ID`
- `NEXT_PUBLIC_FIREBASE_APP_ID`

Identyfikator projektu `gen-lang-client-0740045763` i bazy `ai-studio-lobogame-62531563-a326-4b04-b2c9-73a20b56b9e3` jest już ustawiany automatycznie przez workflow — nie dodawaj ich jako sekretów.

Wartości `NEXT_PUBLIC_FIREBASE_*` są konfiguracją aplikacji webowej Firebase i będą widoczne w przeglądarce po kompilacji, zgodnie z konwencją Next.js. Nie są kluczami Gemini/OpenAI. Zasady dostępu do danych zabezpiecza Firestore Security Rules.

### 3. Zsynchronizuj i wdroż

Otwórz **Actions → Sync app configuration to Vercel & deploy → Run workflow** na gałęzi `main`.

Workflow:
- przekazuje klucze Gemini i OpenAI do Vercel jako sekrety;
- przekazuje pięć wartości konfiguracji aplikacji Web Firebase oraz ustawia właściwy projekt i dedykowaną bazę AI Studio;
- odrzuca częściową konfigurację Firebase;
- uruchamia nowy produkcyjny deploy.

Jeżeli nie dodasz konfiguracji Firebase, aplikacja nadal się wdroży, ale pokoje sieciowe pozostaną wyłączone. Po dodaniu lub zmianie któregokolwiek klucza uruchom workflow ponownie. Nie umieszczaj kluczy w kodzie, plikach `.env.example`, logach ani zrzutach ekranu.

## Zmienne środowiskowe

Skopiuj `.env.example` do `.env.local` podczas pracy lokalnej. Na Vercel możesz też ustawić zmienne bezpośrednio w **Project Settings → Environment Variables**.

- `GEMINI_API_KEY` — klucz Gemini (serwer); wymagany do użycia endpointu AI TTS `/api/tts` i generowania spraw przez Gemini.
- `GEMINI_MODEL` — opcjonalny identyfikator modelu generowania spraw, domyślnie `gemini-helium`.
- `GEMINI_TTS_MODEL` — opcjonalny model syntezy mowy, domyślnie `gemini-3.8-flash-tts`.
- `OPENAI_API_KEY` — klucz OpenAI (serwer).
- `OPENAI_MODEL` — opcjonalny identyfikator modelu OpenAI, domyślnie `gpt-4.1-mini`.
- `AI_PROVIDER` — preferowany dostawca: `gemini` lub `openai`; domyślnie `gemini`.
- `APP_SECRET` — wymagany, stały i losowy sekret AES-256-GCM. Zmiana klucza uniemożliwia odszyfrowanie danych zaszyfrowanych poprzednim kluczem. Wygeneruj np. poleceniem `openssl rand -base64 32`.
- `UPSTASH_REDIS_REST_URL` i `UPSTASH_REDIS_REST_TOKEN` — zalecane dla współdzielonego, atomowego limitowania zapytań AI pomiędzy instancjami Vercel.
- `NEXT_PUBLIC_FIREBASE_*` — konfiguracja Firebase dla trybu Multi (2–12 graczy); projekt i identyfikator bazy są wpisane do konfiguracji wdrożenia.
- `SQL_HOST`, `SQL_PORT`, `SQL_USER`, `SQL_PASSWORD`, `SQL_DB_NAME` — parametry PostgreSQL dla `/api/archive`; `SQL_ADMIN_USER` i `SQL_ADMIN_PASSWORD` są opcjonalnymi danymi do operacji migracyjnych Drizzle.

Tryby Solo i Pass & Play nie wymagają Firebase. Generowanie spraw przez AI wymaga co najmniej jednego klucza AI; bez niego wykorzystywany jest katalog spraw rezerwowych. Tryb Multi wymaga Firebase Authentication (Anonymous) i Cloud Firestore. Archiwum konta w chmurze wymaga dodatkowo PostgreSQL oraz utworzenia tabel z użyciem Drizzle (`bun run db:generate`, a po skonfigurowaniu bazy `bun run db:migrate`). Samo dodanie sekretów bez przygotowania schematu bazy nie uruchomi archiwum.

## Lokalne uruchomienie

Wymagany Node.js 24.x oraz Bun 1.x. Repozytorium używa jednego lockfile’a `bun.lock`; nie dodawaj ponownie `package-lock.json`.

```bash
bun install --frozen-lockfile
bun run dev
```

Kontrole przed wdrożeniem:

```bash
bun run lint
bun run typecheck
bunx --package=tsx@4.20.6 tsx scripts/verify-engine.ts
bunx --package=tsx@4.20.6 tsx --test src/lib/*.test.ts
bun run build
```

Generowanie i zastosowanie migracji PostgreSQL (po skonfigurowaniu `SQL_*`):

```bash
bun run db:generate
bun run db:migrate
```

## Automatyczne kontrole

GitHub Actions (`.github/workflows/quality.yml`) instaluje zależności z `bun.lock` przez `bun install --frozen-lockfile`, a następnie uruchamia ESLint, TypeScript, testy regresji silnika, testy jednostkowe i produkcyjny build Next.js. Vercel ma przypięty ten sam install command w `vercel.json`, więc nie próbuje używać nieaktualnego lockfile’a npm.

Zielony pipeline potwierdza testy i kompilację. Nie zastępuje testu na żywo z prawdziwymi kluczami AI, skonfigurowanym projektem Firebase, opublikowanymi regułami Firestore i dwoma urządzeniami.
