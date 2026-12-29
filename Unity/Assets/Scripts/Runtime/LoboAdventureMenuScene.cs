using System.Collections.Generic;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    // A compact 3D establishing shot for the Adventure menu.
    // The title and action dock share the gameplay palette.
    public sealed partial class LoboUnityShell
    {
        private GameObject _adventureMenuScene;
        private readonly List<Material> _adventureMenuMaterials=new List<Material>();
        private readonly List<Texture2D> _adventureMenuTextures=new List<Texture2D>();
        private bool _adventureMenuCameraCaptured;
        private Light _adventureMenuNeonLight;
        private Light _adventureMenuTorchLight;
        private Vector3 _adventureMenuOldCameraPosition;
        private Quaternion _adventureMenuOldCameraRotation;
        private float _adventureMenuOldFov,_adventureMenuOldNear,_adventureMenuOldFar;
        private CameraClearFlags _adventureMenuOldClear;
        private Color _adventureMenuOldBackground;

        private Material AdventureMenuMaterial(string name,Color color,float metallic=0f,float smoothness=.16f)
        {
            var material=new Material(Shader.Find("Standard"));
            material.name="LOBO / menu / "+name;
            material.color=color;
            material.SetFloat("_Metallic",metallic);
            material.SetFloat("_Glossiness",smoothness);
            _adventureMenuMaterials.Add(material);
            return material;
        }

        private Texture2D AdventureMenuTexture(Texture2D texture)
        {
            if(texture!=null)_adventureMenuTextures.Add(texture);
            return texture;
        }

        private void AdventureMenuSurface(Material material,Texture2D texture,Vector2 tiling,float metallic=0f,float smoothness=.22f)
        {
            if(material==null||texture==null)return;
            texture.filterMode=FilterMode.Trilinear;texture.anisoLevel=IsCompactDevice?2:4;
            material.mainTexture=texture;material.mainTextureScale=tiling;
            material.SetFloat("_Metallic",metallic);material.SetFloat("_Glossiness",smoothness);
        }

        private Material _menuLettering;
        private void AdventureMenuText(Transform parent,string value,Vector3 position,float characterSize,Color color,float yaw=0)
        {
            var go=new GameObject("LOBO / menu / napis");
            go.transform.SetParent(parent,false);go.transform.localPosition=position;
            go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var label=go.AddComponent<TextMesh>();
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var r=go.GetComponent<MeshRenderer>();
            var depth=Resources.Load<Shader>("Art/Interface/WorldTextDepth");
            if(depth!=null&&depth.isSupported){
                if(_menuLettering==null){
                    _menuLettering=new Material(depth){mainTexture=label.font.material.mainTexture};
                    _adventureMenuMaterials.Add(_menuLettering);
                }
                r.sharedMaterial=_menuLettering;
            }else r.sharedMaterial=label.font.material;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            label.text=value;label.characterSize=characterSize;label.fontSize=54;
            label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
            label.color=color;
        }

        private void BuildAdventureMenuScene()
        {
            ClearAdventureMenuScene();
            if(_office==null)_office=Camera.main;
            if(_office==null)return;
            _adventureMenuCameraCaptured=true;
            _adventureMenuOldCameraPosition=_office.transform.position;
            _adventureMenuOldCameraRotation=_office.transform.rotation;
            _adventureMenuOldFov=_office.fieldOfView;
            _adventureMenuOldNear=_office.nearClipPlane;
            _adventureMenuOldFar=_office.farClipPlane;
            _adventureMenuOldClear=_office.clearFlags;
            _adventureMenuOldBackground=_office.backgroundColor;

            _adventureMenuScene=new GameObject("LOBO / Wrocławskie osiedle / menu 3D");
            _adventureMenuScene.transform.position=new Vector3(860,0,0);
            var root=_adventureMenuScene.transform;
            // This set never moves relative to its root. Only build renderers for groups,
            // not a GameObject, collider and shadow caster per window, rail and light.
            var batches=new Dictionary<Material,List<CombineInstance>>();
            Mesh Source(PrimitiveType type){
                var source=GameObject.CreatePrimitive(type);source.SetActive(false);
                var mesh=source.GetComponent<MeshFilter>().sharedMesh;Destroy(source);return mesh;
            }
            var box=Source(PrimitiveType.Cube);
            var ball=Source(PrimitiveType.Sphere);
            void Part(Material mat,Vector3 position,Vector3 size,Quaternion rotation,Mesh mesh){
                if(!batches.TryGetValue(mat,out var parts))batches[mat]=parts=new List<CombineInstance>();
                parts.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(position,rotation,size)});
            }
            void Block(Vector3 position,Vector3 size,Material mat)=>Part(mat,position,size,Quaternion.identity,box);
            var asphalt=AdventureMenuMaterial("asfalt",new Color(.095f,.12f,.135f));
            var plaster=AdventureMenuMaterial("wielka płyta",new Color(.42f,.43f,.40f));
            var concrete=AdventureMenuMaterial("chodnik",new Color(.31f,.33f,.32f));
            var dark=AdventureMenuMaterial("lamperia",new Color(.13f,.17f,.18f));
            var glass=AdventureMenuMaterial("szkło",new Color(.075f,.15f,.18f),.28f,.42f);
            var warm=AdventureMenuMaterial("okna nocą",new Color(.93f,.57f,.24f),0,.28f);
            var red=AdventureMenuMaterial("tablica",new Color(.44f,.13f,.10f));
            var metal=AdventureMenuMaterial("metal",new Color(.16f,.20f,.22f),.62f,.34f);
            var paper=AdventureMenuMaterial("papier",new Color(.83f,.77f,.62f));
            var yellow=AdventureMenuMaterial("linie",new Color(.87f,.62f,.21f));
            var rust=AdventureMenuMaterial("rdza",new Color(.30f,.13f,.075f),.34f,.28f);
            var brick=AdventureMenuMaterial("tynk po zimie",new Color(.52f,.45f,.34f));
            var pavers=AdventureMenuMaterial("płyty chodnikowe",new Color(.72f,.75f,.72f));
            AdventureMenuSurface(asphalt,AdventureMenuTexture(LoboTextures.CreateWetAsphalt(256)),new Vector2(14,14),.24f,.38f);
            AdventureMenuSurface(plaster,AdventureMenuTexture(LoboTextures.CreatePanelBlock(256)),new Vector2(6,4),.04f,.18f);
            AdventureMenuSurface(concrete,AdventureMenuTexture(LoboTextures.CreateParkPavers(192)),new Vector2(9,5),.05f,.16f);
            AdventureMenuSurface(dark,AdventureMenuTexture(LoboTextures.CreateWornEnamel(192)),new Vector2(3,2),.34f,.31f);
            AdventureMenuSurface(paper,AdventureMenuTexture(LoboTextures.CreateNoticeBoardCollage(256)),Vector2.one,.02f,.12f);
            AdventureMenuSurface(metal,AdventureMenuTexture(LoboTextures.CreateCorrugatedMetal(192)),new Vector2(2,2),.72f,.4f);
            AdventureMenuSurface(brick,AdventureMenuTexture(LoboTextures.CreateBrickWall(256)),new Vector2(4,2),.05f,.14f);
            AdventureMenuSurface(glass,AdventureMenuTexture(LoboTextures.CreateWindowTexture(128,false,0)),Vector2.one,.45f,.72f);
            AdventureMenuSurface(warm,AdventureMenuTexture(LoboTextures.CreateWindowTexture(128,true,1)),Vector2.one,.05f,.30f);
            asphalt.color=new Color(.57f,.62f,.57f);
            concrete.color=new Color(.78f,.81f,.82f);
            plaster.color=new Color(.87f,.78f,.65f);
            glass.color=new Color(.37f,.54f,.50f);
            brick.color=new Color(.88f,.77f,.66f);
            warm.EnableKeyword("_EMISSION");warm.SetTexture("_EmissionMap",warm.mainTexture);warm.SetColor("_EmissionColor",new Color(1f,.62f,.34f)*.95f);
            // Dramatic Wrocław twilight sky dome + moon + stars + Sky Tower silhouette!
            BuildWroclawSkyDome(root,new Vector3(0,0,0),120f,true);

            Block(new Vector3(0,-.22f,0),new Vector3(44,.42f,42),asphalt);
            Block(new Vector3(0,.015f,-7.2f),new Vector3(42,.08f,5.5f),concrete);
            Block(new Vector3(0,6.0f,11.0f),new Vector3(25,12,.85f),plaster);
            Block(new Vector3(0,.9f,10.48f),new Vector3(25,1.8f,.18f),dark);
            Block(new Vector3(0,12.12f,11.0f),new Vector3(25,.28f,1.0f),dark);
            for(int side=-1;side<=1;side+=2)
                Block(new Vector3(side*12.35f,6,11.0f),new Vector3(.3f,12,.95f),dark);
            // One façade layer only: avoid drawing identical windows twice.
            for(int level=0;level<5;level++)
            for(int bay=0;bay<6;bay++)
            {
                float x=-10.3f+bay*4.12f;
                float y=2.2f+level*1.95f;
                bool lit=(level*7+bay*11+level*bay+3)%9<3;
                // Thin reveals keep the windows seated in the plaster.
                Block(new Vector3(x,y-.56f,10.43f),new Vector3(1.63f,.07f,.23f),dark);
                Block(new Vector3(x-.26f,y,10.48f),new Vector3(.045f,1.08f,.055f),metal);
                Block(new Vector3(x,y,10.52f),
                    new Vector3(1.48f,1.08f,.055f),lit?warm:glass);
                if(bay%2==0&&level>0){
                    Block(new Vector3(x,y-.68f,10.15f),new Vector3(1.72f,.08f,.84f),concrete);
                    Block(new Vector3(x,y+.10f,9.76f),new Vector3(1.7f,.048f,.06f),metal);
                    for(int rail=-3;rail<=3;rail++)
                        Block(new Vector3(x+.27f*rail,y-.28f,9.76f),new Vector3(.027f,.74f,.03f),metal);
                }
            }

            // Entrance, stair, door phone, parcel boxes and the famous board of notices.
            Block(new Vector3(-7.2f,1.35f,10.0f),new Vector3(2.7f,2.7f,.18f),dark);
            Block(new Vector3(-7.2f,1.23f,9.86f),new Vector3(1.35f,2.45f,.08f),metal);
            Block(new Vector3(-5.65f,1.25f,9.82f),new Vector3(.25f,.76f,.12f),metal);
            for(int i=0;i<8;i++)
                Block(new Vector3(-5.55f,1.8f-(i/2)*.22f,9.86f-(i%2)*.16f),
                    new Vector3(.24f,.16f,.22f),i==3?yellow:metal);
            AdventureMenuText(root,"KLATKA 4",new Vector3(-7.2f,2.9f,9.78f),.12f,new Color(.93f,.84f,.65f));
            Block(new Vector3(5.5f,1.75f,9.85f),new Vector3(3.2f,2.35f,.16f),red);
            for(int i=0;i<6;i++)
                Block(new Vector3(4.35f+(i%3)*1.13f,2.35f-(i/3)*.82f,9.74f),
                    new Vector3(.83f,.58f,.025f),paper);
            AdventureMenuText(root,"UCHWAŁY  /  AWARIE  /  SKARGI",new Vector3(5.5f,3.15f,9.72f),.085f,new Color(.97f,.88f,.67f));
            Block(new Vector3(-7.2f,.15f,7.3f),new Vector3(3.1f,.3f,1.4f),concrete);
            Block(new Vector3(-7.2f,.30f,8.0f),new Vector3(2.8f,.3f,.9f),concrete);

            // Kiosk, lamp, benches and a bus-stop-style notice board are existing local resources.
            var kioskPrefab=LoadAdventureCharacter("Kiosk");
            if(kioskPrefab!=null)
            {
                var kiosk=SpawnAdventureModel(kioskPrefab,root,"Menu / kiosk osiedlowy",2.5f);
                kiosk.transform.localPosition=new Vector3(10.2f,0,-4.2f);
                kiosk.transform.localRotation=Quaternion.Euler(0,180,0);
            }
            var benchPrefab=LoadAdventureCharacter("ParkBench");
            if(benchPrefab!=null)
            {
                var bench=SpawnAdventureModel(benchPrefab,root,"Menu / ławka wspólnoty",.9f);
                bench.transform.localPosition=new Vector3(1.7f,0,-.8f);
                bench.transform.localRotation=Quaternion.Euler(0,180,0);
            }
            var lampPrefab=LoadAdventureCharacter("Lamp");
            if(lampPrefab!=null)
            {
                var lamp=SpawnAdventureModel(lampPrefab,root,"Menu / latarnia",4.1f);
                lamp.transform.localPosition=new Vector3(5.3f,0,-2.5f);
                lamp.transform.localRotation=Quaternion.Euler(0,180,0);
            }
            Block(new Vector3(-7.5f,.5f,-3.4f),new Vector3(.65f,1,.62f),metal);
            Block(new Vector3(0,1.2f,-10.0f),new Vector3(.12f,2.4f,.12f),metal);
            AdventureMenuText(root,"BULWAR IKARA  •  WROCŁAW",new Vector3(0,2.65f,-10.08f),.18f,new Color(.96f,.86f,.67f));
            Block(new Vector3(0,.012f,-14.0f),new Vector3(8,.025f,.09f),yellow);
            Block(new Vector3(-11,.012f,-12.0f),new Vector3(5,.025f,1.5f),dark);

            // Street dressing: drains, patched kerbs, planters and a bent sign.
            for(int i=0;i<9;i++)
            {
                float x=-16.4f+i*4.1f;
                Block(new Vector3(x,.10f,-9.6f),new Vector3(3.9f,.18f,.44f),pavers);
                Block(new Vector3(x+.8f,.026f,-10.65f),new Vector3(.72f,.035f,.20f),metal);
            }
            Block(new Vector3(-12,.012f,-4.1f),new Vector3(4.2f,.026f,2.3f),rust);
            Block(new Vector3(11.9f,1.1f,10.43f),new Vector3(.22f,2.0f,.035f),brick);
            Block(new Vector3(12.8f,1.55f,-2.0f),new Vector3(.34f,3.1f,.34f),metal);
            Block(new Vector3(12.59f,2.1f,-2.0f),new Vector3(.03f,.62f,.22f),paper);
            AdventureMenuText(root,"AWARIA  /  ZGŁOŚ W 3 KOPIACH",new Vector3(12.52f,2.1f,-2.0f),.052f,new Color(.20f,.12f,.07f),90);
            var foliage=AdventureMenuMaterial("liście",new Color(.14f,.32f,.19f));
            var tips=AdventureMenuMaterial("młode liście",new Color(.33f,.49f,.20f));
            for(int i=0;i<4;i++)
            {
                var basePoint=new Vector3(-12.4f+i*8.2f,.42f,-5.7f);
                Block(basePoint,new Vector3(1.15f,.72f,.8f),concrete);
                Block(basePoint+Vector3.up*.35f,new Vector3(1.21f,.09f,.86f),pavers);
                Block(basePoint+Vector3.up*.40f,new Vector3(1.08f,.025f,.74f),dark);
                for(int j=0;j<20;j++){
                    float a=j*137.5f+i*17f;
                    var turn=Quaternion.Euler(0,a,0);
                    var pos=basePoint+turn*new Vector3(0,.52f,.06f+.014f*j);
                    Part(j%4==0?tips:foliage,pos,new Vector3(.105f,.034f,.48f),
                        turn*Quaternion.Euler(-62f+j*2.7f,0,j%3*13f),box);
                }
            }
            Block(new Vector3(-10.2f,.63f,-14.5f),new Vector3(3.4f,.72f,1.5f),metal);
            Block(new Vector3(-10.2f,1.20f,-14.5f),new Vector3(1.8f,.45f,1.30f),glass);
            var headMat=AdventureMenuMaterial("reflektory",new Color(1f,.90f,.66f),0f,.6f);
            headMat.EnableKeyword("_EMISSION");headMat.SetColor("_EmissionColor",new Color(1f,.88f,.58f)*2.1f);
            var tailMat=AdventureMenuMaterial("tylne światła",new Color(.95f,.14f,.09f),0f,.6f);
            tailMat.EnableKeyword("_EMISSION");tailMat.SetColor("_EmissionColor",new Color(.95f,.14f,.09f)*1.8f);
            for(int z=-1;z<=1;z+=2){
                Block(new Vector3(-8.48f,.66f,-14.5f+z*.48f),new Vector3(.08f,.18f,.26f),headMat);
                Block(new Vector3(-11.92f,.66f,-14.5f+z*.48f),new Vector3(.08f,.16f,.24f),tailMat);
            }
            var menuHeadlight=new GameObject("Menu / reflektory auta");
            menuHeadlight.transform.SetParent(root,false);menuHeadlight.transform.localPosition=new Vector3(-8.2f,.72f,-14.5f);
            var mhl=menuHeadlight.AddComponent<Light>();mhl.type=LightType.Point;mhl.color=new Color(1f,.86f,.58f);mhl.intensity=2.1f;mhl.range=10f;mhl.shadows=LightShadows.None;
            // Warm overhead string lights & glowing puddle reflections for depth!
            var stringBulb=AdventureMenuMaterial("girlanda",new Color(1f,.78f,.38f),0f,.5f);
            stringBulb.EnableKeyword("_EMISSION");stringBulb.SetColor("_EmissionColor",new Color(1f,.74f,.30f)*1.9f);
            for(int i=0;i<11;i++){
                float t=i/10f;
                float x=Mathf.Lerp(-12.2f,10.2f,t);
                float y=5.4f-Mathf.Sin(t*Mathf.PI)*.75f;
                var pointOnCable=new Vector3(x,y,-3.6f);
                Part(stringBulb,pointOnCable-Vector3.up*.09f,new Vector3(.14f,.18f,.14f),Quaternion.identity,ball);
                if(i==0)continue;
                var prev=new Vector3(Mathf.Lerp(-12.2f,10.2f,t-.1f),5.4f-Mathf.Sin((t-.1f)*Mathf.PI)*.75f,-3.6f);
                Part(dark,(pointOnCable+prev)*.5f,new Vector3((pointOnCable-prev).magnitude,.018f,.018f),
                    Quaternion.FromToRotation(Vector3.right,pointOnCable-prev),box);
            }
            var puddleMat=AdventureMenuMaterial("mokry asfalt",new Color(.15f,.19f,.22f),.04f,.67f);
            var mp=GameObject.CreatePrimitive(PrimitiveType.Cylinder);mp.name="Menu / kałuża";
            mp.transform.SetParent(root,false);mp.transform.localPosition=new Vector3(1.5f,.015f,-6.5f);
            mp.transform.localScale=new Vector3(4.5f,.015f,2.6f);mp.GetComponent<Renderer>().sharedMaterial=puddleMat;Destroy(mp.GetComponent<Collider>());
            for(int side=-1;side<=1;side+=2)
            for(int z=-1;z<=1;z+=2)
            {
                var wheel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);wheel.name="Samochód / koło";
                wheel.transform.SetParent(root,false);wheel.transform.localPosition=new Vector3(-10.2f+side*1.12f,.34f,-14.5f+z*.55f);
                wheel.transform.localRotation=Quaternion.Euler(90,0,0);wheel.transform.localScale=new Vector3(.52f,.17f,.52f);
                wheel.GetComponent<Renderer>().sharedMaterial=rust;Destroy(wheel.GetComponent<Collider>());
            }
            for(int i=0;i<3;i++)
                Block(new Vector3(14.1f,.56f,-7.2f+i*.9f),new Vector3(.08f,1.1f,.08f),metal);
            AdventureMenuText(root,"PARKOWANIE TYLKO DLA ZARZĄDU",new Vector3(11.6f,2.1f,-12.1f),.09f,new Color(.94f,.82f,.62f));

            foreach(var pair in batches){
                var mesh=new Mesh{name=pair.Key.name};
                mesh.CombineMeshes(pair.Value.ToArray(),true,true);mesh.UploadMeshData(true);
                _menuSkyMeshes.Add(mesh);
                var group=new GameObject(mesh.name);group.transform.SetParent(root,false);
                group.AddComponent<MeshFilter>().sharedMesh=mesh;
                var draw=group.AddComponent<MeshRenderer>();draw.sharedMaterial=pair.Key;
                if(pair.Key.IsKeywordEnabled("_EMISSION")||pair.Key==glass||pair.Key==paper)
                    draw.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Three rigged residents make the menu world feel occupied, even before the game starts.
            void Resident(string asset,string label,Vector3 position,float height)
            {
                var prefab=LoadAdventureCharacter(asset);if(prefab==null)return;
                var resident=SpawnAdventureModel(prefab,root,"Menu / "+label,height);
                resident.transform.localPosition=position;
                resident.transform.localRotation=Quaternion.Euler(0,180,0);
                AdventureModelMotion.Attach(resident,"AdventureCC0/"+asset,height);
            }
            Resident("Bombel","mieszkaniec przy ławce",new Vector3(-5.9f,0,2.4f),1.79f);
            Resident("Sasiad","sąsiad przy domofonie",new Vector3(7.4f,0,5.7f),1.77f);
            Resident("Halina","pani z ogłoszeniami",new Vector3(4.4f,0,2.6f),1.63f);

            var joannaPrefab=LoadAdventureCharacter("Joanna");
            if(joannaPrefab!=null)
            {
                var joanna=SpawnAdventureModel(joannaPrefab,root,"Menu / Joanna, detektywka",1.70f);
                joanna.transform.localPosition=new Vector3(-2.8f,0,-1.3f);
                joanna.transform.localRotation=Quaternion.Euler(0,180,0);
                AdventureModelMotion.Attach(joanna,"AdventureCC0/Joanna",1.70f);
            }
            var kluskaPrefab=LoadAdventureCharacter("Kluska");
            if(kluskaPrefab!=null)
            {
                var dog=SpawnAdventureModel(kluskaPrefab,root,"Menu / Kluska",.53f);
                dog.transform.localPosition=new Vector3(-3.85f,0,-1.55f);
                dog.transform.localRotation=Quaternion.Euler(0,145,0);
                AdventureModelMotion.Attach(dog,"AdventureCC0/Kluska",.53f);
            }
            AdventureMenuText(root,"NIE ZASTAWIAĆ DOJŚCIA DO ŚMIETNIKA",new Vector3(-2.0f,1.65f,-7.0f),.075f,new Color(.94f,.84f,.65f));

            var nightLight=new GameObject("Menu / światło latarni");
            nightLight.transform.SetParent(root,false);nightLight.transform.localPosition=new Vector3(5.3f,3.5f,-2.5f);
            var point=nightLight.AddComponent<Light>();point.type=LightType.Point;
            point.color=new Color(1f,.68f,.39f);point.intensity=2.8f;point.range=18f;
            point.shadows=LightShadows.None;
            // Real point lighting above; no opaque simulated light cylinder.
            var coolFill=new GameObject("Menu / niebieski kontur");
            coolFill.transform.SetParent(root,false);coolFill.transform.localPosition=new Vector3(-8.5f,6.2f,-8.0f);
            _adventureMenuNeonLight=coolFill.AddComponent<Light>();_adventureMenuNeonLight.type=LightType.Point;
            _adventureMenuNeonLight.color=new Color(.46f,.69f,.88f);_adventureMenuNeonLight.intensity=1.9f;_adventureMenuNeonLight.range=24f;_adventureMenuNeonLight.shadows=LightShadows.None;
            var heroSpot=new GameObject("Menu / światło Joanny");
            heroSpot.transform.SetParent(root,false);heroSpot.transform.localPosition=new Vector3(-2.65f,3.0f,-4.2f);
            _adventureMenuTorchLight=heroSpot.AddComponent<Light>();_adventureMenuTorchLight.type=LightType.Point;
            _adventureMenuTorchLight.color=new Color(1f,.81f,.57f);_adventureMenuTorchLight.intensity=3.0f;_adventureMenuTorchLight.range=9f;_adventureMenuTorchLight.shadows=LightShadows.None;

            _office.fieldOfView=54f;_office.nearClipPlane=.1f;_office.farClipPlane=220f;
            _office.clearFlags=CameraClearFlags.SolidColor;
            _office.backgroundColor=new Color(.085f,.13f,.12f);
            UpdateAdventureMenuScene();
        }

        private void UpdateAdventureMenuScene()
        {
            if(_adventureMenuScene==null||_office==null)return;
            float t=_motionReduced?0:Time.unscaledTime;
            // Character-led cover shot. On desktop keep the heroes on the
            // left, on phones keep them above the compact bottom dock.
            float aspect=Mathf.Max(.45f,NW/Mathf.Max(1f,NH));bool wide=_coverSplit;
            float drift=_motionReduced?0:Mathf.Sin(t*.32f)*.18f;
            Vector3 origin=_adventureMenuScene.transform.position;
            Vector3 eye=origin+new Vector3(-3.1f+drift,2.16f,-6.10f);
            float portraitFocus=Mathf.Lerp(-.15f,.63f,Mathf.InverseLerp(650,840,NH));
            Vector3 focus=origin+new Vector3(wide?-1.35f:-3.05f,wide?.83f:portraitFocus,-1.30f);
            if(_fieldSettingsOverlay!=null){
                aspect=Mathf.Max(.45f,_office.aspect);wide=false;
                focus=origin+new Vector3(-3.05f,.85f,-1.30f);
            }
            _office.fieldOfView=wide?49f:Mathf.Clamp(2f*Mathf.Atan(Mathf.Tan(18*Mathf.Deg2Rad)/aspect)*Mathf.Rad2Deg,52,84);
            _office.transform.position=eye;
            _office.transform.rotation=Quaternion.LookRotation(focus-eye,Vector3.up);
            if(_adventureMenuNeonLight!=null)_adventureMenuNeonLight.intensity=_motionReduced?1.9f:1.8f+.12f*Mathf.Sin(t*.9f);
            if(_adventureMenuTorchLight!=null)_adventureMenuTorchLight.intensity=_motionReduced?3f:2.9f+.10f*Mathf.Sin(t*.8f);
        }

        private void ClearAdventureMenuScene()
        {
            CloseAdventureSettings();
            if(_adventureMenuScene!=null)Destroy(_adventureMenuScene);
            _adventureMenuScene=null;_adventureMenuNeonLight=_adventureMenuTorchLight=null;
            foreach(var mesh in _menuSkyMeshes)if(mesh!=null)Destroy(mesh);
            _menuSkyMeshes.Clear();
            _skyDomes.Clear();
            foreach(var material in _adventureMenuMaterials)if(material!=null)Destroy(material);
            _adventureMenuMaterials.Clear();_menuLettering=null;
            foreach(var texture in _adventureMenuTextures)if(texture!=null)Destroy(texture);
            _adventureMenuTextures.Clear();
            if(_adventureMenuCameraCaptured&&_office!=null)
            {
                _office.transform.position=_adventureMenuOldCameraPosition;
                _office.transform.rotation=_adventureMenuOldCameraRotation;
                _office.fieldOfView=_adventureMenuOldFov;
                _office.nearClipPlane=_adventureMenuOldNear;
                _office.farClipPlane=_adventureMenuOldFar;
                _office.clearFlags=_adventureMenuOldClear;
                _office.backgroundColor=_adventureMenuOldBackground;
            }
            _adventureMenuCameraCaptured=false;
        }
    }
}
