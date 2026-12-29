using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private Camera _office;
        private GameObject _decor;
        private GameObject _threadRoot;
        private Renderer _rainGlass;
        private Material _rainMaterial;
        private Material _windowGlowMat;
        private Material _threadMat;
        private Material _brassPinMat;
        private Vector2 _rainOffset;

        private int _width, _height, _fileTab, _nerves;
        private int _qualityProfile;
        private int _catalogPage;
        private int _voteTimerPresetSeconds;
        private int _runoffRound;
        private int _sabotageUsed;
        private int _dispatchAct = 1;
        private float _voteDeadline = -1f;
        private float _remotePollAt;

        private bool _ballotOpen, _nightFileHintUsed;
        private bool _introActive;
        private float _briefingStarted;
        private bool _catalogLoaded, _catalogLoading;
        private bool _sfxEnabled = true;
        private bool _cloudArchiveOpen, _cloudArchiveLoading;
        private bool _remotePanelOpen, _remoteBusy, _onlineEnvelopeOpen, _onlineEnvelopeLoading;

        private string _notebook = "", _dispatch = "", _nightFileChoice = "", _nightFileResolution = "";
        private string _presetId = "", _catalogError = "";
        private string _dispatchAct1Choice = "", _dispatchAct2Choice = "", _dispatchAct3Choice = "", _dispatchPressLine = "", _dispatchSummary = "";
        private string _sabotageHint = "";
        private string _savedSummary = "";
        private string _cloudArchiveError = "";
        private string _remoteRoomCodeInput = "", _remoteNickInput = "Śledczy", _remoteStatus = "", _remoteVoteTarget = "", _remoteNoteInput = "";
        private string _onlineActionText = "", _onlineActionTargetUid = "", _onlineFetchedGameId = "";

        private LoboThemePalette _activePalette;
        private LoboAudioEngine _audio;
        private LoboSaveState _savedStateCache;
        private LoboDispatchEpisode _dispatchEpisode;
        private LoboBoardAnalysisReport _boardAnalysis = new LoboBoardAnalysisReport();
        private LoboArchiveResponse _cloudArchiveData;
        private LoboFirebaseIdentity _cloudIdentity;
        private LoboFirebaseIdentity _remoteIdentity;
        private LoboRemoteRoomSnapshot _remoteRoom;

        private VisualElement _vignette;
        private Label _themeTagLabel;

        private readonly List<string> _links = new List<string>();
        private readonly List<string> _runoffCandidates = new List<string>();
        private readonly List<LoboCatalogEntry> _catalogEntries = new List<LoboCatalogEntry>();
        private readonly List<LoboBoardThread> _boardThreads = new List<LoboBoardThread>();
        private readonly List<LoboLeakPayload> _onlineLeaks = new List<LoboLeakPayload>();
        private readonly HashSet<string> _syncedArchiveGameIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, LoboWitnessState> _witnessStates = new Dictionary<string, LoboWitnessState>();
        private readonly Dictionary<string, Texture2D> _portraitCache = new Dictionary<string, Texture2D>();

        #if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern float LoboWebRenderScale();
        [DllImport("__Internal")] private static extern int LoboWebResolutionMode();
        [DllImport("__Internal")] private static extern int LoboSaveWebResolutionMode(int mode);
        [DllImport("__Internal")] private static extern int LoboResizeSurface(int mode);
        [DllImport("__Internal")] private static extern void LoboPulse();
        [DllImport("__Internal")] private static extern void LoboRestartWebPlayer();
        [DllImport("__Internal")] private static extern int LoboOpenRoomInvite(string code);
        #endif

        private float _lastRenderScale=1f;
        #if UNITY_WEBGL && !UNITY_EDITOR
        private int _viewportSampleFrame=-1;
        private float _viewportSample;
        #endif
        private float WebViewportScale(){
            #if UNITY_WEBGL && !UNITY_EDITOR
            if(!_adventureActive)return Mathf.Max(.1f,LoboWebRenderScale());
            if(_viewportSampleFrame!=Time.frameCount){
                _viewportSampleFrame=Time.frameCount;
                _viewportSample=Mathf.Max(.1f,LoboWebRenderScale());
            }
            return _viewportSample;
            #else
            return 1f;
            #endif
        }

        private void ScalePanel()
        {
            _width = Screen.width;
            _height = Screen.height;
            float resolutionScale=WebViewportScale();_lastRenderScale=resolutionScale;
            _panelSettings.scale = resolutionScale * LoboControlPolicy.InterfaceScale(
                Mathf.RoundToInt(_width / resolutionScale), Mathf.RoundToInt(_height / resolutionScale),_interfacePreset);
        }

        private void UpdateRoom()
        {
            if (_width != Screen.width || _height != Screen.height || Mathf.Abs(WebViewportScale()-_lastRenderScale)>.015f)
            {
                ScalePanel();
                if (NightActive) DrawNight(); else FrameOffice();
                ApplyGraphics();
            }

            UpdateAudioConfig();
            UpdateVoteClock();
            UpdateRemoteRoomPoll();
            if (NightActive) { UpdateNightStage(); return; }
            if (_fieldActive) UpdateFieldInteraction();
            else HandleSceneClick();

            if (_vignette != null)
            {
                float targetAlpha = LoboClientRules.VignetteAlpha(_heat);
                if (!_motionReduced && _heat >= 60)
                    targetAlpha += Mathf.Sin(Time.unscaledTime * (2.4f + _heat * 0.03f)) * 0.04f;
                _vignette.style.borderTopColor =
                _vignette.style.borderBottomColor =
                _vignette.style.borderLeftColor =
                _vignette.style.borderRightColor = new Color(0.55f, 0.08f, 0.07f, Mathf.Clamp01(targetAlpha * (IsCompactDevice ? .35f : .65f)));
            }

            if (_rainMaterial != null && !_motionReduced)
            {
                float speed = _activePalette != null ? (0.32f + _activePalette.RainIntensity * 0.72f) : 0.6f;
                _rainOffset.y = Mathf.Repeat(_rainOffset.y + Time.unscaledDeltaTime * speed, 1f);
                _rainOffset.x = Mathf.Repeat(_rainOffset.x + Time.unscaledDeltaTime * 0.035f, 1f);
                _rainMaterial.mainTextureOffset = _rainOffset;
            }

            UpdateOfficeSignal();
            if (_office == null) return;
            float t = _motionReduced ? 0f : Time.unscaledTime;
            OfficeLens();
            CameraComposition(out Vector3 eye, out Vector3 focus);
            eye.x += Mathf.Sin(t * .22f) * .17f;
            eye.y += Mathf.Sin(t * .34f) * .04f;
            float blend = _motionReduced ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f);
            _office.transform.position = Vector3.Lerp(_office.transform.position, eye, blend);
            _office.transform.rotation = Quaternion.Slerp(_office.transform.rotation,
                Quaternion.LookRotation(focus - _office.transform.position), blend);
        }

        private void CameraComposition(out Vector3 eye, out Vector3 focus)
        {
            if (_fieldActive) { FieldCamera(out eye, out focus); return; }
            if (_tour) { TourCamera(out eye, out focus); return; }
            if (_screen=="game" && _introActive && !_motionReduced)
            {
                float t=Time.unscaledTime-_briefingStarted;
                float phone=Mathf.SmoothStep(0,1,t/3f);
                float desk=Mathf.SmoothStep(0,1,(t-3)/3f);
                float board=Mathf.SmoothStep(0,1,(t-6)/3f);
                eye=Vector3.Lerp(new Vector3(-1.8f,3.62f,-5.1f),new Vector3(-2.44f,2.1f,-1.62f),phone);
                focus=Vector3.Lerp(new Vector3(.18f,1.93f,.65f),new Vector3(-1.5f,1.22f,.4f),phone);
                eye=Vector3.Lerp(eye,new Vector3(.35f,3.8f,-1.1f),desk);
                focus=Vector3.Lerp(focus,new Vector3(0,.92f,.1f),desk);
                eye=Vector3.Lerp(eye,new Vector3(.4f,3.25f,-2.05f),board);
                focus=Vector3.Lerp(focus,new Vector3(0,3.35f,2.8f),board);
                if(_office.aspect<1)eye=focus+(eye-focus)*Mathf.Min(1.7f,1/_office.aspect);
                return;
            }
            if (_screen == "menu")
            {
                eye = new Vector3(-2.1f, 3.55f, -5.05f);
                focus = new Vector3(0f, 1.97f, .74f);
            }
            else if (_screen == "game" && _fileTab == 3)
            {
                // Close framing over the desk magnifier & dossiers for the forensic lab.
                eye = new Vector3(0.4f, 2.35f, -5.6f);
                focus = new Vector3(0.05f, 1.05f, 0.2f);
            }
            else if (_screen == "game" && _fileTab == 4)
            {
                // Pull closer to the cork evidence board when reviewing red threads.
                eye = new Vector3(0f, 3.45f, -4.4f);
                focus = new Vector3(0f, 3.35f, 2.8f);
            }
            else if (_screen == "game" && _fileTab == 2)
            {
                // Interrogation framing leans slightly toward the desk lamp.
                eye = new Vector3(1.4f, 2.65f, -6.2f);
                focus = new Vector3(0.35f, 2.15f, 1.2f);
            }
            else if (_screen == "finale")
            {
                eye = new Vector3(0f, 4.1f, -9.2f);
                focus = new Vector3(0f, 2.3f, 1.4f);
            }
            else
            {
                eye = new Vector3(-.72f, 3.47f, -5.45f);
                focus = new Vector3(0f, 2.1f, 0.9f);
            }
        }

        private void ApplyGraphics()
        {
            bool low = _qualityProfile == 1 || (_qualityProfile == 0 && IsCompactDevice);
            bool cinematic = _qualityProfile == 2 && !IsCompactDevice;
            Application.targetFrameRate = low ? 30 : 60;
            QualitySettings.antiAliasing = low ? 0 : (cinematic ? 4 : 2);
            QualitySettings.shadows = low ? ShadowQuality.Disable : (cinematic ? ShadowQuality.All : ShadowQuality.HardOnly);
            if (_keyLight != null)
                _keyLight.shadows = low ? LightShadows.None : (cinematic ? LightShadows.Soft : LightShadows.Hard);
        }

        private void TextureDesk(Material floor, Material wood, Material board, Material paper)
        {
            try
            {
                floor.mainTexture = LoboTextures.CreateConcrete(128);
                floor.mainTextureScale = new Vector2(4f, 4f);
                wood.mainTexture = Resources.Load<Texture2D>("Art/polyhaven_wood_planks") ?? LoboTextures.CreateWood(128);
                board.mainTexture = LoboTextures.CreateCork(128);
                board.mainTextureScale = new Vector2(2f, 1.5f);
                paper.mainTexture = LoboTextures.CreatePaper(128);
            }
            catch (Exception error)
            {
                Debug.LogWarning("Procedural desk texture fallback: " + error.Message);
            }
        }

        private Material CityMaterial()
        {
            LoboThemePalette p = _activePalette ?? LoboThemePalettes.Get(_theme);
            _windowGlowMat = MakeMaterial(
                new Color(p.WindowGlow.R, p.WindowGlow.G, p.WindowGlow.B),
                new Color(p.WindowGlow.R * 1.4f, p.WindowGlow.G * 1.4f, p.WindowGlow.B * 1.4f));
            return _windowGlowMat;
        }

        private Material ContactPrint(int index)
        {
            LoboThemePalette p = _activePalette ?? LoboThemePalettes.Get(_theme);
            Color accent = new Color(p.Accent.R, p.Accent.G, p.Accent.B);
            Material mat = MakeMaterial(Color.white, Color.black);
            mat.mainTexture = LoboTextures.CreatePortrait("board-" + p.Id + "-" + index, accent, 64);
            return mat;
        }

        private void ApplyThemePalette(string themeId)
        {
            _activePalette = LoboThemePalettes.Get(themeId);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = _activePalette.FogDensity;
            RenderSettings.fogColor = new Color(_activePalette.Fog.R, _activePalette.Fog.G, _activePalette.Fog.B);

            if (_office != null)
                _office.backgroundColor = new Color(_activePalette.Background.R, _activePalette.Background.G, _activePalette.Background.B);
            if (_windowGlowMat != null)
            {
                Color wg = new Color(_activePalette.WindowGlow.R, _activePalette.WindowGlow.G, _activePalette.WindowGlow.B);
                _windowGlowMat.color = wg;
                _windowGlowMat.SetColor("_EmissionColor", wg * 1.45f);
            }
            if (_threadMat != null)
            {
                Color th = new Color(_activePalette.Thread.R, _activePalette.Thread.G, _activePalette.Thread.B);
                _threadMat.color = th;
                _threadMat.SetColor("_EmissionColor", th * 0.45f);
            }
            if (_themeTagLabel != null)
                _themeTagLabel.text = _activePalette.District.ToUpperInvariant() + "  /  " + _activePalette.StampCode;

            UpdateThemeLighting();
            UpdateAudioConfig();
        }

        private void UpdateThemeLighting()
        {
            if (_activePalette == null) _activePalette = LoboThemePalettes.Get(_theme);
            if (_keyLight != null)
            {
                Color keyCol = new Color(_activePalette.KeyLight.R, _activePalette.KeyLight.G, _activePalette.KeyLight.B);
                _keyLight.color = _uvModeEnabled ? Color.Lerp(keyCol, new Color(0.42f, 0.30f, 0.96f), 0.72f) : keyCol;
            }
            if (_rimLight != null)
            {
                _rimLight.color = _uvModeEnabled ? new Color(0.58f, 0.36f, 1f) : Color.Lerp(new Color(.37f,.59f,1f),SceneAccent,.38f);
                _rimLight.intensity = _uvModeEnabled ? 2.6f : 1.45f;
            }
            if (_lampLight != null)
            {
                Color lampCol = new Color(_activePalette.LampLight.R, _activePalette.LampLight.G, _activePalette.LampLight.B);
                _lampLight.color = _uvModeEnabled ? Color.Lerp(lampCol, new Color(0.62f, 0.44f, 1f), 0.55f) : lampCol;
                float baseIntensity = 2.3f + (_heat / 100f) * 0.35f;
                if (_motionReduced)
                {
                    _lampLight.intensity = baseIntensity;
                }
                else
                {
                    float pulse = Mathf.Sin(Time.unscaledTime * (2.6f + _flickerSeed * 2f)) * 0.08f;
                    float jitter = _heat >= 70 ? Mathf.Sin(Time.unscaledTime * 2f) * 0.035f : 0f;
                    _lampLight.intensity = baseIntensity + pulse + jitter;
                }
            }
        }

        private void UpdateAudioConfig()
        {
            if (_audio == null) return;
            _audio.Configure(_sfxEnabled, _settings.sfxVolume, _heat);
        }

        private void DressRoom(Camera camera, Material brass, Material paper, Material wood)
        {
            _office = camera;
            _brassPinMat = brass;
            _threadMat = MakeMaterial(new Color(0.74f, 0.11f, 0.09f), new Color(0.32f, 0.02f, 0.02f));
            camera.backgroundColor = new Color(.014f, .039f, .069f);
            if (!camera.GetComponent<AudioListener>()) camera.gameObject.AddComponent<AudioListener>();
            Material steel = MakeMaterial(new Color(.035f, .055f, .066f), Color.black);
            Material glass = CityMaterial();
            Material light = MakeMaterial(new Color(1f, .75f, .39f), new Color(1f, .52f, .16f));
            var wall = MakeMaterial(new Color(.28f,.33f,.36f), Color.black);
            wall.mainTexture = Resources.Load<Texture2D>("Art/Office/plaster");
            wall.mainTextureScale = new Vector2(4,2);
            CreateBlock("Back wall", new Vector3(0, 3, 3.8f), new Vector3(22, 9, .2f), wall);
            CreateBlock("Night window", new Vector3(5.5f, 3.25f, 3.55f), new Vector3(3.2f, 4.7f, .1f), glass);

            // Transparent rain streak layer intentionally excluded from static batching.
            var rainPane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            rainPane.name = "Rain window overlay";
            rainPane.transform.position = new Vector3(5.5f, 3.25f, 3.47f);
            rainPane.transform.localScale = new Vector3(3.22f, 4.72f, 1f);
            _rainMaterial = new Material(Shader.Find("Standard"));
            _rainMaterial.SetFloat("_Mode", 2f);
            _rainMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _rainMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _rainMaterial.SetInt("_ZWrite", 0);
            _rainMaterial.DisableKeyword("_ALPHATEST_ON");
            _rainMaterial.EnableKeyword("_ALPHABLEND_ON");
            _rainMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            _rainMaterial.renderQueue = 3000;
            _rainMaterial.mainTexture = LoboTextures.CreateRainStreaks(128, 256);
            _rainMaterial.color = new Color(0.82f, 0.92f, 1f, 0.42f);
            _rainGlass = rainPane.GetComponent<Renderer>();
            _rainGlass.sharedMaterial = _rainMaterial;
            Destroy(rainPane.GetComponent<Collider>());

            for (int i = 0; i < 15; i++)
                CreateBlock("Venetian blind", new Vector3(5.5f, 1.15f + i * .29f, 3.4f), new Vector3(3.26f, .125f, .14f), steel)
                    .transform.localRotation = Quaternion.Euler(16, 0, 0);
            for (int i = 0; i < 2; i++)
            {
                CreateBlock("Frame", new Vector3(0, 1.69f + 3.42f * i, 2.77f), new Vector3(7.7f, .09f, .15f), brass);
                CreateBlock("Frame", new Vector3(-3.8f + i * 7.6f, 3.4f, 2.77f), new Vector3(.1f, 3.5f, .15f), wood);
                CreateBlock("Leg", new Vector3(-3.8f + i * 7.6f, .37f, -1.15f), new Vector3(.19f, .74f, .19f), wood);
            }
            var cabinet = ImportOfficeProp("Skanowane drewniane archiwum","cabinet",new Vector3(-5.0f,0f,2.52f),1.65f,-8,new Color(.76f,.68f,.57f));
            if(cabinet==null)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = -5.25f - i * .52f;
                    var cab = CreateBlock("Archive cabinet", new Vector3(x, 1.18f, 2.7f), new Vector3(.46f, 2.3f, .62f), steel);
                    if (i == 1)
                    {
                        cab.AddComponent<BoxCollider>().size = new Vector3(3.4f, 1.0f, 1.2f);
                        TagProp(cab, "archive", "Archiwum akt: wskaż kolejny ukryty dowód.");
                    }
                    for (int drawer = 0; drawer < 4; drawer++)
                    {
                        float y = .36f + drawer * .55f;
                        CreateBlock("Archive drawer", new Vector3(x, y, 2.36f), new Vector3(.43f, .48f, .045f), wood);
                        CreateBlock("Drawer label", new Vector3(x, y + .09f, 2.325f), new Vector3(.18f, .06f, .012f), paper);
                        CreateBlock("Drawer handle", new Vector3(x, y - .07f, 2.29f), new Vector3(.17f, .035f, .055f), brass);
                    }
                }
            }
            else
            {
                var archiveHit = new GameObject("LOBO Prop ArchiveHit");
                archiveHit.transform.SetParent(_decor.transform, false);
                archiveHit.transform.position = new Vector3(-5.0f, 0.85f, 2.52f);
                archiveHit.transform.rotation = Quaternion.Euler(0, -8, 0);
                archiveHit.AddComponent<BoxCollider>().size = new Vector3(1.6f, 1.7f, 0.8f);
                TagProp(archiveHit, "archive", "Archiwum akt: wskaż kolejny ukryty dowód.");
            }
            CreateBlock("Lamp base", new Vector3(3.6f, .98f, -.4f), new Vector3(.55f, .13f, .52f), brass);
            CreateBlock("Lamp stem", new Vector3(3.6f, 1.91f, -.4f), new Vector3(.048f, 1.84f, .048f), brass);
            CreateBlock("Hinge", new Vector3(3.4f, 2.9f, -.4f), new Vector3(.46f, .074f, .075f), brass);
            CreateBlock("Light", new Vector3(3.2f, 2.77f, -.4f), new Vector3(.48f, .05f, .48f), light);
            for (int i = 0; i < 8; i++)
                CreateBlock("Case stack", new Vector3(2.35f, .94f + i * .064f, -.64f), new Vector3(.89f, .059f, .62f), i % 2 == 0 ? wood : paper)
                    .transform.rotation = Quaternion.Euler(0, i * 3 - 8, 0);
        }

        private void DrawMeter(VisualElement parent, string label, int value, Color color)
        {
            Meter(parent, label, value, color);
        }

        private void AddStamp(VisualElement parent, string label, string variant = "red")
        {
            var stamp = new Label((label ?? "AKTA").ToUpperInvariant());
            stamp.AddToClassList("lobo-stamp");
            if (variant == "amber") stamp.AddToClassList("lobo-stamp--amber");
            else if (variant == "teal") stamp.AddToClassList("lobo-stamp--teal");
            parent.Add(stamp);
        }

        private Texture2D GetSuspectPortrait(string id, Color accent)
        {
            string key = (id ?? "x") + "_" + ColorUtility.ToHtmlStringRGB(accent);
            if (_portraitCache.TryGetValue(key, out Texture2D cached) && cached != null)
                return cached;
            Texture2D created = LoboTextures.CreatePortrait(id, accent, 72);
            _portraitCache[key] = created;
            return created;
        }

        private void SyncWitnessStatesFromCase()
        {
            _witnessStates.Clear();
            if (_caseData?.suspects == null) return;
            for (int i = 0; i < _caseData.suspects.Length; i++)
            {
                var s = _caseData.suspects[i];
                if (s == null || string.IsNullOrEmpty(s.id)) continue;
                _witnessStates[s.id] = LoboStoryEngine.CreateWitnessState(s.id, i * 5);
            }
        }

        private LoboWitnessState GetWitnessState(string suspectId, int seedOffset = 0)
        {
            if (string.IsNullOrEmpty(suspectId)) return LoboStoryEngine.CreateWitnessState("", seedOffset);
            if (!_witnessStates.TryGetValue(suspectId, out LoboWitnessState state))
            {
                state = LoboStoryEngine.CreateWitnessState(suspectId, seedOffset);
                _witnessStates[suspectId] = state;
            }
            return state;
        }

        private string Briefing()
        {
            switch (_mode)
            {
                case "solo_action": return "Pościg  /  Każdy ruch zamyka inne drogi. Obserwuj nerwy i podejrzenia, zanim wybierzesz dalszą trasę.";
                case "solo_interrogate": return "Pokój 4  /  Porównaj cztery relacje z dowodem. W każdej rundzie wskaż jedno kłamstwo.";
                case "pass_play": return "Kret  /  Podawajcie urządzenie po kolei. Odczytajcie role osobno, użyjcie zegara i dogrywki przy remisie.";
                default: return "Czerwone nici  /  Zbadaj przedmioty, powiąż je ze świadkami i podważ alibi. Do werdyktu potrzebujesz metody i motywu.";
            }
        }

        private string[] Reports(int limit)
        {
            return _actionNotes.Skip(Math.Max(0, _actionNotes.Count - limit)).Select(n => n.SubstringSafe(200)).ToArray();
        }

        private void PinLink()
        {
            var witness = FindSuspect(_selectedSuspectId);
            var clue = _caseData?.evidence?.FirstOrDefault(e => e != null && e.id == _selectedEvidenceId);
            if (witness == null || !IsUsableEvidence(clue)) return;
            string line = witness.name + "   /   " + clue.title + "   /   " + clue.foundAt;
            if (!_links.Contains(line)) _links.Add(line);

            string threadId = witness.id + "|" + clue.id;
            if (!_boardThreads.Any(t => t.Id == threadId))
            {
                _boardThreads.Add(new LoboBoardThread
                {
                    Id = threadId,
                    SuspectId = witness.id,
                    SuspectName = witness.name,
                    EvidenceId = clue.id,
                    EvidenceTitle = clue.title,
                    FoundAt = clue.foundAt,
                    CreatedRound = _round
                });
            }

            _audio?.PlayPin();
            RunBoardAnalysis();
            RebuildDynamicThreads3D();
            RegisterVoiceCue(_boardAnalysis.ReadinessScore >= 70 ? "report-ready" : "board-pin", _boardAnalysis.Recommendation, false);
            if (_boardThreads.Count >= 3 && _campaign != null)
            {
                LoboCampaignStore.UnlockAchievement(_campaign, "thread_master");
                SaveCampaignState();
            }
            SaveCurrentProgress();
            _fileTab = 4;
            ShowGame();
        }

        private void RebuildDynamicThreads3D()
        {
            if (_threadRoot != null) Destroy(_threadRoot);
            if (_caseData == null || _screen == "menu")
            {
                UpdatePropHighlights3D();
                return;
            }

            _threadRoot = new GameObject("LOBO Dynamic 3D Threads");
            LoboThemePalette pal = _activePalette ?? LoboThemePalettes.Get(_theme);
            Color accent = new Color(pal.Accent.R, pal.Accent.G, pal.Accent.B);
            Material threadMat = _threadMat ?? MakeMaterial(new Color(0.82f, 0.14f, 0.12f), new Color(0.32f, 0.03f, 0.03f));
            Material highlightMat = MakeMaterial(new Color(1f, 0.65f, 0.18f), new Color(0.75f, 0.30f, 0.05f));
            Material pinMat = _brassPinMat ?? MakeMaterial(new Color(0.65f, 0.45f, 0.18f), Color.black);
            Material pinnedPinMat = MakeMaterial(new Color(1f, 0.72f, 0.24f), new Color(0.85f, 0.42f, 0.08f));
            Material cardPaperMat = MakeMaterial(new Color(0.82f, 0.77f, 0.66f), Color.black);
            Material cardPinnedMat = MakeMaterial(new Color(0.95f, 0.76f, 0.44f), new Color(0.28f, 0.14f, 0.03f));
            Material uvStripMat = MakeMaterial(new Color(0.45f, 0.36f, 0.98f), new Color(0.38f, 0.25f, 0.95f));
            Material sealedCardMat = MakeMaterial(new Color(0.16f, 0.14f, 0.14f), Color.black);

            var pinnedSuspects = new HashSet<string>(_boardThreads.Select(t => t.SuspectId ?? ""), StringComparer.Ordinal);
            var pinnedEvidence = new HashSet<string>(_boardThreads.Select(t => t.EvidenceId ?? ""), StringComparer.Ordinal);
            var suspectPinPos = new Dictionary<string, Vector3>(StringComparer.Ordinal);
            var evidencePinPos = new Dictionary<string, Vector3>(StringComparer.Ordinal);

            var suspects = (_caseData.suspects ?? Array.Empty<LoboSuspect>()).Where(s => s != null && !string.IsNullOrEmpty(s.id)).Take(6).ToArray();
            for (int i = 0; i < suspects.Length; i++)
            {
                var s = suspects[i];
                bool isPinned = pinnedSuspects.Contains(s.id);
                bool isSelected = s.id == _selectedSuspectId;
                Vector3 pos = new Vector3(-1.95f + i * 0.90f, 4.02f + (i % 2) * 0.12f, 2.66f);

                var card = GameObject.CreatePrimitive(PrimitiveType.Cube);
                card.name = "Board suspect card " + s.id;
                card.transform.SetParent(_threadRoot.transform, true);
                card.transform.position = pos;
                card.transform.localScale = new Vector3(0.56f, 0.66f, 0.024f);
                card.transform.rotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? -2.5f : 2.5f);
                card.GetComponent<Renderer>().sharedMaterial = (isPinned || isSelected) ? cardPinnedMat : cardPaperMat;
                TagProp(card, "board_suspect:" + s.id, "Karta podejrzanego: " + s.name + " (" + s.role + ")");

                var portrait = GameObject.CreatePrimitive(PrimitiveType.Cube);
                portrait.name = "Board suspect portrait " + s.id;
                portrait.transform.SetParent(card.transform, false);
                portrait.transform.localPosition = new Vector3(0f, 0.04f, -0.58f);
                portrait.transform.localScale = new Vector3(0.82f, 0.72f, 0.25f);
                var pMat = MakeMaterial(Color.white, (isPinned || isSelected) ? new Color(0.18f, 0.14f, 0.08f) : Color.black);
                pMat.mainTexture = GetSuspectPortrait(s.id, accent);
                portrait.GetComponent<Renderer>().sharedMaterial = pMat;
                Destroy(portrait.GetComponent<Collider>());

                Vector3 pinPos = card.transform.TransformPoint(new Vector3(0,.41f,-.95f));
                suspectPinPos[s.id] = pinPos;
                var pin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pin.name = "Suspect pin " + s.id;
                pin.transform.SetParent(_threadRoot.transform, true);
                pin.transform.position = pinPos;
                pin.transform.localScale = (isPinned || isSelected) ? new Vector3(0.095f, 0.095f, 0.07f) : new Vector3(0.07f, 0.07f, 0.05f);
                pin.GetComponent<Renderer>().sharedMaterial = (isPinned || isSelected) ? pinnedPinMat : pinMat;
                Destroy(pin.GetComponent<Collider>());
            }

            var evidence = (_caseData.evidence ?? Array.Empty<LoboEvidence>()).Where(e => e != null && !string.IsNullOrEmpty(e.id)).Take(6).ToArray();
            for (int i = 0; i < evidence.Length; i++)
            {
                var ev = evidence[i];
                bool usable = IsUsableEvidence(ev);
                bool isPinned = pinnedEvidence.Contains(ev.id);
                bool isSelected = ev.id == _selectedEvidenceId;
                bool isUvScanned = _uvScannedEvidence.Contains(ev.id);
                Vector3 pos = new Vector3(-2.35f + i * 0.94f, 2.26f + (i % 2) * 0.16f, 2.66f);

                var card = GameObject.CreatePrimitive(PrimitiveType.Cube);
                card.name = "Board evidence card " + ev.id;
                card.transform.SetParent(_threadRoot.transform, true);
                card.transform.position = pos;
                card.transform.localScale = new Vector3(0.54f, 0.56f, 0.024f);
                card.transform.rotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 2f : -2f);
                card.GetComponent<Renderer>().sharedMaterial = !usable
                    ? sealedCardMat
                    : ((isPinned || isSelected) ? cardPinnedMat : cardPaperMat);
                TagProp(card, "board_evidence:" + ev.id, usable
                    ? ("Karta dowodu: " + ev.title + " (" + ev.foundAt + ")")
                    : ("Zabezpieczony trop: " + ev.title));

                if (usable)
                {
                    var badge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    badge.name = "Board evidence icon " + ev.id;
                    badge.transform.SetParent(card.transform, false);
                    badge.transform.localPosition = new Vector3(0f, 0f, -0.58f);
                    badge.transform.localScale = new Vector3(0.70f, 0.70f, 0.25f);
                    var bMat = MakeMaterial(Color.white, isPinned ? new Color(0.22f, 0.14f, 0.06f) : new Color(0.06f, 0.08f, 0.10f));
                    Texture2D iconTex = LoboIcons.GetCategoryIcon(ev.category);
                    if (iconTex != null) bMat.mainTexture = iconTex;
                    badge.GetComponent<Renderer>().sharedMaterial = bMat;
                    Destroy(badge.GetComponent<Collider>());

                    if (isUvScanned)
                    {
                        var uvBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        uvBar.name = "Board evidence UV mark " + ev.id;
                        uvBar.transform.SetParent(card.transform, false);
                        uvBar.transform.localPosition = new Vector3(0f, -0.44f, -0.62f);
                        uvBar.transform.localScale = new Vector3(0.88f, 0.12f, 0.28f);
                        uvBar.GetComponent<Renderer>().sharedMaterial = uvStripMat;
                        Destroy(uvBar.GetComponent<Collider>());
                    }
                }

                Vector3 pinPos = card.transform.TransformPoint(new Vector3(0,.39f,-.95f));
                evidencePinPos[ev.id] = pinPos;
                var pin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pin.name = "Evidence pin " + ev.id;
                pin.transform.SetParent(_threadRoot.transform, true);
                pin.transform.position = pinPos;
                pin.transform.localScale = (isPinned || isSelected) ? new Vector3(0.095f, 0.095f, 0.07f) : new Vector3(0.07f, 0.07f, 0.05f);
                pin.GetComponent<Renderer>().sharedMaterial = (isPinned || isSelected) ? pinnedPinMat : pinMat;
                Destroy(pin.GetComponent<Collider>());
            }

            for (int i = 0; i < _boardThreads.Count; i++)
            {
                var thread = _boardThreads[i];
                if (!suspectPinPos.TryGetValue(thread.SuspectId ?? "", out Vector3 start))
                    continue;
                if (!evidencePinPos.TryGetValue(thread.EvidenceId ?? "", out Vector3 end))
                    continue;

                bool isLit = thread.Highlighted
                    || (!string.IsNullOrEmpty(_selectedSuspectId) && thread.SuspectId == _selectedSuspectId)
                    || (!string.IsNullOrEmpty(_selectedEvidenceId) && thread.EvidenceId == _selectedEvidenceId);

                var obj = new GameObject("Dynamic thread " + i);
                obj.transform.SetParent(_threadRoot.transform, true);
                var lr = obj.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 5;
                float sag = 0.09f + (i % 3) * 0.03f;
                for (int pt = 0; pt < 5; pt++)
                {
                    float u = pt / 4f;
                    Vector3 p = Vector3.Lerp(start, end, u);
                    p.y -= Mathf.Sin(u * Mathf.PI) * sag;
                    p.z -= Mathf.Sin(u * Mathf.PI) * 0.025f;
                    lr.SetPosition(pt, p);
                }
                lr.startWidth = isLit ? 0.028f : 0.018f;
                lr.endWidth = isLit ? 0.024f : 0.015f;
                lr.numCapVertices = 4;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.sharedMaterial = isLit ? highlightMat : threadMat;
            }

            UpdatePropHighlights3D();
        }

        private void RunBoardAnalysis()
        {
            var suspects = (_caseData?.suspects ?? new LoboSuspect[0])
                .Where(s => s != null)
                .Select(s => new LoboSuspectSummary { Id = s.id, Name = s.name, Role = s.role, Alibi = s.alibi, Testimony = s.testimony });
            var evidence = (_caseData?.evidence ?? new LoboEvidence[0])
                .Where(e => e != null)
                .Select(e => new LoboEvidenceSummary { Id = e.id, Title = e.title, FoundAt = e.foundAt, Description = e.description, Usable = IsUsableEvidence(e) });
            _boardAnalysis = LoboStoryEngine.AnalyzeBoard(_boardThreads, suspects, evidence);
        }

        private void DrawNotebook(VisualElement parent)
        {
            RunBoardAnalysis();
            var board = Surface(parent, "Czerwone nici 3D   /   " + _boardThreads.Count);
            Instrument(board,"MAP","POWIĄZANIA   /   "+_boardThreads.Count);
            AddStamp(board, _boardAnalysis.ReadinessScore >= 70 ? "SPÓJNA TABLICA" : "ANALIZA W TOKU",
                _boardAnalysis.ReadinessScore >= 70 ? "teal" : "amber");
            Meter(board, "SPÓJNOŚĆ DOWODÓW", _boardAnalysis.ReadinessScore, new Color(0.24f, 0.78f, 0.72f));
            Text(board, _boardAnalysis.Recommendation, 13, false, _muted);

            if (_boardAnalysis.Findings != null && _boardAnalysis.Findings.Count > 0)
            {
                var findingsBox = Surface(board, "Wykryte zbieżności i sprzeczności");
                foreach (string finding in _boardAnalysis.Findings)
                    Text(findingsBox, "• " + finding, 13, true, _amber);
            }

            if (_boardThreads.Count == 0 && _links.Count == 0)
            {
                Text(board, "Wybierz przedmiot i świadka w zakładce Tropy. Połącz ich w zakładce Świadkowie.");
            }
            foreach (var thread in _boardThreads.ToArray())
            {
                var linkCard = Surface(board);
                string label = thread.SuspectName + "   /   " + thread.EvidenceTitle + "   /   " + thread.FoundAt;
                Text(linkCard, (thread.Highlighted ? "★ " : "") + label, 15, true, thread.Highlighted ? _amber : _paper);
                Action(linkCard, "ODEPNIJ POWIĄZANIE", () =>
                {
                    _boardThreads.Remove(thread);
                    _links.RemoveAll(l => l.Contains(thread.SuspectName) && l.Contains(thread.EvidenceTitle));
                    _audio?.PlayPaperFlip();
                    RunBoardAnalysis();
                    RebuildDynamicThreads3D();
                    SaveCurrentProgress();
                    ShowGame();
                });
            }

            var note = new TextField("Własna hipoteza") { multiline = true, maxLength = 600, value = _notebook };
            note.style.minHeight = 94;
            note.RegisterValueChangedCallback(evt => { _notebook = evt.newValue; SaveCurrentProgress(); });
            board.Add(note);
            Text(board, "Notatka i nici zapisują się lokalnie na tym urządzeniu.", 12, false, _muted);

            var log = Surface(parent, "Dziennik czynności");
            if (_actionNotes.Count == 0) Text(log, "Nie zarejestrowano jeszcze czynności.", 14, false, _muted);
            if (_actionNotes.Count > 40) Text(log, "Ostatnie 40 z " + _actionNotes.Count + " czynności", 13, false, _muted);
            foreach (string entry in _actionNotes.AsEnumerable().Reverse().Take(40)) Text(log, entry);
        }

        private void EnsureDispatchEpisode()
        {
            if (_dispatchEpisode != null && _dispatchEpisode.CaseKey == (_caseData?.gameId ?? "LOBO-0217"))
                return;
            string witnessName = _caseData?.suspects?.FirstOrDefault(s => s != null)?.name ?? "";
            string clueTitle = _caseData?.evidence?.FirstOrDefault(e => e != null)?.title ?? "";
            _dispatchEpisode = LoboStoryEngine.BuildDispatchEpisode(_caseData?.gameId ?? "LOBO-0217", _theme, witnessName, clueTitle);
        }

        private void DrawDispatch(VisualElement parent)
        {
            EnsureDispatchEpisode();
            var card = Surface(parent, _dispatchEpisode.StampCode + "   /   Wątek 02:17");
            if (_hardcoreFailed)
            {
                Text(card, "Sprawa zakończona. Otwórz werdykt.");
                return;
            }

            if (_dispatchAct >= 4)
            {
                AddStamp(card, "ARCHIWUM 02:17–02:51", "amber");
                Text(card, string.IsNullOrEmpty(_dispatchSummary) ? _dispatch : _dispatchSummary, 14, false, _paper);
                if (!string.IsNullOrEmpty(_dispatchPressLine))
                    Text(card, "DOPISEK DO PRASY: " + _dispatchPressLine, 12, true, _amber);
                return;
            }

            LoboDispatchAct act = LoboStoryEngine.GetBranchingDispatchAct(_dispatchEpisode, _dispatchAct, _dispatchAct1Choice, _dispatchAct2Choice);
            AddStamp(card, "AKT " + act.ActNumber + " / 3", _dispatchAct == 1 ? "amber" : (_dispatchAct == 2 ? "teal" : "red"));
            Text(card, act.Title, 16, true, _amber);
            Text(card, act.Scene, 14, false, _paper);

            foreach (var choice in act.Choices)
            {
                var current = choice;
                var btn = Action(card, current.Label + "   /   " + current.Hint + (_dispatchAct == 1 ? " (1 akcja)" : " (bezpłatnie)"), () =>
                {
                    if (_dispatchAct == 1 && !SpendInvestigationAction("02:17 Akt I — " + current.Label))
                    {
                        ShowGame();
                        return;
                    }
                    if (current.RevealNextEvidence)
                    {
                        var clue = _caseData.evidence?.FirstOrDefault(e => e != null && !_revealedEvidence.Contains(e.id)
                            && LoboClientRules.CanRevealEvidence(e.id, e.burned, e.unlockRound, _round, _burnedEvidence));
                        if (clue != null)
                        {
                            _selectedEvidenceId = clue.id;
                            _revealedEvidence.Add(clue.id);
                        }
                    }
                    _heat = Mathf.Clamp(_heat + current.HeatDelta, 0, 100);
                    _nerves = Mathf.Clamp(_nerves + current.NervesDelta, 0, 100);
                    _suspicion = Mathf.Clamp(_suspicion + current.SuspicionDelta, 0, 100);
                    _score = Mathf.Clamp(_score + current.ScoreDelta, 0, 1000);
                    _dispatchPressLine = current.PressLine;
                    string dryRemark = LoboStoryEngine.BuildDryRemark("dispatch", _dispatchAct, current.Id, true);
                    string outcomeWithTone = current.Outcome + " " + dryRemark;
                    _dispatchSummary = string.IsNullOrEmpty(_dispatchSummary)
                        ? outcomeWithTone
                        : _dispatchSummary + " " + outcomeWithTone;
                    _dispatch = _dispatchSummary;
                    if (_dispatchAct == 1) _dispatchAct1Choice = current.Id;
                    else if (_dispatchAct == 2) _dispatchAct2Choice = current.Id;
                    else
                    {
                        _dispatchAct3Choice = current.Id;
                        if (_campaign != null)
                        {
                            LoboCampaignStore.UnlockAchievement(_campaign, "dispatch_archivist");
                            SaveCampaignState();
                        }
                    }
                    _dispatchAct++;
                    _actionNotes.Add("02:17 — " + current.Stamp + ": " + current.Outcome);
                    _audio?.PlayStamp();
                    SaveCurrentProgress();
                    SpeakNarration(current.Outcome, "dispatch/act" + (_dispatchAct - 1));
                    ShowGame();
                }, _dispatchAct >= 2);
                if (_dispatchAct == 1) btn.SetEnabled(_actionsRemaining > 0);
            }
        }

        private void DrawNightFile(VisualElement parent)
        {
            string title, scene, question, answer, firstDecoy, secondDecoy, clue, ending;
            switch (_mode)
            {
                case "solo_action":
                    title = "Ostatni kurs";
                    scene = "O 02:17 kurier wsiada do windy. Za cztery minuty zamknie bramę. Schody zajmą pięć minut. Tunel to dwie minuty biegu i minuta na kratę. Na windę czekasz cztery minuty.";
                    question = "Którędy zdążysz przed zamknięciem?";
                    answer = "Tunelem"; firstDecoy = "Schodami"; secondDecoy = "Windą";
                    clue = "Musisz dotrzeć przed 02:21.";
                    ending = "Za kratą leży otwarta torba. Kurier zabrał tylko jedną klatkę filmu.";
                    break;
                case "solo_interrogate":
                    title = "Głuchy telefon";
                    scene = "Recepcjonista rozmawiał z portierem od 02:14 do 02:19. Jedyna linia w hotelu była wtedy zajęta. Dzwonienie z zewnątrz nie było możliwe.";
                    question = "Które zeznanie przeczy zapisowi centrali?";
                    answer = "„Dodzwoniłem się z dworca o 02:17”.";
                    firstDecoy = "„O 02:15 słyszałam rozmowę”."; secondDecoy = "„O 02:20 nikt nie odebrał”.";
                    clue = "Zwróć uwagę na kierunek i czas połączenia.";
                    ending = "Rozmówca przyznaje, że znał numer z gazety. Ktoś opłacił mu fałszywe alibi.";
                    break;
                case "pass_play":
                    title = "Ręka w rękawiczce";
                    scene = "Przekażcie telefon po przeczytaniu jednego zdania na osobę. Koperta była u Izy przed Olkiem. Nina dostała ją po Olku. Tylko druga osoba dotykała jej bez rękawiczek.";
                    question = "Czyich odcisków szukacie?";
                    answer = "Olka"; firstDecoy = "Izy"; secondDecoy = "Niny";
                    clue = "Zrekonstruujcie kolejność przekazania.";
                    ending = "Drugi komplet odcisków należy do osoby, której dziś nie ma przy stole.";
                    break;
                default:
                    title = "Drugi negatyw";
                    scene = "Na zdjęciu peronu zegar wskazuje 02:17. W szybie kiosku widać tarczę tego samego zegara. Technik twierdzi, że fotografia jest montażem.";
                    question = "Co powinna pokazać lustrzana tarcza na prawdziwym zdjęciu?";
                    answer = "09:43"; firstDecoy = "10:17"; secondDecoy = "02:43";
                    clue = "Odbij wskazówki względem osi od dwunastki do szóstej.";
                    ending = "Odbicie się zgadza. W powiększeniu dostrzegasz za szybą zaginionego fotografa.";
                    break;
            }
            var file = LoboCaseFiles.Find(_caseData.caseId);
            if(file!=null)
            {
                title=file.Title; scene=file.Scene; question=file.Question;
                answer=file.Answer; firstDecoy=file.First; secondDecoy=file.Second;
                clue=file.Hint; ending=file.Twist;
            }
            var card = Surface(parent, "AKTA DODATKOWE");
            Text(card, title, 17, true, _paper);
            Text(card, scene, 13, false, _muted);
            Text(card, question, 14, true, _amber);
            if (string.IsNullOrEmpty(_nightFileChoice))
            {
                if (_nightFileHintUsed) Text(card, clue, 12, false, _muted);
                var options = new[] { answer, firstDecoy, secondDecoy };
                int offset = 0;
                foreach (char ch in (_caseData.gameId ?? "")) offset = (offset * 31 + ch) % 3;
                for (int i = 0; i < options.Length; i++)
                {
                    string option = options[(i + offset) % options.Length];
                    Action(card, option, () =>
                    {
                        if(_nightFileChoice.Length!=0 || _busy || _screen!="game")return;
                        _nightFileChoice = option;
                        bool sideCaseSolved = option == answer;
                        LoboSideCaseImpact impact = LoboStoryEngine.EvaluateSideCase(sideCaseSolved);
                        _score = Mathf.Clamp(_score + impact.ScoreDelta, 0, 1000);
                        _heat = Mathf.Clamp(_heat + impact.HeatDelta, 0, 100);
                        _suspicion = Mathf.Clamp(_suspicion + impact.SuspicionDelta, 0, 100);
                        _nerves = Mathf.Clamp(_nerves + impact.NervesDelta, 0, 100);
                        _timePenaltySeconds = Mathf.Clamp(_timePenaltySeconds + impact.TimePenaltyDelta, 0, 7200);
                        _actionNotes.Add("Wątek poboczny — " + title + ": " + (sideCaseSolved ? "trafny trop" : "fałszywy trop") + " (" + option + "). " + impact.Summary);
                        _audio?.PlayStamp();
                        SaveCurrentProgress();
                        ShowGame();
                    });
                }
                if (!_nightFileHintUsed)
                    Action(card, "POPROŚ O WSKAZÓWKĘ", () => { _nightFileHintUsed = true; SaveCurrentProgress(); ShowGame(); });
            }
            else
            {
                bool solved = _nightFileChoice == answer;
                Text(card, solved ? "TRAFNY TROP  /  " + _nightFileChoice : "FAŁSZYWY TROP  /  " + _nightFileChoice, 14, true, solved ? _amber : new Color(.92f, .42f, .34f));
                Text(card, solved ? ending : "Trop odrzucony. Rozwiązanie: " + answer + ". " + clue, 13, false, _paper);
                Text(card, LoboStoryEngine.BuildDryRemark(_mode, 0, "", solved), 12, true, _muted);
                if (solved && string.IsNullOrEmpty(_nightFileResolution))
                {
                    void Resolve(bool publish)
                    {
                        if(_nightFileResolution.Length!=0 || _busy || _screen!="game")return;
                        _protectedSource=!publish;
                        _nightFileResolution=publish
                            ? "Świadek rozpoznaje trop w ogłoszeniu. Dostajesz 10 pkt, podejrzenia rosną o 8."
                            : "Źródło pozostaje anonimowe. Podejrzenia spadają o 5.";
                        _score=Mathf.Min(1000,_score+(publish?10:0));
                        _suspicion=Mathf.Clamp(_suspicion+(publish?8:-5),0,100);
                        _actionNotes.Add(title+" • "+_nightFileResolution);
                        if(_mode=="solo_action" && _suspicion>=95)_fileTab=5;
                        SaveCurrentProgress();
                        ShowGame();
                    }
                    Action(card,"UJAWNIJ TROP   +10 pkt / +8 podejrzeń",()=>Resolve(true),true);
                    if(_mode=="solo_noir" && LoboCampaignStore.Arcs.Any(a=>Array.IndexOf(a.Missions,_caseData.caseId) is 0 or 1))
                        Text(card,"Po wygranej chronione źródło pomoże w kolejnym akcie kampanii.",13,false,Ice);
                    Action(card,"CHROŃ ŹRÓDŁO   −5 podejrzeń",()=>Resolve(false));
                }
                if (!string.IsNullOrEmpty(_nightFileResolution)) Text(card, _nightFileResolution, 13, true, _amber);
            }
            Text(card, "Wynik zagadki wpływa na punktację, presję, podejrzenia i czas całego śledztwa.", 10, false, _muted);
        }

        private void ChapterBeat(VisualElement parent,string caseId,int beat)
        {
            var chapter=LoboCaseFiles.Read(caseId);
            if(chapter==null)return;
            string line=beat==0?chapter.Opening:beat==1?chapter.Turn:beat==2?chapter.Win:chapter.Loss;
            var panel=new VisualElement();
            panel.style.paddingLeft=11;panel.style.marginTop=6;panel.style.marginBottom=9;
            panel.style.borderLeftWidth=2;panel.style.borderLeftColor=beat<2?Ice:Gold;
            parent.Add(panel);
            Text(panel,beat==0?"PROLOG":beat==1?"NA MARGINESIE AKT":"EPILOG",12,true,beat<2?Ice:Gold);
            Text(panel,line,16,false,_paper);
            if(NarrationAllowed())
                Action(panel,"Odsłuchaj fragment",()=>{_tts?.Stop();NightVoice(line);});
        }

        private void DrawIntroSequence(VisualElement body)
        {
            var card = Surface(body);
            card.AddToClassList("lobo-intro-card");
            LoboThemePalette p = _activePalette ?? LoboThemePalettes.Get(_theme);
            AddStamp(card,"TAJNE   /   "+p.StampCode,"amber");
            CinematicReveal(card,"briefing|"+_caseData.gameId);
            Text(card,_caseData.title,IsCompactDevice?22:30,true,_paper);
            ChapterBeat(card,_caseData.caseId,0);
            Text(card,_caseData.spark,17,true,Ice);
            int actor=_theme=="fantasy" || _theme=="occult" || _theme=="horror"?2:
                _theme=="cyber" || _theme=="spy" || _theme=="scifi"?1:0;
            DispatchPortrait(card,actor,actor==2?"Zmarli są świetnymi świadkami. Rzadko zmieniają zeznania.":
                actor==1?"Nadaję na otwartym kanale. Prywatność zapewnia nam fatalny zasięg.":
                "Mam polecony do rąk własnych. Adresatowi zostało już tylko alibi.");
            string objective=_mode=="solo_action"?"Utrzymaj podejrzenia poniżej 95%. Masz jedno wezwanie osłony.":
                _mode=="solo_interrogate"?"Zaznacz sprzeczne zeznanie i skonfrontuj je z dowodem.":
                "Znajdź pierwszy ślad w terenie i zestaw go z zeznaniem.";
            Text(card,objective,15,true,Gold);
            var details=new Foldout{text="Pełna odprawa",value=false};
            card.Add(details);
            Text(details,_caseData.narration,15,false,_paper);
            Text(details,Briefing(),14,false,_muted);

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            row.style.marginTop = 12f;
            card.Add(row);

            Action(row,_mode=="solo_action"?"WEJDŹ DO AKCJI":_mode=="solo_interrogate"?"PRZEJDŹ DO PRZESŁUCHANIA":"WEJDŹ W TEREN",()=>{
                if(!_introActive)return;
                _introActive=false;
                _audio?.PlayStamp();
                if(CanEnterField())OpenFieldScene();else ShowGame();
            },true);
        }

        private bool CanUsePrivateSabotage()
        {
            return _mode=="pass_play" && _screen=="game" && !_busy && _currentSeatIndex>=0 && _currentSeatIndex<_seats.Count
                && LoboClientRules.PrivateMole(_showSecret,_ballotOpen,_seats[_currentSeatIndex].TableRole)
                && LoboClientRules.CanSabotage(_sabotageUsed,_settings.mechanics.silentSabotage,_hardcoreFailed,true);
        }

        private void ExecuteSabotage(LoboSabotageKind kind)
        {
            if(!CanUsePrivateSabotage())return;
            var outcome = LoboClientRules.ApplySabotage(kind, _sabotageUsed, _heat, _timePenaltySeconds, _settings.mechanics.silentSabotage, _hardcoreFailed);
            _sabotageHint = outcome.LogLine;
            if (outcome.Allowed)
            {
                _sabotageUsed = outcome.NextSabotageUsed;
                _heat = outcome.NextHeat;
                _timePenaltySeconds = outcome.NextTimePenaltySeconds;
                _actionNotes.Add(outcome.LogLine);
            }
            ShowGame();
        }

        private void UpdateVoteClock()
        {
            if (_screen != "game" || _mode != "pass_play" || !_ballotOpen || _voteDeadline < 0f) return;
            int remaining = Mathf.Max(0, Mathf.CeilToInt(_voteDeadline - Time.realtimeSinceStartup));
            if (Time.realtimeSinceStartup >= _voteDeadline)
            {
                CommitPrivateVote(_currentVoterIndex, "", true);
                return;
            }
            if (_privateVoteTimerLabel != null) {
                _privateVoteTimerLabel.text = "ZEGAR GŁOSU: " + remaining + " s";
                _privateVoteTimerLabel.style.color = remaining <= 5 ? new Color(.98f,.35f,.2f) : _amber;
            }
            if (_privateVoteTimerFill != null)
                _privateVoteTimerFill.style.width = Length.Percent(LoboClientRules.ProgressPercent(remaining,_voteTimerPresetSeconds));
        }

        private void CommitPrivateVote(int expectedIndex, string targetUid, bool timedOut = false)
        {
            if (_screen != "game" || _mode != "pass_play" || !LoboClientRules.CanCommitPrivateVote(expectedIndex,_currentVoterIndex,_seats.Count,_ballotOpen,_busy)) return;
            if (_voteDeadline >= 0f && Time.realtimeSinceStartup >= _voteDeadline) { targetUid = ""; timedOut = true; }
            if (!string.IsNullOrEmpty(targetUid) && (!_seats.Any(s=>s.Identity!=null && s.Identity.Uid==targetUid) || (_runoffCandidates.Count>0 && !_runoffCandidates.Contains(targetUid)))) return;
            _seats[_currentVoterIndex].VoteTarget = targetUid ?? "";
            _currentVoterIndex++;
            _ballotOpen = false;
            _voteDeadline = -1f;
            _showSecret = false;
            _status = timedOut ? "Czas na głos minął. Pusta karta została zapieczętowana." : "Głos zapieczętowany. Przekaż urządzenie następnej osobie.";
            if (timedOut) _audio?.PlayAlert(); else _audio?.PlayStamp();
            ShowGame();
        }

        private void ResolvePassPlayBallot()
        {
            if (_busy || _ballotOpen || _currentVoterIndex < _seats.Count || !LoboClientRules.CanStartPrivateVoting(_seats.Count,_seats.Count(s=>s.IsRevealed))) return;
            var allowed = _runoffCandidates.Count > 0
                ? _runoffCandidates
                : _seats.Where(s => s.Identity != null).Select(s => s.Identity.Uid).ToList();
            var votes = _seats.Select(s => s.VoteTarget ?? "").ToList();
            var res = LoboClientRules.ResolveVotes(votes, allowed, _runoffRound);
            _status = res.Summary;
            if (res.NeedsRunoff)
            {
                _runoffRound++;
                _resolvedRunoffThisCase = true;
                if (_campaign != null)
                {
                    LoboCampaignStore.UnlockAchievement(_campaign, "runoff_judge");
                    SaveCampaignState();
                }
                _runoffCandidates.Clear();
                _runoffCandidates.AddRange(res.Leaders);
                _currentVoterIndex = 0;
                _ballotOpen = false;
                _voteDeadline = -1f;
                foreach (var seat in _seats) seat.VoteTarget = "";
                _audio?.PlayGavel();
                ShowGame();
                return;
            }
            SubmitFinale();
        }

        private bool _routeSolved;
        private string _roomRouteSolved="",_routeKey="";
        private readonly List<int> _routeDraft=new List<int>();
        private float _routeCooldown;
        private int AvailableFiles => (_caseData?.evidence??Array.Empty<LoboEvidence>()).Count(e=>e!=null &&
            LoboClientRules.CanRevealEvidence(e.id,e.burned,e.unlockRound,_round,_burnedEvidence));
        private bool LocalProofReady => _routeSolved;
        private static string RoomProofId(LoboRemoteRoomSnapshot room)=>room.Code+"|"+room.GameId+"|"+room.CaseFile?.caseId;
        private static bool RoomHasProofMaterial(LoboRemoteRoomSnapshot room)
        {
            var available=(room.CaseFile?.evidence??Array.Empty<LoboEvidence>())
                .Where(e=>e!=null && !e.burned && e.unlockRound<=room.Round && !string.IsNullOrEmpty(e.id)).ToArray();
            return LoboRoomRules.CanOpenBallot(room.Round,available.Length,available.Count(e=>e.isRevealed));
        }

        private void DrawRoute(VisualElement parent,LoboRemoteRoomSnapshot room=null)
        {
            bool online=room!=null;
            bool table=!online && _mode=="pass_play";
            string key=online?RoomProofId(room):_mode+"|"+_caseData.gameId;
            if(online?_roomRouteSolved==key:_routeSolved)return;
            if(!online && !LoboClientRules.ReadyForReconstruction(AvailableFiles,UsableEvidenceCount(),_actionsRemaining))
            {
                Text(parent,"Porównaj dostępne ślady. Zabezpiecz "+Math.Min(2,AvailableFiles)+" przed odtworzeniem trasy.",14,true,Ice);
                Action(parent,"PRZEJDŹ DO DOWODÓW",()=>SwitchGameTab(1));return;
            }
            if(key!=_routeKey){_routeKey=key;_routeDraft.Clear();_routeCooldown=0;}
            bool host=online && room.HostUid==_remoteIdentity?.Uid;
            bool split=online && room.Players.Count(p=>!p.IsSpectator)>1;
            string[] stops=(online?room.Theme:_theme) switch {
                "scifi"=>new[]{"Śluza","Hangar","Mostek","Dok"},
                "fantasy" or "occult"=>new[]{"Kuźnia","Krypta","Studnia","Brama"},
                "cyber" or "spy"=>new[]{"Węzeł","Tunel","Nadajnik","Dach"},
                "hotel" or "classic"=>new[]{"Hol","Ogród","Garaż","Salon"},
                _=>new[]{"Rampa","Kiosk","Poczta","Most"}
            };
            var route=LoboClientRules.CourierRoute(key);
            bool reverse=route[2]<route[3];
            var card=Surface(parent,"Odtwórz trasę kuriera");
            Text(card,"Kurier z kopią akt minął każdy punkt raz. Połącz punkty w kolejności przejazdu.",14,false,_paper);
            if(!split || host)Text(card,"Nagranie • "+stops[route[0]]+(reverse?" zaraz po punkcie ":" tuż przed punktem ")+stops[route[1]]+".",14,true,Ice);
            if(!split || !host)Text(card,"Meldunek • "+stops[route[3]]+(reverse?" dwa postoje przed punktem ":" dwa postoje po punkcie ")+stops[route[1]]+".",14,true,Gold);
            if(split)Text(card,host?"Poproś zespół o meldunek.":"Przekaż meldunek gospodarzowi. To on wyznacza trasę.",13,false,_paper);
            if(online && !host)return;
            if(table)Text(card,"Jedna osoba czyta nagranie, druga sprawdza meldunek. Uzgodnijcie trasę przed otwarciem urny.",13,false,Ice);
            var map=new VisualElement();
            map.style.height=174;map.style.flexShrink=0;map.style.backgroundColor=new Color(.025f,.06f,.09f);card.Add(map);
            var backdrop=new Image{image=LoboIcons.LoadThemeBackdrop(online?room.Theme:_theme),scaleMode=ScaleMode.ScaleAndCrop,pickingMode=PickingMode.Ignore};
            backdrop.style.position=Position.Absolute;backdrop.style.width=backdrop.style.height=Length.Percent(100);backdrop.style.opacity=.32f;map.Add(backdrop);
            var path=new VisualElement{pickingMode=PickingMode.Ignore};
            path.style.position=Position.Absolute;path.style.width=path.style.height=Length.Percent(100);map.Add(path);
            path.generateVisualContent+=ctx=>{
                if(_routeDraft.Count<2)return;
                var p=ctx.painter2D;p.strokeColor=Gold;p.lineWidth=3;p.BeginPath();
                for(int i=0;i<_routeDraft.Count;i++){
                    int k=_routeDraft[i];var point=new Vector2(path.contentRect.width*(k%2==0?.24f:.76f),k<2?31:143);
                    if(i==0)p.MoveTo(point);else p.LineTo(point);
                }
                p.Stroke();
            };
            var markers=new Button[4];
            var status=Text(card,"",13,false,Ice);
            Button verify=null;
            void UpdateMap()
            {
                for(int i=0;i<4;i++){
                    int number=_routeDraft.IndexOf(i);
                    markers[i].text=(number<0?"":(number+1)+" · ")+stops[i];PaintControl(markers[i],number>=0);
                }
                path.MarkDirtyRepaint();
                status.text=_routeDraft.Count==0?"Dotknij pierwszego punktu.":string.Join(" → ",_routeDraft.Select(i=>stops[i]));
                verify.SetEnabled(_routeDraft.Count==4 && Time.unscaledTime>=_routeCooldown);
            }
            for(int i=0;i<4;i++)
            {
                int id=i;
                var b=ControlButton(map,stops[i],()=>{
                    int at=_routeDraft.IndexOf(id);
                    if(at<0)_routeDraft.Add(id);else _routeDraft.RemoveRange(at,_routeDraft.Count-at);
                    _audio?.PlayPin();UpdateMap();
                });
                markers[i]=b;b.style.position=Position.Absolute;b.style.left=Length.Percent(i%2==0?1:53);
                b.style.width=Length.Percent(45);b.style.top=i<2?6:118;b.style.height=48;
            }
            verify=Action(card,"SPRAWDŹ TRASĘ",()=>{
                if(_routeKey!=key || _routeDraft.Count!=4 || Time.unscaledTime<_routeCooldown || _busy)return;
                if(online && (_remoteRoom?.Phase!="round" || RoomProofId(_remoteRoom)!=key || _remoteRoom.HostUid!=_remoteIdentity?.Uid))return;
                if(LoboClientRules.RouteFits(_routeDraft.ToArray(),route,reverse))
                {
                    _audio?.PlayStamp();_routeDraft.Clear();
                    if(online){_roomRouteSolved=key;ShowMenu();}
                    else{_routeSolved=true;_actionNotes.Add("Potwierdzono trasę kuriera.");SaveCurrentProgress();ShowGame();}
                    return;
                }
                _routeDraft.Clear();_routeCooldown=Time.unscaledTime+3;UpdateMap();_audio?.PlayAlert();
                if(!online){
                    _timePenaltySeconds=Math.Min(7200,_timePenaltySeconds+15);
                    _heat=Math.Min(100,_heat+8);SaveCurrentProgress();
                }
                status.text=online?"Niezgodność. Porównajcie oba meldunki.":"Niezgodność z zapisem. +15 s kary, +8 napięcia.";
            },true);
            UpdateMap();
            verify.schedule.Execute(()=>verify.SetEnabled(_routeDraft.Count==4 && Time.unscaledTime>=_routeCooldown)).Every(300);
        }

        private void DrawBallot(VisualElement card)
        {
            if (_runoffRound > 0)
                AddStamp(card, "DOGRYWKA " + _runoffRound + " / " + LoboClientRules.MaxRunoffRounds, "amber");
            int rolesRead = _seats.Count(s=>s.IsRevealed);
            if (!LoboClientRules.CanStartPrivateVoting(_seats.Count,rolesRead)) {
                AddProgress(card,"Przeczytane koperty: " + rolesRead + " / " + _seats.Count,rolesRead,_seats.Count,new Color(.61f,.9f,.73f));
                Text(card,"Najpierw wszyscy gracze otwierają swoje role. Dopiero wtedy urna będzie dostępna.",14,false,_paper);
                return;
            }
            if(!_routeSolved && _currentVoterIndex==0 && _runoffRound==0){DrawRoute(card);return;}
            AddProgress(card,"Zapieczętowane głosy: " + _currentVoterIndex + " / " + _seats.Count,_currentVoterIndex,_seats.Count,new Color(.61f,.9f,.73f));

            if (!_ballotOpen && !string.IsNullOrEmpty(_sabotageHint))
                Text(card, _sabotageHint, 12, true, new Color(0.95f, 0.48f, 0.36f));

            if (_currentVoterIndex >= _seats.Count)
            {
                Text(card, "Głosowanie zamknięte. Otwórz urnę, aby sprawdzić remis lub policzyć wynik.");
                Action(card, "SPRAWDŹ URNĘ", ResolvePassPlayBallot, true);
                return;
            }

            int voterIndex = _currentVoterIndex;
            Seat voter = _seats[voterIndex];
            if (!_ballotOpen)
            {
                Action(card, "GŁOSUJE: " + voter.Name + "   /   OTWÓRZ KARTĘ", () =>
                {
                    if (_busy || _ballotOpen || voterIndex != _currentVoterIndex || !_routeSolved) return;
                    _ballotOpen = true;
                    _currentSeatIndex = _currentVoterIndex;
                    _voteDeadline = _voteTimerPresetSeconds > 0 ? Time.realtimeSinceStartup + _voteTimerPresetSeconds : -1f;
                    _audio?.PlayPaperFlip();
                    ShowGame();
                });
                return;
            }

            if (_voteTimerPresetSeconds > 0 && _voteDeadline > 0f) {
                int remaining = Mathf.Max(0, Mathf.CeilToInt(_voteDeadline - Time.realtimeSinceStartup));
                _privateVoteTimerLabel = Text(card, "ZEGAR GŁOSU: " + remaining + " s", 16, true, _amber);
                _privateVoteTimerFill = AddProgress(card,"POZOSTAŁY CZAS",remaining,_voteTimerPresetSeconds,new Color(.61f,.9f,.73f));
            }

            var eligible = _runoffCandidates.Count > 0
                ? _seats.Where(s => s.Identity != null && _runoffCandidates.Contains(s.Identity.Uid)).ToList()
                : _seats.ToList();
            var names = eligible.Select((seat, i) => (i + 1) + ". " + seat.Name).ToList();
            names.Insert(0, "Wybierz osobę przy stole");
            var vote = new DropdownField(voter.Name, names, 0);
            card.Add(vote);
            var commit = Action(card, "ZAPIECZĘTUJ I PRZEKAŻ", () =>
            {
                if (vote.index <= 0 || vote.index > eligible.Count) return;
                CommitPrivateVote(voterIndex, eligible[vote.index - 1].Identity?.Uid);
            }, true);
            commit.SetEnabled(false);
            vote.RegisterValueChangedCallback(evt => commit.SetEnabled(vote.index > 0));
            Action(card,"ODDAJ PUSTĄ KARTĘ",()=>CommitPrivateVote(voterIndex,""));
        }

        private void DrawArchive(VisualElement parent)
        {
            var card = Surface(parent, "Archiwum scenariuszy");
            if (!_catalogLoaded && !_catalogLoading)
            {
                _catalogLoading = true;
                StartCoroutine(_api.GetCatalog(
                    json =>
                    {
                        _catalogLoading = false;
                        _catalogLoaded = true;
                        _catalogError = "";
                        try
                        {
                            var resp = JsonUtility.FromJson<LoboCatalogResponse>(json);
                            _catalogEntries.Clear();
                            if (resp?.cases != null) _catalogEntries.AddRange(resp.cases.Where(c => c != null));
                        }
                        catch (Exception) { _catalogError = "Nie udało się odczytać katalogu."; }
                        if (_screen == "menu") ShowMenu();
                    },
                    err =>
                    {
                        _catalogLoading = false;
                        _catalogLoaded = true;
                        _catalogError = err ?? "Katalog chwilowo niedostępny.";
                        if (_screen == "menu") ShowMenu();
                    }));
            }

            if (_catalogLoading) { Text(card, "Pobieranie katalogu z centrali…", 13, false, _muted); return; }
            if (!string.IsNullOrEmpty(_catalogError)) { Text(card, _catalogError, 12, false, _muted); Action(card, "SPRÓBUJ PONOWNIE", () => { _catalogLoaded = false; ShowMenu(); }); return; }

            var filtered = _catalogEntries.Where(c => string.IsNullOrEmpty(_theme) || c.theme == _theme).ToList();
            if (filtered.Count == 0)
            {
                Text(card, "Brak gotowych akt dla świata „" + _theme + "”. Wylosuj sprawę z katalogu lub wybierz inny świat.", 12, false, _muted);
                return;
            }

            const int pageSize = 3;
            int totalPages = Math.Max(1, (filtered.Count + pageSize - 1) / pageSize);
            _catalogPage = Mathf.Clamp(_catalogPage, 0, totalPages - 1);
            Text(card, "Świat: " + LoboThemePalettes.Get(_theme).Label + "  ·  Scenariusze: " + filtered.Count + "  ·  Strona " + (_catalogPage + 1) + "/" + totalPages, 12, false, _muted);

            foreach (var entry in filtered.Skip(_catalogPage * pageSize).Take(pageSize))
            {
                bool active = _presetId == entry.id;
                var row = Surface(card);
                CaseFrame(row,entry.theme,entry.id.ToUpperInvariant());
                Text(row, entry.title, 15, true, active ? _amber : _paper);
                Text(row, entry.settingLabel, 11, false, _muted);
                Text(row, entry.spark, 12, false, _paper);
                var puzzle=LoboCaseFiles.Find(entry.id);
                if(puzzle!=null)Text(row,"ZAGADKA   /   "+puzzle.Title,12,true,Ice);
                Action(row, active ? "✓ WYBRANY SCENARIUSZ" : "WYBIERZ Z ARCHIWUM", () =>
                {
                    _presetId = active ? "" : entry.id;
                    _audio?.PlayPaperFlip();
                    ShowMenu();
                }, active);
            }

            if (totalPages > 1)
            {
                var nav = new VisualElement();
                nav.style.flexDirection = FlexDirection.Row;
                card.Add(nav);
                Action(nav, "← POPRZEDNIA", () => { _catalogPage = Math.Max(0, _catalogPage - 1); ShowMenu(); }).SetEnabled(_catalogPage > 0);
                Action(nav, "NASTĘPNA →", () => { _catalogPage = Math.Min(totalPages - 1, _catalogPage + 1); ShowMenu(); }).SetEnabled(_catalogPage < totalPages - 1);
            }
        }

        private void DrawCloudArchivePanel(VisualElement parent)
        {
            var local = Surface(parent, "Prywatny profil na tym urządzeniu");
            Text(local, "ZAMKNIĘTE AKTA: " + PlayerPrefs.GetInt("lobo.cases",0) + "  ·  REKORD: " + PlayerPrefs.GetInt("lobo.best",0) + " pkt", 15, true, _amber);
            if (_campaign != null) {
                Text(local, "Zwycięstwa: " + _campaign.totalCasesWon + "  ·  Najlepsza seria: " + _campaign.bestStreak, 13, false, _paper);
                foreach(var title in (_campaign.recentCaseTitles ?? Array.Empty<string>()).Take(4)) Text(local,title,13,false,_muted);
            }
            Text(local,"Sprawy lokalne zapisują wynik i kampanię na tym urządzeniu. Ranking Cloudflare jest osobny.",13,false,_muted);
            DrawProfileAchievements(parent);
            var card = Surface(parent, "Ranking i historia starej centrali");
            if (_cloudArchiveLoading)
            {
                Text(card, "Pobieranie danych z Cloud SQL…", 13, false, _muted);
                return;
            }
            if (!string.IsNullOrEmpty(_cloudArchiveError))
                Text(card, _cloudArchiveError, 12, false, new Color(0.95f, 0.48f, 0.36f));

            var btnRow = new VisualElement();
            btnRow.style.flexDirection = FlexDirection.Row;
            btnRow.style.flexWrap = Wrap.Wrap;
            card.Add(btnRow);
            Action(btnRow, "ODŚWIEŻ RANKING", RefreshCloudArchive);
            if (_cloudIdentity == null)
                Action(btnRow, "ZALOGUJ SESJĘ CHMUROWĄ", SignInCloudArchive, true);
            else
                Action(btnRow, "WYCZYŚĆ MOJĄ HISTORIĘ", ()=>{
                    _screen="confirm";
                    var warning=Surface(NewRoot(),"Usunąć historię w chmurze?");
                    Text(warning,"Ta operacja usuwa zapisane dane historii konta.");
                    Action(warning,"ANULUJ",ShowMenu,true);
                    Action(warning,"USUŃ HISTORIĘ",()=>{_screen="menu";ClearCloudArchive();});
                });

            if (_cloudArchiveData == null) return;
            if (_cloudIdentity != null && _cloudArchiveData.stats != null)
            {
                var st = _cloudArchiveData.stats;
                Text(card, "ROZEGRANE: " + st.played + "  ·  WYGRANE: " + st.won + "  ·  REKORD: " + st.bestScore + "  ·  SERIA: " + st.currentStreak, 13, true, _amber);
            }
            if (_cloudArchiveData.soloHistory != null && _cloudArchiveData.soloHistory.Length > 0)
            {
                Text(card, "OSTATNIE SPRAWY SOLO", 12, true, _muted);
                foreach (var h in _cloudArchiveData.soloHistory.Take(5))
                    Text(card, (h.won ? "✓ " : "× ") + h.title + " · " + h.score + " pkt · " + h.rankTitle, 12, false, _paper);
            }
            if (_cloudArchiveData.leaderboard != null && _cloudArchiveData.leaderboard.Length > 0)
            {
                Text(card, "RANKING ŚLEDCZYCH", 12, true, _amber);
                int pos = 1;
                foreach (var entry in _cloudArchiveData.leaderboard.Take(8))
                {
                    Text(card, (pos++) + ". " + entry.displayName + " — " + entry.bestScore + " pkt (" + entry.won + "/" + entry.played + ")", 12, false, _paper);
                }
            }
            else
            {
                Text(card, "Ranking jest pusty lub baza Cloud SQL nie jest podłączona w tym środowisku.", 12, false, _muted);
            }
        }

        private void SignInCloudArchive()
        {
            if (_cloudArchiveLoading) return;
            _cloudArchiveLoading = true;
            _cloudArchiveError = "";
            if (_screen == "menu" && _menuSection == 4) ShowMenu();
            StartCoroutine(_firebase.SignInAnonymously(
                id => { _cloudIdentity = id; _cloudArchiveLoading = false; RefreshCloudArchive(); },
                err => { _cloudArchiveLoading = false; _cloudArchiveError = err; if (_screen == "menu" && _menuSection == 4) ShowMenu(); }));
        }

        private void RefreshCloudArchive()
        {
            _cloudArchiveLoading = true;
            _cloudArchiveError = "";
            if (_screen == "menu" && _menuSection == 4) ShowMenu();
            StartCoroutine(_api.GetArchive(
                json =>
                {
                    _cloudArchiveLoading = false;
                    try { _cloudArchiveData = JsonUtility.FromJson<LoboArchiveResponse>(json); }
                    catch (Exception) { _cloudArchiveError = "Nieprawidłowa odpowiedź archiwum."; }
                    if (_screen == "menu" && _menuSection == 4) ShowMenu();
                },
                err =>
                {
                    _cloudArchiveLoading = false;
                    _cloudArchiveError = err;
                    if (_screen == "menu" && _menuSection == 4) ShowMenu();
                },
                _cloudIdentity?.IdToken));
        }

        private void ClearCloudArchive()
        {
            if (_cloudIdentity == null) return;
            _cloudArchiveLoading = true;
            if (_screen == "menu" && _menuSection == 4) ShowMenu();
            StartCoroutine(_api.ClearArchive(
                _ => { _cloudArchiveLoading = false; _cloudArchiveData = null; RefreshCloudArchive(); },
                err => { _cloudArchiveLoading = false; _cloudArchiveError = err; if (_screen == "menu" && _menuSection == 4) ShowMenu(); },
                _cloudIdentity.IdToken));
        }

        private void PostArchivePayloadWithIdentity(string gameId, string payload)
        {
            if (string.IsNullOrEmpty(gameId) || string.IsNullOrEmpty(payload) || _syncedArchiveGameIds.Contains(gameId)) return;
            _syncedArchiveGameIds.Add(gameId);
            var id = _cloudIdentity ?? _remoteIdentity;
            if (id != null && !string.IsNullOrEmpty(id.IdToken))
            {
                _cloudIdentity = id;
                StartCoroutine(_api.SaveArchive(payload, _ => { _cloudArchiveData = null; }, _ => _syncedArchiveGameIds.Remove(gameId), id.IdToken));
                return;
            }
            if (_firebase == null || !_firebase.IsConfigured) return;
            StartCoroutine(_firebase.SignInAnonymously(
                signed =>
                {
                    _cloudIdentity = signed;
                    StartCoroutine(_api.SaveArchive(payload, _ => { _cloudArchiveData = null; }, _ => _syncedArchiveGameIds.Remove(gameId), signed.IdToken));
                },
                _ => _syncedArchiveGameIds.Remove(gameId)));
        }

        private void SaveFinaleToCloudArchive()
        {
            if (_finale == null || _caseData == null) return;
            string gameId = string.IsNullOrEmpty(_caseData.gameId) ? Guid.NewGuid().ToString("N") : _caseData.gameId;
            string payload;
            if (_mode == "pass_play")
            {
                payload = JsonUtility.ToJson(new LoboSavePassPlayArchiveRequest
                {
                    gameId = gameId,
                    title = _caseData.title ?? "Sprawa Pass & Play",
                    theme = _theme,
                    playerCount = Mathf.Clamp(_seats.Count, 2, 8),
                    modeVariant = _settings.mechanics.silentSabotage ? "saboteur" : "coop_npc",
                    won = _finale.won,
                    culpritName = _finale.culpritName ?? ""
                });
            }
            else
            {
                payload = JsonUtility.ToJson(new LoboSaveSoloArchiveRequest
                {
                    gameId = gameId,
                    title = _caseData.title ?? "Sprawa Solo",
                    theme = _theme,
                    mode = _mode,
                    won = _finale.won,
                    score = _finale.score,
                    maxScore = Math.Max(1, _finale.maxScore),
                    rankTitle = _finale.rankTitle ?? "Śledczy",
                    culpritName = _finale.culpritName ?? "",
                    motive = _finale.motive ?? "",
                    method = _finale.method ?? ""
                });
            }
            PostArchivePayloadWithIdentity(gameId, payload);
        }

        private void SaveRemoteFinaleToCloudArchive(LoboRemoteRoomSnapshot room, LoboFinaleResponse finale)
        {
            if (room == null || finale == null) return;
            string gameId = string.IsNullOrEmpty(room.GameId) ? (room.Code + "-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds()) : room.GameId;
            int activeCount = room.Players.Count(p => p != null && !p.IsSpectator);
            string payload = JsonUtility.ToJson(new LoboSavePassPlayArchiveRequest
            {
                gameId = gameId,
                title = !string.IsNullOrEmpty(finale.caseTitle) ? finale.caseTitle : (!string.IsNullOrEmpty(room.CaseTitle) ? room.CaseTitle : "Pokój online " + room.Code),
                theme = string.IsNullOrEmpty(room.Theme) ? _theme : room.Theme,
                playerCount = Mathf.Clamp(activeCount, 2, 8),
                modeVariant = room.Mode != null && room.Mode.Contains("saboteur") ? "saboteur" : "coop_npc",
                won = finale.won,
                culpritName = finale.culpritName ?? ""
            });
            PostArchivePayloadWithIdentity(gameId, payload);
        }

        private readonly string[] _onlineModes = {
            "duo_coop", "duo_duel", "duo_blackmail", "party_saboteur", "party_liars",
            "party_chain", "party_coop", "party_double", "party_court"
        };
        private readonly List<string> _onlineModeLabels = new List<string> {
            "Kooperacja we dwoje", "Pojedynek", "Wojna szantażystów", "Sabotażysta",
            "Każdy kłamie", "Łańcuch szantażu", "Kooperacja ekipy", "Podwójna gra", "Sąd kapturowy"
        };
        private int _onlineModeIndex = 3;
        private int _remoteRoundPage;
        private bool _remoteJoinMode;
        private readonly Dictionary<string,int> _remoteDuelDraft=new Dictionary<string,int>(StringComparer.Ordinal);
        private LoboPlayerSecret _onlineRole;

        private string OnlineModeLabel(string id)
        {
            int index = Array.IndexOf(_onlineModes, id);
            return index < 0 ? "Pokój online" : _onlineModeLabels[index];
        }

        private string OnlinePlayerRequirement(string mode)
        {
            int minimum = LoboClientRules.OnlineMinimumPlayers(mode);
            return mode != null && mode.StartsWith("duo_",StringComparison.Ordinal) ? "Dokładnie 2 graczy aktywnych" : "Od " + minimum + " do 12 graczy aktywnych";
        }

        private void DrawRemoteRoomsPanel(VisualElement parent)
        {
            var card = Surface(parent, "Pokoje online");
            if(_remoteRoom==null || _remoteRoom.Phase=="lobby")
                Instrument(card,"RADIO",_remoteRoom==null?"NASŁUCH":"KANAŁ   /   "+_remoteRoom.Code);
            Text(card, "Stwórz pokój lub dołącz po kodzie. Zaproś znajomych, przygotuj role i zacznij sprawę w Unity.", 13, false, Ice);
            AddStamp(card,_remoteRoom!=null?"POKÓJ · "+(_remoteStatus.StartsWith("Synchronizacja:",StringComparison.Ordinal)?"PONAWIANIE":"POŁĄCZONY"):_firebase.HasProjectId && _firebase.IsConfigured?"FIREBASE · GOTOWY DO POŁĄCZENIA":"FIREBASE · BRAK KONFIGURACJI","teal");
            if (!string.IsNullOrEmpty(_remoteStatus)) Text(card, _remoteStatus, 14, true, _amber);
            if (_remoteRoom == null)
            {
                var nickField = new TextField("Twój pseudonim") { maxLength = 40, value = _remoteNickInput };
                nickField.RegisterValueChangedCallback(evt => _remoteNickInput = evt.newValue);
                StyleRebornField(nickField);card.Add(nickField);
                var entry=ControlRow(card);
                ControlButton(entry,"Utwórz pokój",()=>{_remoteJoinMode=false;ShowMenu();},!_remoteJoinMode);
                ControlButton(entry,"Dołącz kodem",()=>{_remoteJoinMode=true;ShowMenu();},_remoteJoinMode);
                if(_remoteJoinMode){
                    var codeField=new TextField("Kod pokoju (5 znaków)"){maxLength=5,value=_remoteRoomCodeInput};
                    codeField.RegisterValueChangedCallback(evt=>_remoteRoomCodeInput=(evt.newValue??"").ToUpperInvariant());StyleRebornField(codeField);card.Add(codeField);
                    ControlButton(card,"DOŁĄCZ DO POKOJU",JoinRemoteRoomFlow,true).SetEnabled(!_remoteBusy);
                }else{
                    var requirement=Text(card,OnlinePlayerRequirement(_onlineModes[_onlineModeIndex]),14,true,_amber);
                    var guide=Text(card,LoboRoomRules.ModeGuide(_onlineModes[_onlineModeIndex]),14,false,_paper);
                    OptionChoices(card,"Wybierz tryb wspólnej gry",_onlineModeLabels.ToArray(),_onlineModeIndex,i=>{
                        if(_remoteBusy)return;_onlineModeIndex=Mathf.Clamp(i,0,_onlineModes.Length-1);requirement.text=OnlinePlayerRequirement(_onlineModes[_onlineModeIndex]);guide.text=LoboRoomRules.ModeGuide(_onlineModes[_onlineModeIndex]);
                    });
                    ControlButton(card,"UTWÓRZ POKÓJ",CreateRemoteRoomFlow,true).SetEnabled(!_remoteBusy);
                }
                DrawModeVoice(card,"online");
            }
            else
            {
                bool isHost = _remoteIdentity != null && _remoteRoom.HostUid == _remoteIdentity.Uid;
                Text(card, "Ty: "+_remoteNickInput+" · "+(isHost?"gospodarz":"uczestnik"),13,true,Ice);
                if(_remoteRoom.Phase=="lobby"){
                Text(card, "KOD TWOJEGO POKOJU", 14, true, _paper);
                var codeLabel = Text(card, _remoteRoom.Code, 38, true, new Color(.73f, 1f, .9f));
                codeLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
                codeLabel.style.flexShrink = 0;
                codeLabel.style.backgroundColor = new Color(.025f,.14f,.15f);
                codeLabel.style.paddingTop = 8; codeLabel.style.paddingBottom = 8;
                string invite = RemoteInviteUrl(_remoteRoom.Code);
                var inviteField = new TextField("Link zaproszenia Unity") { value = invite, isReadOnly = true };
                StyleRebornField(inviteField);card.Add(inviteField);
                Action(card, "KOPIUJ / UDOSTĘPNIJ ZAPROSZENIE", OpenRemoteInvite, true);
                }
                Text(card, OnlineModeLabel(_remoteRoom.Mode) + "  ·  Runda " + _remoteRoom.Round + "  ·  Gracze " + _remoteRoom.Players.Count, 15, true, _amber);
                Text(card, OnlinePlayerRequirement(_remoteRoom.Mode), 13, false, _muted);
                Text(card,LoboRoomRules.ModeGuide(_remoteRoom.Mode),13,false,_paper);
                Text(card,LoboRoomRules.PhaseGuide(_remoteRoom.Mode,_remoteRoom.Phase,isHost),14,true,Ice);
                if (_remoteRoom.Phase == "lobby")
                {
                    LoboRoomReadiness readiness = LoboRoomRules.Evaluate(
                        _remoteRoom.Mode, _remoteRoom.Players.Select(p => new LoboRoomPlayer { Uid = p.Uid, IsSpectator = p.IsSpectator }),
                        _remoteIdentity != null ? _remoteIdentity.Uid : "", _remoteRoom.HostUid);
                    var readyCard = Surface(card, "Gotowość lobby");
                    Text(readyCard,
                        "AKTYWNI  " + readiness.ActivePlayers + " / " + readiness.MinimumPlayers + "–" + readiness.MaximumPlayers
                        + "     OBSERWATORZY  " + readiness.Spectators,
                        13, true, readiness.CanStart ? new Color(.46f,.82f,.57f) : _amber);
                    AddProgress(readyCard,"Wymagany skład",Math.Min(readiness.MinimumPlayers,readiness.ActivePlayers),readiness.MinimumPlayers,Ice);
                    Text(readyCard, readiness.Message, 12, false, _muted);
                    Text(readyCard, readiness.IsHost
                        ? "Masz uprawnienia gospodarza. Start odblokuje się po zebraniu wymaganego składu."
                        : "Jesteś uczestnikiem. Gospodarz kontroluje rozpoczęcie i przebieg rund.",
                        11, false, _paper);
                }
                foreach (var pl in _remoteRoom.Players)
                    Text(card, (pl.IsHost ? "★ " : "• ") + pl.Nick + (pl.IsSpectator ? " (obserwator)" : ""), 12, false, _paper);

                var actionRow = new VisualElement();
                actionRow.style.flexDirection = FlexDirection.Row;
                actionRow.style.flexWrap = Wrap.Wrap;
                card.Add(actionRow);
                Action(actionRow, "ODŚWIEŻ STAN", () => PollRemoteRoomNow());
                if (isHost && _remoteRoom.Phase == "lobby")
                {
                    LoboRoomReadiness readiness = LoboRoomRules.Evaluate(
                        _remoteRoom.Mode, _remoteRoom.Players.Select(p => new LoboRoomPlayer { Uid = p.Uid, IsSpectator = p.IsSpectator }), _remoteIdentity.Uid, _remoteRoom.HostUid);
                    Action(actionRow, "OTWÓRZ WSPÓLNE AKTA", StartRemoteInvestigation, true)
                        .SetEnabled(!_remoteBusy && readiness.CanStart && !string.IsNullOrEmpty(_remoteRoom.UpdateTime));
                }
                var sharedPage=new VisualElement();var rolePage=new VisualElement();var journalPage=new VisualElement();var resultPage=new VisualElement();
                bool roundPhase=_remoteRoom.Phase=="round";
                if(roundPhase){
                    var nav=ControlRow(card);string[] labels={"Wspólne akta","Moja rola","Dziennik"};
                    var pages=new[]{sharedPage,rolePage,journalPage};var tabs=new Button[3];
                    for(int i=0;i<3;i++){int index=i;tabs[i]=ControlButton(nav,labels[i],()=>{_remoteRoundPage=index;_onlineEnvelopeOpen=false;ShowMenu();},i==_remoteRoundPage);tabs[i].style.flexBasis=0;}
                    for(int i=0;i<pages.Length;i++){pages[i].style.display=i==_remoteRoundPage?DisplayStyle.Flex:DisplayStyle.None;card.Add(pages[i]);}
                    resultPage.style.display=DisplayStyle.None;card.Add(resultPage);
                }else{card.Add(resultPage);var extra=new Foldout{text="Wspólne akta i dziennik",value=false};card.Add(extra);extra.Add(sharedPage);extra.Add(journalPage);rolePage.style.display=DisplayStyle.None;card.Add(rolePage);}
                if (_remoteRoom.CaseFile != null)
                {
                    var dossier = _remoteRoom.CaseFile;
                    Text(sharedPage, dossier.title, 24, true, _paper);
                    if(roundPhase&&_remoteRoundPage==0)DrawModeVoice(sharedPage,"online");
                    if(roundPhase)ChapterBeat(sharedPage,dossier.caseId,_remoteRoom.Round>1?1:0);
                    Text(sharedPage, dossier.spark, 16, true, _amber);
                    Text(sharedPage, dossier.narration, 15, false, _paper);
                    Meter(sharedPage, "NAPIĘCIE POKOJU", _remoteRoom.Tension, new Color(0.90f, 0.44f, 0.24f));

                    if (_remoteRoom.LatestTwist != null)
                    {
                        var twistBox = Surface(sharedPage, "Zwrot akcji na żywo");
                        AddStamp(twistBox, string.IsNullOrWhiteSpace(_remoteRoom.LatestTwist.stamp) ? "ZWROT" : _remoteRoom.LatestTwist.stamp, "red");
                        Text(twistBox, _remoteRoom.LatestTwist.headline, 17, true, _amber);
                        Text(twistBox, _remoteRoom.LatestTwist.narration, 14, false, _paper);
                        if (!string.IsNullOrWhiteSpace(_remoteRoom.LatestTwist.detail))
                            Text(twistBox, _remoteRoom.LatestTwist.detail, 13, false, _muted);
                        if (!string.IsNullOrWhiteSpace(_remoteRoom.LatestTwist.hotSeatQuestion))
                            Text(twistBox, "GORĄCE KRZESŁO: " + _remoteRoom.LatestTwist.hotSeatQuestion, 13, true, _amber);
                        if (!string.IsNullOrWhiteSpace(_remoteRoom.LatestTwist.leakHint))
                            Text(twistBox, "PRZECIEK: " + _remoteRoom.LatestTwist.leakHint, 12, false, _muted);
                    }

                    if(roundPhase && _remoteRoundPage==0 && RoomHasProofMaterial(_remoteRoom)
                        && _remoteRoom.Players.Any(p=>p.Uid==_remoteIdentity?.Uid && !p.IsSpectator))
                        DrawRoute(sharedPage,_remoteRoom);
                    if (isHost && _remoteRoom.Phase == "round")
                    {
                        var hostRoundRow = new VisualElement();
                        hostRoundRow.style.flexDirection = FlexDirection.Row;
                        hostRoundRow.style.flexWrap = Wrap.Wrap;
                        sharedPage.Add(hostRoundRow);
                        if (_remoteRoom.Round < 5)
                            Action(hostRoundRow, "OTWÓRZ KOLEJNĄ RUNDĘ", () => AdvanceRemoteInvestigation(true), true).SetEnabled(!_remoteBusy);
                        Action(hostRoundRow, "WYWOŁAJ ZWROT AKCJI", () => AdvanceRemoteInvestigation(false)).SetEnabled(!_remoteBusy);
                        bool ballotReady=RoomHasProofMaterial(_remoteRoom) && _roomRouteSolved==RoomProofId(_remoteRoom);
                        Action(hostRoundRow, "OTWÓRZ GŁOSOWANIE", StartRemoteVotingFlow).SetEnabled(!_remoteBusy && ballotReady && !string.IsNullOrEmpty(_remoteRoom.UpdateTime));
                        if(!ballotReady)Text(sharedPage,"Od drugiej rundy ujawnij dwa dostępne dowody lub wszystkie, jeśli jest ich mniej. Potem uzgodnijcie trasę kuriera.",13,false,_muted);
                    }

                    foreach (var witness in dossier.suspects ?? Array.Empty<LoboSuspect>())
                        if (witness != null) Text(sharedPage, witness.name + " — " + witness.alibi, 14, false, _paper);

                    bool isActiveMember = _remoteIdentity != null && _remoteRoom.Players.Any(p => p.Uid == _remoteIdentity.Uid && !p.IsSpectator);
                    if(roundPhase && _remoteRoundPage==0)
                    {
                        DispatchPortrait(sharedPage,1,_remoteRoom.Tension>=65?
                            "W eterze panika. Mówcie pojedynczo, bo protokolant już pisze testament.":
                            "Dwa zgodne zeznania to poszlaka. Trzy identyczne to próba generalna.");
                        if(isActiveMember)DrawSharedHypothesis(sharedPage,dossier);
                    }
                    var evidenceBoard = Surface(sharedPage, "Wspólne dowody");
                    foreach (var clue in dossier.evidence ?? Array.Empty<LoboEvidence>())
                    {
                        if (clue == null) continue;
                        if (clue.burned)
                            Text(evidenceBoard, clue.title + " · utracony", 13, false, _muted);
                        else if (_remoteRoom.Round < clue.unlockRound)
                            Text(evidenceBoard, "Dowód dostępny od rundy " + clue.unlockRound, 13, false, _muted);
                        else if (clue.isRevealed)
                        {
                            Text(evidenceBoard, clue.title + " (" + clue.foundAt + ") — " + clue.description, 14, false, _paper);
                            if (isActiveMember && _remoteRoom.Phase != "finale")
                            {
                                var currentClue = clue;
                                Action(evidenceBoard, "ZGŁOŚ TROP · " + currentClue.title, () =>
                                    PostRemoteNoteFlow("item_shown", "Zgłasza trop: " + currentClue.title + " (" + currentClue.foundAt + ").")).SetEnabled(!_remoteBusy);
                            }
                        }
                        else if (isHost && _remoteRoom.Phase == "round")
                            Action(evidenceBoard, "UJAWNIJ · " + clue.title, () => RevealRemoteEvidence(clue.id)).SetEnabled(!_remoteBusy);
                        else
                            Text(evidenceBoard, "Dowód oczekuje na ujawnienie przez gospodarza.", 13, false, _muted);
                    }

                    if (isActiveMember)
                    {
                        var envelopeCard = Surface(rolePage, "Twoja tajna rola i przecieki");
                        var envRow = new VisualElement();
                        envRow.style.flexDirection = FlexDirection.Row;
                        envRow.style.flexWrap = Wrap.Wrap;
                        envelopeCard.Add(envRow);
                        if (_onlineRole == null)
                        {
                            Text(envelopeCard, _onlineEnvelopeLoading
                                ? "Odszyfrowywanie koperty z centrali…"
                                : "Tajna rola jest przypisana do Twojego UID w pokoju.", 13, false, _muted);
                            Action(envRow, "OTWÓRZ SWOJĄ KOPERTĘ", OpenOnlineRole, true).SetEnabled(!_remoteBusy && !_onlineEnvelopeLoading);
                        }
                        else
                        {
                            Action(envRow, _onlineEnvelopeOpen ? "UKRYJ KOPERTĘ" : "POKAŻ KOPERTĘ ROLI", () =>
                            {
                                _onlineEnvelopeOpen = !_onlineEnvelopeOpen;
                                ShowMenu();
                            }, !_onlineEnvelopeOpen);
                            Action(envRow, "ODŚWIEŻ PRZECIEKI", () => FetchOnlineSecretAndLeaks(true)).SetEnabled(!_remoteBusy && !_onlineEnvelopeLoading);
                            if (_onlineEnvelopeOpen)
                            {
                                AddStamp(envelopeCard, _onlineRole.isCulprit ? "ROLA UKRYTA: SPRAWCA" : "ŚLEDCZY POKOJU", _onlineRole.isCulprit ? "red" : "teal");
                                Text(envelopeCard, _onlineRole.roleTitle, 18, true, _amber);
                                if (!string.IsNullOrWhiteSpace(_onlineRole.objective)) Text(envelopeCard, "Cel: " + _onlineRole.objective, 14, false, _paper);
                                if (!string.IsNullOrWhiteSpace(_onlineRole.secret)) Text(envelopeCard, "Sekret: " + _onlineRole.secret, 14, false, _paper);
                                if (!string.IsNullOrWhiteSpace(_onlineRole.item)) Text(envelopeCard, "Przedmiot: " + _onlineRole.item, 13, true, _amber);
                                if (!string.IsNullOrWhiteSpace(_onlineRole.ability)) Text(envelopeCard, "Zdolność: " + _onlineRole.ability, 13, false, _paper);
                                if (!string.IsNullOrWhiteSpace(_onlineRole.forbiddenWord)) Text(envelopeCard, "Zakazane słowo: " + _onlineRole.forbiddenWord, 13, true, new Color(.96f, .45f, .32f));
                                if (!string.IsNullOrWhiteSpace(_onlineRole.targetNick)) Text(envelopeCard, "Cel nacisku: " + _onlineRole.targetNick, 13, false, _muted);
                                if (!string.IsNullOrWhiteSpace(_onlineRole.partnerNick)) Text(envelopeCard, "Partner: " + _onlineRole.partnerNick, 13, false, _muted);
                                if (!string.IsNullOrWhiteSpace(_onlineRole.clue)) Text(envelopeCard, "Trop startowy: " + _onlineRole.clue, 14, false, _paper);
                                if (_onlineLeaks.Count > 0)
                                {
                                    Text(envelopeCard, "ODSZYFROWANE PRZECIEKI", 12, true, _amber);
                                    foreach (var leak in _onlineLeaks)
                                        Text(envelopeCard, "• Runda " + leak.round + ": " + leak.text, 13, false, _paper);
                                }
                                else
                                {
                                    Text(envelopeCard, "Brak przypisanych przecieków w tej rundzie.", 12, false, _muted);
                                }
                            }
                        }

                        if (_remoteRoom.Phase == "round")
                        {
                            var myPlayer = _remoteRoom.Players.FirstOrDefault(p => p.Uid == _remoteIdentity.Uid);
                            var covertBox = Surface(rolePage, "Tajne akcje i kolejka pokoju");
                            var targetChoices = new List<LoboRemotePlayer> { null };
                            var targetNames = new List<string> { "(bez wskazanego gracza)" };
                            foreach (var p in _remoteRoom.Players.Where(p => p != null && !p.IsSpectator && p.Uid != _remoteIdentity.Uid))
                            {
                                targetChoices.Add(p);
                                targetNames.Add(p.Nick);
                            }
                            int selectedTargetIdx = 0;
                            if (!string.IsNullOrEmpty(_onlineActionTargetUid))
                            {
                                int foundIdx = targetChoices.FindIndex(p => p != null && p.Uid == _onlineActionTargetUid);
                                if (foundIdx > 0) selectedTargetIdx = foundIdx;
                            }
                            var targetField = new DropdownField("Cel tajnej akcji", targetNames, selectedTargetIdx);
                            targetField.RegisterValueChangedCallback(evt =>
                            {
                                int idx = targetNames.IndexOf(evt.newValue);
                                _onlineActionTargetUid = idx > 0 && idx < targetChoices.Count ? targetChoices[idx].Uid : "";
                            });
                            covertBox.Add(targetField);

                            var actField = new TextField("Opis tajnego ruchu (max 200 znaków)") { maxLength = 200, value = _onlineActionText };
                            actField.RegisterValueChangedCallback(evt => _onlineActionText = evt.newValue);
                            covertBox.Add(actField);

                            var covertRow = new VisualElement();
                            covertRow.style.flexDirection = FlexDirection.Row;
                            covertRow.style.flexWrap = Wrap.Wrap;
                            covertBox.Add(covertRow);
                            Action(covertRow, "WYŚLIJ SABOTAŻ", () => SubmitRemoteActionFlow("sabotage")).SetEnabled(!_remoteBusy);
                            Action(covertRow, "TAJNY DONOS", () => SubmitRemoteActionFlow("report")).SetEnabled(!_remoteBusy);
                            Action(covertRow, myPlayer != null && myPlayer.AbilityUsed ? "ZDOLNOŚĆ ZUŻYTA" : "UŻYJ ZDOLNOŚCI", () => SubmitRemoteActionFlow("ability"), true)
                                .SetEnabled(!_remoteBusy && myPlayer != null && !myPlayer.AbilityUsed);
                            Action(covertRow, "NOTATKA DO MISTRZA", () => SubmitRemoteActionFlow("note")).SetEnabled(!_remoteBusy);

                            var myActions = _remoteRoom.Actions.Where(a => a.FromUid == _remoteIdentity.Uid).Take(5).ToList();
                            if (myActions.Count > 0)
                            {
                                Text(covertBox, "TWOJE WYSŁANE RUCHY", 12, true, _muted);
                                foreach (var act in myActions)
                                    Text(covertBox, (act.Processed ? "[ROZLICZONE] " : "[OCZEKUJE] ") + "R" + act.Round + " (" + act.Kind + "): " + act.Text, 12, false, act.Processed ? _muted : _paper);
                            }
                        }
                    }

                    if (isHost && _remoteRoom.Phase == "round")
                    {
                        var pendingActions = _remoteRoom.Actions.Where(a => !a.Processed).ToList();
                        var queueBox = Surface(rolePage, "Kolejka tajnych akcji (tylko gospodarz)");
                        Text(queueBox, "Oczekujące ruchy w kolejce: " + pendingActions.Count, 13, true, pendingActions.Count > 0 ? _amber : _muted);
                        foreach (var act in pendingActions.Take(10))
                        {
                            string targetNick = string.IsNullOrEmpty(act.TargetUid)
                                ? ""
                                : _remoteRoom.Players.FirstOrDefault(p => p.Uid == act.TargetUid)?.Nick ?? act.TargetUid;
                            string line = "R" + act.Round + " [" + act.Kind.ToUpperInvariant() + "] " + act.FromNick
                                + (string.IsNullOrEmpty(targetNick) ? "" : " → " + targetNick) + ": " + act.Text;
                            Text(queueBox, line, 12, false, _paper);
                        }
                        Action(queueBox, "PRZETWÓRZ KOLEJKĘ AKCJI", FlushRemoteActionsFlow, true)
                            .SetEnabled(!_remoteBusy && pendingActions.Count > 0);
                    }
                }

                if (_remoteRoom.Phase == "voting" || _remoteRoom.Phase == "runoff")
                {
                    var ballotCard = Surface(resultPage, _remoteRoom.Phase == "runoff" ? "Dogrywka głosowania" : "Tajne głosowanie online");
                    AddStamp(ballotCard,
                        _remoteRoom.Phase == "runoff"
                            ? "DOGRYWKA " + Math.Max(1, _remoteRoom.VoteRound - 1) + " / " + LoboClientRules.MaxRunoffRounds
                            : "RUNDA GŁOSOWANIA " + _remoteRoom.VoteRound,
                        "amber");

                    DrawModeBallot(ballotCard,_remoteRoom,isHost);
                }

                if (_remoteRoom.Phase == "finale" && _remoteRoom.Finale != null)
                {
                    var fin = _remoteRoom.Finale;
                    var finCard = Surface(resultPage, "Wspólny finał pokoju");
                    AddStamp(finCard, fin.won ? "SPRAWA ZAMKNIĘTA" : "SPRAWCA POZA ZASIĘGIEM", fin.won ? "teal" : "red");
                    Text(finCard, fin.rankTitle + "  ·  " + fin.score + " / " + fin.maxScore + " pkt", 18, true, _amber);
                    ChapterBeat(finCard,_remoteRoom.CaseFile?.caseId,fin.won?2:3);
                    Text(finCard, "Sprawca: " + fin.culpritName, 14, true, _paper);
                    if (!string.IsNullOrEmpty(fin.method)) Text(finCard, "Metoda: " + fin.method, 13, false, _muted);
                    if (!string.IsNullOrEmpty(fin.motive)) Text(finCard, "Motyw: " + fin.motive, 13, false, _muted);
                    if (!string.IsNullOrEmpty(fin.truthSummary)) Text(finCard, fin.truthSummary, 14, false, _paper);
                    if (fin.timelineBullets != null && fin.timelineBullets.Length > 0)
                    {
                        foreach (string line in fin.timelineBullets)
                            Text(finCard, "— " + line, 12, false, _muted);
                    }
                    if (fin.awards != null && fin.awards.Length > 0)
                    {
                        Text(finCard, "WYNIKI GRACZY", 12, true, _amber);
                        foreach (var aw in fin.awards)
                        {
                            if (aw == null) continue;
                            Text(finCard, "• " + aw.nick + " — " + aw.titleAward + " (" + aw.points + " pkt, głosy: " + aw.votes + ")", 12, false, _paper);
                        }
                    }
                }

                var eventsCard = Surface(journalPage, "Dziennik pokoju (na żywo)");
                if (_remoteRoom.PublicEvents.Count == 0)
                {
                    Text(eventsCard, "Brak wpisów w pokoju.", 12, false, _muted);
                }
                else
                {
                    foreach (var ev in _remoteRoom.PublicEvents.Take(10))
                        Text(eventsCard, "[" + ev.Kind.ToUpperInvariant() + "] " + ev.ActorNick + ": " + ev.Text, 12, false, _paper);
                }
                if (_remoteIdentity != null && _remoteRoom.Players.Any(p => p.Uid == _remoteIdentity.Uid && !p.IsSpectator))
                {
                    var noteField = new TextField("Krótka notatka do pokoju") { maxLength = 160, value = _remoteNoteInput };
                    noteField.RegisterValueChangedCallback(evt => _remoteNoteInput = evt.newValue);
                    StyleRebornField(noteField);eventsCard.Add(noteField);
                    Action(eventsCard, "WYŚLIJ DO DZIENNIKA", () =>
                    {
                        string text = (_remoteNoteInput ?? "").Trim();
                        if (string.IsNullOrEmpty(text)) return;
                        _remoteNoteInput = "";
                        PostRemoteNoteFlow("system", text);
                    }).SetEnabled(!_remoteBusy);
                }

                Action(actionRow, "WRÓĆ DO MENU (pokój pozostaje)", () => { _remoteRoom = null; _remoteRoundPage=0; _onlineRole = null; _onlineLeaks.Clear(); _onlineFetchedGameId = ""; _onlineEnvelopeOpen = false; _onlineActionText = ""; _onlineActionTargetUid = ""; _remoteVoteTarget = ""; _remoteDuelDraft.Clear(); _remoteNoteInput = ""; _remoteStatus = ""; ShowMenu(); }).SetEnabled(!_remoteBusy);
            }


        }

        private string RemoteInviteUrl(string code)
        {
            return _api.ApiBaseUrl.TrimEnd('/') + "/unity/index.html?room=" + code;
        }

        private void OpenRemoteInvite()
        {
            if (_remoteRoom == null || !LoboFirebaseClient.IsValidRoomCode(_remoteRoom.Code)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (LoboOpenRoomInvite(_remoteRoom.Code) == 1) return;
            _remoteStatus = "Otwórz pole linku i skopiuj ręcznie lub udostępnij kod " + _remoteRoom.Code + ".";
#else
            try { GUIUtility.systemCopyBuffer = RemoteInviteUrl(_remoteRoom.Code); _remoteStatus = "Link zaproszenia skopiowany."; }
            catch (Exception) { _remoteStatus = "Skopiuj link ręcznie lub podaj kod " + _remoteRoom.Code + "."; }
#endif
            ShowMenu();
        }

        private void DrawActiveRoomBanner(VisualElement parent)
        {
            if (_screen != "menu" || _menuSection != 3 || _remoteRoom == null) return;
            var bar = new VisualElement();
            bar.style.flexDirection = FlexDirection.Row; bar.style.flexWrap = Wrap.Wrap;
            bar.style.justifyContent = Justify.SpaceBetween; bar.style.alignItems = Align.Center;
            bar.style.flexShrink = 0; bar.style.backgroundColor = new Color(.035f,.15f,.16f);
            bar.style.paddingLeft = 12; bar.style.paddingRight = 5; bar.style.paddingTop = 4;
            bar.style.marginBottom = 6;
            var label = Text(bar, "KOD: " + _remoteRoom.Code, 23, true, new Color(.73f,1f,.9f));
            label.style.flexShrink = 0;
            Action(bar, "ZAPROŚ", OpenRemoteInvite, true);
            parent.Add(bar);
        }

        private void EnsureRemoteIdentity(Action<LoboFirebaseIdentity> onReady)
        {
            if (_remoteIdentity != null)
            {
                if(_remoteIdentity.NeedsRefresh){RefreshRemoteIdentity(()=>onReady(_remoteIdentity));return;}
                onReady(_remoteIdentity);return;
            }
            _remoteBusy = true;
            _remoteStatus = "Łączenie z Firebase Auth…";
            ShowMenu();
            StartCoroutine(_firebase.SignInAnonymously(
                id => { _remoteIdentity = id; _remoteBusy = false; onReady(id); },
                err => { _remoteBusy = false; _remoteStatus = err; ShowMenu(); }));
        }

        private void RefreshRemoteIdentity(Action next)
        {
            if(_remoteBusy || _remoteIdentity==null)return;
            var identity=_remoteIdentity;_remoteBusy=true;
            StartCoroutine(_firebase.RefreshIdentity(identity,()=>{
                _remoteBusy=false;if(_remoteIdentity!=identity)return;
                _remoteStatus="Sesja odnowiona. Zachowano miejsce w pokoju.";next?.Invoke();
            },err=>{
                _remoteBusy=false;if(_remoteIdentity!=identity)return;
                _remoteStatus=err;_remotePollAt=Time.realtimeSinceStartup+10f;
                if(_screen=="menu"&&_remotePanelOpen)ShowMenu();
            }));
        }

        private void CreateRemoteRoomFlow()
        {
            string nickname = LoboRoomRules.NormalizeNickname(_remoteNickInput);
            if (!LoboRoomRules.IsValidNickname(nickname))
            {
                _remoteStatus = "Pseudonim musi mieć co najmniej 2 znaki.";
                ShowMenu();
                return;
            }
            _remoteNickInput = nickname;
            _onlineModeIndex = Mathf.Clamp(_onlineModeIndex, 0, _onlineModes.Length - 1);
            EnsureRemoteIdentity(id =>
            {
                _remoteBusy = true;
                _remoteStatus = "Tworzenie pokoju w Firestore…";
                ShowMenu();
                StartCoroutine(_firebase.CreateRemoteRoom(id, _remoteNickInput, _theme, _onlineModes[_onlineModeIndex],
                    snap => { _remoteBusy = false; _remoteRoom = snap; _remotePollAt = Time.realtimeSinceStartup + 1f; _remoteStatus = "Pokój utworzony. Udostępnij kod: " + snap.Code; _menuSection = 3; _remotePanelOpen = true; ShowMenu(); OpenRemoteInvite(); },
                    err => { _remoteBusy = false; _remoteStatus = err; ShowMenu(); }));
            });
        }

        private void JoinRemoteRoomFlow()
        {
            string nickname = LoboRoomRules.NormalizeNickname(_remoteNickInput);
            if (!LoboRoomRules.CanJoin(_remoteRoomCodeInput, nickname))
            {
                _remoteStatus = "Sprawdź kod pokoju (5 znaków) i pseudonim (minimum 2 znaki).";
                ShowMenu();
                return;
            }
            _remoteNickInput = nickname;
            _remoteRoomCodeInput = _remoteRoomCodeInput.Trim().ToUpperInvariant();
            EnsureRemoteIdentity(id =>
            {
                _remoteBusy = true;
                _remoteStatus = "Dołączanie do pokoju…";
                ShowMenu();
                StartCoroutine(_firebase.JoinRemoteRoom(_remoteRoomCodeInput, id, _remoteNickInput,
                    snap => { _remoteBusy = false; _remoteRoom = snap; _remotePollAt = Time.realtimeSinceStartup + 4f; _remoteStatus = "Połączono z pokojem " + snap.Code; ShowMenu(); },
                    err => { _remoteBusy = false; _remoteStatus = err; ShowMenu(); }));
            });
        }

        private static int CountRevealedRemoteEvidence(LoboIntroResponse dossier)
            => dossier?.evidence?.Count(e => e != null && e.isRevealed && !e.burned) ?? 0;

        private void PollRemoteRoomNow()
        {
            if (_remoteRoom == null || _remoteIdentity == null || _remoteBusy) return;
            if(_remoteIdentity.NeedsRefresh){RefreshRemoteIdentity(PollRemoteRoomNow);return;}
            _remoteBusy = true;
            StartCoroutine(_firebase.FetchRemoteRoom(_remoteRoom.Code, _remoteIdentity,
                snap =>
                {
                    var previous = _remoteRoom;
                    bool recovered = _remoteStatus.StartsWith("Synchronizacja:", StringComparison.Ordinal);
                    if (recovered) _remoteStatus = "Ponownie połączono z pokojem.";
                    _remoteBusy = false;
                    _remoteRoom = snap;
                    _remotePollAt = Time.realtimeSinceStartup + 4f;
                    if (previous.GameId != snap.GameId)
                    {
                        _onlineRole = null;
                        _onlineLeaks.Clear();
                        _onlineFetchedGameId = "";
                        _onlineEnvelopeOpen = false;
                        _onlineActionText = "";
                        _onlineActionTargetUid = "";
                    }
                    if (previous.Phase != snap.Phase || previous.VoteRound != snap.VoteRound)
                    {
                        _remoteRoundPage=0;_onlineEnvelopeOpen=false;
                        _remoteVoteTarget = ""; _remoteDuelDraft.Clear();
                        if (snap.Phase == "voting" || snap.Phase == "runoff" || snap.Phase == "finale")
                            _audio?.PlayGavel();
                    }
                    bool twistChanged = snap.LatestTwist != null && previous.LatestTwist?.headline != snap.LatestTwist.headline;
                    if (twistChanged)
                    {
                        _audio?.PlayAlert();
                        if (_tts != null && _settings.audioEnabled && !_settings.subtitlesOnly && !UsesVercelNarration() && _screen == "menu" && _menuSection == 3 && _remotePanelOpen)
                            SpeakNarration(snap.LatestTwist.headline + ". " + snap.LatestTwist.narration, "online/twist/r" + snap.Round);
                    }
                    else if (CountRevealedRemoteEvidence(snap.CaseFile) > CountRevealedRemoteEvidence(previous.CaseFile))
                        _audio?.PlayPaperFlip();

                    bool isActivePollMember = _remoteIdentity != null && snap.Players.Any(p => p.Uid == _remoteIdentity.Uid && !p.IsSpectator);
                    if (snap.Phase != "lobby" && !string.IsNullOrEmpty(snap.GameId) && isActivePollMember
                        && (_onlineFetchedGameId != snap.GameId || twistChanged || previous.Round != snap.Round))
                    {
                        FetchOnlineSecretAndLeaks(_onlineEnvelopeOpen);
                    }

                    bool changed = previous.UpdateTime != snap.UpdateTime
                        || previous.Phase != snap.Phase
                        || previous.Round != snap.Round
                        || previous.VoteRound != snap.VoteRound
                        || previous.Tension != snap.Tension
                        || previous.VotesByUid.Count != snap.VotesByUid.Count
                        || snap.VotesByUid.Any(v=>!previous.VotesByUid.TryGetValue(v.Key,out var original)||original!=v.Value)
                        || previous.DuelAnswersByUid.Count != snap.DuelAnswersByUid.Count
                        || snap.DuelAnswersByUid.Any(v=>!previous.DuelAnswersByUid.TryGetValue(v.Key,out var oldAnswers)||oldAnswers.Count!=v.Value.Count||v.Value.Any(a=>!oldAnswers.TryGetValue(a.Key,out int oldValue)||oldValue!=a.Value))
                        || previous.PublicEvents.Count != snap.PublicEvents.Count
                        || previous.Actions.Count != snap.Actions.Count
                        || previous.Actions.Count(a => !a.Processed) != snap.Actions.Count(a => !a.Processed)
                        || !previous.Players.Select(p => (p.Uid, p.Nick, p.IsSpectator, p.AbilityUsed, p.ItemUsed))
                            .SequenceEqual(snap.Players.Select(p => (p.Uid, p.Nick, p.IsSpectator, p.AbilityUsed, p.ItemUsed)));
                    if ((changed || recovered) && _screen == "menu" && _remotePanelOpen) {if(previous.Phase!=snap.Phase||previous.VoteRound!=snap.VoteRound)ShowMenu();else RefreshMenuKeepingScroll();}
                },
                err => { _remoteBusy = false; _remoteStatus = "Synchronizacja: " + err; _remotePollAt = Time.realtimeSinceStartup + 10f; if (_screen == "menu" && _remotePanelOpen) ShowMenu(); }));
        }

        private void UpdateRemoteRoomPoll()
        {
            if (_screen != "menu" || !_remotePanelOpen || _remoteRoom == null || _remoteBusy) return;
            if (Time.realtimeSinceStartup >= _remotePollAt)
            {
                _remotePollAt = Time.realtimeSinceStartup + 5f;
                PollRemoteRoomNow();
            }
        }

        private void StartRemoteInvestigation()
        {
            var room = _remoteRoom;
            var host = _remoteIdentity;
            if (_remoteBusy || room == null || host == null || room.HostUid != host.Uid || room.Phase != "lobby") return;
            if (Array.IndexOf(_onlineModes, room.Mode) < 0)
            {
                RemoteInvestigationFailed("Ten pokój używa starszego ustawienia. Utwórz pokój z wybranym trybem.");
                return;
            }
            var players = room.Players.Where(p => !p.IsSpectator).Select(p => new LoboPlayerSummary { uid = p.Uid, nick = p.Nick }).ToArray();
            bool duo = room.Mode.StartsWith("duo_", StringComparison.Ordinal);
            LoboRoomReadiness readiness = LoboRoomRules.Evaluate(room.Mode, room.Players.Select(p => new LoboRoomPlayer { Uid = p.Uid, IsSpectator = p.IsSpectator }), host.Uid, room.HostUid);
            if (!readiness.CanStart)
            {
                RemoteInvestigationFailed(readiness.Message);
                return;
            }
            if (players.Length < readiness.MinimumPlayers || players.Length > readiness.MaximumPlayers)
            {
                RemoteInvestigationFailed(duo ? "W tym trybie grają dokładnie dwie osoby." : "Ten tryb wymaga od " + readiness.MinimumPlayers + " do " + readiness.MaximumPlayers + " osób.");
                return;
            }
            var request = new LoboIntroRequest
            {
                roomCode = room.Code,
                players = players,
                settings = new LoboGameSettings { mode = room.Mode, theme = room.Theme, voteStyle = "tajne" }
            };
            _remoteBusy = true;
            _remoteStatus = "Przygotowywanie wspólnych akt…";
            ShowMenu();
            StartCoroutine(_api.CreateCase(StripEmptyOptional(JsonUtility.ToJson(request)), json =>
            {
                var dossier = JsonUtility.FromJson<LoboIntroResponse>(json);
                if (dossier == null || string.IsNullOrEmpty(dossier.gameId) || string.IsNullOrEmpty(dossier.solutionBlob))
                {
                    RemoteInvestigationFailed("Serwer nie zwrócił kompletnych akt.");
                    return;
                }
                var roles = ExtractStringMap(json, "sealedSecrets");
                var playerIds = new HashSet<string>(players.Select(p => p.uid), StringComparer.Ordinal);
                if (roles.Count!=playerIds.Count || roles.Keys.Any(uid => !playerIds.Contains(uid)))
                {
                    RemoteInvestigationFailed("Role nie pasują do listy graczy.");
                    return;
                }
                StartCoroutine(_firebase.PublishRemoteCase(room, host, dossier, roles, () =>
                {
                    _remoteBusy = false;
                    _remoteStatus = "Wspólne akta są gotowe.";
                    PollRemoteRoomNow();
                }, err=>RemoteInvestigationFailed("Publikacja wspólnych akt: "+err)));
            }, err=>RemoteInvestigationFailed("Przygotowanie akt: "+err), host.IdToken));
        }

        private void RemoteInvestigationFailed(string message)
        {
            _remoteBusy = false;
            _remoteStatus = message;
            ShowMenu();
        }

        private void OpenOnlineRole() => FetchOnlineSecretAndLeaks(true);

        private void FetchOnlineSecretAndLeaks(bool openEnvelopeAfter)
        {
            var room = _remoteRoom;
            var identity = _remoteIdentity;
            if (_onlineEnvelopeLoading || room?.CaseFile == null || identity == null || string.IsNullOrEmpty(room.GameId)) return;
            _onlineEnvelopeLoading = true;
            if (openEnvelopeAfter && _screen == "menu" && _remotePanelOpen) ShowMenu();
            StartCoroutine(_firebase.FetchOwnRemoteSecretEnvelope(room.Code, identity, room.GameId, envelope =>
            {
                void FinishLeaks()
                {
                    var pendingLeaks = (envelope.SealedLeaks ?? new List<LoboSealedLeakEntry>())
                        .Where(l => l != null && !string.IsNullOrEmpty(l.blob)
                            && !_onlineLeaks.Any(existing => existing.round == Math.Max(1, l.round) && existing.id == l.id))
                        .ToList();
                    if (pendingLeaks.Count == 0)
                    {
                        _onlineEnvelopeLoading = false;
                        _onlineFetchedGameId = room.GameId;
                        if (openEnvelopeAfter) _onlineEnvelopeOpen = true;
                        if (_screen == "menu" && _remotePanelOpen) ShowMenu();
                        return;
                    }
                    int remaining = pendingLeaks.Count;
                    bool addedAny = false;
                    foreach (var leakEntry in pendingLeaks)
                    {
                        var leakReq = new LoboUnsealRequest
                        {
                            kind = "leak",
                            @sealed = leakEntry.blob,
                            roomCode = room.Code,
                            gameId = room.GameId,
                            uid = identity.Uid,
                            round = Math.Max(1, leakEntry.round)
                        };
                        StartCoroutine(_api.PostJson("api/gm/unseal", JsonUtility.ToJson(leakReq), json =>
                        {
                            var unsealed = JsonUtility.FromJson<LoboUnsealResponse>(json)?.leak;
                            if (unsealed != null && !string.IsNullOrEmpty(unsealed.text)
                                && !_onlineLeaks.Any(existing => existing.round == unsealed.round && existing.id == unsealed.id))
                            {
                                _onlineLeaks.Add(unsealed);
                                _onlineLeaks.Sort((a, b) => a.round.CompareTo(b.round));
                                addedAny = true;
                            }
                            if (--remaining == 0)
                            {
                                _onlineEnvelopeLoading = false;
                                _onlineFetchedGameId = room.GameId;
                                if (openEnvelopeAfter) _onlineEnvelopeOpen = true;
                                if (addedAny) _audio?.PlayPaperFlip();
                                if (_screen == "menu" && _remotePanelOpen) ShowMenu();
                            }
                        }, _ =>
                        {
                            if (--remaining == 0)
                            {
                                _onlineEnvelopeLoading = false;
                                _onlineFetchedGameId = room.GameId;
                                if (openEnvelopeAfter) _onlineEnvelopeOpen = true;
                                if (_screen == "menu" && _remotePanelOpen) ShowMenu();
                            }
                        }, identity.IdToken));
                    }
                }

                if (_onlineRole != null && _onlineRole.gameId == room.GameId)
                {
                    FinishLeaks();
                    return;
                }

                var request = new LoboUnsealRequest
                {
                    kind = "secret", @sealed = envelope.SealedRole, roomCode = room.Code,
                    gameId = room.GameId, uid = identity.Uid
                };
                StartCoroutine(_api.PostJson("api/gm/unseal", JsonUtility.ToJson(request), json =>
                {
                    var secret = JsonUtility.FromJson<LoboUnsealResponse>(json)?.secret;
                    if (secret == null)
                    {
                        _onlineEnvelopeLoading = false;
                        if (openEnvelopeAfter) RemoteInvestigationFailed("Nie udało się otworzyć koperty.");
                        return;
                    }
                    _onlineRole = secret;
                    _remoteStatus = "";
                    FinishLeaks();
                }, err =>
                {
                    _onlineEnvelopeLoading = false;
                    if (openEnvelopeAfter) RemoteInvestigationFailed(err);
                }, identity.IdToken));
            }, err =>
            {
                _onlineEnvelopeLoading = false;
                if (openEnvelopeAfter) RemoteInvestigationFailed(err);
            }));
        }

        private void AdvanceRemoteInvestigation(bool advanceRound)
        {
            var room = _remoteRoom;
            var host = _remoteIdentity;
            if (_remoteBusy || room?.CaseFile == null || host == null || room.HostUid != host.Uid
                || room.Phase != "round" || (advanceRound && room.Round >= 5)) return;

            int requestRound = advanceRound ? room.Round + 1 : Mathf.Clamp(room.Round, 1, 5);
            var recentReports = room.Actions
                .Where(a => a != null && (a.Kind == "report" || a.Kind == "sabotage" || a.Kind == "note"))
                .Take(8)
                .Select(a => ("[" + a.Kind + "] " + a.Text).SubstringSafe(180))
                .ToArray();
            var request = new LoboTwistRequest
            {
                type = "twist", settings = new LoboGameSettings { mode = room.Mode, theme = room.Theme },
                roomCode = room.Code, gameId = room.GameId, caseTitle = room.CaseFile.title,
                solutionBlob = room.CaseFile.solutionBlob, round = requestRound, tension = room.Tension,
                reports = recentReports,
                players = room.Players.Where(p => !p.IsSpectator)
                    .Select(p => new LoboPlayerSummary { uid = p.Uid, nick = p.Nick }).ToArray()
            };
            _remoteBusy = true;
            _remoteStatus = advanceRound ? "Przygotowywanie kolejnej rundy…" : "Wywoływanie zwrotu akcji…";
            ShowMenu();
            StartCoroutine(_api.RequestTwist(JsonUtility.ToJson(request), json =>
            {
                var twist = JsonUtility.FromJson<LoboTwistResponse>(json);
                if (twist == null || string.IsNullOrEmpty(twist.headline))
                {
                    RemoteInvestigationFailed("Serwer nie zwrócił komunikatu rundy.");
                    return;
                }
                var dossier = JsonUtility.FromJson<LoboIntroResponse>(JsonUtility.ToJson(room.CaseFile));
                var evidence = (dossier.evidence ?? Array.Empty<LoboEvidence>()).Where(e => e != null).ToList();
                if (twist.newEvidence != null && !evidence.Any(e => e.id == twist.newEvidence.id))
                    evidence.Add(twist.newEvidence);
                foreach (var clue in evidence)
                    if (!string.IsNullOrEmpty(twist.burnedEvidenceId) && clue.id == twist.burnedEvidenceId) clue.burned = true;
                dossier.evidence = evidence.ToArray();

                void AfterLeaks()
                {
                    _audio?.PlayAlert();
                    StartCoroutine(_firebase.PostRemotePublicEvent(room.Code, host, _remoteNickInput, "twist", twist.headline, () =>
                    {
                        _remoteBusy = false;
                        _remoteStatus = advanceRound ? "Nowa runda jest gotowa." : "Zwrot akcji zsynchronizowany.";
                        PollRemoteRoomNow();
                    }, _ =>
                    {
                        _remoteBusy = false;
                        _remoteStatus = advanceRound ? "Nowa runda jest gotowa." : "Zwrot akcji zsynchronizowany.";
                        PollRemoteRoomNow();
                    }));
                }

                void AfterPublish()
                {
                    if (twist.sealedLeaks != null && twist.sealedLeaks.Length > 0)
                        StartCoroutine(_firebase.AppendRemoteSealedLeaks(room.Code, host, twist.sealedLeaks, AfterLeaks, _ => AfterLeaks()));
                    else
                        AfterLeaks();
                }

                if (advanceRound)
                    StartCoroutine(_firebase.PublishRemoteRound(room, host, dossier, twist, AfterPublish, RemoteInvestigationFailed));
                else
                    StartCoroutine(_firebase.PublishRemoteLiveTwist(room, host, dossier, twist, AfterPublish, RemoteInvestigationFailed));
            }, RemoteInvestigationFailed, host.IdToken));
        }

        private void SubmitRemoteActionFlow(string kind)
        {
            var room = _remoteRoom;
            var identity = _remoteIdentity;
            if (_remoteBusy || room == null || identity == null || room.Phase != "round") return;
            string text = (_onlineActionText ?? "").Trim();
            if (string.IsNullOrEmpty(text) && kind == "ability" && _onlineRole != null && !string.IsNullOrWhiteSpace(_onlineRole.ability))
                text = _onlineRole.ability.Trim();
            if (string.IsNullOrEmpty(text))
            {
                _remoteStatus = "Wpisz krótki opis ruchu przed wysłaniem do kolejki.";
                ShowMenu();
                return;
            }
            _remoteBusy = true;
            _remoteStatus = "Wysyłanie tajnej akcji do kolejki…";
            ShowMenu();
            StartCoroutine(_firebase.PostRemoteAction(room.Code, identity, _remoteNickInput, kind, _onlineActionTargetUid, text, room.Round, () =>
            {
                void Done()
                {
                    _onlineActionText = "";
                    _onlineActionTargetUid = "";
                    _remoteBusy = false;
                    _remoteStatus = "Akcja dodana do tajnej kolejki rundy.";
                    _audio?.PlayStamp();
                    PollRemoteRoomNow();
                }
                if (kind == "ability")
                    StartCoroutine(_firebase.MarkPlayerAbilityUsed(room.Code, identity, Done, _ => Done()));
                else
                    Done();
            }, RemoteInvestigationFailed));
        }

        private void FlushRemoteActionsFlow()
        {
            var room = _remoteRoom;
            var host = _remoteIdentity;
            if (_remoteBusy || room == null || host == null || room.HostUid != host.Uid || room.Phase != "round") return;
            var pending = room.Actions.Where(a => a != null && !a.Processed).ToList();
            if (pending.Count == 0)
            {
                _remoteStatus = "Kolejka tajnych akcji jest pusta.";
                ShowMenu();
                return;
            }
            int tensionDelta = 0;
            bool hadSabotage = false;
            foreach (var act in pending)
            {
                if (act.Kind == "sabotage") { tensionDelta += 8; hadSabotage = true; }
                else if (act.Kind == "report") tensionDelta += 4;
                else if (act.Kind == "ability") tensionDelta -= 5;
                else if (act.Kind == "leak") tensionDelta += 3;
                else tensionDelta += 2;
            }
            int nextTension = Mathf.Clamp(room.Tension + tensionDelta, 0, 100);
            _remoteBusy = true;
            _remoteStatus = "Przetwarzanie tajnej kolejki akcji…";
            ShowMenu();
            StartCoroutine(_firebase.FlushRemoteActions(room, host, pending, nextTension, () =>
            {
                string summaryKind = hadSabotage ? "sabotage" : "system";
                string summaryText = hadSabotage
                    ? "Centrala rozliczyła " + pending.Count + " tajne ruchy — wykryto anonimowy sabotaż (napięcie " + nextTension + "%)."
                    : "Centrala rozliczyła " + pending.Count + " ukryte meldunki w rundzie " + room.Round + " (napięcie " + nextTension + "%).";
                _audio?.PlayAlert();
                StartCoroutine(_firebase.PostRemotePublicEvent(room.Code, host, "Centrala", summaryKind, summaryText, () =>
                {
                    _remoteBusy = false;
                    _remoteStatus = "Rozliczono " + pending.Count + " akcji z kolejki.";
                    PollRemoteRoomNow();
                }, _ =>
                {
                    _remoteBusy = false;
                    _remoteStatus = "Rozliczono " + pending.Count + " akcji z kolejki.";
                    PollRemoteRoomNow();
                }));
            }, RemoteInvestigationFailed));
        }

        private void RevealRemoteEvidence(string clueId)
        {
            var room = _remoteRoom;
            var host = _remoteIdentity;
            if (_remoteBusy || room?.CaseFile == null || host == null || room.HostUid != host.Uid || room.Phase != "round") return;
            var dossier = JsonUtility.FromJson<LoboIntroResponse>(JsonUtility.ToJson(room.CaseFile));
            var clue = dossier.evidence?.FirstOrDefault(candidate => candidate != null && candidate.id == clueId);
            if (clue == null || clue.burned || clue.isRevealed || clue.unlockRound > room.Round) return;

            clue.isRevealed = true;
            _remoteBusy = true;
            _remoteStatus = "Ujawnianie dowodu…";
            ShowMenu();
            StartCoroutine(_firebase.PublishRemoteEvidence(room, host, dossier, () =>
            {
                _audio?.PlayPaperFlip();
                StartCoroutine(_firebase.PostRemotePublicEvent(room.Code, host, _remoteNickInput, "item_shown",
                    "Ujawniono dowód: " + clue.title + ".", () =>
                    {
                        _remoteBusy = false;
                        _remoteStatus = "Dowód dostępny dla całego pokoju.";
                        PollRemoteRoomNow();
                    }, _ =>
                    {
                        _remoteBusy = false;
                        _remoteStatus = "Dowód dostępny dla całego pokoju.";
                        PollRemoteRoomNow();
                    }));
            }, RemoteInvestigationFailed));
        }

        private void DrawSharedHypothesis(VisualElement parent,LoboIntroResponse file)
        {
            var room=_remoteRoom;
            var clues=(file.evidence??Array.Empty<LoboEvidence>()).Where(e=>e!=null && !e.burned &&
                e.isRevealed && e.unlockRound<=room.Round && !string.IsNullOrEmpty(e.id)).GroupBy(e=>e.id).Select(g=>g.First()).ToArray();
            if(clues.Length<2)return;
            var fold=new Foldout{text="Zestaw dwa tropy • narada"};
            parent.Add(fold);
            var prompt=Text(fold,"Wybierz dwa jawne dowody. Hipotezę zobaczy cały pokój.",14,false,Ice);
            var actions=new VisualElement();
            int first=-1, second=-1;
            var picks=new Button[clues.Length];
            for(int i=0;i<clues.Length;i++)
            {
                int n=i;
                picks[i]=ControlButton(fold,clues[n].title,()=>{
                    if(first==n){first=second;second=-1;}
                    else if(second==n)second=-1;
                    else if(first<0)first=n;
                    else second=n;
                    for(int j=0;j<picks.Length;j++)PaintControl(picks[j],j==first||j==second);
                    actions.style.display=second<0?DisplayStyle.None:DisplayStyle.Flex;
                    prompt.text=first<0?"Wybierz pierwszy dowód.":second<0?"Dobierz drugi dowód.":
                        clues[first].foundAt+"  ×  "+clues[second].foundAt+" • Jak to interpretujesz?";
                });
            }
            fold.Add(actions);actions.style.display=DisplayStyle.None;
            void Publish(string relation)
            {
                if(first<0 || second<0 || _remoteBusy || _remoteRoom==null || _remoteRoom.Code!=room.Code ||
                   _remoteRoom.Round!=room.Round || _remoteRoom.Phase!="round" || _remoteIdentity==null ||
                   !_remoteRoom.Players.Any(p=>p.Uid==_remoteIdentity.Uid && !p.IsSpectator))return;
                PostRemoteNoteFlow("item_shown","Hipoteza: "+relation+" • "+(clues[first].title??"").SubstringSafe(62)+" / "+(clues[second].title??"").SubstringSafe(62));
            }
            Action(actions,"ZGŁOŚ ZWIĄZEK",()=>Publish("wspólny ślad"),true);
            Action(actions,"ZGŁOŚ SPRZECZNOŚĆ",()=>Publish("sprzeczność"));
        }

        private string TableAssignment(LoboTableRoleKind role)
        {
            switch(role)
            {
                case LoboTableRoleKind.Mole:return "Podsuń wiarygodne alibi bez podawania godziny. Jeśli ktoś spyta o czas, zmień temat.";
                case LoboTableRoleKind.Archivist:return "Poproś o drugie źródło dla pierwszego oskarżenia. Sprawdź, czy obie wersje się zgadzają.";
                case LoboTableRoleKind.Courier:return "Przekaż wskazówkę bez nazwisk. Sprawdź, kogo grupa rozpozna po samym opisie.";
                case LoboTableRoleKind.Shadow:return "Zapamiętaj pierwszą wersję alibi. Tuż przed głosowaniem poproś o powtórzenie.";
                default:return "Poproś dwie osoby o niezależną kolejność zdarzeń. Kto pomija niewygodny moment?";
            }
        }

        private void PostRemoteNoteFlow(string kind, string text)
        {
            if (_remoteBusy || _remoteRoom == null || _remoteIdentity == null || string.IsNullOrWhiteSpace(text)) return;
            _remoteBusy = true;
            StartCoroutine(_firebase.PostRemotePublicEvent(_remoteRoom.Code, _remoteIdentity, _remoteNickInput, kind, text, () =>
            {
                _remoteBusy = false;
                _remoteStatus = "Wpis zapisany w dzienniku pokoju.";
                _audio?.PlayPaperFlip();
                PollRemoteRoomNow();
            }, RemoteInvestigationFailed));
        }

        private void StartRemoteVotingFlow()
        {
            var room = _remoteRoom;
            var host = _remoteIdentity;
            if (_remoteBusy || room?.CaseFile == null || host == null || room.HostUid != host.Uid || room.Phase != "round" || !RoomHasProofMaterial(room) || _roomRouteSolved!=RoomProofId(room)) return;
            _remoteBusy = true;
            _remoteStatus = "Otwieranie tajnej urny głosowania…";
            ShowMenu();
            StartCoroutine(_firebase.StartRemoteVoting(room, host, () =>
            {
                _audio?.PlayGavel();
                StartCoroutine(_firebase.PostRemotePublicEvent(room.Code, host, _remoteNickInput, "vote",
                    "Gospodarz otworzył tajne głosowanie.", () =>
                    {
                        _remoteBusy = false;
                        _remoteStatus = "Głosowanie otwarte.";
                        PollRemoteRoomNow();
                    }, _ =>
                    {
                        _remoteBusy = false;
                        _remoteStatus = "Głosowanie otwarte.";
                        PollRemoteRoomNow();
                    }));
            }, RemoteInvestigationFailed));
        }

        private void ResolveAndAdvanceRemoteVoting()
        {
            var room = _remoteRoom;
            var host = _remoteIdentity;
            if (_remoteBusy || room?.CaseFile == null || host == null || room.HostUid != host.Uid
                || (room.Phase != "voting" && room.Phase != "runoff")) return;

            var allowed=RemoteBallotTargets(room).ToList();
            int complete=RemoteCompletedBallots(room),total=room.Players.Count(p=>!p.IsSpectator);
            if(total==0||complete!=total){_remoteStatus="Brakuje kompletnych kart: "+(total-complete)+". Finał czeka na wszystkich aktywnych graczy.";ShowMenu();return;}
            if(LoboRoomRules.IsDuel(room.Mode)){SubmitRemoteFinale(room,host);return;}
            int runoffIndex = room.Phase == "runoff" ? Math.Max(1, room.VoteRound - 1) : 0;
            var res = LoboClientRules.ResolveVotes(room.VotesByUid.Values, allowed, runoffIndex);

            if (!res.Complete && !res.NeedsRunoff)
            {
                _remoteStatus = res.Summary;
                ShowMenu();
                return;
            }

            if (res.NeedsRunoff)
            {
                _remoteBusy = true;
                _remoteStatus = res.Summary;
                ShowMenu();
                StartCoroutine(_firebase.PublishRemoteRunoff(room, host, room.VoteRound + 1, res.Leaders, () =>
                {
                    _audio?.PlayGavel();
                    StartCoroutine(_firebase.PostRemotePublicEvent(room.Code, host, _remoteNickInput, "vote", res.Summary, () =>
                    {
                        _remoteBusy = false;
                        _remoteStatus = "Otwarto dogrywkę między " + res.Leaders.Length + " kandydatami.";
                        PollRemoteRoomNow();
                    }, _ =>
                    {
                        _remoteBusy = false;
                        _remoteStatus = "Otwarto dogrywkę.";
                        PollRemoteRoomNow();
                    }));
                }, RemoteInvestigationFailed));
                return;
            }

            SubmitRemoteFinale(room, host);
        }

        private void SubmitRemoteFinale(LoboRemoteRoomSnapshot room, LoboFirebaseIdentity host)
        {
            var activePlayers = room.Players.Where(p => !p.IsSpectator).ToList();
            var playerSummaries = activePlayers.Select(p => new LoboPlayerSummary
            {
                uid = p.Uid,
                nick = p.Nick,
                trait = "",
                isSpectator = false
            }).ToArray();

            var request = new LoboFinaleRequest
            {
                gameId = room.GameId,
                roomCode = room.Code,
                settings = new LoboGameSettings { mode = room.Mode, theme = room.Theme, voteStyle = "tajne" },
                caseTitle = room.CaseFile.title,
                solutionBlob = room.CaseFile.solutionBlob,
                players = playerSummaries,
                verdict = new LoboVerdict
                {
                    cluesUsed = CountRevealedRemoteEvidence(room.CaseFile),
                    elapsedSeconds = 180,
                    nerves = room.Tension
                },
                suspectIds = (room.CaseFile.suspects ?? Array.Empty<LoboSuspect>())
                    .Where(s => s != null && !string.IsNullOrEmpty(s.id))
                    .Select(s => s.id)
                    .ToArray(),
                reports = room.PublicEvents.Take(6).Select(e => (e.ActorNick + ": " + e.Text).SubstringSafe(190)).ToArray(),
                actionNotes = room.PublicEvents.Take(16).Select(e => (e.ActorNick + ": " + e.Text).SubstringSafe(190)).ToArray()
            };

            var votePairs = new List<string>();
            foreach (var kv in room.VotesByUid)
            {
                if (!string.IsNullOrEmpty(kv.Key) && !string.IsNullOrEmpty(kv.Value))
                    votePairs.Add("\"" + EscapeJson(kv.Key) + "\":\"" + EscapeJson(kv.Value) + "\"");
            }
            string votesJson = "{" + string.Join(",", votePairs) + "}";
            string json = JsonUtility.ToJson(request).Replace("\"votes\":\"{}\"", "\"votes\":" + votesJson);
            if(LoboRoomRules.IsDuel(room.Mode))
            {
                var duel=new List<string>();
                foreach(var p in activePlayers)
                {
                    if(!room.DuelAnswersByUid.TryGetValue(p.Uid,out var answers))continue;
                    var cells=RemoteQuestionIds(room).Where(answers.ContainsKey).Select(id=>"\""+EscapeJson(id)+"\":"+answers[id]);
                    duel.Add("\""+EscapeJson(p.Uid)+"\":{"+string.Join(",",cells)+"}");
                }
                json=json.Replace("\"verdict\":{","\"verdict\":{\"duelAnswers\":{"+string.Join(",",duel)+"},");
            }
            json = StripEmptyOptional(json);

            _remoteBusy = true;
            _remoteStatus = "Rozliczanie finału pokoju na serwerze…";
            ShowMenu();
            StartCoroutine(_api.SubmitFinale(json, response =>
            {
                LoboFinaleResponse finale = null;
                try { finale = JsonUtility.FromJson<LoboFinaleResponse>(response); }
                catch (Exception) { finale = null; }
                if (finale == null || string.IsNullOrEmpty(finale.rankTitle))
                {
                    RemoteInvestigationFailed("Serwer nie zwrócił poprawnego finału pokoju.");
                    return;
                }
                StartCoroutine(_firebase.PublishRemoteFinale(room, host, finale, () =>
                {
                    SaveRemoteFinaleToCloudArchive(room, finale);
                    _audio?.PlayGavel();
                    StartCoroutine(_firebase.PostRemotePublicEvent(room.Code, host, _remoteNickInput, "vote",
                        "Finał pokoju: " + finale.rankTitle + " (" + finale.score + "/" + finale.maxScore + " pkt).", () =>
                        {
                            _remoteBusy = false;
                            _remoteStatus = "Wspólny finał został opublikowany.";
                            PollRemoteRoomNow();
                        }, _ =>
                        {
                            _remoteBusy = false;
                            _remoteStatus = "Wspólny finał został opublikowany.";
                            PollRemoteRoomNow();
                        }));
                }, RemoteInvestigationFailed));
            }, RemoteInvestigationFailed, host.IdToken));
        }

        private string[] RemoteSuspectIds(LoboRemoteRoomSnapshot room)=>(room?.CaseFile?.suspects??Array.Empty<LoboSuspect>()).Where(x=>x!=null&&!string.IsNullOrEmpty(x.id)).Select(x=>x.id).ToArray();
        private string[] RemoteQuestionIds(LoboRemoteRoomSnapshot room)=>(room?.CaseFile?.duelQuestions??Array.Empty<LoboDuelQuestion>()).Where(q=>q!=null&&!string.IsNullOrEmpty(q.id)&&q.options!=null&&q.options.Length>=2).Select(q=>q.id).Distinct().Take(5).ToArray();
        private string[] RemoteBallotTargets(LoboRemoteRoomSnapshot room)=>LoboRoomRules.BallotTargets(room.Mode,room.Players.Where(p=>!p.IsSpectator).Select(p=>p.Uid),RemoteSuspectIds(room),room.Phase=="runoff"?room.TieBreakerCandidates:null);
        private int RemoteCompletedBallots(LoboRemoteRoomSnapshot room)=>LoboRoomRules.CompletedBallots(room.Mode,room.Players.Where(p=>!p.IsSpectator).Select(p=>p.Uid),RemoteBallotTargets(room),RemoteQuestionIds(room),room.VotesByUid,room.DuelAnswersByUid);
        private string RemoteTargetLabel(LoboRemoteRoomSnapshot room,string id)=>LoboRoomRules.IsCooperative(room.Mode)?room.CaseFile?.suspects?.FirstOrDefault(s=>s!=null&&s.id==id)?.name??id:room.Players.FirstOrDefault(p=>p.Uid==id)?.Nick??id;
        private void DrawModeBallot(VisualElement card,LoboRemoteRoomSnapshot room,bool isHost)
        {
            bool active=_remoteIdentity!=null&&room.Players.Any(p=>p.Uid==_remoteIdentity.Uid&&!p.IsSpectator);
            Text(card,LoboRoomRules.PhaseGuide(room.Mode,room.Phase,isHost),14,true,Ice);
            if(active && LoboRoomRules.IsDuel(room.Mode))
            {
                var ids=RemoteQuestionIds(room);
                if(room.DuelAnswersByUid.TryGetValue(_remoteIdentity.Uid,out var prior))foreach(var pair in prior)if(!_remoteDuelDraft.ContainsKey(pair.Key))_remoteDuelDraft[pair.Key]=pair.Value;
                if(ids.Length==0){Text(card,"Brak pytań pojedynku w tych aktach. Gospodarz powinien utworzyć nową sprawę.",14,false,_paper);}
                else
                {
                    var progress=Text(card,"",14,true,Ice);Button submit=null;
                    void Update(){int n=ids.Count(id=>_remoteDuelDraft.ContainsKey(id));progress.text="ODPOWIEDZI: "+n+" / "+ids.Length;submit?.SetEnabled(!_remoteBusy&&n==ids.Length);}
                    foreach(string id in ids)
                    {
                        var q=room.CaseFile.duelQuestions.First(x=>x.id==id);int selected=_remoteDuelDraft.TryGetValue(id,out int answer)?answer:-1;
                        var question=OptionBlock(card,q.question);var choices=q.options.Take(4).ToArray();var buttons=new Button[choices.Length];
                        for(int i=0;i<choices.Length;i++){int option=i;buttons[i]=ControlButton(question,((char)('A'+i))+". "+choices[i],()=>{_remoteDuelDraft[id]=option;for(int j=0;j<buttons.Length;j++)PaintControl(buttons[j],j==option);Update();},i==selected);}
                    }
                    submit=ControlButton(card,"ZAPIECZĘTUJ ODPOWIEDZI",()=>SubmitRemoteAnswers(room),true);Update();
                    if(prior!=null&&LoboRoomRules.CompleteDuelAnswers(ids,prior))Text(card,"Karta zapisana. Możesz jeszcze zmienić odpowiedzi przed finałem.",12,false,_muted);
                }
            }
            else if(active)
            {
                var targets=RemoteBallotTargets(room);
                string selected=room.VotesByUid.TryGetValue(_remoteIdentity.Uid,out string vote)?vote:_remoteVoteTarget;
                foreach(var id in targets)
                {
                    string choice=id;
                    ControlButton(card,(choice==selected?"✓  ":"")+RemoteTargetLabel(room,choice),()=>SubmitRemoteVoteFlow(choice),choice==selected).SetEnabled(!_remoteBusy);
                }
                if(!string.IsNullOrEmpty(selected))Text(card,"Twój zapisany głos: "+RemoteTargetLabel(room,selected),13,true,Ice);
            }
            else Text(card,"Obserwator. Karty głosowania są dostępne tylko aktywnym graczom.",13,false,_muted);
            if(isHost){int total=room.Players.Count(p=>!p.IsSpectator),done=RemoteCompletedBallots(room);AddProgress(card,"Kompletne karty: "+done+" / "+total,done,total,Ice);ControlButton(card,"ROZLICZ FINAŁ",ResolveAndAdvanceRemoteVoting,true).SetEnabled(!_remoteBusy&&total>0&&done==total);}
        }
        private void SubmitRemoteVoteFlow(string targetUid)
        {
            var room=_remoteRoom;var identity=_remoteIdentity;
            if(_remoteBusy||room==null||identity==null||!room.Players.Any(p=>p.Uid==identity.Uid&&!p.IsSpectator)||!RemoteBallotTargets(room).Contains(targetUid)||(room.Phase!="voting"&&room.Phase!="runoff"))return;
            IDictionary<string,int> answers=null;string raw=targetUid;
            if(LoboRoomRules.IsCooperative(room.Mode))
            {
                int index=Array.IndexOf(RemoteSuspectIds(room),targetUid);
                if(index<0||index>=4){_remoteStatus="Ten podejrzany nie pasuje do publicznych akt głosowania.";ShowMenu();return;}
                answers=new Dictionary<string,int>{{"npc",index}};raw="";
            }
            _remoteBusy=true;_remoteStatus="Zapieczętowanie karty…";RefreshMenuKeepingScroll();
            StartCoroutine(_firebase.SubmitRemoteVote(room.Code,identity,raw,
                ()=>{_remoteBusy=false;_remoteVoteTarget=targetUid;_remoteStatus="Prywatny głos zapisany.";_audio?.PlayStamp();RefreshMenuKeepingScroll();PollRemoteRoomNow();},
                err=>{_remoteBusy=false;_remoteStatus=err;RefreshMenuKeepingScroll();},answers));
        }
        private void SubmitRemoteAnswers(LoboRemoteRoomSnapshot room)
        {
            var identity=_remoteIdentity;var ids=RemoteQuestionIds(room);
            if(_remoteBusy||identity==null||room!=_remoteRoom||!LoboRoomRules.IsDuel(room.Mode)||!room.Players.Any(p=>p.Uid==identity.Uid&&!p.IsSpectator)||!LoboRoomRules.CompleteDuelAnswers(ids,_remoteDuelDraft)||(room.Phase!="voting"&&room.Phase!="runoff"))return;
            var answers=ids.ToDictionary(id=>id,id=>_remoteDuelDraft[id],StringComparer.Ordinal);
            _remoteBusy=true;_remoteStatus="Zapieczętowanie odpowiedzi…";RefreshMenuKeepingScroll();
            StartCoroutine(_firebase.SubmitRemoteVote(room.Code,identity,"",
                ()=>{_remoteBusy=false;_remoteStatus="Odpowiedzi zapisane prywatnie.";_audio?.PlayStamp();RefreshMenuKeepingScroll();PollRemoteRoomNow();},
                err=>{_remoteBusy=false;_remoteStatus=err;RefreshMenuKeepingScroll();},answers));
        }

        private void SaveCurrentProgress()
        {
            if (_caseData == null || _mode == "pass_play") return;
            try
            {
                var state = new LoboSaveState
                {
                    savedAtIso = DateTime.UtcNow.ToString("o"),
                    caseJson = JsonUtility.ToJson(_caseData),
                    caseId = _caseData.caseId ?? "",
                    caseTitle = _caseData.title ?? "",
                    mode = _mode,
                    theme = _theme,
                    narrator = _narrator,
                    customTheme = _customTheme,
                    round = _round,
                    actionsRemaining = _actionsRemaining,
                    actionsSpent = _actionsSpent,
                    heat = _heat,
                    nerves = _nerves,
                    suspicion = _suspicion,
                    score = _score,
                    confrontBonus = _confrontBonus,
                    confrontMistakes = _confrontMistakes,
                    twistsUsed = _twistsUsed,
                    scansUsed = _scansUsed,
                    sabotageUsed = _sabotageUsed,
                    timePenaltySeconds = _timePenaltySeconds,
                    actionSceneIndex = _actionSceneIndex,
                    interrogationRoundIndex = _interrogationRoundIndex,
                    dispatchAct = _dispatchAct,
                    dispatchAct1Choice = _dispatchAct1Choice,
                    dispatchAct2Choice = _dispatchAct2Choice,
                    dispatchAct3Choice = _dispatchAct3Choice,
                    labComparisonsDone = _labComparisonsDone,
                    uvModeEnabled = _uvModeEnabled,
                    dispatchSummary = _dispatchSummary,
                    dispatchPressLine = _dispatchPressLine,
                    selectedSuspectId = _selectedSuspectId,
                    selectedEvidenceId = _selectedEvidenceId,
                    selectedMethod = _selectedMethod,
                    selectedMotive = _selectedMotive,
                    notebook = _notebook,
                    fileTab = _fileTab,
                    revealedEvidence = _revealedEvidence.ToArray(),
                    burnedEvidence = _burnedEvidence.ToArray(),
                    routeSolved=_routeSolved, courierCalled=_nightCourierCalled, protectedSource=_protectedSource, sideHint=_nightFileHintUsed, sideChoice=_nightFileChoice, sideResolution=_nightFileResolution,
                    actionNotes = _actionNotes.ToArray(),
                    previousQuestions = _previousQuestions.ToArray(),
                    testedEvidencePairs = _testedEvidencePairs.ToArray(),
                    uvScannedEvidence = _uvScannedEvidence.ToArray(),
                    interrogationChoices = _interrogationChoices.ToArray(),
                    threads = _boardThreads.Select(t => new LoboSaveThreadRecord
                    {
                        id = t.Id,
                        suspectId = t.SuspectId,
                        suspectName = t.SuspectName,
                        evidenceId = t.EvidenceId,
                        evidenceTitle = t.EvidenceTitle,
                        foundAt = t.FoundAt,
                        createdRound = t.CreatedRound
                    }).ToArray(),
                    witnesses = _witnessStates.Values.Select(w => new LoboSaveWitnessRecord
                    {
                        suspectId = w.SuspectId,
                        stress = w.Stress,
                        questionsAsked = w.QuestionsAsked,
                        hits = w.Hits,
                        misses = w.Misses,
                        lastServerState = w.LastServerState
                    }).ToArray(),
                    voteTimerSeconds = _voteTimerPresetSeconds,
                    elapsedSeconds = Mathf.Clamp(Mathf.RoundToInt(Time.realtimeSinceStartup - _startedAt), 0, 7200),
                    backupUsed=_backupUsed, extraTimeUsed=_extraTimeUsed,
                    unlimitedRound=float.IsPositiveInfinity(_interrogationDeadline),
                    interrogationRemainingSeconds = _interrogationDeadline >= 0f && !NoRoundClock
                        ? Mathf.Clamp(Mathf.CeilToInt(_interrogationDeadline - Time.realtimeSinceStartup), 0, 60)
                        : -1,
                    hardcoreFailed = _hardcoreFailed
                };
                LoboSaveStore.PrepareForSave(state);
                PlayerPrefs.SetString(LoboSaveStore.PrefsKey, JsonUtility.ToJson(state));
                PlayerPrefs.Save();
                _savedStateCache = state;
                _savedSummary = LoboSaveStore.BuildSummaryLabel(state);
            }
            catch (Exception error)
            {
                Debug.LogWarning("SaveCurrentProgress failed: " + error.Message);
            }
        }

        private void TryLoadSavedSummary()
        {
            _savedStateCache = null;
            _savedSummary = "";
            if (!PlayerPrefs.HasKey(LoboSaveStore.PrefsKey)) return;
            try
            {
                string raw = PlayerPrefs.GetString(LoboSaveStore.PrefsKey, "");
                if (string.IsNullOrWhiteSpace(raw)) return;
                var state = JsonUtility.FromJson<LoboSaveState>(raw);
                if (LoboSaveStore.CanResume(state))
                {
                    _savedStateCache = state;
                    _savedSummary = LoboSaveStore.BuildSummaryLabel(state);
                }
            }
            catch (Exception) { ClearSavedCase(); }
        }

        private void ResumeSavedCase()
        {
            if (_savedStateCache == null || !LoboSaveStore.CanResume(_savedStateCache)) return;
            var s = _savedStateCache;
            try { _caseData = JsonUtility.FromJson<LoboIntroResponse>(s.caseJson); }
            catch (Exception) { ClearSavedCase(); return; }
            if (_caseData == null || string.IsNullOrEmpty(_caseData.solutionBlob)) { ClearSavedCase(); return; }

            _mode = s.mode;
            _theme = s.theme;
            _narrator = s.narrator;
            _customTheme = s.customTheme;
            _settings.mode = _mode; _settings.theme = _theme; _settings.narrator = _narrator;
            _settings.customTheme = _theme == "custom" ? _customTheme : "";
            _settings.apiUsage = "ultra";
            _round = s.round;
            _actionsRemaining = Mathf.Clamp(s.actionsRemaining, 0, LoboClientRules.StartingActionBudget);
            _actionsSpent = Mathf.Clamp(s.actionsSpent, 0, LoboClientRules.StartingActionBudget);
            _heat = s.heat;
            _nerves = s.nerves;
            _suspicion = s.suspicion;
            _score = s.score;
            _confrontBonus = s.confrontBonus;
            _confrontMistakes = s.confrontMistakes;
            _twistsUsed = s.twistsUsed;
            _scansUsed = s.scansUsed;
            _sabotageUsed = s.sabotageUsed;
            _timePenaltySeconds = s.timePenaltySeconds;
            _actionSceneIndex = s.actionSceneIndex;
            _interrogationRoundIndex = s.interrogationRoundIndex;
            _dispatchAct = s.dispatchAct;
            _dispatchAct1Choice = s.dispatchAct1Choice ?? "";
            _dispatchAct2Choice = s.dispatchAct2Choice ?? "";
            _dispatchAct3Choice = s.dispatchAct3Choice ?? "";
            ResetLab();
            _labComparisonsDone = s.labComparisonsDone;
            _uvModeEnabled = s.uvModeEnabled;
            _usedUvLampThisCase = s.uvModeEnabled;
            _dispatchSummary = s.dispatchSummary ?? "";
            _dispatchPressLine = s.dispatchPressLine ?? "";
            _dispatch = _dispatchSummary;
            _selectedSuspectId = s.selectedSuspectId ?? "";
            _selectedEvidenceId = s.selectedEvidenceId ?? "";
            _selectedMethod = s.selectedMethod ?? "";
            _selectedMotive = s.selectedMotive ?? "";
            _notebook = s.notebook ?? "";
            _fileTab = s.schemaVersion == 2 && s.fileTab >= 3 ? s.fileTab + 1 : s.fileTab;
            _revealedEvidence.Clear(); if (s.revealedEvidence != null) _revealedEvidence.AddRange(s.revealedEvidence);
            _burnedEvidence.Clear(); if (s.burnedEvidence != null) _burnedEvidence.AddRange(s.burnedEvidence);
            _routeSolved=s.routeSolved;_routeDraft.Clear();
            _nightCourierCalled=s.courierCalled;
            _protectedSource=s.protectedSource;
            _nightFileHintUsed=s.sideHint;
            _nightFileChoice=s.sideChoice??"";
            _nightFileResolution=s.sideResolution??"";
            _actionNotes.Clear(); if (s.actionNotes != null) _actionNotes.AddRange(s.actionNotes);
            _previousQuestions.Clear(); if (s.previousQuestions != null) _previousQuestions.AddRange(s.previousQuestions);
            _testedEvidencePairs.Clear(); if (s.testedEvidencePairs != null) foreach (var pair in s.testedEvidencePairs) _testedEvidencePairs.Add(pair);
            _uvScannedEvidence.Clear();
            if (s.uvScannedEvidence != null)
            {
                foreach (var evId in s.uvScannedEvidence)
                    if (!string.IsNullOrEmpty(evId)) _uvScannedEvidence.Add(evId);
            }
            if (_uvScannedEvidence.Count > 0) _usedUvLampThisCase = true;
            _interrogationChoices.Clear(); if (s.interrogationChoices != null) _interrogationChoices.AddRange(s.interrogationChoices);

            _boardThreads.Clear();
            _links.Clear();
            if (s.threads != null)
            {
                foreach (var t in s.threads)
                {
                    if (t == null) continue;
                    _boardThreads.Add(new LoboBoardThread
                    {
                        Id = t.id, SuspectId = t.suspectId, SuspectName = t.suspectName,
                        EvidenceId = t.evidenceId, EvidenceTitle = t.evidenceTitle,
                        FoundAt = t.foundAt, CreatedRound = t.createdRound
                    });
                    _links.Add(t.suspectName + "   /   " + t.evidenceTitle + "   /   " + t.foundAt);
                }
            }

            _witnessStates.Clear();
            if (s.witnesses != null)
            {
                foreach (var w in s.witnesses)
                {
                    if (w == null) continue;
                    _witnessStates[w.suspectId] = new LoboWitnessState
                    {
                        SuspectId = w.suspectId, Stress = w.stress, QuestionsAsked = w.questionsAsked,
                        Hits = w.hits, Misses = w.misses, LastServerState = w.lastServerState,
                        Mood = LoboStoryEngine.ComputeMood(w.stress, w.hits, w.misses, w.lastServerState)
                    };
                }
            }

            _introActive = false;
            _hardcoreFailed = s.hardcoreFailed;
            _startedAt = Time.realtimeSinceStartup - Mathf.Clamp(s.elapsedSeconds, 0, 7200);
            _backupUsed=s.backupUsed; _extraTimeUsed=s.extraTimeUsed;
            _markedStatement=-1; _extraOpen=false;
            _interrogationDeadline = s.unlimitedRound && _mode=="solo_interrogate" ? float.PositiveInfinity : s.interrogationRemainingSeconds >= 0
                ? Time.realtimeSinceStartup + Mathf.Clamp(s.interrogationRemainingSeconds, 0, 60)
                : -1f;
            _screen = "game";
            _status = "Wznowiono zapisaną sprawę z tego urządzenia.";
            ApplyThemePalette(_theme);
            RebuildDynamicThreads3D();
            RunBoardAnalysis();
            _audio?.PlayPaperFlip();
            ShowGame();
            TryRecoverArchivedSave();
        }

        private bool IsVercelArchiveCase()
            => _caseData != null && !string.IsNullOrEmpty(_caseData.gameId) && _caseData.gameId.StartsWith("va-", StringComparison.Ordinal);

        [Serializable]
        private sealed class ArchiveRecoveryRequest
        {
            public LoboGameSettings settings;
            public string caseId, title;
            public LoboSuspect[] suspects;
            public LoboEvidence[] evidence;
            public LoboActionScene[] actionScenes;
            public LoboInterrogationRound[] interrogationRounds;
        }

        [Serializable]
        private sealed class ArchiveRecoveryResponse
        {
            public string gameId, solutionBlob;
        }

        private void TryRecoverArchivedSave()
        {
            if (_busy || IsVercelArchiveCase() || _caseData == null || !_caseData.fallbackUsed ||
                !_mode.StartsWith("solo_", StringComparison.Ordinal) || !new Uri(_api.ApiBaseUrl).Host.EndsWith(".vercel.app", StringComparison.OrdinalIgnoreCase)) return;
            var saved = _caseData;
            var request = new ArchiveRecoveryRequest {
                settings = _settings, caseId = saved.caseId, title = saved.title,
                suspects = saved.suspects, evidence = saved.evidence,
                actionScenes = saved.actionScenes, interrogationRounds = saved.interrogationRounds
            };
            float recoveryStarted = Time.realtimeSinceStartup;
            float remaining = _interrogationDeadline >= 0f ? Mathf.Max(0f, _interrogationDeadline - recoveryStarted) : -1f;
            _interrogationDeadline = -1f;
            void RestoreClock() {
                _startedAt += Time.realtimeSinceStartup - recoveryStarted;
                if (remaining >= 0f) _interrogationDeadline = Time.realtimeSinceStartup + remaining;
            }
            _busy = true;
            _status = "Sprawdzanie zgodności zapisanych akt z nowym archiwum…";
            ShowGame();
            StartCoroutine(_api.PostJson("api/gm/recover", JsonUtility.ToJson(request), json => {
                _busy = false;
                RestoreClock();
                ArchiveRecoveryResponse recovery = null;
                try { recovery = JsonUtility.FromJson<ArchiveRecoveryResponse>(json); } catch (Exception) {}
                if (ReferenceEquals(_caseData, saved) && recovery != null &&
                    !string.IsNullOrEmpty(recovery.gameId) && recovery.gameId.StartsWith("va-", StringComparison.Ordinal) &&
                    !string.IsNullOrEmpty(recovery.solutionBlob)) {
                    // Only the encrypted envelope changes. All existing decisions, timers, evidence and notes remain.
                    saved.gameId = recovery.gameId;
                    saved.solutionBlob = recovery.solutionBlob;
                    _status = "Odzyskano zgodne akta. Możesz kontynuować bez AI.";
                    SaveCurrentProgress();
                } else _status = "Nie potwierdzono zgodności akt. Twój zapis pozostał bez zmian.";
                ShowGame();
            }, _ => {
                _busy = false;
                RestoreClock();
                _status = "Nie udało się przenieść pieczęci. Zapis i postęp pozostają bez zmian.";
                ShowGame();
            }));
        }

        private void ClearSavedCase()
        {
            PlayerPrefs.DeleteKey(LoboSaveStore.PrefsKey);
            PlayerPrefs.Save();
            _savedStateCache = null;
            _savedSummary = "";
        }
    }
}
