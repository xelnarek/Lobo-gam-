using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    // Ambient life runs at low frequency and within the player's local area.
    public sealed partial class LoboUnityShell
    {
        private float _socialNextAt;
        private float _socialReplyAt;
        private Transform _socialReplySpeaker,_socialFirst;
        private float _conversationUntil,_socialCheckAt,_nextQuip,_socialVoiceDeadline;
        private int _socialDistrict=-1;
        private bool InConversation(Transform t)=>t!=null&&(t==_socialFirst||t==_socialReplySpeaker);
        private string _socialReplyLine;
        private AudioSource _kluskaBarkSource;
        private AudioClip _kluskaBarkClip;
        private float _kluskaBarkNextAt;

        private int _lastSocialExchange=-1;
        private Transform _streetGestureA,_streetGestureB;
        private AdventureModelMotion _streetMotionA,_streetMotionB;
        private float _streetGestureUntil,_streetGestureNext;
        private bool ResidentGestureBusy(Transform t)=>t!=null&&(t==_streetGestureA||t==_streetGestureB);
        private void FinishStreetGesture(){
            _streetMotionA?.FilmLookRelease();_streetMotionB?.FilmLookRelease();
            _streetMotionA=_streetMotionB=null;_streetGestureA=_streetGestureB=null;_streetGestureUntil=0;
        }
        private bool TryStreetGesture(float now,Transform listener){
            if(now<_streetGestureNext||_streetGestureA!=null||_socialFirst!=null||
                AmbientSpeechBusy()||_adventureRadioOpen||_adventureEnding)return false;
            _streetGestureNext=now+8.5f;
            EstateActor left=null,right=null;float best=8.5f*8.5f;
            // Small, local sample; never run neighbour scans on every frame.
            foreach(var pair in _estateActors){
                var a=pair.Value;if(a.root==null||a.motion==null||a.greetEndAt>now||
                    pair.Key.StartsWith("office-")||pair.Key.StartsWith("estate-krypta-")||pair.Key=="estate-marek15"||
                    (_adventureFocus!=null&&_adventureFocus.Id==pair.Key))continue;
                var from=a.root.transform;if((from.position-listener.position).sqrMagnitude>37f)continue;
                foreach(var other in _estateActors){
                    var b=other.Value;if(b==a||b.root==null||b.motion==null||b.greetEndAt>now||
                        other.Key.StartsWith("office-")||other.Key.StartsWith("estate-krypta-")||other.Key=="estate-marek15"||
                        (_adventureFocus!=null&&_adventureFocus.Id==other.Key))continue;
                    float d=(b.root.transform.position-from.position).sqrMagnitude;
                    if(d<1.3f||d>10.9f||d>=best||!CanHear(from,b.root.transform,3.3f)||!CanHear(listener,from,6.1f))continue;
                    left=a;right=b;best=d;
                }
            }
            if(left==null||right==null)return false;
            _streetGestureA=left.root.transform;_streetGestureB=right.root.transform;
            _streetMotionA=left.motion;_streetMotionB=right.motion;
            _streetGestureUntil=now+1.6f;_streetGestureNext=now+UnityEngine.Random.Range(16f,25f);
            _streetMotionA.FilmLookAt(_streetGestureB,.66f);
            _streetMotionB.FilmLookAt(_streetGestureA,.66f);
            _streetMotionA.Acknowledge();_streetMotionB.Acknowledge();
            return true;
        }
        private readonly Dictionary<string,float> _ambientLastPlayed=new Dictionary<string,float>();
        #if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int LoboAdventureHasRecording(string line);
        #endif
        private bool AmbientSpeechBusy()=>LoboAdventureRules.AmbientVoiceBusy(
            _nightPreparedPlayback&&_tts!=null&&_tts.PreparedPlaybackActive,DeviceVoiceStatus());
        private bool AmbientLineAvailable(string line){
            if(string.IsNullOrWhiteSpace(line))return false;
            if(_settings.subtitlesOnly)return true;
            if(!NarrationAllowed()||_narrationVolume<=0)return false;
            string resource=LoboAdventureRules.AdventureNarrationResource(line);
            if(!string.IsNullOrEmpty(resource)&&_tts!=null&&_tts.HasPreparedClip(resource,line))return true;
            #if UNITY_WEBGL && !UNITY_EDITOR
            return LoboAdventureHasRecording(line)==1;
            #else
            return false;
            #endif
        }
        private bool CanSpeakAmbient(string line,float now)=>LoboAdventureRules.CanSpeakAmbientLine(_ambientLastPlayed,line,now)&&AmbientLineAvailable(line);
        private static readonly string[] JoannaQuips={
            "Kluska, ten sam czarny kot przeszedł drugi raz. Albo coś zmienili w Matriksie, albo znowu otworzyli rybny.",
            "Na klatce napisali, że zima nadchodzi. Pod spodem termin wymiany kaloryferów. Marzec.",
            "Jedna obrączka, żeby nimi rządzić. A u nas do otwarcia śmietnika trzeba trzech kluczy.",
            "Kluska, dziś jesteś szefem zmiany. Ja tylko noszę torbę.",
            "Piotr po zakupy, a ja po niego. Promocja dwa w jednym.",
            "Miał być chleb na kolację. Mam śledztwo na trzy akty.",
            "Niech mi ktoś jeszcze powie, że trzeba było zamówić dostawę.",
            "Kluska, tylko nie ufaj człowiekowi, który mówi, że zna skrót.",
            "Wrocław: jedyne miasto, gdzie wersja piesza też ma korki.",
            "Nie patrz tak na mnie. Też bym już chciała siedzieć na kanapie.",
            "Jak go znajdę, wpiszę mu zakupy do kalendarza na cały dzień.",
            "Kluska, bez podjadania dowodów. To nie są degustacje.",
            "Wszystkie drogi prowadzą do domu. Piotr najwyraźniej wybrał objazd.",
            "Kluska, gdybym tyle chodziła po zakupy, ile chodzę po Piotra, mielibyśmy spiżarnię w piwnicy.",
            "Na Bulwarze Ikara każdy zna skrót. Dlatego wszyscy spotykają się z powrotem pod klatką.",
            "Piotr ma GPS w telefonie. Szkoda, że zakupy robi na trybie samolotowym."
        };
        private static readonly string[,] ResidentPairs={
            {"estate-halina","estate-watch","Panie Wiesiu, mam nagranie sprawcy. Wynosi gruz do papieru.","To ja, pani Halino. W kartonach był regulamin segregacji."},
            {"estate-courier","estate-michal","Mam dla pana polecony. Proszę powiedzieć, czy pan tu mieszka.","Zależy, czy od skarbówki. Jak od żony, to mnie pan w ogóle nie widział."},
            {"estate-shop","estate-halina","Ten bochenek waży już tylko trzysta gramów.","To ja poproszę pół kilo. Doklei mi pani piętkę od innego?"},
            {"estate-park-ada","estate-park-mirek","Panie Mirku, nagrał pan ten huk?","Tak. To spadła wartość mieszkania, jak im pod oknem otworzyli kebab."},
            {"estate-park-ada","estate-park-mirek","Mirek, co ty tam nagrywasz?","Ciszę. Jak się wyprowadzę, puszczę sąsiadom na pożegnanie."},
            {"estate-park-irena","estate-park-ada","Pani też na ostatni kurs?","Ja na pierwszy. Tak długo już stoję."},
            {"estate-park-leon","estate-park-marek","Jak nazwiemy naszą trasę koncertową?","Od śmietnika do śmietnika. Będzie można oddać bilet z butelkami."},
            {"estate-michal","estate-courier","Zenek, silnik do odkurzacza przyszedł?","Tak. Jak tylko go rozpakowałem, wciągnął potwierdzenie odbioru."},
            {"estate-ikar-watch","estate-courier","Do kogo ta wielka paczka?","Do sąsiada z góry. Zamówił matę wyciszającą. Pobudka jutro o szóstej, będzie przybijał."},
            {"estate-shop","estate-halina","Pani Halino, ten chleb jest z wczoraj.","To niech pani jutro odłoży mi ten z dzisiaj."},
            {"estate-shop","estate-halina","Pani Halino, chleb mam krojony.","To ja poproszę środkową kromkę. Resztę już wczoraj kupiłam."},
            {"estate-shop","estate-watch","Kto zabrał ostatni koszyk?","Zarząd. Sprawdza, czy da się go wynająć jako kawalerkę."},
            {"estate-bombel","estate-zdzislaw","Zdzisiu, co ci różdżka pokazuje?","Pół litra czystej. Albo ci rura w kieszeni pękła."},
            {"estate-zdzislaw","estate-neighbor","Na tej działce jest żyła wodna.","To mój sąsiad z góry. Włączył pralkę."},
            {"estate-grazyna","estate-ikar-neighbor","Mam kupon na drugie śniadanie.","Niech pani najpierw sprawdzi, czy wydają pierwsze."},
            {"estate-ikar-watch","estate-courier","Gdzie jest paczka z nowym domofonem?","Nie mogłem się dodzwonić. Zostawiłem awizo."},
            {"estate-ikar-watch","estate-damian","Kawa na wynos czy na miejscu?","Na raty. Właśnie widziałem cenę."},
            {"estate-park-janusz","estate-park-waldek","Panie Waldku, to jest moja siatka!","To czemu są w niej moje paragony?"},
            {"estate-park-marek","estate-park-ada","Zaśpiewać coś na drogę?","Proszę zaśpiewać na chodnik. Droga już jest po remoncie."},
            {"estate-park-bombel","estate-park-irena","Pani Irenko, a sklep dziś otwarty?","Dla pana tak. Z drugiej strony drzwi."},
            {"estate-park-irena","estate-park-shop","Jolu, ile mamy na kasie?","Jedną ćmę i czyjś ślubny pierścionek. Wszystko na minusie."},
            {"estate-park-mirek","estate-park-michal","Radek, kto dzwonił na mszę?","Automat. Jak człowiek dzwoni, ksiądz odbiera."},
            {"estate-park-neighbor","estate-park-irena","Gdzie pani idzie o tej porze?","Do pracy. Jak pan chce plotkować, niech pan wymyśli coś lepszego."},
            {"estate-bronka","estate-lidka","Lidka, duch z siódemki znowu chodzi po nocy.","Dostał rozliczenie ogrzewania. Przewraca się w grobie."},
            {"estate-cine-operator","estate-cine-usher","Polu, dlaczego na komedii nikt się nie śmieje?","Bo puściłeś zapis zebrania. Połowa sali się rozpoznała."},
            {"office-clerk","office-piotr","Pan po odbiór własnej osoby?","Tak. Mam przy sobie oryginał."},
            {"estate-watch","estate-halina","Pani Halino, podobno na Gądowie ma być monitoring.","A co, mam już nie wychodzić na balkon?"},
            {"estate-mother","estate-bombel","Bombel, po co pan z krzesłem na przystanku?","W aplikacji pisze, że tramwaj stoi na Legnickiej. To ja też nie będę stał."},
            {"estate-ikar-neighbor","estate-michal","Michał, czemu pan zaznaczył kopertę pod garażem?","Listonosz mi wczoraj zostawił awizo na masce. Teraz czekam na samochód."},
            {"estate-cine-usher","estate-cine-operator","Felku, widzę podwójnie. To ten nowy format?","Nie. To sąsiad z szóstego też włączył projektor."},
            {"estate-mother","estate-bombel","Bombel, masz minutkę?","Mam. Jak pani zdąży, zanim wygada się na piętnaście."},
            {"estate-ikar-neighbor","estate-michal","Widziałem UFO nad garażem.","To suszarka na balkonie. Wiem, bo moja."},
            {"estate-bombel","estate-mother","Pani, ja dziś tylko spaceruję.","A butelkę niesie pan dla kondycji czy dla towarzystwa?"},
            {"estate-park-bombel","estate-park-shop","Poproszę bułkę, ale taką, po której nie trzeba wracać.","To proszę kupić dwie. Druga na drogę do pierwszej."},
            {"estate-park-neighbor","estate-park-michal","W fontannie wody nie ma, ale zdjęcie wychodzi.","Wystarczy. W internecie każdy ma wodę."},
            {"estate-park-ada","estate-park-leon","Chciałam spokojnie wrócić z pracy.","Pomyliła pani miasto z odpowiednim momentem."},
            {"estate-wanda","estate-bronka","W protokole wpisuję, że wszyscy obecni?","Tylko ci nad ziemią. Inaczej znowu nie będzie kworum."},
            {"estate-lidka","estate-wanda","Czy miotła służbowa podlega pod strefę czystego transportu?","Zależy, czym paliłaś w kotle."},
            {"estate-park-mirek","estate-park-irena","Irenko, czemu znicz ma datę ważności?","Bo wieczny jest odpoczynek. Wkład na dwa dni."},
            {"estate-park-mirek","estate-park-irena","Zrobiłem dziś prawie dziesięć tysięcy kroków.","A ile razy do lodówki? Tego zegarek nie liczy?"},
            {"estate-park-leon","estate-park-marek","Gramy kolejny numer?","Tylko bez solówki na akordeonie. Pies się zagapił."},
            {"estate-watch","estate-halina","Halo, szanowna pani, to nie kolejka, to ławka.","Wszędzie jest kolejka, jeśli usiądzie się na końcu."},
            {"estate-mother","estate-courier","Czy pan nie wozi przypadkiem mojego zięcia?","Paczkę doręczę, człowieka to musiałbym zważyć."},
            {"estate-ikar-shop","estate-michal","Panie Michale, nie ma drobnych.","To mam wziąć rozmienione śrubki?"},
            {"estate-bombel","estate-neighbor","Zgadnij, ile razy dzisiaj powiedziałem: na chwilę.","Nie wiem. Ale nagrałem wszystkie."},
            {"estate-halina","estate-watch","Wiesiu, podobno pod fryzjerem na Ikarze ktoś biegał z pistoletem.","Na wodę, Halino. Fryzjer pryskał włosy, a pani już nadawała komunikat z oblężenia."}
        };

        private Transform _minuteHand;
        private void DecorateSlip(Transform slip,int style)
        {
            var ink=new Color(.13f,.19f,.24f);
            slip.localRotation=Quaternion.Euler(0,style*13-8,0);
            for(int n=0;n<4;n++)
                ParkPart(slip,"Atrament",new Vector3(-.09f,.52f,.29f-.19f*n),new Vector3(.57f-.08f*(n%3),.045f,.035f),ink);
            ParkPart(slip,"Pieczątka",new Vector3(.29f,.54f,-.21f),new Vector3(.17f,.04f,.23f),new Color(.62f,.16f,.12f),PrimitiveType.Cylinder);
        }

        private void BuildLostMinutes()
        {
            var brass=new Color(.83f,.52f,.16f);
            var navy=new Color(.10f,.21f,.25f);
            var depot=new Vector3(-14.97f,0,-62.2f);
            var box=_adventureCreateBlock("Zwroty / szafka",depot+Vector3.up*.49f,new Vector3(.72f,.98f,.62f),navy);
            for(int i=0;i<3;i++){
                ParkPart(box.transform,"Szuflada",new Vector3(.51f,-.30f+i*.30f,0),new Vector3(.04f,.27f,.90f),new Color(.27f,.41f,.42f));
                ParkPart(box.transform,"Mosiężny uchwyt",new Vector3(.56f,-.30f+i*.30f,0),new Vector3(.07f,.04f,.27f),brass);
            }
            // The cabinet's solid top previously intercepted rays from the avatar at y=.9.
            // A non-colliding extended pickup ledge puts the parcel's interaction volume
            // on the open aisle side, ahead of the cabinet face and the courier's route.
            _adventureCreateBlock("Zwroty / półka odbioru",depot+new Vector3(.23f,1.005f,0),new Vector3(1.12f,.045f,.70f),navy,false);
            if(_adventureProgress.parcelChoice==0){
                var parcel=AdventureTarget("Przesyłka widmo","estate-minutes","Paczka Zenka • odbiorca nie życzy sobie istnieć",depot+new Vector3(.42f,1.19f,.12f),new Vector3(.54f,.32f,.38f),new Color(.61f,.39f,.21f));
                ParkPart(parcel.transform,"Taśma",Vector3.zero,new Vector3(.14f,1.02f,1.02f),brass);
                ParkPart(parcel.transform,"List przewozowy",new Vector3(.27f,.51f,0),new Vector3(.29f,.035f,.61f),Color.white);
            }
            if(!_adventureProgress.foundWinder){
                var key=AdventureTarget("Kluczyk zegarmistrza","estate-winder","Podnieś kluczyk z parku",new Vector3(7.43f,.096f,-78.6f),new Vector3(.32f,.065f,.065f),brass);
                ParkPart(key.transform,"Motylek",new Vector3(.41f,0,0),new Vector3(.30f,.88f,3.8f),brass,PrimitiveType.Cylinder);
                ParkPart(key.transform,"Ząbek",new Vector3(-.39f,0,.62f),new Vector3(.14f,.95f,1.6f),brass);
            }
        }

        private void BuildWorkshopClock()
        {
            var clock=AdventureTarget("Zegar potrąceń","estate-timeclock","Nakręć zegar Michała",new Vector3(6.96f,1.16f,-21.98f),new Vector3(.21f,.48f,.44f),new Color(.38f,.17f,.09f));
            var dial=ParkPart(clock.transform,"Porcelana",new Vector3(-.54f,0,0),new Vector3(.82f,.06f,.89f),new Color(.94f,.87f,.68f),PrimitiveType.Cylinder);
            dial.transform.localRotation=Quaternion.Euler(0,0,90);
            var ink=new Color(.075f,.095f,.13f);
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6;
                ParkPart(clock.transform,"Indeks",new Vector3(-.62f,.34f*Mathf.Cos(a),.37f*Mathf.Sin(a)),new Vector3(.04f,.036f,.039f),ink);
            }
            _minuteHand=new GameObject("Minuty").transform;
            _minuteHand.SetParent(clock.transform,false);_minuteHand.localPosition=Vector3.left*.68f;
            ParkPart(_minuteHand,"Wskazówka",new Vector3(0,.15f,0),new Vector3(.055f,.31f,.032f),ink);
            _minuteHand.localRotation=Quaternion.Euler(_adventureProgress.clockRunning?60:90,0,0);
        }

        private bool TryLostMinutes(string id)
        {
            var p=_adventureProgress;
            if(id=="estate-silence"){
                if(!LoboAdventureRules.ReturnSilence(p,1))return true;
                _adventureFocus.gameObject.SetActive(false);_audio?.PlayPin();
                SetAdventureStatus("Cisza nocna w zalewie. Po otwarciu zużyć do szóstej. Zwrot do czerwonej skrzynki w 7C.");return true;
            }
            if(id=="estate-return-silence"){
                if(LoboAdventureRules.ReturnSilence(p,2)){
                    _audio?.PlayStamp();SetAdventureStatus("W całej klatce zapadła cisza. Na trzecim ktoś dla pewności wyłączył nawet rosół.");
                }else SetAdventureStatus(p.jarStage==2?"Reklamacja. W ciszy słychać lodówkę sąsiada.":"Brakuje jednej ciszy nocnej. Sprawdź ladę w sklepie obok kościoła.");
                return true;
            }
            if(id=="estate-winder"){
                p.foundWinder=true;_adventureFocus.gameObject.SetActive(false);_audio?.PlayPin();
                SetAdventureStatus("Na kluczyku napis: «Michał, garaż». Wieśka zapytaj o zegar monitoringu.");return true;
            }
            if(id=="estate-minutes"){
                var package=_adventureFocus.gameObject;
                OpenEstateDialogue("Zenek / zwroty","W środku godziny zabrane lokatorom. Oddamy wszystkim, jeśli naprawisz zegar u Michała. Albo bon na drzemkę tylko dla ciebie.",
                    new[]{"Zwróć czas lokatorom.","Zużyj bon. Odpocznę kosztem sąsiadów."},choice=>{
                        if(!LoboAdventureRules.ClaimParcel(p,choice+1))return false;
                        package.SetActive(false);_audio?.PlayStamp();
                        SetAdventureStatus(choice==1?"Przespałaś zebranie. Jednogłośnie wybrano cię na prezesa.":p.clockRunning?"Mechanizm działa. W urzędzie zażądaj zwrotu.":"Zenek: kluczyk wypadł mi na północnym skraju parku, na wschód od alei.");return true;
                    });return true;
            }
            if(id!="estate-timeclock")return false;
            if(p.clockRunning){SetAdventureStatus(p.parcelChoice==0?"Zegar ruszył. Sprawdź skrzynkę przy trasie Zenka, na zachód od garaży.":"Tyka. Każda minuta jest już czyjaś.");return true;}
            if(!p.foundWinder){SetAdventureStatus("Brak kluczyka. Zenek zgubił go w parku, przy wschodniej alejce od strony garaży.");return true;}
            if((p.estateClues&LoboAdventureRules.EstateWatchman)==0){SetAdventureStatus("Wiesiek wie, o ile spieszy się kamera. Zapytaj go.");return true;}
            OpenEstateDialogue("Zegar potrąceń","Nagranie pokazuje 19:15. Przywróć faktyczną godzinę przejścia Piotra.",
                new[]{"19:20","19:10","19:15"},choice=>{
                    if(!LoboAdventureRules.WindClock(p,choice==1?10:choice==0?20:15)){SetAdventureStatus("Urząd naliczył odsetki od spóźnienia. Odejmij błąd kamery.");return false;}
                    _minuteHand.localRotation=Quaternion.Euler(60,0,0);_audio?.PlayStamp();
                    SetAdventureStatus(p.parcelChoice==0?"Zegar wskazuje szafkę Zenka na zachodzie, przy garażach.":"Zegar działa. Michał daje gwarancję do wczoraj.");return true;
                });return true;
        }

        // Only combine static leaves; pivots, interaction volumes and signs stay separate.
        private void BatchNeighbourDetail(Transform root)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            var leaves=new List<GameObject>();
            for(int i=0;i<root.childCount;i++){
                var child=root.GetChild(i);
                if(child.childCount!=0||!child.TryGetComponent<MeshFilter>(out var filter)||
                   !child.TryGetComponent<MeshRenderer>(out var renderer)||renderer.sharedMaterial==null||
                   filter.sharedMesh==null||!filter.sharedMesh.isReadable)continue;
                if(!groups.TryGetValue(renderer.sharedMaterial,out var items))
                    groups[renderer.sharedMaterial]=items=new List<CombineInstance>();
                items.Add(new CombineInstance{mesh=filter.sharedMesh,transform=root.worldToLocalMatrix*child.localToWorldMatrix});
                leaves.Add(child.gameObject);
            }
            foreach(var pair in groups){
                var mesh=new Mesh{name=root.name+" / stałe detale"};
                mesh.CombineMeshes(pair.Value.ToArray());_estateMeshes.Add(mesh);
                var go=new GameObject(mesh.name);go.transform.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
            foreach(var leaf in leaves){leaf.SetActive(false);Destroy(leaf);}
        }

        private Transform _postSlip;
        private float _slipOutUntil,_slipAmount;
        private void BuildLandingPost()
        {
            var root=new GameObject("Klatka 4 / skrzynki na listy").transform;
            root.SetParent(_adventureRoot.transform,false);
            root.localPosition=new Vector3(-8.68f,1.23f,-29.77f);
            root.localRotation=Quaternion.Euler(0,90,0);
            var steel=new Color(.18f,.31f,.34f);
            var paper=new Color(.91f,.82f,.62f);
            var rubber=new Color(.055f,.077f,.094f);
            ParkPart(root,"Kaseta",Vector3.zero,new Vector3(1.05f,.88f,.18f),rubber);
            for(int i=0;i<12;i++){
                var pos=new Vector3((i%3-1)*.34f,.315f-i/3*.21f,.1f);
                ParkPart(root,"Drzwiczki",pos,new Vector3(.33f,.2f,.032f),steel);
                ParkPart(root,"Wrzut",pos+new Vector3(0,.045f,.017f),new Vector3(.245f,.024f,.008f),rubber);
                ParkPart(root,"Lokator",pos+new Vector3(-.052f,-.044f,.017f),new Vector3(.13f,.043f,.009f),paper);
                ParkPart(root,"Zamek",pos+new Vector3(.102f,-.043f,.02f),new Vector3(.028f,.028f,.012f),rubber);
            }
            BatchNeighbourDetail(root);
            _postSlip=ParkPart(root,"Awizo",new Vector3(0,.102f,.148f),new Vector3(.19f,.104f,.006f),paper).transform;
            _postSlip.localRotation=Quaternion.Euler(-22,0,0);
            _slipOutUntil=_slipAmount=0;
            var col=root.gameObject.AddComponent<BoxCollider>();col.size=new Vector3(1.05f,.88f,.245f);
            var tag=root.gameObject.AddComponent<LoboAdventureInteractable>();tag.Id="estate-letterbox";
            tag.Prompt="Sprawdź awizo";
        }

        private bool CheckLetterbox()
        {
            CancelAmbientConversation();
            _slipOutUntil=Time.unscaledTime+4f;
            _audio?.PlayPaperFlip();
            bool heard=_estateActors.TryGetValue("estate-halina",out var halina)&&halina.root!=null&&
                CanHear(_adventurePlayer.transform,halina.root.transform,7);
            string line=_adventureProgress.metPiotr?"Piotr już wrócił. Polecony z informacją, że zaginął, wciąż jest w drodze.":
                _adventureProgress.garageProof?"Wezwanie dla Piotra. Data odbioru jest wczorajsza. Atrament jeszcze brudzi palce.":
                "Na kopercie jest nazwisko Piotra. Zamiast adresu zwrotnego ktoś narysował odkurzacz.";
            if(heard){
                line=_adventureProgress.metPiotr?"Proszę mi go już nie zgłaszać. Ja mam w wizjerze inne sprawy.":
                    "Asiu, chłop poszedł do Michała. Człowieka nie ma, a awizo ma panienka od ręki.";
                halina.motion?.Acknowledge();halina.motion?.SpeakFor(5);
            }else _joannaMotion?.SpeakFor(5);
            SetAdventureStatus((heard?"Halina • ":"Asia • ")+line);
            if(!_settings.subtitlesOnly)NightVoice(line,true);
            return true;
        }

        private Transform _bookDoor;
        private float _bookAngle,_bookOpenUntil;
        private int _bookPage;
        private void BuildParkLibrary()
        {
            var wood=new Color(.45f,.23f,.10f);
            var moss=new Color(.08f,.27f,.26f);
            var ivory=new Color(.9f,.77f,.51f);
            var root=new GameObject("Bulwar Ikara / Biblioteka pod chmurką").transform;
            root.SetParent(_adventureRoot.transform,false);
            root.localPosition=new Vector3(15,0,-74.7f);
            root.localRotation=Quaternion.Euler(0,-90,0);
            ParkPart(root,"Słupek",new Vector3(0,.84f,0),new Vector3(.12f,.41f,.12f),wood);
            ParkPart(root,"Plecy",new Vector3(0,1.3f,-.135f),new Vector3(.84f,.58f,.05f),moss);
            ParkPart(root,"Półka",new Vector3(0,1.005f,0),new Vector3(.92f,.065f,.40f),wood);
            foreach(int side in new[]{-1,1}){
                ParkPart(root,"Rama",new Vector3(.404f*side,1.3f,0),new Vector3(.05f,.56f,.31f),wood);
                ParkPart(root,"Daszek",new Vector3(.236f*side,1.656f,0),new Vector3(.55f,.054f,.49f),moss).transform.localRotation=Quaternion.Euler(0,0,-side*21);
            }
            // Only the cabinet has a collider. The animated door cannot trap the dog.
            var target=root.gameObject.AddComponent<BoxCollider>();target.center=new Vector3(0,1.32f,0);target.size=new Vector3(.91f,.66f,.39f);
            var tag=root.gameObject.AddComponent<LoboAdventureInteractable>();tag.Id="estate-lending";
            tag.Prompt="Biblioteczka • zajrzyj do środka";
            for(int i=0;i<8;i++){
                float h=.24f+.04f*((i*7)%5);
                var tint=i%3==0?moss:i%3==1?new Color(.63f,.19f,.12f):new Color(.32f,.34f,.52f);
                var spine=new Vector3(-.319f+.09f*i,1.038f+h*.5f,.021f);
                ParkPart(root,"Tom",spine,new Vector3(.082f,h,.21f),tint);
                ParkPart(root,"Złocenie",spine+new Vector3(0,h*.25f,.107f),new Vector3(.062f,.018f,.006f),ivory);
            }
            BatchNeighbourDetail(root);
            _bookDoor=new GameObject("Drzwiczki").transform;_bookDoor.SetParent(root,false);
            _bookDoor.localPosition=new Vector3(-.42f,1.304f,.186f);
            ParkPart(_bookDoor,"Front",Vector3.right*.42f,new Vector3(.84f,.54f,.043f),moss);
            ParkPart(_bookDoor,"Uchwyt",new Vector3(.755f,0,.053f),new Vector3(.053f,.053f,.077f),ivory,PrimitiveType.Sphere);
            ParkPart(_bookDoor,"Grzbiet",new Vector3(.42f,0,.026f),new Vector3(.014f,.19f,.009f),ivory);
            foreach(int side in new[]{-1,1})
                ParkPart(_bookDoor,"Kartka",new Vector3(.42f+.082f*side,0,.027f),new Vector3(.14f,.177f,.009f),ivory).transform.localRotation=Quaternion.Euler(0,0,side*7);
            _bookAngle=_bookOpenUntil=0;_bookPage=0;
        }

        private bool OpenParkBook()
        {
            if(_bookDoor==null)return false;
            CancelAmbientConversation();
            _audio?.PlayPaperFlip();_joannaMotion?.Acknowledge();
            _bookOpenUntil=Time.unscaledTime+6;
            bool dog=_adventureKluska!=null&&CanHear(_adventurePlayer.transform,_adventureKluska.transform,3.8f)
                &&!_adventureProgress.dogCarrying&&!_adventureProgress.dogStay;
            string line;
            if(dog&&_bookPage%3==0){
                _kluskaMotion?.OneShot("wag-tail",1.3f);
                line="Kluska wybrała „W poszukiwaniu straconej kości”. Na karcie zwrotu odciski łap. Wszystkie jej.";
            }else line=(_bookPage%3) switch {
                0=>"„Sto lat samotności”. W środku rachunek za jednoosobowe mieszkanie i sześciu współlokatorów.",
                1=>"„Proces”. Ktoś dopisał ołówkiem sygnaturę sprawy i godziny przyjęć prezesa.",
                _=>_adventureProgress.metPiotr?"Piotr oddał „Odyseję”. W rubryce „uwagi” napisał tylko „znam krótszą drogę”.":"Zakładka Piotra w „Odysei”. Na odwrocie lista zakupów. Zaczynam się martwić długością powrotu."};
            _bookPage=(_bookPage+1)%3;
            SetAdventureStatus(line);
            if(!_settings.subtitlesOnly)NightVoice(line);
            return true;
        }

        private void BuildDistributedEstateProps()
        {
            BuildParkLibrary();BuildLandingPost();
            Color enamel=new Color(.13f,.19f,.20f);
            Color concrete=new Color(.34f,.35f,.32f);
            Color amber=new Color(.58f,.33f,.12f);
            for(int i=0;i<7;i++)
            {
                float z=-43.0f-i*10.2f;
                float side=(i%2==0)?-1f:1f;
                _adventureCreateBlock("Osiedle / niski słupek",new Vector3(side*16.5f,.39f,z),
                    new Vector3(.28f,.78f,.28f),enamel,false);
                _adventureCreateBlock("Osiedle / odblask",new Vector3(side*16.5f,.58f,z-.08f),
                    new Vector3(.29f,.07f,.018f),amber,false);
                _adventureCreateBlock("Osiedle / płyta naprawcza",new Vector3(side*13.8f,.045f,z-2.6f),
                    new Vector3(1.8f,.07f,1.1f),concrete,false);
            }
            _adventureCreateBlock("Park / kosz przy alejce",new Vector3(16.0f,.45f,-83.3f),
                new Vector3(.52f,.9f,.5f),enamel,false);
            _adventureCreateBlock("Park / kosz przy stawie",new Vector3(-16.1f,.45f,-97.0f),
                new Vector3(.52f,.9f,.5f),enamel,false);
            _adventureCreateBlock("Park / donica",new Vector3(15.0f,.34f,-74.7f),
                new Vector3(1.2f,.62f,1.0f),concrete,false);
            _adventureCreateBlock("Park / donica",new Vector3(-14.6f,.34f,-108.0f),
                new Vector3(1.2f,.62f,1.0f),concrete,false);
        }

        // Ambient conversation defaults to audio. The player disabled
        // automatic world-space subtitles, which previously obstructed dialogs.
        // Explicit dialog panels, clue prompts and cutscene captions stay intact.
        private AdventureModelMotion _ambientSpeechMotion;
        private float _dogBarkCooldownUntil,_adventureNextPetAt,_adventureFootDistance;
        private bool AmbientSpeechPlaying()=>_nightPreparedPlayback&&_tts!=null?
            _tts.PreparedPlaybackActive:DeviceVoiceStatus()==4;
        private void ShowAmbientLine(Transform speaker,string line,float seconds=2.8f,bool voice=true)
            =>TryShowAmbientLine(speaker,line,seconds,voice);

        private bool TryShowAmbientLine(Transform speaker,string line,float seconds=2.8f,bool voice=true)
        {
            if(!voice||speaker==null||string.IsNullOrWhiteSpace(line)||_adventureRadioOpen||_adventureEnding)return false;
            if(_adventurePlayer!=null&&!CanHear(_adventurePlayer.transform,speaker,9f))return false;
            if(_settings.subtitlesOnly){
                if(_adventurePlayer==null||Time.unscaledTime<_adventureToastUntil)return false;
                SetAdventureStatus(speaker.gameObject.name.Split('/')[0].Trim()+": "+line);
                return true;
            }
            if(AmbientSpeechBusy()||!AmbientLineAvailable(line))return false;
            NightVoice(line,true);
            _ambientSpeechMotion?.SpeakFor(0);
            _ambientSpeechMotion=null;
            if(_adventurePlayer!=null&&speaker==_adventurePlayer.transform)_ambientSpeechMotion=_joannaMotion;
            else foreach(var actor in _estateActors.Values)
                if(actor.root!=null&&actor.root.transform==speaker){_ambientSpeechMotion=actor.motion;break;}
            return true;
        }

        private bool TryPlayKluskaBark(float gain)
        {
            float now=Time.unscaledTime;
            if(_audio==null||!_audio.AdventureSfxReady||!_sfxEnabled||now<_dogBarkCooldownUntil||
                _adventureKluska==null||AmbientSpeechBusy())return false;
            EnsureKluskaBark();
            if(_kluskaBarkClip==null||_kluskaBarkSource==null)return false;
            _kluskaBarkSource.PlayOneShot(_kluskaBarkClip,Mathf.Clamp01(gain*_settings.sfxVolume));
            _dogBarkCooldownUntil=now+3f;
            _kluskaBarkNextAt=now+UnityEngine.Random.Range(30f,46f);
            return true;
        }

        private void UpdateAdventureFootsteps(float distance,float step,bool grounded)
        {
            if(_audio==null||!_audio.AdventureSfxReady){
                _adventureFootDistance=0;return;
            }
            if(!LoboAdventureRules.AdvanceAdventureFootstep(ref _adventureFootDistance,distance,step,grounded))return;
            var at=_adventurePlayer.transform.localPosition;
            _audio.PlayAdventureStep(LoboAdventureRules.AdventureSoftSurface(at.x,at.z),distance/Mathf.Max(.001f,step)>3.5f,AmbientSpeechBusy());
        }

        private void EnsureKluskaBark()
        {
            if(_kluskaBarkSource!=null||_adventureKluska==null)return;
            _kluskaBarkSource=_adventureKluska.GetComponent<AudioSource>();
            if(_kluskaBarkSource==null)_kluskaBarkSource=_adventureKluska.AddComponent<AudioSource>();
            _kluskaBarkSource.playOnAwake=false;
            _kluskaBarkSource.loop=false;
            _kluskaBarkSource.spatialBlend=1f;
            _kluskaBarkSource.rolloffMode=AudioRolloffMode.Linear;
            _kluskaBarkSource.minDistance=.8f;
            _kluskaBarkSource.maxDistance=17f;
            _kluskaBarkSource.dopplerLevel=0f;
            if(_kluskaBarkClip!=null)return;
            const int rate=22050;
            const float length=.50f;
            int samples=Mathf.RoundToInt(rate*length);
            var data=new float[samples];
            for(int i=0;i<samples;i++)
            {
                float t=i/(float)rate;
                float envelope=0f;
                float local=-1f;
                for(int pulseIndex=0;pulseIndex<2;pulseIndex++)
                {
                    float start=.025f+pulseIndex*.26f;
                    float age=t-start;
                    if(age>=0f&&age<.17f)
                    {
                        local=age;
                        float pulse=Mathf.Clamp01(age/.018f)*Mathf.Exp(-age*12f);
                        envelope=Mathf.Max(envelope,pulse);
                    }
                }
                if(local<0f)continue;
                float frequency=145f-34f*Mathf.Clamp01(local/.17f)+8f*Mathf.Sin(local*32f);
                float phase=2f*Mathf.PI*frequency*local;
                float voice=Mathf.Sin(phase)*.62f+Mathf.Sin(phase*2.13f)*.23f+Mathf.Sin(phase*3.2f)*.11f;
                float rasp=(Mathf.Sin(t*1771f)+Mathf.Sin(t*2819f))*.025f;
                data[i]=Mathf.Clamp((voice+rasp)*envelope*.34f,-.8f,.8f);
            }
            _kluskaBarkClip=AudioClip.Create("Kluska / dwa krótkie szczeknięcia",samples,1,rate,false);
            _kluskaBarkClip.SetData(data,0);
            _kluskaBarkSource.clip=null;
            _kluskaBarkSource.volume=.72f;
        }

        private readonly GameObject[] _cinemaProps=new GameObject[3];
        private Transform _courtyardProjector;
        private int _usherStop,_operatorStop;
        private float _usherWait,_operatorWait;
        private static readonly Vector3[] UsherRoute={new Vector3(3,0,-148),new Vector3(3,0,-155),new Vector3(5,0,-155),new Vector3(5,0,-148)};
        private static readonly Vector3[] OperatorRoute={new Vector3(12,0,-156),new Vector3(12,0,-151),new Vector3(10,0,-151),new Vector3(10,0,-156)};
        private void BuildCourtyardCinema(){
            EstateActorAt("Sprzedawczyni","estate-cine-usher","Pola • bileterka",UsherRoute[0],1.62f);
            EstateActorAt("Sasiad","estate-cine-operator","Felek • kinooperator",OperatorRoute[0],1.84f);
            _usherStop=_operatorStop=1;_usherWait=_operatorWait=0;
            var gold=new Color(1,.74f,.25f);var blue=new Color(.07f,.22f,.43f);
            var night=new Color(.024f,.05f,.105f);var red=new Color(.72f,.09f,.08f);
            _adventureCreateBlock("Kino • ściana szczytowa",new Vector3(8,3,-163),new Vector3(13,6,.45f),new Color(.38f,.34f,.3f));
            _adventureCreateBlock("Ekran",new Vector3(8,3.2f,-162.72f),new Vector3(10,4,.06f),night,false);
            EstateSign("KINO POD BLOKIEM     /     OSTATNI NA KSIĘŻYCE",new Vector3(8,5.55f,-162.7f),.15f,180);
            var projector=AdventureTarget("Projektor","estate-cine-show","Projektor • seans",new Vector3(8,.72f,-157),new Vector3(.66f,1.44f,.72f),blue);
            _courtyardProjector=projector.transform;
            // Keep the walk-up target and its reach. The prop uses metre units independently of the hitbox.
            projector.GetComponent<Renderer>().enabled=false;
            var stand=new GameObject("Kabina / 7C").transform;
            stand.SetParent(_adventureRoot.transform,false);
            stand.localPosition=new Vector3(8,0,-157);stand.localRotation=Quaternion.Euler(0,180,0);
            BuildCinemaProjector(stand,false);
            for(int i=0;i<3;i++){
                _cinemaProps[i]=null;
                if((_adventureProgress.cinemaBits&(1<<i))!=0)continue;
                Vector3 pos=i==0?new Vector3(-11,.83f,-125):i==1?new Vector3(12,.83f,-128):new Vector3(-5,.83f,-152);
                _adventureCreateBlock("Skrzynka kinowa",pos-Vector3.up*.48f,new Vector3(.85f,.7f,.65f),blue);
                var prop=AdventureTarget("Rekwizyt • "+LoboAdventureRules.CinemaNames[i],"estate-cine-"+i,LoboAdventureRules.CinemaNames[i],pos,
                    i==0?new Vector3(.55f,.13f,.4f):new Vector3(.38f,.16f,.38f),i==0?night:i==1?gold:red,i==0?PrimitiveType.Cube:PrimitiveType.Cylinder);
                _cinemaProps[i]=prop;
                if(i==0)foreach(int side in new[]{-1,1})
                    ParkPart(prop.transform,"Rolka VHS",new Vector3(side*.22f,.5f,0),new Vector3(.22f,.07f,.29f),gold,PrimitiveType.Cylinder);
                if(i==1)ParkPart(prop.transform,"Trzpień",new Vector3(0,1.64f,0),new Vector3(.2f,.8f,.2f),blue,PrimitiveType.Cylinder);
                if(i==2)ParkPart(prop.transform,"Słuchawka",new Vector3(0,1.3f,0),new Vector3(1.65f,.56f,.44f),red,PrimitiveType.Sphere);
            }
        }
        private void TickCinema(){
            if(_courtyardProjector==null||_adventureProgress.finaleStarted)return;
            if(_adventurePlayer.transform.position.z> -98)return;
            UpdateIkarWalker("estate-cine-usher",UsherRoute,ref _usherStop,ref _usherWait,.8f);
            UpdateIkarWalker("estate-cine-operator",OperatorRoute,ref _operatorStop,ref _operatorWait,1.03f);
            if(_cinemaProps[1]!=null&&!_motionReduced)_cinemaProps[1].transform.Rotate(0,Time.deltaTime*130,0);

        }
        private bool TryCinema(string id){
            if(!id.StartsWith("estate-cine-"))return false;
            var p=_adventureProgress;
            if(!p.cinemaStarted){p.cinemaStarted=true;SaveAdventureProgress();}
            if(id=="estate-cine-usher"||id=="estate-cine-operator"){
                bool pola=id=="estate-cine-usher";
                if(p.cinemaBits==7){
                    string prompt=p.cinemaCuts==3?(pola?"Komisja obejrzała obie wersje. Zakazała trzeciej.":
                        "Obie wersje poszły. Cenzor zażądał trzeciej, ale bez filmu."):pola?
                        "Kluska wygryzła cenzurę. Zostały dwie końcówki. Którą puszczamy?":
                        "Telefon odbiera urząd, bączek cofa taśmę. W obu wersjach tramwaj jedzie na gapę.";
                    OpenEstateDialogue(pola?"Pola":"Felek",prompt,
                        new[]{"Podłącz telefon. Chcę zobaczyć kwit Piotra.","Zakręć bączkiem. Niech Kluska załatwi sprawę."},choice=>{
                            p.cinemaNextCut=choice+1;
                            SetAdventureStatus(pola?(choice==0?"Taśma Dwie godziny drobnych gotowa. Projektor obok 7C.":
                                "Taśma Odwołanie ustne gotowa. Projektor obok 7C."):
                                (choice==0?"Założono taśmę „Dwie godziny drobnych”. Uruchom projektor obok 7C.":
                                "Założono taśmę „Odwołanie ustne”. Uruchom projektor obok 7C."));
                            return true;
                        },true,voiceChoices:true);
                }else OpenEstateDialogue(pola?"Pola":"Felek",pola?
                    "Bilet ulgowy dla psa? Oczywiście. A pani z jakiego tytułu jest osobą towarzyszącą?":
                    "Kręciliśmy film o pierwszym tramwaju na Księżyc. Po trzech dniach zdjęć dopiero zjechał z Legnickiej.",
                    new[]{"Czego jeszcze brakuje?","Po co wam te rzeczy?"},choice=>{
                        SetAdventureStatus(choice==0?LoboAdventureRules.CinemaHint(p):pola?
                            "Kaseta z filmem, bączek za silnik. Czerwonym telefonem dzwoni cenzor, kiedy mu się nudzi.":
                            "Na VHS jest film. Bączek zastępuje silnik. A czerwonym telefonem dzwoni cenzura, jak jej się nudzi.");return false;
                    },true,voiceChoices:true);return true;
            }
            if(id=="estate-cine-show"){
                if(p.cinemaBits!=7){string hint=LoboAdventureRules.CinemaHint(p);SetAdventureStatus("Brak rekwizytu. "+hint);NightVoice(hint,true);return true;}
                if(_shot!=Interlude.None||_courtyardProjector==null)return true;
                PrepareProjection(LoboAdventureRules.NextCinemaCut(p));
                StartInterlude(Interlude.Cinema,_projectionSet);return true;
            }
            if(int.TryParse(id.Substring("estate-cine-".Length),out int i)&&LoboAdventureRules.CollectCinema(p,i)){
                _cinemaProps[i].SetActive(false);_audio?.PlayPaperFlip();
                string hint=LoboAdventureRules.CinemaHint(p);
                string status=LoboAdventureRules.CinemaNotes[i]+" "+hint;
                SetAdventureStatus(status);NightVoice(LoboAdventureRules.CinemaNotes[i],true);
                if(p.cinemaBits==7&&NarrationAllowed()&&!_settings.subtitlesOnly&&_narrationVolume>0)
                    QueueCinemaHint(status,hint);
                SaveAdventureProgress();
            }
            return true;
        }

        // The last prop can cue the projector after Asia finishes speaking.
        // Leave gameplay responsive and cancel if any other interaction supersedes it.
        private void QueueCinemaHint(string status,string hint){
            if(_adventureHud==null)return;
            float deadline=Time.unscaledTime+16f;
            UnityEngine.UIElements.IVisualElementScheduledItem wait=null;
            wait=_adventureHud.schedule.Execute(()=>{
                if(!_adventureActive||_adventureRadioOpen||_shot!=Interlude.None||_lastAdventureLine!=status||
                   Time.unscaledTime>=deadline||!NarrationAllowed()||_settings.subtitlesOnly){
                    wait.Pause();return;
                }
                if(AmbientSpeechBusy())return;
                wait.Pause();NightVoice(hint,true);
            }).Every(80);
        }

        private readonly RaycastHit[] _socialRayHits=new RaycastHit[12];
        private bool CanHear(Transform a,Transform b,float range){
            if(a==null||b==null||!a.gameObject.activeInHierarchy||!b.gameObject.activeInHierarchy)return false;
            if(a==b)return true;
            if((b.position-a.position).sqrMagnitude>range*range)return false;
            // Measure eye/ear endpoints, not the root-to-root vector displaced by
            // a constant height. Ignore each actor's own capsule, not intervening walls.
            float Height(Transform t)=>_adventureKluska!=null&&t==_adventureKluska.transform ? .38f:1.36f;
            Vector3 from=a.position+Vector3.up*Height(a),to=b.position+Vector3.up*Height(b);
            Vector3 delta=to-from;float length=delta.magnitude;
            if(length<.025f)return true;
            int hits=Physics.RaycastNonAlloc(from,delta/length,_socialRayHits,length,~0,QueryTriggerInteraction.Ignore);
            if(hits==_socialRayHits.Length)return false;
            for(int i=0;i<hits;i++){
                var hit=_socialRayHits[i].collider;
                if(hit==null||hit.transform.IsChildOf(a)||hit.transform.IsChildOf(b))continue;
                // The listening player/dog may stand between the speakers;
                // a moving body is not an acoustic wall.
                if((_adventurePlayer!=null&&hit.transform.IsChildOf(_adventurePlayer.transform))||
                   (_adventureKluska!=null&&hit.transform.IsChildOf(_adventureKluska.transform)))continue;
                return false;
            }
            return true;
        }
        private void FaceListener(Transform a,Transform b){
            var v=b.position-a.position;v.y=0;
            if(v.sqrMagnitude>.04f)a.rotation=Quaternion.RotateTowards(a.rotation,Quaternion.LookRotation(v),Time.deltaTime*195);
        }
        private void LocalExchange(string id,string replyId,ref string first,ref string reply){
            var p=_adventureProgress;
            if(id=="estate-park-ada"&&replyId=="estate-park-mirek"&&p.tramBellStage>=2){
                first="Mirek, ten dzwonek już mi się śni.";
                reply=p.tramBellStage==3?"Pan Jurek dołożył kasownik. Teraz nawet na ławce trzeba mieć bilet.":"Irena wie, czyj to dzwonek. Tylko spytaj, zanim skończy zmianę.";
            }else if(id=="estate-park-irena"&&replyId=="estate-park-ada"&&(p.streetReels&1)!=0){
                first="Linia osiemdziesiąt osiem odjechała wczoraj.";
                reply="Wiem, wsiadłam pojutrze. Kontroler jeszcze chodzi do podstawówki.";
            }else if(id=="estate-mother"&&replyId=="estate-courier"&&p.parcelChoice!=0){
                first=p.parcelChoice==1?"Zenek, moje minuty też tam są?":"Asia śpi, a kto będzie rządził spółdzielnią?";
                reply=p.parcelChoice==1?"Są. Tylko proszę je odebrać osobiście między trzynastą a trzynastą.":"Nadal Asia. Zmiany będą niezauważalne.";
            }else if(id=="estate-watch"&&replyId=="estate-halina"&&p.piotrCalls!=0){
                first=p.piotrBroadcast==1?"Halino, czemu po tym sprostowaniu ludzie nadal mówią, że Piotr ma drugą?":
                    p.piotrBroadcast==2?"Pani Halino, przecież nic nie nadawali.":"Skąd pani wie, że Piotr dzwonił do kobiety?";
                reply=p.piotrBroadcast==1?"Bo przy słowie „zmianę” przyjechała śmieciarka.":
                    p.piotrBroadcast==2?"I właśnie tę ciszę, Wiesiu, mam nagraną.":"Bo jak dzwoni do pana, to zaczyna od „Wiesiek, tylko się nie denerwuj”.";
            }else if(id=="estate-watch"&&replyId=="estate-halina"&&(p.estateClues&LoboAdventureRules.EstateHalina)!=0){
                first="Pani Halino, mówiła pani, że Piotr był tu o dziewiętnastej osiem?";
                reply="Tak. Wiem, bo o dziewiątej minucie Wiesiek wyłączył mi wizjer. Stanął pod drzwiami.";
            }else if(id=="estate-ikar-shop"&&replyId=="estate-michal"&&p.garageProof){
                first="Michał, to prawda, że w garażu trzymałeś cudze godziny?";
                reply="Godziny oddałem. Za przechowanie liczę od minuty.";
            }else if(id=="estate-cine-operator"&&replyId=="estate-cine-usher"&&p.cinemaShown){
                first="Polu, widziałaś? Kluska została do końca napisów!";
                reply="Felku, siedziałeś na jej smyczy.";
            }else if(id=="estate-wanda"&&replyId=="estate-bronka"&&p.covenVerdict!=0){
                first="Bronka, wpisałaś wynik głosowania?";
                reply=p.covenVerdict==1?"Tak. Lidka oddała paragon i zażądała pokwitowania.":"Nie. Mamy nową protokolantkę. Niech Asia pisze.";
            }else if(id=="estate-bombel"&&replyId=="estate-neighbor"&&_adventureKluska!=null&&CanHear(_adventureKluska.transform,_adventurePlayer.transform,3)){
                first="Czy ten pies wyczuje, co mam w kieszeni?";
                reply="Bombel, ja to z balkonu wyczuwam. A mam katar.";
            }
        }
        private Transform _evidencePhone,_counterLoaf,_registeredLetter;
        private AdventureModelMotion _socialLeadMotion,_socialReplyMotion;
        private Transform ConversationObject(int kind)
        {
            Transform root=kind==1?_counterLoaf:kind==2?_registeredLetter:_evidencePhone;
            if(root!=null)return root;
            root=new GameObject("Osiedle / rekwizyt rozmowy").transform;
            root.SetParent(_adventureRoot.transform,false);
            var paper=new Color(.94f,.87f,.68f);
            var ink=new Color(.08f,.12f,.16f);
            if(kind==1){
                _counterLoaf=root;
                ParkPart(root,"Żytni",Vector3.zero,new Vector3(.255f,.122f,.142f),new Color(.72f,.35f,.09f),PrimitiveType.Sphere);
                for(int i=-1;i<=1;i++)
                    ParkPart(root,"Nacięcie",new Vector3(i*.057f,.044f,.017f),new Vector3(.017f,.027f,.084f),paper,PrimitiveType.Sphere).transform.localRotation=Quaternion.Euler(16,26,0);
            }else if(kind==2){
                _registeredLetter=root;
                ParkPart(root,"Polecony",Vector3.zero,new Vector3(.215f,.123f,.007f),paper);
                ParkPart(root,"Znaczek",new Vector3(-.077f,.033f,.005f),new Vector3(.034f,.038f,.002f),new Color(.69f,.19f,.15f));
                for(int i=0;i<3;i++)
                    ParkPart(root,"Adres",new Vector3(.018f,-i*.012f,.005f),new Vector3(.104f-i*.013f,.004f,.002f),ink);
            }else{
                _evidencePhone=root;
                ParkPart(root,"Dyktafon",Vector3.zero,new Vector3(.079f,.151f,.014f),ink);
                ParkPart(root,"Ekran",Vector3.forward*.008f,new Vector3(.069f,.128f,.003f),new Color(.13f,.61f,.72f));
                ParkPart(root,"REC",new Vector3(0,-.041f,.011f),new Vector3(.021f,.021f,.005f),new Color(.95f,.11f,.05f),PrimitiveType.Sphere);
            }
            root.gameObject.SetActive(false);
            return root;
        }

        private void ActExchange(string id,AdventureModelMotion actor,AdventureModelMotion listener,
            Transform partner,float length)
        {
            if(actor==null)return;
            actor.FilmLookAt(partner,.77f);
            actor.SpeakFor(_settings.subtitlesOnly?length:0f);
            int kind=id=="estate-shop"||id=="estate-park-shop"?1:
                id=="estate-courier"||id=="estate-mother"?2:
                id=="estate-park-mirek"||id=="estate-neighbor"||id=="estate-halina"?0:-1;
            if(kind>=0){
                var prop=ConversationObject(kind);
                actor.PresentToNeighbour(prop,length,kind==0);
                if(prop.gameObject.activeSelf)listener?.FilmLookAt(prop,.85f);
            }else actor.Acknowledge();
            listener?.Acknowledge();
        }

        private void EndExchangePose()
        {
            _socialLeadMotion?.FinishExchange();_socialReplyMotion?.FinishExchange();
            _socialLeadMotion=_socialReplyMotion=null;
        }

        private bool TryStartResidentConversation(){
            if(_settings.subtitlesOnly?Time.unscaledTime<_adventureToastUntil:!NarrationAllowed()||AmbientSpeechBusy())return false;
            int start=UnityEngine.Random.Range(0,ResidentPairs.GetLength(0));
            for(int pass=0;pass<2;pass++)
            for(int n=0;n<ResidentPairs.GetLength(0);n++){
                int i=(start+n)%ResidentPairs.GetLength(0);
                if(pass==0?i==_lastSocialExchange:i!=_lastSocialExchange)continue;
                if(!_estateActors.TryGetValue(ResidentPairs[i,0],out var a)||a.root==null||
                   !_estateActors.TryGetValue(ResidentPairs[i,1],out var b)||b.root==null)continue;
                var one=a.root.transform;var two=b.root.transform;var asia=_adventurePlayer.transform;
                if(!LoboAdventureRules.ResidentPairDistance(Vector3.Distance(one.position,two.position))||
                    !CanHear(asia,one,8)||!CanHear(asia,two,9)||!CanHear(one,two,6.5f))continue;
                float now=Time.unscaledTime;
                string first=ResidentPairs[i,2],reply=ResidentPairs[i,3];
                LocalExchange(ResidentPairs[i,0],ResidentPairs[i,1],ref first,ref reply);
                if(!CanSpeakAmbient(first,now)||!CanSpeakAmbient(reply,now)){
                    first=ResidentPairs[i,2];reply=ResidentPairs[i,3];
                }
                if(!CanSpeakAmbient(first,now)||!CanSpeakAmbient(reply,now))continue;
                float seconds=Mathf.Clamp(1.25f+first.Length*.065f,3.2f,9f);
                if(!TryShowAmbientLine(one,first,seconds,true))continue;
                FinishStreetGesture();
                _socialFirst=one;_socialReplySpeaker=two;_lastSocialExchange=i;_socialReplyLine=reply;
                _ambientLastPlayed[first]=now;
                if(first=="Czy ten pies wyczuje, co mam w kieszeni?")_kluskaMotion?.OneShot("wag-tail",.9f);
                _socialLeadMotion=a.motion;_socialReplyMotion=b.motion;
                b.motion?.FilmLookAt(one);
                ActExchange(ResidentPairs[i,0],a.motion,b.motion,two,seconds);
                _socialReplyAt=Time.unscaledTime+seconds;
                if(_settings.subtitlesOnly)_socialReplyAt=Mathf.Max(_adventureToastUntil+.1f,_socialReplyAt);
                _conversationUntil=_socialReplyAt;
                _socialVoiceDeadline=now+28f; // bounded recovery for a stuck browser audio element
                _socialNextAt=_socialVoiceDeadline;_socialCheckAt=now;
                return true;
            }
            return false;
        }
        private void UpdateAmbientSocialLife(){
            if(!_adventureActive||_adventurePlayer==null)return;
            float now=Time.unscaledTime;
            if(_postSlip!=null&&(_slipAmount>0||now<_slipOutUntil)){
                _slipAmount=Mathf.MoveTowards(_slipAmount,now<_slipOutUntil?1:0,Time.deltaTime*2.7f);
                float show=Mathf.SmoothStep(0,1,_slipAmount);
                _postSlip.localPosition=new Vector3(0,.102f+show*.043f,.148f+.105f*show);
                _postSlip.localRotation=Quaternion.Euler(-22f+show*18f,0,show*9);
            }
            if(_bookDoor!=null&&(_bookAngle>0||now<_bookOpenUntil)){
                _bookAngle=Mathf.MoveTowards(_bookAngle,now<_bookOpenUntil?1:0,Time.deltaTime*1.6f);
                _bookDoor.localRotation=Quaternion.Euler(0,-105*Mathf.SmoothStep(0,1,_bookAngle),0);
            }
            if(_adventureRadioOpen||_adventureEnding||_parkFightActive){
                FinishStreetGesture();
                if(_socialFirst!=null)CancelAmbientConversation();
                return;
            }
            if(_ambientSpeechMotion!=null){
                _ambientSpeechMotion.SpeakFor(AmbientSpeechPlaying()?.15f:0f);
                if(!AmbientSpeechBusy())_ambientSpeechMotion=null;
            }
            var listener=_adventurePlayer.transform;
            if(_streetGestureA!=null&&(now>=_streetGestureUntil||_socialFirst!=null||
                !_streetGestureA.gameObject.activeInHierarchy||_streetGestureB==null||
                (_streetGestureA.position-listener.position).sqrMagnitude>49f))
                FinishStreetGesture();
            if(_streetGestureA!=null){FaceListener(_streetGestureA,_streetGestureB);FaceListener(_streetGestureB,_streetGestureA);}
            float z=listener.localPosition.z;
            int area=z>20?0:z>-20?1:z>-38?2:z>-71?3:z>-112?4:z>-131?5:z>-148?6:7;
            if(area!=_socialDistrict){
                _socialDistrict=area;
                if(_socialFirst==null)_socialNextAt=now+3.5f;
            }
            if(_socialFirst!=null&&_socialReplySpeaker!=null){
                // Keep both participants facing each other while loading/playing.
                // The old fixed text-based timer cut slower speech before the reply.
                if(!_socialFirst.gameObject.activeInHierarchy||!_socialReplySpeaker.gameObject.activeInHierarchy){
                    CancelAmbientConversation();return;
                }
                FaceListener(_socialFirst,_socialReplySpeaker);FaceListener(_socialReplySpeaker,_socialFirst);
                if(now>=_socialCheckAt){
                    _socialCheckAt=now+.35f;
                    if(!CanHear(listener,_socialReplySpeaker,9)||!CanHear(listener,_socialFirst,10)||
                        !CanHear(_socialFirst,_socialReplySpeaker,9)){
                        CancelAmbientConversation();_socialNextAt=now+3;return;
                    }
                }
                bool busy=AmbientSpeechBusy();
                if(now>=_socialVoiceDeadline&&busy){CancelAmbientConversation();return;}
                if(_socialReplyLine!=null){
                    if(LoboAdventureRules.AmbientTurnReady(now,_socialReplyAt,busy)&&
                        (!_settings.subtitlesOnly||now>=_adventureToastUntil)){
                        // Release the lead's prop before the partner can take a
                        // shared phone/envelope, avoiding overlapping IK ownership.
                        _socialLeadMotion?.FinishExchange();
                        _socialLeadMotion?.FilmLookAt(_socialReplySpeaker);
                        float seconds=Mathf.Clamp(1.3f+_socialReplyLine.Length*.069f,3.4f,10f);
                        if(!TryShowAmbientLine(_socialReplySpeaker,_socialReplyLine,seconds,true)){
                            CancelAmbientConversation();return;
                        }
                        ActExchange(ResidentPairs[_lastSocialExchange,1],_socialReplyMotion,_socialLeadMotion,_socialFirst,seconds);
                        _ambientLastPlayed[_socialReplyLine]=now;
                        _conversationUntil=now+seconds;
                        if(_settings.subtitlesOnly)_conversationUntil=Mathf.Max(_adventureToastUntil+.1f,_conversationUntil);
                        _socialVoiceDeadline=now+28f;_socialNextAt=_socialVoiceDeadline;
                        _socialReplyLine=null;
                    }
                    return;
                }
                if(!LoboAdventureRules.AmbientTurnReady(now,_conversationUntil,busy))return;
                EndExchangePose();_socialFirst=_socialReplySpeaker=null;
                _socialNextAt=now+UnityEngine.Random.Range(10f,17f);
            }
            if(now>=_socialNextAt&&!TryStartResidentConversation()){
                _socialNextAt=now+2.5f;
                if(now<_nextQuip)TryStreetGesture(now,listener);
                if(now>=_nextQuip&&now>=_adventureToastUntil&&(_settings.subtitlesOnly||NarrationAllowed()&&!AmbientSpeechBusy())){
                    string line="";
                    var p=_adventureProgress;
                    var dog=_adventureKluska!=null&&CanHear(listener,_adventureKluska.transform,3.8f);
                    if(p.metPiotr){
                        // Never talk as if the search is still ongoing after finding Piotr.
                        if(dog){
                            string ending="Piotr odnaleziony. Kluska, teraz tropimy ten legendarny chleb. Podobno był po niego.";
                            if(CanSpeakAmbient(ending,now))line=ending;
                            else if(CanSpeakAmbient("Znalazłaś go, Kluska. Teraz jeszcze powiedz mi, gdzie on zostawił chleb.",now))
                                line="Znalazłaś go, Kluska. Teraz jeszcze powiedz mi, gdzie on zostawił chleb.";
                        }
                    }else{
                        if(dog&&!p.dogStay&&!p.dogCarrying&&LoboAdventureRules.ActiveScent(p)==""){
                            string aside=area switch {
                                1 when !p.powerRestored=>"Kluska, węsz za bezpiecznikiem. Ja tu czuję tylko zwarcie i kawę sprzed reformy.",
                                2 when p.garageUnlocked&&listener.localPosition.x>4=>"Michał ma klucz do wszystkiego. Do własnego garażu akurat szyfr.",
                                5 when (p.parishEvidence&1)!=0=>"Nie patrz tak. Znicz kupił Piotr, a ciebie interesuje tylko parówka.",
                                6 when listener.localPosition.x>3=>"Kluska, tu się mówi szeptem. Ty też. Zwłaszcza do gołębi.",
                                7 when listener.localPosition.x< -3&&!p.parishOpen=>"Ja sprawdzę szafki. Ty sprawdź, dlaczego na wadze są ślady łap.",
                                _=>""};
                            if(CanSpeakAmbient(aside,now)){line=aside;_kluskaMotion?.OneShot("wag-tail",1.3f);}
                        }
                        if(line.Length==0){
                            int start=UnityEngine.Random.Range(0,JoannaQuips.Length);
                            for(int n=0;n<JoannaQuips.Length;n++){
                                string candidate=JoannaQuips[(start+n)%JoannaQuips.Length];
                                if(!dog&&candidate.StartsWith("Kluska",StringComparison.Ordinal))continue;
                                if(CanSpeakAmbient(candidate,now)){line=candidate;break;}
                            }
                        }
                    }
                    if(line.Length>0&&TryShowAmbientLine(listener,line,4.6f,true)){
                        _ambientLastPlayed[line]=now;
                        _nextQuip=now+UnityEngine.Random.Range(34f,50f);_socialNextAt=now+7;
                    }else _nextQuip=now+12f; // silence is better than immediately repeating a joke
                }
            }
            if(_kluskaBarkNextAt<=0f)_kluskaBarkNextAt=now+UnityEngine.Random.Range(21f,33f);
            if(now>=_kluskaBarkNextAt&&_sfxEnabled&&!_adventureEnding)
            {
                var progress=_adventureProgress;
                if(_socialFirst!=null||progress.dogStay||progress.dogCarrying||LoboAdventureRules.ActiveScent(progress)!=""||
                   _adventureKluska==null||!CanHear(listener,_adventureKluska.transform,5.5f)||!TryPlayKluskaBark(.25f))
                    _kluskaBarkNextAt=now+5f;
            }
        }

        private void CancelAmbientConversation(){
            _ambientSpeechMotion?.SpeakFor(0);_ambientSpeechMotion=null;
            FinishStreetGesture();EndExchangePose();
            if(_socialFirst!=null||_socialReplySpeaker!=null)NightVoice();
            _socialReplyLine=null;_socialFirst=_socialReplySpeaker=null;_socialReplyAt=_conversationUntil=_socialVoiceDeadline=0;
            _socialNextAt=Time.unscaledTime+15f;
        }

        private void ClearAdventureSocialLife()
        {
            _ambientSpeechMotion?.SpeakFor(0);_ambientSpeechMotion=null;
            _dogBarkCooldownUntil=_adventureNextPetAt=_adventureFootDistance=0;
            EndExchangePose();
            _postSlip=_bookDoor=_evidencePhone=_counterLoaf=_registeredLetter=null;
            if(_kluskaBarkSource!=null)_kluskaBarkSource.Stop();
            if(_kluskaBarkClip!=null)Destroy(_kluskaBarkClip);
            _kluskaBarkSource=null;_kluskaBarkClip=null;
            _socialReplyLine=null;_socialFirst=_socialReplySpeaker=null;_nextQuip=_conversationUntil=_socialCheckAt=_socialVoiceDeadline=0;_socialDistrict=-1;
            FinishStreetGesture();_streetGestureNext=0f;_socialNextAt=0f;_socialReplyAt=0f;_kluskaBarkNextAt=0f;_lastSocialExchange=-1;_ambientLastPlayed.Clear();
        }
    }
}
