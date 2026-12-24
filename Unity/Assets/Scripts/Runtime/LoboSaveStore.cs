using System;
using System.Collections.Generic;
using System.Linq;

namespace Lobo.UnityRuntime
{
    [Serializable]
    public sealed class LoboSaveThreadRecord
    {
        public string id = "";
        public string suspectId = "";
        public string suspectName = "";
        public string evidenceId = "";
        public string evidenceTitle = "";
        public string foundAt = "";
        public int createdRound = 1;
    }

    [Serializable]
    public sealed class LoboSaveWitnessRecord
    {
        public string suspectId = "";
        public int stress = 18;
        public int questionsAsked;
        public int hits;
        public int misses;
        public string lastServerState = "";
    }

    // Versioned offline case snapshot. Never stores Firebase ID tokens or revealed secret roles.
    [Serializable]
    public sealed class LoboSaveState
    {
        public int schemaVersion = LoboSaveStore.CurrentSchemaVersion;
        public string savedAtIso = "";
        public string caseJson = "";
        public string caseId = "";
        public string caseTitle = "";
        public string mode = "solo_noir";
        public string theme = "prl";
        public string narrator = "noir";
        public string customTheme = "";
        public int round = 1;
        public int actionsRemaining = LoboClientRules.StartingActionBudget;
        public int actionsSpent;
        public int heat = 22;
        public int nerves = 20;
        public int suspicion = 20;
        public int score;
        public int confrontBonus;
        public int confrontMistakes;
        public int twistsUsed;
        public int scansUsed;
        public int sabotageUsed;
        public int timePenaltySeconds;
        public int actionSceneIndex;
        public int interrogationRoundIndex;
        public int dispatchAct = 1;
        public string dispatchSummary = "";
        public string dispatchPressLine = "";
        public string selectedSuspectId = "";
        public string selectedEvidenceId = "";
        public string selectedMethod = "";
        public string selectedMotive = "";
        public string notebook = "";
        public int fileTab;
        public string[] revealedEvidence = Array.Empty<string>();
        public string[] burnedEvidence = Array.Empty<string>();
        public string[] actionNotes = Array.Empty<string>();
        public string[] previousQuestions = Array.Empty<string>();
        public string[] testedEvidencePairs = Array.Empty<string>();
        public int[] interrogationChoices = Array.Empty<int>();
        public LoboSaveThreadRecord[] threads = Array.Empty<LoboSaveThreadRecord>();
        public LoboSaveWitnessRecord[] witnesses = Array.Empty<LoboSaveWitnessRecord>();
        public string[] seatNames = Array.Empty<string>();
        public int voteTimerSeconds;
        public int checksum = 0;
    }

    public static class LoboSaveStore
    {
        public const int CurrentSchemaVersion = 1;
        public const string PrefsKey = "lobo.active_save.v1";

        public static int ComputeChecksum(LoboSaveState state)
        {
            if (state == null) return 0;
            unchecked
            {
                string payload = string.Join("|", new[]
                {
                    state.schemaVersion.ToString(),
                    state.caseId ?? "",
                    state.caseTitle ?? "",
                    state.mode ?? "",
                    state.theme ?? "",
                    state.round.ToString(),
                    state.actionsRemaining.ToString(),
                    state.actionsSpent.ToString(),
                    state.heat.ToString(),
                    state.score.ToString(),
                    state.dispatchAct.ToString(),
                    (state.revealedEvidence?.Length ?? 0).ToString(),
                    (state.threads?.Length ?? 0).ToString()
                });
                int hash = 17;
                foreach (char ch in payload) hash = hash * 31 + ch;
                return Math.Abs(hash == int.MinValue ? 19 : hash);
            }
        }

        public static void PrepareForSave(LoboSaveState state)
        {
            if (state == null) return;
            state.schemaVersion = CurrentSchemaVersion;
            state.caseTitle = (state.caseTitle ?? "").Trim();
            state.notebook = state.notebook ?? "";
            if (state.notebook.Length > 1200) state.notebook = state.notebook.Substring(0, 1200);
            state.round = Math.Max(1, Math.Min(6, state.round));
            state.actionsRemaining = Math.Max(0, Math.Min(LoboClientRules.StartingActionBudget, state.actionsRemaining));
            state.actionsSpent = Math.Max(0, Math.Min(LoboClientRules.StartingActionBudget, state.actionsSpent));
            state.heat = Math.Max(0, Math.Min(100, state.heat));
            state.nerves = Math.Max(0, Math.Min(100, state.nerves));
            state.suspicion = Math.Max(0, Math.Min(100, state.suspicion));
            state.score = Math.Max(0, Math.Min(1000, state.score));
            state.dispatchAct = Math.Max(1, Math.Min(3, state.dispatchAct));
            state.fileTab = Math.Max(0, Math.Min(4, state.fileTab));
            state.revealedEvidence = (state.revealedEvidence ?? Array.Empty<string>()).Where(s => !string.IsNullOrEmpty(s)).Distinct().Take(32).ToArray();
            state.burnedEvidence = (state.burnedEvidence ?? Array.Empty<string>()).Where(s => !string.IsNullOrEmpty(s)).Distinct().Take(32).ToArray();
            state.actionNotes = (state.actionNotes ?? Array.Empty<string>()).Where(s => !string.IsNullOrEmpty(s)).Take(24).ToArray();
            state.previousQuestions = (state.previousQuestions ?? Array.Empty<string>()).Where(s => !string.IsNullOrEmpty(s)).Take(8).ToArray();
            state.threads = (state.threads ?? Array.Empty<LoboSaveThreadRecord>()).Where(t => t != null && !string.IsNullOrEmpty(t.suspectId) && !string.IsNullOrEmpty(t.evidenceId)).Take(24).ToArray();
            state.witnesses = (state.witnesses ?? Array.Empty<LoboSaveWitnessRecord>()).Where(w => w != null && !string.IsNullOrEmpty(w.suspectId)).Take(16).ToArray();
            state.seatNames = (state.seatNames ?? Array.Empty<string>()).Where(n => !string.IsNullOrWhiteSpace(n)).Take(LoboClientRules.LocalSeatLimit).ToArray();
            state.checksum = ComputeChecksum(state);
        }

        public static bool CanResume(LoboSaveState state)
        {
            if (state == null) return false;
            if (state.schemaVersion != CurrentSchemaVersion) return false;
            if (string.IsNullOrWhiteSpace(state.caseJson) || string.IsNullOrWhiteSpace(state.caseTitle)) return false;
            if (state.mode == "pass_play") return false; // Pass & Play holds per-seat Firebase identities that must not be serialized offline.
            return state.checksum == ComputeChecksum(state);
        }

        public static string BuildSummaryLabel(LoboSaveState state)
        {
            if (!CanResume(state)) return "";
            var palette = LoboThemePalettes.Get(state.theme);
            return state.caseTitle + "  ·  Runda " + state.round + "  ·  " + palette.Label + "  ·  Napięcie " + state.heat + "%";
        }
    }
}
