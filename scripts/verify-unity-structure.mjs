import assert from "node:assert/strict";
import { existsSync, readFileSync, readdirSync } from "node:fs";
import { createHash } from "node:crypto";
import { verifyJoannaCoat } from "./verify-joanna-coat.mjs";
import { verifyMichalGarage } from "./verify-michal-garage.mjs";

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
const canonicalFirebase = JSON.parse(read("firebase-applet-config.json"));
assert.ok(canonicalFirebase.databaseId && canonicalFirebase.databaseId !== "(default)", "LOBO must use its dedicated Firestore database");
assert.equal(firebase.databaseId, canonicalFirebase.databaseId, "Unity online rooms must use the same named Firestore database as the web backend");
assert.equal(firebase.projectId, canonicalFirebase.projectId, "Unity and web must use the same Firebase project");

const vercel = JSON.parse(read("vercel.json"));
assert.ok(Array.isArray(vercel.headers), "Vercel must define static Unity headers");
assert.ok(vercel.headers.some((item) => item.source.includes("\\.wasm")), "WebAssembly MIME header must be configured");
assert.ok(vercel.headers.some((item) => item.source.includes("\\.js")), "Unity loader JavaScript MIME header must be configured");
assert.ok(vercel.rewrites?.some((item) => item.source === "/unity" && item.destination === "/unity/index.html"), "Unity entry route must resolve to index.html");
assert.ok(vercel.headers.some((item) => item.source === "/unity/index.html" && item.headers?.some((header) => header.key === "Cache-Control" && header.value.includes("no-store"))), "Unity entry HTML must not be cached across player updates");
assert.ok(vercel.headers.filter((item) => item.source.includes("wasm") || item.source.includes(".js") || item.source.includes(".data")).every((item) => item.headers?.some((header) => header.key === "Cache-Control" && !header.value.includes("immutable"))), "Unity assets with stable filenames must not be cached as immutable");

const shell = read("Unity/Assets/Scripts/Runtime/LoboUnityShell.cs");
const gameplayPresentation = read("Unity/Assets/Scripts/Runtime/LoboGameplayPresentation.cs");
assert.ok(gameplayPresentation.includes("_root.Insert(_root.IndexOf(_body), bar)"), "gameplay sections must stay outside scrolling case content");
assert.ok(shell.includes("DrawPrivateVoteCurtain(body)") && shell.indexOf("DrawPrivateVoteCurtain(body)") < shell.indexOf("DrawGameNavigation();"), "private ballot must suppress public case controls");
assert.ok(shell.includes("CanCommitActionScene(index") && shell.includes("_interrogationTimerFill.style.width"), "scene guards and live timer must be wired");
assert.ok(existsSync("Unity/Assets/Scripts/Runtime/LoboGameplayPresentation.cs.meta"), "new gameplay presentation Unity metadata must exist");
const cinematic=read("Unity/Assets/Scripts/Runtime/LoboCinematicOffice.cs");
assert.ok(shell.includes("BuildCinematicOfficeProps(brass, paper, wood)") && shell.includes("DrawOfficeStations(body)"),"office graphics must be connected to the player");
assert.ok(shell.indexOf("DrawPrivateVoteCurtain(body)") < shell.indexOf("DrawCaseSignal(body)"),"case effects must not overlay private ballots");
assert.ok(cinematic.includes("Resources.Load<GameObject>") && cinematic.includes("PresentationProgress"),"imported assets and reduced-motion transition must be wired");
for(const asset of ["chair.fbx","cabinet.fbx","television.fbx","chair_diffuse.jpg","cabinet_diffuse.jpg","television_diffuse.jpg","leather.jpg","plaster.jpg"]){
  const path="Unity/Assets/Resources/Art/Office/"+asset;
  assert.ok(existsSync(path) && existsSync(path+".meta"),"missing imported office asset "+asset);
  assert.ok(readFileSync(path).length>1000,"empty imported office asset "+asset);
}
assert.ok(shell.includes("TryPlayPreparedClip") && shell.includes("if(UsesVercelNarration())"),"Vercel uses prepared recordings or captions without new paid speech requests");
const desk = read("Unity/Assets/Scripts/Runtime/LoboDesk.cs");
const rules = read("Unity/Assets/Scripts/Runtime/LoboClientRules.cs");
const palettes = read("Unity/Assets/Scripts/Runtime/LoboThemePalettes.cs");
const story = read("Unity/Assets/Scripts/Runtime/LoboStoryEngine.cs");
const save = read("Unity/Assets/Scripts/Runtime/LoboSaveStore.cs");
const textures = read("Unity/Assets/Scripts/Runtime/LoboTextures.cs");
const estateScenery = read("Unity/Assets/Scripts/Runtime/LoboEstateScenery.cs");
const adventure3d = read("Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs");
const adventureVisualFx = read("Unity/Assets/Scripts/Runtime/LoboAdventureVisualFX.cs");
const audio = read("Unity/Assets/Scripts/Runtime/LoboAudioEngine.cs");
const lab = read("Unity/Assets/Scripts/Runtime/LoboLabEngine.cs");
const officeInteract = read("Unity/Assets/Scripts/Runtime/LoboOfficeInteract.cs");
const themeTss = read("Unity/Assets/Resources/LoboTheme.tss");
const contracts = read("Unity/Assets/Scripts/Services/LoboContracts.cs");
const api = read("Unity/Assets/Scripts/Services/LoboApiClient.cs");
const auth = read("Unity/Assets/Scripts/Services/LoboFirebaseClient.cs");
assert.ok(auth.slice(auth.indexOf("IEnumerator CreateRemoteRoom"), auth.indexOf("IEnumerator JoinRemoteRoom")).includes('\\"updatedAt\\":{\\"integerValue\\":\\"'), "native room creation must match the published Firestore required timestamp");
assert.ok(desk.includes("_api.CreateCase(StripEmptyOptional(JsonUtility.ToJson(request))"), "remote intro must omit empty optional presetId");
assert.ok(auth.includes('":runQuery"') && !auth.includes('"/players?pageSize=20"'), "native roster must use authorized structured query rather than listDocuments");
const tts = read("Unity/Assets/Scripts/Services/LoboTtsClient.cs");
const build = read("Unity/Assets/Editor/LoboBuild.cs");
const webBridge = read("Unity/Assets/Plugins/WebGL/LoboViewport.jslib");
assert.ok(build.includes("PlayerInvite.js.txt") && webBridge.includes("LoboOpenRoomInvite") && desk.includes("LoboOpenRoomInvite(_remoteRoom.Code)"), "room invites must be bridged to the native browser controls");
assert.ok(shell.includes("DrawActiveRoomBanner(_root)") && desk.includes("KOD: " + '"'), "room code must be visible outside the scrolling lobby");
const creation = auth.slice(auth.indexOf("IEnumerator CreateRemoteRoom"), auth.indexOf("IEnumerator JoinRemoteRoom"));
assert.ok(creation.includes("onSuccess?.Invoke(created)") && !creation.includes("yield return FetchRemoteRoom"), "successful creation must show the code even if roster refresh is delayed");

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
  "CreateEvidencePin",
  "LoboTtsClient",
  "SpeakNarration",
  "LoboAudioEngine",
  "ApplyThemePalette",
  "BuildNewspaperEdition",
  "DrawIntroSequence",
  "ResumeSavedCase",
  "DrawArchive",
  "DrawCloudArchivePanel",
  "DrawRemoteRoomsPanel",
]) {
  assert.ok(shell.includes(required), `Unity shell is missing ${required}`);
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
  "DrawArchive",
  "DrawCloudArchivePanel",
  "DrawRemoteRoomsPanel",
  "ApplyGraphics",
  "UpdateThemeLighting",
  "TextureDesk",
  "CameraComposition",
]) {
  assert.ok(desk.includes(requiredDesk), `Unity desk partial is missing ${requiredDesk}`);
}

assert.ok(existsSync("app/api/gm/catalog/route.ts"), "Public GET /api/gm/catalog route must exist");
assert.ok(existsSync("src/lib/fallback-cases-unity.ts"), "Curated Unity chronicles file must exist");

for (const requiredRule of ["ResolveVotes", "ApplySabotage", "CanSabotage", "HeartbeatBpm", "VignetteAlpha", "StartingActionBudget", "CanSpendActions", "CanFinalizeSolo", "InterrogationSeconds"]) {
  assert.ok(rules.includes(requiredRule), `LoboClientRules is missing ${requiredRule}`);
}
for (const requiredPalette of ["prl", "classic", "spy", "wesele", "biuro", "rod", "hotel", "horror", "occult", "scifi", "cyber", "fantasy", "custom"]) {
  assert.ok(palettes.includes(`"${requiredPalette}"`), `LoboThemePalettes is missing theme ${requiredPalette}`);
}
assert.ok(story.includes("NormalizeKeyword"), "LoboStoryEngine must normalize Polish inflections when comparing evidence");
for (const requiredStory of ["AnalyzeBoard", "BuildDispatchEpisode", "BuildNewspaperEdition", "ApplyConfrontation", "MoodLabelPl"]) {
  assert.ok(story.includes(requiredStory), `LoboStoryEngine is missing ${requiredStory}`);
}
assert.ok(save.includes("ComputeChecksum") && save.includes("pass_play") && save.includes("actionsRemaining") && save.includes("uvScannedEvidence"), "LoboSaveStore must checksum saves, track action budget, persist UV scans, and exclude pass_play tokens");
assert.ok(save.includes("Append(payload, state.caseJson)") && save.includes("elapsedSeconds") && save.includes("interrogationRemainingSeconds"), "LoboSaveStore must protect sealed case data and resume timers");
assert.ok(textures.includes("CreateWood") && textures.includes("CreateCork") && textures.includes("CreateRainStreaks") && textures.includes("CreatePortrait"), "LoboTextures must provide procedural materials");
assert.ok(textures.includes("CreateEstateSurfaceDetail") && textures.includes("case 0:") && textures.includes("case 3:"), "Adventure must provide distinct procedural concrete, metal, timber, fabric and foliage surface maps");
assert.ok(textures.includes("CreateEstateSurfaceNormal") && textures.includes("TextureFormat.RGBA32, true, true"), "Adventure must generate linear mipmapped tangent-space normal maps");
assert.ok(estateScenery.includes("EstateSurfaceNormalTexture") && estateScenery.includes('SetTexture("_BumpMap",normal)') && estateScenery.includes("_estateDetailNormalTextures.Clear()"), "estate materials must bind cached normal maps and release them with the scene");
assert.ok(estateScenery.includes('EnableKeyword("_NORMALMAP")') && estateScenery.includes('SetFloat("_BumpScale"'), "Standard materials must enable and scale their tangent-space normal maps");
assert.ok(estateScenery.includes("bool suppliedAlbedo=material.mainTexture!=null") && estateScenery.includes("if(normal==null)"), "normal relief must also be added to authored albedo materials without overwriting existing normal maps");
const adventureEstate = read("Unity/Assets/Scripts/Runtime/LoboAdventureEstate.cs");
assert.ok(adventureEstate.includes("BuildEstateGroundTreatment();") && estateScenery.includes("private void BuildEstateGroundTreatment()"), "estate walkways must receive segmented kerbs, slab joints and drainage geometry");
assert.ok(estateScenery.includes("FacadeBatch(\"Osiedle / segmentowane krawężniki\"") && estateScenery.includes("FacadeBatch(\"Osiedle / kratki odpływowe\""), "street treatment must batch repeated geometry into a small number of meshes");
assert.ok(adventure3d.includes("ApplyEstateMaterialDetail(material,color)") && adventure3d.includes("AdventureTextureSize(256)"), "Adventure blocks and large surfaces must use adaptive texture quality");
assert.ok(adventure3d.includes("fogDensity = .0105f") && adventure3d.includes("ambientSkyColor=new Color(.50f,.58f,.72f)"), "Adventure lighting must preserve readable night contrast");
assert.ok(adventureVisualFx.includes("_keyLight.intensity=1.04f") && adventureVisualFx.includes("_keyLight.shadowNormalBias=.16f"), "Adventure key light and shadow contact must stay tuned");
assert.ok(audio.includes("AudioClip.Create") && audio.includes("PlayStamp") && audio.includes("PlayGavel"), "LoboAudioEngine must synthesize procedural WebGL-safe audio");
assert.ok(!audio.includes("BuildRainClip") && !audio.includes("_rainSource") && !shell.includes("ambient_vol") && !desk.includes("_ambientEnabled"), "ambient rain loop must stay removed from Unity audio and settings");
assert.ok(audio.includes("UnlockOnUserGesture") && shell.includes("_audio?.UnlockOnUserGesture"), "Unity WebGL audio must unlock from the first user gesture");
assert.ok(lab.includes("FindTimelineCollisions") && lab.includes("EvaluateDeductionReadiness"), "LoboLabEngine must analyze timeline collisions and deduction readiness");
assert.ok(officeInteract.includes("ScanEvidenceWithUv") && officeInteract.includes("PinLabDiscoveryThread") && officeInteract.includes('case "archive":') && officeInteract.includes('case "monitor":'), "3D office props and lab panel must support UV scans, collision pinning, archive, and monitor readout");
assert.ok(officeInteract.includes("UpdatePropHighlights3D") && officeInteract.includes("SyncBoard3DIfDirty") && officeInteract.includes("board_suspect:") && officeInteract.includes("board_evidence:"), "3D board must highlight desk props and handle interactive suspect/evidence cards");
assert.ok(desk.includes("board_suspect:") && desk.includes("board_evidence:") && desk.includes("UpdatePropHighlights3D"), "LoboDesk 3D corkboard must render interactive dossier cards and prop highlights");
assert.ok(cinematic.includes("DrawNarrationControls") && shell.includes("RegisterVoiceCue") && shell.includes("ReplayCurrentNarration") && shell.includes("witness-cracked"), "Polish voice cue bar and narration replay must be wired");
assert.ok(cinematic.includes('"monitor"') && desk.includes('"archive"'), "CRT monitor and archive cabinet must be tagged as interactive 3D props");
assert.ok(auth.includes("PublishRemoteLiveTwist") && auth.includes("PublishRemoteRunoff") && auth.includes("PublishRemoteFinale") && auth.includes("PostRemotePublicEvent"), "LoboFirebaseClient must sync live twists, publicEvents, runoff candidates, and online finale");
assert.ok(auth.includes("AppendRemoteSealedLeaks") && auth.includes("PostRemoteAction") && auth.includes("FlushRemoteActions") && auth.includes("FetchOwnRemoteSecretEnvelope"), "LoboFirebaseClient must support secret envelopes, sealed leaks, and covert action queue");
assert.ok(desk.includes("ResolveAndAdvanceRemoteVoting") && desk.includes("StartRemoteVotingFlow") && desk.includes("SubmitRemoteFinale"), "Unity Online room UI must support live voting, tie-breaker runoff, and shared finale");
assert.ok(desk.includes("FetchOnlineSecretAndLeaks") && desk.includes("SubmitRemoteActionFlow") && desk.includes("FlushRemoteActionsFlow"), "Unity Online room UI must deal secret roles, unseal leaks, and process covert action queue");
assert.ok(desk.includes("SaveFinaleToCloudArchive") && desk.includes("SaveRemoteFinaleToCloudArchive") && desk.includes("PostArchivePayloadWithIdentity"), "Finished Unity cases must auto-sync to the cloud archive");
assert.ok(themeTss.includes(".lobo-newspaper") && themeTss.includes(".lobo-stamp") && themeTss.includes(".lobo-suspect-card"), "LoboTheme.tss must define neo-noir UI classes");

// Guard .meta files exist for every new Unity runtime script.
for (const script of [
  "Unity/Assets/Scripts/Runtime/LoboThemePalettes.cs.meta",
  "Unity/Assets/Scripts/Runtime/LoboStoryEngine.cs.meta",
  "Unity/Assets/Scripts/Runtime/LoboSaveStore.cs.meta",
  "Unity/Assets/Scripts/Runtime/LoboTextures.cs.meta",
  "Unity/Assets/Scripts/Runtime/LoboAudioEngine.cs.meta",
]) {
  assert.ok(existsSync(script), `Missing Unity .meta file: ${script}`);
}

for (const endpoint of ["api/gm/intro", "api/gm/twist", "api/gm/finale", "api/gm/catalog", "api/archive"]) {
  assert.ok(api.includes(endpoint), `Unity API bridge is missing ${endpoint}`);
}
assert.ok(shell.includes("api/gm/unseal"), "private role reveal must use the server unseal endpoint");
assert.ok(auth.includes("accounts:signUp"), "Pass & Play needs Firebase anonymous identities");
assert.ok(auth.includes("idToken"), "Firebase ID tokens must be retained for seat verification");
assert.ok(auth.includes("CreateRemoteRoom") && auth.includes("JoinRemoteRoom") && auth.includes("SubmitRemoteVote"), "LoboFirebaseClient must provide Firestore REST room operations");
assert.ok(tts.includes("api/tts") && tts.includes("AudioType.WAV"), "Unity must use the existing server-side TTS endpoint");
assert.ok(shell.includes("_settings.subtitlesOnly") && shell.includes("_settings.speechRate"), "Unity narrator must respect audio settings");
assert.ok(contracts.includes("solutionBlob") && contracts.includes("votes") && contracts.includes("LoboArchiveResponse"), "C# contracts must include sealed solution, votes, and archive DTOs");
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
  ["Unity/Assets/Scripts/Runtime/LoboLabEngine.cs", lab],
  ["Unity/Assets/Scripts/Runtime/LoboOfficeInteract.cs", officeInteract],
  ["Unity/Assets/Scripts/Services/LoboContracts.cs", contracts],
  ["Unity/Assets/Scripts/Services/LoboApiClient.cs", api],
  ["Unity/Assets/Scripts/Services/LoboFirebaseClient.cs", auth],
]) {
  assert.ok(!source.includes("CorrectSuspectId"), `hardcoded answer key leaked into player source: ${path}`);
  assert.ok(!source.includes("CorrectMethod"), `hardcoded method answer leaked into player source: ${path}`);
  assert.ok(!source.includes("CorrectMotive"), `hardcoded motive answer leaked into player source: ${path}`);
}

const socialLife = read("Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs");
const socialAdventure = read("Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs");
const socialMenu = read("Unity/Assets/Scripts/Runtime/LoboAdventureMenuScene.cs");
const socialScenery = read("Unity/Assets/Scripts/Runtime/LoboEstateScenery.cs");
const socialRules = read("Unity/Assets/Scripts/Runtime/LoboAdventureRules.cs");
assert.ok(socialLife.includes("UpdateAmbientSocialLife") && socialLife.includes("EnsureKluskaBark"), "social routines and generated spatial dog bark must exist");
assert.ok(socialMenu.includes("CreateParkPavers") && socialMenu.includes("CreateWornEnamel") && socialMenu.includes("AdventureMenuSurface"), "menu materials must use textured Unity surfaces");
assert.ok(socialScenery.includes("estate-tomasz-pistol") && socialScenery.includes("DressTomasz") && socialScenery.includes("czarny płaszcz"), "Tomasz must be dressed and assigned the pistol clue");
assert.ok(socialRules.includes("RecoverTomaszPistol") && !socialRules.includes("Tomasz C. odzyskał gwizdek"), "Tomasz's persisted quest must be about the pistol");
assert.ok(socialAdventure.includes("private void LateUpdate()") && !socialAdventure.includes("ResetAdventureTouch();UpdateAdventureCamera();return;"), "adventure camera must update after movement in LateUpdate");
assert.ok(socialAdventure.includes("StyleAdventurePlate") && socialAdventure.includes("StyleAdventurePanel"), "in-game HUD uses the bevelled adventure UI system");
for(const asset of ["LoboAdventureSocialLife.cs.meta"]) {
  const path="Unity/Assets/Scripts/Runtime/"+asset;
  assert.ok(existsSync(path), "missing Unity metadata: "+asset);
}
console.log("verify-unity-structure: OK");

const director=read("Unity/Assets/Scripts/Runtime/LoboDirector.cs");
const field=read("Unity/Assets/Scripts/Runtime/LoboFieldInvestigation.cs");
assert.ok(director.includes("LoboMissionStep") && gameplayPresentation.includes("CurrentMissionStep") && shell.includes("DrawMissionShortcut(body)"),"investigation director must be wired across local modes");
assert.ok(cinematic.includes("LoboNarrationPolicy.PreparedOnly") && cinematic.includes("NarrationAllowed()") && director.includes(".workers.dev"),"Cloudflare narration must use prepared clips without paid API");
const controls=read("Unity/Assets/Scripts/Runtime/LoboControlCenter.cs");
assert.ok(shell.includes("!NarrationAllowed()") && controls.includes("ApplyPlaybackSettings"),"replaying narration must honor mute/privacy and live volume settings");
for(const asset of ["field_camera.fbx","field_camera_diffuse.jpg","field_lamp.fbx","field_lamp_diffuse.jpg"]){
  const path="Unity/Assets/Resources/Art/Field/"+asset;
  assert.ok(existsSync(path)&&existsSync(path+".meta")&&readFileSync(path).length>1000,"missing field scenery "+asset);
}
assert.ok(field.includes('ImportFieldProp("field_camera"') && field.includes('ImportFieldProp("field_lamp"') && field.includes("LightShadows.None"), "field assets must be loaded locally with low-cost lighting");

assert.ok(officeInteract.includes("DrawCampaignMap(parent") && officeInteract.includes("CampaignStageStatus"),"campaign must use ordered stage-map state");
assert.ok(desk.includes("DrawProfileAchievements(parent)") && !officeInteract.includes("var achCard = Surface(parent"),"achievements must be rendered in profile instead of campaign");
assert.ok(shell.includes("StyleRebornField") && desk.includes("StyleRebornField(nickField)"),"settings and multiplayer must share high-contrast field styling");

assert.ok(shell.includes("DrawControlCenter(body)") && controls.includes("OptionSwitch") && controls.includes("OptionStepper"),"settings must use native compact controls rather than default sliders/toggles");
assert.ok(controls.includes("ConfirmHistoryReset(false)")&&controls.includes("LoboControlPolicy.HistoryKeys(closed)"),"confirmed local history reset wired without deleting active saves");
assert.ok(build.includes("PlayerVoice.js.txt") && webBridge.includes("LoboDeviceVoiceStatus"),"voice availability and asynchronous playback must be wired");

const nightCase=read('Unity/Assets/Scripts/Runtime/LoboNightCase.cs');
for(const [id,constant] of [['opening','Opening'],['alarm','Alarm'],['studio','Studio'],['corridor','Corridor']]){
  const path='Unity/Assets/Resources/Narration/Night/'+id;
  const expected=nightCase.match(new RegExp('public const string '+constant+'Narration="([^"\\r\\n]+)";'))?.[1];
  assert.ok(expected && read(path+'_text.txt').trim()===expected,'caption must exactly match prepared '+id+' audio');
  const audio=readFileSync(path+'.ogg');
  assert.ok(audio.length>10000 && audio.subarray(0,4).toString()==='OggS' && existsSync(path+'.ogg.meta'),'real Unity AudioClip asset missing: '+id);
}
assert.ok(controls.includes('aidocmaker.com')&&controls.includes('LoboNightCase.OpeningNarration'),'visible attribution and real prepared test clip required');

const modeRules=read('Unity/Assets/Scripts/Runtime/LoboClientRules.cs');
for(const [id,mode] of [['noir','solo_noir'],['action','solo_action'],['interrogate','solo_interrogate'],['table','pass_play'],['online','online']]){
  const path='Unity/Assets/Resources/Narration/Mode/'+id;
  const expected=modeRules.match(new RegExp('case "'+mode+'":return "([^"\\r\\n]+)";'))?.[1];
  assert.ok(expected&&read(path+'_text.txt').trim()===expected,'exact mode guide caption required: '+id);
  assert.ok(readFileSync(path+'.ogg').subarray(0,4).toString()==='OggS'&&existsSync(path+'.ogg.meta'),'real prepared mode narration required: '+id);
}
assert.ok(desk.includes('RemoteCompletedBallots')&&desk.includes('duelAnswers')&&desk.includes('LoboRoomRules.IsCooperative'),'native multiplayer must use mode-specific private ballots and complete finale');

const firestoreClient=read('Unity/Assets/Scripts/Services/LoboFirebaseClient.cs');
assert.ok(firestoreClient.includes('LoboFirestoreWire.DocumentFields') && firestoreClient.includes('PublicDossierFields') && firestoreClient.includes('CommitCanonicalRoomFields'),'Unity must use canonical typed public-room Firestore data');
assert.ok(!/StringField\("unity(?:CaseFile|LatestTwist|Finale)"/.test(firestoreClient),'production denies Unity-only room writes');
assert.ok(firestoreClient.includes('StringField("phase", "vote")')&&firestoreClient.includes('publicTwist.Remove("sealedLeaks")'),'canonical vote phase and no public leak payload');
assert.ok(!shell.includes('threadStarts') && !shell.includes('Floating dust'), 'No unanchored strings or opaque dust');
assert.ok(desk.includes('card.transform.TransformPoint') && desk.includes('evidencePinPos.TryGetValue') && desk.includes('suspectPinPos.TryGetValue'), 'Require real card anchors');

// Adventure art is bundled locally and must have valid import metadata, actual
// garment UVs and crossfade instead of tearing down the graph on every step.
const motionArt=read('Unity/Assets/Scripts/Runtime/AdventureModelMotion.cs');
const estateArt=read('Unity/Assets/Scripts/Runtime/LoboAdventureEstate.cs');
assert.ok(motionArt.includes("fitted coat is part of Joanna's original skinned GLB") && !motionArt.includes("AddDetectiveTrenchCoat"), "Joanna must use the fitted garment directly in her skinned model, never a runtime coat shell");
verifyJoannaCoat();
verifyMichalGarage();
assert.ok(motionArt.includes('AnimationMixerPlayable.Create') && motionArt.includes('SetInputWeight'), 'Adventure animation blending required');
assert.ok(estateArt.includes('AdventureMaterials/asphalt') && motionArt.includes('AdventureMaterials/Joanna-albedo'), 'Actual materials must be bound to the estate and character');
for(const asset of ['asphalt.jpg','asphalt-normal.png']) {
  const path='Unity/Assets/Resources/AdventureMaterials/'+asset;
  assert.ok(existsSync(path+'.meta') && readFileSync(path).length>1024, 'Missing bundled material '+asset);
  assert.ok(read(path+'.meta').includes('enableMipMap: 1'), 'Material mipmaps required: '+asset);
  if(asset.includes('-normal'))assert.ok(read(path+'.meta').includes('textureType: 1'), 'Normal importer required: '+asset);
}
// The replaced runtime tube's unused textures are retained as source, not shipped in every build.
for(const asset of ['trench.jpg','trench-normal.png']){
  const resource='Unity/Assets/Resources/AdventureMaterials/'+asset;
  const source='Unity/ArtSource/AdventureMaterials/'+asset;
  assert.ok(!existsSync(resource) && existsSync(source+'.meta') && readFileSync(source).length>1024, 'Archive unused trench source without shipping it: '+asset);
}
assert.ok(!motionArt.includes('AdventureMaterials/trench'), 'Fitted outfit must not load obsolete tube materials');
assert.ok(motionArt.includes('ApplyHeroTexture') && motionArt.includes('AdventureMaterials/Joanna-albedo') && motionArt.includes('AdventureMaterials/Kluska-albedo'), 'Textured main characters require explicit WebGL materials');
assert.ok(estateArt.includes('LookRotation(-toCamera,Vector3.up)'), 'Estate TextMesh faces must be readable from the camera');
const adventureHudArt=read('Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs');
assert.ok(adventureHudArt.includes('CreateAdventureStick')&&adventureHudArt.includes('PointerCaptureOutEvent')&&adventureHudArt.includes('ResetAdventureTouch'),'Touch joystick must release on cancellation and rotate');
assert.ok(adventureHudArt.includes('AmbientMode.Trilight') && adventureHudArt.includes('_adventureOldAmbientSky') && adventureHudArt.includes('OpenAdventureJournal'),'Adventure must restore lighting and offer the evidence journal');
assert.ok(estateArt.includes('LoboAdventureRules.JournalEntries') && estateArt.includes('NightVoice(response,recordedOnly)') && estateArt.includes('NightVoice(line,recordedOnly)'),'Evidence journal and NPC response playback must be connected');
assert.ok(adventureHudArt.includes('LayoutAdventureHeader')&&adventureHudArt.includes('_adventureHeaderTitle.style.minWidth=0'),'Adventure header must shrink and keep the exit visible on portrait');

// Cinematic regression: live scenes, real progression and same skip/completion path.
const filmRuntime=read("Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs");
const filmScenes=read("Unity/Assets/Scripts/Runtime/LoboAdventureFilmScenes.cs");
const filmRules=read("Unity/Assets/Scripts/Runtime/LoboAdventureRules.cs");
const filmEstate=read("Unity/Assets/Scripts/Runtime/LoboEstateScenery.cs");
const filmCinema=read("Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs");
assert.ok(filmRules.includes("TryMarkCharacterFilm")&&filmRules.includes("characterFilmMask"),"First-time films must persist independently from quest progress");
assert.ok(filmRuntime.includes("Interlude.GarageFlashback")&&filmRuntime.includes("Interlude.BombelBriefing")&&filmRuntime.includes("Interlude.Cinema"),"Film states must support distinct actual sequences");
assert.equal((filmEstate.match(/TryStartCharacterFilm\(id\)/g)||[]).length,2,"Michał and Bombel interactions must launch the actual film");
assert.ok(filmScenes.includes("BuildGarageFilmStage")&&filmScenes.includes("AdventureModelMotion.Attach")&&filmScenes.includes("FrameGarageFilm"),"Garage flashback must use an isolated animated 3D set");
const filmMotion=read("Unity/Assets/Scripts/Runtime/AdventureModelMotion.cs");
const filmHome=read("Unity/Assets/Scripts/Runtime/LoboAdventureHome.cs");
assert.ok(filmRuntime.includes("BeginCinematicPresentation(kind)")&&filmRuntime.includes("AddCinematicChrome(kind)")&&filmRuntime.includes("EndCinematicPresentation()"),"Every cutscene must enter and restore its cinematic presentation preset");
assert.ok(filmScenes.includes("private void BeginCinematicPresentation")&&filmScenes.includes("private void EndCinematicPresentation")&&filmScenes.includes("QualitySettings.antiAliasing=_filmOldAA"),"Cinematic quality, ambient colour and camera MSAA must restore exactly");
assert.ok(filmScenes.includes("BlendInterludeCamera()")&&filmRuntime.includes("BlendInterludeCamera();")&&filmScenes.includes("_filmCameraBlendStart"),"All cutscene beats must blend camera position, rotation and lens instead of snapping");
assert.ok(filmScenes.includes("_filmLetterboxTop")&&filmScenes.includes("_filmLetterboxBottom")&&filmScenes.includes("CinematicGrade(kind)"),"Cutscenes must use letterbox framing and distinct restrained colour grades");
assert.ok(filmMotion.includes("FilmLookAt(Transform target")&&filmMotion.includes("FilmLookRelease()")&&filmScenes.includes(".FilmLookAt(")&&filmHome.includes(".FilmLookAt("),"Film actors must direct their gaze toward scene partners and props");
assert.ok(filmMotion.includes("if(_head!=null&&(_reachTarget==null||_filmLookWeight>.002f))")&&filmMotion.includes("if(_reachTarget!=null)ReachForProp();"),"Actor gaze must remain active during prop-grip IK");

assert.ok(filmCinema.includes("StartInterlude(Interlude.Cinema")&&filmScenes.includes("FrameCinemaFilm"),"Projector must enter cinema camera mode");
assert.ok(filmRuntime.includes("CompleteCharacterFilm")&&filmRuntime.includes("FinishCinemaFilm")&&filmScenes.includes('TryNeighborhoodInteraction(garage?"estate-michal":"estate-bombel")'),"Skip and end must return to the correct progression");

// Adventure cover is independent of the old blue/orange cards; actual video preview
// is replayable without resetting saves, and reduced motion defaults on.
const coverIntro=read("Unity/Assets/Scripts/Runtime/LoboAdventureIntro.cs");
assert.ok(filmRuntime.includes("CoverPaper")&&filmRuntime.includes("CoverBrick")&&filmRuntime.includes("CoverQualityChoices"),"Adventure needs its own visual cover and settings palette");
assert.ok(filmRuntime.includes('PlayerPrefs.GetInt("lobo.adventure.motion_reduced",1)')&&filmRuntime.includes('PlayerPrefs.SetInt("lobo.adventure.motion_reduced",on?1:0)'),"Adventure reduced camera motion defaults on without replacing the other mode setting");
assert.ok(coverIntro.includes("ShowAdventureIntro(bool preview)")&&coverIntro.includes("if(preview)ShowAdventureMenu();else EnterAdventure(false)"),"Replayable film must return to menu without replacing save");
const coverVideo=coverIntro.match(/AdventureIntroFile="(adventure-intro-[a-f0-9]{12}\.mp4)"/)?.[1];
const trailerVideo=coverIntro.match(/AdventureTrailerFile="(adventure-trailer-[a-f0-9]{12}\.mp4)"/)?.[1];
assert.equal(coverVideo,"adventure-intro-9736b60e03ee.mp4","Original user prologue must not be replaced");
assert.ok(trailerVideo && trailerVideo!==coverVideo,"The optional menu trailer must remain separate from the New Game prologue");
const videoSha=(filename)=>createHash("sha256").update(readFileSync("Unity/Media/"+filename)).digest("hex");
assert.equal(videoSha(coverVideo),"9736b60e03ee9cc6f736495f5cc2882d3c0e9e38aa1f089af5260349ad6b31fa","Original authored prologue must stay byte identical");
assert.equal(trailerVideo,"adventure-trailer-"+videoSha(trailerVideo).slice(0,12)+".mp4","Menu trailer filename must pin its actual bytes");
assert.deepEqual(readdirSync("Unity/Media").filter(n=>/^adventure-(intro|trailer)-.*\.mp4$/.test(n)).sort(),[coverVideo,trailerVideo].sort(),"No duplicate or stale film in the release");
assert.ok(existsSync("Unity/Media/"+coverVideo)&&existsSync("Unity/Media/"+trailerVideo)&&coverIntro.includes("string movie=preview?AdventureTrailerFile:AdventureIntroFile")&&coverIntro.includes("new RenderTexture(previewWidth,previewHeight,0,RenderTextureFormat.ARGB32)"),"Two distinct videos and HD preview surface");
assert.ok(filmRuntime.includes('CoverButton(actions,"FILM WSTĘPNY",BeginAdventureTrailer)'),"The menu exposes the separate introductory film");
assert.ok(coverIntro.includes("private void ShowAdventureIntro()=>ShowAdventureIntro(false);")&&coverIntro.includes("private const string IntroStory=")&&coverIntro.includes("private static readonly float[] IntroCaptionTimes=")&&coverIntro.includes("private static readonly string[] IntroCaptions="),"The new-game prologue, story and authored captions remain intact");
assert.ok(coverIntro.includes('private const string AdventureIntroFile="adventure-intro-9736b60e03ee.mp4";')&&coverIntro.includes("if(preview){")&&coverIntro.includes("new RenderTexture(previewWidth,previewHeight,0,RenderTextureFormat.ARGB32)")&&coverIntro.includes("new RenderTexture(720,1280,0,RenderTextureFormat.ARGB32)")&&coverIntro.includes("int previewHeight=previewWidth*9/16;")&&coverIntro.includes("int previewWidth=IsCompactDevice?1280:previewRank>=3?1920:previewRank>=2?1600:1280;"),"Only the landscape menu film uses profile-bounded HD output; the portrait prologue remains untouched at 720x1280");
assert.ok(coverIntro.includes("IntroCaptions[beat]")&&!filmRuntime.includes("_adventureTrailerCaption"),"No caption-only fake trailer; authored captions are available in silent mode");

const coverBuild=read("Unity/Assets/Editor/LoboBuild.cs");
assert.ok(coverBuild.includes('Directory.GetFiles(mediaRoot,"adventure-intro-*.mp4")')&&coverBuild.includes('Directory.GetFiles(mediaRoot,"adventure-trailer-*.mp4")')&&coverBuild.includes("Adventure intro and trailer runtime filenames and media disagree")&&coverBuild.indexOf("Adventure intro and trailer runtime filenames and media disagree")<coverBuild.indexOf("BuildPipeline.BuildPlayer"),"Build must reject a stale intro binding before compiling Unity");
