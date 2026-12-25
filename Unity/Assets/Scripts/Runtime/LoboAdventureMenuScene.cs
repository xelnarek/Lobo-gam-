using System.Collections.Generic;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    // A compact 3D establishing shot for the Adventure menu.
    // UI Toolkit supplies the 2D satirical notice-board / case-selection layer.
    public sealed partial class LoboUnityShell
    {
        private GameObject _adventureMenuScene;
        private readonly List<Material> _adventureMenuMaterials=new List<Material>();
        private readonly List<Texture2D> _adventureMenuTextures=new List<Texture2D>();
        private bool _adventureMenuCameraCaptured;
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
            material.mainTexture=texture;material.mainTextureScale=tiling;
            material.SetFloat("_Metallic",metallic);material.SetFloat("_Glossiness",smoothness);
        }

        private GameObject AdventureMenuBlock(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=position;go.transform.localScale=scale;
            var renderer=go.GetComponent<Renderer>();if(renderer!=null)renderer.sharedMaterial=material;
            var collider=go.GetComponent<Collider>();if(collider!=null)Destroy(collider);
            return go;
        }

        private void AdventureMenuText(Transform parent,string value,Vector3 position,float characterSize,Color color,float yaw=0)
        {
            var go=new GameObject("LOBO / menu / napis");
            go.transform.SetParent(parent,false);go.transform.localPosition=position;
            go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var label=go.AddComponent<TextMesh>();
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;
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
            AdventureMenuSurface(asphalt,AdventureMenuTexture(LoboTextures.CreateConcrete(256)),new Vector2(18,16),.14f,.12f);
            AdventureMenuSurface(plaster,AdventureMenuTexture(LoboTextures.CreateConcrete(256)),new Vector2(9,6),.04f,.18f);
            AdventureMenuSurface(concrete,AdventureMenuTexture(LoboTextures.CreateParkPavers(192)),new Vector2(9,5),.05f,.16f);
            AdventureMenuSurface(dark,AdventureMenuTexture(LoboTextures.CreateWornEnamel(192)),new Vector2(3,2),.34f,.31f);
            AdventureMenuSurface(paper,AdventureMenuTexture(LoboTextures.CreatePaper(160)),Vector2.one,.02f,.12f);
            AdventureMenuSurface(wood,AdventureMenuTexture(LoboTextures.CreateWood(192)),new Vector2(3,2),.16f,.3f);
            AdventureMenuSurface(metal,AdventureMenuTexture(LoboTextures.CreateFrost(128)),new Vector2(2,2),.72f,.4f);

            AdventureMenuBlock(root,"Plac / asfalt",new Vector3(0,-.22f,0),new Vector3(44,.42f,42),asphalt);
            AdventureMenuBlock(root,"Chodnik przed blokiem",new Vector3(0,.015f,-7.2f),new Vector3(42,.08f,5.5f),concrete);
            AdventureMenuBlock(root,"Blok / fasada",new Vector3(0,6.0f,11.0f),new Vector3(25,12,.85f),plaster);
            AdventureMenuBlock(root,"Blok / cokół",new Vector3(0,.9f,10.48f),new Vector3(25,1.8f,.18f),dark);
            AdventureMenuBlock(root,"Blok / dach",new Vector3(0,12.12f,11.0f),new Vector3(25,.28f,1.0f),dark);
            for(int side=-1;side<=1;side+=2)
                AdventureMenuBlock(root,"Blok / ściana boczna",new Vector3(side*12.35f,6,11.0f),new Vector3(.3f,12,.95f),dark);
            // One façade layer only: avoid drawing identical windows twice.
            for(int level=0;level<5;level++)
            for(int bay=0;bay<6;bay++)
            {
                float x=-10.3f+bay*4.12f;
                float y=2.2f+level*1.95f;
                bool lit=((level*7+bay*3+8)%6)==0;
                AdventureMenuBlock(root,"Okno klatki",new Vector3(x,y,10.52f),
                    new Vector3(1.48f,1.08f,.055f),lit?warm:glass);
                if(bay%2==0)
                    AdventureMenuBlock(root,"Balkon",new Vector3(x,y-.68f,10.15f),
                        new Vector3(1.72f,.08f,.68f),metal);
            }

            // Entrance, stair, door phone, parcel boxes and the famous board of notices.
            AdventureMenuBlock(root,"Wejście / portal",new Vector3(-7.2f,1.35f,10.0f),new Vector3(2.7f,2.7f,.18f),dark);
            AdventureMenuBlock(root,"Drzwi klatki",new Vector3(-7.2f,1.23f,9.86f),new Vector3(1.35f,2.45f,.08f),metal);
            AdventureMenuBlock(root,"Domofon",new Vector3(-5.65f,1.25f,9.82f),new Vector3(.25f,.76f,.12f),metal);
            for(int i=0;i<8;i++)
                AdventureMenuBlock(root,"Skrzynka lokatora",new Vector3(-5.55f,1.8f-(i/2)*.22f,9.86f-(i%2)*.16f),
                    new Vector3(.24f,.16f,.22f),i==3?yellow:metal);
            AdventureMenuText(root,"KLATKA 4",new Vector3(-7.2f,2.9f,9.78f),.12f,new Color(.93f,.84f,.65f));
            AdventureMenuBlock(root,"Tablica ogłoszeń / rama",new Vector3(5.5f,1.75f,9.85f),new Vector3(3.2f,2.35f,.16f),red);
            for(int i=0;i<6;i++)
                AdventureMenuBlock(root,"Tablica / kartka",new Vector3(4.35f+(i%3)*1.13f,2.35f-(i/3)*.82f,9.74f),
                    new Vector3(.83f,.58f,.025f),paper);
            AdventureMenuText(root,"UCHWAŁY  /  AWARIE  /  SKARGI",new Vector3(5.5f,3.15f,9.72f),.085f,new Color(.97f,.88f,.67f));
            AdventureMenuBlock(root,"Schody / stopień 1",new Vector3(-7.2f,.15f,7.3f),new Vector3(3.1f,.3f,1.4f),concrete);
            AdventureMenuBlock(root,"Schody / stopień 2",new Vector3(-7.2f,.30f,8.0f),new Vector3(2.8f,.3f,.9f),concrete);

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
                bench.transform.localPosition=new Vector3(-1.7f,0,-3.3f);
                bench.transform.localRotation=Quaternion.Euler(0,180,0);
            }
            var lampPrefab=LoadAdventureCharacter("Lamp");
            if(lampPrefab!=null)
            {
                var lamp=SpawnAdventureModel(lampPrefab,root,"Menu / latarnia",4.1f);
                lamp.transform.localPosition=new Vector3(5.3f,0,-2.5f);
                lamp.transform.localRotation=Quaternion.Euler(0,180,0);
            }
            AdventureMenuBlock(root,"Kosz na odpady",new Vector3(-7.5f,.5f,-3.4f),new Vector3(.65f,1,.62f),metal);
            AdventureMenuBlock(root,"Słupek / tabliczka",new Vector3(0,1.2f,-10.0f),new Vector3(.12f,2.4f,.12f),metal);
            AdventureMenuText(root,"BULWAR IKARA  •  WROCŁAW",new Vector3(0,2.65f,-10.08f),.18f,new Color(.96f,.86f,.67f));
            AdventureMenuBlock(root,"Oznaczenie postoju",new Vector3(0,.012f,-14.0f),new Vector3(8,.025f,.09f),yellow);
            AdventureMenuBlock(root,"Łata asfaltu",new Vector3(-11,.012f,-12.0f),new Vector3(5,.025f,1.5f),dark);

            // Street dressing: drains, patched kerbs, planters and a bent sign.
            for(int i=0;i<9;i++)
            {
                float x=-16.4f+i*4.1f;
                AdventureMenuBlock(root,"Krawężnik / płyta",new Vector3(x,.10f,-9.6f),new Vector3(3.9f,.18f,.44f),pavers);
                AdventureMenuBlock(root,"Odpływ deszczowy",new Vector3(x+.8f,.026f,-10.65f),new Vector3(.72f,.035f,.20f),metal);
            }
            AdventureMenuBlock(root,"Łata asfaltu / stara naprawa",new Vector3(-12,.012f,-4.1f),new Vector3(4.2f,.026f,2.3f),rust);
            AdventureMenuBlock(root,"Cokół z odpryskiem tynku",new Vector3(11.9f,1.1f,10.43f),new Vector3(.22f,2.0f,.035f),brick);
            AdventureMenuBlock(root,"Słup ogłoszeniowy",new Vector3(12.8f,1.55f,-2.0f),new Vector3(.34f,3.1f,.34f),metal);
            AdventureMenuBlock(root,"Tabliczka / naklejka",new Vector3(12.59f,2.1f,-2.0f),new Vector3(.03f,.62f,.22f),paper);
            AdventureMenuText(root,"AWARIA  /  ZGŁOŚ W 3 KOPIACH",new Vector3(12.52f,2.1f,-2.0f),.052f,new Color(.20f,.12f,.07f),90);
            for(int i=0;i<4;i++)
            {
                AdventureMenuBlock(root,"Donica z betonu",new Vector3(-12.4f+i*8.2f,.42f,-5.7f),new Vector3(1.15f,.72f,.8f),concrete);
                var shrub=AdventureMenuBlock(root,"Krzak osiedlowy",new Vector3(-12.4f+i*8.2f,.88f,-5.7f),new Vector3(.94f,.65f,.7f),brick);
                shrub.transform.rotation=Quaternion.Euler(0,i*37f,0);
            }
            AdventureMenuBlock(root,"Samochód / karoseria",new Vector3(-10.2f,.63f,-14.5f),new Vector3(3.4f,.72f,1.5f),metal);
            AdventureMenuBlock(root,"Samochód / dach",new Vector3(-10.2f,1.20f,-14.5f),new Vector3(1.8f,.45f,1.30f),glass);
            for(int side=-1;side<=1;side+=2)
            for(int z=-1;z<=1;z+=2)
            {
                var wheel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);wheel.name="Samochód / koło";
                wheel.transform.SetParent(root,false);wheel.transform.localPosition=new Vector3(-10.2f+side*1.12f,.34f,-14.5f+z*.55f);
                wheel.transform.localRotation=Quaternion.Euler(90,0,0);wheel.transform.localScale=new Vector3(.52f,.17f,.52f);
                wheel.GetComponent<Renderer>().sharedMaterial=rust;Destroy(wheel.GetComponent<Collider>());
            }
            for(int i=0;i<3;i++)
                AdventureMenuBlock(root,"Stojak rowerowy",new Vector3(14.1f,.56f,-7.2f+i*.9f),new Vector3(.08f,1.1f,.08f),metal);
            AdventureMenuText(root,"PARKOWANIE TYLKO DLA ZARZĄDU",new Vector3(11.6f,2.1f,-12.1f),.09f,new Color(.94f,.82f,.62f));

            // Three rigged residents make the menu world feel occupied, even before the game starts.
            void Resident(string asset,string label,Vector3 position,float height)
            {
                var prefab=LoadAdventureCharacter(asset);if(prefab==null)return;
                var resident=SpawnAdventureModel(prefab,root,"Menu / "+label,height);
                resident.transform.localPosition=position;
                resident.transform.localRotation=Quaternion.Euler(0,180,0);
                AdventureModelMotion.Attach(resident,"AdventureCC0/"+asset);
            }
            Resident("Bombel","mieszkaniec przy ławce",new Vector3(-4.4f,0,-2.8f),1.79f);
            Resident("Sasiad","sąsiad przy domofonie",new Vector3(7.4f,0,5.7f),1.77f);
            Resident("Halina","pani z ogłoszeniami",new Vector3(2.4f,0,-5.7f),1.63f);

            var joannaPrefab=LoadAdventureCharacter("Joanna");
            if(joannaPrefab!=null)
            {
                var joanna=SpawnAdventureModel(joannaPrefab,root,"Menu / Joanna, detektywka",1.70f);
                joanna.transform.localPosition=new Vector3(-2.8f,0,-1.3f);
                joanna.transform.localRotation=Quaternion.Euler(0,8,0);
                AdventureModelMotion.Attach(joanna,"AdventureCC0/Joanna");
            }
            var kluskaPrefab=LoadAdventureCharacter("Kluska");
            if(kluskaPrefab!=null)
            {
                var dog=SpawnAdventureModel(kluskaPrefab,root,"Menu / Kluska",.86f);
                dog.transform.localPosition=new Vector3(-3.85f,0,-2.35f);
                dog.transform.localRotation=Quaternion.Euler(0,18,0);
                AdventureModelMotion.Attach(dog,"AdventureCC0/Kluska");
            }
            AdventureMenuText(root,"NIE ZASTAWIAĆ DOJŚCIA DO ŚMIETNIKA",new Vector3(-2.0f,1.65f,-7.0f),.075f,new Color(.94f,.84f,.65f));

            var nightLight=new GameObject("Menu / światło latarni");
            nightLight.transform.SetParent(root,false);nightLight.transform.localPosition=new Vector3(5.3f,3.5f,-2.5f);
            var point=nightLight.AddComponent<Light>();point.type=LightType.Point;
            point.color=new Color(1f,.68f,.39f);point.intensity=2.2f;point.range=13f;
            point.shadows=LightShadows.None;

            _office.fieldOfView=53f;_office.nearClipPlane=.1f;_office.farClipPlane=180f;
            _office.clearFlags=CameraClearFlags.SolidColor;
            _office.backgroundColor=new Color(.025f,.045f,.06f);
            UpdateAdventureMenuScene();
        }

        private void UpdateAdventureMenuScene()
        {
            if(_adventureMenuScene==null||_office==null)return;
            float t=_motionReduced?0:Time.unscaledTime;
            Vector3 origin=_adventureMenuScene.transform.position;
            Vector3 eye=origin+new Vector3(15.1f+Mathf.Sin(t*.105f)*1.05f,6.6f+Mathf.Sin(t*.17f)*.18f,-16.7f);
            Vector3 focus=origin+new Vector3(-.9f,2.45f,2.4f);
            _office.transform.position=eye;
            _office.transform.rotation=Quaternion.LookRotation(focus-eye,Vector3.up);
        }

        private void ClearAdventureMenuScene()
        {
            if(_adventureMenuScene!=null)Destroy(_adventureMenuScene);
            _adventureMenuScene=null;
            foreach(var material in _adventureMenuMaterials)if(material!=null)Destroy(material);
            _adventureMenuMaterials.Clear();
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
