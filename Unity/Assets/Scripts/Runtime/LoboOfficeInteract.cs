using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed class LoboDeskProp : MonoBehaviour
    {
        public string PropId = "";
        public string TooltipPl = "";
    }

    // Partial extension of LoboUnityShell adding interactive 3D office props, UV lamp mode,
    // Forensic Lab tab, Campaign/Achievements view, and Pass & Play expanded role abilities.
    public sealed partial class LoboUnityShell
    {
        private bool _uvModeEnabled;
        private bool _usedUvLampThisCase;
        private bool _resolvedRunoffThisCase;
        private bool _labLastWasWitness;
        private int _labComparisonsDone;
        private string _labFirstEvidenceId = "";
        private string _labSecondEvidenceId = "";
        private string _labWitnessId = "";
        private LoboLabComparisonResult _labLastResult;
        private string _lastPropHint = "";
        private string _lastBoard3DKey = "";
        private GameObject _propHighlightRoot;
        private LoboCampaignState _campaign = LoboCampaignStore.CreateDefault();
        private Light _rimLight;
        private readonly HashSet<string> _uvScannedEvidence = new HashSet<string>(StringComparer.Ordinal);

        private void BuildInteractiveDeskProps(Material wood, Material brass, Material paper, Material steel)
        {
            Transform room = _decor != null ? _decor.transform : null;
            Material darkMetal = MakeMaterial(new Color(0.08f, 0.085f, 0.095f), Color.black);

            // Pocket watch near the dossier (clickable -> Laboratorium / oś czasu)
            var watch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            watch.name = "LOBO Prop Watch";
            if (room != null) watch.transform.SetParent(room, false);
            watch.transform.position = new Vector3(-0.78f, 0.91f, -0.45f);
            watch.transform.localScale = new Vector3(0.24f, 0.025f, 0.24f);
            watch.GetComponent<Renderer>().sharedMaterial = brass;
            TagProp(watch, "lab", "Zegarek i lupa: otwórz Laboratorium i oś czasu.");

            // Brass magnifier (clickable -> UV lamp toggle)
            var lensRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lensRing.name = "LOBO Prop Magnifier";
            if (room != null) lensRing.transform.SetParent(room, false);
            lensRing.transform.position = new Vector3(0.95f, 0.915f, -0.58f);
            lensRing.transform.localScale = new Vector3(0.30f, 0.02f, 0.30f);
            lensRing.GetComponent<Renderer>().sharedMaterial = brass;
            TagProp(lensRing, "uv", "Lupa UV: przełącz światło ultrafioletowe na biurku.");

            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "LOBO Prop Magnifier Handle";
            if (room != null) handle.transform.SetParent(room, false);
            handle.transform.position = new Vector3(1.16f, 0.92f, -0.76f);
            handle.transform.rotation = Quaternion.Euler(90f, 42f, 0f);
            handle.transform.localScale = new Vector3(0.055f, 0.16f, 0.055f);
            handle.GetComponent<Renderer>().sharedMaterial = wood;
            Destroy(handle.GetComponent<Collider>());

            // Evidence box (clickable -> Tropy)
            var evBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            evBox.name = "LOBO Prop EvidenceBox";
            if (room != null) evBox.transform.SetParent(room, false);
            evBox.transform.position = new Vector3(-2.15f, 1.02f, 0.15f);
            evBox.transform.rotation = Quaternion.Euler(0f, 14f, 0f);
            evBox.transform.localScale = new Vector3(0.68f, 0.26f, 0.48f);
            evBox.GetComponent<Renderer>().sharedMaterial = paper;
            TagProp(evBox, "evidence", "Pudełko dowodowe: otwórz zakładkę Tropy.");

            // Rubber stamp (clickable -> Werdykt)
            var stamp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stamp.name = "LOBO Prop Stamp";
            if (room != null) stamp.transform.SetParent(room, false);
            stamp.transform.position = new Vector3(1.62f, 1.01f, -0.35f);
            stamp.transform.localScale = new Vector3(0.11f, 0.13f, 0.11f);
            stamp.GetComponent<Renderer>().sharedMaterial = darkMetal;
            TagProp(stamp, "verdict", "Pieczęć wydziału: przejdź do zakładki Werdykt.");

            // Invisible hit collider on corkboard to focus Notatnik / 3D threads.
            var boardHit = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boardHit.name = "LOBO Prop BoardHit";
            if (room != null) boardHit.transform.SetParent(room, false);
            boardHit.transform.position = new Vector3(0f, 3.4f, 2.82f);
            boardHit.transform.localScale = new Vector3(7.4f, 3.3f, 0.08f);
            var hitRenderer = boardHit.GetComponent<Renderer>();
            if (hitRenderer != null) hitRenderer.enabled = false;
            TagProp(boardHit, "board", "Tablica dowodów: otwórz Notatnik i czerwone nici.");

            // Rim/accent light used to deepen silhouettes and tint UV inspection state.
            var rimGo = new GameObject("LOBO Rim Light");
            if (room != null) rimGo.transform.SetParent(room, false);
            rimGo.transform.position = new Vector3(-3.2f, 4.1f, -2.1f);
            _rimLight = rimGo.AddComponent<Light>();
            _rimLight.type = LightType.Point;
            _rimLight.range = 11f;
            _rimLight.intensity = 1.45f;
            _rimLight.color = new Color(0.50f, 0.68f, 0.96f);
        }

        private static void TagProp(GameObject go, string propId, string tooltip)
        {
            if (go == null) return;
            var tag = go.AddComponent<LoboDeskProp>();
            tag.PropId = propId;
            tag.TooltipPl = tooltip;
        }

        private void ResetLab()
        {
            _uvModeEnabled = _usedUvLampThisCase = _resolvedRunoffThisCase = _labLastWasWitness = false;
            _labComparisonsDone = 0;
            _labFirstEvidenceId = _labSecondEvidenceId = _labWitnessId = _lastPropHint = _lastBoard3DKey = "";
            _labLastResult = null;
            _uvScannedEvidence.Clear();
        }

        private void SyncBoard3DIfDirty()
        {
            if (_decor == null) return;
            string key = string.Join("|",
                _screen,
                _caseData?.gameId ?? "",
                _round,
                _heat,
                _dispatchAct,
                _uvModeEnabled ? "1" : "0",
                _selectedSuspectId,
                _selectedEvidenceId,
                _boardThreads.Count,
                _revealedEvidence.Count,
                _burnedEvidence.Count,
                _uvScannedEvidence.Count);
            if (string.Equals(_lastBoard3DKey, key, StringComparison.Ordinal)) return;
            _lastBoard3DKey = key;
            RebuildDynamicThreads3D();
        }

        private void UpdatePropHighlights3D()
        {
            if (_propHighlightRoot != null) Destroy(_propHighlightRoot);
            if (_decor == null || _screen != "game" || _caseData == null) return;

            bool hasPinnedThreads = _boardThreads.Count > 0;
            bool hasUvSignal = _uvModeEnabled || _uvScannedEvidence.Count > 0;
            bool hasCollisionOrLab = _labComparisonsDone > 0 || hasPinnedThreads;
            bool verdictReady = _boardAnalysis != null && _boardAnalysis.ReadinessScore >= 70;
            bool dispatchOpen = _dispatchAct <= 3;
            bool alertSignal = _latestTwist != null || _heat >= 60;

            if (!hasPinnedThreads && !hasUvSignal && !hasCollisionOrLab && !verdictReady && !dispatchOpen && !alertSignal)
                return;

            _propHighlightRoot = new GameObject("LOBO Prop Highlights");

            void AddBeacon(string label, Vector3 pos, Vector3 scale, Quaternion rot, Color col)
            {
                var beacon = GameObject.CreatePrimitive(PrimitiveType.Cube);
                beacon.name = label;
                beacon.transform.SetParent(_propHighlightRoot.transform, true);
                beacon.transform.position = pos;
                beacon.transform.rotation = rot;
                beacon.transform.localScale = scale;
                beacon.GetComponent<Renderer>().sharedMaterial = MakeMaterial(col, col * 0.9f);
                Destroy(beacon.GetComponent<Collider>());
            }

            if (hasPinnedThreads)
            {
                // Highlight the corkboard rail and the evidence box when red threads pin clues.
                AddBeacon("Highlight Board Rail", new Vector3(0f, 1.74f, 2.75f), new Vector3(7.3f, 0.045f, 0.06f), Quaternion.identity, new Color(0.95f, 0.36f, 0.16f));
                AddBeacon("Highlight Evidence Box", new Vector3(-2.15f, 1.17f, 0.15f), new Vector3(0.72f, 0.03f, 0.52f), Quaternion.Euler(0f, 14f, 0f), new Color(0.98f, 0.68f, 0.24f));
            }
            if (hasUvSignal)
            {
                AddBeacon("Highlight UV Magnifier", new Vector3(0.95f, 0.938f, -0.58f), new Vector3(0.24f, 0.018f, 0.24f), Quaternion.identity, new Color(0.56f, 0.42f, 1f));
            }
            if (hasCollisionOrLab)
            {
                AddBeacon("Highlight Lab Watch", new Vector3(-0.78f, 0.938f, -0.45f), new Vector3(0.22f, 0.015f, 0.22f), Quaternion.identity, new Color(0.28f, 0.84f, 0.76f));
            }
            if (verdictReady)
            {
                AddBeacon("Highlight Verdict Stamp", new Vector3(1.62f, 0.92f, -0.35f), new Vector3(0.18f, 0.02f, 0.18f), Quaternion.identity, new Color(0.96f, 0.72f, 0.26f));
            }
            if (dispatchOpen)
            {
                AddBeacon("Highlight Dispatch Lamp", new Vector3(-1.55f, 1.66f, 0.69f), new Vector3(0.16f, 0.035f, 0.16f), Quaternion.identity, new Color(0.98f, 0.52f, 0.22f));
            }
            if (alertSignal)
            {
                AddBeacon("Highlight Monitor Strip", new Vector3(2.64f, 0.92f, 1.18f), new Vector3(0.62f, 0.025f, 0.05f), Quaternion.Euler(0f, -13f, 0f), new Color(0.95f, 0.32f, 0.24f));
            }
        }

        private List<LoboSuspectSummary> BuildSuspectSummaries()
        {
            return (_caseData?.suspects ?? Array.Empty<LoboSuspect>())
                .Where(s => s != null && !string.IsNullOrEmpty(s.id))
                .Select(s => new LoboSuspectSummary
                {
                    Id = s.id,
                    Name = s.name,
                    Role = s.role,
                    Alibi = s.alibi,
                    Testimony = s.testimony
                })
                .ToList();
        }

        private List<LoboEvidenceSummary> BuildEvidenceSummaries()
        {
            return (_caseData?.evidence ?? Array.Empty<LoboEvidence>())
                .Where(e => e != null && !string.IsNullOrEmpty(e.id))
                .Select(e => new LoboEvidenceSummary
                {
                    Id = e.id,
                    Title = e.title,
                    FoundAt = e.foundAt,
                    Description = e.description,
                    Usable = IsUsableEvidence(e)
                })
                .ToList();
        }

        private LoboLabReadinessReport EvaluateCurrentCaseReadiness(out List<LoboTimelineEntry> timeline, out List<LoboTimelineCollision> collisions)
        {
            var suspects = BuildSuspectSummaries();
            var evidence = BuildEvidenceSummaries();
            timeline = LoboLabEngine.BuildTimeline(suspects, evidence.Where(e => e.Usable));
            collisions = LoboLabEngine.FindTimelineCollisions(timeline, 15);
            return LoboLabEngine.EvaluateDeductionReadiness(suspects, evidence, _boardThreads, timeline, _labComparisonsDone, _uvScannedEvidence);
        }

        private bool ScanEvidenceWithUv(string evidenceId)
        {
            var ev = (_caseData?.evidence ?? Array.Empty<LoboEvidence>())
                .FirstOrDefault(e => e != null && e.id == evidenceId && IsUsableEvidence(e));
            if (ev == null) return false;

            _usedUvLampThisCase = true;
            bool isNewScan = _uvScannedEvidence.Add(ev.id);
            string uvNote = LoboLabEngine.BuildUvNote(ToLabItem(ev));
            if (isNewScan)
            {
                _actionNotes.Add("UV (" + ev.title + "): " + uvNote);
                if (_actionNotes.Count > 40) _actionNotes.RemoveAt(0);
            }
            if (_campaign != null)
            {
                LoboCampaignStore.UnlockAchievement(_campaign, "uv_detective");
                SaveCampaignState();
            }
            _status = "UV · " + ev.title + ": " + uvNote;
            _audio?.PlayPin();
            SaveCurrentProgress();
            return true;
        }

        private void PinLabDiscoveryThread()
        {
            var witness = FindSuspect(_labWitnessId);
            var clue = (_caseData?.evidence ?? Array.Empty<LoboEvidence>())
                .FirstOrDefault(e => e != null && e.id == _labFirstEvidenceId && IsUsableEvidence(e));
            if (witness == null || clue == null)
            {
                _status = "Wybierz odtajniony dowód A oraz świadka, aby przypiąć nić.";
                ShowGame();
                return;
            }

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

            _selectedSuspectId = witness.id;
            _selectedEvidenceId = clue.id;
            _audio?.PlayPin();
            RunBoardAnalysis();
            RebuildDynamicThreads3D();
            RegisterVoiceCue("lab-hit", "Z Laboratorium przypięto trop: " + witness.name + " i " + clue.title + ".", false);
            if (_boardThreads.Count >= 3 && _campaign != null)
            {
                LoboCampaignStore.UnlockAchievement(_campaign, "thread_master");
                SaveCampaignState();
            }
            _status = "Przypięto odkrycie z Laboratorium: " + witness.name + " ↔ " + clue.title + ".";
            SaveCurrentProgress();
            _fileTab = 4;
            ShowGame();
        }

        private void HandleSceneClick()
        {
            if (_screen != "game" || _busy || _showSecret || _introActive || _office == null || !Input.GetMouseButtonDown(0))
                return;
            Vector3 pos = Input.mousePosition;
            if (pos.x < 0f || pos.y < 0f) return;
            if (_ballotOpen || (!_tour && _framing == 0)) return;
            Vector2 ui = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(pos.x, Screen.height - pos.y));
            if (_mast.worldBound.Contains(ui) || (_tour ? _tourBar : _body).worldBound.Contains(ui)
                || (!_tour && _gameNav != null && _gameNav.worldBound.Contains(ui))) return;

            Ray ray = _office.ScreenPointToRay(pos);
            if (!Physics.Raycast(ray, out RaycastHit hit, 28f)) return;
            LoboDeskProp prop = hit.collider != null ? hit.collider.GetComponent<LoboDeskProp>() : null;
            if (prop == null) return;

            _lastPropHint = prop.TooltipPl;
            if (prop.PropId.StartsWith("board_suspect:", StringComparison.Ordinal))
            {
                string suspectId = prop.PropId.Substring("board_suspect:".Length);
                var suspect = FindSuspect(suspectId);
                if (suspect != null)
                {
                    _selectedSuspectId = suspect.id;
                    _fileTab = 2;
                    _audio?.PlayPin();
                    int linkedCount = _boardThreads.Count(t => t.SuspectId == suspect.id);
                    _status = "Karta 3D: wybrano świadka „" + suspect.name + "”" + (linkedCount > 0 ? " (" + linkedCount + " przypiętych nici)." : ".");
                    RebuildDynamicThreads3D();
                    ShowGame();
                }
                return;
            }
            if (prop.PropId.StartsWith("board_evidence:", StringComparison.Ordinal))
            {
                string evId = prop.PropId.Substring("board_evidence:".Length);
                var ev = (_caseData?.evidence ?? Array.Empty<LoboEvidence>()).FirstOrDefault(e => e != null && e.id == evId);
                if (ev != null)
                {
                    if (IsUsableEvidence(ev)) _selectedEvidenceId = ev.id;
                    _fileTab = 1;
                    _audio?.PlayPaperFlip();
                    int linkedCount = _boardThreads.Count(t => t.EvidenceId == ev.id);
                    _status = IsUsableEvidence(ev)
                        ? "Karta 3D: wybrano dowód „" + ev.title + "”" + (linkedCount > 0 ? " (" + linkedCount + " nici)." : ".")
                        : "Karta 3D: trop „" + ev.title + "” wymaga najpierw odtajnienia w zakładce Tropy.";
                    RebuildDynamicThreads3D();
                    ShowGame();
                }
                return;
            }

            switch (prop.PropId)
            {
                case "uv":
                    ToggleUvMode();
                    break;
                case "lab":
                {
                    var readiness = EvaluateCurrentCaseReadiness(out _, out var collisions);
                    _fileTab = 3;
                    _audio?.PlayPin();
                    _status = collisions.Count > 0
                        ? "Laboratorium: wykryto " + collisions.Count + " zbieżności czasowych (gotowość " + readiness.Score + "%)."
                        : "Laboratorium: gotowość analizy " + readiness.Score + "%. " + readiness.Summary;
                    ShowGame();
                    break;
                }
                case "evidence":
                {
                    int usable = UsableEvidenceCount();
                    int revealable = (_caseData?.evidence ?? Array.Empty<LoboEvidence>())
                        .Count(e => e != null && !_revealedEvidence.Contains(e.id)
                            && LoboClientRules.CanRevealEvidence(e.id, e.burned, e.unlockRound, _round, _burnedEvidence));
                    _fileTab = 1;
                    _audio?.PlayPaperFlip();
                    _status = "Pudełko dowodowe: " + usable + " odtajnionych, " + revealable + " gotowych do odtajnienia w tej rundzie.";
                    ShowGame();
                    break;
                }
                case "archive":
                {
                    var nextHidden = (_caseData?.evidence ?? Array.Empty<LoboEvidence>())
                        .FirstOrDefault(e => e != null && !_revealedEvidence.Contains(e.id)
                            && LoboClientRules.CanRevealEvidence(e.id, e.burned, e.unlockRound, _round, _burnedEvidence));
                    _fileTab = 1;
                    _audio?.PlayPaperFlip();
                    if (nextHidden != null)
                    {
                        _selectedEvidenceId = nextHidden.id;
                        _status = "Archiwum wskazuje trop do odtajnienia: „" + nextHidden.title + "” (" + nextHidden.foundAt + ").";
                    }
                    else
                    {
                        _status = "Archiwum: wszystkie dowody dostępne w rundzie " + _round + " są już odtajnione.";
                    }
                    ShowGame();
                    break;
                }
                case "board":
                    _fileTab = 4;
                    RunBoardAnalysis();
                    _audio?.PlayPin();
                    _status = "Tablica 3D: spójność " + _boardAnalysis.ReadinessScore + "% · " + _boardAnalysis.Recommendation;
                    ShowGame();
                    break;
                case "monitor":
                {
                    _fileTab = 0;
                    _audio?.PlayAlert();
                    int sig = LoboClientRules.CaseSignalLevel(_heat, _suspicion, _hardcoreFailed);
                    string sigLabel = sig == 2 ? "ALARM" : sig == 1 ? "CZUJNOŚĆ" : "STABILNY";
                    string twistHeadline = _latestTwist != null && !string.IsNullOrWhiteSpace(_latestTwist.headline)
                        ? _latestTwist.headline
                        : "brak nowych zwrotów akcji";
                    _status = "Monitor centrali [" + sigLabel + " · napięcie " + _heat + "%]: " + twistHeadline + ".";
                    ShowGame();
                    break;
                }
                case "verdict":
                {
                    var readiness = EvaluateCurrentCaseReadiness(out _, out _);
                    _fileTab = 5;
                    _audio?.PlayStamp();
                    _status = "Werdykt · gotowość śledztwa " + readiness.Score + "%. " + readiness.Summary;
                    ShowGame();
                    break;
                }
                case "dispatch":
                {
                    _fileTab = 0;
                    EnsureDispatchEpisode();
                    _audio?.PlayAlert();
                    if (_dispatchAct <= 3 && _dispatchEpisode != null)
                    {
                        var act = LoboStoryEngine.GetBranchingDispatchAct(_dispatchEpisode, _dispatchAct, _dispatchAct1Choice, _dispatchAct2Choice);
                        _status = "Telefon 02:17 · Akt " + act.ActNumber + "/3: " + act.Title + ".";
                    }
                    else
                    {
                        _status = "Telefon 02:17: wątek dyżurny zakończony — zapis w aktach.";
                    }
                    ShowGame();
                    break;
                }
            }
        }

        private void ToggleUvMode()
        {
            _uvModeEnabled = !_uvModeEnabled;
            if (_uvModeEnabled)
            {
                _usedUvLampThisCase = true;
                if (!string.IsNullOrEmpty(_selectedEvidenceId) && ScanEvidenceWithUv(_selectedEvidenceId))
                {
                    ApplyThemePalette(_theme);
                    ShowGame();
                    return;
                }
            }
            _audio?.PlayPin();
            _status = _uvModeEnabled
                ? "Lampa UV włączona — sprawdź dopiski w zakładkach Tropy oraz Laboratorium."
                : "Lampa UV wyłączona.";
            ApplyThemePalette(_theme);
            SaveCurrentProgress();
            ShowGame();
        }

        private void LoadCampaignState()
        {
            string raw = PlayerPrefs.GetString(LoboCampaignStore.PrefsKey, "");
            if (!string.IsNullOrWhiteSpace(raw))
            {
                try
                {
                    var parsed = JsonUtility.FromJson<LoboCampaignState>(raw);
                    if (LoboCampaignStore.IsValid(parsed))
                    {
                        _campaign = parsed;
                        return;
                    }
                }
                catch (Exception) { }
            }
            _campaign = LoboCampaignStore.CreateDefault();
        }

        private void SaveCampaignState()
        {
            if (_campaign == null) _campaign = LoboCampaignStore.CreateDefault();
            LoboCampaignStore.PrepareForSave(_campaign);
            PlayerPrefs.SetString(LoboCampaignStore.PrefsKey, JsonUtility.ToJson(_campaign));
            PlayerPrefs.Save();
        }

        private void DrawLabPanel(VisualElement parent)
        {
            if (_caseData == null)
            {
                Text(parent, "Brak aktywnej sprawy do analizy w laboratorium.", 13, false, _muted);
                return;
            }

            var readiness = EvaluateCurrentCaseReadiness(out var timeline, out var collisions);

            var headerCard = Surface(parent, "Laboratorium kryminalistyczne");
            Instrument(headerCard,_uvModeEnabled?"UV":"LAB",_uvModeEnabled?"ULTRAFIOLET":"ŚWIATŁO BIAŁE");
            AddStamp(headerCard, _uvModeEnabled ? "UV AKTYWNE" : "TRYB DZIENNY", _uvModeEnabled ? "teal" : "amber");
            Text(headerCard, "Porównuj odtajnione dowody ze sobą albo z alibi świadków, skanuj ślady UV i trop kolizje godzinowe.", 13, false, _muted);
            Meter(headerCard, "GOTOWOŚĆ ŚLEDZTWA", readiness.Score, readiness.Score >= 75 ? new Color(0.24f, 0.78f, 0.72f) : _amber);
            Text(headerCard, readiness.Summary, 13, true, _paper);
            if (readiness.MissingSteps.Count > 0)
            {
                foreach (string step in readiness.MissingSteps.Take(3))
                    Text(headerCard, "• " + step, 12, false, _amber);
            }

            var uvRow = new VisualElement();
            uvRow.style.flexDirection = FlexDirection.Row;
            uvRow.style.flexWrap = Wrap.Wrap;
            uvRow.style.alignItems = Align.Center;
            headerCard.Add(uvRow);
            Action(uvRow, _uvModeEnabled ? "WYŁĄCZ LAMPĘ UV" : "WŁĄCZ LAMPĘ UV", ToggleUvMode, _uvModeEnabled);
            if (!string.IsNullOrEmpty(readiness.SuggestedEvidenceId) && !string.IsNullOrEmpty(readiness.SuggestedSuspectId))
            {
                Action(uvRow, "USTAW PROPONOWANĄ PARĘ", () =>
                {
                    _labFirstEvidenceId = readiness.SuggestedEvidenceId;
                    _labWitnessId = readiness.SuggestedSuspectId;
                    _audio?.PlayPin();
                    ShowGame();
                });
            }
            Text(uvRow, "Analizy: " + _labComparisonsDone + "  ·  UV: " + readiness.UvScannedCount + "/" + readiness.TotalUsableEvidence, 12, false, _muted);
            if (!string.IsNullOrWhiteSpace(_lastPropHint))
                Text(headerCard, "Rekwizyt 3D: " + _lastPropHint, 12, false, _amber);

            var unlockedEvidence = (_caseData.evidence ?? new LoboEvidence[0])
                .Where(e => e != null && IsUsableEvidence(e))
                .ToList();
            var suspects = (_caseData.suspects ?? new LoboSuspect[0])
                .Where(s => s != null && !string.IsNullOrEmpty(s.id))
                .ToList();

            if (unlockedEvidence.Count == 0)
            {
                Text(headerCard, "Odtajnij przynajmniej jeden dowód w zakładce Tropy, aby uruchomić analizę laboratoryjną.", 13, false, _muted);
            }
            else
            {
                if (string.IsNullOrEmpty(_labFirstEvidenceId) || !unlockedEvidence.Any(e => e.id == _labFirstEvidenceId))
                    _labFirstEvidenceId = unlockedEvidence[0].id;
                if (string.IsNullOrEmpty(_labSecondEvidenceId) || !unlockedEvidence.Any(e => e.id == _labSecondEvidenceId))
                    _labSecondEvidenceId = unlockedEvidence.Count > 1 ? unlockedEvidence[1].id : unlockedEvidence[0].id;
                if (string.IsNullOrEmpty(_labWitnessId) || !suspects.Any(s => s.id == _labWitnessId))
                    _labWitnessId = suspects.Count > 0 ? suspects[0].id : "";

                var compareCard = Surface(parent, "Zestawienie dowodów i alibi");
                var evLabels = unlockedEvidence.Select(e => e.title).ToList();

                var firstPick = new DropdownField("Dowód A", evLabels, Math.Max(0, unlockedEvidence.FindIndex(e => e.id == _labFirstEvidenceId)));
                firstPick.RegisterValueChangedCallback(evt =>
                {
                    var match = unlockedEvidence.FirstOrDefault(e => e.title == evt.newValue);
                    if (match != null) _labFirstEvidenceId = match.id;
                });
                compareCard.Add(firstPick);

                var secondPick = new DropdownField("Dowód B", evLabels, Math.Max(0, unlockedEvidence.FindIndex(e => e.id == _labSecondEvidenceId)));
                secondPick.RegisterValueChangedCallback(evt =>
                {
                    var match = unlockedEvidence.FirstOrDefault(e => e.title == evt.newValue);
                    if (match != null) _labSecondEvidenceId = match.id;
                });
                compareCard.Add(secondPick);

                if (suspects.Count > 0)
                {
                    var wLabels = suspects.Select(s => s.name).ToList();
                    var witnessPick = new DropdownField("Świadek (alibi)", wLabels, Math.Max(0, suspects.FindIndex(s => s.id == _labWitnessId)));
                    witnessPick.RegisterValueChangedCallback(evt =>
                    {
                        var match = suspects.FirstOrDefault(s => s.name == evt.newValue);
                        if (match != null) _labWitnessId = match.id;
                    });
                    compareCard.Add(witnessPick);
                }

                var btnRow = new VisualElement();
                btnRow.style.flexDirection = FlexDirection.Row;
                btnRow.style.flexWrap = Wrap.Wrap;
                btnRow.style.marginTop = 8f;
                compareCard.Add(btnRow);

                Action(btnRow, "PORÓWNAJ A ↔ B", () =>
                {
                    var a = unlockedEvidence.FirstOrDefault(e => e.id == _labFirstEvidenceId);
                    var b = unlockedEvidence.FirstOrDefault(e => e.id == _labSecondEvidenceId);
                    _labLastResult = LoboLabEngine.CompareEvidence(ToLabItem(a), ToLabItem(b));
                    _labLastWasWitness = false;
                    if (_labLastResult.Valid) _labComparisonsDone++;
                    _audio?.PlayPin();
                    SaveCurrentProgress();
                    ShowGame();
                }, true);
                Action(btnRow, "SPRAWDŹ A ↔ ALIBI", () =>
                {
                    var a = unlockedEvidence.FirstOrDefault(e => e.id == _labFirstEvidenceId);
                    var w = suspects.FirstOrDefault(s => s.id == _labWitnessId);
                    _labLastResult = LoboLabEngine.CompareEvidenceToWitness(ToLabItem(a), ToLabItem(w));
                    _labLastWasWitness = true;
                    if (_labLastResult.Valid) _labComparisonsDone++;
                    _audio?.PlayPin();
                    SaveCurrentProgress();
                    ShowGame();
                });
                Action(btnRow, "SKAN UV DOWODU A", () =>
                {
                    if (!_uvModeEnabled)
                    {
                        _uvModeEnabled = true;
                        ApplyThemePalette(_theme);
                    }
                    ScanEvidenceWithUv(_labFirstEvidenceId);
                    ShowGame();
                });

                if (_labLastResult != null)
                {
                    var resBox = new VisualElement();
                    resBox.AddToClassList("lobo-uv-panel");
                    Text(resBox, _labLastResult.VerdictLabel + " (" + _labLastResult.Confidence + "%)", 13, true, _amber);
                    Text(resBox, _labLastResult.Summary, 13, false, _paper);
                    if (_labLastResult.Valid && _labLastWasWitness && !string.IsNullOrEmpty(_labWitnessId) && !string.IsNullOrEmpty(_labFirstEvidenceId))
                    {
                        Action(resBox, "PRZYPNIJ ŚLAD DO TABLICY 3D", PinLabDiscoveryThread, true);
                    }
                    compareCard.Add(resBox);
                }

                if (_uvModeEnabled)
                {
                    var uvCard = Surface(parent, "Odczyty lampy UV (" + readiness.UvScannedCount + "/" + unlockedEvidence.Count + ")");
                    if (readiness.UvScannedCount < unlockedEvidence.Count)
                    {
                        Action(uvCard, "ZESKANUJ WSZYSTKIE ODTJ. UV", () =>
                        {
                            foreach (var ev in unlockedEvidence) ScanEvidenceWithUv(ev.id);
                            ShowGame();
                        }, true);
                    }
                    foreach (var ev in unlockedEvidence)
                    {
                        bool scanned = _uvScannedEvidence.Contains(ev.id);
                        var uvBox = new VisualElement();
                        uvBox.AddToClassList("lobo-uv-panel");
                        Text(uvBox, ev.title + (scanned ? "  ·  [PRZEŚWIETLONO UV]" : "  ·  [OCZEKUJE NA SKAN]"), 13, true, scanned ? new Color(0.42f, 0.90f, 0.72f) : _amber);
                        if (scanned)
                        {
                            Text(uvBox, LoboLabEngine.BuildUvNote(ToLabItem(ev)), 12, false, _paper);
                        }
                        else
                        {
                            string evId = ev.id;
                            Action(uvBox, "SKANUJ UV · " + ev.title, () => { ScanEvidenceWithUv(evId); ShowGame(); });
                        }
                        uvCard.Add(uvBox);
                    }
                }
            }

            // Chronological timeline combining suspect alibis, unlocked evidence timestamps, and ±15m collisions.
            var timelineCard = Surface(parent, "Oś czasu zdarzeń");
            if (collisions.Count > 0)
            {
                var colBanner = new VisualElement();
                colBanner.AddToClassList("lobo-uv-panel");
                Text(colBanner, "WYKRYTE KOLIZJE CZASOWE (" + collisions.Count + ")", 12, true, new Color(0.95f, 0.42f, 0.36f));
                foreach (var c in collisions.Take(5))
                {
                    var row = new VisualElement();
                    row.style.marginBottom = 4f;
                    Text(row, (c.IsExact ? "[DOKŁADNA] " : "[OKNO ±" + c.DeltaMinutes + " MIN] ") + c.Summary, 12, c.IsExact, _paper);
                    string sId = c.SuspectId;
                    string eId = c.EvidenceId;
                    Action(row, "ZESTAW W LABIE", () =>
                    {
                        _labFirstEvidenceId = eId;
                        _labWitnessId = sId;
                        _audio?.PlayPin();
                        ShowGame();
                    });
                    colBanner.Add(row);
                }
                timelineCard.Add(colBanner);
            }

            if (timeline.Count == 0)
            {
                Text(timelineCard, "Brak rozpoznanych godzin (HH:MM) w dotychczas odtajnionych aktach.", 13, false, _muted);
            }
            else
            {
                foreach (var entry in timeline)
                {
                    var line = new VisualElement();
                    line.AddToClassList("lobo-timeline-row");
                    var badge = Text(line, entry.TimeLabel, 13, true, entry.HasCollision ? new Color(0.95f, 0.42f, 0.36f) : _amber);
                    badge.AddToClassList("lobo-timeline-time");

                    var col = new VisualElement();
                    col.style.flexGrow = 1f;
                    col.style.flexShrink = 1f;
                    string tag = entry.SourceKind == "evidence" ? "[DOWÓD] " : "[ALIBI] ";
                    Text(col, tag + entry.SourceLabel + (entry.HasCollision ? "  ·  ZDERZENIE CZASU" : ""), 13, true, _paper);
                    if (!string.IsNullOrWhiteSpace(entry.Excerpt))
                        Text(col, entry.Excerpt, 12, false, _muted);
                    line.Add(col);
                    timelineCard.Add(line);
                }
            }
        }

        private void DrawCampaignPanel(VisualElement parent,bool compact)
        {
            if(_campaign==null)LoadCampaignState();
            DrawCampaignMap(parent,compact);
        }

        private void DrawCampaignMap(VisualElement parent,bool compact)
        {
            var summary=Surface(parent,"MAPA ŚLEDZTW");
            Text(summary,LoboCampaignStore.GetRankTitle(_campaign),20,true,Gold);
            Text(summary,"Wygrane "+_campaign.totalCasesWon+" / "+_campaign.totalCasesPlayed+"    •    Seria "+_campaign.winStreak+"    •    "+_campaign.totalScore+" pkt",13,false,Ice);
            var selector=new VisualElement();selector.style.flexDirection=FlexDirection.Row;selector.style.flexWrap=Wrap.Wrap;summary.Add(selector);
            foreach(var arc in LoboCampaignStore.Arcs)
            {
                var chosen=arc;
                var tab=Action(selector,arc.Title+" · "+LoboCampaignStore.GetArcProgress(_campaign,arc)+"/"+arc.Themes.Length,()=>{
                    _campaign.activeArcId=chosen.Id;SaveCampaignState();_audio?.PlayPaperFlip();ShowMenu();
                },arc.Id==_campaign.activeArcId);
                tab.style.flexGrow=1;
            }
            var active=LoboCampaignStore.GetActiveArc(_campaign);
            var map=Surface(parent,active.Title);
            Text(map,active.ClosingHook,14,false,Color.white);
            for(int i=0;i<active.Themes.Length;i++)
            {
                string theme=active.Themes[i];
                var palette=LoboThemePalettes.Get(theme);
                var status=LoboCampaignStore.StageStatus(_campaign,active,i);
                var link=new VisualElement();link.style.flexDirection=FlexDirection.Row;link.style.alignItems=Align.Center;
                link.style.borderLeftWidth=3;link.style.borderLeftColor=status==CampaignStageStatus.Completed?Ice:status==CampaignStageStatus.Available?Gold:new Color(.24f,.32f,.38f);
                link.style.backgroundColor=new Color(.065f,.115f,.16f,.94f);link.style.paddingLeft=8;link.style.paddingTop=6;link.style.paddingBottom=6;link.style.marginBottom=5;map.Add(link);
                var poster=new Image{image=LoboIcons.LoadThemeBackdrop(theme),scaleMode=ScaleMode.ScaleAndCrop,pickingMode=PickingMode.Ignore};poster.style.width=IsCompactDevice?72:120;poster.style.height=IsCompactDevice?68:76;poster.style.marginRight=8;poster.style.flexShrink=0;link.Add(poster);
                var info=new VisualElement();info.style.flexGrow=1;info.style.minWidth=0;link.Add(info);
                Text(info,"AKT "+(i+1).ToString("00")+"  /  "+palette.Label,15,true,Color.white);
                Text(info,status==CampaignStageStatus.Completed?"ZAKOŃCZONY":status==CampaignStageStatus.Available?"GOTOWY DO OTWARCIA":"ODKRYJ POPRZEDNI AKT",12,true,status==CampaignStageStatus.Available?Gold:Ice);
                if(status!=CampaignStageStatus.Locked)
                {
                    Text(info,active.Leads[i],13,false,_paper);
                    if(LoboCampaignStore.HasContact(_campaign,active.Missions[i]))
                        Text(info,"Kontakt z poprzednich akt • −10 podejrzeń na starcie",12,true,Ice);
                    if(compact)Action(info,status==CampaignStageStatus.Completed?"Zagraj ponownie":"Przejdź do akt",()=>OpenCampaignStage(theme),true).style.marginBottom=0;
                }
                if(i<active.Themes.Length-1)
                {
                    var connector=new VisualElement();connector.style.height=10;connector.style.width=3;connector.style.marginLeft=18;connector.style.backgroundColor=status==CampaignStageStatus.Completed?Ice:new Color(.22f,.33f,.39f);map.Add(connector);
                }
            }
            if(compact&&LoboCampaignStore.GetArcProgress(_campaign,active)==active.Themes.Length)
                Action(map,"Powtórz zakończony szlak",()=>OpenCampaignStage(active.Themes[0]),true);
        }

        private void OpenCampaignStage(string theme)
        {
            var arc=LoboCampaignStore.GetActiveArc(_campaign);
            int stage=Array.IndexOf(arc.Themes,theme);
            if(stage<0 || LoboCampaignStore.StageStatus(_campaign,arc,stage)==CampaignStageStatus.Locked)return;
            _theme=theme;_customTheme="";_presetId=arc.Missions[stage];_catalogPage=0;
            _mode="solo_noir";_audio?.PlayStamp();ApplyThemePalette(_theme);SelectMenuSection(0);
        }

        private void DrawProfileAchievements(VisualElement parent)
        {
            if(_campaign==null)LoadCampaignState();
            var unlocked=new HashSet<string>(_campaign.unlockedAchievements??Array.Empty<string>(),StringComparer.Ordinal);
            var badges=Surface(parent,"ODZNAKI / "+unlocked.Count+" Z "+LoboCampaignStore.Achievements.Length);
            AddProgress(badges,"POSTĘP",unlocked.Count,LoboCampaignStore.Achievements.Length,Ice);
            var grid=new VisualElement();grid.style.flexDirection=FlexDirection.Row;grid.style.flexWrap=Wrap.Wrap;badges.Add(grid);
            foreach(var ach in LoboCampaignStore.Achievements)
            {
                bool has=unlocked.Contains(ach.Id);
                var tile=new VisualElement();tile.style.flexBasis=Length.Percent(47);tile.style.flexGrow=1;tile.style.marginRight=5;tile.style.marginBottom=5;tile.style.paddingLeft=6;tile.style.paddingRight=6;tile.style.paddingTop=7;tile.style.paddingBottom=7;tile.style.backgroundColor=has?new Color(.095f,.19f,.20f):new Color(.065f,.11f,.15f);grid.Add(tile);
                var icon=new Image{image=LoboIcons.GetCategoryIcon("badge"),scaleMode=ScaleMode.ScaleToFit};icon.style.width=26;icon.style.height=26;icon.style.opacity=has?1f:.38f;tile.Add(icon);
                Text(tile,ach.Title,13,true,has?Gold:Color.white);
                Text(tile,has?"ZDOBYTA · +"+ach.Points+" pkt":"DO ODBLOKOWANIA",11,false,Ice);
                var details=new Foldout{text="Warunek",value=false};Text(details,ach.Description,12,false,Color.white);tile.Add(details);
            }
        }

        private void ApplyTableRoleAbility()
        {
            if (_mode != "pass_play" || _seats.Count == 0 || _currentSeatIndex < 0 || _currentSeatIndex >= _seats.Count)
                return;
            var seat = _seats[_currentSeatIndex];
            if (!_showSecret || _ballotOpen || !LoboClientRules.CanUseRoleAbility(seat.AbilityUsed, _hardcoreFailed, true))
            {
                _status = "Zdolność roli została już wykorzystana.";
                ShowGame();
                return;
            }

            seat.AbilityUsed = true;

            switch (seat.TableRole)
            {
                case LoboTableRoleKind.Investigator:
                    _actionsRemaining = Math.Min(LoboClientRules.StartingActionBudget, _actionsRemaining + 1);
                    _heat = Math.Max(0, _heat - 8);
                    break;
                case LoboTableRoleKind.Mole:
                    _heat = Math.Min(100, _heat + 10);
                    _suspicion = Math.Min(100, _suspicion + 8);
                    break;
                case LoboTableRoleKind.Archivist:
                    var hidden = (_caseData?.evidence ?? new LoboEvidence[0])
                        .FirstOrDefault(e => e != null && LoboClientRules.CanRevealEvidence(e.id, e.burned, e.unlockRound, _round, _burnedEvidence) && !_revealedEvidence.Contains(e.id));
                    if (hidden != null) _revealedEvidence.Add(hidden.id);
                    break;
                case LoboTableRoleKind.Courier:
                    _timePenaltySeconds = Math.Max(0, _timePenaltySeconds - 15);
                    break;
                case LoboTableRoleKind.Shadow:
                    _heat = Math.Max(0, _heat - 12);
                    _suspicion = Math.Max(0, _suspicion - 6);
                    break;
            }

            _status = "Wykorzystano zdolność z prywatnej koperty.";
            _actionNotes.Add(_status);
            _audio?.PlayStamp();
            ApplyThemePalette(_theme);
            ShowGame();
        }

        private static LoboLabInputItem ToLabItem(LoboEvidence ev)
        {
            if (ev == null) return null;
            return new LoboLabInputItem
            {
                Id = ev.id ?? "",
                Title = ev.title ?? "",
                Category = ev.category ?? "",
                FoundAt = ev.foundAt ?? "",
                Description = ev.description ?? "",
                Kind = "evidence"
            };
        }

        private static LoboLabInputItem ToLabItem(LoboSuspect s)
        {
            if (s == null) return null;
            return new LoboLabInputItem
            {
                Id = s.id ?? "",
                Title = s.name ?? "",
                Alibi = s.alibi ?? "",
                Testimony = s.testimony ?? "",
                Kind = "suspect"
            };
        }
    }
}
