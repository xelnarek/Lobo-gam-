using Lobo.UnityRuntime;
using System.Collections;

void Run(IEnumerator job)
{
    while(job.MoveNext()) if(job.Current is IEnumerator child)Run(child);
}
void Check(bool ok,string name)
{
    if(!ok)throw new Exception(name);
    Console.WriteLine("PASS "+name);
}
void Fail(string err)=>throw new Exception("Emulator error "+err.Split(':')[0]);
LoboFirebaseClient Client()
{
    var c=new LoboFirebaseClient();
    c.Configure(new(){apiKey="demo",projectId="demo-lobo"});
    return c;
}
// Do not accept changes that substitute a different user's token.
var fixture=new LoboFirebaseIdentity("same-seat","fixture-token","fixture-refresh",1);
Check(fixture.NeedsRefresh,"short-lived session schedules renewal");
Check(!fixture.RenewSameUser(new FirebaseRefreshResponse{user_id="other-seat",id_token="different",refresh_token="different",expires_in="3600"}) && fixture.IdToken=="fixture-token","mismatched UID renewal is rejected");
var a=Client();
var b=Client();
LoboFirebaseIdentity host=null, guest=null;
Run(a.SignInAnonymously(x=>host=x,Fail));
Run(b.SignInAnonymously(x=>guest=x,Fail));
Check(host.Uid!=guest.Uid,"two anonymous clients");
Check(host.CanRefresh && guest.CanRefresh,"anonymous responses preserve refresh credentials in memory");
LoboRemoteRoomSnapshot room=null,other=null;
Run(a.CreateRemoteRoom(host,"Iga","classic","party_saboteur",x=>room=x,Fail));
string code=room.Code;
Check(LoboFirebaseClient.IsValidRoomCode(code),"invite");
Run(b.JoinRemoteRoom(code,guest,"Olek",x=>other=x,Fail));
void Refresh()=>Run(a.FetchRemoteRoom(code,host,x=>room=x,Fail));
Refresh();
Check(room.Players.Count==2 && other.Players.Count==2,"two active players");
void Denied(Func<Action<string>,IEnumerator> make,string test)
{
    bool refused=false;
    Run(make(e=>refused=e.Contains("403")));
    Check(refused,test);
}
Denied(error=>b.SubmitRemoteVote(code,guest,host.Uid,()=>{},error),"cannot vote in lobby");
var roles=new Dictionary<string,string>{{host.Uid,"host-fixture"},{guest.Uid,"guest-fixture"}};
var dossier=new LoboIntroResponse{gameId="demo",title="Studio B",solutionBlob="fixture"};
Run(a.PublishRemoteCase(room,host,dossier,roles,()=>{},Fail));
b=Client();
Run(b.JoinRemoteRoom(code,guest,"Olek",x=>other=x,Fail));
string originalGuest=guest.Uid;
Run(b.RefreshIdentity(guest,()=>{},Fail));
Check(guest.Uid==originalGuest && !guest.NeedsRefresh,"renewed token preserves the same player identity");
Check(other.Phase=="round" && other.CaseFile.title==dossier.title && other.Players.Count==2 &&
      other.Players.All(p=>!p.IsSpectator),"resume using existing identity");
Run(b.FetchOwnRemoteSecretEnvelope(code,guest,"demo",x=>Check(x.SealedRole==roles[guest.Uid],"guest role"),Fail));
Run(a.FetchOwnRemoteSecretEnvelope(code,host,"demo",x=>Check(x.SealedRole==roles[host.Uid],"host role"),Fail));
Refresh();
var wrongSeat=new LoboFirebaseIdentity(host.Uid,guest.IdToken);
Denied(error=>b.FetchOwnRemoteSecretEnvelope(code,wrongSeat,"demo",_=>{},error),"cannot read another envelope");
var staleRound=room;
Run(a.PublishRemoteRound(room,host,dossier,new LoboTwistResponse{headline="Nowy ślad",narration="Kolejna runda",tensionDelta=5},()=>{},Fail));
Run(b.FetchRemoteRoom(code,guest,x=>other=x,Fail));
Check(other.Round==2 && other.LatestTwist.headline=="Nowy ślad","round committed and received by guest");
bool staleRejected=false;
Run(a.PublishRemoteRound(staleRound,host,dossier,new LoboTwistResponse{headline="Stara runda"},()=>{},e=>staleRejected=true));
Check(staleRejected,"stale room revision cannot overwrite current round");
Refresh();
Run(a.PublishRemoteLiveTwist(room,host,dossier,new LoboTwistResponse{headline="Alarm",narration="Zwrot",tensionDelta=2},()=>{},Fail));
Refresh();Run(b.FetchRemoteRoom(code,guest,x=>other=x,Fail));
Check(other.LatestTwist.headline=="Alarm"&&other.Round==2,"live twist does not advance round");
dossier.evidence=new[]{new LoboEvidence{id="demo-clue",title="Ślad",isRevealed=true}};
Run(a.PublishRemoteEvidence(room,host,dossier,()=>{},Fail));
Refresh();Run(b.FetchRemoteRoom(code,guest,x=>other=x,Fail));
Check(other.CaseFile.evidence.Any(e=>e.id=="demo-clue"&&e.isRevealed),"evidence publication synchronized to guest");
Run(a.StartRemoteVoting(room,host,()=>{},Fail));
Denied(error=>b.SubmitRemoteVote(code,wrongSeat,guest.Uid,()=>{},error),"cannot vote for another seat");
Run(a.SubmitRemoteVote(code,host,guest.Uid,()=>{},Fail));
Run(b.SubmitRemoteVote(code,guest,host.Uid,()=>{},Fail));
Refresh();
Check(room.VotesByUid.Count==2,"two ballots delivered");

// A third late joiner observes but cannot vote; game is finished by the actual host.
var observer=Client();LoboFirebaseIdentity spectator=null;LoboRemoteRoomSnapshot observation=null;
Run(observer.SignInAnonymously(x=>spectator=x,Fail));
Run(observer.JoinRemoteRoom(code,spectator,"Obserwator",x=>observation=x,Fail));
Check(observation.Players.Any(p=>p.Uid==spectator.Uid&&p.IsSpectator),"late join is spectator");
Denied(error=>observer.SubmitRemoteVote(code,spectator,guest.Uid,()=>{},error),"spectator cannot cast ballot");
Refresh();
Run(a.PublishRemoteFinale(room,host,new LoboFinaleResponse{gameId="demo",caseTitle="Studio B",won=true,score=123},()=>{},Fail));
Run(b.FetchRemoteRoom(code,guest,x=>other=x,Fail));
Check(other.Phase=="finale" && other.Finale!=null && other.Finale.won && other.Finale.score==123,"both clients see synchronized finale");
