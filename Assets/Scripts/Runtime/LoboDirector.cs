using System;

namespace Lobo.UnityRuntime
{
    public enum LoboMissionStep { Field, Witness, Lab, Board, Verdict, Action, Interview, Team }

    // Public guidance only: never inspects the sealed solution, changes scoring or forces a verdict.
    public static class LoboDirector
    {
        public static LoboMissionStep Next(string mode, bool finalizable, bool failed, int actions,
            int revealed, bool witnessSelected, int labComparisons, int links)
        {
            if (mode == "pass_play") return LoboMissionStep.Team;
            if (failed) return LoboMissionStep.Verdict;
            if (mode == "solo_action") return finalizable ? LoboMissionStep.Verdict : LoboMissionStep.Action;
            if (mode == "solo_interrogate") return finalizable ? LoboMissionStep.Verdict : LoboMissionStep.Interview;
            if (actions <= 0) return LoboMissionStep.Verdict;
            if (revealed <= 0) return LoboMissionStep.Field;
            if (!witnessSelected) return LoboMissionStep.Witness;
            if (labComparisons <= 0) return LoboMissionStep.Lab;
            if (links <= 0) return LoboMissionStep.Board;
            return revealed >= 2 ? LoboMissionStep.Verdict : LoboMissionStep.Field;
        }

        public static string Brief(string mode)
        {
            switch (mode)
            {
                case "solo_action": return "Decyzje pod presją: wybieraj ryzyko, kontroluj nerwy i przykrywkę.";
                case "solo_interrogate": return "Pojedynek z czasem: znajdź sprzeczność, zanim wygaśnie runda.";
                case "pass_play": return "Przekazuj urządzenie: tajne koperty, wspólne śledztwo, prywatne głosy.";
                default: return "Oglądaj dowody w terenie 3D, przesłuchuj świadków i łącz fakty.";
            }
        }

        public static string Dispatch(LoboMissionStep step)
        {
            switch (step)
            {
                case LoboMissionStep.Field: return "Centrala: najpierw tropy. Hipotezy nie podlegają zabezpieczeniu w woreczku.";
                case LoboMissionStep.Witness: return "Centrala: uprzejmość jest bezpłatna. Zaufanie już nie zawsze.";
                case LoboMissionStep.Lab: return "Centrala: sprawdzamy dowody. Nie wróżymy z ekspresu do kawy.";
                case LoboMissionStep.Board: return "Centrala: czerwona nić nie zastąpi logicznego myślenia.";
                case LoboMissionStep.Verdict: return "Centrala: pieczątka nie jest dowodem. Wybierz na podstawie faktów.";
                case LoboMissionStep.Action: return "Centrala: świetnie, znowu akcja. Nasz raport spontaniczności ma trzy załączniki.";
                case LoboMissionStep.Interview: return "Centrala: przygotuj się, zegar nie prowadzi negocjacji.";
                default: return "Centrala: koperty tajne. Nie dzielimy się nimi jak fakturą za pizzę.";
            }
        }
    }

    public static class LoboNarrationPolicy
    {
        public static bool PreparedOnly(string url, bool deterministicArchive)
        {
            if (deterministicArchive) return true;
            if (!Uri.TryCreate(url,UriKind.Absolute,out var uri)) return false;
            return uri.Host.EndsWith(".workers.dev",StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".vercel.app",StringComparison.OrdinalIgnoreCase);
        }

        public static bool CanPlay(bool audioEnabled,bool captionsOnly,bool privateRole,bool privateBallot,bool timedInterrogation)
            => audioEnabled && !captionsOnly && !privateRole && !privateBallot && !timedInterrogation;
    }
}
