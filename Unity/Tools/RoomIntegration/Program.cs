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
var a=Client();
var b=Client();
LoboFirebaseIdentity host=null, guest=null;
Run(a.SignInAnonymously(x=>host=x,Fail));
Run(b.SignInAnonymously(x=>guest=x,Fail));
Check(host.Uid!=guest.Uid,"two anonymous clients");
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
Check(other.Phase=="round" && other.CaseFile.title==dossier.title && other.Players.Count==2 &&
      other.Players.All(p=>!p.IsSpectator),"resume using existing identity");
Run(b.FetchOwnRemoteSecretEnvelope(code,guest,"demo",x=>Check(x.SealedRole==roles[guest.Uid],"guest role"),Fail));
Run(a.FetchOwnRemoteSecretEnvelope(code,host,"demo",x=>Check(x.SealedRole==roles[host.Uid],"host role"),Fail));
Refresh();
var wrongSeat=new LoboFirebaseIdentity(host.Uid,guest.IdToken);
Denied(error=>b.FetchOwnRemoteSecretEnvelope(code,wrongSeat,"demo",_=>{},error),"cannot read another envelope");
Run(a.StartRemoteVoting(room,host,()=>{},Fail));
Denied(error=>b.SubmitRemoteVote(code,wrongSeat,guest.Uid,()=>{},error),"cannot vote for another seat");
Run(a.SubmitRemoteVote(code,host,guest.Uid,()=>{},Fail));
Run(b.SubmitRemoteVote(code,guest,host.Uid,()=>{},Fail));
Refresh();
Check(room.VotesByUid.Count==2,"two ballots delivered");
