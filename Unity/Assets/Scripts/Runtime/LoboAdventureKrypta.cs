using UnityEngine;
using System.Collections.Generic;

namespace Lobo.UnityRuntime
{
    // Independent investigation. All persistent state belongs to LoboAdventureProgress.
    public sealed partial class LoboUnityShell
    {
        private GameObject _kryptaDoor,_kryptaPublicReward,_kryptaQuietReward,_kryptaBench;
        private readonly GameObject[] _kryptaRelayLights=new GameObject[3];
        private Transform _kryptaFilmSet,_kryptaFilmDial;
        private AdventureModelMotion _kryptaFilmAsia,_kryptaFilmDog;
        private int _kryptaFilmKind;
        private static readonly string[] KryptaIntroLines={
            "Kluska, patrz. Wezwanie z osiemdziesiątego piątego. Termin stawiennictwa: wczoraj.",
            "Schron trzynaście. Przewidywany czas zebrania: pięć minut. Opóźnienie wynosi czterdzieści lat.",
            "Trzy podpisy, trzy adresy. Idziemy, zanim doliczą nam odsetki od spaceru."
        };
        private static readonly string[] KryptaExchangeLines={
            "Zgłoszenie dotyczy jednej ławki. Archiwum zajmuje trzy szafy. Polska w pigułce.",
            "Obwód drugi, pierwszy, trzeci. Bez tej kolejności telefon dzwoni wyłącznie do samego siebie.",
            "Kluska, nie dotykaj kabli. Ostatnio włączyłaś szczekaniem rozmowę międzymiastową."
        };
        private static readonly string[] KryptaIntroSpeakers={"ASIA","GŁOS Z CENTRALI","ASIA"};
        private static readonly float[] KryptaIntroTimes={0,6.6f,13.8f,20.2f};
        private static readonly float[] KryptaExchangeTimes={0,6.5f,13.7f,20.3f};
        private string[] KryptaSceneLines=>_kryptaFilmKind==0?KryptaIntroLines:KryptaExchangeLines;
        private float[] KryptaSceneTimes=>_kryptaFilmKind==0?KryptaIntroTimes:KryptaExchangeTimes;
        private static readonly string[] KryptaWitnessLines={
            "Pierwszy podpis jest mój. Numer sprawy trzydzieści. Od lat patrzę, czy ławka się ruszyła.",
            "W teczce jest drugi fragment. Jednostka miary: centymetr. Nie metr, bo zabrakło budżetu.",
            "Trzeci fragment mam od dawna. Wejście za kinem, przy wschodnim murze. Hasło: trzydzieści centymetrów."
        };
        private static readonly string[] KryptaWitnessNames={"Leokadia • świadek 01","Witek • świadek 02","Edmund • świadek 03"};
        private const string KryptaCouncilLine="Czterdzieści lat analizowaliśmy przesunięcie ławki. Wynik obliczeń: trzydzieści centymetrów.";
        private static readonly string[] KryptaChoices={
            "Daję protokół do wiadomości publicznej. Niech cały Gądów zobaczy, ile trwa przesuwanie ławki.",
            "Załatwmy to po cichu. Przesuńcie ławkę, a Kluska dostanie miejsce na drzemkę."
        };
        private static readonly string[] KryptaEndLines={
            "Protokół opublikowany. Przyznaję Klusce tytuł rzeczniczki prasowej i zwrot kosztów w parówkach.",
            "Ugoda przyjęta. Klucz honorowy dla Kluski. Ławka wreszcie może przejść na emeryturę."
        };

        private void BuildKryptaInvestigation()
        {
            var root=_adventureRoot.transform;
            var slate=new Color(.14f,.20f,.19f);var plaster=new Color(.39f,.42f,.37f);
            var paint=new Color(.16f,.31f,.27f);var rust=new Color(.55f,.19f,.10f);
            var brass=new Color(.83f,.57f,.23f);var paper=new Color(.88f,.83f,.67f);
            var iron=new Color(.16f,.19f,.20f);var wood=new Color(.34f,.23f,.16f);
            GameObject Box(string n,float x,float y,float z,float w,float h,float d,Color c,bool solid=true)
                =>_adventureCreateBlock("Krypta / "+n,new Vector3(x,y,z),new Vector3(w,h,d),c,solid);
            // The invitation is a real paper prop on a separate municipal pedestal.
            Box("słupek wezwania",-10.55f,.43f,-45.9f,.42f,.86f,.42f,iron);
            var invite=AdventureTarget("Wezwanie z 1985","estate-krypta-invite","Odczytaj wezwanie",new Vector3(-10.55f,.89f,-45.9f),new Vector3(.43f,.045f,.32f),paper);
            ParkPart(invite.transform,"Pieczęć wezwania",new Vector3(.3f,.6f,.24f),new Vector3(.25f,.10f,.26f),rust,PrimitiveType.Cylinder);
            for(int i=0;i<4;i++)ParkPart(invite.transform,"Druk",new Vector3(-.12f,.58f,-.35f+i*.17f),new Vector3(.54f,.07f,.035f),iron);
            EstateActorAt("Tesciowa","estate-krypta-witness0",KryptaWitnessNames[0],new Vector3(-13.1f,0,-51.8f),1.63f);
            EstateActorAt("Michal","estate-krypta-witness1",KryptaWitnessNames[1],new Vector3(12.7f,0,-105.2f),1.74f);
            EstateActorAt("Sasiad","estate-krypta-witness2",KryptaWitnessNames[2],new Vector3(2f,0,-127.6f),1.72f);

            // One continuous physical floor, abutting the parish ground, no stacked surfaces.
            var floor=Box("posadzka",27.9f,-.21f,-159,17.8f,.42f,11.4f,slate);
            var cube=floor.GetComponent<MeshFilter>().sharedMesh;
            var details=new Dictionary<Material,List<CombineInstance>>();
            void Part(Color c,float x,float y,float z,float w,float h,float d,float roll=0)
                =>QueueEstatePart(details,cube,EstateMaterial(c),new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(0,0,roll));
            // Sunk-looking reinforced service annex, set into an artificial earth bank.
            Box("ściana północna",27.9f,1.52f,-153.3f,17.8f,3.04f,.22f,plaster);
            Box("ściana południowa",27.9f,1.52f,-164.7f,17.8f,3.04f,.22f,plaster);
            Box("ściana końcowa",36.8f,1.52f,-159,.22f,3.04f,11.4f,plaster);
            foreach(float side in new[]{-1f,1f}){
                Box("mur zachodni",19.1f,1.52f,-159+side*3.67f,.22f,3.04f,4.06f,plaster);
                Part(paint,27.9f,.63f,-159+side*5.56f,17.5f,1.26f,.038f);
                for(int n=0;n<9;n++){
                    float x=19.9f+n*1.98f;
                    Part(iron,x,1.54f,-159+side*5.54f,.095f,3.03f,.075f);
                    Part(rust,x,2.77f,-159+side*5.39f,1.75f,.11f,.12f);
                }
                EstatePipe(root,"Rury rozdzielcze",new Vector3(20,2.66f,-159+side*4.85f),new Vector3(36.3f,2.66f,-159+side*4.85f),.085f,rust);
            }
            Box("strop",27.9f,3.17f,-159,18.3f,.28f,11.9f,slate);
            // The structure reads as an old earth-covered civil-defense annex.
            Box("nasyp",27.9f,3.52f,-159,17.2f,.45f,10.6f,new Color(.25f,.31f,.22f),false);
            foreach(float side in new[]{-1f,1f}){
                Part(new Color(.29f,.34f,.23f),27.9f,3.22f,-159+side*5.45f,17.2f,.38f,1.14f);
                Part(slate,27.9f,3.38f,-159+side*5.68f,18.1f,.10f,.20f);
            }
            _kryptaBench=StreetBench("Ławka przed schronem • przedmiot obrad");
            _kryptaBench.transform.localPosition=new Vector3(16.55f,0,-155.2f);
            _kryptaBench.transform.localRotation=Quaternion.Euler(0,90,0);
            AddModeledObstacle(_kryptaBench);
            EstateSign("30 CM  /  STREFA OBRAD",new Vector3(17.2f,1.52f,-155.2f),.085f,90);
            Box("nadproże wejścia",19.1f,2.86f,-159,.32f,.5f,3.22f,iron);
            Part(rust,18.88f,2.7f,-159,.075f,.33f,3.25f);
            EstateSign("OBIEKT 13",new Vector3(18.72f,2.69f,-159),.16f,90);
            _kryptaDoor=Box("grodź stalowa",19.1f,1.28f,-159,.22f,2.56f,3.14f,iron);
            for(int i=0;i<5;i++)ParkPart(_kryptaDoor.transform,"Żebro",new Vector3(-.57f,-.4f+i*.19f,0),new Vector3(.12f,.043f,.95f),slate);
            _kryptaDoor.SetActive(!_adventureProgress.kryptaOpen);
            Box("domofon",18.61f,1.25f,-157.18f,.18f,.76f,.48f,iron,false);
            var door=AdventureTarget("Krypta 13 • domofon","estate-krypta-door","Otwórz grodź",new Vector3(18.48f,1.25f,-157.18f),new Vector3(.11f,.69f,.43f),rust);
            for(int i=0;i<5;i++)ParkPart(door.transform,"Rząd głośnika",new Vector3(-.56f,.29f-i*.11f,0),new Vector3(.04f,.026f,.68f),iron);
            AddAdventureLight(new Vector3(17.5f,2.45f,-159),new Color(1,.63f,.28f),1.18f,4.4f);

            // Three connected bays. Broad central passage keeps Asia, Kluska and camera clear.
            foreach(float x in new[]{24.15f,30.1f}){
                foreach(int side in new[]{-1,1}){
                    Box("przepierzenie",x,1.5f,-159+side*3.65f,.2f,3,4.08f,plaster);
                    Part(paint,x-.13f,.62f,-159+side*3.65f,.06f,1.22f,4.05f);
                    Part(iron,x,1.5f,-159+side*1.58f,.33f,3,.18f);
                }
                Box("portal",x,2.78f,-159,.34f,.55f,3.2f,iron);
            }
            EstateSign("01  ARCHIWUM",new Vector3(21.3f,2.45f,-154.1f),.12f,0);
            EstateSign("02  CENTRALA",new Vector3(27.1f,2.45f,-154.1f),.12f,0);
            EstateSign("03  SALA POSIEDZEŃ",new Vector3(33.1f,2.45f,-154.1f),.12f,0);
            for(int rack=0;rack<3;rack++){
                float x=21.1f+rack*.91f;
                Box("regał akt",x,1.1f,-154.05f,.85f,2.2f,.85f,iron);
                for(int row=0;row<4;row++){
                    float y=.29f+row*.48f;
                    Part(wood,x,y,-154.0f,.84f,.07f,.76f);
                    for(int file=0;file<4;file++){
                        var c=file%3==0?rust:file%3==1?paper:paint;
                        float xx=x-.29f+file*.19f;
                        Part(c,xx,y+.2f,-154.0f,.147f,.35f,.48f);
                        Part(paper,xx,y+.23f,-154.27f,.10f,.085f,.018f);
                    }
                }
            }
            Box("biurko archiwisty",22.2f,.49f,-161.6f,2,.98f,.85f,wood);
            var book=AdventureTarget("Księga spraw • 1985","estate-krypta-archive","Przeczytaj kartę centrali",new Vector3(22.2f,1.02f,-161.26f),new Vector3(.59f,.085f,.43f),paper);
            ParkPart(book.transform,"Grzbiet",new Vector3(0,.29f,0),new Vector3(.045f,.75f,.99f),wood);
            for(int page=-1;page<=1;page+=2)for(int i=0;i<5;i++)
                ParkPart(book.transform,"Wiersz akt",new Vector3(page*.25f,.54f,-.36f+i*.15f),new Vector3(.35f,.04f,.034f),iron);
            // Switchboard visually identifies its three sockets and numbered relay lamps.
            Box("szafa centrali",27.2f,1.12f,-154.2f,4.2f,2.24f,.96f,paint);
            Part(iron,27.2f,1.32f,-154.73f,3.9f,1.49f,.07f);
            var lamp=GraphicsEmissive("Krypta / obwód zamknięty",new Color(.19f,.92f,.65f),1.2f);
            for(int n=0;n<3;n++){
                float x=26.05f+n*1.15f;
                var switcher=AdventureTarget("Obwód "+(n+1),"estate-krypta-relay"+(n+1),"Połącz obwód",new Vector3(x,1.17f,-154.87f),new Vector3(.58f,.47f,.24f),rust);
                ParkPart(switcher.transform,"Przełącznik",Vector3.zero,new Vector3(.3f,.65f,1.45f),brass);
                _kryptaRelayLights[n]=FxPart(root,"Kontrolka "+(n+1),PrimitiveType.Sphere,new Vector3(x,1.68f,-154.89f),Vector3.one*.13f,lamp);
                EstateSign((n+1).ToString(),new Vector3(x,1.91f,-154.84f),.14f,0);
                for(int i=0;i<6;i++)Part(wood,x-.36f+i*.145f,.58f,-154.73f,.07f,.24f,.09f);
            }
            Part(brass,27.2f,2.02f,-154.75f,3.92f,.055f,.1f);
            var tableProxy=Box("kolizja stołu",33.15f,.41f,-161.6f,3.4f,.82f,1.65f,wood);
            tableProxy.GetComponent<Renderer>().enabled=false;
            Part(wood,33.15f,.78f,-161.6f,3.4f,.09f,1.65f);
            foreach(float side in new[]{-1f,1f})foreach(float depth in new[]{-1f,1f})
                Part(iron,33.15f+side*1.48f,.36f,-161.6f+depth*.64f,.095f,.72f,.095f);
            Part(paper,33.15f,.835f,-161.6f,2.85f,.016f,1.24f);
            // Residents have their own stationary space behind the table, clear of the approach.
            foreach(var resident in new[]{("Halina","estate-krypta-jadzia","Jadzia • lokatorka",32.0f,1.62f),("Sasiad","estate-krypta-stefan","Stefan • protokolant",34.3f,1.71f)}){
                EstateActorAt(resident.Item1,resident.Item2,resident.Item3,new Vector3(resident.Item4,0,-163.35f),resident.Item5,false);
                if(_estateActors.TryGetValue(resident.Item2,out var cast)&&cast.root!=null){
                    cast.root.transform.localRotation=Quaternion.Euler(0,0,0);
                    var shape=cast.root.AddComponent<CapsuleCollider>();shape.height=1.6f;shape.radius=.33f;shape.center=Vector3.up*.83f;
                }
            }
            for(int i=0;i<6;i++){
                float x=31.86f+i*.52f;
                Part(iron,x,.858f,-161.85f,.37f,.018f,.31f);
                Part(brass,x,.927f,-162.04f,.043f,.18f,.043f);
            }
            var council=AdventureTarget("Sala posiedzeń • protokół","estate-krypta-council","Zwołaj głosowanie",new Vector3(33.15f,.895f,-160.9f),new Vector3(.72f,.073f,.51f),paper);
            for(int i=0;i<5;i++)ParkPart(council.transform,"Wiersz protokołu",new Vector3(-.03f,.54f,-.38f+i*.15f),new Vector3(.76f,.04f,.026f),iron);
            ParkPart(council.transform,"Stempel",new Vector3(.35f,.54f,.32f),new Vector3(.19f,.065f,.22f),rust,PrimitiveType.Cylinder);
            // Two alternate, visible souvenirs. No extra collection credit on replay.
            _kryptaPublicReward=FxPart(root,"Protokół w ramie",PrimitiveType.Cube,new Vector3(35.9f,1.6f,-161.3f),new Vector3(.10f,.74f,.99f),EstateMaterial(brass));
            _kryptaQuietReward=FxPart(root,"Honorowy klucz",PrimitiveType.Cylinder,new Vector3(35.9f,1.44f,-156.8f),new Vector3(.42f,.055f,.42f),EstateMaterial(brass),Quaternion.Euler(0,0,90));
            // practical lighting, warm/cold contrast; no additional dynamic shadows.
            foreach(float x in new[]{21.6f,27.1f,33.2f}){
                Part(iron,x,2.94f,-159,1.48f,.12f,.29f);
                FxPart(root,"Świetlówka",PrimitiveType.Cube,new Vector3(x,2.85f,-159),new Vector3(1.38f,.06f,.19f),
                    GraphicsEmissive("Krypta / świetlówka",new Color(.67f,.92f,.87f),1.3f));
                AddAdventureLight(new Vector3(x,2.75f,-159),new Color(.64f,.88f,.79f),1.35f,6.6f);
            }
            AddAdventureLight(new Vector3(33.15f,2.35f,-161.4f),new Color(1,.76f,.45f),1.15f,5.5f);
            AssembleEstateParts(root,"Krypta / wykończenie",details);
            RefreshKrypta();
        }

        private void RefreshKrypta(){
            var p=_adventureProgress;
            if(_kryptaDoor!=null)_kryptaDoor.SetActive(!p.kryptaOpen);
            int[] order={2,1,3};
            for(int n=0;n<3;n++)if(_kryptaRelayLights[order[n]-1]!=null)_kryptaRelayLights[order[n]-1].SetActive(p.kryptaRelay>n);
            if(_kryptaPublicReward!=null)_kryptaPublicReward.SetActive(p.kryptaEnding==1);
            if(_kryptaQuietReward!=null)_kryptaQuietReward.SetActive(p.kryptaEnding==2);
            if(_kryptaBench!=null)_kryptaBench.transform.localPosition=new Vector3(16.55f+(p.kryptaEnding!=0?.30f:0),0,-155.2f);
        }

        private void KryptaStatus(string line,bool spoken=false){
            CancelAmbientConversation();SetAdventureStatus(line);
            if(spoken)NightVoice(line,true);
        }
        private bool TryKrypta(string id){
            if(!id.StartsWith("estate-krypta-",System.StringComparison.Ordinal))return false;
            var p=_adventureProgress;
            if(p.finaleStarted)return true;
            if(id=="estate-krypta-invite"){
                if(LoboAdventureRules.StartKrypta(p)){p.atlasGuide="case-krypta";StartKryptaScene(0);}
                else KryptaStatus(LoboAdventureRules.KryptaGoal(p));
                return true;
            }
            if(id.StartsWith("estate-krypta-witness")){
                int i=id[id.Length-1]-'0';
                if(i<0||i>2)return true;
                if(!p.kryptaStarted){KryptaStatus("Świadek czeka na osobę z wezwaniem. Sprawdź słupek przy wiacie 000.");return true;}
                OpenEstateDialogue(KryptaWitnessNames[i],KryptaWitnessLines[i],new[]{"Zapisz zeznanie w torbie."},_=>{
                    LoboAdventureRules.KryptaWitness(p,i);SetAdventureStatus(LoboAdventureRules.KryptaGoal(p));return true;
                },recordedOnly:true);return true;
            }
            if(id=="estate-krypta-door"){
                if(p.kryptaOpen){KryptaStatus(LoboAdventureRules.KryptaGoal(p));return true;}
                if(p.kryptaWitnesses!=7){KryptaStatus(LoboAdventureRules.KryptaGoal(p));return true;}
                OpenEstateDialogue("Domofon schronu","Podaj wielkość przesunięcia przedmiotu w jednostce z trzech zeznań.",
                    new[]{"Trzydzieści metrów.","Trzydzieści centymetrów.","Trzy centymetry."},choice=>{
                        if(!LoboAdventureRules.KryptaDoor(p,choice)){SetAdventureStatus("Błędna jednostka lub liczba. Porównaj zeznania.");return false;}
                        RefreshKrypta();_audio?.PlayPin();SetAdventureStatus("Grodź zwolniona. Wejdź do archiwum.");return true;
                    },recordedOnly:true);return true;
            }
            if(!p.kryptaOpen){KryptaStatus("Najpierw odblokuj główną grodź.");return true;}
            if(id=="estate-krypta-archive"){
                if(LoboAdventureRules.KryptaArchive(p))StartKryptaScene(1);
                else KryptaStatus("Karta centrali: drugi, pierwszy, trzeci.");
                return true;
            }
            if(id.StartsWith("estate-krypta-relay")){
                if(!p.kryptaArchive){KryptaStatus("Brak instrukcji. Odczytaj księgę w archiwum.");return true;}
                if(p.kryptaRelay==3){KryptaStatus("Centrala gotowa. Idź do sali posiedzeń.");return true;}
                bool ok=LoboAdventureRules.KryptaRelay(p,id[id.Length-1]-'0');RefreshKrypta();
                if(ok)_audio?.PlayPin();else _audio?.PlayAlert();
                KryptaStatus(ok?LoboAdventureRules.KryptaGoal(p):"Złe połączenie. Przekaźniki wróciły do zera. Sprawdź kartę centrali.");
                return true;
            }
            if(id=="estate-krypta-council"){
                if(p.kryptaRelay!=3){KryptaStatus("Brak kworum. Połącz centralę w prawidłowej kolejności.");return true;}
                if(!p.kryptaCouncilSeen){StartShelterCouncilFilm();return true;}
                if(p.kryptaEnding!=0){StartShelterCouncilFilm();return true;}
                OpenEstateDialogue("Mistrz Rozliczeń",KryptaCouncilLine,KryptaChoices,choice=>{
                    if(!LoboAdventureRules.KryptaDecide(p,choice+1))return false;
                    RefreshKrypta();_audio?.PlayStamp();SetAdventureStatus(KryptaEndLines[choice]);return true;
                },recordedOnly:true,voiceChoices:true);
                return true;
            }
            return true;
        }

        // Two separate animated inserts use the same production-cinematic pipeline as the final scene.
        // A cloned cast on a private set never alters Joanna/Kluska's real-world position.
        private void StartKryptaScene(int kind){
            _kryptaFilmKind=kind;
            if(_kryptaFilmSet!=null)Destroy(_kryptaFilmSet.gameObject);
            var set=_kryptaFilmSet=CinemaNode(_adventureRoot.transform,"Krypta / insert "+kind,new Vector3(0,0,-690));
            var asphalt=EstateMaterial(new Color(.15f,.22f,.21f));var iron=EstateMaterial(new Color(.12f,.18f,.19f));
            var warm=EstateMaterial(new Color(.78f,.73f,.55f));var red=EstateMaterial(new Color(.59f,.18f,.10f));
            var teal=EstateMaterial(new Color(.17f,.36f,.30f));var light=GraphicsEmissive("Krypta scena / sygnał",new Color(.65f,.92f,.82f),1.3f);
            void Part(string n,float x,float y,float z,float w,float h,float d,Material m)=>FxPart(set,n,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),m);
            Part("Posadzka",0,-.08f,0,8,.16f,8,asphalt);
            Part("Ściana",0,1.6f,2.8f,7,3.2f,.23f,kind==0?iron:teal);
            Part("Lamperia",0,.48f,2.66f,7,.96f,.055f,kind==0?teal:iron);
            Part("Oprawa",0,2.7f,1.28f,2.4f,.11f,.30f,iron);
            Part("Świetlówka",0,2.62f,1.28f,2.25f,.055f,.19f,light);
            for(int j=0;j<5;j++)Part("Podział posadzki",-2.8f+j*1.4f,.002f,0,.026f,.004f,7.6f,iron);
            if(kind==0){
                Part("Wiata / daszek",0,2.67f,1.52f,5,.12f,2.6f,iron);
                foreach(int side in new[]{-1,1})Part("Słupek wiaty",side*2.35f,1.32f,1.82f,.12f,2.64f,.14f,iron);
                Part("Rozkład",-1.27f,1.82f,2.48f,1.4f,.72f,.08f,warm);
                Line000Print(set,"LINIA 000",new Vector3(-1.27f,1.99f,2.41f),1.22f,Color.black);
                Line000Print(set,"1985  /  WEZWANIE",new Vector3(-1.27f,1.69f,2.41f),1.18f,Color.black);
                Part("Interkom",.42f,1.82f,2.49f,.92f,.66f,.18f,teal);
                Part("Płyta interkomu",.42f,1.82f,2.38f,.80f,.58f,.065f,iron);
                for(int j=0;j<6;j++)Part("Kratka głośnika",.42f,1.68f+j*.059f,2.33f,.57f,.017f,.028f,warm);
                Part("Kontrolka 13",.73f,2.01f,2.32f,.11f,.072f,.045f,light);
                Line000Print(set,"13",new Vector3(.42f,2.075f,2.32f),.16f,Color.white);
                Part("Koperta",-.92f,.94f,.7f,.49f,.05f,.34f,warm);
                Part("Pieczęć",-.78f,.971f,.79f,.09f,.012f,.08f,red);
                Part("Stojak",-.92f,.46f,.7f,.45f,.92f,.42f,red);
            }else{
                Part("Centrala",0,1.55f,2.35f,4.7f,3.1f,.6f,teal);
                for(int i=0;i<3;i++){
                    float x=-1.38f+i*1.38f;
                    Part("Panel",x,1.45f,1.99f,1.2f,1.74f,.085f,iron);
                    Part("Kontrolka",x,2.05f,1.91f,.42f,.078f,.09f,light);
                    Part("Rama panelu",x,2.31f,1.90f,1.19f,.065f,.09f,warm);
                    Part("Rama panelu",x,.60f,1.90f,1.19f,.065f,.09f,warm);
                    Line000Print(set,(i+1).ToString(),new Vector3(x,1.73f,1.91f),.37f,Color.white);
                    for(int j=0;j<5;j++)Part("Gniazdo",x-.39f+j*.19f,1.13f,1.90f,.1f,.095f,.095f,red);
                }
                for(int j=0;j<3;j++){
                    Part("Korytko",0,2.53f-j*.13f,1.94f,4.52f,.046f,.10f,j==1?red:iron);
                    Part("Pion kablowy",-2.2f+j*.08f,1.59f,1.94f,.037f,1.90f,.1f,iron);
                }
                Line000Print(set,"CENTRALA 13",new Vector3(0,2.77f,1.99f),1.25f,Color.white);
                Part("Księga",-.92f,.96f,.7f,.68f,.09f,.48f,warm);
                Part("Pulpit",-.92f,.46f,.7f,.85f,.92f,.6f,iron);
            }
            _kryptaFilmDial=CinemaNode(set,"Wskazówka",new Vector3(0,2.28f,2.27f));
            FxPart(_kryptaFilmDial,"Igła",PrimitiveType.Cube,new Vector3(0,.15f,0),new Vector3(.035f,.31f,.03f),red);
            AdventureModelMotion Actor(string asset,string name,float h,Vector3 position,float yaw){
                var go=SpawnAdventureModel(LoadAdventureCharacter(asset),set,name,h);
                go.transform.localPosition=position;go.transform.localRotation=Quaternion.Euler(0,yaw,0);
                var motion=AdventureModelMotion.Attach(go,"AdventureCC0/"+asset,h,residentAccessories:false);motion.Locomotion("idle");return motion;
            }
            _kryptaFilmAsia=Actor("Joanna","Asia",1.68f,new Vector3(.54f,0,-.44f),145);
            _kryptaFilmDog=Actor("Kluska","Kluska",.53f,new Vector3(-.72f,0,-.94f),155);
            foreach(int side in new[]{-1,1}){
                var key=CinemaNode(set,"Światło",new Vector3(side*1.35f,2.22f,-1.9f)).gameObject.AddComponent<Light>();
                key.type=LightType.Point;key.range=5.5f;key.intensity=side<0?1.15f:1.48f;
                key.color=side<0?new Color(1,.79f,.54f):new Color(.44f,.83f,.88f);
            }
            StartInterlude(Interlude.KryptaScene,set);
        }
        private void TickKryptaScene(){
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            var times=KryptaSceneTimes;int n=0;while(n+1<KryptaSceneLines.Length&&_filmTime>=times[n+1])n++;
            if(_spoken!=n){
                _spoken=n;_speaker.text=KryptaIntroSpeakers[n];_subtitle.text=AdventureCopy(KryptaSceneLines[n]);NightVoice(KryptaSceneLines[n],true);
                SetFilmSpeaker(n==1?null:_kryptaFilmAsia,times[n+1]-times[n]-.25f);
                if(n==1){_audio?.PlayLine000Noise(false);_kryptaFilmAsia.FilmLookAt(_kryptaFilmDial,.55f,Vector3.zero);}
                else{_kryptaFilmAsia.Acknowledge();_kryptaFilmAsia.FilmLookAt(_kryptaFilmDog.transform,.48f,Vector3.up*.33f);}
                if(n==2)_kryptaFilmDog.OneShot("wag-tail",1.2f);
            }
            _kryptaFilmDial.localRotation=Quaternion.Euler(0,0,_motionReduced?0:Mathf.Sin(_filmTime*5)*22);
            ApplyFilmFade(FilmLength());
        }
        private void FrameKryptaScene(){
            int n=Mathf.Max(0,_spoken);
            Vector3 eye,aim;
            if(n==1){
                // Switchboard and call station are genuinely different shots, never a crop of an empty wall.
                eye=_kryptaFilmKind==0?new Vector3(-.48f,1.91f,-.55f):new Vector3(0,2.13f,-1.7f);
                aim=_kryptaFilmKind==0?new Vector3(-.48f,1.82f,2.42f):new Vector3(0,1.77f,2.01f);
            }else if(n==2){eye=new Vector3(-.55f,1.16f,-3.04f);aim=new Vector3(-.1f,.82f,-.39f);}
            else{eye=new Vector3(1.62f,1.53f,-2.95f);aim=new Vector3(.34f,1.15f,-.25f);}
            if(!_motionReduced)eye=Vector3.Lerp(eye,aim,.06f*Mathf.InverseLerp(KryptaSceneTimes[n],KryptaSceneTimes[n+1],_filmTime));
            _office.fieldOfView=FilmLens(n==1?51:45,n==1?65:n==2?55:48);
            _office.transform.SetPositionAndRotation(_kryptaFilmSet.TransformPoint(eye),Quaternion.LookRotation(aim-eye));
        }
        private void FinishKryptaScene(){
            if(_kryptaFilmSet!=null){_kryptaFilmSet.gameObject.SetActive(false);Destroy(_kryptaFilmSet.gameObject);_kryptaFilmSet=null;}
            KryptaStatus(LoboAdventureRules.KryptaGoal(_adventureProgress));UpdateAdventureHud();SaveAdventureProgress();
        }
    }
}
