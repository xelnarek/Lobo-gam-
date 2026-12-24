# LOBO Unity client

Unity-native game client for LOBO. The current Next.js application remains the production backend and rollback until a Unity WebGL build has been compiled, exercised on desktop/mobile and checked for feature parity.

## Target

- Editor: **6000.6.12f1**.
- First player target: WebGL 2, served on Netlify from `public/unity`.
- Later targets: Android and Windows.
- Existing Next.js endpoints continue to own Gemini/OpenAI generation, sealed solutions, confrontation checks, final scoring, Firebase token verification, TTS and archives.

## Unity client currently implemented

- `Assets/Scripts/Runtime/LoboUnityShell.cs`: runtime UI Toolkit shell, responsive menu, case view, suspect/evidence panels, interrogations, scans, confrontations, action-scene choices, interrogation-round choices and server-scored verdict.
- A generated 3D noir room: evidence desk, pinned board, red threads, paper files, amber point light, light flicker and floating dust.
- `Assets/Scripts/Services/LoboContracts.cs`: typed C# payloads for existing intro/twist/finale/unseal endpoints.
- `Assets/Scripts/Services/LoboApiClient.cs`: same-origin HTTP bridge to the existing Next.js API. No Gemini/OpenAI key or solution key is placed in the Unity player.
- `Assets/Scripts/Services/LoboFirebaseClient.cs`: anonymous Firebase Identity Toolkit sessions for local Pass & Play seats. The existing `/api/gm/unseal` endpoint verifies each seat's own ID token before returning that seat's secret.
- `Assets/Scripts/Services/LoboTtsClient.cs`: server-generated Polish Gemini TTS playback for case introductions, witness responses, twists and the finale. Voice/rate/subtitles controls are in the Unity menu.
- Local Pass & Play supports separate identities, private role reveal and per-player votes. Remote Firestore rooms and online party modes still use the existing web client; their room/session transport has not yet been ported.
- Sample deterministic rule fixtures live only under `Tools/SmokeTests`; they are not in the Unity player and do not contain runtime answer keys.

## Build in Unity

1. Install Unity Hub.
2. Install Editor `6000.6.12f1` and **Web Build Support**.
3. In Unity Hub choose **Add > Add project from disk** and select this `Unity` directory.
4. Open `Assets/Scenes/LOBO.unity`.
5. Press Play to run the runtime shell.
6. Use **LOBO > Build > WebGL** to output a build to `../public/unity`.

The WebGL preview is built without debugging. Production gameplay remains in Next.js until feature parity is verified. Netlify serves uncompressed WebAssembly as `application/wasm`. Compressed builds require matching `Content-Encoding` headers. See the [Unity Web deployment guide](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/webgl/building-distribution/deploying).

## Test the domain fixtures

From the repository root:

```bash
dotnet run --configuration Release --project Unity/Tools/SmokeTests/Lobo.SmokeTests.csproj
```

These .NET tests exercise only the deterministic sample rules. They do not replace opening the project in Unity Editor or building and testing a real WebGL player.

## Not yet ported to the Unity client

- Remote Firebase room creation/join, live multi-user room synchronization, auctions, votes over multiple devices and party/court/saboteur roles.
- Full Cloud SQL archive/history/profile surfaces.
- Advanced TTS settings and full ambient/SFX mixing from the existing app. Basic server TTS narration and subtitles-only are already connected.
- Final asset pass, cinematic animations and real WebGL build/device validation.

The Next.js app and its backend must remain available until these functions have Unity equivalents and parity tests. Production routing must not switch to `/unity` before that gate is met.


## Wdrożenie Netlify

Workflow `.github/workflows/unity-webgl-preview.yml` najpierw kompiluje i zapisuje niezależny artefakt WebGL. Dopiero po sukcesie kompilacji konfiguruje właściwy projekt Netlify i publikuje aplikację Next.js pod `/` i podgląd Unity pod `/unity/`. Po zmianie kodu Unity, skryptu konfiguracji Netlify lub workflow GitHub Actions uruchamia wdrożenie automatycznie. Zmiany w app i src także uruchamiają publikację.

W Settings → Secrets and variables → Actions → Repository secrets ustaw `NETLIFY_AUTH_TOKEN`, `UNITY_EMAIL`, `UNITY_PASSWORD` i jedno z `UNITY_LICENSE` lub `UNITY_SERIAL`. Przy pierwszej konfiguracji Netlify otrzymuje własny losowy klucz `APP_SECRET`. Kolejne wdrożenia zachowują go. Sprawy zaszyfrowane innym kluczem wymagają oryginalnego serwera. Skrypt `scripts/netlify-env.mjs` używa zmiennych aplikacji z GitHub Secrets i publicznej konfiguracji Firebase z repozytorium. Do pełnej funkcjonalności skonfiguruj Gemini, OpenAI, Firebase, SQL i Upstash zgodnie z .env.example. Nie dodawaj kluczy prywatnych do publicznych plików ani do zmiennych NEXT_PUBLIC_*.

Po kompilacji pobierz LOBO-Unity-WebGL z sekcji Artifacts danego uruchomienia. Paczka jest dostępna przez 14 dni. Po publikacji sprawdź /api/health, utworzenie sprawy, finał, lektora, dołączenie drugiego urządzenia do pokoju oraz zapis i odczyt archiwum. Sam status konfiguracji nie sprawdza poprawności danych logowania.

### Walidacja klienta

`LoboClientRules.cs` współdzieli reguły dostępności dowodów, limitów zwrotów, prześwietlenia alibi oraz skalowania dotykowego z zestawem .NET SmokeTests. Testy nie zastępują kompilacji Unity i testu użytkownika. Przy zmianie połączenia Netlify nie należy nadpisywać starej produkcji wersją Next.js bez sprawdzonego artefaktu WebGL; do tego czasu zachowujemy oba wejścia.

Bezpośredni build Netlify sprawdza `public/unity/unity-build.json` (commit i skróty SHA-256). Jeżeli katalog nie istnieje, pobiera publiczną paczkę z wydania `unity-webgl-<commit>` utworzonego przez GitHub Actions. Publikacja nie może użyć samego Next.js ani WebGL z innego commita. Przy braku paczki build kończy się błędem bez nadpisywania produkcji.

Aby nie zużywać kredytów produkcyjnych na każdy commit, publikacja live uruchamia się wyłącznie po świadomym `workflow_dispatch` z `publish_production=true`. Zwykły push buduje i pakuje zweryfikowany WebGL; podgląd draft nie przełącza wersji live, ale może być niedostępny, jeśli Netlify wstrzymało wszystkie deploye z powodu wykorzystania limitu.
