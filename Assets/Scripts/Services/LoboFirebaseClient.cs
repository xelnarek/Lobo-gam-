using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace Lobo.UnityRuntime
{
    [Serializable]
    public sealed class LoboFirebasePublicConfig
    {
        public string projectId;
        public string appId;
        public string apiKey;
        public string authDomain;
        public string storageBucket;
        public string messagingSenderId;
        public string databaseId;
    }

    [Serializable]
    internal sealed class FirebaseAnonymousRequest
    {
        public bool returnSecureToken = true;
    }

    [Serializable]
    internal sealed class FirebaseAnonymousResponse
    {
        public string localId;
        public string idToken;
        public string refreshToken;
        public string expiresIn;
    }

    [Serializable]
    internal sealed class FirebaseRefreshResponse
    {
        public string user_id;
        public string id_token;
        public string refresh_token;
        public string expires_in;
    }

    public sealed class LoboFirebaseIdentity
    {
        public string Uid { get; private set; }
        public string IdToken { get; private set; }
        internal string RefreshToken { get; private set; }
        private DateTimeOffset _expiresAt;
        public bool CanRefresh => !string.IsNullOrEmpty(RefreshToken);
        public bool NeedsRefresh => CanRefresh && DateTimeOffset.UtcNow>=_expiresAt.AddSeconds(-120);
        public LoboFirebaseIdentity(string uid,string idToken,string refreshToken=null,int lifetime=3600)
        {
            Uid=uid;IdToken=idToken;RefreshToken=refreshToken;
            _expiresAt=DateTimeOffset.UtcNow.AddSeconds(Math.Max(1,Math.Min(86400,lifetime)));
        }
        internal bool RenewSameUser(FirebaseRefreshResponse response)
        {
            if(response==null || response.user_id!=Uid || string.IsNullOrEmpty(response.id_token) || string.IsNullOrEmpty(response.refresh_token))return false;
            IdToken=response.id_token;RefreshToken=response.refresh_token;
            int seconds=int.TryParse(response.expires_in,out var parsed)?parsed:3600;
            _expiresAt=DateTimeOffset.UtcNow.AddSeconds(Math.Max(1,Math.Min(86400,seconds)));
            return true;
        }
    }

    public sealed class LoboRemotePlayer
    {
        public string Uid = "";
        public string Nick = "";
        public bool IsHost;
        public bool IsSpectator;
        public bool AbilityUsed;
        public bool ItemUsed;
    }

    public sealed class LoboRemotePublicEvent
    {
        public string ActorUid = "";
        public string ActorNick = "";
        public string Kind = "system";
        public string Text = "";
        public long CreatedAt;
    }

    public sealed class LoboRemoteAction
    {
        public string ActionId = "";
        public string FromUid = "";
        public string FromNick = "";
        public string Kind = "note";
        public string TargetUid = "";
        public string Text = "";
        public int Round = 1;
        public bool Processed;
        public long CreatedAt;
    }

    public sealed class LoboRemoteSecretEnvelope
    {
        public string GameId = "";
        public string SealedRole = "";
        public List<LoboSealedLeakEntry> SealedLeaks = new List<LoboSealedLeakEntry>();
    }

    public sealed class LoboRemoteRoomSnapshot
    {
        public string Code = "";
        public string HostUid = "";
        public string Phase = "lobby";
        public string Theme = "prl";
        public string Mode = "party_saboteur";
        public int Round = 1;
        public int Tension = 22;
        public int VoteRound = 1;
        public string GameId = "";
        public string CaseTitle = "";
        public string UpdateTime = "";
        public LoboIntroResponse CaseFile;
        public LoboTwistResponse LatestTwist;
        public LoboFinaleResponse Finale;
        public List<LoboRemotePlayer> Players = new List<LoboRemotePlayer>();
        public List<string> TieBreakerCandidates = new List<string>();
        public List<string> VotesSubmittedUids = new List<string>();
        public Dictionary<string, string> VotesByUid = new Dictionary<string, string>(StringComparer.Ordinal);
        public Dictionary<string, Dictionary<string,int>> DuelAnswersByUid = new Dictionary<string, Dictionary<string,int>>(StringComparer.Ordinal);
        public List<LoboRemotePublicEvent> PublicEvents = new List<LoboRemotePublicEvent>();
        public List<LoboRemoteAction> Actions = new List<LoboRemoteAction>();
    }

    /// <summary>
    /// Firebase Identity Toolkit & Cloud Firestore REST client.
    /// Uses only the public Firebase web-app config (zero admin secrets).
    /// Supports per-seat anonymous identities for Pass & Play and multi-device
    /// remote rooms governed by firestore.rules.
    /// </summary>
    public sealed class LoboFirebaseClient : MonoBehaviour
    {
        private const string SignUpEndpoint = "https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=";
        private const string RoomAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        private LoboFirebasePublicConfig _config;

        public bool IsConfigured
        {
            get { return _config != null && !string.IsNullOrEmpty(_config.apiKey); }
        }

        public bool HasProjectId
        {
            get { return _config != null && !string.IsNullOrEmpty(_config.projectId); }
        }

        public void Configure(LoboFirebasePublicConfig config)
        {
            _config = config;
        }

        public static string GenerateRoomCode()
        {
            var chars = new char[5];
            for (int i = 0; i < chars.Length; i++)
                chars[i] = RoomAlphabet[UnityEngine.Random.Range(0, RoomAlphabet.Length)];
            return new string(chars);
        }

        public static bool IsValidRoomCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return false;
            string clean = code.Trim().ToUpperInvariant();
            if (clean.Length != 5) return false;
            for (int i = 0; i < clean.Length; i++)
                if (RoomAlphabet.IndexOf(clean[i]) < 0) return false;
            return true;
        }

        private string FirestoreBaseUrl()
        {
            string dbId = string.IsNullOrWhiteSpace(_config.databaseId) ? "(default)" : _config.databaseId.Trim();
            return "https://firestore.googleapis.com/v1/projects/"
                + UnityWebRequest.EscapeURL(_config.projectId.Trim())
                + "/databases/" + UnityWebRequest.EscapeURL(dbId)
                + "/documents";
        }

        public IEnumerator SignInAnonymously(
            Action<LoboFirebaseIdentity> onSuccess,
            Action<string> onError)
        {
            if (!IsConfigured)
            {
                onError?.Invoke("Brak publicznej konfiguracji Firebase.");
                yield break;
            }

            string url = SignUpEndpoint + UnityWebRequest.EscapeURL(_config.apiKey);
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new FirebaseAnonymousRequest()));

            using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = 20;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Accept", "application/json");

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    string detail = request.downloadHandler != null ? request.downloadHandler.text : request.error;
                    onError?.Invoke("Firebase Auth " + request.responseCode + ": " + detail);
                    yield break;
                }

                FirebaseAnonymousResponse response =
                    JsonUtility.FromJson<FirebaseAnonymousResponse>(request.downloadHandler.text);

                if (response == null ||
                    string.IsNullOrEmpty(response.localId) ||
                    string.IsNullOrEmpty(response.idToken))
                {
                    onError?.Invoke("Firebase zwrócił niekompletną sesję anonimową.");
                    yield break;
                }

                int seconds=int.TryParse(response.expiresIn,out var parsed)?parsed:3600;
                onSuccess?.Invoke(new LoboFirebaseIdentity(response.localId,response.idToken,response.refreshToken,seconds));
            }
        }

        // Secure Token REST: renew exactly the existing UID, never replace a
        // room member with a fresh anonymous account. Refresh credentials stay in RAM.
        public IEnumerator RefreshIdentity(LoboFirebaseIdentity identity,Action onSuccess,Action<string> onError)
        {
            if(!IsConfigured || identity==null || !identity.CanRefresh)
            {onError?.Invoke("Nie można odnowić sesji tego gracza.");yield break;}
            string url="https://securetoken.googleapis.com/v1/token?key="+UnityWebRequest.EscapeURL(_config.apiKey);
            string form="grant_type=refresh_token&refresh_token="+Uri.EscapeDataString(identity.RefreshToken);
            using(var request=new UnityWebRequest(url,UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(form));
                request.downloadHandler=new DownloadHandlerBuffer();request.timeout=20;
                request.SetRequestHeader("Content-Type","application/x-www-form-urlencoded");request.SetRequestHeader("Accept","application/json");
                yield return request.SendWebRequest();
                if(request.result!=UnityWebRequest.Result.Success){onError?.Invoke("Odnowienie sesji Firebase: HTTP "+request.responseCode);yield break;}
                FirebaseRefreshResponse response=null;
                try{response=JsonUtility.FromJson<FirebaseRefreshResponse>(request.downloadHandler.text);}catch(ArgumentException){}
                if(!identity.RenewSameUser(response)){onError?.Invoke("Odnowienie odrzucone: niezgodna tożsamość lub niekompletna sesja.");yield break;}
                onSuccess?.Invoke();
            }
        }

        public IEnumerator CreateRemoteRoom(
            LoboFirebaseIdentity hostIdentity,
            string hostNick,
            string theme,
            string mode,
            Action<LoboRemoteRoomSnapshot> onSuccess,
            Action<string> onError)
        {
            if (!HasProjectId || hostIdentity == null)
            {
                onError?.Invoke("Brak konfiguracji projektu Firebase lub sesji hosta.");
                yield break;
            }

            string code = GenerateRoomCode();
            string cleanNick = SafeNick(hostNick);
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            string roomUrl = FirestoreBaseUrl() + "/rooms/" + code;
            string roomBody = "{\"fields\":{"
                + "\"code\":{\"stringValue\":\"" + Esc(code) + "\"},"
                + "\"hostUid\":{\"stringValue\":\"" + Esc(hostIdentity.Uid) + "\"},"
                + "\"phase\":{\"stringValue\":\"lobby\"},"
                + "\"round\":{\"integerValue\":\"1\"},"
                + "\"tension\":{\"integerValue\":\"22\"},"
                + "\"voteRound\":{\"integerValue\":\"1\"},"
                + "\"tieBreakerCandidates\":{\"arrayValue\":{}},"
                + "\"gameId\":{\"stringValue\":\"\"},"
                + "\"caseTitle\":{\"stringValue\":\"\"},"
                + "\"createdAt\":{\"integerValue\":\"" + nowMs + "\"},"
                + "\"updatedAt\":{\"integerValue\":\"" + nowMs + "\"},"
                + "\"settings\":{\"mapValue\":{\"fields\":{"
                + "\"theme\":{\"stringValue\":\"" + Esc(theme ?? "prl") + "\"},"
                + "\"mode\":{\"stringValue\":\"" + Esc(mode ?? "party_saboteur") + "\"},"
                + "\"voteStyle\":{\"stringValue\":\"tajne\"}"
                + "}}}}}";

            string roomErr = null;
            yield return FirestoreWrite(roomUrl + "?currentDocument.exists=false", "PATCH", roomBody, hostIdentity.IdToken, _ => { }, e => roomErr = e);
            if (!string.IsNullOrEmpty(roomErr))
            {
                onError?.Invoke(roomErr);
                yield break;
            }

            string playerErr = null;
            yield return UpsertRemotePlayer(code, hostIdentity, cleanNick, true, false, e => playerErr = e);
            if (!string.IsNullOrEmpty(playerErr))
            {
                onError?.Invoke(playerErr);
                yield break;
            }

            // The room and host membership are both confirmed. Expose the code immediately;
            // roster refresh is independent and must not hide a successfully created room.
            var created = new LoboRemoteRoomSnapshot {
                Code = code, HostUid = hostIdentity.Uid, Phase = "lobby", Round = 1,
                Tension = 22, VoteRound = 1,
                Theme = theme ?? "prl", Mode = mode ?? "party_saboteur"
            };
            created.Players.Add(new LoboRemotePlayer { Uid = hostIdentity.Uid, Nick = cleanNick, IsHost = true });
            onSuccess?.Invoke(created);
        }

        public IEnumerator JoinRemoteRoom(
            string roomCode,
            LoboFirebaseIdentity identity,
            string nick,
            Action<LoboRemoteRoomSnapshot> onSuccess,
            Action<string> onError)
        {
            if (!IsValidRoomCode(roomCode))
            {
                onError?.Invoke("Kod pokoju musi mieć 5 znaków (alfabet bez 0/O/1/I/L).");
                yield break;
            }
            if (!HasProjectId || identity == null)
            {
                onError?.Invoke("Brak sesji Firebase.");
                yield break;
            }

            string code = roomCode.Trim().ToUpperInvariant();
            string roomJson = null;
            string err = null;
            yield return FirestoreGet(FirestoreBaseUrl() + "/rooms/" + code, identity.IdToken, j => roomJson = j, e => err = e);
            if (!string.IsNullOrEmpty(err) || string.IsNullOrEmpty(roomJson))
            {
                onError?.Invoke("Nie znaleziono pokoju " + code + ". " + (err ?? ""));
                yield break;
            }

            string phase = ExtractStringField(roomJson, "phase");
            bool isSpectator = !string.Equals(phase, "lobby", StringComparison.Ordinal);
            string membership = null;
            string playerUrl = FirestoreBaseUrl() + "/rooms/" + code + "/players/" + UnityWebRequest.EscapeURL(identity.Uid);
            yield return FirestoreGet(playerUrl, identity.IdToken, json => membership = json, e => err = e);
            if (ExtractStringField(membership, "uid") == identity.Uid)
            {
                yield return FetchRemoteRoom(code, identity, onSuccess, onError);
                yield break;
            }
            if (err != "Firestore 404")
            {
                onError?.Invoke(err ?? "Nie można potwierdzić uczestnictwa w pokoju.");
                yield break;
            }

            string joinErr = null;
            yield return UpsertRemotePlayer(code, identity, SafeNick(nick), false, isSpectator, e => joinErr = e);
            if (!string.IsNullOrEmpty(joinErr))
            {
                onError?.Invoke(joinErr);
                yield break;
            }

            yield return FetchRemoteRoom(code, identity, onSuccess, onError);
        }

        public IEnumerator FetchRemoteRoom(
            string roomCode,
            LoboFirebaseIdentity identity,
            Action<LoboRemoteRoomSnapshot> onSuccess,
            Action<string> onError)
        {
            if (!IsValidRoomCode(roomCode) || identity == null || !HasProjectId)
            {
                onError?.Invoke("Brak poprawnego kodu pokoju lub sesji.");
                yield break;
            }

            string code = roomCode.Trim().ToUpperInvariant();
            string roomJson = null;
            string err = null;
            yield return FirestoreGet(FirestoreBaseUrl() + "/rooms/" + code, identity.IdToken, j => roomJson = j, e => err = e);
            if (!string.IsNullOrEmpty(err) || string.IsNullOrEmpty(roomJson))
            {
                onError?.Invoke(err ?? "Pokój niedostępny.");
                yield break;
            }

            LoboRemoteRoomSnapshot snapshot;
            try
            {
                var plain=LoboFirestoreWire.DocumentFields(roomJson);
                var settings=LoboFirestoreWire.Get(plain,"settings") as Dictionary<string,object>;
                string Str(Dictionary<string,object> m,string key,string fallback="") => LoboFirestoreWire.Get(m,key) as string??fallback;
                int Int(string key,int fallback)=>LoboFirestoreWire.Get(plain,key) is long n && n>=int.MinValue&&n<=int.MaxValue?(int)n:fallback;
                string phase=Str(plain,"phase","lobby");if(phase=="vote")phase="voting";
                snapshot=new LoboRemoteRoomSnapshot{
                    Code=code,HostUid=Str(plain,"hostUid"),Phase=phase,Theme=Str(settings,"theme","prl"),Mode=Str(settings,"mode","party_saboteur"),
                    GameId=Str(plain,"gameId"),CaseTitle=Str(plain,"caseTitle"),Round=Int("round",1),Tension=Int("tension",22),VoteRound=Int("voteRound",1),
                    UpdateTime=ExtractUpdateTime(roomJson),TieBreakerCandidates=(LoboFirestoreWire.Get(plain,"tieBreakerCandidates") as List<object>??new List<object>()).OfType<string>().ToList()
                };
                if(!string.IsNullOrEmpty(snapshot.GameId)&&!string.IsNullOrEmpty(Str(plain,"solutionBlob")))
                {
                    var dossier=new Dictionary<string,object>{{"gameId",snapshot.GameId},{"title",snapshot.CaseTitle},{"themeKey",snapshot.Theme}};
                    foreach(string field in new[]{"caseId","spark","narration","settingLabel","solutionBlob","suspects","evidence","duelQuestions","twists","fallbackUsed"})
                        if(plain.TryGetValue(field,out var value))dossier[field]=value;
                    snapshot.CaseFile=JsonUtility.FromJson<LoboIntroResponse>(LoboFirestoreWire.Json(dossier));
                }
                else if(!string.IsNullOrEmpty(Str(plain,"unityCaseFile"))) // read-only legacy recovery
                    snapshot.CaseFile=JsonUtility.FromJson<LoboIntroResponse>(Encoding.UTF8.GetString(Convert.FromBase64String(Str(plain,"unityCaseFile"))));
                if(LoboFirestoreWire.Get(plain,"activeTwist") is Dictionary<string,object> activeTwist)
                    snapshot.LatestTwist=JsonUtility.FromJson<LoboTwistResponse>(LoboFirestoreWire.Json(activeTwist));
                else if(!string.IsNullOrEmpty(Str(plain,"unityLatestTwist")))
                    snapshot.LatestTwist=JsonUtility.FromJson<LoboTwistResponse>(Encoding.UTF8.GetString(Convert.FromBase64String(Str(plain,"unityLatestTwist"))));
                if(LoboFirestoreWire.Get(plain,"finale") is Dictionary<string,object> finale)
                    snapshot.Finale=JsonUtility.FromJson<LoboFinaleResponse>(LoboFirestoreWire.Json(finale));
                else if(!string.IsNullOrEmpty(Str(plain,"unityFinale")))
                    snapshot.Finale=JsonUtility.FromJson<LoboFinaleResponse>(Encoding.UTF8.GetString(Convert.FromBase64String(Str(plain,"unityFinale"))));
            }
            catch(Exception ex) when(ex is FormatException||ex is ArgumentException||ex is OverflowException)
            {
                onError?.Invoke("Nie można odczytać wspólnych akt pokoju. Odśwież sesję.");yield break;
            }

            string playersJson = null;
            yield return FirestoreWrite(FirestoreBaseUrl() + "/rooms/" + code + ":runQuery", "POST",
                "{\"structuredQuery\":{\"from\":[{\"collectionId\":\"players\"}],\"limit\":20}}",
                identity.IdToken, j => playersJson = j, e => err = e);
            if (!string.IsNullOrEmpty(err))
            {
                onError?.Invoke(err);
                yield break;
            }
            if (!string.IsNullOrEmpty(playersJson))
            {
                foreach (Match docMatch in Regex.Matches(playersJson, "\\\"fields\\\"\\s*:\\s*\\{([\\s\\S]*?)\\}\\s*,\\s*\\\"createTime\\\""))
                {
                    string chunk = docMatch.Groups[1].Value;
                    string uid = ExtractStringField(chunk, "uid");
                    if (string.IsNullOrEmpty(uid)) continue;
                    snapshot.Players.Add(new LoboRemotePlayer
                    {
                        Uid = uid,
                        Nick = ExtractStringField(chunk, "nick"),
                        IsHost = ExtractBoolField(chunk, "isHost"),
                        IsSpectator = ExtractBoolField(chunk, "isSpectator"),
                        AbilityUsed = ExtractBoolField(chunk, "abilityUsed"),
                        ItemUsed = ExtractBoolField(chunk, "itemUsed")
                    });
                }
            }

            string eventsJson = null;
            yield return FirestoreWrite(FirestoreBaseUrl() + "/rooms/" + code + ":runQuery", "POST",
                "{\"structuredQuery\":{\"from\":[{\"collectionId\":\"publicEvents\"}],\"limit\":14}}",
                identity.IdToken, j => eventsJson = j, _ => { });
            if (!string.IsNullOrEmpty(eventsJson))
            {
                var parsedEvents = new List<LoboRemotePublicEvent>();
                foreach (Match docMatch in Regex.Matches(eventsJson, "\\\"fields\\\"\\s*:\\s*\\{([\\s\\S]*?)\\}\\s*,\\s*\\\"createTime\\\""))
                {
                    string chunk = docMatch.Groups[1].Value;
                    string text = ExtractStringField(chunk, "text");
                    if (string.IsNullOrEmpty(text)) continue;
                    parsedEvents.Add(new LoboRemotePublicEvent
                    {
                        ActorUid = ExtractStringField(chunk, "actorUid"),
                        ActorNick = ExtractStringField(chunk, "actorNick"),
                        Kind = ExtractStringField(chunk, "kind"),
                        Text = text,
                        CreatedAt = ExtractLongField(chunk, "createdAt", 0)
                    });
                }
                parsedEvents.Sort((a, b) => b.CreatedAt.CompareTo(a.CreatedAt));
                snapshot.PublicEvents = parsedEvents;
            }

            bool isHostCaller = identity.Uid == snapshot.HostUid;
            bool isMemberCaller = false;
            foreach (var pl in snapshot.Players)
                if (pl != null && pl.Uid == identity.Uid) { isMemberCaller = true; break; }

            if (isHostCaller || isMemberCaller)
            {
                string actionQuery = isHostCaller
                    ? "{\"structuredQuery\":{\"from\":[{\"collectionId\":\"actions\"}],\"limit\":40}}"
                    : "{\"structuredQuery\":{\"from\":[{\"collectionId\":\"actions\"}],\"where\":{\"fieldFilter\":{\"field\":{\"fieldPath\":\"fromUid\"},\"op\":\"EQUAL\",\"value\":{\"stringValue\":\"" + Esc(identity.Uid) + "\"}}},\"limit\":20}}";
                string actionsJson = null;
                yield return FirestoreWrite(FirestoreBaseUrl() + "/rooms/" + code + ":runQuery", "POST",
                    actionQuery, identity.IdToken, j => actionsJson = j, _ => { });
                if (!string.IsNullOrEmpty(actionsJson))
                {
                    var parsedActions = new List<LoboRemoteAction>();
                    foreach (Match docMatch in Regex.Matches(actionsJson, "\"document\"\\s*:\\s*\\{\\s*\"name\"\\s*:\\s*\"([^\"]+)\"\\s*,\\s*\"fields\"\\s*:\\s*\\{([\\s\\S]*?)\\}\\s*,\\s*\"createTime\""))
                    {
                        string docName = docMatch.Groups[1].Value;
                        string chunk = docMatch.Groups[2].Value;
                        int slash = docName.LastIndexOf('/');
                        string actionId = slash >= 0 ? docName.Substring(slash + 1) : docName;
                        string text = ExtractStringField(chunk, "text");
                        if (string.IsNullOrEmpty(actionId) || string.IsNullOrEmpty(text)) continue;
                        parsedActions.Add(new LoboRemoteAction
                        {
                            ActionId = actionId,
                            FromUid = ExtractStringField(chunk, "fromUid"),
                            FromNick = ExtractStringField(chunk, "fromNick"),
                            Kind = ExtractStringField(chunk, "kind"),
                            TargetUid = ExtractStringField(chunk, "targetUid"),
                            Text = text,
                            Round = ExtractIntField(chunk, "round", 1),
                            Processed = ExtractBoolField(chunk, "processed"),
                            CreatedAt = ExtractLongField(chunk, "createdAt", 0)
                        });
                    }
                    parsedActions.Sort((a, b) => b.CreatedAt.CompareTo(a.CreatedAt));
                    snapshot.Actions = parsedActions;
                }
            }

            if (isHostCaller && (snapshot.Phase == "voting" || snapshot.Phase == "runoff"))
            {
                string votesJson = null;
                yield return FirestoreWrite(FirestoreBaseUrl() + "/rooms/" + code + ":runQuery", "POST",
                    "{\"structuredQuery\":{\"from\":[{\"collectionId\":\"votes\"}],\"limit\":20}}",
                    identity.IdToken, j => votesJson = j, _ => { });
                if (!string.IsNullOrEmpty(votesJson))
                {
                    foreach (Match docMatch in Regex.Matches(votesJson, "\"document\"\\s*:\\s*\\{\\s*\"name\"\\s*:\\s*\"([^\"]+)\"\\s*,\\s*\"fields\"\\s*:\\s*\\{([\\s\\S]*?)\\}\\s*,\\s*\"createTime\""))
                    {
                        string docName = docMatch.Groups[1].Value;
                        string chunk = docMatch.Groups[2].Value;
                        int slash = docName.LastIndexOf('/');
                        string voterUid = slash >= 0 ? docName.Substring(slash + 1) : docName;
                        if (string.IsNullOrEmpty(voterUid)) continue;
                        ReadPrivateBallot(snapshot,voterUid,chunk);
                    }
                }
            }

            // Non-host participants may read just their own private ballot, never list the room's votes.
            if(!isHostCaller && (snapshot.Phase=="voting"||snapshot.Phase=="runoff") && snapshot.Players.Any(p=>p.Uid==identity.Uid&&!p.IsSpectator))
            {
                string ownVote=null;
                yield return FirestoreGet(FirestoreBaseUrl()+"/rooms/"+code+"/votes/"+UnityWebRequest.EscapeURL(identity.Uid),identity.IdToken,j=>ownVote=j,_=>{});
                if(!string.IsNullOrEmpty(ownVote))ReadPrivateBallot(snapshot,identity.Uid,ownVote);
            }
            onSuccess?.Invoke(snapshot);
        }

        private static void ReadPrivateBallot(LoboRemoteRoomSnapshot snapshot,string uid,string fields)
        {
            var answers=new Dictionary<string,int>(StringComparer.Ordinal);
            var suspects=(snapshot.CaseFile?.suspects??Array.Empty<LoboSuspect>()).Where(x=>x!=null&&!string.IsNullOrEmpty(x.id)).Select(x=>x.id).ToArray();
            if(LoboRoomRules.IsCooperative(snapshot.Mode))
            {
                int npc=ExtractIntField(fields,"npc",-1);if(npc>=0&&npc<4)answers["npc"]=npc;
            }
            else if(LoboRoomRules.IsDuel(snapshot.Mode))
            {
                foreach(var q in snapshot.CaseFile?.duelQuestions??Array.Empty<LoboDuelQuestion>())
                {
                    if(q==null||string.IsNullOrEmpty(q.id))continue;
                    int value=ExtractIntField(fields,q.id,-1);if(value>=0&&value<=3)answers[q.id]=value;
                }
                snapshot.DuelAnswersByUid[uid]=answers;
            }
            snapshot.VotesByUid[uid]=LoboRoomRules.DecodeVote(snapshot.Mode,ExtractStringField(fields,"targetUid"),answers,suspects);
            if(!snapshot.VotesSubmittedUids.Contains(uid))snapshot.VotesSubmittedUids.Add(uid);
        }

        private static string ExtractUpdateTime(string json)
        {
            return Regex.Match(json, "\"updateTime\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
        }

        public IEnumerator PublishRemoteCase(LoboRemoteRoomSnapshot room, LoboFirebaseIdentity host,
            LoboIntroResponse dossier, Dictionary<string, string> roles, Action onSuccess, Action<string> onError)
        {
            if (room.Phase != "lobby" || room.HostUid != host.Uid || string.IsNullOrEmpty(room.UpdateTime))
            {
                onError?.Invoke("Odśwież stan poczekalni przed rozpoczęciem sprawy.");
                yield break;
            }

            var baseUrl = FirestoreBaseUrl();
            var roomPath = Uri.UnescapeDataString(new Uri(baseUrl).AbsolutePath.Substring("/v1/".Length)) + "/rooms/" + room.Code;
            var writes = new List<string>();
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            foreach (var role in roles)
            {
                var name = roomPath + "/secrets/" + role.Key;
                var fields = StringField("gameId", dossier.gameId)
                    + "," + StringField("sealedRole", role.Value)
                    + ",\"sealedLeaks\":{\"arrayValue\":{}}"
                    + ",\"updatedAt\":{\"integerValue\":\"" + nowMs + "\"}";
                writes.Add("{\"update\":{\"name\":\"" + Esc(name) + "\",\"fields\":{" + fields + "}}}");
            }
            // Match the existing production/web RoomDoc allowlist. Only standard
            // public fields are written; each role still lives in its private document.
            var publicFields=PublicDossierFields(dossier);
            publicFields["phase"]="round";publicFields["gameId"]=dossier.gameId;publicFields["caseTitle"]=dossier.title;
            publicFields["round"]=1;publicFields["voteRound"]=1;publicFields["tension"]=room.Tension;publicFields["updatedAt"]=nowMs;
            string paths=LoboFirestoreWire.Json(publicFields.Keys.Cast<object>().ToList());
            writes.Add("{\"update\":{\"name\":\"" + Esc(roomPath) + "\",\"fields\":"+LoboFirestoreWire.Fields(publicFields)+"},\"updateMask\":{\"fieldPaths\":"+paths+"},"
                + "\"currentDocument\":{\"updateTime\":\"" + Esc(room.UpdateTime) + "\"}}");
            yield return FirestoreWrite(baseUrl + ":commit", "POST", "{\"writes\":[" + string.Join(",", writes) + "]}",
                host.IdToken, _ => onSuccess(), onError);
        }

        private static Dictionary<string,object> PublicDossierFields(LoboIntroResponse dossier)
        {
            var plain=LoboFirestoreWire.ParseObject(JsonUtility.ToJson(dossier));
            var fields=new Dictionary<string,object>(StringComparer.Ordinal);
            foreach(string name in new[]{"caseId","spark","narration","settingLabel","solutionBlob","suspects","evidence","duelQuestions","twists","fallbackUsed"})
                if(plain.TryGetValue(name,out var value))fields[name]=value;
            return fields;
        }
        private static Dictionary<string,object> PublicTwist(LoboTwistResponse twist)
        {
            if(twist==null)return null;
            var publicTwist=LoboFirestoreWire.ParseObject(JsonUtility.ToJson(twist));
            // Encrypted leaks have their own per-user documents; never copy them to public room data.
            publicTwist.Remove("sealedLeaks");return publicTwist;
        }
        private IEnumerator CommitCanonicalRoomFields(LoboRemoteRoomSnapshot room,LoboFirebaseIdentity host,Dictionary<string,object> fields,Action onSuccess,Action<string> onError)
        {
            fields["updatedAt"]=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string wire=LoboFirestoreWire.Fields(fields);
            yield return CommitRoomFields(room,host,wire.Substring(1,wire.Length-2),fields.Keys.ToArray(),onSuccess,onError);
        }

        private static string StringField(string key, string value)
        {
            return "\"" + key + "\":{\"stringValue\":\"" + Esc(value) + "\"}";
        }

        // A commit carries the timestamp precondition as canonical protobuf JSON
        // instead of an ambiguous nested query parameter on REST PATCH.
        private IEnumerator CommitRoomFields(LoboRemoteRoomSnapshot room,LoboFirebaseIdentity host,string fields,string[] names,Action onSuccess,Action<string> onError)
        {
            var baseUrl=FirestoreBaseUrl();
            string roomPath=Uri.UnescapeDataString(new Uri(baseUrl).AbsolutePath.Substring("/v1/".Length))+"/rooms/"+room.Code;
            var paths=new List<string>();foreach(var name in names)paths.Add("\""+Esc(name)+"\"");
            string write="{\"update\":{\"name\":\""+Esc(roomPath)+"\",\"fields\":{"+fields+"}},\"updateMask\":{\"fieldPaths\":["+string.Join(",",paths)+"]},\"currentDocument\":{\"updateTime\":\""+Esc(room.UpdateTime)+"\"}}";
            yield return FirestoreWrite(baseUrl+":commit","POST","{\"writes\":["+write+"]}",host.IdToken,_=>onSuccess?.Invoke(),onError);
        }

        public IEnumerator PublishRemoteRound(LoboRemoteRoomSnapshot room, LoboFirebaseIdentity host,
            LoboIntroResponse dossier, LoboTwistResponse twist, Action onSuccess, Action<string> onError)
        {
            if (room.Phase != "round" || room.HostUid != host.Uid || room.Round >= 5 || string.IsNullOrEmpty(room.UpdateTime))
            {
                onError("Nie można teraz otworzyć kolejnej rundy.");
                yield break;
            }
            int nextTension = Mathf.Clamp(room.Tension + (twist != null ? twist.tensionDelta : 0), 0, 100);
            var dossierFields=PublicDossierFields(dossier);
            var fields=new Dictionary<string,object>{{"round",room.Round+1},{"tension",nextTension},{"evidence",LoboFirestoreWire.Get(dossierFields,"evidence")??new List<object>()},{"suspects",LoboFirestoreWire.Get(dossierFields,"suspects")??new List<object>()},{"activeTwist",PublicTwist(twist)}};
            yield return CommitCanonicalRoomFields(room,host,fields,onSuccess,onError);
        }

        public IEnumerator PublishRemoteLiveTwist(LoboRemoteRoomSnapshot room, LoboFirebaseIdentity host,
            LoboIntroResponse dossier, LoboTwistResponse twist, Action onSuccess, Action<string> onError)
        {
            if (room.Phase != "round" || room.HostUid != host.Uid || string.IsNullOrEmpty(room.UpdateTime))
            {
                onError("Nie można teraz opublikować zwrotu akcji.");
                yield break;
            }
            int nextTension = Mathf.Clamp(room.Tension + (twist != null ? twist.tensionDelta : 0), 0, 100);
            var dossierFields=PublicDossierFields(dossier);
            var fields=new Dictionary<string,object>{{"tension",nextTension},{"evidence",LoboFirestoreWire.Get(dossierFields,"evidence")??new List<object>()},{"suspects",LoboFirestoreWire.Get(dossierFields,"suspects")??new List<object>()},{"activeTwist",PublicTwist(twist)}};
            yield return CommitCanonicalRoomFields(room,host,fields,onSuccess,onError);
        }

        public IEnumerator PublishRemoteEvidence(LoboRemoteRoomSnapshot room, LoboFirebaseIdentity host,
            LoboIntroResponse dossier, Action onSuccess, Action<string> onError)
        {
            if (room.Phase != "round" || room.HostUid != host.Uid || string.IsNullOrEmpty(room.UpdateTime))
            {
                onError("Nie można teraz odtajnić dowodu.");
                yield break;
            }
            var fields=new Dictionary<string,object>{{"evidence",LoboFirestoreWire.Get(PublicDossierFields(dossier),"evidence")??new List<object>()}};
            yield return CommitCanonicalRoomFields(room,host,fields,onSuccess,onError);
        }

        public IEnumerator PostRemotePublicEvent(string roomCode, LoboFirebaseIdentity identity,
            string nick, string kind, string text, Action onSuccess, Action<string> onError)
        {
            if (!IsValidRoomCode(roomCode) || identity == null || !HasProjectId)
            {
                onError?.Invoke("Brak sesji pokoju do wysłania wpisu.");
                yield break;
            }
            string cleanText = (text ?? "").Trim();
            if (string.IsNullOrEmpty(cleanText))
            {
                onSuccess?.Invoke();
                yield break;
            }
            if (cleanText.Length > 240) cleanText = cleanText.Substring(0, 240);
            string allowedKind = kind == "item_shown" || kind == "ability" || kind == "twist"
                || kind == "vote" || kind == "hotseat" || kind == "sabotage" ? kind : "system";
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string url = FirestoreBaseUrl() + "/rooms/" + roomCode.Trim().ToUpperInvariant() + "/publicEvents";
            string body = "{\"fields\":{"
                + StringField("actorUid", identity.Uid) + ","
                + StringField("actorNick", SafeNick(nick)) + ","
                + StringField("kind", allowedKind) + ","
                + StringField("text", cleanText) + ","
                + "\"createdAt\":{\"integerValue\":\"" + nowMs + "\"}"
                + "}}";
            yield return FirestoreWrite(url, "POST", body, identity.IdToken, _ => onSuccess?.Invoke(), onError);
        }

        public IEnumerator StartRemoteVoting(LoboRemoteRoomSnapshot room, LoboFirebaseIdentity host,
            Action onSuccess, Action<string> onError)
        {
            if (room == null || host == null || room.HostUid != host.Uid || string.IsNullOrEmpty(room.UpdateTime))
            {
                onError?.Invoke("Odśwież pokój przed otwarciem głosowania.");
                yield break;
            }
            var baseUrl = FirestoreBaseUrl();
            var roomPath = Uri.UnescapeDataString(new Uri(baseUrl).AbsolutePath.Substring("/v1/".Length)) + "/rooms/" + room.Code;
            var writes = new List<string>();
            foreach (var p in room.Players)
            {
                if (p == null || string.IsNullOrEmpty(p.Uid)) continue;
                writes.Add("{\"delete\":\"" + Esc(roomPath + "/votes/" + p.Uid) + "\"}");
            }
            var roomFields = StringField("phase", "vote")
                + ",\"voteRound\":{\"integerValue\":\"1\"}"
                + ",\"tieBreakerCandidates\":{\"arrayValue\":{}}";
            writes.Add("{\"update\":{\"name\":\"" + Esc(roomPath) + "\",\"fields\":{" + roomFields
                + "}},\"updateMask\":{\"fieldPaths\":[\"phase\",\"voteRound\",\"tieBreakerCandidates\"]},"
                + "\"currentDocument\":{\"updateTime\":\"" + Esc(room.UpdateTime) + "\"}}");
            yield return FirestoreWrite(baseUrl + ":commit", "POST", "{\"writes\":[" + string.Join(",", writes) + "]}",
                host.IdToken, _ => onSuccess?.Invoke(), onError);
        }

        public IEnumerator PublishRemoteRunoff(LoboRemoteRoomSnapshot room, LoboFirebaseIdentity host,
            int nextVoteRound, IEnumerable<string> candidates, Action onSuccess, Action<string> onError)
        {
            if (room == null || host == null || room.HostUid != host.Uid || string.IsNullOrEmpty(room.UpdateTime))
            {
                onError?.Invoke("Odśwież pokój przed rozpoczęciem dogrywki.");
                yield break;
            }
            var baseUrl = FirestoreBaseUrl();
            var roomPath = Uri.UnescapeDataString(new Uri(baseUrl).AbsolutePath.Substring("/v1/".Length)) + "/rooms/" + room.Code;
            var writes = new List<string>();
            var voterIds = new HashSet<string>(room.VotesByUid.Keys, StringComparer.Ordinal);
            foreach (var p in room.Players)
                if (p != null && !string.IsNullOrEmpty(p.Uid)) voterIds.Add(p.Uid);
            foreach (string voterUid in voterIds)
                writes.Add("{\"delete\":\"" + Esc(roomPath + "/votes/" + voterUid) + "\"}");

            var candidateFields = new List<string>();
            foreach (string c in candidates ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(c))
                    candidateFields.Add("{\"stringValue\":\"" + Esc(c.Trim()) + "\"}");
            }
            string arrayValue = candidateFields.Count > 0
                ? "{\"arrayValue\":{\"values\":[" + string.Join(",", candidateFields) + "]}}"
                : "{\"arrayValue\":{}}";
            var roomFields = StringField("phase", "runoff")
                + ",\"voteRound\":{\"integerValue\":\"" + Math.Max(2, nextVoteRound) + "\"}"
                + ",\"tieBreakerCandidates\":" + arrayValue;
            writes.Add("{\"update\":{\"name\":\"" + Esc(roomPath) + "\",\"fields\":{" + roomFields
                + "}},\"updateMask\":{\"fieldPaths\":[\"phase\",\"voteRound\",\"tieBreakerCandidates\"]},"
                + "\"currentDocument\":{\"updateTime\":\"" + Esc(room.UpdateTime) + "\"}}");
            yield return FirestoreWrite(baseUrl + ":commit", "POST", "{\"writes\":[" + string.Join(",", writes) + "]}",
                host.IdToken, _ => onSuccess?.Invoke(), onError);
        }

        public IEnumerator PublishRemoteFinale(LoboRemoteRoomSnapshot room, LoboFirebaseIdentity host,
            LoboFinaleResponse finale, Action onSuccess, Action<string> onError)
        {
            if (room == null || host == null || finale == null || room.HostUid != host.Uid || string.IsNullOrEmpty(room.UpdateTime))
            {
                onError?.Invoke("Nie można teraz opublikować finału pokoju.");
                yield break;
            }
            var fields=new Dictionary<string,object>{{"phase","finale"},{"finale",LoboFirestoreWire.ParseObject(JsonUtility.ToJson(finale))}};
            yield return CommitCanonicalRoomFields(room,host,fields,onSuccess,onError);
        }

        public IEnumerator AppendRemoteSealedLeaks(string roomCode, LoboFirebaseIdentity host,
            LoboSealedLeakEntry[] leaks, Action onSuccess, Action<string> onError)
        {
            if (!IsValidRoomCode(roomCode) || host == null || leaks == null || leaks.Length == 0)
            {
                onSuccess?.Invoke();
                yield break;
            }
            string baseUrl = FirestoreBaseUrl();
            string roomPath = Uri.UnescapeDataString(new Uri(baseUrl).AbsolutePath.Substring("/v1/".Length))
                + "/rooms/" + roomCode.Trim().ToUpperInvariant();
            var byTarget = new Dictionary<string, List<LoboSealedLeakEntry>>(StringComparer.Ordinal);
            foreach (var leak in leaks)
            {
                if (leak == null || string.IsNullOrEmpty(leak.targetUid) || string.IsNullOrEmpty(leak.blob)) continue;
                if (!byTarget.TryGetValue(leak.targetUid, out var list))
                    byTarget[leak.targetUid] = list = new List<LoboSealedLeakEntry>();
                list.Add(leak);
            }
            if (byTarget.Count == 0) { onSuccess?.Invoke(); yield break; }

            var writes = new List<string>();
            foreach (var kv in byTarget)
            {
                var elements = new List<string>();
                foreach (var entry in kv.Value)
                {
                    elements.Add("{\"mapValue\":{\"fields\":{"
                        + StringField("id", entry.id ?? "") + ","
                        + "\"round\":{\"integerValue\":\"" + Math.Max(1, entry.round) + "\"},"
                        + StringField("blob", entry.blob)
                        + "}}}");
                }
                string docPath = roomPath + "/secrets/" + kv.Key;
                writes.Add("{\"transform\":{\"document\":\"" + Esc(docPath) + "\",\"fieldTransforms\":[{\"fieldPath\":\"sealedLeaks\",\"appendMissingElements\":{\"values\":[" + string.Join(",", elements) + "]}}]}}");
            }
            yield return FirestoreWrite(baseUrl + ":commit", "POST", "{\"writes\":[" + string.Join(",", writes) + "]}",
                host.IdToken, _ => onSuccess?.Invoke(), onError);
        }

        public IEnumerator PostRemoteAction(string roomCode, LoboFirebaseIdentity identity,
            string nick, string kind, string targetUid, string text, int round, Action onSuccess, Action<string> onError)
        {
            if (!IsValidRoomCode(roomCode) || identity == null || !HasProjectId)
            {
                onError?.Invoke("Brak sesji pokoju do wysłania akcji.");
                yield break;
            }
            string cleanText = (text ?? "").Trim();
            if (string.IsNullOrEmpty(cleanText))
            {
                onError?.Invoke("Wpisz krótki opis akcji.");
                yield break;
            }
            if (cleanText.Length > 200) cleanText = cleanText.Substring(0, 200);
            string allowedKind = kind == "report" || kind == "sabotage" || kind == "leak"
                || kind == "ability" || kind == "item" || kind == "note" ? kind : "note";
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            int safeRound = Mathf.Clamp(round, 1, 5);
            string url = FirestoreBaseUrl() + "/rooms/" + roomCode.Trim().ToUpperInvariant() + "/actions";
            string targetField = !string.IsNullOrWhiteSpace(targetUid)
                ? StringField("targetUid", targetUid.Trim().Length <= 128 ? targetUid.Trim() : targetUid.Trim().Substring(0, 128)) + ","
                : "";
            string body = "{\"fields\":{"
                + StringField("fromUid", identity.Uid) + ","
                + StringField("fromNick", SafeNick(nick)) + ","
                + StringField("kind", allowedKind) + ","
                + targetField
                + StringField("text", cleanText) + ","
                + "\"round\":{\"integerValue\":\"" + safeRound + "\"},"
                + "\"processed\":{\"booleanValue\":false},"
                + "\"createdAt\":{\"integerValue\":\"" + nowMs + "\"}"
                + "}}";
            yield return FirestoreWrite(url, "POST", body, identity.IdToken, _ => onSuccess?.Invoke(), onError);
        }

        public IEnumerator MarkPlayerAbilityUsed(string roomCode, LoboFirebaseIdentity identity, Action onSuccess, Action<string> onError)
        {
            if (!IsValidRoomCode(roomCode) || identity == null || !HasProjectId)
            {
                onError?.Invoke("Brak sesji Firebase.");
                yield break;
            }
            string url = FirestoreBaseUrl() + "/rooms/" + roomCode.Trim().ToUpperInvariant()
                + "/players/" + UnityWebRequest.EscapeURL(identity.Uid)
                + "?updateMask.fieldPaths=abilityUsed";
            string body = "{\"fields\":{\"abilityUsed\":{\"booleanValue\":true}}}";
            yield return FirestoreWrite(url, "PATCH", body, identity.IdToken, _ => onSuccess?.Invoke(), onError);
        }

        public IEnumerator FlushRemoteActions(LoboRemoteRoomSnapshot room, LoboFirebaseIdentity host,
            IEnumerable<LoboRemoteAction> pending, int nextTension, Action onSuccess, Action<string> onError)
        {
            if (room == null || host == null || room.HostUid != host.Uid)
            {
                onError?.Invoke("Tylko gospodarz może przetwarzać kolejkę akcji.");
                yield break;
            }
            var baseUrl = FirestoreBaseUrl();
            var roomPath = Uri.UnescapeDataString(new Uri(baseUrl).AbsolutePath.Substring("/v1/".Length)) + "/rooms/" + room.Code;
            var writes = new List<string>();
            foreach (var action in pending ?? Array.Empty<LoboRemoteAction>())
            {
                if (action == null || string.IsNullOrEmpty(action.ActionId) || action.Processed) continue;
                writes.Add("{\"update\":{\"name\":\"" + Esc(roomPath + "/actions/" + action.ActionId)
                    + "\",\"fields\":{\"processed\":{\"booleanValue\":true}}},\"updateMask\":{\"fieldPaths\":[\"processed\"]}}");
            }
            if (writes.Count == 0)
            {
                onSuccess?.Invoke();
                yield break;
            }
            int clampedTension = Mathf.Clamp(nextTension, 0, 100);
            writes.Add("{\"update\":{\"name\":\"" + Esc(roomPath)
                + "\",\"fields\":{\"tension\":{\"integerValue\":\"" + clampedTension + "\"}}},\"updateMask\":{\"fieldPaths\":[\"tension\"]}}");
            yield return FirestoreWrite(baseUrl + ":commit", "POST", "{\"writes\":[" + string.Join(",", writes) + "]}",
                host.IdToken, _ => onSuccess?.Invoke(), onError);
        }

        public IEnumerator FetchOwnRemoteSecretEnvelope(string code, LoboFirebaseIdentity identity, string gameId,
            Action<LoboRemoteSecretEnvelope> onSuccess, Action<string> onError)
        {
            if (!IsValidRoomCode(code))
            {
                onError("Nieprawidłowy kod pokoju.");
                yield break;
            }
            var url = FirestoreBaseUrl() + "/rooms/" + code + "/secrets/" + UnityWebRequest.EscapeURL(identity.Uid);
            yield return FirestoreGet(url, identity.IdToken, json =>
            {
                var sealedRole = ExtractStringField(json, "sealedRole");
                if (ExtractStringField(json, "gameId") != gameId || string.IsNullOrEmpty(sealedRole))
                {
                    onError("Brak roli dla tej sprawy.");
                    return;
                }
                var envelope = new LoboRemoteSecretEnvelope
                {
                    GameId = gameId,
                    SealedRole = sealedRole,
                    SealedLeaks = ExtractSealedLeaks(json)
                };
                onSuccess?.Invoke(envelope);
            }, onError);
        }

        public IEnumerator FetchOwnRemoteRole(string code, LoboFirebaseIdentity identity, string gameId,
            Action<string> onSuccess, Action<string> onError)
        {
            yield return FetchOwnRemoteSecretEnvelope(code, identity, gameId, env => onSuccess?.Invoke(env.SealedRole), onError);
        }

        public IEnumerator UpdateRemoteRoomPhase(
            string roomCode,
            LoboFirebaseIdentity hostIdentity,
            string phase,
            int round,
            string caseTitle,
            Action onSuccess,
            Action<string> onError)
        {
            string code = (roomCode ?? "").Trim().ToUpperInvariant();
            string url = FirestoreBaseUrl() + "/rooms/" + code
                + "?updateMask.fieldPaths=phase&updateMask.fieldPaths=round&updateMask.fieldPaths=caseTitle";
            string body = "{\"fields\":{"
                + "\"phase\":{\"stringValue\":\"" + Esc(phase) + "\"},"
                + "\"round\":{\"integerValue\":\"" + Math.Max(1, round) + "\"},"
                + "\"caseTitle\":{\"stringValue\":\"" + Esc(caseTitle ?? "") + "\"}"
                + "}}";
            yield return FirestoreWrite(url, "PATCH", body, hostIdentity.IdToken, _ => onSuccess?.Invoke(), onError);
        }

        public IEnumerator SubmitRemoteVote(
            string roomCode,
            LoboFirebaseIdentity identity,
            string targetUid,
            Action onSuccess,
            Action<string> onError,
            IDictionary<string,int> answers=null)
        {
            string code = (roomCode ?? "").Trim().ToUpperInvariant();
            if(identity==null||!IsValidRoomCode(code)||answers!=null&&(answers.Count>5||answers.Any(k=>string.IsNullOrEmpty(k.Key)||k.Key.Length>128||k.Value<0||k.Value>3)))
            {onError?.Invoke("Nieprawidłowa karta głosowania.");yield break;}
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string url = FirestoreBaseUrl() + "/rooms/" + code + "/votes/" + UnityWebRequest.EscapeURL(identity.Uid);
            var map=new List<string>();
            if(answers!=null)foreach(var pair in answers)map.Add("\""+Esc(pair.Key)+"\":{\"integerValue\":\""+pair.Value+"\"}");
            string body = "{\"fields\":{"
                + "\"targetUid\":{\"stringValue\":\"" + Esc(targetUid ?? "") + "\"},"
                + "\"answers\":{\"mapValue\":{\"fields\":{"+string.Join(",",map)+"}}},"
                + "\"updatedAt\":{\"integerValue\":\"" + nowMs + "\"}"
                + "}}";
            yield return FirestoreWrite(url, "PATCH", body, identity.IdToken, _ => onSuccess?.Invoke(), onError);
        }

        private IEnumerator UpsertRemotePlayer(
            string code,
            LoboFirebaseIdentity identity,
            string nick,
            bool isHost,
            bool isSpectator,
            Action<string> onError)
        {
            string url = FirestoreBaseUrl() + "/rooms/" + code + "/players/" + UnityWebRequest.EscapeURL(identity.Uid);
            string body = "{\"fields\":{"
                + "\"uid\":{\"stringValue\":\"" + Esc(identity.Uid) + "\"},"
                + "\"nick\":{\"stringValue\":\"" + Esc(nick) + "\"},"
                + "\"isHost\":{\"booleanValue\":" + (isHost ? "true" : "false") + "},"
                + "\"isSpectator\":{\"booleanValue\":" + (isSpectator ? "true" : "false") + "},"
                + "\"itemUsed\":{\"booleanValue\":false},"
                + "\"abilityUsed\":{\"booleanValue\":false}"
                + "}}";
            yield return FirestoreWrite(url, "PATCH", body, identity.IdToken, _ => { }, onError);
        }

        private IEnumerator FirestoreGet(string url, string idToken, Action<string> onSuccess, Action<string> onError)
        {
            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = 20;
                request.SetRequestHeader("Accept", "application/json");
                if (!string.IsNullOrWhiteSpace(idToken))
                    request.SetRequestHeader("Authorization", "Bearer " + idToken.Trim());
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    onError?.Invoke("Firestore " + request.responseCode);
                    yield break;
                }
                onSuccess?.Invoke(request.downloadHandler.text);
            }
        }

        private IEnumerator FirestoreWrite(string url, string method, string jsonBody, string idToken, Action<string> onSuccess, Action<string> onError)
        {
            byte[] body = Encoding.UTF8.GetBytes(jsonBody);
            using (var request = new UnityWebRequest(url, method))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = 20;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Accept", "application/json");
                if (!string.IsNullOrWhiteSpace(idToken))
                    request.SetRequestHeader("Authorization", "Bearer " + idToken.Trim());
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    onError?.Invoke("Firestore " + request.responseCode + (request.responseCode==403?": brak uprawnień do tej operacji w pokoju.":request.responseCode==409?": stan pokoju zmienił się. Odśwież go i spróbuj ponownie.":request.responseCode==401?": sesja wymaga odnowienia.":": nie udało się zapisać zmiany."));
                    yield break;
                }
                onSuccess?.Invoke(request.downloadHandler.text);
            }
        }

        private static string SafeNick(string value)
        {
            string trimmed = string.IsNullOrWhiteSpace(value) ? "Śledczy" : value.Trim();
            return trimmed.Length <= 40 ? trimmed : trimmed.Substring(0, 40);
        }

        private static string Esc(string value)
        {
            return (value ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ").Replace("\r", "");
        }

        private static string ExtractStringField(string json, string field)
        {
            Match m = Regex.Match(json ?? "", "\"" + Regex.Escape(field) + "\"\\s*:\\s*\\{\\s*\"stringValue\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : "";
        }

        private static bool ExtractBoolField(string json, string field)
        {
            Match m = Regex.Match(json ?? "", "\"" + Regex.Escape(field) + "\"\\s*:\\s*\\{\\s*\"booleanValue\"\\s*:\\s*(true|false)");
            return m.Success && m.Groups[1].Value == "true";
        }

        private static int ExtractIntField(string json, string field, int fallback)
        {
            Match m = Regex.Match(json ?? "", "\"" + Regex.Escape(field) + "\"\\s*:\\s*\\{\\s*\"integerValue\"\\s*:\\s*\"?(-?\\d+)\"?");
            int parsed;
            return m.Success && int.TryParse(m.Groups[1].Value, out parsed) ? parsed : fallback;
        }

        private static long ExtractLongField(string json, string field, long fallback)
        {
            Match m = Regex.Match(json ?? "", "\"" + Regex.Escape(field) + "\"\\s*:\\s*\\{\\s*\"integerValue\"\\s*:\\s*\"?(-?\\d+)\"?");
            long parsed;
            return m.Success && long.TryParse(m.Groups[1].Value, out parsed) ? parsed : fallback;
        }

        private static List<string> ExtractStringArrayField(string json, string field)
        {
            var list = new List<string>();
            Match outer = Regex.Match(json ?? "",
                "\"" + Regex.Escape(field) + "\"\\s*:\\s*\\{\\s*\"arrayValue\"\\s*:\\s*\\{(?:\\s*\"values\"\\s*:\\s*\\[([\\s\\S]*?)\\])?\\s*\\}\\s*\\}");
            if (!outer.Success || string.IsNullOrEmpty(outer.Groups[1].Value)) return list;
            foreach (Match item in Regex.Matches(outer.Groups[1].Value, "\"stringValue\"\\s*:\\s*\"([^\"]*)\""))
            {
                if (!string.IsNullOrEmpty(item.Groups[1].Value))
                    list.Add(item.Groups[1].Value);
            }
            return list;
        }

        private static List<LoboSealedLeakEntry> ExtractSealedLeaks(string json)
        {
            var leaks = new List<LoboSealedLeakEntry>();
            Match outer = Regex.Match(json ?? "",
                "\"sealedLeaks\"\\s*:\\s*\\{\\s*\"arrayValue\"\\s*:\\s*\\{(?:\\s*\"values\"\\s*:\\s*\\[([\\s\\S]*?)\\])?\\s*\\}\\s*\\}");
            if (!outer.Success || string.IsNullOrEmpty(outer.Groups[1].Value)) return leaks;
            foreach (Match item in Regex.Matches(outer.Groups[1].Value, "\"mapValue\"\\s*:\\s*\\{\\s*\"fields\"\\s*:\\s*\\{([\\s\\S]*?)\\}\\s*\\}"))
            {
                string chunk = item.Groups[1].Value;
                string blob = ExtractStringField(chunk, "blob");
                if (string.IsNullOrEmpty(blob)) continue;
                leaks.Add(new LoboSealedLeakEntry
                {
                    id = ExtractStringField(chunk, "id"),
                    round = ExtractIntField(chunk, "round", 1),
                    blob = blob
                });
            }
            return leaks;
        }
    }
}
