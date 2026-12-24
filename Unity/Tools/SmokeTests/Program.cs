using Lobo.Game.Core;
using Lobo.UnityRuntime;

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

Check(LoboClientRules.CanUseEvidence("clue", false, 1, 1, new[]{"clue"}, Array.Empty<string>()), "revealed evidence can be used");
Check(!LoboClientRules.CanUseEvidence("clue", false, 2, 1, new[]{"clue"}, Array.Empty<string>()), "locked evidence cannot be used before its round");
Check(!LoboClientRules.CanUseEvidence("clue", false, 1, 2, new[]{"clue"}, new[]{"clue"}), "burned evidence cannot be reused");
Check(!LoboClientRules.CanUseEvidence("clue", false, 1, 2, Array.Empty<string>(), Array.Empty<string>()), "unrevealed evidence cannot be confronted");
Check(!LoboClientRules.CanRevealEvidence("clue", true, 1, 2, Array.Empty<string>()), "burned card cannot be revealed");
Check(LoboClientRules.CanRequestTwist(4,5,false) && !LoboClientRules.CanRequestTwist(5,5,false), "twist budget has a hard end");
Check(!LoboClientRules.CanRequestTwist(0,5,true), "failed case cannot trigger additional twists");
Check(LoboClientRules.CanScan(0,true,false) && !LoboClientRules.CanScan(1,true,false), "scan is a single-use special ability");
Check(!LoboClientRules.CanScan(0,false,false), "disabled special ability remains disabled");
Check(LoboClientRules.AdvanceRound(5)==6 && LoboClientRules.AdvanceRound(6)==6, "round never exceeds server bounds");
Check(LoboClientRules.MaxInterrogationQuestions == 5, "interrogation history is capped at five prior questions");
Check(!LoboClientRules.CanUseEvidence("clue",false,1,1,null,null), "missing reveal history cannot unlock evidence");
Check(LoboClientRules.CanRevealEvidence("clue",false,1,1,null), "missing burned history does not crash or block a valid clue");
Check(LoboClientRules.StartingActionBudget == 12, "investigation starts with twelve deliberate actions");
Check(LoboClientRules.CanSpendActions(1,1) && !LoboClientRules.CanSpendActions(0,1), "action budget blocks free repeated actions");
Check(LoboClientRules.SpendActions(12,1) == 11 && LoboClientRules.SpendActions(0,1) == 0, "action spending cannot become negative");
Check(!LoboClientRules.CanSpendActions(3,0) && !LoboClientRules.CanSpendActions(3,-1), "zero or negative costs are rejected");
Check(LoboClientRules.UiScale(844,390)>=.8f, "landscape phone retains touch-sized controls");
Check(!LoboClientRules.TwoColumns(390,LoboClientRules.UiScale(390,844)), "portrait phone uses one column");
Check(LoboClientRules.TwoColumns(1920,LoboClientRules.UiScale(1920,1080)), "desktop uses two columns");
Check(!LoboClientRules.CanFinalizeSolo("solo_action",1,3,40,0,0,false), "action mode cannot skip unplayed scenes");
Check(LoboClientRules.CanFinalizeSolo("solo_action",3,3,90,0,0,false), "action mode completes without suspect selection");
Check(LoboClientRules.CanFinalizeSolo("solo_action",1,3,95,0,0,false), "burned cover ends action mode");
Check(!LoboClientRules.CanFinalizeSolo("solo_interrogate",0,0,0,1,3,false), "interrogation requires all rounds");
Check(LoboClientRules.CanFinalizeSolo("solo_interrogate",0,0,0,3,3,false), "interrogation completes with all sealed answers");
Check(LoboClientRules.InterrogationSeconds(4)==20 && LoboClientRules.InterrogationSeconds(1)==50, "difficulty governs interrogation timer");
Console.WriteLine("LOBO Unity core smoke checks: OK");