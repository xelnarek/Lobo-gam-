using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    // Prolog is a genuine walkable 3D location in the independent adventure world.
    // The existing station is a second area, not a reskinned investigation panel.
    public sealed partial class LoboUnityShell
    {
        private sealed class EstateActor
        {
            public GameObject root;
            public TextMesh caption;
            public AdventureModelMotion motion;
            public float retryWalkAt,detourUntil,lastGreeting,walkElapsed,greetEndAt;
            public int walkSlot;
            public Vector3 detour;
        }
        private readonly Dictionary<string,EstateActor> _estateActors=new Dictionary<string,EstateActor>();
        private readonly List<(MeshRenderer front,MeshRenderer back,Vector3 centre)> _estateSigns=new List<(MeshRenderer,MeshRenderer,Vector3)>();
        private float _estateSignRefreshAt;
        private int _estateSignSlice;
        private TextMesh _visibleEstateCaption;
        private GameObject _estateGate;
        private GameObject _breadLeadBag;

        private Material _worldTextMaterial;
        private Font _worldTextFont;
        private void BindAdventureWorldText(TextMesh text)
        {
            var renderer=text.GetComponent<MeshRenderer>();
            if(renderer==null||text.font==null)return;
            if(_worldTextMaterial==null){
                var shader=Resources.Load<Shader>("Art/Interface/WorldTextDepth");
                if(shader!=null&&shader.isSupported){
                    _worldTextFont=text.font;
                    _worldTextMaterial=new Material(shader){name="LOBO / napisy w przestrzeni",mainTexture=text.font.material.mainTexture};
                }
            }
            renderer.sharedMaterial=_worldTextMaterial!=null&&text.font==_worldTextFont?_worldTextMaterial:text.font.material;
        }
        private void ClearAdventureWorldText()
        {
            if(_worldTextMaterial!=null)Destroy(_worldTextMaterial);
            _worldTextMaterial=null;_worldTextFont=null;_estateSignRefreshAt=0;_estateSignSlice=0;
        }

        private void EstateSign(string title,Vector3 position,float size=.22f,float facing=0,bool doubleSided=false)
        {
            if(doubleSided){
                var board=new GameObject("Osiedle / tablica dwustronna");
                board.transform.SetParent(_adventureRoot.transform,false);
                board.transform.localPosition=position;
                board.transform.localRotation=Quaternion.Euler(0,facing,0);
                float w=Mathf.Clamp(0.65f+title.Length*size*0.24f,1.4f,5.6f);
                float h=Mathf.Clamp(size*2.4f,0.28f,0.68f);
                var plaque=GameObject.CreatePrimitive(PrimitiveType.Cube);
                plaque.name="Tablica / emalia";
                plaque.transform.SetParent(board.transform,false);
                plaque.transform.localScale=new Vector3(w,h,0.06f);
                plaque.GetComponent<Renderer>().sharedMaterial=EstateMaterial(new Color(.05f,.11f,.13f));
                var plateCollider=plaque.GetComponent<Collider>();if(plateCollider!=null){plateCollider.enabled=false;Destroy(plateCollider);}
                MeshRenderer firstFace=null;
                for(int side=-1;side<=1;side+=2){
                    var face=new GameObject("Napis");
                    face.transform.SetParent(board.transform,false);
                    face.transform.localPosition=new Vector3(0,0,side*0.036f);
                    face.transform.localRotation=Quaternion.Euler(0,side>0?180:0,0);
                    var t=face.AddComponent<TextMesh>();
                    t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    var faceRenderer=face.GetComponent<MeshRenderer>();BindAdventureWorldText(t);faceRenderer.enabled=false;
                    if(side<0)firstFace=faceRenderer;else _estateSigns.Add((firstFace,faceRenderer,board.transform.position));
                    t.text=title;t.characterSize=size*.50f;t.fontSize=44;
                    t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;
                    t.color=new Color(.96f,.92f,.76f);
                    float width=faceRenderer.localBounds.size.x;
                    if(width>w-.12f)face.transform.localScale=Vector3.one*((w-.12f)/width);
                }
                return;
            }
            var label=new GameObject("Osiedle / napis");
            label.transform.SetParent(_adventureRoot.transform,false);
            label.transform.localPosition=position;label.transform.localRotation=Quaternion.Euler(0,facing,0);
            var text=label.AddComponent<TextMesh>();
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var signRenderer=label.GetComponent<MeshRenderer>();BindAdventureWorldText(text);signRenderer.enabled=false;_estateSigns.Add((signRenderer,null,label.transform.position));
            text.text=title;text.characterSize=size*.50f;text.fontSize=44;text.anchor=TextAnchor.MiddleCenter;
            text.alignment=TextAlignment.Center;text.color=new Color(.94f,.91f,.75f);
        }

        private void EstateActorAt(string asset,string id,string name,Vector3 pos,float scale,bool interactable=true)
        {
            bool civilianVariant=asset=="Dozorca"&&CivilianWardrobeId(id);
            if(civilianVariant)asset="Piotr";
            var prefab=LoadAdventureCharacter(asset);if(prefab==null)return;
            var go=SpawnAdventureModel(prefab,_adventureRoot.transform,name,scale);
            if(civilianVariant){
                // Subtle body-build differences without moving the rig, changing
                // height, reducing triangles or introducing new collision proxies.
                var model=go.transform.GetChild(0);var body=model.localScale;
                float width=id=="estate-gym-lutek"?1.17f:id=="estate-marek15"?1.06f:id=="estate-zdzislaw"?.94f:id=="estate-park-waldek"?1.10f:id=="estate-courier"?.97f:1f;
                model.localScale=new Vector3(body.x*width,body.y,body.z*width);
            }
            go.transform.localPosition=pos;
            go.transform.localRotation=Quaternion.Euler(0,180,0);
            if(interactable){
                var col=go.AddComponent<CapsuleCollider>();col.radius=id=="estate-bombel"?.43f:.36f;col.height=1.6f;col.center=Vector3.up*.83f;
                var target=go.AddComponent<LoboAdventureInteractable>();target.Id=id;target.Prompt="Rozmowa: "+name;
            }
            var label=new GameObject("Osiedle / imię świadka");label.transform.SetParent(go.transform,false);label.transform.localPosition=Vector3.up*(scale+.28f);
            var caption=label.AddComponent<TextMesh>();caption.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");BindAdventureWorldText(caption);
            caption.text=name;caption.characterSize=.038f;caption.fontSize=42;caption.anchor=TextAnchor.MiddleCenter;caption.alignment=TextAlignment.Center;caption.color=Color.white;label.SetActive(false);
            _estateActors[id]=new EstateActor{walkSlot=_estateActors.Count,root=go,caption=caption,motion=asset=="Michal"&&id=="estate-michal"?AdventureModelMotion.Attach(go,"AdventureCC0/"+asset,scale,true,civilianVariant,garageStyle:true):AdventureModelMotion.Attach(go,"AdventureCC0/"+asset,scale,true,civilianVariant)};
            ApplyResidentWardrobe(go,id);
            _estateActors[id].motion?.DressResident(id);
            if(civilianVariant)ApplyCivilianWardrobe(go,id);
        }

        // Preserve the textured, rigged 12.5k-triangle civilian model. Only the two
        // actual caretakers keep the construction-worker outfit. No bag/portrait from Piotr.
        private static bool CivilianWardrobeId(string id)=>id=="estate-gym-lutek"||id=="estate-marek15"||id=="estate-courier"||
            id=="estate-park-mirek"||id=="estate-zdzislaw"||id=="estate-park-waldek"||id=="estate-jarek";

        private void ApplyCivilianWardrobe(GameObject actor,string id)
        {
            var source=Resources.Load<Texture2D>("AdventureMaterials/Piotr-albedo");
            if(source==null||!source.isReadable)return;
            Color32 shirt,pants;bool greyHair=false;
            switch(id){
                case "estate-marek15":shirt=new Color32(93,142,91,255);pants=new Color32(153,116,76,255);greyHair=true;break;
                case "estate-courier":shirt=new Color32(70,118,182,255);pants=new Color32(64,70,78,255);break;
                case "estate-gym-lutek":shirt=new Color32(209,112,37,255);pants=new Color32(51,78,101,255);break;
                case "estate-park-mirek":shirt=new Color32(70,153,154,255);pants=new Color32(90,105,143,255);break;
                case "estate-jarek":shirt=new Color32(31,53,85,255);pants=new Color32(27,44,74,255);break;
                case "estate-zdzislaw":shirt=new Color32(143,80,124,255);pants=new Color32(135,135,125,255);greyHair=true;break;
                default:shirt=new Color32(164,77,68,255);pants=new Color32(102,110,117,255);break;
            }
            // Source atlas colour clusters: grey cloth and blue denim. Keep skin
            // and highlights unmodified, preserve seams and the original texels' luminance.
            var pixels=source.GetPixels32();
            for(int i=0;i<pixels.Length;i++){
                Color32 p=pixels[i];int max=Mathf.Max(p.r,Mathf.Max(p.g,p.b)),min=Mathf.Min(p.r,Mathf.Min(p.g,p.b));
                bool denim=p.b>p.r+5&&p.b>p.g+2&&max<160;
                bool cloth=max-min<=25&&max>42&&max<185;
                bool darkBrown=(greyHair||id=="estate-jarek")&&p.r>p.g+8&&p.g>p.b+5&&max<96;
                if(!denim&&!cloth&&!darkBrown)continue;
                Color32 tint=denim?pants:darkBrown?(id=="estate-jarek"?new Color32(137,82,52,255):new Color32(159,153,145,255)):shirt;
                float brightness=(.299f*p.r+.587f*p.g+.114f*p.b)/92f;
                if(cloth&&!denim&&!darkBrown){
                    int u=i%source.width,v=i/source.width;
                    // Use the existing cloth mask, not a full-image filter:
                    // cheeks, eyes, hair and denim remain identical.
                    float pattern=id=="estate-zdzislaw"||id=="estate-park-waldek"?
                        ((u%48<9||v%48<9)?.90f:1.04f):
                        id=="estate-park-mirek"?(v%36<5?.90f:1.015f):
                        id=="estate-marek15"?((u+v)%8<2?.945f:1.025f):1f;
                    brightness*=pattern;
                }
                pixels[i]=new Color32((byte)Mathf.Clamp(tint.r*brightness,0,255),(byte)Mathf.Clamp(tint.g*brightness,0,255),(byte)Mathf.Clamp(tint.b*brightness,0,255),p.a);
            }
            var variant=CreateAdventureTexture(new Texture2D(source.width,source.height,TextureFormat.RGBA32,true,false));
            variant.name="LOBO / cywilny strój "+id;variant.filterMode=FilterMode.Trilinear;variant.anisoLevel=source.anisoLevel;
            variant.wrapMode=source.wrapMode;variant.SetPixels32(pixels);variant.Apply(true,true);
            foreach(var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++){
                    var material=slots[i];if(material==null)continue;
                    string property=material.HasProperty("baseColorTexture")&&material.GetTexture("baseColorTexture")==source?"baseColorTexture":
                        material.HasProperty("_MainTex")&&material.GetTexture("_MainTex")==source?"_MainTex":null;
                    if(property==null)continue;
                    var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block,i);block.SetTexture(property,variant);renderer.SetPropertyBlock(block,i);
                }
            }
        }

        private static readonly Color[] EstateWardrobe={new Color(.43f,.29f,.19f),new Color(.36f,.42f,.29f),new Color(.29f,.43f,.51f),new Color(.49f,.31f,.34f),new Color(.44f,.45f,.40f),new Color(.23f,.27f,.43f)};
        private void ApplyResidentWardrobe(GameObject actor,string id)
        {
            // Reused lightweight rigs are visually differentiated via per-slot
            // PBR overrides (no extra texture, material assets or altered faces).
            uint hash=2166136261;foreach(char ch in id)hash=unchecked((hash^ch)*16777619u);
            Color tint=EstateWardrobe[(int)(hash%(uint)EstateWardrobe.Length)];
            foreach(var renderer in actor.GetComponentsInChildren<Renderer>(true)){
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++){
                    var mat=slots[i];if(mat==null)continue;string n=mat.name.ToLowerInvariant();
                    bool courierVest=id=="estate-courier"&&renderer.name.Contains("pas odblaskowy");
                    bool clothing=n=="shirt"||n=="purple"||n=="lightblue"||n=="red_dark"||n=="pants"||n=="lightbrown"||n=="socks";
                    string part=renderer.name.ToLowerInvariant();
                    bool trousers=part.Contains("legs")||n=="pants";bool footwear=part.Contains("feet")||n=="socks";
                    bool ginger=id=="estate-michal"&&n=="hair";
                    bool complexion=id=="estate-michal"&&n=="skin";
                    bool tomasz=id=="estate-tomasz"&&(clothing||footwear||n=="hair"||((trousers||part.Contains("body"))&&n=="skin"));
                    if(!clothing&&!courierVest&&!ginger&&!complexion&&!tomasz)continue;
                    var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block,i);
                    Color c=trousers?EstateWardrobe[(int)((hash+3u)%(uint)EstateWardrobe.Length)]*.66f:footwear?EstateWardrobe[(int)((hash+5u)%(uint)EstateWardrobe.Length)]*.72f:tint;
                    if(id=="estate-bombel")c=trousers?new Color(.11f,.19f,.30f):footwear?new Color(.47f,.12f,.095f):new Color(.44f,.13f,.19f);
                    if(id=="estate-michal")c=complexion?new Color(.83f,.66f,.57f):ginger?new Color(.64f,.25f,.095f):trousers?new Color(.18f,.19f,.21f):new Color(.26f,.37f,.28f);
                    if(id=="estate-neighbor")c=trousers?new Color(.48f,.41f,.25f):footwear?new Color(.18f,.21f,.19f):new Color(.32f,.18f,.48f);
                    if(tomasz)c=footwear?new Color(.075f,.079f,.086f):n=="hair"?new Color(.046f,.031f,.024f):new Color(.032f,.037f,.047f);
                    if(courierVest)c=new Color(.12f,.34f,.65f);
                    if(mat.HasProperty("baseColorFactor"))block.SetColor("baseColorFactor",c);
                    else if(mat.HasProperty("_Color"))block.SetColor("_Color",c);
                    if(mat.HasProperty("metallicFactor"))block.SetFloat("metallicFactor",.015f);
                    if(mat.HasProperty("roughnessFactor"))block.SetFloat("roughnessFactor",.78f);
                    if(mat.HasProperty("_Metallic"))block.SetFloat("_Metallic",.015f);
                    if(mat.HasProperty("_Glossiness"))block.SetFloat("_Glossiness",.22f);
                    if(courierVest&&mat.HasProperty("_EmissionColor"))block.SetColor("_EmissionColor",Color.black);
                    renderer.SetPropertyBlock(block,i);
                }
            }
        }

        private void BuildHousingEstate()
        {
            _estateActors.Clear();_estateSigns.Clear();
            Color asphalt=new Color(.10f,.13f,.16f),concrete=new Color(.30f,.31f,.29f),plaster=new Color(.38f,.37f,.33f);
            Color windows=new Color(.16f,.27f,.32f),warm=new Color(.75f,.49f,.20f),wood=new Color(.32f,.22f,.13f);
            _adventureCreateBlock("Osiedle / dziedziniec",new Vector3(0,-.2f,-31),new Vector3(23,.4f,22),asphalt);
            _adventureCreateBlock("Osiedle / chodnik lewy",new Vector3(-6,.04f,-31),new Vector3(2,.08f,20),concrete);
            _adventureCreateBlock("Osiedle / chodnik prawy",new Vector3(6,.04f,-31),new Vector3(2,.08f,20),concrete);
            BuildEstateGroundTreatment();
            BuildTallEstateFacades(plaster,windows,warm,concrete);
            BuildEstatePlayground();
            BuildBiedronkaFront();
            // Boundaries are actual collisions, with a single release gate.
            _adventureCreateBlock("Klatka nr 4 / lewa",new Vector3(-5.4f,1.35f,-37.4f),new Vector3(7.2f,2.7f,.28f),concrete);
            _adventureCreateBlock("Klatka nr 4 / prawa",new Vector3(5.4f,1.35f,-37.4f),new Vector3(7.2f,2.7f,.28f),concrete);
            BuildIkarCourtyard(asphalt,concrete,plaster,windows,warm);
            // The previous transverse bench blocked the natural walk-up to Halina
            // and its backrest occluded the interaction ray. Move a real bench
            // beside, not across, the pedestrian approach.
            var halinaSeat=StreetBench("Ławka Haliny");
            halinaSeat.transform.localPosition=new Vector3(-6.3f,.08f,-28.3f);
            halinaSeat.transform.localRotation=Quaternion.Euler(0,90,0);
            AddModeledObstacle(halinaSeat);
            var listStand=_adventureCreateBlock("Stolik przy klatce",new Vector3(0,.35f,-31.2f),new Vector3(.75f,.70f,.45f),concrete);
            if(YardProp("YardStand",_adventureRoot.transform,new Vector3(0,0,-31.2f))!=null)
                listStand.GetComponent<Renderer>().enabled=false;
            var shoppingList=AdventureTarget("Lista zakupów Piotra","estate-list","Lista: chleb, mleko, ogórki. Zabezpiecz jako pierwszy trop.",
                new Vector3(0,.715f,-31.2f),new Vector3(.45f,.03f,.28f),new Color(.87f,.82f,.66f));
            shoppingList.transform.localRotation=Quaternion.Euler(0,-8,0);
            BuildLostMinutes();
            var block=LoadAdventureCharacter("Blok");if(block!=null)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var model=SpawnAdventureModel(block,_adventureRoot.transform,"Zabudowa osiedla",11f);
                    model.transform.localPosition=new Vector3(side*15f,0,-25f);model.transform.localRotation=Quaternion.Euler(0,side*90,0);
                }
            }
            var kiosk=LoadAdventureCharacter("Kiosk");if(kiosk!=null)
            {
                var store=SpawnAdventureModel(kiosk,_adventureRoot.transform,"Kiosk osiedlowy",2.5f);
                store.transform.localPosition=new Vector3(7.6f,0,-32.2f);store.transform.localRotation=Quaternion.identity;AddModeledObstacle(store);
            }
            EstateSign("KIOSK  •  PRASA  •  BILETY",new Vector3(7.5f,2.15f,-31.2f),.13f,0f,true);
            EstateActorAt("Halina","estate-halina","Pani Halina",new Vector3(-4.4f,0,-26.5f),1.63f);
            EstateActorAt("Sprzedawczyni","estate-shop","Pani Bułeczka",new Vector3(4.05f,0,-28.3f),1.69f);
            EstateActorAt("Dozorca","estate-watch","Pan Wiesiek",new Vector3(-3.9f,0,-22.1f),1.72f);
            EstateActorAt("Tesciowa","estate-mother","Teściowa Joanny",new Vector3(-13.8f,0,-56.9f),1.65f);
            EstateActorAt("Dozorca","estate-courier","Kurier Zenek",new Vector3(-14.1f,0,-64.2f),1.72f);
            BuildNeighborhoodCharacters();
            // Keep paper targets OUTSIDE the physical bench and witness capsule.
            var discoveries=new[]{new Vector3(6.7f,.07f,-32),new Vector3(-5.8f,.07f,-42),new Vector3(-13,.07f,-57.7f),new Vector3(8.5f,.07f,-82),new Vector3(5.5f,.07f,-64.5f)};
            for(int i=0;i<discoveries.Length;i++){
                if((_adventureProgress.neighborhoodDiscoveries&(1<<i))!=0)continue;
                var paper=AdventureTarget("Osiedlowa notatka","estate-discovery-"+i,"Sprawdź znalezisko.",discoveries[i],new Vector3(.32f,.026f,.23f),new Color(.83f,.77f,.56f));
                paper.transform.localRotation=Quaternion.Euler(0,(i+1)*13-8,0);
                MountEvidence(paper,"Notice"+(i+1));
            }
            _estateCourierStop=1;_estateCourierWait=Time.unscaledTime+2f;
            if(!_adventureProgress.estateSecretFound)
                AdventureTarget("Paragon 0000","estate-secret","Dziwny papierek przy koszu. Przyprowadź Kluskę.",
                    new Vector3(-6.9f,.06f,-35.7f),new Vector3(.26f,.035f,.15f),new Color(.75f,.69f,.48f));

            var scent=AdventureTarget("Szal Piotra","estate-scent","Podejdź z Kluską. Pies rozpoznaje zapach szala.",
                new Vector3(-5.4f,.12f,-22.8f),new Vector3(.65f,.14f,.38f),new Color(.13f,.24f,.39f));
            _adventureClueTargets.Add(scent.GetComponent<LoboAdventureInteractable>());
            _adventureCreateBlock("Tablica / słup",new Vector3(0,.9f,-20.4f),new Vector3(.12f,1.8f,.12f),wood);
            AdventureTarget("Tablica osiedlowa","estate-board","Połącz godziny z zeznań, wybierz następny trop.",
                new Vector3(0,1.45f,-20.5f),new Vector3(1.7f,.9f,.12f),wood);
            EstateSign("TABLICA OGŁOSZEŃ",new Vector3(0,1.65f,-20.59f),.12f);
            // Small paper notices sit on the front surface without colliders.
            for(int i=0;i<5;i++){
                float x=-.55f+i*.27f;
                var note=_adventureCreateBlock("Tablica / ogłoszenie",new Vector3(x,1.29f+(i%2)*.08f,-20.575f),new Vector3(.20f,.22f,.012f),i==2?new Color(.78f,.72f,.55f):new Color(.87f,.84f,.72f),false);
                note.transform.localRotation=Quaternion.Euler(0,0,(i-2)*3f);
            }
            _estateGate=_adventureCreateBlock("Brama do stacji",new Vector3(0,1.0f,-19.8f),new Vector3(19,2,.22f),new Color(.23f,.27f,.29f));
            _estateGate.SetActive(!_adventureProgress.estateSolved);
            AddAdventureLight(new Vector3(0,3.8f,-30),new Color(1f,.82f,.62f),1.8f,16);
            AddAdventureLight(new Vector3(4,3.2f,-25),new Color(.65f,.79f,1f),1.6f,12);
            AddAdventureLight(new Vector3(-4,3,-22),new Color(1f,.63f,.38f),.9f,11);

            // The estate needs its own concrete, asphalt, plaster and worn timber
            // surfaces; they share a tiny local texture set across all repeated props.
            var asphaltTex=Resources.Load<Texture2D>("AdventureMaterials/asphalt");
            if(asphaltTex==null)asphaltTex=CreateAdventureTexture(LoboTextures.CreateConcrete(256));
            Vector2 asphaltTiling=new Vector2(8,6);
            ApplyAdventureSurface(asphalt,asphaltTex,asphaltTiling,new Color(.67f,.71f,.78f),.34f,.025f);
            var asphaltNormal=Resources.Load<Texture2D>("AdventureMaterials/asphalt-normal");
            if(asphaltNormal!=null && _adventureMaterials.TryGetValue(asphalt,out Material asphaltMaterial))
            {
                asphaltMaterial.EnableKeyword("_NORMALMAP");
                asphaltMaterial.SetTexture("_BumpMap",asphaltNormal);
                asphaltMaterial.SetTextureScale("_BumpMap",asphaltTiling);
                asphaltMaterial.SetFloat("_BumpScale",.38f);
            }
            ApplyAdventureSurface(concrete,CreateAdventureTexture(LoboTextures.CreateConcrete(256)),
                new Vector2(3,2),new Color(.87f,.88f,.84f),.10f,0f);
            Texture2D facade=Resources.Load<Texture2D>("Art/Office/plaster");
            if(facade==null)facade=CreateAdventureTexture(LoboTextures.CreateConcrete(256));
            ApplyAdventureSurface(plaster,facade,new Vector2(8,10),new Color(.79f,.76f,.69f),.12f,0f);
            Texture2D timber=Resources.Load<Texture2D>("Art/polyhaven_wood_planks");
            if(timber==null)timber=CreateAdventureTexture(LoboTextures.CreateWood(256));
            ApplyAdventureSurface(wood,timber,new Vector2(2,1),new Color(.70f,.57f,.42f),.24f,.015f);
            if(_adventureMaterials.TryGetValue(warm,out Material windowGlow) && windowGlow!=null)
            {
                windowGlow.EnableKeyword("_EMISSION");
                windowGlow.SetColor("_EmissionColor",new Color(.72f,.32f,.11f)*.42f);
            }

            var streetLamp=LoadAdventureCharacter("Lamp");
            if(streetLamp!=null)
            {
                var lamp=SpawnAdventureModel(streetLamp,_adventureRoot.transform,"Latarnia osiedlowa",4.1f);
                lamp.transform.localPosition=new Vector3(-7.2f,0,-29.4f);
                lamp.transform.localRotation=Quaternion.Euler(0,18,0);AddLampObstacle(lamp);
            }
            _adventureCreateBlock("Kosz na odpady",new Vector3(7.7f,.44f,-29.4f),
                new Vector3(.65f,.88f,.58f),new Color(.075f,.095f,.11f),true);
            _adventureCreateBlock("Schodek do klatki",new Vector3(-8.8f,.11f,-31.0f),
                new Vector3(1.0f,.22f,1.35f),concrete,false);
            _adventureCreateBlock("Drzwi klatki",new Vector3(-8.87f,1.05f,-31.0f),
                new Vector3(.08f,1.9f,1.05f),wood,false);
            EstateSign("KLATKA 4",new Vector3(-8.58f,2.1f,-31f),.12f,-90);
            EstateSign("NIE TRZASKAĆ – ZUPA W TOKU",new Vector3(-8.57f,1.77f,-30.7f),.052f,-90);
            EstateSign("SPRZEDAM MALUCHA. STAN: NADZIEJA",new Vector3(-8.57f,1.43f,-33.5f),.057f,-90);
            BuildDistributedEstateProps();
            BuildBreadLeadProp();
            BuildWhistler();BuildLetters();
            BuildRichEstateDressing();
            BuildNewWroclawQuests();
        }

        // A small physical scene with reused materials and no new collision on the walkway.
        private void BuildBreadLeadProp()
        {
            Color kraft=new Color(.68f,.47f,.25f);
            Vector3 position=new Vector3(5.15f,.24f,-30.05f);
            _breadLeadBag=AdventureTarget("Torba Piotra / reklamacja","estate-bread-bag",
                "Pokaż torbę Klusce i sprawdź kwit.",position,new Vector3(.42f,.48f,.27f),kraft);
            MountEvidence(_breadLeadBag,"BreadBag");
            _adventureClueTargets.Add(_breadLeadBag.GetComponent<LoboAdventureInteractable>());
            _breadLeadBag.SetActive(_adventureProgress.breadLeadStage==1);
        }

        private bool TryBreadLeadBag()
        {
            bool dogNear=_adventureKluska!=null && _breadLeadBag!=null &&
                Vector3.Distance(_adventureKluska.transform.position,_breadLeadBag.transform.position)<2.6f;
            if(!LoboAdventureRules.FindBreadLead(_adventureProgress,dogNear))
            {
                SetAdventureStatus("Poczekaj na Kluskę. Torba pachnie zakupami i podejrzanie długą reklamacją.");return true;
            }
            _kluskaMotion?.OneShot("eat",1.3f);
            _joannaMotion?.OneShot("wave",.9f);
            _audio?.PlayPaperFlip();
            // The camera switches to a closer shot during this optional in-engine interlude.
            // No timer, no movement lock beyond the existing dismissible dialogue.
            if(_adventurePlayer!=null&&_breadLeadBag!=null){
                Vector3 toward=_breadLeadBag.transform.position-_adventurePlayer.transform.position;toward.y=0f;
                if(toward.sqrMagnitude>.04f){
                    _adventureYaw=Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg;
                    _adventurePlayer.transform.localRotation=Quaternion.Euler(0,_adventureYaw,0);
                }
            }
            _breadLeadBag.SetActive(false);
            OpenEstateDialogue("Asia / Kluska — odnaleziony trop",LoboAdventureRules.BreadAsiaLine,
                new[]{"Sprawdź kwit R-60 / 217"},choice=>{
                    _kluskaMotion?.OneShot("wag-tail",1.1f);
                    SetAdventureStatus("Kwit R-60. Stanowisko 217. Odbiór jednej godziny. Wiesiek powinien wiedzieć, co tu się odwaliło.");
                    return true;
                });
            return true;
        }

        private Transform _mailDoor;
        private GameObject _hiddenLetter;
        private void BuildLetters(){
            var pos=new Vector3(-3.1f,0,-46.8f);
            var teal=new Color(.095f,.28f,.29f);
            var brass=new Color(.77f,.52f,.19f);
            var ink=new Color(.022f,.05f,.06f);
            var post=AdventureTarget("Poczta dla psów","estate-letter","Stary automat listowy",pos+Vector3.up*.71f,new Vector3(.84f,1.42f,.51f),teal);
            EstateMaterial(teal).SetFloat("_Metallic",.47f);
            EstateMaterial(teal).SetFloat("_Glossiness",.54f);
            void Part(string title,Vector3 offset,Vector3 size,Color color,Transform pivot=null){
                var p=_adventureCreateBlock(title,pos+offset,size,color,false);
                if(pivot!=null)p.transform.SetParent(pivot,true);
            }
            Part("Daszek",new Vector3(0,1.435f,0),new Vector3(.94f,.065f,.64f),brass);
            Part("Otwór na listy",new Vector3(0,1.18f,.264f),new Vector3(.57f,.085f,.028f),ink);
            Part("Klapka",new Vector3(0,1.236f,.299f),new Vector3(.62f,.034f,.12f),brass);
            Part("Skrytka",new Vector3(0,.67f,.263f),new Vector3(.61f,.52f,.02f),ink);
            _mailDoor=new GameObject("Zawias").transform;
            _mailDoor.SetParent(_adventureRoot.transform,false);_mailDoor.localPosition=pos+new Vector3(-.315f,.67f,.29f);
            Part("Drzwiczki",new Vector3(0,.67f,.29f),new Vector3(.63f,.55f,.036f),new Color(.14f,.37f,.37f),_mailDoor);
            Part("Rygiel",new Vector3(.22f,.67f,.33f),new Vector3(.05f,.11f,.05f),brass,_mailDoor);
            _hiddenLetter=_adventureCreateBlock("Koperta dla Haliny",pos+new Vector3(0,.62f,.28f),new Vector3(.41f,.25f,.01f),new Color(.88f,.76f,.58f),false);
            EstateSign("PSOCZTA",pos+new Vector3(0,1.01f,.31f),.071f,180,true);
            if(_adventureProgress.letterStage>0){
                _mailDoor.localRotation=Quaternion.Euler(0,-108,0);_hiddenLetter.SetActive(false);
            }
            _adventureClueTargets.Add(post.GetComponent<LoboAdventureInteractable>());
        }

        private void TickLetters(){
            if(_mailDoor==null||_adventureProgress.letterStage==0||!_hiddenLetter.activeSelf)return;
            _mailDoor.localRotation=Quaternion.RotateTowards(_mailDoor.localRotation,Quaternion.Euler(0,-108,0),Time.deltaTime*130);
            if(Quaternion.Angle(_mailDoor.localRotation,Quaternion.Euler(0,-108,0))<1)_hiddenLetter.SetActive(false);
        }

        private bool TryWhistler(string id){
            var p=_adventureProgress;
            if(id=="estate-whistler"){
                if(LoboAdventureRules.EatWhistler(p)){
                    _whistler.SetActive(false);
                    StartInterlude(Interlude.Whistler,_adventureKluska.transform);
                }
                return true;
            }
            if(id=="estate-letter"){
                if(p.letterStage!=0){SetAdventureStatus("Skrzynka pusta. W środku ktoś wydrapał „Nie gryźć listonosza. Umowa zlecenie”.");return true;}
                if(!p.whistlerEaten){SetAdventureStatus("Na klapce jest odcisk łapy. Przy otworze widać ślady zarodników, takich jak przy śpiącym grzybie.");return true;}
                if(!p.trackingLetter){SetAdventureStatus("Daj Klusce powąchać ślad atramentu z torby.");return true;}
                if(!LoboAdventureRules.FindLetter(p,Vector3.Distance(_adventureKluska.transform.position,_adventureFocus.transform.position)<2.45f)){
                    SetAdventureStatus("Zaczekaj tutaj na Kluskę. Tylko jej nos pasuje do zamka.");return true;
                }
                _kluskaMotion?.OneShot("eat",1.3f);_audio?.PlayPaperFlip();
                SetAdventureStatus("Kluska trąca rygiel. List dla Haliny, nadawca „Burek, dawniej spod czwórki”. Zanieś go Halinie.");return true;
            }
            if((id=="estate-halina"||id=="estate-ikar-halina")&&p.letterStage==1){
                OpenEstateDialogue("Halina","Znam te ślady zębów. Czternaście lat nosił mi gazetę, nawet w niedzielę. Sąsiadowi musiałam potem oddawać.",
                    new[]{"Przeczytamy go razem?","Zostawię panią z listem."},choice=>{
                        if(!LoboAdventureRules.DeliverLetter(p,choice==0))return false;
                        _kluskaMotion?.OneShot("wag-tail",1.2f);
                        SetAdventureStatus(choice==0?"„Pani Halinko, tu też jest park. Jak już pani przyjdzie, proszę gwizdnąć. Ja poznam”.":"Halina składa kopertę na pół. Zanim odchodzisz, słyszysz, jak cicho gwiżdże.");return true;
                    });return true;
            }
            return false;
        }

        private bool TryEstateInteraction(string id)
        {
            if(!id.StartsWith("estate-"))return false;
            if(id=="estate-letterbox")return CheckLetterbox();
            if(id=="estate-lending")return OpenParkBook();
            if(TryKrypta(id))return true;
            if(TryRanch(id))return true;
            if(TryCellar15(id))return true;
            if(TryLostMinutes(id))return true;
            if(TryPromenade(id)||TryCinema(id)||TryParish(id)||TryWhistler(id)||TryParkComedyInteraction(id))return true;
            const string discoveryPrefix="estate-discovery-";
            if(id.StartsWith(discoveryPrefix)){
                if(int.TryParse(id.Substring(discoveryPrefix.Length),out int index) && LoboAdventureRules.RecordDiscovery(_adventureProgress,index)){
                    if(_adventureFocus!=null)_adventureFocus.gameObject.SetActive(false);
                    _audio?.PlayPaperFlip();SetAdventureStatus(LoboAdventureRules.DiscoveryText[index]);
                }
                return true;
            }
            if(TryWitnessShort(id))return true;
            if(id=="estate-bread-bag")return TryBreadLeadBag();
            if(TryIkarInteraction(id))return true;
            if(TryParkInteraction(id))return true;
            if(TryNewWroclawInteraction(id))return true;
            if(TryNeighborhoodInteraction(id)||TryEstateDetailInteraction(id))return true;
            if(_adventureProgress.estateSolved&&!_estateActors.ContainsKey(id)){SetAdventureStatus("Trop ustalony — stacja nadawcza za bramą.");return true;}
            if(id=="estate-list")
            {
                bool added=LoboAdventureRules.RecordEstateClue(_adventureProgress,LoboAdventureRules.EstateList);
                if(added && _adventureFocus!=null)_adventureFocus.gameObject.SetActive(false);
                SetAdventureStatus(added?"Lista w torbie. Kluska łapie zapach. Co Piotr nabazgrał na odwrocie? Sprawdź w 3D.":"Lista jest już zabezpieczona w notatniku.");
                return true;
            }
            if(id=="estate-scent")
            {
                if(_adventureFocus!=null && _adventureKluska!=null && Vector3.Distance(_adventureKluska.transform.position,_adventureFocus.transform.position)<3.15f)
                {
                    bool added=LoboAdventureRules.RecordEstateClue(_adventureProgress,LoboAdventureRules.EstateScent);
                    if(added && _adventureFocus!=null)_adventureFocus.gameObject.SetActive(false);
                    if(added){_adventureProgress.trackingList=false;_kluskaMotion?.OneShot("eat",1.2f);SetAdventureStatus("Kluska rozpoznaje szal Piotra i wskazuje bramę do starej stacji!");StartHomeScene(false);}
                    else SetAdventureStatus("Ten zapach jest już zapisany w notatniku.");
                }
                else SetAdventureStatus("Poczekaj, aż Kluska podejdzie do szala.");
                return true;
            }
            if(id=="estate-board")
            {
                if((_adventureProgress.estateClues&LoboAdventureRules.AllEstateClues)!=LoboAdventureRules.AllEstateClues)
                {SetAdventureStatus("Brakuje informacji. Sprawdź aktualny cel i Kluskę.");return true;}
                OpenEstateDialogue("Tablica ogłoszeń","Paragon 19:04. Halina widziała Piotra 19:08. Monitoring pokazuje 19:15, ale zegar spieszy 5 minut. Szal prowadzi do stacji. Jaka jest poprawna kolejność?",
                    new[]{"19:04 sklep → 19:08 ławka → 19:10 brama","19:15 brama → 19:08 ławka → 19:04 sklep","19:04 sklep → 19:15 brama → 19:08 ławka"},choice=>{
                        if(LoboAdventureRules.SolveEstate(_adventureProgress,choice)){
                            if(_estateGate!=null)_estateGate.SetActive(false);
                            SetAdventureStatus("Zgadza się! Piotr przeszedł do starej stacji. Brama odblokowana.");return true;
                        }
                        SetAdventureStatus("Zegar Wieśka spieszy. Odejmij pięć minut, a potem porównaj godziny.");return false;
                    });
                return true;
            }
            if(_estateActors.TryGetValue(id,out var actor))
            {
                actor.motion?.OneShot("wave",.9f);
                var p=_adventureProgress;
                bool calls=LoboAdventureRules.CanAskCalls(p);
                string[] Questions(string extra,params string[] regular){
                    if(!calls)return regular;
                    System.Array.Resize(ref regular,regular.Length+1);
                    regular[regular.Length-1]=extra;return regular;
                }
                // Witnesses may be questioned in any order; the board still requires all five clues.
                if(id=="estate-halina"&&(_adventureProgress.estateClues&LoboAdventureRules.EstateHalina)!=0&&_adventureProgress.ikarClues!=0){
                    return TryIkarInteraction("estate-ikar-halina");
                }
                if(id=="estate-halina")
                    OpenEstateDialogue("Pani Halina","Ja mam, kochanieńka, dwa okna na podwórko. W jednym oglądam, w drugim sąsiadka tłumaczy mi fabułę.",
                        new[]{"Widziała pani Piotra?","A co mówią na klatce?"},choice=>{
                            if(choice==0){LoboAdventureRules.RecordEstateClue(_adventureProgress,LoboAdventureRules.EstateHalina);SetAdventureStatus("Halina: 19:08 szedł od sklepu z torbą. Rozmawiał z kimś przez telefon.");return true;}
                            string rumor=LoboAdventureRules.CallsHalinaResponse(p);
                            if(!string.IsNullOrEmpty(rumor)){SetAdventureStatus(rumor);return false;}
                            SetAdventureStatus("Z parteru dzwonili, że Piotr wyjechał do Norwegii. Z trzeciego, że po parówki. Do piątego dotarł już jako norweski rzeźnik.");return false;},voiceSelectedChoice:choice=>choice==1);
                else if(id=="estate-shop")
                    OpenEstateDialogue("Pani Bułeczka","Piotr wziął ostatni chleb. Pani za nim poprosiła o kierownika, jakby kierownik był z pełnego ziarna.",
                        Questions("Piotr zostawił telefon w domu. Z czego dzwonił?","Poproszę o godzinę paragonu.","Czy zostały ogórki?","Zapytaj o reklamację i torbę przed kioskiem."),choice=>{
                            if(choice==3){
                                if(LoboAdventureRules.AskCalls(p,LoboAdventureRules.CallShop))_audio?.PlayPaperFlip();
                                SetAdventureStatus("Z mojego. Najpierw 9, na końcu 6. Mąka na klawiszach. Środkowy wylizał jamnik. Od roku pracuje u nas w kontroli jakości.");return false;
                            }
                            if(choice==0){LoboAdventureRules.RecordEstateClue(_adventureProgress,LoboAdventureRules.EstateReceipt);SetAdventureStatus("Paragon 19:04. Zapłacił i wyszedł bocznym przejściem. Telefon jeszcze działał.");return true;}
                            if(choice==2){
                                if(LoboAdventureRules.StartBreadLead(_adventureProgress)&&_breadLeadBag!=null)_breadLeadBag.SetActive(true);
                                SetAdventureStatus(_adventureProgress.breadLeadStage<3?LoboAdventureRules.BreadShopLine:"Komisja Bułkowa zamknięta. Piotr ma do odbioru godzinę, nie bułkę.");
                                return false;
                            }
                            SetAdventureStatus("Została jedna kiszona sztuka. Ma pani może drobne? Bo zalewę liczymy na metry sześcienne.");return false;},voiceSelectedChoice:choice=>calls&&choice==3);
                else
                    OpenEstateDialogue("Pan Wiesiek, dozorca","Na kamerze wyszedłem młodziej o pięć minut. Żona kazała mi ją powiesić w łazience.",
                        Questions("Powiększ pan kadr. Jaki numer wybrał Piotr?","Pokaż zapis Piotra. O której przeszedł?","Czy jest formularz reklamacyjny na zegar?","Kwit R-60 / 217 to kolejka do odzyskania godziny.","Kwit 217 to cena bułki."),choice=>{
                            if(choice==4){
                                if(LoboAdventureRules.AskCalls(p,LoboAdventureRules.CallWatch))_audio?.PlayPin();
                                SetAdventureStatus("Trzy cyfry. W środku dwójka. Domofon czwórki nagrywa całą centralę. Miał nagrywać tylko włamywaczy, ale trzeba by ich najpierw zameldować.");return false;
                            }
                            if(choice==0){LoboAdventureRules.RecordEstateClue(_adventureProgress,LoboAdventureRules.EstateWatchman);SetAdventureStatus("Kamera: Piotr minął bramę o 19:15; zegar Wieśka spieszy dokładnie 5 minut. Kierunek: stacja.");return true;}
                            if(choice>=2){
                                if(_adventureProgress.breadLeadStage<2){SetAdventureStatus("Najpierw zapytaj sprzedawczynię i znajdź torbę z Kluską.");return false;}
                                if(_adventureProgress.breadLeadStage==3){SetAdventureStatus("Kolejka 217 już potwierdzona. Dziennik czeka na dalsze tropy.");return false;}
                                if(LoboAdventureRules.ResolveBreadLead(_adventureProgress,choice-2)){
                                    _kluskaMotion?.OneShot("wag-tail",1.2f);_audio?.PlayStamp();
                                    SetAdventureStatus(LoboAdventureRules.BreadWatchLine);return false;
                                }
                                SetAdventureStatus("217 zł za bułkę? Jeszcze nie. Przeczytaj kwit R-60.");return false;
                            }
                            SetAdventureStatus("Formularz 7B, trzy kopie. Czwarta dla człowieka od pierwszych trzech.");return false;},voiceSelectedChoice:choice=>calls&&choice==4);
                return true;
            }
            return true;
        }

        private void CloseFieldJournal(){
            NightVoice();_adventureModal?.RemoveFromHierarchy();_adventureModal=null;_adventureRadioOpen=false;
            ResetAdventureTouch();
        }

        private void OpenAdventureJournal()=>OpenAdventureJournal(false);
        private void OpenAdventureJournal(bool showDog,bool showCases=false)
        {
            if(!_adventureActive||_adventureEnding||_adventureRadioOpen||_shot!=Interlude.None)return;
            ResetAdventureTouch();
            _adventureRadioOpen=true;
            var panel=new VisualElement();_adventureModal=panel;
            panel.style.position=Position.Absolute;panel.AddToClassList("field-journal");LayoutAdventureDialogue();
            // A content-sized bottom sheet, not a full-height blackout of the scene.
            panel.style.bottom=8;panel.style.flexShrink=0;
            panel.style.paddingLeft=panel.style.paddingRight=10;panel.style.paddingTop=panel.style.paddingBottom=8;
            StyleAdventurePanel(panel,FieldNight,FieldBrass);
            _adventureHud.Add(panel);
            var headingRow=new VisualElement();headingRow.style.flexDirection=FlexDirection.Row;headingRow.style.alignItems=Align.Center;headingRow.style.flexShrink=0;panel.Add(headingRow);
            var headingStack=new VisualElement();headingStack.style.flexGrow=1;headingStack.style.minWidth=0;headingRow.Add(headingStack);
            AdventureLabel(headingStack,"AKTA TERENOWE / LOBO",10,FieldMint,true);
            var heading=AdventureLabel(headingStack,"TORBA JOANNY",19,FieldBrass,true);heading.style.marginBottom=0;
            var row=new VisualElement();row.style.flexDirection=FlexDirection.Row;row.style.flexShrink=0;panel.Add(row);
            var scroll=new ScrollView(ScrollViewMode.Vertical);scroll.style.flexGrow=0;scroll.style.flexShrink=1;scroll.style.minHeight=64;scroll.style.height=104;scroll.style.marginTop=5;panel.Add(scroll);
            scroll.horizontalScrollerVisibility=ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility=_adventureTouchMode?ScrollerVisibility.Hidden:ScrollerVisibility.Auto;
            void FitJournal(){
                // Natural card height, limited to a scrollable portion of the phone viewport.
                scroll.schedule.Execute(()=>{
                    if(scroll.panel==null)return;
                    float h=scroll.contentContainer.resolvedStyle.height;
                    if(!float.IsNaN(h)&&h>0)scroll.style.height=LoboAdventureUiRules.JournalScrollHeight(h,NH);

                }).ExecuteLater(45);
            }
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_=>FitJournal());
            panel.RegisterCallback<GeometryChangedEvent>(evt=>{
                if(Mathf.Abs(evt.oldRect.width-evt.newRect.width)>1)FitJournal();
            });
            Label moralText=null;
            var moral=FieldMenuButton(headingRow,"MORAŁ",()=>{
                if(moralText!=null&&moralText.parent!=null){
                    moralText.RemoveFromHierarchy();NightVoice();
                }else{
                    moralText=Text(scroll,LoboAdventureRules.FieldMoralLine,13,false,Ice);
                    moralText.RemoveFromHierarchy();scroll.contentContainer.Insert(0,moralText);
                    scroll.scrollOffset=Vector2.zero;
                    NightVoice(NarrationAllowed()?LoboAdventureRules.FieldMoralLine:"");
                }
                FitJournal();
            },false,"microphone");
            moral.style.minHeight=38;moral.style.height=38;moral.style.fontSize=11;moral.style.marginBottom=1;
            moral.style.width=108;moral.style.minWidth=108;moral.style.flexShrink=0;moral.style.whiteSpace=WhiteSpace.NoWrap;
            Button bag=null,notes=null,stats=null,secrets=null;
            void ClearPage(){
                if(moralText!=null){NightVoice();moralText=null;}
                scroll.Clear();
                scroll.scrollOffset=Vector2.zero;
            }
            void SelectTab(int selected){
                SetFieldButtonFace(bag,selected==0);SetFieldButtonFace(notes,selected==1);
                SetFieldButtonFace(stats,selected==2);SetFieldButtonFace(secrets,selected==3);
                heading.text=selected==0?"TORBA JOANNY":selected==1?"TROPY":selected==2?"ZADANIA":"SEKRETY";
            }
            void Close()=>CloseFieldJournal();
            void Card(string title,string body,string icon="folder"){
                var item=new VisualElement();item.style.flexDirection=FlexDirection.Row;item.style.alignItems=Align.Center;
                item.style.paddingLeft=item.style.paddingRight=8;item.style.paddingTop=item.style.paddingBottom=7;item.style.marginBottom=5;
                item.style.backgroundColor=FieldCard;item.style.borderLeftWidth=2;item.style.borderLeftColor=FieldBrass;scroll.Add(item);
                var texture=Resources.Load<Texture2D>("Art/Interface/"+icon);
                if(texture!=null){var thumb=new Image{image=texture,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};thumb.style.width=27;thumb.style.height=27;thumb.style.flexShrink=0;thumb.style.marginRight=9;item.Add(thumb);}
                var words=new VisualElement();words.style.flexGrow=1;words.style.minWidth=0;item.Add(words);
                if(!string.IsNullOrEmpty(title))AdventureLabel(words,title,13,FieldBrass,true);var line=AdventureLabel(words,AdventureCopy(body),14+_captionBoost,FieldText);line.style.marginBottom=0;
            }
            void Section(string title){
                var label=AdventureLabel(scroll,title,12,FieldMint,true);
                label.style.marginTop=9;label.style.marginBottom=5;label.style.flexShrink=0;
            }
            void ActiveCases()=>TaskPage(true);
            void Tasks()=>TaskPage(false);
            void TaskPage(bool onlyActive){
                var p=_adventureProgress;var rows=LoboAdventureRules.TaskRows(p);
                ClearPage();SelectTab(2);heading.text=onlyActive?"SPRAWY W TOKU":"ZADANIA / "+LoboAdventureRules.TotalSideQuestsDone(p)+"/"+rows.Length;
                Card("AKTUALNY CEL",LoboAdventureRules.Objective(p),"map");
                int active=0,done=0,closed=0,unstarted=0;
                foreach(var entry in rows){if(entry.Done)done++;else if(!entry.Started)unstarted++;else if(entry.Status=="W TOKU")active++;else closed++;}
                Card("PODSUMOWANIE",active+" w toku  ·  "+done+" ukończone  ·  "+unstarted+" nierozpoczęte"+(closed>0?"  ·  "+closed+" nieukończone":""),"folder");
                if(onlyActive)FieldMenuButton(scroll,"WSZYSTKIE ZADANIA",Tasks,true).style.flexShrink=0;
                void ShowCase(LoboAdventureRules.JournalRow entry){
                    var lead=LoboAdventureMapRules.CaseStep(p,entry.Id);
                    bool canGuide=LoboAdventureMapRules.Find(p,lead.District,out var area);
                    bool pinned=canGuide&&p.atlasGuide==entry.Id;
                    Card(entry.Title+"  ·  "+entry.Status,canGuide?area.Name+" • "+entry.Detail:entry.Detail,"map");
                    if(!canGuide)return;
                    var button=FieldMenuButton(scroll,pinned?"ZAKOŃCZ WSKAZYWANIE":"WSKAŻ OKOLICĘ",()=>{
                        Close();SelectGuide(pinned?"":entry.Id);UpdateAdventureWaypoint();
                        if(pinned)SetAdventureStatus("Wskazanie wyłączone. Sprawa zostaje w dzienniku.");
                    },pinned);
                    button.style.flexShrink=0;
                }
                Section("W TOKU  ·  "+active);
                if(active==0)Card("Brak otwartych spraw pobocznych","Porozmawiaj z mieszkańcami lub sprawdź nieodkryte miejsca.","map");
                foreach(var entry in rows)if(entry.Status=="W TOKU"&&entry.Id==p.atlasGuide)ShowCase(entry);
                foreach(var entry in rows)if(entry.Status=="W TOKU"&&entry.Id!=p.atlasGuide)ShowCase(entry);
                if(!onlyActive){
                    if(done>0){Section("UKOŃCZONE  ·  "+done);foreach(var entry in rows)if(entry.Done)Card(entry.Title,entry.Detail);}
                    if(closed>0){Section("NIEUKOŃCZONE  ·  "+closed);foreach(var entry in rows)if(entry.Started&&!entry.Done&&entry.Status!="W TOKU")Card(entry.Title,entry.Detail);}
                    if(unstarted>0){Section("NIEROZPOCZĘTE  ·  "+unstarted);foreach(var entry in rows)if(!entry.Started)Card(entry.Title,"Nie rozpoczęto. Szczegóły poznasz podczas gry.");}
                }
                FitJournal();
            }
            void CaseButton(){
                int count=0;foreach(var id in LoboAdventureMapRules.OpenCases(_adventureProgress))count++;
                if(count>0)FieldMenuButton(scroll,"SPRAWY W TOKU  ·  "+count+(_adventureTouchMode?"":"   [J]"),ActiveCases,true).style.flexShrink=0;
            }
            void ArchiveNotes(){
                ClearPage();SelectTab(1);
                var entries=LoboAdventureRules.JournalEntries(_adventureProgress);
                heading.text="NOTATKI / "+entries.Length;
                FieldMenuButton(scroll,"WRÓĆ DO LISTY TROPÓW",Journal,true).style.flexShrink=0;
                if(entries.Length==0)Card("Jeszcze nic","Zebrane fakty i dodatkowe wydarzenia pojawią się w dzienniku.","map");
                for(int i=entries.Length-1;i>=0;i--)Card("NOTATKA "+(i+1).ToString("00"),entries[i],"map");
                FitJournal();
            }
            void Journal(){
                ClearPage();SelectTab(1);
                var p=_adventureProgress;var rows=LoboAdventureRules.MainClueRows(p);int found=0;
                foreach(var entry in rows)if(entry.Done)found++;
                heading.text="TROPY / "+found+"/"+rows.Length;
                Card("AKTUALNY CEL",LoboAdventureRules.Objective(p),"map");
                FieldMenuButton(scroll,"NOTATKI I DODATKOWE DOWODY  ·  "+LoboAdventureRules.JournalEntries(p).Length,ArchiveNotes,true).style.flexShrink=0;
                foreach(string district in new[]{"OSIEDLE","STACJA","URZĄD"}){
                    int total=0,collected=0;bool unlocked=false;
                    foreach(var entry in rows)if(entry.Group==district){total++;if(entry.Done)collected++;if(entry.Started)unlocked=true;}
                    Section(district+"  ·  "+collected+"/"+total);
                    if(!unlocked)Card("ETAP ZABLOKOWANY","Najpierw zakończ poprzedni etap śledztwa.","map");
                    else foreach(var entry in rows)if(entry.Group==district)Card(entry.Title+"  ·  "+entry.Status,entry.Detail,"map");
                }
                CaseButton();FitJournal();
            }
            void Secrets(){
                ClearPage();SelectTab(3);
                var p=_adventureProgress;var rows=LoboAdventureRules.SecretRows(p);int found=LoboAdventureRules.TotalDiscoveries(p);
                heading.text="SEKRETY / "+found+"/"+rows.Length;
                Card("KOLEKCJA ODKRYĆ","Ujawnione "+found+"/"+rows.Length+" · Krasnale "+LoboAdventureRules.TotalDwarvesFound(p)+"/4. Nieodkryte sekrety mają ukrytą nazwę.","map");
                if(found>0){
                    Section("ODKRYTE  ·  "+found);
                    foreach(var entry in rows)if(entry.Done)Card(entry.Title+"  /  "+entry.Group,entry.Detail,"map");
                }
                Section("KRASNALE  ·  "+LoboAdventureRules.TotalDwarvesFound(p)+"/4");
                foreach(var entry in LoboAdventureRules.DwarfRows(p))Card(entry.Title+"  ·  "+entry.Status,entry.Detail);
                if(found<rows.Length){
                    Section("NIEODKRYTE  ·  "+(rows.Length-found));
                    foreach(var entry in rows)if(!entry.Done)Card(entry.Title+"  /  "+entry.Group,entry.Detail,"map");
                }
                Section("CIEKAWOSTKI");
                Card("Osiedlowe statystyki","Głaskanie Kluski "+p.kluskaPets+"× · Przepłoszone gołębie "+p.pigeonScares+" · Sprawdzony rozkład "+p.busCheckCount+"×.");
                if(p.parkMusicChoice!=0)Card("Parkowy duet","Odkryto spotkanie z muzykami.");
                if(p.parkScuffleState==2)Card("Spór o bułki","Zdarzenie zostało rozstrzygnięte.");
                FitJournal();
            }
            void Commands(){
                var p=_adventureProgress;
                ClearPage();SelectTab(0);heading.text="KLUSKA";
                string state=p.dogStay&&DogOnPad()?"Trzyma wagę. Podejdź do zamka po lewej.":LoboAdventureRules.DogActivity(p);
                Card("Nocny dyżur • "+Mathf.RoundToInt(Vector3.Distance(_adventureKluska.transform.position,_adventurePlayer.transform.position))+" m",state,"map");
                void Order(VisualElement parent,string label,System.Action run,bool primary=false){
                    FieldMenuButton(parent,label,()=>{
                        Close();run();_trail.Reset();_trailRetry=_nextHint=0;
                        ClearPawTrail();UpdateAdventureHud();SaveAdventureProgress();
                    },primary);
                }
                if(!p.dogCarrying){
                    var pair=new VisualElement();pair.style.flexDirection=FlexDirection.Row;pair.style.flexShrink=0;scroll.Add(pair);
                    Order(pair,"CHODŹ",()=>{
                        LoboAdventureRules.RecallDog(p);_dogRecallUntil=Time.unscaledTime+10;
                        SetAdventureStatus("Kluska wraca do nogi.");
                    });
                    if(!p.dogFetch&&!p.dogStay)Order(pair,"ZOSTAŃ",()=>{
                        LoboAdventureRules.RecallDog(p);p.dogStay=true;
                        var pos=_adventureKluska.transform.position;p.waitX=pos.x;p.waitY=pos.y;p.waitZ=pos.z;
                        SetAdventureStatus("Kluska czeka. Przywołasz ją komendą Chodź.");
                    });
                    foreach(var b in pair.Children()){b.style.flexGrow=1;b.style.flexBasis=0;b.style.marginRight=3;}
                }
                if(LoboAdventureRules.CanOrderSearch(p)){
                    if((p.parishEvidence&LoboAdventureRules.BrassKey)==0&&NearKeyGrate())Order(scroll,"PRZYNIEŚ KLUCZ",AskForKey,true);
                    void Search(string title,bool active,System.Action begin){
                        if(active)return;
                        Order(scroll,"SZUKAJ • "+title,()=>{
                            begin();_kluskaMotion?.OneShot("eat",1);
                            SetAdventureStatus(LoboAdventureRules.DogActivity(p));
                        },true);
                    }
                    if(LoboAdventureRules.CanTrackList(p))Search("LISTA PIOTRA",p.trackingList,()=>LoboAdventureRules.ToggleScentTracking(p,false));
                    if(LoboAdventureRules.CanTrackIkar(p))Search("KOPERTA 7B",p.trackingIkar,()=>LoboAdventureRules.ToggleScentTracking(p,true));
                    if(p.whistlerEaten&&p.letterStage==0)Search("ATRAMENT",p.trackingLetter,()=>LoboAdventureRules.ToggleLetter(p));
                    if(LoboAdventureRules.CanTrackDeposit(p))Search("ETYKIETA",p.trackingDeposit,()=>LoboAdventureRules.ToggleDepositScent(p));
                    if(LoboAdventureRules.CanTrackHoliday(p))Search("PRZEWÓD",p.trackingHoliday,()=>LoboAdventureRules.ToggleHolidayScent(p));
                    if(LoboAdventureRules.CanTrackGrazyna(p))Search("ZŁOTÓWKA",p.trackingGrazyna,()=>LoboAdventureRules.ToggleGrazynaScent(p));
                    void Errand(string id,string label){
                        if(LoboAdventureRules.CanApproachScent(p,id))Search(label,p.dogErrand==id,()=>LoboAdventureRules.TrackErrand(p,id));
                    }
                    Errand(LoboAdventureRules.GymTin,"KREATYNA");
                    Errand(LoboAdventureRules.RanchTunnel,"PIECZĘĆ RANCZA");
                    Errand("estate-tomasz-pistol","ZGUBA TOMASZA");
                    Errand("estate-bread-bag","TORBA PIOTRA");
                    if(p.parishDecision==0&&(_inParish||p.parishEvidence!=0))
                        Search("NOCNY DYŻUR",p.dogSearch,()=>{LoboAdventureRules.RecallDog(p);p.dogSearch=true;});
                }
                Order(scroll,p.dogWarn?"WYŁĄCZ OSTRZEGANIE":"OSTRZEGAJ",()=>{
                    p.dogWarn=!p.dogWarn;SetAdventureStatus(p.dogWarn?"Kluska szczeknie przy ukrytych przejściach.":"Kluska pilnuje ciszy nocnej.");
                });
                if(!p.dogCarrying&&!p.dogFetch)Card("Węch","Nowe zapachy odblokujesz, badając przedmioty i rozmawiając z mieszkańcami.");
                FitJournal();
            }
            void Items(){
                ClearPage();SelectTab(0);
                var p=_adventureProgress;
                void Item(string name,string use)=>Card(name,use,"folder");
                if(!p.finaleStarted)FieldMenuButton(scroll,_adventureTouchMode?"KLUSKA • KOMENDY":"KLUSKA • KOMENDY   [K]",Commands,true);
                AddEvidenceViewerButton(scroll,Items);
                if(LoboAdventureRules.CanAskCalls(p)||p.piotrBroadcast!=0){
                    Item(LoboAdventureRules.CallsTitle,LoboAdventureRules.CallsHint(p));
                    if(p.piotrBroadcast==0){
                        if((p.piotrCalls&LoboAdventureRules.CallShop)!=0)Item("Bułeczka","Na telefonie ślady mąki. Pierwsza cyfra 9, ostatnia 6.");
                        if((p.piotrCalls&LoboAdventureRules.CallWatch)!=0)Item("Wiesiek","W środku trzycyfrowego numeru widać 2.");
                    }
                }
                if(p.shelter13==2)Item("Krypta 13 • mandat radnej","Pełnomocnictwo po jamniku z siódemki. Sala posiedzeń za kinem na Gądowie.");
                if(p.kryptaStarted){
                    Item("Krypta 13 • wezwanie z 1985",LoboAdventureRules.KryptaGoal(p));
                    if((p.kryptaWitnesses&1)!=0)Item("Protokół • 1/3","Leokadia: numer sprawy 30.");
                    if((p.kryptaWitnesses&2)!=0)Item("Protokół • 2/3","Witek: jednostka miary, centymetr.");
                    if((p.kryptaWitnesses&4)!=0)Item("Protokół • 3/3","Edmund: teren techniczny za kinem, hasło trzydzieści centymetrów.");
                    if(p.kryptaArchive)Item("Karta centrali 13","Obwód 2 → 1 → 3.");
                }
                if(p.kryptaEnding!=0)Item(p.kryptaEnding==1?"Protokół 30 cm":"Klucz pokoju",LoboAdventureRules.KryptaResult(p));
                if(p.ranchMet){
                    if(p.ranchPrint==3)Item("Ministerstwo Siana • kwit 217","Piotr • nadgodziny za zakupy. Kluska • dwie raty po pół parówki.");
                    else Item("Ranczo Rafała",LoboAdventureRules.RanchGoal(p));
                }
                if(p.line000Ticket){
                    void Ticket(bool back){
                        ClearPage();SelectTab(0);
                        heading.text=back?"ARCHIWUM  /  IKARA":"BILET  /  LINIA 000";
                        Line000TicketCard(scroll,back);
                        FieldMenuButton(scroll,back?"OBRÓĆ NA AWERS":"ODWRÓĆ  /  CZYTAJ ARCHIWUM",()=>Ticket(!back),true);
                        if(!p.finaleStarted)FieldMenuButton(scroll,"POWTÓRZ KURS",()=>{Close();StartLine000Film();});
                        FieldMenuButton(scroll,"WRÓĆ DO TORBY",Items);
                        FitJournal();
                    }
                    FieldMenuButton(scroll,"BILET 000  /  ARCHIWUM",()=>Ticket(false),true);
                }else if(LoboAdventureRules.HasLine000Signal(p)&&!p.finaleStarted)
                    FieldMenuButton(scroll,"000  /  DOSTRÓJ SYGNAŁ",()=>{Close();OpenLine000Radio(false);},true);
                if(p.covenClues!=0)Item("Sabat na cmentarzu",p.covenVerdict==0?(p.covenClues==7?"Zeznania 3/3. Oddaj głos przy kotle.":"Zbierz brakujące zeznania."):LoboAdventureRules.CovenResult(p));
                if(p.cinemaStarted||p.cinemaBits!=0){
                    int pieces=(p.cinemaBits&1)+((p.cinemaBits>>1)&1)+((p.cinemaBits>>2)&1);
                    int cuts=(p.cinemaCuts&1)+((p.cinemaCuts>>1)&1);
                    Item("Kino pod blokiem  /  rekwizyty "+pieces+"/3 · wersje "+cuts+"/2",LoboAdventureRules.CinemaHint(p));
                }
                if((p.parishEvidence&4)!=0)Item("Mosiężny klucz 7C","Czas oczekiwania w minutach.");
                if(p.parishEvidence!=0)Item("Nocny dyżur",LoboAdventureRules.ParishGoal(p));
                if(p.whistlerEaten&&!p.finaleStarted){
                    if(p.letterStage==0){
                        Item("Skrawek kapelusza","Od spodu pachnie atramentem. Kluska patrzy w stronę przejścia za klatką.");
                        if(LoboAdventureRules.CanOrderSearch(p))Action(scroll,p.trackingLetter?"PRZYWOŁAJ KLUSKĘ":"TROP ATRAMENT",()=>{
                            LoboAdventureRules.ToggleLetter(p);Close();SaveAdventureProgress();
                            _kluskaMotion?.OneShot("eat",.85f);
                            SetAdventureStatus(p.trackingLetter?"Za Kluską! Przejdź do drugiego podwórza przez przerwę w murze.":"Kluska wraca do nogi.");
                        },true);
                    }
                    else if(p.letterStage==1)Item("Koperta ze śladem zębów","Zanieś ją Halinie. Spotkasz ją przy ławce lub na Bulwarze Ikara.");
                }
                if(p.courierStamped && (p.defeatedMask&1)==0){
                    Item("Zwrot godziny  /  0000","Potwierdzony przez kuriera dokument jest dowodem w sprawie.");
                    if(NearbyRecipient(0)!=null)Action(scroll,"ZWRÓĆ TECHNIKOWI GODZINĘ",()=>{Close();HandOverProof(0);},true);
                }else if(p.estateSecretFound && !p.courierStamped && (p.defeatedMask&1)==0)
                    Item("Paragon 0000","Zanieś kurierowi przy placu zabaw. Kwit na jedną godzinę bez podpisu jest ważny przez zero minut.");
                if(p.garageProof && (p.releasedMask&2)==0){
                    Item("Jedyna kalka  /  03","Dowód dla mieszkańców bloku. Zachowaj go do finału.");
                    if(NearbyRecipient(1)!=null)Action(scroll,"ODDAJ JEDYNĄ KALKĘ",()=>{Close();HandOverProof(1);},true);
                }
                if((p.estateClues&LoboAdventureRules.EstateList)!=0){
                    Item("Lista zakupów Piotra","Chleb, mleko, ogórki. Pod światło przebija pismo Piotra. W oględzinach 3D odwróć kartkę.");
                    if(LoboAdventureRules.CanOrderSearch(p)&&LoboAdventureRules.CanTrackList(p))
                        Action(scroll,p.trackingList?"PRZYWOŁAJ KLUSKĘ":"DAJ KLUSCE POWĄCHAĆ",()=>{
                            Close();ToggleRequiredScent();
                        },true);
                }
                if(p.breadLeadStage==1)Item("Komisja Bułkowa","Podejdź z Kluską do papierowej torby przed kioskiem.");
                if(p.breadLeadStage>=2)Item("Kwit reklamacyjny R-60 / 217",p.breadLeadStage==3?"Wiesiek potwierdził numer kolejki. Dalszy trop prowadzi przez stację do urzędu.":"Odbiór jednej godziny. Poproś Wieśka o wyjaśnienie numeru.");
                if((p.estateClues&LoboAdventureRules.EstateReceipt)!=0)Item("Paragon z piekarni","19:04 • chleb, odbiór bocznym wyjściem.");
                if((p.estateClues&LoboAdventureRules.EstateScent)!=0)Item("Szal Piotra","Pachnie ozonem. Kluska rozpoznała właściciela.");
                if((p.ikarClues&LoboAdventureRules.IkarNotice)!=0)
                    Item("Sprawa 7B / uchwała o ławce","Zaginęła koperta z protokołem. Sprawdź zeznania mieszkańców i ślad pod ławką.");
                if(LoboAdventureRules.CanOrderSearch(p)&&LoboAdventureRules.CanTrackIkar(p))
                    Action(scroll,p.trackingIkar?"ODWOŁAJ KLUSKĘ":"DAJ KLUSCE POWĄCHAĆ KOPERTĘ",()=>{
                        LoboAdventureRules.ToggleScentTracking(p,true);Close();
                        _kluskaMotion?.OneShot(p.trackingIkar?"eat":"wag-tail",.9f);
                        SetAdventureStatus(p.trackingIkar?"Kluska rusza tropem papieru i smaru. Idź za nią w stronę ławki.":"Kluska wraca do nogi.");
                        SaveAdventureProgress();
                    },true);
                if((p.ikarClues&LoboAdventureRules.IkarScent)!=0)
                    Item("Koperta z uchwałą","Znaleziono ją pod ławką. Ślad smaru prowadzi do Michała.");
                if((p.ikarClues&LoboAdventureRules.IkarRepair)!=0)
                    Item("Wyjaśnienie Michała","Koperta służyła jako klin pod krótszą nogę ławki.");
                if(p.ikarSolved)
                    Item("Sprawa 7B zamknięta","Koperta odzyskana, ławka stabilna. Michał mówi, że u szwagra zrobiłby to bez papierów.");
                if(p.depositQuestStarted)
                    Item("Butelkomat / kaucja 0,50 zł",LoboAdventureRules.DepositHint(p));
                if(p.depositMachineInspected&&!p.finaleStarted)
                    FieldMenuButton(scroll,"POWTÓRZ  /  SKARB PAŃSTWA",()=>{Close();StartDepositFilm();});
                if(LoboAdventureRules.CanOrderSearch(p)&&LoboAdventureRules.CanTrackDeposit(p))
                    Action(scroll,p.trackingDeposit?"PRZYWOŁAJ KLUSKĘ":"DAJ KLUSCE POWĄCHAĆ ETYKIETĘ",()=>{
                        LoboAdventureRules.ToggleDepositScent(p);Close();
                        _kluskaMotion?.OneShot(p.trackingDeposit?"wag-tail":"eat",.9f);
                        SetAdventureStatus(p.trackingDeposit?"Kluska szuka kodu EAN przy koszu. Idź za nią.":"Kluska wraca do nogi.");
                        SaveAdventureProgress();
                    },true);
                if(p.depositLabelFound&&!p.depositQuestDone)Item("Etykieta EAN","Kaucja 50 gr. Opłata 80 gr. Drobnym drukiem „Koszty ponosi ostatni posiadacz przed zwrotem”.");
                if(p.holidayEventStarted)
                    Item("Choinka wspólnoty",p.holidayLightsFixed?"Światła działają.":p.holidayCordFound?"Zanieś przewód do skrzynki choinki.":"Bombel czeka na przedłużacz. Znajdź go z pomocą Kluski.");
                if(LoboAdventureRules.CanOrderSearch(p)&&LoboAdventureRules.CanTrackHoliday(p))
                    Action(scroll,p.trackingHoliday?"PRZYWOŁAJ KLUSKĘ":"DAJ KLUSCE POWĄCHAĆ PRZEDŁUŻACZ",()=>{
                        LoboAdventureRules.ToggleHolidayScent(p);Close();
                        _kluskaMotion?.OneShot(p.trackingHoliday?"wag-tail":"eat",.9f);
                        SetAdventureStatus(p.trackingHoliday?"Kluska szuka przewodu przy paletach. Idź za nią.":"Kluska wraca do nogi.");
                        SaveAdventureProgress();
                    },true);
                if(p.holidayCordFound&&!p.holidayLightsFixed)Item("Przedłużacz","Kluska odnalazła kabel. Zanieś go do skrzynki choinki.");
                if(p.holidayLightsFixed)Item("Światła choinki","Bulwar Ikara ma świąteczne oświetlenie zatwierdzone przez komisję.");
                if(p.grazynaStarted)
                    Item("Grażyna / złotówka do wózka",p.grazynaDone?"Paragon VIP zdobyty! Piotr zostawił dopisek o rocznicowej niespodziance.":p.grazynaCoinFound?"Odnieś znalezioną monetę Grażynie.":"Grażyna czeka na złotówkę zagubioną przy barierze wózków.");
                if(LoboAdventureRules.CanOrderSearch(p)&&LoboAdventureRules.CanTrackGrazyna(p))
                    Action(scroll,p.trackingGrazyna?"PRZYWOŁAJ KLUSKĘ":"DAJ KLUSCE POWĄCHAĆ ZŁOTÓWKĘ",()=>{
                        LoboAdventureRules.ToggleGrazynaScent(p);Close();
                        _kluskaMotion?.OneShot(p.trackingGrazyna?"wag-tail":"eat",.9f);
                        SetAdventureStatus(p.trackingGrazyna?"Kluska szuka złotówki Grażyny przy wózkach.":"Kluska wraca do nogi.");
                        SaveAdventureProgress();
                    },true);
                if(p.zdzislawStarted)
                    Item("Zdzisław / anomalie 5G",p.zdzislawDone?"Mapa żył wodnych zdobyta! Sygnał 98,4 MHz słychać ze studzienki.":"Zbadano "+(((p.zdzislawAnomalies&1)!=0?1:0)+((p.zdzislawAnomalies&2)!=0?1:0))+" / 2. "+LoboAdventureMapRules.CaseStep(p,"case-anomaly").Hint);
                if(p.damianStarted)
                    Item("Barista Damian / karta 9/10",p.damianDone?"Złota Karta Kawowa +100% Ironii! Piotr pytał o drogę do Urzędu.":p.damianStampFound?"Wróć do wózka Damiana z pieczątką.":"Znajdź brakującą pieczątkę przy kiosku w parku.");
                if(p.santaFound)Item("Sekret / Święty Mikołaj","Za paletami ukrywał się Mikołaj. Kluska dostała prezent.");
                int dCount=LoboAdventureRules.TotalDwarvesFound(p);
                if(dCount>0)Item("Łowca Krasnali ("+dCount+"/4)","Odnalezione wrocławskie figurki strzegą sekretów Bulwaru Ikara.");
                if(p.parkGoblinFootprintsFound)Item("Ślady za zjeżdżalnią","Trzy palce i głęboki odcisk. Mały pasażer nie jest zwykłym dzieckiem.");
                if(p.parkGoblinRevealed)Item("Goblin z placu zabaw","Goblin przyznał się do pilnowania piaskownicy. Ma 300 lat i legitymację na siedem.");
                if(p.parkFoxCaught && p.parkFoxRewardIndex>=0 && p.parkFoxRewardIndex<LoboAdventureRules.ParkFoxRewards.Length)
                    Item("Lis / losowa zdobycz",LoboAdventureRules.ParkFoxRewards[p.parkFoxRewardIndex]+" — jednorazowa nagroda z parku.");
                if(p.parkKrasnalFound)Item("Krasnal Biletus","Wrocławski easter egg: inspektor ławek ukryty pod parkową ławką.");
                if(p.parkFountainReported)Item("Fontanna / zgłoszenie 000","Awaria została zgłoszona. Termin naprawy nie został jeszcze wyznaczony.");
                if(p.tomaszQuestStarted)
                    Item("Pistolet Tomasza",p.tomaszQuestDone?"Kluska odnalazła zgubiony przedmiot przy ławce. Tomasz może wrócić do swoich spraw.":"Tomasz zgubił pistolet przy ławce. Kluska może podjąć trop.");
                if(p.fuseCollected&&!p.powerRestored)Item("Bezpiecznik 25 A","Zamontuj w rozdzielni stacji.");
                if(p.cassetteCollected&&!p.radioTuned)Item("Kaseta","Odsłuchaj po ustawieniu częstotliwości nadajnika.");
                if((p.finaleClues&LoboAdventureRules.FinaleReceipt)!=0)Item("Kwit 217","Numer kolejki do zwrotu godziny.");
                if(scroll.contentContainer.childCount==(p.finaleStarted?0:1))Item("Pusta torba","Zacznij od listy zakupów przy klatce.");
            }
            bag=FieldMenuButton(row,"TORBA",()=>{Items();FitJournal();},true,"folder");bag.style.flexGrow=1;bag.style.flexBasis=0;bag.style.marginRight=3;
            notes=FieldMenuButton(row,"TROPY",Journal,false,"map");notes.style.flexGrow=1;notes.style.flexBasis=0;notes.style.marginRight=3;
            stats=FieldMenuButton(row,"ZADANIA",Tasks,false,"folder");stats.style.flexGrow=1;stats.style.flexBasis=0;stats.style.marginRight=3;
            secrets=FieldMenuButton(row,"SEKRETY",Secrets,false,"map");secrets.style.flexGrow=1;secrets.style.flexBasis=0;secrets.style.marginRight=3;
            var close=FieldMenuButton(row,"WRÓĆ",Close);close.style.flexGrow=1;close.style.flexBasis=0;
            row.RegisterCallback<GeometryChangedEvent>(evt=>{
                bool narrow=evt.newRect.width<506;
                heading.style.fontSize=evt.newRect.width<310?15:19;
                moral.style.width=moral.style.minWidth=evt.newRect.width<310?90:108;
                foreach(var tab in new[]{bag,notes,stats,secrets,close}){
                    tab.style.whiteSpace=WhiteSpace.NoWrap;
                    tab.style.fontSize=evt.newRect.width<310?10:narrow?11:13;
                    tab.style.paddingLeft=narrow?1:tab.childCount>0?32:8;
                    tab.style.paddingRight=narrow?1:6;
                    var icon=tab.Q<Image>();if(icon!=null)icon.style.display=narrow?DisplayStyle.None:DisplayStyle.Flex;
                }
            });
            if(showDog&&!_adventureProgress.finaleStarted)Commands();
            else if(showCases&&!_adventureProgress.finaleStarted)ActiveCases();
            else Items();
            FitJournal();_audio?.PlayPaperFlip();
        }

        private void OpenEstateDialogue(string speaker,string line,string[] choices,System.Func<int,bool> react,bool recordedOnly=false,bool voiceChoices=false,System.Func<int,bool> voiceSelectedChoice=null,bool voiceGreeting=true)
        {
            CancelAmbientConversation();
            if(_adventureModal!=null)_adventureModal.RemoveFromHierarchy();
            if(_adventureFocus!=null&&_estateActors.ContainsKey(_adventureFocus.Id)&&_adventurePlayer!=null){
                // Face the real witness instead of showing an unrelated wall while talking.
                _adventureJoanna.transform.localRotation=Quaternion.identity;
                Vector3 toward=_adventureFocus.transform.position-_adventurePlayer.transform.position;toward.y=0;
                if(toward.sqrMagnitude>.04f){
                    _adventureYaw=Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg;
                    _adventurePlayer.transform.localRotation=Quaternion.Euler(0,_adventureYaw,0);

                }
            }
            _adventureRadioOpen=true;
            var panel=new VisualElement();_adventureModal=panel;
            if(_adventureFocus!=null&&_adventureFocus.Id=="estate-carbon"&&_office!=null){
                panel.AddToClassList("workshop-board");
                // Cut back to the same player camera on both Escape and touch close.
                var lens=_office.fieldOfView;
                var pose=_office.transform.localPosition;
                var facing=_office.transform.localRotation;
                panel.RegisterCallback<DetachFromPanelEvent>(evt=>{
                    if(evt.target!=panel||_office==null)return;
                    _office.transform.SetLocalPositionAndRotation(pose,facing);
                    _office.fieldOfView=lens;
                });
            }
            panel.AddToClassList("field-dialogue");panel.style.position=Position.Absolute;panel.style.bottom=5;
            panel.style.paddingLeft=panel.style.paddingRight=12;panel.style.paddingTop=panel.style.paddingBottom=9;
            StyleAdventurePanel(panel,FieldNight,FieldBrass);_adventureHud.Add(panel);LayoutAdventureDialogue();
            var header=new VisualElement();header.style.flexDirection=FlexDirection.Row;header.style.alignItems=Align.Center;header.style.marginBottom=7;header.style.flexShrink=0;panel.Add(header);
            // A typographic nameplate, not a generic profile picture or another heavy texture.
            var badge=new VisualElement();badge.style.width=badge.style.height=38;badge.style.flexShrink=0;badge.style.marginRight=10;
            badge.style.backgroundColor=FieldBrass;badge.style.justifyContent=Justify.Center;badge.style.borderTopLeftRadius=badge.style.borderTopRightRadius=badge.style.borderBottomLeftRadius=badge.style.borderBottomRightRadius=5;header.Add(badge);
            var initial=AdventureLabel(badge,string.IsNullOrEmpty(speaker)?"?":speaker.Substring(0,1).ToUpperInvariant(),20,CoverInk,true);initial.style.unityTextAlign=TextAnchor.MiddleCenter;
            var words=new VisualElement();words.style.flexGrow=1;words.style.minWidth=0;header.Add(words);
            var eyebrow=AdventureLabel(words,"ROZMOWA / ŚWIADEK",10,FieldMint,true);eyebrow.style.marginBottom=1;
            var person=AdventureLabel(words,speaker,19,FieldBrass,true);person.style.minWidth=0;person.style.flexShrink=1;
            var content=new ScrollView(ScrollViewMode.Vertical);content.style.flexShrink=1;content.style.minHeight=0;content.horizontalScrollerVisibility=ScrollerVisibility.Hidden;content.verticalScrollerVisibility=_adventureTouchMode?ScrollerVisibility.Hidden:ScrollerVisibility.Auto;panel.Add(content);
            var speech=AdventureLabel(content,line,15+_captionBoost,FieldText);speech.style.marginBottom=9;speech.style.minWidth=0;speech.style.flexShrink=0;speech.style.paddingLeft=10;speech.style.paddingTop=speech.style.paddingBottom=6;speech.style.borderLeftWidth=2;speech.style.borderLeftColor=FieldMint;speech.style.backgroundColor=FieldCard;
            if(_adventureFocus!=null&&_estateActors.TryGetValue(_adventureFocus.Id,out var narrator))
                narrator.motion?.SpeakFor(Mathf.Clamp(line.Length*.06f,1.4f,7));
            if(voiceGreeting)NightVoice(line,recordedOnly);else NightVoice();
            var reply=AdventureLabel(content,"",15+_captionBoost,FieldMint,true);reply.style.paddingLeft=10;reply.style.paddingTop=reply.style.paddingBottom=7;
            reply.style.backgroundColor=FieldCard;reply.style.borderLeftWidth=2;reply.style.borderLeftColor=FieldBrass;reply.style.marginBottom=6;
            reply.style.display=DisplayStyle.None;
            var instruction=AdventureLabel(content,"WYBIERZ KWESTIĘ JOANNY",10,FieldMint,true);instruction.style.marginBottom=3;
            var choiceButtons=new List<Button>();_adventureDialogChoice=null;_adventureDialogClose=null;_adventureDialogUndo=null;
            // Stage the line first. Callbacks can consume clues, open doors or start
            // a film and must never run until the player commits to the answer.
            var review=new VisualElement();
            review.style.flexDirection=FlexDirection.Row;review.style.flexShrink=0;
            review.style.display=DisplayStyle.None;panel.Add(review);
            int pending=-1;
            bool answering=false;
            // The mutually referring callbacks capture both variables. Initialize
            // them before registration to satisfy C# definite assignment (CS0165).
            Button confirm=null,undo=null;
            confirm=FieldMenuButton(review,"ZATWIERDŹ",Commit,true);
            undo=FieldMenuButton(review,"COFNIJ",()=>Review(-1));
            confirm.style.flexGrow=undo.style.flexGrow=1;
            confirm.style.flexBasis=undo.style.flexBasis=0;
            confirm.style.marginRight=5;
            confirm.style.fontSize=undo.style.fontSize=12;
            void Review(int index){
                pending=index;
                instruction.text=index<0?"WYBIERZ KWESTIĘ JOANNY":"WYBRANA ODPOWIEDŹ · POTWIERDŹ LUB COFNIJ";
                review.style.display=index<0?DisplayStyle.None:DisplayStyle.Flex;
                for(int j=0;j<choiceButtons.Count;j++){
                    var option=choiceButtons[j];
                    option.style.display=index<0||j==index?DisplayStyle.Flex:DisplayStyle.None;
                    SetFieldButtonFace(option,j==index);
                }
                _adventureDialogUndo=index<0?null:undo;
                _adventureDialogChoice=index<0?choiceButtons[0]:confirm;
                if(index>=0)content.schedule.Execute(()=>{
                    if(pending==index&&content.panel!=null)content.ScrollTo(choiceButtons[index]);
                });
            }
            void Commit(){
                if(answering||pending<0||panel!=_adventureModal)return;
                int choice=pending;
                bool speakChoice=voiceChoices||(voiceSelectedChoice?.Invoke(choice)??false);
                Review(-1);
                int before=_adventureProgress.estateClues;
                if(_adventureFocus!=null && _estateActors.TryGetValue(_adventureFocus.Id,out var witness))
                    witness.motion?.OneShot("wave",.75f);
                _lastAdventureLine="";
                bool finished=react(choice);
                string response=_lastAdventureLine;
                void ShowResponse(){
                    if(speakChoice&&panel!=_adventureModal)return;
                    answering=false;
                    if(speakChoice)instruction.text="WYBIERZ KWESTIĘ JOANNY";
                    foreach(var other in choiceButtons){
                        if(speakChoice)other.SetEnabled(!finished);
                        else if(finished)other.SetEnabled(false);
                        SetFieldButtonFace(other,other==choiceButtons[choice]);
                    }
                    if(speakChoice)_adventureDialogChoice=finished?null:choiceButtons[0];
                    if(!string.IsNullOrEmpty(response)){
                        reply.text=AdventureCopy(response);reply.style.display=DisplayStyle.Flex;NightVoice(response,recordedOnly);
                        if(_adventureFocus!=null&&_estateActors.TryGetValue(_adventureFocus.Id,out var actor))
                            actor.motion?.SpeakFor(Mathf.Clamp(response.Length*.06f,1.4f,7));
                        content.schedule.Execute(()=>{if(reply.panel!=null)content.ScrollTo(reply);});
                    }
                }
                if(before!=_adventureProgress.estateClues)_audio?.PlayStamp();
                UpdateAdventureHud();SaveAdventureProgress();
                if(speakChoice&&NarrationAllowed()&&!_settings.subtitlesOnly&&_narrationVolume>0){
                    answering=true;_adventureDialogChoice=null;
                    instruction.text="JOANNA / PYTANIE";
                    reply.text=AdventureCopy(choices[choice]);reply.style.display=DisplayStyle.Flex;
                    foreach(var other in choiceButtons)other.SetEnabled(false);
                    NightVoice(choices[choice],true);
                    float deadline=Time.unscaledTime+12f;
                    IVisualElementScheduledItem wait=null;
                    wait=panel.schedule.Execute(()=>{
                        if(panel!=_adventureModal){wait.Pause();return;}
                        if(AmbientSpeechBusy()&&Time.unscaledTime<deadline)return;
                        wait.Pause();ShowResponse();
                    }).Every(80);
                }else ShowResponse();
            }
            for(int i=0;i<choices.Length;i++)
            {
                int choice=i;var button=FieldMenuButton(content,(i+1)+".  "+AdventureCopy(choices[i]),()=>{
                    Review(pending==choice?-1:choice);
                });
                button.style.whiteSpace=WhiteSpace.Normal;button.style.flexShrink=0;button.style.minHeight=44;button.style.height=StyleKeyword.Auto;button.style.fontSize=13+_captionBoost;
                button.style.unityTextAlign=TextAnchor.MiddleLeft;button.style.marginTop=3;button.style.marginBottom=3;button.style.paddingLeft=12;button.style.borderLeftWidth=3;
                choiceButtons.Add(button);if(i==0)_adventureDialogChoice=button;
            }
            _adventureDialogClose=FieldMenuButton(panel,"WRÓĆ DO GRY",()=>{NightVoice();panel.RemoveFromHierarchy();_adventureModal=null;_adventureRadioOpen=false;_adventureDialogChoice=_adventureDialogClose=_adventureDialogUndo=null;SaveAdventureProgress();});
            _adventureDialogClose.style.flexShrink=0;_adventureDialogClose.style.minHeight=44;_adventureDialogClose.style.marginTop=6;
        }

        private void LayoutAdventureDialogue()
        {
            if(_adventureModal==null)return;
            if(_adventureModal.ClassListContains("field-journal")){
                float inset=Mathf.Max(6,(NW-12-580)*.5f);
                _adventureModal.style.left=_adventureModal.style.right=inset;
                _adventureModal.style.maxHeight=Length.Percent(NH<440?97:86);
                return;
            }
            if(!_adventureModal.ClassListContains("field-dialogue"))return;
            float width=LoboAdventureUiRules.DialogueWidth(NW,NH);
            bool beside=_adventureModal.ClassListContains("workshop-board")&&NW>=NH;
            if(beside)width=Mathf.Min(width,NW*.48f);
            _adventureModal.style.width=width;
            _adventureModal.style.left=Mathf.Max(4,(NW-12-width)*(beside?1f:.5f));
            _adventureModal.style.maxHeight=Length.Percent(LoboAdventureUiRules.DialogueHeightPercent(NH));
        }

        private static void RefreshSignFace(MeshRenderer sign,Vector3 eye,Vector3 forward)
        {
            if(sign==null)return;
            var delta=eye-sign.transform.position;
            bool front=delta.sqrMagnitude>2.25f&&delta.sqrMagnitude<3600f&&Vector3.Dot(delta,-sign.transform.forward)>0f;
            // Legacy TextMesh draws over solid walls. Stop just short of the mounting plate.
            bool show=front&&Vector3.Dot(forward,delta)<0&&
                !Physics.Raycast(eye,-delta.normalized,delta.magnitude-.18f,~0,QueryTriggerInteraction.Ignore);
            if(sign.enabled!=show)sign.enabled=show;
        }

        // Use the final camera pose, even when dialogue/atlas pauses the simulation
        // or a film changes the shot. Depth testing handles partially hidden text;
        // the facing and near-camera guards also work on the legacy fallback.
        private void RefreshAdventureWorldText()
        {
            if(_office==null)return;
            if(_worldTextMaterial!=null&&_worldTextFont!=null&&_worldTextMaterial.mainTexture!=_worldTextFont.material.mainTexture)
                _worldTextMaterial.mainTexture=_worldTextFont.material.mainTexture;
            var eye=_office.transform.position;var forward=_office.transform.forward;
            bool refresh=Time.unscaledTime>=_estateSignRefreshAt;
            int start=_estateSignSlice;
            if(refresh){_estateSignRefreshAt=Time.unscaledTime+.03f;_estateSignSlice=(start+1)%4;}
            for(int i=0;i<_estateSigns.Count;i++){
                var pair=_estateSigns[i];
                // Near camera text must never stay giant for a sliced refresh window.
                // These boards are stationary. Do the coarse pass in managed memory,
                // before accessing the Transform or casting a visibility ray.
                var offset=pair.centre-eye;
                float sq=offset.sqrMagnitude;
                if(sq>=16f&&(!refresh||i%4!=start))continue;
                if(sq>3606f||Vector3.Dot(offset,forward)<-.04f){
                    if(pair.front!=null&&pair.front.enabled)pair.front.enabled=false;
                    if(pair.back!=null&&pair.back.enabled)pair.back.enabled=false;
                    continue;
                }
                RefreshSignFace(pair.front,eye,forward);RefreshSignFace(pair.back,eye,forward);
            }
        }

        private void UpdateEstate()
        {
            if(_office==null)return;
            TickMarek15();TickCinema();TickParish();UpdateEstateSwing();UpdateNeighborhoodCharacters();UpdateTomasz();UpdateIkarResidents();UpdateParkLife();UpdateNewWroclawQuests();UpdateAdventureGraphics();UpdateAmbientSocialLife();UpdateParkComedy();
            EstateActor actor=null;
            if(_adventureFocus!=null)_estateActors.TryGetValue(_adventureFocus.Id,out actor);
            bool focused=actor!=null&&actor.caption!=null&&actor.root==_adventureFocus.gameObject;
            var caption=focused&&!_adventureRadioOpen&&!_adventureTouchMode?actor.caption:null;
            if(_visibleEstateCaption!=caption){
                if(_visibleEstateCaption!=null)_visibleEstateCaption.gameObject.SetActive(false);
                _visibleEstateCaption=caption;
            }
            if(caption!=null&&!caption.gameObject.activeSelf)caption.gameObject.SetActive(true);
            if(focused&&!InConversation(actor.root.transform))
            {
                if(_adventurePlayer!=null&&actor.root!=null){
                    Vector3 toward=_adventurePlayer.transform.position-actor.root.transform.position;toward.y=0;
                    if(toward.sqrMagnitude>.04f)
                        actor.root.transform.rotation=Quaternion.Slerp(actor.root.transform.rotation,Quaternion.LookRotation(toward),Mathf.Clamp01(7f*Time.unscaledDeltaTime));
                }
                if(caption==null)return;
                Vector3 toCamera=_office.transform.position-actor.caption.transform.position;
                if(toCamera.sqrMagnitude>.001f)
                    actor.caption.transform.rotation=Quaternion.LookRotation(-toCamera,Vector3.up);
            }
        }

        // A fixed insert framed on the actual hooks, inside the garage lintel.
        // Leave the bottom (portrait) or right side (landscape) for the answers.
        private void FrameWorkshopBoard()
        {
            bool beside=NW>=NH;
            float aspect=Mathf.Max(.3f,_office.aspect);
            float tanHalf=beside?1.25f/aspect:Mathf.Max(.67f,.46f/aspect);
            float down=5f+(beside?0f:Mathf.Atan(.46f*tanHalf)*Mathf.Rad2Deg);
            var eye=_adventureRoot.transform.TransformPoint(new Vector3(4.16f,2.12f,-23));
            _office.fieldOfView=2f*Mathf.Atan(tanHalf)*Mathf.Rad2Deg;
            _office.transform.SetPositionAndRotation(eye,Quaternion.Euler(down,beside?120f:90f,0));
        }

        private void UpdateAdventureCamera()
        {
            if(_office==null || _adventurePlayer==null)return;
            var rig=_adventureCameraRig!=null?_adventureCameraRig.transform:null;
            if(rig==null)
            {
                _office.transform.localPosition=_adventureCameraOffset;
                return;
            }

            float dt=Mathf.Clamp(Time.unscaledDeltaTime,0f,.10f);
            float followTime=_adventureCameraSmooth ? .19f : .075f;
            Vector3 followTarget=_adventurePlayer.transform.position+Vector3.up*.08f;
            if((rig.position-followTarget).sqrMagnitude>25f){
                rig.position=followTarget;_adventureCameraRigVelocity=Vector3.zero;
                rig.rotation=Quaternion.Euler(0,_adventureYaw,0);
                _streetBoom=_streetBoomHold=_streetGait=0;_adventureCameraHasPlayerSample=false;
                _adventureCameraPitchVelocity=0;_streetOffset=_adventureCameraOffset;
            }
            rig.position=Vector3.SmoothDamp(rig.position,followTarget,
                ref _adventureCameraRigVelocity,followTime,Mathf.Infinity,dt);
            float turnRate=_adventureCameraSmooth?7.8f:15.5f;
            rig.rotation=Quaternion.Slerp(rig.rotation,Quaternion.Euler(0,_adventureYaw,0),
                1f-Mathf.Exp(-turnRate*dt));

            bool dialogue=_adventureRadioOpen&&_adventureModal!=null&&_adventureModal.ClassListContains("field-dialogue");
            if(dialogue&&_adventureModal.ClassListContains("workshop-board")){
                FrameWorkshopBoard();
                return;
            }
            bool breadShot=dialogue && _adventureFocus!=null && _adventureFocus.Id=="estate-bread-bag" && !_motionReduced;
            bool talk=dialogue && _adventureFocus!=null && _estateActors.ContainsKey(_adventureFocus.Id);
            float aspect=_office.aspect;
            float narrow=Mathf.InverseLerp(1.32f,.54f,aspect);
            float lens=LoboAdventureRules.StreetLens(aspect);
            if(talk&&!_motionReduced)lens-=6f;
            float blend=1f-Mathf.Exp(-8f*dt);
            _office.fieldOfView=Mathf.Lerp(_office.fieldOfView,lens,blend);
            float shoulder=Mathf.Lerp(.35f,.13f,narrow);
            var desired=breadShot?new Vector3(.42f,1.90f,-2.35f):talk&&!_motionReduced?
                new Vector3(Mathf.Lerp(.68f,.39f,narrow),1.81f,-2.05f):
                new Vector3(shoulder,2.48f+(_adventureCameraDistance-4.65f)*.10f,-_adventureCameraDistance);
            Vector3 playerPosition=_adventurePlayer.transform.position;
            if(_workshopLoaded&&!dialogue){
                // Ease under the header only when looking through the open doorway.
                Vector3 localPlayer=_adventurePlayer.transform.localPosition;
                float entry=Mathf.InverseLerp(2.1f,3.8f,localPlayer.x)*Mathf.InverseLerp(8,7,localPlayer.x);
                float lane=Mathf.InverseLerp(2.1f,1.3f,Mathf.Abs(localPlayer.z+23));
                desired.y=Mathf.Lerp(desired.y,1.86f,entry*lane*Mathf.SmoothStep(0,1,rig.forward.x));
            }
            float horizontalSpeed=0f;
            if(_adventureCameraHasPlayerSample && dt>.001f)
            {
                Vector3 playerDelta=playerPosition-_adventureCameraPreviousPlayerPosition;
                playerDelta.y=0f;
                horizontalSpeed=playerDelta.magnitude/dt;
            }
            _adventureCameraPreviousPlayerPosition=playerPosition;
            _adventureCameraHasPlayerSample=true;
            float gait=(!_motionReduced&&!talk&&!breadShot)?Mathf.Clamp01(horizontalSpeed/4.0f):0f;
            _streetGait=_motionReduced?0:Mathf.Lerp(_streetGait,gait,1f-Mathf.Exp(-12f*dt));
            gait=_streetGait;
            _adventureCameraGaitPhase+=dt*Mathf.Min(11f,horizontalSpeed*2.35f);
            // Barely perceptible shoulder motion; most screen shake is removed for comfort.
            desired+=new Vector3(Mathf.Sin(_adventureCameraGaitPhase)*.004f*gait,
                Mathf.Abs(Mathf.Sin(_adventureCameraGaitPhase*2f))*.007f*gait,0f);
            // Sweep from the real player, not the lagging rig. Ease lateral changes
            // before the sweep so interpolation cannot carry the lens through walls.
            Vector3 head=playerPosition+Vector3.up*1.55f;
            // Keep the intended framing independent from the previous collision.
            // A retracted boom must never pull the next sweep sideways.
            _streetOffset=Vector3.Lerp(_streetOffset,desired,blend);
            desired=_streetOffset;
            Vector3 dir=rig.TransformPoint(desired)-head;
            float distance=dir.magnitude;
            if(distance<.01f)return;
            dir/=distance;
            float halfHeight=_office.nearClipPlane*Mathf.Tan(_office.fieldOfView*Mathf.Deg2Rad*.5f);
            float radius=Mathf.Clamp(halfHeight*Mathf.Sqrt(1+aspect*aspect)+.035f,.18f,.42f);
            int hitCount=Physics.SphereCastNonAlloc(head,radius,dir,_adventureRayHits,
                distance,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<hitCount;i++){
                var collider=_adventureRayHits[i].collider;
                if(collider==null||collider.transform.IsChildOf(_adventurePlayer.transform)||
                   (_adventureKluska!=null&&collider.transform.IsChildOf(_adventureKluska.transform))||
                   collider.transform.IsChildOf(rig))continue;
                distance=Mathf.Min(distance,Mathf.Max(.08f,_adventureRayHits[i].distance-.045f));
            }
            if(hitCount==_adventureRayHits.Length)distance=Mathf.Min(distance,.65f);
            _streetBoom=LoboAdventureRules.FollowBoom(_streetBoom,distance,dt,ref _streetBoomHold);
            _office.transform.position=head+dir*_streetBoom;
            float targetPitch=_adventureOptionsOpen?19f:_adventurePitch;
            float targetYaw=0;
            if(talk||breadShot){
                var aim=_adventureFocus.transform.position+Vector3.up*(talk?1.54f:.12f)-_office.transform.position;
                // Centre the actual partner, even when the player opens dialogue at
                // the edge of the view. Keep the rig and the controlled yaw intact.
                Vector3 localAim=rig.InverseTransformDirection(aim);
                if(!_motionReduced&&localAim.z>.05f)
                    targetYaw=Mathf.Clamp(Mathf.Atan2(localAim.x,localAim.z)*Mathf.Rad2Deg,-48,48);
                float down=Mathf.Atan2(-aim.y,Mathf.Sqrt(aim.x*aim.x+aim.z*aim.z))*Mathf.Rad2Deg;
                targetPitch=Mathf.Clamp(down+lens*(NH<440?.22f:.18f),4f,49f);
            }
            float pitch=Mathf.SmoothDampAngle(_office.transform.localEulerAngles.x,targetPitch,
                ref _adventureCameraPitchVelocity,_adventureCameraSmooth ? .13f : .07f,
                Mathf.Infinity,dt);
            float roll=0;
            if(_tideVeil!=null&&!_motionReduced&&!_adventureRadioOpen){
                float t=Mathf.Clamp01((Time.unscaledTime-_tideStart)/4);
                roll=1.65f*Mathf.Sin(t*Mathf.PI)*Mathf.Sin(t*14);
            }
            float yaw=Mathf.LerpAngle(_office.transform.localEulerAngles.y,targetYaw,blend);
            _office.transform.localRotation=Quaternion.Euler(pitch,yaw,roll);
        }
    }
}
