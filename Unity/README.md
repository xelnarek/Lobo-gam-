# LOBO Unity client

This directory is the start of the Unity migration. It is intentionally separate from the current Next.js production application.

## Target

- Unity Editor: **6000.6.12f1 (Unity 6.7 LTS)**
- First target: WebGL 2, hosted by the existing Vercel project
- Later targets: Android and Windows
- Existing Next.js app remains the backend host for Gemini/OpenAI, Firebase, account/session APIs, TTS and archives.

## What is in this first migration slice

- `Assets/Scripts/Core/CaseDomain.cs`: Unity-independent C# investigation domain.
- `Assets/Scripts/Runtime/LoboUnityEntry.cs`: playable IMGUI prototype with actions, suspects, interviews, evidence, timeline, forensic checks and a three-part verdict. Each decision starts unselected.
- `Assets/Scripts/Services/LoboApiClient.cs`: thin HTTP bridge for the existing `/api/gm/intro`, `/api/gm/twist` and `/api/gm/finale` endpoints. It never contains Gemini/OpenAI server keys.
- `Tools/SmokeTests`: .NET 8 regression harness for the deterministic domain rules.
- `Assets/Editor/LoboBuild.cs`: Unity menu command `LOBO > Build > WebGL`, outputs to repository `public/unity`.

This is a vertical slice, not yet a full port of the existing game. The sample case and its answer key are development fixtures only; the verdict must become server-authoritative before any release build. The API bridge accepts JSON payloads, but Unity does not yet build the full typed requests or display the AI responses. Current production scenarios, AI generation, login/Firebase identity, multiplayer, sealed solution handling, archive and TTS are not yet integrated into the Unity UI. Do not remove or replace the existing React app until those integrations and scenario-parity checks are complete.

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

1. Replace the local sample answer key with server-authoritative sealed solutions and a verdict submission.
2. Migrate the current scenario schemas and AI intro/twist/finale payloads into typed C# contracts.
3. Connect Firebase authentication/session identity and room state; keep all privileged secrets on the server.
4. Port the core game screens, accessibility, narration and TTS behavior.
5. Build and verify WebGL on desktop and mobile browsers; compare generated cases and outcomes with the current app.
6. Only then change the production entry route. The existing React app remains a rollback path until the replacement proves parity.
