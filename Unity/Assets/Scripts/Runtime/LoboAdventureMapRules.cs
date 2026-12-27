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
            new Place("ikara15","Ikara 15","Piwnice • zejście z podestu",30,-49.8f)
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
        public const string TrackObjective="objective";
        public static string ValidGuide(LoboAdventureProgress p,string id)
            => p!=null&&(id==TrackObjective||Selectable(p,id))?id:"";
        public static bool Find(LoboAdventureProgress p,string id,out Place result)
        {
            if(p!=null)foreach(var place in p.finaleStarted?Office:Estate)
                if(place.Id==id&&Selectable(p,id)){result=place;return true;}
            result=default;return false;
        }
        public static string BasementTask(LoboAdventureProgress p)
        {
            if(p.tideEnding==2)return "Zadzwoń domofonem na podeście lub wróć na podwórze.";
            if(p.tideEnding==1)return "Pieczęć trzyma. Wyjdź po schodach na Bulwar Ikara.";
            if(!p.metMarek15)return "Znajdź tatę wśród komórek i zapytaj, czego szuka.";
            if(!p.cellarRelic)return "Obejrzyj znalezisko obok kamienia do kiszenia kapusty.";
            if(!p.tideInscription)return "Sprawdź spód kamienia do kapusty.";
            return p.tideValves<3?"Odczytaj numery i ustaw zawory • "+p.tideValves+"/3":"Wróć do Marka i zdecyduj o losie reliktu.";
        }
        public static string ObjectiveDistrict(LoboAdventureProgress p,bool inRanch,bool inParish,bool inBasement=false)
        {
            if(p==null)return null;
            if(p.finaleStarted)return LoboAdventureRules.CampaignFinished(p)?null:p.finaleGateOpened?"waiting":"office";
            if(inBasement)return p.tideEnding==0?"ikara15":"ikar";
            if(inRanch)return p.ranchVerdict!=0?"park":"ranch";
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
