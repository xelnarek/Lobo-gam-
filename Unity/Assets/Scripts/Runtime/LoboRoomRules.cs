using System;
using System.Collections.Generic;
using System.Linq;

namespace Lobo.UnityRuntime
{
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
            IEnumerable<LoboRemotePlayer> players,
            string localUid,
            string hostUid)
        {
            int minimum = LoboClientRules.OnlineMinimumPlayers(mode);
            bool duo = (mode ?? "").StartsWith("duo_", StringComparison.Ordinal);
            int maximum = duo ? 2 : 12;
            var roster = (players ?? Enumerable.Empty<LoboRemotePlayer>())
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

        public static bool CanAcceptPlayer(string mode, IEnumerable<LoboRemotePlayer> players, bool joiningAsSpectator)
        {
            var roster = (players ?? Enumerable.Empty<LoboRemotePlayer>())
                .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Uid))
                .GroupBy(p => p.Uid, StringComparer.Ordinal)
                .Select(g => g.First()).ToList();
            if (joiningAsSpectator) return roster.Count(p => p.IsSpectator) < 8;
            int maximum = (mode ?? "").StartsWith("duo_", StringComparison.Ordinal) ? 2 : 12;
            return roster.Count(p => !p.IsSpectator) < maximum;
        }

        public static bool CanJoin(string roomCode, string nickname)
            => LoboFirebaseClient.IsValidRoomCode(roomCode) && IsValidNickname(nickname);
    }
}
