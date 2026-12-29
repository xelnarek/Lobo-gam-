using Lobo.Game.Core;
using Lobo.UnityRuntime;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException("FAIL: " + message);
    Console.WriteLine("PASS: " + message);
}

// Backup is a local recovery copy, not a second gameplay save or encryption.
const string recoveryFixture="{\"version\":1,\"playerZ\":-125.45,\"estateClues\":31,\"note\":\"Kluska — Łąka\"}";
var recoveryCopy=LoboAdventureRules.EncodeSaveBackup(recoveryFixture);
Check(LoboAdventureRules.TryDecodeSaveBackup(recoveryCopy,out var recovered)&&recovered==recoveryFixture,"snapshot backup round-trips exact Unicode and progress");
Check(!LoboAdventureRules.TryDecodeSaveBackup(recoveryCopy.Substring(0,4)+"00000000"+recoveryCopy.Substring(12),out _),"corrupt snapshot checksum cannot be restored");
Check(!LoboAdventureRules.TryDecodeSaveBackup("not a save",out _)&&!LoboAdventureRules.TryDecodeSaveBackup(recoveryCopy+"!",out _),"malformed backup is ignored");
Check(!LoboAdventureRules.ValidAdventureSnapshot(new LoboAdventureProgress{playerZ=float.NaN})&&!LoboAdventureRules.ValidAdventureSnapshot(new LoboAdventureProgress{version=999})&&LoboAdventureRules.ValidAdventureSnapshot(new LoboAdventureProgress{playerZ=-125.45f}),"legacy v1 locations remain valid; non-finite or unknown snapshots are refused");

// The same panel dimensions used by Unity must fit narrow phones and landscape.
Check(!LoboAdventureUiRules.WideCover(390,844)&&LoboAdventureUiRules.WideCover(844,390),"cover stacks on portrait and splits on landscape");
Check(LoboAdventureUiRules.CoverHeight(844,false)<=355&&LoboAdventureUiRules.CoverHeight(390,true)<=320,"cover gives the live hero scene room without pushing controls off-screen");
foreach(float panelWidth in new[]{260f,300f,320f,390f,540f,1000f}){
    float button=LoboAdventureUiRules.HeaderButtonWidth(panelWidth);
    Check(4*button+20<panelWidth&&button>=45,"all four HUD controls and their gutters fit panel width "+panelWidth);
}
Check(LoboAdventureUiRules.DialogueWidth(390,844)<=366&&LoboAdventureUiRules.DialogueWidth(1000,700)<=640,"dialogue leaves horizontal breathing space on phones and desktop");
Check(LoboAdventureUiRules.DialogueHeightPercent(320)<=92&&LoboAdventureUiRules.DialogueHeightPercent(844)<=63,"dialogue height remains bounded in both orientations");
Check(LoboAdventureUiRules.JournalScrollHeight(1800,390)<=188&&LoboAdventureUiRules.JournalScrollHeight(10,390)>=64,"long journal uses scrolling instead of overflowing the screen");
Check(LoboAdventureUiRules.MissionWidth(1000,700)<=310&&LoboAdventureUiRules.MissionWidth(390,844)==378,"mission HUD remains compact in wide view and fits phone margins");

Check(LoboAdventureRules.TunerLamps(98.4f,0,false)==1&&LoboAdventureRules.TunerLamps(98.4f,.24f,false)==2&&LoboAdventureRules.TunerLamps(98.4f,.5f,false)==3,"tuned cassette shows three consecutive pulses");
Check(LoboAdventureRules.TunerLamps(98.4f,0,true)==3&&LoboAdventureRules.TunerLamps(98.3f,1,true)==0&&LoboAdventureRules.TunerLamps(float.NaN,2,false)==0,"reduced motion is immediate without revealing a false lock");

// Estate atlas must use one measured metre scale and never grant quest access.
var focusScores=new[]{1.9f,1.3f,1.4f};
Check(LoboAdventureUiRules.ChooseTarget(focusScores,0,1,true,true)==-1,"empty view clears even a locked target");
Check(LoboAdventureUiRules.ChooseTarget(focusScores,3,-1,false,false)==1,"initial focus uses nearest aligned visible target");
Check(LoboAdventureUiRules.ChooseTarget(focusScores,3,2,false,false)==2&&LoboAdventureUiRules.ChooseTarget(focusScores,3,0,false,false)==1,"small score fluctuations preserve focus but deliberate aiming changes it");
Check(LoboAdventureUiRules.ChooseTarget(focusScores,3,0,true,false)==0&&LoboAdventureUiRules.ChooseTarget(focusScores,2,2,true,false)==1,"manual choice persists only while available");
Check(LoboAdventureUiRules.ChooseTarget(focusScores,3,2,true,true)==0&&LoboAdventureUiRules.ChooseTarget(focusScores,3,0,false,true)==1,"cycle wraps and advances independently of automatic score");
var focusSave=new LoboAdventureProgress();
string FieldLabel(string id,bool pressed=false)=>LoboAdventureUiRules.FieldAction(id,focusSave,pressed);
Check(FieldLabel("estate-relic15")=="OBEJRZYJ"&&FieldLabel("estate-garage")=="SPRAWDŹ"&&FieldLabel("estate-cine-show")=="SPRAWDŹ","interactions do not offer unavailable items, code entry or projection");
focusSave.metMarek15=true;focusSave.neighborhoodClues=LoboAdventureRules.NeighborhoodAll;focusSave.cinemaBits=7;
Check(FieldLabel("estate-relic15")=="WEŹ"&&FieldLabel("estate-garage")=="WPISZ KOD"&&FieldLabel("estate-cine-show")=="SEANS","requirements update field actions in place");
focusSave.tideInscription=true;focusSave.tideValves=1;
Check(FieldLabel("estate-tide-3")=="SPRAWDŹ"&&FieldLabel("estate-tide-1")=="PRZEKRĘĆ","closed and turnable valves have distinct prompts");
focusSave.dogToPad=true;
Check(FieldLabel("estate-par-pad")=="ODWOŁAJ","scale order changes the action immediately");
focusSave.dogToPad=false;focusSave.dogStay=true;focusSave.parishEvidence=7;
Check(FieldLabel("estate-par-lock",true)=="OTWÓRZ"&&FieldLabel("estate-par-lock",false)=="ODBLOKUJ"&&FieldLabel("estate-par-grate")=="SPRAWDŹ","scale bypass requires occupation and collected key cannot be fetched again");
var leads=new LoboAdventureProgress{estateInitialized=true};
Check(!LoboAdventureMapRules.OpenCases(leads).Any()&&LoboAdventureMapRules.ValidGuide(leads,"case-tide")=="","new game hides undiscovered side cases");
leads.whistlerEaten=true;
leads.atlasGuide=LoboAdventureMapRules.ValidGuide(leads,"case-letter");
Check(leads.atlasGuide=="case-letter"&&LoboAdventureMapRules.CaseStep(leads,leads.atlasGuide).District=="ikar","letter scent sends the player to the second courtyard");
leads.letterStage=1;
var caseSaveOptions=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
leads=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(leads,caseSaveOptions),caseSaveOptions)!;
Check(LoboAdventureMapRules.CaseStep(leads,leads.atlasGuide).District=="estate"&&LoboAdventureMapRules.ValidGuide(leads,leads.atlasGuide)=="case-letter","saved case guide follows the recovered letter back to Halina");
foreach(int outcome in new[]{2,3}){
    leads.letterStage=outcome;
    Check(LoboAdventureMapRules.ValidGuide(leads,leads.atlasGuide)==""&&!LoboAdventureMapRules.OpenCases(leads).Any(),"both letter outcomes clear the tracked case");
}
leads.cinemaBits=2;
Check(LoboAdventureMapRules.CaseStep(leads,"case-cinema").District=="shop","out of order prop pickup preserves missing VHS destination");
leads.cinemaBits=3;
Check(LoboAdventureMapRules.CaseStep(leads,"case-cinema").District=="cellar","last missing prop sends the player to 7C");
leads.cinemaBits=7;
Check(LoboAdventureMapRules.CaseStep(leads,"case-cinema").District=="cinema","all props point to the screening");
leads.parishEvidence=LoboAdventureRules.Till;
Check(LoboAdventureMapRules.CaseStep(leads,"case-parish").District=="church","church lead works even after leaving the parish");
leads.parishEvidence|=LoboAdventureRules.Register;
Check(LoboAdventureMapRules.CaseStep(leads,"case-parish").District=="cemetery","parish guide moves to the cemetery after reading the register");
leads.parishEvidence|=LoboAdventureRules.BrassKey;
Check(LoboAdventureMapRules.CaseStep(leads,"case-parish").District=="cellar","parish guide follows the recovered key");
var districtCases=new LoboAdventureProgress{estateInitialized=true,metMarek15=true,breadLeadStage=1,ikarClues=1,whistlerEaten=true,depositQuestStarted=true,holidayEventStarted=true,grazynaStarted=true,zdzislawStarted=true,damianStarted=true,tomaszQuestStarted=true,parkGoblinFootprintsFound=true,tramBellStage=1,ranchMet=true,parishEvidence=1,covenClues=1,cinemaBits=1,jarStage=1,foundWinder=true};
var openFieldIds=LoboAdventureMapRules.OpenCases(districtCases).ToArray();
Check(openFieldIds.Length==18&&openFieldIds.Distinct().Count()==18&&openFieldIds.All(id=>{
    var step=LoboAdventureMapRules.CaseStep(districtCases,id);
    return !string.IsNullOrEmpty(step.Hint)&&!string.IsNullOrEmpty(step.Title)&&LoboAdventureMapRules.Selectable(districtCases,step.District);
}),"every concurrent case has a distinct guide and reachable district");
districtCases.clockRunning=true;
Check(LoboAdventureMapRules.ValidGuide(districtCases,"case-clock")==""&&LoboAdventureMapRules.CaseStep(districtCases,"case-parcel").District=="ikar","running clock reveals Zenek's unresolved parcel");
districtCases.finaleStarted=true;
Check(!LoboAdventureMapRules.OpenCases(districtCases).Any()&&LoboAdventureMapRules.ValidGuide(districtCases,"case-parcel")==""&&LoboAdventureMapRules.ValidGuide(districtCases,"office")=="office","office chapter cannot point back into closed fields");
// The extended field notebook describes real progression, not merely the old counters.
var journalCinema=new LoboAdventureProgress{estateInitialized=true,cinemaStarted=true,cinemaBits=7,cinemaShown=true,cinemaCuts=1};
Check(LoboAdventureMapRules.CaseStep(journalCinema,"case-cinema").District=="cinema","one cinema cut keeps the second screening active");
journalCinema.cinemaCuts=3;
Check(LoboAdventureMapRules.CaseStep(journalCinema,"case-cinema").District==null&&LoboAdventureRules.TotalSideQuestsDone(journalCinema)==1,"both screenings close the cinema task once");
var journalBus=new LoboAdventureProgress{estateInitialized=true,streetReels=1};
Check(LoboAdventureMapRules.CaseStep(journalBus,"case-line000").District=="ikar","000 signal appears as an open task");
journalBus.line000Ticket=true;
Check(LoboAdventureRules.TotalSideQuestsDone(journalBus)==1&&!LoboAdventureMapRules.OpenCases(journalBus).Contains("case-line000"),"ticket closes the separate 000 task");
var krypta=new LoboAdventureProgress{estateInitialized=true,estateClues=3,cellarRelic=true,shelter13=2};
Check(!LoboAdventureRules.KryptaWitness(krypta,0)&&!LoboAdventureRules.KryptaDoor(krypta,1),"Krypta cannot be entered or shortcut by legacy shelf credit");
Check(LoboAdventureRules.StartKrypta(krypta)&&!LoboAdventureRules.StartKrypta(krypta),"invitation starts exactly once");
Check(LoboAdventureMapRules.CaseStep(krypta,"case-krypta").District=="ikar","first witness is on Ikara");
Check(LoboAdventureRules.KryptaWitness(krypta,0)&&!LoboAdventureRules.KryptaWitness(krypta,0)&&!LoboAdventureRules.KryptaDoor(krypta,1),"one statement cannot unlock the bunker");
Check(LoboAdventureRules.KryptaWitness(krypta,2)&&LoboAdventureRules.KryptaWitness(krypta,1),"three witnesses may be visited in any order");
Check(!LoboAdventureRules.KryptaDoor(krypta,0)&&!LoboAdventureRules.KryptaDoor(krypta,2)&&LoboAdventureRules.KryptaDoor(krypta,1),"only corroborated entrance answer opens");
Check(!LoboAdventureRules.KryptaRelay(krypta,2)&&!LoboAdventureRules.KryptaDecide(krypta,1),"no board or verdict before archive");
Check(LoboAdventureRules.KryptaArchive(krypta)&&!LoboAdventureRules.KryptaArchive(krypta),"archive evidence recorded once");
Check(!LoboAdventureRules.KryptaRelay(krypta,1)&&LoboAdventureRules.KryptaRelay(krypta,2)&&!LoboAdventureRules.KryptaRelay(krypta,3)&&krypta.kryptaRelay==0,"wrong relay resets without reward");
Check(LoboAdventureRules.KryptaRelay(krypta,2)&&LoboAdventureRules.KryptaRelay(krypta,1)&&LoboAdventureRules.KryptaRelay(krypta,3),"correct relay order 2 1 3");
Check(!LoboAdventureRules.KryptaDecide(krypta,1),"the council film must precede the verdict");
krypta.kryptaCouncilSeen=true;
var kryptaJson=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
var kryptaResume=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(krypta,kryptaJson),kryptaJson)!;
Check(kryptaResume.kryptaRelay==3&&kryptaResume.kryptaOpen&&LoboAdventureRules.KryptaDecide(kryptaResume,1)&&!LoboAdventureRules.KryptaDecide(kryptaResume,2),"public outcome persists and cannot be changed");
Check(LoboAdventureRules.KryptaDecide(krypta,2)&&krypta.kryptaEnding==2&&krypta.estateClues==3&&krypta.cellarRelic&&krypta.shelter13==2,"private outcome preserves main clues and legacy relic and secret");
Check(LoboAdventureRules.TaskRows(krypta).Single(r=>r.Id=="case-krypta").Done&&LoboAdventureMapRules.CaseStep(krypta,"case-krypta").District==null,"notebook closes real completed case");
Check(LoboAdventureRules.InKrypta(28,-159)&&!LoboAdventureRules.InKrypta(28,-140),"separate bunker geometry has bounded footprint");
Check(LoboAdventureMapRules.DogPassage(28,-156,0,-140,false).Z==-159,"dog routes through service passage");
Check(LoboAdventureRules.SideQuestCount==26,"ledger covers every currently implemented side task");
var ledgerSecrets=new LoboAdventureProgress{estateSecretFound=true,santaFound=true,parkGoblinRevealed=true,parkFoxCaught=true,line000Ticket=true,whistlerEaten=true,cellarRelic=true,intercomBuzzMask=31,dumpsterRead=true,parkFountainReported=true};
Check(LoboAdventureRules.DiscoveryCount==29&&LoboAdventureRules.TotalDiscoveries(ledgerSecrets)==10,"additional existing secrets are included in the live collection");
var gauge=new LoboAdventureProgress();
Check(LoboAdventureRules.TidePressure(gauge)==0,"dormant relic leaves the gauge idle");
gauge.cellarRelic=true;gauge.tideInscription=true;gauge.metMarek15=true;
Check(LoboAdventureRules.TidePressure(gauge)==3&&LoboAdventureRules.TurnTideValve(gauge,3)==1&&LoboAdventureRules.TidePressure(gauge)==2,"first correct valve drops pressure");
Check(LoboAdventureRules.TurnTideValve(gauge,2)==0&&LoboAdventureRules.TidePressure(gauge)==3,"wrong valve restores full pressure");
Check(LoboAdventureRules.TurnTideValve(gauge,3)==1&&LoboAdventureRules.TurnTideValve(gauge,1)==2&&LoboAdventureRules.TidePressure(gauge)==1,"penultimate pressure mark");
Check(LoboAdventureRules.TurnTideValve(gauge,2)==3&&LoboAdventureRules.TidePressure(gauge)==0&&LoboAdventureRules.FinishTide(gauge,1)&&LoboAdventureRules.TidePressure(gauge)==0,"resolved pressure stays at zero");
var atlasSave=new LoboAdventureProgress{estateInitialized=true};
Check(LoboAdventureMapRules.Places(false).Length==12 && LoboAdventureMapRules.Places(true).Length==2,"atlas has geographic district pins, with a separate office plan");
Check(!LoboAdventureMapRules.Selectable(atlasSave,"station")&&LoboAdventureMapRules.Selectable(atlasSave,"park")&&!LoboAdventureMapRules.Selectable(atlasSave,"office"),"atlas cannot point through locked station gate or to an unavailable chapter");
Check(LoboAdventureMapRules.ObjectiveDistrict(atlasSave,false,false)=="estate","initial objective pin intentionally identifies a district, not the shopping-list coordinates");
Check(LoboAdventureMapRules.ValidGuide(atlasSave,null)==""&&LoboAdventureMapRules.ValidGuide(atlasSave,"lost")==""&&LoboAdventureMapRules.ValidGuide(atlasSave,"station")=="","old, invalid or locked saved pins leave the compass off");
Check(LoboAdventureMapRules.ValidGuide(atlasSave,"ikara15")=="ikara15"&&LoboAdventureMapRules.ValidGuide(atlasSave,"objective")=="objective","manual pins and tracking mode survive save validation");
var towardRamp=LoboAdventureMapRules.DogPassage(10,-63,31,-52,false);
var towardLanding=LoboAdventureMapRules.DogPassage(32,-52,32,-92,false);
var towardExit=LoboAdventureMapRules.DogPassage(24,-49.8f,32,-92,false);
Check(towardRamp.X<18&&towardRamp.Z==-49.8f&&towardLanding.X>27.4f&&towardLanding.Z==-49.8f&&towardExit.X<18,"Kluska takes the cellar landing and stair centreline before heading to the ranch");
Check(LoboAdventureMapRules.DogPassage(28,-86,32,-50,false).Z==-92&&LoboAdventureMapRules.DogPassage(1,-105,-12,-142,false).X==6,"ranch and cemetery scents lead through real gates");
Check(LoboAdventureMapRules.DogPassage(30,-52,31,-47,false).Via==""&&LoboAdventureMapRules.DogPassage(0,37,2,43,true).Z>39,"local cellar search stays inside and office follow respects the turnstile");
atlasSave.estateSolved=true;
Check(LoboAdventureMapRules.Selectable(atlasSave,"station")&&LoboAdventureMapRules.ObjectiveDistrict(atlasSave,false,false)=="station","station waypoint follows the original estate unlock condition");
Check(LoboAdventureMapRules.ObjectiveDistrict(atlasSave,true,false)=="ranch"&&LoboAdventureMapRules.ObjectiveDistrict(atlasSave,false,true)=="shop","atlas follows the same regional objectives used by the HUD");
atlasSave.parishEvidence=LoboAdventureRules.Till|LoboAdventureRules.Register;
Check(LoboAdventureMapRules.ObjectiveDistrict(atlasSave,false,true)=="cemetery","atlas indicates only the cemetery district after the register evidence");
var portrait=LoboAdventureMapRules.Project(0,-90,300,450,false,false);
var east=LoboAdventureMapRules.Project(10,-90,300,450,false,false);
var north=LoboAdventureMapRules.Project(0,-80,300,450,false,false);
Check(Math.Abs((east.X-portrait.X)-(portrait.Y-north.Y))<.001f&&Math.Abs(east.X-portrait.X-10*portrait.Scale)<.001f,"portrait atlas preserves equal metre scale in both axes");
var wide=LoboAdventureMapRules.Project(0,-90,600,240,false,true);
var wideNorth=LoboAdventureMapRules.Project(0,-80,600,240,false,true);
Check(Math.Abs(wideNorth.X-wide.X-10*wide.Scale)<.001f&&Math.Abs(wide.Y-wideNorth.Y)<.001f,"landscape atlas rotates the world without distorting metre scale");
Check(LoboAdventureMapRules.Distance(0,0,3,4)==5&&LoboAdventureMapRules.Bearing(0,0,0,10,1080)=="prosto"&&LoboAdventureMapRules.Bearing(0,0,10,0,-1080)=="w prawo"&&LoboAdventureMapRules.Bearing(0,0,0,-10,0)=="za tobą","waypoint compass supports accumulated camera yaw and real planar distances");
Check(LoboAdventureMapRules.Find(atlasSave,"park",out var parkPin),"park is a public pin");
Check(LoboAdventureMapRules.Find(atlasSave,"ranch",out var ranchPin),"ranch is a public pin");
Check(LoboAdventureMapRules.Find(atlasSave,"cellar",out var cellarPin),"residential destination is a public pin");
var gateStep=LoboAdventureMapRules.NextPassage(-6,-34,parkPin,false);
Check(gateStep.X==0&&gateStep.Z> -37.4f&&gateStep.Via!="","guidance first aligns player to the real gap in the first courtyard wall");
var parishStep=LoboAdventureMapRules.NextPassage(-5,-108,cellarPin,false);
Check(parishStep.X==6&&parishStep.Z> -112.35f,"parish waypoint directs player through eastern gap behind park");
Check(LoboAdventureMapRules.Find(atlasSave,"estate",out var estatePin),"estate remains a public pin");
var reverseStep=LoboAdventureMapRules.NextPassage(-10,-142,estatePin,false);
Check(reverseStep.X==6&&reverseStep.Z< -112.35f,"reverse exploration crosses the nearby parish gate before the distant estate gate");
Check(LoboAdventureMapRules.Find(atlasSave,"ikara15",out var ikarPin),"Ikara 15 has a distinct atlas pin from Klatka 7C");
Check(LoboAdventureRules.InIkar15(34,-48)&&!LoboAdventureRules.InIkar15(34,-92),"east branches use independent bounds");
var outCellar=LoboAdventureMapRules.NextPassage(34,-48,ranchPin,false);
var outRanch=LoboAdventureMapRules.NextPassage(33,-92,ikarPin,false);
Check(outCellar.Z==-49.8f&&outCellar.X>27&&outRanch.Z==-92&&outRanch.X<19,"route across eastern branches exits the correct gate first");
Check(LoboAdventureMapRules.NextPassage(12,-54,ikarPin,false).X<19&&LoboAdventureMapRules.NextPassage(17,-49.8f,ikarPin,false).X>19,"align with the narrow stairwell before entering");
Check(LoboAdventureMapRules.NextPassage(20,-49.8f,parkPin,false).X<19,"stairwell exit leads back outside");
Check(LoboAdventureMapRules.ObjectiveDistrict(atlasSave,false,false,true)=="ikara15"&&LoboAdventureMapRules.ObjectiveDistrict(new LoboAdventureProgress{tideEnding=2},false,false,true)=="ikar","completed basement objective leads outside");
var task15=new LoboAdventureProgress();
Check(LoboAdventureMapRules.BasementTask(task15).Contains("tatę"),"basement task starts at Marek");
task15.metMarek15=true;
Check(LoboAdventureMapRules.BasementTask(task15).Contains("znalezisko"),"Marek directs the player to the relic");
task15.cellarRelic=true;task15.tideInscription=true;task15.tideValves=2;
Check(LoboAdventureMapRules.BasementTask(task15).Contains("2/3"),"valve HUD restores partial progress");
task15.tideValves=3;
Check(LoboAdventureMapRules.BasementTask(task15).Contains("Marka"),"completed valves lead back to Marek");
Check(LoboAdventureUiRules.HeaderTitle(300)==""&&LoboAdventureUiRules.HeaderTitle(370)=="LOBO"&&LoboAdventureUiRules.HeaderTitle(540)=="LOBO / 3D","HUD reserves enough room for primary controls before showing long branding");
var ranchStep=LoboAdventureMapRules.NextPassage(12,-85,ranchPin,false);
var ranchInterior=LoboAdventureMapRules.NextPassage(27,-92,ranchPin,false);
Check(ranchInterior.Via==""&&ranchInterior.X==ranchPin.X&&ranchInterior.Z==ranchPin.Z,"inside ranch navigation leads to destination rather than back to gate");
Check(ranchStep.Z==-92&&ranchStep.X<19,"ranch waypoint directs player toward actual western gate rather than fence");
atlasSave.finaleStarted=true;
Check(!LoboAdventureMapRules.Selectable(atlasSave,"park")&&!LoboAdventureMapRules.Selectable(atlasSave,"waiting")&&LoboAdventureMapRules.ObjectiveDistrict(atlasSave,false,false)=="office","office map hides the departed estate and prevents pointing into locked waiting room");
atlasSave.finaleGateOpened=true;
Check(LoboAdventureMapRules.Selectable(atlasSave,"waiting")&&LoboAdventureMapRules.ObjectiveDistrict(atlasSave,false,false)=="waiting","office waypoint unlocks only through real finale progress");

var adventure = new LoboAdventureProgress();
Check(LoboAdventureRules.Objective(adventure).Contains("Otwórz drzwi"), "adventure begins with the station entrance objective");
adventure.entryOpened = true;
Check(LoboAdventureRules.Objective(adventure).Contains("bezpiecznik"), "adventure next directs the player to the fuse");
Check(!LoboAdventureRules.RestorePower(adventure), "adventure breaker rejects a missing fuse");
Check(LoboAdventureRules.Collect(adventure, "fuse") && !LoboAdventureRules.Collect(adventure, "fuse"), "adventure clue can only be collected once");
Check(!LoboAdventureRules.TuneRadio(adventure, 98.4f), "adventure radio is locked before power and both clues");
Check(LoboAdventureRules.RestorePower(adventure), "adventure power can be restored after collecting the fuse");
Check(!LoboAdventureRules.RestorePower(adventure), "adventure power restore cannot be repeated");
Check(LoboAdventureRules.Collect(adventure, "maintenance-log"), "adventure maintenance log is collectible");
Check(LoboAdventureRules.Collect(adventure, "cassette"), "adventure cassette is collectible");
Check(LoboAdventureRules.ClueCount(adventure) == 3 && LoboAdventureRules.CanTuneRadio(adventure), "adventure radio unlocks only after all three prerequisites");
Check(!LoboAdventureRules.TuneRadio(adventure, 97.0f), "adventure radio rejects the wrong frequency");
Check(LoboAdventureRules.TuneRadio(adventure, 98.4f), "adventure radio accepts 98.4 MHz");
Check(LoboAdventureRules.OpenArchive(adventure) && !LoboAdventureRules.OpenArchive(adventure), "adventure archive opens once after a successful tune");
Check(LoboAdventureRules.Complete(adventure) && !LoboAdventureRules.Complete(adventure), "adventure finale can only complete once");
Check(LoboAdventureRules.Objective(adventure).Contains("zamknięta"), "adventure save reports the completed chapter");
var deniedFinale=new LoboAdventureProgress();
Check(!LoboAdventureRules.StartFinale(deniedFinale)&&!LoboAdventureRules.RecordFinaleClue(deniedFinale,1),"finale locked until station chapter is complete");
Check(LoboAdventureRules.CanEnterFinale(adventure)&&!LoboAdventureRules.CanEnterFinale(deniedFinale),"explicit travel is available only after station completion");
var oldStation = new LoboAdventureProgress{completed=true,estateInitialized=true,estateSolved=true,estateClues=31,playerX=3.1f,playerZ=2.2f,garageUnlocked=true,foundWinder=true};
var oldStationJson=System.Text.Json.JsonSerializer.Serialize(oldStation,new System.Text.Json.JsonSerializerOptions{IncludeFields=true});
var resumedStation=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(oldStationJson,new System.Text.Json.JsonSerializerOptions{IncludeFields=true})!;
Check(LoboAdventureRules.CanEnterFinale(resumedStation)&&!resumedStation.finaleStarted&&resumedStation.playerX==3.1f&&resumedStation.playerZ==2.2f,"completed station reload preserves position and leaves optional paths available");
Check(LoboAdventureRules.FinaleTravelHint(resumedStation).Contains("Zenka")&&!resumedStation.finaleStarted,"travel warning explains how to unlock the third ending without mutating progress");
Check(LoboAdventureRules.ClaimParcel(resumedStation,1)&&LoboAdventureRules.WindClock(resumedStation,10)&&LoboAdventureRules.CanRefundTime(resumedStation),"third ending prerequisites still achievable after completing station");
Check(LoboAdventureRules.FinaleTravelHint(resumedStation).Contains("gotowy")&&LoboAdventureRules.StartFinale(resumedStation)&&!LoboAdventureRules.CanEnterFinale(resumedStation),"explicit travel locks once and preserves optional outcome");
Check(LoboAdventureRules.CanRefundTime(resumedStation),"explicit travel retains eligible refund");
adventure.atlasGuide="park";
Check(LoboAdventureRules.StartFinale(adventure)&&adventure.atlasGuide==""&&!LoboAdventureRules.StartFinale(adventure),"explicit completed station travel enters office once without replaying");
Check(adventure.playerZ==LoboAdventureRules.FinaleSpawnZ&&!LoboAdventureRules.CampaignFinished(adventure),"office has its own resumable location");
Check(!LoboAdventureRules.OpenFinaleGate(adventure,0)&&!LoboAdventureRules.FinishFinale(adventure,1),"no bypass of office witnesses or gate");
foreach(int clue in new[]{1,2,4})Check(LoboAdventureRules.RecordFinaleClue(adventure,clue),"office clue retained");
Check(!LoboAdventureRules.RecordFinaleClue(adventure,4)&&!LoboAdventureRules.OpenFinaleGate(adventure,1)&&adventure.finaleMistakes==1,"wrong form retries without losing evidence");
Check(LoboAdventureRules.OpenFinaleGate(adventure,0)&&!LoboAdventureRules.OpenFinaleGate(adventure,0),"correct document releases physical waiting-room gate once");
Check(LoboAdventureRules.FinishFinale(adventure,1)&&LoboAdventureRules.CampaignFinished(adventure)&&!LoboAdventureRules.FinishFinale(adventure,2),"public-report ending persisted and cannot be overwritten");
var privateEnding=new LoboAdventureProgress{completed=true};LoboAdventureRules.StartFinale(privateEnding);
foreach(int clue in new[]{1,2,4})LoboAdventureRules.RecordFinaleClue(privateEnding,clue);
LoboAdventureRules.OpenFinaleGate(privateEnding,0);
Check(LoboAdventureRules.FinishFinale(privateEnding,2)&&privateEnding.finaleEnding==2&&LoboAdventureRules.JournalEntries(privateEnding).Any(x=>x.Contains("prywatnym archiwum")),"private ending has distinct persistent journal outcome");
var combatAdventure = new LoboAdventureProgress { entryOpened=true, fuseCollected=true, powerRestored=true, maintenanceLogCollected=true, cassetteCollected=true, radioTuned=true };
LoboAdventureRules.InitializeCombat(combatAdventure);
Check(!LoboAdventureRules.CombatCleared(combatAdventure) && !LoboAdventureRules.OpenArchive(combatAdventure), "archive awaits two threats");
Check(LoboAdventureRules.ApplyDamage(combatAdventure,22,true)==100, "dodge prevents hit");
Check(LoboAdventureRules.ApplyDamage(combatAdventure,22,false)==78, "unguarded hit reduces health");
Check(LoboAdventureRules.MarkDefeated(combatAdventure,0) && !LoboAdventureRules.MarkDefeated(combatAdventure,0), "enemy reward not duplicated");
LoboAdventureRules.RecoverCheckpoint(combatAdventure);
Check(combatAdventure.health==100 && combatAdventure.cassetteCollected && combatAdventure.defeatedMask==1, "checkpoint preserves clues and defeated enemies");
Check(LoboAdventureRules.MarkDefeated(combatAdventure,1) && LoboAdventureRules.OpenArchive(combatAdventure), "two defeated enemies unlock finale");
LoboAdventureRules.InitializeCombat(adventure);
Check(LoboAdventureRules.CombatCleared(adventure), "existing completed adventure save remains compatible");
Check(LoboAdventureRules.HudScale(360,640)<=1f&&LoboAdventureRules.HudScale(320,480)<1f,"small phone caps adventure HUD");
Check(LoboAdventureRules.HudScale(844,390)==1f&&LoboAdventureRules.HudScale(1220,2278)<=1.05f,"orientation and resolution-independent HUD scale cap");
Check(LoboAdventureRules.AdventureFrameStep(.016f)==.016f,"normal adventure frame keeps motion timing");
Check(LoboAdventureRules.AdventureFrameStep(3f)==.10f&&LoboAdventureRules.AdventureFrameStep(float.NaN)==0f&&LoboAdventureRules.AdventureFrameStep(-1f)==0f,"browser stalls cannot become a large physics step");
float footTravel=0;
Check(!LoboAdventureRules.AdvanceAdventureFootstep(ref footTravel,.36f,.15f,true),"short actual displacement cannot trigger a premature footstep");
Check(!LoboAdventureRules.AdvanceAdventureFootstep(ref footTravel,.36f,.15f,true),"sub-stride movement accumulates across frames");
Check(LoboAdventureRules.AdvanceAdventureFootstep(ref footTravel,.36f,.15f,true)&&footTravel<.1f,"one completed walking stride triggers one footfall");
Check(!LoboAdventureRules.AdvanceAdventureFootstep(ref footTravel,0f,.15f,true)&&footTravel==0,"standing against a wall remains quiet");
footTravel=.8f;Check(!LoboAdventureRules.AdvanceAdventureFootstep(ref footTravel,.4f,.1f,false)&&footTravel==0,"airborne movement cannot create footsteps");
footTravel=.8f;Check(!LoboAdventureRules.AdvanceAdventureFootstep(ref footTravel,2f,.1f,true)&&footTravel==0,"teleport or ground recovery cannot trigger a burst of footsteps");
Check(LoboAdventureRules.AdventureSoftSurface(5,-80)&&!LoboAdventureRules.AdventureSoftSurface(0,-80),"park grass and main pavement have different sounds");
Check(!LoboAdventureRules.AdventureSoftSurface(10,-102)&&LoboAdventureRules.AdventureSoftSurface(30,-95)&&!LoboAdventureRules.AdventureSoftSurface(30,-92),"park square and ranch crossing remain hard surfaces");

Check(LoboAdventureRules.AdventureSaveXLimit(-54,false)==18f&&LoboAdventureRules.AdventureSaveXLimit(-30,false)==8f&&LoboAdventureRules.AdventureSaveXLimit(36,true)==6.5f,"save width follows actual courtyard and finale bounds");
var stillTouch=LoboAdventureRules.TouchVector(1,1,50);
Check(stillTouch.X==0 && stillTouch.Y==0,"touch deadzone prevents drifting");
var diagonalTouch=LoboAdventureRules.TouchVector(100,-100,50);
Check(Math.Abs(diagonalTouch.X*diagonalTouch.X+diagonalTouch.Y*diagonalTouch.Y-1)<.001f&&diagonalTouch.Y>0,"touch diagonal capped at one and screen up is forward");
foreach(float radius in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity,0f,-1f}){
 var invalid=LoboAdventureRules.TouchVector(10,10,radius);Check(invalid.X==0&&invalid.Y==0,"invalid touch radius returns neutral rather than NaN");
}
var extremeTouch=LoboAdventureRules.TouchVector(float.MaxValue,-float.MaxValue,float.Epsilon);
Check(float.IsFinite(extremeTouch.X)&&float.IsFinite(extremeTouch.Y)&&Math.Abs(extremeTouch.X*extremeTouch.X+extremeTouch.Y*extremeTouch.Y-1)<.001f,"extreme finite touch remains a normalized direction");
var bread=new LoboAdventureProgress();
Check(!LoboAdventureRules.StartBreadLead(bread),"bread lead unavailable outside estate");
LoboAdventureRules.InitializeEstate(bread,false);
Check(LoboAdventureRules.StartBreadLead(bread)&&!LoboAdventureRules.StartBreadLead(bread),"bread lead starts once");
Check(!LoboAdventureRules.ResolveBreadLead(bread,0)&&!LoboAdventureRules.FindBreadLead(bread,false),"bread lead requires physical clue and dog");
Check(LoboAdventureRules.FindBreadLead(bread,true)&&!LoboAdventureRules.FindBreadLead(bread,true),"bread clue is collected once");
Check(!LoboAdventureRules.ResolveBreadLead(bread,1)&&bread.breadLeadMistakes==1,"wrong interpretation can retry");
Check(LoboAdventureRules.ResolveBreadLead(bread,0)&&!LoboAdventureRules.ResolveBreadLead(bread,0)&&!bread.estateSolved,"bread lead optional and resolves once");
var breadOpts=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
var breadSaved=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(bread,breadOpts),breadOpts)!;
Check(breadSaved.breadLeadStage==3&&breadSaved.breadLeadMistakes==1&&LoboAdventureRules.JournalEntries(breadSaved).Any(x=>x.Contains("kolejkę 217")),"bread lead persists alongside v1");
Check(LoboAdventureRules.AdventureNarrationResource(LoboAdventureRules.BreadAsiaLine)=="Narration/Adventure/bread_asia"&&
      LoboAdventureRules.AdventureNarrationResource(LoboAdventureRules.BreadShopLine)=="Narration/Adventure/bread_shop"&&
      LoboAdventureRules.AdventureNarrationResource(LoboAdventureRules.BreadWatchLine)=="Narration/Adventure/bread_watch","bread actors map to prepared voice assets");
var estate=new LoboAdventureProgress();LoboAdventureRules.InitializeEstate(estate,false);
Check(estate.playerZ < -30 && !estate.estateSolved,"new story starts at housing estate");
Check(!LoboAdventureRules.SolveEstate(estate,0),"estate puzzle requires all clues");
Check(LoboAdventureRules.JournalEntries(estate).Length==0,"journal does not reveal undiscovered evidence");
var notes=new LoboAdventureProgress();LoboAdventureRules.InitializeEstate(notes,false);
LoboAdventureRules.RecordEstateClue(notes,LoboAdventureRules.EstateHalina);
Check(LoboAdventureRules.JournalEntries(notes).Length==1 && LoboAdventureRules.JournalEntries(notes)[0].Contains("19:08"),"journal reveals only acquired clue");
notes.estateClockSeen=true;
Check(LoboAdventureRules.JournalEntries(notes).Length==2 && !notes.estateSolved,"optional clock evidence does not solve the case");
Check(LoboAdventureRules.DiscoverEstateSecret(notes)&&!LoboAdventureRules.DiscoverEstateSecret(notes)&&!notes.estateSolved,"secret is optional and cannot be awarded twice");
Check(LoboAdventureRules.JournalEntries(notes).Any(x=>x.Contains("Paragon 0000")),"secret appears in the journal");
foreach(int clue in new[]{1,2,4,8,16})Check(LoboAdventureRules.RecordEstateClue(estate,clue),"estate clue retained");
Check(!LoboAdventureRules.RecordEstateClue(estate,16),"estate clue not duplicated");
Check(!LoboAdventureRules.SolveEstate(estate,1)&&estate.estateMistakes==1,"wrong chronology retry");
Check(LoboAdventureRules.SolveEstate(estate,0)&&estate.estateSolved,"chronology unlocks station");
var neighbors=new LoboAdventureProgress();LoboAdventureRules.InitializeEstate(neighbors,false);
Check(!LoboAdventureRules.UnlockGarage(neighbors,0),"garage cannot open without witnesses");
foreach(int clue in new[]{1,2,4})Check(LoboAdventureRules.RecordNeighborhoodClue(neighbors,clue),"neighborhood clue retained");
Check(!LoboAdventureRules.RecordNeighborhoodClue(neighbors,4),"neighborhood clue cannot repeat");
Check(!LoboAdventureRules.UnlockGarage(neighbors,1)&&!neighbors.garageUnlocked,"wrong garage cipher rejected");
Check(LoboAdventureRules.UnlockGarage(neighbors,0)&&!LoboAdventureRules.UnlockGarage(neighbors,0),"garage rewards once");
Check(!neighbors.estateSolved&&LoboAdventureRules.JournalEntries(neighbors).Length==4,"optional puzzle does not bypass main investigation");
Check(!LoboAdventureRules.SecureCarbon(new LoboAdventureProgress(),3),"locked workshop protects the carbon copy");
Check(!LoboAdventureRules.SecureCarbon(neighbors,2)&&neighbors.garageErrors==1,"wrong key leaves the carbon copy available");
Check(LoboAdventureRules.SecureCarbon(neighbors,3)&&!LoboAdventureRules.SecureCarbon(neighbors,3)&&!neighbors.estateSolved,"carbon copy is optional and unique");
var pack=new LoboAdventureProgress();
LoboAdventureRules.InitializeEstate(pack,false);
LoboAdventureRules.InitializeCombat(pack);
Check(!LoboAdventureRules.CanTrackList(pack)&&!LoboAdventureRules.StampReceipt(pack),"empty bag cannot activate scent or exchange");
LoboAdventureRules.RecordEstateClue(pack,LoboAdventureRules.EstateList);
Check(LoboAdventureRules.CanTrackList(pack),"shopping list activates scent");
LoboAdventureRules.RecordEstateClue(pack,LoboAdventureRules.EstateScent);
Check(!LoboAdventureRules.CanTrackList(pack),"found scarf ends tracking");
Check(LoboAdventureRules.DiscoverEstateSecret(pack)&&LoboAdventureRules.StampReceipt(pack)&&!LoboAdventureRules.StampReceipt(pack),"courier stamps secret once");
Check(!LoboAdventureRules.Release(pack,0),"no bypass before generators");
pack.powerRestored=true;
Check(!LoboAdventureRules.Release(pack,1)&&!LoboAdventureRules.Release(pack,2),"receipt cannot settle other encounters");
Check(LoboAdventureRules.Release(pack,0)&&!LoboAdventureRules.Release(pack,0)&&!LoboAdventureRules.CombatCleared(pack),"release technician once");
var optsBag=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
var tomasz=new LoboAdventureProgress();LoboAdventureRules.InitializeEstate(tomasz,false);
Check(!LoboAdventureRules.RecoverTomaszPistol(tomasz)&&!tomasz.tomaszQuestDone,"Tomasz pistol cannot be recovered before the clue is found");
Check(LoboAdventureRules.StartTomaszPistolQuest(tomasz)&&!LoboAdventureRules.StartTomaszPistolQuest(tomasz),"Tomasz lost-pistol side quest starts once");
Check(LoboAdventureRules.RecoverTomaszPistol(tomasz)&&!LoboAdventureRules.RecoverTomaszPistol(tomasz),"Kluska recovers Tomasz's pistol once only");
Check(LoboAdventureRules.JournalEntries(tomasz).Any(line=>line.Contains("pistolet")&&!line.Contains("gwizdek")),"Tomasz journal records the pistol, never the old whistle");
var tomaszSaved=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(
    System.Text.Json.JsonSerializer.Serialize(tomasz,optsBag),optsBag)!;
Check(tomaszSaved.tomaszQuestStarted&&tomaszSaved.tomaszQuestDone,"Tomasz side quest survives save roundtrip");
var reloadedBag=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(pack,optsBag),optsBag)!;
Check(reloadedBag.releasedMask==1 && !LoboAdventureRules.CanRelease(reloadedBag,0),"spent receipt survives save roundtrip");
reloadedBag.garageProof=true;
Check(LoboAdventureRules.Release(reloadedBag,1)&&LoboAdventureRules.CombatCleared(reloadedBag)&&reloadedBag.releasedMask==3,"two peaceful encounters resolve station");
Check(!LoboAdventureRules.OpenArchive(reloadedBag),"peaceful route still requires radio");
Check(LoboAdventureRules.JournalEntries(reloadedBag).Any(line=>line.Contains("jedyną kalkę")),"journal reports lost evidence");
var discoveries=new LoboAdventureProgress();LoboAdventureRules.InitializeEstate(discoveries,false);
Check(!LoboAdventureRules.RecordDiscovery(discoveries,-1)&&!LoboAdventureRules.RecordDiscovery(discoveries,6),"discovery bounds checked");
for(int i=0;i<6;i++)Check(LoboAdventureRules.RecordDiscovery(discoveries,i)&&!LoboAdventureRules.RecordDiscovery(discoveries,i),"discovery collected once");
Check(LoboAdventureRules.JournalEntries(discoveries).Length==6&&!discoveries.estateSolved,"discoveries persist without solving mystery");

var ikar=new LoboAdventureProgress();LoboAdventureRules.InitializeEstate(ikar,false);
Check(!LoboAdventureRules.CanTrackIkar(ikar)&&!LoboAdventureRules.SolveIkarCase(ikar,0),"Bulwar case requires a notice and witness before dog tracking or conclusion");
Check(LoboAdventureRules.RecordIkarClue(ikar,LoboAdventureRules.IkarNotice)&&
    LoboAdventureRules.RecordIkarClue(ikar,LoboAdventureRules.IkarWitness)&&
    LoboAdventureRules.CanTrackIkar(ikar),"Bulwar notice and witness unlock Kluska's scent investigation");
Check(LoboAdventureRules.RecordEstateClue(ikar,LoboAdventureRules.EstateList),"Piotr and Bulwar scent can both be available");
Check(LoboAdventureRules.ToggleScentTracking(ikar,false)&&ikar.trackingList&&!ikar.trackingIkar,
    "Kluska starts Piotr's trail exclusively");
Check(LoboAdventureRules.ToggleScentTracking(ikar,true)&&!ikar.trackingList&&ikar.trackingIkar,
    "new envelope command replaces Piotr's active trail");
Check(!LoboAdventureRules.ToggleScentTracking(ikar,true)&&!ikar.trackingList&&!ikar.trackingIkar,
    "cancelling the envelope command recalls Kluska instead of silently resuming Piotr's trail");
Check(LoboAdventureRules.ToggleScentTracking(ikar,true)&&LoboAdventureRules.ToggleScentTracking(ikar,false)&&
    ikar.trackingList&&!ikar.trackingIkar,"switching back to Piotr replaces the envelope trail");
Check(LoboAdventureRules.ToggleScentTracking(ikar,true),"resume the envelope scent for this case");
Check(LoboAdventureRules.RecordIkarClue(ikar,LoboAdventureRules.IkarScent)&&!ikar.trackingIkar,
    "Kluska's recovered envelope closes the scent-tracking state");
Check(LoboAdventureRules.RecordIkarClue(ikar,LoboAdventureRules.IkarRepair)&&
    LoboAdventureRules.JournalEntries(ikar).Any(line=>line.Contains("Michał przyznał")),
    "Bulwar repair evidence is recorded only after the inspection");
Check(!LoboAdventureRules.SolveIkarCase(ikar,2)&&ikar.ikarMistakes==1&&!ikar.ikarSolved,
    "wrong Bulwar deduction is rejected and counted");
Check(LoboAdventureRules.SolveIkarCase(ikar,0)&&ikar.ikarSolved&&!LoboAdventureRules.SolveIkarCase(ikar,0),
    "correct Bulwar deduction closes the optional case once");

var deposit=new LoboAdventureProgress();LoboAdventureRules.InitializeEstate(deposit,false);
Check(!LoboAdventureRules.CanTrackDeposit(deposit)&&!LoboAdventureRules.InspectDepositMachine(deposit),
    "bottle-return scent stays locked until Roman starts the task");
Check(LoboAdventureRules.StartDepositQuest(deposit)&&!LoboAdventureRules.StartDepositQuest(deposit),
    "Roman's bottle-return request starts once");
Check(LoboAdventureRules.InspectDepositMachine(deposit)&&!LoboAdventureRules.InspectDepositMachine(deposit),
    "the bottle-return display must be inspected before tracking");
Check(deposit.depositHeist==1&&!LoboAdventureRules.RecoverDepositBottle(deposit,1),
    "thief keeps the bottle before the dog finds the code");
Check(LoboAdventureRules.ToggleDepositScent(deposit)&&deposit.trackingDeposit&&
    !deposit.trackingList&&!deposit.trackingIkar,"Kluska follows only the bottle-label scent");
Check(LoboAdventureRules.RecordDepositLabel(deposit)&&!deposit.trackingDeposit&&
    !LoboAdventureRules.RecordDepositLabel(deposit),"the label can be recovered only once");
Check(!deposit.depositQuestDone && deposit.depositLabelFound,
    "the label unlocks the negotiation");
Check(!LoboAdventureRules.CompleteDepositQuest(deposit,0)&&deposit.depositCreditCents==0,
    "barcode alone cannot bypass the theft");
var feeCase=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(
    System.Text.Json.JsonSerializer.Serialize(deposit,optsBag),optsBag)!;
Check(feeCase.depositHeist==1&&LoboAdventureRules.DepositHint(feeCase).Contains("Kaucjusz")&&
    !LoboAdventureRules.RecoverDepositBottle(feeCase,0)&&feeCase.depositMistakes==1,
    "reload keeps the pending heist and wrong arithmetic does not release the bottle");
Check(LoboAdventureRules.RecoverDepositBottle(feeCase,2)&&!LoboAdventureRules.RecoverDepositBottle(feeCase,1)&&
    LoboAdventureRules.CompleteDepositQuest(feeCase,0)&&feeCase.depositHeist==3&&
    LoboAdventureRules.DepositHint(feeCase).Contains("całe")&&feeCase.depositCreditCents==50,
    "collector can sign for the service fee only once");
Check(LoboAdventureRules.RecoverDepositBottle(deposit,1)&&deposit.depositHeist==2,
    "Roman can accept the fee instead");
var oldDeposit=new LoboAdventureProgress{estateInitialized=true,depositQuestStarted=true,depositMachineInspected=true,depositLabelFound=true};
Check(LoboAdventureRules.CompleteDepositQuest(oldDeposit,0)&&oldDeposit.depositCreditCents==50,
    "legacy saves past the screen keep the original way to finish");
Check(!LoboAdventureRules.CompleteDepositQuest(deposit,1)&&deposit.depositMistakes==1&&!deposit.depositQuestDone,
    "forcing the bottle into the slot is rejected and counted");
Check(LoboAdventureRules.CompleteDepositQuest(deposit,0)&&deposit.depositQuestDone&&
    deposit.depositCreditCents==50&&!LoboAdventureRules.CompleteDepositQuest(deposit,0),
    "careful barcode alignment awards the deposit exactly once");
var depositReload=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(
    System.Text.Json.JsonSerializer.Serialize(deposit,optsBag),optsBag)!;
Check(depositReload.depositQuestDone&&depositReload.depositCreditCents==50,
    "deposit reward survives save roundtrip");

var holiday=new LoboAdventureProgress();LoboAdventureRules.InitializeEstate(holiday,false);
Check(LoboAdventureRules.StartHolidayEvent(holiday)&&!LoboAdventureRules.StartHolidayEvent(holiday),
    "the winter event starts once from the courtyard tree");
Check(!LoboAdventureRules.FixHolidayLights(holiday)&&LoboAdventureRules.CanTrackHoliday(holiday),
    "Christmas lights cannot be fixed before the cable is recovered");
Check(LoboAdventureRules.ToggleHolidayScent(holiday)&&holiday.trackingHoliday,
    "Kluska can follow the holiday extension-cord scent");
Check(LoboAdventureRules.RecordHolidayCord(holiday)&&holiday.holidayCordFound&&
    !LoboAdventureRules.RecordHolidayCord(holiday),"the extension cord is recorded once");
Check(LoboAdventureRules.FixHolidayLights(holiday)&&holiday.holidayLightsFixed&&
    !LoboAdventureRules.FixHolidayLights(holiday),"the tree is powered only once after the cord is found");
Check(LoboAdventureRules.FindSanta(holiday)&&holiday.santaFound&&holiday.santaGiftClaimed&&
    !LoboAdventureRules.FindSanta(holiday),"the hidden Santa reward can be claimed once");
var seasonalReload=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(
    System.Text.Json.JsonSerializer.Serialize(holiday,optsBag),optsBag)!;
Check(seasonalReload.holidayLightsFixed&&seasonalReload.santaGiftClaimed&&
    LoboAdventureRules.JournalEntries(seasonalReload).Any(line=>line.Contains("Święty Mikołaj")),
    "winter event and hidden Santa persist in the existing v1 save");

var parkGoblin=new LoboAdventureProgress();LoboAdventureRules.InitializeEstate(parkGoblin,false);
Check(!LoboAdventureRules.RevealParkGoblin(parkGoblin,0),
    "park goblin cannot be identified before the footprint evidence");
Check(LoboAdventureRules.RecordParkGoblinFootprints(parkGoblin)&&
    !LoboAdventureRules.RecordParkGoblinFootprints(parkGoblin),
    "three-toed playground tracks are recorded once");
Check(!LoboAdventureRules.RevealParkGoblin(parkGoblin,1)&&parkGoblin.parkGoblinMistakes==1,
    "wrong goblin identification is rejected and counted");
Check(LoboAdventureRules.RevealParkGoblin(parkGoblin,0)&&parkGoblin.parkGoblinRevealed,
    "correct deduction reveals the goblin child");
var foxRewards=new System.Collections.Generic.HashSet<int>();
for(int rewardIndex=0;rewardIndex<5;rewardIndex++)
{
    var fox=new LoboAdventureProgress();LoboAdventureRules.InitializeEstate(fox,false);
    Check(LoboAdventureRules.CatchParkFox(fox,rewardIndex)&&fox.parkFoxRewardIndex==rewardIndex,
        "fox can award valid random item "+rewardIndex);
    Check(!LoboAdventureRules.CatchParkFox(fox,rewardIndex),
        "fox reward is one-time for item "+rewardIndex);
    foxRewards.Add(fox.parkFoxRewardIndex);
}
Check(foxRewards.Count==5&&!LoboAdventureRules.CatchParkFox(new LoboAdventureProgress(),5),
    "fox reward pool contains exactly five distinct valid items");
Check(LoboAdventureRules.FindParkKrasnal(parkGoblin)&&!LoboAdventureRules.FindParkKrasnal(parkGoblin),
    "Wroclaw dwarf easter egg is discovered once");
Check(LoboAdventureRules.ReportParkFountain(parkGoblin)&&!LoboAdventureRules.ReportParkFountain(parkGoblin),
    "park fountain report cannot be duplicated");
var drainSecret = new LoboAdventureProgress();
Check(!LoboAdventureRules.DiscoverParkDrain(drainSecret), "park secret cannot be collected before estate initialization");
LoboAdventureRules.InitializeEstate(drainSecret,false);
var discoveryBefore=LoboAdventureRules.TotalDiscoveries(drainSecret);
Check(LoboAdventureRules.DiscoverParkDrain(drainSecret)&&!LoboAdventureRules.DiscoverParkDrain(drainSecret), "red balloon secret is recorded once");
var drainLoaded=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(drainSecret,optsBag),optsBag)!;
Check(drainLoaded.parkDrainFound&&LoboAdventureRules.TotalDiscoveries(drainLoaded)==discoveryBefore+1&&LoboAdventureRules.JournalEntries(drainLoaded).Any(line=>line.Contains("czerwony balonik")), "red balloon discovery persists and adds one journal entry");
var covenCase=new LoboAdventureProgress{covenClues=3};
var ambientHistory=new Dictionary<string,float>{{"raz",10f}};
Check(!LoboAdventureRules.CanSpeakAmbientLine(ambientHistory,"raz",189f)&&LoboAdventureRules.CanSpeakAmbientLine(ambientHistory,"raz",190f),"Actual spoken text repeats after at least three minutes");
Check(LoboAdventureRules.CanSpeakAmbientLine(ambientHistory,"inna odpowiedź",11f)&&!LoboAdventureRules.CanSpeakAmbientLine(ambientHistory,"",11f),"Fresh response allowed and empty response skipped");
Check(LoboAdventureRules.AmbientVoiceBusy(false,1)&&LoboAdventureRules.AmbientVoiceBusy(false,4)&&LoboAdventureRules.AmbientVoiceBusy(true,6),"Pending or active audio keeps the resident turn");
Check(!LoboAdventureRules.AmbientVoiceBusy(false,6)&&!LoboAdventureRules.AmbientVoiceBusy(false,7),"End/failure releases the resident turn");
Check(!LoboAdventureRules.AmbientTurnReady(4,3,true)&&!LoboAdventureRules.AmbientTurnReady(2,3,false)&&LoboAdventureRules.AmbientTurnReady(5,3,false),"Reply waits for both conversational pause and actual clip end");
Check(Math.Abs(LoboAdventureRules.HoldFilmForVoice(3.9f,4.2f,4f,.02f)-3.98f)<.001f&&LoboAdventureRules.HoldFilmForVoice(3.4f,3.5f,4f,.02f)==3.5f&&LoboAdventureRules.HoldFilmForVoice(3.8f,4.1f,4f,.54f)==3.8f,"Film clock holds before a cut and never rewinds during delayed audio");
var covenVoices=new LoboAdventureProgress();
Check(LoboAdventureRules.RecordCovenWitness(covenVoices,-1)==""&&covenVoices.covenClues==0,"Invalid witness does not mutate clues");
var wandaReply=LoboAdventureRules.RecordCovenWitness(covenVoices,0);
Check(covenVoices.covenClues==1&&LoboAdventureRules.RecordCovenWitness(covenVoices,0)==wandaReply&&covenVoices.covenClues==1,"Wanda testimony stays idempotent and uses same reply");
var bronkaReply=LoboAdventureRules.RecordCovenWitness(covenVoices,1);
var lidkaComplete=LoboAdventureRules.RecordCovenWitness(covenVoices,2);
Check(covenVoices.covenClues==7&&covenVoices.covenVerdict==0&&wandaReply!=bronkaReply&&lidkaComplete.Contains("kotle"),"Distinct witnesses and explicit final objective do not judge the puzzle");
Check(LoboAdventureRules.RecordCovenWitness(covenVoices,0).Contains("kotle")&&LoboAdventureRules.RecordCovenWitness(covenVoices,1).Contains("kotle")&&covenVoices.covenClues==7,"Every completed reply points to cauldron even after revisiting a witness");
Check(!LoboAdventureRules.JudgeCoven(covenCase,2),"Coven requires testimony of all three witnesses");
covenCase.covenClues=7;
Check(!LoboAdventureRules.JudgeCoven(covenCase,3)&&LoboAdventureRules.JudgeCoven(covenCase,2),"Lidka flew second");
var covenSave=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(covenCase,optsBag),optsBag)!;
Check(!LoboAdventureRules.JudgeCoven(covenSave,1)&&LoboAdventureRules.TotalDiscoveries(covenSave)==1&&LoboAdventureRules.JournalEntries(covenSave).Any(x=>x.Contains("17 minut")),"Sabbat answer persists without bypassing 7C");
var covenLoss=new LoboAdventureProgress{covenClues=7};
Check(LoboAdventureRules.JudgeCoven(covenLoss,0)&&!LoboAdventureRules.JudgeCoven(covenLoss,2)&&LoboAdventureRules.TotalDiscoveries(covenLoss)==0&&!covenLoss.parishOpen,"Wrong vote costs secret only");
var scaleShift=new LoboAdventureProgress{dogStay=true,parishEvidence=3};
Check(!LoboAdventureRules.BypassWithDog(scaleShift,true),"Scale still requires retrieved brass key");
scaleShift.parishEvidence|=LoboAdventureRules.BrassKey;
Check(!LoboAdventureRules.BypassWithDog(scaleShift,false),"Stay elsewhere cannot press service scale");
scaleShift=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(scaleShift,optsBag),optsBag)!;
Check(LoboAdventureRules.BypassWithDog(scaleShift,true)&&scaleShift.parishOpen&&scaleShift.parishBypass&&!scaleShift.dogStay,"Dog opens shelf and returns after restored stay");
Check(!LoboAdventureRules.BypassWithDog(scaleShift,true)&&LoboAdventureRules.JournalEntries(scaleShift).Any(x=>x.Contains("pracownik techniczny")),"No duplicate service award");
var movieClub=new LoboAdventureProgress();
Check(!LoboAdventureRules.CollectCinema(movieClub,-1)&&!LoboAdventureRules.CollectCinema(movieClub,3),"Reject nonexistent props");
foreach(int reel in new[]{2,0,1})Check(LoboAdventureRules.CollectCinema(movieClub,reel)&&!LoboAdventureRules.CollectCinema(movieClub,reel),"Cinema prop hidden after pickup "+reel);
Check(movieClub.cinemaBits==7&&LoboAdventureRules.CinemaHint(movieClub).Contains("projektor"),"All three props unlock projector");
var newScreening=new LoboAdventureProgress{estateInitialized=true,cinemaStarted=true};
Check(LoboAdventureMapRules.CaseStep(newScreening,"case-cinema").District=="shop"&&!LoboAdventureRules.CompleteCinema(newScreening,1),"Projector starts a map lead before the first prop without granting a screening");
Check(!LoboAdventureRules.CompleteCinema(movieClub,3)&&LoboAdventureRules.NextCinemaCut(movieClub)==1&&LoboAdventureRules.CompleteCinema(movieClub,1),"Only a valid reel can finish the premiere");
var movieSave=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(movieClub,optsBag),optsBag)!;
Check(LoboAdventureRules.TotalDiscoveries(movieSave)==4&&LoboAdventureRules.JournalEntries(movieSave).Any(x=>x.Contains("Księżyc")),"Projection and memorabilia persist");
Check(LoboAdventureRules.NextCinemaCut(movieSave)==2&&LoboAdventureRules.CompleteCinema(movieSave,2)&&movieSave.cinemaCuts==3,"Replay offers the other ending after loading");
Check(LoboAdventureRules.CompleteCinema(movieSave,2)&&LoboAdventureRules.TotalDiscoveries(movieSave)==4&&movieSave.estateClues==0&&LoboAdventureRules.JournalEntries(movieSave).Count(x=>x.Contains("Odwołanie ustne"))==1,"No duplicate ending or main evidence on repeat screenings");
var legacyScreening=new LoboAdventureProgress{cinemaBits=7,cinemaShown=true};
Check(LoboAdventureRules.TotalDiscoveries(legacyScreening)==4&&LoboAdventureRules.NextCinemaCut(legacyScreening)==1,"Previous cinema saves keep credit and can watch both new cuts");
legacyScreening.cinemaNextCut=2;
Check(LoboAdventureRules.NextCinemaCut(legacyScreening)==2&&LoboAdventureRules.CompleteCinema(legacyScreening,2)&&LoboAdventureRules.NextCinemaCut(legacyScreening)==1,"Operator can thread the dog reel first");
var padRoute=new LoboAdventureProgress{dogStay=true,parishEvidence=7,parishDoor=true,dogWarn=true};
Check(!LoboAdventureRules.SendDogToPad(padRoute,false)&&padRoute.dogStay,"distant scale does not interrupt stay");
Check(LoboAdventureRules.SendDogToPad(padRoute,true)&&!padRoute.dogStay&&LoboAdventureRules.CanApproachScent(padRoute,"estate-par-pad"),"dog follows scale order to a physical destination");
padRoute=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(padRoute,optsBag),optsBag)!;
Check(!LoboAdventureRules.HoldPad(padRoute,false,1,2,3)&&!LoboAdventureRules.BypassWithDog(padRoute,true)&&padRoute.dogToPad,"restored order cannot open shelf before dog arrives");
Check(LoboAdventureRules.HoldPad(padRoute,true,213.5f,.05f,-153)&&padRoute.dogStay&&padRoute.waitZ==-153&&padRoute.dogWarn&&LoboAdventureRules.ActiveScent(padRoute)=="","real plate arrival stores stay and keeps alerts");
Check(!LoboAdventureRules.BypassWithDog(padRoute,false)&&LoboAdventureRules.BypassWithDog(padRoute,true)&&!LoboAdventureRules.SendDogToPad(padRoute,true),"plate must stay occupied and releases once only");
var errandDog=new LoboAdventureProgress{tomaszQuestStarted=true,estateClues=LoboAdventureRules.EstateList};
Check(!LoboAdventureRules.TrackErrand(errandDog,"estate-bread-bag")&&!LoboAdventureRules.TrackErrand(errandDog,"estate-par-file"),"errands cannot reveal a locked or unrelated clue");
Check(LoboAdventureRules.TrackErrand(errandDog,"estate-tomasz-pistol")&&LoboAdventureRules.ActiveScent(errandDog)=="estate-tomasz-pistol","Kluska can follow the missing prop");
errandDog.breadLeadStage=1;
Check(LoboAdventureRules.TrackErrand(errandDog,"estate-bread-bag")&&LoboAdventureRules.ActiveScent(errandDog)=="estate-bread-bag","only the latest chosen errand is active");
errandDog.breadLeadStage=2;
Check(LoboAdventureRules.ActiveScent(errandDog)==""&&LoboAdventureRules.ToggleScentTracking(errandDog,false)&&errandDog.dogErrand=="","found bag stops guiding and the next scent clears the errand");
Check(LoboAdventureRules.FetchKey(errandDog,true)&&!LoboAdventureRules.ToggleScentTracking(errandDog,false)&&!LoboAdventureRules.TrackErrand(errandDog,"estate-tomasz-pistol")&&errandDog.dogFetch,"unrelated searches cannot interrupt a key fetch");
Check(LoboAdventureRules.MoveKey(errandDog,true,false)&&!LoboAdventureRules.CanOrderSearch(errandDog)&&!LoboAdventureRules.SendDogToPad(errandDog,true),"key delivery prevents contradictory orders");
var nightShift=new LoboAdventureProgress{dogStay=true,dogWarn=true};
Check(!LoboAdventureRules.FetchKey(nightShift,false)&&nightShift.dogStay,"Cannot fetch across estate");
Check(LoboAdventureRules.FetchKey(nightShift,true)&&!nightShift.dogStay&&LoboAdventureRules.ActiveScent(nightShift)=="estate-par-key","Fetch cancels stay");
Check(!LoboAdventureRules.MoveKey(nightShift,false,true)&&LoboAdventureRules.MoveKey(nightShift,true,false),"Must reach brass key first");
nightShift=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(nightShift,optsBag),optsBag)!;
Check(nightShift.dogWarn&&nightShift.dogCarrying&&LoboAdventureRules.MoveKey(nightShift,false,true)&&!LoboAdventureRules.FetchKey(nightShift,true),"Delivery survives reload and cannot repeat");
Check(!LoboAdventureRules.UnlockParish(nightShift,17)&&!LoboAdventureRules.FileParish(nightShift,1),"Evidence and lock required");
nightShift.parishEvidence|=LoboAdventureRules.Register|LoboAdventureRules.Till;
Check(!LoboAdventureRules.UnlockParish(nightShift,43)&&!LoboAdventureRules.UnlockParish(nightShift,-1)&&LoboAdventureRules.UnlockParish(nightShift,17),"Minutes across midnight hour boundary");
Check(LoboAdventureRules.FileParish(nightShift,1)&&!LoboAdventureRules.FileParish(nightShift,2)&&LoboAdventureRules.TotalSideQuestsDone(nightShift)==1,"Single original document");
var workshopCopy=new LoboAdventureProgress{parishEvidence=7,garageProof=true};
Check(LoboAdventureRules.UnlockParish(workshopCopy,-1)&&LoboAdventureRules.FileParish(workshopCopy,2),"Garage proof provides second solution");
parkGoblin.parkFoxCaught=true;parkGoblin.parkFoxRewardIndex=3;
var parkReload=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(
    System.Text.Json.JsonSerializer.Serialize(parkGoblin,optsBag),optsBag)!;
Check(parkReload.parkGoblinRevealed&&parkReload.parkKrasnalFound&&parkReload.parkFoxRewardIndex==3&&
    LoboAdventureRules.JournalEntries(parkReload).Any(line=>line.Contains(LoboAdventureRules.ParkFoxRewards[3])),
    "park investigation, fox reward and easter egg survive save roundtrip");
Check(LoboAdventureRules.EstateWorldMinZ < -110f&&LoboAdventureRules.AdventureSaveXLimit(-90,false)==18f,
    "player save bounds cover the continuous new park district");

var comedy=new LoboAdventureProgress();
LoboAdventureRules.InitializeEstate(comedy,false);
Check(!LoboAdventureRules.TryMarkHomeScene(comedy,false)&&!LoboAdventureRules.TryMarkHomeScene(comedy,true),"home cinematics cannot unlock before the clues and finale");
Check(!LoboAdventureRules.TryMarkCharacterFilm(new LoboAdventureProgress(),LoboAdventureRules.FilmMichal),"character film requires initialized estate");
Check(!LoboAdventureRules.TryMarkCharacterFilm(comedy,3)&&LoboAdventureRules.TryMarkCharacterFilm(comedy,LoboAdventureRules.FilmMichal)&&!LoboAdventureRules.TryMarkCharacterFilm(comedy,LoboAdventureRules.FilmMichal)&&LoboAdventureRules.TryMarkCharacterFilm(comedy,LoboAdventureRules.FilmBombel),"optional character films play once independently");
Check(comedy.neighborhoodClues==0&&comedy.estateClues==0&&!comedy.garageUnlocked,"films cannot grant evidence or open the garage");
comedy.estateClues=31;
Check(LoboAdventureRules.TryMarkHomeScene(comedy,false)&&!LoboAdventureRules.TryMarkHomeScene(comedy,false),"home memory plays once after scarf");
Check(!LoboAdventureRules.TryMarkHomeScene(comedy,true),"home epilogue requires Piotr's ending");
Check(!LoboAdventureRules.RecordParkMusicChoice(comedy,0)&&LoboAdventureRules.RecordParkMusicChoice(comedy,2)&&!LoboAdventureRules.RecordParkMusicChoice(comedy,1),"optional musician interaction records only one choice");
Check(!LoboAdventureRules.ResolveParkScuffle(comedy)&&LoboAdventureRules.StartParkScuffle(comedy)&&!LoboAdventureRules.StartParkScuffle(comedy)&&LoboAdventureRules.ResolveParkScuffle(comedy),"comic scuffle starts and resolves once");
comedy.finaleStarted=true;comedy.finaleGateOpened=true;
Check(LoboAdventureRules.FinishFinale(comedy,2)&&LoboAdventureRules.TryMarkHomeScene(comedy,true)&&!LoboAdventureRules.TryMarkHomeScene(comedy,true),"chosen ending unlocks home epilogue once");
var comedySaved=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(comedy,optsBag),optsBag)!;
Check(comedySaved.characterFilmMask==3&&comedySaved.homeMemorySeen&&comedySaved.homeFinaleSeen&&comedySaved.parkMusicChoice==2&&comedySaved.parkScuffleState==2&&comedySaved.estateClues==31,"cinematic and comedy flags survive save without altering clues or ending");
var oldCinema=new LoboAdventureProgress{estateInitialized=true,characterFilmMask=3};
foreach(int reel in new[]{LoboAdventureRules.FilmMotor,LoboAdventureRules.FilmShop,LoboAdventureRules.FilmWatch,LoboAdventureRules.FilmNeighbor})
    Check(LoboAdventureRules.TryMarkCharacterFilm(oldCinema,reel)&&!LoboAdventureRules.TryMarkCharacterFilm(oldCinema,reel),"each new short plays once on a legacy save");
Check(oldCinema.characterFilmMask==63&&oldCinema.estateClues==0&&oldCinema.neighborhoodClues==0,"cinema preserves previous flags and awards no clues");
var jars=new LoboAdventureProgress{estateInitialized=true};
Check(!LoboAdventureRules.ReturnSilence(jars,2)&&LoboAdventureRules.ReturnSilence(jars,1)&&!LoboAdventureRules.ReturnSilence(jars,2),"jar delivery requires pickup and open stairwell");
jars.parishDoor=true;
Check(LoboAdventureRules.ReturnSilence(jars,2)&&!LoboAdventureRules.ReturnSilence(jars,2),"jar return is persistent and unique");
var minutes=new LoboAdventureProgress{estateInitialized=true,garageUnlocked=true};
Check(!LoboAdventureRules.WindClock(minutes,10)&&!LoboAdventureRules.ClaimParcel(minutes,3),"missing key and invalid parcel choice rejected");
minutes.foundWinder=true;
Check(!LoboAdventureRules.WindClock(minutes,10),"witness required before clock");
minutes.estateClues=LoboAdventureRules.EstateWatchman;
Check(!LoboAdventureRules.WindClock(minutes,20)&&LoboAdventureRules.WindClock(minutes,10)&&!LoboAdventureRules.WindClock(minutes,10),"clock needs corrected time and only winds once");
var nap=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(minutes,optsBag),optsBag)!;
Check(LoboAdventureRules.ClaimParcel(nap,2)&&!LoboAdventureRules.ClaimParcel(nap,1)&&!LoboAdventureRules.CanRefundTime(nap),"private claim locks out refund");
Check(LoboAdventureRules.ClaimParcel(minutes,1)&&!LoboAdventureRules.FinishFinale(minutes,3),"optional quest cannot bypass main investigation");
minutes.finaleStarted=minutes.finaleGateOpened=true;
var refund=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(minutes,optsBag),optsBag)!;
Check(LoboAdventureRules.FinishFinale(refund,3)&&LoboAdventureRules.CampaignFinished(refund)&&!LoboAdventureRules.FinishFinale(refund,1),"refund survives reload, closes case once");
var basement=new LoboAdventureProgress{estateInitialized=true,playerX=32,playerZ=-49.8f,playerY=-2.56f};
Check(LoboAdventureRules.InIkar15(32,-49.8f)&&!LoboAdventureRules.InIkar15(24,-53)&&!LoboAdventureRules.InIkar15(0,-49.8f),"Ikara 15 confines recovery exception to staircase and cellar");
Check(LoboAdventureRules.Ikar15Floor(21)==0&&Math.Abs(LoboAdventureRules.Ikar15Floor(24.2f)+1.28f)<.001f&&LoboAdventureRules.Ikar15Floor(28)==-2.56f,"cellar ramp meets landing and floor");
Check(!LoboAdventureRules.ExamineRelic(basement),"speak to Marek before taking relic");
basement.metMarek15=true;
Check(LoboAdventureRules.ExamineRelic(basement),"Marek introduces the stone and relic");
var loadedCellar=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(basement,optsBag),optsBag)!;
Check(!LoboAdventureRules.ExamineRelic(loadedCellar)&&loadedCellar.playerY==-2.56f&&loadedCellar.estateClues==0&&LoboAdventureRules.JournalEntries(loadedCellar).Any(x=>x.Contains("CTHULHU")),"relic persists once without affecting main investigation");
Check(LoboAdventureRules.TideEntry(loadedCellar).Contains("kamienia")&&LoboAdventureRules.TurnTideValve(loadedCellar,3)==-1,"old relic saves start at stone, valves require inscription");
Check(!LoboAdventureRules.ReadTideStone(new LoboAdventureProgress())&&LoboAdventureRules.ReadTideStone(loadedCellar),"inscription requires the figurine");
Check(!LoboAdventureRules.FinishTide(loadedCellar,2)&&LoboAdventureRules.TurnTideValve(loadedCellar,4)==-1,"no early ending or invalid valve");
Check(LoboAdventureRules.TurnTideValve(loadedCellar,3)==1&&LoboAdventureRules.TurnTideValve(loadedCellar,3)==-1&&LoboAdventureRules.TurnTideValve(loadedCellar,2)==0&&!LoboAdventureRules.TideValveClosed(loadedCellar,3),"repeated handle ignored and wrong order releases pressure");
Check(LoboAdventureRules.TurnTideValve(loadedCellar,3)==1&&LoboAdventureRules.TurnTideValve(loadedCellar,1)==2,"correct first pair");
var resumedTide=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(loadedCellar,optsBag),optsBag)!;
Check(LoboAdventureRules.TideValveClosed(resumedTide,3)&&LoboAdventureRules.TideValveClosed(resumedTide,1)&&!LoboAdventureRules.TideValveClosed(resumedTide,2)&&LoboAdventureRules.TurnTideValve(resumedTide,2)==3,"valves survive resume");
Check(LoboAdventureRules.FinishTide(resumedTide,1)&&!LoboAdventureRules.FinishTide(resumedTide,2)&&resumedTide.estateClues==0&&resumedTide.finaleEnding==0,"seal is final and independent of campaign");
Check(LoboAdventureRules.TurnTideValve(loadedCellar,2)==3&&LoboAdventureRules.FinishTide(loadedCellar,2)&&LoboAdventureRules.TideEntry(loadedCellar).Contains("domofonu"),"intercom route has separate epilogue");
foreach(int rate in new[]{30,60})
foreach(int slot in new[]{0,1,2,3})
foreach(int metres in new[]{5,25,55}){
    float pending=0f,total=0f;
    int steps=0;
    for(int frame=0;frame<rate;frame++){
        float step=LoboAdventureRules.WalkerStep(ref pending,frame,slot,metres*metres,1f/rate);
        if(step>0)steps++;
        total+=step;
    }
    Check(Math.Abs(total+pending-1f)<.0001f && (metres==5?steps==rate:steps<=rate/2+1),
        $"walker timing at {rate} Hz, slot {slot}, {metres} m");
}
float walkerDebt=.05f;
Check(LoboAdventureRules.WalkerStep(ref walkerDebt,1,0,2500f,5f)==.10f&&walkerDebt==0f,"walker drops stall debt");
var dogGuide=new LoboAdventureProgress();
LoboAdventureRules.InitializeEstate(dogGuide,false);
Check(!LoboAdventureRules.RequiredScentPending(dogGuide),"required scent button hidden before the four main clues");
Check(!LoboAdventureRules.CanApproachScent(dogGuide,"estate-scent"),"dog does not seek the scarf before finding Piotr's list");
dogGuide.estateClues=15;
Check(LoboAdventureRules.RequiredScentPending(dogGuide)&&LoboAdventureRules.CanApproachScent(dogGuide,"estate-scent"),"4/5 clues: guide to scarf can be activated directly");
Check(!LoboAdventureRules.CanApproachScent(dogGuide,"estate-ikar-scent"),"dog ignores locked optional clues");
Check(!LoboAdventureRules.CanApproachScent(dogGuide,"estate-letter"),"mailbox requires explicit scent command");
LoboAdventureRules.ToggleScentTracking(dogGuide,false);
Check(LoboAdventureRules.ActiveScent(dogGuide)=="estate-scent","guide uses existing exclusive scent command");
LoboAdventureRules.RecordEstateClue(dogGuide,LoboAdventureRules.EstateScent);
Check(!LoboAdventureRules.RequiredScentPending(dogGuide)&&!LoboAdventureRules.CanApproachScent(dogGuide,"estate-scent"),"guide and scarf sensing end after collection");
dogGuide.tomaszQuestStarted=true;
Check(LoboAdventureRules.CanApproachScent(dogGuide,"estate-tomasz-pistol"),"started Tomasz side quest remains detectable");
dogGuide.finaleStarted=true;
Check(LoboAdventureRules.CanApproachScent(dogGuide,"office-scent")&&!LoboAdventureRules.CanApproachScent(dogGuide,"estate-tomasz-pistol"),"office scent remains detectable without reopening estate quests");
var phil=new LoboAdventureProgress();
LoboAdventureRules.InitializeEstate(phil,false);
LoboAdventureRules.ToggleLetter(phil);
Check(!phil.trackingLetter&&!LoboAdventureRules.FindLetter(phil,true),"mail trail cannot be guessed before the interlude");
Check(LoboAdventureRules.EatWhistler(phil)&&!LoboAdventureRules.EatWhistler(phil),"one whistler event per save");
phil.trackingList=true;
LoboAdventureRules.ToggleLetter(phil);
Check(!phil.trackingList&&LoboAdventureRules.ActiveScent(phil)=="estate-letter","dog switches to ink without conflicting commands");
Check(!LoboAdventureRules.FindLetter(phil,false)&&!LoboAdventureRules.DeliverLetter(phil,true),"mailbox requires the dog");
Check(LoboAdventureRules.FindLetter(phil,true)&&!LoboAdventureRules.FindLetter(phil,true),"Kluska opens mailbox once");
foreach(bool aloud in new[]{true,false}){
    var copy=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(phil,optsBag),optsBag)!;
    Check(LoboAdventureRules.DeliverLetter(copy,aloud)&&!LoboAdventureRules.DeliverLetter(copy,!aloud)&&copy.letterStage==(aloud?2:3)&&!copy.estateSolved,"reply is permanent, optional and reloadable");
}
var pathDog=new LoboAdventureRules.ScentPath();
pathDog.Begin(95,0);
bool PassDog(int x,int z,int u,int v)=>Math.Abs(v)<12&&u>=0&&u<100&&!(u==9&&v!=6);
for(int stepDog=0;stepDog<100&&pathDog.Searching;stepDog++)pathDog.Advance(PassDog,20);
Check(!pathDog.Searching&&pathDog.Steps.Contains((9,6))&&pathDog.Steps.Last().x>=94,"dog follows long scent through a gap around a wall");
pathDog.Begin(20,0);pathDog.Advance((x,z,u,v)=>false,20);
Check(!pathDog.Searching&&pathDog.Steps.Count==0,"blocked trail terminates without crossing walls or retaining old waypoints");
var migratedEstate=new LoboAdventureProgress{playerZ=2};LoboAdventureRules.InitializeEstate(migratedEstate,true);
Check(migratedEstate.estateSolved&&migratedEstate.playerZ==2,"legacy station progress preserved");

var stops=LoboClientRules.CourierRoute("room-51");
Check(stops.Distinct().Count()==4 && stops.SequenceEqual(LoboClientRules.CourierRoute("room-51")),"courier route consistent across clients");
Check(LoboClientRules.RouteFits(stops,stops,false) && LoboClientRules.RouteFits(stops.Reverse().ToArray(),stops,true) &&
    !LoboClientRules.RouteFits(stops.Reverse().ToArray(),stops,false) && !LoboClientRules.RouteFits(new[]{1,1,2,3},stops,false),"route checks directions and rejects repeats");
Check(!LoboClientRules.ReadyForReconstruction(3,1,4) && LoboClientRules.ReadyForReconstruction(2,2,1) &&
    LoboClientRules.ReadyForReconstruction(1,1,3) && LoboClientRules.ReadyForReconstruction(4,1,0),"require evidence without blocking exhausted cases");
foreach(var route in LoboCampaignStore.Arcs)
{
    var routeState=new LoboCampaignState();
    Check(route.Missions.Length==3 && route.Leads.Length==3 && route.Missions.All(m=>LoboCaseFiles.Find(m)!=null),"playable route "+route.Title);
    LoboCampaignStore.ProtectSource(routeState,route.Missions[0]);
    Check(LoboCampaignStore.HasContact(routeState,route.Missions[1]) && !LoboCampaignStore.HasContact(routeState,route.Missions[2]),"source helps only the next mission");
}
var mapState=new LoboCampaignState();var mapArc=LoboCampaignStore.Arcs[0];
Check(LoboCampaignStore.StageStatus(mapState,mapArc,0)==CampaignStageStatus.Available && LoboCampaignStore.StageStatus(mapState,mapArc,1)==CampaignStageStatus.Locked,"campaign map shows only next uncompleted stage");
mapState.completedThemes=new[]{mapArc.Themes[0],mapArc.Themes[2]};
Check(LoboCampaignStore.StageStatus(mapState,mapArc,0)==CampaignStageStatus.Completed && LoboCampaignStore.StageStatus(mapState,mapArc,1)==CampaignStageStatus.Available && LoboCampaignStore.StageStatus(mapState,mapArc,2)==CampaignStageStatus.Completed,"campaign map respects existing out-of-order save progress");
Check(LoboCampaignStore.StageStatus(mapState,mapArc,999)==CampaignStageStatus.Locked,"invalid campaign node is locked");

Check(LoboControlPolicy.Step(.95f,0,1,.1f,1)==1f && LoboControlPolicy.Step(0,0,1,.1f,-1)==0,"option steppers clamp on both ends");
Check(Math.Abs(LoboControlPolicy.Step(.5f,0,1,.1f,1)-.6f)<.001f,"option stepper changes in rounded increments");
var resetKeys=LoboControlPolicy.HistoryKeys(false);
Check(resetKeys.Contains("lobo.cases")&&resetKeys.Contains("lobo.best")&&resetKeys.Contains(LoboCampaignStore.PrefsKey)&&!resetKeys.Contains(LoboSaveStore.PrefsKey)&&!resetKeys.Contains("lobo.night.v1")&&!resetKeys.Contains("lobo.graphics"),"reset only history and preserve active cases and settings");
Check(LoboControlPolicy.HistoryKeys(true).Contains("lobo.night.v1"),"completed separate night case can be cleared with history");

Check(LoboNightCase.NarrationResource(LoboNightCase.OpeningNarration)=="Narration/Night/opening", "exact opening caption selects the bundled narrator");
Check(LoboNightCase.NarrationResource(LoboNightCase.AlarmNarration)=="Narration/Night/alarm", "alarm choice has an exact bundled recording");
Check(LoboNightCase.NarrationResource("prywatny tekst gracza")=="" && LoboNightCase.NarrationResource(LoboNightCase.OpeningNarration+"?")=="", "arbitrary text never selects a mismatched prepared clip");
Check(LoboNightCase.SuspectRoles.Length==3 && LoboNightCase.SuspectRoles.Distinct().Count()==3,"all three suspects have distinct readable roles");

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

// --- Synced LoboClientRules checks ---
Check(LoboClientRules.CanCommitActionScene(2, 2, 4, 45, false, false), "current action scene is actionable");
Check(!LoboClientRules.CanCommitActionScene(1, 2, 4, 45, false, false), "stale action scene cannot commit twice");
Check(!LoboClientRules.CanCommitActionScene(2, 2, 4, 95, false, false), "burned cover stops action choices");
Check(!LoboClientRules.CanCommitActionScene(2, 2, 4, 40, true, false), "busy action choices cannot be replayed");
Check(LoboClientRules.ProgressPercent(3, 5) == 60 && LoboClientRules.ProgressPercent(7, 5) == 100 && LoboClientRules.ProgressPercent(0,0) == 0, "mode progress is bounded and safe with missing scenes");
Check(LoboClientRules.ActionRiskLevel(-3, -2, 0) == 0 && LoboClientRules.ActionRiskLevel(22, 0, 0) == 2, "public decision impacts produce clear risk labels without using score");
Check(LoboClientRules.OnlineMinimumPlayers("duo_coop") == 2 && LoboClientRules.OnlineMinimumPlayers("party_court") == 2 && LoboClientRules.OnlineMinimumPlayers("party_saboteur") == 2, "online minimum player count is shared with the lobby");
Check(LoboClientRules.CanCommitInterrogationRound(0,0,3,true,false) && !LoboClientRules.CanCommitInterrogationRound(0,0,3,false,false) && !LoboClientRules.CanCommitInterrogationRound(0,1,3,true,false), "unstarted rounds and stale answer callbacks cannot advance the interview");
Check(LoboClientRules.CanStartPrivateVoting(4,4) && !LoboClientRules.CanStartPrivateVoting(4,3), "private voting waits for each player's role");
Check(LoboClientRules.CanCommitPrivateVote(1,1,4,true,false) && !LoboClientRules.CanCommitPrivateVote(0,1,4,true,false) && !LoboClientRules.CanCommitPrivateVote(1,1,4,false,false), "private vote commits only once for the current voter");

Check(LoboClientRules.RoomCodeFromInvite("https://lobo-unity.vercel.app/unity/index.html?room=abcde") == "ABCDE", "native invite pre-fills validated room code");
Check(LoboClientRules.RoomCodeFromInvite("https://lobo-unity.vercel.app/unity/index.html?room=OO111") == "", "bad invite code is rejected");
Check(LoboClientRules.RoomCodeFromInvite("https://lobo-unity.vercel.app/unity/index.html?client=web&room=ABCDE") == "", "legacy web invite is not reinterpreted");
Check(LoboClientRules.CanUseEvidence("clue", false, 1, 1, new[] { "clue" }, Array.Empty<string>()), "revealed evidence can be used");
Check(!LoboClientRules.CanUseEvidence("clue", false, 2, 1, new[] { "clue" }, Array.Empty<string>()), "locked evidence cannot be used before its round");
Check(!LoboClientRules.CanUseEvidence("clue", false, 1, 2, new[] { "clue" }, new[] { "clue" }), "burned evidence cannot be reused");
Check(!LoboClientRules.CanUseEvidence("clue", false, 1, 2, Array.Empty<string>(), Array.Empty<string>()), "unrevealed evidence cannot be confronted");
Check(!LoboClientRules.CanRevealEvidence("clue", true, 1, 2, Array.Empty<string>()), "burned card cannot be revealed");
Check(LoboClientRules.CanRequestTwist(4, 5, false) && !LoboClientRules.CanRequestTwist(5, 5, false), "twist budget has a hard end");
Check(!LoboClientRules.CanRequestTwist(0, 5, true), "failed case cannot trigger additional twists");
Check(LoboClientRules.CanScan(0, true, false) && !LoboClientRules.CanScan(1, true, false), "scan is a single-use special ability");
Check(!LoboClientRules.CanScan(0, false, false), "disabled special ability remains disabled");
Check(LoboClientRules.AdvanceRound(5) == 6 && LoboClientRules.AdvanceRound(6) == 6, "round never exceeds server bounds");
Check(LoboClientRules.MaxInterrogationQuestions == 5, "interrogation history is capped at five prior questions");
Check(!LoboClientRules.CanUseEvidence("clue", false, 1, 1, null, null), "missing reveal history cannot unlock evidence");
Check(LoboClientRules.CanRevealEvidence("clue", false, 1, 1, null), "missing burned history does not crash or block a valid clue");
Check(LoboClientRules.StartingActionBudget == 12, "investigation starts with twelve deliberate actions");
Check(LoboClientRules.CanSpendActions(1, 1) && !LoboClientRules.CanSpendActions(0, 1), "action budget blocks free repeated actions");
Check(LoboClientRules.SpendActions(12, 1) == 11 && LoboClientRules.SpendActions(0, 1) == 0, "action spending cannot become negative");
Check(!LoboClientRules.CanSpendActions(3, 0) && !LoboClientRules.CanSpendActions(3, -1), "zero or negative costs are rejected");
Check(!LoboClientRules.OfficeSplit(900,400)&&LoboClientRules.OfficeSplit(1280,720),"landscape phone remains full width while desktop uses the 3D split");
Check(LoboClientRules.ActionRisk(3,5,0)=="NISKIE"&&LoboClientRules.ActionRisk(20,5,10)=="WYSOKIE","risk label describes pressure rather than exposing answer key");
Check(!LoboClientRules.TableEvidenceReady(3,3,0,0,0,false)&&LoboClientRules.TableEvidenceReady(3,3,1,0,0,false),"table mode investigates before first vote");
Check(!LoboRoomRules.CanOpenBallot(1,4,4)&&!LoboRoomRules.CanOpenBallot(2,4,0)&&!LoboRoomRules.CanOpenBallot(2,4,1)&&LoboRoomRules.CanOpenBallot(2,4,2)&&LoboRoomRules.CanOpenBallot(2,1,1),"online players investigate before voting");
Check(LoboClientRules.ModeGuideResource("solo_action")=="Narration/Mode/action"&&LoboClientRules.ModeGuideResource("secret text")=="","prepared rules narration has a fixed public mapping");
Check(LoboControlPolicy.InterfaceScale(1366,768,1)<LoboControlPolicy.InterfaceScale(1366,768,0)&&LoboControlPolicy.InterfaceScale(1366,768,2)>LoboControlPolicy.InterfaceScale(1366,768,0),"UI scale presets genuinely change logical element size");
Check(320/LoboControlPolicy.InterfaceScale(320,640,3)>=319,"large type never pushes narrow phone below usable width");
Check(LoboControlPolicy.PanelFraction(1300,720,false,1)<LoboControlPolicy.PanelFraction(1300,720,false,0)&&LoboControlPolicy.PanelFraction(1300,720,false,3)==1,"panel width options preserve 3D or offer full-width reading");
Check(LoboClientRules.UiScale(1366,768)<=1.2f && LoboClientRules.UiScale(1920,1080)<=1.35f,"desktop auto-scale leaves real room for the investigation");
Check(LoboClientRules.ModeTabs("solo_action").SequenceEqual(new[]{0,4,5}) && LoboClientRules.ModeTabs("solo_interrogate").SequenceEqual(new[]{0,4,5}),"fixed challenges keep only the relevant tabs");
Check(LoboClientRules.ModeTabs("solo_noir").Length==6 && LoboClientRules.ModeTabs("pass_play").Length==6,"investigation and table mode retain evidence and lab");
var npcIds=new[]{"npc-a","npc-b","npc-c","npc-d"};var activeIds=new[]{"u1","u2"};
Check(LoboRoomRules.BallotTargets("duo_coop",activeIds,npcIds,null).SequenceEqual(npcIds),"coop ballots target public suspects, never players");
Check(LoboRoomRules.BallotTargets("party_saboteur",activeIds,npcIds,null).SequenceEqual(activeIds),"social deduction ballots target players");
Check(LoboRoomRules.DecodeVote("duo_coop","",new Dictionary<string,int>{{"npc",2}},npcIds)=="npc-c","cooperative ballot uses supported Firestore integer answer field");
Check(LoboRoomRules.DecodeVote("duo_coop","u1",null,npcIds)=="","wrong player-target vote is rejected in coop");
var submitted=new Dictionary<string,string>{{"u1","npc-a"},{"observer","npc-b"}};
Check(LoboRoomRules.CompletedBallots("duo_coop",activeIds,npcIds,Array.Empty<string>(),submitted,null)==1,"observer cannot satisfy missing active ballot");
var quiz=new Dictionary<string,Dictionary<string,int>>{{"u1",new Dictionary<string,int>{{"q1",0},{"q2",3}}},{"u2",new Dictionary<string,int>{{"q1",1}}}};
Check(LoboRoomRules.CompletedBallots("duo_duel",activeIds,Array.Empty<string>(),new[]{"q1","q2"},submitted,quiz)==1,"duel finale waits for every answer from each player");
quiz["u2"]["q2"]=2;Check(LoboRoomRules.CompletedBallots("duo_blackmail",activeIds,Array.Empty<string>(),new[]{"q1","q2"},submitted,quiz)==2,"complete quiz ballots permit final score");

Check(LoboClientRules.UiScale(844, 390) >= .8f, "landscape phone retains touch-sized controls");
Check(!LoboClientRules.TwoColumns(390, LoboClientRules.UiScale(390, 844)), "portrait phone uses one column");
Check(LoboClientRules.TwoColumns(1920, LoboClientRules.UiScale(1920, 1080)), "desktop uses two columns");
Check(LoboClientRules.WrapMenuIndex(-1,13)==12 && LoboClientRules.WrapMenuIndex(13,13)==0, "world carousel wraps both directions");
Check(LoboClientRules.WrapMenuIndex(2,0)==0, "empty world gallery has a safe index");
Check(LoboClientRules.WorldGalleryColumns(320)==3 && LoboClientRules.WorldGalleryColumns(250)==2, "world gallery fits phone content");
Check(LoboClientRules.MenuNavigationColumns(260f) == 2, "narrow navigation keeps large touch targets");
Check(LoboClientRules.MenuNavigationColumns(340f) == 3, "phone navigation uses two rows");
Check(LoboClientRules.MenuNavigationColumns(700f) == 6, "desktop navigation fits one row");
Check(LoboClientRules.MenuColumns(260f) == 1, "narrow content uses one mode card per row");
Check(LoboClientRules.MenuColumns(330f) == 2, "phone content uses two touch tiles");
Check(LoboClientRules.MenuColumns(700f) == 4, "wide menu fits four mode tiles");
Check(!LoboClientRules.CanFinalizeSolo("solo_action", 1, 3, 40, 0, 0, false), "action mode cannot skip unplayed scenes");
Check(LoboClientRules.CanFinalizeSolo("solo_action", 3, 3, 90, 0, 0, false), "action mode completes without suspect selection");
Check(LoboClientRules.CanFinalizeSolo("solo_action", 1, 3, 95, 0, 0, false), "burned cover ends action mode");
Check(!LoboClientRules.CanFinalizeSolo("solo_interrogate", 0, 0, 0, 1, 3, false), "interrogation requires all rounds");
Check(LoboClientRules.CanFinalizeSolo("solo_interrogate", 0, 0, 0, 3, 3, false), "interrogation completes with all sealed answers");
Check(LoboClientRules.InterrogationSeconds(4) == 20 && LoboClientRules.InterrogationSeconds(1) == 50, "difficulty governs interrogation timer");

// --- Merged sabotage, tie-breaker runoff, vote timers & tension audio/vignette ---
Check(LoboClientRules.CanSabotage(0, true, false, true) && !LoboClientRules.CanSabotage(1, true, false, true), "sabotage is limited to one covert action");
Check(LoboClientRules.PrivateMole(true,false,LoboTableRoleKind.Mole) &&
    !LoboClientRules.PrivateMole(false,false,LoboTableRoleKind.Mole) &&
    !LoboClientRules.PrivateMole(true,true,LoboTableRoleKind.Mole) &&
    !LoboClientRules.PrivateMole(true,false,LoboTableRoleKind.Archivist),"only a private mole envelope exposes sabotage");
Check(LoboClientRules.AssignTableRoles(5,int.MaxValue).Count(x=>x==LoboTableRoleKind.Mole)==1,"one mole at the table");
var sab = LoboClientRules.ApplySabotage(LoboSabotageKind.TimeDrain, 0, 30, 0, true, false);
Check(sab.Allowed && sab.NextSabotageUsed == 1 && sab.NextTimePenaltySeconds == 20 && sab.NextHeat == 38, "time-drain sabotage adds penalty and heat");
var sabBlocked = LoboClientRules.ApplySabotage(LoboSabotageKind.HeatSpike, 1, 30, 0, true, false);
Check(!sabBlocked.Allowed, "repeated sabotage is blocked");

var tie = LoboClientRules.ResolveVotes(new[] { "u1", "u2", "u1", "u2" }, new[] { "u1", "u2", "u3" }, 0);
Check(tie.IsTie && tie.NeedsRunoff && !tie.Complete && tie.Leaders.Length == 2, "tie ballot triggers runoff round");
var tieFinal = LoboClientRules.ResolveVotes(new[] { "u1", "u2" }, new[] { "u1", "u2" }, LoboClientRules.MaxRunoffRounds);
Check(tieFinal.IsTie && !tieFinal.NeedsRunoff && tieFinal.Complete, "max runoff round hands tie to server resolution");
var win = LoboClientRules.ResolveVotes(new[] { "u1", "u1", "u2" }, new[] { "u1", "u2" }, 0);
Check(!win.IsTie && win.Complete && win.WinnerUid == "u1", "clear majority resolves immediately");

Check(LoboClientRules.TensionSeverity(15) == 0 && LoboClientRules.TensionSeverity(85) == 3, "tension severity scales with heat");
Check(LoboClientRules.HeartbeatBpm(20) == 0f && LoboClientRules.HeartbeatBpm(90) > 85f, "heartbeat stays silent at low heat and accelerates under tension");
Check(LoboClientRules.VignetteAlpha(10) < LoboClientRules.VignetteAlpha(95), "vignette intensifies with tension");
Check(LoboClientRules.VoteTimerPresets.Contains(30) && LoboClientRules.VoteTimerPresets.Contains(60), "vote timer presets include 30s and 60s");

// --- Theme palettes (all 13 worlds) ---
Check(LoboThemePalettes.Count == 13, "all 13 themes have dedicated palettes");
foreach (var id in LoboThemePalettes.OrderedIds)
{
    var p = LoboThemePalettes.Get(id);
    Check(!string.IsNullOrWhiteSpace(p.NewspaperName) && !string.IsNullOrWhiteSpace(p.StampCode), "theme palette has newspaper & stamp: " + id);
}

// --- Story engine (witness psychology, red-thread alibi analyzer, 2-act dispatch, newspaper finale) ---
var lobbyPlayers = new[]
{
    new LoboRoomPlayer { Uid = "host" },
    new LoboRoomPlayer { Uid = "guest" },
    new LoboRoomPlayer { Uid = "spectator", IsSpectator = true }
};
var lobbyReady = LoboRoomRules.Evaluate("party_saboteur", lobbyPlayers, "host", "host");
Check(lobbyReady.CanStart && lobbyReady.ActivePlayers == 2 && lobbyReady.Spectators == 1,
    "online lobby readiness counts active players separately from spectators");
var lobbyWaiting = LoboRoomRules.Evaluate("party_saboteur",
    new[] { lobbyPlayers[0] }, "host", "host");
Check(!lobbyWaiting.CanStart && lobbyWaiting.Message.Contains("Brakuje"),
    "online lobby blocks host start until the mode minimum is met");
var guestLobby = LoboRoomRules.Evaluate("party_saboteur", lobbyPlayers, "guest", "host");
Check(!guestLobby.CanStart && guestLobby.Message.Contains("gospodarza"),
    "online lobby keeps start authority with the host");
Check(LoboRoomRules.IsValidNickname("  Detektyw  ") &&
      !LoboRoomRules.IsValidNickname(" ") &&
      LoboRoomRules.NormalizeNickname("  A very long detective nickname  ").Length <= 24,
    "online nickname validation trims controls and enforces a safe length");
Check(LoboRoomRules.CanJoin("AB234", "Jan") && !LoboRoomRules.CanJoin("O0I1!", "J"),
    "online join validates invite code and nickname before network calls");


var witness = LoboStoryEngine.CreateWitnessState("npc-1", 2);
LoboStoryEngine.ApplyApproach(witness, "pressure");
Check(witness.QuestionsAsked == 1 && witness.Stress > 20, "pressure approach increases witness stress");
LoboStoryEngine.ApplyConfrontation(witness, "hit", "cracked");
Check(witness.Mood == LoboWitnessMood.Cracked && LoboStoryEngine.MoodLabelPl(witness.Mood) == "Pęknięty", "server cracked state updates witness mood");

var unpreparedWitness = LoboStoryEngine.CreateWitnessState("npc-2");
var noEvidencePressure = LoboStoryEngine.ForecastApproach(unpreparedWitness, "pressure", false);
var backedBluff = LoboStoryEngine.ForecastApproach(unpreparedWitness, "bluff", true);
var unsupportedBluff = LoboStoryEngine.ForecastApproach(unpreparedWitness, "bluff", false);
Check(noEvidencePressure.RiskLevel > 0 && noEvidencePressure.StressDelta > 0,
    "interview forecast exposes the cost of unsupported pressure");
Check(backedBluff.RiskLevel < unsupportedBluff.RiskLevel,
    "corroborating evidence makes a bluff safer than an unsupported claim");
unpreparedWitness.Mood = LoboWitnessMood.Defensive;
Check(LoboStoryEngine.ForecastApproach(unpreparedWitness, "pressure", false).RiskLevel == 3,
    "pressuring a defensive witness is flagged as a high-risk tactic");

var threads = new[]
{
    new LoboBoardThread { Id = "t1", SuspectId = "s1", SuspectName = "Jan", EvidenceId = "e1", EvidenceTitle = "Bilet 02:17", FoundAt = "Dworzec" }
};
var suspects = new[]
{
    new LoboSuspectSummary { Id = "s1", Name = "Jan", Role = "Kasjer", Alibi = "Byłem na dworcu o 02:17.", Testimony = "Nie widziałem biletu." }
};
var evidence = new[]
{
    new LoboEvidenceSummary { Id = "e1", Title = "Bilet 02:17", FoundAt = "Dworzec", Description = "Odbity o 02:17 na peronie.", Usable = true }
};
var analysis = LoboStoryEngine.AnalyzeBoard(threads, suspects, evidence);
Check(analysis.TotalThreads == 1 && analysis.TimeMatches >= 1 && analysis.PlaceMatches >= 1 && analysis.ReadinessScore > 40, "alibi analyzer detects matching times and keywords");

var episode = LoboStoryEngine.BuildDispatchEpisode("case-0217", "prl", "Jan", "Bilet 02:17");
Check(episode.Act1.Choices.Length == 2 && episode.Act2.Choices.Length == 2, "02:17 dispatch episode has two branching acts");
Check(LoboStoryEngine.BuildDryRemark("dispatch", 1, "lamp", true).Contains("Technik"), "dispatch dry remark follows selected branch");
Check(LoboStoryEngine.BuildDryRemark("solo_action", 0, "", false).Contains("Plan nie wypalił"), "solo action has failure feedback");
Check(LoboStoryEngine.BuildDryRemark("solo_interrogate", 0, "", true).Contains("Świadek"), "interrogation has outcome feedback");
Check(LoboStoryEngine.BuildDryRemark("pass_play", 0, "", true).Contains("Stół"), "pass and play has outcome feedback");
var sideCaseWin = LoboStoryEngine.EvaluateSideCase(true);
Check(sideCaseWin.ScoreDelta > 0 && sideCaseWin.HeatDelta < 0, "solved side case rewards score and reduces pressure");
var sideCaseLoss = LoboStoryEngine.EvaluateSideCase(false);
Check(sideCaseLoss.ScoreDelta < 0 && sideCaseLoss.HeatDelta > 0 && sideCaseLoss.TimePenaltyDelta > 0, "failed side case has persistent score, heat and time costs");



var edition = LoboStoryEngine.BuildNewspaperEdition("cyber", "Pętla w kamerze", true, false, "Kai", "Inspektor", "Sprawa zamknięta o świcie.", "Przeciek poranny.", 240, 300);
Check(edition.Masthead == "NET-FLASH 2089" && edition.StampLabel == "ZAMKNIĘTE" && edition.SideColumnBody.Contains("Przeciek"), "newspaper edition uses theme masthead and dispatch line");

// --- Offline save store (checksum, 12-action budget & Pass & Play exclusion) ---
var soloSave = new LoboSaveState
{
    caseJson = "{\"gameId\":\"g1\"}",
    caseId = "case-1",
    caseTitle = "Czarna wołga",
    mode = "solo_noir",
    theme = "prl",
    round = 3,
    actionsRemaining = 8,
    actionsSpent = 4,
    heat = 52
};
soloSave.elapsedSeconds = 925;
soloSave.interrogationRemainingSeconds = 17;
foreach(var id in new[]{"case-prl-01","case-classic-01","case-spy-01","case-wesele-01","case-biuro-01","case-rod-01","case-hotel-01","case-horror-01","case-occult-01","case-scifi-01","case-cyber-01","case-fantasy-01","case-custom-01","case-prl-02","case-hotel-02","case-horror-02","case-classic-02","case-spy-02","case-wesele-02","case-biuro-02","case-rod-02","case-occult-02","case-scifi-02","case-cyber-02","case-fantasy-02","case-prl-03","case-hotel-03","case-spy-03","case-cyber-03","case-scifi-03","case-classic-03","case-custom-02","case-custom-03","case-occult-03","case-occult-04","case-fantasy-04","case-biuro-04"})
{
    var chapter=LoboCaseFiles.Read(id);
    Check(chapter!=null && chapter.Opening.Length>20 && chapter.Turn.Length>20 && chapter.Win!=chapter.Loss &&
        chapter.Win.Length>20 && chapter.Loss.Length>20,id+" has a prologue, a witness scene and two epilogues");
    var file=LoboCaseFiles.Find(id);
    Check(file!=null && new[]{file.Answer,file.First,file.Second}.Distinct().Count()==3 && file.Twist.Length>0,id+" has a distinct side puzzle");
}
soloSave.sideChoice="III piętro";
LoboSaveStore.PrepareForSave(soloSave);
Check(LoboSaveStore.CanResume(soloSave), "valid solo save can be resumed");
soloSave.sideChoice="";
Check(!LoboSaveStore.CanResume(soloSave),"side case decision cannot be erased without invalidating checksum");
LoboSaveStore.PrepareForSave(soloSave);
Check(LoboSaveStore.BuildSummaryLabel(soloSave).Contains("Czarna wołga"), "save summary displays case title");

string sealedCaseBeforeTamper = soloSave.caseJson;
soloSave.caseJson = "tampered";
Check(!LoboSaveStore.CanResume(soloSave), "tampering with the sealed case payload invalidates the save");
soloSave.caseJson = sealedCaseBeforeTamper;
LoboSaveStore.PrepareForSave(soloSave);
soloSave.elapsedSeconds++;
Check(!LoboSaveStore.CanResume(soloSave), "elapsed investigation time is protected by the save checksum");
LoboSaveStore.PrepareForSave(soloSave);
soloSave.interrogationRemainingSeconds++;
Check(!LoboSaveStore.CanResume(soloSave), "interrogation deadline is protected by the save checksum");
LoboSaveStore.PrepareForSave(soloSave);
soloSave.actionsRemaining = 99;
Check(!LoboSaveStore.CanResume(soloSave), "tampered action budget fails checksum");

var ppSave = new LoboSaveState
{
    caseJson = "{\"gameId\":\"g2\"}",
    caseTitle = "Kret",
    mode = "pass_play",
    theme = "spy"
};
LoboSaveStore.PrepareForSave(ppSave);
Check(!LoboSaveStore.CanResume(ppSave), "pass_play saves are never resumed offline");

Console.WriteLine("LOBO Unity core smoke checks: OK");

var labSave = new LoboSaveState { caseTitle = "Laboratorium", caseJson = "{}", dispatchAct = 4,
    dispatchAct3Choice = "archive", fileTab = 5, uvModeEnabled = true, labComparisonsDone = 2 };
LoboSaveStore.PrepareForSave(labSave);
Check(LoboSaveStore.CanResume(labSave) && labSave.dispatchAct == 4 && labSave.fileTab == 5, "final dispatch and verdict survive save");
labSave.uvModeEnabled = false;
Check(!LoboSaveStore.CanResume(labSave), "UV state is covered by the save checksum");
var oldSave = new LoboSaveState { schemaVersion = 2, caseTitle = "Archiwum", caseJson = "{}", fileTab = 4 };
oldSave.checksum = LoboSaveStore.ComputeChecksum(oldSave);
Check(LoboSaveStore.CanResume(oldSave), "existing schema 2 cases remain readable");

Check(LoboClientRules.ApiFailureMessage(503).Contains("niedostępna") && !LoboClientRules.ApiFailureMessage(503).Contains("503"), "service quota error is presented as a readable game message");
Check(LoboClientRules.ApiFailureMessage(429).Contains("limit"), "request limit has an actionable message");
Check(LoboClientRules.NavigationCellWidth(330,3,4)*3+8<=330, "three mobile navigation cells plus spacing fit exactly");
Check(LoboClientRules.NavigationCellWidth(330,3,4)>100, "mobile cells use the available width");

Check(LoboClientRules.PresentationProgress(0, .35f, false) == 0f, "cinematic transition begins at the initial frame");
Check(LoboClientRules.PresentationProgress(.35f, .35f, false) == 1f && LoboClientRules.PresentationProgress(10f,.35f,false)==1f, "cinematic transition ends and cannot overshoot");
Check(LoboClientRules.PresentationProgress(0,.35f,true)==1f, "reduced motion resolves visual transitions immediately");
Check(LoboClientRules.CaseSignalLevel(20,25,false)==0 && LoboClientRules.CaseSignalLevel(65,30,false)==1 && LoboClientRules.CaseSignalLevel(30,95,false)==2, "case signal follows public pressure without answer keys");
Check(LoboClientRules.NarrationCue("case-custom-01","scene/cus-s1")=="Narration/case-custom-01/scene/cus-s1", "prepared narration uses stable case and scene paths");
Check(LoboClientRules.NarrationCue("../private","intro")=="" && LoboClientRules.NarrationCue("case-a","../secret")=="", "prepared narration rejects unexpected paths");

// --- Forensics Lab: UV notes, timeline collisions (±15m) & deduction readiness ---
var labSuspects = new[]
{
    new LoboSuspectSummary { Id = "s1", Name = "Jan", Role = "Kasjer", Alibi = "Byłem przy kasie o 02:10 i zamykałem okno.", Testimony = "Nic nie słyszałem." },
    new LoboSuspectSummary { Id = "s2", Name = "Ewa", Role = "Kierownik", Alibi = "Wyszłam o 01:15.", Testimony = "Nie miałam klucza." }
};
var labEvidence = new[]
{
    new LoboEvidenceSummary { Id = "e1", Title = "Bilet 02:17", FoundAt = "Dworzec", Description = "Odbity o 02:17 przy kasie.", Usable = true },
    new LoboEvidenceSummary { Id = "e2", Title = "Klucz", FoundAt = "Korytarz", Description = "Zabezpieczony o 04:00.", Usable = true }
};
var labTimeline = LoboLabEngine.BuildTimeline(labSuspects, labEvidence);
var labCollisions = LoboLabEngine.FindTimelineCollisions(labTimeline, 15);
Check(labCollisions.Count == 1 && !labCollisions[0].IsExact && labCollisions[0].DeltaMinutes == 7 && labCollisions[0].SuspectId == "s1", "timeline collision detects suspect alibi within 15 minutes of evidence");

var readinessThin = LoboLabEngine.EvaluateDeductionReadiness(labSuspects, labEvidence, Array.Empty<LoboBoardThread>(), labTimeline, 0, Array.Empty<string>());
Check(readinessThin.Score < 50 && readinessThin.MissingSteps.Count >= 3 && readinessThin.SuggestedSuspectId == "s1" && readinessThin.SuggestedEvidenceId == "e1", "thin lab state flags missing steps and suggests unpinned collision pair");

var readinessFull = LoboLabEngine.EvaluateDeductionReadiness(
    labSuspects,
    labEvidence,
    new[] { new LoboBoardThread { Id = "t1", SuspectId = "s1", SuspectName = "Jan", EvidenceId = "e1", EvidenceTitle = "Bilet 02:17", FoundAt = "Dworzec" } },
    labTimeline,
    2,
    new[] { "e1", "e2" });
Check(readinessFull.Score >= 90 && readinessFull.MissingSteps.Count == 0 && readinessFull.UvScannedCount == 2, "complete UV + lab comparisons + pinned collision yields high readiness");

string uvHint = LoboLabEngine.BuildUvNote(new LoboLabInputItem { Id = "e1", Title = "Bilet", Category = "ticket", FoundAt = "Dworzec", Description = "Odbity o 02:17." });
Check(uvHint.Contains("UV:") && uvHint.Contains("02:17"), "UV readout preserves evidence category insight and timestamp");

var v3Save = new LoboSaveState { schemaVersion = 3, caseTitle = "Wersja3", caseJson = "{}", dispatchAct = 2, labComparisonsDone = 1 };
v3Save.checksum = LoboSaveStore.ComputeChecksum(v3Save);
Check(LoboSaveStore.CanResume(v3Save), "existing schema 3 saves remain readable");

labSave.uvScannedEvidence = new[] { "e1", "e2" };
LoboSaveStore.PrepareForSave(labSave);
Check(LoboSaveStore.CanResume(labSave) && labSave.schemaVersion == 4 && labSave.uvScannedEvidence.Length == 2, "schema 4 save preserves UV scanned evidence list");
labSave.uvScannedEvidence = new[] { "e1" };
Check(!LoboSaveStore.CanResume(labSave), "tampering with UV scanned evidence invalidates checksum");


Check(LoboFieldRules.CanEnter("solo_noir", true, false, false, false, false, false), "field exploration works for local solo noir");
Check(!LoboFieldRules.CanEnter("solo_action", true, false, false, false, false, false), "field exploration cannot interrupt other mode");
Check(!LoboFieldRules.CanEnter("solo_noir", true, true, false, false, false, false), "field exploration cannot open during busy request");
Check(!LoboFieldRules.CanEnter("solo_noir", true, false, true, false, false, false), "field exploration blocks private envelopes");
Check(!LoboFieldRules.CanEnter("solo_noir", true, false, false, true, false, false), "field exploration blocks private ballot");
Check(!LoboFieldRules.CanEnter("solo_noir", true, false, false, false, true, false), "field exploration blocks intro");
Check(!LoboFieldRules.CanEnter("solo_noir", true, false, false, false, false, true), "field exploration blocks failed investigation");
Check(!LoboFieldRules.CanEnter("solo_noir", false, false, false, false, false, false), "field exploration requires case");
Check(LoboFieldRules.StateOf("e1", false, 1, 1, false, false, 2) == LoboFieldEvidenceState.Ready, "field evidence available");
Check(LoboFieldRules.StateOf("e1", false, 2, 1, false, false, 2) == LoboFieldEvidenceState.Locked, "field evidence respects unlock round");
Check(LoboFieldRules.StateOf("e1", true, 1, 1, true, false, 2) == LoboFieldEvidenceState.Lost, "burned evidence cannot be reused");
Check(LoboFieldRules.StateOf("e1", false, 1, 1, true, true, 2) == LoboFieldEvidenceState.Lost, "burned IDs override revealed state");
Check(LoboFieldRules.StateOf("e1", false, 1, 1, true, false, 0) == LoboFieldEvidenceState.Collected, "already revealed evidence remains reviewable with no budget");
Check(LoboFieldRules.StateOf("e1", false, 1, 1, false, false, 0) == LoboFieldEvidenceState.NoActions, "field evidence cannot bypass budget");
Check(LoboFieldRules.StateOf("", false, 1, 1, false, false, 4) == LoboFieldEvidenceState.Lost, "empty evidence ID is unavailable");
Check(LoboFieldRules.PageCount(7)==2 && LoboFieldRules.PageCount(0)==1, "field paging never hides later evidence");
Check(LoboFieldRules.ClampPage(99,7)==1 && LoboFieldRules.ClampPage(-1,7)==0, "field paging clamps invalid pages");
Check(LoboFieldRules.Cost(LoboFieldEvidenceState.Ready)==1 && LoboFieldRules.Cost(LoboFieldEvidenceState.Collected)==0, "field and dossier costs agree");
Check(LoboFieldRules.Cost(LoboFieldEvidenceState.NoActions)==-1 && LoboFieldRules.Cost(LoboFieldEvidenceState.Lost)==-1, "blocked field evidence cannot consume actions");
Check(LoboFieldRules.DispatchLine(LoboFieldEvidenceState.Ready).Contains("papier", StringComparison.OrdinalIgnoreCase), "dark humor is about paperwork, not clue facts");

Check(LoboDirector.Next("solo_noir",false,false,12,0,false,0,0)==LoboMissionStep.Field,"director sends new investigation into 3D terrain");
Check(LoboDirector.Next("solo_noir",false,false,11,1,false,0,0)==LoboMissionStep.Witness,"director routes secured evidence to witnesses");
Check(LoboDirector.Next("solo_noir",false,false,10,1,true,0,0)==LoboMissionStep.Lab,"director proposes lab before theory");
Check(LoboDirector.Next("solo_noir",false,false,9,2,true,1,0)==LoboMissionStep.Board,"director proposes linking corroborating clues");
Check(LoboDirector.Next("solo_noir",false,false,8,2,true,1,1)==LoboMissionStep.Verdict,"director proposes report without forcing it");
Check(LoboDirector.Next("solo_noir",false,false,0,0,false,0,0)==LoboMissionStep.Verdict,"director doesn't recommend unaffordable actions");
Check(LoboDirector.Next("solo_action",false,false,3,0,false,0,0)==LoboMissionStep.Action,"action mode remains a tactical sequence");
Check(LoboDirector.Next("solo_interrogate",true,false,3,1,true,1,1)==LoboMissionStep.Verdict,"completed timed interrogation goes to report");
Check(LoboDirector.Next("pass_play",false,false,3,1,true,0,0)==LoboMissionStep.Team,"team mode never routes away from privacy workflow");
Check(LoboDirector.Next("solo_action",false,true,0,0,false,0,0)==LoboMissionStep.Verdict,"failed mode goes to report");
Check(LoboNarrationPolicy.PreparedOnly("https://lobo-preview.xelnarek.workers.dev",false),"Cloudflare never requests paid narration");
Check(LoboNarrationPolicy.PreparedOnly("https://lobo-unity.vercel.app",false),"Vercel never requests paid narration");
Check(LoboNarrationPolicy.PreparedOnly("https://custom.example.com",true),"archive source does not request paid narration");
Check(!LoboNarrationPolicy.PreparedOnly("https://workers.dev.example.com",false),"host boundary prevents false match");
Check(!LoboNarrationPolicy.CanPlay(false,false,false,false,false),"disabled audio blocks replay");
Check(!LoboNarrationPolicy.CanPlay(true,true,false,false,false),"captions-only blocks replay");
Check(!LoboNarrationPolicy.CanPlay(true,false,true,false,false),"private role blocks replay");
Check(!LoboNarrationPolicy.CanPlay(true,false,false,true,false),"private ballot blocks replay");
Check(!LoboNarrationPolicy.CanPlay(true,false,false,false,true),"timed interrogation blocks replay");
Check(LoboNarrationPolicy.CanPlay(true,false,false,false,false),"public narration can replay");

// A photograph alone is not evidence; old one-angle click-through must fail.
Check(LoboClientRules.CleanSignal(.42f) && LoboClientRules.CleanSignal(.58f) && !LoboClientRules.CleanSignal(.41f) && !LoboClientRules.CleanSignal(.59f),"radio marks only the visible interval");
var vault=new LoboNightCase{tests=1};
Check(!vault.OpenSafe(217) && vault.wrongCodes==0,"safe needs UV and key");
vault.drawer=vault.ultraviolet=true;
Check(!vault.OpenSafe(271) && vault.OpenSafe(217) && !vault.OpenSafe(217) && vault.tests==2 && vault.Valid,"safe pays once");
var locked=new LoboNightCase{drawer=true,ultraviolet=true};
for(int n=0;n<3;n++)locked.OpenSafe(0);
Check(!locked.OpenSafe(217) && locked.Valid,"three misses permanently lock the safe");
var assistance=new LoboNightCase();
Check(assistance.UseHint(0).Length>0 && assistance.hints==1 && !assistance.IsPrepared(0) && assistance.UseHint(0)=="" && assistance.UseHint(2)=="","hints are optional, local, once per item, and cannot solve evidence");
Check(assistance.UseHint(1).Length>0 && assistance.MoveTo(1) && assistance.UseHint(2).Length>0 && assistance.hints==3 && !assistance.CanHint(3) && assistance.Valid,"hint allowance persists globally across zones");
var interactive=new LoboNightCase();
Check(!interactive.Photograph(LoboNightCase.Tape,0),"unexamined tape cannot be registered by a photo");
Check(!interactive.TuneRecorder(0) && interactive.TuneRecorder(1) && interactive.Photograph(0,0),"recorder requires selecting the matching audio segment");
Check(!interactive.VerifyInvoice(2) && interactive.OpenKit() && !interactive.VerifyInvoice(0) && interactive.VerifyInvoice(2),"medical kit requires opening and identifying the invoice");
Check(interactive.Photograph(1,0) && interactive.Pending && !interactive.MoveTo(1),"alarm interrupts movement");
Check(interactive.Respond(true) && !interactive.SweepTorch(1) && interactive.MoveTo(1) && !interactive.SweepTorch(0) && interactive.SweepTorch(1),"spatial trace requires correct corridor target");
Check(!interactive.Photograph(3,0) && !interactive.TestClock(90,0) && !interactive.TestClock(0,45) && interactive.TestClock(0,0),"clock requires actual underside alignment");
Check(interactive.Photograph(2,0) && interactive.Photograph(3,0),"each investigated prop can be documented");
var legacy=new LoboNightCase{photos=1};
Check(legacy.Valid && legacy.IsPrepared(0) && !legacy.CanPhotograph(0) && !legacy.IsPrepared(1),"old captured evidence preserved without unlocking other props");
var early=new LoboNightCase();early.TuneRecorder(1);early.Photograph(0,0);early.OpenKit();early.VerifyInvoice(2);early.Photograph(1,0);early.Respond(true);early.Compare(0,1);early.Interview(-1);
Check(early.CanFileIncomplete && early.Submit(0,1) && early.verdict==2 && early.earlyReport && early.Valid && !early.Has(2),"skipping spatial clue gives materially incomplete court result");
foreach(int variant in new[]{0,1})
foreach(bool save in new[]{false,true})
foreach(bool anger in new[]{false,true})
foreach(int suspect in new[]{0,1,2})
foreach(int reason in new[]{0,1,2})
{
    var night=new LoboNightCase { variant=variant };
    if(night.Submit(0,1) || night.Photograph(0,90) || night.Photograph(3,float.NaN)) throw new Exception("Premature action");
    if(!night.OpenKit() || !night.VerifyInvoice(2) || !night.TuneRecorder(1) ||
       !night.Photograph(1,0) || night.Photograph(1,0) || !night.Photograph(0,12) || !night.Pending ||
       night.Photograph(2,0) || !night.Respond(save) || night.Respond(!save)) throw new Exception("Dispatch");
    if(!night.MoveTo(1) || !night.SweepTorch(night.ScanTarget) || !night.Photograph(2,-32)) throw new Exception("Physical corridor trace");
    night.Compare(1,2); night.Compare(2,1); night.Compare(2,0);
    night.Interview(-1);
    if(anger){night.Interview(-2);night.Interview(0);}
    night.Interview(2);
    if(night.statement==anger || night.tests!=1 || !night.Valid)throw new Exception("Consequences");
    night.Place(1);night.Place(0);night.Place(2);
    int expected=suspect!=variant || reason!=1 ? 1 : save ? (anger ? 2 : 4) : 3;
    if(!night.Submit(suspect,reason) || night.verdict!=expected || night.Submit(variant,1))throw new Exception("Finality");
}
Check(true,"Night shift: 72 combinations of identity, rescue, witness and accusation");

Check(LoboAdventureRules.WantsDirectAdventure("https://lobo.test/unity/index.html?mode=adventure"), "direct adventure deep link");
Check(!LoboAdventureRules.WantsDirectAdventure("https://lobo.test/unity/index.html?room=ABCDE"), "room link does not select adventure");

// --- Bulwar Ikara visual/quest expansion regression checks ---
var exp = new LoboAdventureProgress();
LoboAdventureRules.InitializeEstate(exp, false);
Check(LoboAdventureRules.StartGrazynaQuest(exp) && !LoboAdventureRules.StartGrazynaQuest(exp), "Grazyna quest starts once");
Check(LoboAdventureRules.CanTrackGrazyna(exp) && LoboAdventureRules.ToggleGrazynaScent(exp), "Grazyna coin scent tracks exclusively");
Check(LoboAdventureRules.ActiveScent(exp) == "estate-grazyna-coin", "Grazyna active scent id matches target");
Check(LoboAdventureRules.FindGrazynaCoin(exp, true) && !LoboAdventureRules.FindGrazynaCoin(exp, true), "Grazyna coin collected once");
Check(!LoboAdventureRules.CompleteGrazynaQuest(exp, 1) && exp.grazynaMistakes == 1, "wrong Grazyna answer records mistake");
Check(LoboAdventureRules.CompleteGrazynaQuest(exp, 0) && exp.grazynaDone, "correct Grazyna answer completes quest");

Check(LoboAdventureRules.StartZdzislawQuest(exp), "Zdzislaw quest starts");
Check(!LoboAdventureRules.CompleteZdzislawQuest(exp), "Zdzislaw locked before both anomalies");
Check(LoboAdventureRules.RecordZdzislawAnomaly(exp, LoboAdventureRules.ZdzislawBusAnomaly), "Zdzislaw bus anomaly recorded");
Check(LoboAdventureRules.RecordZdzislawAnomaly(exp, LoboAdventureRules.ZdzislawManholeAnomaly), "Zdzislaw manhole anomaly recorded");
Check(LoboAdventureRules.CompleteZdzislawQuest(exp) && exp.zdzislawDone, "Zdzislaw quest completes with both anomalies");
var nightBus=new LoboAdventureProgress{estateInitialized=true};
Check(!LoboAdventureRules.ReceiveLine000(nightBus,98.4f,1,false),"Line 000 requires a real stop visit or recovered signal");
Check(LoboAdventureRules.StartZdzislawQuest(nightBus),"Start the anomaly quest before reading the timetable");
LoboAdventureRules.RecordBusCheck(nightBus);
Check(nightBus.zdzislawAnomalies==1&&nightBus.streetReels==1&&nightBus.busCheckCount==1&&
    LoboAdventureMapRules.CaseStep(nightBus,"case-anomaly").Hint.Contains("studzienkę"),"One stop visit records both the secret and the measurement");
Check(!LoboAdventureRules.ReceiveLine000(nightBus,98.3f,1,false)&&!LoboAdventureRules.ReceiveLine000(nightBus,98.5f,1,true)&&
    !LoboAdventureRules.ReceiveLine000(nightBus,98.4f,.22f,false)&&!LoboAdventureRules.ReceiveLine000(nightBus,float.NaN,1,false),"Dial rejects noise, wrong frequency and premature calls");
Check(LoboAdventureRules.ReceiveLine000(nightBus,98.4f,.47f,false)&&nightBus.line000Ticket&&
    !nightBus.radioTuned&&!nightBus.archiveOpened&&!nightBus.zdzislawDone,"A stable bus signal yields a ticket without solving the station or the other anomaly");
LoboAdventureRules.RecordBusCheck(nightBus);
Check(!LoboAdventureRules.ReceiveLine000(nightBus,98.4f,1,false)&&nightBus.streetReels==1&&
    LoboAdventureRules.JournalEntries(nightBus).Count(j=>j.StartsWith("Bilet 000"))==1,"Ticket and journal entry are unique on replay");
Check(LoboAdventureRules.RecordZdzislawAnomaly(nightBus,2)&&LoboAdventureRules.CompleteZdzislawQuest(nightBus),"The normal map reward is still earned after both measurements");
var priorBus=new LoboAdventureProgress{estateInitialized=true,zdzislawStarted=true,zdzislawAnomalies=1,streetReels=8};
LoboAdventureRules.InitializeEstate(priorBus,true);
Check(priorBus.streetReels==9&&!priorBus.line000Ticket&&LoboAdventureRules.ReceiveLine000(priorBus,98.4f,0,true),
    "Recover a missing street discovery in an existing quest, preserving other bits and reduced motion");
var earlyBus=new LoboAdventureProgress{estateInitialized=true};
LoboAdventureRules.RecordBusCheck(earlyBus);
Check(earlyBus.zdzislawAnomalies==0&&LoboAdventureRules.StartZdzislawQuest(earlyBus)&&earlyBus.zdzislawAnomalies==1,
    "The timetable can be investigated before meeting the witness");
var oldMap=new LoboAdventureProgress{estateInitialized=true,zdzislawDone=true,zdzislawAnomalies=3};
LoboAdventureRules.InitializeEstate(oldMap,true);
Check(LoboAdventureRules.HasLine000Signal(oldMap)&&!oldMap.line000Ticket,"A completed legacy map unlocks the tuner without inventing a ticket");
var allBits=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
var restoredBus=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(nightBus,allBits),allBits)!;
LoboAdventureRules.InitializeEstate(restoredBus,true);
Check(restoredBus.line000Ticket&&restoredBus.zdzislawDone&&restoredBus.streetReels==1&&restoredBus.busCheckCount==2,"Line 000 and quest progress survive a JSON round trip");


Check(LoboAdventureRules.StartDamianQuest(exp), "Damian quest starts");
Check(!LoboAdventureRules.CompleteDamianQuest(exp, 0), "Damian locked before stamp found");
Check(LoboAdventureRules.FindDamianStamp(exp) && !LoboAdventureRules.CompleteDamianQuest(exp, 1), "wrong Damian answer retries");
Check(LoboAdventureRules.CompleteDamianQuest(exp, 0) && exp.damianDone, "correct Damian answer completes quest");

Check(LoboAdventureRules.FindExtraDwarf(exp, LoboAdventureRules.DwarfParagonek) &&
      LoboAdventureRules.FindExtraDwarf(exp, LoboAdventureRules.DwarfWiertarus) &&
      LoboAdventureRules.FindExtraDwarf(exp, LoboAdventureRules.DwarfZaginionek) &&
      LoboAdventureRules.TotalDwarvesFound(exp) == 3, "all three new Wroclaw dwarves count toward total");
Check(LoboAdventureRules.FindParkKrasnal(exp) && LoboAdventureRules.TotalDwarvesFound(exp) == 4, "Biletus + 3 new dwarves equal 4/4");
Check(LoboAdventureRules.RecordIntercomBuzz(exp, 4) && !LoboAdventureRules.RecordIntercomBuzz(exp, 4), "intercom buzz records once per slot");
Check(LoboAdventureRules.RecordDumpsterRead(exp) && !LoboAdventureRules.RecordDumpsterRead(exp), "dumpster note records once");
LoboAdventureRules.RecordBusCheck(exp);
LoboAdventureRules.RecordPigeonScare(exp);
LoboAdventureRules.RecordKluskaPet(exp);
Check(exp.busCheckCount == 1 && exp.pigeonScares == 1 && exp.kluskaPets == 1, "Easter egg counters increment");
Check(LoboAdventureRules.TotalSideQuestsDone(exp) == 3, "side quest counter reflects Grazyna, Zdzislaw, Damian");
var expJournal = LoboAdventureRules.JournalEntries(exp);
Check(expJournal.Any(j => j.Contains("Paragon VIP")) && expJournal.Any(j => j.Contains("98,4 MHz")) && expJournal.Any(j => j.Contains("Złota Karta Kawowa")), "new quest lore appears in journal");

var callsLegacy=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>("{\"estateInitialized\":true}",caseSaveOptions)!;
Check(!LoboAdventureRules.InspectCallNote(callsLegacy)&&!LoboAdventureRules.AskCalls(callsLegacy,LoboAdventureRules.CallShop)&&LoboAdventureRules.DialExchange(callsLegacy,"926")==""&&!LoboAdventureMapRules.OpenCases(callsLegacy).Any(),"No phone route before the physical list");
Check(LoboAdventureRules.CallsHalinaResponse(callsLegacy)=="","Unopened Piotr case keeps both normal Halina conversations unchanged");
foreach(int rumorState in new[]{0,1,2}){
    var rumorSave=new LoboAdventureProgress{estateInitialized=true,estateClues=LoboAdventureRules.EstateList|LoboAdventureRules.EstateHalina,ikarClues=1,piotrCalls=rumorState==0?1:15,piotrBroadcast=rumorState};
    var beforeRumor=System.Text.Json.JsonSerializer.Serialize(rumorSave,caseSaveOptions);
    var heard=LoboAdventureRules.CallsHalinaResponse(rumorSave);
    Check(heard.Contains(rumorState==0?"Kochana":rumorState==1?"Puściłam":"Ja nic nie wiem"),"Returning Bulwar witness can discuss the current Piotr rumor "+rumorState);
    Check(System.Text.Json.JsonSerializer.Serialize(rumorSave,caseSaveOptions)==beforeRumor,"Rumor reply does not change witness or envelope progress");
}
foreach(bool shopFirst in new[]{true,false}){
    var calls=new LoboAdventureProgress{estateInitialized=true,estateClues=shopFirst?1:31,estateSolved=!shopFirst,intercomBuzzMask=9};
    int original=calls.estateClues;
    Check(LoboAdventureRules.InspectCallNote(calls)&&!LoboAdventureRules.InspectCallNote(calls)&&LoboAdventureMapRules.OpenCases(calls).Contains("case-calls"),"The list reverse opens a case once, including a late return");
    int firstCall=shopFirst?LoboAdventureRules.CallShop:LoboAdventureRules.CallWatch;
    Check(!LoboAdventureRules.AskCalls(calls,6)&&LoboAdventureRules.AskCalls(calls,firstCall)&&!LoboAdventureRules.AskCalls(calls,firstCall),"Two distinct accounts required");
    Check(LoboAdventureRules.DialExchange(calls,"926")!=LoboAdventureRules.CallRecording&&!LoboAdventureRules.BroadcastCalls(calls,1),"Guessing before corroboration cannot complete the case");
    foreach(var code in new[]{"000","007","013","217","404"}){
        string line=LoboAdventureRules.DialExchange(calls,code);
        Check(line==LoboAdventureRules.DialExchange(calls,code)&&LoboAdventureRules.JournalEntries(calls).Count(x=>x.Contains(line))==1,"Unique hidden line "+code);
    }
    calls=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(calls,caseSaveOptions),caseSaveOptions)!;
    Check(calls.switchboardExtras==31&&calls.intercomBuzzMask==9&&LoboAdventureRules.AskCalls(calls,shopFirst?LoboAdventureRules.CallWatch:LoboAdventureRules.CallShop),"Phone discoveries survive a save and preserve flat buzzes");
    Check(LoboAdventureRules.DialExchange(calls,"962")!=LoboAdventureRules.CallRecording&&!LoboAdventureRules.BroadcastCalls(calls,2)&&LoboAdventureRules.DialExchange(calls,"926")==LoboAdventureRules.CallRecording,"Order matters, no approval before playback");
    calls=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(calls,caseSaveOptions),caseSaveOptions)!;
    Check(!LoboAdventureRules.BroadcastCalls(calls,0)&&LoboAdventureRules.BroadcastCalls(calls,shopFirst?1:2)&&!LoboAdventureRules.BroadcastCalls(calls,shopFirst?2:1),"One irrevocable audience after replay checkpoint");
    Check(LoboAdventureRules.CallsEpilogue(calls).Contains(shopFirst?"passat":"dyskrecję")&&LoboAdventureRules.TaskRows(calls).Single(x=>x.Id=="case-calls").Done&&!LoboAdventureMapRules.OpenCases(calls).Contains("case-calls")&&calls.estateClues==original&&calls.estateSolved==!shopFirst,"Audience affects epilogue, not the five mandatory clues");
    calls.finaleStarted=true;
    Check(LoboAdventureRules.DialExchange(calls,"007")==""&&!LoboAdventureRules.InspectCallNote(calls),"No switchboard in the office");
}
var lateQuests=new LoboAdventureProgress{letterStage=1,jarStage=1,cellarRelic=true,tideValves=3,foundWinder=true};
Check(LoboAdventureRules.TotalSideQuestsDone(lateQuests)==0,"unresolved leads stay out of completed cases");
lateQuests.letterStage=3;lateQuests.jarStage=2;lateQuests.parcelChoice=2;lateQuests.clockRunning=true;lateQuests.tideEnding=2;
Check(LoboAdventureRules.TotalSideQuestsDone(lateQuests)==5 && LoboAdventureRules.CompletedSideCases(lateQuests).Contains("Relikt"),"private decisions and cellar ending appear in progress");
lateQuests.tideEnding=1;lateQuests.parcelChoice=1;lateQuests.letterStage=2;
lateQuests.ikarSolved=lateQuests.depositQuestDone=lateQuests.holidayLightsFixed=lateQuests.parkGoblinRevealed=true;
lateQuests.tomaszQuestDone=lateQuests.grazynaDone=lateQuests.zdzislawDone=lateQuests.damianDone=true;
Check(!LoboAdventureRules.AdvanceBell(lateQuests,2)&&LoboAdventureRules.AdvanceBell(lateQuests,1),"bell needs Ada first");
lateQuests=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(lateQuests,new System.Text.Json.JsonSerializerOptions{IncludeFields=true}),new System.Text.Json.JsonSerializerOptions{IncludeFields=true})!;
Check(LoboAdventureRules.AdvanceBell(lateQuests,2)&&LoboAdventureRules.AdvanceBell(lateQuests,3)&&!LoboAdventureRules.AdvanceBell(lateQuests,3),"Mirek and Irena after reload, one completion");
lateQuests.breadLeadStage=3;lateQuests.parishDecision=1;
Check(LoboAdventureRules.InRanch(18.5f,-92)&&LoboAdventureRules.InRanch(47,-92)&&!LoboAdventureRules.InRanch(18.5f,-88)&&!LoboAdventureRules.InRanch(-34,-92)&&!LoboAdventureRules.InRanch(49,-92),"park gate and one-sided ranch save bounds");
Check(!LoboAdventureRules.RanchEvidence(lateQuests,0,true),"meet Rafal before ranch quest");
lateQuests.ranchMet=true;
Check(!LoboAdventureRules.RanchEvidence(lateQuests,3,false)&&!LoboAdventureRules.DecideRanch(lateQuests,1),"no borrowed dog or early ranch verdict");
foreach(int pen in new[]{2,1,0,3})Check(LoboAdventureRules.RanchEvidence(lateQuests,pen,true)&&!LoboAdventureRules.RanchEvidence(lateQuests,pen,true),"unique pen clue");
var ranchJson=System.Text.Json.JsonSerializer.Serialize(lateQuests,new System.Text.Json.JsonSerializerOptions{IncludeFields=true});
var otherRanch=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(ranchJson,new System.Text.Json.JsonSerializerOptions{IncludeFields=true})!;
Check(!LoboAdventureRules.DecideRanch(lateQuests,0)&&LoboAdventureRules.DecideRanch(lateQuests,1)&&!LoboAdventureRules.DecideRanch(lateQuests,2)&&LoboAdventureRules.DecideRanch(otherRanch,2)&&LoboAdventureRules.JournalEntries(otherRanch).Any(x=>x.Contains("prezeską")),"distinct one-time verdicts after save");
var noseCase=new LoboAdventureProgress();
const string tunnel=LoboAdventureRules.RanchTunnel;
Check(!LoboAdventureRules.TrackErrand(noseCase,tunnel)&&!LoboAdventureRules.StampRanch(noseCase,0),"ranch scent and desk locked before meeting");
noseCase.ranchMet=true;noseCase.dogStay=true;
Check(LoboAdventureRules.TrackErrand(noseCase,tunnel)&&!noseCase.dogStay&&LoboAdventureRules.ActiveScent(noseCase)==tunnel,"Kluska takes the rabbit trail");
var saveFields=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
LoboAdventureProgress ReloadAdventureState(LoboAdventureProgress state)=>System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(state,saveFields),saveFields)!;
noseCase=ReloadAdventureState(noseCase);
Check(LoboAdventureRules.ActiveScent(noseCase)==tunnel&&!LoboAdventureRules.RanchEvidence(noseCase,3,false)&&LoboAdventureRules.RanchEvidence(noseCase,3,true)&&LoboAdventureRules.ActiveScent(noseCase)==""&&!LoboAdventureRules.TrackErrand(noseCase,tunnel),"saved scent requires dog at tunnel and clears once");
Check(!LoboAdventureRules.StampRanch(noseCase,1)&&!LoboAdventureRules.StampRanch(lateQuests,0)&&LoboAdventureRules.StampRanch(lateQuests,2)&&!LoboAdventureRules.StampRanch(lateQuests,2)&&lateQuests.ranchPrint==0,"incorrect stamp voids only the form");
foreach(var route in new[]{lateQuests,otherRanch}){
    int start=route.ranchVerdict==2?0:2;
    Check(LoboAdventureRules.StampRanch(route,start)&&LoboAdventureRules.StampRanch(route,1),"president determines order");
    var loadedForm=ReloadAdventureState(route);
    Check(loadedForm.ranchPrint==2&&LoboAdventureRules.StampRanch(loadedForm,2-start)&&!LoboAdventureRules.StampRanch(loadedForm,start)&&loadedForm.ranchPrint==3&&loadedForm.ranchClues==15&&LoboAdventureRules.JournalEntries(loadedForm).Any(x=>x.StartsWith("Kwit 217")),"resume, unique receipt and journal");
}

Check(LoboAdventureRules.DetailLevel(19*19,0,1,true)==2&&LoboAdventureRules.DetailLevel(25*25,0,2,true)==1,
    "Vegetation uses two mesh tiers at low graphics quality");
Check(LoboAdventureRules.DetailLevel(23*23,0,2,true)==2&&LoboAdventureRules.DetailLevel(23*23,0,1,true)==1,
    "The detail band holds its current level instead of reallocating on each crossing");
Check(LoboAdventureRules.DetailLevel(65*65,0,1,true)==1&&LoboAdventureRules.DetailLevel(67*67,0,1,true)==0&&
    LoboAdventureRules.DetailLevel(65*65,0,0,true)==0&&LoboAdventureRules.DetailLevel(65*65,2,0,true)==1,
    "Outer streaming band releases far batches and honours the changed quality rank");
Check(LoboAdventureRules.DetailLevel(39*39,0,0,false)==2&&LoboAdventureRules.DetailLevel(45*45,0,2,false)==0,
    "Static decorations never request a missing low resolution mesh");
Check(LoboAdventureRules.GroundRate(1.33f,false,false,true,.02f,.02f)==1&&
    LoboAdventureRules.GroundRate(4.6f,false,true,true,.02f,.02f)==1,
    "Joanna follows measured walk and run ground speeds");
Check(LoboAdventureRules.GroundRate(.72f,true,false,false,.02f,.02f)==1&&
    LoboAdventureRules.GroundRate(2.05f,true,true,false,.02f,.02f)==1,
    "Kluska uses a separate contact speed for each gait");
Check(LoboAdventureRules.GroundRate(0,false,false,true,.02f,.02f)==0&&
    LoboAdventureRules.GroundRate(2.5f,false,false,false,.10f,.5f)==.2f&&
    LoboAdventureRules.GroundRate(2.5f,false,false,false,.06f,.02f)==1,
    "Wall contact, browser stalls and staggered walker ticks avoid extra strides");
Check(LoboAdventureRules.ResidentYield(.7f,-.2f)&&LoboAdventureRules.ResidentYield(1.3f,.9f),"resident yields to actual close crossing");
Check(!LoboAdventureRules.ResidentYield(2.2f,.9f)&&!LoboAdventureRules.ResidentYield(1.3f,-.9f),"nearby residents do not all stop because player is nearby");
Check(LoboAdventureRules.ResidentDwell(0,0,false)>=1.4f&&LoboAdventureRules.ResidentDwell(7,3,false)!=LoboAdventureRules.ResidentDwell(0,0,false),"resident routine differs across person and waypoint");
Check(LoboAdventureRules.ResidentDwell(7,3,true)>=4f,"activity earns a visible pause");
Check(LoboAdventureRules.ResidentPairDistance(3.2f)&&!LoboAdventureRules.ResidentPairDistance(7.5f),"social exchanges use conversational range");
Check(LoboAdventureRules.TurnStride(-1f)<LoboAdventureRules.TurnStride(0)&&
    LoboAdventureRules.TurnStride(0)<LoboAdventureRules.TurnStride(.7f)&&LoboAdventureRules.TurnStride(1)==1,
    "Dog and neighbours shorten strides into corners and recover at alignment");
Check(LoboAdventureRules.HeavyMobileWindow(true,2,28,26,1.65f),"Sustained 17 fps mobile pressure gets an early quality step");
Check(!LoboAdventureRules.HeavyMobileWindow(true,2,28,1,1.8f)&&!LoboAdventureRules.HeavyMobileWindow(true,2,6,6,2f),"A long upload or a short sample cannot trigger the mobile shortcut");
Check(!LoboAdventureRules.HeavyMobileWindow(false,2,28,28,1.7f)&&!LoboAdventureRules.HeavyMobileWindow(true,0,28,28,1.7f),"Early step stays above the floor and off desktop");
Check(LoboAdventureRules.SameLogicalViewport(1301,2429,3.33f,781,1459,2f),"Adaptive display density preserves the held joystick");
Check(!LoboAdventureRules.SameLogicalViewport(780,1688,2,1688,780,2),"Real orientation changes still release both joysticks");
int parkSlow=0,parkFast=0;
int ParkBudget(float fps)=>LoboAdventureRules.EstateBudgetChange(fps,true,ref parkSlow,ref parkFast);
Check(ParkBudget(.8f)==0&&ParkBudget(29)==0&&ParkBudget(22)==0,"One isolated hitch never lowers street quality");
Check(ParkBudget(.75f)==-1&&parkSlow==0,"Consecutive slow windows including over-one-second frames step down");
Check(ParkBudget(30)==0&&ParkBudget(30)==0&&ParkBudget(30)==1,"Only three stable mobile windows restore one step");
Check(ParkBudget(30)==0&&ParkBudget(25)==0&&ParkBudget(30)==0&&parkFast==1,"Unstable frame times cannot cause an upgrade");
var gymOld=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>("{\"estateInitialized\":true,\"estateClues\":3}",optsBag)!;
Check(gymOld.gymStage==0&&!LoboAdventureMapRules.OpenCases(gymOld).Contains("case-gym")&&!LoboAdventureRules.HearGymWitness(gymOld),"Old saves start without a gym task");
Check(!LoboAdventureRules.TrackErrand(gymOld,LoboAdventureRules.GymTin)&&!LoboAdventureRules.TakeGymTin(gymOld,LoboAdventureRules.GymTin,true)&&!LoboAdventureRules.CloseGym(gymOld,3),"No early gym pickup or reward");
Check(LoboAdventureRules.BeginGym(gymOld)&&!LoboAdventureRules.BeginGym(gymOld)&&LoboAdventureMapRules.OpenCases(gymOld).Contains("case-gym"),"Accept once and see the new park case on the map");
Check(!LoboAdventureRules.TakeGymTin(gymOld,LoboAdventureRules.GymTin,true)&&!LoboAdventureRules.TakeGymTin(gymOld,"estate-gym-one",true),"Guessing and passive proximity are insufficient");
Check(LoboAdventureRules.TrackErrand(gymOld,LoboAdventureRules.GymTin)&&!LoboAdventureRules.TakeGymTin(gymOld,LoboAdventureRules.GymTin,false),"Kluska must reach the tin");
var gymDog=System.Text.Json.JsonSerializer.Deserialize<LoboAdventureProgress>(System.Text.Json.JsonSerializer.Serialize(gymOld,optsBag),optsBag)!;
Check(LoboAdventureRules.ActiveScent(gymDog)==LoboAdventureRules.GymTin&&LoboAdventureRules.TakeGymTin(gymDog,LoboAdventureRules.GymTin,true)&&LoboAdventureRules.ActiveScent(gymDog)=="","Reloaded scent works and ends on pickup");
Check(!LoboAdventureRules.TakeGymTin(gymDog,LoboAdventureRules.GymTin,true)&&LoboAdventureMapRules.CaseStep(gymDog,"case-gym").Hint.Contains("Lutkowi"),"Claim the sealed tin only once and return to Lutek");
Check(!LoboAdventureRules.CloseGym(gymDog,99)&&LoboAdventureRules.CloseGym(gymDog,LoboAdventureRules.GymHelp)&&!LoboAdventureRules.CloseGym(gymDog,LoboAdventureRules.GymMedal),"Only one valid gym ending");
Check(!LoboAdventureMapRules.OpenCases(gymDog).Contains("case-gym")&&LoboAdventureRules.JournalEntries(gymDog).Any(x=>x.Contains("fortepian"))&&gymDog.estateClues==3,"The gym errand leaves the main case intact");
LoboAdventureRules.RecallDog(gymOld);
Check(LoboAdventureRules.HearGymWitness(gymOld)&&!LoboAdventureRules.HearGymWitness(gymOld)&&LoboAdventureMapRules.CaseStep(gymOld,"case-gym").Hint.Contains("paskami"),"Roman identifies the marked jar without taking over dog commands");
Check(!LoboAdventureRules.TakeGymTin(gymOld,"estate-gym-two",false)&&LoboAdventureRules.TakeGymTin(gymOld,LoboAdventureRules.GymTin,false)&&LoboAdventureRules.CloseGym(gymOld,LoboAdventureRules.GymMedal)&&LoboAdventureRules.GymNote(gymOld).Contains("medal"),"Witness and medal route");
Check(LoboAdventureRules.RecordBlindWatch(gymOld)&&!LoboAdventureRules.RecordBlindWatch(gymOld)&&LoboAdventureRules.TotalDiscoveries(gymOld)==1,"The blind watch secret is independent and unique");
Check(LoboAdventureRules.BeginGym(lateQuests)&&LoboAdventureRules.HearGymWitness(lateQuests)&&LoboAdventureRules.TakeGymTin(lateQuests,LoboAdventureRules.GymTin,false)&&LoboAdventureRules.CloseGym(lateQuests,LoboAdventureRules.GymHelp)&&LoboAdventureRules.RecordBlindWatch(lateQuests),"Park quest and new secret count alongside older cases");
lateQuests.cinemaBits=7;Check(LoboAdventureRules.CompleteCinema(lateQuests,1)&&LoboAdventureRules.CompleteCinema(lateQuests,2),"both cinema variants count once");
lateQuests.covenClues=7;Check(LoboAdventureRules.JudgeCoven(lateQuests,2),"Sabat counts as a resolved task");
lateQuests.line000Ticket=lateQuests.garageProof=true;lateQuests.releasedMask|=1;
lateQuests.piotrCalls=15;lateQuests.piotrBroadcast=2;
lateQuests.kryptaStarted=true;lateQuests.kryptaEnding=1;
var jarek=ReloadAdventureState(new LoboAdventureProgress{estateInitialized=true,estateClues=3,neighborhoodClues=0,line000Ticket=true,shelter13=1});
Check(jarek.jarekStage==0&&!LoboAdventureRules.RecordJarekSignal(jarek,0,true)&&!LoboAdventureRules.PressJarekRecorder(jarek,0)&&!LoboAdventureRules.FinishJarek(jarek),"Old saves cannot skip Jarek");
Check(LoboAdventureRules.BeginJarek(jarek)&&!LoboAdventureRules.BeginJarek(jarek)&&LoboAdventureMapRules.OpenCases(jarek).Contains("case-jarek"),"New case is accepted once and independently tracked");
Check(!LoboAdventureRules.RecordJarekSignal(jarek,-1,true)&&!LoboAdventureRules.RecordJarekSignal(jarek,2,false)&&!LoboAdventureRules.PressJarekRecorder(jarek,0),"No guessing before measurements, dog must arrive");
Check(LoboAdventureRules.RecordJarekSignal(jarek,1,false)&&LoboAdventureRules.RecordJarekSignal(jarek,0,false)&&!LoboAdventureRules.RecordJarekSignal(jarek,0,true)&&LoboAdventureRules.RecordJarekSignal(jarek,2,true),"Three unique points, in any inspection order");
Check(LoboAdventureRules.PressJarekRecorder(jarek,0)&&!LoboAdventureRules.PressJarekRecorder(jarek,1)&&jarek.jarekSequence==0,"Wrong key resets instead of granting reward");
Check(LoboAdventureRules.PressJarekRecorder(jarek,0),"Correct first symbol");
jarek=ReloadAdventureState(jarek);
Check(jarek.jarekSequence==1&&LoboAdventureRules.PressJarekRecorder(jarek,2)&&LoboAdventureRules.PressJarekRecorder(jarek,1)&&jarek.jarekStage==2,"Correct sequence survives save and unlocks report");
Check(!LoboAdventureRules.PressJarekRecorder(jarek,1)&&LoboAdventureRules.FinishJarek(jarek)&&!LoboAdventureRules.FinishJarek(jarek),"Reward may be claimed exactly once");
Check(!LoboAdventureRules.CanHearJarekGarage(jarek)&&!LoboAdventureRules.JournalEntries(jarek).Any(v=>v.Contains("Trzeba kapucyna")),"No garage spoiler before witness");
jarek.neighborhoodClues=LoboAdventureRules.NeighborhoodBombel;
Check(LoboAdventureRules.CanHearJarekGarage(jarek)&&LoboAdventureRules.JournalEntries(jarek).Any(v=>v.Contains("Trzeba kapucyna")),"Recorded anecdote becomes available after known garage witness");
Check(jarek.estateClues==3&&jarek.line000Ticket&&jarek.shelter13==1&&!jarek.garageUnlocked&&LoboAdventureRules.TaskRows(jarek).Single(v=>v.Id=="case-jarek").Done&&!LoboAdventureMapRules.OpenCases(jarek).Contains("case-jarek"),"Independent completion does not unlock main story, Line 000 or shelter");
var closedJarek=new LoboAdventureProgress{estateInitialized=true,finaleStarted=true};Check(!LoboAdventureRules.BeginJarek(closedJarek),"No new side case in finale");
lateQuests.estateInitialized=true;
Check(LoboAdventureRules.BeginJarek(lateQuests)&&LoboAdventureRules.RecordJarekSignal(lateQuests,0,false)&&LoboAdventureRules.RecordJarekSignal(lateQuests,1,false)&&LoboAdventureRules.RecordJarekSignal(lateQuests,2,true)&&LoboAdventureRules.PressJarekRecorder(lateQuests,0)&&LoboAdventureRules.PressJarekRecorder(lateQuests,2)&&LoboAdventureRules.PressJarekRecorder(lateQuests,1)&&LoboAdventureRules.FinishJarek(lateQuests),"Jarek is included in complete catalogue maxima");

Check(LoboAdventureRules.TotalSideQuestsDone(lateQuests)==LoboAdventureRules.SideQuestCount,"all side cases reach menu maximum once");
Check(!LoboAdventureRules.RecordStreetReel(lateQuests,-1)&&!LoboAdventureRules.RecordStreetReel(lateQuests,4),"street secret bounds");
for(int reel=0;reel<4;reel++)
    Check(LoboAdventureRules.RecordStreetReel(lateQuests,reel)&&!LoboAdventureRules.RecordStreetReel(lateQuests,reel)&&LoboAdventureRules.JournalEntries(lateQuests).Contains(LoboAdventureRules.StreetReels[reel]),"one journal entry per street secret");
Check(LoboAdventureRules.StreetLens(.5f)==76f&&LoboAdventureRules.StreetLens(1.77f)==64f&&Math.Abs(LoboAdventureRules.StreetLens(1.159f)-LoboAdventureRules.StreetLens(1.161f))<.1f,"continuous aspect framing");
Check(LoboAdventureRules.CameraBoom(4.65f,.7f,.016f)==.7f&&LoboAdventureRules.CameraBoom(.7f,4.65f,.016f)>.7f&&LoboAdventureRules.CameraBoom(.7f,4.65f,.016f)<1.2f,"camera clears wall immediately and eases back");
float slowBoom=1,fastBoom=1;
for(int t=0;t<30;t++)slowBoom=LoboAdventureRules.CameraBoom(slowBoom,5,1f/30);
for(int t=0;t<60;t++)fastBoom=LoboAdventureRules.CameraBoom(fastBoom,5,1f/60);
Check(Math.Abs(slowBoom-fastBoom)<.001f,"30 and 60 Hz recover the same camera distance");
lateQuests.neighborhoodDiscoveries=lateQuests.cinemaBits=-1;lateQuests.cinemaShown=lateQuests.parkDrainFound=true;lateQuests.covenVerdict=1;
lateQuests.estateSecretFound=lateQuests.santaFound=lateQuests.parkFoxCaught=lateQuests.whistlerEaten=lateQuests.dumpsterRead=lateQuests.parkFountainReported=true;
lateQuests.intercomBuzzMask=31;
Check(!LoboAdventureRules.KnockShelter(lateQuests,3)&&!LoboAdventureRules.KnockShelter(lateQuests,1)&&!LoboAdventureRules.KnockShelter(lateQuests,2)&&lateQuests.shelter13==0,"wrong can resets the secret");
Check(!LoboAdventureRules.KnockShelter(lateQuests,1)&&lateQuests.shelter13==1,"first knock remains unsolved");
var shelfCopy=ReloadAdventureState(lateQuests);
Check(LoboAdventureRules.KnockShelter(shelfCopy,3)&&!LoboAdventureRules.KnockShelter(shelfCopy,3)&&shelfCopy.shelter13==2&&shelfCopy.tideValves==lateQuests.tideValves&&shelfCopy.tideEnding==lateQuests.tideEnding,"saved knock and replay independent of Marek");
Check(LoboAdventureRules.KnockShelter(lateQuests,3)&&LoboAdventureRules.SecretRows(lateQuests).Count(x=>x.Id=="shelter13"&&x.Done)==1,"one shelter entry");
Check(LoboAdventureRules.TotalDiscoveries(lateQuests)==LoboAdventureRules.DiscoveryCount,"all secrets reach journal maximum");
Check(LoboAdventureRules.TaskRows(lateQuests).All(row=>row.Done)&&LoboAdventureRules.SecretRows(lateQuests).All(row=>row.Done),"catalogue rows match menu maxima");
var notebookFresh=new LoboAdventureProgress{estateInitialized=true};
var snapshotBefore=System.Text.Json.JsonSerializer.Serialize(notebookFresh,caseSaveOptions);
var freshClues=LoboAdventureRules.MainClueRows(notebookFresh);
var freshTasks=LoboAdventureRules.TaskRows(notebookFresh);
var freshSecrets=LoboAdventureRules.SecretRows(notebookFresh);
Check(freshClues.Length==11&&freshClues.Count(row=>row.Done)==0&&freshClues.Count(row=>row.Status=="ZABLOKOWANY")==6,"fresh notebook shows eleven clue slots without spoilers");
Check(freshTasks.Length==26&&freshTasks.All(row=>!row.Started&&!row.Done)&&freshTasks.Select(row=>row.Id).Distinct().Count()==26,"new save lists each of the 26 unstarted tasks exactly once");
Check(freshSecrets.Length==29&&freshSecrets.All(row=>!row.Done&&row.Title.StartsWith("Sekret "))&&freshSecrets.Select(row=>row.Id).Distinct().Count()==29,"undiscovered secrets get anonymous slots, not solutions");
Check(LoboAdventureRules.DwarfRows(notebookFresh).Length==4&&LoboAdventureRules.DwarfRows(notebookFresh).All(row=>!row.Done),"dwarves remain distinct from secret count");
Check(snapshotBefore==System.Text.Json.JsonSerializer.Serialize(notebookFresh,caseSaveOptions),"opening every notebook list does not mutate save");
var notebookPartial=new LoboAdventureProgress{estateInitialized=true,estateClues=3,depositQuestStarted=true,depositMachineInspected=true,depositLabelFound=true,depositHeist=1,cinemaShown=true,cinemaBits=7,cinemaCuts=1,streetReels=1,estateSecretFound=true};
Check(LoboAdventureRules.MainClueRows(notebookPartial).Count(row=>row.Done)==2,"clue checklist matches bitmask");
Check(LoboAdventureRules.TaskRows(notebookPartial).Single(row=>row.Id=="case-deposit").Detail.Contains("Kaucjusz")&&LoboAdventureRules.TaskRows(notebookPartial).Single(row=>row.Id=="case-cinema").Detail.Contains("1/2"),"latest updated missions show state-specific next steps");
Check(LoboAdventureMapRules.OpenCases(notebookPartial).All(id=>LoboAdventureRules.TaskRows(notebookPartial).Any(row=>row.Id==id&&row.Status=="W TOKU")),"all tracked cases have a live matching journal task");
notebookPartial.finaleStarted=true;
Check(LoboAdventureRules.TaskRows(notebookPartial).Single(row=>row.Id=="case-cinema").Status=="NIEUKOŃCZONE"&&!LoboAdventureMapRules.OpenCases(notebookPartial).Any(),"closed districts do not offer invalid task waypoints");
var notebookEnd=new LoboAdventureProgress{estateInitialized=true,estateSolved=true,estateClues=31,fuseCollected=true,maintenanceLogCollected=true,cassetteCollected=true,finaleStarted=true,finaleClues=7};
Check(LoboAdventureRules.MainClueRows(notebookEnd).All(row=>row.Done),"all mandatory clue stages have an exact 11/11 checklist");



var stationPanel=new LoboAdventureProgress{estateInitialized=true};
string StationControl(string id)=>LoboAdventureUiRules.FieldAction(id,stationPanel,false);
Check(StationControl("entry-door")=="SPRAWDŹ"&&StationControl("breaker")=="SPRAWDŹ"&&StationControl("radio")=="SPRAWDŹ","Inactive station controls do not promise an unavailable action");
stationPanel.estateSolved=true;stationPanel.fuseCollected=true;
Check(StationControl("entry-door")=="OTWÓRZ"&&StationControl("breaker")=="WŁÓŻ 25 A"&&LoboAdventureUiRules.RadioRequirement(stationPanel).Contains("Włóż"),"The fuse prompt follows inventory");
Check(LoboAdventureRules.RestorePower(stationPanel)&&StationControl("breaker")=="KONTROLA"&&LoboAdventureUiRules.RadioRequirement(stationPanel).Contains("dziennik"),"Active power advances to the missing log");
stationPanel.maintenanceLogCollected=true;
Check(LoboAdventureUiRules.RadioRequirement(stationPanel).Contains("kasetę"),"Only the tape is missing");
stationPanel.cassetteCollected=true;
Check(StationControl("radio")=="DOSTRÓJ"&&LoboAdventureUiRules.RadioRequirement(stationPanel)==""&&LoboAdventureRules.TuneRadio(stationPanel,98.4f)&&StationControl("archive-door")=="OTWÓRZ","Power and evidence enable the radio and archive in order");
Check(StationControl("estate-bus-stop")=="ROZKŁAD","First visit displays the timetable");
LoboAdventureRules.RecordBusCheck(stationPanel);
Check(StationControl("estate-bus-stop")=="DOSTRÓJ"&&LoboAdventureRules.ReceiveLine000(stationPanel,98.4f,1,false)&&StationControl("estate-bus-stop")=="POWTÓRZ","Night bus distinguishes discovered signal and replay");
var envelope=new LoboAdventureProgress{estateInitialized=true,ikarClues=LoboAdventureRules.IkarNotice|LoboAdventureRules.IkarWitness};
Check(LoboAdventureRules.CanOfferIkarEnvelope(envelope)&&LoboAdventureUiRules.FieldAction("estate-ikar-scent",envelope,false)=="DAJ KOPERTĘ","Present envelope on location once the two clues are known");
envelope.dogStay=true;
Check(!LoboAdventureRules.CanOfferIkarEnvelope(envelope),"The local envelope action cannot override stay");
envelope.dogStay=false;envelope.dogCarrying=true;
Check(!LoboAdventureRules.CanOfferIkarEnvelope(envelope),"The local envelope action cannot interrupt a delivery");
envelope.dogCarrying=false;
Check(LoboAdventureRules.ToggleScentTracking(envelope,true)&&!LoboAdventureRules.CanOfferIkarEnvelope(envelope)&&LoboAdventureUiRules.FieldAction("estate-ikar-scent",envelope,false)=="WĄCHAJ","An active envelope search cannot be cancelled by inspecting the target");
Check(LoboAdventureRules.SniffInReach(1f,1.1f,0,false)&&!LoboAdventureRules.SniffInReach(1f,0,1.5f,false)&&!LoboAdventureRules.SniffInReach(.12f,2f,0,false),"Sniffing requires a stop on the right floor");
Check(LoboAdventureRules.SniffInReach(1.9f,.2f,0,true)&&!LoboAdventureRules.SniffInReach(1.9f,.2f,0,false),"A small change at the scent boundary does not restart the pose");
float boomDelay=0f;
Check(LoboAdventureRules.FollowBoom(4,.59f,.016f,ref boomDelay)==.59f&&LoboAdventureRules.FollowBoom(.59f,4,.033f,ref boomDelay)==.59f,"Camera retracts immediately and ignores a single missing hit");
Check(LoboAdventureRules.FollowBoom(.59f,.27f,.016f,ref boomDelay)==.27f&&LoboAdventureRules.FollowBoom(.27f,4,.10f,ref boomDelay)>.27f,"A second wall always wins and sustained clearance releases the camera");
