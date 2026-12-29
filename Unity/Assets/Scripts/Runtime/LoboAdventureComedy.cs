using UnityEngine;

namespace Lobo.UnityRuntime
{
    // Optional park encounters, deliberately independent of the investigation's five clues.
    public sealed partial class LoboUnityShell
    {
        private Transform _accordionRoot,_accordionLeft,_accordionRight,_accordionBellows;
        private AudioSource _accordionSource;
        private AudioClip _accordionClip;
        private float _accordionUntil,_accordionNextAt,_parkFightAt;
        private int _parkFightBeat;
        private bool _parkFightActive;
        private Vector3 _parkFightAHome,_parkFightBHome;
        private static readonly Vector3 BuskerHome=new Vector3(12.1f,0,-89.1f);
        // Keep both actors outside the fountain's solid 1.2m radius, including
        // their approach animation and recoil. They still share the same park encounter.
        private static readonly Vector3 FightAHome=new Vector3(-11.9f,0,-89.6f);
        private static readonly Vector3 FightBHome=new Vector3(-10.55f,0,-89.6f);

        private GameObject AccordionPart(Transform parent,string title,Vector3 position,Vector3 size,Color tone,PrimitiveType shape=PrimitiveType.Cube)
        {
            var go=GameObject.CreatePrimitive(shape);go.name=title;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=size;
            var c=go.GetComponent<Collider>();if(c!=null)c.enabled=false;
            go.GetComponent<Renderer>().sharedMaterial=EstateMaterial(tone);return go;
        }
        private static readonly string[] CovenNames={"Wanda","Bronka","Lidka"};
        private static readonly string[] CovenIds={"estate-wanda","estate-bronka","estate-lidka"};
        private readonly Transform[] _covenSparks=new Transform[9];
        private Transform _covenPot;
        private Light _covenLight;
        private float _nextCovenBeat;
        private int _covenBeat;

        private void BuildCoven(){
            Vector3 center=new Vector3(-14.65f,0,-144.65f);
            var night=new Color(.085f,.06f,.135f);
            var brass=new Color(.69f,.41f,.16f);
            var hues=new[]{new Color(.44f,.13f,.26f),new Color(.12f,.4f,.33f),new Color(.28f,.18f,.55f)};
            var assets=new[]{"Halina","Tesciowa","Sprzedawczyni"};
            for(int i=0;i<3;i++){
                string id=CovenIds[i];
                var pos=center+new Vector3((i-1)*2.12f,0,i==1?-2.25f:-.58f);
                EstateActorAt(assets[i],id,CovenNames[i]+" / rada sabatu",pos,1.58f+i*.075f);
                if(!_estateActors.TryGetValue(id,out var witch))continue;
                var root=witch.root.transform;
                root.rotation=Quaternion.LookRotation(center-pos);
                Transform anchor=root;
                foreach(var bone in root.GetComponentsInChildren<Transform>(true))
                    if(bone.name=="Head"){anchor=bone;break;}
                var hat=FoxLoft(anchor,"Sabat / kapelusz "+CovenNames[i],Vector3.zero,
                    new[]{Vector3.zero,Vector3.up*.034f,Vector3.up*.058f,Vector3.up*.139f,Vector3.up*.29f,new Vector3(.012f,.45f,0),new Vector3(.04f,.51f,0)},
                    new[]{new Vector2(.37f,.33f),new Vector2(.39f,.35f),new Vector2(.18f,.17f),new Vector2(.16f,.15f),new Vector2(.115f,.11f),new Vector2(.062f,.06f),new Vector2(.008f,.009f)},
                    new[]{night,hues[i],brass},(r,s)=>r==2?1:r==1&&s%4==0?2:0);
                float unit=Mathf.Max(.001f,Mathf.Abs(anchor.lossyScale.x));
                hat.localPosition=Vector3.up*(anchor==root?1.52f+i*.075f:.16f)/unit;
                hat.localScale=Vector3.one/unit;
                hat.localRotation=Quaternion.Euler(-5,0,(i-1)*12);
                var broom=ParkPart(root,"Miotła służbowa",new Vector3(.46f,.81f,0),new Vector3(.032f,.78f,.032f),brass,PrimitiveType.Cylinder);
                broom.transform.localRotation=Quaternion.Euler(0,0,9);
                FoxLoft(root,"Wiązka brzozowa",new Vector3(.56f,0,0),
                    new[]{Vector3.zero,Vector3.up*.24f,Vector3.up*.39f},
                    new[]{new Vector2(.147f,.09f),new Vector2(.073f,.05f),new Vector2(.032f,.026f)},
                    new[]{brass,night},(r,s)=>s%3==0?1:0,12);
            }
            _covenPot=FoxLoft(_adventureRoot.transform,"Kocioł / czynsz za wieczność",center,
                new[]{Vector3.up*.1f,Vector3.up*.19f,Vector3.up*.42f,Vector3.up*.61f,Vector3.up*.67f,Vector3.up*.71f},
                new[]{Vector2.one*.24f,Vector2.one*.42f,Vector2.one*.53f,Vector2.one*.43f,Vector2.one*.5f,Vector2.one*.48f},
                new[]{night,brass},(r,s)=>r==4?1:0,24);
            var col=_covenPot.gameObject.AddComponent<CapsuleCollider>();col.radius=.48f;col.center=Vector3.up*.39f;col.height=.85f;
            var target=_covenPot.gameObject.AddComponent<LoboAdventureInteractable>();target.Id="estate-coven";target.Prompt="Sabat / protokół z kotła";
            var flame=GraphicsEmissive("sabat",new Color(.23f,.93f,.69f),1.25f);
            FxPart(_covenPot,"Wywar / mięta",PrimitiveType.Cylinder,Vector3.up*.72f,new Vector3(.84f,.012f,.84f),flame);
            for(int i=0;i<_covenSparks.Length;i++)
                _covenSparks[i]=FxPart(_covenPot,"Iskra",PrimitiveType.Sphere,Vector3.up*.77f,Vector3.one*.036f,flame).transform;
            var glow=new GameObject("Zielona łuna");glow.transform.SetParent(_covenPot,false);glow.transform.localPosition=Vector3.up*1.14f;
            _covenLight=glow.AddComponent<Light>();_covenLight.color=new Color(.38f,1,.75f);_covenLight.range=5;
            _covenLight.shadows=LightShadows.None;_covenLight.enabled=false;_estatePoolLights.Add(_covenLight);
            _nextCovenBeat=0;_covenBeat=0;
        }
        private void TickCoven(float now){
            if(_covenPot==null)return;
            float distance=(_adventurePlayer.transform.position-_covenPot.position).sqrMagnitude;
            if(distance>500)return;
            float time=_motionReduced?0:now;
            _covenLight.intensity=_adventureProgress.covenVerdict!=0?.72f:1.55f+.21f*Mathf.Sin(time*4);
            for(int i=0;i<_covenSparks.Length;i++){
                float h=Mathf.Repeat(i*.618f+time*.49f,1);
                float a=i*2.4f+time*.79f;
                _covenSparks[i].localPosition=new Vector3(.33f*Mathf.Cos(a),.75f+h*.84f,.33f*Mathf.Sin(a));
                _covenSparks[i].localScale=Vector3.one*(.055f*(1-h));
            }
            if(distance>81||now<_nextCovenBeat||_adventureRadioOpen)return;
            _nextCovenBeat=now+4;
            if(_estateActors.TryGetValue(CovenIds[_covenBeat++%3],out var witch))witch.motion?.OneShot("wave",.95f);
            if(_adventureKluska!=null&&!_adventureProgress.dogStay&&(_adventureKluska.transform.position-_covenPot.position).sqrMagnitude<5)
                _kluskaMotion?.OneShot("eat",1);
        }
        private bool CovenInteraction(string id){
            var p=_adventureProgress;
            int witness=System.Array.IndexOf(CovenIds,id);
            if(witness>=0){
                string line=witness switch{
                    0=>"Wróżę z fusów po zebraniu wspólnoty. Miotła z paragonem odleciała po mnie.",
                    1=>"Ja lecę ostatnia. Gaszę znicze, zamykam bramę i nastawiam budzik nieboszczykom na kontrolę obecności.",
                    _=>"Paragon Piotra leciał przed Bronką. Na Gądowie nawet papier ma pierwszeństwo przed lokatorem."
                };
                OpenEstateDialogue(CovenNames[witness]+" / Sabat Gądowski",line,new[]{"Zapisz zeznanie","A jak tu z parkowaniem?"},choice=>{
                    if(choice==0){
                        SetAdventureStatus(LoboAdventureRules.RecordCovenWitness(p,witness));
                    }else SetAdventureStatus(witness==0?"Jedna miotła na lokal. Drugą muszę trzymać na balkonie.":witness==1?"Straż założyła blokadę na brzozę. Przeszłam na grabie.":"Nie parkuję. Od trzech lat krążę nad Legnicką.");
                    return true;
                });return true;
            }
            if(id!="estate-coven")return false;
            if(p.covenVerdict!=0){SetAdventureStatus(LoboAdventureRules.CovenResult(p));return true;}
            if(p.covenClues!=7){SetAdventureStatus("Sabat • kto przewiózł paragon Piotra? Zapytaj trzy czarownice o kolejność lotów.");return true;}
            OpenEstateDialogue("Sabat • ostatnie głosowanie","Paragon leciał po Wandzie i przed Bronką. Każda leciała raz. Która miała paragon?",CovenNames,i=>{
                if(!LoboAdventureRules.JudgeCoven(p,i))return false;
                SetAdventureStatus(LoboAdventureRules.CovenResult(p));_audio?.PlayStamp();
                _kluskaMotion?.OneShot(p.covenVerdict==1?"wag-tail":"eat",1);return true;
            });return true;
        }

        private const string GymLifter="estate-gym-lutek",GymWatch="estate-gym-roman";
        private const string GymRice="estate-gym-one",GymPlaster="estate-gym-two";

        private void BuildParkGym()
        {
            EstateActorAt("Dozorca",GymLifter,"Lutek „Lewarek”",new Vector3(-5.3f,0,-78.8f),1.89f);
            EstateActorAt("Sasiad",GymWatch,"Roman „Wizjer”",new Vector3(-6.3f,0,-93.55f),1.73f);
            if(_estateActors.TryGetValue(GymLifter,out var lifter))lifter.root.transform.localRotation=Quaternion.Euler(0,55,0);
            if(_estateActors.TryGetValue(GymWatch,out var watch))watch.root.transform.localRotation=Quaternion.Euler(0,40,0);
            var bar=YardProp("GymBar",_adventureRoot.transform,new Vector3(-6.45f,0,-79.82f),-15);
            if(bar!=null){
                var hit=bar.gameObject.AddComponent<BoxCollider>();
                hit.center=Vector3.up*.226f;hit.size=new Vector3(1.62f,.452f,.43f);
                var tag=bar.gameObject.AddComponent<LoboAdventureInteractable>();
                tag.Id="estate-gym-bar";tag.Prompt="Sztanga • tabliczka znamionowa";
                bar.name="Sztanga KS Dźwig";
            }
            if(_adventureProgress.gymStage!=0)BuildGymTins();
        }

        // Built once, either when Lutek hands over the case or when reloading the park.
        private void BuildGymTins()
        {
            void Tin(int bands,string id,float z){
                var tin=YardProp("GymTin"+bands,_adventureRoot.transform,new Vector3(-8.04f,0,z));
                if(tin==null)return;
                var hit=tin.gameObject.AddComponent<BoxCollider>();
                hit.center=Vector3.up*.2f;hit.size=new Vector3(.3f,.4f,.3f);
                var tag=tin.gameObject.AddComponent<LoboAdventureInteractable>();
                tag.Id=id;tag.Prompt=bands==1?"Puszka • jeden pasek":bands==2?"Puszka • dwa paski":"Puszka • trzy paski";
                tin.name=tag.Prompt;
                if(id==LoboAdventureRules.GymTin)_adventureClueTargets.Add(tag);
            }
            Tin(1,GymRice,-102.9f);
            if(_adventureProgress.gymStage==LoboAdventureRules.GymSearch)Tin(3,LoboAdventureRules.GymTin,-104.2f);
            Tin(2,GymPlaster,-105.5f);
        }

        private bool TryParkGym(string id)
        {
            var p=_adventureProgress;
            if(id=="estate-gym-bar"){
                SetAdventureStatus(p.gymStage==LoboAdventureRules.GymHelp?
                    "Dyżury Lutka • poniedziałek, środa, piątek. Fortepiany wyłącznie w duecie.":
                    p.gymStage==LoboAdventureRules.GymMedal?"Rekord klubu • złoto w kategorii do czterech pięter. Winda poza konkursem.":
                    "KS Dźwig • 80 kg. Po legalizacji w warzywniaku 79,98 kg. Reszta będzie w koperku.");
                return true;
            }
            if(id==GymWatch){
                bool clue=p.gymStage==LoboAdventureRules.GymSearch;
                OpenEstateDialogue("Roman „Wizjer”",p.blindWatch?
                    "Asia, ścisz psa. Rozpracowuję człowieka, który co rano wychodzi w dwóch różnych skarpetach.":
                    "Trzydzieści lat w dochodzeniówce. Teraz siedzę w oknie i wreszcie mam wgląd w całość.",
                    new[]{clue?"Widział pan puszkę Lutka?":"Kogo pan dziś obserwuje?","A kto obserwuje pana?","Po co panu ta lornetka?"},choice=>{
                        if(choice==1){
                            bool first=LoboAdventureRules.RecordBlindWatch(p);
                            if(first)_audio?.PlayStamp();
                            SetAdventureStatus(first?"Roman: Matka. Mieszka naprzeciwko. Wczoraj zażądała, żebym się cieplej ubrał. Morsem. Roletą.":
                                "Roman: Dwa krótkie, długa, dwa krótkie. Znowu nie założyłem czapki.");
                            return false;
                        }
                        if(choice==2){
                            SetAdventureStatus("Roman: Odwracam ją, jak przychodzi rachunek za ogrzewanie. Wtedy da się na niego patrzeć.");
                            return false;
                        }
                        if(!clue){
                            SetAdventureStatus("Roman: Teścia z jamnikiem. Od kwadransa udają, że to drugi chce jeszcze pospacerować.");
                            return false;
                        }
                        LoboAdventureRules.HearGymWitness(p);
                        SetAdventureStatus("Roman: Zachodnia ławka przed wyjściem na cmentarz. Trzy złote paski, jak na dresie jego świadka ze ślubu.");
                        return true;
                    });
                return true;
            }
            if(id==GymRice||id==GymPlaster){
                SetAdventureStatus(id==GymRice?"Ryż. Na odwrocie „W razie zalania wsypać telefon”.":
                    "Gładź szpachlowa. Jedyna masa na osiedlu, którą da się zrobić w weekend.");
                return true;
            }
            if(id==LoboAdventureRules.GymTin){
                var tin=_adventureFocus.gameObject;
                bool dogHere=_adventureKluska!=null&&(_adventureKluska.transform.position-tin.transform.position).sqrMagnitude<2.25f;
                if(!LoboAdventureRules.TakeGymTin(p,id,dogHere)){
                    SetAdventureStatus("Brak etykiety. Roman widział puszkę. Możesz też wydać Klusce komendę „Szukaj • Kreatyna” i zaczekać przy ławce.");
                    return true;
                }
                tin.SetActive(false);
                if(dogHere)_kluskaMotion?.OneShot("wag-tail",1.3f);
                _audio?.PlayStamp();
                SetAdventureStatus("Pod spodem wydrapane „Lutek, III piętro, bez windy”. Zanieś puszkę pod sztangę przy wejściu do parku.");
                return true;
            }
            if(id!=GymLifter)return false;
            if(p.gymStage==LoboAdventureRules.GymReturn){
                OpenEstateDialogue("Lutek „Lewarek”","Moja! Jak ci się odwdzięczyć? Mam wolne ręce, a każda po kursie BHP.",
                    new[]{"Pomóż sąsiadom wnosić zakupy.","Zróbmy ci medal z nakrętki."},i=>{
                        if(!LoboAdventureRules.CloseGym(p,i==0?LoboAdventureRules.GymHelp:LoboAdventureRules.GymMedal))return false;
                        _audio?.PlayStamp();_joannaMotion?.OneShot("wave",1);
                        SetAdventureStatus(LoboAdventureRules.GymNote(p));return true;
                    });
            }else if(p.gymStage==0||p.gymStage==LoboAdventureRules.GymSearch){
                OpenEstateDialogue("Lutek „Lewarek”",p.gymStage==0?
                    "Wniosłem wersalkę na ósme. Wracam, a po kreatynie ani śladu. Po człowieku, co miał trzymać drzwi, też.":
                    "Wiesz, co jest cięższe od wersalki? Druga połowa wersalki. Sąsiad sobie przypomniał, że to narożnik.",
                    new[]{"Sprawdzę, co widział Roman.","Daj Klusce powąchać torbę.","Ile bierzesz na klatę?"},i=>{
                        if(i==2){SetAdventureStatus("Lutek: Na klatę dwie stówy. Na klatkę trzy, bo schody kręcone.");return false;}
                        if(LoboAdventureRules.BeginGym(p))BuildGymTins();
                        if(i==1&&LoboAdventureRules.TrackErrand(p,LoboAdventureRules.GymTin)){
                            _kluskaMotion?.OneShot("eat",1);
                            SetAdventureStatus("Kluska łapie zapach. Pójdź za nią do ławki po zachodniej stronie parku.");
                        }else SetAdventureStatus(LoboAdventureRules.GymNote(p));
                        return true;
                    });
            }else{
                OpenEstateDialogue("Lutek „Lewarek”",LoboAdventureRules.GymNote(p),
                    new[]{"Co teraz trenujesz?"},i=>{
                        SetAdventureStatus(p.gymStage==LoboAdventureRules.GymHelp?
                            "Lutek: Znoszenie. Najpierw zakupów, potem uwag pani Ireny.":
                            "Lutek: Podnoszenie na duchu. Dzisiaj dwie serie po dziesięciu lokatorów.");
                        return true;
                    });
            }
            return true;
        }

        private void BuildParkComedy()
        {
            BuildCoven();
            BuildParkGym();
            // Individual musicians with a fictional, voluntary five-zloty busking tip.
            EstateActorAt("Bombel","estate-park-leon","Leon / akordeonista",BuskerHome,1.77f);
            EstateActorAt("Sasiad","estate-park-marek","Marek / drugi głos",BuskerHome+new Vector3(1.25f,0,.4f),1.74f);
            EstateActorAt("Michal","estate-park-janusz","Janusz / właściciel siatki",FightAHome,1.77f);
            EstateActorAt("Dozorca","estate-park-waldek","Waldek / ekspert od bułek",FightBHome,1.74f);
            if(_estateActors.TryGetValue("estate-park-leon",out var musician)){
                _accordionRoot=new GameObject("Akordeon / instrument Leona").transform;
                _accordionRoot.SetParent(musician.root.transform,false);_accordionRoot.localPosition=new Vector3(0,1.02f,.30f);
                var black=new Color(.085f,.075f,.079f);var red=new Color(.46f,.08f,.095f);var white=new Color(.86f,.83f,.72f);var silver=new Color(.48f,.50f,.47f);
                _accordionLeft=new GameObject("Akordeon / basy").transform;_accordionLeft.SetParent(_accordionRoot,false);
                _accordionRight=new GameObject("Akordeon / klawiatura").transform;_accordionRight.SetParent(_accordionRoot,false);
                _accordionLeft.localPosition=new Vector3(-.25f,0,0);_accordionRight.localPosition=new Vector3(.25f,0,0);
                AccordionPart(_accordionLeft,"Obudowa basów",Vector3.zero,new Vector3(.14f,.37f,.14f),red);
                AccordionPart(_accordionRight,"Obudowa klawiatury",Vector3.zero,new Vector3(.16f,.37f,.14f),red);
                AccordionPart(_accordionRight,"Płyta klawiatury",new Vector3(.005f,0,.081f),new Vector3(.14f,.34f,.023f),white);
                for(int i=0;i<10;i++){
                    float y=-.148f+i*.030f;AccordionPart(_accordionRight,"Klawisz",new Vector3(.019f,y,.100f),new Vector3(.115f,.025f,.022f),white);
                    if(i%3!=1)AccordionPart(_accordionRight,"Czarny klawisz",new Vector3(-.022f,y+.014f,.12f),new Vector3(.05f,.015f,.025f),black);
                }
                for(int i=0;i<4;i++)for(int j=0;j<3;j++)AccordionPart(_accordionLeft,"Przycisk basu",new Vector3(-.044f+j*.044f,-.12f+i*.075f,.09f),new Vector3(.026f,.026f,.02f),white,PrimitiveType.Sphere);
                _accordionBellows=new GameObject("Akordeon / miech").transform;_accordionBellows.SetParent(_accordionRoot,false);
                AccordionPart(_accordionBellows,"Miech / tkanina",Vector3.zero,new Vector3(.35f,.31f,.125f),black);
                for(int i=0;i<10;i++)AccordionPart(_accordionBellows,"Miech / fałda",new Vector3(-.166f+i*.037f,0,0),new Vector3(.012f,.334f,.148f),i%2==0?silver:red);
                AccordionPart(_accordionRoot,"Pasek lewy",new Vector3(-.17f,.26f,-.035f),new Vector3(.05f,.24f,.027f),black);
                AccordionPart(_accordionRoot,"Pasek prawy",new Vector3(.17f,.26f,-.035f),new Vector3(.05f,.24f,.027f),black);
                _accordionSource=musician.root.AddComponent<AudioSource>();_accordionSource.playOnAwake=false;
                _accordionSource.spatialBlend=1;_accordionSource.minDistance=2;_accordionSource.maxDistance=14;
                _accordionSource.rolloffMode=AudioRolloffMode.Linear;_accordionSource.dopplerLevel=0;
                musician.root.transform.localRotation=Quaternion.Euler(0,-100,0);
            }
            _parkFightAHome=FightAHome;_parkFightBHome=FightBHome;
            _parkFightBeat=0;_parkFightAt=0;_parkFightActive=false;_accordionNextAt=Time.unscaledTime+12f;
        }

        private AudioClip OriginalAccordionTune()
        {
            if(_accordionClip!=null)return _accordionClip;
            // Original short busker motif: intentionally not an arrangement of a known song.
            const int rate=22050;const float beat=.44f;
            int[] tones={64,67,69,66,71,69,63,66,64,62,69,67,71,65,66,64};
            int[] roots={52,55,50,53};
            int count=Mathf.RoundToInt(rate*beat*tones.Length);var samples=new float[count];
            for(int i=0;i<count;i++){
                float t=i/(float)rate;int note=Mathf.Min(tones.Length-1,(int)(t/beat));float age=t-note*beat;
                float env=Mathf.Clamp01(age/.045f)*Mathf.Clamp01((beat-age)/.07f)*(.75f+.19f*Mathf.Sin(t*5.8f));
                float hz=440f*Mathf.Pow(2,(tones[note]-69)/12f);float phase=2*Mathf.PI*hz*age;
                float reed=Mathf.Sin(phase)+.31f*Mathf.Sin(phase*2f)+.19f*Mathf.Sin(phase*3f)+.12f*Mathf.Sin(phase*4f);
                reed+=.35f*Mathf.Sin(phase*1.004f);
                float bass=440f*Mathf.Pow(2,(roots[note/4]-69)/12f);float bassPhase=2*Mathf.PI*bass*t;
                float chord=Mathf.Sin(bassPhase)+.25f*Mathf.Sin(bassPhase*1.4983f);
                samples[i]=Mathf.Clamp((reed*.14f+chord*.055f)*env,-.8f,.8f);
            }
            _accordionClip=AudioClip.Create("Leon / autorski motyw akordeonowy",count,1,rate,false);_accordionClip.SetData(samples,0);return _accordionClip;
        }
        private void PlayParkDuet()
        {
            if(_accordionSource==null)return;
            _accordionUntil=Time.unscaledTime+7.04f;_accordionNextAt=Time.unscaledTime+45f;
            if(_sfxEnabled){var clip=OriginalAccordionTune();_accordionSource.Stop();_accordionSource.PlayOneShot(clip,.55f*_settings.sfxVolume);}
            if(_estateActors.TryGetValue("estate-park-marek",out var singer))singer.motion?.OneShot("wave",1f);
        }
        private void BeginParkScuffle()
        {
            if(!LoboAdventureRules.StartParkScuffle(_adventureProgress))return;
            CancelAmbientConversation();
            _parkFightActive=true;_parkFightBeat=0;_parkFightAt=Time.unscaledTime+.15f;SaveAdventureProgress();
        }
        private void FinishParkScuffle()
        {
            _parkFightActive=false;_parkFightBeat=0;
            if(_estateActors.TryGetValue("estate-park-janusz",out var a))a.root.transform.localPosition=_parkFightAHome;
            if(_estateActors.TryGetValue("estate-park-waldek",out var b))b.root.transform.localPosition=_parkFightBHome;
        }
        private bool TryParkComedyInteraction(string id)
        {
            if(TryParkGym(id)||CovenInteraction(id))return true;
            if(id=="estate-park-leon"||id=="estate-park-marek"){
                OpenEstateDialogue("Leon i Marek","Dobry wieczór, piękna pani! Pięć złotych za koncert. Dla psa pierwszy refren gratis.",
                    new[]{"Pięć złotych, zagrajcie coś wesołego!","Ja zatańczę, Kluska oceni wykonanie.","Szukam męża, nie zespołu weselnego."},choice=>{
                        if(choice==2){SetAdventureStatus("Marek: Szkoda. Mamy wolny termin, nawet na rocznicę zaginięcia.");return false;}
                        if(!LoboAdventureRules.RecordParkMusicChoice(_adventureProgress,choice+1)){SetAdventureStatus("Leon: Bis już opłacony. Nie prowadzimy abonamentu!");return true;}
                        SetAdventureStatus(choice==0?"Leon: Piątka przyjęta. Kluska zamówiła bis spojrzeniem.":"Marek: Pani ma rytm. Pies ma najlepszą publiczność. To zaczynamy!");
                        _joannaMotion?.OneShot("wave",1.1f);PlayParkDuet();return true;
                    });return true;
            }
            if(id=="estate-park-janusz"||id=="estate-park-waldek"){
                if(_adventureProgress.parkScuffleState==2){OpenEstateDialogue("Janusz i Waldek","Dobra, po sprawie. Podzieliliśmy bułki. Został tylko spór o mak.",new[]{"To już wasz problem."},_=>{SetAdventureStatus("Waldek: Racja. Nie chcemy dogrywki.");return true;});return true;}
                BeginParkScuffle();
                OpenEstateDialogue("Janusz i Waldek","To moja siatka! Nie, moja! Obaj zapomnieli, że kupili ten sam kolor.",
                    new[]{"Stop! Sprawdźcie paragony.","Podzielcie bułki, zanim Kluska was pogodzi."},choice=>{
                        if(!LoboAdventureRules.ResolveParkScuffle(_adventureProgress))return false;
                        FinishParkScuffle();_audio?.PlayStamp();
                        SetAdventureStatus(choice==0?"Janusz: Rzeczywiście. Mój paragon ma pierogi. Przepraszam, Waldek.":"Waldek: Dobra, pół na pół. Pies patrzy tak, że głupio się dalej kłócić.");return true;
                    });return true;
            }
            return false;
        }
        private void UpdateAccordionVisual(){
            if(_accordionBellows==null)return;
            float now=Time.unscaledTime;float pump=now<_accordionUntil ? .045f*Mathf.Sin(now*8f) : 0f;
            _accordionBellows.localScale=new Vector3(1+pump*4,1,1);
            _accordionLeft.localPosition=new Vector3(-.25f-pump,0,0);_accordionRight.localPosition=new Vector3(.25f+pump,0,0);
        }
        private void UpdateParkComedy()
        {
            if(_adventurePlayer==null||_adventureProgress==null||_adventureProgress.finaleStarted)return;
            float now=Time.unscaledTime;TickCoven(now);
            UpdateAccordionVisual();
            if(_accordionBellows!=null&&now>=_accordionNextAt&&Vector3.Distance(_adventurePlayer.transform.localPosition,BuskerHome)<8.5f&&_adventureProgress.parkMusicChoice!=0)PlayParkDuet();
            if(_adventureProgress.parkScuffleState==0&&Vector3.Distance(_adventurePlayer.transform.localPosition,FightAHome)<7.5f)BeginParkScuffle();
            if(!_parkFightActive||now<_parkFightAt)return;
            // Never interrupt the other resident's recorded line with a fixed
            // animation delay, even at slower speech-rate settings.
            if(AmbientSpeechBusy()){if(now>_parkFightAt+28f)FinishParkScuffle();return;}
            if(!_estateActors.TryGetValue("estate-park-janusz",out var a)||!_estateActors.TryGetValue("estate-park-waldek",out var b)){FinishParkScuffle();return;}
            a.root.transform.localRotation=Quaternion.Euler(0,90,0);b.root.transform.localRotation=Quaternion.Euler(0,-90,0);
            // Comedic scripted exchange: actual arm swing/physical recoil, no hits on the player or injuries.
            switch(_parkFightBeat++){
                case 0:a.motion?.OneShot("punch",.65f);b.motion?.OneShot("wave",.55f);b.root.transform.localPosition=_parkFightBHome+Vector3.right*.13f;ShowAmbientLine(a.root.transform,"Moja siatka! Uważaj na te bułki!",2.0f,true);_parkFightAt=now+1.6f;break;
                case 1:b.motion?.OneShot("punch",.65f);a.motion?.OneShot("wave",.55f);a.root.transform.localPosition=_parkFightAHome-Vector3.right*.13f;ShowAmbientLine(b.root.transform,"A mój paragon? To nie jest twój paragon!",2.1f,true);_parkFightAt=now+1.8f;break;
                default:FinishParkScuffle();ShowAmbientLine(a.root.transform,"Dobra, potrzebny nam sędzia. Pani Asiu?",2.8f,true);break;
            }
        }
        private void ClearParkComedy()
        {
            if(_accordionSource!=null)_accordionSource.Stop();if(_accordionClip!=null)Destroy(_accordionClip);
            _accordionSource=null;_accordionClip=null;_accordionRoot=_accordionLeft=_accordionRight=_accordionBellows=null;
            _parkFightActive=false;_parkFightBeat=0;_accordionUntil=_accordionNextAt=_parkFightAt=0;
        }
    }
}
