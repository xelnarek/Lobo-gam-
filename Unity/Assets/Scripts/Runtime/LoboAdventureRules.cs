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
        public bool combatInitialized;
        public int health = 100;
        public int defeatedMask;
        public bool estateInitialized;
        public bool estateSolved;
        public int estateClues;
        public int estateMistakes;
        public bool estateMotherSeen;
        public bool estateClockSeen;
        public bool estateSecretFound;
        public int neighborhoodClues;
        public bool garageUnlocked;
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

        // A HUD cap independent of renderer pixel density and large menu presets.
        public static float HudScale(float cssWidth,float cssHeight)
        {
            return Math.Max(.78f,Math.Min(1.05f,Math.Min(cssWidth/360f,cssHeight/390f)));
        }

        // A radial deadzone removes tiny unintended motion and caps diagonals.
        public static (float X,float Y) TouchVector(float x,float y,float radius)
        {
            if(radius<=0 || float.IsNaN(x)||float.IsNaN(y)||float.IsInfinity(x)||float.IsInfinity(y))return (0,0);
            x/=radius;y/=radius;
            float length=(float)Math.Sqrt(x*x+y*y);
            if(length<=.12f)return (0,0);
            float strength=Math.Min(1f,(length-.12f)/.88f);
            return (x/length*strength,-y/length*strength);
        }

        public static bool WantsDirectAdventure(string url)
        {
            if(!Uri.TryCreate(url,UriKind.Absolute,out var uri))return false;
            foreach(string item in uri.Query.TrimStart('?').Split('&'))
            {
                string[] part=item.Split(new[]{'='},2);
                if(part.Length==2 && string.Equals(part[0],"mode",StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(part[1],"adventure",StringComparison.OrdinalIgnoreCase))return true;
            }
            return false;
        }

        public const string EstateMotherLine="Asia? Piotruś wyszedł tylko po chleb. Jak on mówi „zaraz”, to trzeba doliczyć korektę kalendarzową.";
        public static string AdventureNarrationResource(string line)=>line==EstateMotherLine?"Narration/Adventure/tesciowa":"";
        public static bool DiscoverEstateSecret(LoboAdventureProgress progress){
            if(progress==null||progress.estateSecretFound)return false;
            progress.estateSecretFound=true;return true;
        }

        // Optional neighborhood thread. Existing chapter saves and chronology remain valid.
        public const int NeighborhoodBombel=1,NeighborhoodNeighbor=2,NeighborhoodMichal=4;
        public const int NeighborhoodAll=7;
        public static bool RecordNeighborhoodClue(LoboAdventureProgress progress,int clue)
        {
            if(progress==null || !progress.estateInitialized ||
                (clue!=NeighborhoodBombel && clue!=NeighborhoodNeighbor && clue!=NeighborhoodMichal) ||
                (progress.neighborhoodClues&clue)!=0)return false;
            progress.neighborhoodClues|=clue;return true;
        }

        public static bool UnlockGarage(LoboAdventureProgress progress,int choice)
        {
            if(progress==null || progress.garageUnlocked ||
                (progress.neighborhoodClues&NeighborhoodAll)!=NeighborhoodAll || choice!=0)return false;
            progress.garageUnlocked=true;return true;
        }

        public const int EstateList=1, EstateHalina=2, EstateReceipt=4, EstateWatchman=8, EstateScent=16;
        public const int AllEstateClues=31;

        public static void InitializeEstate(LoboAdventureProgress progress,bool resumeOld)
        {
            if(progress==null || progress.estateInitialized)return;
            progress.estateInitialized=true;
            progress.estateSolved=resumeOld;
            if(resumeOld)progress.estateClues=AllEstateClues;
            else {progress.playerX=0;progress.playerZ=-33.3f;progress.playerYaw=0;}
        }

        public static bool RecordEstateClue(LoboAdventureProgress progress,int clue)
        {
            if(progress==null || !progress.estateInitialized || progress.estateSolved ||
               (clue!=EstateList && clue!=EstateHalina && clue!=EstateReceipt && clue!=EstateWatchman && clue!=EstateScent))return false;
            if((progress.estateClues&clue)!=0)return false;
            progress.estateClues|=clue;return true;
        }

        public static bool SolveEstate(LoboAdventureProgress progress,int choice)
        {
            if(progress==null || !progress.estateInitialized || progress.estateSolved || (progress.estateClues&AllEstateClues)!=AllEstateClues)return false;
            if(choice!=0){progress.estateMistakes++;return false;}
            progress.estateSolved=true;return true;
        }

        // A journal records discovered facts only. It never leaks the solution
        // or awards a clue simply for opening the page.
        public static string[] JournalEntries(LoboAdventureProgress progress)
        {
            var entries=new System.Collections.Generic.List<string>();
            if(progress==null)return entries.ToArray();
            if((progress.estateClues&EstateList)!=0)entries.Add("Lista Piotra: chleb, mleko, ogórki. Ładowarka została w domu.");
            if((progress.estateClues&EstateHalina)!=0)entries.Add("Halina: 19:08, Piotr szedł od sklepu z torbą i rozmawiał przez telefon.");
            if((progress.estateClues&EstateReceipt)!=0)entries.Add("Paragon: 19:04, wyszedł bocznym przejściem. Telefon jeszcze działał.");
            if((progress.estateClues&EstateWatchman)!=0)entries.Add("Monitoring: 19:15 na nagraniu. Wiesiek przyznał, że zegar spieszy pięć minut.");
            if((progress.estateClues&EstateScent)!=0)entries.Add("Kluska rozpoznała szal Piotra; trop prowadzi do bramy stacji.");
            if(progress.estateMotherSeen)entries.Add("Teściowa: Piotruś pojawił się przy placu ok. 19:10.");
            if(progress.estateClockSeen)entries.Add("Zegar przy huśtawce: 19:10. Niezależne potwierdzenie godziny.");
            if(progress.estateSecretFound)entries.Add("Sekret osiedla: Paragon 0000 — zakup: 1 godzina czasu. Wydano: 0 minut. Odbiór w administracji.");
            if((progress.neighborhoodClues&NeighborhoodBombel)!=0)entries.Add("Bombel: pierwsza część numeru to 05; Piotr skierował się do garażu Michała.");
            if((progress.neighborhoodClues&NeighborhoodNeighbor)!=0)entries.Add("Sąsiad: zegar na skrzynce przy garażu pokazywał 17. Druga część numeru: 17.");
            if((progress.neighborhoodClues&NeighborhoodMichal)!=0)entries.Add("Michał: zamek skrzynki ma cztery cyfry, najpierw numer górki, potem minuty z zegara.");
            if(progress.garageUnlocked)entries.Add("Garaż Michała: Piotr zostawił potwierdzenie odbioru zagubionej godziny w administracji. Kierunek: stacja nadawcza.");
            if(progress.estateSolved)entries.Add("Kolejność ustalona. Brama do stacji jest otwarta.");
            if(progress.fuseCollected)entries.Add("Stacja: zabezpieczono bezpiecznik.");
            if(progress.maintenanceLogCollected)entries.Add("Dziennik konserwatora: częstotliwość kontrolna 98,4 MHz, sygnał 02:17.");
            if(progress.cassetteCollected)entries.Add("Kaseta: trzy krótkie impulsy na końcu nagrania.");
            if(progress.radioTuned)entries.Add("Nadajnik zsynchronizowany.");
            return entries.ToArray();
        }

        public static string EstateObjective(LoboAdventureProgress progress)
        {
            if(progress==null || !progress.estateInitialized || progress.estateSolved)return "";
            if((progress.estateClues&EstateList)==0)return "Zbierz listę zakupów Piotra przy klatce.";
            if((progress.estateClues&EstateHalina)==0)return "Porozmawiaj z panią Haliną przy ławce.";
            if((progress.estateClues&EstateReceipt)==0)return "Zapytaj sprzedawczynię o paragon Piotra.";
            if((progress.estateClues&EstateWatchman)==0)return "Porównaj zapis monitoringu z dozorcą.";
            if((progress.estateClues&EstateScent)==0)return "Podejdź z Kluską do zgubionego szalika.";
            return "Na tablicy ogłoszeń uporządkuj godziny i wybierz następny trop.";
        }

        public const int MaxHealth = 100;
        public const int AllThreats = 3;

        public static void InitializeCombat(LoboAdventureProgress progress)
        {
            if (progress == null || progress.combatInitialized) return;
            progress.combatInitialized = true;
            progress.health = MaxHealth;
            if (progress.archiveOpened || progress.completed) progress.defeatedMask = AllThreats;
        }

        public static bool CombatCleared(LoboAdventureProgress progress)
            => progress != null && (!progress.combatInitialized || (progress.defeatedMask & AllThreats) == AllThreats);

        public static int EnemyHealth(int index) => index == 0 ? 2 : 3;

        public static bool MarkDefeated(LoboAdventureProgress progress, int index)
        {
            if (progress == null || index < 0 || index > 1 || (progress.defeatedMask & (1 << index)) != 0) return false;
            progress.defeatedMask |= 1 << index;
            return true;
        }

        public static int ApplyDamage(LoboAdventureProgress progress, int damage, bool dodging)
        {
            if (progress == null) return 0;
            if (!dodging && damage > 0) progress.health = Math.Max(0, Math.Min(MaxHealth, progress.health) - damage);
            return progress.health;
        }

        public static void RecoverCheckpoint(LoboAdventureProgress progress)
        {
            if (progress == null) return;
            progress.health = MaxHealth;
            progress.playerX = 0;
            progress.playerY = 0;
            progress.playerZ = -12f;
            progress.playerYaw = 0;
        }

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
            if (progress == null || !progress.radioTuned || !CombatCleared(progress) || progress.archiveOpened ||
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
            string estate=EstateObjective(progress);if(!string.IsNullOrEmpty(estate))return estate;
            if (!progress.entryOpened) return "Otwórz drzwi stacji i wejdź do środka z Kluską.";
            if (!progress.fuseCollected) return "Znajdź bezpiecznik w pomieszczeniu ochrony.";
            if (!progress.powerRestored) return "Włóż bezpiecznik do rozdzielni i przywróć zasilanie.";
            if (!progress.maintenanceLogCollected) return "Odszukaj dziennik konserwatora.";
            if (!progress.cassetteCollected) return "Znajdź kasetę z ostatnim nagraniem.";
            if (!progress.radioTuned) return "Uruchom radio i ustaw częstotliwość z akt.";
            if (!CombatCleared(progress)) return "Odeprzyj oba Cienie stacji, aby odblokować archiwum.";
            if (!progress.archiveOpened) return "Otwórz archiwum po odebraniu sygnału.";
            return "Zabezpiecz dokument z archiwum.";
        }
    }
}