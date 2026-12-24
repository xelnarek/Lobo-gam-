# LOBO Unity client

Unity-native game client for LOBO. The current Next.js application remains the production backend and rollback until a Unity WebGL build has been compiled, exercised on desktop/mobile and checked for feature parity.

## Target

- Editor: **6000.6.12f1 (Unity 6.7)**.
- First player target: WebGL 2, served from the existing Vercel project's `public/unity`.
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

The current menu build is deliberately marked Development while API parity, role privacy and full Unity Editor/WebGL validation are completed. Do not publish it as the final release build yet. The build script targets uncompressed WebGL output and Vercel has matching MIME headers for WebAssembly, JavaScript and data files. Unity requires a correct `application/wasm` response type for WebAssembly streaming, and compressed builds require matching `Content-Encoding` headers. See the [Unity Web deployment guide](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/webgl/building-distribution/deploying).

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


## Automatyczny build WebGL i podgląd Vercel

Workflow `.github/workflows/unity-webgl-preview.yml` buduje WebGL w Unity Editor, publikuje go jako **preview** Vercel pod ścieżką `/unity` i sprawdza, czy plik startowy gracza odpowiada HTTP 200. Nie zmienia domeny produkcyjnej.

Przed uruchomieniem dodaj w GitHub:
**Settings → Secrets and variables → Actions → New repository secret**

Wymagane nazwy sekretów:
- **Unity Personal:** `UNITY_LICENSE` — zawartość aktywowanego pliku `.ulf`, plus `UNITY_EMAIL` i `UNITY_PASSWORD`.
- **Unity Professional:** `UNITY_SERIAL` — numer seryjny licencji, plus `UNITY_EMAIL` i `UNITY_PASSWORD`.
- `VERCEL_TOKEN` — token Vercel; jest już obecny w konfiguracji repozytorium.

Ustaw jedną z dwóch ścieżek licencji: Personal (`UNITY_LICENSE`) albo Professional (`UNITY_SERIAL`). Nie musisz dodawać obu.

Nie umieszczaj licencji, hasła ani tokenów w plikach repozytorium, issue, pull requestach ani rozmowie. Wartości wpisuj wyłącznie w GitHub Secrets. Po zapisaniu sekretów workflow uruchomi się po zmianie pliku w `Unity/Assets/**`, `Unity/Packages/**`, `Unity/ProjectSettings/**` lub `Unity/README.md`; można go też uruchomić ręcznie z **Actions → Unity WebGL preview → Run workflow**.

Jeśli licencja nie jest dostępna dla runnera, workflow zatrzyma się przed kompilacją i poda brakujące nazwy sekretów. Gdy build oraz test URL przejdą poprawnie, adres podglądu pojawi się w podsumowaniu uruchomienia GitHub Actions.
