using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private GameObject _finaleOffice,_finaleGate,_finaleReceipt,_finaleScarf;
        private void ResetFinaleOffice(){_finaleOffice=_finaleGate=_finaleReceipt=_finaleScarf=null;}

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
                EstateSign("URZĄD RZECZY ZAGINIONYCH",new Vector3(0,2.78f,38.82f),.15f);
                EstateSign("POCZEKALNIA • CZAS NIEOBOWIĄZUJĄCY",new Vector3(0,2.6f,45.30f),.13f);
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
                EstateSign("TERMINAL 01",new Vector3(-1.6f,1.62f,37.45f),.09f);
                EstateActorAt("Tesciowa","office-clerk","Pani z dziekanatu czasu",new Vector3(-1.7f,0,34.8f),1.69f);
                EstateActorAt("Piotr","office-piotr","Piotr",new Vector3(0,0,43.3f),1.85f);
                var benchPrefab=LoadAdventureCharacter("ParkBench");
                if(benchPrefab!=null)for(int side=-1;side<=1;side+=2)
                {
                    var bench=SpawnAdventureModel(benchPrefab,_adventureRoot.transform,"Ławka / poczekalnia",.85f);
                    bench.transform.localPosition=new Vector3(side*4.8f,0,42);
                    bench.transform.localRotation=Quaternion.Euler(0,side*90,0);
                }
                AddAdventureLight(new Vector3(0,3.2f,32),new Color(.81f,.88f,1),2.1f,12);
                AddAdventureLight(new Vector3(0,3.2f,42),new Color(1,.82f,.62f),1.8f,10);
                var plaster=Resources.Load<Texture2D>("Art/Office/plaster");
                ApplyAdventureSurface(wall,plaster,new Vector2(4,3),new Color(.76f,.76f,.70f),.14f,0);
                ApplyAdventureSurface(floor,CreateAdventureTexture(LoboTextures.CreateConcrete(192)),new Vector2(5,6),Color.white,.20f,0);
                ApplyAdventureSurface(wood,Resources.Load<Texture2D>("Art/polyhaven_wood_planks"),new Vector2(2,2),new Color(.72f,.58f,.44f),.15f,0);
                ApplyFinaleWorldState();
            }finally{_adventureRoot=world;}
        }

        private void ApplyFinaleWorldState()
        {
            if(_finaleGate!=null)_finaleGate.SetActive(!_adventureProgress.finaleGateOpened);
            if(_finaleReceipt!=null)_finaleReceipt.SetActive((_adventureProgress.finaleClues&LoboAdventureRules.FinaleReceipt)==0);
            if(_finaleScarf!=null)_finaleScarf.SetActive((_adventureProgress.finaleClues&LoboAdventureRules.FinaleScent)==0);
        }

        private void EnterFinaleOffice()
        {
            if(!LoboAdventureRules.StartFinale(_adventureProgress))return;
            _adventureModal?.RemoveFromHierarchy();_adventureModal=null;_adventureEnding=_adventureRadioOpen=false;
            NightVoice();ResetAdventureTouch();
            // The camera is under the player, and the dog is its own root child.
            // Retire old geometry, triggers, lights and characters as a group.
            foreach(Transform child in _adventureRoot.transform)
                if(child.gameObject!=_adventurePlayer && child.gameObject!=_adventureKluska){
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
            _adventureKluska.transform.position=_adventurePlayer.transform.position+new Vector3(-.75f,0,-.9f);
            if(_office!=null){_office.transform.localPosition=_adventureCameraOffset;_office.transform.localRotation=Quaternion.Euler(13,0,0);}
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
                OpenEstateDialogue("Piotr","Asia! Obiecuję, że wyszedłem po bułki. Pani w kasie powiedziała, że promocja zawiera godzinę gratis. Nie doczytałem regulaminu.",
                    new[]{"Ujawnijmy raport mieszkańcom.","Wracamy do domu, akta zachowamy dla siebie."},choice=>{
                    if(!LoboAdventureRules.FinishFinale(_adventureProgress,choice+1))return false;
                    _adventureHud.schedule.Execute(ShowCampaignEnding).StartingIn(350);return true;
                });return true;
            }
            return true;
        }

        private void ShowCampaignEnding()
        {
            if(!_adventureActive||!LoboAdventureRules.CampaignFinished(_adventureProgress))return;
            _adventureModal?.RemoveFromHierarchy();_adventureRadioOpen=false;_adventureEnding=true;
            _adventureModal=new VisualElement();
            _adventureModal.style.position=Position.Absolute;_adventureModal.style.left=Length.Percent(7);_adventureModal.style.right=Length.Percent(7);
            _adventureModal.style.bottom=15;_adventureModal.style.paddingLeft=_adventureModal.style.paddingRight=13;
            _adventureModal.style.paddingTop=_adventureModal.style.paddingBottom=12;_adventureModal.style.backgroundColor=new Color(.022f,.041f,.055f,.98f);
            _adventureHud.Add(_adventureModal);
            Text(_adventureModal,"PIOTR ODNALEZIONY",22,true,Gold);
            bool report=_adventureProgress.finaleEnding==1;
            Text(_adventureModal,report?"Osiedle dostało kopię raportu. Bombel zorganizował komisję spraw czasu wolnego. Urząd ogłosił, że rozpatrzy sprawę niezwłocznie, czyli w przyszłym kwartale.":"Asia zachowała akta w rodzinnym archiwum. Piotr wrócił z bułkami, Kluska dostała smakołyk. Teściowa uznała, że od początku wiedziała, gdzie był.",14,false,Color.white);
            if((_adventureProgress.releasedMask&3)==3)
                Text(_adventureModal,report?"Na zebranie przyszły też dwa Cienie. Zamiast dowodów osobistych pokazały paski płac. Po raz pierwszy sala wstała dla nocnej zmiany.":"Na klatce ktoś zgasił światło. Dwa Cienie dostały wolne i poszły na ryby.",14,false,Ice);
            else if((_adventureProgress.releasedMask&2)!=0)
                Text(_adventureModal,"Strażnik odzyskał nadgodziny. Bez kalki reszta bloku wciąż czeka na wyrównanie.",14,false,Ice);
            else if(_adventureProgress.garageProof)Text(_adventureModal,report?
                "Kalka z garażu rozstrzyga spór. Cała klatka odzyskuje potrącone godziny. Halina swoją oddaje wnukowi.":"W domu Piotr chowa kalkę pod obrusem. Rano na wycieraczce leży kolejny rachunek za czas.",14,false,Ice);
            Text(_adventureModal,report?"FINAŁ: CZAS DLA WSZYSTKICH":"FINAŁ: WRACAMY DO DOMU",12,true,Ice);
            NightVoice(report?"Piotr odnaleziony. Raport trafił do mieszkańców.":"Piotr odnaleziony. Asia i Kluska wracają do domu.");
            SaveAdventureProgress();AdventureAction(_adventureModal,"WRÓĆ DO MENU",ExitAdventure,true);
        }
    }
}
