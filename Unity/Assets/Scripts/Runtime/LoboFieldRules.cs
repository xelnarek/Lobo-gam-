using System;

namespace Lobo.UnityRuntime
{
    public enum LoboFieldEvidenceState { Lost, Locked, NoActions, Ready, Collected }

    // Only public clue state is used here. The solution and scoring remain on the server.
    public static class LoboFieldRules
    {
        public const int PageSize = 6;

        public static bool CanEnter(string mode, bool hasCase, bool busy, bool privateRole,
            bool ballot, bool intro, bool failed)
            => mode == "solo_noir" && hasCase && !busy && !privateRole && !ballot && !intro && !failed;

        public static LoboFieldEvidenceState StateOf(string id, bool burned, int unlockRound,
            int round, bool revealed, bool burnedByPlayer, int actions)
        {
            if (string.IsNullOrEmpty(id) || burned || burnedByPlayer) return LoboFieldEvidenceState.Lost;
            if (round < Math.Max(1, unlockRound)) return LoboFieldEvidenceState.Locked;
            if (revealed) return LoboFieldEvidenceState.Collected;
            return LoboClientRules.CanSpendActions(actions, 1) ? LoboFieldEvidenceState.Ready : LoboFieldEvidenceState.NoActions;
        }

        public static int PageCount(int items) => Math.Max(1, Math.Max(0, items) / PageSize + (Math.Max(0, items) % PageSize == 0 ? 0 : 1));
        public static int ClampPage(int page, int count) => Math.Max(0, Math.Min(page, PageCount(count) - 1));
        public static int Cost(LoboFieldEvidenceState state) => state == LoboFieldEvidenceState.Ready ? 1 :
            state == LoboFieldEvidenceState.Collected ? 0 : -1;

        // Dispatch jokes are cosmetic, never represented as evidence or hints.
        public static string DispatchLine(LoboFieldEvidenceState state)
        {
            switch (state)
            {
                case LoboFieldEvidenceState.Ready: return "Centrala: rzeczywistość bywa nieuporządkowana. Papier musi być.";
                case LoboFieldEvidenceState.Collected: return "Centrala: dowód przyjęty. Segregator ma dziś więcej życia niż nasz ekspres.";
                case LoboFieldEvidenceState.Locked: return "Centrala: cierpliwości. Biurokracja ma własną strefę czasową.";
                case LoboFieldEvidenceState.NoActions: return "Centrala: budżet czynności uciekł szybciej niż urlop.";
                default: return "Centrala: materiał niedostępny. Nawet pieczątka go nie wskrzesi.";
            }
        }
    }
}
