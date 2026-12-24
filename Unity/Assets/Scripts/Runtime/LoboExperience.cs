using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    // Wires the AI Studio runtime modules into the actual Unity client.
    public sealed partial class LoboUnityShell
    {
        private LoboAudioEngine _experienceAudio;
        private LoboDispatchEpisode _dispatchEpisode;
        private string _experienceCaseKey = "";
        private string _experiencePaletteId = "";
        private string _dispatchSummary = "";
        private string _dispatchPressLine = "";
        private int _dispatchAct = 1;
        private int _sabotageUsed;
        private float _nextAutosave;
        private VisualElement _experienceBody;
        private VisualElement _vignette;
        private GameObject _threadRoot;
        private readonly List<LoboBoardThread> _storyThreads = new List<LoboBoardThread>();
        private readonly Dictionary<string, LoboWitnessState> _witnessStates = new Dictionary<string, LoboWitnessState>();
        private readonly Dictionary<string, Texture2D> _portraitCache = new Dictionary<string, Texture2D>();

        private void OnEnable()
        {
            if (_experienceAudio == null)
            {
                _experienceAudio = GetComponent<LoboAudioEngine>();
                if (_experienceAudio == null) _experienceAudio = gameObject.AddComponent<LoboAudioEngine>();
                _experienceAudio.Initialize();
            }
            if (_experiencePump == null) _experiencePump = StartCoroutine(ExperiencePump());
        }

        private void OnDisable()
        {
            if (_experiencePump != null)
            {
                StopCoroutine(_experiencePump);
                _experiencePump = null;
            }
            _experienceAudio?.StopAll();
        }

        private Coroutine _experiencePump;

        private IEnumerator ExperiencePump()
        {
            while (this != null && enabled)
            {
                TickExperience();
                yield return null;
            }
            _experiencePump = null;
        }

        private void TickExperience()
        {
            if (_settings == null) return;

            var palette = LoboThemePalettes.Get(_theme);
            if (_experiencePaletteId != palette.Id) ApplyThemePalette(palette);

            if (_experienceAudio != null)
            {
                _experienceAudio.Configure(
                    _settings.sfxEnabled,
                    _settings.ambientEnabled,
                    _settings.sfxVolume,
                    _settings.ambientVolume,
                    palette.RainIntensity,
                    _heat);
            }

            float vignette = LoboClientRules.VignetteAlpha(_heat, _suspicion);
            if (_root != null)
            {
                if (_vignette == null || _vignette.parent == null)
                {
                    _vignette = new VisualElement();
                    _vignette.AddToClassList("lobo-vignette");
                    _vignette.pickingMode = PickingMode.Ignore;
                    _vignette.style.position = Position.Absolute;
                    _vignette.style.left = 0;
                    _vignette.style.right = 0;
                    _vignette.style.top = 0;
                    _vignette.style.bottom = 0;
                    _vignette.style.borderLeftWidth = 24;
                    _vignette.style.borderRightWidth = 24;
                    _vignette.style.borderTopWidth = 24;
                    _vignette.style.borderBottomWidth = 24;
                    _root.Add(_vignette);
                }
                Color edge = new Color(.58f, .07f, .045f, vignette);
                _vignette.style.borderLeftColor = edge;
                _vignette.style.borderRightColor = edge;
                _vignette.style.borderTopColor = edge;
                _vignette.style.borderBottomColor = edge;
            }

            if (_experienceBody != _body)
            {
                _experienceBody = _body;
                if (_body == null) return;

                if (_screen == "menu")
                {
                    DrawSavedCaseCard(_body);
                }
                else if (_screen == "game" && _caseData != null)
                {
                    EnsureDispatchEpisode();
                    if (_fileTab == 0) DrawIntroSequence(_body);
                    if (_fileTab == 3 || (_mode == "pass_play" && _fileTab == 0))
                        DrawExperienceTools(_body);
                    if (_fileTab == 3) RebuildDynamicThreads3D();
                }
                else if (_screen == "finale" && _finale != null)
                {
                    DrawNewspaperEditionCard(_body);
                }
            }

            if (_screen == "game" && _caseData != null && _mode != "pass_play"
                && !_busy && !_showSecret && !_ballotOpen && Time.unscaledTime >= _nextAutosave)
            {
                SaveCurrentProgress();
                _nextAutosave = Time.unscaledTime + 8f;
            }
        }

        private void ApplyThemePalette(LoboThemePalette palette)
        {
            if (palette == null) return;
            ColorRgb(palette.KeyLight, out _keyTint);
            ColorRgb(palette.LampLight, out _lampTint);
            ColorRgb(palette.Background, out var background);
            ColorRgb(palette.Panel, out _ambientTint);
            _keyPower = .82f;
            _lampPower = 1.25f + palette.RainIntensity * .25f;
            _litTheme = _theme;
            if (_keyLight != null) _keyLight.color = _keyTint;
            if (_lampLight != null) _lampLight.color = _lampTint;
            if (_office != null) _office.backgroundColor = background;
            RenderSettings.ambientLight = Color.Lerp(_ambientTint, _keyTint, .18f);
            if (_cityGlass != null) _cityGlass.SetColor("_EmissionColor", _keyTint * .32f);
            _experiencePaletteId = palette.Id;
        }

        private static void ColorRgb(LoboRgb value, out Color color)
            => color = new Color(value.R, value.G, value.B, 1f);

        private void EnsureDispatchEpisode()
        {
            if (_caseData == null) return;
            string key = string.IsNullOrWhiteSpace(_caseData.gameId) ? (_caseData.caseId ?? _caseData.title ?? "") : _caseData.gameId;
            if (_dispatchEpisode != null && _experienceCaseKey == key) return;

            var lead = (_caseData.suspects ?? new LoboSuspect[0]).FirstOrDefault(s => s != null);
            var clue = (_caseData.evidence ?? new LoboEvidence[0]).FirstOrDefault(e => e != null && !e.burned);
            _experienceCaseKey = key;
            _dispatchAct = 1;
            _sabotageUsed = 0;
            _dispatchSummary = "";
            _dispatchPressLine = "";
            _dispatchEpisode = LoboStoryEngine.BuildDispatchEpisode(
                key,
                _theme,
                lead != null ? lead.name : "",
                clue != null ? clue.title : "");
        }

        private void DrawIntroSequence(VisualElement parent)
        {
            EnsureDispatchEpisode();
            if (_dispatchEpisode == null) return;

            var card = Surface(parent, "02:17  /  Dodatkowy wątek sprawy");
            card.AddToClassList("lobo-intro-card");
            Text(card, _dispatchEpisode.StampCode + "  ·  " + _dispatchEpisode.CaseKey, 11, true, _amber);
            if (_dispatchAct > 2)
            {
                Text(card, "Dodatkowy wątek zamknięty. Decyzje pozostają w dzienniku sprawy.", 13, false, _muted);
                if (!string.IsNullOrEmpty(_dispatchSummary)) Text(card, _dispatchSummary, 14, true, _paper);
                if (!string.IsNullOrEmpty(_dispatchPressLine)) Text(card, _dispatchPressLine, 12, false, _muted);
                return;
            }

            var act = _dispatchAct == 1 ? _dispatchEpisode.Act1 : _dispatchEpisode.Act2;
            if (act == null)
            {
                _dispatchAct = 3;
                Text(card, "Brak kolejnego aktu w tej sprawie.", 13, false, _muted);
                return;
            }

            if (_dispatchAct == 1)
            {
                var lead = (_caseData.suspects ?? new LoboSuspect[0]).FirstOrDefault(s => s != null);
                if (lead != null)
                {
                    var portrait = new VisualElement();
                    portrait.style.width = 76;
                    portrait.style.height = 96;
                    portrait.style.marginBottom = 8;
                    portrait.style.backgroundImage = Background.FromTexture2D(GetSuspectPortrait(lead));
                    card.Add(portrait);
                    Text(card, _dispatchEpisode.LeadWitnessName + "  /  " + (lead.role ?? "Świadek"), 12, true, _amber);
                }
            }

            Text(card, act.Title, 17, true, _amber);
            Text(card, act.Scene, 14, false, _paper);
            foreach (var choice in act.Choices ?? Array.Empty<LoboDispatchChoice>())
            {
                if (choice == null) continue;
                Action(card, choice.Label + "  /  " + choice.Hint, () => ApplyDispatchChoice(choice), true);
            }
            if (!string.IsNullOrEmpty(_dispatchSummary))
                Text(card, _dispatchSummary, 12, false, _muted);
        }

        private void ApplyDispatchChoice(LoboDispatchChoice choice)
        {
            if (choice == null || _dispatchAct < 1 || _dispatchAct > 2) return;

            if (choice.RevealNextEvidence)
            {
                var next = (_caseData.evidence ?? new LoboEvidence[0]).FirstOrDefault(e =>
                    e != null && !e.burned && !_revealedEvidence.Contains(e.id)
                    && LoboClientRules.CanRevealEvidence(e.id, e.burned, e.unlockRound, _round, _burnedEvidence));
                if (next != null && SpendInvestigationAction("Akt dodatkowy: " + next.title))
                {
                    _revealedEvidence.Add(next.id);
                    next.isRevealed = true;
                }
            }

            _heat = Mathf.Clamp(_heat + choice.HeatDelta, 0, 100);
            _nerves = Mathf.Clamp(_nerves + choice.NervesDelta, 0, 100);
            _suspicion = Mathf.Clamp(_suspicion + choice.SuspicionDelta, 0, 100);
            _score = Mathf.Clamp(_score + choice.ScoreDelta, 0, 1000);
            _dispatchSummary = choice.Outcome ?? "";
            _dispatchPressLine = choice.PressLine ?? "";
            _actionNotes.Add("02:17 / " + actTitle(_dispatchAct) + ": " + choice.Label + " — " + _dispatchSummary);
            if (_actionNotes.Count > 40) _actionNotes.RemoveAt(0);
            _dispatchAct++;
            _experienceAudio?.PlayStamp();
            SaveCurrentProgress();
            ShowGame();
        }

        private static string actTitle(int act) => act == 1 ? "Akt I" : "Akt II";

        private void DrawSavedCaseCard(VisualElement parent)
        {
            LoboSaveState state = ReadSavedCase();
            var card = Surface(parent, "Wznowienie ostatniej sprawy");
            if (state == null)
            {
                Text(card, "Brak poprawnego zapisu lokalnego. Nowe sprawy zapisują się automatycznie.", 12, false, _muted);
                return;
            }
            Text(card, LoboSaveStore.BuildSummaryLabel(state), 13, true, _paper);
            Action(card, "WZNÓW ŚLEDZTWO", () => { ResumeSavedCase(); }, true);
            Action(card, "USUŃ ZAPIS", () =>
            {
                PlayerPrefs.DeleteKey(LoboSaveStore.PrefsKey);
                PlayerPrefs.Save();
                _experienceBody = null;
                ShowMenu();
            });
        }

        private LoboSaveState ReadSavedCase()
        {
            string json = PlayerPrefs.GetString(LoboSaveStore.PrefsKey, "");
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var state = JsonUtility.FromJson<LoboSaveState>(json);
                return LoboSaveStore.CanResume(state) ? state : null;
            }
            catch (Exception error)
            {
                Debug.LogWarning("LOBO save could not be read: " + error.Message);
                return null;
            }
        }

        private bool SaveCurrentProgress()
        {
            if (_caseData == null || _mode == "pass_play" || _busy) return false;
            try
            {
                var state = new LoboSaveState
                {
                    savedAtIso = DateTime.UtcNow.ToString("o"),
                    caseJson = JsonUtility.ToJson(_caseData),
                    caseId = _caseData.caseId ?? _caseData.gameId ?? "",
                    caseTitle = _caseData.title ?? "",
                    mode = _mode,
                    theme = _theme,
                    narrator = _narrator,
                    customTheme = _customTheme,
                    round = _round,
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
                    actionNotes = _actionNotes.ToArray(),
                    previousQuestions = _previousQuestions.ToArray(),
                    testedEvidencePairs = _testedEvidencePairs.ToArray(),
                    interrogationChoices = _interrogationChoices.ToArray(),
                    seatNames = Array.Empty<string>(),
                    elapsedSeconds = Mathf.Clamp(Mathf.RoundToInt(Time.realtimeSinceStartup - _startedAt), 0, 7200),
                    interrogationRemainingSeconds = _interrogationDeadline >= 0
                        ? Mathf.Clamp(Mathf.CeilToInt(_interrogationDeadline - Time.realtimeSinceStartup), 0, 60)
                        : -1,
                    actionsRemaining = _actionsRemaining,
                    actionsSpent = _actionsSpent,
                    hardcoreFailed = _hardcoreFailed,
                    threads = _storyThreads.Select(t => new LoboSaveThreadRecord
                    {
                        id = t.Id, suspectId = t.SuspectId, suspectName = t.SuspectName,
                        evidenceId = t.EvidenceId, evidenceTitle = t.EvidenceTitle,
                        foundAt = t.FoundAt, createdRound = t.CreatedRound
                    }).ToArray(),
                    witnesses = _witnessStates.Values.Select(w => new LoboSaveWitnessRecord
                    {
                        suspectId = w.SuspectId, stress = w.Stress, questionsAsked = w.QuestionsAsked,
                        hits = w.Hits, misses = w.Misses, lastServerState = w.LastServerState
                    }).ToArray()
                };
                LoboSaveStore.PrepareForSave(state);
                PlayerPrefs.SetString(LoboSaveStore.PrefsKey, JsonUtility.ToJson(state));
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("LOBO could not save the current case: " + error.Message);
                return false;
            }
        }

        private bool ResumeSavedCase()
        {
            LoboSaveState state = ReadSavedCase();
            if (state == null) return false;
            try
            {
                var restored = JsonUtility.FromJson<LoboIntroResponse>(state.caseJson);
                if (restored == null || string.IsNullOrWhiteSpace(restored.solutionBlob)) return false;
                _caseData = restored;
                _mode = state.mode;
                _theme = state.theme;
                _narrator = state.narrator;
                _customTheme = state.customTheme;
                _settings.mode = _mode;
                _settings.theme = _theme;
                _settings.narrator = _narrator;
                _settings.customTheme = _customTheme;
                _round = state.round;
                _heat = state.heat;
                _nerves = state.nerves;
                _suspicion = state.suspicion;
                _score = state.score;
                _confrontBonus = state.confrontBonus;
                _confrontMistakes = state.confrontMistakes;
                _twistsUsed = state.twistsUsed;
                _scansUsed = state.scansUsed;
                _sabotageUsed = state.sabotageUsed;
                _timePenaltySeconds = state.timePenaltySeconds;
                _actionSceneIndex = state.actionSceneIndex;
                _interrogationRoundIndex = state.interrogationRoundIndex;
                _dispatchAct = state.dispatchAct;
                _dispatchSummary = state.dispatchSummary;
                _dispatchPressLine = state.dispatchPressLine;
                _selectedSuspectId = state.selectedSuspectId;
                _selectedEvidenceId = state.selectedEvidenceId;
                _selectedMethod = state.selectedMethod;
                _selectedMotive = state.selectedMotive;
                _notebook = state.notebook;
                _fileTab = state.fileTab;
                _actionsRemaining = state.actionsRemaining;
                _actionsSpent = state.actionsSpent;
                _startedAt = Time.realtimeSinceStartup - Mathf.Clamp(state.elapsedSeconds, 0, 7200);
                _interrogationDeadline = state.interrogationRemainingSeconds >= 0
                    ? Time.realtimeSinceStartup + state.interrogationRemainingSeconds
                    : -1;
                _hardcoreFailed = state.hardcoreFailed;
                _revealedEvidence.Clear(); _revealedEvidence.AddRange(state.revealedEvidence ?? Array.Empty<string>());
                _burnedEvidence.Clear(); _burnedEvidence.AddRange(state.burnedEvidence ?? Array.Empty<string>());
                _actionNotes.Clear(); _actionNotes.AddRange(state.actionNotes ?? Array.Empty<string>());
                _previousQuestions.Clear(); _previousQuestions.AddRange(state.previousQuestions ?? Array.Empty<string>());
                _interrogationChoices.Clear(); _interrogationChoices.AddRange(state.interrogationChoices ?? Array.Empty<int>());
                _testedEvidencePairs.Clear();
                foreach (string pair in state.testedEvidencePairs ?? Array.Empty<string>()) _testedEvidencePairs.Add(pair);
                _storyThreads.Clear();
                foreach (var thread in state.threads ?? Array.Empty<LoboSaveThreadRecord>())
                    if (thread != null) _storyThreads.Add(new LoboBoardThread
                    {
                        Id = thread.id, SuspectId = thread.suspectId, SuspectName = thread.suspectName,
                        EvidenceId = thread.evidenceId, EvidenceTitle = thread.evidenceTitle,
                        FoundAt = thread.foundAt, CreatedRound = thread.createdRound
                    });
                _witnessStates.Clear();
                foreach (var witness in state.witnesses ?? Array.Empty<LoboSaveWitnessRecord>())
                    if (witness != null) _witnessStates[witness.suspectId] = new LoboWitnessState
                    {
                        SuspectId = witness.suspectId, Stress = witness.stress,
                        QuestionsAsked = witness.questionsAsked, Hits = witness.hits,
                        Misses = witness.misses, LastServerState = witness.lastServerState,
                        Mood = LoboStoryEngine.ComputeMood(witness.stress, witness.hits, witness.misses, witness.lastServerState)
                    };
                _links.Clear();
                foreach (var thread in _storyThreads)
                    _links.Add(thread.SuspectName + "   /   " + thread.EvidenceTitle + "   /   " + thread.FoundAt);
                _finale = null;
                _latestTwist = null;
                _hardcoreFailed = state.hardcoreFailed;
                _experienceCaseKey = "";
                EnsureDispatchEpisode();
                _dispatchAct = Math.Max(1, Math.Min(3, state.dispatchAct));
                _screen = "game";
                _busy = false;
                _status = "Wznowiono lokalny zapis. Rozwiązanie nadal pozostaje zamknięte na serwerze.";
                _experienceBody = null;
                _experienceAudio?.PlayPaperFlip();
                ShowGame();
                SpeakNarration("Wznawiamy sprawę. " + _caseData.title);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("LOBO could not resume the saved case: " + error.Message);
                return false;
            }
        }

        private void DrawExperienceTools(VisualElement parent)
        {
            if (_mode == "pass_play")
            {
                var sabotage = Surface(parent, "Działania niejawne");
                if (_settings.mechanics != null && _settings.mechanics.silentSabotage && _sabotageUsed == 0 && !_hardcoreFailed)
                    Action(sabotage, "URUCHOM SABOTAŻ  /  +12 napięcia", () => { ExecuteSabotage(); }, true);
                else
                    Text(sabotage, "Limit sabotażu został wykorzystany albo tryb jest niedostępny.", 12, false, _muted);
            }

            if (_fileTab == 3)
            {
                var analysis = Surface(parent, "Analiza tablicy dowodów");
                Text(analysis, "System porównuje godziny, miejsca i wspólne szczegóły w przypiętych wątkach. Wynik pomaga ustalić kolejność konfrontacji, ale nie rozstrzyga winy.", 12, false, _muted);
                Action(analysis, "ANALIZUJ POWIĄZANIA", RunBoardAnalysis, true);
                Action(analysis, "ODŚWIEŻ WIZUALIZACJĘ 3D", RebuildDynamicThreads3D);
            }
        }

        private void RunBoardAnalysis()
        {
            if (_caseData == null) return;
            var suspects = (_caseData.suspects ?? new LoboSuspect[0]).Where(s => s != null).Select(s => new LoboSuspectSummary
            {
                Id = s.id ?? "", Name = s.name ?? "", Role = s.role ?? "", Alibi = s.alibi ?? "", Testimony = s.testimony ?? ""
            }).ToArray();
            var evidence = (_caseData.evidence ?? new LoboEvidence[0]).Where(e => e != null).Select(e => new LoboEvidenceSummary
            {
                Id = e.id ?? "", Title = e.title ?? "", FoundAt = e.foundAt ?? "",
                Description = IsUsableEvidence(e) ? (e.description ?? "") : "",
                Usable = IsUsableEvidence(e)
            }).ToArray();
            var report = LoboStoryEngine.AnalyzeBoard(_storyThreads, suspects, evidence);
            RebuildDynamicThreads3D();
            var card = Surface(_body, "Wynik analizy tablicy  /  " + report.ReadinessScore + "% gotowości");
            Text(card, report.Recommendation, 13, true, _amber);
            foreach (string finding in report.Findings.Take(8)) Text(card, "• " + finding, 12, false, _paper);
            if (report.Findings.Count == 0) Text(card, "Brak potwierdzonych zbieżności. Nie traktuj samego połączenia jako dowodu winy.", 12, false, _muted);
            _actionNotes.Add("Analiza tablicy: " + report.ReadinessScore + "% gotowości, " + report.Findings.Count + " ustaleń.");
            SaveCurrentProgress();
        }

        private void RegisterStoryThread(string suspectId, string suspectName, string evidenceId, string evidenceTitle, string foundAt)
        {
            if (string.IsNullOrWhiteSpace(suspectId) || string.IsNullOrWhiteSpace(evidenceId)) return;
            if (_storyThreads.Any(t => t.SuspectId == suspectId && t.EvidenceId == evidenceId)) return;
            _storyThreads.Add(new LoboBoardThread
            {
                Id = suspectId + "::" + evidenceId,
                SuspectId = suspectId, SuspectName = suspectName ?? "",
                EvidenceId = evidenceId, EvidenceTitle = evidenceTitle ?? "",
                FoundAt = foundAt ?? "", CreatedRound = Math.Max(1, _round)
            });
            var witness = _witnessStates.FirstOrDefault(pair => pair.Key == suspectId).Value;
            if (witness == null) _witnessStates[suspectId] = LoboStoryEngine.CreateWitnessState(suspectId, _storyThreads.Count);
            RebuildDynamicThreads3D();
            SaveCurrentProgress();
            _experienceAudio?.PlayPin();
        }

        private void RemoveStoryThread(string link)
        {
            if (string.IsNullOrEmpty(link)) return;
            _storyThreads.RemoveAll(t =>
                string.Equals(t.SuspectName + "   /   " + t.EvidenceTitle + "   /   " + t.FoundAt, link, StringComparison.Ordinal));
            RebuildDynamicThreads3D();
            SaveCurrentProgress();
        }

        private void RebuildDynamicThreads3D()
        {
            if (_decor == null) return;
            if (_threadRoot != null) Destroy(_threadRoot);
            _threadRoot = new GameObject("LOBO Dynamic Evidence Threads");
            _threadRoot.transform.SetParent(_decor.transform, false);
            var palette = LoboThemePalettes.Get(_theme);
            ColorRgb(palette.Thread, out var baseColor);
            ColorRgb(palette.Stamp, out var highlightColor);
            Material baseMaterial = MakeMaterial(baseColor, baseColor * .18f);
            Material highlightMaterial = MakeMaterial(highlightColor, highlightColor * .28f);

            foreach (var thread in _storyThreads)
            {
                int suspectIndex = Array.FindIndex(_caseData.suspects ?? new LoboSuspect[0], s => s != null && s.id == thread.SuspectId);
                int evidenceIndex = Array.FindIndex(_caseData.evidence ?? new LoboEvidence[0], e => e != null && e.id == thread.EvidenceId);
                if (suspectIndex < 0 || evidenceIndex < 0) continue;
                Vector3 from = new Vector3(-2.8f + (suspectIndex % 5) * 1.22f, 2.55f + (suspectIndex % 2) * .34f, 2.58f);
                Vector3 to = new Vector3(-2.6f + (evidenceIndex % 5) * 1.22f, 3.24f + (evidenceIndex % 2) * .24f, 2.58f);
                var lineObject = new GameObject("Evidence thread " + thread.Id);
                lineObject.transform.SetParent(_threadRoot.transform, false);
                var line = lineObject.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.SetPosition(0, from);
                line.SetPosition(1, to);
                line.startWidth = .018f;
                line.endWidth = .014f;
                line.numCapVertices = 4;
                line.alignment = LineAlignment.View;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.sharedMaterial = thread.Highlighted ? highlightMaterial : baseMaterial;
            }
        }

        private string ResolvePassPlayBallot()
        {
            var votes = _seats
                .Where(seat => seat.Identity != null && !string.IsNullOrEmpty(seat.VoteTarget))
                .Select(seat => new KeyValuePair<string, string>(seat.Identity.Uid, seat.VoteTarget));
            var candidates = _seats.Where(seat => seat.Identity != null).Select(seat => seat.Identity.Uid);
            string winner = LoboClientRules.ResolveVotes(votes, candidates);
            if (string.IsNullOrEmpty(winner)) return "Remis lub brak ważnych głosów";
            var chosen = _seats.FirstOrDefault(seat => seat.Identity != null && seat.Identity.Uid == winner);
            return chosen != null ? chosen.Name : "Nieustalony gracz";
        }

        private bool ExecuteSabotage()
        {
            if (!LoboClientRules.CanSabotage(
                _sabotageUsed, _settings.mechanics.silentSabotage, _hardcoreFailed, _mode == "pass_play"))
                return false;
            _sabotageUsed++;
            LoboClientRules.ApplySabotage(ref _heat, ref _suspicion, ref _score);
            _actionNotes.Add("Sabotaż: wzrosło napięcie i podejrzenia; część punktów została utracona.");
            _experienceAudio?.PlayAlert();
            _status = "Niejawne działanie odnotowane. Stół musi teraz sprawdzić, komu służy zamieszanie.";
            ShowGame();
            return true;
        }

        private Texture2D GetSuspectPortrait(LoboSuspect suspect)
        {
            if (suspect == null) return null;
            string key = string.IsNullOrWhiteSpace(suspect.id) ? suspect.name ?? "unknown" : suspect.id;
            if (_portraitCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color accent = _amber;
            if (!string.IsNullOrWhiteSpace(suspect.color))
                ColorUtility.TryParseHtmlString(suspect.color, out accent);
            var portrait = LoboTextures.CreatePortrait(key, accent, 96);
            _portraitCache[key] = portrait;
            return portrait;
        }

        private void DrawNewspaperEditionCard(VisualElement parent)
        {
            var edition = LoboStoryEngine.BuildNewspaperEdition(
                _theme, _finale.caseTitle, _finale.won, _hardcoreFailed,
                _finale.culpritName, _finale.rankTitle, _finale.epilogueNarration,
                _dispatchPressLine, _finale.score, _finale.maxScore);
            var card = Surface(parent, edition.Masthead);
            card.AddToClassList("lobo-newspaper");
            Text(card, edition.IssueLine, 10, true, new Color(.25f,.19f,.15f));
            var headline = Text(card, edition.Headline, 20, true, new Color(.08f,.07f,.06f));
            headline.AddToClassList("lobo-news-headline");
            Text(card, edition.Deck, 14, false, new Color(.17f,.14f,.12f));
            var stamp = Text(card, edition.StampLabel + "  /  " + edition.StatusBadge, 11, true, new Color(.52f,.12f,.09f));
            stamp.AddToClassList("lobo-stamp");
            Text(card, "„" + edition.PullQuote + "”", 13, true, new Color(.27f,.20f,.17f)).AddToClassList("lobo-news-quote");
            Text(card, edition.SideColumnTitle, 12, true, new Color(.16f,.12f,.10f));
            Text(card, edition.SideColumnBody, 12, false, new Color(.22f,.18f,.15f));
            _experienceAudio?.PlayGavel();
        }
    }
}