using System;

namespace Lobo.UnityRuntime
{
    [Serializable]
    public sealed class LoboAdventureProgress
    {
        public int version = 1;
        public string atlasGuide = "";
        public string dogErrand = "";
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
        // Optional switchboard investigation. Missing fields on old saves mean undiscovered.
        public int piotrCalls, piotrBroadcast, switchboardExtras;
        public int estateMistakes;
        public bool estateMotherSeen;
        public bool estateClockSeen;
        public bool estateSecretFound;
        public int neighborhoodDiscoveries;
        // Optional corroborating lead; additive fields preserve v1 saves.
        public int breadLeadStage;
        public int breadLeadMistakes;
        // Optional Bulwar Ikara side-investigation. New fields deserialize safely in v1 saves.
        public int ikarClues;
        public bool ikarSolved;
        public int ikarMistakes;
        public bool trackingIkar;
        public bool depositQuestStarted;
        public bool depositMachineInspected;
        public bool depositLabelFound;
        public bool depositQuestDone;
        public bool trackingDeposit;
        public int depositMistakes;
        public int depositCreditCents;
        // Zero remains the original pre-heist path for saves already past the inspection.
        public int depositHeist;
        public bool holidayEventStarted;
        public bool holidayCordFound;
        public bool holidayLightsFixed;
        public bool trackingHoliday;
        public bool santaFound;
        public bool santaGiftClaimed;
        // New walkable park district: additive fields preserve every existing v1 save.
        public bool parkGoblinFootprintsFound;
        public bool parkGoblinRevealed;
        public int parkGoblinMistakes;
        public bool parkFoxCaught;
        public int parkFoxRewardIndex = -1;
        public bool parkKrasnalFound;
        public bool parkDrainFound;
        public bool parishBypass;
        public int covenClues,covenVerdict;
        public int gymStage;
        public bool gymWitness,blindWatch;
        public int cinemaBits;
        public bool cinemaShown;
        public bool cinemaStarted;
        public int cinemaCuts,cinemaNextCut;
        public int parishEvidence, parishDecision;
        public bool parishDoor, parishOpen, dogWarn, dogStay, dogFetch, dogCarrying, dogSearch, dogToPad;
        public float waitX,waitY,waitZ;
        public bool parkFountainReported;
        // Bulwar Ikara expansion: additive v1 save fields preserve all existing saves.
        public bool grazynaStarted;
        public bool grazynaCoinFound;
        public bool grazynaDone;
        public bool trackingGrazyna;
        public int grazynaMistakes;
        public bool zdzislawStarted;
        public int zdzislawAnomalies;
        public bool zdzislawDone;
        public bool damianStarted;
        public bool damianStampFound;
        public bool damianDone;
        public int damianMistakes;
        public int extraDwarvesMask;
        public int intercomBuzzMask;
        public int busCheckCount;
        public bool line000Ticket;
        public int pigeonScares;
        public int kluskaPets;
        public bool dumpsterRead;
        public bool tomaszQuestStarted;
        public bool tomaszQuestDone;
        public bool courierStamped;
        public bool whistlerEaten, trackingLetter, metPiotr;
        public bool homeMemorySeen, homeFinaleSeen;
        public int characterFilmMask; // additive v1: optional films, not evidence
        public int parkMusicChoice, parkScuffleState;
        public int letterStage;
        public bool trackingList;
        public int releasedMask;
        public int neighborhoodClues;
        public bool garageUnlocked;
        public bool garageProof;
        public int garageErrors;
        // Station completion stays compatible with existing v1 saves.
        public bool finaleStarted;
        public int finaleClues;
        public int finaleMistakes;
        public bool finaleGateOpened;
        public int finaleEnding;
        public int parcelChoice; // 0 untouched, 1 public return, 2 private claim
        public bool foundWinder,clockRunning;
        public int jarStage;
        public bool metMarek15,cellarRelic;
        public int shelter13;
        // The distant investigation is distinct from the original pantry secret.
        public bool kryptaStarted,kryptaOpen,kryptaArchive;
        public bool kryptaCouncilSeen;
        public int kryptaWitnesses,kryptaRelay,kryptaEnding;
        // A legacy save with the figurine already collected begins at the stone.
        public bool tideInscription;
        public int tideValves,tideEnding;
        public int tramBellStage,streetReels;
        // Jarek's portable recorder: 0 new, 1 collecting, 2 decoded, 3 reported.
        public int jarekStage,jarekSignals,jarekSequence;
        public bool ranchMet;
        public int ranchClues,ranchVerdict,ranchPrint;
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
        public const string BackupSaveKey=SaveKey+".backup";
        private static uint SnapshotChecksum(byte[] bytes)
        {
            // FNV-1a is a corruption check, not an authentication mechanism.
            uint hash=2166136261;
            unchecked{foreach(byte b in bytes){hash^=b;hash*=16777619;}}
            return hash;
        }
        public static string EncodeSaveBackup(string json)
        {
            var bytes=System.Text.Encoding.UTF8.GetBytes(json??"");
            return "LB1:"+SnapshotChecksum(bytes).ToString("x8",System.Globalization.CultureInfo.InvariantCulture)+":"+Convert.ToBase64String(bytes);
        }
        public static bool TryDecodeSaveBackup(string encoded,out string json)
        {
            json=null;
            if(string.IsNullOrEmpty(encoded)||encoded.Length>131072||encoded.Length<14||!encoded.StartsWith("LB1:",StringComparison.Ordinal)||encoded[12]!=':')return false;
            if(!uint.TryParse(encoded.Substring(4,8),System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out var expected))return false;
            try{
                byte[] bytes=Convert.FromBase64String(encoded.Substring(13));
                if(bytes.Length==0||SnapshotChecksum(bytes)!=expected)return false;
                json=new System.Text.UTF8Encoding(false,true).GetString(bytes);return true;
            }catch(FormatException){return false;}catch(System.Text.DecoderFallbackException){return false;}
        }
        private static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        public static bool ValidAdventureSnapshot(LoboAdventureProgress p)
            =>p!=null&&p.version==1&&Finite(p.playerX)&&Finite(p.playerY)&&Finite(p.playerZ)&&Finite(p.playerYaw);
        public static bool TryMarkHomeScene(LoboAdventureProgress p,bool finale){
            if(p==null)return false;
            if(finale){if(!CampaignFinished(p)||p.homeFinaleSeen)return false;p.homeFinaleSeen=true;return true;}
            if(p.homeMemorySeen||p.finaleStarted||(p.estateClues&EstateScent)==0)return false;
            p.homeMemorySeen=true;return true;
        }
        public const int FilmMichal=1, FilmBombel=2, FilmShop=4, FilmWatch=8, FilmNeighbor=16, FilmMotor=32;
        public static bool CanMarkCharacterFilm(LoboAdventureProgress p,int film)
        {
            return p!=null&&p.estateInitialized&&!p.finaleStarted&&
                (film==FilmMichal||film==FilmBombel||film==FilmShop||film==FilmWatch||film==FilmNeighbor||film==FilmMotor)&&(p.characterFilmMask&film)==0;
        }
        public static bool TryMarkCharacterFilm(LoboAdventureProgress p,int film)
        {
            if(!CanMarkCharacterFilm(p,film))return false;
            p.characterFilmMask|=film;return true;
        }
        public static bool RecordParkMusicChoice(LoboAdventureProgress p,int choice){
            if(p==null||!p.estateInitialized||p.finaleStarted||p.parkMusicChoice!=0||(choice!=1&&choice!=2))return false;
            p.parkMusicChoice=choice;return true;
        }
        public static bool StartParkScuffle(LoboAdventureProgress p){
            if(p==null||!p.estateInitialized||p.finaleStarted||p.parkScuffleState!=0)return false;
            p.parkScuffleState=1;return true;
        }
        public static bool ResolveParkScuffle(LoboAdventureProgress p){
            if(p==null||p.finaleStarted||p.parkScuffleState!=1)return false;
            p.parkScuffleState=2;return true;
        }

        // A bounded, incremental search on the flat estate. Only test edges as needed.
        // Coordinates are relative to the dog's actual starting point, in 65 cm steps.
        public sealed class ScentPath
        {
            private readonly System.Collections.Generic.SortedSet<(int score,int rank,int x,int z)> open=new System.Collections.Generic.SortedSet<(int,int,int,int)>();
            private readonly System.Collections.Generic.Dictionary<(int,int),int> cost=new System.Collections.Generic.Dictionary<(int,int),int>();
            private readonly System.Collections.Generic.Dictionary<(int,int),(int,int)> parent=new System.Collections.Generic.Dictionary<(int,int),(int,int)>();
            public readonly System.Collections.Generic.Stack<(int x,int z)> Steps=new System.Collections.Generic.Stack<(int,int)>();
            private int goalX,goalZ;
            public bool Searching {get;private set;}
            public void Reset(){
                open.Clear();cost.Clear();parent.Clear();Steps.Clear();Searching=false;
            }
            public void Begin(int x,int z){
                Reset();goalX=x;goalZ=z;Searching=true;
                open.Add((0,0,0,0));cost[(0,0)]=0;
            }
            public void Advance(Func<int,int,int,int,bool> passable,int budget){
                while(Searching && budget-->0){
                    if(open.Count==0 || cost.Count>6400){Searching=false;return;}
                    var n=open.Min;open.Remove(n);
                    var cell=(n.x,n.z);
                    if(n.rank!=0 && cost[cell]+n.rank!=n.score)continue;
                    if(Math.Abs(n.x-goalX)<=1 && Math.Abs(n.z-goalZ)<=1){
                        while(cell!=(0,0)){Steps.Push(cell);cell=parent[cell];}
                        Searching=false;return;
                    }
                    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                        if(i==0 && j==0)continue;
                        int x=n.x+i,z=n.z+j,g=cost[cell]+(i*j==0?10:14);
                        if(cost.TryGetValue((x,z),out int prev)&&prev<=g)continue;
                        if(!passable(n.x,n.z,x,z))continue;
                        int dx=Math.Abs(x-goalX),dz=Math.Abs(z-goalZ);
                        int h=10*Math.Max(dx,dz)+4*Math.Min(dx,dz);
                        cost[(x,z)]=g;parent[(x,z)]=cell;
                        open.Add((g+h,h,x,z));
                    }
                }
            }
        }

        public static string ActiveScent(LoboAdventureProgress p){
            if(p==null||p.finaleStarted)return "";
            if(p.dogCarrying)return "";
            if(p.dogFetch)return "estate-par-key";
            if(p.dogToPad&&p.parishDoor&&!p.parishOpen)return "estate-par-pad";
            if(IsDogErrand(p.dogErrand) && CanApproachScent(p,p.dogErrand))return p.dogErrand;
            if(p.dogSearch){
                if((p.parishEvidence&Till)==0)return "estate-par-till";
                if((p.parishEvidence&Register)==0)return "estate-par-book";
                if((p.parishEvidence&BrassKey)==0)return "estate-par-grate";
                if(!p.parishDoor)return "estate-par-door";
                return p.parishOpen?"estate-par-file":"estate-par-lock";
            }
            if(p.trackingLetter&&p.whistlerEaten&&p.letterStage==0)return "estate-letter";
            if(p.trackingList&&CanTrackList(p))return "estate-scent";
            if(p.trackingIkar&&CanTrackIkar(p))return "estate-ikar-scent";
            if(p.trackingDeposit&&CanTrackDeposit(p))return "estate-deposit-label";
            if(p.trackingHoliday&&CanTrackHoliday(p))return "estate-holiday-cord";
            if(p.trackingGrazyna&&CanTrackGrazyna(p))return "estate-grazyna-coin";
            return "";
        }

        public static bool CanOrderSearch(LoboAdventureProgress p)
            => p!=null&&!p.finaleStarted&&!p.dogCarrying&&!p.dogFetch;
        private static bool IsDogErrand(string id)=>id=="estate-bread-bag"||id=="estate-tomasz-pistol"||id==GymTin||id==RanchTunnel;
        public static bool TrackErrand(LoboAdventureProgress p,string id)
        {
            if(!CanOrderSearch(p)||!IsDogErrand(id)||!CanApproachScent(p,id))return false;
            RecallDog(p);p.dogErrand=id;return true;
        }
        public static string DogActivity(LoboAdventureProgress p)
        {
            if(p.dogCarrying)return "Niesie klucz. Poczekaj przed kratą.";
            if(p.dogStay)return "Czeka na miejscu. Wybierz Chodź, żeby ją przywołać.";
            return ActiveScent(p) switch {
                "estate-par-key"=>"Przeciska się po klucz. Zostaw jej drogę powrotną.",
                "estate-par-pad"=>"Idzie na wagę. Zrób jej miejsce.",
                RanchTunnel=>"Szuka pieczęci pod płotem królików.",
                GymTin=>"Idzie za zapachem torby Lutka do ławki w parku.",
                "estate-bread-bag"=>"Szuka papierowej torby Piotra.",
                "estate-tomasz-pistol"=>"Szuka zguby Tomasza w parku.",
                "estate-scent"=>"Tropi zapach z listy Piotra.",
                "estate-ikar-scent"=>"Tropi smar na papierze z ławki 7B.",
                "estate-letter"=>"Tropi atrament ze skrawka kapelusza.",
                "estate-deposit-label"=>"Szuka etykiety z kodem EAN.",
                "estate-holiday-cord"=>"Szuka przewodu do lampek.",
                "estate-grazyna-coin"=>"Szuka złotówki Grażyny.",
                ""=>"Idzie za Asią. Wybierz zapach albo wydaj komendę.",
                _=>ParishGoal(p)
            };
        }
        public static void ToggleLetter(LoboAdventureProgress p){
            if(!CanOrderSearch(p)||!p.whistlerEaten||p.letterStage!=0)return;
            bool active=!p.trackingLetter;
            RecallDog(p);p.trackingLetter=active;
        }

        public static bool FindLetter(LoboAdventureProgress p,bool dogNear){
            if(!dogNear||ActiveScent(p)!="estate-letter")return false;
            p.trackingLetter=false;p.letterStage=1;return true;
        }

        public static bool DeliverLetter(LoboAdventureProgress p,bool readAloud){
            if(p==null||p.finaleStarted||p.letterStage!=1)return false;
            p.letterStage=readAloud?2:3;return true;
        }

        public static bool EatWhistler(LoboAdventureProgress p){
            if(p==null || p.whistlerEaten || p.finaleStarted)return false;
            p.whistlerEaten=true;
            return true;
        }

        public const float EstateWorldMinZ = -165f;
        public const int Till=1, Register=2, BrassKey=4, Statement=8;
        public static string ParishGoal(LoboAdventureProgress p){
            if(p.parishDecision!=0)return p.parishDecision==1?"Irena dostała sprostowanie. Piotr żyje.":"Wykaz pracy trafi do raportu. Piotr ratował cudze godziny.";
            if(p.dogToPad)return "Odsuń się od środka wagi i poczekaj na zieloną lampkę.";
            if(p.parishOpen)return "Zajrzyj do szafki za regałem w piwnicy 7C.";
            if((p.parishEvidence&Till)==0)return "Za parkiem przejdź do sklepu. Odczytaj rolkę przy kasie.";
            if((p.parishEvidence&Register)==0)return "Porównaj godzinę z księgą w kościele za sklepem.";
            if((p.parishEvidence&BrassKey)==0)return "Cmentarz • przy niskiej kracie wybierz PRZYNIEŚ w torbie.";
            return "Klatka 7C za cmentarzem. Przy regale oblicz różnicę godzin albo użyj wagi z Kluską.";
        }
        public static void RecallDog(LoboAdventureProgress p){
            p.trackingList=p.trackingIkar=p.trackingLetter=p.trackingHoliday=p.trackingDeposit=p.trackingGrazyna=false;
            p.dogStay=p.dogSearch=p.dogFetch=p.dogToPad=false;p.dogErrand="";
        }
        public static bool FetchKey(LoboAdventureProgress p,bool near){
            if(!near||p.finaleStarted||p.dogFetch||p.dogCarrying||(p.parishEvidence&BrassKey)!=0)return false;
            RecallDog(p);p.dogFetch=true;return true;
        }
        public static bool MoveKey(LoboAdventureProgress p,bool atKey,bool atOwner){
            if(p.dogFetch&&atKey){p.dogFetch=false;p.dogCarrying=true;return true;}
            if(p.dogCarrying&&atOwner){p.dogCarrying=false;p.parishEvidence|=BrassKey;return true;}
            return false;
        }
        public static bool SendDogToPad(LoboAdventureProgress p,bool near)
        {
            if(!near||p==null||p.finaleStarted||!p.parishDoor||p.parishOpen||p.dogCarrying||p.dogFetch)return false;
            RecallDog(p);p.dogToPad=true;return true;
        }
        public static bool HoldPad(LoboAdventureProgress p,bool onPlate,float x,float y,float z)
        {
            if(!onPlate||p==null||!p.dogToPad||ActiveScent(p)!="estate-par-pad")return false;
            RecallDog(p);p.dogStay=true;p.waitX=x;p.waitY=y;p.waitZ=z;return true;
        }
        public static bool BypassWithDog(LoboAdventureProgress p,bool onPlate){
            if(!onPlate||!p.dogStay||p.dogCarrying||p.finaleStarted||p.parishOpen||
                (p.parishEvidence&(Till|Register|BrassKey))!=(Till|Register|BrassKey))return false;
            p.parishOpen=p.parishBypass=true;
            RecallDog(p);return true;
        }
        public static bool UnlockParish(LoboAdventureProgress p,int minutes){
            if(p.parishOpen||(p.parishEvidence&7)!=7||!(minutes==17||minutes==-1&&p.garageProof))return false;
            p.dogToPad=false;p.parishOpen=true;return true;
        }
        public static bool FileParish(LoboAdventureProgress p,int choice){
            if(!p.parishOpen||p.parishDecision!=0||choice<1||choice>2)return false;
            p.parishEvidence|=Statement;p.parishDecision=choice;return true;
        }
        public const float RequiredFrequency = 98.4f;
        public const float FrequencyTolerance = 0.06f;

        // A HUD cap independent of renderer pixel density and large menu presets.
        // Vertical FOV is independent of render resolution. Blend through square viewports.
        // A sustained run below 20 fps can leave a mobile player waiting
        // eight seconds for relief. Isolated asset uploads must not trigger it.
        public static bool HeavyMobileWindow(bool compact,int rank,int frames,int heavy,float seconds)
            =>compact&&rank>0&&seconds>=1.6f&&frames>=12&&heavy*3>=frames*2&&frames<20f*seconds;

        public static bool SameLogicalViewport(int oldW,int oldH,float oldScale,int w,int h,float scale)
            =>oldScale>0&&scale>0&&Math.Abs(oldW/oldScale-w/scale)<=2&&Math.Abs(oldH/oldScale-h/scale)<=2;

        // A single loading hitch cannot force a downgrade. Continuous stalls
        // still count, even when individual frames take over a second.
        public static int EstateBudgetChange(float fps,bool compact,ref int slow,ref int fast)
        {
            slow=fps<(compact?25f:42f)?slow+1:0;
            fast=fps>(compact?29f:54f)?fast+1:0;
            if(slow<2&&fast<3)return 0;
            int delta=slow>=2?-1:1;
            slow=fast=0;
            return delta;
        }

        // Match ground speed to the contact portion of the authored gait.
        // Animation time uses the engine clock, movement caps lost browser frames.
        public static float GroundRate(float speed,bool dog,bool run,bool joanna,float step,float elapsed)
        {
            if(speed<=0f||step<=0f||elapsed<=0f)return 0f;
            float reference=dog?(run?2.05f:.72f):joanna?(run?4.6f:1.33f):(run?5.1f:2.5f);
            return Math.Min(speed/reference,1.72f)*Math.Min(1f,step/elapsed);
        }

        public static float TurnStride(float alignment)
        {
            float t=Math.Max(0f,Math.Min(1f,(alignment+.3f)/1.2f));
            return .12f+.88f*t*t*(3f-2f*t);
        }

        // A passing resident yields to a real obstruction, not to everyone in view.
        public static bool ResidentYield(float distance,float forwardAlignment)
            =>distance<.92f||(distance<1.6f&&forwardAlignment>.28f);
        public static float ResidentDwell(int slot,int stop,bool activity){
            uint mix=unchecked((uint)(slot+1)*2654435761u^(uint)(stop+7)*2246822519u);
            mix^=mix>>13;
            return (activity?4f:1.55f)+(mix%17)*.17f;
        }
        public static bool ResidentPairDistance(float metres)=>metres>=.90f&&metres<=6.5f;

        // A four-metre hysteresis band avoids reallocating at a cell boundary.
        // 0 = unloaded, 1 = distant silhouette, 2 = original geometry.
        public static int DetailLevel(float distanceSquared,int rank,int previous,bool vegetation)
        {
            float far=(vegetation?62:40)+rank*8+(previous!=0?4:0);
            if(distanceSquared>far*far)return 0;
            float close=20+rank*4+(previous==2?4:0);
            return vegetation&&distanceSquared>close*close?1:2;
        }

        public static float StreetLens(float aspect)
        {
            float t=Math.Max(0f,Math.Min(1f,(aspect-.52f)/.92f));
            return 76f-12f*t*t*(3f-2f*t);
        }

        // One missed sweep at an edge should not make the camera rebound.
        // Never delay an inward move, even during the recovery interval.
        public static float FollowBoom(float previous,float clear,float dt,ref float hold)
        {
            if(previous<=0f){hold=0;return clear;}
            if(clear<previous-.025f)hold=.09f;
            if(clear<=previous)return clear;
            dt=AdventureFrameStep(dt);
            float consumed=Math.Min(hold,dt);
            hold-=consumed;
            return CameraBoom(previous,clear,dt-consumed);
        }

        public static bool SniffInReach(float horizontalSq,float height,float speed,bool sniffing)
        {
            float reach=sniffing?1.46f:1.30f;
            return speed<.22f&&horizontalSq<=reach*reach&&Math.Abs(height)<=1.4f;
        }

        public static float CameraBoom(float previous,float clear,float dt)
        {
            if(previous<=0||clear<=previous)return clear;
            return previous+(clear-previous)*(1f-(float)Math.Exp(-7*AdventureFrameStep(dt)));
        }

        public static float HudScale(float cssWidth,float cssHeight)
        {
            return Math.Max(.78f,Math.Min(1.05f,Math.Min(cssWidth/360f,cssHeight/390f)));
        }

        // A browser loading stall must never become a single huge physics step.
        // A footfall is driven by actual ground displacement, not input or render frames.
        public static bool AdvanceAdventureFootstep(ref float walked,float distance,float elapsed,bool grounded)
        {
            if(!grounded||float.IsNaN(distance)||float.IsInfinity(distance)||distance<0||
               distance>1.25f||elapsed<=0||float.IsNaN(elapsed)||float.IsInfinity(elapsed)){
                walked=0;return false;
            }
            float speed=distance/elapsed;
            if(speed<.15f){walked=0;return false;}
            float stride=speed>3.5f?1.35f:1.04f;
            walked+=distance;
            if(walked<stride)return false;
            walked-=stride;return true;
        }

        public static bool AdventureSoftSurface(float x,float z)
        {
            bool park=z< -70.25f&&z> -112.75f&&Math.Abs(x)<19f;
            if(park){
                bool path=Math.Abs(x)<=3.3f||Math.Abs(z+92f)<=1.9f;
                bool square=x>6.5f&&x<15.5f&&z> -105.75f&&z< -98.45f;
                return !path&&!square;
            }
            return x>19f&&x<49f&&z> -104f&&z< -80f&&Math.Abs(z+92f)>1.85f;
        }

        public static float AdventureFrameStep(float elapsed)
            => float.IsNaN(elapsed)||float.IsInfinity(elapsed)?0f:Math.Max(0f,Math.Min(.10f,elapsed));

        // Spread distant collision probes across frames. Never bank time across a stall.
        public static float WalkerStep(ref float pending,int frame,int slot,float distanceSq,float elapsed)
        {
            int interval=distanceSq<400f?1:distanceSq<1600f?2:4;
            float dt=AdventureFrameStep(elapsed);
            if(dt<=0f){pending=0f;return 0f;}
            pending+=dt;
            if((frame+slot)%interval!=0 && pending+dt<=.10f)return 0f;
            float step=Math.Min(.10f,pending);
            pending=0f;
            return step;
        }

        // Preserve the established station/first courtyard limits and allow
        // wider saved positions only where the new courtyard actually has floor.
        public static bool InIkar15(float x,float z)
            => x>=18f&&x<=36f&&(x<27.4f?z>=-51.2f&&z<=-48.4f:z>=-53.6f&&z<=-46f);
        public static float Ikar15Floor(float x)=>x<=21?0:x>=27.4f?-2.56f:-(x-21)*.4f;
        public static bool ExamineRelic(LoboAdventureProgress p){
            if(p==null||!p.metMarek15||p.cellarRelic||p.finaleStarted)return false;
            p.cellarRelic=true;return true;
        }
        public const string TideClue="Najpierw ostatnia komórka. Potem ta najbliżej schodów. Na końcu ta pomiędzy nimi.";
        public static bool ReadTideStone(LoboAdventureProgress p){
            if(p==null||!p.cellarRelic||p.finaleStarted||p.tideEnding!=0)return false;
            p.tideInscription=true;return true;
        }
        public static int TidePressure(LoboAdventureProgress p)
            =>p==null||!p.cellarRelic||p.tideEnding!=0?0:3-Math.Max(0,Math.Min(3,p.tideValves));
        public static bool TideValveClosed(LoboAdventureProgress p,int number)
            =>p!=null&&p.tideInscription&&number>=1&&number<=3&&p.tideValves>=(number==3?1:number+1);
        // -1 invalid, 0 pressure reset, 1..3 current count. No quest reward on repeats.
        public static int TurnTideValve(LoboAdventureProgress p,int number){
            if(p==null||!p.cellarRelic||!p.tideInscription||p.finaleStarted||p.tideEnding!=0||
               number<1||number>3||p.tideValves<0||p.tideValves>=3||TideValveClosed(p,number))return -1;
            int next=p.tideValves==0?3:p.tideValves;
            p.tideValves=number==next?p.tideValves+1:0;
            return p.tideValves;
        }
        public static bool FinishTide(LoboAdventureProgress p,int ending){
            if(p==null||!p.cellarRelic||!p.tideInscription||p.tideValves!=3||p.finaleStarted||
               p.tideEnding!=0||(ending!=1&&ending!=2))return false;
            p.tideEnding=ending;return true;
        }
        public const string Shelter13Hint="Na półce przy schodach stuknij w pierwszą i ostatnią puszkę. Środkowa służy do podsłuchu.";
        public const string Shelter13Reward="Krypta 13 • Mandat Kluski. Jeden głos, cztery łapy, kadencja do pierwszej burzy.";
        public static bool KnockShelter(LoboAdventureProgress p,int can){
            if(p==null||p.finaleStarted||can<1||can>3||p.shelter13>=2)return false;
            if(can==3&&p.shelter13==1){p.shelter13=2;return true;}
            p.shelter13=can==1?1:0;
            return false;
        }
        public const string KryptaShelfHint="Podsłuch techniczny. Właściwy schron jest po drugiej stronie Gądowa. Sprawdź wezwanie przy wiacie linii 000.";
        public static bool InKrypta(float x,float z)=>x>=18f&&x<=36.8f&&z>=-164.7f&&z<=-153.3f&&(x>=20f||Math.Abs(z+159f)<1.55f);
        public static bool StartKrypta(LoboAdventureProgress p){
            if(p==null||p.finaleStarted||p.kryptaStarted)return false;
            p.kryptaStarted=true;return true;
        }
        public static bool KryptaWitness(LoboAdventureProgress p,int n){
            if(p==null||p.finaleStarted||!p.kryptaStarted||n<0||n>2||(p.kryptaWitnesses&(1<<n))!=0)return false;
            p.kryptaWitnesses|=1<<n;return true;
        }
        public static bool KryptaDoor(LoboAdventureProgress p,int choice){
            if(p==null||p.finaleStarted||!p.kryptaStarted||p.kryptaOpen||p.kryptaWitnesses!=7||choice!=1)return false;
            p.kryptaOpen=true;return true;
        }
        public static bool KryptaArchive(LoboAdventureProgress p){
            if(p==null||p.finaleStarted||!p.kryptaOpen||p.kryptaArchive)return false;
            p.kryptaArchive=true;return true;
        }
        public static bool KryptaRelay(LoboAdventureProgress p,int channel){
            if(p==null||p.finaleStarted||!p.kryptaArchive||p.kryptaRelay>=3||channel<1||channel>3)return false;
            int[] order={2,1,3};
            if(p.kryptaRelay<0||channel!=order[p.kryptaRelay]){p.kryptaRelay=0;return false;}
            p.kryptaRelay++;return true;
        }
        public static bool KryptaDecide(LoboAdventureProgress p,int ending){
            if(p==null||p.finaleStarted||!p.kryptaOpen||!p.kryptaArchive||!p.kryptaCouncilSeen||p.kryptaRelay!=3||p.kryptaEnding!=0||(ending!=1&&ending!=2))return false;
            p.kryptaEnding=ending;p.shelter13=2;return true;
        }
        public static string KryptaResult(LoboAdventureProgress p)=>p.kryptaEnding==1?
            "Protokół 30 cm • opublikowany. Ławkę przesunięto o 30 centymetrów. Kluska została rzeczniczką prasową.":
            "Klucz pokoju • ugoda. Ławkę przesunięto po cichu. Kluska otrzymała honorowy mandat i prawo do drzemki.";
        public static string KryptaGoal(LoboAdventureProgress p){
            if(p.kryptaEnding!=0)return KryptaResult(p);
            if(!p.kryptaStarted)return "Odczytaj wezwanie przy wiacie linii 000.";
            if((p.kryptaWitnesses&1)==0)return "Zdobądź fragment protokołu od Leokadii przy starym przystanku.";
            if((p.kryptaWitnesses&2)==0)return "Zapytaj Witka przy południowej alejce parku.";
            if((p.kryptaWitnesses&4)==0)return "Zapytaj Edmunda na placu przed kościołem.";
            if(!p.kryptaOpen)return "Połącz trzy zeznania. Wejście techniczne jest za kinem, przy wschodnim murze.";
            if(!p.kryptaArchive)return "Wejdź do schronu i przeczytaj księgę spraw w archiwum.";
            if(p.kryptaRelay!=3)return "Połącz obwody centrali zgodnie z kartą archiwalną: "+p.kryptaRelay+"/3.";
            return "Idź do sali posiedzeń. Wybierz, co zrobić z protokołem.";
        }
        public static string TideEntry(LoboAdventureProgress p){
            if(p==null||!p.cellarRelic)return "";
            if(p.tideEnding==1)return "Zaległy przypływ • Cisza pod piętnastką. Kamień trzyma pieczęć. Marek kisi teraz kapustę pod kompletem encyklopedii.";
            if(p.tideEnding==2)return "Zaległy przypływ • Nowy lokator. R’lyeh podłączone do domofonu. Od dziś morze płaci za windę. Zadzwoń na podeście przy wyjściu.";
            if(!p.tideInscription)return "Zaległy przypływ • Ikara 15. Trzy uderzenia w rury. Sprawdź spód kamienia do kapusty.";
            if(p.tideValves==3)return "Zaległy przypływ • Wróć do Marka i zdecyduj, co zrobić z głosem w rurach.";
            return "Zaległy przypływ • Zawory w piwnicy Ikara 15 ("+p.tideValves+"/3). "+TideClue;
        }
        public static bool InRanch(float x,float z)=>x>18f&&x<49f&&z> -104f&&z< -80f&&
            (x>=18.9f||Math.Abs(z+92f)<2.05f);
        public static string RanchGoal(LoboAdventureProgress p){
            if(!p.ranchMet)return "Porozmawiaj z Rafałem przy bramie rancza.";
            if(p.ranchVerdict!=0)return p.ranchPrint==3?"Kwit 217 w torbie. Wyjdź na zachód albo powtórz film w stajni.":
                "Bonus • Stajnia na końcu drogi. "+RanchPuzzle(p);
            if(p.dogErrand==RanchTunnel&&(p.ranchClues&8)==0)return "Idź za Kluską do tunelu królików. Przy płocie odbierz pieczęć.";
            if((p.ranchClues&1)==0)return "Sprawdź poidło kapibar przy pierwszej zagrodzie.";
            if((p.ranchClues&2)==0)return "Obejrzyj ślady przy koniach naprzeciwko kapibar.";
            if((p.ranchClues&4)==0)return "Zbadaj paśnik lam w głębi rancza.";
            if((p.ranchClues&8)==0)return "Przyprowadź Kluskę do królików. Sprawdź tunel przy ogrodzeniu.";
            return "Powiedz Rafałowi, kto wyniósł pieczątkę i co z nią zrobić.";
        }
        public const string RanchTunnel="estate-ranch-scent";
        // Same evidence, two filing orders. The president starts at the pond,
        // Rafał follows the string back from the feeder.
        public static string RanchPuzzle(LoboAdventureProgress p){
            string clue=p.ranchVerdict==2?"Zacznij nad wodą. Sznurek między wodą a puchem.":
                "Zacznij od puchu. Idź po sznurku aż do wody.";
            return "Stemple "+p.ranchPrint+"/3 • "+clue;
        }
        public static bool StampRanch(LoboAdventureProgress p,int pen){
            if(p==null||p.finaleStarted||!p.ranchMet||p.ranchVerdict<1||p.ranchVerdict>2||
                p.ranchPrint<0||p.ranchPrint>=3||pen<0||pen>2)return false;
            int expected=p.ranchVerdict==2?p.ranchPrint:2-p.ranchPrint;
            if(pen!=expected){p.ranchPrint=0;return false;}
            p.ranchPrint++;return true;
        }
        public static readonly string[] RanchFindings={
            "Kapibary • Na mokrym brzegu jest odbitka pieczęci. W środku odciśnięty długi siekacz.",
            "Konie • Błoto nietknięte. Pod dolną belką płotu ktoś przeciągnął czerwony sznurek.",
            "Lamy • Na końcu sznurka wisi kępka szarego puchu. Lamy są kremowe i demonstracyjnie obrażone.",
            "Króliki • Kluska wywęszyła pieczątkę w norze. Na drewnianej rączce ktoś wygryzł dwa uszy."
        };
        public static bool RanchEvidence(LoboAdventureProgress p,int pen,bool dog){
            if(p==null||!p.ranchMet||p.finaleStarted||p.ranchVerdict!=0||pen<0||pen>3||
                (pen==3&&!dog)||(p.ranchClues&(1<<pen))!=0)return false;
            p.ranchClues|=1<<pen;
            if(pen==3&&p.dogErrand==RanchTunnel)p.dogErrand="";
            return true;
        }
        public static bool DecideRanch(LoboAdventureProgress p,int choice){
            if(p==null||p.finaleStarted||!p.ranchMet||p.ranchClues!=15||p.ranchVerdict!=0||choice<1||choice>2)return false;
            p.ranchVerdict=choice;return true;
        }
        public static float AdventureSaveXLimit(float z,bool finale)
            => finale?6.5f:z < -37.4f?18f:8f;

        // A radial deadzone removes tiny unintended motion and caps diagonals.
        public static (float X,float Y) TouchVector(float x,float y,float radius)
        {
            if(radius<=0||float.IsNaN(radius)||float.IsInfinity(radius)||
                float.IsNaN(x)||float.IsNaN(y)||float.IsInfinity(x)||float.IsInfinity(y))return (0,0);
            // Calculate in double precision so a resize with a very small radius,
            // or an extreme finite pointer coordinate, never overflows to NaN.
            double nx=(double)x/radius,ny=(double)y/radius;
            double length=Math.Sqrt(nx*nx+ny*ny);
            if(length<=.12)return (0,0);
            double strength=Math.Min(1.0,(length-.12)/.88);
            return ((float)(nx/length*strength),(float)(-ny/length*strength));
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
        public const string BreadAsiaLine="Piotr poszedł po bułki. Dwie godziny temu. Kluska, prowadzisz śledztwo. Ja prowadzę budżet.";
        public const string BreadShopLine="Piotr nie zniknął. Został skierowany do kolejki reklamacyjnej. W administracji to prawie to samo.";
        public const string BreadWatchLine="Kolejka numer dwieście siedemnaście. System działa, tylko człowieka nie ma. Proszę nie zadawać trudnych pytań.";
        public const string FieldMenuLine="W Polsce po bułki wychodzi się na chwilę, wraca się po dwóch godzinach, a GPS mówi, że człowiek dojechał. Piotr zniknął. Joanna rusza z Kluską. Morał? Nie ufaj słowu „zaraz”, zwłaszcza gdy mówi je człowiek z siatką na zakupy.";
        public const string FieldMoralLine="W narodzie, w którym każdy zna się na wszystkim, najwięcej pracy ma ten, kto naprawdę sprawdza fakty. Kluska nie czyta komentarzy. Węszy. I jako jedyna nie twierdzi, że jej szwagier zrobiłby to taniej.";
        public static string AdventureNarrationResource(string line)=>line switch {
            FieldMenuLine=>"Narration/Adventure/field_menu",
            FieldMoralLine=>"Narration/Adventure/field_moral",
            EstateMotherLine=>"Narration/Adventure/tesciowa",
            BreadAsiaLine=>"Narration/Adventure/bread_asia",
            BreadShopLine=>"Narration/Adventure/bread_shop",
            BreadWatchLine=>"Narration/Adventure/bread_watch",
            "Ja mam, kochanieńka, dwa okna na podwórko. W jednym oglądam, w drugim sąsiadka tłumaczy mi fabułę."=>"Narration/Adventure/halina_intro",
            "Halina: 19:08 szedł od sklepu z torbą. Rozmawiał z kimś przez telefon."=>"Narration/Adventure/halina_clue",
            "Piotr wziął ostatni chleb. Pani za nim poprosiła o kierownika, jakby kierownik był z pełnego ziarna."=>"Narration/Adventure/buleczka_intro",
            "Paragon 19:04. Zapłacił i wyszedł bocznym przejściem. Telefon jeszcze działał."=>"Narration/Adventure/buleczka_clue",
            "Kamera: Piotr minął bramę o 19:15; zegar Wieśka spieszy dokładnie 5 minut. Kierunek: stacja."=>"Narration/Adventure/wiesiek_clue",
            _=>""
        };
        public static bool StartBreadLead(LoboAdventureProgress p)
        {
            if(p==null||!p.estateInitialized||p.finaleStarted||p.breadLeadStage!=0)return false;
            p.breadLeadStage=1;return true;
        }
        public static bool FindBreadLead(LoboAdventureProgress p,bool dogNear)
        {
            if(p==null||p.breadLeadStage!=1||p.finaleStarted||!dogNear)return false;
            p.breadLeadStage=2;return true;
        }
        public static bool ResolveBreadLead(LoboAdventureProgress p,int choice)
        {
            if(p==null||p.breadLeadStage!=2||p.finaleStarted)return false;
            if(choice!=0){if(choice==1 && p.breadLeadMistakes<int.MaxValue)p.breadLeadMistakes++;return false;}
            p.breadLeadStage=3;return true;
        }
        public static bool DiscoverEstateSecret(LoboAdventureProgress progress){
            if(progress==null||progress.estateSecretFound)return false;
            progress.estateSecretFound=true;return true;
        }

        public static bool StampReceipt(LoboAdventureProgress p)
        {
            if(p==null || !p.estateSecretFound || p.courierStamped || p.finaleStarted || (p.defeatedMask&1)!=0)return false;
            p.courierStamped=true;return true;
        }

        // A direct HUD command becomes useful exactly when the required scarf is the last missing clue.
        public static bool RequiredScentPending(LoboAdventureProgress p)
            => CanTrackList(p) && p.estateInitialized && !p.finaleStarted &&
               (p.estateClues & AllEstateClues) == (AllEstateClues & ~EstateScent);

        public static bool CanApproachScent(LoboAdventureProgress p,string id)
        {
            if(p==null)return false;
            if(p.finaleStarted)return id=="office-scent"&&(p.finaleClues&FinaleScent)==0;
            return id switch {
                "estate-scent" => CanTrackList(p),
                "estate-ikar-scent" => CanTrackIkar(p),
                "estate-deposit-label" => CanTrackDeposit(p)&&p.trackingDeposit,
                "estate-holiday-cord" => CanTrackHoliday(p)&&p.trackingHoliday,
                "estate-grazyna-coin" => CanTrackGrazyna(p)&&p.trackingGrazyna,
                "estate-par-pad" or "estate-par-door" or "estate-par-key" or "estate-par-till" or "estate-par-book" or "estate-par-grate" or "estate-par-file" or "estate-par-lock" => ActiveScent(p)==id,
                "estate-letter" => ActiveScent(p)==id,
                RanchTunnel => p.ranchMet&&p.ranchVerdict==0&&(p.ranchClues&8)==0,
                GymTin => p.gymStage==GymSearch,
                "estate-bread-bag" => p.breadLeadStage==1,
                "estate-tomasz-pistol" => p.tomaszQuestStarted&&!p.tomaszQuestDone,
                "estate-santa" => !p.santaFound,
                "estate-carbon" => p.garageUnlocked&&!p.garageProof,
                "fuse" => p.estateSolved&&!p.fuseCollected,
                "maintenance-log" => p.estateSolved&&!p.maintenanceLogCollected,
                "cassette" => p.estateSolved&&!p.cassetteCollected,
                _ => false
            };
        }

        public static bool CanTrackList(LoboAdventureProgress p)
            => p!=null && !p.estateSolved && (p.estateClues&(EstateList|EstateScent))==EstateList;

        // releasedMask is a subset of resolved encounters. Never regenerate spent proof on load.
        public static bool CanRelease(LoboAdventureProgress p,int index)
        {
            if(p==null || index<0 || index>1 || !p.combatInitialized || !p.powerRestored ||
               p.completed || p.finaleStarted || ((p.defeatedMask|p.releasedMask)&(1<<index))!=0)return false;
            return index==0 ? p.courierStamped : p.garageProof;
        }

        public static bool Release(LoboAdventureProgress p,int index)
        {
            if(!CanRelease(p,index) || !MarkDefeated(p,index))return false;
            p.releasedMask|=1<<index;
            return true;
        }

        public static readonly string[] DiscoveryText={
            "Kiosk: ogłoszenie o sprzedaży działającego domofonu. Oględziny po wcześniejszym domofonowaniu.",
            "Plac zabaw: uchwała o huśtawce. Prawy wychył wymaga zgody zarządu.",
            "Pralnia: zaginęła skarpetka. Druga nadal składa zeznania.",
            "Ławka: rezerwacja dla komisji do spraw wolnych miejsc.",
            "Garaż: zgubiono klucz. Znalazca proszony o odkręcenie tabliczki.",
            "Bulwar Ikara: zebranie w sprawie ciszy nocnej odbędzie się z nagłośnieniem."};
        public static bool RecordDiscovery(LoboAdventureProgress p,int index){
            if(p==null || index<0 || index>=DiscoveryText.Length || (p.neighborhoodDiscoveries&(1<<index))!=0)return false;
            p.neighborhoodDiscoveries|=1<<index;return true;
        }

        // Optional Bulwar Ikara case: board notice, witness statement, dog scent, repair trace.
        public const int IkarNotice=1,IkarWitness=2,IkarScent=4,IkarRepair=8,IkarAll=15;
        public static bool RecordIkarClue(LoboAdventureProgress p,int clue)
        {
            if(p==null || !p.estateInitialized || p.ikarSolved ||
               (clue!=IkarNotice && clue!=IkarWitness && clue!=IkarScent && clue!=IkarRepair) ||
               (p.ikarClues&clue)!=0)return false;
            p.ikarClues|=clue;
            if(clue==IkarScent)p.trackingIkar=false;
            return true;
        }
        public static bool CanTrackIkar(LoboAdventureProgress p)
            => p!=null && p.estateInitialized && !p.ikarSolved &&
               (p.ikarClues&(IkarNotice|IkarWitness))==(IkarNotice|IkarWitness) &&
               (p.ikarClues&IkarScent)==0;
        // This local shortcut must not replace an active errand or a stay order.
        public static bool CanOfferIkarEnvelope(LoboAdventureProgress p)
            => CanTrackIkar(p)&&CanOrderSearch(p)&&!p.dogStay&&!p.trackingIkar&&ActiveScent(p)=="";

        // The last explicit scent command wins; recall clears both trails.
        public static bool ToggleScentTracking(LoboAdventureProgress p,bool ikar)
        {
            if(!CanOrderSearch(p))return false;
            bool active=ikar ? CanTrackIkar(p)&&!p.trackingIkar : CanTrackList(p)&&!p.trackingList;
            RecallDog(p);
            p.trackingList=!ikar&&active;p.trackingIkar=ikar&&active;return active;
        }
        public static bool SolveIkarCase(LoboAdventureProgress p,int choice)
        {
            if(p==null || p.ikarSolved || (p.ikarClues&IkarAll)!=IkarAll)return false;
            if(choice!=0){p.ikarMistakes=Math.Min(99,p.ikarMistakes+1);return false;}
            p.ikarSolved=true;p.trackingIkar=false;return true;
        }

        // Bottle-return comedy: the deposit is awarded only after the code label is recovered
        // and the player selects the careful, correct insertion procedure.
        public static bool StartDepositQuest(LoboAdventureProgress p)
        {
            if(p==null || !p.estateInitialized || p.depositQuestStarted || p.depositQuestDone)return false;
            p.depositQuestStarted=true;return true;
        }
        public static bool InspectDepositMachine(LoboAdventureProgress p)
        {
            if(p==null || !p.depositQuestStarted || p.depositQuestDone || p.depositMachineInspected)return false;
            p.depositMachineInspected=true;p.depositHeist=1;return true;
        }
        public static string DepositHint(LoboAdventureProgress p){
            if(p.depositQuestDone)return p.depositHeist==3?"Roman zachował całe 50 gr. Kaucjusz przyjął opłatę na siebie.":"Roman odzyskał 50 gr. Automat naliczył 80 gr za obsługę.";
            if(!p.depositMachineInspected)return "Sprawdź ekran butelkomatu Romana.";
            if(!p.depositLabelFound)return p.trackingDeposit?"Idź za Kluską do kosza za automatem. Podnieś kod EAN.":"W torbie wybierz trop etykiety. Idź z Kluską za automat.";
            if(p.depositHeist==1)return "Za automatem, obok czerwonych skrzynek, pokaż Kaucjuszowi kod. Zwrot 50 gr, opłata 80 gr.";
            return "Wróć do Romana z etykietą i butelką. Sprawdź instrukcję pod klapką.";
        }
        public static bool RecoverDepositBottle(LoboAdventureProgress p,int choice){
            if(p==null||!p.depositQuestStarted||!p.depositMachineInspected||!p.depositLabelFound||
                p.depositQuestDone||p.depositHeist!=1||choice<0||choice>2)return false;
            if(choice==0){p.depositMistakes=Math.Min(99,p.depositMistakes+1);return false;}
            p.depositHeist=choice+1;return true;
        }
        public static bool CanTrackDeposit(LoboAdventureProgress p)
            => p!=null && p.depositQuestStarted && p.depositMachineInspected &&
               !p.depositLabelFound && !p.depositQuestDone;
        public static bool ToggleDepositScent(LoboAdventureProgress p)
        {
            if(!CanOrderSearch(p))return false;
            bool active=CanTrackDeposit(p)&&!p.trackingDeposit;
            RecallDog(p);
            p.trackingDeposit=active;return active;
        }
        public static bool RecordDepositLabel(LoboAdventureProgress p)
        {
            if(!CanTrackDeposit(p)||!p.trackingDeposit)return false;
            p.depositLabelFound=true;p.trackingDeposit=false;return true;
        }
        public static bool CompleteDepositQuest(LoboAdventureProgress p,int choice)
        {
            if(p==null || p.depositQuestDone || !p.depositQuestStarted ||
               !p.depositMachineInspected || !p.depositLabelFound || p.depositHeist==1)return false;
            if(choice!=0){p.depositMistakes=Math.Min(99,p.depositMistakes+1);return false;}
            p.depositQuestDone=true;p.depositCreditCents=50;p.trackingDeposit=false;return true;
        }

        // Seasonal courtyard event: a scent trail leads to the missing extension cord.
        public static bool StartHolidayEvent(LoboAdventureProgress p)
        {
            if(p==null || !p.estateInitialized || p.holidayEventStarted || p.holidayLightsFixed)return false;
            p.holidayEventStarted=true;return true;
        }
        public static bool CanTrackHoliday(LoboAdventureProgress p)
            => p!=null && p.holidayEventStarted && !p.holidayCordFound && !p.holidayLightsFixed;
        public static bool ToggleHolidayScent(LoboAdventureProgress p)
        {
            if(!CanOrderSearch(p))return false;
            bool active=CanTrackHoliday(p)&&!p.trackingHoliday;
            RecallDog(p);
            p.trackingHoliday=active;return active;
        }
        public static bool RecordHolidayCord(LoboAdventureProgress p)
        {
            if(!CanTrackHoliday(p)||!p.trackingHoliday)return false;
            p.holidayCordFound=true;p.trackingHoliday=false;return true;
        }
        public static bool FixHolidayLights(LoboAdventureProgress p)
        {
            if(p==null || !p.holidayEventStarted || !p.holidayCordFound || p.holidayLightsFixed)return false;
            p.holidayLightsFixed=true;p.trackingHoliday=false;return true;
        }
        public static bool FindSanta(LoboAdventureProgress p)
        {
            if(p==null || p.santaFound)return false;
            p.santaFound=true;p.santaGiftClaimed=true;return true;
        }

        // Tomasz's optional neighbourhood thread: a recoverable lost prop, not a whistle.
        public static bool StartTomaszPistolQuest(LoboAdventureProgress progress)
        {
            if(progress==null || progress.tomaszQuestStarted || progress.tomaszQuestDone)return false;
            progress.tomaszQuestStarted=true;return true;
        }

        public static bool RecoverTomaszPistol(LoboAdventureProgress progress)
        {
            if(progress==null || !progress.tomaszQuestStarted || progress.tomaszQuestDone)return false;
            progress.tomaszQuestDone=true;return true;
        }

        public static readonly string[] ParkFoxRewards = {
            "Moneta 2 zł", "Bateria do latarki", "Klucz do piwnicy 7B",
            "Kulka z automatu", "Przysmak dla Kluski"
        };
        public static bool DiscoverParkDrain(LoboAdventureProgress p)
        {
            if(p==null||!p.estateInitialized||p.parkDrainFound)return false;
            p.parkDrainFound=true;return true;
        }
        public static bool RecordParkGoblinFootprints(LoboAdventureProgress p)
        {
            if(p==null || !p.estateInitialized || p.parkGoblinRevealed || p.parkGoblinFootprintsFound)return false;
            p.parkGoblinFootprintsFound=true;return true;
        }
        public static bool RevealParkGoblin(LoboAdventureProgress p,int choice)
        {
            if(p==null || p.parkGoblinRevealed || !p.parkGoblinFootprintsFound)return false;
            if(choice!=0){p.parkGoblinMistakes=Math.Min(99,p.parkGoblinMistakes+1);return false;}
            p.parkGoblinRevealed=true;return true;
        }
        public static bool CatchParkFox(LoboAdventureProgress p,int rewardIndex)
        {
            if(p==null || !p.estateInitialized || p.parkFoxCaught ||
               rewardIndex<0 || rewardIndex>=ParkFoxRewards.Length)return false;
            p.parkFoxCaught=true;p.parkFoxRewardIndex=rewardIndex;return true;
        }
        public static bool FindParkKrasnal(LoboAdventureProgress p)
        {
            if(p==null || !p.estateInitialized || p.parkKrasnalFound)return false;
            p.parkKrasnalFound=true;return true;
        }
        public static bool ReportParkFountain(LoboAdventureProgress p)
        {
            if(p==null || !p.estateInitialized || p.parkFountainReported)return false;
            p.parkFountainReported=true;return true;
        }

        // --- Bulwar Ikara expansion: Grażyna, Zdzisław, Damian, Dwarves & Street Easter Eggs ---
        public const int ZdzislawBusAnomaly=1, ZdzislawManholeAnomaly=2, ZdzislawAllAnomalies=3;
        public const int DwarfParagonek=1, DwarfWiertarus=2, DwarfZaginionek=4;
        public static readonly string[] ExtraDwarfNames = {
            "Krasnal Paragonek",
            "Krasnal Wiertaruś",
            "Krasnal Zaginionek"
        };
        public static readonly string[] BusScheduleJokes = {
            "Linia 000 • DO NIGDZIE: odjazd za 2 minuty.",
            "Linia 000 • DO NIGDZIE: odjazd za 4 minuty (korek na rondzie absurdu).",
            "Linia 000 • DO NIGDZIE: autobus już odjechał w zeszłym tygodniu.",
            "Linia 000 • DO NIGDZIE: odjazd po zakończeniu kadencji zarządu.",
            "Linia 000 • DO NIGDZIE: kierowca poszedł po bułki (patrz: sprawa Piotra)."
        };

        public static bool StartGrazynaQuest(LoboAdventureProgress p)
        {
            if(p==null || !p.estateInitialized || p.finaleStarted || p.grazynaStarted || p.grazynaDone)return false;
            p.grazynaStarted=true;return true;
        }
        public static bool CanTrackGrazyna(LoboAdventureProgress p)
            => p!=null && p.estateInitialized && !p.finaleStarted && p.grazynaStarted && !p.grazynaCoinFound && !p.grazynaDone;
        public static bool ToggleGrazynaScent(LoboAdventureProgress p)
        {
            if(!CanOrderSearch(p))return false;
            bool active=CanTrackGrazyna(p)&&!p.trackingGrazyna;
            RecallDog(p);
            p.trackingGrazyna=active;return active;
        }
        public static bool FindGrazynaCoin(LoboAdventureProgress p,bool dogNear)
        {
            if(!CanTrackGrazyna(p)||!dogNear)return false;
            p.grazynaCoinFound=true;p.trackingGrazyna=false;return true;
        }
        public static bool CompleteGrazynaQuest(LoboAdventureProgress p,int choice)
        {
            if(p==null||!p.grazynaStarted||!p.grazynaCoinFound||p.grazynaDone)return false;
            if(choice!=0){p.grazynaMistakes=Math.Min(99,p.grazynaMistakes+1);return false;}
            p.grazynaDone=true;p.trackingGrazyna=false;return true;
        }

        public static bool StartZdzislawQuest(LoboAdventureProgress p)
        {
            if(p==null||!p.estateInitialized||p.finaleStarted||p.zdzislawStarted||p.zdzislawDone)return false;
            p.zdzislawStarted=true;
            RestoreLine000(p);
            return true;
        }
        public static bool RecordZdzislawAnomaly(LoboAdventureProgress p,int bit)
        {
            if(p==null||!p.zdzislawStarted||p.zdzislawDone||(bit!=ZdzislawBusAnomaly&&bit!=ZdzislawManholeAnomaly))return false;
            if((p.zdzislawAnomalies&bit)!=0)return false;
            p.zdzislawAnomalies|=bit;return true;
        }
        public static bool CompleteZdzislawQuest(LoboAdventureProgress p)
        {
            if(p==null||!p.zdzislawStarted||p.zdzislawDone||(p.zdzislawAnomalies&ZdzislawAllAnomalies)!=ZdzislawAllAnomalies)return false;
            p.zdzislawDone=true;return true;
        }

        public static bool StartDamianQuest(LoboAdventureProgress p)
        {
            if(p==null||!p.estateInitialized||p.finaleStarted||p.damianStarted||p.damianDone)return false;
            p.damianStarted=true;return true;
        }
        public static bool FindDamianStamp(LoboAdventureProgress p)
        {
            if(p==null||!p.damianStarted||p.damianDone||p.damianStampFound)return false;
            p.damianStampFound=true;return true;
        }
        public static bool CompleteDamianQuest(LoboAdventureProgress p,int choice)
        {
            if(p==null||!p.damianStarted||!p.damianStampFound||p.damianDone)return false;
            if(choice!=0){p.damianMistakes=Math.Min(99,p.damianMistakes+1);return false;}
            p.damianDone=true;return true;
        }

        public static bool FindExtraDwarf(LoboAdventureProgress p,int bit)
        {
            if(p==null||!p.estateInitialized||(bit!=DwarfParagonek&&bit!=DwarfWiertarus&&bit!=DwarfZaginionek))return false;
            if((p.extraDwarvesMask&bit)!=0)return false;
            p.extraDwarvesMask|=bit;return true;
        }
        public static int TotalDwarvesFound(LoboAdventureProgress p)
        {
            if(p==null)return 0;
            int n=p.parkKrasnalFound?1:0;
            if((p.extraDwarvesMask&DwarfParagonek)!=0)n++;
            if((p.extraDwarvesMask&DwarfWiertarus)!=0)n++;
            if((p.extraDwarvesMask&DwarfZaginionek)!=0)n++;
            return n;
        }
        public static bool AdvanceBell(LoboAdventureProgress p,int step)
        {
            if(p==null||p.finaleStarted||step<1||step>3||p.tramBellStage!=step-1)return false;
            p.tramBellStage=step;
            return true;
        }

        // A missing field in an older save is the untouched park, with no active errand.
        public const int GymSearch=1,GymReturn=2,GymMedal=3,GymHelp=4;
        public const string GymTin="estate-gym-three";
        public static bool BeginGym(LoboAdventureProgress p){
            if(p==null||p.finaleStarted||p.gymStage!=0)return false;
            p.gymStage=GymSearch;return true;
        }
        public static bool HearGymWitness(LoboAdventureProgress p){
            if(p==null||p.finaleStarted||p.gymStage!=GymSearch||p.gymWitness)return false;
            p.gymWitness=true;return true;
        }
        public static bool RecordBlindWatch(LoboAdventureProgress p){
            if(p==null||p.finaleStarted||p.blindWatch)return false;
            p.blindWatch=true;return true;
        }
        public static bool TakeGymTin(LoboAdventureProgress p,string id,bool dogAtTin){
            if(p==null||p.finaleStarted||p.gymStage!=GymSearch||id!=GymTin)return false;
            if(!p.gymWitness&&!(dogAtTin&&ActiveScent(p)==GymTin))return false;
            if(p.dogErrand==GymTin)RecallDog(p);
            p.gymStage=GymReturn;return true;
        }
        public static bool CloseGym(LoboAdventureProgress p,int outcome){
            if(p==null||p.finaleStarted||p.gymStage!=GymReturn||(outcome!=GymMedal&&outcome!=GymHelp))return false;
            p.gymStage=outcome;return true;
        }
        public static string GymNote(LoboAdventureProgress p)=>p.gymStage switch {
            GymSearch when p.gymWitness=>"Przy zachodniej ławce przed wyjściem na cmentarz znajdź puszkę z trzema złotymi paskami.",
            GymSearch=>"Zapytaj Romana przy alejce na wysokości muralu lub wybierz u Kluski „Szukaj • Kreatyna”.",
            GymReturn=>"Zanieś zamkniętą puszkę Lutkowi przy sztandze na wejściu do parku od strony bloków.",
            GymMedal=>"Lutek dostał medal z nakrętki. Na odwrocie drobnym drukiem „po otwarciu przechowywać w chłodnym miejscu”.",
            GymHelp=>"Lutek wnosi zakupy seniorom. Pani Irena wzięła go na próbę. Kupiła fortepian.",
            _=>""
        };

        // A single catalogue drives the menu, finale report and the three notebook lists.
        // Status is a projection of v1 evidence, not an additional save field.
        public readonly struct JournalRow
        {
            public readonly string Id,Title,Detail,Group,Status;
            public readonly bool Started,Done;
            public JournalRow(string id,string title,string detail,string group,string status,bool started,bool done)
            {Id=id;Title=title;Detail=detail;Group=group;Status=status;Started=started;Done=done;}
        }
        public const string JarekTitle="Kto ukradł ciszę na Ikarze?";
        public const string JarekReward="Certyfikat ciszy • wydano w trzech egzemplarzach, żadnego nie wolno czytać na głos.";
        public const string JarekGarageLead="Szukałem Piotra od paru dni, żeby oddać mu miernik. Po czym usłyszałem jego głos. Był u Michała w garażu. Trzeba kapucyna.";
        public static readonly string[] JarekNotes={
            "Punkt A • echo rur: TRÓJKĄT był pierwszy. Na rurze nalepka „Nie pukać, administracja śpi”.",
            "Punkt B • nawiew: KOŁO było ostatnie. Silnik nie pracuje, ale wniosek o jego wyłączenie pracuje.",
            "Punkt C • Kluska znalazła wskaźnik pod osłoną: KWADRAT był drugi. Pies dostał etat odsłuchu."
        };
        public static bool BeginJarek(LoboAdventureProgress p){
            if(p==null||!p.estateInitialized||p.finaleStarted||p.jarekStage!=0)return false;
            p.jarekStage=1;p.jarekSignals=p.jarekSequence=0;return true;
        }
        public static bool RecordJarekSignal(LoboAdventureProgress p,int point,bool dogNear){
            if(p==null||p.finaleStarted||p.jarekStage!=1||point<0||point>2||(point==2&&!dogNear))return false;
            int bit=1<<point;if((p.jarekSignals&bit)!=0)return false;p.jarekSignals|=bit;return true;
        }
        // Three tactile buttons on the recorder. Sequence is triangle, square, circle.
        public static bool PressJarekRecorder(LoboAdventureProgress p,int symbol){
            if(p==null||p.finaleStarted||p.jarekStage!=1||(p.jarekSignals&7)!=7||
               p.jarekSequence<0||p.jarekSequence>2||symbol<0||symbol>2)return false;
            int expected=p.jarekSequence==0?0:p.jarekSequence==1?2:1;
            if(symbol!=expected){p.jarekSequence=0;return false;}
            p.jarekSequence++;
            if(p.jarekSequence==3)p.jarekStage=2;
            return true;
        }
        public static bool FinishJarek(LoboAdventureProgress p){
            if(p==null||p.finaleStarted||p.jarekStage!=2||(p.jarekSignals&7)!=7||p.jarekSequence!=3)return false;
            p.jarekStage=3;return true;
        }
        // Jarek's remembered exchange is a side anecdote, not a bypass of the garage.
        public static bool CanHearJarekGarage(LoboAdventureProgress p)=>p!=null&&p.jarekStage==3&&
            ((p.neighborhoodClues&NeighborhoodBombel)!=0||p.garageUnlocked||p.garageProof);
        public static string JarekHint(LoboAdventureProgress p){
            if(p.jarekStage==2)return "Idź do Jarka na północnym Bulwarze Ikara i odbierz protokół ciszy.";
            if(p.jarekStage==3)return JarekReward;
            if((p.jarekSignals&1)==0)return "Zbadaj punkt A przy zachodniej alejce Bulwaru, na wysokości tabliczki ECHO RUR.";
            if((p.jarekSignals&2)==0)return "Zbadaj punkt B przy wschodnim wejściu do parku, na boku alei.";
            if((p.jarekSignals&4)==0)return "Podejdź z Kluską do punktu C przy zachodniej ścieżce poprzecznej parku.";
            return "Wróć do rejestratora obok Jarka. Z notatek ułóż kolejność trzech symboli. "+Math.Max(0,Math.Min(3,p.jarekSequence))+"/3.";
        }
        private static readonly (string id,string title,Func<LoboAdventureProgress,bool> started,Func<LoboAdventureProgress,bool> done)[] SideCases={
            ("case-calls",CallsTitle,p=>p.piotrCalls!=0,p=>p.piotrBroadcast!=0),
            ("case-bread","Komisja Bułkowa",p=>p.breadLeadStage>0,p=>p.breadLeadStage==3),
            ("case-garage","Garaż Michała",p=>p.neighborhoodClues!=0||p.garageUnlocked,p=>p.garageProof),
            ("case-paragon","Zwrot godziny • 0000",p=>p.estateSecretFound||p.courierStamped,p=>(p.releasedMask&1)!=0),
            ("case-7b","Uchwała 7B",p=>p.ikarClues!=0,p=>p.ikarSolved),
            ("case-deposit","Butelkomat / Skarb państwa",p=>p.depositQuestStarted,p=>p.depositQuestDone),
            ("case-lights","Choinka",p=>p.holidayEventStarted,p=>p.holidayLightsFixed),
            ("case-coin","Złotówka Grażyny",p=>p.grazynaStarted,p=>p.grazynaDone),
            ("case-anomaly","Mapa Zdzisława",p=>p.zdzislawStarted,p=>p.zdzislawDone),
            ("case-line000","Linia 000",p=>HasLine000Signal(p),p=>p.line000Ticket),
            ("case-letter","List do Haliny",p=>p.whistlerEaten||p.letterStage!=0,p=>p.letterStage==2||p.letterStage==3),
            ("case-tide","Relikt spod piętnastki",p=>p.metMarek15||p.cellarRelic,p=>p.tideEnding==1||p.tideEnding==2),
            ("case-krypta","Krypta 13 • Tajne posiedzenie",p=>p.kryptaStarted,p=>p.kryptaEnding!=0),
            ("case-goblin","Trzy palce",p=>p.parkGoblinFootprintsFound,p=>p.parkGoblinRevealed),
            ("case-tomasz","Zguba Tomasza",p=>p.tomaszQuestStarted,p=>p.tomaszQuestDone),
            ("case-stamp","Kawa Damiana",p=>p.damianStarted,p=>p.damianDone),
            ("case-tram","Ostatni kurs",p=>p.tramBellStage!=0,p=>p.tramBellStage==3),
            ("case-jarek",JarekTitle,p=>p.jarekStage>0,p=>p.jarekStage==3),
            ("case-gym","Masa spadkowa",p=>p.gymStage!=0,p=>p.gymStage==GymMedal||p.gymStage==GymHelp),
            ("case-ranch","Pieczęć narodu",p=>p.ranchMet,p=>p.ranchVerdict!=0),
            ("case-parish","Nocny dyżur",p=>p.parishEvidence!=0||p.parishDoor||p.dogFetch||p.dogCarrying,p=>p.parishDecision!=0),
            ("case-coven","Sabat na cmentarzu",p=>p.covenClues!=0,p=>p.covenVerdict!=0),
            ("case-cinema","Kino pod blokiem",p=>p.cinemaStarted||p.cinemaBits!=0||p.cinemaShown,p=>(p.cinemaCuts&3)==3),
            ("case-jar","Cisza w słoiku",p=>p.jarStage!=0,p=>p.jarStage==2),
            ("case-clock","Zegar potrąceń",p=>p.foundWinder,p=>p.clockRunning),
            ("case-parcel","Paczka Zenka",p=>p.clockRunning||p.parcelChoice!=0,p=>p.parcelChoice==1||p.parcelChoice==2)
        };
        public static int SideQuestCount=>SideCases.Length;
        public static string[] SideCaseIds()
        {
            var ids=new string[SideCases.Length];for(int i=0;i<ids.Length;i++)ids[i]=SideCases[i].id;return ids;
        }
        public static JournalRow[] TaskRows(LoboAdventureProgress p)
        {
            p=p??new LoboAdventureProgress();
            var rows=new JournalRow[SideCases.Length];
            for(int i=0;i<rows.Length;i++){
                var c=SideCases[i];bool done=c.done(p),started=done||c.started(p);
                var step=LoboAdventureMapRules.CaseStep(p,c.id);
                bool closed=started&&!done&&(p.finaleStarted||c.id=="case-paragon"&&(p.defeatedMask&1)!=0);
                string body=done?CompletedTaskDetail(p,c.id):
                    closed?"Nie została ukończona przed zamknięciem tej części śledztwa.":
                    started?(step.Hint??"Sprawdź zebrane dowody i notatki."):"Zadanie jeszcze nieodkryte. Wskazówki pojawią się po rozpoczęciu.";
                rows[i]=new JournalRow(c.id,c.title,body,step.District??"",done?"UKOŃCZONE":closed?"NIEUKOŃCZONE":started?"W TOKU":"NIEROZPOCZĘTE",started,done);
            }
            return rows;
        }
        private static string CompletedTaskDetail(LoboAdventureProgress p,string id)=>id switch{
            "case-calls"=>CallsOutcome(p),
            "case-jarek"=>JarekReward,
            "case-deposit"=>DepositHint(p),
            "case-cinema"=>"Zebrano 3/3 rekwizyty i obejrzano 2/2 wersje. Projektor pozwala na powtórkę.",
            "case-coven"=>CovenResult(p),
            "case-line000"=>"Bilet 000 z archiwum jest w torbie. Możesz powtórzyć kurs.",
            "case-garage"=>"Kalka nr 03 zabezpieczona.",
            "case-paragon"=>"Cień technika odzyskał godzinę.",
            "case-gym"=>GymNote(p),
            "case-parcel"=>p.parcelChoice==1?"Wybrano wspólny zwrot minut.":"Wybrano prywatną drzemkę.",
            "case-letter"=>p.letterStage==2?"Halina przeczytała list.":"Halina przechowała list.",
            "case-tide"=>TideEntry(p),
            "case-krypta"=>KryptaResult(p),
            "case-ranch"=>(p.ranchVerdict==1?"Rafał odzyskał pieczęć. ":"Kapibara została prezeską. ")+
                (p.ranchPrint==3?"Odzyskano kwit 217.":"W stajni czeka dodatkowa zagadka."),
            _=>"Sprawa zakończona. Zebrane fakty pozostały w notatkach."
        };
        public static JournalRow[] MainClueRows(LoboAdventureProgress p)
        {
            p=p??new LoboAdventureProgress();
            var rows=new System.Collections.Generic.List<JournalRow>();
            void Clue(string id,string title,string detail,string group,bool found,bool available){
                rows.Add(new JournalRow(id,available||found?title:"Nieodkryty trop",found?detail:
                    available?"Nie zabezpieczono jeszcze tego tropu.":"Najpierw ukończ poprzedni etap.",
                    group,found?"ZABEZPIECZONY":available?"DO ODNALEZIENIA":"ZABLOKOWANY",found||available,found));
            }
            Clue("estate-list","Lista Piotra","Lista zakupów Piotra została zabezpieczona.","OSIEDLE",(p.estateClues&EstateList)!=0,true);
            Clue("estate-halina","Zeznanie Haliny","19:08 — Piotr wyszedł od sklepu z torbą i rozmawiał przez telefon.","OSIEDLE",(p.estateClues&EstateHalina)!=0,true);
            Clue("estate-receipt","Paragon","19:04 — wyszedł bocznym przejściem. Telefon jeszcze działał.","OSIEDLE",(p.estateClues&EstateReceipt)!=0,true);
            Clue("estate-watch","Monitoring","19:15 na nagraniu. Wiesiek przyznał, że zegar spieszy pięć minut.","OSIEDLE",(p.estateClues&EstateWatchman)!=0,true);
            Clue("estate-scent","Szal Piotra","Kluska rozpoznała szal Piotra. Trop prowadzi do stacji.","OSIEDLE",(p.estateClues&EstateScent)!=0,true);
            bool station=p.estateSolved||p.entryOpened||p.completed||p.finaleStarted;
            Clue("station-fuse","Bezpiecznik 25 A",p.powerRestored?"Zamontowano w rozdzielni.":"Zabezpieczony, czeka na montaż.","STACJA",p.fuseCollected,station);
            Clue("station-log","Dziennik konserwatora","Częstotliwość kontrolna 98,4 MHz, sygnał 02:17.","STACJA",p.maintenanceLogCollected,station);
            Clue("station-tape","Kaseta","Trzy krótkie impulsy na końcu nagrania.","STACJA",p.cassetteCollected,station);
            bool office=p.finaleStarted;
            Clue("office-receipt","Kwit Piotra","Numer kolejki 217, niewydana godzina.","URZĄD",(p.finaleClues&FinaleReceipt)!=0,office);
            Clue("office-rule","Procedura urzędu","Formularz R-60 dotyczy odzyskania jednej godziny.","URZĄD",(p.finaleClues&FinaleRule)!=0,office);
            Clue("office-scent","Szalik Piotra","Kluska rozpoznała właściciela w poczekalni.","URZĄD",(p.finaleClues&FinaleScent)!=0,office);
            return rows.ToArray();
        }
        public static readonly string[] StreetReels={
            "Powrót na pętlę • Linia 000. Na rozkładzie rocznik 1985, na kasowniku 2015.",
            "Autostopem przez Gądów • Odpowiedź brzmi 42. Pytanie zaginęło w administracji.",
            "Matriks na gabarytach • Czerwony pilot pokazuje prawdę o czynszu. Niebieski włącza telezakupy.",
            "Sokół podwórkowy • Inspektor Gołąb pokonał trasę do piekarni w dwanaście paragonów."
        };
        public static bool RecordStreetReel(LoboAdventureProgress p,int n){
            if(p==null||n<0||n>=StreetReels.Length||(p.streetReels&(1<<n))!=0)return false;
            p.streetReels|=1<<n;return true;
        }
        public static int DiscoveryCount=>SecretRows(null).Length;
        public static JournalRow[] SecretRows(LoboAdventureProgress p)
        {
            p=p??new LoboAdventureProgress();
            var rows=new System.Collections.Generic.List<JournalRow>();
            void Secret(string id,string title,string detail,string group,bool found,string pending="Nieodkryty."){
                rows.Add(new JournalRow(id,found?title:"Sekret "+(rows.Count+1).ToString("00"),found?detail:pending,
                    group,found?"ODKRYTY":"NIEODKRYTY",found,found));
            }
            string[] areas={"Osiedle","Osiedle","Osiedle","Osiedle","Osiedle","Bulwar Ikara"};
            for(int i=0;i<DiscoveryText.Length;i++)Secret("notice-"+i,"Osiedlowa notatka "+(i+1),DiscoveryText[i],i<areas.Length?areas[i]:"Osiedle i okolice",(p.neighborhoodDiscoveries&(1<<i))!=0);
            for(int i=0;i<StreetReels.Length;i++)Secret("reel-"+i,"Miejska taśma "+(i+1),StreetReels[i],"Bulwar Ikara i okolice",(p.streetReels&(1<<i))!=0);
            for(int i=0;i<CinemaNames.Length;i++)Secret("cinema-prop-"+i,CinemaNames[i],CinemaNotes[i],"Gądów",(p.cinemaBits&(1<<i))!=0);
            Secret("drain","Czerwony balonik","Oczy w studzience i szept 02:17.","Park",p.parkDrainFound);
            Secret("projection","Premiera księżycowa","Obejrzana projekcja. Wersje filmu: "+CountBits(p.cinemaCuts&3)+"/2.","Kino pod blokiem",p.cinemaShown);
            Secret("coven-reward","Dowód z Sabatu","Odnaleziono kopię paragonu z dopiskiem Piotra.","Gądów",p.covenVerdict==1,p.covenVerdict==2?"Okazja utracona po głosowaniu.":"Nieodkryty.");
            Secret("blind-watch","Wydział Żaluzji","Odznaka 007 za osiedlowe dochodzenie.","Park",p.blindWatch);
            Secret("jarek-cisza","Certyfikat ciszy",JarekReward,"Bulwar Ikara",p.jarekStage==3);
            Secret("estate-receipt","Paragon 0000","Zakup: jedna godzina. Wydano: zero minut.","Osiedle",p.estateSecretFound);
            Secret("santa","Święty Mikołaj",p.santaGiftClaimed?"Kluska dostała prezent.":"Odnaleziono Mikołaja.","Bulwar Ikara",p.santaFound||p.santaGiftClaimed);
            Secret("goblin","Mały pasażer zjeżdżalni","Rozpoznano goblina z placu zabaw.","Park",p.parkGoblinRevealed);
            Secret("fox","Lis z parku",p.parkFoxRewardIndex>=0&&p.parkFoxRewardIndex<ParkFoxRewards.Length?ParkFoxRewards[p.parkFoxRewardIndex]:"Lis złapany.","Park",p.parkFoxCaught);
            Secret("ticket000","Bilet linii 000","Odblokowano widmowy kurs i archiwum na odwrocie biletu.","Bulwar Ikara",p.line000Ticket);
            Secret("whistler","Filozofia Kluski","Kluska wygłosiła wykład; pozostał skrawek kapelusza.","Osiedle",p.whistlerEaten);
            Secret("relic","Zielony relikt","Odnaleziono relikt spod kamienia do kiszenia.","Ikara 15",p.cellarRelic);
            Secret("intercom","Domofon klatki 4","Sprawdzono wszystkie pięć mieszkań.","Osiedle",(p.intercomBuzzMask&31)==31,"Sprawdzono "+CountBits(p.intercomBuzzMask&31)+"/5 sygnałów.");
            Secret("dumpster","Segregacja osiedlowa","Odczytano regulamin pojemników na obietnice.","Osiedle",p.dumpsterRead);
            Secret("fountain","Zgłoszenie 000","Fontanna zgłoszona do naprawy.","Park",p.parkFountainReported);
            Secret("shelter13","Krypta 13",Shelter13Reward,"Gądów • schron",p.shelter13==2,p.kryptaStarted?"Sprawa w toku.":"Nieodkryty.");
            return rows.ToArray();
        }
        public static JournalRow[] DwarfRows(LoboAdventureProgress p){
            p=p??new LoboAdventureProgress();
            bool[] found={p.parkKrasnalFound,(p.extraDwarvesMask&DwarfParagonek)!=0,(p.extraDwarvesMask&DwarfWiertarus)!=0,(p.extraDwarvesMask&DwarfZaginionek)!=0};
            string[] names={"Biletus","Paragonek","Wiertaruś","Zaginionek"};
            string[] notes={"Inspektor ławek.","Bez faktury nie rusza się.","Świętuje wiercenie o 06:01.","Piotr szukał prezentu na rocznicę."};
            var rows=new JournalRow[names.Length];
            for(int i=0;i<rows.Length;i++)rows[i]=new JournalRow("dwarf-"+i,names[i],found[i]?notes[i]:"Nieodnaleziony.","KRASNALE",found[i]?"ODKRYTY":"NIEODKRYTY",found[i],found[i]);
            return rows;
        }
        public static int TotalSideQuestsDone(LoboAdventureProgress p)
        {
            if(p==null)return 0;
            int n=0;
            foreach(var entry in SideCases)if(entry.done(p))n++;
            return n;
        }
        public static string CompletedSideCases(LoboAdventureProgress p)
        {
            var names=new System.Collections.Generic.List<string>();
            if(p!=null)foreach(var entry in SideCases)if(entry.done(p))names.Add(entry.title);
            return string.Join(" · ",names);
        }
        public static readonly string[] CinemaNames={"Kaseta VHS","Bączek","Czerwony telefon"};
        public static readonly string[] CinemaNotes={
            "Kaseta • siedem dni na zwrot. Potem dzwoni pani z wypożyczalni. To gorsze.",
            "Bączek nadal się kręci. Śnię czy to wciąż to samo zebranie wspólnoty?",
            "Czerwony telefon • wybierz 42, by poznać sens życia. W kolejce jesteś czterdziesty trzeci."};
        public static int NextCinemaCut(LoboAdventureProgress p)=>p.cinemaNextCut==1||p.cinemaNextCut==2?p.cinemaNextCut:
            (p.cinemaCuts&1)==0?1:2;
        public static string CinemaCutTitle(int cut)=>cut==2?"Odwołanie ustne":"Dwie godziny drobnych";
        public static bool CompleteCinema(LoboAdventureProgress p,int cut){
            if(p==null||p.cinemaBits!=7||(cut!=1&&cut!=2))return false;
            p.cinemaShown=true;
            p.cinemaCuts|=cut;
            p.cinemaNextCut=3-cut;
            return true;
        }
        public static string CinemaHint(LoboAdventureProgress p)=>p.cinemaShown?
            ((p.cinemaCuts&3)==3?"Obie wersje obejrzane. Możesz powtórzyć seans przy projektorze.":
            "Wersje "+CountBits(p.cinemaCuts&3)+"/2. Przy projektorze odtwórz brakującą wersję; wybór zmienisz u Poli lub Felka.") :
            (p.cinemaBits&1)==0?"Kaseta leży za regałem, w głębi sklepu.":
            (p.cinemaBits&2)==0?"Bączek kręci się na placu przed kościołem.":(p.cinemaBits&4)==0?
            "Czerwony telefon został na klatce 7C.":"Uruchom projektor obok 7C. Pola i Felek mają dwie końcówki filmu.";
        public static bool CollectCinema(LoboAdventureProgress p,int i){
            if(p==null||i<0||i>=CinemaNames.Length||(p.cinemaBits&(1<<i))!=0)return false;
            p.cinemaBits|=1<<i;return true;
        }
        // A queued HTML audio element is as busy as a currently playing clip:
        // starting a different line would cancel it in the playback bridge.
        public static bool AmbientVoiceBusy(bool prepared,int browserState)=>prepared||browserState==1||browserState==4;
        public static bool AmbientTurnReady(float now,float earliest,bool voiceBusy)=>now>=earliest&&!voiceBusy;
        // The visual clock never rewinds and cannot cross a pending line's cut.
        public static float HoldFilmForVoice(float current,float next,float boundary,float margin)=>
            Math.Max(current,Math.Min(next,boundary-Math.Max(.001f,margin)));
        // A cooldown on the actual resolved sentence, not the random index or pair.
        public static bool CanSpeakAmbientLine(System.Collections.Generic.IDictionary<string,float> heard,string line,float now)=>
            !string.IsNullOrWhiteSpace(line)&&(heard==null||!heard.TryGetValue(line,out float last)||now-last>=180f);
        public static string RecordCovenWitness(LoboAdventureProgress p,int witness){
            if(p==null||witness<0||witness>2)return "";
            p.covenClues|=1<<witness;
            // Idempotent testimony; the speaker and the next step stay consistent if revisited.
            if(p.covenClues==7)return witness switch{
                    0=>"Trzy zeznania są. Wskaż winowajczynię przy kotle, zanim fusy wystygną i zaczną przepowiadać podwyżki.",
                    1=>"Masz komplet. Wskaż przy kotle, która wiozła paragon. Jak się pomylisz, zostaniesz na nocnej zmianie z nieboszczykami.",
                    _=>"Masz wszystkie zeznania. Przy kotle wskaż, kto woził paragon, zanim doliczą opłatę za bagaż."
                };
            return witness switch{
                    0=>"Moje zeznanie masz w dzienniku. Popytaj pozostałe, zanim z fusów wyjdzie prognoza pogody.",
                    1=>"Moje zeznanie zapisane. Poszukaj brakujących świadków. Nawet zmarli nie uciekają tak od odpowiedzi.",
                    _=>"Mnie już masz w notatkach. Szukaj reszty, bo paragon drugi raz nie poleci."
                };
        }
        public static bool JudgeCoven(LoboAdventureProgress p,int suspect){
            if(p==null||p.finaleStarted||p.covenClues!=7||p.covenVerdict!=0||suspect<0||suspect>2)return false;
            p.covenVerdict=suspect==2?1:2;return true;
        }
        public static string CovenResult(LoboAdventureProgress p)=>p.covenVerdict==1?
            "Lidka oddaje kopię paragonu. Na odwrocie Piotr zapisał: 17 minut dla dozorcy. Kod do 7C!":
            "Pomyłka. Rada anuluje twój głos i mianuje cię protokolantką do końca wieczności.";
        public static int TotalDiscoveries(LoboAdventureProgress p)
        {
            int n=0;foreach(var row in SecretRows(p))if(row.Done)n++;return n;
        }
        public static bool RecordIntercomBuzz(LoboAdventureProgress p,int slot)
        {
            if(p==null||slot<0||slot>4)return false;
            int bit=1<<slot;
            if((p.intercomBuzzMask&bit)!=0)return false;
            p.intercomBuzzMask|=bit;return true;
        }
        public static void RecordBusCheck(LoboAdventureProgress p)
        {
            if(p==null)return;
            p.busCheckCount=Math.Max(1,Math.Min(998,p.busCheckCount)+1);
            RecordStreetReel(p,0);
            RestoreLine000(p);
        }

        public static bool HasLine000Signal(LoboAdventureProgress p)
            =>p!=null&&(p.streetReels&1)!=0;

        // Old saves can contain just the anomaly or just the discovery. A mere
        // read of the timetable outside the quest used to allow declining it.
        private static void RestoreLine000(LoboAdventureProgress p)
        {
            if(p.line000Ticket||p.zdzislawDone||(p.zdzislawAnomalies&ZdzislawBusAnomaly)!=0||
               (p.zdzislawStarted&&p.busCheckCount>0))RecordStreetReel(p,0);
            if(HasLine000Signal(p))RecordZdzislawAnomaly(p,ZdzislawBusAnomaly);
        }

        public static bool ReceiveLine000(LoboAdventureProgress p,float frequency,float held,bool reduced)
        {
            if(!HasLine000Signal(p)||p.line000Ticket||p.finaleStarted||TunerLamps(frequency,held,reduced)!=3)return false;
            p.line000Ticket=true;
            return true;
        }

        public static string Line000Hint(float frequency)
        {
            if(SignalLocked(frequency))return "Nośna złapana. Poczekaj na trzy kreski i wezwij kurs.";
            if(Math.Abs(frequency-RequiredFrequency)>.65f)
                return "Na odwrocie rozkładu ktoś zapisał „98 i cztery kreski po przecinku”.";
            return frequency<RequiredFrequency?"Trzaski cichną. Dodawaj po 0,1 MHz, aż zobaczysz trzy kreski.":
                "Minęłaś sygnał. Cofaj po 0,1 MHz, aż zapalą się trzy kreski.";
        }
        public static void RecordPigeonScare(LoboAdventureProgress p)
        {
            if(p==null)return;
            if(p.pigeonScares<999)p.pigeonScares++;
        }
        public static void RecordKluskaPet(LoboAdventureProgress p)
        {
            if(p==null)return;
            if(p.kluskaPets<999)p.kluskaPets++;
        }
        public static bool RecordDumpsterRead(LoboAdventureProgress p)
        {
            if(p==null||p.dumpsterRead)return false;
            p.dumpsterRead=true;return true;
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

        public static bool SecureCarbon(LoboAdventureProgress state,int hook)
        {
            if(state==null || !state.garageUnlocked || state.garageProof || state.finaleStarted)return false;
            if(hook!=3){state.garageErrors=Math.Min(99,state.garageErrors+1);return false;}
            state.garageProof=true;
            return true;
        }

        public const int EstateList=1, EstateHalina=2, EstateReceipt=4, EstateWatchman=8, EstateScent=16;
        public const int AllEstateClues=31;

        public const string CallsTitle="Piotr ma drugą";
        public const int CallNote=1, CallShop=2, CallWatch=4, CallPlayback=8;
        public const string CallRecording="19:08. Zegarynka mówi „dziewiętnasta osiem”. Minutę później znowu to samo. Potem szept: „Panie Piotrze, do stacji. Oni mi każą tę samą minutę czytać od marca”.";
        public static bool InspectCallNote(LoboAdventureProgress p)
        {
            if(p==null||!p.estateInitialized||p.finaleStarted||(p.estateClues&EstateList)==0||p.piotrCalls!=0)return false;
            p.piotrCalls=CallNote;return true;
        }
        public static bool CanAskCalls(LoboAdventureProgress p)
            =>p!=null&&!p.finaleStarted&&(p.piotrCalls&CallNote)!=0&&p.piotrBroadcast==0;
        public static bool AskCalls(LoboAdventureProgress p,int source)
        {
            if(!CanAskCalls(p)||(source!=CallShop&&source!=CallWatch)||(p.piotrCalls&source)!=0)return false;
            p.piotrCalls|=source;return true;
        }
        // A returning player can ask the same witness in either estate district.
        // One exact line key per case state, without changing any progress.
        public static string CallsHalinaResponse(LoboAdventureProgress p)
        {
            if(p==null||p.finaleStarted)return "";
            if(p.piotrBroadcast==1)return "Puściłam sprostowanie. Z piątego już dzwonili, że szkoda, bo się przywiązali do tej drugiej.";
            if(p.piotrBroadcast==2)return "Ja nic nie wiem. Ale gdybym wiedziała, to w zaufaniu powiedziałabym pani, że nic nie wiem.";
            return CanAskCalls(p)?"Powiedział do słuchawki: „Kochana, wyciągnę cię stamtąd”. A potem słyszę trzy piknięcia. Kochana pewnie na kasie.":"";
        }
        public static string CallsHint(LoboAdventureProgress p)
        {
            if(p.piotrBroadcast!=0)return CallsOutcome(p);
            if((p.piotrCalls&CallPlayback)!=0)return "Wybierz na domofonie klatki 4, kto usłyszy nagranie.";
            if((p.piotrCalls&CallShop)==0)return "Zapytaj Bułeczkę przed kioskiem, z czego dzwonił Piotr.";
            if((p.piotrCalls&CallWatch)==0)return "Zapytaj Wieśka przy bramie o brakującą cyfrę z nagrania.";
            return "Domofon klatki 4 przy ławce Haliny. Wybierz trzy cyfry z zeznań w torbie.";
        }
        private static readonly string[] ExchangeNumbers={"007","000","013","217","404"};
        private static readonly string[] ExchangeLines={
            "Tu agent z siódmego. Piotr prosił o dyskrecję. Nadaję z balkonu, bo w kuchni nie ma zasięgu.",
            "Dyspozytornia linii 000. Piotr zostawił u nas parasol. Autobus jeszcze nie przyjechał, ale parasol już dwa razy.",
            "Schron trzynasty. Konserwy na Ikarze to tylko podsłuch. Wezwania zostawiamy przy wiacie 000.",
            "Kolejka 217. Pan Piotr jest pierwszy. Przed nim jeszcze tylko pan, który tu stał.",
            "Nie znaleziono lokatora. Mieszkanie po podziale na mikrokawalerki ma teraz numery od 404a do 404ż."
        };
        public static string DialExchange(LoboAdventureProgress p,string number)
        {
            if(p==null||p.finaleStarted||(p.piotrCalls&CallNote)==0)return "";
            int i=Array.IndexOf(ExchangeNumbers,number);
            if(i>=0){p.switchboardExtras|=1<<i;return ExchangeLines[i];}
            if(number!="926")return "Tu pralnia. Jeśli szuka pani męża, sprawdzamy tylko kieszenie.";
            const int proof=CallNote|CallShop|CallWatch;
            if((p.piotrCalls&proof)!=proof)return "Archiwum żąda dwóch świadków. "+CallsHint(p);
            p.piotrCalls|=CallPlayback;return CallRecording;
        }
        public static bool BroadcastCalls(LoboAdventureProgress p,int audience)
        {
            if(!CanAskCalls(p)||p.piotrCalls!=(CallNote|CallShop|CallWatch|CallPlayback)||
                (audience!=1&&audience!=2))return false;
            p.piotrBroadcast=audience;return true;
        }
        public static string CallsOutcome(LoboAdventureProgress p)=>p.piotrBroadcast==1?
            "Halina przez radiowęzeł: „Odwołuję romans. Piotr ma drugą, owszem. Zmianę. Ratuje panią z zegarynki”.":
            "Kopia dla Piotra. Na klatce cisza. Halina dla niepoznaki podsłuchuje przez wizjer sąsiadki.";
        public static string CallsEpilogue(LoboAdventureProgress p)=>p.piotrBroadcast==1?
            "O siódmej cały blok budzi głos Haliny. „Po sygnale będzie siódma i minutka. A teraz, skoro już wszyscy słyszą, czyj to passat?”":
            "Przy śniadaniu dzwoni zegarynka. „Pani Asiu, dziękuję za dyskrecję. A teraz proszę się położyć. Przez godzinę będę mówiła, że jest szósta”.";

        public static void InitializeEstate(LoboAdventureProgress progress,bool resumeOld)
        {
            if(progress==null)return;
            RestoreLine000(progress);
            if(progress.estateInitialized)return;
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
            if(progress.gymStage!=0)entries.Add("Masa spadkowa • "+GymNote(progress));
            if(progress.blindWatch)entries.Add("Wydział Żaluzji • Odznaka 007. Zero włamań, zero świadków, siedem wersji, kto wyniósł paprotkę.");
            if(progress.metMarek15)entries.Add(progress.cellarRelic?
                "Ikara 15 / R’lyeh. Spod kamienia do kiszenia kapusty Marek wydobył zielony relikt. Na suchym stole zostawia ślad słonej wody. Na odwrocie: CTHULHU.":
                "Ikara 15 / piwnica taty. Obejrzyj znalezisko na stole obok kamienia do kiszenia kapusty.");
            if(progress.cellarRelic)entries.Add(TideEntry(progress));
            if(progress.shelter13==1)entries.Add("Ikara 15 • "+KryptaShelfHint);
            if(progress.kryptaStarted)entries.Add("Krypta 13 • "+KryptaGoal(progress));
            if(progress.shelter13==2)entries.Add(Shelter13Reward);
            if(progress.ranchMet){
                entries.Add("Pieczęć narodu • Ranczo na wschód od parku. "+(progress.ranchVerdict==1?"Rafał odzyskał pieczęć. Piotr zostawił kopię kwitu u Michała.":progress.ranchVerdict==2?"Kapibara została prezeską. Piotr zostawił kopię kwitu u Michała.":RanchGoal(progress)));
                if(progress.ranchPrint==3)entries.Add("Kwit 217 • Dwie godziny zakupów Piotra zaksięgowano jako nadgodziny. Klusce przyznano pół parówki na ratę.");
                else if(progress.ranchVerdict!=0)entries.Add("Ministerstwo Siana • "+RanchPuzzle(progress));
                for(int pen=0;pen<4;pen++)if((progress.ranchClues&(1<<pen))!=0)entries.Add(RanchFindings[pen]);
            }
            if(progress.homeMemorySeen)entries.Add("Dom: Piotr obiecał wrócić przed końcem gotowania wody. Kluska już wtedy nie wierzyła w ten plan.");
            if(progress.parkMusicChoice!=0)entries.Add(progress.parkMusicChoice==1?"Parkowy duet Leona i Marka: pięć złotych za koncert, bis dla Kluski.":"Parkowy duet: Asia wytańczyła bis, Kluska została krytyczką muzyczną.");
            if(progress.parkScuffleState==2)entries.Add("Spór o siatkę z bułkami zakończony. Było więcej emocji niż chleba.");
            if(progress.whistlerEaten){
                entries.Add("Kluska wygłosiła wykład. Wniosek końcowy brzmiał „hau”.");
                if(progress.letterStage==0)entries.Add("Na kapeluszu został ślad starego atramentu. W torbie daj go Klusce do powąchania.");
                else if(progress.letterStage==1)entries.Add("List do Haliny. Odszukaj ją przy ławce albo na Bulwarze Ikara.");
                else entries.Add(progress.letterStage==2?"Halina przeczytała list na głos. Kluska znała ostatnie zdanie.":"Halina schowała list. Nie wszystko musi trafić do akt.");
            }
            if((progress.estateClues&EstateList)!=0)entries.Add("Lista Piotra: chleb, mleko, ogórki. Ładowarka została w domu.");
            if((progress.piotrCalls&CallNote)!=0)entries.Add("Odwrotna strona listy • 19:08 do niej. 19:09 znowu. Asi ani słowa.");
            if((progress.piotrCalls&CallShop)!=0)entries.Add("Bułeczka • pożyczyła Piotrowi telefon. Ślady mąki na 9 i 6, w tej kolejności. Środek nieczytelny.");
            if((progress.piotrCalls&CallWatch)!=0)entries.Add("Wiesiek • na nagraniu Piotr naciska 2 jako drugą cyfrę. Centrala w domofonie klatki 4.");
            if((progress.piotrCalls&CallPlayback)!=0)entries.Add(CallRecording);
            if(progress.piotrBroadcast!=0)entries.Add(CallsOutcome(progress));
            for(int i=0;i<ExchangeNumbers.Length;i++)
                if((progress.switchboardExtras&(1<<i))!=0)entries.Add("Centrala "+ExchangeNumbers[i]+" • "+ExchangeLines[i]);
            if((progress.estateClues&EstateHalina)!=0)entries.Add("Halina: 19:08, Piotr szedł od sklepu z torbą i rozmawiał przez telefon.");
            if((progress.estateClues&EstateReceipt)!=0)entries.Add("Paragon: 19:04, wyszedł bocznym przejściem. Telefon jeszcze działał.");
            if((progress.estateClues&EstateWatchman)!=0)entries.Add("Monitoring: 19:15 na nagraniu. Wiesiek przyznał, że zegar spieszy pięć minut.");
            if((progress.estateClues&EstateScent)!=0)entries.Add("Kluska rozpoznała szal Piotra; trop prowadzi do bramy stacji.");
            if(progress.estateMotherSeen)entries.Add("Teściowa: Piotruś pojawił się przy placu ok. 19:10.");
            if(progress.estateClockSeen)entries.Add("Zegar przy huśtawce: 19:10. Niezależne potwierdzenie godziny.");
            if((progress.releasedMask&1)!=0)entries.Add("Technik odzyskał godzinę. Po raz pierwszy od trzydziestu lat poszedł do domu o czasie.");
            else if(progress.courierStamped)entries.Add("Zenek podbił paragon 0000. Oddaj go Cieniowi technika na stacji.");
            else if(progress.estateSecretFound)entries.Add("Sekret osiedla: Paragon 0000 — zakup: 1 godzina czasu. Wydano: 0 minut. Odbiór w administracji.");
            if((progress.neighborhoodClues&NeighborhoodBombel)!=0)entries.Add("Bombel tłumaczy, że 0,5 to pół litra czystej. Bez przecinka daje 05. Piotr poszedł do garażu.");
            if((progress.neighborhoodClues&NeighborhoodNeighbor)!=0)entries.Add("Sąsiad: zegar na skrzynce przy garażu pokazywał 17. Druga część numeru: 17.");
            if((progress.neighborhoodClues&NeighborhoodMichal)!=0)entries.Add("Michał: zamek skrzynki ma cztery cyfry, najpierw pojemność bez przecinka, potem minuty z zegara.");
            if((progress.releasedMask&2)!=0)entries.Add("Strażnik zabrał jedyną kalkę jako dowód zaległych nadgodzin.");
            else if(progress.garageUnlocked)entries.Add(progress.garageProof?"Kalka nr 03. Urząd pobiera godzinę od każdego klienta. Kopia dla mieszkańców.":"Brama garażu otwarta. Zbadaj kalkę na stole i znajdź pusty haczyk.");
            for(int i=0;i<DiscoveryText.Length;i++)
                if((progress.neighborhoodDiscoveries&(1<<i))!=0)entries.Add(DiscoveryText[i]);
            if((progress.ikarClues&IkarNotice)!=0)entries.Add("Bulwar Ikara: zaginęła koperta z uchwałą o naprawie ławki. Ostatni wpis: 19:17.");
            if((progress.ikarClues&IkarWitness)!=0)entries.Add("Sąsiad z anteną widział papierową kopertę przy ławce; Michał kręcił się obok.");
            if((progress.ikarClues&IkarScent)!=0)entries.Add("Kluska odnalazła kopertę pod ławką. Zapach smaru i świeżego drewna.");
            if((progress.ikarClues&IkarRepair)!=0)entries.Add("Michał przyznał, że użył koperty jako prowizorycznego klina pod chwiejącą się ławkę.");
            if(progress.ikarSolved)entries.Add("Bulwar Ikara: koperta odzyskana, ławka ustabilizowana. Protokół naprawy wymaga jeszcze trzech podpisów.");
            if(progress.depositQuestStarted)entries.Add("Butelkomat: Pan Roman nie potrafi włożyć butelki. Automat nie czyta zagiętej etykiety.");
            if(progress.depositLabelFound)entries.Add("Butelkomat: Kluska odnalazła zagiętą etykietę z kodem EAN.");
            if(progress.depositHeist==1)entries.Add("Kaucjusz przejął butelkę Romana. Robot pilnuje rezerwy za automatem.");
            if(progress.depositHeist==2)entries.Add("Odzyskano butelkę. Minister skarbu zrezygnował po pierwszym odejmowaniu.");
            if(progress.depositHeist==3)entries.Add("Kaucjusz podpisał protokół. Koszty pokryje z funduszu na wymianę kółek.");
            if(progress.depositQuestDone)entries.Add("Butelkomat • "+DepositHint(progress));
            if(progress.holidayEventStarted)entries.Add("Choinka wspólnoty: brakuje przedłużacza. Bombel żąda zatwierdzenia kabla przez komisję.");
            if(progress.holidayCordFound)entries.Add("Choinka wspólnoty: Kluska znalazła przedłużacz przy paletach.");
            if(progress.holidayLightsFixed)entries.Add("Choinka świeci. Komisja zatwierdziła światło, ale wniosek o prąd nadal czeka.");
            if(progress.santaFound)entries.Add("Sekret Bulwaru Ikara: za paletami ukrywał się Święty Mikołaj. Kluska dostała prezent.");
            if(progress.parkGoblinFootprintsFound)entries.Add("Park osiedlowy: za zjeżdżalnią znaleziono ślady z trzema palcami. Nie należą do zwykłego dziecka.");
            if(progress.parkGoblinRevealed)entries.Add("Plac zabaw: mały pasażer zjeżdżalni to goblin. Twierdzi, że pilnuje piaskownicy od 300 lat.");
            if(progress.parkFoxCaught && progress.parkFoxRewardIndex>=0 && progress.parkFoxRewardIndex<ParkFoxRewards.Length)
                entries.Add("Lis z parku: złapany. Zdobycz: "+ParkFoxRewards[progress.parkFoxRewardIndex]+".");
            if((progress.parishEvidence&Till)!=0)entries.Add("Sklep • 19:51. Piotr kupił znicz i chleb. Dopisek: „Na moje nazwisko”.");
            if((progress.parishEvidence&Register)!=0)entries.Add("Kościół • 20:08. P. odebrał znicz. Księga dyżurów, nie zgonów!");
            if(progress.parishBypass)entries.Add("Kluska obsłużyła wagę. W protokole widnieje jako drugi pracownik techniczny.");
            if(progress.parishEvidence!=0)entries.Add(ParishGoal(progress));
            for(int i=0;i<CinemaNames.Length;i++)if((progress.cinemaBits&(1<<i))!=0)entries.Add(CinemaNotes[i]);
            if((progress.covenClues&1)!=0)entries.Add("Sabat / Wanda: paragon odleciał po niej.");
            if((progress.covenClues&2)!=0)entries.Add("Sabat / Bronka: zawsze odlatuje ostatnia.");
            if((progress.covenClues&4)!=0)entries.Add("Sabat / Lidka: paragon leciał przed Bronką.");
            if(progress.covenVerdict!=0)entries.Add(CovenResult(progress));
            if(progress.cinemaShown)entries.Add("Kino pod blokiem • pierwszy tramwaj na Księżyc. Kontrolerzy wrócili autostopem.");
            if((progress.cinemaCuts&1)!=0)entries.Add("Klatka 217 • Piotr nie zgubił dwóch godzin. Ktoś je skasował. Sprawdź numer na pokwitowaniu.");
            if((progress.cinemaCuts&2)!=0)entries.Add("Odwołanie ustne • Kluska zjadła wezwanie. W aktach zostały tylko ślady uzębienia i adnotacja „wpłynęło”." );
            if(progress.parkDrainFound)entries.Add("Sekret parku: czerwony balonik, oczy w studzience i szept 02:17. Kluska nie ufa kanalizacji.");
            if(progress.parkKrasnalFound)entries.Add("Easter egg Wrocław: odnaleziono krasnala Biletusa, miejskiego inspektora ławek.");
            if((progress.extraDwarvesMask&DwarfParagonek)!=0)entries.Add("Krasnal Paragonek (przy Biedronce): nie rusza się bez faktury VAT i pieczątki.");
            if((progress.extraDwarvesMask&DwarfWiertarus)!=0)entries.Add("Krasnal Wiertaruś (przy klatce 4): świętuje wiercenie punktualnie o 06:01.");
            if((progress.extraDwarvesMask&DwarfZaginionek)!=0)entries.Add("Krasnal Zaginionek (przy przystanku): podpowiedział, że Piotr poszedł odebrać niespodziankę na rocznicę.");
            if(progress.grazynaStarted&&!progress.grazynaDone)entries.Add("Grażyna spod Biedronki: zgubiła złotówkę do wózka. Kluska może ją wywęszyć przy wózkach.");
            if(progress.grazynaDone)entries.Add("Paragon VIP od Grażyny: Piotr zostawił na wózku dopisek „Kupuję Asi rocznicową niespodziankę — tylko nie daj się wciągnąć w kolejkę!”.");
            if(progress.zdzislawStarted&&!progress.zdzislawDone)entries.Add("Zdzisław • "+LoboAdventureMapRules.CaseStep(progress,"case-anomaly").Hint);
            if(progress.line000Ticket)entries.Add("Bilet 000 • 02:17. W torbie znajdziesz na odwrocie archiwum Bulwaru Ikara.");
            else if(HasLine000Signal(progress)&&!progress.finaleStarted)entries.Add("Linia 000 • W torbie jest zapis sygnału z wiaty. Poszukaj 98,4 MHz.");
            if(progress.zdzislawDone)entries.Add("Mapa żył wodnych i spisków: o 19:16 ze studzienki było słychać pasmo 98,4 MHz — ten sam sygnał wabił Piotra w stronę Martwej Anteny.");
            if(progress.damianStarted&&!progress.damianDone)entries.Add("Barista Damian: Piotr zostawił kartę stałego klienta (9/10 pieczątek). Brakująca pieczątka leży przy kiosku w parku.");
            if(progress.damianDone)entries.Add("Złota Karta Kawowa +100% Ironii: Piotr zamawiał „espresso z nadzieją na punktualność” i pytał, gdzie jest Urząd Rzeczy Zaginionych.");
            if(progress.dumpsterRead)entries.Add("Segregacja osiedlowa: żółty na obietnice, niebieski na wnioski, zielony na wolny czas, czarny na „zaraz wracam”.");
            if(progress.intercomBuzzMask!=0)entries.Add("Domofon klatki 4: sprawdzono "+CountBits(progress.intercomBuzzMask)+"/5 mieszkań. Tajemniczy głos z nr 217 wspomniał o 02:17.");
            if(progress.kluskaPets>0)entries.Add("Kluska pogłaskana "+progress.kluskaPets+"×. Morale śledztwa wzrosło o "+Math.Min(100,progress.kluskaPets*15)+"%.");
            if(progress.parkFountainReported)entries.Add("Fontanna w parku: zgłoszenie przyjęte. Numer sprawy 000/bezterminowo.");
            if(progress.tomaszQuestDone)entries.Add("Tomasz C. odzyskał zgubiony pistolet. Kluska zamknęła trop przy ławce.");
            else if(progress.tomaszQuestStarted)entries.Add("Tomasz C. zgubił pistolet. Kluska może wywęszyć go przy ławce.");
            if(progress.breadLeadStage>=1)entries.Add("Komisja Bułkowa: sprzedawczyni widziała skierowanie do kolejki reklamacyjnej. Zbadaj torbę przed kioskiem z Kluską.");
            if(progress.breadLeadStage>=2)entries.Add("Kluska rozpoznała torbę Piotra. Na kwicie: R-60, stanowisko 217, odbiór godziny. Zapytaj Wieśka, co znaczy numer.");
            if(progress.breadLeadStage>=3)entries.Add("Komisja Bułkowa: Wiesiek potwierdził kolejkę 217. Piotr nie uciekł z zakupami — trop prowadzi przez stację do urzędu.");
            if(progress.estateSolved)entries.Add("Kolejność ustalona. Brama do stacji jest otwarta.");
            if(progress.fuseCollected)entries.Add("Stacja: zabezpieczono bezpiecznik.");
            if(progress.maintenanceLogCollected)entries.Add("Dziennik konserwatora: częstotliwość kontrolna 98,4 MHz, sygnał 02:17.");
            if(progress.cassetteCollected)entries.Add("Kaseta: trzy krótkie impulsy na końcu nagrania.");
            if(progress.radioTuned)entries.Add("Nadajnik zsynchronizowany.");
            if(progress.completed)entries.Add("Akta stacji wskazują Urząd Rzeczy Zaginionych.");
            if((progress.finaleClues&FinaleReceipt)!=0)entries.Add("Kwit Piotra: numer kolejki 217, niewydana godzina.");
            if((progress.finaleClues&FinaleRule)!=0)entries.Add("Instrukcja urzędu: formularz R-60 dotyczy odzyskania jednej godziny.");
            if((progress.finaleClues&FinaleScent)!=0)entries.Add("Kluska rozpoznała szalik Piotra. Właściciel czeka za bramką poczekalni.");
            if(progress.finaleGateOpened)entries.Add("Terminal: numer i formularz zgodne, bramka zwolniona.");
            for(int i=0;i<StreetReels.Length;i++)
                if((progress.streetReels&(1<<i))!=0)entries.Add(StreetReels[i]);
            if(progress.jarekStage>0){
                entries.Add(JarekTitle+" • "+JarekHint(progress));
                for(int point=0;point<3;point++)if((progress.jarekSignals&(1<<point))!=0)entries.Add(JarekNotes[point]);
                if(CanHearJarekGarage(progress))entries.Add("Jarek / Dekoder: "+JarekGarageLead);
            }
            if(progress.tramBellStage==1)entries.Add("Ostatni kurs • Ada słyszała tramwaj w parku. Zapytaj Mirka ze słuchawkami, co nagrał na spacerze.");
            if(progress.tramBellStage==2)entries.Add("Ostatni kurs • Dwa dzwonki i szczeknięcie. Poproś Irenę w parku, żeby rozpoznała sygnał.");
            if(progress.tramBellStage==3)entries.Add("Ostatni kurs • Piotr przykręcił dzwonek do balkonika pana Jurka. Przy wschodniej alejce od strony garaży wypadł kluczyk do zegara.");
            if(progress.jarStage==1)entries.Add("Cisza w słoiku. Oddaj ją do skrzynki pod numerem 7C w piwnicy, obok wejścia.");
            if(progress.jarStage==2)entries.Add("Cisza doręczona. Mieszkańcy 7C po raz pierwszy usłyszeli własne myśli.");
            if(progress.parcelChoice==1)entries.Add("Paczka Zenka oddana lokatorom. Do zwrotu potrzebny jest sprawny zegar w garażu. Kluczyka szukaj na wschodniej alejce parku.");
            if(progress.parcelChoice==2)entries.Add("Bon wykorzystany na prywatną drzemkę. Wspólny zwrot minut przepadł.");
            if(progress.clockRunning)entries.Add("Zegar działa. Prawdziwy czas przejścia Piotra to 19:10.");
            else if(progress.foundWinder)entries.Add("Kluczyk z parku pasuje do zegara w garażu. Sprawdź nagranie u Wieśka.");
            if(progress.finaleEnding==3)entries.Add("Finał: mieszkańcy odzyskali czas. Urząd stracił prawo do potrąceń.");
            if(progress.finaleEnding==1)entries.Add("Finał: Piotr wrócił do domu, raport i kopia akt trafiły do mieszkańców.");
            if(progress.finaleEnding==2)entries.Add("Finał: Piotr wrócił do domu, akta zachowano w prywatnym archiwum rodziny.");
            return entries.ToArray();
        }

        private static int CountBits(int mask){int n=0;for(uint bits=unchecked((uint)mask);bits!=0;bits>>=1)n+=(int)(bits&1);return n;}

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

        public static bool SignalLocked(float frequency)
            =>!float.IsNaN(frequency)&&!float.IsInfinity(frequency)&&Math.Abs(frequency-RequiredFrequency)<=FrequencyTolerance;

        // Pure visual confirmation. Never delay the actual puzzle for an effect.
        public static int TunerLamps(float frequency,float elapsed,bool reduced)
            =>!SignalLocked(frequency)?0:reduced||elapsed>=.46f?3:elapsed>=.23f?2:1;

        public static bool TuneRadio(LoboAdventureProgress progress, float frequency)
        {
            if (!CanTuneRadio(progress) || !SignalLocked(frequency)) return false;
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

        public const int FinaleReceipt=1,FinaleRule=2,FinaleScent=4,FinaleAll=7;
        public const float FinaleSpawnZ=28.7f,FinaleMinZ=27.8f,FinaleMaxZ=44.6f;
        public static bool CampaignFinished(LoboAdventureProgress progress)=>progress!=null&&progress.finaleEnding!=0;
        public static bool CanEnterFinale(LoboAdventureProgress progress)
            =>progress!=null&&progress.completed&&!progress.finaleStarted&&!CampaignFinished(progress);
        public static string FinaleTravelHint(LoboAdventureProgress progress)
        {
            if(!CanEnterFinale(progress))return "";
            if(CanRefundTime(progress))return "Wspólny zwrot czasu jest gotowy. Po wejściu do urzędu nie wrócisz już na osiedle.";
            if(progress.parcelChoice==2)return "Wybrałaś prywatny bon na drzemkę. Wspólny zwrot jest niedostępny. Możesz jeszcze dokończyć inne sprawy na osiedlu.";
            if(progress.parcelChoice==1)return "Paczka Zenka już czeka. Napraw zegar u Michała, jeśli chcesz odzyskać czas mieszkańców. Po wejściu do urzędu nie wrócisz na osiedle.";
            return "Jeśli chcesz odzyskać czas mieszkańców, oddaj paczkę Zenka lokatorom i napraw zegar u Michała. Po wejściu do urzędu nie wrócisz na osiedle.";
        }
        public static bool StartFinale(LoboAdventureProgress progress)
        {
            if(!CanEnterFinale(progress))return false;
            // Do not carry outstanding commands or an undelivered parish key into
            // the new map; completed evidence and optional outcomes stay intact.
            RecallDog(progress);progress.dogCarrying=false;
            progress.atlasGuide="";progress.finaleStarted=true;progress.playerX=0;progress.playerY=0;progress.playerZ=FinaleSpawnZ;progress.playerYaw=0;return true;
        }
        public static bool RecordFinaleClue(LoboAdventureProgress progress,int clue)
        {
            if(progress==null||!progress.finaleStarted||CampaignFinished(progress)||(clue!=FinaleReceipt&&clue!=FinaleRule&&clue!=FinaleScent)||(progress.finaleClues&clue)!=0)return false;
            progress.finaleClues|=clue;return true;
        }
        public static bool OpenFinaleGate(LoboAdventureProgress progress,int choice)
        {
            if(progress==null||!progress.finaleStarted||progress.finaleGateOpened||(progress.finaleClues&FinaleAll)!=FinaleAll)return false;
            if(choice!=0){progress.finaleMistakes++;return false;}
            progress.finaleGateOpened=true;return true;
        }
        public static bool ReturnSilence(LoboAdventureProgress p,int step)
        {
            if(p==null||!p.estateInitialized||p.finaleStarted||step<1||step>2||p.jarStage!=step-1||(step==2&&!p.parishDoor))return false;
            p.jarStage=step;return true;
        }
        public static bool ClaimParcel(LoboAdventureProgress p,int choice)
        {
            if(p==null||!p.estateInitialized||p.finaleStarted||p.parcelChoice!=0||(choice!=1&&choice!=2))return false;
            p.parcelChoice=choice;return true;
        }
        public static bool WindClock(LoboAdventureProgress p,int minute)
        {
            if(p==null||!p.estateInitialized||!p.garageUnlocked||p.finaleStarted||p.clockRunning||!p.foundWinder||
                (p.estateClues&EstateWatchman)==0||minute!=10)return false;
            p.clockRunning=true;return true;
        }
        public static bool CanRefundTime(LoboAdventureProgress p)=>p!=null&&p.clockRunning&&p.parcelChoice==1;
        public static bool FinishFinale(LoboAdventureProgress progress,int ending)
        {
            if(progress==null||!progress.finaleStarted||!progress.finaleGateOpened||CampaignFinished(progress)||(ending!=1&&ending!=2&&!(ending==3&&CanRefundTime(progress))))return false;
            progress.finaleEnding=ending;return true;
        }
        public static string FinaleObjective(LoboAdventureProgress progress)
        {
            if(progress==null||!progress.finaleStarted)return "";
            if(CampaignFinished(progress))return "Piotr odnaleziony. Sprawa zamknięta.";
            if((progress.finaleClues&FinaleReceipt)==0)return "Zabezpiecz kwit Piotra na stanowisku obsługi.";
            if((progress.finaleClues&FinaleRule)==0)return "Zapytaj urzędniczkę o procedurę odzyskania czasu.";
            if((progress.finaleClues&FinaleScent)==0)return "Przyprowadź Kluskę do pozostawionego szalika.";
            if(!progress.finaleGateOpened)return "Podejdź do terminala i połącz trzy poszlaki.";
            return "Wejdź do poczekalni i porozmawiaj z Piotrem.";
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
            if(progress.finaleStarted)return FinaleObjective(progress);
            if (progress.completed) return "Stacja: sprawa zamknięta. Dokończ sprawy osiedla lub wybierz URZĄD.";
            string estate=EstateObjective(progress);if(!string.IsNullOrEmpty(estate))return estate;
            if (!progress.entryOpened) return "Otwórz drzwi stacji i wejdź do środka z Kluską.";
            if (!progress.fuseCollected) return "Znajdź bezpiecznik w pomieszczeniu ochrony.";
            if (!progress.powerRestored) return "Włóż bezpiecznik do rozdzielni i przywróć zasilanie.";
            if (!progress.maintenanceLogCollected) return "Odszukaj dziennik konserwatora.";
            if (!progress.cassetteCollected) return "Znajdź kasetę z ostatnim nagraniem.";
            if (!progress.radioTuned) return "Uruchom radio i ustaw częstotliwość z akt.";
            if (!CombatCleared(progress)) return "Otwórz torbę przy Cieniach lub odeprzyj ich ataki.";
            if (!progress.archiveOpened) return "Otwórz archiwum po odebraniu sygnału.";
            return "Zabezpiecz dokument z archiwum.";
        }
    }
}