using System;
using System.Collections.Generic;
using System.Linq;

namespace Lobo.UnityRuntime
{
    public sealed class LoboRoomPlayer
    {
        public string Uid { get; set; } = "";
        public bool IsSpectator { get; set; }
    }

    public sealed class LoboRoomReadiness
    {
        public int ActivePlayers { get; set; }
        public int Spectators { get; set; }
        public int MinimumPlayers { get; set; }
        public int MaximumPlayers { get; set; }
        public bool IsHost { get; set; }
        public bool CanStart { get; set; }
        public string Message { get; set; } = "";
    }

    /// <summary>Deterministic lobby validation shared by the Unity room UI and smoke tests.</summary>
    public static class LoboRoomRules
    {
        private const string RoomAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        public static bool IsCooperative(string mode) => mode=="duo_coop" || mode=="party_coop";
        public static bool IsDuel(string mode) => mode=="duo_duel" || mode=="duo_blackmail";
        public static string[] BallotTargets(string mode,IEnumerable<string> active,IEnumerable<string> suspects,IEnumerable<string> runoff)
        {
            if(IsDuel(mode))return Array.Empty<string>();
            var targets=(IsCooperative(mode)?suspects:active)??Enumerable.Empty<string>();
            var candidates=(runoff??Enumerable.Empty<string>()).ToArray();
            return targets.Where(x=>!string.IsNullOrEmpty(x)&&(candidates.Length==0||candidates.Contains(x))).Distinct(StringComparer.Ordinal).ToArray();
        }
        // Firestore's existing private vote schema permits up to five integer answers
        // 0..3. Cooperative clients encode the index of the immutable public NPC list;
        // host validates and converts it to the NPC ID before server scoring.
        public static string DecodeVote(string mode,string target,IDictionary<string,int> answers,IReadOnlyList<string> suspects)
        {
            if(!IsCooperative(mode))return target??"";
            if(suspects==null)return "";
            if(answers!=null && answers.TryGetValue("npc",out int index))return index>=0&&index<suspects.Count&&index<4?suspects[index]:"";
            return !string.IsNullOrEmpty(target)&&suspects.Contains(target)?target:"";
        }
        public static bool CompleteDuelAnswers(IEnumerable<string> questionIds,IDictionary<string,int> answers)
        {
            var ids=(questionIds??Enumerable.Empty<string>()).Distinct(StringComparer.Ordinal).ToArray();
            return answers!=null && ids.Length>=1&&ids.Length<=5&&ids.All(q=>answers.TryGetValue(q,out int value)&&value>=0&&value<=3);
        }
        public static int CompletedBallots(string mode,IEnumerable<string> active,IEnumerable<string> targets,IEnumerable<string> questions,
            IDictionary<string,string> votes,IDictionary<string,Dictionary<string,int>> answers)
        {
            var allowed=new HashSet<string>(targets??Enumerable.Empty<string>(),StringComparer.Ordinal);
            return (active??Enumerable.Empty<string>()).Where(uid=>!string.IsNullOrEmpty(uid)).Distinct(StringComparer.Ordinal).Count(uid=>
                IsDuel(mode)?answers!=null&&answers.TryGetValue(uid,out var ballot)&&CompleteDuelAnswers(questions,ballot):
                votes!=null&&votes.TryGetValue(uid,out var target)&&allowed.Contains(target));
        }
        public static string ModeGuide(string mode)
        {
            switch(mode){
                case "duo_coop":return "Dwa telefony, wspólne śledztwo. Porównajcie osobne tropy i wskażcie podejrzanego NPC.";
                case "duo_duel":return "Pojedynek wiedzy: oboje rozwiążcie prywatny quiz oparty na aktach. Wynik rozliczy serwer.";
                case "duo_blackmail":return "Zbadaj kompromitujące informacje i rozstrzygnij pytania o motywy oraz relacje. Wygrywa trafniejsza analiza.";
                case "party_saboteur":return "W grupie ukrywa się sprawca. Otwórzcie role, porównujcie dowody, głosujcie na gracza.";
                case "party_liars":return "Każdy coś zataja; oddziel osobiste sekrety od dowodu winy. Wytypuj gracza.";
                case "party_chain":return "Łącz kolejno fragmenty tajnych informacji, negocjuj i sprawdzaj haki. Głosuj na gracza.";
                case "party_coop":return "Zespół przeciw podejrzanym z akt. Dzielcie się poszlakami, głosujcie na NPC, nie na kolegów.";
                case "party_double":return "Tajne układy i osobiste cele. Weryfikuj informacje także od sojuszników, a na końcu wskaż gracza.";
                case "party_court":return "Porównajcie zarzuty, argumenty obrony i dowody. Głosowanie graczy rozstrzyga sprawę.";
                default:return "Wspólna sprawa. Porównaj tropy i użyj prywatnej karty na końcu.";
            }
        }
        public static bool CanOpenBallot(int round,int totalEvidence,int revealed)=>round>=2 && revealed>=Math.Min(2,Math.Max(0,totalEvidence));
        public static string PhaseGuide(string mode,string phase,bool host)
        {
            switch(phase){
                case "lobby":return host?"Zaproś graczy kodem, poczekaj na skład i otwórz akta.":"Poczekaj na rozpoczęcie przez gospodarza.";
                case "round":return host?"Ujawnijcie dowody, omawiajcie tropy i kolejno otwieraj rundy. Potem otwórz głosowanie.":"Sprawdź własną kopertę, porównuj publiczne dowody i zgłaszaj wnioski do dziennika.";
                case "voting":case "runoff":return IsDuel(mode)?"Rozwiąż wszystkie pytania i zapieczętuj odpowiedzi.":IsCooperative(mode)?"Wskaż podejrzanego z akt, nie uczestnika pokoju.":"Wybierz osobę przy stole i oddaj prywatny głos.";
                case "finale":return "Sprawdź wynik, prawdziwego sprawcę i wyjaśnienie tropów.";
                default:return "Oczekiwanie na synchronizację pokoju.";
            }
        }

        public static string NormalizeNickname(string nickname)
        {
            string value = new string((nickname ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
            if (value.Length > 24) value = value.Substring(0, 24).Trim();
            return value;
        }

        public static bool IsValidNickname(string nickname)
            => NormalizeNickname(nickname).Length >= 2;

        public static LoboRoomReadiness Evaluate(
            string mode,
            IEnumerable<LoboRoomPlayer> players,
            string localUid,
            string hostUid)
        {
            int minimum = LoboClientRules.OnlineMinimumPlayers(mode);
            bool duo = (mode ?? "").StartsWith("duo_", StringComparison.Ordinal);
            int maximum = duo ? 2 : 12;
            var roster = (players ?? Enumerable.Empty<LoboRoomPlayer>())
                .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Uid))
                .GroupBy(p => p.Uid, StringComparer.Ordinal)
                .Select(g => g.First()).ToList();
            int active = roster.Count(p => !p.IsSpectator);
            int spectators = roster.Count(p => p.IsSpectator);
            bool host = !string.IsNullOrWhiteSpace(localUid)
                && string.Equals(localUid, hostUid, StringComparison.Ordinal);
            bool countValid = active >= minimum && active <= maximum;
            string message = active < minimum
                ? "Brakuje " + (minimum - active) + " gracza/graczy do startu."
                : active > maximum
                    ? "Limit aktywnych graczy został przekroczony."
                    : !host
                        ? "Oczekiwanie na gospodarza — tylko host uruchamia akta."
                        : "Skład gotowy. Gospodarz może rozpocząć sprawę.";
            return new LoboRoomReadiness
            {
                ActivePlayers = active,
                Spectators = spectators,
                MinimumPlayers = minimum,
                MaximumPlayers = maximum,
                IsHost = host,
                CanStart = host && countValid,
                Message = message
            };
        }

        public static bool CanJoin(string roomCode, string nickname)
        {
            if (string.IsNullOrWhiteSpace(roomCode)) return false;
            string code = roomCode.Trim().ToUpperInvariant();
            if (code.Length != 5 || code.Any(ch => RoomAlphabet.IndexOf(ch) < 0)) return false;
            return IsValidNickname(nickname);
        }
    }
}
