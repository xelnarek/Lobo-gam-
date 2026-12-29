using System;

namespace Lobo.UnityRuntime
{
    // Atlas coordinates are the actual estate-root metres, NOT latitude/longitude
    // or an invented grid of individual secrets. Only public district entrances
    // are possible waypoints; the map never writes to the case/save state.
    public static class LoboAdventureMapRules
    {
        public readonly struct Place
        {
            public readonly string Id, Name, Details;
            public readonly float X,Z;
            public Place(string id,string name,string details,float x,float z)
            {Id=id;Name=name;Details=details;X=x;Z=z;}
        }
        private static readonly Place[] Estate={
            new Place("station","Stacja","Plac przed stacją",0,-14),
            new Place("estate","Osiedle · klatka 4","Sklep, ławki i garaż",0,-30),
            new Place("ikar","Bulwar Ikara","Drugie podwórze",0,-54),
            new Place("park","Park","Główna aleja",0,-89),
            new Place("ranch","Ranczo Rafała","Droga szutrowa",33,-92),
            new Place("shop","Gądów · sklep","Plac św. Judy",-3,-118),
            new Place("church","Kościół","Aleja przed wejściem",3,-132),
            new Place("cemetery","Cmentarz","Aleja przy murze",-10,-131),
            new Place("cellar","Klatka 7C","Plac przed budynkiem",-9,-146.5f),
            new Place("cinema","Kino pod blokiem","Widownia",8,-154),
            new Place("ikara15","Ikara 15","Piwnice • zejście z podestu",30,-49.8f),
            new Place("krypta","Teren techniczny Gądów","Przejście za kinem",17.1f,-159)
        };
        private static readonly Place[] Office={
            new Place("office","Urząd","Sala obsługi",0,33),
            new Place("waiting","Poczekalnia","Druga sala",0,42)
        };
        public static Place[] Places(bool finale) => (Place[])(finale?Office:Estate).Clone();
        public static bool Available(LoboAdventureProgress p,string id)
        {
            if(p==null)return false;
            foreach(var place in p.finaleStarted?Office:Estate)if(place.Id==id)
                return id!="station"||p.estateSolved||!p.estateInitialized;
            return false;
        }
        public static bool Selectable(LoboAdventureProgress p,string id)
            =>Available(p,id)&&(id!="waiting"||p.finaleGateOpened);
        // Stable save keys, independent of translated titles or the order of the cards.
        // Recompute from evidence so a second copy of quest progress never goes stale.
        public static bool IsCase(string id)=>id!=null&&id.StartsWith("case-",StringComparison.Ordinal);
        public static System.Collections.Generic.IEnumerable<string> OpenCases(LoboAdventureProgress p)
        {
            foreach(var id in LoboAdventureRules.SideCaseIds())if(CaseStep(p,id).District!=null)yield return id;
        }
        public static (string Title,string District,string Hint) CaseStep(LoboAdventureProgress p,string id)
        {
            if(p==null||p.finaleStarted||!p.estateInitialized)return default;
            switch(id){
                case "case-calls" when LoboAdventureRules.CanAskCalls(p):
                    return (LoboAdventureRules.CallsTitle,"estate",LoboAdventureRules.CallsHint(p));
                case "case-bread" when p.breadLeadStage==1||p.breadLeadStage==2:
                    return ("Komisja Bułkowa","estate",p.breadLeadStage==1?
                        "Z Kluską sprawdź torbę pod kioskiem.":"Pokaż Wieśkowi kwit R-60.");
                case "case-garage" when (p.neighborhoodClues!=0||p.garageUnlocked)&&!p.garageProof:
                    return ("Garaż Michała","ikar",p.garageUnlocked?"Zabezpiecz kalkę w garażu.":"Porozmawiaj z Bomblem, sąsiadem i Michałem o szyfrze skrzynki.");
                case "case-paragon" when (p.estateSecretFound||p.courierStamped)&&(p.defeatedMask&1)==0&&(p.releasedMask&1)==0:
                    return !p.courierStamped?("Zwrot godziny","ikar","Zanieś paragon 0000 kurierowi Zenkowi na Bulwarze."):
                        p.estateSolved?("Zwrot godziny","station","Z potwierdzonym kwitem odszukaj Cień technika."):
                        ("Zwrot godziny","estate","Kwitu już nie trzeba podbijać. Najpierw otwórz drogę do stacji.");
                case "case-line000" when LoboAdventureRules.HasLine000Signal(p)&&!p.line000Ticket:
                    return ("Linia 000","ikar","Dostrój sygnał w wiacie lub z torby i odbierz bilet.");
                case "case-7b" when p.ikarClues!=0&&!p.ikarSolved:
                    return ("Uchwała 7B","ikar",
                        (p.ikarClues&LoboAdventureRules.IkarNotice)==0?"Sprawdź protokół na tablicy.":
                        (p.ikarClues&LoboAdventureRules.IkarWitness)==0?"Zapytaj Tadeusza o kopertę.":
                        (p.ikarClues&LoboAdventureRules.IkarScent)==0?"Daj Klusce powąchać kopertę. Sprawdź ławkę.":
                        (p.ikarClues&LoboAdventureRules.IkarRepair)==0?"Zapytaj Michała o naprawę ławki.":"Wróć do protokołu i połącz dowody.");
                case "case-letter" when p.whistlerEaten&&(p.letterStage==0||p.letterStage==1):
                    return p.letterStage==0?("List do Haliny","ikar","Z Kluską idź za zapachem atramentu."):
                        ("List do Haliny","estate","Zanieś kopertę Halinie. Spotkasz ją też na bulwarze.");
                case "case-krypta" when p.kryptaStarted&&p.kryptaEnding==0:
                    return ("Krypta 13",(p.kryptaWitnesses&1)==0?"ikar":(p.kryptaWitnesses&2)==0?"park":(p.kryptaWitnesses&4)==0?"church":"krypta",LoboAdventureRules.KryptaGoal(p));
                case "case-tide" when p.tideEnding==0&&(p.metMarek15||p.cellarRelic):
                    return ("Relikt spod piętnastki","ikara15",BasementTask(p));
                case "case-deposit" when p.depositQuestStarted&&!p.depositQuestDone:
                    return ("Butelkomat","ikar",LoboAdventureRules.DepositHint(p));
                case "case-lights" when p.holidayEventStarted&&!p.holidayLightsFixed:
                    return ("Choinka","ikar",p.holidayCordFound?"Wróć do skrzynki przy choince.":"Z Kluską poszukaj przewodu przy paletach.");
                case "case-coin" when p.grazynaStarted&&!p.grazynaDone:
                    return ("Złotówka Grażyny","ikar",p.grazynaCoinFound?"Odnieś monetę Grażynie.":"Z Kluską sprawdź wózki sklepowe.");
                case "case-anomaly" when p.zdzislawStarted&&!p.zdzislawDone:
                    return ("Mapa Zdzisława","ikar",(p.zdzislawAnomalies&LoboAdventureRules.ZdzislawBusAnomaly)==0?
                        "Sprawdź rozkład na przystanku.":(p.zdzislawAnomalies&LoboAdventureRules.ZdzislawManholeAnomaly)==0?
                        "Zbadaj parującą studzienkę.":"Wróć do Zdzisława z pomiarami.");
                case "case-stamp" when p.damianStarted&&!p.damianDone:
                    return ("Kawa Damiana","park",p.damianStampFound?"Wróć do wózka Damiana.":"Poszukaj pieczątki obok kiosku w parku.");
                case "case-gym" when p.gymStage==LoboAdventureRules.GymSearch||p.gymStage==LoboAdventureRules.GymReturn:
                    return ("Masa spadkowa","park",LoboAdventureRules.GymNote(p));
                case "case-tomasz" when p.tomaszQuestStarted&&!p.tomaszQuestDone:
                    return ("Zguba Tomasza","park","Poproś Kluskę o pomoc przy ławce.");
                case "case-goblin" when p.parkGoblinFootprintsFound&&!p.parkGoblinRevealed:
                    return ("Trzy palce","park","Przyjrzyj się pasażerowi zjeżdżalni.");
                case "case-jarek" when p.jarekStage==1||p.jarekStage==2:
                    return (LoboAdventureRules.JarekTitle,p.jarekStage==2||(p.jarekSignals&1)==0||(p.jarekSignals&7)==7?"ikar":"park",LoboAdventureRules.JarekHint(p));
                case "case-tram" when p.tramBellStage==1||p.tramBellStage==2:
                    return ("Ostatni kurs","park",p.tramBellStage==1?"Poproś Mirka o nagranie.":"Zapytaj Irenę o dwa dzwonki.");
                case "case-ranch" when p.ranchMet&&p.ranchVerdict==0:
                    return ("Pieczęć narodu","ranch",LoboAdventureRules.RanchGoal(p));
                case "case-parish" when p.parishDecision==0&&(p.parishEvidence!=0||p.parishDoor||p.dogFetch||p.dogCarrying):
                    return ("Nocny dyżur",p.dogFetch||p.dogCarrying?"cemetery":ObjectiveDistrict(p,false,true),
                        p.dogFetch||p.dogCarrying?LoboAdventureRules.DogActivity(p):LoboAdventureRules.ParishGoal(p));
                case "case-coven" when p.covenClues!=0&&p.covenVerdict==0:
                    return ("Sabat","cemetery",p.covenClues==7?"Porównaj zeznania i zagłosuj przy kotle.":
                        (p.covenClues&1)==0?"Wysłuchaj Wandy.":(p.covenClues&2)==0?"Wysłuchaj Bronki.":"Wysłuchaj Lidki.");
                case "case-cinema" when (p.cinemaStarted||p.cinemaBits!=0||p.cinemaShown)&&(p.cinemaCuts&3)!=3:
                    return ("Kino pod blokiem",(p.cinemaBits&1)==0?"shop":(p.cinemaBits&2)==0?"church":
                        (p.cinemaBits&4)==0?"cellar":"cinema",LoboAdventureRules.CinemaHint(p));
                case "case-jar" when p.jarStage==1:
                    return ("Cisza w słoiku","cellar","Oddaj ciszę przy wejściu do klatki 7C.");
                case "case-clock" when p.foundWinder&&!p.clockRunning:
                    return ("Zegar potrąceń","ikar",p.garageUnlocked?"Nakręć zegar w garażu Michała.":"Otwórz garaż Michała.");
                case "case-parcel" when p.clockRunning&&p.parcelChoice==0:
                    return ("Paczka Zenka","ikar","Sprawdź szafkę Zenka przy garażach.");
                default:return default;
            }
        }
        public const string TrackObjective="objective";
        public static string ValidGuide(LoboAdventureProgress p,string id)
            => p!=null&&(id==TrackObjective||Selectable(p,id)||(IsCase(id)&&CaseStep(p,id).District!=null))?id:"";
        public static bool Find(LoboAdventureProgress p,string id,out Place result)
        {
            if(p!=null)foreach(var place in p.finaleStarted?Office:Estate)
                if(place.Id==id&&Selectable(p,id)){result=id=="krypta"&&p.kryptaOpen?new Place(place.Id,place.Name,place.Details,27.5f,-159):place;return true;}
            result=default;return false;
        }
        private static readonly string[] ValveHints={
            "Odczytaj numery i ustaw zawory • 0/3","Odczytaj numery i ustaw zawory • 1/3","Odczytaj numery i ustaw zawory • 2/3"
        };
        public static string BasementTask(LoboAdventureProgress p)
        {
            if(p.tideEnding==2)return "Zadzwoń domofonem na podeście lub wróć na podwórze.";
            if(p.tideEnding==1)return "Pieczęć trzyma. Wyjdź po schodach na Bulwar Ikara.";
            if(!p.metMarek15)return "Znajdź tatę wśród komórek i zapytaj, czego szuka.";
            if(!p.cellarRelic)return "Obejrzyj znalezisko obok kamienia do kiszenia kapusty.";
            if(!p.tideInscription)return "Sprawdź spód kamienia do kapusty.";
            return p.tideValves<3?ValveHints[Math.Max(0,p.tideValves)]:"Wróć do Marka i zdecyduj o losie reliktu.";
        }
        public static string ObjectiveDistrict(LoboAdventureProgress p,bool inRanch,bool inParish,bool inBasement=false)
        {
            if(p==null)return null;
            if(p.finaleStarted)return LoboAdventureRules.CampaignFinished(p)?null:p.finaleGateOpened?"waiting":"office";
            if(inBasement)return p.tideEnding==0?"ikara15":"ikar";
            if(inRanch)return p.ranchVerdict!=0&&p.ranchPrint==3?"park":"ranch";
            if(inParish&&p.parishDecision==0){
                if(p.parishOpen)return "cellar";
                if((p.parishEvidence&LoboAdventureRules.Till)==0)return "shop";
                if((p.parishEvidence&LoboAdventureRules.Register)==0)return "church";
                if((p.parishEvidence&LoboAdventureRules.BrassKey)==0)return "cemetery";
                return "cellar";
            }
            if(p.estateInitialized&&!p.estateSolved)return "estate";
            return p.completed?null:"station";
        }
        // A district-to-district bearing should point at the actual openings first,
        // never straight through the three separating walls. It is not a NavMesh
        // path or an automatic movement order; local obstacles remain up to the player.
        public static (float X,float Z,string Via) NextPassage(float x,float z,Place destination,bool office)
        {
            return Passage(x,z,destination.X,destination.Z,office,destination.Id=="ikara15",destination.Id=="ranch");
        }
        // Use the physical position for moving targets (Joanna and scent sources).
        public static (float X,float Z,string Via) DogPassage(float x,float z,float tx,float tz,bool office)
            => Passage(x,z,tx,tz,office,LoboAdventureRules.InIkar15(tx,tz),LoboAdventureRules.InRanch(tx,tz));
        private static (float X,float Z,string Via) Passage(float x,float z,float tx,float tz,bool office,bool toBasement,bool toRanch)
        {
            if(office){
                if((z<39)!=(tz<39))return (0,Math.Abs(x)>1?(z<39?37.6f:40.4f):(z<39?40.4f:37.6f),"bramkę urzędu");
                return (tx,tz,"");
            }
            // The two eastern branches overlap in X but have no connecting path.
            bool basement=LoboAdventureRules.InIkar15(x,z),ranch=LoboAdventureRules.InRanch(x,z);
            bool bunker=LoboAdventureRules.InKrypta(x,z),toBunker=LoboAdventureRules.InKrypta(tx,tz);
            if(bunker&&!toBunker)return (Math.Abs(z+159)>.85f?21f:17.2f,-159,"wyjście techniczne");
            if(toBunker&&!bunker&&z< -112.35f)return (Math.Abs(z+159)>.85f?17.2f:21f,-159,"wejście techniczne");
            if(basement&&!toBasement)
                return (Math.Abs(z+49.8f)>.75f?28.6f:17.3f,-49.8f,"schody Ikara 15");
            if(ranch&&!toRanch)
                return (Math.Abs(z+92)>1.3f?20.5f:17.5f,-92,"bramę rancza");
            if(z< -112.35f&&tz>= -112.35f)return (6,Math.Abs(x-6)>1.3f?-114:-110.7f,"furtkę za parkiem");
            if((z< -37.4f)!=(tz< -37.4f))return (0,Math.Abs(x)>1?(z< -37.4f?-39:-35.8f):(z< -37.4f?-35.8f:-39),"przejście za klatką");
            if((z< -112.35f)!=(tz< -112.35f))return (6,Math.Abs(x-6)>1.3f?(z< -112.35f?-114:-110.7f):(z< -112.35f?-110.7f:-114),"furtkę za parkiem");
            if(toBasement&&!basement)
                return (Math.Abs(z+49.8f)>.78f?17.2f:21,-49.8f,"wejście Ikara 15");
            if(toRanch&&!ranch)return (Math.Abs(z+92)>1.3f?17.5f:20.5f,-92,"bramę rancza");
            return (tx,tz,"");
        }
        public static float Distance(float x,float z,float tx,float tz)
            => (float)Math.Sqrt((tx-x)*(tx-x)+(tz-z)*(tz-z));
        public static string Bearing(float x,float z,float tx,float tz,float yaw,float arrival=4)
        {
            if(Distance(x,z,tx,tz)<arrival)return "na miejscu";
            double angle=((Math.Atan2(tx-x,tz-z)*180/Math.PI-yaw)%360+360)%360;
            if(angle<22.5||angle>=337.5)return "prosto";
            if(angle<67.5)return "lekko w prawo";
            if(angle<112.5)return "w prawo";
            if(angle<157.5)return "w prawo i za tobą";
            if(angle<202.5)return "za tobą";
            if(angle<247.5)return "w lewo i za tobą";
            if(angle<292.5)return "w lewo";
            return "lekko w lewo";
        }
        // Fit using one metre scale for both axes, including landscape rotation.
        public static (float X,float Y,float Scale) Project(float x,float z,float width,float height,bool office,bool rotate)
        {
            float minX=office?-8:-20,maxX=office?8:50,minZ=office?26:-167,maxZ=office?47:10;
            float spanX=maxX-minX,spanZ=maxZ-minZ;
            float horizontal=rotate?spanZ:spanX,vertical=rotate?spanX:spanZ;
            float scale=Math.Min(Math.Max(1,width-20)/horizontal,Math.Max(1,height-20)/vertical);
            float u=rotate?z-minZ:x-minX,v=rotate?x-minX:maxZ-z;
            return ((width-horizontal*scale)/2+u*scale,(height-vertical*scale)/2+v*scale,scale);
        }
    }
}
