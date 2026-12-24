using System.Collections.Generic;
using Lobo.Game.Core;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    /// <summary>
    /// Temporary Unity-native playable vertical slice. This replaces the old
    /// click-through Solo prototype only after the Web build is integrated.
    /// </summary>
    public sealed class LoboUnityEntry : MonoBehaviour
    {
        private CaseSession _session;
        private Vector2 _scroll;
        private string _message = "Wybierz miejsce oględzin. Czas jest ograniczony — nie da się sprawdzić wszystkiego.";
        private string _selectedSuspect = "";
        private string _selectedEvidence = "";
        private string _selectedMethod = "";
        private string _selectedMotive = "";

        private static readonly string[] SuspectIds = { "adrian", "lena", "roman" };
        private static readonly string[] Methods =
        {
            CaseSession.CorrectMethod,
            "otwarte okno i fałszywy patrol",
            "kradzież przez dach"
        };
        private static readonly string[] Motives =
        {
            CaseSession.CorrectMotive,
            "osobisty odwet",
            "kradzież dla zysku"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureEntry()
        {
            if (FindObjectOfType<LoboUnityEntry>() != null) return;
            var host = new GameObject("LOBO Unity Runtime");
            host.AddComponent<LoboUnityEntry>();
            DontDestroyOnLoad(host);
        }

        private void Awake()
        {
            _session = new CaseSession();
            Application.targetFrameRate = 60;

            // IMGUI is the first migration slice. A camera is created so the
            // WebGL player has a valid render surface even in the empty scene.
            if (Camera.main == null)
            {
                var cameraObject = new GameObject("LOBO Runtime Camera");
                cameraObject.tag = "MainCamera";
                var camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.035f, 0.035f, 0.045f);
                camera.orthographic = true;
                camera.orthographicSize = 5f;
                cameraObject.transform.position = new Vector3(0f, 0f, -10f);
                DontDestroyOnLoad(cameraObject);
            }
        }

        private void OnGUI()
        {
            if (_session == null) return;

            float width = Mathf.Min(Screen.width - 24f, 960f);
            float height = Screen.height - 24f;
            float left = (Screen.width - width) * 0.5f;

            GUI.color = new Color(0.91f, 0.89f, 0.84f);
            GUI.backgroundColor = new Color(0.10f, 0.10f, 0.12f);
            GUI.skin.label.fontSize = Screen.width < 700 ? 14 : 16;
            GUI.skin.button.fontSize = Screen.width < 700 ? 13 : 15;
            GUI.skin.box.fontSize = Screen.width < 700 ? 14 : 16;

            GUILayout.BeginArea(new Rect(left, 12f, width, height));
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.BeginVertical("box");

            GUILayout.Label("LOBO // TAJNE AKTA", TitleStyle());
            GUILayout.Label("SPRAWA 07 · OSTATNI TRANSPORT", SectionStyle());
            GUILayout.Label("Dyrektor archiwum nie żyje. Zniknął protokół korekt. Monitoring miał przerwę.", WrapStyle());

            GUILayout.BeginHorizontal();
            Stat("CZAS", _session.ActionsRemaining + "/" + CaseSession.StartingActions);
            Stat("PRESJA", _session.Heat + "/100");
            Stat("ZAUFANIE", _session.PublicTrust + "/100");
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.Label("RAPORT Z OGLĘDZIN", SectionStyle());
            GUILayout.Label(_message, WrapStyle());

            if (!_session.IsClosed)
            {
                DrawInvestigationActions();
                DrawSuspects();
                DrawInterrogation();
                DrawEvidence();
                DrawVerdict();
            }
            else
            {
                DrawFinalReport();
            }

            DrawJournal();
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            GUI.color = Color.white;
            GUI.backgroundColor = Color.white;
        }

        private void DrawInvestigationActions()
        {
            GUILayout.Space(8);
            GUILayout.Label("1. OGLĘDZINY MIEJSC", SectionStyle());
            GUILayout.BeginHorizontal();
            ActionButton("Archiwum · 1", () => Run(_session.SearchLocation("archive")));
            ActionButton("Korytarz · 2", () => Run(_session.SearchLocation("corridor")));
            ActionButton("Parking · 1", () => Run(_session.SearchLocation("parking")));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            ActionButton("Laboratorium · 2", () => Run(_session.RunForensics()));
            ActionButton("Odtwórz oś czasu · 1", () => Run(_session.RebuildTimeline()));
            GUILayout.EndHorizontal();
        }

        private void DrawSuspects()
        {
            GUILayout.Space(8);
            GUILayout.Label("2. WYBIERZ ŚWIADKA", SectionStyle());
            for (int i = 0; i < SuspectIds.Length; i++)
            {
                SuspectRecord suspect = _session.GetSuspect(SuspectIds[i]);
                if (suspect == null) continue;
                string prefix = _selectedSuspect == suspect.Id ? "▶ " : "   ";
                string status = " · współpraca " + suspect.Cooperation + " · podejrzenie " + suspect.Suspicion;
                if (suspect.RedHerringCleared) status += " · oczyszczony";
                ActionButton(prefix + suspect.Name + " — " + suspect.Role + status, () => _selectedSuspect = suspect.Id);
            }
        }

        private void DrawInterrogation()
        {
            SuspectRecord suspect = _session.GetSuspect(_selectedSuspect);
            if (suspect == null)
            {
                GUILayout.Space(8);
                GUILayout.Label("3. PRZESŁUCHANIE", SectionStyle());
                GUILayout.Label("Najpierw wybierz świadka. Każde podejście zużywa jednostkę czasu.", WrapStyle());
                return;
            }
            GUILayout.Space(8);
            GUILayout.Label("3. PRZESŁUCHANIE: " + suspect.Name.ToUpperInvariant(), SectionStyle());
            GUILayout.Label(suspect.LastStatement, WrapStyle());
            GUILayout.BeginHorizontal();
            ActionButton("Spokojnie · 1", () => Run(_session.Interview(_selectedSuspect, InterrogationApproach.Calm)));
            ActionButton("Presja · 1", () => Run(_session.Interview(_selectedSuspect, InterrogationApproach.Pressure)));
            ActionButton("Blef · 1", () => Run(_session.Interview(_selectedSuspect, InterrogationApproach.Bluff)));
            GUILayout.EndHorizontal();
        }

        private void DrawEvidence()
        {
            GUILayout.Space(8);
            GUILayout.Label("4. AKTA I KONFRONTACJA", SectionStyle());
            IReadOnlyList<EvidenceRecord> evidence = _session.Evidence;
            if (evidence.Count == 0)
            {
                GUILayout.Label("Brak zabezpieczonych dowodów.", WrapStyle());
                return;
            }

            for (int i = 0; i < evidence.Count; i++)
            {
                EvidenceRecord item = evidence[i];
                string state = item.Burned ? " · SPALONY" : " · " + item.Category;
                string prefix = _selectedEvidence == item.Id ? "▶ " : "   ";
                ActionButton(prefix + item.Title + state, () => _selectedEvidence = item.Id);
                GUILayout.Label(item.Description, SmallStyle());
            }

            GUILayout.BeginHorizontal();
            ActionButton("Konfrontuj wybranego świadka dowodem", () =>
                Run(_session.Confront(_selectedSuspect, _selectedEvidence)));
            GUILayout.EndHorizontal();
        }

        private void DrawVerdict()
        {
            GUILayout.Space(8);
            GUILayout.Label("5. WERDYKT — WYBÓR MA KONSEKWENCJE", SectionStyle());
            GUILayout.Label("Podejrzany: " + (string.IsNullOrEmpty(_selectedSuspect) ? "nie wybrano" : _selectedSuspect), SmallStyle());
            GUILayout.Label("Metoda: " + (string.IsNullOrEmpty(_selectedMethod) ? "nie wybrano" : _selectedMethod), SmallStyle());
            GUILayout.Label("Motyw: " + (string.IsNullOrEmpty(_selectedMotive) ? "nie wybrano" : _selectedMotive), SmallStyle());
            GUILayout.BeginHorizontal();
            for (int i = 0; i < Methods.Length; i++)
            {
                string method = Methods[i];
                ActionButton(_selectedMethod == method ? "✓ " + method : method, () => _selectedMethod = method);
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            for (int i = 0; i < Motives.Length; i++)
            {
                string motive = Motives[i];
                ActionButton(_selectedMotive == motive ? "✓ " + motive : motive, () => _selectedMotive = motive);
            }
            GUILayout.EndHorizontal();
            ActionButton("ZŁÓŻ WERDYKT", () =>
            {
                if (string.IsNullOrEmpty(_selectedSuspect) ||
                    string.IsNullOrEmpty(_selectedMethod) ||
                    string.IsNullOrEmpty(_selectedMotive))
                {
                    _message = "Werdykt wymaga trzech osobnych decyzji: sprawcy, metody i motywu.";
                    return;
                }
                Run(_session.SubmitVerdict(_selectedSuspect, _selectedMethod, _selectedMotive));
            });
        }

        private void DrawFinalReport()
        {
            CaseResult result = _session.Result;
            if (result == null) return;
            GUILayout.Space(12);
            GUILayout.Label(result.Grade + " · " + result.Score + "/100", TitleStyle());
            GUILayout.Label("Sprawca: " + (result.CorrectCulprit ? "wskazany prawidłowo" : "błędny wybór"), WrapStyle());
            GUILayout.Label("Metoda: " + (result.CorrectMethod ? "potwierdzona" : "nietrafiona"), WrapStyle());
            GUILayout.Label("Motyw: " + (result.CorrectMotive ? "potwierdzony" : "nietrafiony"), WrapStyle());
            GUILayout.Label(result.Ending, WrapStyle());
            ActionButton("NOWA SPRAWA", () =>
            {
                _session = new CaseSession();
                _message = "Nowa sprawa. Tym razem nie spal dowodów.";
                _selectedSuspect = "";
                _selectedEvidence = "";
                _selectedMethod = "";
                _selectedMotive = "";
            });
        }

        private void DrawJournal()
        {
            GUILayout.Space(10);
            GUILayout.Label("DZIENNIK ŚLEDZTWA", SectionStyle());
            IReadOnlyList<string> journal = _session.Journal;
            for (int i = journal.Count - 1; i >= 0; i--)
                GUILayout.Label("— " + journal[i], SmallStyle());
        }

        private void Run(ActionFeedback feedback)
        {
            if (feedback != null) _message = feedback.Message;
        }

        private void ActionButton(string label, System.Action action)
        {
            if (GUILayout.Button(label, GUILayout.MinHeight(34f), GUILayout.ExpandWidth(true)))
                action();
        }

        private void Stat(string label, string value)
        {
            GUILayout.BeginVertical("box", GUILayout.ExpandWidth(true));
            GUILayout.Label(label, SmallStyle());
            GUILayout.Label(value, SectionStyle());
            GUILayout.EndVertical();
        }

        private GUIStyle TitleStyle()
        {
            return new GUIStyle(GUI.skin.label)
            {
                fontSize = Screen.width < 700 ? 22 : 30,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                normal = { textColor = new Color(0.88f, 0.58f, 0.24f) }
            };
        }

        private GUIStyle SectionStyle()
        {
            return new GUIStyle(GUI.skin.label)
            {
                fontSize = Screen.width < 700 ? 15 : 18,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                normal = { textColor = new Color(0.88f, 0.58f, 0.24f) }
            };
        }

        private GUIStyle WrapStyle()
        {
            return new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                fontSize = Screen.width < 700 ? 13 : 15,
                normal = { textColor = new Color(0.86f, 0.85f, 0.82f) }
            };
        }

        private GUIStyle SmallStyle()
        {
            return new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                fontSize = Screen.width < 700 ? 11 : 13,
                normal = { textColor = new Color(0.61f, 0.60f, 0.58f) }
            };
        }
    }
}