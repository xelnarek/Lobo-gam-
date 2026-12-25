using System.Collections.Generic;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    /// <summary>
    /// Optional Bulwar Ikara comedy and winter-event set.
    /// All geometry is assembled from bundled Unity primitives and local procedural textures,
    /// so the WebGL build has no runtime network dependency or extra package requirement.
    /// </summary>
    public sealed partial class LoboUnityShell
    {
        private GameObject _depositBottle;
        private Vector3 _depositBottleHome;
        private Light _depositLed;
        private GameObject _depositLabelTarget;
        private GameObject _holidayCordTarget;
        private Light _holidayTreeLight;
        private readonly List<Renderer> _holidayBulbs = new List<Renderer>();
        private GameObject _seasonalBuiltForRoot;

        private GameObject SeasonalPart(string name, Vector3 position, Vector3 scale,
            Color color, PrimitiveType shape = PrimitiveType.Cube)
        {
            return _adventureCreateBlock(name, position, scale, color, false, shape);
        }

        private void SeasonalSign(string text, Vector3 position, float size, float facing = 0f)
        {
            EstateSign(text, position, size, facing, true);
        }

        private void BuildSeasonalSet()
        {
            if (_adventureRoot == null || _adventureProgress == null || _seasonalBuiltForRoot == _adventureRoot) return;
            _seasonalBuiltForRoot = _adventureRoot;
            _holidayBulbs.Clear();

            // Bottle-return machine: a proper metal cabinet, illuminated status panel and
            // a narrow slot that is visibly smaller than Roman's bottle and his patience.
            Color machinePaint = new Color(.29f,.34f,.35f);
            Color machineTrim = new Color(.12f,.16f,.17f);
            Color red = new Color(.54f,.08f,.055f);
            Color glass = new Color(.17f,.27f,.28f);
            var machine = _adventureCreateBlock("BUTELKOMAT / szafa", new Vector3(-15.25f,1.12f,-59.05f),
                new Vector3(1.35f,2.24f,.84f), machinePaint);
            machine.transform.localRotation = Quaternion.Euler(0,180,0);
            var machineHit = machine.AddComponent<LoboAdventureInteractable>();
            machineHit.Id = "estate-deposit-machine";
            machineHit.Prompt = "Sprawdź komunikat butelkomatu.";
            SeasonalPart("Butelkomat / cokół",new Vector3(-15.25f,.10f,-59.05f),new Vector3(1.42f,.20f,.91f),machineTrim);
            SeasonalPart("Butelkomat / górna listwa",new Vector3(-15.25f,2.23f,-58.59f),new Vector3(1.36f,.10f,.12f),red);
            SeasonalPart("Butelkomat / ekran",new Vector3(-15.25f,1.72f,-58.57f),new Vector3(.82f,.42f,.055f),new Color(.025f,.075f,.065f));
            SeasonalPart("Butelkomat / szczelina",new Vector3(-15.25f,1.13f,-58.57f),new Vector3(.62f,.12f,.045f),machineTrim);
            SeasonalPart("Butelkomat / klapka",new Vector3(-15.25f,.78f,-58.57f),new Vector3(.72f,.24f,.06f),machineTrim);
            SeasonalPart("Butelkomat / przycisk",new Vector3(-14.86f,1.43f,-58.53f),new Vector3(.10f,.10f,.05f),new Color(.80f,.17f,.08f),PrimitiveType.Sphere);
            _depositLed = AddSeasonalPointLight(new Vector3(-15.25f,1.98f,-58.36f),red,.25f,2.4f);
            SeasonalSign("ZWROT OPAKOWAŃ  /  SYSTEM 7B",new Vector3(-15.25f,2.42f,-58.55f),.075f,180);
            SeasonalSign("WŁÓŻ BUTELKĘ DNEM DO PRZODU",new Vector3(-15.25f,.48f,-58.55f),.055f,180);

            // Reuse the bundled plaster texture as worn painted metal and real paper texture
            // for the fallen barcode label. No external URL or missing asset can break startup.
            var painted = EstateMaterial(machinePaint);
            painted.SetFloat("_Metallic",.64f);
            painted.SetFloat("_Glossiness",.58f);
            Texture2D machineTexture = Resources.Load<Texture2D>("AdventureMaterials/enamel");
            if (machineTexture == null) machineTexture = CreateAdventureTexture(LoboTextures.CreateWornEnamel(192));
            if (machineTexture != null) {
                painted.mainTexture = machineTexture;
                painted.mainTextureScale = new Vector2(1.3f,2.1f);
            }

            // Pan Roman is a reused, rigged estate resident. The bottle is caught at an
            // impossible angle in front of the slot, so the joke reads before the dialogue.
            EstateActorAt("Sasiad","estate-deposit-npc","Pan Roman / klient butelkomatu",
                new Vector3(-12.25f,0,-58.45f),1.76f);
            _depositBottle = new GameObject("Butelka Romana / rekwizyt");
            _depositBottle.transform.SetParent(_adventureRoot.transform,false);
            _depositBottleHome = new Vector3(-14.22f,1.03f,-58.10f);
            _depositBottle.transform.localPosition = _depositBottleHome;
            var bottleBody = SeasonalPart("Butelka / szkło",_depositBottleHome,new Vector3(.19f,.62f,.19f),glass,PrimitiveType.Cylinder);
            bottleBody.transform.SetParent(_depositBottle.transform,true);
            bottleBody.transform.localRotation = Quaternion.Euler(90,0,39);
            var bottleNeck = SeasonalPart("Butelka / szyjka",_depositBottleHome+new Vector3(.20f,.22f,0),
                new Vector3(.105f,.20f,.105f),glass,PrimitiveType.Cylinder);
            bottleNeck.transform.SetParent(_depositBottle.transform,true);
            bottleNeck.transform.localRotation = Quaternion.Euler(90,0,39);
            var bottleCap = SeasonalPart("Butelka / kapsel",_depositBottleHome+new Vector3(.29f,.28f,0),
                new Vector3(.12f,.08f,.12f),new Color(.73f,.57f,.17f),PrimitiveType.Cylinder);
            bottleCap.transform.SetParent(_depositBottle.transform,true);
            bottleCap.transform.localRotation = Quaternion.Euler(90,0,39);
            var bottleLabel = SeasonalPart("Butelka / etykieta",_depositBottleHome+new Vector3(-.02f,.02f,-.04f),
                new Vector3(.18f,.18f,.012f),new Color(.82f,.77f,.60f));
            bottleLabel.transform.SetParent(_depositBottle.transform,true);
            _depositLabelTarget = AdventureTarget("Zagięta etykieta z kodem","estate-deposit-label",
                "Kluska może znaleźć oderwaną etykietę przy koszu.",new Vector3(-17.05f,.10f,-62.25f),
                new Vector3(.32f,.045f,.22f),new Color(.83f,.77f,.60f));
            var labelPaper = EstateMaterial(new Color(.83f,.77f,.60f));
            labelPaper.mainTexture = CreateAdventureTexture(LoboTextures.CreatePaper(96));
            _depositLabelTarget.SetActive(_adventureProgress.depositQuestStarted &&
                _adventureProgress.depositMachineInspected && !_adventureProgress.depositLabelFound);
            _adventureClueTargets.Add(_depositLabelTarget.GetComponent<LoboAdventureInteractable>());
            SeasonalSign("PUNKT ZWROTU  /  PARAGON NIE JEST BUTELKĄ",new Vector3(-15.25f,2.68f,-58.55f),.055f,180);

            var spareBin = LoadAdventureCharacter("TrashBin");
            if (spareBin != null) {
                var bin = SpawnAdventureModel(spareBin,_adventureRoot.transform,"Kosz / okolica butelkomatu",.92f);
                bin.transform.localPosition = new Vector3(-17.2f,0,-62.9f);
                bin.transform.localRotation = Quaternion.Euler(0,22,0);
            }
            SeasonalPart("Butelkomat / kostka brukowa",new Vector3(-15.45f,.035f,-60.8f),
                new Vector3(4.5f,.07f,4.0f),new Color(.27f,.29f,.28f));

            BuildHolidayCorner();
            BuildHiddenSanta();
        }

        private Light AddSeasonalPointLight(Vector3 position,Color color,float intensity,float range)
        {
            var root = new GameObject("LOBO / światło sezonowe");
            root.transform.SetParent(_adventureRoot.transform,false);
            root.transform.localPosition = position;
            var light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        private void BuildHolidayCorner()
        {
            Vector3 tree = new Vector3(11.9f,0,-65.2f);
            Color evergreen = new Color(.055f,.23f,.13f);
            Color trunk = new Color(.26f,.16f,.09f);
            Color frostColor=new Color(.70f,.77f,.79f);
            var frost=SeasonalPart("Bulwar Ikara / szron przy choince",new Vector3(11.25f,.025f,-64.25f),
                new Vector3(2.4f,.035f,1.8f),frostColor);
            var frostMaterial=EstateMaterial(frostColor);
            frostMaterial.mainTexture=CreateAdventureTexture(LoboTextures.CreateFrost(128));
            frostMaterial.mainTextureScale=new Vector2(2.4f,1.8f);
            SeasonalPart("Choinka / pień",tree+Vector3.up*.62f,new Vector3(.22f,1.25f,.22f),trunk,PrimitiveType.Cylinder);
            for(int i=0;i<3;i++) {
                float y=.75f+i*.53f;
                float size=1.58f-i*.39f;
                SeasonalPart("Choinka / gałąź",tree+Vector3.up*y,new Vector3(size,.82f,size),evergreen,PrimitiveType.Sphere);
            }
            SeasonalPart("Choinka / gwiazda",tree+Vector3.up*2.35f,new Vector3(.25f,.25f,.25f),
                new Color(.95f,.68f,.18f),PrimitiveType.Sphere);
            Color[] bulbColors = {
                new Color(.92f,.12f,.08f),new Color(.98f,.68f,.15f),
                new Color(.13f,.46f,.84f),new Color(.90f,.83f,.63f)
            };
            for(int i=0;i<12;i++) {
                float t=i/11f;
                float y=.55f+t*1.55f;
                float radius=.68f-t*.34f;
                float angle=i*2.38f;
                Vector3 p=tree+new Vector3(Mathf.Cos(angle)*radius,y,Mathf.Sin(angle)*radius);
                var bulb=SeasonalPart("Choinka / lampka",p,new Vector3(.105f,.105f,.105f),bulbColors[i%bulbColors.Length],PrimitiveType.Sphere);
                var renderer=bulb.GetComponent<Renderer>();
                if(renderer!=null) {
                    var mat=renderer.sharedMaterial;
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor",bulbColors[i%bulbColors.Length]*.18f);
                    _holidayBulbs.Add(renderer);
                }
            }
            _holidayTreeLight = AddSeasonalPointLight(tree+Vector3.up*1.45f,new Color(1f,.68f,.35f),.12f,6f);
            SeasonalSign("CHOINKA WSPÓLNOTY  /  WNIOSEK 24-B",tree+new Vector3(0,2.68f,.02f),.07f,0);
            var treeTarget = AdventureTarget("Choinka / skrzynka sterująca","estate-holiday-tree",
                "Sprawdź, dlaczego choinka wspólnoty nie świeci.",
                tree+new Vector3(.62f,.52f,.18f),new Vector3(.32f,.48f,.25f),new Color(.22f,.28f,.29f));
            var cord = SeasonalPart("Przedłużacz / zwinięty kabel",new Vector3(10.0f,.12f,-63.35f),
                new Vector3(.52f,.08f,.20f),new Color(.12f,.14f,.15f),PrimitiveType.Cylinder);
            cord.transform.localRotation=Quaternion.Euler(0,0,90);
            _holidayCordTarget=AdventureTarget("Przedłużacz z wtyczką","estate-holiday-cord",
                "Kluska może znaleźć przedłużacz porzucony przy paletach.",new Vector3(10.0f,.12f,-63.35f),
                new Vector3(.55f,.08f,.28f),new Color(.12f,.14f,.15f));
            _holidayCordTarget.SetActive(_adventureProgress.holidayEventStarted &&
                !_adventureProgress.holidayCordFound);
            _adventureClueTargets.Add(_holidayCordTarget.GetComponent<LoboAdventureInteractable>());
            for(int i=0;i<3;i++) {
                var box=SeasonalPart("Prezenty / skrzynka",new Vector3(12.55f+i*.48f,.28f,-66.15f),
                    new Vector3(.42f,.46f,.42f),i==1?new Color(.61f,.08f,.06f):new Color(.17f,.27f,.23f));
                box.transform.localRotation=Quaternion.Euler(0,i*17f,0);
                SeasonalPart("Prezenty / wstążka",new Vector3(12.55f+i*.48f,.52f,-66.15f),
                    new Vector3(.46f,.045f,.46f),new Color(.84f,.68f,.24f),PrimitiveType.Cube);
            }
        }

        private void BuildHiddenSanta()
        {
            // No Santa prefab exists in the checked-in AdventureCC0 resources. Build a small,
            // recognisable low-poly figure from primitives and conceal it behind utility crates.
            Vector3 p=new Vector3(16.65f,0,-67.05f);
            SeasonalPart("Święty Mikołaj / czerwony płaszcz",p+Vector3.up*.93f,
                new Vector3(.64f,1.02f,.48f),new Color(.57f,.045f,.055f),PrimitiveType.Capsule);
            SeasonalPart("Święty Mikołaj / pas",p+new Vector3(0,.92f,-.01f),
                new Vector3(.67f,.10f,.50f),new Color(.08f,.09f,.09f));
            SeasonalPart("Święty Mikołaj / klamra",p+new Vector3(0,.92f,-.28f),
                new Vector3(.15f,.12f,.035f),new Color(.91f,.69f,.22f));
            SeasonalPart("Święty Mikołaj / głowa",p+Vector3.up*1.68f,
                new Vector3(.43f,.46f,.40f),new Color(.78f,.57f,.42f),PrimitiveType.Sphere);
            SeasonalPart("Święty Mikołaj / broda",p+new Vector3(0,1.40f,-.17f),
                new Vector3(.47f,.46f,.27f),new Color(.91f,.90f,.84f),PrimitiveType.Sphere);
            SeasonalPart("Święty Mikołaj / czapka",p+Vector3.up*1.98f,
                new Vector3(.48f,.28f,.44f),new Color(.58f,.035f,.04f),PrimitiveType.Sphere);
            SeasonalPart("Święty Mikołaj / pompon",p+new Vector3(.16f,2.12f,-.01f),
                new Vector3(.16f,.16f,.16f),new Color(.94f,.91f,.83f),PrimitiveType.Sphere);
            for(int side=-1;side<=1;side+=2) {
                SeasonalPart("Święty Mikołaj / rękaw",p+new Vector3(side*.43f,1.02f,0),
                    new Vector3(.20f,.64f,.22f),new Color(.55f,.04f,.05f),PrimitiveType.Capsule);
                SeasonalPart("Święty Mikołaj / mankiet",p+new Vector3(side*.44f,.70f,-.01f),
                    new Vector3(.22f,.12f,.23f),new Color(.91f,.90f,.84f));
                SeasonalPart("Święty Mikołaj / but",p+new Vector3(side*.20f,.14f,-.05f),
                    new Vector3(.25f,.24f,.38f),new Color(.08f,.075f,.07f));
            }
            SeasonalPart("Paleta / zasłona lewa",new Vector3(15.95f,.52f,-67.75f),
                new Vector3(1.10f,1.04f,.18f),new Color(.27f,.22f,.15f));
            SeasonalPart("Paleta / skrzynka",new Vector3(17.25f,.52f,-66.35f),
                new Vector3(.72f,1.02f,.78f),new Color(.31f,.24f,.16f));
            SeasonalPart("Paleta / skrzynka górna",new Vector3(16.65f,1.20f,-67.65f),
                new Vector3(.82f,.36f,.56f),new Color(.28f,.21f,.14f));
            SeasonalPart("Ukryty prezent / papier",p+new Vector3(-.65f,.23f,-.14f),
                new Vector3(.38f,.34f,.38f),new Color(.62f,.07f,.06f));
            var santaTarget=AdventureTarget("Ślad przy paletach","estate-santa",
                "Kluska uporczywie węszy przy stercie palet. Sprawdź, co się tam ukryło.",
                p+new Vector3(0,1.05f,-.42f),new Vector3(.76f,1.35f,.48f),
                new Color(.62f,.12f,.08f));
            santaTarget.GetComponent<Renderer>().enabled=false;
            santaTarget.SetActive(!_adventureProgress.santaFound);
            _adventureClueTargets.Add(santaTarget.GetComponent<LoboAdventureInteractable>());
        }

        private bool TrySeasonalInteraction(string id)
        {
            switch(id)
            {
                case "estate-deposit-npc":
                    if(_adventureProgress.depositQuestDone) {
                        OpenEstateDialogue("Pan Roman / po zwrocie",
                            "Oddałem butelkę. Automat wydał 50 groszy, ale pobrał 80 groszy opłaty manipulacyjnej. Bilans się zgadza, bo mam paragon.",
                            new[]{"Czy automat już działa?","Trzymam kciuki."},choice=>{
                                SetAdventureStatus(choice==0?"Roman: działa. Teraz nie przyjmuje tylko butelek z nakrętką, bez nakrętki i w godzinach parzystych.":"Roman: dziękuję. Wydrukowałem podziękowanie w trzech kopiach.");
                                return false;
                            });
                        return true;
                    }
                    if(!_adventureProgress.depositQuestStarted) {
                        OpenEstateDialogue("Pan Roman / klient butelkomatu",
                            "Panie, ta maszyna ma otwór jak do listu, a butelka jest jak do butelki. Próbowałem już pionowo, poziomo i po dobroci. Automat oddał mi numer reklamacji, ale nie butelkę.",
                            new[]{"Pomogę. Najpierw obejrzę automat.","Proszę spróbować złożyć ją na pół."},choice=>{
                                if(choice!=0)return false;
                                LoboAdventureRules.StartDepositQuest(_adventureProgress);
                                SetAdventureStatus("Roman: etykieta gdzieś odpadła. Automat lubi kody bardziej niż ludzi.");
                                if(_depositLabelTarget!=null)_depositLabelTarget.SetActive(false);
                                SaveAdventureProgress();return true;
                            });
                        return true;
                    }
                    if(!_adventureProgress.depositLabelFound) {
                        SetAdventureStatus("Roman: nadal nie włożyłem butelki. Sprawdź ekran, a potem poproś Kluskę o trop etykiety.");
                        return true;
                    }
                    OpenEstateDialogue("Pan Roman / ostatnia próba",
                        "Jest etykieta! Tylko proszę bez siłowania się z automatem. On ma gwarancję, a ja mam kręgosłup.",
                        new[]{"Wyprostuj kod, oczyść szybkę i wsuń butelkę spokojnie dnem do przodu.",
                            "Uderz butelką trzy razy. Za czwartym razem maszyna zrozumie."},choice=>{
                            if(!LoboAdventureRules.CompleteDepositQuest(_adventureProgress,choice)) {
                                SetAdventureStatus("Automat wyświetlił: „PROSZĘ NIE NEGOCJOWAĆ Z URZĄDZENIEM”. Roman odsuwa się o krok.");
                                return false;
                            }
                            if(_depositLed!=null)_depositLed.color=new Color(.18f,.85f,.36f);
                            _audio?.PlayStamp();
                            SetAdventureStatus("PRZYJĘTO. Zwrot: 0,50 zł. Roman świętuje, jakby właśnie odzyskał mieszkanie.");
                            SaveAdventureProgress();return true;
                        });
                    return true;

                case "estate-deposit-machine":
                    if(!_adventureProgress.depositQuestStarted) {
                        SetAdventureStatus("Ekran: „Najpierw rozpocznij zwrot opakowania u klienta stojącego obok”.");
                        return true;
                    }
                    if(!_adventureProgress.depositMachineInspected) {
                        LoboAdventureRules.InspectDepositMachine(_adventureProgress);
                        if(_depositLabelTarget!=null)_depositLabelTarget.SetActive(true);
                        SetAdventureStatus("EKRAN: KOD EAN NIEZNANY. Etykieta była zagięta i odpadła przy koszu. Kluska może ją wywęszyć.");
                        _audio?.PlayPaperFlip();SaveAdventureProgress();
                    } else SetAdventureStatus("Butelkomat: „BŁĄD 7B — ETYKIETA MA WIĘCEJ ZAGNIECEŃ NIŻ REGULAMIN”.");
                    return true;

                case "estate-deposit-label":
                    if(!_adventureProgress.trackingDeposit) {
                        SetAdventureStatus("Najpierw otwórz torbę i daj Klusce powąchać sprawę butelkomatu.");
                        return true;
                    }
                    if(_adventureKluska==null||_adventureFocus==null||
                       Vector3.Distance(_adventureKluska.transform.position,_adventureFocus.transform.position)>3.15f) {
                        SetAdventureStatus("Kluska jeszcze prowadzi trop. Nie wyprzedzaj psa.");
                        return true;
                    }
                    if(LoboAdventureRules.RecordDepositLabel(_adventureProgress)) {
                        if(_depositLabelTarget!=null)_depositLabelTarget.SetActive(false);
                        _kluskaMotion?.OneShot("eat",1.0f);_audio?.PlayStamp();
                        SetAdventureStatus("Kluska znalazła kod. Pod etykietą jest ślad kleju, a na nosie psa — pół etykiety.");
                    }
                    SaveAdventureProgress();return true;

                case "estate-holiday-tree":
                    if(!_adventureProgress.holidayEventStarted) {
                        LoboAdventureRules.StartHolidayEvent(_adventureProgress);
                        if(_holidayCordTarget!=null)_holidayCordTarget.SetActive(true);
                        SetAdventureStatus("Choinka nie świeci. Bombel twierdzi, że przedłużacz ma być zatwierdzony przez komisję. Kluska może go znaleźć.");
                        _audio?.PlayPaperFlip();SaveAdventureProgress();return true;
                    }
                    if(_adventureProgress.holidayLightsFixed) {
                        SetAdventureStatus("Choinka świeci. Komisja zatwierdziła światło, ale wniosek o prąd nadal czeka.");
                        return true;
                    }
                    if(!_adventureProgress.holidayCordFound) {
                        SetAdventureStatus("Skrzynka choinki: „BRAK PRZEDŁUŻACZA”. Otwórz torbę i poproś Kluskę o trop.");
                        return true;
                    }
                    if(LoboAdventureRules.FixHolidayLights(_adventureProgress)) {
                        if(_holidayTreeLight!=null)_holidayTreeLight.intensity=1.2f;
                        _audio?.PlayStamp();
                        SetAdventureStatus("Choinka rozbłysła. Bombel zgłosił awarię, bo światło poprawiło mieszkańcom humor bez uchwały.");
                        SaveAdventureProgress();
                    }
                    return true;

                case "estate-holiday-cord":
                    if(!_adventureProgress.trackingHoliday) {
                        SetAdventureStatus("Najpierw uruchom w torbie tropienie przedłużacza przez Kluskę.");
                        return true;
                    }
                    if(_adventureKluska==null||_adventureFocus==null||
                       Vector3.Distance(_adventureKluska.transform.position,_adventureFocus.transform.position)>3.15f) {
                        SetAdventureStatus("Kluska jeszcze węszy przy paletach. Daj jej chwilę.");
                        return true;
                    }
                    if(LoboAdventureRules.RecordHolidayCord(_adventureProgress)) {
                        if(_holidayCordTarget!=null)_holidayCordTarget.SetActive(false);
                        _kluskaMotion?.OneShot("eat",1.0f);
                        SetAdventureStatus("Przedłużacz odnaleziony. Wtyczka ma trzy bolce, z czego jeden jest tylko do dekoracji.");
                        _audio?.PlayStamp();
                    }
                    SaveAdventureProgress();return true;

                case "estate-santa":
                    if(LoboAdventureRules.FindSanta(_adventureProgress)) {
                        _kluskaMotion?.OneShot("bark",.9f);
                        _audio?.PlayStamp();
                        SetAdventureStatus("Za paletami siedział Święty Mikołaj. Kluska dostała mały prezent, a Mikołaj poprosił, żeby nie zgłaszać go do administracji.");
                        SaveAdventureProgress();
                    } else SetAdventureStatus("Mikołaj już tu był. Został tylko ślad czerwonego materiału i zapach pierników.");
                    return true;
            }
            return false;
        }

        private void UpdateSeasonalEvent()
        {
            if(_depositBottle!=null) {
                Vector3 target=_adventureProgress.depositQuestDone
                    ? new Vector3(-15.25f,1.10f,-58.70f) : _depositBottleHome;
                _depositBottle.transform.localPosition=Vector3.Lerp(_depositBottle.transform.localPosition,target,
                    Mathf.Clamp01(Time.unscaledDeltaTime*(_adventureProgress.depositQuestDone?2.3f:1.6f)));
                if(_adventureProgress.depositQuestDone)
                    _depositBottle.transform.localRotation=Quaternion.Slerp(_depositBottle.transform.localRotation,
                        Quaternion.Euler(0,0,0),Mathf.Clamp01(Time.unscaledDeltaTime*2.3f));
            }
            if(_holidayBulbs.Count>0) {
                float pulse=.14f+.08f*(.5f+.5f*Mathf.Sin(Time.unscaledTime*2.2f));
                foreach(var renderer in _holidayBulbs) {
                    if(renderer==null)continue;
                    var material=renderer.sharedMaterial;
                    material.SetColor("_EmissionColor",_adventureProgress.holidayLightsFixed
                        ? material.color*(.42f+pulse) : material.color*.08f);
                }
                if(_holidayTreeLight!=null)
                    _holidayTreeLight.intensity=_adventureProgress.holidayLightsFixed
                        ? .92f+.25f*Mathf.Sin(Time.unscaledTime*2.2f) : .08f;
            }
        }
    }
}