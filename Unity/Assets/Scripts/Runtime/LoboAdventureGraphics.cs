using System.Collections.Generic;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    /// <summary>
    /// Zero-byte-overhead procedural visuals for the 3D Adventure &amp; Menu:
    /// Wrocław night sky dome with stars, full moon, Sky Tower skyline silhouette,
    /// volumetric-style lamp cones, cars, bus stop, recycling dumpsters, bicycles,
    /// fairy string lights, animated steam, fireflies, pond ducks, and glowing clues.
    /// </summary>
    public sealed partial class LoboUnityShell
    {
        private readonly List<Mesh> _menuSkyMeshes=new List<Mesh>();
        private readonly List<GameObject> _skyDomes = new List<GameObject>();
        private readonly List<Transform> _pondDucks = new List<Transform>();
        private readonly List<Light> _stationBlinkLights = new List<Light>();
        private ParticleSystem _ambientMotes;
        private Transform _beaconSpin;
        private Transform _focusRing;
        private TextMesh _queueDisplay;
        private int _queueDisplayTick;
        private float _queueDisplayAt;
        private readonly System.Collections.Generic.List<Light> _estatePoolLights=new System.Collections.Generic.List<Light>();
        private float _estatePoolRefreshAt,_windNext;
        private Texture2D _moteFalloff;
        private Mesh _rotorMesh;
        private sealed class EstateLampHalo
        {
            public Light light;
            public Transform billboard;
            public MeshRenderer renderer;
        }
        private readonly List<EstateLampHalo> _estateLampHalos=new List<EstateLampHalo>(7);
        private Material _streetHaloMaterial,_parkWaterMaterial,_retailGlassMaterial;
        private MaterialPropertyBlock _streetHaloProps;
        private float _parkWaterNext;

        private Light _nearLampA,_nearLampB,_nearLampC;
        // Only selected lights and their fading predecessors need per-frame work.
        private readonly List<Light> _litStreet=new List<Light>(6);
        private readonly List<EstateLampHalo> _litHalos=new List<EstateLampHalo>(3);
        private bool SelectedStreetLight(Light light)=>light==_nearLampA||light==_nearLampB||light==_nearLampC;

        private void SelectStreetLights(Light a,Light b,Light c)
        {
            if(a==_nearLampA&&b==_nearLampB&&c==_nearLampC)return;
            _nearLampA=a;_nearLampB=b;_nearLampC=c;
            Add(a);Add(b);Add(c);
            foreach(var halo in _litHalos)if(halo.renderer!=null)halo.renderer.enabled=false;
            _litHalos.Clear();
            foreach(var halo in _estateLampHalos)
                if(halo.light!=null&&SelectedStreetLight(halo.light))_litHalos.Add(halo);

            void Add(Light light){
                if(light!=null&&!_litStreet.Contains(light))_litStreet.Add(light);
            }
        }

        private readonly List<Transform> _washing=new List<Transform>(3);
        private readonly List<Transform> _fans=new List<Transform>(4);

        // A two-sided pleated surface hangs from the line. Moving only the top
        // pivot keeps the clips fixed, without a cloth solver or per-frame mesh edits.
        private void AddLaundry(Transform root,float x,float width,float height,Color tint,bool shirt)
        {
            var cloth=new GameObject(shirt?"Suszarnia / koszula":"Suszarnia / ręcznik");
            var anchor=cloth.transform;anchor.SetParent(root,false);
            anchor.localPosition=new Vector3(x,2.15f,-22.5f);
            const int cols=13,rows=9,count=cols*rows;
            var vertices=new Vector3[count*2];var uv=new Vector2[count*2];
            var triangles=new int[(cols-1)*(rows-1)*12];
            int write=0;
            for(int y=0;y<rows;y++)for(int i=0;i<cols;i++){
                float u=i/(cols-1f),v=y/(rows-1f);
                float cut=shirt?(y==0?.58f:y<=2?1:.64f):1;
                float fold=Mathf.Sin(u*19+.65f*v)+.45f*Mathf.Cos(u*31-v);
                int k=y*cols+i;
                vertices[k]=vertices[k+count]=new Vector3((u-.5f)*width*cut,-height*v+.01f*v*fold,v*(.036f*fold+.04f*v));
                uv[k]=uv[k+count]=new Vector2(u,1-v);
                if(y==0||i==0)continue;
                int a=k-cols-1,b=k-cols,c=k-1;
                triangles[write++]=a;triangles[write++]=b;triangles[write++]=c;
                triangles[write++]=c;triangles[write++]=b;triangles[write++]=k;
                triangles[write++]=a+count;triangles[write++]=c+count;triangles[write++]=b+count;
                triangles[write++]=c+count;triangles[write++]=k+count;triangles[write++]=b+count;
            }
            var mesh=new Mesh{name=cloth.name,vertices=vertices,uv=uv,triangles=triangles};
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();_estateMeshes.Add(mesh);
            cloth.AddComponent<MeshFilter>().sharedMesh=mesh;
            cloth.AddComponent<MeshRenderer>().sharedMaterial=EstateMaterial(tint,3);
            _washing.Add(anchor);
            foreach(float side in new[]{-1f,1f})
                FxPart(root,"Klamerka",PrimitiveType.Cube,anchor.localPosition+Vector3.right*(side*width*.24f),
                    new Vector3(.023f,.083f,.028f),EstateMaterial(new Color(.65f,.43f,.23f),2));
        }

        private void TickCourtyardWind(float now,Vector3 player)
        {
            if(_motionReduced||now<_windNext)return;
            _windNext=now+(IsCompactDevice?.05f:.033f);
            // Player and rotors use world space. The laundry anchor is estate-local.
            if((_adventureRoot.transform.TransformPoint(new Vector3(-6,1,-29))-player).sqrMagnitude>625)return;
            float gust=5f+3.4f*Mathf.Sin(now*.73f);
            for(int i=0;i<_washing.Count;i++){
                float phase=now*1.95f-i*.52f;
                _washing[i].localRotation=Quaternion.Euler(gust*Mathf.Sin(phase)+1.4f*Mathf.Sin(phase*2.7f),0,0);
            }
            foreach(var rotor in _fans){
                if((rotor.position-player).sqrMagnitude<155)
                    rotor.localRotation=Quaternion.Euler(now*112,0,0);
            }
        }


        private Material GraphicsEmissive(string key, Color color, float emissionScale = 1.4f)
        {
            Color lookup = new Color(color.r, color.g, color.b, 0.91f);
            if (_adventureMaterials.TryGetValue(lookup, out var existing) && existing != null) return existing;
            var mat = new Material(Shader.Find("Standard")) { name = "LOBO / fx / " + key, color = color };
            mat.SetFloat("_Glossiness", 0.35f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emissionScale);
            _adventureMaterials[lookup] = mat;
            return mat;
        }

        private GameObject FxPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null, bool solid = false)
        {
            var go = GameObject.CreatePrimitive(type);
            // Effects and decorative details stay nonphysical. Opt in only on
            // actual solid geometry, never on a sky dome, halo or water effect.
            var c = go.GetComponent<Collider>();
            if (c != null && !solid) { c.enabled = false; Destroy(c); }
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if(!solid)MarkSmallDecoration(go,scale);
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            if(!solid&&r!=null&&(mat==_streetHaloMaterial||type==PrimitiveType.Quad))
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>
        /// Builds a dramatic twilight-indigo Wrocław night sky dome with stars,
        /// glowing moon, distant wielka płyta blocks, cathedral spires, and Sky Tower.
        /// </summary>
        private void BuildWroclawSkyDome(Transform parent, Vector3 localCenter, float radius = 128f, bool isMenu = false)
        {
            var sky = new GameObject(isMenu ? "Menu / Wrocław niebo nocą" : "LOBO / Wrocław niebo nocą");
            sky.transform.SetParent(parent, false);
            sky.transform.localPosition = localCenter;
            _skyDomes.Add(sky);

            // Gradient dome cylinder (single-sided inner shell using Unlit/Texture or Standard emissive)
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            // Destroy is deferred; the controller is initialized in the same frame.
            // Disable before scaling, otherwise the 135 m sphere ejects Joanna to the horizon.
            var skyCollider = dome.GetComponent<Collider>();
            if (skyCollider != null) { skyCollider.enabled = false; Destroy(skyCollider); }
            dome.name = "Kopuła nieba";
            dome.transform.SetParent(sky.transform, false);
            dome.transform.localScale = Vector3.one * (radius * 2f);
            // Flip normals inward so the camera inside sees the night sky gradient!
            var mf = dome.GetComponent<MeshFilter>();
            var srcMesh = Instantiate(mf.sharedMesh);
            var tris = srcMesh.triangles;
            for (int i = 0; i < tris.Length; i += 3)
            {
                int tmp = tris[i + 1];
                tris[i + 1] = tris[i + 2];
                tris[i + 2] = tmp;
            }
            srcMesh.triangles = tris;
            srcMesh.RecalculateNormals();
            mf.sharedMesh = srcMesh;
            var ownedMeshes=isMenu?_menuSkyMeshes:_estateMeshes;
            ownedMeshes.Add(srcMesh);
            // Keep the entire moving backdrop inside the 90 m gameplay frustum.
            if(!isMenu)sky.transform.localScale=Vector3.one*(80f/radius);

            Texture2D skyTex = isMenu
                ? AdventureMenuTexture(LoboTextures.CreateSkyGradient(64, 128))
                : CreateAdventureTexture(LoboTextures.CreateSkyGradient(64, 128));
            var skyShader = Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");
            var skyMat = new Material(skyShader) { name = "LOBO / sky gradient", mainTexture = skyTex };
            if (skyShader.name == "Standard")
            {
                skyMat.EnableKeyword("_EMISSION");
                skyMat.SetColor("_EmissionColor", Color.white);
                skyMat.SetTexture("_EmissionMap", skyTex);
            }
            dome.GetComponent<Renderer>().sharedMaterial = skyMat;
            dome.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dome.GetComponent<Renderer>().receiveShadows = false;
            if (isMenu) _adventureMenuMaterials.Add(skyMat);
            else _adventureMaterials[new Color(0.03f, 0.05f, 0.11f, 0.99f)] = skyMat;

            // Moon + soft halo
            var moonMat = new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Standard")) { color = new Color(1f, 0.94f, 0.80f) };
            if(isMenu)_adventureMenuMaterials.Add(moonMat);
            else _adventureMaterials[new Color(1f, 0.94f, 0.8f, 0.99f)] = moonMat;
            Vector3 moonPos = new Vector3(-28f, 52f, 88f);
            var moon=FxPart(sky.transform,"Księżyc",PrimitiveType.Sphere,moonPos,Vector3.one*8.5f,moonMat);
            moon.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var haloShader=Shader.Find("Sprites/Default");
            if(haloShader!=null&&haloShader.isSupported){
                var falloff=LoboTextures.CreateStreetHalo(64);
                var haloMat=new Material(haloShader){mainTexture=isMenu?AdventureMenuTexture(falloff):CreateAdventureTexture(falloff),
                    color=new Color(.92f,.85f,.68f,.36f)};
                if(isMenu)_adventureMenuMaterials.Add(haloMat);
                else _adventureMaterials[new Color(.95f,.86f,.65f,.24f)]=haloMat;
                FxPart(sky.transform,"Poświata księżyca",PrimitiveType.Quad,moonPos+moonPos.normalized*5,
                    Vector3.one*29f,haloMat,Quaternion.LookRotation(moonPos.normalized));
            }

            // One inward-facing diamond per star, in one draw.
            var starMat = new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Standard")) { color = new Color(0.92f, 0.95f, 1f) };
            if (isMenu) _adventureMenuMaterials.Add(starMat);
            else _adventureMaterials[new Color(0.92f, 0.95f, 1f, 0.99f)] = starMat;
            void SkyMesh(string name,Mesh mesh,Material mat){
                ownedMeshes.Add(mesh);
                var batch=new GameObject(name);batch.transform.SetParent(sky.transform,false);
                batch.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=batch.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            }
            int starCount = isMenu ? 55 : 70;
            var stars=new Vector3[starCount*4];var indices=new int[starCount*6];
            for (int i = 0; i < starCount; i++)
            {
                float yaw = (i * 137.508f) * Mathf.Deg2Rad;
                float elev = Mathf.Lerp(0.18f, 0.78f, ((i * 29) % 100) / 100f);
                float r = radius * 0.88f;
                Vector3 p = new Vector3(Mathf.Cos(yaw) * Mathf.Cos(elev) * r, Mathf.Sin(elev) * r, Mathf.Sin(yaw) * Mathf.Cos(elev) * r);
                float s = (i % 5 == 0) ? 0.65f : 0.38f;
                Vector3 side=Vector3.Cross(p,Vector3.up).normalized*s*.42f;
                Vector3 up=Vector3.Cross(side,p).normalized*s*.58f;
                int v=4*i,k=6*i;
                stars[v]=p-side;stars[v+1]=p+up;stars[v+2]=p+side;stars[v+3]=p-up;
                indices[k]=v;indices[k+1]=v+2;indices[k+2]=v+1;
                indices[k+3]=v;indices[k+4]=v+3;indices[k+5]=v+2;
            }

            var starMesh=new Mesh{name="Wrocław / gwiazdy",vertices=stars,triangles=indices};
            starMesh.RecalculateBounds();starMesh.RecalculateNormals();
            SkyMesh("Gwiaździste niebo",starMesh,starMat);
            // Reuse a single primitive mesh for blocks and windows.
            var source=GameObject.CreatePrimitive(PrimitiveType.Cube);
            source.SetActive(false);
            var box=source.GetComponent<MeshFilter>().sharedMesh;
            Destroy(source);
            var blocks=new CombineInstance[28];var windows=new CombineInstance[42];int window=0;
            var silMat = new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Standard")) { color = new Color(0.045f, 0.062f, 0.115f) };
            var winMat = new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Standard")) { color = new Color(0.95f, 0.68f, 0.30f) };
            var redMat = new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Standard")) { color = new Color(0.95f, 0.18f, 0.12f) };
            if (isMenu) { _adventureMenuMaterials.Add(silMat); _adventureMenuMaterials.Add(winMat); _adventureMenuMaterials.Add(redMat); }
            else
            {
                _adventureMaterials[new Color(0.045f, 0.062f, 0.115f, 0.99f)] = silMat;
                _adventureMaterials[new Color(0.95f, 0.68f, 0.30f, 0.99f)] = winMat;
                _adventureMaterials[new Color(0.95f, 0.18f, 0.12f, 0.99f)] = redMat;
            }
            for (int i = 0; i < 28; i++)
            {
                float a = (i / 28f) * Mathf.PI * 2f;
                float dist = radius * 0.72f + (i % 3) * 6f;
                float h = 14f + ((i * 19) % 24);
                float w = 8f + (i % 4) * 3.5f;
                Vector3 bp = new Vector3(Mathf.Cos(a) * dist, h * 0.5f - 6f, Mathf.Sin(a) * dist);
                Quaternion rot = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90f, 0);
                blocks[i]=new CombineInstance{mesh=box,transform=Matrix4x4.TRS(bp,rot,new Vector3(w,h,4))};
                if (i % 2 == 0)
                {
                    for (int wl = 0; wl < 3; wl++)
                    {
                        Vector3 wp = bp + rot * new Vector3(((i + wl) % 3 - 1) * (w * 0.24f), -h * 0.1f + wl * 3.6f, -2.1f);
                        windows[window++]=new CombineInstance{mesh=box,transform=Matrix4x4.TRS(wp,rot,new Vector3(.9f,.7f,.15f))};
                    }
                }
            }

            var skyline=new Mesh{name="Panorama osiedla"};skyline.CombineMeshes(blocks);
            var glazing=new Mesh{name="Nocne okna"};glazing.CombineMeshes(windows);
            SkyMesh("Horyzont / bloki",skyline,silMat);
            SkyMesh("Horyzont / okna",glazing,winMat);
            // Iconic Wrocław Sky Tower silhouette on the skyline!
            Vector3 stPos = new Vector3(-42f, -6f, 76f);
            FxPart(sky.transform, "Sky Tower / baza", PrimitiveType.Cube, stPos + Vector3.up * 16f, new Vector3(11f, 32f, 7f), silMat);
            FxPart(sky.transform, "Sky Tower / wieża", PrimitiveType.Cylinder, stPos + new Vector3(0, 36f, 0), new Vector3(6.8f, 20f, 5.2f), silMat);
            FxPart(sky.transform, "Sky Tower / iglica", PrimitiveType.Cube, stPos + new Vector3(0, 56f, 0), new Vector3(2.8f, 10f, 2.8f), silMat);
            FxPart(sky.transform, "Sky Tower / światło lotnicze", PrimitiveType.Sphere, stPos + new Vector3(0, 62f, 0), Vector3.one * 1.1f, redMat);
            // Ostrów Tumski twin spires silhouette
            Vector3 cath = new Vector3(48f, -6f, 74f);
            FxPart(sky.transform, "Katedra / korpus", PrimitiveType.Cube, cath + Vector3.up * 12f, new Vector3(14f, 24f, 8f), silMat);
            for (int s = -1; s <= 1; s += 2)
                FxPart(sky.transform, "Katedra / wieża", PrimitiveType.Cylinder, cath + new Vector3(s * 4.5f, 30f, 0), new Vector3(2.4f, 16f, 2.4f), silMat);
        }

        private readonly Dictionary<Vector2,Vector3> _estateLampSockets=new Dictionary<Vector2,Vector3>();
        private void AddLampGlowCone(Transform parent, Vector3 topPos, float height, float spread, Color color)
        {
            // The socket hangs at the end of the arm, not on the shaft.
            if(_estateLampSockets.TryGetValue(new Vector2(topPos.x,topPos.z),out var socket)){
                topPos=socket;
                height=socket.y;
            }
            var bulbMat = GraphicsEmissive("bulb", color, 1.8f);
            FxPart(parent, "Latarnia / żarówka", PrimitiveType.Sphere, topPos, new Vector3(0.28f, 0.14f, 0.28f), bulbMat);
            // Actual warm light pools, not an opaque cylinder masking the scene.
            // Only the nearest two/three lamps stay enabled by distance.
            var go=new GameObject("Latarnia / światło");go.transform.SetParent(parent,false);go.transform.localPosition=topPos-Vector3.up*.14f;
            // Aim the pool at the pavement. Keep the existing light budget and halos.
            var light=go.AddComponent<Light>();light.type=LightType.Spot;light.color=color;
            go.transform.localRotation=Quaternion.Euler(90f,0,0);
            light.spotAngle=2f*Mathf.Atan2(1.76f*spread,height)*Mathf.Rad2Deg;
            light.innerSpotAngle=light.spotAngle*.51f;
            light.range=height+spread*2.2f;light.intensity=0;light.shadows=LightShadows.None;light.enabled=false;
            _estatePoolLights.Add(light);
            // A softly feathered lens glow makes the actual lamp readable
            // without an opaque cone, costly shadowed point light or another light.
            if(_streetHaloMaterial==null){
                var shader=Shader.Find("Sprites/Default");
                if(shader!=null&&shader.isSupported){
                    var tex=CreateAdventureTexture(LoboTextures.CreateStreetHalo(64));
                    _streetHaloMaterial=new Material(shader){name="LOBO / poświata soczewki",mainTexture=tex,color=Color.white};
                    _adventureMaterials[new Color(.98f,.77f,.42f,.915f)]=_streetHaloMaterial;
                }
            }
            if(_streetHaloMaterial!=null){
                var halo=FxPart(parent,"Latarnia / poświata soczewki",PrimitiveType.Quad,topPos,
                    Vector3.one*(.68f+spread*.035f),_streetHaloMaterial);
                var renderer=halo.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;renderer.enabled=false;
                _estateLampHalos.Add(new EstateLampHalo{light=light,billboard=halo.transform,renderer=renderer});
            }
        }

        // Import a static authored dressing mesh, not a second gameplay object.
        // Colliders always remain in the established world builders.
        private GameObject TryWorldScenery(string part,Vector3 position)
        {
            var source=AdventureModelMotion.FilmPart("ParkFurniture",part);
            if(source==null)return null;
            var instance=Instantiate(source.gameObject,_adventureRoot.transform,false);
            instance.name="Osiedle / "+part;
            instance.transform.localPosition=position;
            instance.transform.localRotation=Quaternion.identity;
            instance.transform.localScale=Vector3.one;
            bool valid=false;
            foreach(var renderer in instance.GetComponentsInChildren<MeshRenderer>(true)){
                var filter=renderer.GetComponent<MeshFilter>();
                var slots=renderer.sharedMaterials;
                if(filter==null||filter.sharedMesh==null||slots.Length==0)continue;
                bool complete=true;
                for(int i=0;i<slots.Length;i++){
                    var mat=slots[i];
                    if(mat==null){complete=false;continue;}
                    if(mat.name.StartsWith("ShopGlass",System.StringComparison.OrdinalIgnoreCase)){
                        var glass=RetailGlassMaterial();
                        if(glass==null){complete=false;continue;}
                        slots[i]=glass;
                    }else if(mat.name.StartsWith("ParkWater",System.StringComparison.OrdinalIgnoreCase)){
                        var water=ParkWaterMaterial();
                        if(water!=null)slots[i]=water;
                    }
                }
                renderer.sharedMaterials=slots;
                valid|=complete;
            }
            foreach(var hit in instance.GetComponentsInChildren<Collider>(true))hit.enabled=false;
            if(valid)return instance;
            instance.SetActive(false);Destroy(instance);return null;
        }

        // The glTF texture shader can render textured slots as solid white in the
        // WebGL player (also observed on Rafał's tattoo). Explicitly load the
        // original authored texture through Unity's Resources importer instead.
        // Baked shop illumination belongs to the glass itself, so street shadows
        // cannot turn the display into a blank rectangle.
        private Material RetailGlassMaterial()
        {
            if(_retailGlassMaterial!=null)return _retailGlassMaterial;
            var tex=Resources.Load<Texture2D>("AdventureMaterials/ShopGlass");
            var shader=Shader.Find("Unlit/Texture")??Shader.Find("Standard");
            if(tex==null||shader==null)return null;
            _retailGlassMaterial=new Material(shader){name="LOBO / sklep / oświetlona witryna",mainTexture=tex};
            if(_retailGlassMaterial.HasProperty("_Color"))_retailGlassMaterial.color=Color.white;
            return _retailGlassMaterial;
        }

        private Material ParkWaterMaterial()
        {
            if(_parkWaterMaterial!=null)return _parkWaterMaterial;
            var shader=Shader.Find("Standard");if(shader==null)return null;
            var tex=CreateAdventureTexture(LoboTextures.CreateParkWaterSurface(AdventureTextureSize(128),false));
            var normal=CreateAdventureTexture(LoboTextures.CreateParkWaterSurface(AdventureTextureSize(128),true));
            _parkWaterMaterial=new Material(shader){name="LOBO / spokojna woda parku",color=Color.white,mainTexture=tex};
            _parkWaterMaterial.SetFloat("_Metallic",.035f);
            _parkWaterMaterial.SetFloat("_Glossiness",.72f);
            _parkWaterMaterial.mainTextureScale=new Vector2(2.4f,2.4f);
            _parkWaterMaterial.EnableKeyword("_NORMALMAP");
            _parkWaterMaterial.SetTexture("_BumpMap",normal);
            _parkWaterMaterial.SetTextureScale("_BumpMap",_parkWaterMaterial.mainTextureScale);
            _parkWaterMaterial.SetFloat("_BumpScale",.32f);
            _adventureMaterials[new Color(.15f,.35f,.39f,.927f)]=_parkWaterMaterial;
            return _parkWaterMaterial;
        }

        private void UpdateStreetAmbientVisuals(float now,Vector3 worldPlayer)
        {
            if(_streetHaloProps==null&&_estateLampHalos.Count>0)_streetHaloProps=new MaterialPropertyBlock();
            foreach(var halo in _litHalos){
                if(halo.light==null||halo.renderer==null||halo.billboard==null)continue;
                bool visible=halo.light.enabled&&_office!=null;
                if(halo.renderer.enabled!=visible)halo.renderer.enabled=visible;
                if(!visible)continue;
                halo.billboard.rotation=_office.transform.rotation;
                _streetHaloProps.SetColor("_Color",new Color(1f,1f,1f,Mathf.Clamp01(halo.light.intensity/.85f)));
                halo.renderer.SetPropertyBlock(_streetHaloProps);
            }
            if(_motionReduced||_parkWaterMaterial==null||now<_parkWaterNext||_adventureRoot==null)return;
            _parkWaterNext=now+.10f;
            var player=_adventureRoot.transform.InverseTransformPoint(worldPlayer);
            // One shared update, only near the pond/fountain. Don't animate
            // water behind the player all over the estate or in the finale.
            if((player-new Vector3(-12f,0,-87.5f)).sqrMagnitude>400f&&
               (player-new Vector3(12.6f,0,-99.1f)).sqrMagnitude>400f)return;
            var offset=new Vector2(Mathf.Repeat(now*.014f,1f),Mathf.Repeat(now*.009f,1f));
            _parkWaterMaterial.mainTextureOffset=offset;
            _parkWaterMaterial.SetTextureOffset("_BumpMap",offset);
        }

        // The imported metre-scale street pieces replace only the dressing mesh.
        // Leave the pre-existing world transform, collision and interaction logic
        // untouched; do not generate a collider for every rim/spoke/handle.
        private bool TryStreetProp(Transform parent,string part,Vector3 position,Color paint)
        {
            var source=AdventureModelMotion.FilmPart("Streetscape",part);
            if(source==null)return false;
            var instance=Instantiate(source.gameObject,parent,false);
            instance.name="Osiedle / "+part;
            instance.transform.localPosition=position;
            instance.transform.localRotation=Quaternion.identity;
            instance.transform.localScale=Vector3.one;
            bool painted=false;
            foreach(var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    if(slots[i]==null||!slots[i].name.StartsWith("StreetPaint",System.StringComparison.OrdinalIgnoreCase))continue;
                    // Isolated smooth coat; EstateMaterial would classify a red or
                    // brown car as wood and backfill the wrong surface textures.
                    var key=new Color(paint.r,paint.g,paint.b,.892f);
                    if(!_adventureMaterials.TryGetValue(key,out var coat)||coat==null)
                    {
                        var shader=Shader.Find("Standard");
                        if(shader==null)continue;
                        coat=new Material(shader){name="LOBO / lakier osiedlowy",color=paint};
                        coat.SetFloat("_Metallic",.12f);
                        coat.SetFloat("_Glossiness",.58f);
                        _adventureMaterials[key]=coat;
                    }
                    slots[i]=coat;
                    painted=true;
                }
                renderer.sharedMaterials=slots;
            }
            foreach(var hit in instance.GetComponentsInChildren<Collider>(true))hit.enabled=false;
            if(painted)return true;
            // Keep the existing primitive fallback if an import is incomplete.
            instance.SetActive(false);
            Destroy(instance);
            return false;
        }

        private void AddDetailedCar(Transform parent, Vector3 pos, float yaw, Color bodyColor, bool van = false)
        {
            var car = new GameObject(van ? "Samochód dostawczy" : "Klasyczne auto osiedlowe");
            car.transform.SetParent(parent, false);
            car.transform.localPosition = pos;
            car.transform.localRotation = Quaternion.Euler(0, yaw, 0);

            float len = van ? 4.35f : 3.55f;
            float w = van ? 1.72f : 1.56f;
            // One low-cost box for the car silhouette, not colliders on each lamp or wheel.
            var solid=car.AddComponent<BoxCollider>();float h=van?1.90f:1.42f;
            solid.center=new Vector3(0,h*.5f,0);solid.size=new Vector3(w+.16f,h,len*1.04f+.16f);
            if(TryStreetProp(car.transform,van?"StreetVan":"StreetCar",Vector3.zero,bodyColor))return;

            var bodyMat = EstateMaterial(bodyColor);
            bodyMat.SetFloat("_Metallic", 0.42f);
            bodyMat.SetFloat("_Glossiness", 0.62f);
            var glassMat = EstateMaterial(new Color(0.08f, 0.14f, 0.18f));
            glassMat.SetFloat("_Metallic", 0.55f);
            glassMat.SetFloat("_Glossiness", 0.85f);
            var tireMat = EstateMaterial(new Color(0.06f, 0.065f, 0.07f));
            var chromeMat = EstateMaterial(new Color(0.68f, 0.72f, 0.74f));
            chromeMat.SetFloat("_Metallic", 0.85f);
            chromeMat.SetFloat("_Glossiness", 0.75f);
            var headMat = GraphicsEmissive("headlight", new Color(1f, 0.90f, 0.68f), 2.1f);
            var tailMat = GraphicsEmissive("taillight", new Color(0.95f, 0.14f, 0.09f), 1.8f);

            FxPart(car.transform, "Karoseria", PrimitiveType.Cube, new Vector3(0, 0.60f, 0), new Vector3(w, 0.64f, len), bodyMat);
            if (van)
                FxPart(car.transform, "Paka dostawczaka", PrimitiveType.Cube, new Vector3(0, 1.38f, -0.35f), new Vector3(w * 0.97f, 1.05f, 3.05f), bodyMat);
            else
                FxPart(car.transform, "Kabina", PrimitiveType.Cube, new Vector3(0, 1.15f, -0.15f), new Vector3(w * 0.88f, 0.52f, 1.85f), bodyMat);
            FxPart(car.transform, "Szyba przednia", PrimitiveType.Cube, new Vector3(0, 1.15f, van ? 1.18f : 0.77f), new Vector3(w * 0.82f, 0.42f, 0.06f), glassMat, Quaternion.Euler(-18, 0, 0));
            FxPart(car.transform, "Szyba tylna", PrimitiveType.Cube, new Vector3(0, 1.15f, van ? -1.89f : -1.07f), new Vector3(w * 0.80f, 0.40f, 0.06f), glassMat);
            FxPart(car.transform, "Zderzak przód", PrimitiveType.Cube, new Vector3(0, 0.36f, len * 0.52f), new Vector3(w * 1.02f, 0.14f, 0.16f), chromeMat);
            FxPart(car.transform, "Zderzak tył", PrimitiveType.Cube, new Vector3(0, 0.36f, -len * 0.52f), new Vector3(w * 1.02f, 0.14f, 0.16f), chromeMat);
            for (int side = -1; side <= 1; side += 2)
            {
                FxPart(car.transform, "Reflektor", PrimitiveType.Cube, new Vector3(side * w * 0.34f, 0.64f, len * 0.505f), new Vector3(0.28f, 0.16f, 0.05f), headMat);
                FxPart(car.transform, "Światło tylne", PrimitiveType.Cube, new Vector3(side * w * 0.35f, 0.64f, -len * 0.505f), new Vector3(0.26f, 0.14f, 0.05f), tailMat);
                for (int wz = -1; wz <= 1; wz += 2)
                {
                    Vector3 wp = new Vector3(side * (w * 0.48f), 0.32f, wz * (len * 0.31f));
                    FxPart(car.transform, "Koło", PrimitiveType.Cylinder, wp, new Vector3(0.58f, 0.12f, 0.58f), tireMat, Quaternion.Euler(0, 0, 90));
                    FxPart(car.transform, "Kołpak", PrimitiveType.Cylinder, wp + Vector3.right * (side * 0.09f), new Vector3(0.28f, 0.04f, 0.28f), chromeMat, Quaternion.Euler(0, 0, 90));
                }
            }
        }

        private Mesh _stringBulb,_stringWire;

        // Shared unit sphere or open cable with smooth analytic normals. Ends of
        // neighbouring cable segments overlap, so they do not need caps.
        private static Mesh StringMesh(bool bulb)
        {
            int sides=bulb?10:6,rings=bulb?6:1;
            var vertices=new Vector3[(rings+1)*sides];
            var normals=new Vector3[vertices.Length];
            var indices=new List<int>(6*sides*rings);
            for(int y=0;y<=rings;y++){
                float angle=Mathf.PI*(y/(float)rings-.5f);
                for(int i=0;i<sides;i++){
                    int k=y*sides+i;
                    float a=2*Mathf.PI*i/sides;
                    var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    normals[k]=bulb?radial*Mathf.Cos(angle)+Vector3.up*Mathf.Sin(angle):radial;
                    vertices[k]=bulb?normals[k]*.5f:radial*.5f+Vector3.up*(y-.5f);
                    if(y==rings)continue;
                    int j=y*sides+(i+1)%sides;
                    if(!bulb||y!=0){indices.Add(k);indices.Add(k+sides);indices.Add(j);}
                    if(!bulb||y!=rings-1){indices.Add(j);indices.Add(k+sides);indices.Add(j+sides);}
                }
            }
            return new Mesh{name=bulb?"Żarówka":"Przewód",vertices=vertices,normals=normals,triangles=indices.ToArray()};
        }

        private void AddFairyStringLights(Vector3 a, Vector3 b, int bulbs = 9)
        {
            var wireMat = EstateMaterial(new Color(0.08f, 0.09f, 0.10f));
            if(_stringWire==null)_stringWire=StringMesh(false);
            if(_stringBulb==null)_stringBulb=StringMesh(true);
            void Wire(Vector3 start,Vector3 end){
                Vector3 delta=end-start;
                EstateDetail(wireMat,Matrix4x4.TRS((start+end)*.5f,Quaternion.FromToRotation(Vector3.up,delta),
                    new Vector3(.024f,delta.magnitude+.008f,.024f)),_stringWire);
            }
            Color[] colors = {
                new Color(1f, 0.78f, 0.40f),
                new Color(1f, 0.62f, 0.28f),
                new Color(0.75f, 0.90f, 1f)
            };
            Vector3 prev = a;
            for (int i = 1; i <= bulbs; i++)
            {
                float t = i / (float)(bulbs + 1);
                float sag = Mathf.Sin(t * Mathf.PI) * 0.65f;
                Vector3 p = Vector3.Lerp(a, b, t) - Vector3.up * sag;
                Wire(prev,p);
                var light=GraphicsEmissive("fairy-" + (i % 3),colors[i % colors.Length],1.9f);
                EstateDetail(light,Matrix4x4.TRS(p-Vector3.up*.067f,Quaternion.identity,Vector3.one*.13f),_stringBulb);
                prev = p;
            }
            Wire(prev,b);
        }

        private void AddBicycle(Transform parent, Vector3 pos, float yaw, Color frameColor)
        {
            var bike = new GameObject("Rower osiedlowy");
            bike.transform.SetParent(parent, false);
            bike.transform.localPosition = pos;
            bike.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var solid=bike.AddComponent<BoxCollider>();solid.center=new Vector3(0,.43f,0);solid.size=new Vector3(1.52f,.86f,.42f);
            if(TryStreetProp(bike.transform,"StreetBike",Vector3.zero,frameColor))return;
            var tireMat = EstateMaterial(new Color(0.07f, 0.075f, 0.08f));
            var frameMat = EstateMaterial(frameColor);
            FxPart(bike.transform, "Koło P", PrimitiveType.Cylinder, new Vector3(0.45f, 0.34f, 0), new Vector3(0.62f, 0.03f, 0.62f), tireMat, Quaternion.Euler(90, 0, 0));
            FxPart(bike.transform, "Koło T", PrimitiveType.Cylinder, new Vector3(-0.45f, 0.34f, 0), new Vector3(0.62f, 0.03f, 0.62f), tireMat, Quaternion.Euler(90, 0, 0));
            FxPart(bike.transform, "Rama", PrimitiveType.Cube, new Vector3(0, 0.56f, 0), new Vector3(0.84f, 0.055f, 0.045f), frameMat, Quaternion.Euler(0, 0, -14));
            FxPart(bike.transform, "Kierownica", PrimitiveType.Cube, new Vector3(0.36f, 0.86f, 0), new Vector3(0.05f, 0.05f, 0.42f), tireMat);
            FxPart(bike.transform, "Siodełko", PrimitiveType.Cube, new Vector3(-0.22f, 0.82f, 0), new Vector3(0.22f, 0.06f, 0.12f), tireMat);
        }

        private void AddRecyclingDumpsters(Transform parent, Vector3 pos, float yaw)
        {
            var group = new GameObject("Segregacja odpadów / wiatka");
            group.transform.SetParent(parent, false);
            group.transform.localPosition = pos;
            group.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Color[] binColors = {
                new Color(0.85f, 0.68f, 0.12f), // plastik
                new Color(0.14f, 0.38f, 0.72f), // papier
                new Color(0.16f, 0.48f, 0.24f), // szkło
                new Color(0.15f, 0.17f, 0.18f)  // zmieszane
            };
            for (int i = 0; i < 4; i++)
            {
                float x = -1.35f + i * 0.9f;
                if(TryStreetProp(group.transform,"StreetDumpster",new Vector3(x,0,0),binColors[i]))continue;
                var bm = EstateMaterial(binColors[i]);
                bm.SetFloat("_Glossiness", 0.38f);
                FxPart(group.transform, "Kontener / korpus", PrimitiveType.Cube, new Vector3(x, 0.56f, 0), new Vector3(0.76f, 1.05f, 0.72f), bm);
                FxPart(group.transform, "Kontener / pokrywa", PrimitiveType.Cube, new Vector3(x, 1.12f, -0.02f), new Vector3(0.80f, 0.12f, 0.76f), EstateMaterial(new Color(0.08f, 0.09f, 0.10f)));
            }
            var hit = group.AddComponent<BoxCollider>();
            hit.center = new Vector3(0, 0.58f, 0);
            hit.size = new Vector3(3.6f, 1.16f, 0.85f);
            var tag = group.AddComponent<LoboAdventureInteractable>();
            tag.Id = "estate-dumpsters";
            tag.Prompt = "Przeczytaj instrukcję segregacji odpadów.";
        }

        private GameObject _busNormal,_busAnomaly;
        private float _busSignalUntil;

        private void DressNightStop(Transform stop,Mesh cube,Material steel,Material amber)
        {
            var batch=new Dictionary<Material,List<CombineInstance>>();
            var trim=EstateMaterial(new Color(.065f,.093f,.108f),1);
            var paint=EstateMaterial(new Color(.61f,.155f,.086f),1);
            var wood=EstateMaterial(new Color(.54f,.325f,.169f),2);
            var paper=EstateMaterial(new Color(.82f,.81f,.691f),0);
            var lamp=GraphicsEmissive("Wiata / jarzeniówka",new Color(.75f,.89f,1f),1.25f);
            void Bar(Material m,float x,float y,float z,float w,float h,float depth)
                =>QueueEstatePart(batch,cube,m,new Vector3(x,y,z),new Vector3(w,h,depth),Quaternion.identity);
            // Galvanised roof ribs, drainage channel, enamel waist rails.
            for(int i=-8;i<=8;i++)Bar(steel,i*.225f,2.447f,0,.044f,.042f,1.53f);
            Bar(paint,0,2.37f,-.771f,3.83f,.154f,.054f);
            Bar(trim,0,2.315f,.747f,3.89f,.093f,.12f);
            Bar(trim,0,2.285f,.06f,2.3f,.095f,.27f);
            Bar(lamp,0,2.227f,.06f,2.17f,.036f,.16f);
            Bar(steel,0,.156f,.68f,3.64f,.10f,.09f);
            Bar(paint,0,1.013f,.68f,3.64f,.055f,.08f);
            for(int side=-1;side<=1;side+=2){
                Bar(steel,side*1.82f,1.177f,-.65f,.091f,2.36f,.09f);
                Bar(steel,side*1.82f,.156f,0,.094f,.10f,1.38f);
                Bar(paint,side*1.82f,1.013f,0,.085f,.055f,1.38f);
                Bar(steel,side*.865f,.222f,.36f,.087f,.444f,.29f);
                Bar(trim,side*.865f,.031f,.36f,.18f,.06f,.40f);
                Bar(steel,side*.865f,.686f,.564f,.066f,.52f,.066f);
                Bar(steel,side*1.73f,1.157f,.678f,.045f,2.06f,.09f);
            }
            for(int i=0;i<4;i++)Bar(wood,0,.482f,.194f+i*.11f,2.4f,.078f,.098f);
            for(int i=0;i<3;i++)Bar(wood,0,.664f+i*.108f,.504f,2.4f,.089f,.058f);
            // Framed timetable and a schematic of the line with transfer stops.
            Bar(trim,-.90f,1.576f,.604f,.826f,.976f,.068f);
            Bar(paper,-.90f,1.576f,.563f,.748f,.894f,.024f);
            Bar(paint,-.90f,1.948f,.544f,.698f,.088f,.012f);
            for(int i=0;i<8;i++){
                float y=1.829f-i*.088f;
                Bar(steel,-1.194f,y,.542f,.084f,.041f,.012f);
                for(int k=0;k<6;k++)if((i*3+k)%7!=0)
                    Bar(trim,-1.08f+k*.089f,y,.542f,.054f,.022f,.012f);
            }
            Bar(trim,.75f,1.565f,.607f,1.66f,.652f,.056f);
            Bar(paint,.75f,1.565f,.57f,1.49f,.035f,.023f);
            for(int k=0;k<7;k++){
                float x=.05f+.233f*k;
                Bar(k==3?amber:paper,x,1.565f,.549f,.061f,.081f,.024f);
                Bar(paper,x,1.565f+(k%2==0?.102f:-.102f),.55f,.128f,.016f,.019f);
            }
            Bar(trim,2.35f,2.214f,-.45f,.774f,.429f,.129f);
            Bar(paint,2.35f,2.448f,-.45f,.79f,.042f,.148f);
            AssembleEstateParts(stop,"Linia 000 / wiata",batch);

            GameObject Display(string digits,bool radio){
                batch.Clear();
                var display=new GameObject("Linia / "+digits);display.transform.SetParent(stop,false);
                for(int side=-1;side<=1;side+=2){
                    float z=-.45f+.071f*side;
                    for(int i=0;i<3;i++){
                        float x=2.35f-side*(i-1)*.201f;
                        int mask=digits[i]=='9'?111:digits[i]=='8'?127:digits[i]=='4'?102:63;
                        for(int k=0;k<7;k++){
                            if((mask&(1<<k))==0)continue;
                            bool flat=k==0||k==3||k==6;
                            float dx=flat?0:side*(k==1||k==2?-.067f:.067f);
                            float dy=k==0?.127f:k==3?-.127f:k==6?0:k==1||k==5?.0635f:-.0635f;
                            Bar(amber,x+dx,2.214f+dy,z,flat?.13f:.025f,flat?.025f:.116f,.012f);
                        }
                    }
                    if(radio)Bar(amber,2.35f-side*.098f,2.092f,z,.027f,.036f,.012f);
                }
                AssembleEstateParts(display.transform,"Linia / segmenty",batch);
                display.SetActive(!radio);return display;
            }
            _busNormal=Display("000",false);
            _busAnomaly=Display("984",true);
            for(int side=-1;side<=1;side+=2)
                Line000Print(_busAnomaly.transform,"MHz",new Vector3(2.35f,2.035f,-.45f+side*.086f),
                    .19f,new Color(1f,.79f,.36f),side>0?180:0);
        }

        private Material NightStopGlass()
        {
            var shader=Shader.Find("Sprites/Default");
            if(shader==null||!shader.isSupported)return EstateMaterial(new Color(.16f,.27f,.32f),1);
            var texture=CreateAdventureTexture(LoboTextures.CreateStopGlass());
            var glass=new Material(shader){name="Linia 000 / mokre szkło",mainTexture=texture,color=Color.white};
            _adventureMaterials[new Color(.14f,.28f,.42f,.926f)]=glass;
            return glass;
        }

        private void AddBusStopShelter(Transform parent, Vector3 pos, float yaw)
        {
            var stop = new GameObject("Przystanek Linia 000");
            stop.transform.SetParent(parent, false);
            stop.transform.localPosition = pos;
            stop.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var steel = EstateMaterial(new Color(0.14f, 0.22f, 0.27f));
            steel.SetFloat("_Metallic", 0.65f);
            steel.SetFloat("_Glossiness", 0.45f);
            var glass=NightStopGlass();
            var amber = GraphicsEmissive("bus-sign", new Color(0.98f, 0.72f, 0.22f), 1.4f);

            var roof=FxPart(stop.transform, "Wiata / dach", PrimitiveType.Cube, new Vector3(0, 2.38f, 0), new Vector3(3.8f, 0.10f, 1.55f), steel);
            FxPart(stop.transform, "Wiata / tylna ściana", PrimitiveType.Cube, new Vector3(0, 1.22f, 0.68f), new Vector3(3.6f, 2.22f, 0.06f), glass,solid:true);
            for (int side = -1; side <= 1; side += 2)
            {
                FxPart(stop.transform, "Wiata / słup", PrimitiveType.Cube, new Vector3(side * 1.82f, 1.18f, 0.65f), new Vector3(0.09f, 2.36f, 0.09f), steel);
                FxPart(stop.transform, "Wiata / bok", PrimitiveType.Cube, new Vector3(side * 1.82f, 1.18f, 0), new Vector3(0.06f, 2.1f, 1.32f), glass,solid:true);
            }
            var seat=FxPart(stop.transform, "Wiata / ławka", PrimitiveType.Cube, new Vector3(0, 0.48f, 0.36f), new Vector3(2.4f, 0.08f, 0.42f), EstateMaterial(new Color(0.45f, 0.30f, 0.15f)),solid:true);
            seat.GetComponent<Renderer>().enabled=false;
            DressNightStop(stop.transform,roof.GetComponent<MeshFilter>().sharedMesh,steel,amber);
            EstatePipe(stop.transform, "Słupek przystanku", new Vector3(2.35f, 0, -0.45f), new Vector3(2.35f, 2.4f, -0.45f), 0.045f, new Color(0.18f, 0.22f, 0.25f),solid:true);
            var tag = stop.AddComponent<LoboAdventureInteractable>();
            tag.Id = "estate-bus-stop";
            tag.Prompt = "Sprawdź rozkład jazdy linii 000.";
        }

        private void AddPuddle(Transform parent, Vector3 pos, float sx, float sz)
        {
            // Flat irregular wet patch: avoid a pure black, perfectly round metal disk.
            var mat = EstateMaterial(new Color(.15f,.19f,.22f));
            mat.SetFloat("_Metallic", .04f);mat.SetFloat("_Glossiness", .67f);
            const int segments=24;
            var v=new Vector3[segments+1];var tris=new int[segments*3];var uv=new Vector2[segments+1];uv[0]=new Vector2(.5f,.5f);
            for(int i=0;i<segments;i++){
                float a=i*Mathf.PI*2f/segments,r=.88f+.10f*Mathf.Sin(a*3+pos.x)+.05f*Mathf.Cos(a*7+pos.z);
                v[i+1]=new Vector3(Mathf.Cos(a)*sx*.5f*r,0,Mathf.Sin(a)*sz*.5f*r);
                uv[i+1]=new Vector2(.5f+Mathf.Cos(a)*.5f,.5f+Mathf.Sin(a)*.5f);
                tris[i*3]=0;tris[i*3+1]=(i+1)%segments+1;tris[i*3+2]=i+1;
            }
            var mesh=new Mesh{name="LOBO / nieregularna kałuża"};mesh.vertices=v;mesh.uv=uv;mesh.triangles=tris;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();_estateMeshes.Add(mesh);
            var patch=new GameObject("Kałuża / mokry asfalt");patch.transform.SetParent(parent,false);patch.transform.localPosition=pos;
            patch.AddComponent<MeshFilter>().sharedMesh=mesh;
            var wet=patch.AddComponent<MeshRenderer>();wet.sharedMaterial=mat;
            wet.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            // Keep grain density constant across puddles, vary the sampled area.
            var props=new MaterialPropertyBlock();
            props.SetVector("_MainTex_ST",new Vector4(sx*.85f,sz*.85f,pos.x,pos.z));
            props.SetFloat("_BumpScale",.045f);wet.SetPropertyBlock(props);
        }

        private void AddAmbientMotes(Transform parent, Vector3 center, Vector3 boxSize, Color color, int maxParticles = 60, float speed = 0.25f)
        {
            var go = new GameObject("LOBO / pyłki i świetliki");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            maxParticles=IsCompactDevice?Mathf.Max(8,maxParticles/2):maxParticles;
            main.maxParticles = maxParticles;
            main.startLifetime = 6.5f;
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.11f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = ps.emission;
            emission.rateOverTime = maxParticles / 6.5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var pMat = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color")) { color = color };
            if(_moteFalloff==null){
                const int side=32;
                var mask=new Color32[side*side];
                for(int y=0;y<side;y++)for(int x=0;x<side;x++){
                    float dx=(x+.5f)*2/side-1,dy=(y+.5f)*2/side-1;
                    float a=Mathf.Clamp01(1-dx*dx-dy*dy);
                    mask[y*side+x]=new Color32(255,255,255,(byte)(255*a*a));
                }
                _moteFalloff=CreateAdventureTexture(new Texture2D(side,side,TextureFormat.RGBA32,true));
                _moteFalloff.wrapMode=TextureWrapMode.Clamp;
                _moteFalloff.SetPixels32(mask);_moteFalloff.Apply(true,true);
            }
            var pulse=new Gradient();
            pulse.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.27f),new GradientAlphaKey(.84f,.67f),new GradientAlphaKey(0,1)});
            var life=ps.colorOverLifetime;life.enabled=true;life.color=new ParticleSystem.MinMaxGradient(pulse);
            var drift=ps.velocityOverLifetime;drift.enabled=true;
            drift.x=new ParticleSystem.MinMaxCurve(-.13f,.24f);
            drift.y=new ParticleSystem.MinMaxCurve(-.045f,.085f);
            drift.z=new ParticleSystem.MinMaxCurve(-.11f,.11f);
            pMat.mainTexture=_moteFalloff;pMat.color=Color.white;
            r.sharedMaterial = pMat;
            _adventureMaterials[new Color(color.r, color.g, color.b, 0.31f + _adventureMaterials.Count * 0.0001f)] = pMat;
            _ambientMotes = ps;
        }

        private void BuildRichEstateDressing()
        {
            if (_adventureRoot == null) return;
            var root = _adventureRoot.transform;

            // Upgrade courtyard ground textures to wet asphalt & textured panel facades
            Texture2D panelTex = CreateAdventureTexture(LoboTextures.CreatePanelBlock(512));
            ApplyAdventureSurface(new Color(.38f,.37f,.33f), panelTex, new Vector2(4f, 6f), new Color(.84f,.82f,.77f), .16f, .02f);
            Texture2D brickTex = CreateAdventureTexture(LoboTextures.CreateBrickWall(384));
            ApplyAdventureSurface(new Color(.42f,.22f,.17f),brickTex,Vector2.one,Color.white,.18f,0);
            ApplyAdventureSurface(new Color(.38f,.4f,.42f),panelTex,new Vector2(3,2),new Color(.72f,.76f,.8f),.2f,0);
            Texture2D noticeTex = CreateAdventureTexture(LoboTextures.CreateNoticeBoardCollage(256));
            Texture2D metalTex = CreateAdventureTexture(LoboTextures.CreateCorrugatedMetal(192));
            ApplyAdventureSurface(new Color(.19f,.26f,.27f), metalTex, new Vector2(2f, 2f), new Color(.72f,.78f,.80f), .45f, .62f);

            // Replace plain dark flat sky with Wrocław twilight sky dome + Sky Tower
            BuildWroclawSkyDome(root, new Vector3(0, 0, -52f), 135f, false);

            // Notice board collage texture
            var collagePanel = FxPart(root, "Tablica / kolaż ogłoszeń", PrimitiveType.Cube,
                new Vector3(0, 1.40f, -20.57f), new Vector3(1.56f, 0.78f, 0.014f),
                new Material(Shader.Find("Standard")) { mainTexture = noticeTex });
            collagePanel.GetComponent<Renderer>().sharedMaterial.SetFloat("_Glossiness", 0.14f);
            _adventureMaterials[new Color(0.77f, 0.66f, 0.44f, 0.96f)] = collagePanel.GetComponent<Renderer>().sharedMaterial;

            // Detailed vintage cars on courtyard edges (outside all walk paths)
            AddDetailedCar(root, new Vector3(-7.4f, 0, -24.8f), 182f, new Color(0.46f, 0.15f, 0.12f));
            AddDetailedCar(root, new Vector3(7.1f, 0, -35.8f), 0f, new Color(0.18f, 0.30f, 0.36f));

            // Bicycles parked by Klatka 4
            AddBicycle(root, new Vector3(-7.8f, 0, -33.2f), 88f, new Color(0.72f, 0.24f, 0.14f));
            AddBicycle(root, new Vector3(-7.5f, 0, -33.8f), 96f, new Color(0.20f, 0.44f, 0.56f));

            // Warm overhead catenary string lights across Courtyard 1!
            AddFairyStringLights(new Vector3(-8.8f, 4.9f, -25.0f), new Vector3(8.8f, 4.9f, -25.0f), 10);
            AddFairyStringLights(new Vector3(-8.8f, 5.1f, -33.5f), new Vector3(8.8f, 5.1f, -33.5f), 10);

            // Wet puddles reflecting lamplight
            AddPuddle(root, new Vector3(-1.4f, 0.01f, -28.0f), 2.4f, 1.5f);
            AddPuddle(root, new Vector3(2.8f, 0.01f, -23.0f), 1.9f, 1.3f);
            AddPuddle(root, new Vector3(-0.8f, 0.01f, -35.2f), 2.1f, 1.2f);

            // Facade AC units, satellite dishes & brick plinth strips
            var acMat = EstateMaterial(new Color(0.68f, 0.70f, 0.69f));
            var grille=EstateMaterial(new Color(.085f,.115f,.135f),1);
            var fanBlade=EstateMaterial(new Color(.39f,.46f,.48f),1);
            var dishMat = EstateMaterial(new Color(0.78f, 0.80f, 0.82f));
            var brickMat = new Material(Shader.Find("Standard")) { mainTexture = brickTex, mainTextureScale = new Vector2(6f, 0.8f) };
            _adventureMaterials[new Color(0.55f, 0.28f, 0.21f, 0.96f)] = brickMat;
            for (int side = -1; side <= 1; side += 2)
            {
                FxPart(root, "Blok / ceglany cokół", PrimitiveType.Cube, new Vector3(side * 8.85f, 0.85f, -31.7f), new Vector3(0.08f, 1.7f, 19.5f), brickMat);
                for (int i = 0; i < 4; i++)
                {
                    float z = -37.2f + i * 3.8f;
                    float y = 4.2f + (i % 3) * 2.8f;
                    FxPart(root, "Klimatyzator", PrimitiveType.Cube, new Vector3(side * 8.66f, y, z), new Vector3(0.28f, 0.45f, 0.65f), acMat);
                    if(i%3==0){
                        var hub=new Vector3(side*8.51f,y,z+.08f);
                        FxPart(root,"Wlot",PrimitiveType.Cylinder,hub,new Vector3(.37f,.013f,.37f),grille,Quaternion.Euler(0,0,90));
                        var rotor=new GameObject("Wentylator").transform;rotor.SetParent(root,false);
                        rotor.localPosition=hub-Vector3.right*(side*.022f);_fans.Add(rotor);
                        if(_rotorMesh==null){
                            var blades=new CombineInstance[3];
                            var source=GameObject.CreatePrimitive(PrimitiveType.Cube);
                            source.SetActive(false);
                            for(int blade=0;blade<3;blade++)
                                blades[blade]=new CombineInstance{mesh=source.GetComponent<MeshFilter>().sharedMesh,
                                    transform=Matrix4x4.TRS(Vector3.zero,Quaternion.Euler(60*blade,0,0),new Vector3(.012f,.056f,.32f))};
                            _rotorMesh=new Mesh{name="Wentylator / wirnik"};
                            _rotorMesh.CombineMeshes(blades);_estateMeshes.Add(_rotorMesh);Destroy(source);
                        }
                        rotor.gameObject.AddComponent<MeshFilter>().sharedMesh=_rotorMesh;
                        var fan=rotor.gameObject.AddComponent<MeshRenderer>();fan.sharedMaterial=fanBlade;
                        fan.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    if (i % 2 == 0)
                        FxPart(root, "Antena satelitarna", PrimitiveType.Cylinder, new Vector3(side * 8.1f, y + 1.1f, z + 0.9f),
                            new Vector3(0.58f, 0.05f, 0.58f), dishMat, Quaternion.Euler(65, side * -90, 0));
                }
            }

            // Laundry fluttering line beside the trzepak
            EstatePipe(root, "Sznurek na pranie", new Vector3(-7.4f, 2.15f, -22.5f), new Vector3(-5.2f, 2.15f, -22.5f), 0.01f, new Color(0.7f, 0.7f, 0.65f));
            var post=new Color(.27f,.36f,.33f);
            foreach(float x in new[]{-7.4f,-5.2f})
                EstatePipe(root,"Suszarnia / słupek",new Vector3(x,0,-22.5f),new Vector3(x,2.22f,-22.5f),.028f,post);
            AddLaundry(root,-6.82f,.62f,.72f,new Color(.84f,.86f,.91f),true);
            AddLaundry(root,-6.12f,.45f,.68f,new Color(.78f,.29f,.19f),false);
            AddLaundry(root,-5.58f,.33f,.51f,new Color(.29f,.55f,.58f),false);

            // Volumetric glow cone under the main courtyard streetlamp
            AddLampGlowCone(root, new Vector3(-7.2f, 3.65f, -29.4f), 3.6f, 3.1f, new Color(1f, 0.78f, 0.44f));

            // Interactive Recycling Dumpsters (Courtyard 1 side edge)
            AddRecyclingDumpsters(root, new Vector3(1.6f, 0, -36.5f), 180f);

            BuildExchangePanel(root);

            // Warm subtle dust/motes drifting across the entire courtyard & Bulwar Ikara
            AddAmbientMotes(root, new Vector3(0, 3.5f, -55f), new Vector3(32f, 7f, 75f), new Color(1f, 0.88f, 0.64f, 0.45f), 65, 0.22f);

            // --- Rich Bulwar Ikara Courtyard 2 Props ---
            BuildRichIkarDressing(root);
        }

        private void BuildExchangePanel(Transform root)
        {
            // The old luminous cube intersected the post boxes behind the streetlamp.
            // Opposite jamb, clear sight line from the footpath and a single target in metres.
            var panel=new GameObject("Domofon klatki 4").transform;
            panel.SetParent(root,false);
            panel.localPosition=new Vector3(-8.72f,1.31f,-31.92f);
            panel.localRotation=Quaternion.Euler(0,90,0);
            Color steel=new Color(.27f,.34f,.36f),rim=new Color(.045f,.068f,.078f);
            Color brass=new Color(.95f,.56f,.16f);
            ParkPart(panel,"Kaseta",new Vector3(0,0,-.038f),new Vector3(.43f,.69f,.266f),rim);
            ParkPart(panel,"Płyta",new Vector3(0,0,.10f),new Vector3(.392f,.655f,.026f),steel);
            ParkPart(panel,"Daszek",new Vector3(0,.353f,.044f),new Vector3(.483f,.028f,.36f),rim);
            for(int i=0;i<5;i++)
                ParkPart(panel,"Głośnik",new Vector3(0,.275f-.019f*i,.114f),new Vector3(.232f,.009f,.009f),rim);
            ParkPart(panel,"Ramka",new Vector3(0,.116f,.116f),new Vector3(.332f,.115f,.022f),rim);
            for(int i=0;i<12;i++)
                ParkPart(panel,"Klawisz",new Vector3((i%3-1)*.095f,-.005f-.081f*(i/3),.132f),
                    new Vector3(.078f,.058f,.044f),i==11?brass:rim);
            BatchNeighbourDetail(panel);
            FxPart(panel,"Wyświetlacz",PrimitiveType.Cube,new Vector3(0,.116f,.131f),new Vector3(.294f,.079f,.014f),
                GraphicsEmissive("intercom",new Color(.28f,.85f,.62f),.45f));
            var hit=panel.gameObject.AddComponent<BoxCollider>();
            hit.center=new Vector3(0,0,.04f);hit.size=new Vector3(.56f,.84f,.30f);
            var target=panel.gameObject.AddComponent<LoboAdventureInteractable>();
            target.Id="estate-intercom";target.Prompt="Zadzwoń domofonem klatki 4.";
        }

        private void BuildRichIkarDressing(Transform root)
        {
            // Bus stop shelter ("Linia 000") + interactive anomaly
            AddBusStopShelter(root, new Vector3(-12.5f, 0, -45.5f), 90f);

            // Parked delivery van near the pickup window
            AddDetailedCar(root, new Vector3(13.8f, 0, -61.8f), -90f, new Color(0.84f, 0.82f, 0.74f), true);

            // Glowing overhead string lights across Bulwar Ikara
            AddFairyStringLights(new Vector3(-18.2f, 5.2f, -45.5f), new Vector3(18.2f, 5.2f, -45.5f), 14);
            AddFairyStringLights(new Vector3(-18.2f, 5.2f, -60.5f), new Vector3(18.2f, 5.2f, -60.5f), 14);

            // Lamp glow cones along Bulwar Ikara
            for (int i = 0; i < 3; i++)
                AddLampGlowCone(root, new Vector3(i % 2 == 0 ? 4 : -4, 3.7f, -43 - i * 11), 3.6f, 2.9f, new Color(1f, 0.76f, 0.46f));

            // Wet puddles
            AddPuddle(root, new Vector3(2.2f, 0.01f, -48.5f), 2.8f, 1.8f);
            AddPuddle(root, new Vector3(-6.4f, 0.01f, -57.2f), 2.2f, 1.6f);
            AddPuddle(root, new Vector3(8.0f, 0.01f, -50.2f), 2.5f, 1.4f);

            // Upgraded glowing Butelkomat screen & crate stack
            FxPart(root, "Butelkomat / podświetlenie ekranu", PrimitiveType.Cube,
                new Vector3(-15.25f, 1.72f, -58.53f), new Vector3(0.76f, 0.36f, 0.02f),
                GraphicsEmissive("deposit-screen", new Color(0.18f, 0.86f, 0.68f), 1.35f));
            for (int c = 0; c < 3; c++)
                FxPart(root, "Skrzynka na butelki", PrimitiveType.Cube,
                    new Vector3(-13.8f, 0.18f + c * 0.28f, -60.1f), new Vector3(0.56f, 0.26f, 0.42f),
                    EstateMaterial(c == 1 ? new Color(0.18f, 0.44f, 0.24f) : new Color(0.62f, 0.14f, 0.11f)),solid:true);

            // Steaming manhole (Dziadek Zdzisław's second anomaly!)
            var manhole = FxPart(root, "Parująca studzienka", PrimitiveType.Cylinder,
                new Vector3(-6.2f, 0.03f, -46.2f), new Vector3(1.15f, 0.05f, 1.15f),
                EstateMaterial(new Color(0.16f, 0.18f, 0.19f)));
            var mhCol = manhole.AddComponent<CylinderColliderWorkaroundHelper>();
            Destroy(mhCol);
            var mhit = manhole.AddComponent<BoxCollider>();
            mhit.size = new Vector3(1.4f, 1.8f, 1.4f);
            mhit.center = Vector3.up * 0.5f;
            var mtag = manhole.AddComponent<LoboAdventureInteractable>();
            mtag.Id = "estate-manhole";
            mtag.Prompt = "Zbadaj parującą studzienkę.";
            AddAmbientMotes(root, new Vector3(-6.2f, 0.6f, -46.2f), new Vector3(0.7f, 1.6f, 0.7f), new Color(0.84f, 0.90f, 0.94f, 0.32f), 22, 0.45f);

            DressCartBay(root);
            DressBoulevardFlowers(root);

            // Build Park & Station visual upgrades
            BuildRichParkDressing(root);
            BuildRichStationDressing(root);
        }

        // Keep the original three shopping-cart volumes for navigation. The
        // visible tubular frame and casters share three draws at the shop.
        private void DressCartBay(Transform root)
        {
            var batch=new Dictionary<Material,List<CombineInstance>>();
            var steel=EstateMaterial(new Color(.54f,.6f,.63f),1);
            var grip=EstateMaterial(new Color(.68f,.075f,.036f),1);
            var tyre=EstateMaterial(new Color(.076f,.072f,.083f),3);
            var centre=new Vector3(12.2f,0,-44.2f);
            var tube=RevolveEstateProfile(8,new Vector2(0,-.5f),new Vector2(.5f,-.5f),
                new Vector2(.5f,.5f),new Vector2(0,.5f));
            var rim=RevolveEstateProfile(14,new Vector2(0,-.5f),new Vector2(.39f,-.5f),
                new Vector2(.5f,-.31f),new Vector2(.5f,.31f),new Vector2(.39f,.5f),new Vector2(0,.5f));
            void Pipe(Vector3 a,Vector3 b,float width,Material m)
                =>QueueEstatePart(batch,tube,m,centre+(a+b)*.5f,new Vector3(width,(b-a).magnitude,width),
                    Quaternion.FromToRotation(Vector3.up,b-a));
            var basket=FxPart(root,"Wózek / kosz",PrimitiveType.Cube,centre+Vector3.up*.74f,new Vector3(.65f,.48f,.95f),steel,solid:true);
            basket.GetComponent<Renderer>().enabled=false;
            for(int side=-1;side<=1;side+=2){
                float x=side*1.1f;
                var rail=FxPart(root,"Barierka wózków",PrimitiveType.Cube,centre+new Vector3(x,.48f,0),new Vector3(.06f,.92f,2.2f),steel,solid:true);
                rail.GetComponent<Renderer>().enabled=false;
                Pipe(new Vector3(x,.92f,-1.07f),new Vector3(x,.92f,1.07f),.061f,steel);
                Pipe(new Vector3(x,.46f,-1.07f),new Vector3(x,.46f,1.07f),.036f,steel);
                for(int end=-1;end<=1;end+=2){
                    float z=end*1.07f;
                    Pipe(new Vector3(x,0,z),new Vector3(x,.93f,z),.059f,steel);
                    Pipe(new Vector3(x,.66f,z),new Vector3(x,.81f,z),.064f,grip);
                    var hub=new Vector3(.24f*side,.089f,end*.34f);
                    var axle=Quaternion.Euler(0,end==1?10:0,90);
                    QueueEstatePart(batch,rim,tyre,centre+hub,new Vector3(.176f,.052f,.176f),axle);
                    QueueEstatePart(batch,rim,steel,centre+hub,new Vector3(.08f,.062f,.08f),axle);
                    Pipe(hub,hub+new Vector3(0,.137f,.038f),.043f,steel);
                }
                Pipe(new Vector3(.24f*side,.214f,-.38f),new Vector3(.24f*side,.214f,.39f),.038f,steel);
                Pipe(new Vector3(.24f*side,.214f,-.26f),new Vector3(.315f*side,1,-.52f),.035f,steel);
                Pipe(new Vector3(.24f*side,.214f,-.09f),new Vector3(.27f*side,.506f,.32f),.029f,steel);
                for(int j=0;j<=9;j++){
                    float t=j/9f;
                    Pipe(new Vector3(.27f*side,.50f,Mathf.Lerp(-.35f,.38f,t)),
                         new Vector3(.318f*side,.976f-.14f*t,Mathf.Lerp(-.49f,.47f,t)),.012f,steel);
                }
                for(int row=0;row<5;row++){
                    float t=row*.25f;
                    float edge=side*Mathf.Lerp(.27f,.318f,t);
                    var back=new Vector3(edge,.5f+.476f*t,-.35f-.14f*t);
                    var front=new Vector3(edge,.5f+.336f*t,.38f+.09f*t);
                    float diameter=row==4||row==0?.024f:.012f;
                    Pipe(back,front,diameter,steel);
                    if(side==1){
                        Pipe(back,new Vector3(-edge,back.y,back.z),diameter,steel);
                        Pipe(front,new Vector3(-edge,front.y,front.z),diameter,steel);
                    }
                }
            }
            for(int i=-3;i<=3;i++){
                var a=new Vector3(i*.0675f,.5f,-.35f);var b=new Vector3(a.x,.5f,.38f);
                Pipe(a,b,.012f,steel);
                Pipe(a,new Vector3(i*.0795f,.976f,-.49f),.012f,steel);
                Pipe(b,new Vector3(i*.0795f,.836f,.47f),.012f,steel);
            }
            Pipe(new Vector3(-.338f,1,-.52f),new Vector3(.338f,1,-.52f),.055f,grip);
            AssembleEstateParts(root,"Sklep / wózek",batch);
            Destroy(tube);Destroy(rim);
        }

        private void DressBoulevardFlowers(Transform root)
        {
            var batch=new Dictionary<Material,List<CombineInstance>>();
            var cement=EstateMaterial(new Color(.42f,.43f,.40f),0);
            var soil=EstateMaterial(new Color(.145f,.097f,.066f),0);
            var mint=EstateMaterial(new Color(.21f,.45f,.19f),4);
            var green=EstateMaterial(new Color(.075f,.235f,.122f),4);
            var honey=EstateMaterial(new Color(.94f,.57f,.096f),4);
            var rose=EstateMaterial(new Color(.83f,.155f,.24f),4);
            var cream=EstateMaterial(new Color(.98f,.84f,.69f),4);
            var bowl=RevolveEstateProfile(12,new Vector2(0,.02f),new Vector2(.36f,.02f),new Vector2(.37f,.09f),
                new Vector2(.42f,.11f),new Vector2(.51f,.57f),new Vector2(.55f,.58f),new Vector2(.55f,.65f),
                new Vector2(.532f,.67f),new Vector2(.473f,.67f),new Vector2(.465f,.56f),new Vector2(0,.56f));
            var blade=RevolveEstateProfile(6,new Vector2(0,0),new Vector2(.32f,.25f),new Vector2(.5f,.68f),
                new Vector2(.28f,.91f),new Vector2(0,1));
            var cap=RevolveEstateProfile(12,new Vector2(0,0),new Vector2(.5f,0),new Vector2(.48f,.62f),new Vector2(0,1));
            for(int i=0;i<4;i++){
                var at=new Vector3(i<2?-5.6f:5.6f,0,i%2==0?-41.2f:-61.8f);
                var pot=FxPart(root,"Donica / beton",PrimitiveType.Cube,at+Vector3.up*.34f,new Vector3(1.1f,.66f,1.1f),cement,solid:true);
                pot.GetComponent<Renderer>().enabled=false;
                QueueEstatePart(batch,bowl,cement,at,Vector3.one,Quaternion.identity);
                QueueEstatePart(batch,cap,soil,at+Vector3.up*.565f,new Vector3(.93f,.05f,.93f),Quaternion.identity);
                for(int j=0;j<39;j++){
                    var azimuth=Quaternion.Euler(0,j*137.5f+i*47,0);
                    var origin=at+Vector3.up*.589f+azimuth*Vector3.forward*(.055f+.05f*(j%7));
                    var tilt=Quaternion.Euler(15+9*(j%7),0,0);
                    QueueEstatePart(batch,blade,j%2==0?mint:green,origin,new Vector3(.146f,.32f+.034f*(j%5),.041f),azimuth*tilt);
                }
                for(int k=0;k<9;k++){
                    var axis=Quaternion.Euler(0,k*137.5f+37*i,0);
                    var stem=at+Vector3.up*.597f+axis*Vector3.forward*(.042f*k);
                    float h=.49f-.019f*k+.024f*Mathf.Sin(3*k+i);
                    QueueEstatePart(batch,blade,green,stem,new Vector3(.022f,h+.034f,.022f),Quaternion.identity);
                    var head=stem+Vector3.up*h;
                    var tilt=axis*Quaternion.Euler(36+4*(k%5),0,0);
                    var petals=(k+2*i)%4==0?cream:rose;
                    for(int j=0;j<5;j++)
                        QueueEstatePart(batch,blade,petals,head,new Vector3(.077f,.094f,.026f),tilt*Quaternion.Euler(0,72*j,0)*Quaternion.Euler(71,0,0));
                    QueueEstatePart(batch,cap,honey,head,new Vector3(.073f,.045f,.073f),tilt);
                }
            }
            AssembleEstateParts(root,"Bulwar / pelargonie",batch);
            Destroy(bowl);Destroy(blade);Destroy(cap);
        }

        private void BuildRichParkDressing(Transform root)
        {
            _pondDucks.Clear();
            // Wooden pergola / gazebo beside the pond with fairy lights!
            Vector3 gz = new Vector3(11.0f, 0, -102.2f);
            Color wood = new Color(0.34f, 0.22f, 0.13f);
            foreach (float dx in new[] { -1.9f, 1.9f })
                foreach (float dz in new[] { -1.9f, 1.9f })
                    EstatePipe(root, "Altana / słup", gz + new Vector3(dx, 0, dz), gz + new Vector3(dx, 2.85f, dz), 0.09f, wood,solid:true);
            FxPart(root, "Altana / dach", PrimitiveType.Cube, gz + Vector3.up * 2.95f, new Vector3(4.3f, 0.14f, 4.3f), EstateMaterial(wood));
            AddFairyStringLights(gz + new Vector3(-1.9f, 2.8f, -1.9f), gz + new Vector3(1.9f, 2.8f, 1.9f), 7);
            AddFairyStringLights(gz + new Vector3(-1.9f, 2.8f, 1.9f), gz + new Vector3(1.9f, 2.8f, -1.9f), 7);

            // Two cute ducks gently gliding on the pond!
            var duckMat = EstateMaterial(new Color(0.92f, 0.90f, 0.84f));
            var beakMat = EstateMaterial(new Color(0.95f, 0.56f, 0.12f));
            for (int i = 0; i < 2; i++)
            {
                var duck = new GameObject("Kaczka parkowa");
                duck.transform.SetParent(root, false);
                duck.transform.localPosition = new Vector3(12.2f + (i == 0 ? -0.9f : 0.9f), 0.24f, -99.1f + (i == 0 ? 1.1f : -1.2f));
                FxPart(duck.transform, "Kaczka / ciało", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.30f, 0.22f, 0.44f), duckMat);
                FxPart(duck.transform, "Kaczka / głowa", PrimitiveType.Sphere, new Vector3(0, 0.16f, 0.18f), new Vector3(0.18f, 0.18f, 0.18f), duckMat);
                FxPart(duck.transform, "Kaczka / dziób", PrimitiveType.Cube, new Vector3(0, 0.14f, 0.30f), new Vector3(0.08f, 0.05f, 0.12f), beakMat);
                _pondDucks.Add(duck.transform);
            }

            // Fireflies shimmering over the pond & bushes!
            AddAmbientMotes(root, new Vector3(12.6f, 1.2f, -99.1f), new Vector3(7f, 2.2f, 8f), new Color(0.88f, 1.0f, 0.42f, 0.85f), 26, 0.35f);

            // Park lamp volumetric glow cones
            foreach (var pos in new[] { new Vector3(-7.2f, 3.45f, -76.8f), new Vector3(7.2f, 3.45f, -94.4f), new Vector3(-7.2f, 3.45f, -105.3f) })
                AddLampGlowCone(root, pos, 3.4f, 2.8f, new Color(1f, 0.78f, 0.48f));
        }

        private void BuildRichStationDressing(Transform root)
        {
            _stationBlinkLights.Clear();
            // Rotating red aviation beacon atop the radio antenna!
            _beaconSpin = new GameObject("Antena / sygnalizator").transform;
            _beaconSpin.SetParent(root, false);
            _beaconSpin.localPosition = new Vector3(8.65f, 6.25f, 8.0f);
            FxPart(_beaconSpin, "Antena / lampa czerwona", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.28f,
                GraphicsEmissive("beacon-red", new Color(1f, 0.14f, 0.08f), 2.5f));
            var bl = _beaconSpin.gameObject.AddComponent<Light>();
            bl.type = LightType.Point;
            bl.color = new Color(1f, 0.18f, 0.10f);
            bl.intensity = 2.0f;
            bl.range = 10f;
            bl.shadows = LightShadows.None;
            _stationBlinkLights.Add(bl);

            // Animated server rack LED indicators inside Studio B
            for (int i = 0; i < 4; i++)
            {
                Color c = (i % 2 == 0) ? new Color(0.18f, 0.95f, 0.56f) : new Color(1f, 0.52f, 0.14f);
                FxPart(root, "Nadajnik / dioda", PrimitiveType.Cube,
                    new Vector3(5.6f + i * 0.45f, 2.15f, 5.74f), new Vector3(0.09f, 0.09f, 0.04f),
                    GraphicsEmissive("led-" + i, c, 2.2f));
            }
        }

        private void BuildRichOfficeDressing(Transform root)
        {
            // Glowing queue number board ("NR 217 • PRZERWA")
            var board = FxPart(root, "Urząd / wyświetlacz kolejki", PrimitiveType.Cube,
                new Vector3(-1.6f, 2.72f, 38.76f), new Vector3(1.65f, 0.46f, 0.08f),
                EstateMaterial(new Color(0.05f, 0.07f, 0.08f)));
            var qgo = new GameObject("Urząd / tekst kolejki");
            // The board is a scaled cube; parenting the font to it distorted the letters.
            qgo.transform.SetParent(root, false);
            qgo.transform.localPosition = board.transform.localPosition + new Vector3(0, 0, -.045f);
            _queueDisplay = qgo.AddComponent<TextMesh>();
            _queueDisplay.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BindAdventureWorldText(_queueDisplay);
            _queueDisplay.characterSize = .032f;
            _queueDisplay.fontSize = 44;
            _queueDisplay.anchor = TextAnchor.MiddleCenter;
            _queueDisplay.alignment = TextAlignment.Center;
            _queueDisplay.color = new Color(1f, 0.62f, 0.18f);
            _queueDisplay.text = "NR 217 • PRZERWA";

            // Potted indoor ficus plants in corners
            foreach (var p in new[] { new Vector3(-5.9f, 0, 28.8f), new Vector3(5.9f, 0, 28.8f), new Vector3(5.9f, 0, 44.1f) })
            {
                FxPart(root, "Donica biurowa", PrimitiveType.Cylinder, p + Vector3.up * 0.28f, new Vector3(0.46f, 0.28f, 0.46f), EstateMaterial(new Color(0.55f, 0.28f, 0.18f)),solid:true);
                FxPart(root, "Fikus / pień", PrimitiveType.Cylinder, p + Vector3.up * 0.85f, new Vector3(0.07f, 0.42f, 0.07f), EstateMaterial(new Color(0.32f, 0.20f, 0.12f)));
                FxPart(root, "Fikus / korona", PrimitiveType.Sphere, p + Vector3.up * 1.45f, new Vector3(0.85f, 0.95f, 0.85f), EstateMaterial(new Color(0.14f, 0.34f, 0.19f)));
            }

            // Brass stanchions with red velvet queue rope!
            var brass = EstateMaterial(new Color(0.76f, 0.56f, 0.22f));
            brass.SetFloat("_Metallic", 0.78f);
            brass.SetFloat("_Glossiness", 0.62f);
            var rope = EstateMaterial(new Color(0.58f, 0.08f, 0.08f));
            Vector3[] posts = { new Vector3(1.8f, 0, 32.0f), new Vector3(1.8f, 0, 34.4f), new Vector3(1.8f, 0, 36.8f) };
            for (int i = 0; i < posts.Length; i++)
            {
                FxPart(root, "Słupek kolejki", PrimitiveType.Cylinder, posts[i] + Vector3.up * 0.45f, new Vector3(0.06f, 0.45f, 0.06f), brass,solid:true);
                FxPart(root, "Słupek / podstawa", PrimitiveType.Cylinder, posts[i] + Vector3.up * 0.03f, new Vector3(0.28f, 0.03f, 0.28f), brass,solid:true);
                if (i + 1 < posts.Length)
                    EstatePipe(root, "Sznur kolejki", posts[i] + Vector3.up * 0.78f, posts[i + 1] + Vector3.up * 0.78f, 0.025f, rope.color);
            }
        }

        private void EnsureFocusRing()
        {
            if (_focusRing != null || _adventureRoot == null) return;
            var ring = new GameObject("LOBO / wskaźnik interakcji");
            ring.transform.SetParent(_adventureRoot.transform, false);
            var mat = GraphicsEmissive("focus-ring", new Color(1f, 0.76f, 0.26f), 1.6f);
            const int segments=48;
            var verts=new Vector3[segments*2];var idx=new int[4*9*6];
            for(int i=0;i<segments;i++){
                float angle=i*Mathf.PI*2/segments;
                var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                int v=i*2,next=(v+2)%verts.Length;
                verts[v]=dir*.396f;verts[v+1]=dir*.435f;
                if(i%12>=9)continue;
                int k=(i/12*9+i%12)*6;
                idx[k]=v;idx[k+1]=next;idx[k+2]=v+1;
                idx[k+3]=v+1;idx[k+4]=next;idx[k+5]=next+1;
            }
            var mesh=new Mesh{name="Pierścień interakcji",vertices=verts,triangles=idx};
            mesh.RecalculateNormals();mesh.RecalculateBounds();_estateMeshes.Add(mesh);
            ring.AddComponent<MeshFilter>().sharedMesh=mesh;
            var outline=ring.AddComponent<MeshRenderer>();outline.sharedMaterial=mat;
            outline.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.SetActive(false);
            _focusRing = ring.transform;
        }

        private void UpdateAdventureGraphics()
        {
            float t = Time.unscaledTime;
            if(_busNormal!=null&&_busAnomaly!=null&&_busAnomaly.activeSelf!=(t<_busSignalUntil)){
                _busAnomaly.SetActive(t<_busSignalUntil);
                _busNormal.SetActive(t>=_busSignalUntil);
            }
            if(_adventurePlayer!=null&&t>=_estatePoolRefreshAt){
                _estatePoolRefreshAt=t+.35f;var pos=_adventurePlayer.transform.position;
                Light first=null,second=null,third=null;float d1=400f,d2=400f,d3=400f;
                foreach(var lamp in _estatePoolLights){if(lamp==null)continue;float d=(lamp.transform.position-pos).sqrMagnitude;
                    if(d<d1){third=second;d3=d2;second=first;d2=d1;first=lamp;d1=d;}
                    else if(d<d2){third=second;d3=d2;second=lamp;d2=d;}else if(d<d3){third=lamp;d3=d;}
                }
                bool extra=!IsCompactDevice&&ResolutionRank(_estateResolution)>=2;
                SelectStreetLights(first,second,extra?third:null);
            }
            if(_adventurePlayer!=null){
                var pos=_adventurePlayer.transform.position;
                TickCourtyardWind(t,pos);
                for(int i=_litStreet.Count-1;i>=0;i--){
                    var lamp=_litStreet[i];
                    if(lamp==null){_litStreet.RemoveAt(i);continue;}
                    bool near=SelectedStreetLight(lamp);
                    if(lamp==_covenLight){
                        if(lamp.enabled!=near)lamp.enabled=near;
                        if(!near)_litStreet.RemoveAt(i);
                        continue;
                    }
                    float dist=(lamp.transform.position-pos).sqrMagnitude;
                    float target=near?(lamp.type==LightType.Spot?1.86f:1.52f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(72,265,dist))):0;
                    float current=lamp.intensity;
                    float next=Mathf.MoveTowards(current,target,Time.unscaledDeltaTime*4.5f);
                    if(next!=current)lamp.intensity=next;
                    bool lit=next>.001f;
                    if(lamp.enabled!=lit)lamp.enabled=lit;
                    if(!lit&&!near)_litStreet.RemoveAt(i);
                }
                UpdateStreetAmbientVisuals(t,pos);
            }
            // Subtle sky dome follows player horizontally so horizon is never reached
            if (_adventurePlayer != null)
            {
                foreach (var dome in _skyDomes)
                {
                    if (dome == null) continue;
                    dome.transform.position = new Vector3(_adventurePlayer.transform.position.x, 0f, _adventurePlayer.transform.position.z);
                }
            }
            // Gently glide pond ducks in ellipses
            int duckCount=_adventurePlayer!=null&&(_adventurePlayer.transform.localPosition-
                new Vector3(12.6f,0,-99.1f)).sqrMagnitude<1600f?_pondDucks.Count:0;
            for (int i = 0; i < duckCount; i++)
            {
                var d = _pondDucks[i];
                if (d == null) continue;
                float a = t * (0.28f + i * 0.07f) + i * 3.14f;
                Vector3 next = new Vector3(12.6f + Mathf.Cos(a) * 1.35f, 0.24f + Mathf.Sin(t * 2f + i) * 0.012f, -99.1f + Mathf.Sin(a) * 2.15f);
                Vector3 dir = next - d.localPosition; dir.y = 0;
                d.localPosition = next;
                if (dir.sqrMagnitude > 0.00001f) d.localRotation = Quaternion.LookRotation(dir);
            }
            // Rotate / pulse antenna beacon
            if (_stationBlinkLights.Count > 0 && _stationBlinkLights[0] != null)
                _stationBlinkLights[0].intensity = 0.8f + 1.8f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 3.2f), 3f);

            // Queue display comedic updates in Urząd
            if (_queueDisplay != null && t >= _queueDisplayAt)
            {
                _queueDisplayAt = t + 3.4f;
                string[] msgs = { "NR 217 • PRZERWA", "NR 217 • OBIEG", "NR 217 • PODPIS", "NR 217 • 02:17" };
                _queueDisplay.text = msgs[_queueDisplayTick++ % msgs.Length];
            }

            // Keep the marker on the selected surface, including wall controls and
            // raised objects. Character markers stay at the actor's feet.
            if(_adventureFocus==null||_focusShape==null||!_focusShape.enabled||
               !_adventureFocus.gameObject.activeInHierarchy||_adventureRadioOpen||_shot!=Interlude.None){
                if(_focusRing!=null&&_focusRing.gameObject.activeSelf)_focusRing.gameObject.SetActive(false);
                return;
            }
            EnsureFocusRing();
            if(_focusRing==null)return;
            if(!_focusRing.gameObject.activeSelf)_focusRing.gameObject.SetActive(true);
            float scale=1;
            if(_estateActors.ContainsKey(_adventureFocus.Id)){
                _focusRing.SetPositionAndRotation(_adventureFocus.transform.position+Vector3.up*.035f,Quaternion.identity);
            }else{
                var bounds=_focusShape.bounds;
                var eye=_adventurePlayer.transform.position+Vector3.up*.9f;
                var point=_focusShape.ClosestPoint(eye);
                var normal=(eye-point).normalized;
                if(normal.sqrMagnitude<.01f)normal=Vector3.up;
                // Keep small items centred, with a slight offset towards the viewer.
                float extent=bounds.extents.magnitude;
                if(extent<.55f){
                    point=bounds.center+normal*Vector3.Dot(point-bounds.center,normal);
                    scale=Mathf.Clamp(extent*2.35f,.38f,1f);
                }else scale=.74f;
                _focusRing.SetPositionAndRotation(point+normal*.028f,Quaternion.FromToRotation(Vector3.up,normal));
            }
            if(!_motionReduced)scale*=.99f+.055f*Mathf.Sin(t*4.5f);
            _focusRing.localScale=new Vector3(scale,1,scale);
        }

        private void ClearAdventureGraphics()
        {
            foreach (var dome in _skyDomes) if (dome != null) Destroy(dome);
            _skyDomes.Clear();
            _pondDucks.Clear();
            _estatePoolLights.Clear();_litStreet.Clear();_litHalos.Clear();_estatePoolRefreshAt=0;
            _rotorMesh=null;_moteFalloff=null;
            _estateLampHalos.Clear();_streetHaloMaterial=null;_streetHaloProps=null;
            _parkWaterMaterial=null;_parkWaterNext=0;
            if(_retailGlassMaterial!=null)Destroy(_retailGlassMaterial);
            _retailGlassMaterial=null;_busNormal=_busAnomaly=null;_busSignalUntil=0;
            _lineSet=_lineBus=_lineSlip=null;_lineDoors=null;_lineWheels=null;_lineLantern=null;
            _washing.Clear();_fans.Clear();_windNext=0;
            _nearLampA=_nearLampB=_nearLampC=null;
            _stationBlinkLights.Clear();
            _ambientMotes = null;
            _beaconSpin = null;
            _focusRing = null;
            _queueDisplay = null;
        }

        // Empty marker component removed immediately; keeps helper local.
        private sealed class CylinderColliderWorkaroundHelper : MonoBehaviour { }
    }
}
