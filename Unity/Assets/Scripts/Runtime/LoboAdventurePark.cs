using UnityEngine;

namespace Lobo.UnityRuntime
{
    /// <summary>
    /// A walkable extension beyond Bulwar Ikara: pocket park, playground, pond,
    /// roaming fox, goblin child and Wroclaw dwarf easter egg.
    /// Built from local Unity geometry and procedural materials; no runtime downloads.
    /// </summary>
    public sealed partial class LoboUnityShell
    {
        private GameObject _parkFox;
        private Transform _parkFoxTail;
        private GameObject _parkGoblin;
        private Transform _parkGoblinHead;
        private Vector3 _parkGoblinHome;
        private GameObject _parkKrasnal;
        private int _parkFoxWaypoint = 1;
        private float _parkFoxWait;
        private static readonly Vector3[] ParkFoxRoute =
        {
            new Vector3(11.7f,0,-80.8f),
            new Vector3(14.1f,0,-85.7f),
            new Vector3(13.2f,0,-92.1f),
            new Vector3(10.0f,0,-96.8f),
            new Vector3(7.7f,0,-90.0f)
        };

        private GameObject ParkPart(Transform parent,string name,Vector3 position,Vector3 scale,
            Color color,PrimitiveType shape=PrimitiveType.Cube)
        {
            var part=GameObject.CreatePrimitive(shape);
            part.name=name;
            part.transform.SetParent(parent,false);
            part.transform.localPosition=position;
            part.transform.localScale=scale;
            var renderer=part.GetComponent<Renderer>();
            if(renderer!=null)renderer.sharedMaterial=EstateMaterial(color);
            var collider=part.GetComponent<Collider>();
            if(collider!=null)collider.enabled=false;
            return part;
        }

        private GameObject ParkTriangle(Transform parent,string name,Color color)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            var mesh=new Mesh{name=name+" / mesh"};
            mesh.vertices=new[]{
                new Vector3(-.14f,-.08f,-.05f),new Vector3(.14f,-.08f,-.05f),new Vector3(0,.31f,-.05f),
                new Vector3(-.14f,-.08f,.05f),new Vector3(.14f,-.08f,.05f),new Vector3(0,.31f,.05f)
            };
            mesh.triangles=new[]{0,1,2,5,4,3,0,3,4,0,4,1,1,4,5,1,5,2,2,5,3,2,3,0};
            mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=EstateMaterial(color);
            return go;
        }

        private Mesh _parkTrunkMesh,_parkCrownMesh,_parkShrubMesh;
        private readonly Color _parkTreeBark=new Color(.27f,.18f,.12f),_parkTreeFoliage=new Color(.13f,.29f,.18f);
        // Shared irregular organic meshes replace the previous visible primitive spheres.
        private Mesh ParkVegetationMesh(bool wood,bool shrub=false)
        {
            var vertices=new System.Collections.Generic.List<Vector3>();
            var triangles=new System.Collections.Generic.List<int>();
            var uv=new System.Collections.Generic.List<Vector2>();
            void RingShape(Vector3 from,Vector3 to,Vector3 radii,int rings,int segments,float phase,bool tapered){
                int first=vertices.Count;
                var up=(to-from).normalized;var right=Vector3.Cross(up,Vector3.forward).normalized;
                if(right.sqrMagnitude<.01f)right=Vector3.right;
                var forward=Vector3.Cross(right,up).normalized;
                for(int r=0;r<=rings;r++){
                    float t=r/(float)rings;
                    float factor=tapered?Mathf.Lerp(1f,.32f,t):Mathf.Max(.035f,Mathf.Sin(Mathf.PI*t));
                    for(int j=0;j<=segments;j++){
                        float a=2f*Mathf.PI*j/segments;
                        float irregular=tapered?1f+.07f*Mathf.Sin(a*5+phase):1f+.11f*Mathf.Sin(a*3+phase+t*5)+.07f*Mathf.Sin(a*7-t*9);
                        vertices.Add(Vector3.Lerp(from,to,t)+(right*(Mathf.Cos(a)*radii.x)+forward*(Mathf.Sin(a)*radii.z))*factor*irregular);
                        uv.Add(new Vector2(j/(float)segments,t));
                        if(r<rings&&j<segments){int v=first+r*(segments+1)+j;triangles.Add(v);triangles.Add(v+segments+1);triangles.Add(v+1);triangles.Add(v+1);triangles.Add(v+segments+1);triangles.Add(v+segments+2);}
                    }
                }
            }
            if(wood){
                RingShape(new Vector3(0,-.045f,0),new Vector3(.045f,2.25f,.025f),new Vector3(.17f,0,.15f),6,10,1,true);
                RingShape(new Vector3(0,1.05f,0),new Vector3(-.72f,2.3f,.23f),new Vector3(.082f,0,.08f),4,8,2,true);
                RingShape(new Vector3(.02f,1.35f,.015f),new Vector3(.74f,2.55f,-.2f),new Vector3(.082f,0,.072f),4,8,4,true);
                RingShape(new Vector3(.03f,1.55f,0),new Vector3(.18f,2.65f,.73f),new Vector3(.055f,0,.052f),4,7,5,true);
            }else if(shrub){
                foreach(var c in new[]{new Vector3(-.30f,.44f,.16f),new Vector3(.31f,.40f,-.13f),new Vector3(.05f,.65f,.04f),new Vector3(-.12f,.32f,-.31f)})
                    RingShape(c-Vector3.up*.39f,c+Vector3.up*.39f,new Vector3(.46f,0,.43f),5,10,c.x*8,false);
            }else{
                foreach(var c in new[]{new Vector3(-.72f,2.07f,.16f),new Vector3(.72f,2.31f,-.22f),new Vector3(.06f,2.78f,.15f),new Vector3(.14f,2.28f,.76f),new Vector3(-.18f,2.36f,-.67f)})
                    RingShape(c-Vector3.up*.75f,c+Vector3.up*.83f,new Vector3(.86f,0,.79f),7,13,c.x*5,false);
            }
            var mesh=new Mesh{name=wood?"Park / gałęzie":shrub?"Park / krzew nieregularny":"Park / liście nieregularne"};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        private void ParkMeshPart(Transform parent,string name,Mesh mesh,Color color){
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=EstateMaterial(color);
        }
        private void ParkTree(Vector3 position,float scale)
        {
            if(_parkTrunkMesh==null)_parkTrunkMesh=ParkVegetationMesh(true);
            if(_parkCrownMesh==null)_parkCrownMesh=ParkVegetationMesh(false);
            var tree=new GameObject("Park / drzewo liściaste");tree.transform.SetParent(_adventureRoot.transform,false);
            tree.transform.localPosition=position;tree.transform.localScale=Vector3.one*scale;tree.transform.localRotation=Quaternion.Euler(0,position.x*37+position.z*19,0);
            ParkMeshPart(tree.transform,"Pień i gałęzie",_parkTrunkMesh,_parkTreeBark);ParkMeshPart(tree.transform,"Korona liściasta",_parkCrownMesh,_parkTreeFoliage);
            var trunk=tree.AddComponent<CapsuleCollider>();trunk.radius=.18f;trunk.height=1.95f;trunk.center=Vector3.up*.94f;
        }
        private void ParkShrub(Vector3 position,float scale){
            if(_parkShrubMesh==null)_parkShrubMesh=ParkVegetationMesh(false,true);
            var shrub=new GameObject("Park / żywopłot");shrub.transform.SetParent(_adventureRoot.transform,false);shrub.transform.localPosition=position;shrub.transform.localScale=Vector3.one*scale;shrub.transform.localRotation=Quaternion.Euler(0,position.z*17,0);
            ParkMeshPart(shrub.transform,"Liście",_parkShrubMesh,_parkTreeFoliage);
        }
        private Texture2D ParkGrassTexture(){
            const int size=128;
            var texture=new Texture2D(size,size,TextureFormat.RGB24,true);texture.name="Park / faktura trawy";texture.wrapMode=TextureWrapMode.Repeat;texture.filterMode=FilterMode.Trilinear;texture.anisoLevel=2;
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float noise=Mathf.PerlinNoise(x*.22f+7,y*.23f+9),detail=Mathf.PerlinNoise(x*.71f+21,y*.87f+5);
                float n=Mathf.Clamp01(noise*.58f+detail*.42f);
                pixels[y*size+x]=Color.Lerp(new Color(.20f,.30f,.14f),new Color(.47f,.54f,.31f),n);
            }
            texture.SetPixels(pixels);texture.Apply(true,true);return CreateAdventureTexture(texture);
        }
        private void ClearParkVegetation(){
            foreach(var mesh in new[]{_parkTrunkMesh,_parkCrownMesh,_parkShrubMesh})if(mesh!=null)Destroy(mesh);
            _parkTrunkMesh=_parkCrownMesh=_parkShrubMesh=null;
        }

        private void ParkBench(Vector3 position,float yaw)
        {
            var prefab=LoadAdventureCharacter("ParkBench");
            if(prefab==null)return;
            var bench=SpawnAdventureModel(prefab,_adventureRoot.transform,"Park / ławka z regulaminem",.88f);
            bench.transform.localPosition=position;
            bench.transform.localRotation=Quaternion.Euler(0,yaw,0);
            foreach(var collider in bench.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            var solid=bench.AddComponent<BoxCollider>();solid.center=Vector3.up*.39f;solid.size=new Vector3(1.9f,.78f,.60f);
        }

        private void BuildParkDistrict()
        {
            // Previous courtyard floor ends at z=-71. The park starts with a small overlap
            // so the walkable strip has no seam, step or invisible wall at the join.
            Color grass=new Color(.20f,.30f,.19f);
            Color path=new Color(.39f,.42f,.40f);
            Color kerb=new Color(.24f,.27f,.27f);
            Color rubber=new Color(.22f,.39f,.25f);
            _adventureCreateBlock("Park osiedlowy / podłoże",new Vector3(0,-.20f,-91.5f),
                new Vector3(38,.40f,42.5f),grass);
            ApplyAdventureSurface(grass,ParkGrassTexture(),new Vector2(18f,21f),Color.white,.08f,0f);
            ApplyAdventureSurface(_parkTreeBark,CreateAdventureTexture(LoboTextures.CreateTreeBark(128)),new Vector2(2f,4f),new Color(.75f,.62f,.48f),.09f,0f);
            _adventureCreateBlock("Park / aleja z płyt",new Vector3(0,.035f,-91.5f),
                new Vector3(6.6f,.07f,42.0f),path,false);
            _adventureCreateBlock("Park / ścieżka poprzeczna",new Vector3(0,.045f,-92.0f),
                new Vector3(35,.07f,3.8f),path,false);
            _adventureCreateBlock("Park / obrzeże zachodnie",new Vector3(-3.55f,.08f,-91.5f),
                new Vector3(.14f,.16f,41.8f),kerb,false);
            _adventureCreateBlock("Park / obrzeże wschodnie",new Vector3(3.55f,.08f,-91.5f),
                new Vector3(.14f,.16f,41.8f),kerb,false);

            Texture2D pavers=CreateAdventureTexture(LoboTextures.CreateParkPavers(192));
            ApplyAdventureSurface(path,pavers,new Vector2(4.5f,24f),new Color(.90f,.92f,.90f),.13f,.035f);
            Texture2D rubberTex=CreateAdventureTexture(LoboTextures.CreatePlaygroundRubber(160));
            ApplyAdventureSurface(rubber,rubberTex,new Vector2(6f,4f),Color.white,.20f,.02f);
            _adventureCreateBlock("Plac zabaw / mata bezpieczna",new Vector3(-4.4f,.035f,-86.0f),
                new Vector3(8.4f,.07f,8.0f),rubber,false);
            _adventureCreateBlock("Park / placyk pod ławkami",new Vector3(11.0f,.035f,-102.1f),
                new Vector3(9.0f,.07f,7.3f),path,false);

            // The new area is bounded by collidable fences, not by decorative walls.
            _adventureCreateBlock("Park / ogrodzenie zachodnie",new Vector3(-18.65f,1.30f,-91.5f),
                new Vector3(.35f,2.6f,42.2f),kerb);
            _adventureCreateBlock("Park / ogrodzenie wschodnie",new Vector3(18.65f,1.30f,-91.5f),
                new Vector3(.35f,2.6f,42.2f),kerb);
            for(int i=0;i<15;i++)
            {
                float z=-72.8f-i*2.65f;
                _adventureCreateBlock("Park / słupek ogrodzenia",new Vector3(-18.4f,.55f,z),
                    new Vector3(.20f,1.1f,.20f),new Color(.15f,.19f,.19f),false);
                _adventureCreateBlock("Park / słupek ogrodzenia",new Vector3(18.4f,.55f,z),
                    new Vector3(.20f,1.1f,.20f),new Color(.15f,.19f,.19f),false);
            }

            // Grass islands, bushes, trees and seating give the path depth and readable landmarks.
            ParkTree(new Vector3(-14.0f,0,-78.0f),.85f);
            ParkTree(new Vector3(-14.0f,0,-96.0f),.95f);
            ParkTree(new Vector3(-15.0f,0,-106.0f),.78f);
            ParkTree(new Vector3(16.0f,0,-78.5f),.78f);
            ParkTree(new Vector3(16.0f,0,-94.5f),.90f);
            ParkTree(new Vector3(15.7f,0,-107.0f),.83f);
            for(int i=0;i<8;i++)
            {
                float x=(i%2==0?-1f:1f)*(9.4f+(i%3)*1.5f);
                float z=-76.5f-(i/2)*9.0f;
                ParkShrub(new Vector3(x,0,z),.75f+(i%3)*.10f);
            }
            ParkBench(new Vector3(8.3f,0,-79.2f),-90f);
            ParkBench(new Vector3(8.4f,0,-101.7f),90f);
            ParkBench(new Vector3(-9.1f,0,-104.2f),90f);

            var lamp=LoadAdventureCharacter("Lamp");
            if(lamp!=null)
            {
                foreach(var pos in new[]{new Vector3(-7.2f,0,-76.8f),new Vector3(7.2f,0,-94.4f),new Vector3(-7.2f,0,-105.3f)})
                {
                    var model=SpawnAdventureModel(lamp,_adventureRoot.transform,"Park / latarnia parkowa",3.9f);
                    model.transform.localPosition=pos;
                    foreach(var collider in model.GetComponentsInChildren<Collider>(true))collider.enabled=false;
                    AddAdventureLight(pos+Vector3.up*3.1f,new Color(1f,.76f,.48f),1.05f,10.5f);
                }
            }

            BuildParkPlayground();
            BuildParkPond();
            BuildParkFox();
            BuildParkKrasnal();
            BuildParkFountain();
            var parkKiosk=LoadAdventureCharacter("Kiosk");
            if(parkKiosk!=null)
            {
                var store=SpawnAdventureModel(parkKiosk,_adventureRoot.transform,"Park / kiosk z ogłoszeniami",2.3f);
                store.transform.localPosition=new Vector3(-15.1f,0,-82.4f);
                store.transform.localRotation=Quaternion.Euler(0,90,0);
                foreach(var collider in store.GetComponentsInChildren<Collider>(true))collider.enabled=false;
                EstateSign("KIOSK  /  BILETY  /  WNIOSKI",new Vector3(-16.55f,2.0f,-82.4f),.085f,90);
            }
            ParkPart(_adventureRoot.transform,"Park / tablica muralu",new Vector3(-17.9f,1.5f,-90.0f),
                new Vector3(.10f,2.2f,6.0f),new Color(.25f,.31f,.29f));
            EstateSign("MURAL: WOLNOŚĆ  /  PO UZYSKANIU ZGODY",new Vector3(-17.82f,1.65f,-90.0f),.085f,90);
            EstateSign("PARK IM. OSTATNIEGO WNIOSKU",new Vector3(0,2.4f,-73.2f),.16f,0f,true);
            EstateSign("REGULAMIN: ODPOCZYNEK PO ZŁOŻENIU WNIOSKU",new Vector3(0,1.8f,-74.5f),.09f,0f,true);
            // Mount lettering to the inward-facing surface of the south boundary wall.
            EstateSign("ZAKAZ KARMIENIA KACZEK PO GODZINACH URZĘDOWANIA",new Vector3(0,1.45f,-112.14f),.065f,180);
            EstateSign("WROCŁAW  /  SEKTOR ZIELONY  /  ZGODY: 0",new Vector3(0,1.95f,-112.14f),.075f,180);
        }

        private void BuildParkPlayground()
        {
            Color metal=new Color(.20f,.27f,.29f);
            Color orange=new Color(.77f,.31f,.08f);
            Color blue=new Color(.14f,.34f,.49f);
            Color wood=new Color(.43f,.27f,.14f);
            // Platform, ladder and a genuinely sloped slide chute.
            _adventureCreateBlock("Zjeżdżalnia / podest",new Vector3(-4.0f,1.52f,-86.1f),
                new Vector3(1.65f,.18f,1.10f),blue,false);
            foreach(float x in new[]{-4.65f,-3.35f})
                foreach(float z in new[]{-86.48f,-85.75f})
                    _adventureCreateBlock("Zjeżdżalnia / noga",new Vector3(x,.76f,z),
                        new Vector3(.11f,1.52f,.11f),metal,false);
            var chute=_adventureCreateBlock("Zjeżdżalnia / ślizg",new Vector3(-4.0f,.87f,-84.75f),
                new Vector3(.98f,.12f,2.72f),new Color(.63f,.69f,.70f),false);
            chute.transform.localRotation=Quaternion.Euler(30,0,0);
            foreach(float x in new[]{-4.54f,-3.46f})
            {
                var rail=_adventureCreateBlock("Zjeżdżalnia / burta",new Vector3(x,.98f,-84.75f),
                    new Vector3(.09f,.23f,2.72f),orange,false);
                rail.transform.localRotation=Quaternion.Euler(30,0,0);
            }
            for(int i=0;i<5;i++)
                _adventureCreateBlock("Zjeżdżalnia / szczebel",new Vector3(-4.0f,.32f+i*.25f,-86.65f),
                    new Vector3(.82f,.055f,.09f),metal,false);
            // A battered spring rider and the sand box add a second interaction scale.
            ParkPart(_adventureRoot.transform,"Plac zabaw / sprężynowiec",new Vector3(1.5f,.56f,-90.2f),
                new Vector3(.72f,.42f,.40f),orange,PrimitiveType.Sphere);
            ParkPart(_adventureRoot.transform,"Plac zabaw / sprężyna",new Vector3(1.5f,.25f,-90.2f),
                new Vector3(.10f,.48f,.10f),metal,PrimitiveType.Cylinder);
            _adventureCreateBlock("Piaskownica / piasek",new Vector3(-5.4f,.12f,-99.2f),
                new Vector3(4.1f,.20f,3.1f),new Color(.65f,.53f,.34f),false);
            foreach(float x in new[]{-7.45f,-3.35f})
                _adventureCreateBlock("Piaskownica / burta",new Vector3(x,.27f,-99.2f),
                    new Vector3(.18f,.34f,3.35f),wood,false);
            foreach(float z in new[]{-100.82f,-97.58f})
                _adventureCreateBlock("Piaskownica / burta",new Vector3(-5.4f,.27f,z),
                    new Vector3(4.15f,.34f,.18f),wood,false);

            BuildParkGoblin();
            // The footprints are physical marks plus a separate interaction target.
            for(int i=0;i<3;i++)
            {
                var print=ParkPart(_adventureRoot.transform,"Ślady / goblin",new Vector3(-1.3f+i*.28f,.045f,-89.15f-i*.24f),
                    new Vector3(.22f,.035f,.34f),new Color(.16f,.19f,.15f),PrimitiveType.Capsule);
                print.transform.localRotation=Quaternion.Euler(0,12f+i*15f,0);
            }
            var footprints=AdventureTarget("Trzy palce w mokrym piasku","estate-park-footprints",
                "Zbadaj ślady za zjeżdżalnią. Są zbyt głębokie jak na buty małego dziecka.",
                new Vector3(-.9f,.09f,-89.55f),new Vector3(.92f,.08f,.84f),new Color(.20f,.25f,.19f));
            footprints.GetComponent<Renderer>().enabled=false;
            footprints.SetActive(!_adventureProgress.parkGoblinFootprintsFound);
        }

        private void BuildParkGoblin()
        {
            Vector3 position=new Vector3(-1.45f,0,-87.45f);
            var root=new GameObject("Mały pasażer zjeżdżalni / goblin");
            root.transform.SetParent(_adventureRoot.transform,false);
            root.transform.localPosition=position;
            root.transform.localRotation=Quaternion.Euler(0,155,0);
            var body=ParkPart(root.transform,"Goblin / bluza",new Vector3(0,.62f,0),
                new Vector3(.46f,.66f,.34f),new Color(.24f,.39f,.20f),PrimitiveType.Capsule);
            _parkGoblinHead=ParkPart(root.transform,"Goblin / głowa",new Vector3(0,1.20f,-.02f),
                new Vector3(.49f,.50f,.43f),new Color(.31f,.52f,.26f),PrimitiveType.Sphere).transform;
            ParkPart(root.transform,"Goblin / kaptur",new Vector3(0,1.43f,.02f),
                new Vector3(.56f,.28f,.50f),new Color(.75f,.25f,.07f),PrimitiveType.Sphere);
            ParkPart(root.transform,"Goblin / nos",new Vector3(0,1.16f,-.245f),
                new Vector3(.12f,.09f,.10f),new Color(.38f,.62f,.28f),PrimitiveType.Sphere);
            foreach(float x in new[]{-.115f,.115f})
            {
                ParkPart(root.transform,"Goblin / oko",new Vector3(x,1.26f,-.225f),
                    new Vector3(.075f,.09f,.035f),new Color(.96f,.72f,.20f),PrimitiveType.Sphere);
                ParkPart(root.transform,"Goblin / źrenica",new Vector3(x,1.26f,-.254f),
                    new Vector3(.027f,.052f,.018f),new Color(.055f,.045f,.025f),PrimitiveType.Sphere);
            }
            var left=ParkTriangle(root.transform,"Goblin / lewe ucho",new Color(.30f,.48f,.24f));
            left.transform.localPosition=new Vector3(-.30f,1.28f,0);
            left.transform.localRotation=Quaternion.Euler(0,0,28);
            var right=ParkTriangle(root.transform,"Goblin / prawe ucho",new Color(.30f,.48f,.24f));
            right.transform.localPosition=new Vector3(.30f,1.28f,0);
            right.transform.localRotation=Quaternion.Euler(0,0,-28);
            foreach(float x in new[]{-.16f,.16f})
            {
                ParkPart(root.transform,"Goblin / noga",new Vector3(x,.22f,-.015f),
                    new Vector3(.19f,.42f,.20f),new Color(.22f,.24f,.17f),PrimitiveType.Capsule);
                ParkPart(root.transform,"Goblin / but",new Vector3(x,.09f,-.10f),
                    new Vector3(.23f,.12f,.32f),new Color(.13f,.12f,.10f),PrimitiveType.Sphere);
            }
            var capsule=root.AddComponent<CapsuleCollider>();
            capsule.center=new Vector3(0,.73f,0);capsule.height=1.48f;capsule.radius=.34f;
            var tag=root.AddComponent<LoboAdventureInteractable>();
            tag.Id="estate-park-goblin";
            tag.Prompt="Porozmawiaj z małym pasażerem zjeżdżalni.";
            _parkGoblin=root;
            _parkGoblinHome=position;
        }

        private void BuildParkPond()
        {
            Color water=new Color(.10f,.30f,.34f);
            ParkPart(_adventureRoot.transform,"Staw / niecka",new Vector3(12.6f,.055f,-99.1f),
                new Vector3(5.2f,.12f,7.2f),new Color(.22f,.25f,.22f),PrimitiveType.Cylinder);
            var surface=ParkPart(_adventureRoot.transform,"Staw / woda",new Vector3(12.6f,.13f,-99.1f),
                new Vector3(4.7f,.06f,6.65f),water,PrimitiveType.Cylinder);
            var waterMaterial=EstateMaterial(water);
            waterMaterial.SetFloat("_Metallic",.22f);waterMaterial.SetFloat("_Glossiness",.82f);
            for(int i=0;i<5;i++)
            {
                ParkPart(_adventureRoot.transform,"Staw / kamień",new Vector3(10.0f+i*.90f,.18f,-95.4f),
                    new Vector3(.48f,.20f,.38f),new Color(.34f,.37f,.34f),PrimitiveType.Sphere);
                ParkPart(_adventureRoot.transform,"Staw / trzcina",new Vector3(10.1f+i*.93f,.52f,-102.7f),
                    new Vector3(.07f,.80f,.07f),new Color(.27f,.39f,.21f),PrimitiveType.Cylinder);
            }
            EstateSign("STAW REKREACYJNY  /  KACZKI NIE MAJĄ REGULAMINU",new Vector3(12.5f,1.3f,-104.5f),.065f,0);
        }

        private void BuildParkFox()
        {
            var root=new GameObject("Lis osiedlowy / patrol");
            root.transform.SetParent(_adventureRoot.transform,false);
            root.transform.localPosition=ParkFoxRoute[0];
            Color orange=new Color(.72f,.27f,.065f);
            Color cream=new Color(.87f,.80f,.65f);
            Color dark=new Color(.12f,.10f,.085f);
            ParkPart(root.transform,"Lis / tułów",new Vector3(0,.39f,.02f),
                new Vector3(.43f,.38f,.80f),orange,PrimitiveType.Capsule).transform.localRotation=Quaternion.Euler(90,0,0);
            ParkPart(root.transform,"Lis / klatka",new Vector3(0,.33f,-.28f),
                new Vector3(.35f,.34f,.34f),cream,PrimitiveType.Sphere);
            ParkPart(root.transform,"Lis / głowa",new Vector3(0,.73f,-.42f),
                new Vector3(.42f,.40f,.43f),orange,PrimitiveType.Sphere);
            ParkPart(root.transform,"Lis / pysk",new Vector3(0,.60f,-.70f),
                new Vector3(.23f,.17f,.35f),cream,PrimitiveType.Sphere);
            ParkPart(root.transform,"Lis / nos",new Vector3(0,.64f,-.88f),
                new Vector3(.085f,.075f,.09f),dark,PrimitiveType.Sphere);
            foreach(float x in new[]{-.13f,.13f})
            {
                var ear=ParkTriangle(root.transform,"Lis / ucho",orange);
                ear.transform.localPosition=new Vector3(x,.99f,-.34f);
                ear.transform.localScale=new Vector3(.56f,.74f,.60f);
                ParkPart(root.transform,"Lis / oko",new Vector3(x*.78f,.77f,-.62f),
                    new Vector3(.052f,.065f,.035f),dark,PrimitiveType.Sphere);
            }
            _parkFoxTail=ParkPart(root.transform,"Lis / puszysty ogon",new Vector3(0,.42f,.47f),
                new Vector3(.29f,.30f,.83f),orange,PrimitiveType.Capsule).transform;
            _parkFoxTail.localRotation=Quaternion.Euler(90,0,0);
            ParkPart(root.transform,"Lis / biały koniec ogona",new Vector3(0,.42f,.86f),
                new Vector3(.24f,.24f,.27f),cream,PrimitiveType.Sphere);
            foreach(float x in new[]{-.15f,.15f})
                foreach(float z in new[]{-.24f,.30f})
                    ParkPart(root.transform,"Lis / łapa",new Vector3(x,.14f,z),
                        new Vector3(.12f,.27f,.13f),dark,PrimitiveType.Capsule);
            var capsule=root.AddComponent<CapsuleCollider>();
            capsule.center=new Vector3(0,.36f,0);capsule.height=.84f;capsule.radius=.29f;
            var tag=root.AddComponent<LoboAdventureInteractable>();
            tag.Id="estate-park-fox";
            tag.Prompt="Spróbuj złapać lisa. Nie wygląda na zainteresowanego współpracą.";
            _parkFox=root;
            _parkFoxWaypoint=1;
            _parkFoxWait=Time.unscaledTime+1.0f;
            if(_adventureProgress.parkFoxCaught)_parkFox.SetActive(false);
        }

        private void BuildParkKrasnal()
        {
            Vector3 p=new Vector3(14.4f,0,-105.4f);
            var root=new GameObject("Krasnal Biletus / easter egg");
            root.transform.SetParent(_adventureRoot.transform,false);
            root.transform.localPosition=p;
            ParkPart(root.transform,"Krasnal / płaszcz",new Vector3(0,.36f,0),
                new Vector3(.33f,.58f,.30f),new Color(.45f,.34f,.19f),PrimitiveType.Capsule);
            ParkPart(root.transform,"Krasnal / twarz",new Vector3(0,.77f,-.02f),
                new Vector3(.25f,.25f,.24f),new Color(.71f,.49f,.30f),PrimitiveType.Sphere);
            ParkPart(root.transform,"Krasnal / czerwona czapka",new Vector3(0,.98f,.0f),
                new Vector3(.32f,.28f,.30f),new Color(.58f,.055f,.045f),PrimitiveType.Sphere);
            ParkPart(root.transform,"Krasnal / broda",new Vector3(0,.63f,-.15f),
                new Vector3(.22f,.24f,.12f),new Color(.82f,.78f,.68f),PrimitiveType.Sphere);
            var collider=root.AddComponent<CapsuleCollider>();
            collider.center=new Vector3(0,.52f,0);collider.height=1.04f;collider.radius=.23f;
            var tag=root.AddComponent<LoboAdventureInteractable>();
            tag.Id="estate-park-krasnal";
            tag.Prompt="Coś błyszczy pod ławką. Sprawdź małą figurkę.";
            _parkKrasnal=root;
            _parkKrasnal.SetActive(!_adventureProgress.parkKrasnalFound);
            // Hide the figure behind a low planter. The target collider remains reachable from the path.
            ParkPart(_adventureRoot.transform,"Krasnal / krzew maskujący",new Vector3(14.9f,.39f,-105.6f),
                new Vector3(1.10f,.72f,.70f),new Color(.10f,.23f,.14f),PrimitiveType.Sphere);
            if(_parkKrasnal!=null)_parkKrasnal.transform.SetAsFirstSibling();
        }

        private void BuildParkFountain()
        {
            Color stone=new Color(.37f,.40f,.39f);
            Color water=new Color(.15f,.35f,.39f);
            ParkPart(_adventureRoot.transform,"Fontanna / misa",new Vector3(-12.0f,.36f,-87.5f),
                new Vector3(2.4f,.62f,2.4f),stone,PrimitiveType.Cylinder);
            ParkPart(_adventureRoot.transform,"Fontanna / słup",new Vector3(-12.0f,.88f,-87.5f),
                new Vector3(.42f,.65f,.42f),stone,PrimitiveType.Cylinder);
            ParkPart(_adventureRoot.transform,"Fontanna / woda",new Vector3(-12.0f,1.23f,-87.5f),
                new Vector3(1.05f,.07f,1.05f),water,PrimitiveType.Cylinder);
            var target=AdventureTarget("Fontanna z numerem sprawy","estate-park-fountain",
                "Zbadaj fontannę. Na tabliczce widnieje numer zgłoszenia sprzed trzech lat.",
                new Vector3(-12.0f,.94f,-86.25f),new Vector3(1.2f,.8f,.55f),stone);
            target.GetComponent<Renderer>().enabled=false;
        }

        private void FaceParkActor(GameObject actor)
        {
            if(actor==null||_adventurePlayer==null)return;
            Vector3 toward=_adventurePlayer.transform.position-actor.transform.position;
            toward.y=0f;
            if(toward.sqrMagnitude>.02f)actor.transform.rotation=Quaternion.LookRotation(toward,Vector3.up);
        }

        private bool TryParkInteraction(string id)
        {
            switch(id)
            {
                case "estate-park-footprints":
                    if(LoboAdventureRules.RecordParkGoblinFootprints(_adventureProgress))
                    {
                        if(_adventureFocus!=null)_adventureFocus.gameObject.SetActive(false);
                        _audio?.PlayPaperFlip();
                        SetAdventureStatus("Ślady mają po trzy palce i są zbyt głębokie jak na dziecięce buty. Przyjrzyj się pasażerowi zjeżdżalni.");
                    }
                    else SetAdventureStatus("Ślady są już opisane w notatniku.");
                    return true;

                case "estate-park-goblin":
                    FaceParkActor(_parkGoblin);
                    if(!_adventureProgress.parkGoblinFootprintsFound)
                    {
                        OpenEstateDialogue("Mały pasażer zjeżdżalni",
                            "Nie jestem dzieckiem, tylko konsultantem do spraw dziecięcych. Mam siedem lat... w dokumentach. Proszę nie patrzeć na uszy.",
                            new[]{"Gdzie są twoi rodzice?","Dlaczego masz takie uszy?","Czy zjeżdżalnia ma odbiór techniczny?"},choice=>{
                                SetAdventureStatus(choice==0
                                    ?"Mały: rodzice są w pracy. Oboje od 300 lat."
                                    :choice==1?"Mały: to czapka. Czapka ma uszy. Proszę nie dotykać."
                                    :"Mały: odbiór był w 1998 roku. Protokół podpisała osoba, której nie ma w rejestrze.");
                                return false;
                            });
                        return true;
                    }
                    if(!_adventureProgress.parkGoblinRevealed)
                    {
                        OpenEstateDialogue("Pasażer zjeżdżalni / rozmowa kontrolna",
                            "Dobra, dobra. Ślady były moje. Nie jestem dzieckiem — jestem goblinem. Pilnuję piaskownicy, bo w regulaminie jest punkt o istotach podziemnych. Nikt go nie czytał.",
                            new[]{"To nie dziecko. Jesteś goblinem.","Jesteś krasnalem z delegacji?","Pokaż zgodę rodziców na zjeżdżanie."},choice=>{
                                if(LoboAdventureRules.RevealParkGoblin(_adventureProgress,choice))
                                {
                                    _audio?.PlayStamp();
                                    SetAdventureStatus("Goblin przyznaje się do prawdziwej postaci. W nagrodę pokazuje skrót przez plac zabaw.");
                                    return true;
                                }
                                SetAdventureStatus("Goblin: odpowiedź niezgodna z rzeczywistością. Proszę wrócić po przeczytaniu śladów.");
                                return false;
                            });
                        return true;
                    }
                    OpenEstateDialogue("Goblin z placu zabaw",
                        "Mam dyżur do zmierzchu. Po godzinach zbieram kapsle, drobne i niezatwierdzone wnioski.",
                        new[]{"Znasz jakieś sekrety osiedla?","Czy można tu normalnie odpocząć?"},choice=>{
                            SetAdventureStatus(choice==0
                                ?"Goblin: pod ławką przy stawie mieszka krasnal. Nie lubi, gdy mówi się na niego dekoracja."
                                :"Goblin: można, ale trzeba wypełnić formularz odpoczynku.");
                            return false;
                        });
                    return true;

                case "estate-park-fox":
                    if(_parkFox==null||!_parkFox.activeInHierarchy||_adventurePlayer==null)return true;
                    if(Vector3.Distance(_parkFox.transform.localPosition,_adventurePlayer.transform.localPosition)>3.9f)
                    {
                        SetAdventureStatus("Lis robi kilka kroków w tył i patrzy, czy naprawdę zamierzasz go gonić.");
                        return true;
                    }
                    int reward=Random.Range(0,LoboAdventureRules.ParkFoxRewards.Length);
                    if(LoboAdventureRules.CatchParkFox(_adventureProgress,reward))
                    {
                        _parkFox.SetActive(false);
                        _audio?.PlayStamp();
                        SetAdventureStatus("Lis złapany! W torbie pojawia się: "+LoboAdventureRules.ParkFoxRewards[reward]+". Jedna sztuka, bez reklamacji.");
                    }
                    return true;

                case "estate-park-krasnal":
                    if(LoboAdventureRules.FindParkKrasnal(_adventureProgress))
                    {
                        if(_parkKrasnal!=null)_parkKrasnal.SetActive(false);
                        _audio?.PlayStamp();
                        OpenEstateDialogue("Krasnal Biletus",
                            "Nie jestem dekoracją. Jestem miejskim inspektorem ławek. Sprawdzam, czy każda ma numer, protokół i osobę odpowiedzialną za siedzenie.",
                            new[]{"Czy ma pan bilet na pobyt pod ławką?","Widział pan lisa?"},choice=>{
                                SetAdventureStatus(choice==0
                                    ?"Biletus: mam bilet. Jest nieważny, ale ważność wygasła dopiero w przyszłym tygodniu."
                                    :"Biletus: lis ma pięć drobnych przedmiotów. Odda jeden, jeśli go dogonisz.");
                                return false;
                            });
                    }
                    else SetAdventureStatus("Biletus wrócił do swoich obowiązków. Ławka znów jest pod kontrolą.");
                    return true;

                case "estate-park-fountain":
                    OpenEstateDialogue("Fontanna / punkt zgłoszeń",
                        "Tabliczka: AWARIA WODY. Zgłoszenie 000/2019. Status: przekazano do właściwego działu. Fontanna działa jako ozdoba.",
                        new[]{"Zgłoś ponownie awarię.","Naciśnij przycisk testowy."},choice=>{
                            if(choice==0 && LoboAdventureRules.ReportParkFountain(_adventureProgress))
                                SetAdventureStatus("Zgłoszenie przyjęte. Przewidywany termin: po zakończeniu kadencji.");
                            else
                                SetAdventureStatus("Przycisk testowy wydaje dźwięk. Woda nie pojawia się, ale system potwierdza sukces.");
                            return false;
                        });
                    return true;
            }
            return false;
        }

        private void UpdateParkLife()
        {
            float now=Time.unscaledTime;
            if(_parkGoblin!=null&&_parkGoblin.activeInHierarchy)
            {
                Vector3 bob=_parkGoblinHome+Vector3.up*(.018f*Mathf.Sin(now*2.7f));
                _parkGoblin.transform.localPosition=bob;
                if(_parkGoblinHead!=null)
                    _parkGoblinHead.localRotation=Quaternion.Euler(0,Mathf.Sin(now*1.1f)*7f,0);
            }
            if(_parkFox==null||!_parkFox.activeInHierarchy||_adventurePlayer==null||
               _adventureProgress==null||_adventureProgress.parkFoxCaught)return;
            float dt=Mathf.Clamp(Time.unscaledDeltaTime,0f,.08f);
            Vector3 current=_parkFox.transform.localPosition;
            Vector3 player=_adventurePlayer.transform.localPosition;
            float playerDistance=Vector3.Distance(current,player);
            if(playerDistance<5.2f && Time.unscaledTime>=_parkFoxWait)
            {
                _parkFoxWaypoint=(_parkFoxWaypoint+1)%ParkFoxRoute.Length;
                _parkFoxWait=Time.unscaledTime+.42f;
            }
            Vector3 destination=ParkFoxRoute[_parkFoxWaypoint];
            Vector3 delta=destination-current;
            delta.y=0f;
            float distance=delta.magnitude;
            if(distance<.45f)
            {
                _parkFoxWaypoint=(_parkFoxWaypoint+1)%ParkFoxRoute.Length;
                _parkFoxWait=Time.unscaledTime+1.0f;
                destination=ParkFoxRoute[_parkFoxWaypoint];
                delta=destination-current;delta.y=0f;distance=delta.magnitude;
            }
            float speed=playerDistance<5.2f?2.45f:1.05f;
            if(distance>.03f)
            {
                Vector3 direction=delta.normalized;
                _parkFox.transform.localPosition=Vector3.MoveTowards(current,destination,speed*dt);
                _parkFox.transform.rotation=Quaternion.Slerp(_parkFox.transform.rotation,
                    Quaternion.LookRotation(-direction,Vector3.up),Mathf.Clamp01(7f*dt));
            }
            if(_parkFoxTail!=null)
                _parkFoxTail.localRotation=Quaternion.Euler(90f,0f,Mathf.Sin(Time.unscaledTime*5.2f)*13f);
        }
    }
}