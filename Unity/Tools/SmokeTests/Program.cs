using Lobo.Game.Core;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException("FAIL: " + message);
    Console.WriteLine("PASS: " + message);
}

var full = new CaseSession();
Check(full.ActionsRemaining == 10, "case starts with a finite action budget");
Check(full.SearchLocation("archive").Success, "archive search reveals financial evidence");
Check(!full.SearchLocation("archive").Success, "a searched location cannot be farmed");
Check(full.SearchLocation("corridor").Success, "service corridor reveals access log");
Check(full.SearchLocation("parking").Success, "parking footage is a separate evidence source");
Check(full.RunForensics().Success, "forensics requires and consumes two independent sources");
Check(full.RebuildTimeline().Success, "timeline reconstruction unlocks a contradiction");
Check(full.Interview("adrian", InterrogationApproach.Calm).Success, "calm interview is a valid tactical choice");
Check(full.Confront("adrian", "access_log").Success, "matching evidence exposes the lie");
var verdict = full.SubmitVerdict(CaseSession.CorrectSuspectId, CaseSession.CorrectMethod, CaseSession.CorrectMotive);
Check(verdict.Success, "verdict can be filed");
Check(full.Result is { CorrectCulprit: true, CorrectMethod: true, CorrectMotive: true }, "correct three-part deduction is recognized");
Check(full.Result!.Score >= 90, "supported correct deduction earns a high score");
Check(!full.SubmitVerdict("lena", CaseSession.CorrectMethod, CaseSession.CorrectMotive).Success, "case cannot be finalized twice");

var pressure = new CaseSession();
var adrian = pressure.GetSuspect("adrian")!;
var cooperationBefore = adrian.Cooperation;
Check(pressure.Interview("adrian", InterrogationApproach.Pressure).Success, "pressure approach executes");
Check(pressure.Heat > 8 && adrian.Cooperation < cooperationBefore, "pressure has a persistent cost");

var bluff = new CaseSession();
Check(bluff.Interview("adrian", InterrogationApproach.Bluff).Success, "unprepared bluff executes");
Check(bluff.Heat > 8 && bluff.PublicTrust < 60, "unsupported bluff damages trust and increases heat");

var falseLead = new CaseSession();
Check(falseLead.SearchLocation("archive").Success, "false-lead test finds ledger");
Check(falseLead.Confront("lena", "ledger").Success, "ledger clears the false lead when used on the right witness");
Check(falseLead.GetSuspect("lena")!.RedHerringCleared, "false lead resolution persists on the suspect");


var rushed = new CaseSession();
Check(rushed.SearchLocation("archive").Success, "rushed case collects only one clue");
Check(
    rushed.SubmitVerdict(CaseSession.CorrectSuspectId, CaseSession.CorrectMethod, CaseSession.CorrectMotive).Success,
    "a player may choose to file an early verdict"
);
Check(rushed.Result!.Score < 80, "early verdict is penalized for a thin evidence file");

var failedConfrontation = new CaseSession();
Check(failedConfrontation.SearchLocation("archive").Success, "failed-confrontation test secures a clue");
int heatBeforeFailure = failedConfrontation.Heat;
Check(failedConfrontation.Confront("roman", "ledger").Success, "wrong target can be confronted");
Check(
    failedConfrontation.GetEvidence("ledger")!.Burned &&
    failedConfrontation.Heat > heatBeforeFailure,
    "wrong confrontation burns the evidence and increases pressure"
);

Console.WriteLine("LOBO Unity core smoke checks: OK");