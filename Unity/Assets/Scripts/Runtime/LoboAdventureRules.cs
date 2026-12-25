using System;

namespace Lobo.UnityRuntime
{
    [Serializable]
    public sealed class LoboAdventureProgress
    {
        public int version = 1;
        public bool entryOpened;
        public bool fuseCollected;
        public bool powerRestored;
        public bool maintenanceLogCollected;
        public bool cassetteCollected;
        public bool radioTuned;
        public bool archiveOpened;
        public bool completed;
        public float playerX;
        public float playerY;
        public float playerZ = -12f;
        public float playerYaw;
    }

    /// <summary>
    /// Deterministic progression rules for the standalone 3D adventure chapter.
    /// This state is local to the chapter and never changes the existing case score,
    /// sealed answers, Firebase rooms or the original investigation save.
    /// </summary>
    public static class LoboAdventureRules
    {
        public const string SaveKey = "lobo.adventure.v1";
        public const float RequiredFrequency = 98.4f;
        public const float FrequencyTolerance = 0.06f;

        public static bool Collect(LoboAdventureProgress progress, string clueId)
        {
            if (progress == null || string.IsNullOrEmpty(clueId)) return false;
            switch (clueId)
            {
                case "fuse":
                    if (progress.fuseCollected) return false;
                    progress.fuseCollected = true;
                    return true;
                case "maintenance-log":
                    if (progress.maintenanceLogCollected) return false;
                    progress.maintenanceLogCollected = true;
                    return true;
                case "cassette":
                    if (progress.cassetteCollected) return false;
                    progress.cassetteCollected = true;
                    return true;
                default:
                    return false;
            }
        }

        public static bool RestorePower(LoboAdventureProgress progress)
        {
            if (progress == null || !progress.fuseCollected || progress.powerRestored)
                return false;
            progress.powerRestored = true;
            return true;
        }

        public static bool CanTuneRadio(LoboAdventureProgress progress)
        {
            return progress != null && progress.powerRestored &&
                progress.maintenanceLogCollected && progress.cassetteCollected &&
                !progress.radioTuned && !progress.completed;
        }

        public static bool TuneRadio(LoboAdventureProgress progress, float frequency)
        {
            if (!CanTuneRadio(progress) || float.IsNaN(frequency) || float.IsInfinity(frequency))
                return false;
            if (Math.Abs(frequency - RequiredFrequency) > FrequencyTolerance) return false;
            progress.radioTuned = true;
            return true;
        }

        public static bool OpenArchive(LoboAdventureProgress progress)
        {
            if (progress == null || !progress.radioTuned || progress.archiveOpened ||
                progress.completed) return false;
            progress.archiveOpened = true;
            return true;
        }

        public static bool Complete(LoboAdventureProgress progress)
        {
            if (progress == null || !progress.archiveOpened || progress.completed) return false;
            progress.completed = true;
            return true;
        }

        public static int ClueCount(LoboAdventureProgress progress)
        {
            if (progress == null) return 0;
            int count = 0;
            if (progress.fuseCollected) count++;
            if (progress.maintenanceLogCollected) count++;
            if (progress.cassetteCollected) count++;
            return count;
        }

        public static string Objective(LoboAdventureProgress progress)
        {
            if (progress == null) return "Rozpocznij nocną zmianę.";
            if (progress.completed) return "Sprawa zamknięta. Archiwum odzyskane.";
            if (!progress.entryOpened) return "Otwórz drzwi stacji i wejdź do środka z Kluską.";
            if (!progress.fuseCollected) return "Znajdź bezpiecznik w pomieszczeniu ochrony.";
            if (!progress.powerRestored) return "Włóż bezpiecznik do rozdzielni i przywróć zasilanie.";
            if (!progress.maintenanceLogCollected) return "Odszukaj dziennik konserwatora.";
            if (!progress.cassetteCollected) return "Znajdź kasetę z ostatnim nagraniem.";
            if (!progress.radioTuned) return "Uruchom radio i ustaw częstotliwość z akt.";
            if (!progress.archiveOpened) return "Otwórz archiwum po odebraniu sygnału.";
            return "Zabezpiecz dokument z archiwum.";
        }
    }
}