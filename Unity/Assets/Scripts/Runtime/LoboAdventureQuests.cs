using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    /// <summary>
    /// New satirical Bulwar Ikara characters, multi-step quests, hidden Wrocław
    /// dwarves, interactive street Easter eggs (intercom, bus stop, dumpsters,
    /// manhole), fluttering pigeon flock, and petting Kluska.
    /// </summary>
    public sealed partial class LoboUnityShell
    {
        private sealed class PigeonUnit
        {
            public Transform root,head,wingL,wingR;
            public Vector3 home;
            public float phase;
            public float scatterUntil;
            public Vector3 scatterDir,takeoff;
            public bool startled;
        }
        private readonly List<PigeonUnit> _pigeons = new List<PigeonUnit>();
        private GameObject _grazynaCoinObj;
        private GameObject _damianStampObj;
        private GameObject _dwarfParagonekObj, _dwarfWiertarusObj, _dwarfZaginionekObj;
        private ParticleSystem _kluskaHeartPuff;

        private static readonly string[] PetReactions =
        {
            "Hau! Kluska kręci ogonem z prędkością wiertarki sąsiada.",
            "Kluska: „Mniej głaskania, więcej kiełbasy… dobra, jeszcze chwilka”.",
            "Morale śledztwa rośnie. Kluska właśnie dostała awans na Starszego Nosa.",
            "Sąsiadka z trzeciego patrzy przez firankę i z uznaniem kiwa głową."
        };

        private void BuildNewWroclawQuests()
        {
            if (_adventureRoot == null) return;
            var root = _adventureRoot.transform;

            // --- 1. Grażyna — „Królowa Promocji” (near shopping cart corral on Bulwar Ikara) ---
            EstateActorAt("Sprzedawczyni", "estate-grazyna", "Grażyna / królowa promocji", new Vector3(11.4f, 0, -42.5f), 1.66f);
            if (_estateActors.TryGetValue("estate-grazyna", out var grazyna) && grazyna.root != null)
            {
                // Distinct bright magenta promo vest & tote accessory so she looks totally unique
                FxPart(grazyna.root.transform, "Grażyna / kamizelka promo", PrimitiveType.Cube,
                    new Vector3(0, 1.05f, 0), new Vector3(0.46f, 0.56f, 0.30f), EstateMaterial(new Color(0.68f, 0.14f, 0.36f)));
                FxPart(grazyna.root.transform, "Grażyna / siatka z promocji", PrimitiveType.Cube,
                    new Vector3(0.32f, 0.62f, 0.10f), new Vector3(0.18f, 0.34f, 0.28f), EstateMaterial(new Color(0.95f, 0.72f, 0.12f)));
            }
            _grazynaCoinObj = AdventureTarget("Złotówka do wózka", "estate-grazyna-coin",
                "Błyszcząca moneta 1 zł. Przyprowadź Kluskę, żeby ją wywęszyła.",
                new Vector3(13.1f, 0.08f, -47.2f), new Vector3(0.28f, 0.06f, 0.28f), new Color(0.96f, 0.78f, 0.24f), PrimitiveType.Cylinder);
            _grazynaCoinObj.SetActive(_adventureProgress.grazynaStarted && !_adventureProgress.grazynaCoinFound);
            _adventureClueTargets.Add(_grazynaCoinObj.GetComponent<LoboAdventureInteractable>());

            // --- 2. Dziadek Zdzisław — „Naczelny Radiesteta 5G” (near bus stop & manhole) ---
            EstateActorAt("Dozorca", "estate-zdzislaw", "Dziadek Zdzisław / radiesteta", new Vector3(-9.4f, 0, -44.6f), 1.70f);
            if (_estateActors.TryGetValue("estate-zdzislaw", out var zdzi) && zdzi.root != null)
            {
                // Iconic cone tinfoil hat!
                var foil = EstateMaterial(new Color(0.84f, 0.88f, 0.92f));
                foil.SetFloat("_Metallic", 0.92f);
                foil.SetFloat("_Glossiness", 0.85f);
                FxPart(zdzi.root.transform, "Zdzisław / czapeczka z folii", PrimitiveType.Cylinder,
                    new Vector3(0, 1.73f, 0), new Vector3(0.28f, 0.14f, 0.28f), foil);
                FxPart(zdzi.root.transform, "Zdzisław / antena 5G", PrimitiveType.Cylinder,
                    new Vector3(0, 1.98f, 0), new Vector3(0.02f, 0.20f, 0.02f), foil);
            }

            // --- 3. Barista Damian — „Kawa bez sensu za 24 zł” (park entrance coffee cart) ---
            Vector3 cartPos = new Vector3(-9.8f, 0, -76.5f);
            var wood = EstateMaterial(new Color(0.38f, 0.24f, 0.13f));
            var awning = EstateMaterial(new Color(0.12f, 0.36f, 0.28f));
            FxPart(root, "Stoisko kawowe / lada", PrimitiveType.Cube, cartPos + Vector3.up * 0.52f, new Vector3(2.2f, 1.04f, 1.1f), wood);
            FxPart(root, "Stoisko kawowe / daszek", PrimitiveType.Cube, cartPos + new Vector3(0, 2.25f, 0), new Vector3(2.5f, 0.12f, 1.4f), awning);
            EstatePipe(root, "Stoisko / słupek L", cartPos + new Vector3(-1.05f, 1.0f, 0.45f), cartPos + new Vector3(-1.05f, 2.2f, 0.45f), 0.04f, new Color(0.15f, 0.18f, 0.19f));
            EstatePipe(root, "Stoisko / słupek P", cartPos + new Vector3(1.05f, 1.0f, 0.45f), cartPos + new Vector3(1.05f, 2.2f, 0.45f), 0.04f, new Color(0.15f, 0.18f, 0.19f));
            FxPart(root, "Ekspres do kawy", PrimitiveType.Cube, cartPos + new Vector3(-0.35f, 1.24f, 0.05f), new Vector3(0.55f, 0.42f, 0.42f), EstateMaterial(new Color(0.65f, 0.68f, 0.70f)));
            EstateSign("KAWA • 24 ZŁ • BEZ SENSU", cartPos + new Vector3(0, 2.52f, -0.55f), 0.09f, 0f);
            EstateActorAt("Michal", "estate-damian", "Barista Damian", cartPos + new Vector3(0, 0, 1.2f), 1.78f);
            if (_estateActors.TryGetValue("estate-damian", out var damian) && damian.root != null)
            {
                FxPart(damian.root.transform, "Damian / fartuch", PrimitiveType.Cube,
                    new Vector3(0, 0.85f, -0.18f), new Vector3(0.36f, 0.72f, 0.05f), EstateMaterial(new Color(0.14f, 0.24f, 0.18f)));
                FxPart(damian.root.transform, "Damian / czapka", PrimitiveType.Sphere,
                    new Vector3(0, 1.72f, 0), new Vector3(0.34f, 0.16f, 0.34f), EstateMaterial(new Color(0.56f, 0.16f, 0.12f)));
            }
            _damianStampObj = AdventureTarget("Pieczątka kawowa 10/10", "estate-damian-stamp",
                "Brakująca pieczątka z karty Piotra. Zabierz ją do Damiana.",
                new Vector3(-13.8f, 0.15f, -82.9f), new Vector3(0.32f, 0.18f, 0.32f), new Color(0.76f, 0.48f, 0.18f));
            _damianStampObj.SetActive(_adventureProgress.damianStarted && !_adventureProgress.damianStampFound);

            // --- 4. Three New Hidden Wrocław Dwarves (Krasnale) ---
            _dwarfParagonekObj = BuildMiniDwarf(root, "estate-dwarf-paragonek", "Krasnal Paragonek",
                new Vector3(13.6f, 0, -43.0f), new Color(0.18f, 0.38f, 0.58f), LoboAdventureRules.DwarfParagonek);
            _dwarfWiertarusObj = BuildMiniDwarf(root, "estate-dwarf-wiertarus", "Krasnal Wiertaruś",
                new Vector3(-7.9f, 0, -37.0f), new Color(0.86f, 0.58f, 0.14f), LoboAdventureRules.DwarfWiertarus);
            _dwarfZaginionekObj = BuildMiniDwarf(root, "estate-dwarf-zaginionek", "Krasnal Zaginionek",
                new Vector3(-14.6f, 0, -45.2f), new Color(0.24f, 0.54f, 0.28f), LoboAdventureRules.DwarfZaginionek);

            // --- 5. Animated Stray Pigeon Flock (including Inspektor Gołąb in a red scarf!) ---
            BuildPigeonFlock(root);
        }

        private GameObject BuildMiniDwarf(Transform parent, string id, string label, Vector3 pos, Color hatColor, int bit)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var coatMat = EstateMaterial(new Color(0.38f, 0.28f, 0.18f));
            var hatMat = EstateMaterial(hatColor);
            var beardMat = EstateMaterial(new Color(0.90f, 0.87f, 0.80f));
            var skinMat = EstateMaterial(new Color(0.82f, 0.62f, 0.48f));
            FxPart(go.transform, "Płaszcz", PrimitiveType.Capsule, new Vector3(0, 0.28f, 0), new Vector3(0.26f, 0.46f, 0.24f), coatMat);
            FxPart(go.transform, "Głowa", PrimitiveType.Sphere, new Vector3(0, 0.60f, 0), new Vector3(0.22f, 0.22f, 0.22f), skinMat);
            FxPart(go.transform, "Broda", PrimitiveType.Sphere, new Vector3(0, 0.48f, -0.11f), new Vector3(0.20f, 0.20f, 0.12f), beardMat);
            FxPart(go.transform, "Czapka", PrimitiveType.Cylinder, new Vector3(0, 0.78f, 0), new Vector3(0.22f, 0.16f, 0.22f), hatMat);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.45f, 0); col.height = 0.95f; col.radius = 0.28f;
            var tag = go.AddComponent<LoboAdventureInteractable>();
            tag.Id = id; tag.Prompt = "Odkryj figurkę: " + label;
            go.SetActive((_adventureProgress.extraDwarvesMask & bit) == 0);
            return go;
        }

        private void BuildPigeonFlock(Transform root)
        {
            _pigeons.Clear();
            Vector3[] homes = {
                new Vector3(-1.8f, 0, -27.2f),
                new Vector3(-2.4f, 0, -26.6f),
                new Vector3(-1.1f, 0, -26.9f),
                new Vector3(4.2f, 0, -49.5f),
                new Vector3(4.9f, 0, -49.0f),
                new Vector3(3.6f, 0, -50.1f)
            };
            for (int i = 0; i < homes.Length; i++)
            {
                var p = new GameObject(i == 0 ? "Inspektor Gołąb" : "Gołąb osiedlowy");
                p.transform.SetParent(root, false);
                p.transform.localPosition = homes[i];
                YardProp("PigeonBody",p.transform,Vector3.zero);
                var head=YardProp("PigeonHead",p.transform,new Vector3(0,.165f,.062f));
                // First pigeon wears a tiny detective scarf!
                if (i == 0)
                {
                    YardProp("InspectorScarf",head,Vector3.zero);
                    var col = p.AddComponent<SphereCollider>();
                    col.radius = 0.35f; col.center = Vector3.up * 0.16f;
                    var tag = p.AddComponent<LoboAdventureInteractable>();
                    tag.Id = "estate-pigeon-boss";
                    tag.Prompt = "Porozmawiaj z Inspektorem Gołębiem.";
                }
                Transform Wing(int side){
                    var joint=YardProp(side<0?"PigeonL":"PigeonR",p.transform,new Vector3(side*.052f,.155f,0));
                    joint.localRotation=Quaternion.Euler(0,side*72,-side*13);
                    return joint;
                }
                p.transform.localRotation=Quaternion.Euler(0,i*137,0);
                _pigeons.Add(new PigeonUnit { root=p.transform, head=head, home=homes[i], phase=i*1.37f,wingL=Wing(-1),wingR=Wing(1) });
            }
        }

        private UnityEngine.UIElements.Button _petControl;
        private float _petUntil;
        private bool CanPetNow(){
            if(_adventureKluska==null||_adventurePlayer==null||_adventureProgress.dogCarrying||_adventureInCombat)return false;
            var delta=_adventureKluska.transform.position-_adventurePlayer.transform.position;
            if(Mathf.Abs(delta.y)>.48f||delta.sqrMagnitude>1.65f*1.65f)return false;
            return !Physics.Linecast(_adventurePlayer.transform.position+Vector3.up*.62f,
                _adventureKluska.transform.position+Vector3.up*.39f,~0,QueryTriggerInteraction.Ignore);
        }
        private bool CanCallNearbyDog(){
            return _adventureKluska!=null&&_adventurePlayer!=null&&!_adventureInCombat&&
                !_adventureProgress.dogCarrying&&LoboAdventureRules.ActiveScent(_adventureProgress)==""&&
                CanHear(_adventurePlayer.transform,_adventureKluska.transform,4.2f);
        }
        private void RefreshPetAction(){
            if(_petControl==null)return;
            bool near=CanPetNow();
            var show=near||CanCallNearbyDog()?UnityEngine.UIElements.DisplayStyle.Flex:UnityEngine.UIElements.DisplayStyle.None;
            string verb=near?"POGŁASZCZ":"DO NOGI";
            if(_petControl.text!=verb)_petControl.text=verb;
            if(_petControl.style.display.value!=show)_petControl.style.display=show;
        }
        private void EndPetPose(){
            _petUntil=0;_joannaMotion?.StopPetting();
        }

        private void PetKluska()
        {
            if (!_adventureActive || _adventureKluska == null || _adventureRadioOpen || _adventureEnding) return;
            if (!CanPetNow())
            {
                if(CanCallNearbyDog()){
                    LoboAdventureRules.RecallDog(_adventureProgress);
                    _dogRecallUntil=Time.unscaledTime+8;
                    SetAdventureStatus("Kluska wraca do nogi.");
                    UpdateAdventureHud();SaveAdventureProgress();
                }else SetAdventureStatus(_adventureProgress.dogCarrying?"Najpierw odbierz znalezisko od Kluski.":"Podejdź bliżej Kluski.");

                return;
            }
            if(Time.unscaledTime<_adventureNextPetAt)return;
            _adventureNextPetAt=Time.unscaledTime+1.6f;
            LoboAdventureRules.RecordKluskaPet(_adventureProgress);
            _kluskaMotion?.OneShot("wag-tail", 1.8f);
            _petUntil=Time.unscaledTime+1.35f;
            _joannaMotion?.PetCompanion(_adventureKluska.transform,_petUntil);
            _audio?.PlayAdventurePet();
            if(_adventureProgress.kluskaPets%3==0)TryPlayKluskaBark(.26f);
            SpawnKluskaHeartPuff();
            string reaction = PetReactions[Mathf.Max(0,_adventureProgress.kluskaPets-1) % PetReactions.Length];
            SetAdventureStatus(reaction);
            SaveAdventureProgress();
        }

        private void SpawnKluskaHeartPuff()
        {
            if (_adventureKluska == null) return;
            if (_kluskaHeartPuff == null)
            {
                var go = new GameObject("Kluska / iskierki radości");
                go.transform.SetParent(_adventureKluska.transform, false);
                go.transform.localPosition = new Vector3(0, 0.78f, 0.2f);
                _kluskaHeartPuff = go.AddComponent<ParticleSystem>();
                var main = _kluskaHeartPuff.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 0.8f;
                main.startLifetime = 1.1f;
                main.startSpeed = 1.1f;
                main.startSize = 0.12f;
                main.startColor = new Color(1f, 0.72f, 0.26f);
                var shape = _kluskaHeartPuff.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.22f;
                var r = go.GetComponent<ParticleSystemRenderer>();
                var pm = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color")) { color = new Color(1f, 0.72f, 0.26f) };
                r.sharedMaterial = pm;
                _adventureMaterials[new Color(1f, 0.72f, 0.26f, 0.88f)] = pm;
            }
            _kluskaHeartPuff.Emit(14);
        }

        private void UpdateNewWroclawQuests()
        {
            float t = Time.unscaledTime;
            if (_adventurePlayer == null) return;
            Vector3 player=_adventurePlayer.transform.localPosition;
            Vector3 dog=_adventureKluska!=null?_adventureKluska.transform.localPosition:player;
            bool scatterSound=false;
            foreach(var p in _pigeons){
                if(p.root==null)continue;
                Vector3 origin=p.root.localPosition;
                Vector3 threat=(dog-origin).sqrMagnitude<(player-origin).sqrMagnitude?dog:player;
                float gap=(threat-p.home).sqrMagnitude;
                if(gap>12f)p.startled=false;
                // Finish the landing even if the player leaves this part of the estate.
                if(p.scatterUntil==0&&gap>625f)continue;
                if(!p.startled&&gap<4.84f&&t>=p.scatterUntil&&p!=_pigeons[0]){
                    p.startled=true;p.takeoff=origin;
                    p.scatterUntil=t+2.6f;
                    var away=origin-threat;away.y=0;
                    p.scatterDir=away.sqrMagnitude>.01f?away.normalized:Vector3.right;
                    LoboAdventureRules.RecordPigeonScare(_adventureProgress);scatterSound=true;
                }
                float flight=0,flap=0,peck=0,glance=0;
                if(t<p.scatterUntil){
                    float f=Mathf.Clamp01(1-(p.scatterUntil-t)/2.6f);
                    float arc=Mathf.Sin(f*Mathf.PI);
                    Vector3 side=Vector3.Cross(Vector3.up,p.scatterDir);
                    Vector3 turn=Quaternion.AngleAxis(f*360,Vector3.up)*p.scatterDir;
                    // A circuit returns to the departure point while airborne.
                    p.root.localPosition=Vector3.Lerp(p.takeoff,p.home,f)+
                        (p.scatterDir*Mathf.Sin(2*Mathf.PI*f)+side*(1-Mathf.Cos(2*Mathf.PI*f)))*.86f+
                        Vector3.up*(arc*(_motionReduced?1.2f:2.45f));
                    flight=Mathf.Clamp01(arc*4);
                    var bank=_motionReduced?Quaternion.identity:Quaternion.Euler(-14*Mathf.Cos(f*Mathf.PI)*flight,0,-8*flight);
                    p.root.localRotation=Quaternion.LookRotation(turn)*bank;
                    if(!_motionReduced)flap=Mathf.Sin(f*20*Mathf.PI+p.phase)*48*flight;
                }else{
                    p.scatterUntil=0;
                    p.root.localPosition=p.home;
                    if(!_motionReduced){
                        peck=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*2.2f+p.phase)),5f);
                        glance=Mathf.Sin(t*1.73f+p.phase)*27*(1-peck);
                    }
                    var face=Quaternion.Euler(0,p.phase*100+glance*.4f,0);
                    p.root.localRotation=Quaternion.Slerp(p.root.localRotation,face,1-Mathf.Exp(-6*Time.unscaledDeltaTime));
                }
                p.head.localRotation=Quaternion.Euler(7+peck*64-flight*12,glance,0);
                float fold=1-flight;
                p.wingL.localRotation=Quaternion.Euler(0,-fold*72,-flap+fold*13);
                p.wingR.localRotation=Quaternion.Euler(0,fold*72,flap-fold*13);
            }
            if(scatterSound)_audio?.PlayAdventurePigeonFlutter();
        }

        private void StreetSecret(int n,string title,string setup,string action,string ordinary)
        {
            var p=_adventureProgress;
            OpenEstateDialogue(title,setup,new[]{action,"Sprawdź zwykły trop"},choice=>{
                if(choice==1){SetAdventureStatus(ordinary);return false;}
                if(n==1){
                    if(_adventureKluska==null||(_adventureKluska.transform.position-_adventureFocus.transform.position).sqrMagnitude>16f){
                        SetAdventureStatus("Kluska jest za daleko. Przywołaj ją z torby i wróć do kratki.");return false;
                    }
                    _kluskaMotion?.SpeakFor(.8f);
                    _kluskaMotion?.OneShot("wag-tail",1f);
                    EnsureKluskaBark();
                    TryPlayKluskaBark(.4f);
                }
                bool fresh=LoboAdventureRules.RecordStreetReel(p,n);
                if(fresh)_audio?.PlayStamp();
                SetAdventureStatus((fresh?"Odkrycie • ":"")+LoboAdventureRules.StreetReels[n]);
                return true;
            });
        }

        private void SpeakQuestResidentReply(string line)
        {
            CancelAmbientConversation();
            SetAdventureStatus(line);
            NightVoice(line,true);
        }

        private void OpenFlats()
        {
            var p=_adventureProgress;
            OpenEstateDialogue("Domofon Klatki 4",
                "Panel trzeszczy jak stare radio. Które mieszkanie wybierasz?",
                new[] { "Mieszkanie 1", "Mieszkanie 4", "Mieszkanie 13", "Mieszkanie 42", "Mieszkanie 217" }, choice =>
                {
                    LoboAdventureRules.RecordIntercomBuzz(p, choice);
                    string[] replies = {
                        "„Nie ma mnie. Poszedłem na zebranie w sprawie nieobecności.”",
                        "„Zarząd prosi o włożenie wniosku do otworu na klucze.”",
                        "„Kto tam? — Asia. — A ma pani pieczątkę do odwiedzin?”",
                        "„Sens życia to 42… ale czynsz i tak wzrośnie o 15%.”",
                        "*trzask statyczny* „…02:17… numer dwieście siedemnaście… radio 98,4…”"
                    };
                    _audio?.PlayPin();
                    SetAdventureStatus(replies[choice]);
                    return false;
                });
        }

        // Local playback only. Leading zeroes are part of the archive number.
        private void OpenExchange()
        {
            CancelAmbientConversation();
            NightVoice();
            ResetAdventureTouch();
            _adventureRadioOpen=true;
            _adventureDialogChoice=_adventureDialogUndo=null;
            var p=_adventureProgress;
            var panel=_adventureModal=new VisualElement();
            panel.AddToClassList("field-dialogue");
            panel.style.position=Position.Absolute;panel.style.bottom=6;
            panel.style.paddingLeft=panel.style.paddingRight=10;
            panel.style.paddingTop=panel.style.paddingBottom=6;
            StyleAdventurePanel(panel,FieldNight,FieldBrass);_adventureHud.Add(panel);LayoutAdventureDialogue();
            var content=new ScrollView(ScrollViewMode.Vertical);
            content.style.flexShrink=1;content.style.minHeight=0;panel.Add(content);
            string digits="";
            var display=AdventureLabel(content,"",19,FieldBrass,true);
            display.style.unityTextAlign=TextAnchor.MiddleCenter;
            var line=AdventureLabel(content,"",14+_captionBoost,FieldMint);
            line.style.flexShrink=0;
            void UpdateNumber()=>display.text="KLATKA 4    /    "+digits.PadRight(3,'_');
            UpdateNumber();
            bool playback=(p.piotrCalls&LoboAdventureRules.CallPlayback)!=0;
            line.text=playback?LoboAdventureRules.CallRecording:LoboAdventureRules.CallsHint(p);
            VisualElement Row(VisualElement parent){
                var r=new VisualElement();r.style.flexDirection=FlexDirection.Row;
                r.style.flexShrink=0;parent.Add(r);return r;
            }
            Button Key(VisualElement r,string title,System.Action action,bool bright=false){
                var key=FieldMenuButton(r,title,action,bright);
                key.style.flexBasis=0;key.style.flexGrow=1;
                key.style.paddingLeft=key.style.paddingRight=1;
                key.style.marginRight=key.style.marginLeft=2;key.style.marginBottom=1;
                key.style.fontSize=14;return key;
            }
            void Decide(){
                OpenEstateDialogue("Archiwum centrali",LoboAdventureRules.CallRecording,
                    new[]{"Nadaj sprostowanie przez radiowęzeł.","Zachowaj nagranie dla Piotra."},n=>{
                        if(!LoboAdventureRules.BroadcastCalls(p,n+1))return false;
                        _audio?.PlayStamp();SetAdventureStatus(LoboAdventureRules.CallsOutcome(p));return true;
                    },recordedOnly:true,voiceGreeting:false);
            }
            var listen=FieldMenuButton(content,"ODTWÓRZ NAGRANIE",()=>NightVoice(LoboAdventureRules.CallRecording,true));
            listen.style.flexShrink=0;
            listen.style.display=playback?DisplayStyle.Flex:DisplayStyle.None;
            var replay=FieldMenuButton(content,"CO ZROBIĆ Z NAGRANIEM?",Decide,true);
            replay.style.flexShrink=0;
            replay.style.display=playback&&p.piotrBroadcast==0?DisplayStyle.Flex:DisplayStyle.None;
            var pad=Row(content);
            foreach(char c in "1234567890"){
                if(c=='6')pad=Row(content);
                Key(pad,c.ToString(),()=>{
                    if(digits.Length==3)digits="";
                    digits+=c;UpdateNumber();_audio?.PlayPin();
                });
            }
            var controls=Row(content);
            Key(controls,"COFNIJ",()=>{
                if(digits.Length!=0)digits=digits.Substring(0,digits.Length-1);
                UpdateNumber();
            });
            Key(controls,"SPRAWDŹ",()=>{
                if(digits.Length<3){line.text="Wpisz trzy cyfry. Na obudowie ktoś wydrapał 007 i 404.";return;}
                int before=p.switchboardExtras,clues=p.piotrCalls;
                string response=LoboAdventureRules.DialExchange(p,digits);
                line.text=response;
                NightVoice(response,true);
                if(digits=="926"&&(p.piotrCalls&LoboAdventureRules.CallPlayback)!=0)line.text="TRANSKRYPCJA  •  "+line.text;
                if(before!=p.switchboardExtras||clues!=p.piotrCalls){_audio?.PlayStamp();SaveAdventureProgress();}
                else _audio?.PlayPin();
                if((p.piotrCalls&LoboAdventureRules.CallPlayback)!=0){
                    listen.style.display=DisplayStyle.Flex;
                    if(p.piotrBroadcast==0)replay.style.display=DisplayStyle.Flex;
                }
                content.scrollOffset=Vector2.zero;
            },true);
            AdventureLabel(content,"Wydrapane na panelu: 007, 404. Na nalepce autobus, puszka i numer kolejki Piotra.",12,FieldMint);
            var bottom=Row(panel);
            Key(bottom,"MIESZKANIA",OpenFlats);
            _adventureDialogClose=Key(bottom,"WRÓĆ",()=>{_adventureDialogClose=null;CloseFieldJournal();});
        }

        private bool TryNewWroclawInteraction(string id)
        {
            var p = _adventureProgress;
            switch (id)
            {
                case "estate-grazyna":
                    if (p.grazynaDone)
                    {
                        SpeakQuestResidentReply("Grażyna: „Jak znajdziesz promocję na czas, daj znać pierwsza!”");
                        return true;
                    }
                    if (!p.grazynaStarted)
                    {
                        OpenEstateDialogue("Grażyna / królowa promocji",
                            "Piotr walczył tu o ostatni słoik ogórków, jakby to była niepodległość! Widziałam, gdzie zostawił karteczkę… ale najpierw pomóż mi znaleźć moją złotówkę do wózka. Bez niej nie wejdę w alejkę!",
                            new[] { "Kluska wywęszy złotówkę przy wózkach.", "To nie może pani wziąć bez wózka?" }, choice =>
                            {
                                if (choice == 1) { SetAdventureStatus("Grażyna: „Bez wózka? A jak ja będę wyglądać jak ekspertka od zakupów?!"); return false; }
                                LoboAdventureRules.StartGrazynaQuest(p);
                                if (_grazynaCoinObj != null) _grazynaCoinObj.SetActive(true);
                                SetAdventureStatus("Szukaj złotówki przy barierze wózków. W torbie możesz poprosić Kluskę o trop!");
                                return true;
                            });
                        return true;
                    }
                    if (!p.grazynaCoinFound)
                    {
                        SpeakQuestResidentReply("Grażyna: „Złotówka musi leżeć koło wózków. Otwórz torbę i puść Kluskę na trop!”");
                        return true;
                    }
                    OpenEstateDialogue("Grażyna / wymiana tajnych akt",
                        "Jest moja złota jedynka! Dobrze, szybki test dla detektywki: jaki jest najlepszy dzień na promocję na karpia?",
                        new[] { "Każdy dzień, kiedy nie ma kolejki do kasy.", "Trzydziesty lutego, zaraz po zebraniu rady." }, choice =>
                        {
                            if (!LoboAdventureRules.CompleteGrazynaQuest(p, choice))
                            {
                                SetAdventureStatus("Grażyna: „Pudło! Spróbuj z bardziej realistycznym podejściem!”");
                                return false;
                            }
                            _audio?.PlayStamp();
                            SetAdventureStatus("Otrzymano Paragon VIP! Na wózku był dopisek Piotra: „Kupuję Asi rocznicową niespodziankę — tylko nie daj się wciągnąć w kolejkę!”");
                            return true;
                        });
                    return true;

                case "estate-grazyna-coin":
                    bool dogNear = _adventureKluska != null && _adventureFocus != null &&
                        Vector3.Distance(_adventureKluska.transform.position, _adventureFocus.transform.position) < 3.4f;
                    if (!p.grazynaStarted) return true;
                    if (LoboAdventureRules.FindGrazynaCoin(p, dogNear || Vector3.Distance(_adventurePlayer.transform.position, _adventureFocus.transform.position) < 2.2f))
                    {
                        if (_grazynaCoinObj != null) _grazynaCoinObj.SetActive(false);
                        _kluskaMotion?.OneShot("wag-tail", 1.1f); _audio?.PlayStamp();
                        SetAdventureStatus("Jest złotówka Grażyny! Zanieś ją królowej promocji.");
                    }
                    else SetAdventureStatus("Przyprowadź Kluskę bliżej barierki z wózkami.");
                    return true;

                case "estate-zdzislaw":
                    if(p.line000Ticket&&p.zdzislawStarted&&(p.zdzislawDone||
                        (p.zdzislawAnomalies&LoboAdventureRules.ZdzislawAllAnomalies)!=LoboAdventureRules.ZdzislawAllAnomalies)){
                        OpenEstateDialogue("Zdzisław / dawny kasownik",
                            "Ten krzywy ząbek na bilecie… Mój. W osiemdziesiątym piątym byłem tu kontrolerem.",
                            new[]{"Dlaczego kurs przyjechał trzydzieści lat za wcześnie?","Kto skasował mój bilet?","A co z Piotrem?"},choice=>{
                                SetAdventureStatus(choice==0?
                                    "Wpisali „pilne” zamiast „planowane”. Kierowca ruszył. Naczelnik do dziś czeka na zgodę, żeby go zatrzymać.":
                                    choice==1?"Pani Genia. Pochowaliśmy ją w maju, ale w kadrach urlop ma dopiero od lipca.":
                                    p.zdzislawDone?"Zdzisław: „Pamiętaj: 98,4 MHz! I nie zdejmuj folii na przeciągu!”":"Sprawdź parującą studzienkę. Odjazdy nadają górą, a przyjazdy kanalizacją.");
                                return false;
                            },true);
                        return true;
                    }
                    if (p.zdzislawDone)
                    {
                        SpeakQuestResidentReply("Zdzisław: „Pamiętaj: 98,4 MHz! I nie zdejmuj folii na przeciągu!”");
                        return true;
                    }
                    if (!p.zdzislawStarted)
                    {
                        OpenEstateDialogue("Dziadek Zdzisław / radiesteta 5G",
                            "Cicho! Słyszysz ten pisk? Moja czapeczka z folii łapie głos Piotra prosto z podziemia! Sprawdź przystanek Linii 000 i parującą studzienkę — tam są dwie anomalie!",
                            new[] { "Sprawdzę oba punkty.", "Folia chyba odbija też logiczne myślenie…" }, choice =>
                            {
                                if (choice == 1) { SetAdventureStatus("Zdzisław: „Tak właśnie mówiła komisja! I co? Zaginął wam Piotr!”"); return false; }
                                LoboAdventureRules.StartZdzislawQuest(p);
                                SetAdventureStatus(LoboAdventureRules.HasLine000Signal(p)?
                                    "Zdzisław dopisał pomiar z rozkładu. Została parująca studzienka.":
                                    "Zbadaj rozkład na przystanku Linii 000 oraz parującą studzienkę.");
                                return true;
                            });
                        return true;
                    }
                    if ((p.zdzislawAnomalies & LoboAdventureRules.ZdzislawAllAnomalies) != LoboAdventureRules.ZdzislawAllAnomalies)
                    {
                        SpeakQuestResidentReply("Zdzisław: „Sprawdź przystanek i parującą studzienkę — brakuje jeszcze danych do mapy!”");
                        return true;
                    }
                    LoboAdventureRules.CompleteZdzislawQuest(p);
                    _audio?.PlayStamp();
                    SpeakQuestResidentReply("Zdzisław wręcza mapę żył wodnych: „O 19:16 ze studzienki szedł sygnał 98,4 MHz. To Martwa Antena przyciągnęła Piotra!”");
                    return true;

                case "estate-bus-stop":
                    bool measured=(p.zdzislawAnomalies&LoboAdventureRules.ZdzislawBusAnomaly)!=0;
                    LoboAdventureRules.RecordBusCheck(p);
                    _audio?.PlayPaperFlip();
                    if(p.line000Ticket)StartLine000Film();
                    else OpenLine000Radio(!measured&&p.zdzislawStarted);
                    return true;

                case "estate-manhole":
                    if (p.zdzislawStarted && LoboAdventureRules.RecordZdzislawAnomaly(p, LoboAdventureRules.ZdzislawManholeAnomaly))
                    {
                        _audio?.PlayPaperFlip();
                        SetAdventureStatus((LoboAdventureRules.HasLine000Signal(p)?"ANOMALIA 2/2":"ANOMALIA 1/2")+
                            " • Ze studzienki pachnie ozonem. Radio szepcze: „02:17… 98,4 MHz…”");
                    }
                    else StreetSecret(1,"Głos z kanału","Spod kratki dobiega pytanie o sens życia. Ktoś na dole nerwowo stuka w kalkulator.",
                        "Poproś Kluskę, żeby odpowiedziała","Na obręczy wyryto 98,4 MHz. Zdzisław będzie chciał to sprawdzić.");
                    return true;

                case "estate-damian":
                    if (p.damianDone)
                    {
                        SpeakQuestResidentReply("Damian: „Piotr dostał podwójne espresso i dużo otuchy. Bez mleka krowiego, wiadomo.”");
                        return true;
                    }
                    if (!p.damianStarted)
                    {
                        OpenEstateDialogue("Barista Damian",
                            "Cześć! 24 złote za kubeczek. Piotr wziął „espresso z nadzieją na punktualność” i zostawił kartę z 9/10 pieczątkami. Brakująca spadła przy kiosku w parku!",
                            new[] { "Przyniosę pieczątkę spod kiosku.", "24 zł za kawę? Bez bułki?" }, choice =>
                            {
                                if (choice == 1) { SetAdventureStatus("Damian: „To nie jest kawa, to doświadczenie egzystencjalne w kartoniku.”"); return false; }
                                LoboAdventureRules.StartDamianQuest(p);
                                if (_damianStampObj != null) _damianStampObj.SetActive(true);
                                SetAdventureStatus("Szukaj pieczątki kawowej przy kiosku w parku.");
                                return true;
                            });
                        return true;
                    }
                    if (!p.damianStampFound)
                    {
                        SpeakQuestResidentReply("Damian: „Pieczątka leży obok kiosku w parku. Bez niej nie ma dziesiątego stempla!”");
                        return true;
                    }
                    OpenEstateDialogue("Barista Damian / rytuał 10. kawy",
                        "Masz pieczątkę! Ostatnie pytanie z karty lojalnościowej: co jest najważniejsze w nocnym śledztwie?",
                        new[] { "Pies z dobrym nosem i gorąca kawa.", "Czcionka w prezentacji PowerPoint." }, choice =>
                        {
                            if (!LoboAdventureRules.CompleteDamianQuest(p, choice))
                            {
                                SetAdventureStatus("Damian: „Eee, nie, to tylko na zebraniu zarządu.”");
                                return false;
                            }
                            _audio?.PlayStamp();
                            SetAdventureStatus("Złota Karta Kawowa zdobyta! Piotr pytał Damiana o drogę do Urzędu Rzeczy Zaginionych.");
                            return true;
                        });
                    return true;

                case "estate-damian-stamp":
                    if (LoboAdventureRules.FindDamianStamp(p))
                    {
                        if (_damianStampObj != null) _damianStampObj.SetActive(false);
                        _audio?.PlayStamp();
                        SetAdventureStatus("Pieczątka kawowa znaleziona! Wróć do Damiana.");
                    }
                    return true;

                case "estate-dwarf-paragonek":
                    if (LoboAdventureRules.FindExtraDwarf(p, LoboAdventureRules.DwarfParagonek))
                    {
                        if (_dwarfParagonekObj != null) _dwarfParagonekObj.SetActive(false);
                        _audio?.PlayStamp();
                        SetAdventureStatus("KRASNAL (" + LoboAdventureRules.TotalDwarvesFound(p) + "/4): Paragonek — „Nie ruszam się stąd bez faktury VAT i podpisu żony!”");
                    }
                    return true;

                case "estate-dwarf-wiertarus":
                    if (LoboAdventureRules.FindExtraDwarf(p, LoboAdventureRules.DwarfWiertarus))
                    {
                        if (_dwarfWiertarusObj != null) _dwarfWiertarusObj.SetActive(false);
                        _audio?.PlayStamp();
                        SetAdventureStatus("KRASNAL (" + LoboAdventureRules.TotalDwarvesFound(p) + "/4): Wiertaruś — „Udar o 06:01 to nie hałas, to muzyka klasyczna bloku!”");
                    }
                    return true;

                case "estate-dwarf-zaginionek":
                    if (LoboAdventureRules.FindExtraDwarf(p, LoboAdventureRules.DwarfZaginionek))
                    {
                        if (_dwarfZaginionekObj != null) _dwarfZaginionekObj.SetActive(false);
                        _audio?.PlayStamp();
                        SetAdventureStatus("KRASNAL (" + LoboAdventureRules.TotalDwarvesFound(p) + "/4): Zaginionek — „Piotr mówił, że szuka prezentu na waszą rocznicę!”");
                    }
                    return true;

                case "estate-intercom":
                    if((p.piotrCalls&LoboAdventureRules.CallNote)!=0)OpenExchange();
                    else OpenFlats();
                    return true;

                case "estate-dumpsters":
                    LoboAdventureRules.RecordDumpsterRead(p);
                    _audio?.PlayPaperFlip();
                    StreetSecret(2,"Gabaryty • telewizor z kineskopem","Na ekranie płyną zielone cyfry. Pod spodem dopisek: „Sprawny, tylko prawda czasem przebija”.",
                        "Włóż baterie do obu pilotów","Segregacja: niebieski na wnioski, żółty na obietnice, czarny na „zaraz wracam z zakupów”.");
                    return true;

                case "estate-pigeon-boss":
                    StreetSecret(3,"Inspektor Gołąb","Na obrączce ma numer rejestracyjny. Na skrzydle pieczątkę z myjni bezdotykowej.",
                        "Poproś o dziennik pokładowy","Piotr szedł za zapachem bułek. Gołąb za Piotrem. Obaj zniknęli za kioskiem.");
                    return true;
            }
            return false;
        }

        private void ClearNewWroclawQuests()
        {
            _pigeons.Clear();
            _grazynaCoinObj = _damianStampObj = null;
            _dwarfParagonekObj = _dwarfWiertarusObj = _dwarfZaginionekObj = null;
            _kluskaHeartPuff = null;
        }
    }
}
