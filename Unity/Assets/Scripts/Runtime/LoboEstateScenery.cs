using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private readonly List<Mesh> _estateMeshes=new List<Mesh>();
        private readonly Dictionary<int,Texture2D> _estateDetailTextures=new Dictionary<int,Texture2D>();
        private readonly Dictionary<int,Texture2D> _estateDetailNormalTextures=new Dictionary<int,Texture2D>();
        private Transform _estateSwing;
        private VisualElement _adventureMissionPanel,_adventurePromptPanel,_adventureStatusPanel,_adventureMobileControls;
        private readonly List<CombineInstance> _estateBatch=new List<CombineInstance>();

        private int ResolveEstateSurfaceKind(Color color)
        {
            Color.RGBToHSV(color,out float hue,out float saturation,out float value);
            if(saturation>.20f&&hue>.19f&&hue<.46f)return 4; // leaves and organic props
            if(saturation>.20f&&hue<.13f&&color.r>color.g*1.12f)return 2; // wood and warm timber
            if(saturation<.20f&&value<.24f)return 1; // dark painted metal
            if(saturation>.24f&&value<.32f)return 3; // dark fabric / rubber
            return 0; // concrete, plaster and mineral surfaces
        }

        private Texture2D EstateSurfaceTexture(int kind)
        {
            if(_estateDetailTextures.TryGetValue(kind,out var cached)&&cached!=null)return cached;
            int rank=ResolutionRank(_estateResolution);
            int size=IsCompactDevice?(rank>=2?512:256):rank>=3?1024:rank>=2?512:256;
            var texture=CreateAdventureTexture(LoboTextures.CreateEstateSurfaceDetail(kind,size));
            if(texture!=null){
                texture.filterMode=FilterMode.Trilinear;
                texture.anisoLevel=IsCompactDevice?4:12;
                _estateDetailTextures[kind]=texture;
            }
            return texture;
        }

        private Texture2D EstateSurfaceNormalTexture(int kind)
        {
            if(_estateDetailNormalTextures.TryGetValue(kind,out var cached)&&cached!=null)return cached;
            int rank=ResolutionRank(_estateResolution);
            int size=IsCompactDevice?(rank>=2?256:128):rank>=2?512:256;
            float strength=kind==1?.065f:kind==2?.09f:kind==3?.045f:kind==4?.075f:.07f;
            var texture=CreateAdventureTexture(LoboTextures.CreateEstateSurfaceNormal(kind,size,strength));
            if(texture!=null){
                texture.filterMode=FilterMode.Trilinear;
                texture.anisoLevel=IsCompactDevice?4:8;
                _estateDetailNormalTextures[kind]=texture;
            }
            return texture;
        }

        private void ApplyEstateMaterialDetail(Material material,Color color,int requestedKind=-1)
        {
            if(material==null||!material.HasProperty("_MainTex"))return;
            int kind=requestedKind>=0?Mathf.Clamp(requestedKind,0,4):ResolveEstateSurfaceKind(color);
            bool suppliedAlbedo=material.mainTexture!=null;
            if(!suppliedAlbedo){
                var texture=EstateSurfaceTexture(kind);
                if(texture==null)return;
                material.mainTexture=texture;
                material.mainTextureScale=kind==2?new Vector2(1.35f,3.8f):
                    kind==3?new Vector2(2.4f,2.4f):new Vector2(2.1f,2.1f);
            }
            // Preserve authored albedo and normal maps; fill only missing channels.
            var normal=material.HasProperty("_BumpMap")?material.GetTexture("_BumpMap"):null;
            if(normal==null){
                normal=EstateSurfaceNormalTexture(kind);
                if(normal!=null&&material.HasProperty("_BumpMap")){
                    material.EnableKeyword("_NORMALMAP");
                    material.SetTexture("_BumpMap",normal);
                    material.SetTextureScale("_BumpMap",material.mainTextureScale);
                    material.SetFloat("_BumpScale",kind==1?.18f:kind==2?.32f:kind==3?.10f:kind==4?.18f:.26f);
                }
            }
            if(!suppliedAlbedo){
                material.SetFloat("_Metallic",kind==1?.28f:kind==2?.07f:.015f);
                material.SetFloat("_Glossiness",kind==1?.30f:kind==2?.23f:kind==3?.12f:kind==4?.18f:.16f);
            }
        }

        private static void ApplyWalkSurfaceDensity(Renderer renderer,Material material,Vector3 scale)
        {
            if(renderer==null||material==null||!material.HasProperty("_MainTex")||material.mainTexture==null)return;
            // Two world metres per material repeat; the former single ~2x repeat
            // on a 30 m slab stretched every grain over a dozen metres.
            var tiling=new Vector2(Mathf.Clamp(scale.x*.5f,1f,32f),Mathf.Clamp(scale.z*.5f,1f,32f));
            var offset=material.mainTextureOffset;
            var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
            block.SetVector("_MainTex_ST",new Vector4(tiling.x,tiling.y,offset.x,offset.y));
            if(material.HasProperty("_BumpMap"))block.SetVector("_BumpMap_ST",new Vector4(tiling.x,tiling.y,offset.x,offset.y));
            renderer.SetPropertyBlock(block);
        }

        private Material EstateMaterial(Color color,int surfaceKind=-1)
        {
            if(!_adventureMaterials.TryGetValue(color,out var material)){
                var shader=Shader.Find("Standard");
                if(shader==null)return null;
                material=new Material(shader){color=color};
                _adventureMaterials[color]=material;
            }
            ApplyEstateMaterialDetail(material,color,surfaceKind);
            return material;
        }

        // Visual cells only. Collision, paths and investigation targets keep their lifetime
        // and identity. Coarse plant meshes are shared across cells, including the ranch.
        private sealed class EstateCell
        {
            public Bounds bounds;
            public Material material;
            public readonly List<CombineInstance> full=new List<CombineInstance>();
            public readonly List<CombineInstance> coarse=new List<CombineInstance>();
            public MeshFilter filter;
            public CombineInstance[] fullBatch,coarseBatch;
            public int level;
            public void Seal()
            {
                fullBatch=full.ToArray();coarseBatch=coarse.ToArray();
                full.Clear();full.TrimExcess();coarse.Clear();coarse.TrimExcess();
            }
        }
        private readonly Dictionary<(int x,int z,Material material,bool lod),EstateCell> _cellIndex=
            new Dictionary<(int,int,Material,bool),EstateCell>();
        private readonly List<EstateCell> _cells=new List<EstateCell>();
        private float _nextCellTick;
        private Vector3 _cellEye;
        private bool _refreshCells;

        private void EstateDetail(Material material,Matrix4x4 matrix,Mesh full,Mesh coarse=null)
        {
            Vector3 point=matrix.MultiplyPoint3x4(Vector3.zero);
            var key=(Mathf.FloorToInt(point.x/22),Mathf.FloorToInt(point.z/22),material,coarse!=null);
            if(!_cellIndex.TryGetValue(key,out var cell)){
                cell=new EstateCell{bounds=new Bounds(point,Vector3.zero),material=material};
                _cells.Add(cell);_cellIndex.Add(key,cell);
            }
            cell.bounds.Encapsulate(point);
            cell.full.Add(new CombineInstance{mesh=full,transform=matrix});
            if(coarse!=null)cell.coarse.Add(new CombineInstance{mesh=coarse,transform=matrix});
        }

        private void SetCellLevel(EstateCell cell,int level)
        {
            if(level==cell.level)return;
            if(cell.filter==null){
                var go=new GameObject("Osiedle / sektor detali");
                go.transform.SetParent(_adventureRoot.transform,false);
                cell.filter=go.AddComponent<MeshFilter>();
                var renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=cell.material;
                if(cell.fullBatch[0].mesh==_stringWire||cell.fullBatch[0].mesh==_stringBulb)
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var old=cell.filter.sharedMesh;
            Mesh next=null;
            if(level!=0){
                var pieces=level==2?cell.fullBatch:cell.coarseBatch;
                next=new Mesh{name="Ikara / detal "+level};
                next.CombineMeshes(pieces,true,true);
                next.UploadMeshData(true);
            }
            cell.filter.sharedMesh=next;
            cell.filter.gameObject.SetActive(level!=0);
            cell.level=level;
            if(old!=null)Destroy(old);
        }

        private void StreamEstateDetails(bool initial=false)
        {
            if(_cells.Count==0||_adventurePlayer==null||_adventureProgress.finaleStarted)return;
            Vector3 eye=_adventurePlayer.transform.localPosition;
            if(!initial&&!_refreshCells&&(Time.unscaledTime<_nextCellTick||(eye-_cellEye).sqrMagnitude<2.25f))return;
            _nextCellTick=Time.unscaledTime+.15f;
            _cellEye=eye;_refreshCells=false;
            int rank=ResolutionRank(_estateResolution);
            int budget=initial?int.MaxValue:2;
            foreach(var cell in _cells){
                if(cell.fullBatch==null)cell.Seal();
                int level=LoboAdventureRules.DetailLevel(cell.bounds.SqrDistance(eye),rank,cell.level,cell.coarseBatch.Length!=0);
                if(level==cell.level)continue;
                if(level!=0&&budget--<=0){_refreshCells=true;continue;}
                SetCellLevel(cell,level);
            }
        }

        private void ClearDetailCells()
        {
            foreach(var cell in _cells)
                if(cell.filter!=null&&cell.filter.sharedMesh!=null)Destroy(cell.filter.sharedMesh);
            if(_stringBulb!=null)Destroy(_stringBulb);
            if(_stringWire!=null)Destroy(_stringWire);
            _stringBulb=_stringWire=null;
            _cells.Clear();_cellIndex.Clear();_refreshCells=false;_nextCellTick=0;
        }

        private void SetupResidentLods()
        {
            foreach(var actor in _estateActors.Values){
                if(actor.root==null||actor.root.GetComponent<LODGroup>()!=null)continue;
                var all=new List<Renderer>();var body=new List<Renderer>();
                foreach(var renderer in actor.root.GetComponentsInChildren<Renderer>(true)){
                    if(!renderer.enabled||renderer is ParticleSystemRenderer||renderer is LineRenderer||
                       renderer.GetComponent<TextMesh>()!=null)continue;
                    all.Add(renderer);
                    // Preserve the skin, silhouette and all substantial props in the middle tier.
                    if(renderer is SkinnedMeshRenderer||renderer.bounds.size.sqrMagnitude>.16f)body.Add(renderer);
                }
                if(body.Count==0)continue;
                var group=actor.root.AddComponent<LODGroup>();
                group.localReferencePoint=Vector3.up*.90f;group.size=1.86f;
                group.SetLODs(new[]{new LOD(.086f,all.ToArray()),new LOD(.020f,body.ToArray())});
            }
        }

        private void FacadeBatch(string name,Mesh cube,List<Matrix4x4> transforms,Color color,bool emission=false,Material materialOverride=null)
        {
            _estateBatch.Clear();
            foreach(var matrix in transforms)_estateBatch.Add(new CombineInstance{mesh=cube,transform=matrix});
            if(_estateBatch.Count==0)return;
            var mesh=new Mesh{name=name};mesh.CombineMeshes(_estateBatch.ToArray(),true,true);mesh.UploadMeshData(true);
            _estateMeshes.Add(mesh);
            var go=new GameObject(name);go.transform.SetParent(_adventureRoot.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var material=materialOverride!=null?materialOverride:EstateMaterial(color);
            if(emission){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*.55f);}
            go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }

        // Street-scale geometry is grouped into a few meshes: no per-slab GameObjects,
        // no extra physics colliders, and no new materials per segment.
        private void BuildEstateGroundTreatment()
        {
            var temp=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var cube=temp.GetComponent<MeshFilter>().sharedMesh;
            temp.SetActive(false);Destroy(temp);

            var kerbs=new List<Matrix4x4>();
            var joints=new List<Matrix4x4>();
            var drainBeds=new List<Matrix4x4>();
            var drainBars=new List<Matrix4x4>();

            for(int side=-1;side<=1;side+=2)
            {
                // Both pedestrian routes get continuous, segmented stone edging.
                for(int edge=0;edge<2;edge++)
                {
                    float x=side*(edge==0?4.98f:7.02f);
                    for(int i=0;i<13;i++)
                    {
                        float z=-40.05f+i*1.47f;
                        kerbs.Add(Matrix4x4.TRS(new Vector3(x,.135f,z),Quaternion.identity,new Vector3(.16f,.19f,1.42f)));
                    }
                }

                // Recessed joints divide the broad concrete strips into believable slabs.
                for(int i=0;i<13;i++)
                {
                    float z=-40.35f+i*1.52f;
                    joints.Add(Matrix4x4.TRS(new Vector3(side*6f,.084f,z),Quaternion.identity,new Vector3(1.91f,.006f,.018f)));
                }
                foreach(float offset in new[]{-.65f,.65f})
                    joints.Add(Matrix4x4.TRS(new Vector3(side*6f+offset,.084f,-31f),Quaternion.identity,new Vector3(.018f,.006f,19.45f)));
            }

            // Two recessed storm-water grates sit in the asphalt gutter, not in the
            // walkable centerline. Their bars are batched separately for clear reading.
            foreach(var drain in new[]{new Vector3(-4.64f,.014f,-34.2f),new Vector3(4.64f,.014f,-27.8f)})
            {
                drainBeds.Add(Matrix4x4.TRS(drain,Quaternion.identity,new Vector3(.34f,.025f,.72f)));
                for(int i=0;i<7;i++)
                    drainBars.Add(Matrix4x4.TRS(drain+new Vector3(0,.019f,-.27f+i*.09f),Quaternion.identity,new Vector3(.27f,.018f,.025f)));
            }

            FacadeBatch("Osiedle / segmentowane krawężniki",cube,kerbs,new Color(.43f,.44f,.42f));
            FacadeBatch("Osiedle / dylatacje płyt chodnikowych",cube,joints,new Color(.235f,.245f,.235f));
            FacadeBatch("Osiedle / wpusty deszczowe",cube,drainBeds,new Color(.105f,.125f,.13f));
            FacadeBatch("Osiedle / kratki odpływowe",cube,drainBars,new Color(.34f,.37f,.37f));
        }

        private void BuildTallEstateFacades(Color plaster,Color glass,Color warm,Color concrete)
        {
            var temp=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var cube=temp.GetComponent<MeshFilter>().sharedMesh;
            temp.SetActive(false);Destroy(temp);
            var darkWindows=new List<CombineInstance>();var litWindows=new List<CombineInstance>();
            int windowTile=Mathf.Clamp(AdventureTextureSize(128),64,256);
            const int windowPad=4;
            // Each clone has the same 24 vertices but samples a different
            // quadrant of the padded atlas. All flats still batch in two draws.
            var windowMeshes=new Mesh[4];
            for(int variant=0;variant<windowMeshes.Length;variant++){
                var mesh=Instantiate(cube);mesh.name="LOBO / wariant okna "+variant;
                var uv=mesh.uv;float size=windowTile*2f;
                var origin=new Vector2((variant%2)*windowTile+windowPad+.5f,(variant/2)*windowTile+windowPad+.5f);
                for(int i=0;i<uv.Length;i++)uv[i]=(origin+uv[i]*(windowTile-2*windowPad-1))/size;
                mesh.uv=uv;windowMeshes[variant]=mesh;_estateMeshes.Add(mesh);
            }
            var frames=new List<Matrix4x4>();var balconies=new List<Matrix4x4>();
            var dividers=new List<Matrix4x4>();
            // Balcony everyday-life details are combined by shared material,
            // NOT hundreds of independent renderers or physics objects.
            var planters=new List<Matrix4x4>();var leaves=new List<Matrix4x4>();
            var laundryLight=new List<Matrix4x4>();var laundryColor=new List<Matrix4x4>();
            // A real 10-storey residential scale (~28 m), not ten low LOD floors drawn independently.
            const float floorHeight=2.8f,height=28f;
            for(int side=-1;side<=1;side+=2)
            {
                _adventureCreateBlock("Wielka płyta / 10 pięter",new Vector3(side*10.4f,height/2,-31.7f),new Vector3(3.0f,height,19.5f),plaster);
                for(int row=0;row<10;row++)
                {
                    float floorY=row*floorHeight;
                    dividers.Add(Matrix4x4.TRS(new Vector3(side*8.86f,floorY+.10f,-31.7f),Quaternion.identity,new Vector3(.10f,.12f,19.4f)));
                    for(int bay=0;bay<6;bay++)
                    {
                        float z=-39+bay*2.9f,y=floorY+1.57f;
                        var m=Matrix4x4.TRS(new Vector3(side*8.84f,y,z),Quaternion.identity,new Vector3(.07f,1.42f,1.78f));
                        int variant=(row*11+bay*5+(side+1))&3;
                        var window=new CombineInstance{mesh=windowMeshes[variant],transform=m};
                        if((row*7+bay*3+side)%5==0)litWindows.Add(window);else darkWindows.Add(window);
                        if(bay==0||bay==5){
                            float drainZ=z+(bay==0?-1.24f:1.24f);
                            frames.Add(Matrix4x4.TRS(new Vector3(side*8.70f,floorY+1.4f,drainZ),Quaternion.identity,new Vector3(.13f,2.8f,.13f)));
                            frames.Add(Matrix4x4.TRS(new Vector3(side*8.70f,floorY+.52f,drainZ),Quaternion.identity,new Vector3(.18f,.062f,.18f)));
                        }
                        frames.Add(Matrix4x4.TRS(new Vector3(side*8.78f,y,z),Quaternion.identity,new Vector3(.10f,1.44f,.055f)));
                        frames.Add(Matrix4x4.TRS(new Vector3(side*8.72f,y+.72f,z),Quaternion.identity,new Vector3(.12f,.09f,1.88f)));
                        frames.Add(Matrix4x4.TRS(new Vector3(side*8.72f,y-.72f,z),Quaternion.identity,new Vector3(.12f,.09f,1.88f)));
                        if(row>0 && bay%2==0)
                        {
                            balconies.Add(Matrix4x4.TRS(new Vector3(side*8.20f,floorY+.82f,z),Quaternion.identity,new Vector3(1.25f,.18f,2.0f)));
                            frames.Add(Matrix4x4.TRS(new Vector3(side*7.61f,floorY+1.30f,z),Quaternion.identity,new Vector3(.075f,.10f,2.0f)));
                            for(int rail=-2;rail<=2;rail++)frames.Add(Matrix4x4.TRS(new Vector3(side*7.61f,floorY+1.08f,z+rail*.40f),Quaternion.identity,new Vector3(.06f,.54f,.06f)));
                            if(row<6&&(row+bay+side)%3==0){
                                planters.Add(Matrix4x4.TRS(new Vector3(side*7.73f,floorY+1.39f,z-.48f),Quaternion.identity,new Vector3(.24f,.21f,.54f)));
                                leaves.Add(Matrix4x4.TRS(new Vector3(side*7.73f,floorY+1.57f,z-.48f),Quaternion.Euler(0,15,0),new Vector3(.30f,.22f,.54f)));
                            }
                            // Even bays and an odd side previously made this condition unreachable.
                            if(row<6&&(row*3+bay/2+(side>0?1:0))%4==0){
                                var mLaundry=Matrix4x4.TRS(new Vector3(side*7.54f,floorY+1.03f,z+.44f),Quaternion.Euler((bay-2)*1.5f,0,side*3f),new Vector3(.034f,.64f,.59f));
                                // Fold the cloth over the top of the rail, with a shorter inside flap.
                                var cloth=row%2==0?laundryLight:laundryColor;
                                cloth.Add(Matrix4x4.TRS(new Vector3(side*7.62f,floorY+1.365f,z+.44f),Quaternion.identity,new Vector3(.17f,.035f,.59f)));
                                cloth.Add(Matrix4x4.TRS(new Vector3(side*7.69f,floorY+1.23f,z+.44f),Quaternion.identity,new Vector3(.032f,.26f,.59f)));
                                cloth.Add(mLaundry);
                            }
                        }
                    }
                }
                // Visible human-sized front entrance and plaque, not walk-through into invisible interior.
                _adventureCreateBlock("Klatka / drzwi",new Vector3(side*8.80f,1.12f,-38.1f),new Vector3(.15f,2.24f,1.35f),new Color(.14f,.22f,.24f),false);
            }
            // Dedicated textured facade materials; preserve the batch draw call count.
            Material WinMaterial(bool lit){
                var tex=CreateAdventureTexture(LoboTextures.CreateResidentialWindowAtlas(windowTile,lit));
                tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=4;
                var mat=new Material(Shader.Find("Standard")){name=lit?"LOBO okno z firaną":"LOBO okno z odbiciem",mainTexture=tex,color=Color.white};
                mat.SetFloat("_Metallic",lit?0f:.10f);mat.SetFloat("_Glossiness",lit?.14f:.40f);
                if(lit){mat.EnableKeyword("_EMISSION");mat.SetTexture("_EmissionMap",tex);mat.SetColor("_EmissionColor",new Color(.72f,.60f,.44f));}
                _adventureMaterials[lit?new Color(.75f,.49f,.20f,.93f):new Color(.16f,.27f,.32f,.93f)]=mat;return mat;
            }
            void WindowBatch(string name,List<CombineInstance> windows,Material mat){
                if(windows.Count==0)return;
                var mesh=new Mesh{name=name};mesh.CombineMeshes(windows.ToArray(),true,true);mesh.UploadMeshData(true);
                _estateMeshes.Add(mesh);
                var go=new GameObject(name);go.transform.SetParent(_adventureRoot.transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var glassRenderer=go.AddComponent<MeshRenderer>();
                glassRenderer.sharedMaterial=mat;
                glassRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            WindowBatch("Osiedle / grupowane zimne okna",darkWindows,WinMaterial(false));
            WindowBatch("Osiedle / światło mieszkań",litWindows,WinMaterial(true));
            FacadeBatch("Osiedle / grupowane ramy i poręcze",cube,frames,new Color(.19f,.22f,.23f));
            FacadeBatch("Osiedle / grupowane balkony",cube,balconies,concrete);
            FacadeBatch("Osiedle / pasy kondygnacji",cube,dividers,new Color(.34f,.34f,.32f));
            FacadeBatch("Osiedle / balkonowe doniczki",cube,planters,new Color(.48f,.23f,.13f));
            FacadeBatch("Osiedle / zieleń na balkonie",cube,leaves,new Color(.23f,.37f,.19f));
            FacadeBatch("Osiedle / suszone prześcieradła",cube,laundryLight,new Color(.76f,.76f,.70f));
            FacadeBatch("Osiedle / ręczniki na poręczach",cube,laundryColor,new Color(.31f,.43f,.58f));
        }

        private GameObject EstatePipe(Transform parent,string name,Vector3 a,Vector3 b,float radius,Color color,bool solid=false)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=(a+b)*.5f;go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            go.transform.localScale=new Vector3(radius*2,(b-a).magnitude*.5f,radius*2);
            go.GetComponent<Renderer>().sharedMaterial=EstateMaterial(color,1);
            var collider=go.GetComponent<Collider>();if(collider!=null)collider.enabled=solid;
            return go;
        }

        private void BuildEstatePlayground()
        {
            Color paint=new Color(.30f,.44f,.30f),metal=new Color(.24f,.27f,.29f),wood=new Color(.47f,.31f,.16f);
            // Real-scale A-frame and moving seat; optional investigation hotspot by the swing.
            var swing=new GameObject("Plac zabaw / huśtawka");swing.transform.SetParent(_adventureRoot.transform,false);swing.transform.localPosition=new Vector3(3.8f,0,-35.3f);
            for(int side=-1;side<=1;side+=2)
            {
                EstatePipe(swing.transform,"Huśtawka / noga",new Vector3(side*1.35f,0,-.8f),new Vector3(side*1.35f,2.3f,0),.055f,paint,solid:true);
                EstatePipe(swing.transform,"Huśtawka / noga",new Vector3(side*1.35f,0,.8f),new Vector3(side*1.35f,2.3f,0),.055f,paint,solid:true);
            }
            EstatePipe(swing.transform,"Huśtawka / belka",new Vector3(-1.43f,2.3f,0),new Vector3(1.43f,2.3f,0),.065f,paint);
            _estateSwing=new GameObject("Huśtawka / zawiesie").transform;_estateSwing.SetParent(swing.transform,false);_estateSwing.localPosition=new Vector3(0,2.3f,0);
            for(int side=-1;side<=1;side+=2)EstatePipe(_estateSwing,"Huśtawka / łańcuch",new Vector3(side*.27f,0,0),new Vector3(side*.27f,-1.85f,0),.018f,metal);
            var seat=GameObject.CreatePrimitive(PrimitiveType.Cube);seat.name="Huśtawka / siedzisko";seat.transform.SetParent(_estateSwing,false);
            seat.transform.localPosition=new Vector3(0,-1.85f,0);seat.transform.localScale=new Vector3(.62f,.09f,.34f);seat.GetComponent<Renderer>().sharedMaterial=EstateMaterial(wood,2);
            seat.GetComponent<Collider>().enabled=true;
            // Small readable, physically approachable observation marker beside the playground.
            var yardClock=AdventureTarget("Zegar przy placu","estate-clock","Zegar przy placu zabaw. Porównaj z zegarem monitoringu.",
                new Vector3(1.8f,1.07f,-34.9f),new Vector3(.56f,.56f,.28f),new Color(.78f,.69f,.48f));
            if(YardProp("YardClock",_adventureRoot.transform,new Vector3(1.8f,0,-34.9f))!=null){
                yardClock.GetComponent<Renderer>().enabled=false;
                _adventureCreateBlock("Zegar / tabliczka",new Vector3(1.8f,.59f,-34.9f),
                    new Vector3(.46f,.165f,.145f),new Color(.06f,.11f,.13f),false);
                EstateSign("19:10",new Vector3(1.8f,.59f,-34.982f),.079f);
                EstateSign("19:10",new Vector3(1.8f,.59f,-34.818f),.079f,180);
            }else EstateSign("19:10",new Vector3(1.8f,1.07f,-35.05f),.08f);
            // Familiar Polish clothes-beating frame, now a physical landmark for Kluska's scent clue.
            var rack=new GameObject("Osiedle / trzepak");rack.transform.SetParent(_adventureRoot.transform,false);rack.transform.localPosition=new Vector3(-6.3f,0,-22.5f);
            for(int side=-1;side<=1;side+=2)EstatePipe(rack.transform,"Trzepak / słup",new Vector3(side*1.1f,0,0),new Vector3(side*1.1f,2.2f,0),.045f,metal,solid:true);
            EstatePipe(rack.transform,"Trzepak / górna poprzeczka",new Vector3(-1.1f,2.15f,0),new Vector3(1.1f,2.15f,0),.045f,paint);
            EstatePipe(rack.transform,"Trzepak / dolna poprzeczka",new Vector3(-1.1f,1.10f,0),new Vector3(1.1f,1.10f,0),.038f,paint,solid:true);
            void Place(string asset,Vector3 pos,float scale,float yaw)
            {
                GameObject go;
                if(asset=="ParkBench")go=StreetBench("Osiedle / ławka");
                else{
                    var prefab=LoadAdventureCharacter(asset);if(prefab==null)return;
                    go=SpawnAdventureModel(prefab,_adventureRoot.transform,asset,scale);
                }
                go.transform.localPosition=pos;go.transform.localRotation=Quaternion.Euler(0,yaw,0);AddModeledObstacle(go);
            }
            Place("ParkBench",new Vector3(5.8f,.08f,-34.0f),.85f,-90);
            Place("ParkBench",new Vector3(-6.3f,.08f,-30.65f),.85f,90);
            Place("TrashBin",new Vector3(7.2f,0,-24.3f),.85f,0);
            Place("TrashBin",new Vector3(-7.3f,0,-36.0f),.9f,0);
        }

        private GameObject _parishShelf,_parishKey,_parishDoor;
        private float _warnAt;
        private GameObject _parishPad;
        private Transform _scaleNeedle;
        private Renderer _scaleLamp;
        private Material _scaleAmber,_scaleGreen;
        private bool _scaleLit;
        private bool DogOnPad()=>_parishPad!=null&&_adventureKluska!=null&&
            (_adventureKluska.transform.position-_parishPad.transform.position).sqrMagnitude<1.46f;
        private static readonly Vector3 KeyNiche=new Vector3(-10,.1f,-140);
        private void BuildParish(){
            Color brick=new Color(.42f,.22f,.17f),stone=new Color(.38f,.4f,.42f),iron=new Color(.12f,.18f,.21f),
                pine=new Color(.37f,.22f,.11f),honey=new Color(1,.65f,.2f),glass=new Color(.18f,.48f,.57f);
            GameObject Wall(string label,float x,float y,float z,float w,float h,float d,Color c)
            {
                var obj=_adventureCreateBlock(label,new Vector3(x,y,z),new Vector3(w,h,d),c);
                if(c==brick){
                    var uv=new MaterialPropertyBlock();
                    uv.SetVector("_MainTex_ST",new Vector4(Mathf.Max(w,d)*.72f,h*1.1f,0,0));
                    obj.GetComponent<Renderer>().SetPropertyBlock(uv);
                }
                return obj;
            }
            var ground=Wall("Plac św. Judy",0,-.2f,-139.25f,38,.4f,53.5f,new Color(.20f,.30f,.19f));
            var cube=ground.GetComponent<MeshFilter>().sharedMesh;
            var details=new Dictionary<Color,List<Matrix4x4>>();
            void Part(Color c,float x,float y,float z,float w,float h,float d,float tilt=0){
                if(!details.TryGetValue(c,out var list))details[c]=list=new List<Matrix4x4>();
                list.Add(Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,0,tilt),new Vector3(w,h,d)));
            }
            GameObject Clue(string id,string label,float x,float y,float z,float w,float h,float d,Color c){
                var obj=AdventureTarget(label,"estate-par-"+id,label,new Vector3(x,y,z),new Vector3(w,h,d),c);
                _adventureClueTargets.Add(obj.GetComponent<LoboAdventureInteractable>());
                return obj;
            }
            foreach(int s in new[]{-1,1}){
                if(s<0)Wall("Mur parafialny",s*18.7f,1,-139,.5f,2,54,brick);
                else{
                    Wall("Mur parafialny",18.7f,1,-134.7f,.5f,2,45.4f,brick);
                    Wall("Mur parafialny",18.7f,1,-163.3f,.5f,2,5.4f,brick);
                }
                for(int i=0;i<5;i++){
                    // Leave a clear camera approach to the coven at (-14.65, -144.65).
                    // Rearranged trees remain on the western wall rather than over the clue space.
                    if(s<0&&i==2){ParkTree(new Vector3(-17.4f,0,-133.2f),.88f);continue;}
                    if(s<0&&i==3){ParkTree(new Vector3(-17.3f,0,-152.4f),.92f);continue;}
                    if(s>0&&i==4){ParkTree(new Vector3(17.2f,0,-163.2f),.84f);continue;}
                    ParkTree(new Vector3(s*16,0,-118-10*i),.86f+i*.05f);
                }
            }
            Wall("Mur za zakrystią",0,1,-165.8f,38,2,.4f,brick);
            Part(stone,0,.008f,-139,4,.015f,53);
            foreach(float z in new[]{-116,-130,-146})Part(stone,0,.016f,z,28,.02f,3);
            EstateSign("SKLEP   •   KOŚCIÓŁ   •   7C",new Vector3(9.8f,1.52f,-112.14f),.12f,180);
            void Room(string name,float x,float z,float width,float depth,float height,Color c){
                float front=z+depth/2;
                foreach(int s in new[]{-1,1}){
                    Wall(name,x+s*width/2,height/2,z,.24f,height,depth,c);
                    Wall(name,x+s*(width+2.8f)/4,height/2,front,(width-2.8f)/2,height,.24f,c);
                }
                Wall(name,x,height/2,z-depth/2,width,height,.24f,c);
                Wall(name,x,height-.36f,front,2.85f,.72f,.24f,c);
                Part(stone,x,.016f,z,width,.03f,depth);
                Part(iron,x,height+.06f,z,width+.5f,.15f,depth+.5f);
                EstateSign(name,new Vector3(x,height-.35f,front+.16f),.115f,180);
                AddAdventureLight(new Vector3(x,2.7f,z),new Color(1,.72f,.48f),1.35f,9);
            }
            Room("SPOŻYWCZY • U IRENY",-9,-122,10,8,3.8f,stone);
            for(int i=0;i<4;i++){
                Part(pine,-13, .45f+i*.45f,-122,1,.08f,6);
                for(int j=0;j<14;j++)Part((j+i)%2==0?glass:brick,-12.8f,.64f+i*.45f,-119.4f-j*.4f,.26f,.33f,.28f);
            }
            // Batch lids and paper bands with the existing shop geometry.
            for(int shelf=0;shelf<4;shelf++)for(int j=0;j<14;j++){
                float y=.64f+shelf*.45f,z=-119.4f-j*.4f;
                Part(honey,-12.8f,y+.17f,z,.275f,.035f,.29f);
                Part(stone,-12.66f,y,z,.022f,.11f,.195f);
            }
            if(_adventureProgress.jarStage==0){
                var jar=AdventureTarget("Słoik ciszy nocnej","estate-silence","Zabierz ciszę",new Vector3(-8.04f,1.08f,-122.86f),new Vector3(.26f,.18f,.26f),glass,PrimitiveType.Cylinder);
                ParkPart(jar.transform,"Wieczko",Vector3.up,new Vector3(1.06f,.12f,1.06f),honey,PrimitiveType.Cylinder);
                ParkPart(jar.transform,"Etykieta",Vector3.zero,new Vector3(1.02f,.39f,1.02f),new Color(.97f,.88f,.65f),PrimitiveType.Cylinder);
            }
            Wall("Regał przetworów",-13,.22f,-122,1,.44f,6,pine);
            Wall("Lada",-7,.45f,-123,3,.9f,1,pine);
            Clue("till","Rolka kasy • ostatni klient",-7,1.09f,-122.55f,.65f,.38f,.52f,iron);
            Part(honey,-7,1.22f,-122.26f,.45f,.095f,.03f);
            var paper=new Color(.91f,.85f,.68f);
            Part(paper,-7,1.29f,-122.37f,.19f,.018f,.21f);
            Part(paper,-7,1.41f,-122.46f,.19f,.25f,.015f);
            for(int j=0;j<4;j++)Part(iron,-7,1.35f+j*.045f,-122.448f,.14f,.011f,.006f);
            for(int r=0;r<2;r++)for(int col=0;col<5;col++)
                Part(col==4?brick:paper,-7.2f+.1f*col,1.01f+r*.079f,-122.26f,.069f,.041f,.029f);
            for(int j=0;j<3;j++){
                Part(pine,-8,.42f+j*.19f,-122.49f,.65f,.14f,.06f);
                Part(pine,-6,.42f+j*.19f,-122.49f,.65f,.14f,.06f);
            }
            Part(iron,-7,.89f,-122.49f,3.04f,.04f,.04f);
            Part(paper,-9,2.4f,-125.84f,4.6f,.68f,.046f);
            Part(iron,-9,2.4f,-125.80f,4.52f,.61f,.043f);
            EstateSign("ZWROTÓW NIE PRZYJMUJEMY. NAWET CZASU.",new Vector3(-9,2.4f,-125.75f),.108f,180);
            Room("ŚW. JUDA • PATRON SPRAW BEZNADZIEJNYCH",8,-138,11,14,5,brick);
            foreach(int s in new[]{-1,1}){
                Part(iron,8+s*2.9f,6.42f,-138,6.65f,.29f,14.7f,-s*26);
                for(int i=0;i<4;i++){
                    Wall("Ławka",8+s*3,.32f,-134-i*2,2.6f,.63f,.55f,pine);
                    Part(pine,8+s*3,.76f,-133.75f-i*2,2.6f,.45f,.08f);
                    Part(i%2==0?honey:glass,8+s*5.36f,2.8f,-134-i*2,.05f,2.7f,.73f);
                }
                float wx=8+s*3;
                Part(iron,wx,2.8f,-130.84f,1.36f,3.35f,.08f);
                for(int row=0;row<7;row++)for(int col=-1;col<=1;col++)
                    Part((row==4||col==0&&row>=1)?honey:glass,wx+col*.39f,1.52f+row*.43f,-130.78f,.34f,.38f,.05f);
                Part(stone,wx,1.15f,-130.72f,1.64f,.14f,.4f);
                for(int k=0;k<4;k++){
                    Part(iron,8+s*5.31f,2.8f,-134-k*2,.05f,2.72f,.052f);
                    Part(iron,8+s*5.31f,3.21f,-134-k*2,.05f,.065f,.74f);
                }
            }
            Part(brick,8,6,-131,2.7f,4.2f,2.5f);
            Part(honey,8,8.85f,-131,.12f,2,.14f);Part(honey,8,9.1f,-131,1.12f,.13f,.14f);
            Part(honey,8,3,-144.8f,.12f,2.6f,.08f);Part(honey,8,3.42f,-144.8f,1.25f,.12f,.08f);
            Wall("Pulpit",8,.5f,-143,.8f,1,.64f,pine);
            Clue("book","Księga dyżurów",8,1.07f,-142.78f,.8f,.14f,.57f,honey);
            foreach(int s in new[]{-1,1}){
                Part(paper,8+s*.192f,1.15f,-142.78f,.36f,.023f,.52f,-s*3);
                for(int line=0;line<6;line++)Part(iron,8+s*.18f,1.166f,-142.98f+line*.069f,.25f,.008f,.009f,-s*3);
                Part(stone,8+s*2,1.75f,-144.72f,.42f,3.5f,.38f);
                Part(pine,8+s*2,3.55f,-144.67f,.66f,.15f,.48f);
                for(int j=0;j<3;j++){
                    float cx=8+s*(1.08f+j*.22f);
                    Part(pine,cx,.6f,-144.2f,.17f,1.2f,.17f);
                    Part(paper,cx,1.3f,-144.2f,.09f,.23f,.09f);
                    Part(honey,cx,1.47f,-144.2f,.055f,.104f,.047f);
                }
            }
            Part(brick,8,1.17f,-142.72f,.032f,.012f,.63f);
            Part(pine,8,3.75f,-144.7f,4.88f,.22f,.48f);
            for(int row=0;row<3;row++)foreach(int s in new[]{-1,1}){
                float x=-10+s*3,z=-133-row*4;
                Wall("Nagrobek",x,.24f,z,1.65f,.48f,2.5f,stone);
                Part(iron,x,.76f,z-1,1.42f,1.1f,.25f);
                Part(honey,x,.93f,z-.86f,.07f,.45f,.025f);Part(honey,x,1,z-.86f,.28f,.06f,.025f);
                Part(honey,x+.5f,.59f,z+.75f,.15f,.22f,.15f);
            }
            EstateSign("CMENTARZ  •  CISZA, TU SIĘ NIE PRZEDAWNIA",new Vector3(-10,2.25f,-131),.11f,0,true);
            foreach(int s in new[]{-1,1}){
                Wall("Furtka",-10+s*2,1.2f,-131,.23f,2.4f,.23f,iron);
                Wall("Krypta",-10+s*1.35f,.86f,-140,.25f,1.72f,4,stone);
            }
            Wall("Krypta",-10,.86f,-142,2.7f,1.72f,.25f,stone);
            Wall("Krypta",-10,1.78f,-140,3,.18f,4.3f,stone);
            Clue("grate","Krypta • szczelina dla Kluski",-10,1.23f,-138,2.65f,1,.18f,iron);
            for(int i=0;i<8;i++)Part(stone,-11.1f+i*.31f,1.22f,-137.89f,.045f,.95f,.045f);
            _parishKey=Clue("key","Klucz z mosiądzu",KeyNiche.x,KeyNiche.y,KeyNiche.z,.22f,.08f,.095f,honey);
            _parishKey.GetComponent<Collider>().isTrigger=true;
            _parishKey.SetActive((_adventureProgress.parishEvidence&LoboAdventureRules.BrassKey)==0);
            Room("KLATKA 7C • PIWNICE",-9,-156,12,16,4,stone);
            for(int i=0;i<7;i++){
                float h=.16f*(i+1);
                Wall("Schody na półpiętro",-13,h/2,-150-i*.49f,2.4f,h,.49f,pine);
            }
            Wall("Półpiętro",-13,.56f,-154.1f,2.4f,1.12f,1.86f,pine);
            Clue("notice","Ogłoszenie zarządcy",-14.8f,2.24f,-154,.09f,.76f,.58f,honey);
            for(int i=0;i<6;i++)Part(iron,-4.75f+i*.39f,1.42f,-148.16f,.34f,.48f,.1f);
            var mailbox=AdventureTarget("Zwroty • klatka 7C","estate-return-silence","Oddaj ciszę",new Vector3(-5.4f,1.3f,-148.31f),new Vector3(.58f,.68f,.36f),brick);
            ParkPart(mailbox.transform,"Wrzut",new Vector3(0,.27f,-.51f),new Vector3(.76f,.087f,.08f),iron);
            ParkPart(mailbox.transform,"Zamek",new Vector3(.29f,-.25f,-.54f),new Vector3(.12f,.10f,.12f),honey,PrimitiveType.Sphere);
            _parishPad=AdventureTarget("Waga serwisowa","estate-par-pad","Waga serwisowa",new Vector3(-6.5f,.031f,-153),
                new Vector3(2.42f,.058f,2.42f),iron);
            _adventureClueTargets.Add(_parishPad.GetComponent<LoboAdventureInteractable>());
            // Analogue dial at the back edge. Fixed parts join the existing facade batches.
            Part(iron,-6.5f,.51f,-154.3f,.095f,1.02f,.095f);
            Part(iron,-6.5f,1.12f,-154.3f,.9f,.46f,.14f);
            Part(new Color(.83f,.79f,.65f),-6.5f,1.12f,-154.215f,.79f,.35f,.036f);
            var centre=new Vector3(-6.5f,.99f,-154.18f);
            for(int i=-4;i<=4;i++){
                var tick=centre+Quaternion.Euler(0,0,i*12)*Vector3.up*.252f;
                Part(iron,tick.x,tick.y,tick.z,.015f,i%2==0?.064f:.035f,.018f,i*12);
            }
            _scaleNeedle=new GameObject("Waga / wskazówka").transform;
            _scaleNeedle.SetParent(_adventureRoot.transform,false);_scaleNeedle.localPosition=centre+Vector3.forward*.02f;
            _scaleNeedle.localRotation=Quaternion.Euler(0,0,48);
            ParkPart(_scaleNeedle,"Igła",Vector3.up*.113f,new Vector3(.024f,.226f,.017f),brick);
            _scaleLamp=ParkPart(_adventureRoot.transform,"Waga / gotowość",new Vector3(-6.5f,1.385f,-154.3f),
                new Vector3(.15f,.105f,.12f),honey,PrimitiveType.Sphere).GetComponent<Renderer>();
            _scaleAmber=GraphicsEmissive("waga / wolna",honey);
            _scaleGreen=GraphicsEmissive("waga / nacisk",new Color(.12f,.88f,.58f));
            _scaleLamp.sharedMaterial=_scaleAmber;_scaleLit=false;
            foreach(int s in new[]{-1,1}){
                Part(honey,-6.5f+s*1.14f,.069f,-153,.055f,.012f,2.35f);
                Part(honey,-6.5f,.069f,-153+s*1.14f,2.35f,.012f,.055f);
            }
            EstateSign("WAGA  /  4 ŁAPY",new Vector3(-5.3f,1.9f,-156.79f),.103f,180);
            _parishDoor=Clue("door","Drzwi klatki 7C",-9,1.42f,-148,2.78f,2.84f,.18f,pine);
            _parishDoor.SetActive(!_adventureProgress.parishDoor);
            foreach(int s in new[]{-1,1})Wall("Przepierzenie",-9+s*3.75f,1.95f,-157,4.5f,3.9f,.26f,brick);
            _parishShelf=Wall("Przesuwany regał",_adventureProgress.parishOpen?-5.9f:-9,1.55f,-157,3,3.1f,.52f,pine);
            Clue("lock","Zamek • czas oczekiwania",-11.1f,1.26f,-156.75f,.44f,.56f,.2f,iron);
            Clue("file","Szafka • kopia protokołu",-9,.92f,-162.6f,1.54f,1.84f,.74f,iron);
            Part(honey,-9,1.26f,-162.21f,.54f,.18f,.05f);
            AddAdventureLight(new Vector3(-9,2.55f,-161),glass,1.35f,7);
            // The same nearest-light budget as the estate. No new shadow maps.
            foreach(var post in new[]{new Vector3(3,0,-116),new Vector3(-3,0,-129),new Vector3(-8,0,-136),
                new Vector3(3,0,-146),new Vector3(-6,0,-146),new Vector3(11,0,-160)}){
                float x=post.x,z=post.z;
                Part(iron,x,1.71f,z,.09f,3.42f,.09f);
                Part(iron,x,.32f,z,.23f,.64f,.23f);
                Part(iron,x,3.46f,z,.74f,.1f,.54f);
                AddLampGlowCone(_adventureRoot.transform,post+Vector3.up*3.35f,3.4f,3.2f,new Color(1,.73f,.39f));
            }
            Part(iron,-10,1.9f,-140,3.25f,.11f,4.45f);
            Part(stone,-10,2.04f,-140,2.94f,.18f,4.15f);
            Part(iron,-10,2.22f,-140,2.52f,.18f,3.75f);
            foreach(int s in new[]{-1,1}){
                Part(stone,-10+s*1.35f,.2f,-137.95f,.48f,.4f,.42f);
                Part(iron,-10+s*1.35f,1.62f,-137.95f,.44f,.14f,.38f);
                Part(honey,-10+s*1.35f,1.43f,-137.79f,.13f,.19f,.14f);
                Part(iron,-9+s*1.55f,1.6f,-147.82f,.16f,3.2f,.15f);
            }
            Part(iron,-10,1.36f,-137.84f,1.45f,.34f,.04f);
            EstateSign("PAMIĘCI CZASU",new Vector3(-10,1.36f,-137.78f),.055f,180);
            foreach(var pair in details)FacadeBatch("Parafia / detal",cube,pair.Value,pair.Key,pair.Key==honey);
        }
        private bool NearKeyGrate(){
            return _adventurePlayer.transform.localPosition.z>-138&&Vector3.Distance(_adventurePlayer.transform.localPosition,KeyNiche)<4.9f;
        }
        private void AskForKey(){
            if(_adventureProgress.dogFetch||_adventureProgress.dogCarrying){
                SetAdventureStatus(LoboAdventureRules.DogActivity(_adventureProgress));return;
            }
            if(!LoboAdventureRules.FetchKey(_adventureProgress,NearKeyGrate())){
                SetAdventureStatus((_adventureProgress.parishEvidence&4)!=0?"Klucz 7C jest w torbie.":"Podejdź do kraty między grobami i zawołaj Kluskę.");return;
            }
            SetAdventureStatus("Kluska, pod kratą! Zostaw jej miejsce na powrót.");
        }
        private void TickParish(){
            var p=_adventureProgress;
            if(_parishShelf==null||p.finaleStarted)return;
            if(_parishPad!=null){
                bool pressed=DogOnPad();
                if(_scaleLit!=pressed){
                    _scaleLit=pressed;
                    _parishPad.transform.localPosition=new Vector3(-6.5f,pressed?.013f:.031f,-153);
                    _scaleLamp.sharedMaterial=pressed?_scaleGreen:_scaleAmber;
                }
                var angle=Quaternion.Euler(0,0,pressed?-48:48);
                if(_scaleNeedle.localRotation!=angle)
                    _scaleNeedle.localRotation=Quaternion.RotateTowards(_scaleNeedle.localRotation,angle,Time.deltaTime*320);
            }
            if(p.parishOpen&&_parishShelf.transform.localPosition.x< -5.9f){
                var t=_parishShelf.transform;
                t.localPosition=Vector3.MoveTowards(t.localPosition,new Vector3(-5.9f,1.55f,-157),Time.deltaTime*2);
            }
            if(_adventureRadioOpen||_adventureKluska==null)return;
            var dog=_adventureKluska.transform;
            if(p.dogToPad){
                var pos=dog.position;
                if(LoboAdventureRules.HoldPad(p,(pos-_parishPad.transform.position).sqrMagnitude<.81f,pos.x,pos.y,pos.z)){
                    _kluskaMotion?.OneShot("wag-tail",.7f);
                    ClearPawTrail();UpdateAdventureHud();SaveAdventureProgress();
                    SetAdventureStatus("Cztery łapy na etacie. Kluska trzyma wagę. Sprawdź zamek po lewej.");
                }
            }
            if(p.dogFetch||p.dogCarrying){
                if(LoboAdventureRules.MoveKey(p,Vector3.Distance(dog.localPosition,KeyNiche)<1.02f,
                    Vector3.Distance(dog.position,_adventurePlayer.transform.position)<1.55f&&dog.localPosition.z>-137.95f)){
                    _kluskaMotion?.OneShot(p.dogCarrying?"eat":"wag-tail",1);
                    _parishKey.SetActive(p.dogCarrying);
                    SetAdventureStatus(p.dogCarrying?"Ma go! Poczekaj przed kratą.":"Klucz 7C • na breloku „Czas oczekiwania w minutach”.");
                    UpdateAdventureHud();SaveAdventureProgress();
                }
                if(p.dogCarrying)_parishKey.transform.position=dog.position+dog.forward*.43f+Vector3.up*.29f;
            }
            if(p.dogWarn&&Time.unscaledTime>=_warnAt&&Vector3.Distance(_adventurePlayer.transform.position,dog.position)<6){
                bool grate=(p.parishEvidence&4)==0&&Vector3.Distance(dog.localPosition,KeyNiche)<5;
                bool shelf=!p.parishOpen&&Vector3.Distance(dog.position,_parishShelf.transform.position)<4;
                if(!grate&&!shelf)return;
                _warnAt=Time.unscaledTime+22;
                EnsureKluskaBark();_kluskaMotion?.SpeakFor(.75f);
                if(_sfxEnabled&&_kluskaBarkClip!=null&&_kluskaBarkSource!=null)_kluskaBarkSource.PlayOneShot(_kluskaBarkClip,.6f*_settings.sfxVolume);
                SetAdventureStatus(grate?"Kluska drapie kratę. Coś błyszczy w środku.":"Kluska czuje przeciąg za regałem. Sprawdź zamek po lewej.");
            }
        }
        private bool TryParish(string id){
            var p=_adventureProgress;
            switch(id){
                case "estate-par-door":
                    p.parishDoor=true;_parishDoor.SetActive(false);_audio?.PlayStamp();
                    SetAdventureStatus("Na półpiętrze ogłoszenie. Za regałem coś szura.");break;
                case "estate-par-pad":
                    if(p.parishOpen){SetAdventureStatus("Koniec zmiany. Wynagrodzenie w parówkach.");return true;}
                    if(p.dogToPad||(p.dogStay&&DogOnPad())){
                        LoboAdventureRules.RecallDog(p);
                        SetAdventureStatus("Kluska schodzi ze zmiany. Waga zwolniona.");
                    }else if(LoboAdventureRules.SendDogToPad(p,true)){
                        SetAdventureStatus("Kluska, na wagę! Odsuń się i poczekaj na zieloną lampkę.");
                    }else{
                        SetAdventureStatus(p.dogCarrying||p.dogFetch?LoboAdventureRules.DogActivity(p):"Najpierw otwórz drzwi klatki 7C.");
                        return true;
                    }
                    _trail.Reset();UpdateAdventureHud();SaveAdventureProgress();return true;
                case "estate-par-notice":
                    OpenEstateDialogue("Spółdzielnia • Gądów","W związku z plagą anonimów uprasza się o podpisywanie donosów. Zarząd, podpis nieczytelny.",
                        new[]{"Jak otworzyć regał?","Kto ukradł czas?","Skarga na psa"},i=>{
                            SetAdventureStatus(i==0?"Od wpisu w kościele odejmij godzinę zakupu. Godzina ma 60 minut, również po waloryzacji.":i==1?
                                "Czasu nikt nie ukradł. Przeniesiono go z funduszu remontowego na poczet zaległego wczoraj.":
                                "Kluska wyje, gdy jedzie tramwaj. Wniosek oddalony. Na Gądowie takiej częstotliwości kursów nie stwierdzono.");
                            return false;
                        });return true;
                case "estate-par-till":
                    p.parishEvidence|=LoboAdventureRules.Till;
                    SetAdventureStatus("19:51. Chleb i znicz. Na odwrocie Piotr napisał „Na moje nazwisko”. Sprawdź księgę w kościele.");break;
                case "estate-par-book":
                    p.parishEvidence|=LoboAdventureRules.Register;
                    SetAdventureStatus("20:08. P. odebrał znicz. To lista dyżurów! Przy nazwisku rysunek klucza pod kratą na cmentarzu.");break;
                case "estate-par-grate":AskForKey();return true;
                case "estate-par-lock":
                    if(p.parishOpen||(p.parishEvidence&7)!=7){SetAdventureStatus(LoboAdventureRules.ParishGoal(p));return true;}
                    if(LoboAdventureRules.BypassWithDog(p,DogOnPad())){
                        _audio?.PlayStamp();_kluskaMotion?.OneShot("wag-tail",1);
                        SetAdventureStatus("Zamek puścił! Waga wydrukowała pasek wypłaty. Kluska zarabia więcej ode mnie.");return true;
                    }
                    OpenEstateDialogue("Zamek 7C","Kasa 19:51. Księga 20:08. Ile minut zabrano Piotrowi?",
                        p.garageProof?new[]{"43 min","17 min","57 min","Przyłóż kalkę Michała"}:new[]{"43 min","17 min","57 min"},i=>{
                            bool ok=LoboAdventureRules.UnlockParish(p,new[]{43,17,57,-1}[i]);
                            if(ok)_audio?.PlayStamp();
                            SetAdventureStatus(ok?"Regał odjeżdża. Wejdź do piwnicy.":"Rygiel ani drgnął. Do pełnej godziny brakowało dziewięciu minut.");return ok;
                        });return true;
                case "estate-par-file":
                    if(!p.parishOpen||p.parishDecision!=0){SetAdventureStatus(LoboAdventureRules.ParishGoal(p));return true;}
                    OpenEstateDialogue("Własnoręczny podpis Piotra","„Oddaję 17 minut dozorcy. Nie zdążył się pożegnać z żoną”. Na dole pieczątka Urzędu. Jest tylko jedna kopia.",
                        new[]{"Wyślij kopię Irenie","Zabezpiecz dowód do raportu"},i=>{
                            if(!LoboAdventureRules.FileParish(p,i+1))return false;
                            p.dogSearch=false;SetAdventureStatus(LoboAdventureRules.ParishGoal(p));return true;
                        });return true;
                default:return false;
            }
            _audio?.PlayPaperFlip();return true;
        }

        // Ikara 15: the pressure wheels share a single torus mesh. Only the handles
        // rotate, so the interaction volume stays fixed throughout the animation.
        private readonly Transform[] _tideWheels=new Transform[3];
        private readonly Renderer[] _tideNeedles=new Renderer[3];
        private Transform _tideStone;
        private Image _tideVeil;
        private float _tideStart;
        private const string TidePrefix="estate-tide-";

        private void BuildPressureLine(){
            var root=_adventureRoot.transform;
            var metal=new Color(.18f,.28f,.29f);
            var paint=new Color(.66f,.19f,.095f);
            const int around=24,section=6;
            var vertices=new Vector3[around*section];
            var triangles=new int[vertices.Length*6];
            for(int i=0;i<around;i++){
                float a=i*2*Mathf.PI/around;
                var radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                for(int j=0;j<section;j++){
                    float b=j*2*Mathf.PI/section;
                    int k=i*section+j,next=i*section+(j+1)%section;
                    vertices[k]=radial*(.214f+.026f*Mathf.Cos(b))+Vector3.forward*(.026f*Mathf.Sin(b));
                    int other=(k+section)%vertices.Length,corner=(next+section)%vertices.Length;
                    triangles[6*k]=k;triangles[6*k+1]=other;triangles[6*k+2]=next;
                    triangles[6*k+3]=other;triangles[6*k+4]=corner;triangles[6*k+5]=next;
                }
            }
            var rim=new Mesh{name="Ikara / zawory",vertices=vertices,triangles=triangles};
            rim.RecalculateNormals();rim.RecalculateBounds();_estateMeshes.Add(rim);
            EstatePipe(root,"Pion odpływu",new Vector3(27.5f,-2.16f,-51.24f),new Vector3(32.76f,-2.16f,-51.24f),.055f,metal);
            for(int i=0;i<3;i++){
                float x=28.4f+1.8f*i;
                var tap=new GameObject("Zawór 0"+(i+1));
                tap.transform.SetParent(root,false);tap.transform.localPosition=new Vector3(x,-1.47f,-51.06f);
                tap.AddComponent<BoxCollider>().size=new Vector3(.5f,.5f,.14f);
                var use=tap.AddComponent<LoboAdventureInteractable>();use.Id=TidePrefix+(i+1);use.Prompt=tap.name;
                EstatePipe(root,"Odgałęzienie",new Vector3(x,-2.16f,-51.24f),new Vector3(x,-1.47f,-51.24f),.04f,metal);
                EstatePipe(root,"Trzpień",new Vector3(x,-1.47f,-51.24f),tap.transform.localPosition,.05f,metal);
                var wheel=_tideWheels[i]=new GameObject("Koło").transform;
                wheel.SetParent(tap.transform,false);
                wheel.gameObject.AddComponent<MeshFilter>().sharedMesh=rim;
                wheel.gameObject.AddComponent<MeshRenderer>().sharedMaterial=EstateMaterial(paint,1);
                for(int spoke=0;spoke<3;spoke++){
                    var arm=ParkPart(wheel,"Szprycha",Vector3.zero,new Vector3(.42f,.032f,.037f),paint);
                    arm.transform.localRotation=Quaternion.Euler(0,0,60*spoke);
                }
                _tideNeedles[i]=ParkPart(wheel,"Znacznik",Vector3.right*.16f+Vector3.forward*.026f,
                    new Vector3(.12f,.06f,.03f),metal).GetComponent<Renderer>();
            }
            RefreshPressureLine(true);
        }

        private void RefreshPressureLine(bool instant){
            UpdateCellarGauge(instant);
            for(int i=0;i<3;i++){
                bool closed=LoboAdventureRules.TideValveClosed(_adventureProgress,i+1);
                _tideNeedles[i].sharedMaterial=closed?GraphicsEmissive("Cisza",new Color(.14f,.87f,.73f)):
                    EstateMaterial(new Color(.96f,.76f,.41f));
                if(instant||_motionReduced)_tideWheels[i].localRotation=Quaternion.Euler(0,0,closed?90:0);
            }
            if(_adventureProgress.tideEnding==2){
                _relic15.localPosition=new Vector3(19.86f,1.34f,-51.03f);
                _relic15.localRotation=Quaternion.Euler(0,90,0);
                _relic15.GetComponent<LoboAdventureInteractable>().Id="estate-tenant15";
                _relic15.gameObject.name="Domofon • R’lyeh";_relic15.gameObject.SetActive(true);
            }
            if(_adventureProgress.tideEnding==1){
                _tideStone.localPosition=new Vector3(35,-1.545f,-48.33f);
                _tideStone.gameObject.name="Pieczęć pod kamieniem";
            }
        }

        private void TurnPressureWheel(int index){
            var p=_adventureProgress;
            int step=LoboAdventureRules.TurnTideValve(p,index);
            if(step<0){
                SetAdventureStatus(!p.cellarRelic?"Pod lakierem wyryto coś, co przypomina skrzela.":
                    p.tideInscription&&p.tideValves<3?"Ten zawór już milczy. "+LoboAdventureRules.TideClue:LoboAdventureRules.TideEntry(p));return;
            }
            RefreshPressureLine(false);
            if(step==0){_audio?.PlayGavel();SetAdventureStatus("Rury kaszlą solanką. Ciśnienie otworzyło wszystkie zawory. "+LoboAdventureRules.TideClue);}
            else{
                _audio?.PlayStamp();
                SetAdventureStatus(step==3?"Cisza. Z kieszeni Asi odzywa się głos Marka. Prawdziwy Marek stoi przy stole. Porozmawiaj z nim.":
                    "Zamknięto "+step+"/3. "+LoboAdventureRules.TideClue);
            }
        }

        private void SpeakMarekTideReply(string line){
            // A direct investigation response is not a dialog modal. Keep its
            // existing visible status, cancel unrelated ambient speech, and
            // resolve only the exact prepared recording (no device voice).
            CancelAmbientConversation();
            SetAdventureStatus(line);
            NightVoice(line,true);
        }

        private void AskMarekAboutTide(){
            var p=_adventureProgress;
            if(p.tideEnding!=0){
                SpeakMarekTideReply(p.tideEnding==1?"Marek: Od wczoraj sucho. Tylko co rano ten kamień jest o piętro wyżej.":
                    "Marek: Dzwonił Cthulhu. Pytał, czy od macki też liczą za śmieci.");return;
            }
            if(p.tideValves!=3){
                SpeakMarekTideReply("Marek: "+(p.tideInscription?"Numery są nad zaworami. "+LoboAdventureRules.TideClue:
                    "Ta figurka mówi twoim głosem, Asiu. Przeczytaj, co dziadek wydrapał pod kamieniem."));return;
            }
            OpenEstateDialogue("Marek i głos z rur","„Ojcze, wpuść mnie”. Marek blednie. „Asiu, tak mówiłaś, jak nie sięgałaś do domofonu. Skąd ono to wie?”",
                new[]{"Przygnieć relikt kamieniem. Zamknij przejście.","Podłącz głos do domofonu. Niech poda nazwisko."},choice=>{
                    if(!LoboAdventureRules.FinishTide(p,choice+1))return false;
                    RefreshPressureLine(true);_audio?.PlayStamp();
                    SetAdventureStatus(LoboAdventureRules.TideEntry(p));return true;
                },recordedOnly:true);
        }

        // Soft tentacle silhouettes at the periphery, beneath all HUD controls.
        // No post-processing pipeline, scene capture or full-screen white flashes.
        private void StartTideVision(){
            _audio?.PlayTide();
            const int size=192;
            var mask=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float u=(x+.5f)*2/size-1,v=(y+.5f)*2/size-1;
                float r=Mathf.Sqrt(u*u+v*v);
                float a=Mathf.Atan2(v,u);
                float curl=Mathf.Sin(9*a+3*Mathf.Sin(6*r)+1.4f*Mathf.Cos(5*a));
                float strand=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.89f,.99f,curl));
                float shade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,1.14f,r+.21f*strand));
                mask[y*size+x]=new Color32(2,(byte)(43-33*strand),(byte)(52-31*strand),(byte)(232*shade));
            }
            var tex=CreateAdventureTexture(new Texture2D(size,size,TextureFormat.RGBA32,false));
            tex.wrapMode=TextureWrapMode.Clamp;tex.SetPixels32(mask);tex.Apply(false,true);
            _tideVeil=new Image{image=tex,scaleMode=ScaleMode.StretchToFill,pickingMode=PickingMode.Ignore};
            var s=_tideVeil.style;s.position=Position.Absolute;s.left=s.right=s.top=s.bottom=Length.Percent(-5);
            s.opacity=0;_root.Insert(0,_tideVeil);_tideStart=Time.unscaledTime;
        }

        private void TickTideVision(){
            if(_tideVeil==null)return;
            float t=Time.unscaledTime-_tideStart;
            if(t>=4||_shot!=Interlude.None||_adventureEnding){
                _tideVeil.RemoveFromHierarchy();_tideVeil=null;return;
            }
            float fade=Mathf.SmoothStep(0,1,t/.65f)*Mathf.SmoothStep(0,1,(4-t)/1.1f);
            if(_motionReduced){
                _tideVeil.style.opacity=.52f*fade;return;
            }
            float wave=Mathf.Sin(4.5f*t);
            float pulse=Mathf.Exp(-4*Mathf.Abs(t-.78f))+Mathf.Exp(-4*Mathf.Abs(t-1.62f))+Mathf.Exp(-4*Mathf.Abs(t-2.46f));
            _tideVeil.style.opacity=(.71f+.21f*pulse)*fade;
            _tideVeil.style.scale=new Scale(new Vector3(1+.037f*wave,1-.031f*wave,1));
            _tideVeil.style.rotate=new Rotate(new Angle(2.1f*wave,AngleUnit.Degree));
            _tideVeil.tintColor=Color.Lerp(Color.white,new Color(.56f,1,.65f),pulse);
        }

        private Transform _cellarDetails,_pressureHand;
        private Renderer _pressureSignal;
        private Material _pressureCold,_pressureHot,_pressureSafe;

        // Profile pairs are radius and height. Duplicate the seam for continuous UVs.
        internal static Mesh RevolveEstateProfile(int sides,params Vector2[] profile)
        {
            int stride=profile.Length;
            var vertices=new Vector3[(sides+1)*stride];
            var normals=new Vector3[vertices.Length];
            var uv=new Vector2[vertices.Length];
            var tris=new List<int>(6*sides*(stride-1));
            for(int i=0;i<=sides;i++){
                float turn=(float)i/sides,angle=turn*2*Mathf.PI;
                var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                for(int j=0;j<stride;j++){
                    int k=i*stride+j;
                    var tangent=profile[Mathf.Min(j+1,stride-1)]-profile[Mathf.Max(j-1,0)];
                    vertices[k]=radial*profile[j].x+Vector3.up*profile[j].y;
                    normals[k]=(radial*tangent.y-Vector3.up*tangent.x).normalized;
                    uv[k]=new Vector2(turn,(float)j/(stride-1));
                    if(i==sides||j==stride-1)continue;
                    if(profile[j].x>0){tris.Add(k);tris.Add(k+1);tris.Add(k+stride);}
                    if(profile[j+1].x>0){tris.Add(k+1);tris.Add(k+stride+1);tris.Add(k+stride);}
                }
            }
            var mesh=new Mesh{name="LOBO / profil",vertices=vertices,normals=normals,uv=uv};
            mesh.SetTriangles(tris,0);mesh.RecalculateTangents();return mesh;
        }

        private GameObject _benchPattern;

        // The imported backless bench became 3.4 m long when fitted to .85 m
        // height. Build one metre-scale slatted seat, then share its two meshes.
        private GameObject StreetBench(string label)
        {
            var root=new GameObject(label);
            root.transform.SetParent(_adventureRoot.transform,false);
            if(_benchPattern!=null){
                Instantiate(_benchPattern,root.transform,false);
                return root;
            }
            _benchPattern=new GameObject("Ławka / siedzisko");
            _benchPattern.transform.SetParent(root.transform,false);
            var batch=new Dictionary<Material,List<CombineInstance>>();
            var oak=EstateMaterial(new Color(.54f,.305f,.14f),2);
            var enamel=EstateMaterial(new Color(.115f,.192f,.183f),1);
            // Rounded, longitudinal timber cross section, with the UV seam below.
            var profile=RevolveEstateProfile(12,new Vector2(0,-.5f),new Vector2(.42f,-.5f),
                new Vector2(.5f,-.496f),new Vector2(.5f,.496f),new Vector2(.42f,.5f),new Vector2(0,.5f));
            var points=profile.vertices;
            var uv=profile.uv;
            for(int i=0;i<points.Length;i++){
                var v=points[i];
                float radius=Mathf.Sqrt(v.x*v.x+v.z*v.z);
                if(radius>.001f){
                    float ratio=Mathf.Max(Mathf.Abs(v.x),Mathf.Abs(v.z))/radius;
                    points[i]=new Vector3(v.x/ratio,v.y,v.z/ratio);
                }
                uv[i]=new Vector2(v.y+.5f,uv[i].x*.5f);
            }
            profile.vertices=points;profile.uv=uv;
            profile.RecalculateNormals();profile.RecalculateTangents();profile.RecalculateBounds();
            var tube=RevolveEstateProfile(8,new Vector2(0,-.5f),new Vector2(.5f,-.5f),
                new Vector2(.5f,.5f),new Vector2(0,.5f));
            void Rail(Vector3 a,Vector3 b,float diameter)
                =>QueueEstatePart(batch,tube,enamel,(a+b)*.5f,new Vector3(diameter,(b-a).magnitude,diameter),
                    Quaternion.FromToRotation(Vector3.up,b-a));
            void Plank(float y,float z,float pitch)
                =>QueueEstatePart(batch,profile,oak,new Vector3(0,y,z),new Vector3(.048f,1.82f,.101f),
                    Quaternion.Euler(pitch,0,0)*Quaternion.Euler(0,0,-90));
            for(int i=0;i<4;i++)Plank(.446f-.006f*i,.206f-.116f*i,-3);
            for(int i=0;i<3;i++)Plank(.57f+i*.119f,-.194f-i*.026f,78);
            for(int side=-1;side<=1;side+=2){
                float x=.718f*side;
                Rail(new Vector3(x,.374f,-.22f),new Vector3(x,.409f,.24f),.055f);
                Rail(new Vector3(x,0,-.22f),new Vector3(x,.398f,-.106f),.065f);
                Rail(new Vector3(x,0,.19f),new Vector3(x,.404f,.106f),.065f);
                Rail(new Vector3(x,.36f,-.212f),new Vector3(x,.84f,-.302f),.055f);
                Rail(new Vector3(x,.4f,.173f),new Vector3(x,.614f,.152f),.036f);
                Rail(new Vector3(x,.614f,.152f),new Vector3(x,.614f,-.198f),.036f);
                for(int j=0;j<3;j++)
                    Rail(new Vector3(x,.57f+j*.119f,-.275f-j*.026f),new Vector3(x,.57f+j*.119f,-.164f-j*.026f),.019f);
            }
            Rail(new Vector3(-.72f,.28f,-.141f),new Vector3(.72f,.28f,-.141f),.045f);
            AssembleEstateParts(_benchPattern.transform,"Bulwar / ławka",batch);
            Destroy(profile);Destroy(tube);
            return root;
        }

        private static void QueueEstatePart(Dictionary<Material,List<CombineInstance>> grouped,
            Mesh shape,Material mat,Vector3 centre,Vector3 scale,Quaternion rot)
        {
            if(!grouped.TryGetValue(mat,out var parts))grouped[mat]=parts=new List<CombineInstance>();
            parts.Add(new CombineInstance{mesh=shape,transform=Matrix4x4.TRS(centre,rot,scale)});
        }

        private void AssembleEstateParts(Transform frame,string label,Dictionary<Material,List<CombineInstance>> grouped)
        {
            foreach(var pair in grouped){
                var mesh=new Mesh{name=label};
                mesh.CombineMeshes(pair.Value.ToArray(),true,true);_estateMeshes.Add(mesh);
                var part=new GameObject(mesh.name);part.transform.SetParent(frame,false);
                part.AddComponent<MeshFilter>().sharedMesh=mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
        }

        private void BuildMarekWorkshop(Mesh cube,float floor)
        {
            var frame=_cellarDetails=new GameObject("Ikara 15 / warsztat i spiżarnia").transform;
            frame.SetParent(_adventureRoot.transform,false);
            frame.localPosition=new Vector3(34.75f,floor,-48.9f);
            frame.localRotation=Quaternion.Euler(0,90,0);
            var tin=EstateMaterial(new Color(.29f,.34f,.34f),1);
            var iron=EstateMaterial(new Color(.09f,.12f,.135f),1);
            var oak=EstateMaterial(new Color(.58f,.35f,.17f),2);
            var walnut=EstateMaterial(new Color(.33f,.175f,.095f),2);
            var enamel=EstateMaterial(new Color(.12f,.33f,.31f),1);
            var brass=EstateMaterial(new Color(.78f,.48f,.19f),1);
            var paper=EstateMaterial(new Color(.88f,.79f,.59f),0);
            var rust=EstateMaterial(new Color(.65f,.15f,.08f),1);
            var lamp=GraphicsEmissive("warsztat / świetlówka",new Color(1,.82f,.55f),1.85f);
            var grouped=new Dictionary<Material,List<CombineInstance>>();
            var round=RevolveEstateProfile(12,new Vector2(0,-.5f),new Vector2(.46f,-.5f),new Vector2(.5f,-.44f),
                new Vector2(.5f,.44f),new Vector2(.46f,.5f),new Vector2(0,.5f));
            var jar=RevolveEstateProfile(12,new Vector2(0,0),new Vector2(.41f,0),new Vector2(.5f,.06f),
                new Vector2(.5f,.75f),new Vector2(.46f,.84f),new Vector2(.37f,.89f),new Vector2(.37f,.98f),new Vector2(0,.98f));
            var dial=RevolveEstateProfile(32,new Vector2(0,-.5f),new Vector2(.48f,-.5f),new Vector2(.5f,-.32f),
                new Vector2(.5f,.32f),new Vector2(.48f,.5f),new Vector2(0,.5f));
            void Put(Mesh shape,Material mat,Vector3 centre,Vector3 scale,Quaternion rot)
                =>QueueEstatePart(grouped,shape,mat,centre,scale,rot);
            void Board(Material mat,float x,float y,float z,float w,float h,float depth,float tilt=0)
                =>Put(cube,mat,new Vector3(x,y,z),new Vector3(w,h,depth),Quaternion.Euler(0,0,tilt));
            void Rod(Material mat,Vector3 a,Vector3 b,float diameter)
                =>Put(round,mat,(a+b)*.5f,new Vector3(diameter,(b-a).magnitude,diameter),Quaternion.FromToRotation(Vector3.up,b-a));
            void Disc(Material mat,float x,float y,float z,float diameter,float depth)
                =>Put(dial,mat,new Vector3(x,y,z),new Vector3(diameter,depth,diameter),Quaternion.Euler(90,0,0));
            void Preserve(float x,float y,float z,float w,float h,int index){
                var pos=new Vector3(x,y,z);
                Put(jar,index%3==0?rust:index%3==1?enamel:walnut,pos,new Vector3(w,h,w),Quaternion.identity);
                Put(round,index%2==0?brass:tin,pos+Vector3.up*(h*.96f),new Vector3(w*.84f,h*.095f,w*.84f),Quaternion.identity);
                Put(round,paper,pos+Vector3.up*(h*.48f),new Vector3(w*1.014f,h*.32f,w*1.014f),Quaternion.identity);
            }
            Board(enamel,.9f,.62f,1.138f,7.56f,1.24f,.018f);
            Board(walnut,.9f,.095f,1.11f,7.56f,.19f,.05f);
            Board(brass,.9f,1.24f,1.11f,7.56f,.034f,.036f);
            for(int i=0;i<2;i++){
                float x=1.73f+.18f*i;
                Rod(i==0?tin:rust,new Vector3(x,0,1.01f),new Vector3(x,2.52f,1.01f),.085f);
                for(int j=0;j<3;j++)Board(iron,x,.18f+1.04f*j,1.04f,.116f,.065f,.18f);
            }
            // Plank top, angle-iron legs, drawers, pull handles, bolts and a lower shelf.
            for(int i=0;i<5;i++)Board(i%2==0?oak:walnut,0,.853f,.1f+.2f*i,2.45f,.094f,.197f);
            Board(oak,0,.787f,.04f,2.45f,.065f,.083f);
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<2;j++){
                    float z=.08f+.83f*j;
                    Board(iron,side*1.132f,.403f,z,.087f,.806f,.097f);
                    Board(tin,side*1.132f,.042f,z,.126f,.084f,.126f);
                }
                Board(iron,side*1.132f,.21f,.49f,.096f,.065f,.91f);
                Board(tin,side*.907f,.47f,.84f,.064f,.89f,.045f,-side*33);
            }
            Board(walnut,0,.256f,.5f,2.2f,.072f,.87f);
            Board(iron,0,.662f,.5f,2.24f,.237f,.86f);
            for(int i=0;i<3;i++){
                float x=(i-1)*.706f;
                Board(i==1?walnut:oak,x,.648f,.054f,.687f,.195f,.065f);
                Board(brass,x,.654f,.016f,.169f,.075f,.015f);
                Board(paper,x,.654f,.005f,.135f,.047f,.009f);
                Board(iron,x,.602f,-.012f,.18f,.024f,.065f);
                for(int j=-1;j<=1;j+=2)Board(tin,x+j*.303f,.65f,.014f,.021f,.021f,.019f);
            }
            for(int i=0;i<5;i++)Preserve(.14f+i*.197f,.294f,.22f,.16f,i%2==0?.23f:.204f,i);
            for(int i=0;i<3;i++)Board(i==2?walnut:oak,-.557f,.341f+.082f*i,.38f,.92f,.065f,.55f);
            for(int j=0;j<4;j++)for(int i=0;i<12-j;i++){
                // Leave the actual 29 cm tins clear of the preserves on shelf three.
                if(j==2&&(i==2||i==6||i==9))continue;
                Preserve(-1.97f,.201f+.43f*j,-6.51f+i*.32f,.187f+.012f*(i%3),.238f+.034f*((i+j)%3),i+j);
            }
            // Hanging spanners, pliers and screwdrivers.
            Board(walnut,0,1.449f,1.045f,2.62f,.89f,.116f);
            for(int i=0;i<13;i++)Board(oak,(i-6)*.199f,1.435f,.978f,.19f,.8f,.042f);
            Board(iron,0,1.723f,.929f,2.58f,.042f,.065f);
            for(int i=0;i<4;i++){
                float x=-1.115f+i*.163f,drop=.44f-i*.047f;
                Board(tin,x,1.68f-drop*.5f,.887f,.047f,drop,.039f);
                Disc(tin,x,1.68f,.89f,.112f,.035f);Disc(iron,x,1.68f,.856f,.053f,.042f);
                for(int side=-1;side<=1;side+=2)Board(tin,x+.035f*side,1.68f-drop,.88f,.037f,.105f,.041f,side*32);
                float driver=.625f+i*.155f;
                Rod(i%2==0?rust:enamel,new Vector3(driver,1.54f,.89f),new Vector3(driver,1.74f,.89f),.076f);
                Rod(tin,new Vector3(driver,1.54f,.89f),new Vector3(driver,1.26f-.03f*i,.89f),.022f);
            }
            for(int side=-1;side<=1;side+=2){
                Board(tin,.36f-side*.027f,1.595f,.874f,.034f,.223f,.031f,side*18);
                Board(rust,.36f+side*.043f,1.36f,.864f,.047f,.236f,.04f,side*17);
            }
            Disc(iron,.36f,1.485f,.846f,.069f,.04f);
            Board(iron,0,1.877f,.81f,2.73f,.076f,.49f);
            Board(lamp,0,1.822f,.638f,2.19f,.048f,.09f);
            Board(enamel,0,2.061f,1.065f,1.72f,.28f,.119f);
            for(int i=0;i<3;i++)Preserve(.63f+.213f*i,.902f,.739f,.158f,.21f+i*.023f,i+2);
            for(int i=0;i<2;i++)Preserve(-1.099f+.23f*i,.902f,.716f,.19f,.27f-i*.042f,i);
            Board(iron,-.974f,.96f,.28f,.37f,.12f,.353f);
            for(int i=0;i<4;i++)Board(brass,-1.08f+.074f*i,1.02f,.26f,.043f,.046f,.16f,8);
            Disc(iron,-.091f,1.402f,.885f,.506f,.155f);
            Disc(brass,-.091f,1.402f,.799f,.475f,.038f);
            Disc(paper,-.091f,1.402f,.773f,.423f,.02f);
            for(int i=-6;i<=6;i++){
                var a=i*11f*Mathf.Deg2Rad;
                Board(i>3?rust:iron,-.091f+Mathf.Sin(a)*.166f,1.402f+Mathf.Cos(a)*.166f,.756f,
                    (i+6)%4==0?.019f:.011f,(i+6)%4==0?.065f:.032f,.012f,-i*11f);
            }
            _pressureHand=new GameObject("Manometr / oś").transform;
            _pressureHand.SetParent(frame,false);_pressureHand.localPosition=new Vector3(-.091f,1.402f,.739f);
            ParkPart(_pressureHand,"Wskazówka",Vector3.up*.067f,new Vector3(.016f,.181f,.014f),new Color(.72f,.115f,.047f));
            Disc(iron,-.091f,1.402f,.723f,.054f,.024f);
            _pressureSignal=ParkPart(frame,"Manometr / kontrolka",new Vector3(-.091f,1.302f,.739f),
                new Vector3(.065f,.044f,.04f),rust.color,PrimitiveType.Sphere).GetComponent<Renderer>();
            _pressureCold=GraphicsEmissive("manometr / spoczynek",new Color(.44f,.31f,.17f),.42f);
            _pressureHot=GraphicsEmissive("manometr / ciśnienie",new Color(1,.235f,.08f),1.3f);
            _pressureSafe=GraphicsEmissive("manometr / cisza",new Color(.17f,.93f,.73f),1.1f);
            AssembleEstateParts(frame,"Ikara / wyposażenie",grouped);
            Destroy(round);Destroy(jar);Destroy(dial);
        }


        private void FinishCellarProps()
        {
            // Change the visible meshes only. The original interaction volumes are stable
            // across all saves and the alternate intercom ending.
            var stone=RevolveEstateProfile(24,new Vector2(0,-.5f),new Vector2(.31f,-.5f),
                new Vector2(.44f,-.32f),new Vector2(.5f,.03f),new Vector2(.435f,.27f),
                new Vector2(.29f,.42f),new Vector2(.1f,.49f),new Vector2(0,.5f));
            var points=stone.vertices;
            for(int i=0;i<points.Length;i++){
                var v=points[i];
                float warp=.055f*Mathf.Sin(12*v.z+3*v.y)+.062f*Mathf.Cos(8*v.x-7*v.z);
                points[i]=new Vector3(v.x*(1+warp),v.y+.06f*v.z+v.x*.09f,v.z*(1+warp));
            }
            stone.vertices=points;stone.RecalculateNormals();stone.RecalculateTangents();stone.RecalculateBounds();
            _tideStone.GetComponent<MeshFilter>().sharedMesh=stone;_estateMeshes.Add(stone);
            var idol=RevolveEstateProfile(20,new Vector2(0,-.5f),new Vector2(.53f,-.5f),
                new Vector2(.56f,-.43f),new Vector2(.39f,-.36f),new Vector2(.26f,-.2f),
                new Vector2(.51f,.11f),new Vector2(.54f,.25f),new Vector2(.39f,.39f),
                new Vector2(.18f,.46f),new Vector2(0,.5f));
            _relic15.GetComponent<MeshFilter>().sharedMesh=idol;_estateMeshes.Add(idol);
            const int arms=7,steps=12,sides=7;
            var verts=new Vector3[arms*(steps+1)*sides];
            var tex=new Vector2[verts.Length];var indices=new List<int>(arms*steps*sides*6);
            for(int arm=0;arm<arms;arm++){
                float spread=(arm-3)/3f;
                Vector3 At(float t){
                    float bend=t*Mathf.PI;
                    return new Vector3(-.33f-.29f*Mathf.Sin(bend*.8f)+.16f*spread*spread,
                        .08f-.51f*t+.07f*Mathf.Abs(spread)*t,
                        spread*(.31f+.46f*Mathf.Sin(bend*.74f))+.044f*Mathf.Sin(7*t+arm));
                }
                for(int j=0;j<=steps;j++){
                    float t=(float)j/steps;
                    var tangent=(At(t+.002f)-At(t-.002f)).normalized;
                    var u=Vector3.Cross(tangent,Vector3.forward).normalized;
                    var v=Vector3.Cross(tangent,u);
                    for(int k=0;k<sides;k++){
                        int offset=(arm*(steps+1)+j)*sides;
                        int index=offset+k,next=offset+(k+1)%sides;
                        float a=k*Mathf.PI*2/sides;
                        verts[index]=At(t)+(u*Mathf.Cos(a)+v*Mathf.Sin(a))*Mathf.Lerp(.104f,.019f,t);
                        tex[index]=new Vector2((float)k/sides,t);
                        if(j==steps)continue;
                        indices.Add(index);indices.Add(next);indices.Add(index+sides);
                        indices.Add(next);indices.Add(next+sides);indices.Add(index+sides);
                    }
                }
            }
            var curls=new Mesh{name="Relikt / splot",vertices=verts,uv=tex};
            curls.SetTriangles(indices,0);curls.RecalculateNormals();curls.RecalculateTangents();_estateMeshes.Add(curls);
            var relief=new GameObject("Relikt / macki");relief.transform.SetParent(_relic15,false);
            relief.AddComponent<MeshFilter>().sharedMesh=curls;
            relief.AddComponent<MeshRenderer>().sharedMaterial=EstateMaterial(new Color(.1f,.43f,.36f),1);
            FxPart(_relic15,"Oko",PrimitiveType.Sphere,new Vector3(-.508f,.207f,0),new Vector3(.144f,.137f,.39f),
                GraphicsEmissive("Relikt / bursztyn",new Color(.98f,.54f,.13f)));
            ParkPart(_relic15,"Źrenica",new Vector3(-.58f,.207f,0),new Vector3(.03f,.12f,.067f),new Color(.045f,.055f,.05f),PrimitiveType.Sphere);
        }

        private void UpdateCellarGauge(bool instant)
        {
            if(_pressureHand==null||_pressureSignal==null)return;
            int pressure=LoboAdventureRules.TidePressure(_adventureProgress);
            var angle=Quaternion.Euler(0,0,66f-44f*pressure);
            if(_pressureHand.localRotation!=angle)
                _pressureHand.localRotation=instant||_motionReduced?angle:
                    Quaternion.RotateTowards(_pressureHand.localRotation,angle,Time.deltaTime*140f);
            var signal=!_adventureProgress.cellarRelic?_pressureCold:pressure>0?_pressureHot:_pressureSafe;
            if(_pressureSignal.sharedMaterial!=signal)_pressureSignal.sharedMaterial=signal;
        }

        private Transform _marekSearch;
        private Transform _relic15;
        private void BuildCellar15()
        {
            var root=_adventureRoot.transform;
            var wall=new Color(.38f,.4f,.42f);var green=new Color(.16f,.32f,.28f);
            var iron=new Color(.19f,.26f,.27f);var wood=new Color(.42f,.27f,.15f);
            var brass=new Color(.85f,.54f,.17f);
            const float floor=-2.56f,z=-49.8f;
            GameObject Box(string name,float x,float y,float depth,float w,float h,float d,Color c,bool solid=true)
                =>_adventureCreateBlock("Ikara 15 / "+name,new Vector3(x,y,depth),new Vector3(w,h,d),c,solid);
            Box("szyld",18.41f,3.14f,z,.13f,.61f,2.7f,green,false);
            EstateSign("IKARA 15",new Vector3(18.33f,3.14f,z),.165f,90);
            EstateSign("15  /  PIWNICE  →",new Vector3(3.9f,1.52f,-49.8f),.10f,0,true);
            Box("słupek",3.9f,.71f,-49.8f,.065f,1.42f,.065f,iron,false);
            Box("podest",20,-.13f,z,2,.26f,2.8f,wall);
            Box("strop klatki",23.45f,2.9f,z,7.9f,.2f,3,wall);
            foreach(float side in new[]{-1f,1f}){
                float sz=z+side*1.4f;
                Box("klatka",23.45f,.1f,sz,7.9f,5.8f,.15f,wall);
                EstatePipe(root,"Poręcz",new Vector3(20.9f,1,sz-side*.17f),new Vector3(27.5f,-1.56f,sz-side*.17f),.036f,green);
                Box("mur piwnicy",31.7f,floor+1.5f,z+side*3.8f,8.8f,3.1f,.19f,wall);
                Box("wejście",27.4f,floor+1.5f,z+side*2.6f,.2f,3.1f,2.4f,wall);
                Box("lamperia",31.7f,floor+.6f,z+side*3.69f,8.5f,1.2f,.04f,green,false);
                EstatePipe(root,"Rura CO",new Vector3(27.6f,.12f,z+side*.85f),new Vector3(35.9f,.12f,z+side*.85f),.068f,iron);
            }
            // Visual treads sit below a continuous collision ramp for both characters.
            for(int i=0;i<16;i++)
                Box("stopień",21.2f+.4f*i,-.16f*(i+1)-.10f,z,.4f,.2f,2.66f,wall,false);
            float slope=Mathf.Atan(.4f);
            var ramp=Box("bieg",24.2f,-1.28f-.06f/Mathf.Cos(slope),z,6.4f/Mathf.Cos(slope),.12f,2.68f,wall);
            ramp.transform.localRotation=Quaternion.Euler(0,0,-slope*Mathf.Rad2Deg);
            ramp.GetComponent<Renderer>().enabled=false;
            Box("wylewka",31.7f,floor-.13f,z,8.6f,.26f,7.6f,wall);
            Box("strop",31.7f,.55f,z,8.8f,.2f,7.7f,wall);
            Box("mur",36,floor+1.5f,z,.2f,3.07f,7.6f,wall);
            // Slatted storage lockers and stacks of old preserving jars.
            var planks=new List<Matrix4x4>();
            var frame=Box("komórki",30.2f,floor+1.16f,-52.5f,5.4f,2.32f,1.86f,iron);
            var cube=frame.GetComponent<MeshFilter>().sharedMesh;
            for(int i=0;i<36;i++)planks.Add(Matrix4x4.TRS(new Vector3(27.58f+i*.15f,floor+1.15f,-51.52f),Quaternion.identity,new Vector3(.126f,2.28f,.055f)));
            for(int i=0;i<3;i++){
                float x=28.4f+1.8f*i;
                Box("skobel",x+.52f,floor+1,-51.46f,.28f,.07f,.05f,brass,false);
                Box("kłódka",x+.52f,floor+.94f,-51.41f,.09f,.12f,.04f,iron,false);
                EstateSign("0"+(i+1),new Vector3(x,floor+1.62f,-51.46f),.11f,180);
            }
            Box("regał",30.1f,floor+1,-46.48f,4.3f,2,.59f,wood);
            for(int j=0;j<4;j++){
                float y=floor+.17f+j*.43f;
                planks.Add(Matrix4x4.TRS(new Vector3(30.1f,y,-46.93f),Quaternion.identity,new Vector3(4.3f,.06f,.43f)));
            }
            FacadeBatch("Piwnica / deski",cube,planks,wood);
            AddBicycle(root,new Vector3(34.1f,floor,-52.8f),0,green);
            Box("warsztat Marka",35.25f,floor+.45f,-48.9f,1,.9f,2.45f,wood).GetComponent<Renderer>().enabled=false;
            BuildMarekWorkshop(cube,floor);
            BuildShelterShelf(floor);
            EstateSign("MAREK  /  04",new Vector3(35.74f,floor+2.06f,-48.9f),.105f,90);
            _tideStone=AdventureTarget("Kamień do kapusty","estate-stone15","Zbadaj kamień",new Vector3(35,floor+1.015f,-49.58f),new Vector3(.51f,.23f,.38f),new Color(.38f,.34f,.30f),PrimitiveType.Sphere).transform;
            _relic15=AdventureTarget("Relikt spod kamienia","estate-relic15","Obejrzyj relikt",new Vector3(35,floor+1.07f,-48.33f),new Vector3(.19f,.34f,.21f),new Color(.07f,.30f,.24f),PrimitiveType.Sphere).transform;
            FinishCellarProps();
            _relic15.gameObject.SetActive(!_adventureProgress.cellarRelic);
            Box("domofon",19.86f,1.34f,-51.12f,.46f,.68f,.08f,iron,false);
            BuildPressureLine();
            EstateActorAt("Dozorca","estate-marek15","Pan Marek",new Vector3(34.28f,floor,-47.49f),1.75f);
            _marekSearch=new GameObject("Marek / szukanie nakrętki").transform;
            _marekSearch.SetParent(root,false);
            _marekSearch.gameObject.SetActive(false);
            if(_estateActors.TryGetValue("estate-marek15",out var father))
                father.motion?.FilmGrip(_marekSearch,Vector3.zero,false);
            AddAdventureLight(new Vector3(20.4f,2.4f,z),new Color(.72f,.87f,1),1.32f,7);
            AddAdventureLight(new Vector3(28.7f,-.16f,z),new Color(.68f,.83f,.93f),1.4f,7);
            AddAdventureLight(new Vector3(34.85f,-.89f,-48.9f),new Color(1,.79f,.54f),1.65f,4.6f);
        }

        private void TickMarek15()
        {
            if(_adventurePlayer==null)return;
            var at=_adventurePlayer.transform.localPosition;
            bool near=at.x>17f&&Mathf.Abs(at.z+49.8f)<7f;
            if(_cellarDetails!=null&&_cellarDetails.gameObject.activeSelf!=near)_cellarDetails.gameObject.SetActive(near);
            if(near)UpdateCellarGauge(false);
            if(near&&at.x>24&&_tideWheels[0]!=null){
                for(int i=0;i<3;i++){
                    var target=Quaternion.Euler(0,0,LoboAdventureRules.TideValveClosed(_adventureProgress,i+1)?90:0);
                    var wheel=_tideWheels[i];
                    if(wheel.localRotation!=target)wheel.localRotation=Quaternion.RotateTowards(wheel.localRotation,target,Time.deltaTime*180);
                }
            }
            if(_marekSearch==null||!_estateActors.TryGetValue("estate-marek15",out var actor)||actor.root==null)return;
            bool searching=near&&!_adventureRadioOpen&&at.x>=25&&
                (_adventureFocus==null||_adventureFocus.Id!="estate-marek15");
            if(_marekSearch.gameObject.activeSelf!=searching)_marekSearch.gameObject.SetActive(searching);
            if(!searching)return;
            var t=actor.root.transform;
            t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.Euler(0,122+15*Mathf.Sin(Time.time*.93f),0),Time.deltaTime*3);
            _marekSearch.localPosition=new Vector3(34.84f,-1.54f+.09f*Mathf.Sin(Time.time*3),-47.86f+.12f*Mathf.Sin(Time.time*1.6f));
        }

        private bool TryCellar15(string id)
        {
            var p=_adventureProgress;
            if(id.StartsWith(TidePrefix,System.StringComparison.Ordinal)){
                TurnPressureWheel(id[id.Length-1]-'0');return true;
            }
            if(id=="estate-tin13-1"||id=="estate-tin13-2"||id=="estate-tin13-3"){
                TapShelterCan(id[id.Length-1]-'0');return true;
            }
            if(id=="estate-tenant15"){
                OpenEstateDialogue("Domofon • mieszkanie poniżej zera","Tu Cthulhu. Ktoś z góry od tysiąca lat przesuwa krzesło. Czy mogę złożyć skargę?",
                    new[]{"Cisza nocna obowiązuje od dwudziestej drugiej.","Proszę przyjść w godzinach urzędowania."},choice=>{
                        SetAdventureStatus(choice==0?"Cthulhu: Na dnie oceanu noc trwa od początku świata.":"Cthulhu: Ostatni raz wyszedłem na ląd w kredzie. Jeszcze ten sam zarząd?");return true;
                    },recordedOnly:true);return true;
            }
            if(id=="estate-stone15"){
                if(p.cellarRelic){
                    LoboAdventureRules.ReadTideStone(p);
                    SetAdventureStatus(LoboAdventureRules.TideEntry(p));return true;
                }
                SetAdventureStatus(p.metMarek15?"Od spodu czterdzieści kresek. Marek nacinał jedną po każdym kiszeniu. Ostatnia jest mokra.":"Ciężki otoczak pachnie koprem. Tata chyba znowu robi zapasy.");return true;
            }
            if(id=="estate-relic15"){
                if(!LoboAdventureRules.ExamineRelic(p)){SetAdventureStatus("Tata grzebie w skrzynkach. Zapytaj, skąd to ma.");return true;}
                _relic15.gameObject.SetActive(false);StartTideVision();
                SetAdventureStatus("CTHULHU. Szum morza. Trzy uderzenia w rury. Na kamieniu do kapusty wykwitły litery. Zbadaj go.");return true;
            }
            if(id!="estate-marek15")return false;
            if(p.cellarRelic){AskMarekAboutTide();return true;}
            p.metMarek15=true;
            OpenEstateDialogue("Pan Marek • tata Asi",p.cellarRelic?"Asiu, wyjęłaś to z piwnicy? Dobrze. Teraz sprawdź, czy piwnica wyszła z tobą.":
                "Asiu! Szukam nakrętki do słoika. Znalazłem kamień do kiszenia kapusty sprzed czterdziestu lat. A pod nim… chodź no tu.",
                new[]{"Tato, po co ci ten kamień?","A ta zielona figurka?","Piotr tu schodził?"},choice=>{
                    SetAdventureStatus(choice==0?"Marek: Czterdzieści lat temu dociskał kapustę. Teraz dociska rachunki. Tylko kapusta się poddała.":
                        choice==1?"Asia: To ma macki! Marek: I napis „R’lyeh”. Myślałem, że producent. Zadzwoniłem. Odebrali w rurze.":
                        "Marek: Zięć pytał, czy mamy sól morską. Wczoraj. Dziś mam słoną wodę w wiadrze, a do Bałtyku pięćset kilometrów.");
                    return false;
                },recordedOnly:true);
            return true;
        }

        private void BuildIkarCourtyard(Color asphalt,Color concrete,Color plaster,Color glass,Color warm)
        {
            // The passage behind the first courtyard leads directly into the second block.
            _adventureCreateBlock("Bulwar Ikara / nowe podwórze",new Vector3(0,-.2f,-54),new Vector3(38,.4f,34),asphalt);
            _adventureCreateBlock("Bulwar Ikara / chodnik",new Vector3(0,.035f,-54),new Vector3(4,.07f,34),concrete);
            // The former end wall is now the far boundary of a continuous park extension.
            _adventureCreateBlock("Bulwar Ikara / koniec parku",new Vector3(-7.5f,1.25f,-112.35f),new Vector3(23,2.5f,.35f),concrete);
            _adventureCreateBlock("Mur / przejście na plac",new Vector3(13.5f,1.25f,-112.35f),new Vector3(11,2.5f,.35f),concrete);
            for(int side=-1;side<=1;side+=2){
                if(side<0)_adventureCreateBlock("Bulwar Ikara / blok",new Vector3(side*19,5.5f,-54),new Vector3(1.0f,11,32),plaster);
                else{
                    _adventureCreateBlock("Ikara 15 / skrzydło",new Vector3(19,5.5f,-60.6f),new Vector3(1,11,18.8f),plaster);
                    _adventureCreateBlock("Ikara 15 / skrzydło",new Vector3(19,5.5f,-43.2f),new Vector3(1,11,10.4f),plaster);
                    _adventureCreateBlock("Ikara 15 / nadproże",new Vector3(19,6.9f,-49.8f),new Vector3(1,8.2f,2.8f),plaster);
                    BuildCellar15();
                }
                for(int level=0;level<5;level++)for(int bay=0;bay<6;bay++){
                    float z=-68+bay*5.2f;
                    _adventureCreateBlock("Bulwar Ikara / okno",new Vector3(side*18.45f,1.5f+level*1.85f,z),new Vector3(.06f,.8f,1.5f),((level+bay+side)%4==0)?warm:glass,false);
                }
            }
            EstateSign("BULWAR IKARA",new Vector3(0,2.3f,-38.2f),.16f,0f,true);
            for(int side=-1;side<=1;side+=2){
                var go=StreetBench("Bulwar Ikara / ławka");
                go.transform.localPosition=new Vector3(side*3.4f,0,-53);go.transform.localRotation=Quaternion.Euler(0,-side*90,0);AddModeledObstacle(go);
            }
            var lamp=LoadAdventureCharacter("Lamp");
            if(lamp!=null)for(int i=0;i<3;i++){
                var go=SpawnAdventureModel(lamp,_adventureRoot.transform,"Bulwar Ikara / latarnia",4.1f);
                go.transform.localPosition=new Vector3(i%2==0?4:-4,0,-43-i*11);AddLampObstacle(go);
                // Light supplied by the distance-managed Ikara lamp pool.
            }
            var trash=LoadAdventureCharacter("TrashBin");
            if(trash!=null){var bin=SpawnAdventureModel(trash,_adventureRoot.transform,"Bulwar Ikara / kosz",1.0f);bin.transform.localPosition=new Vector3(-4,0,-65);AddModeledObstacle(bin);}
            if((_adventureProgress.neighborhoodDiscoveries&32)==0)
                AdventureTarget("Ogłoszenie z bulwaru","estate-discovery-5","Zbadaj ogłoszenie pod latarnią.",new Vector3(3.2f,.15f,-54),new Vector3(.35f,.05f,.28f),new Color(.83f,.77f,.56f));
            BuildIkarLife();
            BuildParkDistrict();
            BuildParish();
            BuildCourtyardCinema();
            BuildKryptaInvestigation();
            BuildParkComedy();
        }

        private void BuildBiedronkaFront()
        {
            Color cream=new Color(.84f,.72f,.42f),red=new Color(.64f,.08f,.055f),glass=new Color(.13f,.23f,.27f);
            // Detached low retail volume separates human-scale storefront from 28m residential slabs.
            _adventureCreateBlock("Sklep / pawilon",new Vector3(6.8f,1.65f,-27.6f),new Vector3(3.7f,3.3f,4.0f),cream);
            _adventureCreateBlock("Sklep / czerwony pas",new Vector3(6.8f,2.78f,-29.65f),new Vector3(3.7f,.65f,.14f),red,false);
            EstateSign("BIEDRONKA",new Vector3(6.8f,2.78f,-29.74f),.22f,0f,true);
            var window=_adventureCreateBlock("Sklep / witryna",new Vector3(7.25f,1.46f,-29.67f),new Vector3(2.2f,1.55f,.08f),glass,false);
            var doorGlass=_adventureCreateBlock("Sklep / szyba wejścia",new Vector3(5.6f,1.17f,-29.67f),new Vector3(.95f,2.25f,.10f),glass,false);
            _adventureCreateBlock("Sklep / próg",new Vector3(5.6f,.06f,-30.05f),new Vector3(1.3f,.12f,.75f),new Color(.40f,.38f,.37f),false);
            EstateSign("BUŁKI  •  OSTATNIA SZTUKA",new Vector3(7.22f,1.7f,-29.78f),.11f,0f,true);
            // Glass scene, door hardware and aluminium surround are a thin
            // authored facade overlay. No new door, access point or collider.
            if(TryWorldScenery("RetailFront",new Vector3(6.8f,0,-29.65f))!=null){
                window.GetComponent<Renderer>().enabled=false;
                doorGlass.GetComponent<Renderer>().enabled=false;
            }
        }

        // A separate optional investigation: a full three-person clue chain and
        // physical garage console, with no change to the original chapter gate.
        private int _neighborStop;
        private float _neighborWait;
        private static readonly Vector3[] NeighborRoute={
            new Vector3(-6.5f,0,-40.5f),new Vector3(-7.2f,0,-43.0f),new Vector3(-4.9f,0,-42.5f)
        };
        private Material _yardPalette;
        private Renderer _garageIndicator;

        // UVs in ikara_yard.py index this strip. Each wing and door leaf uses one draw.
        private Material YardPalette()
        {
            if(_yardPalette!=null)return _yardPalette;
            var atlas=CreateAdventureTexture(new Texture2D(10,1,TextureFormat.RGBA32,false));
            atlas.wrapMode=TextureWrapMode.Clamp;
            atlas.filterMode=FilterMode.Point;
            atlas.SetPixels(new[]{
                new Color(.083f,.115f,.145f),new Color(.105f,.365f,.346f),new Color(.5f,.565f,.58f),
                new Color(.257f,.321f,.335f),new Color(.41f,.47f,.55f),new Color(.215f,.219f,.343f),
                new Color(.103f,.346f,.335f),new Color(.74f,.19f,.092f),new Color(.965f,.866f,.66f),
                new Color(.87f,.57f,.22f)});
            atlas.Apply(false,true);
            _yardPalette=new Material(Shader.Find("Standard")){name="Ikara / paleta",mainTexture=atlas};
            _yardPalette.SetFloat("_Glossiness",.23f);
            return _yardPalette;
        }

        private Transform YardProp(string part,Transform parent,Vector3 position,float yaw=0)
        {
            var source=AdventureModelMotion.FilmPart("IkaraYard",part);
            if(source==null)return null;
            var prop=Instantiate(source,parent,false);
            prop.localPosition=position;
            prop.localRotation=Quaternion.Euler(0,yaw,0);
            var mesh=prop.GetComponentInChildren<MeshRenderer>(true);
            if(part=="RollingLeaf"||part.StartsWith("Gym",System.StringComparison.Ordinal)||part.StartsWith("Pigeon",System.StringComparison.Ordinal)){
                mesh.sharedMaterial=YardPalette();
                return prop;
            }
            var slots=mesh.sharedMaterials;
            for(int i=0;i<slots.Length;i++){
                string name=slots[i].name;
                if(name.StartsWith("IkaraOak",System.StringComparison.Ordinal))
                    slots[i]=EstateMaterial(new Color(.56f,.335f,.176f),2);
                else if(name.StartsWith("IkaraPine",System.StringComparison.Ordinal))
                    slots[i]=EstateMaterial(new Color(.73f,.5f,.28f),2);
                else if(name.StartsWith("IkaraBrick",System.StringComparison.Ordinal))
                    slots[i]=EstateMaterial(new Color(.505f,.27f,.186f),0);
            }
            mesh.sharedMaterials=slots;
            return prop;
        }

        private void RefreshGarageLight()
        {
            if(_garageIndicator!=null)
                _garageIndicator.sharedMaterial=_adventureProgress.garageUnlocked
                    ?GraphicsEmissive("garage-open",new Color(.12f,.93f,.66f))
                    :GraphicsEmissive("garage-locked",new Color(.97f,.15f,.055f));
        }

        private Transform[] _shutter;
        private float _shutterTravel;
        private bool _workshopLoaded;

        private void BuildWorkshop()
        {
            if(_workshopLoaded)return;
            _workshopLoaded=true;
            var oak=new Color(.39f,.27f,.15f);
            var steel=new Color(.19f,.26f,.27f);
            var rust=new Color(.46f,.17f,.08f);
            var enamel=new Color(.88f,.76f,.39f);
            _adventureCreateBlock("Stół ślusarski",new Vector3(6.91f,.86f,-23),new Vector3(.9f,.12f,2.88f),oak);
            ApplyAdventureSurface(oak,Resources.Load<Texture2D>("Art/polyhaven_wood_planks"),
                new Vector2(.8f,2.4f),new Color(.83f,.63f,.44f),.31f,.01f);
            foreach(float z in new[]{-24.05f,-21.95f}){
                _adventureCreateBlock("Szafka narzędziowa",new Vector3(6.94f,.4f,z),new Vector3(.78f,.8f,.68f),steel);
                for(int n=0;n<3;n++){
                    _adventureCreateBlock("Szuflada",new Vector3(6.54f,.15f+n*.25f,z),new Vector3(.04f,.225f,.62f),rust,false);
                    _adventureCreateBlock("Uchwyt",new Vector3(6.5f,.19f+n*.25f,z),new Vector3(.05f,.035f,.25f),steel,false);
                }
            }
            // Same canister as in the memory, on the back corner, off the clue hitbox.
            var vacuum=GarageProp("Vacuum",_adventureRoot.transform,new Vector3(6.65f,.92f,-23.87f));
            if(vacuum!=null)vacuum.localRotation=Quaternion.Euler(0,90,0);
            GarageProp("Motor",_adventureRoot.transform,new Vector3(6.82f,.92f,-23.49f));
            BuildWorkshopClock();
            var board=_adventureCreateBlock("Tablica kluczy",new Vector3(7.43f,1.66f,-23),new Vector3(.08f,.98f,2.7f),oak,false);
            for(int i=0;i<6;i++){
                float z=-21.96f-i*.41f;
                _adventureCreateBlock("Zawieszka",new Vector3(7.37f,1.94f,z),new Vector3(.05f,.09f,.12f),enamel,false);
                EstateSign("0"+(i+1),new Vector3(7.33f,2.06f,z),.10f,90);
                if(i==2)continue;
                EstatePipe(board.transform.parent,"Klucz",new Vector3(7.32f,1.87f,z),new Vector3(7.32f,1.59f,z),.023f,steel);
                _adventureCreateBlock("Ząbek",new Vector3(7.32f,1.61f,z+.035f),new Vector3(.045f,.055f,.09f),steel,false);
            }
            // Keep the walk and the shutter path clear, including when resuming inside.
            foreach(int side in new[]{-1,1}){
                var rack=YardProp("ToolRack",_adventureRoot.transform,new Vector3(5.32f,0,-23+side*1.465f),side>0?0:180);
                if(rack==null)continue;
                var hit=rack.gameObject.AddComponent<BoxCollider>();
                hit.center=new Vector3(0,1.107f,0);
                hit.size=new Vector3(1.72f,2.214f,.393f);
            }
            if(_adventureMaterials.TryGetValue(steel,out var toolSteel)){
                toolSteel.SetFloat("_Metallic",.73f);toolSteel.SetFloat("_Glossiness",.44f);
            }
            if(_adventureMaterials.TryGetValue(rust,out var enamelPaint)){
                enamelPaint.SetFloat("_Metallic",.24f);enamelPaint.SetFloat("_Glossiness",.39f);
            }
            if(!_adventureProgress.garageProof){
                var slip=AdventureTarget("Kalka spod klucza","estate-carbon","Kalka. Sprawdź, którego klucza brakuje.",new Vector3(6.63f,.945f,-22.82f),new Vector3(.29f,.04f,.4f),enamel);
                DecorateSlip(slip.transform,1);
                _adventureClueTargets.Add(slip.GetComponent<LoboAdventureInteractable>());
            }
            AddAdventureLight(new Vector3(5.96f,2.22f,-23),new Color(1,.69f,.38f),1.85f,4.4f);
            ApplyAdventureSurface(oak,Resources.Load<Texture2D>("Art/polyhaven_wood_planks"),new Vector2(1,2),new Color(.75f,.63f,.51f),.27f,.01f);
        }

        private void MoveShutter()
        {
            if(_shutter==null || !_adventureProgress.garageUnlocked || _adventureProgress.finaleStarted)return;
            if(!_workshopLoaded)BuildWorkshop();
            if(_shutterTravel>=2.55f)return;
            _shutterTravel=_motionReduced?2.55f:Mathf.MoveTowards(_shutterTravel,2.55f,Time.unscaledDeltaTime*1.52f);
            PositionShutter();
        }

        private void PositionShutter()
        {
            for(int i=0;i<_shutter.Length;i++){
                float path=.16f+i*.32f+_shutterTravel;
                float angle=Mathf.Clamp01((path-2.04f)/.56f)*Mathf.PI*.5f;
                _shutter[i].localPosition=new Vector3(3.85f+.36f*(1-Mathf.Cos(angle))+Mathf.Max(0,path-2.6f),
                    Mathf.Min(2.04f,path)+.36f*Mathf.Sin(angle),-23);
                _shutter[i].localRotation=Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg);
            }
        }

        private int _tomaszStop;
        private static readonly Vector3[] TomaszRoute={new Vector3(6.8f,0,-108.0f),new Vector3(10.5f,0,-108.0f),new Vector3(12.0f,0,-105.8f),new Vector3(8.2f,0,-105.5f)};

        private GameObject TomaszPart(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Color color)
        {
            var part=GameObject.CreatePrimitive(type);part.name=name;
            part.transform.SetParent(parent,false);part.transform.localPosition=position;part.transform.localScale=scale;
            part.GetComponent<Renderer>().sharedMaterial=EstateMaterial(color);
            var collider=part.GetComponent<Collider>();if(collider!=null)Destroy(collider);
            return part;
        }

        private void DressTomasz(EstateActor actor)
        {
            if(actor==null||actor.root==null)return;
            var root=actor.root.transform;
            // Black skinned shirt/trousers are tinted on existing renderer slots.
            // A sculpted open coat falls from the waist with real pleats and hem;
            // it follows the hips, not a rigid capsule covering the whole person.
            Color cloth=new Color(.033f,.037f,.047f),seam=new Color(.09f,.10f,.12f),hair=new Color(.052f,.034f,.028f);
            var verts=new List<Vector3>();var tris=new List<int>();
            float[] heights={1.04f,.93f,.74f,.53f,.38f};float[] widths={.218f,.224f,.246f,.264f,.265f};float[] depths={.143f,.16f,.18f,.19f,.20f};const int segments=26;
            for(int ring=0;ring<heights.Length;ring++)for(int k=0;k<=segments;k++){
                float angle=Mathf.Lerp(19f,341f,k/(float)segments)*Mathf.Deg2Rad;
                float pleat=1f+.055f*Mathf.Sin(angle*7f)*ring/(heights.Length-1f);
                verts.Add(new Vector3(widths[ring]*Mathf.Sin(angle)*pleat,heights[ring],depths[ring]*Mathf.Cos(angle)*pleat));
            }
            for(int ring=0;ring<heights.Length-1;ring++)for(int k=0;k<segments;k++){
                int a=ring*(segments+1)+k,b=a+1,c=a+segments+1,d=c+1;
                tris.Add(a);tris.Add(c);tris.Add(b);tris.Add(b);tris.Add(c);tris.Add(d);
            }
            var mesh=new Mesh{name="Tomasz / otwarty płaszcz z fałdami"};mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();_estateMeshes.Add(mesh);
            var coat=new GameObject("Tomasz / czarny płaszcz z rozcięciem");coat.transform.SetParent(root,false);
            coat.AddComponent<MeshFilter>().sharedMesh=mesh;
            var coatRenderer=coat.AddComponent<MeshRenderer>();coatRenderer.sharedMaterial=EstateMaterial(cloth,3);
            var inner=new GameObject("Tomasz / podszewka");inner.transform.SetParent(coat.transform,false);
            var reverse=new Mesh{name="Tomasz / podszewka"};var innerVerts=new List<Vector3>();foreach(var v in verts)innerVerts.Add(new Vector3(v.x*.98f,v.y,v.z*.98f));
            reverse.SetVertices(innerVerts);var reversed=new List<int>();for(int i=0;i<tris.Count;i+=3){reversed.Add(tris[i]);reversed.Add(tris[i+2]);reversed.Add(tris[i+1]);}reverse.SetTriangles(reversed,0);reverse.RecalculateNormals();reverse.RecalculateBounds();_estateMeshes.Add(reverse);inner.AddComponent<MeshFilter>().sharedMesh=reverse;inner.AddComponent<MeshRenderer>().sharedMaterial=EstateMaterial(seam,3);
            Transform hips=null,head=null,chest=null;foreach(var t in root.GetComponentsInChildren<Transform>(true)){if(t.name=="Hips")hips=t;else if(t.name=="Head")head=t;else if(t.name=="Spine02")chest=t;}
            if(hips!=null)coat.transform.SetParent(hips,true);
            if(chest!=null){
                var lapels=new GameObject("Tomasz / klapy płaszcza");lapels.transform.SetParent(root,false);
                var lapelMesh=new Mesh{name="Tomasz / klapy"};lapelMesh.vertices=new[]{
                    new Vector3(-.14f,1.43f,.145f),new Vector3(-.045f,1.40f,.165f),new Vector3(-.06f,1.12f,.18f),new Vector3(-.12f,1.25f,.176f),
                    new Vector3(.14f,1.43f,.145f),new Vector3(.045f,1.40f,.165f),new Vector3(.06f,1.12f,.18f),new Vector3(.12f,1.25f,.176f)};
                lapelMesh.triangles=new[]{0,3,1,1,3,2,4,5,7,5,6,7};lapelMesh.RecalculateNormals();lapelMesh.RecalculateBounds();_estateMeshes.Add(lapelMesh);
                lapels.AddComponent<MeshFilter>().sharedMesh=lapelMesh;lapels.AddComponent<MeshRenderer>().sharedMaterial=EstateMaterial(seam,3);lapels.transform.SetParent(chest,true);
            }
            // Four tapered, slightly wavy locks flow from the existing rigged dark hair.
            // Keep the face clear and parent all sections to the head bone.
            if(head!=null)for(int side=-1;side<=1;side+=2){
                var lock1=FoxLoft(root,"Tomasz / długie pasmo włosów",new Vector3(side*.096f,1.58f,-.076f),
                    new[]{Vector3.zero,new Vector3(side*.019f,-.07f,-.015f),new Vector3(side*.018f,-.16f,-.022f),new Vector3(side*.033f,-.25f,-.016f)},
                    new[]{new Vector2(.067f,.051f),new Vector2(.068f,.047f),new Vector2(.047f,.039f),new Vector2(.006f,.009f)},new[]{hair,seam},(ring,k)=>k==3?1:0,12);lock1.SetParent(head,true);
                var lock2=FoxLoft(root,"Tomasz / włosy na karku",new Vector3(side*.045f,1.61f,-.12f),
                    new[]{Vector3.zero,new Vector3(side*.012f,-.08f,-.024f),new Vector3(side*.02f,-.19f,-.026f),new Vector3(side*.025f,-.27f,-.017f)},
                    new[]{new Vector2(.065f,.052f),new Vector2(.059f,.05f),new Vector2(.043f,.041f),new Vector2(.007f,.009f)},new[]{hair},(ring,k)=>0,12);lock2.SetParent(head,true);
            }
        }

        private void BuildTomasz()
        {
            EstateActorAt("Sasiad","estate-tomasz","Tomasz C.",TomaszRoute[0],1.77f);
            _tomaszStop=1;
            if(_estateActors.TryGetValue("estate-tomasz",out var actor))DressTomasz(actor);
            if(!_adventureProgress.tomaszQuestDone)
            {
                var pistol=AdventureTarget("Zgubiony pistolet Tomasza","estate-tomasz-pistol",
                    "Kluska może wywęszyć zgubę Tomasza przy ławce.",
                    new Vector3(7.25f,.13f,-102.8f),new Vector3(.44f,.13f,.24f),new Color(.12f,.15f,.17f));
                pistol.SetActive(_adventureProgress.tomaszQuestStarted);
                var targetRenderer=pistol.GetComponent<Renderer>();if(targetRenderer!=null)targetRenderer.enabled=false;
                var metal=new Color(.12f,.15f,.17f);
                TomaszPart(pistol.transform,"Pistolet / korpus rekwizytu",PrimitiveType.Cube,new Vector3(0,.09f,0),new Vector3(.34f,.075f,.12f),metal);
                TomaszPart(pistol.transform,"Pistolet / chwyt rekwizytu",PrimitiveType.Cube,new Vector3(-.09f,.015f,.015f),new Vector3(.11f,.17f,.12f),new Color(.065f,.075f,.08f));
                _adventureClueTargets.Add(pistol.GetComponent<LoboAdventureInteractable>());
            }
        }

        private void UpdateTomasz()
        {
            if(!_estateActors.TryGetValue("estate-tomasz",out var actor)||actor.root==null||_adventurePlayer==null)return;
            var t=actor.root.transform;
            if(!_adventureProgress.tomaszQuestStarted&&!_adventureProgress.tomaszQuestDone&&Vector3.Distance(t.position,_adventurePlayer.transform.position)<4f)
            {
                if(LoboAdventureRules.StartTomaszPistolQuest(_adventureProgress))
                {
                    foreach(var clue in _adventureClueTargets)if(clue!=null&&clue.Id=="estate-tomasz-pistol")clue.gameObject.SetActive(true);
                    SetAdventureStatus("Tomasz C. zgubił pistolet. Kluska może wywęszyć go przy ławce.");SaveAdventureProgress();
                }
            }
            if(_adventureRadioOpen||Vector3.Distance(t.position,_adventurePlayer.transform.position)<2.3f){actor.motion?.Locomotion("idle");return;}
            var delta=TomaszRoute[_tomaszStop]-t.localPosition;
            if(delta.sqrMagnitude<.04f){_tomaszStop=(_tomaszStop+1)%TomaszRoute.Length;return;}
            t.localPosition=Vector3.MoveTowards(t.localPosition,TomaszRoute[_tomaszStop],2.1f*Time.unscaledDeltaTime);
            t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.LookRotation(delta.normalized),6*Time.unscaledDeltaTime);
            actor.motion?.Locomotion("run");
        }

        private void BuildNeighborhoodCharacters()
        {
            EstateActorAt("Bombel","estate-bombel","Bombel",new Vector3(-10.0f,0,-48.7f),1.79f);
            EstateActorAt("Sasiad","estate-neighbor","Sąsiad z góry",NeighborRoute[0],1.77f);
            EstateActorAt("Michal","estate-michal","Michał",new Vector3(6.6f,0,-63.3f),1.81f);
            _motherStop=1;_motherWait=Time.unscaledTime+9;
            _neighborStop=1;_neighborWait=Time.unscaledTime+3f;
            BuildTomasz();
            Color wall=new Color(.37f,.37f,.33f),steel=new Color(.19f,.26f,.27f),roof=new Color(.13f,.15f,.16f),wood=new Color(.39f,.27f,.15f);
            _adventureCreateBlock("Garaż / tylna ściana",new Vector3(7.6f,1.3f,-23.0f),new Vector3(.20f,2.6f,3.8f),wall);
            _adventureCreateBlock("Garaż / ściana północna",new Vector3(5.75f,1.3f,-21.2f),new Vector3(3.9f,2.6f,.20f),wall);
            _adventureCreateBlock("Garaż / ściana południowa",new Vector3(5.75f,1.3f,-24.8f),new Vector3(3.9f,2.6f,.20f),wall);
            _adventureCreateBlock("Garaż / dach",new Vector3(5.75f,2.7f,-23),new Vector3(4.0f,.20f,4.0f),roof);
            _workshopLoaded=false;
            YardProp("GarageTrim",_adventureRoot.transform,new Vector3(3.85f,0,-23),90);
            _shutter=new Transform[7];
            for(int i=0;i<7;i++){
                var segment=_adventureCreateBlock("Garaż / segment",Vector3.zero,new Vector3(.1f,.309f,3.2f),steel);
                _shutter[i]=segment.transform;
                if(YardProp("RollingLeaf",segment.transform,Vector3.zero,90)==null)continue;
                segment.GetComponent<BoxCollider>().size=segment.transform.localScale;
                segment.transform.localScale=Vector3.one;
                segment.GetComponent<Renderer>().enabled=false;
            }
            _shutterTravel=_adventureProgress.garageUnlocked?2.55f:0;
            PositionShutter();
            if(_adventureProgress.garageUnlocked)BuildWorkshop();
            EstateSign("GARAŻ MICHAŁA",new Vector3(3.642f,2.425f,-23),.123f,90);
            FxPart(_adventureRoot.transform,"Garaż / świetlówka",PrimitiveType.Cube,new Vector3(3.475f,2.593f,-23),
                new Vector3(.084f,.043f,1.524f),GraphicsEmissive("garage-lamp",new Color(1,.79f,.51f)));
            var garageTable=_adventureCreateBlock("Garaż / stolik",new Vector3(3.20f,.43f,-21.6f),new Vector3(.75f,.86f,.55f),wood);
            var stand=YardProp("YardStand",_adventureRoot.transform,new Vector3(3.2f,0,-21.6f),90);
            if(stand!=null){
                stand.localScale=new Vector3(.55f/.75f,.86f/.70f,.75f/.45f);
                garageTable.GetComponent<Renderer>().enabled=false;
            }
            var lockBox=AdventureTarget("Skrzynka Michała","estate-garage","Zamek szyfrowy: odczytaj cztery cyfry z zeznań.",
                new Vector3(3.20f,.97f,-21.6f),new Vector3(.49f,.22f,.40f),steel);
            if(YardProp("LockBox",_adventureRoot.transform,lockBox.transform.localPosition,90)!=null){
                lockBox.GetComponent<Renderer>().enabled=false;
                _garageIndicator=FxPart(_adventureRoot.transform,"Zamek / kontrolka",PrimitiveType.Cube,
                    new Vector3(2.932f,1.04f,-21.44f),new Vector3(.026f,.033f,.066f),null).GetComponent<Renderer>();
                RefreshGarageLight();
            }
            AddAdventureLight(new Vector3(3.65f,2.6f,-23),new Color(1f,.72f,.42f),.65f,5.5f);
        }

        private bool TryNeighborhoodInteraction(string id)
        {
            if(id=="estate-tomasz-pistol"){
                if(_adventureKluska==null||_adventureFocus==null||Vector3.Distance(_adventureKluska.transform.position,_adventureFocus.transform.position)>3.15f)
                {SetAdventureStatus("Poczekaj, aż Kluska podejdzie do śladu i potwierdzi zapach.");return true;}
                if(LoboAdventureRules.RecoverTomaszPistol(_adventureProgress))
                {
                    _adventureFocus.gameObject.SetActive(false);_kluskaMotion?.OneShot("wag-tail",1f);_audio?.PlayStamp();
                    SetAdventureStatus("Kluska znalazła zgubę Tomasza. On już sprawdza, czy da się odzyskać honor po zgubieniu własnych rzeczy.");
                    SaveAdventureProgress();
                }
                return true;
            }
            if(id=="estate-tomasz"){
                OpenEstateDialogue("Tomasz C.","W czarnym płaszczu łatwo zgubić cierpliwość, ale pistolet? Ten mi wcięło przy ławce. Pomożesz mi go znaleźć? Największy huk i tak robi komisja.",
                    new[]{"Kluska sprawdzi trop.","Jakie zawody?"},choice=>{
                    if(choice==0){SetAdventureStatus(_adventureProgress.tomaszQuestDone?"Kluska odzyskała pistolet. Tomasz ma już tylko problem z protokołem.":"Zgubiłem pistolet przy ławce. Daj Klusce chwilę, niech sprawdzi zapach.");return true;}
                    SetAdventureStatus("Bieg po zgodę na bieg. Rekord trasy to trzy pieczątki i dwa wnioski.");return false;
                });return true;
            }
            if(id=="estate-bombel"){
                if(TryStartCharacterFilm(id))return true;
                if((_adventureProgress.neighborhoodClues&LoboAdventureRules.NeighborhoodBombel)!=0&&_adventureProgress.ikarClues!=0)return TryIkarInteraction("estate-ikar-bombel");
                _estateActors[id].motion?.OneShot("wave",.8f);
                OpenEstateDialogue("Bombel","Bombel jestem, z Górki. Mówią na mnie zero pięć, bo w tej rodzinie tradycję mierzyło się w litrach.",
                    new[]{"Gdzie poszedł Piotr?","Zero pięć to numer bloku?","Pokaż mi konkretny trop.","Dlaczego siedzisz akurat tutaj?"},choice=>{
                    if(choice==3){SetAdventureStatus(_adventureProgress.tramBellStage==3?
                        "Przystanek na żądanie. Jak Jurek zadzwoni, przesuwam się o pół ławki.":
                        "Z tej ławki widzę garaż i własny balkon. Jak żona wychodzi na balkon, ja już jestem w drodze do domu.");return false;}
                    if(choice==1){SetAdventureStatus("Pół litra czystej, Asiu. Numer bloku pamiętam tylko na trzeźwo, więc nie będę strzelał.");return false;}
                    if(choice==0){SetAdventureStatus("U Michała. Wszedł z butelką, wyszedł z kwitkiem. Pierwszy raz widziałem, żeby ktoś dostał paragon za wizytę u kolegi.");return false;}
                    LoboAdventureRules.RecordNeighborhoodClue(_adventureProgress,LoboAdventureRules.NeighborhoodBombel);
                    SetAdventureStatus("Pół litra czystej. Zero przecinek pięć. Michał ma zamek bez przecinka, więc zacznij od 05.");return true;});
                return true;
            }
            if(id=="estate-neighbor"){
                _estateActors[id].motion?.OneShot("wave",.8f);
                OpenEstateDialogue("Sąsiad z góry","Ciszej, pani Asiu, właśnie usypiam wiertarkę. Jak się obudzi, to do szóstej będziemy wiercić.",
                    new[]{"Co zapisałeś przy garażu?","Czy wiesz, że jest noc?","Co oznacza twój kod ENIGMA?"},choice=>{
                    if(choice==2){SetAdventureStatus("Sąsiad: parter to plus, piąte piętro to minus. W windzie mówię tylko co trzeci wyraz, bo ściany mają Bluetooth. Zrozumie mnie pani za siedem remontów.");return false;}
                    if(choice==1){SetAdventureStatus("Sąsiad: noc to pojęcie umowne. Mój remont jest poza czasem.");return false;}
                    LoboAdventureRules.RecordNeighborhoodClue(_adventureProgress,LoboAdventureRules.NeighborhoodNeighbor);
                    SetAdventureStatus("Sąsiad: zegar na skrzynce zatrzymał się na siedemnastej minucie. Druga część: 17.");return true;});
                return true;
            }
            if(id=="estate-michal"){
                if(TryStartCharacterFilm(id))return true;
                if((_adventureProgress.neighborhoodClues&LoboAdventureRules.NeighborhoodMichal)!=0&&_adventureProgress.ikarClues!=0)return TryIkarInteraction("estate-ikar-michal");
                _estateActors[id].motion?.OneShot("clapping",.6f);
                OpenEstateDialogue("Michał","Piotr wyszedł stąd z tajemniczym kwitkiem. Zostawił kopię w skrzynce. Zamek działa lepiej niż osiedlowy domofon.",
                    new[]{"Jak otworzyć skrzynkę?","Co robił Piotr w garażu?","Jak się trzyma odkurzacz?"},choice=>{
                    if(choice==2){SetAdventureStatus(_adventureProgress.clockRunning?
                        "Zegar działa, odkurzacz chodzi. Jak jeszcze ruszę pralkę, będę miał w garażu całą filharmonię.":
                        "Silniczek po pradziadku. Wciąga kurz, monety i pierwsze sześć lat małżeństwa. Obrączkę oddał.");return false;}
                    if(choice==1){SetAdventureStatus("Pomagał wyjąć kwit z odkurzacza. Wziął oryginał. Kopię schowałem, bo znam życie i system reklamacji.");return false;}
                    LoboAdventureRules.RecordNeighborhoodClue(_adventureProgress,LoboAdventureRules.NeighborhoodMichal);
                    SetAdventureStatus("Michał: cztery cyfry. Najpierw pojemność Bombla bez przecinka, potem minuty z zegara. Popytaj pozostałych.");return true;});
                return true;
            }
            if(id=="estate-carbon"){
                var slip=_adventureFocus.gameObject;
                OpenEstateDialogue("Odbitka z warsztatu","Michał chowa kalkę w szufladzie o numerze brakującego klucza. Obejrzyj sześć haczyków nad blatem.",
                    new[]{"Szuflada 05","Szuflada 03","Szuflada 02"},i=>{
                        if(!LoboAdventureRules.SecureCarbon(_adventureProgress,i==1?3:i==0?5:2)){
                            SetAdventureStatus("Puste. Spójrz na trzpienie pod żółtymi zawieszkami.");return false;}
                        slip.SetActive(false);_audio?.PlayStamp();
                        SetAdventureStatus("Na kalce widać potrącenia z całego bloku. Przy Piotrze dopisek: «godzina gratis dla urzędu».");return true;});
                return true;
            }
            if(id!="estate-garage")return false;
            if(_adventureProgress.garageUnlocked){SetAdventureStatus("Brama jest otwarta. Wejdź do środka i sprawdź stół.");return true;}
            if((_adventureProgress.neighborhoodClues&LoboAdventureRules.NeighborhoodAll)!=LoboAdventureRules.NeighborhoodAll){
                SetAdventureStatus("Brak tropów do szyfru. Poszukaj Bombla i Michała na Bulwarze Ikara, a sąsiada przy przejściu.");return true;}
            OpenEstateDialogue("Skrzynka Michała","Najpierw pojemność z opowieści Bombla bez przecinka. Potem minuty z zegara.",
                new[]{"0517","1705","0521"},choice=>{
                if(!LoboAdventureRules.UnlockGarage(_adventureProgress,choice)){
                    SetAdventureStatus("Zamek nie puścił. Sprawdź kolejność w notatniku.");return false;}
                RefreshGarageLight();
                _audio?.PlayStamp();SetAdventureStatus("Brama ruszyła. Kluska łapie zapach przy stole.");return true;});
            return true;
        }
        private static readonly Vector3[] MotherRoute={
            new Vector3(-13.8f,0,-56.9f),new Vector3(-12.4f,0,-56.9f),new Vector3(-12.4f,0,-59.4f),new Vector3(-13.8f,0,-59.4f)
        };
        private static readonly Vector3[] CourierRoute={
            new Vector3(-14.1f,0,-64.2f),new Vector3(-14.1f,0,-61.5f),new Vector3(-13.4f,0,-61.5f),new Vector3(-13.4f,0,-64.2f)
        };
        private int _motherStop;
        private float _motherWait;
        private void UpdateNeighborhoodCharacters(){
            UpdateIkarWalker("estate-neighbor",NeighborRoute,ref _neighborStop,ref _neighborWait,.95f);
            UpdateIkarWalker("estate-mother",MotherRoute,ref _motherStop,ref _motherWait,.84f);
            UpdateIkarWalker("estate-courier",CourierRoute,ref _estateCourierStop,ref _estateCourierWait,1.15f);
        }

        private bool TryEstateDetailInteraction(string id)
        {
            if(id=="estate-secret")
            {
                if(_adventureKluska==null||_adventureFocus==null||Vector3.Distance(_adventureKluska.transform.position,_adventureFocus.transform.position)>3.15f)
                {SetAdventureStatus("Kluska musi podejść do dziwnego papierka.");return true;}
                if(LoboAdventureRules.DiscoverEstateSecret(_adventureProgress)){
                    _kluskaMotion?.OneShot("eat",1.1f);_audio?.PlayStamp();
                    SetAdventureStatus("Paragon 0000. Zakupiono godzinę, wydano zero minut. Reklamacje przyjmuje kurier Zenek.");
                    _adventureFocus.gameObject.SetActive(false);
                }
                else SetAdventureStatus("Sekret już odkryty.");
                return true;
            }
            if(id=="estate-courier"){
                if(_estateActors.TryGetValue(id,out var courier))courier.motion?.OneShot("wave",.75f);
                if(_adventureProgress.estateSecretFound&&!_adventureProgress.courierStamped&&(_adventureProgress.defeatedMask&1)==0){
                    OpenEstateDialogue("Zenek • reklamacje","Paragon na godzinę? Technik ze stacji czeka na nią od osiemdziesiątego szóstego. Wtedy jeszcze rzucał własny cień.",
                        new[]{"Podbij zwrot dla technika.","Kto ukradł mu godzinę?","Zostawię sobie paragon."},choice=>{
                            if(choice==1){SetAdventureStatus("Zenek: Kadry. Z piątku wycięły godzinę, żeby starczyło na poniedziałek.");return false;}
                            if(choice==2){SetAdventureStatus("Zenek: Jak się rozmyślisz, szukaj mnie między koszem a awizem.");return true;}
                            if(!LoboAdventureRules.StampReceipt(_adventureProgress))return false;
                            _audio?.PlayStamp();SetAdventureStatus("Zwrot podbity. Otwórz torbę przy Cieniu technika na stacji.");return true;});
                    return true;
                }
                if(_adventureProgress.courierStamped){
                    SetAdventureStatus((_adventureProgress.releasedMask&1)!=0?"Zenek: Technik wsiadł do tramwaju. Skasował bilet sprzed denominacji.":"Zenek: Paragon masz. Jeszcze tylko podpis Cienia technika i po sprawie.");return true;}
                OpenEstateDialogue("Kurier Zenek","Mam dostawę do klatki 4, ale na domofonie jest tylko numer komisji śledczej i jedno tajemnicze „nie działa”.",
                    new[]{"Czy widziałeś Piotra?","Co jest w tej torbie?"},choice=>{
                    if(choice==0){SetAdventureStatus("Zenek: Piotra nie widziałem. Ale Kluska coś węszyła przy koszu obok placu.");return true;}
                    SetAdventureStatus("To nie torba. To przenośne biuro reklamacji. Zamek jest na zwolnieniu.");return false;});
                return true;
            }
            if(id=="estate-clock")
            {
                _adventureProgress.estateClockSeen=true;
                SetAdventureStatus("Zegar przy huśtawce zgadza się z godziną 19:10. Monitoring Wieśka spieszył pięć minut.");
                return true;
            }
            if(id!="estate-mother")return false;
            if(_estateActors.TryGetValue(id,out var actor))actor.motion?.OneShot("wave",.9f);
            OpenEstateDialogue("Teściowa Joanny",LoboAdventureRules.EstateMotherLine,
                new[]{"Czy dzwonił do mamy?","Kiedyś też tak znikał?"},choice=>{
                    if(choice==0){_adventureProgress.estateMotherSeen=true;SetAdventureStatus("Teściowa: na placu widziałam go koło 19:10. Sprawdź zegar przy huśtawce; Wiesiek ma swoje czasy.");return true;}
                    SetAdventureStatus("Raz wyszedł po baterie do pilota. Wrócił z czajnikiem, psem sąsiada i trzema paragonami.");return false;
                });
            return true;
        }

        private int _estateCourierStop;
        private float _estateCourierWait;
        private void UpdateEstateSwing()
        {
            if(_estateSwing!=null)_estateSwing.localRotation=Quaternion.Euler(_motionReduced?0:Mathf.Sin(Time.unscaledTime*1.25f)*7.5f,0,0);
        }

        private void LayoutAdventureViewport()
        {
            bool touch=AdventureTouchDevice();
            // The adventure is a full-screen viewport, not a document menu.
            // Cap oversized menu presets relative to the browser's CSS viewport.
            float render=WebViewportScale();
            if(touch)_panelSettings.scale=Mathf.Min(_panelSettings.scale,render*LoboAdventureRules.HudScale(Screen.width/render,Screen.height/render));
            LayoutAdventureHeader();LayoutAdventureMap();
            bool landscape=NW>NH*1.16f;
            _adventureTouchMode=touch;
            float stick=Mathf.Clamp(Mathf.Min(NW*.225f,NH*.235f),66f,98f);
            float width=Mathf.Max(1,NW-12);
            if(_adventureMissionPanel!=null)_adventureMissionPanel.style.width=LoboAdventureUiRules.MissionWidth(NW,NH);
            if(_adventureStatusPanel!=null){
                float missionHeight=_adventureMissionPanel!=null?_adventureMissionPanel.resolvedStyle.height:42;
                if(float.IsNaN(missionHeight)||missionHeight<1)missionHeight=42;
                _adventureStatusPanel.style.top=landscape?0:missionHeight+5;
                _adventureStatusPanel.style.maxWidth=landscape?Mathf.Min(425,width*.51f):Mathf.Min(450,width);
            }
            if(_adventurePromptPanel!=null){
                float inset=touch&&landscape?stick+9:0;
                _adventurePromptPanel.style.left=inset;_adventurePromptPanel.style.right=inset;
                _adventurePromptPanel.style.bottom=touch?(landscape?4f:stick+7):12;
                if(_adventurePrompt!=null)_adventurePrompt.style.maxWidth=Mathf.Max(90,Mathf.Min(360,width-inset*2));
            }
            if(_adventureActionRow!=null){
                float space=width-(touch&&landscape?(stick+9)*2:0);
                bool tight=space<355;
                foreach(var control in new[]{_adventureInteractControl,_petControl,_adventureTorchControl,_adventureStrikeControl,_adventureDodgeControl}){
                    if(control==null)continue;
                    control.style.fontSize=tight?11:12;
                    control.style.paddingLeft=control.style.paddingRight=tight?5:9;
                    control.style.height=control.style.minHeight=touch?42:36;
                }
            }
            if(_adventureMobileControls!=null)_adventureMobileControls.style.display=touch?DisplayStyle.Flex:DisplayStyle.None;
            if(_adventureMoveStick!=null)_adventureMoveStick.style.width=_adventureMoveStick.style.height=stick;
            if(_adventureLookStick!=null)_adventureLookStick.style.width=_adventureLookStick.style.height=stick;
            if(_office!=null&&_shot==Interlude.None&&_streetBoom<=0)_office.fieldOfView=LoboAdventureRules.StreetLens(NW/Mathf.Max(NH,1));
            if(!touch)ResetAdventureTouch();
        }

        private void RefreshAdventureViewport()
        {
            if(_width!=Screen.width || _height!=Screen.height || Mathf.Abs(WebViewportScale()-_lastRenderScale)>.015f)
            {
                if(!LoboAdventureRules.SameLogicalViewport(_width,_height,_lastRenderScale,Screen.width,Screen.height,WebViewportScale()))
                    ResetAdventureTouch();
                ScalePanel();LayoutAdventureViewport();
            }
        }

        private void ClearEstateScenery()
        {
            ClearDetailCells();
            _benchPattern=null;_estateLampSockets.Clear();
            _pressureHand=_cellarDetails=null;_pressureSignal=null;
            _pressureCold=_pressureHot=_pressureSafe=null;
            _tideVeil?.RemoveFromHierarchy();_tideVeil=null;_tideStone=null;
            for(int i=0;i<3;i++){_tideWheels[i]=null;_tideNeedles[i]=null;}
            foreach(var mesh in _estateMeshes)if(mesh!=null)Destroy(mesh);
            _scaleNeedle=null;_scaleLamp=null;_scaleGreen=_scaleAmber=null;_parishPad=null;
            if(_yardPalette!=null)Destroy(_yardPalette);
            _yardPalette=null;_garageIndicator=null;
            _shutter=null;_workshopLoaded=false;
            ClearPawTrail();_pawMesh=null;_pawSurface=null;_pawVertices=_pawStamp=null;
            _estateMeshes.Clear();_estateBatch.Clear();_estateDetailTextures.Clear();_estateDetailNormalTextures.Clear();_estateSwing=null;
            _adventureMissionPanel=_adventurePromptPanel=_adventureStatusPanel=_adventureMobileControls=null;
            _adventureMoveStick=_adventureLookStick=null;_adventureStickResets.Clear();
            _petControl=null;_petUntil=0;
            _adventureHeader=null;_adventureHeaderTitle=null;_adventureJournalControl=_adventureExitControl=null;
        }
    }
}
