using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    // An isolated domestic set. The actual adventure player, quest objects and save never move here.
    public sealed partial class LoboUnityShell
    {
        private GameObject _homeStage;
        private Transform _homeAsia,_homePiotr,_homeDog,_homePhone,_homeBag,_homeReport;
        private AdventureModelMotion _homeAsiaMotion,_homePiotrMotion,_homeDogMotion;
        private static readonly string[] HomeMemoryLines={
            "Piotr, po chleb. Nie po przygodę życia.",
            "Zaraz wracam. Mam listę, portfel i plan. Czego więcej potrzeba?",
            "Telefon. Zostawiłeś go przy czajniku, geniuszu.",
            "Kluska, widziałaś? Plan miał wszystko oprócz planu B."
        };
        // A common arrival, then a different concrete consequence and final line for each choice.
        private string HomeFinaleLine(int ending,int beat)
        {
            switch(beat){
                case 0:return "Jestem! Bułki całe. Paragon dostał więcej pieczątek niż paczka na poczcie.";
                case 1:return "Piotr, telefon leżał przy czajniku. Dwie godziny. Następnym razem idziesz z Kluską, bez formularza.";
                case 2:return ending==3?"Oddaliśmy oryginał. Blok odzyskał godzinę. Zobacz, nawet zegar chodzi po naszej stronie.":ending==1?"Jutro kopia raportu trafi do sąsiadów. Wreszcie będą wiedzieli, kto im zabierał czas.":"Akta zostają w tej teczce. Dziś wolę spędzić tę godzinę z wami, a nie na kolejnym zebraniu.";
                case 3:return "Kluska, nagroda za śledztwo. Ty przynajmniej nie żądasz zaświadczenia o zgubieniu bułki.";
                default:return ending==3?"Godzina odzyskana. I pierwszy raz od dawna naprawdę zdążyliśmy być razem.":ending==1?"Morał? Czas jest wspólny, ale odpowiedzialność nie może być niczyja.":"Morał? Zaraz wracam to nie jednostka czasu. Jutro idę z psem.";
            }
        }
        private readonly float[] _homeBeatTimes=new float[6];
        private int _homeBeatCount=4;
        private static readonly float[] HomeMemoryVoiceDurations={2.40f,3.72f,3.00f,3.38f};
        private static readonly float[] HomeFinaleVoiceDurations={5.5f,6.2f,7.5f,5.9f,5.6f};
        private bool HomeInterlude => _shot==Interlude.HomeMemory||_shot==Interlude.HomeFinale;

        private readonly Dictionary<(Color,int),Material> _filmSetMaterials=new Dictionary<(Color,int),Material>();
        private Mesh _filmBevelMesh;
        private int FilmSurfaceKind(string name)
        {
            if(name.Contains("posadzka")||name.Contains("ściana")||name.Contains("Ściana / tynk")||name.Contains("sufit"))return 0;
            if(name.Contains("Brama")||name.Contains("brama")||name.Contains("stalowa")||name.Contains("narzędzi"))return 1;
            if(name.Contains("parkiet")||name.Contains("blat")||name.Contains("Blat")||name.Contains("Noga stołu")||name.Contains("Półka")||name.Contains("Drzwi / skrzydło")||name.Contains("drewniana"))return 2;
            if(name.Contains("Firana")||name.Contains("Bieżnik")||name.Contains("Dywan")||name.Contains("Wycieraczka"))return 3;
            if(name.Contains("Kafel"))return 4;
            return -1;
        }
        private Material FilmSetMaterial(string name,Color color)
        {
            int kind=FilmSurfaceKind(name);if(kind<0)return EstateMaterial(color);
            var key=(color,kind);if(_filmSetMaterials.TryGetValue(key,out var existing)&&existing!=null)return existing;
            var shader=Shader.Find("Standard");if(shader==null)return EstateMaterial(color);
            var material=new Material(shader){name="Film / PBR "+kind,color=color};
            ApplyEstateMaterialDetail(material,color,kind);_filmSetMaterials[key]=material;
            return material;
        }
        // Small emissive practicals distinguish lit windows from painted glass.
        // Keep ownership with the isolated film set and release on ClearHomeStage.
        private Material FilmPractical(Color color)
        {
            var key=(color,5);if(_filmSetMaterials.TryGetValue(key,out var existing)&&existing!=null)return existing;
            var shader=Shader.Find("Standard");if(shader==null)return EstateMaterial(color);
            var material=new Material(shader){name="Film / okno świetlne",color=color};
            material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*.32f);
            _filmSetMaterials[key]=material;return material;
        }
        // One texture repeat per roughly 1.5 m, not across an entire 11 m wall.
        // MaterialPropertyBlock keeps shared world materials unchanged.
        private void FilmSurfaceDensity(Renderer renderer,string name,Vector3 scale)
        {
            bool floor=name.Contains("posadzka")||name.Contains("parkiet");
            bool wall=name.Contains("ściana")||name.Contains("Ściana /");
            if(!floor&&!wall||renderer.sharedMaterial==null||!renderer.sharedMaterial.HasProperty("_MainTex")||
                renderer.sharedMaterial.GetTexture("_MainTex")==null)return;
            float u=floor?scale.x:Mathf.Max(scale.x,scale.z);
            float v=floor?scale.z:scale.y;
            if(u<1||v<1)return;
            var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
            var st=new Vector4(Mathf.Clamp(u/1.5f,1,16),Mathf.Clamp(v/1.5f,1,16),0,0);
            block.SetVector("_MainTex_ST",st);if(renderer.sharedMaterial.HasProperty("_BumpMap"))block.SetVector("_BumpMap_ST",st);
            renderer.SetPropertyBlock(block);
        }
        private Mesh FilmBevelMesh()
        {
            if(_filmBevelMesh!=null)return _filmBevelMesh;
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            float[] grid={-.5f,-.46f,.46f,.5f};
            foreach(Vector3 face in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}){
                Vector3 u=Mathf.Abs(face.y)>.9f?Vector3.right:Vector3.Cross(Vector3.up,face).normalized;
                Vector3 v=Vector3.Cross(face,u).normalized;int start=vertices.Count;
                for(int y=0;y<4;y++)for(int x=0;x<4;x++){
                    Vector3 p=face*.5f+u*grid[x]+v*grid[y];
                    Vector3 core=new Vector3(Mathf.Clamp(p.x,-.46f,.46f),Mathf.Clamp(p.y,-.46f,.46f),Mathf.Clamp(p.z,-.46f,.46f));
                    Vector3 n=(p-core).normalized;vertices.Add(core+n*.04f);normals.Add(n);uv.Add(new Vector2(grid[x]+.5f,grid[y]+.5f));
                }
                for(int y=0;y<3;y++)for(int x=0;x<3;x++){
                    int a=start+y*4+x;triangles.Add(a);triangles.Add(a+1);triangles.Add(a+4);triangles.Add(a+1);triangles.Add(a+5);triangles.Add(a+4);
                }
            }
            _filmBevelMesh=new Mesh{name="LOBO / fazowane rekwizyty filmowe"};_filmBevelMesh.SetVertices(vertices);
            _filmBevelMesh.SetNormals(normals);_filmBevelMesh.SetUVs(0,uv);_filmBevelMesh.SetTriangles(triangles,0);_filmBevelMesh.RecalculateTangents();_filmBevelMesh.RecalculateBounds();return _filmBevelMesh;
        }
        private bool FilmCameraObstacle(string name,Vector3 scale)
            =>name.Contains("Ściana /")||name.Contains("Warsztat / tylna ściana")||name.Contains("Warsztat / ściana boczna")||
                name.Contains("Stół / blat")||name.Contains("Stół warsztatowy / blat")||name.Contains("Szafka / korpus")||
                name.Contains("Skrzynka narzędziowa")||name.Contains("Warsztat / brama");
        private GameObject HomePart(string name,Vector3 position,Vector3 scale,Color color,PrimitiveType shape=PrimitiveType.Cube,Vector3? rotation=null,Transform parent=null)
        {
            var go=GameObject.CreatePrimitive(shape);go.name=name;
            go.transform.SetParent(parent!=null?parent:_homeStage.transform,false);
            go.transform.localPosition=position;go.transform.localScale=scale;
            if(rotation.HasValue)go.transform.localRotation=Quaternion.Euler(rotation.Value);
            // Isolated-set obstacles protect cinematic camera transitions only.
            var collider=go.GetComponent<Collider>();if(collider!=null)collider.enabled=FilmCameraObstacle(name,scale);
            var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=FilmSetMaterial(name,color);
            if(shape==PrimitiveType.Cube)FilmSurfaceDensity(renderer,name,scale);
            if(shape==PrimitiveType.Cube&&Mathf.Min(scale.x,Mathf.Min(scale.y,scale.z))>=.05f&&
                (name.Contains("blat")||name.Contains("Szafka / korpus")||name.Contains("Front szafki")||name.Contains("Skrzynka narzędziowa")||name.Contains("drewniana obudowa")||name.Contains("Torba / papier")))
                go.GetComponent<MeshFilter>().sharedMesh=FilmBevelMesh();
            return go;
        }
        private GameObject FilmStageAsset(string resource,string name,Vector3 position,float height,float yaw=0)
        {
            var prefab=Resources.Load<GameObject>(resource);if(prefab==null||_homeStage==null)return null;
            var prop=SpawnAdventureModel(prefab,_homeStage.transform,name,height);
            prop.transform.localPosition=position;prop.transform.localRotation=Quaternion.Euler(0,yaw,0);
            return prop;
        }
        private void HomeLamp(string name,Vector3 position,Color color,float intensity,float range)
        {
            var go=new GameObject(name);go.transform.SetParent(_homeStage.transform,false);go.transform.localPosition=position;
            var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity*.72f;light.range=range;
            light.shadows=LightShadows.None;
        }
        private void HomeCaption(string text,Vector3 position,float scale,Color color)
        {
            var go=new GameObject("Dom / napis");go.transform.SetParent(_homeStage.transform,false);go.transform.localPosition=position;
            go.transform.localRotation=Quaternion.identity;
            var label=go.AddComponent<TextMesh>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BindAdventureWorldText(label);label.text=text;label.color=color;label.fontSize=44;
            label.characterSize=scale;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
        }
        private bool BuildHomeStage(bool finale)
        {
            var asia=LoadAdventureCharacter("Joanna");var piotr=LoadAdventureCharacter("Piotr");var dog=LoadAdventureCharacter("Kluska");
            if(asia==null||piotr==null||dog==null||_office==null)return false;
            ClearHomeStage();
            _homeStage=new GameObject("LOBO / mieszkanie – plan filmowy");_homeStage.transform.SetParent(_adventureRoot.transform,false);
            _homeStage.transform.localPosition=new Vector3(0,0,180);
            var wood=new Color(.37f,.23f,.13f);var cream=new Color(.80f,.73f,.57f);var sage=new Color(.25f,.37f,.30f);
            var dark=new Color(.08f,.095f,.105f);var brass=new Color(.64f,.43f,.19f);var milk=new Color(.87f,.83f,.72f);
            var tile=new Color(.36f,.42f,.39f);var burgundy=new Color(.34f,.09f,.12f);
            HomePart("Podłoga / parkiet",new Vector3(0,-.08f,-1.7f),new Vector3(7,.16f,9f),wood);
            for(int i=0;i<17;i++)HomePart("Fuga parkietu",new Vector3(-3.2f+i*.4f,.004f,-1.7f),new Vector3(.012f,.008f,8.85f),new Color(.23f,.14f,.085f));
            HomePart("Ściana / tynk",new Vector3(0,1.5f,2.7f),new Vector3(7,3,.18f),cream);
            HomePart("Ściana / prawa",new Vector3(3.43f,1.5f,0),new Vector3(.16f,3,5.4f),sage);
            HomePart("Listwa przy ścianie",new Vector3(0,.1f,2.56f),new Vector3(7,.2f,.09f),wood);
            HomePart("Okno / nocne niebo",new Vector3(-1.6f,1.88f,2.58f),new Vector3(2.2f,1.38f,.06f),new Color(.035f,.09f,.17f));
            for(int i=0;i<7;i++){
                float x=-2.56f+i*.31f;float h=.28f+(i%3)*.17f;
                HomePart("Widok z okna / blok",new Vector3(x,1.20f+h*.5f,2.53f),new Vector3(.25f,h,.025f),dark);
                for(int j=0;j<2;j++)HomePart("Okno sąsiada",new Vector3(x-.045f+j*.094f,1.30f+(i%2)*.10f,2.51f),new Vector3(.05f,.07f,.02f),brass).GetComponent<Renderer>().sharedMaterial=FilmPractical(brass);
            }
            for(int i=-1;i<=1;i++)HomePart("Rama okienna",new Vector3(-1.6f+i*1.1f,1.88f,2.47f),new Vector3(.075f,1.45f,.10f),milk);
            HomePart("Parapet",new Vector3(-1.6f,1.15f,2.42f),new Vector3(2.35f,.10f,.24f),milk);
            HomePart("Firana / lewa",new Vector3(-2.78f,1.87f,2.43f),new Vector3(.26f,1.58f,.07f),burgundy);
            HomePart("Firana / prawa",new Vector3(-.43f,1.87f,2.43f),new Vector3(.26f,1.58f,.07f),burgundy);
            // A small kitchenette has actual shelves, handles, patterned tiles and a kettle.
            for(int i=0;i<3;i++){
                float x=.1f+i*.83f;
                HomePart("Szafka / korpus",new Vector3(x,.51f,2.12f),new Vector3(.79f,1.02f,.7f),sage);
                HomePart("Blat / drewno",new Vector3(x,1.04f,2.10f),new Vector3(.83f,.095f,.77f),wood);
                HomePart("Front szafki",new Vector3(x,.51f,1.75f),new Vector3(.72f,.89f,.025f),new Color(.32f,.45f,.37f));
                HomePart("Uchwyt szafki",new Vector3(x,.85f,1.70f),new Vector3(.28f,.028f,.055f),brass);
                for(int j=0;j<4;j++) HomePart("Kafel kuchenny",new Vector3(x-.3f+j*.2f,1.27f,2.57f),new Vector3(.19f,.20f,.025f),j%2==0?tile:milk);
            }
            HomePart("Czajnik / korpus",new Vector3(.25f,1.20f,1.96f),new Vector3(.30f,.29f,.30f),burgundy,PrimitiveType.Sphere);
            HomePart("Czajnik / pokrywa",new Vector3(.25f,1.36f,1.96f),new Vector3(.23f,.04f,.23f),dark,PrimitiveType.Cylinder);
            HomePart("Czajnik / dziobek",new Vector3(.45f,1.26f,1.96f),new Vector3(.10f,.18f,.10f),burgundy,PrimitiveType.Cylinder,new Vector3(0,0,-55));
            HomePart("Czajnik / uchwyt",new Vector3(.03f,1.22f,1.96f),new Vector3(.075f,.22f,.13f),dark);
            // The door is distinct in the wide shots. Existing character rigs are reused as actors.
            HomePart("Drzwi / skrzydło",new Vector3(2.80f,1.13f,2.52f),new Vector3(.95f,2.26f,.13f),wood);
            HomePart("Klamka",new Vector3(2.46f,1.12f,2.42f),new Vector3(.18f,.035f,.11f),brass);
            HomePart("Wycieraczka",new Vector3(2.66f,.02f,1.95f),new Vector3(.91f,.025f,.54f),dark);
            HomePart("Zegar / tarcza",new Vector3(.05f,2.30f,2.48f),new Vector3(.38f,.04f,.38f),milk,PrimitiveType.Cylinder,new Vector3(90,0,0));
            HomePart("Zegar / wskazówka",new Vector3(.02f,2.34f,2.43f),new Vector3(.025f,.12f,.018f),dark,PrimitiveType.Cube,new Vector3(0,0,finale&&_adventureProgress.finaleEnding==3?-32:28));
            // Small table, a real room arrangement, visible cups, plate, bread and phone.
            HomePart("Stół / blat",new Vector3(-.25f,.85f,-.05f),new Vector3(1.7f,.10f,.96f),wood);
            foreach(float x in new[]{-1.0f,.5f})foreach(float z in new[]{-.45f,.35f})HomePart("Noga stołu",new Vector3(x,.43f,z),new Vector3(.09f,.84f,.09f),wood);
            HomePart("Bieżnik",new Vector3(-.25f,.906f,-.05f),new Vector3(1.5f,.014f,.40f),burgundy);
            HomePart("Talerz",new Vector3(.10f,.93f,-.06f),new Vector3(.33f,.027f,.33f),milk,PrimitiveType.Cylinder);
            for(int i=0;i<3;i++)HomePart("Bułka",new Vector3(.00f+i*.095f,.995f,-.06f),new Vector3(.14f,.13f,.13f),new Color(.72f,.43f,.17f),PrimitiveType.Sphere);
            foreach(float x in new[]{-.85f,.55f}){
                HomePart("Kubek",new Vector3(x,.985f,-.06f),new Vector3(.105f,.13f,.105f),milk,PrimitiveType.Cylinder);
                HomePart("Herbata",new Vector3(x,1.055f,-.06f),new Vector3(.085f,.006f,.085f),new Color(.35f,.18f,.07f),PrimitiveType.Cylinder);
            }
            if(finale){
                var bag=new GameObject("Dom / torba Piotra");bag.transform.SetParent(_homeStage.transform,false);_homeBag=bag.transform;
                _homeBag.localPosition=new Vector3(2.26f,.70f,1.52f);
                HomePart("Torba / papier",Vector3.zero,new Vector3(.26f,.28f,.22f),new Color(.67f,.46f,.24f),PrimitiveType.Cube,null,_homeBag);
                HomePart("Torba / uchwyt L",new Vector3(-.092f,.19f,0),new Vector3(.035f,.14f,.035f),wood,PrimitiveType.Cube,null,_homeBag);
                HomePart("Torba / uchwyt P",new Vector3(.092f,.19f,0),new Vector3(.035f,.14f,.035f),wood,PrimitiveType.Cube,null,_homeBag);
                HomePart("Torba / uchwyt",new Vector3(0,.255f,0),new Vector3(.20f,.035f,.035f),wood,PrimitiveType.Cube,null,_homeBag);
                HomePart("Torba / pieczywo",new Vector3(0,.14f,0),new Vector3(.10f,.23f,.10f),new Color(.77f,.48f,.19f),PrimitiveType.Capsule,new Vector3(0,0,15),_homeBag);
                int ending=_adventureProgress.finaleEnding;
                Color cover=ending==3?new Color(.25f,.40f,.25f):ending==1?new Color(.59f,.22f,.13f):new Color(.20f,.28f,.36f);
                _homeReport=HomePart("Dom / teczka decyzji",new Vector3(-.48f,1.03f,.25f),new Vector3(.42f,.21f,.045f),cover).transform;
                HomePart("Kartka w teczce",new Vector3(-.48f,1.04f,.22f),new Vector3(.35f,.14f,.012f),cream);
                HomeCaption(ending==3?"R-60 / ZWROT":ending==1?"KOPIA / IKAR":"AKTA / DOM",new Vector3(-.48f,1.045f,.21f),.011f,dark);
                if(ending==3){
                    HomePart("Bon / zwrot 60 min",new Vector3(-.26f,.939f,.13f),new Vector3(.25f,.012f,.12f),cream);
                    HomeCaption("+ 60 MIN",new Vector3(.05f,2.13f,2.44f),.029f,brass);
                }
            }
            _homePhone=HomePart("Telefon Piotra",new Vector3(.8f,1.098f,1.96f),new Vector3(.08f,.025f,.15f),dark).transform;
            HomePart("Ekran telefonu",new Vector3(0,.53f,0),new Vector3(.84f,.05f,.88f),new Color(.15f,.30f,.40f),PrimitiveType.Cube,null,_homePhone);
            HomePart("Miska Kluski",new Vector3(-1.9f,.06f,-.54f),new Vector3(.36f,.10f,.36f),brass,PrimitiveType.Cylinder);
            HomePart("Miska / wnętrze",new Vector3(-1.9f,.117f,-.54f),new Vector3(.27f,.013f,.27f),dark,PrimitiveType.Cylinder);
            if(finale)HomePart("Nagroda Kluski",new Vector3(-1.9f,.147f,-.54f),new Vector3(.12f,.045f,.065f),new Color(.68f,.42f,.20f),PrimitiveType.Cube,new Vector3(0,24,0));
            HomePart("Dywan",new Vector3(0,.012f,-1.62f),new Vector3(2.65f,.022f,1.15f),sage);
            FilmStageAsset("Art/Office/chair","Dom / krzesło z gotowej siatki",new Vector3(-2.72f,0,1.1f),.88f,35f);
            FilmStageAsset("Art/Field/alarm_clock_01","Dom / budzik na szafce",new Vector3(1.67f,1.095f,2.01f),.17f,-15f);
            HomePart("Ramka / obraz",new Vector3(1.55f,1.91f,2.49f),new Vector3(.76f,.58f,.05f),wood);
            HomePart("Obraz / papier",new Vector3(1.55f,1.91f,2.455f),new Vector3(.66f,.49f,.018f),milk);
            HomeCaption("DOM / WROCŁAW",new Vector3(1.55f,1.91f,2.43f),.025f,dark);
            HomePart("Lampka wisząca / klosz",new Vector3(-.25f,2.66f,-.05f),new Vector3(.50f,.20f,.50f),new Color(.76f,.54f,.25f),PrimitiveType.Cylinder);
            HomeLamp("Dom / ciepłe światło",new Vector3(-.25f,2.35f,-.05f),new Color(1f,.88f,.72f),1.45f,6f);
            HomeLamp("Dom / niebieskie światło okna",new Vector3(-1.6f,1.9f,2.12f),new Color(.62f,.76f,1f),.72f,5.2f);
            HomeLamp("Dom / miękkie doświetlenie twarzy",new Vector3(0,1.8f,-2.1f),new Color(1f,.94f,.84f),.85f,5.8f);
            _homeAsia=SpawnAdventureModel(asia,_homeStage.transform,"Dom / Joanna",1.68f).transform;
            _homePiotr=SpawnAdventureModel(piotr,_homeStage.transform,"Dom / Piotr",1.85f).transform;
            _homeDog=SpawnAdventureModel(dog,_homeStage.transform,"Dom / Kluska",.53f).transform;
            _homeAsia.localPosition=new Vector3(-1.55f,0,.62f);_homeAsia.localRotation=Quaternion.Euler(0,110,0);
            _homePiotr.localPosition=new Vector3(2.62f,0,1.65f);_homePiotr.localRotation=Quaternion.Euler(0,-130,0);
            _homeDog.localPosition=new Vector3(-1.90f,0,-.83f);_homeDog.localRotation=Quaternion.Euler(0,45,0);
            _homeAsiaMotion=AdventureModelMotion.Attach(_homeAsia.gameObject,"AdventureCC0/Joanna",1.68f);
            _homePiotrMotion=AdventureModelMotion.Attach(_homePiotr.gameObject,"AdventureCC0/Piotr",1.85f);
            _homeDogMotion=AdventureModelMotion.Attach(_homeDog.gameObject,"AdventureCC0/Kluska",.53f);
            _homeAsiaMotion?.Locomotion("idle");_homePiotrMotion?.Locomotion("idle");_homeDogMotion?.Locomotion("idle");
            if(finale&&_homeBag!=null)_homePiotrMotion?.FilmGrip(_homeBag,Vector3.up*.25f,false);
            return true;
        }
        private bool StartHomeScene(bool finale)
        {
            if(!_adventureActive||_shot!=Interlude.None||_adventureProgress==null||_office==null)return false;
            if(finale?(_adventureProgress.homeFinaleSeen||!LoboAdventureRules.CampaignFinished(_adventureProgress)):
                (_adventureProgress.homeMemorySeen||_adventureProgress.finaleStarted||(_adventureProgress.estateClues&LoboAdventureRules.EstateScent)==0))return false;
            if(!BuildHomeStage(finale))return false;
            if(!LoboAdventureRules.TryMarkHomeScene(_adventureProgress,finale)){ClearHomeStage();return false;}
            if(finale){_adventureModal?.RemoveFromHierarchy();_adventureModal=null;}
            var durations=finale?HomeFinaleVoiceDurations:HomeMemoryVoiceDurations;
            float rate=Mathf.Clamp(_settings.speechRate,.75f,1.35f);_homeBeatTimes[0]=0;
            _homeBeatCount=finale?5:4;
            for(int i=0;i<_homeBeatCount;i++)_homeBeatTimes[i+1]=_homeBeatTimes[i]+Mathf.Max(4.1f,durations[i]/rate+.85f);
            StartInterlude(finale?Interlude.HomeFinale:Interlude.HomeMemory,_homePiotr);
            SaveAdventureProgress();return true;
        }
        private void TickHomeScene()
        {
            bool finale=_shot==Interlude.HomeFinale;
            if(_filmTime>=_homeBeatTimes[_homeBeatCount]){EndInterlude();return;}
            int beat=0;while(beat+1<_homeBeatCount&&_filmTime>=_homeBeatTimes[beat+1])beat++;
            if(beat!=_spoken){
                _spoken=beat;bool asia=finale?beat==1||beat==3:beat!=1;
                _speaker.text=(finale?"DOM / 23:17":"WSPOMNIENIE / 19:15")+"  ·  "+(asia?"ASIA":"PIOTR");
                string line=finale?HomeFinaleLine(_adventureProgress.finaleEnding,beat):HomeMemoryLines[beat];
                _subtitle.text=AdventureCopy(line);NightVoice(line,true);
                var actor=asia?_homeAsiaMotion:_homePiotrMotion;SetFilmSpeaker(actor,_homeBeatTimes[beat+1]-_homeBeatTimes[beat]);if(!finale||asia||beat>=2)actor?.OneShot("wave",.9f);
                Transform focus=beat==2?(finale&&_homeReport!=null?_homeReport:!finale&&_homePhone!=null?_homePhone:asia?_homePiotr:_homeAsia):(asia?_homePiotr:_homeAsia);
                Vector3 focusOffset=focus==_homeAsia?Vector3.up*1.52f:focus==_homePiotr?Vector3.up*1.64f:Vector3.zero;
                if(asia){_homeAsiaMotion?.FilmLookAt(focus,.62f,focusOffset);_homePiotrMotion?.FilmLookAt(_homeAsia,.42f,Vector3.up*1.52f);}
                else{_homePiotrMotion?.FilmLookAt(focus,.62f,focusOffset);_homeAsiaMotion?.FilmLookAt(_homePiotr,.42f,Vector3.up*1.64f);}
                _homeDogMotion?.FilmLookAt(asia?_homeAsia:_homePiotr,.38f,Vector3.up*.90f);
                if(finale&&beat==1)_homePiotrMotion?.FilmRelease();
                if((finale&&beat>=3)||(!finale&&beat==3))_homeDogMotion?.OneShot("wag-tail",1.6f);
                if(finale&&beat==2)_audio?.PlayPaperFlip();else _audio?.PlayPin();
            }
            if(finale){
                var target=new Vector3(1.25f,0,.65f);var old=_homePiotr.localPosition;
                _homePiotr.localPosition=Vector3.MoveTowards(old,target,Time.unscaledDeltaTime*1.0f);
                _homePiotrMotion?.MoveAt(Vector3.Distance(old,_homePiotr.localPosition)/Mathf.Max(.001f,Time.unscaledDeltaTime),false);
                if(_homeBag!=null){
                    Vector3 carry=_homePiotr.localPosition+new Vector3(-.36f,.72f,-.11f);
                    Vector3 table=new Vector3(.38f,1.06f,.20f);
                    float put=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.1f,4.7f,_filmTime));
                    _homeBag.localPosition=FilmLiftAndPlace(carry,table,put,1.27f);
                    if(put>=.99f)_homePiotrMotion?.FilmRelease();
                }
            }
            if((finale&&beat>=3)||(!finale&&beat>=2)){
                var old=_homeDog.localPosition;var target=finale?new Vector3(-1.9f,0,-1.03f):new Vector3(-.7f,0,-.90f);
                _homeDog.localPosition=Vector3.MoveTowards(old,target,Time.unscaledDeltaTime*.62f);
                if(finale)_homeDog.localRotation=Quaternion.Slerp(_homeDog.localRotation,Quaternion.Euler(0,0,0),1-Mathf.Exp(-5*Time.unscaledDeltaTime));
                _homeDogMotion?.MoveAt(Vector3.Distance(old,_homeDog.localPosition)/Mathf.Max(.001f,Time.unscaledDeltaTime),true);
            }
            if(!finale&&beat==2&&_homePhone!=null)_homePhone.GetChild(0).GetComponent<Renderer>().sharedMaterial=EstateMaterial(new Color(.82f,.48f,.25f));
            ApplyFilmFade(_homeBeatTimes[_homeBeatCount]);
        }
        private void FrameHomeScene()
        {
            if(_office==null||_homeStage==null)return;
            bool finale=_shot==Interlude.HomeFinale;
            int beat=Mathf.Clamp(_spoken,0,_homeBeatCount-1);float t=_motionReduced?0:Mathf.Clamp01((_filmTime-_homeBeatTimes[beat])/(_homeBeatTimes[beat+1]-_homeBeatTimes[beat]));
            bool wide=beat==0||beat==_homeBeatCount-1;
            Vector3 eye,look;float lens;
            if(finale){
                switch(beat){
                    case 0:eye=new Vector3(.35f,2.05f,-3.50f);look=new Vector3(.35f,1.12f,.74f);lens=54;break;
                    case 1:eye=new Vector3(-.45f,1.62f,-.95f);look=_homeAsia.localPosition+Vector3.up*1.34f;lens=45;break;
                    case 2:eye=new Vector3(-.30f,1.56f,-.78f);look=_homeReport!=null?_homeReport.localPosition:new Vector3(-.48f,1.03f,.25f);lens=37;break;
                    case 3:eye=new Vector3(-2.66f,1.00f,-2.46f);look=_homeDog.localPosition+Vector3.up*.29f;lens=43;break;
                    default:eye=new Vector3(-.34f,1.95f,-3.30f);look=new Vector3(-.22f,1.05f,.52f);lens=54;break;
                }
            }else{
                switch(beat){
                    case 0:eye=new Vector3(0,2.20f,-3.22f);look=new Vector3(0,1.12f,.56f);lens=54;break;
                    case 1:eye=_homePiotr.localPosition+new Vector3(-1.02f,1.56f,-1.85f);look=_homePiotr.localPosition+Vector3.up*1.16f;lens=44;break;
                    case 2:eye=new Vector3(.30f,1.78f,.64f);look=new Vector3(.52f,1.16f,1.96f);lens=45;break;
                    default:eye=new Vector3(-.42f,2.06f,-3.06f);look=new Vector3(-.25f,1.08f,.42f);lens=54;break;
                }
            }
            float aspect=Mathf.Max(.36f,NW/Mathf.Max(1f,NH));
            bool portraitSpeaker=aspect<.92f&&wide;
            if(portraitSpeaker){
                // A portrait cannot fit a room-wide composition without empty ceiling and
                // tiny faces. Follow the speaker through the entrance, then match the eyeline.
                var speaker=finale?_homePiotr:_homeAsia;
                Vector3 p=speaker.localPosition;
                eye=p+new Vector3(finale?-1.02f:.92f,1.56f,-1.85f);
                look=p+Vector3.up*(finale?1.13f:1.05f);
                if(finale&&beat==0&&_homeBag!=null)look=Vector3.Lerp(look,_homeBag.localPosition,.16f);
                lens=43;wide=false;
            }
            t=Mathf.SmoothStep(0,1,t);
            eye+=new Vector3(t*.12f,0,t*.12f);
            if(beat==1)lens-=t*3;
            if(finale&&beat==3)look=Vector3.Lerp(look,_homeDog.localPosition+Vector3.up*.29f,t);
            var worldEye=_homeStage.transform.TransformPoint(eye);var worldLook=_homeStage.transform.TransformPoint(look);
            _office.fieldOfView=FilmLens(lens,wide?39f:30f);_office.transform.SetPositionAndRotation(worldEye,Quaternion.LookRotation(worldLook-worldEye,Vector3.up));
        }
        private void ClearHomeStage()
        {
            if(_homeStage!=null){_homeStage.SetActive(false);Destroy(_homeStage);}
            foreach(var material in _filmSetMaterials.Values)if(material!=null)Destroy(material);_filmSetMaterials.Clear();
            if(_filmBevelMesh!=null){Destroy(_filmBevelMesh);_filmBevelMesh=null;}
            _homeStage=null;_homeAsia=_homePiotr=_homeDog=_homePhone=_homeBag=_homeReport=null;_homeAsiaMotion=_homePiotrMotion=_homeDogMotion=null;
            _garageFilmMichal=_garageFilmPiotr=_garageFilmRadio=null;_garageMichalMotion=_garagePiotrMotion=null;_garageRadioLamp=null;
            _benchMotor=_sok=_carbonSlip=null;
            _conversationFilmActor=_conversationFilmAsia=_conversationFilmDog=null;
            _conversationActorMotion=_conversationAsiaMotion=_conversationDogMotion=null;
        }
    }
}
