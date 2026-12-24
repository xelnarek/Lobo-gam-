using System;
using System.Collections.Generic;
using System.Linq;

namespace Lobo.UnityRuntime
{
    // Shared by the real Unity player and the .NET regression suite.
    public static class LoboClientRules
    {
        public const int LocalSeatLimit = 8;
        public const int ScanLimit = 1; // matches the existing web special ability
        public const int MaxConfrontMistakes = 20;

        public static bool CanUseEvidence(string id, bool burned, int unlockRound, int currentRound,
            IEnumerable<string> revealed, IEnumerable<string> burnedIds)
        {
            return !string.IsNullOrEmpty(id) && !burned && currentRound >= Math.Max(1, unlockRound)
                && revealed.Contains(id) && !burnedIds.Contains(id);
        }

        public static bool CanRevealEvidence(string id, bool burned, int unlockRound, int currentRound,
            IEnumerable<string> burnedIds)
        {
            return !string.IsNullOrEmpty(id) && !burned && currentRound >= Math.Max(1, unlockRound)
                && !burnedIds.Contains(id);
        }

        public static bool CanRequestTwist(int used, int configuredRounds, bool failed)
            => !failed && used < Math.Max(2, Math.Min(5, configuredRounds));

        public static bool CanScan(int used, bool enabled, bool failed)
            => enabled && !failed && used < ScanLimit;

        public static int AdvanceRound(int currentRound) => Math.Max(1, Math.Min(6,currentRound + 1));

        public static float UiScale(int width, int height)
        {
            // Landscape phones must not turn into a tiny desktop UI. Pixel scale
            // is bounded for touch, with logical layout reacting independently.
            float w = Math.Max(1, width), h = Math.Max(1, height);
            float desired = h < w ? Math.Min(w / 860f, h / 420f) : Math.Min(w / 390f, h / 700f);
            return Math.Max(.8f, Math.Min(1.65f, desired));
        }

        public static bool TwoColumns(int width, float scale) => width / Math.Max(.1f, scale) >= 800f;
    }
}
