using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Lobo.UnityRuntime
{
    public enum LoboWitnessMood
    {
        Calm = 0,
        Alert = 1,
        Stressed = 2,
        Defensive = 3,
        Cracked = 4
    }

    public sealed class LoboWitnessState
    {
        public string SuspectId { get; set; } = "";
        public int Stress { get; set; } = 18;
        public LoboWitnessMood Mood { get; set; } = LoboWitnessMood.Calm;
        public int QuestionsAsked { get; set; }
        public int Hits { get; set; }
        public int Misses { get; set; }
        public string LastServerState { get; set; } = "";
    }

    public sealed class LoboBoardThread
    {
        public string Id { get; set; } = "";
        public string SuspectId { get; set; } = "";
        public string SuspectName { get; set; } = "";
        public string EvidenceId { get; set; } = "";
        public string EvidenceTitle { get; set; } = "";
        public string FoundAt { get; set; } = "";
        public int CreatedRound { get; set; } = 1;
        public bool Highlighted { get; set; }
    }

    public sealed class LoboSuspectSummary
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Role { get; set; } = "";
        public string Alibi { get; set; } = "";
        public string Testimony { get; set; } = "";
    }

    public sealed class LoboEvidenceSummary
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string FoundAt { get; set; } = "";
        public string Description { get; set; } = "";
        public bool Usable { get; set; }
    }

    public sealed class LoboBoardAnalysisReport
    {
        public int TotalThreads { get; set; }
        public int CoveredSuspects { get; set; }
        public int CoveredEvidence { get; set; }
        public int TimeMatches { get; set; }
        public int PlaceMatches { get; set; }
        public int ReadinessScore { get; set; }
        public List<string> Findings { get; set; } = new List<string>();
        public string Recommendation { get; set; } = "";
    }

    public sealed class LoboDispatchChoice
    {
        public string Id { get; set; } = "";
        public string Label { get; set; } = "";
        public string Hint { get; set; } = "";
        public int HeatDelta { get; set; }
        public int NervesDelta { get; set; }
        public int SuspicionDelta { get; set; }
        public int ScoreDelta { get; set; }
        public bool RevealNextEvidence { get; set; }
        public string Stamp { get; set; } = "AKTA";
        public string Outcome { get; set; } = "";
        public string PressLine { get; set; } = "";
    }

    public sealed class LoboDispatchAct
    {
        public int ActNumber { get; set; } = 1;
        public string Title { get; set; } = "";
        public string Scene { get; set; } = "";
        public LoboDispatchChoice[] Choices { get; set; } = Array.Empty<LoboDispatchChoice>();
    }

    public sealed class LoboDispatchEpisode
    {
        public string CaseKey { get; set; } = "";
        public string ThemeId { get; set; } = "prl";
        public string StampCode { get; set; } = "02:17";
        public string LeadWitnessName { get; set; } = "";
        public string AnchorEvidenceTitle { get; set; } = "";
        public LoboDispatchAct Act1 { get; set; } = new LoboDispatchAct();
        public LoboDispatchAct Act2 { get; set; } = new LoboDispatchAct();
        public LoboDispatchAct Act3 { get; set; } = new LoboDispatchAct();
    }

    public sealed class LoboNewspaperEdition
    {
        public string Masthead { get; set; } = "";
        public string IssueLine { get; set; } = "";
        public string Headline { get; set; } = "";
        public string Deck { get; set; } = "";
        public string StampLabel { get; set; } = "";
        public string PullQuote { get; set; } = "";
        public string SideColumnTitle { get; set; } = "";
        public string SideColumnBody { get; set; } = "";
        public string StatusBadge { get; set; } = "";
    }

    public sealed class LoboSideCaseImpact
    {
        public int ScoreDelta { get; set; }
        public int HeatDelta { get; set; }
        public int SuspicionDelta { get; set; }
        public int NervesDelta { get; set; }
        public int TimePenaltyDelta { get; set; }
        public string Summary { get; set; } = "";
    }

    public sealed class LoboInterviewForecast
    {
        public int StressDelta { get; set; }
        public int RiskLevel { get; set; }
        public string Heading { get; set; } = "";
        public string Guidance { get; set; } = "";
    }


    // Optional on-device riddles have no access to the sealed investigation.
    public static class LoboCaseFiles
    {
        public sealed class File
        {
            public readonly string Title, Scene, Question, Answer, First, Second, Hint, Twist;
            public File(string title,string scene,string question,string answer,string first,string second,string hint,string twist)
            {
                Title=title; Scene=scene; Question=question; Answer=answer;
                First=first; Second=second; Hint=hint; Twist=twist;
            }
        }

#nullable enable annotations
        public static File? Find(string id)
        {
            switch(id)
            {
                case "case-prl-01": return new File(
                    "Zsyp",
                    "Na parterze słychać uderzenie trzy sekundy po wrzuceniu puszki. Z każdego piętra spada o sekundę dłużej, z pierwszego leci sekundę.",
                    "Skąd poleciała?",
                    "III piętro",
                    "II piętro",
                    "IV piętro",
                    "Policz sekundy od pierwszego piętra.",
                    "Na trzecim ktoś przykleił do klapy kopię donosu. Oryginał poszedł do przemiału.");
                case "case-classic-01": return new File(
                    "Wosk",
                    "Płynny wosk z pieczęci wpłynął między już rozdarte brzegi testamentu.",
                    "Co było pierwsze?",
                    "Rozdarcie",
                    "Pieczętowanie",
                    "Oba naraz",
                    "Co musiało istnieć, żeby wosk wpłynął w szczelinę?",
                    "Ktoś poświadczył zgodność z oryginałem w dwóch kawałkach.");
                case "case-spy-01": return new File(
                    "Skrytka",
                    "Kurier opróżnia skrzynkę co osiem minut od 21.00. O 21.09 wrzucono list.",
                    "Kiedy najwcześniej go zabierze?",
                    "21.16",
                    "21.08",
                    "21.17",
                    "Rozkład nie zaczyna się od wrzucenia listu.",
                    "W środku jest jego własny nekrolog. Z datą jutrzejszą.");
                case "case-wesele-01": return new File(
                    "Dogrywka",
                    "Na filmie orkiestra gra po torcie, ale przed bójką. Świadek wyszedł zaraz po torcie.",
                    "Co zdarzyło się jako pierwsze po jego wyjściu?",
                    "Koncert w sali",
                    "Krojenia tortu",
                    "Wniesienia tortu",
                    "Ułóż wydarzenia po kolei.",
                    "Na weselnym filmie został jego głos. Operator dograł życzenia za dopłatą.");
                case "case-biuro-01": return new File(
                    "Drugi obieg",
                    "Na rampie przyjęto sześć kartonów po osiem sztuk. Magazyn wykazał pięćdziesiąt sztuk.",
                    "Ile sztuk dopisano?",
                    "2",
                    "8",
                    "6",
                    "Policz zawartość wszystkich kartonów.",
                    "Dwie nadprogramowe sztuki dostały już numery inwentarzowe.");
                case "case-rod-01": return new File(
                    "Granica",
                    "Na planie północ jest u góry. Ślady prowadzą w prawo, a potem skręcają w lewo o kąt prosty.",
                    "W którą stronę biegnie ostatni odcinek?",
                    "Północ",
                    "Zachód",
                    "Południe",
                    "Stań twarzą na wschód.",
                    "Za płotem jest druga altana z tym samym numerem.");
                case "case-hotel-01": return new File(
                    "Minibar",
                    "Czujnik drzwi wysyła impuls przy każdej zmianie. Od zamknięcia naliczono trzy impulsy.",
                    "Jaki jest teraz stan drzwi?",
                    "Otwarte",
                    "Zamknięte",
                    "Nie da się ustalić",
                    "Każda para przywraca poprzedni stan.",
                    "W pustym minibarku chłodzi się klucz do recepcji.");
                case "case-horror-01": return new File(
                    "Echo",
                    "Echo wraca po dwóch sekundach. Głos powtórzył się po jednej, bez zmiany prędkości nagrania.",
                    "Co wykluczasz?",
                    "To samo echo",
                    "Drugi głos",
                    "Dograną ścieżkę",
                    "Porównaj odstępy.",
                    "Drugi głos bierze oddech w innym miejscu.");
                case "case-occult-01": return new File(
                    "Dzwon",
                    "Dzwon bije równo co trzy sekundy. Między pierwszym i ostatnim uderzeniem upłynęło dziewięć sekund.",
                    "Ile razy zabił?",
                    "4",
                    "3",
                    "5",
                    "Pierwszy dźwięk pada w chwili zero.",
                    "Czwarty dźwięk odryglowuje schowek pod ołtarzem.");
                case "case-scifi-01": return new File(
                    "Rezerwa",
                    "Butla mieści 18 litrów. Awaryjny układ zużywa trzy litry na minutę od 04.12.",
                    "Kiedy zabraknie tlenu?",
                    "04.18",
                    "04.15",
                    "04.21",
                    "Podziel zapas przez zużycie.",
                    "Alarm zaprogramowano na 04.19. Regulamin przewiduje minutę ciszy.");
                case "case-cyber-01": return new File(
                    "Kopia",
                    "Kopia powstaje co kwadrans od pełnej godziny. Dane znikły o 13.44.",
                    "Która kopia jest ostatnia sprzed kasowania?",
                    "13.30",
                    "13.45",
                    "13.15",
                    "Wybierz najpóźniejszy wcześniejszy zapis.",
                    "W kopii brakuje tylko listy osób uprawnionych do kasowania.");
                case "case-fantasy-01": return new File(
                    "Waga",
                    "Trzy identyczne pełne sakwy ważą razem 900 gramów. Pusta waży 40 gramów.",
                    "Ile ważą monety w jednej?",
                    "260 g",
                    "300 g",
                    "220 g",
                    "Odejmij ciężar jednej sakwy po podziale.",
                    "Skarbnik pobierał opłatę za przechowywanie powietrza.");
                case "case-custom-01": return new File(
                    "Szczelina",
                    "Pod drzwiami jest 6 mm luzu. Klucz ma 8 mm grubości, karta 1 mm, moneta 2 mm.",
                    "Co nie przejdzie płasko?",
                    "Klucz",
                    "Karta",
                    "Moneta",
                    "Porównaj grubości.",
                    "Na karcie została farba z progu.");
                case "case-prl-02": return new File(
                    "Numeracja",
                    "Talon numer 81 leży przed 83. W tej serii wydawano kolejno wszystkie numery nieparzyste.",
                    "Ilu brakuje między nimi?",
                    "0",
                    "1",
                    "2",
                    "Sprawdź parzystość.",
                    "Zgłoszenie zaginięcia numeru 82 podpisał nieistniejący wydział.");
                case "case-hotel-02": return new File(
                    "Rachunek",
                    "Dwa noclegi po 90 zł i pranie za 15 zł. Karta obciążona na 215 zł.",
                    "Ile dopisano?",
                    "20 zł",
                    "15 zł",
                    "35 zł",
                    "Zsumuj prawidłowe pozycje.",
                    "Dopłata figuruje jako opłata za dyskrecję.");
                case "case-horror-02": return new File(
                    "Audyt",
                    "Na wyschniętej farbie leży sadza, na sadzy odcisk rękawicy.",
                    "Który ślad powstał ostatni?",
                    "Odcisk",
                    "Sadza",
                    "Farba",
                    "Czytaj warstwy od dołu.",
                    "Na mankiecie odbił się numer komisji przeciwpożarowej.");
                case "case-classic-02": return new File(
                    "Punktualność",
                    "Zegar spieszy się stale o siedem minut. W chwili toastu pokazywał północ.",
                    "Która była naprawdę?",
                    "23.53",
                    "00.07",
                    "23.57",
                    "Cofnij wskazówki.",
                    "Lokaj wpisał toast do księgi już pod nową datą.");
                case "case-spy-02": return new File(
                    "Bagaż",
                    "Teczka ważyła 1240 g. Wyjęto dyskietkę 20 g i włożono atrapę 35 g.",
                    "Ile waży teraz?",
                    "1255 g",
                    "1225 g",
                    "1295 g",
                    "Najpierw odejmij oryginał.",
                    "Atrapa mieści drugi spis agentów. Tym razem alfabetyczny.");
                case "case-wesele-02": return new File(
                    "Album",
                    "Zdjęcia są numerowane bez przerw. Między klatką 18 a 23 wyrwano wszystkie odbitki.",
                    "Ile zniknęło?",
                    "4",
                    "5",
                    "6",
                    "Nie licz zachowanych brzegów.",
                    "Wyrwane klatki ktoś dołączył do pozwu rozwodowego.");
                case "case-biuro-02": return new File(
                    "Duplikaty",
                    "W dwóch rejestrach jest 12 i 9 nazwisk. Cztery nazwiska występują w obu, w każdym tylko raz.",
                    "Ile różnych nazwisk zapisano?",
                    "17",
                    "21",
                    "13",
                    "Część wspólną odejmij raz.",
                    "Powtarza się cały zarząd, łącznie z nieżyjącym prezesem.");
                case "case-rod-02": return new File(
                    "Kworum",
                    "Do uchwały potrzeba więcej niż połowy z 14 działkowców. Przyszło siedmiu.",
                    "Ilu brakuje do kworum?",
                    "1",
                    "0",
                    "2",
                    "Połowa to za mało.",
                    "Ósmy podpis należy do psa prezesa. Składki ma opłacone.");
                case "case-occult-02": return new File(
                    "Knot",
                    "Świeca skraca się o dwa centymetry na godzinę. Z osiemnastu zostało dwanaście.",
                    "Jak długo płonęła?",
                    "3 godziny",
                    "6 godzin",
                    "9 godzin",
                    "Policz ubytek.",
                    "Wosk zastygł na stronie z instrukcją gaszenia.");
                case "case-scifi-02": return new File(
                    "Odwilż",
                    "Temperatura rośnie równo o dwa stopnie na minutę od minus ośmiu.",
                    "Kiedy osiągnie zero?",
                    "Po 4 min",
                    "Po 8 min",
                    "Po 2 min",
                    "Policz odległość od zera.",
                    "Termometr w raporcie pokazuje lato na Ziemi.");
                case "case-cyber-02": return new File(
                    "Puls",
                    "Dioda miga co pięć sekund od 00.00. W sekundzie dwunastej przerwano zasilanie.",
                    "Kiedy był ostatni błysk?",
                    "10 s",
                    "12 s",
                    "5 s",
                    "Znajdź ostatnią wielokrotność pięciu.",
                    "W odbiciu widać drugą diodę. Deck miał bliźniaka.");
                case "case-fantasy-02": return new File(
                    "Cło",
                    "Straż zabiera jedną monetę z każdej pełnej dziesiątki. W sakwie było 39 monet.",
                    "Ile zostało?",
                    "36",
                    "35",
                    "30",
                    "Nie zaokrąglaj w górę.",
                    "Czwartą monetę strażnik nazwał podatkiem od zaokrągleń.");
                case "case-prl-03": return new File(
                    "Tablica",
                    "Świadek odczytał w lustrze kolejność cyfr jako 381. Kształty cyfr już rozpoznał.",
                    "Jaka była rzeczywista kolejność?",
                    "183",
                    "831",
                    "318",
                    "Odwróć kolejność, bez zamiany cyfr.",
                    "Taki sam numer ma służbowa skrytka dyżurnego.");
                case "case-hotel-03": return new File(
                    "Piętro",
                    "Winda ruszyła z czwartego, zjechała trzy piętra i wjechała dwa.",
                    "Gdzie się zatrzymała?",
                    "Na trzecim",
                    "Na piątym",
                    "Na drugim",
                    "Śledź kierunek jazdy.",
                    "Na trzecim nie ma pokojów. Jest warsztat ślusarza.");
                case "case-spy-03": return new File(
                    "Nasłuch",
                    "Sygnał to krótki, długi, długi, powtarzane bez przerw od pierwszego impulsu.",
                    "Jaki jest siódmy impuls?",
                    "Krótki",
                    "Długi",
                    "Cisza",
                    "Odetnij dwa pełne cykle.",
                    "Na krótkim impulsie w tle słychać dzwonek do drzwi.");
                case "case-cyber-03": return new File(
                    "Neon",
                    "Film zapętlono co 12 sekund od początku minuty.",
                    "Ile pełnych powtórek mieści minuta?",
                    "5",
                    "4",
                    "6",
                    "Podziel 60 przez długość pętli.",
                    "Ten sam przechodzień pięć razy gubi ten sam portfel.");
                case "case-scifi-03": return new File(
                    "Próżnia",
                    "Drzwi otwarto o 11.59 i 59 sekund. Zamknięto po dwóch sekundach.",
                    "Co pokaże zegar?",
                    "12.00.01",
                    "12.00.02",
                    "11.59.57",
                    "Przekrocz granicę minuty.",
                    "System rozliczył otwarcie na dwie różne zmiany.");
                case "case-classic-03": return new File(
                    "Nakład",
                    "Prasa drukuje 30 stron na minutę. Po czterech minutach wyrzucono 15 wadliwych stron.",
                    "Ile dobrych zostało?",
                    "105",
                    "120",
                    "115",
                    "Odejmij odrzuty od całego nakładu.",
                    "Wszystkie odrzuty zawierają to samo sprostowanie.");
                case "case-custom-02": return new File(
                    "Mgła",
                    "Latarnia daje jeden błysk na minutę. Awaria zaczęła się tuż przed błyskiem o 22.00 i skończyła tuż przed 22.12.",
                    "Ile błysków zabrakło?",
                    "12",
                    "11",
                    "13",
                    "Ostatni brak to 22.11.",
                    "Ktoś sprzedał kapitanowi mapę nieczynnych latarni.");
                case "case-custom-03": return new File(
                    "Peron",
                    "Pociąg stał od 19.03.20 do 19.04.20. Kelner potrzebuje 45 sekund w jedną stronę.",
                    "Czy zdąży tam i z powrotem?",
                    "Zabraknie 30 s",
                    "Zdąży w sam raz",
                    "Zostanie 15 s",
                    "Policz obie drogi.",
                    "Paragon wystawiono w wagonie. Kelner już w nim był.");
                case "case-occult-03": return new File(
                    "Orbita",
                    "Wskazówka rusza z północy o ćwierć obrotu zgodnie z ruchem zegara, potem o pół obrotu wstecz.",
                    "Gdzie wskazuje?",
                    "Zachód",
                    "Wschód",
                    "Południe",
                    "Zacznij od godziny dwunastej.",
                    "Na zachodniej ścianie pojawia się cień brakującego dysku.");
                case "case-occult-04": return new File(
                    "Odbitka",
                    "Jedno lustrzane odbicie zmienia kolejność liter. Matryca ma kolejność AMOR.",
                    "Co odczytasz na odbitce po odwróceniu kolejności?",
                    "ROMA",
                    "MORA",
                    "AROM",
                    "Czytaj od końca.",
                    "Rzym pojawia się na mapie nieba jako miejsce odbioru.");
                case "case-fantasy-04": return new File(
                    "Miarka",
                    "Aptekarz odlał połowę z 24 kropli, potem połowę reszty.",
                    "Ile zostało?",
                    "6",
                    "12",
                    "0",
                    "Drugi raz dzielisz mniejszą porcję.",
                    "Na etykiecie dopisano dawkę dla spadkobiercy.");
                case "case-biuro-04": return new File(
                    "Protokół",
                    "Komisja zebrała się po głosowaniu, a protokół napisano przed głosowaniem.",
                    "Co zdarzyło się najpierw?",
                    "Spisanie protokołu",
                    "Głosowanie",
                    "Posiedzenie",
                    "Ustaw głosowanie w środku.",
                    "Protokół jednogłośnie stwierdza spontaniczność obrad.");
                default: return null;
            }
        }
    }

#nullable restore annotations
    // Pure C# narrative, witness-psychology, board-analysis and finale-press engine.
    // Contains zero answer keys and never reads server solutions.
    public static class LoboStoryEngine
    {
        private static readonly Regex TimePattern = new Regex(@"\b([01]?\d|2[0-3]):[0-5]\d\b", RegexOptions.Compiled);
        private static readonly HashSet<string> StopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "oraz", "przez", "przed", "gdzie", "kiedy", "tylko", "który", "która", "które",
            "podczas", "między", "obok", "jako", "jego", "jej", "sobie", "tego", "tamtej",
            "wszyscy", "nikt", "nie ma", "była", "było", "był", "jest", "są", "tutaj"
        };

        public static LoboSideCaseImpact EvaluateSideCase(bool solved)
        {
            return solved
                ? new LoboSideCaseImpact
                {
                    ScoreDelta = 35,
                    HeatDelta = -6,
                    SuspicionDelta = -4,
                    NervesDelta = -5,
                    Summary = "Premia: +35 pkt, presja spada. Dodatkowy trop realnie wzmacnia sprawę."
                }
                : new LoboSideCaseImpact
                {
                    ScoreDelta = -12,
                    HeatDelta = 12,
                    SuspicionDelta = 9,
                    NervesDelta = 8,
                    TimePenaltyDelta = 15,
                    Summary = "Koszt błędu: -12 pkt, +12 presji, +9 podejrzeń i 15 s straty."
                };
        }

        public static LoboInterviewForecast ForecastApproach(
            LoboWitnessState state,
            string approach,
            bool hasCorroboratingEvidence)
        {
            string tactic = (approach ?? "calm").Trim().ToLowerInvariant();
            LoboWitnessMood mood = state == null ? LoboWitnessMood.Calm : state.Mood;
            if (tactic == "pressure")
            {
                bool closingOff = mood == LoboWitnessMood.Defensive || mood == LoboWitnessMood.Cracked;
                return new LoboInterviewForecast
                {
                    StressDelta = hasCorroboratingEvidence ? 15 : 21,
                    RiskLevel = closingOff ? 3 : (hasCorroboratingEvidence ? 1 : 2),
                    Heading = closingOff ? "Wysokie ryzyko zerwania rozmowy" : "Presja — szybki efekt, realny koszt",
                    Guidance = closingOff
                        ? "Świadek jest już w defensywie. Bez mocnego potwierdzenia możesz zamknąć sobie drogę do dalszych zeznań."
                        : hasCorroboratingEvidence
                            ? "Masz punkt zaczepienia. Presja może przyspieszyć reakcję, ale podniesie napięcie."
                            : "Nie masz potwierdzenia na tablicy. Presja może dać odpowiedź, ale łatwo spalić zaufanie."
                };
            }
            if (tactic == "bluff")
            {
                return new LoboInterviewForecast
                {
                    StressDelta = 13,
                    RiskLevel = hasCorroboratingEvidence ? 1 : 3,
                    Heading = hasCorroboratingEvidence ? "Blef podparty materiałem" : "Blef bez pokrycia",
                    Guidance = hasCorroboratingEvidence
                        ? "Masz trop, który może uwiarygodnić blef. Nie przesadzaj z pewnością."
                        : "Brak potwierdzenia. Jeśli świadek sprawdzi szczegóły, stracisz wiarygodność."
                };
            }
            return new LoboInterviewForecast
            {
                StressDelta = 4,
                RiskLevel = mood == LoboWitnessMood.Defensive ? 0 : 1,
                Heading = "Spokojna rozmowa — niskie ryzyko",
                Guidance = mood == LoboWitnessMood.Defensive
                    ? "Daj świadkowi przestrzeń. To najlepsza droga do odbudowania kontaktu."
                    : "Wolniejsza metoda. Dobra do doprecyzowania godzin, miejsc i szczegółów."
            };
        }

        public static LoboWitnessState CreateWitnessState(string suspectId, int seedOffset = 0)
        {
            int baseStress = 14 + Math.Abs(seedOffset % 16);
            return new LoboWitnessState
            {
                SuspectId = suspectId ?? "",
                Stress = baseStress,
                Mood = ComputeMood(baseStress, 0, 0, "")
            };
        }

        public static LoboWitnessMood ComputeMood(int stress, int hits, int misses, string serverState)
        {
            string s = (serverState ?? "").ToLowerInvariant();
            if (s.Contains("crack") || s.Contains("broken") || s.Contains("pęk") || hits >= 2 || stress >= 86)
                return LoboWitnessMood.Cracked;
            if (s.Contains("defens") || s.Contains("hostil") || s.Contains("wrog") || (misses >= 1 && stress >= 55))
                return LoboWitnessMood.Defensive;
            if (s.Contains("nerv") || s.Contains("stress") || s.Contains("zest") || stress >= 60)
                return LoboWitnessMood.Stressed;
            if (s.Contains("guard") || s.Contains("alert") || s.Contains("czuj") || stress >= 38)
                return LoboWitnessMood.Alert;
            return LoboWitnessMood.Calm;
        }

        public static void ApplyApproach(LoboWitnessState state, string approach)
        {
            if (state == null) return;
            state.QuestionsAsked++;
            string mode = (approach ?? "calm").ToLowerInvariant();
            if (mode == "pressure") state.Stress += 19;
            else if (mode == "bluff") state.Stress += 13;
            else state.Stress += 4;
            state.Stress = Math.Max(0, Math.Min(100, state.Stress));
            state.Mood = ComputeMood(state.Stress, state.Hits, state.Misses, state.LastServerState);
        }

        public static void ApplyConfrontation(LoboWitnessState state, string outcome, string serverState)
        {
            if (state == null) return;
            if (!string.IsNullOrWhiteSpace(serverState)) state.LastServerState = serverState.Trim();
            if (string.Equals(outcome, "hit", StringComparison.OrdinalIgnoreCase))
            {
                state.Hits++;
                state.Stress += 28;
            }
            else if (string.Equals(outcome, "miss", StringComparison.OrdinalIgnoreCase))
            {
                state.Misses++;
                state.Stress = Math.Max(0, state.Stress - 6);
            }
            else
            {
                state.Stress += 8;
            }
            state.Stress = Math.Max(0, Math.Min(100, state.Stress));
            state.Mood = ComputeMood(state.Stress, state.Hits, state.Misses, state.LastServerState);
        }

        public static string MoodLabelPl(LoboWitnessMood mood)
        {
            switch (mood)
            {
                case LoboWitnessMood.Alert: return "Czujny";
                case LoboWitnessMood.Stressed: return "Zestresowany";
                case LoboWitnessMood.Defensive: return "W defensywie";
                case LoboWitnessMood.Cracked: return "Pęknięty";
                default: return "Opanowany";
            }
        }

        public static string MoodHintPl(LoboWitnessMood mood)
        {
            switch (mood)
            {
                case LoboWitnessMood.Alert: return "Dobiera słowa ostrożnie — sprawdź szczegóły czasu.";
                case LoboWitnessMood.Stressed: return "Traci pewność siebie — dobry moment na mocny dowód.";
                case LoboWitnessMood.Defensive: return "Zamyka się po błędzie — spokojne pytanie obniży opór.";
                case LoboWitnessMood.Cracked: return "Zeznanie się sypie — zweryfikuj motyw i metodę.";
                default: return "Spokojny ton. Warto użyć blefu albo porównać z dowodem.";
            }
        }

        public static LoboBoardAnalysisReport AnalyzeBoard(
            IEnumerable<LoboBoardThread> threads,
            IEnumerable<LoboSuspectSummary> suspects,
            IEnumerable<LoboEvidenceSummary> evidence)
        {
            var report = new LoboBoardAnalysisReport();
            var threadList = (threads ?? Array.Empty<LoboBoardThread>()).Where(t => t != null).ToList();
            var suspectMap = (suspects ?? Array.Empty<LoboSuspectSummary>())
                .Where(s => s != null && !string.IsNullOrEmpty(s.Id))
                .GroupBy(s => s.Id)
                .ToDictionary(g => g.Key, g => g.First());
            var evidenceMap = (evidence ?? Array.Empty<LoboEvidenceSummary>())
                .Where(e => e != null && !string.IsNullOrEmpty(e.Id))
                .GroupBy(e => e.Id)
                .ToDictionary(g => g.Key, g => g.First());

            report.TotalThreads = threadList.Count;
            report.CoveredSuspects = threadList.Select(t => t.SuspectId).Where(id => !string.IsNullOrEmpty(id)).Distinct().Count();
            report.CoveredEvidence = threadList.Select(t => t.EvidenceId).Where(id => !string.IsNullOrEmpty(id)).Distinct().Count();

            foreach (var thread in threadList)
            {
                thread.Highlighted = false;
                if (!suspectMap.TryGetValue(thread.SuspectId, out var suspect)) continue;
                if (!evidenceMap.TryGetValue(thread.EvidenceId, out var clue)) continue;

                string suspectText = (suspect.Alibi + " " + suspect.Testimony).Trim();
                string clueText = (clue.Title + " " + clue.FoundAt + " " + clue.Description).Trim();

                var sTimes = ExtractTimes(suspectText);
                var cTimes = ExtractTimes(clueText);
                var sharedTimes = sTimes.Intersect(cTimes).ToList();
                if (sharedTimes.Count > 0)
                {
                    report.TimeMatches++;
                    thread.Highlighted = true;
                    report.Findings.Add(
                        "Zbieżność czasu (" + string.Join(", ", sharedTimes) + "): " +
                        suspect.Name + " ↔ " + clue.Title + ".");
                }
                else if (sTimes.Count > 0 && cTimes.Count > 0)
                {
                    report.TimeMatches++;
                    thread.Highlighted = true;
                    report.Findings.Add(
                        "Różnica godzin (" + sTimes[0] + " vs " + cTimes[0] + "): warto skonfrontować " +
                        suspect.Name + " z dowodem „" + clue.Title + "”.");
                }

                var sharedWords = ExtractKeywords(suspectText).Intersect(ExtractKeywords(clueText)).Take(2).ToList();
                if (sharedWords.Count > 0)
                {
                    report.PlaceMatches++;
                    thread.Highlighted = true;
                    report.Findings.Add(
                        "Wspólne hasło („" + string.Join("”, „", sharedWords) + "”): " +
                        suspect.Name + " ↔ " + clue.Title + ".");
                }
            }

            int usableEvidence = evidenceMap.Values.Count(e => e.Usable);
            int score = Math.Min(35, report.TotalThreads * 12)
                + Math.Min(25, report.CoveredSuspects * 9)
                + Math.Min(25, (report.TimeMatches + report.PlaceMatches) * 10)
                + Math.Min(15, usableEvidence * 4);
            report.ReadinessScore = Math.Max(0, Math.Min(100, score));

            if (report.TotalThreads == 0)
                report.Recommendation = "Przypnij pierwszą czerwoną nić między podejrzanym a odtajnionym dowodem.";
            else if (report.Findings.Count == 0)
                report.Recommendation = "Masz już nici na tablicy, ale brak twardych zbieżności czasu lub miejsca. Odtajnij kolejne dowody.";
            else if (report.ReadinessScore >= 70)
                report.Recommendation = "Tablica spójna — możesz bezpiecznie przejść do konfrontacji lub werdyktu.";
            else
                report.Recommendation = "Dobry kierunek! Połącz jeszcze jednego świadka z nowym tropem, aby domknąć oś czasu.";

            return report;
        }

        // Short, contextual dry humour. It punctuates outcomes without obscuring clues or changing scoring.
        public static string BuildDryRemark(string mode, int actNumber, string choiceId, bool success)
        {
            string key = (choiceId ?? "").Trim().ToLowerInvariant();
            if (mode == "dispatch")
            {
                switch (key)
                {
                    case "lamp": return "Technik potwierdził autentyczność odbitki. Budżet na kawę nadal pozostaje fikcją.";
                    case "seal": return "Archiwum przyjęło kopertę. Archiwista odmówił przyjęcia odpowiedzialności.";
                    case "press": return "Nakład wzrósł. Liczba przyjaciół w wydziale — nie.";
                    case "trace": return "Ślad zabezpieczony. Ktoś właśnie przypomniał sobie hasło do niszczarki.";
                    case "lock": return "Sejf zamknięty. Klucz ma tylko sześć osób. I portier.";
                    case "call": return "Połączenie przerwane. Przynajmniej rachunek będzie krótki.";
                    case "protocol": return "Protokół przyjęty w trzech egzemplarzach. Sensu nadal nie stwierdzono.";
                    case "whisper": return "Prokurator potwierdził odbiór. Odpowiedzialność nadal nieodebrana.";
                }
            }

            switch (mode)
            {
                case "solo_action":
                    return success ? "Bieg zakończony. Adrenalina zeszła, rachunek za naprawę dopiero przyjdzie."
                        : "Plan nie wypalił. Dobra wiadomość: raport będzie krótki. Zła: będzie o tobie.";
                case "solo_interrogate":
                    return success ? "Świadek zmienił wersję. Po raz trzeci. Tym razem nawet pamięta własne nazwisko."
                        : "Świadek nic nie powiedział. Za to prawnik już zamówił taksówkę.";
                case "pass_play":
                    return success ? "Stół wydał werdykt. Przyjaźń przeszła do trybu warunkowego."
                        : "Głosowanie zakończone. Wszyscy są niewinni, szczególnie ten, kto liczył głosy.";
                default:
                    return success ? "Trop potwierdzony. Ktoś wreszcie przeczytał akta przed podpisaniem."
                        : "Fałszywy trop. Segregator przyjął to spokojniej niż przełożony.";
            }
        }

        public static LoboDispatchEpisode BuildDispatchEpisode(
            string caseKey,
            string themeId,
            string leadWitnessName,
            string anchorEvidenceTitle)
        {
            var palette = LoboThemePalettes.Get(themeId);
            string key = string.IsNullOrWhiteSpace(caseKey) ? "LOBO-0217" : caseKey.Trim();
            string witness = string.IsNullOrWhiteSpace(leadWitnessName) ? "nieznajomy świadek" : leadWitnessName.Trim();
            string clue = string.IsNullOrWhiteSpace(anchorEvidenceTitle) ? "koperta bez stempla" : anchorEvidenceTitle.Trim();
            int seed = StableHash(key + "|" + palette.Id);

            string[] openers =
            {
                "Pod drzwiami leży mokra odbitka z godziny 02:17. Widać na niej " + witness + " i przedmiot: " + clue + ".",
                "Ktoś zostawił kasetę micro z krótkim nagraniem ze strefy „" + palette.District + "”. Słychać nazwisko: " + witness + ".",
                "Do dziennika nocnej zmiany wpięto telegram z jutrzejszą datą. W dopisku figuruje " + clue + "."
            };
            string[] followUps =
            {
                "Po pierwszej decyzji na biurku dzwoni wewnętrzny telefon — trzy krótkie sygnały i cisza.",
                "Na szybie okna ktoś nakleił wycinek z gazety „" + palette.NewspaperName + "”.",
                "Pod lampą pojawia się drugi ślad — odwrotna strona zdjęcia zaczyna się rozmywać."
            };

            var episode = new LoboDispatchEpisode
            {
                CaseKey = key,
                ThemeId = palette.Id,
                StampCode = palette.StampCode,
                LeadWitnessName = witness,
                AnchorEvidenceTitle = clue,
                Act1 = new LoboDispatchAct
                {
                    ActNumber = 1,
                    Title = "02:17 · Akt I — Przesyłka z jutra",
                    Scene = openers[seed % openers.Length],
                    Choices = new[]
                    {
                        new LoboDispatchChoice
                        {
                            Id = "lamp",
                            Label = "PRZEŚWIETL POD LAMPĄ",
                            Hint = "Odkrywa trop · +12% napięcia",
                            HeatDelta = 12,
                            NervesDelta = 6,
                            ScoreDelta = 15,
                            RevealNextEvidence = true,
                            Stamp = "ODTAJNIONE",
                            Outcome = "W świetle lampy wypływa dopisek łączący " + witness + " z dowodem „" + clue + "”.",
                            PressLine = "Redakcja odnotowała nagłe ujawnienie dodatkowej odbitki."
                        },
                        new LoboDispatchChoice
                        {
                            Id = "seal",
                            Label = "SCHOWAJ DO KOPERTY",
                            Hint = "−10% napięcia · chłodna analiza",
                            HeatDelta = -10,
                            NervesDelta = -5,
                            SuspicionDelta = -4,
                            ScoreDelta = 8,
                            Stamp = "UTAJNIONE",
                            Outcome = "Zachowujesz spokój i chowasz ślad przed przeciekiem. W pokoju robi się ciszej.",
                            PressLine = "Śledczy zataił nocną przesyłkę, unikając paniki."
                        }
                    }
                },
                Act2 = new LoboDispatchAct
                {
                    ActNumber = 2,
                    Title = "02:34 · Akt II — Drugi głos",
                    Scene = followUps[(seed / 3) % followUps.Length],
                    Choices = new[]
                    {
                        new LoboDispatchChoice
                        {
                            Id = "press",
                            Label = "PRZEKAŻ INFORMACJĘ PRASIE",
                            Hint = "+25 pkt · +10% podejrzeń",
                            HeatDelta = 8,
                            SuspicionDelta = 10,
                            ScoreDelta = 25,
                            Stamp = "PRZECIEK",
                            Outcome = "Wydanie poranne „" + palette.NewspaperName + "” rusza do druku — świadek traci grunt pod nogami.",
                            PressLine = "Redakcja opublikowała nocny trop — świadkowie zaczęli zeznawać."
                        },
                        new LoboDispatchChoice
                        {
                            Id = "lock",
                            Label = "ZAMKNIJ W SEJFIE WYDZIAŁU",
                            Hint = "−8% podejrzeń · bezpieczny finał",
                            HeatDelta = -6,
                            SuspicionDelta = -8,
                            ScoreDelta = 12,
                            Stamp = "ARCHIWUM",
                            Outcome = "Kładziesz teczkę w stalowej szafie. Nikt przy stole nie dowie się, co zniknęło o 02:34.",
                            PressLine = "Kluczowy załącznik z 02:34 trafił do tajnego archiwum."
                        }
                    }
                }
            };
            episode.Act3 = GetBranchingDispatchAct(episode, 3, "", "");
            return episode;
        }

        public static LoboDispatchAct GetBranchingDispatchAct(
            LoboDispatchEpisode episode,
            int actNumber,
            string act1ChoiceId,
            string act2ChoiceId)
        {
            if (episode == null) return new LoboDispatchAct();
            if (actNumber <= 1) return episode.Act1;

            var palette = LoboThemePalettes.Get(episode.ThemeId);
            string witness = string.IsNullOrWhiteSpace(episode.LeadWitnessName) ? "nieznajomy świadek" : episode.LeadWitnessName;
            string clue = string.IsNullOrWhiteSpace(episode.AnchorEvidenceTitle) ? "koperta bez stempla" : episode.AnchorEvidenceTitle;

            if (actNumber == 2)
            {
                if (act1ChoiceId == "lamp")
                {
                    return new LoboDispatchAct
                    {
                        ActNumber = 2,
                        Title = "02:34 · Akt II — Odbicie w świetle",
                        Scene = "Prześwietlenie odbitki poruszyło całą dzielnicę „" + palette.District + "”. Na biurku czeka drugi list z ostrzeżeniem dla " + witness + ".",
                        Choices = new[]
                        {
                            new LoboDispatchChoice
                            {
                                Id = "press",
                                Label = "OPUBLIKUJ W PORANNYM WYDANIU",
                                Hint = "+28 pkt · +10% podejrzeń",
                                HeatDelta = 9,
                                SuspicionDelta = 10,
                                ScoreDelta = 28,
                                Stamp = "PRZECIEK",
                                Outcome = "Redakcja „" + palette.NewspaperName + "” drukuje wzmiankę o „" + clue + "”. Ktoś po drugiej stronie miasta zaczyna biec.",
                                PressLine = "Ujawniona odbitka z 02:17 trafiła na czołówkę porannego wydania."
                            },
                            new LoboDispatchChoice
                            {
                                Id = "trace",
                                Label = "ZAPISZ ŚLAD DO AKTA III",
                                Hint = "+15 pkt · −6% napięcia",
                                HeatDelta = -6,
                                SuspicionDelta = -4,
                                ScoreDelta = 15,
                                Stamp = "REJESTR",
                                Outcome = "Porządkujesz kolejność podpisów i przygotowujesz zasadzkę na ostatni sygnał o 02:51.",
                                PressLine = "Śledczy połączył nocne odbitki w spójną sekwencję dowodową."
                            }
                        }
                    };
                }

                if (act1ChoiceId == "seal")
                {
                    return new LoboDispatchAct
                    {
                        ActNumber = 2,
                        Title = "02:34 · Akt II — Cisza w korytarzu",
                        Scene = "Ukryta koperta nie wzbudziła alarmu. Pod drzwiami pojawia się jednak wizytówka związana z „" + clue + "”.",
                        Choices = new[]
                        {
                            new LoboDispatchChoice
                            {
                                Id = "lock",
                                Label = "ZABEZPIECZ W SEJFIE WYDZIAŁU",
                                Hint = "−10% napięcia · −8% podejrzeń",
                                HeatDelta = -10,
                                SuspicionDelta = -8,
                                ScoreDelta = 16,
                                Stamp = "ARCHIWUM",
                                Outcome = "Kładziesz wizytówkę obok oryginału — wróg wciąż nie wie, ile już widzisz.",
                                PressLine = "Teczka z godziny 02:34 pozostała niejawna aż do finału."
                            },
                            new LoboDispatchChoice
                            {
                                Id = "call",
                                Label = "ODDZWON NA NUMER Z KOPERTY",
                                Hint = "Odkrywa trop · +11% napięcia",
                                HeatDelta = 11,
                                NervesDelta = 5,
                                ScoreDelta = 22,
                                RevealNextEvidence = true,
                                Stamp = "NAMIAR",
                                Outcome = "W słuchawce słyszysz szept: „Szukaj między " + witness + " a rejestrem wejść”. Linia urywa się.",
                                PressLine = "Nocne połączenie zwrotne odsłoniło dodatkowy załącznik."
                            }
                        }
                    };
                }

                return episode.Act2;
            }

            // Act 3 — branches dynamically based on Act 1 + Act 2 choices.
            string branchScene;
            if (act1ChoiceId == "lamp" && act2ChoiceId == "press")
                branchScene = "02:51 · Miasto nie śpi. Po przecieku w „" + palette.NewspaperName + "” na portiernię trafia ostatni telegram podpisany pseudonimem związanym z " + witness + ".";
            else if (act1ChoiceId == "seal" && act2ChoiceId == "lock")
                branchScene = "02:51 · W archiwum panuje absolutna cisza. Dopiero teraz zauważasz znak wodny łączący „" + clue + "” ze sprawą sprzed roku.";
            else if (act2ChoiceId == "call")
                branchScene = "02:51 · Namierzone połączenie kończy się dwie przecznice od „" + palette.District + "”. Trzymasz w ręku ostatnią kartę przed świtem.";
            else
                branchScene = "02:51 · Nocna zmiana dobiega końca. Nad biurkiem zostaje wybór: domknąć sprawę twardym dowodem czy zachować ostatni trop w tajemnicy.";

            return new LoboDispatchAct
            {
                ActNumber = 3,
                Title = "02:51 · Akt III — Ostatni podpis",
                Scene = branchScene,
                Choices = new[]
                {
                    new LoboDispatchChoice
                    {
                        Id = "protocol",
                        Label = "DOŁĄCZ DO PROTOKOŁU SĄDOWEGO",
                        Hint = "+35 pkt · oficjalny epilog",
                        HeatDelta = 4,
                        SuspicionDelta = -4,
                        ScoreDelta = 35,
                        Stamp = "PROTOKÓŁ",
                        Outcome = "Pieczętujesz trzeci załącznik numerem sprawy. Ten trop nie zniknie przed rozprawą.",
                        PressLine = "Pełny łańcuch 02:17–02:51 został włączony do oficjalnego protokołu śledztwa."
                    },
                    new LoboDispatchChoice
                    {
                        Id = "whisper",
                        Label = "PRZEKAŻ ODTWORZENIE PROKURATOROWI",
                        Hint = "+24 pkt · −12% napięcia · trop",
                        HeatDelta = -12,
                        NervesDelta = -8,
                        ScoreDelta = 24,
                        RevealNextEvidence = true,
                        Stamp = "POUFNE",
                        Outcome = "W pokoju zapada ulga. Prokuratura potwierdza autentyczność dowodu „" + clue + "” o świcie.",
                        PressLine = "Poufny załącznik z 02:51 przesądził o wiarygodności materiału przed świtem."
                    }
                }
            };
        }

        public static LoboNewspaperEdition BuildNewspaperEdition(
            string themeId,
            string caseTitle,
            bool won,
            bool hardcoreFailed,
            string culpritName,
            string rankTitle,
            string epilogueNarration,
            string dispatchPressLine,
            int score,
            int maxScore)
        {
            var palette = LoboThemePalettes.Get(themeId);
            string safeTitle = string.IsNullOrWhiteSpace(caseTitle) ? "Nocny dyżur" : caseTitle.Trim();
            string safeCulprit = string.IsNullOrWhiteSpace(culpritName) ? "Nieznany sprawca" : culpritName.Trim();
            string safeRank = string.IsNullOrWhiteSpace(rankTitle) ? "Inspektor" : rankTitle.Trim();

            string headline;
            string deck;
            string stamp;
            string badge;
            if (hardcoreFailed)
            {
                headline = "WYDZIAŁ PRZEGRYWA WYŚCIG Z CZASEM: " + safeTitle.ToUpperInvariant();
                deck = "Zbyt wiele błędnych konfrontacji spaliło materiał dowodowy. " + safeCulprit + " pozostaje na wolności.";
                stamp = "SPALONA SPRAWA";
                badge = "WYDANIE NADZWYCZAJNE";
            }
            else if (won)
            {
                headline = "SPRAWA ZAMKNIĘTA: " + safeCulprit.ToUpperInvariant() + " W RĘKACH SĄDU!";
                deck = "Śledztwo „" + safeTitle + "” zakończone pełnym sukcesem. Ranga: " + safeRank + " (" + score + "/" + maxScore + " pkt).";
                stamp = "ZAMKNIĘTE";
                badge = "WYDANIE SPECJALNE";
            }
            else
            {
                headline = "CIEŃ NAD MIASTEM: SPRAWCA „" + safeTitle.ToUpperInvariant() + "” UCIEKŁ";
                deck = "Trop prowadził do: " + safeCulprit + ". Zabrakło spójnego dowodu lub motywu (" + score + "/" + maxScore + " pkt).";
                stamp = "OTWARTE AKTA";
                badge = "DODATEK NOCNY";
            }

            string quote = string.IsNullOrWhiteSpace(epilogueNarration)
                ? "„O świcie lampa w pokoju 4 nadal paliła się nad pustą teczką.”"
                : "„" + epilogueNarration.Trim().Trim('"', '„', '”') + "”";

            string sideBody = string.IsNullOrWhiteSpace(dispatchPressLine)
                ? "W aktach nocnej zmiany o 02:17 nie odnotowano żadnego dodatkowego przecieku."
                : dispatchPressLine.Trim();

            return new LoboNewspaperEdition
            {
                Masthead = palette.NewspaperName,
                IssueLine = palette.District + "  ·  " + palette.StampCode + "  ·  06:00",
                Headline = headline,
                Deck = deck,
                StampLabel = stamp,
                PullQuote = quote,
                SideColumnTitle = "Wątek poboczny 02:17",
                SideColumnBody = sideBody,
                StatusBadge = badge
            };
        }

        private static List<string> ExtractTimes(string input)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(input)) return list;
            foreach (Match m in TimePattern.Matches(input))
                if (!list.Contains(m.Value)) list.Add(m.Value);
            return list;
        }

        private static string NormalizeKeyword(string word)
        {
            string value = (word ?? "").Trim().ToLowerInvariant();
            if (value.Length == 0) return value;

            // Common Polish declensions used in alibis and evidence descriptions.
            switch (value)
            {
                case "dworcu":
                case "dworca":
                case "dworcem":
                    return "dworzec";
                case "biletu":
                case "biletem":
                case "bilecie":
                case "bilety":
                    return "bilet";
                case "peronie":
                case "peronu":
                case "peronem":
                case "peronów":
                    return "peron";
            }

            string[] endings = { "owie", "ami", "ach", "iego", "emu", "iem", "om", "ów", "em", "ie", "u", "a", "y", "e", "ą", "ę" };
            foreach (string ending in endings)
            {
                // Keep at least four stem characters to avoid collapsing short words.
                if (value.Length >= ending.Length + 4 && value.EndsWith(ending, StringComparison.Ordinal))
                {
                    value = value.Substring(0, value.Length - ending.Length);
                    break;
                }
            }
            return value;
        }

        private static HashSet<string> ExtractKeywords(string input)
        {
            var words = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(input)) return words;
            foreach (Match match in Regex.Matches(input.ToLowerInvariant(), @"[\p{L}]{5,}"))
            {
                string normalized = NormalizeKeyword(match.Value);
                if (normalized.Length >= 4 && !StopWords.Contains(match.Value) && !StopWords.Contains(normalized))
                    words.Add(normalized);
            }
            return words;
        }

        private static int StableHash(string text)
        {
            unchecked
            {
                int hash = 23;
                foreach (char ch in text ?? "")
                    hash = hash * 31 + ch;
                return Math.Abs(hash == int.MinValue ? 17 : hash);
            }
        }
    }
}
