# LOBO Unity client

This directory is the start of the Unity migration. It is intentionally separate from the current Next.js production application.

## Target

- Unity Editor: **6000.6.12f1 (Unity 6.7 LTS)**
- First target: WebGL 2, hosted by the existing Vercel project
- Later targets: Android and Windows
- Existing Next.js app remains the backend host for Gemini/OpenAI, Firebase, account/session APIs, TTS and archives.

## What is in this first migration slice

- `Assets/Scripts/Core/CaseDomain.cs`: Unity-independent C# investigation domain.
- `Assets/Scripts/Runtime/LoboUnityEntry.cs`: playable IMGUI prototype with actions, suspects, interviews, evidence, timeline, forensic checks and a three-part verdict.
- `Tools/SmokeTests`: .NET 8 regression harness for the deterministic domain rules.
- `Assets/Editor/LoboBuild.cs`: Unity menu command `LOBO > Build > WebGL`, outputs to repository `public/unity`.

This is a vertical slice, not yet a full port of the existing game. The sample case is a mechanics prototype. Current production scenarios, AI generation, login, Firebase multiplayer and TTS are not yet wired into the Unity client. Do not remove the existing React app until those integrations and parity checks are complete.

## Open in Unity

1. Install Unity Hub.
2. Install Editor version `6000.6.12f1` and add **Web Build Support**.
3. In Unity Hub choose **Add > Add project from disk** and select this `Unity` directory.
4. Open scene `Assets/Scenes/LOBO.unity`.
5. Press Play to run the local vertical slice.
6. Use **LOBO > Build > WebGL** to generate a static build in `../public/unity`.

The Unity editor/IL2CPP WebGL build must be run on a machine with the Unity Editor and Web Build Support installed. The .NET smoke tests do not need a Unity license or editor.

## Test the domain rules

From the repository root:

```bash
dotnet run --configuration Release --project Unity/Tools/SmokeTests/Lobo.SmokeTests.csproj
```

## Rollout plan

1. Stabilize the Unity domain model and migrate existing scenario schemas without changing the source of truth.
2. Add Unity HTTP clients for the current Next.js routes and Firebase identity/session.
3. Port the core game screens and accessibility/audio behavior.
4. Build and verify WebGL on desktop and mobile browsers.
5. Run scenario parity, auth, multiplayer and TTS tests.
6. Only then change the production entry route. The existing React app remains a rollback path until the replacement proves parity.
