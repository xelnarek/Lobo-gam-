import assert from "node:assert/strict";
import { existsSync, readFileSync } from "node:fs";

const read = (path) => readFileSync(path, "utf8");
const projectVersion = read("Unity/ProjectSettings/ProjectVersion.txt").trim();
assert.equal(projectVersion, "m_EditorVersion: 6000.6.12f1", "Unity editor version must stay pinned");

const manifest = JSON.parse(read("Unity/Packages/manifest.json"));
assert.ok(manifest.dependencies && typeof manifest.dependencies === "object", "Unity package manifest must be valid JSON");
for (const name of ["audio", "jsonserialize", "particlesystem", "physics", "uielements", "unitywebrequest", "unitywebrequestaudio"]) {
  const key = `com.unity.modules.${name}`;
  assert.ok(manifest.dependencies[key], `Missing Unity player dependency: ${key}`);
}

const firebase = JSON.parse(read("Unity/Assets/Resources/LoboFirebaseConfig.json"));
assert.ok(firebase.projectId && firebase.apiKey && firebase.authDomain, "public Firebase config must include the web app fields");

const vercel = JSON.parse(read("vercel.json"));
assert.ok(Array.isArray(vercel.headers), "Vercel must define static Unity headers");
assert.ok(vercel.headers.some((item) => item.source.includes("\\.wasm")), "WebAssembly MIME header must be configured");
assert.ok(vercel.headers.some((item) => item.source.includes("\\.js")), "Unity loader JavaScript MIME header must be configured");
assert.ok(vercel.rewrites?.some((item) => item.source === "/unity" && item.destination === "/unity/index.html"), "Unity entry route must resolve to index.html");
assert.ok(vercel.headers.some((item) => item.source === "/unity/index.html" && item.headers?.some((header) => header.key === "Cache-Control" && header.value.includes("no-store"))), "Unity entry HTML must not be cached across player updates");
assert.ok(vercel.headers.filter((item) => item.source.includes("wasm") || item.source.includes(".js") || item.source.includes(".data")).every((item) => item.headers?.some((header) => header.key === "Cache-Control" && !header.value.includes("immutable"))), "Unity assets with stable filenames must not be cached as immutable");

const shell = read("Unity/Assets/Scripts/Runtime/LoboUnityShell.cs");
const desk = read("Unity/Assets/Scripts/Runtime/LoboDesk.cs");
const experience = read("Unity/Assets/Scripts/Runtime/LoboExperience.cs");
const deskRuntime = desk + "\n" + experience;
const rules = read("Unity/Assets/Scripts/Runtime/LoboClientRules.cs");
const palettes = read("Unity/Assets/Scripts/Runtime/LoboThemePalettes.cs");
const story = read("Unity/Assets/Scripts/Runtime/LoboStoryEngine.cs");
const save = read("Unity/Assets/Scripts/Runtime/LoboSaveStore.cs");
const textures = read("Unity/Assets/Scripts/Runtime/LoboTextures.cs");
const audio = read("Unity/Assets/Scripts/Runtime/LoboAudioEngine.cs");
const themeTss = read("Unity/Assets/Resources/LoboTheme.tss");
const contracts = read("Unity/Assets/Scripts/Services/LoboContracts.cs");
const api = read("Unity/Assets/Scripts/Services/LoboApiClient.cs");
const auth = read("Unity/Assets/Scripts/Services/LoboFirebaseClient.cs");
const tts = read("Unity/Assets/Scripts/Services/LoboTtsClient.cs");
const build = read("Unity/Assets/Editor/LoboBuild.cs");

for (const required of [
  "UnityEngine.UIElements",
  "BuildNoirEnvironment",
  "CreateCase",
  "Interrogate",
  "ConfrontSuspect",
  "ScanSuspect",
  "RequestTwist",
  "SubmitFinale",
  "DrawPassAndPlay",
  "UnsealCurrentSeat",
  "CreateNoirGrain",
  "CreateThreadLine",
  "CreateEvidencePin",
  "LoboTtsClient",
  "SpeakNarration",
]) {
  assert.ok(shell.includes(required), `Unity shell is missing ${required}`);
}

for (const requiredExperience of [
  "LoboAudioEngine",
  "ApplyThemePalette",
  "BuildNewspaperEdition",
  "DrawIntroSequence",
  "ResumeSavedCase",
  "SaveCurrentProgress",
  "RunBoardAnalysis",
  "ExecuteSabotage",
  "RebuildDynamicThreads3D",
  "DrawNewspaperEditionCard",
]) {
  assert.ok(experience.includes(requiredExperience), `Unity experience runtime is missing ${requiredExperience}`);
}

for (const requiredDesk of [
  "RebuildDynamicThreads3D",
  "RunBoardAnalysis",
  "EnsureDispatchEpisode",
  "ResolvePassPlayBallot",
  "ExecuteSabotage",
  "SaveCurrentProgress",
  "ResumeSavedCase",
  "DrawIntroSequence",
  "GetSuspectPortrait",
]) {
  assert.ok(deskRuntime.includes(requiredDesk), `Unity desk/experience runtime is missing ${requiredDesk}`);
}

for (const requiredRule of ["ResolveVotes", "ApplySabotage", "CanSabotage", "HeartbeatBpm", "VignetteAlpha"]) {
  assert.ok(rules.includes(requiredRule), `LoboClientRules is missing ${requiredRule}`);
}
for (const requiredPalette of ["prl", "classic", "spy", "wesele", "biuro", "rod", "hotel", "horror", "occult", "scifi", "cyber", "fantasy", "custom"]) {
  assert.ok(palettes.includes(`"${requiredPalette}"`), `LoboThemePalettes is missing theme ${requiredPalette}`);
}
for (const requiredStory of ["AnalyzeBoard", "BuildDispatchEpisode", "BuildNewspaperEdition", "ApplyConfrontation", "MoodLabelPl"]) {
  assert.ok(story.includes(requiredStory), `LoboStoryEngine is missing ${requiredStory}`);
}
assert.ok(shell.includes("LoboStoryEngine.ApplyApproach") && shell.includes("LoboStoryEngine.ApplyConfrontation"),
  "Unity investigations must update witness psychology from server-verified actions");
assert.ok(shell.includes("MoodLabelPl") && shell.includes("MoodHintPl"),
  "Unity witness cards must display the current evidence-based mood");
assert.ok(experience.includes("RebuildDynamicThreads3D();"),
  "Unity board analysis must refresh the highlighted 3D evidence links");
assert.ok(save.includes("ComputeChecksum") && save.includes("pass_play"), "LoboSaveStore must checksum saves and exclude pass_play tokens");
assert.ok(textures.includes("CreateWood") && textures.includes("CreateCork") && textures.includes("CreateRainStreaks") && textures.includes("CreatePortrait"), "LoboTextures must provide procedural materials");
assert.ok(audio.includes("AudioClip.Create") && audio.includes("PlayStamp") && audio.includes("PlayGavel"), "LoboAudioEngine must synthesize procedural WebGL-safe audio");
assert.ok(audio.includes("UnlockOnUserGesture") && shell.includes("_experienceAudio?.UnlockOnUserGesture"), "Unity WebGL audio must unlock from the first user gesture");
assert.ok(audio.includes("StopAll") && experience.includes("_experienceAudio?.StopAll()"), "Unity procedural audio must stop when the client is disabled");
assert.ok(themeTss.includes(".lobo-newspaper") && themeTss.includes(".lobo-stamp") && themeTss.includes(".lobo-suspect-card"), "LoboTheme.tss must define neo-noir UI classes");

// Guard .meta files exist for every new Unity runtime script.
for (const script of [
  "Unity/Assets/Scripts/Runtime/LoboThemePalettes.cs.meta",
  "Unity/Assets/Scripts/Runtime/LoboStoryEngine.cs.meta",
  "Unity/Assets/Scripts/Runtime/LoboSaveStore.cs.meta",
  "Unity/Assets/Scripts/Runtime/LoboTextures.cs.meta",
  "Unity/Assets/Scripts/Runtime/LoboAudioEngine.cs.meta",
  "Unity/Assets/Scripts/Runtime/LoboExperience.cs.meta",
]) {
  assert.ok(existsSync(script), `Missing Unity .meta file: ${script}`);
}

for (const endpoint of ["api/gm/intro", "api/gm/twist", "api/gm/finale"]) {
  assert.ok(api.includes(endpoint), `Unity API bridge is missing ${endpoint}`);
}
assert.ok(shell.includes("api/gm/unseal"), "private role reveal must use the server unseal endpoint");
assert.ok(auth.includes("accounts:signUp"), "Pass & Play needs Firebase anonymous identities");
assert.ok(auth.includes("idToken"), "Firebase ID tokens must be retained for seat verification");
assert.ok(tts.includes("api/tts") && tts.includes("AudioType.WAV"), "Unity must use the existing server-side TTS endpoint");
assert.ok(shell.includes("_settings.subtitlesOnly") && shell.includes("_settings.speechRate"), "Unity narrator must respect audio settings");
assert.ok(contracts.includes("solutionBlob") && contracts.includes("votes"), "C# finale contract must include sealed solution and votes");
assert.ok(build.includes('"public", "unity"') && build.includes("BuildTarget.WebGL"), "editor build must target the Vercel Unity static directory");

const forbiddenPlayerFiles = [
  "Unity/Assets/Scripts/Core/CaseDomain.cs",
  "Unity/Assets/Scripts/Runtime/LoboUnityEntry.cs",
];
for (const path of forbiddenPlayerFiles) {
  assert.equal(existsSync(path), false, `development sample must not ship in Unity Assets: ${path}`);
}
for (const [path, source] of [
  ["Unity/Assets/Scripts/Runtime/LoboUnityShell.cs", shell],
  ["Unity/Assets/Scripts/Runtime/LoboDesk.cs", desk],
  ["Unity/Assets/Scripts/Runtime/LoboClientRules.cs", rules],
  ["Unity/Assets/Scripts/Runtime/LoboThemePalettes.cs", palettes],
  ["Unity/Assets/Scripts/Runtime/LoboStoryEngine.cs", story],
  ["Unity/Assets/Scripts/Runtime/LoboSaveStore.cs", save],
  ["Unity/Assets/Scripts/Runtime/LoboTextures.cs", textures],
  ["Unity/Assets/Scripts/Runtime/LoboAudioEngine.cs", audio],
  ["Unity/Assets/Scripts/Runtime/LoboExperience.cs", experience],
  ["Unity/Assets/Scripts/Services/LoboContracts.cs", contracts],
  ["Unity/Assets/Scripts/Services/LoboApiClient.cs", api],
  ["Unity/Assets/Scripts/Services/LoboFirebaseClient.cs", auth],
]) {
  assert.ok(!source.includes("CorrectSuspectId"), `hardcoded answer key leaked into player source: ${path}`);
  assert.ok(!source.includes("CorrectMethod"), `hardcoded method answer leaked into player source: ${path}`);
  assert.ok(!source.includes("CorrectMotive"), `hardcoded motive answer leaked into player source: ${path}`);
}

console.log("verify-unity-structure: OK");
