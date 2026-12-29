using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private GameObject _finaleOffice,_finaleGate,_finaleReceipt,_finaleScarf;
        private Transform _finaleDossier;
        private TextMesh _finaleNumber;
        private void ResetFinaleOffice(){_finaleOffice=_finaleGate=_finaleReceipt=_finaleScarf=null;_finaleDossier=null;_finaleNumber=null;}

        // New act is physically separate, with its own floor, walls, evidence,
        // NPCs and actual gate. The former scene is disabled during transition.
        private void BuildFinaleOffice()
        {
            if(_finaleOffice!=null)return;
            var world=_adventureRoot;
            _finaleOffice=new GameObject("Urząd Rzeczy Zaginionych / sala i poczekalnia");
            _finaleOffice.transform.SetParent(world.transform,false);
            _adventureRoot=_finaleOffice;
            try{
                Color wall=new Color(.32f,.34f,.33f),floor=new Color(.25f,.28f,.29f),wood=new Color(.32f,.23f,.16f),steel=new Color(.15f,.23f,.27f),paper=new Color(.83f,.77f,.60f),amber=new Color(.94f,.65f,.23f),glass=new Color(.12f,.25f,.29f);
                _adventureCreateBlock("Urząd / posadzka",new Vector3(0,-.2f,36.5f),new Vector3(14,.4f,18.5f),floor);
                _adventureCreateBlock("Urząd / ściana zachodnia",new Vector3(-6.9f,1.8f,36.5f),new Vector3(.3f,3.6f,18.5f),wall);
                _adventureCreateBlock("Urząd / ściana wschodnia",new Vector3(6.9f,1.8f,36.5f),new Vector3(.3f,3.6f,18.5f),wall);
                _adventureCreateBlock("Urząd / wejście",new Vector3(0,1.8f,27.3f),new Vector3(14,3.6f,.3f),wall);
                _adventureCreateBlock("Urząd / tył",new Vector3(0,1.8f,45.5f),new Vector3(14,3.6f,.3f),wall);
                _adventureCreateBlock("Urząd / ściana poczekalni L",new Vector3(-4.05f,1.65f,39),new Vector3(5.7f,3.3f,.25f),steel);
                _adventureCreateBlock("Urząd / ściana poczekalni P",new Vector3(4.05f,1.65f,39),new Vector3(5.7f,3.3f,.25f),steel);
                _adventureCreateBlock("Urząd / nadproże",new Vector3(0,3.07f,39),new Vector3(2.4f,.55f,.25f),steel);
                _finaleGate=_adventureCreateBlock("Bramka / poczekalnia",new Vector3(0,1.4f,39),new Vector3(2.4f,2.7f,.24f),glass);
                // Wall-mounted signs off the camera's central path, rather than a
                // giant floating title above the doorway.
                OfficePlaque("URZĄD RZECZY ZAGINIONYCH",new Vector3(-3.85f,2.53f,38.81f),3.7f,.080f);
                OfficePlaque("POCZEKALNIA • CZAS NIEOBOWIĄZUJĄCY",new Vector3(0,2.58f,45.30f),4.6f,.078f);
                _adventureCreateBlock("Stanowisko obsługi",new Vector3(-3.65f,.55f,33.8f),new Vector3(3.0f,1.1f,1.2f),wood);
                _finaleReceipt=AdventureTarget("Kwit Piotra","office-receipt","Kwit z numerem kolejki. Odczytaj.",new Vector3(-3.2f,1.13f,33.35f),new Vector3(.40f,.045f,.32f),paper);
                _adventureCreateBlock("Szafa akt / korpus",new Vector3(5.5f,1.0f,36.1f),new Vector3(1.2f,2.0f,1.55f),wood);
                for(int i=0;i<4;i++){
                    _adventureCreateBlock("Szafa / szuflada",new Vector3(4.86f,.3f+i*.46f,36.1f),new Vector3(.08f,.38f,1.45f),steel,false);
                    _adventureCreateBlock("Szafa / uchwyt",new Vector3(4.79f,.3f+i*.46f,36.1f),new Vector3(.07f,.06f,.30f),amber,false);
                }
                _finaleScarf=AdventureTarget("Szalik przy szafie","office-scent","Podejdź z Kluską do szalika.",new Vector3(4.15f,.10f,36.4f),new Vector3(.64f,.14f,.38f),new Color(.14f,.27f,.40f));
                _adventureClueTargets.Add(_finaleScarf.GetComponent<LoboAdventureInteractable>());
                // Make the entire terminal stand the interactable. A panel
                // recessed behind its own solid base blocked the approach ray.
                AdventureTarget("Terminal zwalniania kolejki","office-terminal","Połącz numer i właściwy formularz.",new Vector3(-1.6f,.6f,37.6f),new Vector3(.78f,1.2f,.65f),steel);
                _adventureCreateBlock("Terminal / panel",new Vector3(-1.6f,1.30f,37.15f),new Vector3(.72f,.28f,.20f),amber,false);
                EstateSign("TERMINAL 01",new Vector3(-1.6f,1.43f,37.025f),.047f);
                EstateActorAt("Tesciowa","office-clerk","Pani z dziekanatu czasu",new Vector3(-1.7f,0,34.8f),1.69f);
                EstateActorAt("Piotr","office-piotr","Piotr",new Vector3(0,0,43.3f),1.85f);
                for(int side=-1;side<=1;side+=2)
                {
                    var bench=StreetBench("Ławka / poczekalnia");
                    bench.transform.localPosition=new Vector3(side*4.8f,0,42);
                    bench.transform.localRotation=Quaternion.Euler(0,-side*90,0);AddModeledObstacle(bench);
                }
                _adventureCreateBlock("Urząd / podsufitka",new Vector3(0,3.69f,36.5f),new Vector3(14,.14f,18.5f),wall,false);
                var whiteTube=GraphicsEmissive("office-tube",new Color(.74f,.91f,1f),.93f);
                var yellowTube=GraphicsEmissive("office-tube-warm",new Color(1f,.79f,.46f),.94f);
                foreach(float z in new[]{30.5f,34f,37.5f,41f,44f}){
                    _adventureCreateBlock("Urząd / oprawa",new Vector3(0,3.55f,z),new Vector3(2.4f,.12f,.4f),steel,false);
                    FxPart(_adventureRoot.transform,"Urząd / świetlówka",PrimitiveType.Cube,new Vector3(0,3.47f,z),new Vector3(2.22f,.045f,.28f),z<39?whiteTube:yellowTube);
                }
                DressFinaleOffice();
                DressReunionCounter();
                BuildRichOfficeDressing(_adventureRoot.transform);
                AddAdventureLight(new Vector3(-2.2f,3.25f,32),new Color(.87f,.95f,1),1.65f,10);
                AddAdventureLight(new Vector3(2.2f,3.25f,42),new Color(1,.85f,.65f),1.8f,10);
                var plaster=Resources.Load<Texture2D>("Art/Office/plaster");
                ApplyAdventureSurface(wall,plaster,new Vector2(4,3),new Color(.76f,.76f,.70f),.14f,0);
                ApplyAdventureSurface(floor,CreateAdventureTexture(LoboTextures.CreateOfficeTiles(256)),new Vector2(14,18.5f),Color.white,.32f,0);
                ApplyAdventureSurface(wood,Resources.Load<Texture2D>("Art/polyhaven_wood_planks"),new Vector2(2,2),new Color(.72f,.58f,.44f),.15f,0);
                ApplyFinaleWorldState();
            }finally{_adventureRoot=world;}
        }

        // A modest public-office palette: weathered ivory, petrol-green
        // enamel, slate, timber and amber details. All geometry is decorative
        // and stays outside the proven route; no new interactable or collider.
        private void OfficePlaque(string title,Vector3 position,float width,float size)
        {
            var enamel=new Color(.095f,.19f,.20f);
            _adventureCreateBlock("Urząd / tabliczka emaliowana",position+new Vector3(0,0,.035f),new Vector3(width,.29f,.055f),enamel,false);
            EstateSign(title,position+new Vector3(0,0,-.015f),size);
        }

        private void DressFinaleOffice()
        {
            Color enamel=new Color(.17f,.29f,.29f),trim=new Color(.11f,.17f,.16f),
                pale=new Color(.65f,.65f,.56f),brass=new Color(.58f,.42f,.22f),paper=new Color(.88f,.84f,.72f);
            // Low wainscoting and trim follow the existing side walls.
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*6.70f;
                _adventureCreateBlock("Urząd / lamperia boczna",new Vector3(x,.52f,36.4f),new Vector3(.055f,1.04f,17.9f),enamel,false);
                _adventureCreateBlock("Urząd / listwa lamperii",new Vector3(side*6.65f,1.07f,36.4f),new Vector3(.09f,.055f,17.9f),trim,false);
                _adventureCreateBlock("Urząd / cokół",new Vector3(side*6.63f,.08f,36.4f),new Vector3(.12f,.16f,17.9f),trim,false);
                // Corridor structural details stay on the wall, not in the gate.
                for(int i=0;i<4;i++)
                    _adventureCreateBlock("Urząd / pilaster",new Vector3(side*6.59f,2.29f,29.3f+i*4.4f),new Vector3(.19f,2.18f,.15f),pale,false);
            }
            _adventureCreateBlock("Urząd / lamperia tylna",new Vector3(0,.52f,45.32f),new Vector3(13.45f,1.04f,.05f),enamel,false);
            _adventureCreateBlock("Urząd / listwa tylna",new Vector3(0,1.07f,45.27f),new Vector3(13.45f,.055f,.09f),trim,false);
            // Frame, not a blocking ceiling: leave third-person camera clear.
            for(int side=-1;side<=1;side+=2)
            {
                _adventureCreateBlock("Bramka / ościeżnica",new Vector3(side*1.24f,1.4f,38.80f),new Vector3(.09f,2.8f,.14f),brass,false);
                _adventureCreateBlock("Bramka / próg",new Vector3(side*.62f,.010f,38.85f),new Vector3(1.24f,.018f,.30f),brass,false);
            }
            _adventureCreateBlock("Bramka / poprzeczka",new Vector3(0,2.83f,38.79f),new Vector3(2.56f,.08f,.13f),brass,false);
            for(int i=0;i<3;i++)
            {
                float z=30.6f+i*5.7f;
                _adventureCreateBlock("Urząd / oprawa świetlówki",new Vector3(0,3.35f,z),new Vector3(1.5f,.13f,.34f),trim,false);
                _adventureCreateBlock("Urząd / klosz świetlówki",new Vector3(0,3.25f,z),new Vector3(1.38f,.085f,.26f),paper,false);
            }
            // Reuse already bundled CC0 scans, not new heavy duplicate models.
            OfficeScannedProp("Krzesło urzędniczki","chair",new Vector3(-4.75f,0,35.05f),.95f,180,new Color(.72f,.73f,.67f));
            OfficeScannedProp("Monitor numerków CRT","television",new Vector3(-4.55f,1.1f,34.02f),.63f,0,new Color(.82f,.78f,.69f));
            OfficeScannedProp("Archiwum poczekalni","cabinet",new Vector3(-5.65f,0,44.30f),1.26f,0,new Color(.74f,.66f,.55f));
            // The receipt stays on the clear side of the counter.
            for(int i=0;i<5;i++)
                _adventureCreateBlock("Urząd / stos formularzy",new Vector3(-3.84f,1.12f+.022f*i,33.97f),new Vector3(.43f,.022f,.33f),i%2==0?paper:pale,false)
                    .transform.localRotation=Quaternion.Euler(0,3*i-7,0);
            _adventureCreateBlock("Urząd / tablica godzin",new Vector3(3.85f,1.75f,38.80f),new Vector3(2.65f,.52f,.06f),trim,false);
            EstateSign("Godziny przyjęć: 08–16",new Vector3(3.85f,1.82f,38.75f),.062f);
            EstateSign("Czas wolny wyłącznie na wniosek",new Vector3(3.85f,1.63f,38.75f),.047f);
        }

        private void OfficeScannedProp(string title,string asset,Vector3 position,float height,float yaw,Color tint)
        {
            var prefab=Resources.Load<GameObject>("Art/Office/"+asset);
            var albedo=Resources.Load<Texture2D>("Art/Office/"+asset+"_diffuse");
            if(prefab==null||albedo==null)return;
            var prop=SpawnAdventureModel(prefab,_adventureRoot.transform,title,height);
            prop.transform.localPosition=position;prop.transform.localRotation=Quaternion.Euler(0,yaw,0);
            if(!_adventureMaterials.TryGetValue(tint,out Material material)){
                material=new Material(Shader.Find("Standard"));material.color=tint;
                material.mainTexture=albedo;material.SetFloat("_Glossiness",.28f);
                _adventureMaterials[tint]=material;
            }
            foreach(var renderer in prop.GetComponentsInChildren<Renderer>(true)){
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)slots[i]=material;
                renderer.sharedMaterials=slots;
            }
            foreach(var animator in prop.GetComponentsInChildren<Animator>(true))animator.enabled=false;
        }

        // Story props on the waiting-room side, outside the collision-tested path.
        private void DressReunionCounter()
        {
            Color wood=new Color(.32f,.24f,.16f),paper=new Color(.90f,.83f,.65f),ink=new Color(.14f,.22f,.24f);
            _adventureCreateBlock("Raport / stolik",new Vector3(1.95f,.48f,44.1f),new Vector3(.84f,.96f,.53f),wood,false);
            _finaleDossier=_adventureCreateBlock("Raport R-60 / teczka",new Vector3(1.95f,1.14f,43.98f),new Vector3(.56f,.37f,.055f),paper,false).transform;
            _adventureCreateBlock("Raport / nagłówek",new Vector3(1.95f,1.28f,43.94f),new Vector3(.47f,.025f,.012f),ink,false);
            for(int i=0;i<3;i++)_adventureCreateBlock("Raport / pozycja rozliczenia",new Vector3(1.91f,1.20f-i*.058f,43.94f),new Vector3(.37f,.018f,.012f),ink,false);
            var stamp=_adventureCreateBlock("Raport / pieczęć",new Vector3(2.12f,1.045f,43.94f),new Vector3(.11f,.058f,.012f),new Color(.65f,.14f,.10f),false);
            stamp.transform.localRotation=Quaternion.Euler(0,0,-13);
            OfficePlaque("ROZLICZENIA CZASU / R-60",new Vector3(2.15f,1.85f,45.30f),2.65f,.056f);
            var panel=_adventureCreateBlock("Numer kolejki / tablica",new Vector3(-2.20f,2.25f,45.26f),new Vector3(2.10f,.48f,.10f),ink,false);
            var digits=new GameObject("Numer kolejki / komunikat");digits.transform.SetParent(_adventureRoot.transform,false);digits.transform.localPosition=new Vector3(-2.20f,2.25f,45.18f);
            _finaleNumber=digits.AddComponent<TextMesh>();_finaleNumber.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BindAdventureWorldText(_finaleNumber);
            _finaleNumber.fontSize=44;_finaleNumber.characterSize=.081f;_finaleNumber.anchor=TextAnchor.MiddleCenter;_finaleNumber.alignment=TextAlignment.Center;_finaleNumber.color=new Color(.98f,.71f,.31f);
        }

        private void ApplyFinaleWorldState()
        {
            if(_finaleGate!=null)_finaleGate.SetActive(!_adventureProgress.finaleGateOpened);
            if(_finaleNumber!=null)_finaleNumber.text=_adventureProgress.finaleGateOpened?"217  /  ZWOLNIONY":"216  /  PROSZĘ CZEKAĆ";
            if(_finaleReceipt!=null)_finaleReceipt.SetActive((_adventureProgress.finaleClues&LoboAdventureRules.FinaleReceipt)==0);
            if(_finaleScarf!=null)_finaleScarf.SetActive((_adventureProgress.finaleClues&LoboAdventureRules.FinaleScent)==0);
        }

        private void EnterFinaleOffice()
        {
            if(!LoboAdventureRules.StartFinale(_adventureProgress))return;
            _nextMapHint=0;UpdateAdventureWaypoint();
            _adventureModal?.RemoveFromHierarchy();_adventureModal=null;_adventureEnding=_adventureRadioOpen=false;
            NightVoice();ResetAdventureTouch();
            // The camera rig, Joanna and Kluska are separate children of the world.
            // Retire old geometry, triggers, lights and characters as a group.
            ClearDetailCells();
            foreach(Transform child in _adventureRoot.transform)
                if(child.gameObject!=_adventurePlayer && child.gameObject!=_adventureKluska && child.gameObject!=_adventureCameraRig){
                    child.gameObject.SetActive(false);Destroy(child.gameObject);
                }
            _shutter=null;
            _estateActors.Clear();_estateSigns.Clear();_estateSwing=null;_adventureClueTargets.Clear();
            _adventureFocus=null;_adventureDogSniffing=false;_adventureLastDogAlert="";
            BuildFinaleOffice();
            _adventureController.enabled=false;
            _adventurePlayer.transform.localPosition=new Vector3(0,.08f,LoboAdventureRules.FinaleSpawnZ);
            _adventureController.enabled=true;_adventureYaw=0;_adventurePitch=13;_adventureVerticalVelocity=0;
            _adventurePlayer.transform.localRotation=Quaternion.identity;
            InitializeAdventureGround();
            if(_adventureCameraRig!=null){
                _adventureCameraRig.transform.position=_adventurePlayer.transform.position;
                _adventureCameraRig.transform.rotation=Quaternion.identity;
                _adventureCameraRigVelocity=Vector3.zero;
                _streetBoom=0;
                _adventureCameraPitchVelocity=0f;
                _adventureCameraPreviousPlayerPosition=_adventurePlayer.transform.position;
                _adventureCameraHasPlayerSample=true;_adventureCameraGaitPhase=0f;
            }
            _adventureKluska.transform.position=_adventurePlayer.transform.position+new Vector3(-.75f,0,-.9f);
            if(_office!=null){_office.transform.localPosition=_adventureCameraOffset;_office.transform.localRotation=Quaternion.Euler(13,0,0);}
            ResetAdventureContacts();
            SetAdventureStatus("Urząd Rzeczy Zaginionych. Odszukaj kwit i odzyskaj godzinę Piotra.");
            UpdateAdventureHud();SaveAdventureProgress();
        }

        private bool TryFinaleInteraction(string id)
        {
            if(!id.StartsWith("office-"))return false;
            if(!_adventureProgress.finaleStarted||LoboAdventureRules.CampaignFinished(_adventureProgress))return true;
            if(id=="office-receipt"){
                if(LoboAdventureRules.RecordFinaleClue(_adventureProgress,LoboAdventureRules.FinaleReceipt)){_audio?.PlayStamp();ApplyFinaleWorldState();}
                SetAdventureStatus("Kwit nr 217. Zamówiono godzinę, ale system wciąż jej nie wydał.");return true;
            }
            if(id=="office-scent"){
                if(_adventureKluska==null||_adventureFocus==null||Vector3.Distance(_adventureKluska.transform.position,_adventureFocus.transform.position)>3.15f){
                    SetAdventureStatus("Przyprowadź Kluskę bliżej szalika.");return true;}
                if(LoboAdventureRules.RecordFinaleClue(_adventureProgress,LoboAdventureRules.FinaleScent)){_kluskaMotion?.OneShot("eat",1.2f);_audio?.PlayStamp();ApplyFinaleWorldState();}
                SetAdventureStatus("Kluska wyczuła Piotra za bramką poczekalni!");return true;
            }
            if(id=="office-clerk"){
                OpenEstateDialogue("Pani z dziekanatu czasu","Czas zaginiony wydajemy od 8 do 16. Poza godzinami urzędowania czas oczywiście nie istnieje.",
                    new[]{"Jak odzyskać jedną zagubioną godzinę?","Czy można złożyć skargę na kolejkę?"},choice=>{
                    if(choice==1){SetAdventureStatus("Skargę na brak czasu rozpatrujemy w ciągu trzydziestu dni roboczych.");return false;}
                    LoboAdventureRules.RecordFinaleClue(_adventureProgress,LoboAdventureRules.FinaleRule);
                    SetAdventureStatus("Formularz R-60, odzyskanie 60 minut. Potrzebny też numer kolejki i rozpoznanie rzeczy właściciela.");return true;
                });return true;
            }
            if(id=="office-terminal"){
                if(_adventureProgress.finaleGateOpened){SetAdventureStatus("Bramka jest otwarta. Piotr czeka za nią.");return true;}
                if((_adventureProgress.finaleClues&LoboAdventureRules.FinaleAll)!=LoboAdventureRules.FinaleAll){SetAdventureStatus("Terminal wymaga kwitu, procedury oraz potwierdzenia tropu przez Kluskę.");return true;}
                OpenEstateDialogue("Terminal 01","Wprowadź numer kolejki i formularz odpowiadający jednej zagubionej godzinie.",
                    new[]{"217 • R-60","217 • P-15","600 • Z-00"},choice=>{
                    if(!LoboAdventureRules.OpenFinaleGate(_adventureProgress,choice)){
                        SetAdventureStatus("Błąd formularza. Urząd naliczył zero minut kary, bo nie ma na to czasu.");return false;}
                    ApplyFinaleWorldState();_audio?.PlayStamp();
                    SetAdventureStatus("Numer i formularz prawidłowe. Poczekalnia otwarta!");return true;
                });return true;
            }
            if(id=="office-piotr"){
                if(!_adventureProgress.finaleGateOpened){SetAdventureStatus("Najpierw otwórz bramkę.");return true;}
                if(!_adventureProgress.metPiotr&&_estateActors.TryGetValue(id,out var piotr)){
                    _adventureProgress.metPiotr=true;
                    StartInterlude(Interlude.Reunion,piotr.root.transform);
                }else OpenPiotrChoice();
                return true;
            }
            return true;
        }

        private void OpenPiotrChoice()
        {
                string story="Raport zawiera godziny potrącone mieszkańcom. Bramka jest otwarta, ale musimy zdecydować, co zrobimy z dowodem.";
                if(_adventureProgress.letterStage==2)story+=" List Haliny potwierdza jedno z potrąceń.";
                else if(_adventureProgress.garageProof)story+=" Kalka z garażu potwierdza zapis w aktach.";
                bool refund=LoboAdventureRules.CanRefundTime(_adventureProgress);
                if(refund)story="Zegar chodzi. Z podpisami z paczki Zenka możemy unieważnić potrącenia, ale musimy oddać oryginał.";
                else if(_adventureProgress.parcelChoice==2)story="Przespałaś zebranie? Wybrali cię na prezesa. Twoje pierwsze pismo to skarga na ciebie.";
                if(_adventureProgress.piotrBroadcast==1)story+=" Halina sprostowała plotkę na cały blok. Wolałbym romans. Teraz wszyscy pytają mnie o godzinę.";
                if(_adventureProgress.piotrBroadcast==2)story+=" Dziękuję, że zachowałaś nagranie. Chciałem ci dać na rocznicę godzinę snu. Trafiłem na kobietę, która od marca nie ma nawet minuty.";
                var options=refund?new[]{"Ujawnijmy raport mieszkańcom.","Zachowajmy akta.","Oddaj oryginał. Unieważnij potrącenia."}:
                    new[]{"Ujawnijmy raport mieszkańcom.","Wracamy do domu, akta zachowamy dla siebie."};
                OpenEstateDialogue("Piotr",story+" Co robimy z raportem?",options,choice=>{
                    if(!LoboAdventureRules.FinishFinale(_adventureProgress,choice+1))return false;
                    _adventureHud.schedule.Execute(ShowCampaignEnding).StartingIn(350);return true;
                });
        }

        private void ShowCampaignEnding()
        {
            if(!_adventureActive||!LoboAdventureRules.CampaignFinished(_adventureProgress))return;
            if(!_adventureProgress.homeFinaleSeen&&StartHomeScene(true))return;
            _adventureModal?.RemoveFromHierarchy();_adventureRadioOpen=false;_adventureEnding=true;
            _adventureModal=new VisualElement();
            _adventureModal.AddToClassList("field-dialogue");
            _adventureModal.style.position=Position.Absolute;_adventureModal.style.bottom=8;
            _adventureModal.style.paddingLeft=_adventureModal.style.paddingRight=13;
            _adventureModal.style.paddingTop=_adventureModal.style.paddingBottom=10;
            StyleAdventurePanel(_adventureModal,FieldNight,FieldBrass);
            _adventureHud.Add(_adventureModal);LayoutAdventureDialogue();
            var reportBody=new ScrollView(ScrollViewMode.Vertical);
            reportBody.style.flexShrink=1;reportBody.style.minHeight=0;_adventureModal.Add(reportBody);
            AdventureLabel(reportBody,"PIOTR ODNALEZIONY",20,FieldBrass,true);
            AdventureLabel(reportBody,"Zadania poboczne  "+LoboAdventureRules.TotalSideQuestsDone(_adventureProgress)+"/"+LoboAdventureRules.SideQuestCount+
                "    •    Sekrety  "+LoboAdventureRules.TotalDiscoveries(_adventureProgress)+"/"+LoboAdventureRules.DiscoveryCount,12,FieldMint,true);
            if(_adventureProgress.piotrBroadcast!=0)
                Text(reportBody,LoboAdventureRules.CallsEpilogue(_adventureProgress),14+_captionBoost,false,Ice);
            if(_adventureProgress.finaleEnding==3){
                Text(reportBody,"FINAŁ / GODZINA DLA BLOKU",15,true,Ice);
                Text(reportBody,"Piotr wsunął oryginał do kasownika. Na całym Ikarze zegary cofnęły się o godzinę. Nocna zmiana poszła do domu. Halina zdążyła zaparzyć herbatę, zanim wystygła. Bombel ogłosił, że po raz pierwszy ma godzinę z własnego budżetu.",14+_captionBoost,false,Color.white);
                Text(reportBody,"Urząd przestał istnieć o 19.10. O 19.11 przyszedł list z prośbą o zaświadczenie, że go nie ma.",14+_captionBoost,false,Ice);
                NightVoice("Cały blok odzyskał godzinę. Piotr wrócił do domu.");
                SaveAdventureProgress();AdventureAction(_adventureModal,"WRÓĆ DO MENU",ExitAdventure,true).style.flexShrink=0;return;
            }
            bool report=_adventureProgress.finaleEnding==1;
            Text(reportBody,report?"Osiedle dostało kopię raportu. Bombel zorganizował komisję spraw czasu wolnego. Urząd ogłosił, że rozpatrzy sprawę niezwłocznie, czyli w przyszłym kwartale.":"Asia zachowała akta w rodzinnym archiwum. Piotr wrócił z bułkami, Kluska dostała smakołyk. Teściowa uznała, że od początku wiedziała, gdzie był.",14+_captionBoost,false,Color.white);
            if(_adventureProgress.parishDecision!=0)
                Text(reportBody,_adventureProgress.parishDecision==1?"Irena zdjęła klepsydrę Piotra. Na odwrocie napisała „Chleb na jutro już opłacony”.":report?"Podpis Piotra uruchomił wypłatę zaległych minut dla nocnej zmiany.":"Protokół został w szufladzie. Dozorca nadal przychodzi siedemnaście minut wcześniej.",14+_captionBoost,false,Ice);
            if((_adventureProgress.releasedMask&3)==3)
                Text(reportBody,report?"Na zebranie przyszły też dwa Cienie. Zamiast dowodów osobistych pokazały paski płac. Po raz pierwszy sala wstała dla nocnej zmiany.":"Na klatce ktoś zgasił światło. Dwa Cienie dostały wolne i poszły na ryby.",14+_captionBoost,false,Ice);
            else if((_adventureProgress.releasedMask&2)!=0)
                Text(reportBody,"Strażnik odzyskał nadgodziny. Bez kalki reszta bloku wciąż czeka na wyrównanie.",14+_captionBoost,false,Ice);
            else if(_adventureProgress.garageProof)Text(reportBody,report?
                "Kalka z garażu rozstrzyga spór. Cała klatka odzyskuje potrącone godziny. Halina swoją oddaje wnukowi.":"W domu Piotr chowa kalkę pod obrusem. Rano na wycieraczce leży kolejny rachunek za czas.",14+_captionBoost,false,Ice);
            Text(reportBody,report?"FINAŁ: CZAS DLA WSZYSTKICH":"FINAŁ: WRACAMY DO DOMU",12,true,Ice);
            NightVoice(report?"Piotr odnaleziony. Raport trafił do mieszkańców.":"Piotr odnaleziony. Asia i Kluska wracają do domu.");
            SaveAdventureProgress();AdventureAction(_adventureModal,"WRÓĆ DO MENU",ExitAdventure,true).style.flexShrink=0;
        }
    }
}
