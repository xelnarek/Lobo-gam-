using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Lobo.UnityRuntime
{
    // Baked non-legacy GLTF clips imported in the Editor. No network or controller
    // dependency when a WebGL player runs. The graph lives only in this chapter.
    public sealed class AdventureModelMotion : MonoBehaviour
    {
        private AnimationClip[] _clips;
        private readonly Dictionary<string,AnimationClip> _clipCache=new Dictionary<string,AnimationClip>();
        private Transform _head,_chest,_dogTag,_dogHead,_bagHandle,_grip;
        private float _talkUntil,_stride;
        private string _gaitState="idle";
        private float _leanPitch;
        private Quaternion _beforeLean;
        private bool _leanApplied;
        private Quaternion _beforeNod;
        private bool _nodding;
        private float _sniffWeight,_restWeight;
        private Transform _footingModel;
        private Renderer _footingRenderer;
        private Vector3 _footingRestPosition;
        private string _footingAsset;
        private float _footingHeight,_restGap,_terrainOffset,_nextTerrainProbe;
        private bool _terrainFooting,_terrainReady,_alwaysFooting;
        private float[] _contactCurve,_outgoingContactCurve;
        private AnimationClip _outgoingContactClip;
        private bool _outgoingContactLoop;
        private static readonly RaycastHit[] FootingHits=new RaycastHit[12];
        private static readonly Dictionary<string,float> RestGapByAsset=new Dictionary<string,float>();

        public void DogPose(bool rest,bool sniff){
            float step=Time.deltaTime*3;
            _sniffWeight=Mathf.MoveTowards(_sniffWeight,sniff?1:0,step);
            _restWeight=Mathf.MoveTowards(_restWeight,rest?1:0,step);
        }
        // Remove the previous additive pose before the next animation evaluation, even on unkeyed bones.
        private void Update(){
            if(_leanApplied&&_chest!=null)_chest.localRotation=_beforeLean;
            _leanApplied=false;
            if(_nodding&&_dogHead!=null)_dogHead.localRotation=_beforeNod;
            _nodding=false;
        }
        public void SpeakFor(float seconds)=>_talkUntil=Time.unscaledTime+seconds;

        public void MoveAt(float metresPerSecond,bool dog){
            if(Time.unscaledTime<_oneShotUntil)return;
            // Damp measured speed and preserve separate enter/exit thresholds so
            // joystick noise cannot alternate idle/walk/run every frame.
            float previousStride=_stride;
            _stride=Mathf.Lerp(_stride,Mathf.Max(0,metresPerSecond),1f-Mathf.Exp(-11f*Mathf.Min(.12f,Time.unscaledDeltaTime)));
            float acceleration=(_stride-previousStride)/Mathf.Max(.015f,Time.unscaledDeltaTime);
            float targetLean=dog?0f:Mathf.Clamp(acceleration*.32f,-2.8f,3.8f);
            _leanPitch=Mathf.Lerp(_leanPitch,targetLean,1f-Mathf.Exp(-9f*Time.unscaledDeltaTime));
            float runAt=dog?2.75f:3.55f;
            if(_gaitState=="idle") { if(_stride>.24f)_gaitState=_stride>runAt?"run":"walk"; }
            else if(_stride<.12f)_gaitState="idle";
            else if(_gaitState=="run"&&_stride<runAt-.35f)_gaitState="walk";
            else if(_gaitState=="walk"&&_stride>runAt)_gaitState="run";
            string gait=_gaitState;
            Locomotion(gait);
            if(gait=="idle"||_current==null)return;
            float reference=dog?(gait=="run"?3.6f:1.55f):(gait=="run"?5.1f:2.5f);
            float speed=Mathf.Clamp(_stride/reference,dog ? .48f : .28f,1.48f);
            if(_graph.IsValid()&&_play.IsValid())_play.SetSpeed(speed);
            else if(_legacy!=null&&_legacy[_current.name]!=null)_legacy[_current.name].speed=speed;
        }
        private Quaternion _headRest,_chestRest;
        private bool _idlePose;
        private float _gestureStart=-10f,_phase;
        private static int _nextPhase;
        private PlayableGraph _graph;
        private AnimationClipPlayable _play;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable _outgoing;
        private int _activeSlot;
        private float _blendStart;
        private const float BlendSeconds=.23f;
        private AnimationClip _current;
        private Animator _animator;
        private Animation _legacy;
        private float _oneShotUntil;
        private bool _loop;
        private Transform _rightArm,_rightFore;
        private Quaternion _armBase,_foreBase;
        private float _swingStart=-100f;
        private bool _armOverride;
        private readonly List<Material> _ownedMaterials = new List<Material>();
        private readonly List<Mesh> _ownedMeshes = new List<Mesh>();
        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();

        public static AdventureModelMotion Attach(GameObject wrapper,string resource,float targetHeight=0,bool terrainContact=false)
        {
            var motion=wrapper.AddComponent<AdventureModelMotion>();
            motion._phase=(unchecked(_nextPhase++)&255)*.07f;
            motion._clips=Resources.LoadAll<AnimationClip>(resource);
            var model=wrapper.transform.GetChild(0).gameObject;
            motion.ConfigureFooting(model,resource,targetHeight,terrainContact);
            motion._animator=model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            motion._animator.applyRootMotion=false;
            // NPCs outside the camera do not need to evaluate every bone transform.
            motion._animator.cullingMode=(resource=="AdventureCC0/Joanna"||resource=="AdventureCC0/Kluska")?AnimatorCullingMode.AlwaysAnimate:AnimatorCullingMode.CullUpdateTransforms;
            motion._legacy=model.GetComponentInChildren<Animation>();
            foreach(var bone in model.GetComponentsInChildren<Transform>(true))
            {
                if(resource=="AdventureCC0/Kluska" && bone.name=="head")motion._dogHead=bone;
                if(resource=="AdventureCC0/Piotr" && bone.name=="LeftHand")motion._grip=bone;
                if(resource!="AdventureCC0/Kluska" && bone.name=="Head")motion._head=bone;
                if(bone.name=="Spine02")motion._chest=bone;
                if(bone.name.EndsWith("RightArm",StringComparison.OrdinalIgnoreCase))motion._rightArm=bone;
                if(bone.name.EndsWith("RightForeArm",StringComparison.OrdinalIgnoreCase))motion._rightFore=bone;
            }
            if(motion._head!=null)motion._headRest=motion._head.localRotation;
            if(motion._chest!=null)motion._chestRest=motion._chest.localRotation;
            if(motion._rightArm!=null)motion._armBase=motion._rightArm.localRotation;
            if(motion._rightFore!=null)motion._foreBase=motion._rightFore.localRotation;
            motion.Locomotion("idle");
            if (resource == "AdventureCC0/Joanna") {
                motion.ApplyHeroTexture(model,"AdventureMaterials/Joanna-albedo");
                // The detective silhouette must be a rigged trench coat, not a texture tint:
                // the coat body follows pelvis/spine bones and its sleeves follow the arms.
                motion.AddDetectiveTrenchCoat(model);
                motion.AddJoannaAccessories(model);
            } else if (resource == "AdventureCC0/Kluska") {
                motion.ApplyHeroTexture(model,"AdventureMaterials/Kluska-albedo");
                motion.AddKluskaCollar(wrapper, model);
            } else if (resource=="AdventureCC0/Halina"||resource=="AdventureCC0/Tesciowa"||
                       resource=="AdventureCC0/Dozorca"||resource=="AdventureCC0/Sprzedawczyni"||resource=="AdventureCC0/Piotr") {
                motion.ApplyHeroTexture(model,"AdventureMaterials/"+resource.Substring("AdventureCC0/".Length)+"-albedo");
                motion.AddResidentAccessories(model, resource);
            }
            if(motion._grip!=null)motion.AddShoppingBag();
            return motion;
        }


        private void ConfigureFooting(GameObject model,string resource,float height,bool terrain){
            if(height<=0)return;
            _footingModel=model.transform;_footingRestPosition=model.transform.localPosition;
            _footingAsset=resource.Substring(resource.LastIndexOf('/')+1);_footingHeight=height;_terrainFooting=terrain;
            _alwaysFooting=_footingAsset=="Joanna"||_footingAsset=="Kluska";
            var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            _footingRenderer=skins.Length>0?skins[0]:null;
            // Renderer bounds are conservative; measure the real rest sole once per rig.
            if(!RestGapByAsset.TryGetValue(_footingAsset,out float ratio)){
                var mesh=new Mesh();float low=float.PositiveInfinity;
                try{
                    foreach(var skin in skins){
                        if(!skin.enabled||skin.sharedMesh==null)continue;
                        skin.BakeMesh(mesh);
                        foreach(var v in mesh.vertices)low=Mathf.Min(low,skin.transform.TransformPoint(v).y);
                    }
                }catch(Exception){low=float.PositiveInfinity;}
                finally{Destroy(mesh);}
                ratio=float.IsInfinity(low)?0:(low-transform.position.y)/Mathf.Max(.01f,height);
                if(float.IsNaN(ratio)||Mathf.Abs(ratio)>.18f)ratio=0;
                RestGapByAsset[_footingAsset]=ratio;
            }
            _restGap=ratio*height;
            // The heroes always update; NPCs stagger their small ground queries.
            _nextTerrainProbe=0;
        }
        private void ProbeFootingTerrain(){
            if(!_terrainFooting||Time.unscaledTime<_nextTerrainProbe)return;
            _nextTerrainProbe=Time.unscaledTime+(_alwaysFooting?.10f:.18f+Mathf.Repeat(_phase,.05f));
            Vector3 p=transform.position;float best=float.PositiveInfinity,offset=0;
            int n=Physics.RaycastNonAlloc(p+Vector3.up*.29f,Vector3.down,FootingHits,.68f,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++){
                var h=FootingHits[i];if(h.collider==null||h.normal.y<.72f||h.collider.transform.IsChildOf(transform))continue;
                if(h.collider.GetComponentInParent<AdventureModelMotion>()!=null||h.collider.GetComponentInParent<LoboAdventureInteractable>()!=null)continue;
                float dy=h.point.y-p.y;
                if(dy < -.32f||dy > .24f||h.distance>=best)continue;
                best=h.distance;offset=dy;
            }
            if(!float.IsInfinity(best)){_terrainOffset=offset;_terrainReady=true;}
        }
        private static float ClipPhase(AnimationClip clip,double time,bool loop){
            if(clip==null||clip.length<.001f)return 0;
            return loop?Mathf.Repeat((float)time/clip.length,1f):Mathf.Clamp01((float)time/clip.length);
        }
        private void ApplyFooting(){
            if(_footingModel==null)return;
            if(!_alwaysFooting&&_footingRenderer!=null&&!_footingRenderer.isVisible)return;
            ProbeFootingTerrain();
            double time=_play.IsValid()?_play.GetTime():_legacy!=null&&_current!=null&&_legacy[_current.name]!=null?_legacy[_current.name].time:0;
            float gap=LoboAdventureFooting.Sample(_contactCurve,ClipPhase(_current,time,_loop));
            if(_outgoing.IsValid()&&_outgoingContactClip!=null&&_mixer.IsValid()){
                float old=LoboAdventureFooting.Sample(_outgoingContactCurve,ClipPhase(_outgoingContactClip,_outgoing.GetTime(),_outgoingContactLoop));
                gap=Mathf.Lerp(old,gap,_mixer.GetInputWeight(_activeSlot));
            }
            // Correct only the visual child, not spawn, navigation, collisions or saved coordinates.
            float shift=(_terrainReady?_terrainOffset:0)-_restGap-gap*_footingHeight;
            var p=_footingRestPosition;p.y+=Mathf.Clamp(shift,-.26f,.26f)/Mathf.Max(.01f,Mathf.Abs(transform.lossyScale.y));
            _footingModel.localPosition=p;
        }

        // Preserve the imported glTF materials and two-sided rendering: the source
        // models have open scans, so replacing them with single-sided Standard
        // makes visible backfaces disappear. Reuse the existing external atlas.
        private void ApplyHeroTexture(GameObject model,string resource)
        {
            var texture=Resources.Load<Texture2D>(resource);
            if(texture==null)return;
            texture.filterMode=FilterMode.Trilinear;
            texture.anisoLevel=8;
            // All supplied hero rigs have a single atlas and originally specify doubleSided.
            var materials=new Dictionary<Material,Material>();
            Material fallback=null;
            foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++){
                    var original=slots[i];
                    if(original!=null&&materials.TryGetValue(original,out var cached)){slots[i]=cached;continue;}
                    var gltf=original!=null&&original.shader!=null&&original.shader.isSupported&&original.HasProperty("baseColorTexture");
                    Material material;
                    if(gltf) {
                        material=new Material(original){name="LOBO / dwustronny "+resource};
                        material.SetTexture("baseColorTexture",texture);
                        material.SetTextureScale("baseColorTexture",Vector2.one);
                        material.SetTextureOffset("baseColorTexture",Vector2.zero);
                        material.SetColor("baseColorFactor",Color.white);
                        if(material.HasProperty("metallicFactor"))material.SetFloat("metallicFactor",0f);
                        if(material.HasProperty("roughnessFactor"))material.SetFloat("roughnessFactor",resource.EndsWith("Kluska-albedo",StringComparison.Ordinal)?.91f:.84f);
                        if(material.HasProperty("_CullMode"))material.SetFloat("_CullMode",(float)UnityEngine.Rendering.CullMode.Off);
                        material.doubleSidedGI=true;
                        _ownedMaterials.Add(material);
                    }else {
                        if(fallback==null){
                            var standard=Shader.Find("Standard");if(standard==null)continue;
                            fallback=new Material(standard){name="LOBO / awaryjny "+resource,mainTexture=texture,color=Color.white};
                            fallback.SetFloat("_Metallic",0f);fallback.SetFloat("_Glossiness",.12f);
                            _ownedMaterials.Add(fallback);
                        }
                        material=fallback;
                    }
                    if(original!=null)materials[original]=material;
                    slots[i]=material;
                }
                renderer.sharedMaterials=slots;
            }
        }

        // The bundled rigged Joanna model is deliberately lightweight and neutral.
        // Add a double-breasted trench coat as real 3D geometry around its existing
        // skeleton, with articulated sleeves parented to the forearm bones.
        private static BoneWeight CoatBoneWeight(float y)
        {
            // Blend the coat continuously from pelvis to spine and upper chest.
            if(y<.70f){
                float spine=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.48f,.70f,y));
                return new BoneWeight{boneIndex0=0,weight0=1f-spine,boneIndex1=1,weight1=spine};
            }
            if(y<1.12f){
                float chest=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.70f,1.12f,y));
                return new BoneWeight{boneIndex0=1,weight0=1f-chest,boneIndex1=2,weight1=chest};
            }
            return new BoneWeight{boneIndex0=2,weight0=1f};
        }

        // Real skinned coat body. The earlier prototype was a rigid mesh attached
        // to the character root, which could look detached when the rig turned.
        private void AddDetectiveTrenchCoat(GameObject model)
        {
            Transform hips=FindBone(model.transform,"Hips");
            Transform spine=FindBone(model.transform,"Spine")??hips;
            Transform chest=FindBone(model.transform,"Spine02")??spine;
            if(hips==null||spine==null||chest==null)return;

            var coatMaterial = new Material(Shader.Find("Standard"));
            coatMaterial.name = "Joanna / camel trench fabric";
            _ownedMaterials.Add(coatMaterial);
            coatMaterial.color = new Color(.40f, .245f, .145f, 1f);
            coatMaterial.SetFloat("_Glossiness", .22f);
            coatMaterial.SetFloat("_Metallic", .025f);
            var trench=Resources.Load<Texture2D>("AdventureMaterials/trench");
            coatMaterial.mainTexture = trench != null ? trench : CreateCoatFabricTexture();
            if(trench!=null)coatMaterial.color=new Color(.94f,.91f,.87f);
            var trenchNormal=Resources.Load<Texture2D>("AdventureMaterials/trench-normal");
            if(trenchNormal!=null){
                coatMaterial.EnableKeyword("_NORMALMAP");
                coatMaterial.SetTexture("_BumpMap",trenchNormal);
                coatMaterial.SetTextureScale("_BumpMap",new Vector2(1.8f,2.8f));
                coatMaterial.SetFloat("_BumpScale",.24f);
            }
            coatMaterial.mainTextureScale = new Vector2(1.8f, 2.8f);

            var lapelMaterial = new Material(Shader.Find("Standard"));
            lapelMaterial.name = "Joanna / trench lapel";
            _ownedMaterials.Add(lapelMaterial);
            lapelMaterial.color = new Color(.25f, .145f, .085f, 1f);
            lapelMaterial.SetFloat("_Glossiness", .20f);
            lapelMaterial.mainTexture = coatMaterial.mainTexture;
            if(trench!=null)lapelMaterial.color=new Color(.57f,.54f,.50f);
            lapelMaterial.mainTextureScale = new Vector2(1.4f, 2.2f);

            var liningMaterial = new Material(Shader.Find("Standard"));
            liningMaterial.name = "Joanna / coat lining";
            _ownedMaterials.Add(liningMaterial);
            liningMaterial.color = new Color(.075f, .065f, .055f, 1f);
            liningMaterial.SetFloat("_Glossiness", .12f);

            var brassMaterial = new Material(Shader.Find("Standard"));
            brassMaterial.name = "Joanna / antique brass";
            _ownedMaterials.Add(brassMaterial);
            brassMaterial.color = new Color(.64f, .43f, .18f);
            brassMaterial.SetFloat("_Metallic", .68f);
            brassMaterial.SetFloat("_Glossiness", .55f);

            var coat = new GameObject("Joanna / długi płaszcz detektywa");
            coat.transform.SetParent(model.transform, false);

            // Seven rounded rings create a cleaner shoulder-to-hem silhouette.
            const int segments=32;
            const int rings=7;
            const int stride=segments+1;
            var heights=new[]{.30f,.40f,.61f,.82f,1.04f,1.28f,1.39f};
            var halfWidths=new[]{.252f,.282f,.276f,.254f,.224f,.246f,.238f};
            var halfDepths=new[]{.145f,.163f,.164f,.158f,.146f,.158f,.151f};
            var vertices=new Vector3[rings*stride+2*segments+2];
            var uv=new Vector2[vertices.Length];
            var weights=new BoneWeight[vertices.Length];

            for(int ring=0;ring<rings;ring++){
                for(int segment=0;segment<=segments;segment++){
                    float angle=-Mathf.PI*2f*segment/segments;
                    int index=ring*stride+segment;
                    vertices[index]=new Vector3(
                        Mathf.Sin(angle)*halfWidths[ring],
                        heights[ring],
                        Mathf.Cos(angle)*halfDepths[ring]);
                    uv[index]=new Vector2((float)segment/segments,
                        (heights[ring]-heights[0])/(heights[rings-1]-heights[0]));
                    weights[index]=CoatBoneWeight(heights[ring]);
                }
            }

            // Closed top and hem use separate planar UVs and the same skin weights.
            int bottomRim=rings*stride;
            int topRim=bottomRim+segments;
            int bottomCenter=topRim+segments;
            int topCenter=bottomCenter+1;
            for(int segment=0;segment<segments;segment++){
                float angle=-Mathf.PI*2f*segment/segments;
                vertices[bottomRim+segment]=vertices[segment];
                vertices[topRim+segment]=vertices[(rings-1)*stride+segment];
                var planar=new Vector2(.5f+.5f*Mathf.Cos(angle),.5f+.5f*Mathf.Sin(angle));
                uv[bottomRim+segment]=uv[topRim+segment]=planar;
                weights[bottomRim+segment]=weights[segment];
                weights[topRim+segment]=weights[(rings-1)*stride+segment];
            }
            vertices[bottomCenter]=new Vector3(0,heights[0],0);
            vertices[topCenter]=new Vector3(0,heights[rings-1],0);
            uv[bottomCenter]=uv[topCenter]=new Vector2(.5f,.5f);
            weights[bottomCenter]=CoatBoneWeight(heights[0]);
            weights[topCenter]=CoatBoneWeight(heights[rings-1]);

            var triangles=new int[(rings-1)*segments*6+segments*6];
            int t=0;
            for(int ring=0;ring<rings-1;ring++){
                for(int segment=0;segment<segments;segment++){
                    int a=ring*stride+segment,b=a+1,d=(ring+1)*stride+segment,e=d+1;
                    triangles[t++]=a;triangles[t++]=e;triangles[t++]=d;
                    triangles[t++]=a;triangles[t++]=b;triangles[t++]=e;
                }
            }
            for(int segment=0;segment<segments;segment++){
                int next=(segment+1)%segments;
                triangles[t++]=bottomCenter;triangles[t++]=bottomRim+next;triangles[t++]=bottomRim+segment;
                triangles[t++]=topCenter;triangles[t++]=topRim+segment;triangles[t++]=topRim+next;
            }

            var bodyMesh=new Mesh{name="LOBO / skinned tailored trench body"};
            _ownedMeshes.Add(bodyMesh);
            bodyMesh.vertices=vertices;
            bodyMesh.triangles=triangles;
            bodyMesh.uv=uv;
            bodyMesh.boneWeights=weights;
            bodyMesh.bindposes=new[]{
                hips.worldToLocalMatrix*coat.transform.localToWorldMatrix,
                spine.worldToLocalMatrix*coat.transform.localToWorldMatrix,
                chest.worldToLocalMatrix*coat.transform.localToWorldMatrix
            };
            bodyMesh.RecalculateNormals();
            var normals=bodyMesh.normals;
            for(int ring=0;ring<rings;ring++){
                int a=ring*stride,b=a+segments;
                Vector3 n=(normals[a]+normals[b]).normalized;
                normals[a]=normals[b]=n;
            }
            bodyMesh.normals=normals;
            bodyMesh.RecalculateTangents();
            bodyMesh.RecalculateBounds();

            var body=new GameObject("Płaszcz / korpus skórkowany");
            body.transform.SetParent(coat.transform,false);
            var skin=body.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=bodyMesh;
            skin.sharedMaterial=coatMaterial;
            skin.bones=new[]{hips,spine,chest};
            skin.rootBone=hips;
            skin.localBounds=new Bounds(new Vector3(0,.84f,0),new Vector3(.92f,1.62f,.72f));
            skin.updateWhenOffscreen=false;
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            skin.receiveShadows=true;

            // Double lapels, the dark front opening and a restrained double-breasted line.
            AddCoatTriangle(coat.transform, "Lewy wyłóg", lapelMaterial,
                new Vector3(-.235f, 1.32f, .161f),
                new Vector3(-.105f, .99f, .177f),
                new Vector3(-.035f, 1.27f, .188f));
            AddCoatTriangle(coat.transform, "Prawy wyłóg", lapelMaterial,
                new Vector3(.235f, 1.32f, .161f),
                new Vector3(.035f, 1.27f, .188f),
                new Vector3(.105f, .99f, .177f));
            AddCoatBox(coat.transform, "Podszewka pod wyłogami", liningMaterial,
                new Vector3(0f, 1.12f, .157f), new Vector3(.075f, .31f, .012f));

            AddCoatBox(coat.transform, "Pas płaszcza", lapelMaterial,
                new Vector3(0f, .835f, .171f), new Vector3(.445f, .052f, .028f));
            AddCoatBox(coat.transform, "Klamra pasa", brassMaterial,
                new Vector3(0f, .835f, .193f), new Vector3(.082f, .066f, .018f));
            AddCoatBox(coat.transform, "Kieszeń lewa / klapa", lapelMaterial,
                new Vector3(-.158f, .545f, .169f), new Vector3(.12f,.045f,.018f));
            AddCoatBox(coat.transform, "Kieszeń prawa / klapa", lapelMaterial,
                new Vector3(.158f,.545f,.169f), new Vector3(.12f,.045f,.018f));

            foreach(float y in new[]{1.17f,1.045f,.92f,.68f}){
                AddCoatButton(coat.transform,brassMaterial,new Vector3(-.058f,y,.184f));
                AddCoatButton(coat.transform,brassMaterial,new Vector3(.058f,y,.184f));
            }
            AddCoatBox(coat.transform, "Naramiennik lewy", coatMaterial,
                new Vector3(-.205f,1.325f,.015f),new Vector3(.105f,.025f,.16f));
            AddCoatBox(coat.transform, "Naramiennik prawy", coatMaterial,
                new Vector3(.205f,1.325f,.015f),new Vector3(.105f,.025f,.16f));

            Transform leftArm=FindBone(model.transform,"LeftArm");
            Transform leftForearm=FindBone(model.transform,"LeftForeArm");
            Transform leftHand=FindBone(model.transform,"LeftHand");
            Transform rightArm=FindBone(model.transform,"RightArm");
            Transform rightForearm=FindBone(model.transform,"RightForeArm");
            Transform rightHand=FindBone(model.transform,"RightHand");
            AddCoatSleeve(leftArm,leftForearm,coatMaterial,"Rękaw lewy / górny");
            AddCoatSleeve(leftForearm,leftHand,coatMaterial,"Rękaw lewy / dolny");
            AddCoatSleeve(rightArm,rightForearm,coatMaterial,"Rękaw prawy / górny");
            AddCoatSleeve(rightForearm,rightHand,coatMaterial,"Rękaw prawy / dolny");
        }

        private Texture2D CreateCoatFabricTexture()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            texture.name = "Joanna / woven trench fabric";
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float broad = Mathf.PerlinNoise(x * .045f, y * .045f);
                    float weave = ((x + (y & 1) * 2) % 4 == 0 ? .045f : -.018f);
                    float grain = ((x * 17 + y * 31 + x * y * 7) % 13) / 13f - .5f;
                    float shade = Mathf.Clamp(.88f + broad * .13f + weave + grain * .035f, .72f, 1.08f);
                    pixels[y * size + x] = new Color32(
                        (byte)Mathf.Clamp(102f * shade, 0, 255),
                        (byte)Mathf.Clamp(63f * shade, 0, 255),
                        (byte)Mathf.Clamp(37f * shade, 0, 255),
                        255);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _ownedTextures.Add(texture);
            return texture;
        }

        private Material MakeAccessoryMaterial(string name, Color color, float metallic = 0f, float smoothness = 0.25f)
        {
            var m = new Material(Shader.Find("Standard")) { name = "LOBO / acc / " + name, color = color };
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Glossiness", smoothness);
            _ownedMaterials.Add(m);
            return m;
        }

        private GameObject AccPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            float unit = Mathf.Max(0.001f, parent.lossyScale.x);
            go.transform.localPosition = pos / unit;
            go.transform.localScale = scale / unit;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            return go;
        }

        private void AddJoannaAccessories(GameObject model)
        {
            var scarfMat = MakeAccessoryMaterial("scarf", new Color(0.72f, 0.16f, 0.14f), 0f, 0.12f);
            var hatMat = MakeAccessoryMaterial("beret", new Color(0.18f, 0.13f, 0.10f), 0f, 0.18f);
            var leather = MakeAccessoryMaterial("satchel", new Color(0.32f, 0.18f, 0.09f), 0.05f, 0.32f);
            var brass = MakeAccessoryMaterial("brass", new Color(0.84f, 0.62f, 0.22f), 0.78f, 0.65f);
            var torchMetal = MakeAccessoryMaterial("torch", new Color(0.12f, 0.14f, 0.16f), 0.72f, 0.45f);
            var torchLens = MakeAccessoryMaterial("lens", new Color(1f, 0.90f, 0.64f), 0f, 0.8f);
            torchLens.EnableKeyword("_EMISSION");
            torchLens.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.55f) * 1.4f);

            // Warm crimson detective scarf wrapped around neck/shoulders
            Transform neck = FindBone(model.transform, "Neck") ?? FindBone(model.transform, "Spine02");
            if (neck != null)
            {
                AccPart(neck, "Joanna / szalik obręcz", PrimitiveType.Cylinder, new Vector3(0, 0.01f, 0), new Vector3(0.18f, 0.045f, 0.18f), scarfMat);
                AccPart(neck, "Joanna / szalik koniec L", PrimitiveType.Cube, new Vector3(-0.05f, -0.14f, 0.10f), new Vector3(0.055f, 0.22f, 0.025f), scarfMat, new Vector3(12, 0, 8));
                AccPart(neck, "Joanna / szalik koniec P", PrimitiveType.Cube, new Vector3(0.05f, -0.10f, 0.10f), new Vector3(0.05f, 0.15f, 0.025f), scarfMat, new Vector3(8, 0, -6));
            }
            // Stylish tilted detective beret
            Transform head = FindBone(model.transform, "Head");
            if (head != null)
            {
                AccPart(head, "Joanna / beret detektywki", PrimitiveType.Sphere, new Vector3(0.02f, 0.15f, -0.01f), new Vector3(0.24f, 0.08f, 0.24f), hatMat, new Vector3(6, 0, -14));
                AccPart(head, "Joanna / przypinka beretu", PrimitiveType.Sphere, new Vector3(0.08f, 0.16f, 0.08f), new Vector3(0.032f, 0.032f, 0.02f), brass);
            }
            // Crossbody leather satchel on hip
            Transform hips = FindBone(model.transform, "Hips") ?? FindBone(model.transform, "Spine");
            if (hips != null)
            {
                AccPart(hips, "Joanna / torba detektywki", PrimitiveType.Cube, new Vector3(0.21f, -0.02f, 0.02f), new Vector3(0.11f, 0.21f, 0.24f), leather, new Vector3(0, 0, 6));
                AccPart(hips, "Joanna / klamra torby", PrimitiveType.Cube, new Vector3(0.268f, 0.02f, 0.02f), new Vector3(0.02f, 0.045f, 0.055f), brass);
            }
            // Handheld flashlight prop in right hand
            Transform rHand = FindBone(model.transform, "RightHand");
            if (rHand != null)
            {
                AccPart(rHand, "Joanna / latarka", PrimitiveType.Cylinder, new Vector3(0, 0.05f, 0.04f), new Vector3(0.042f, 0.095f, 0.042f), torchMetal, new Vector3(90, 0, 0));
                AccPart(rHand, "Joanna / soczewka", PrimitiveType.Sphere, new Vector3(0, 0.05f, 0.14f), new Vector3(0.046f, 0.046f, 0.025f), torchLens);
            }
        }

        private void AddResidentAccessories(GameObject model, string resource)
        {
            Transform head = FindBone(model.transform, "Head");
            Transform hand = FindBone(model.transform, "RightHand");
            Transform chest = FindBone(model.transform, "Spine02");
            if (resource.EndsWith("Halina", StringComparison.Ordinal))
            {
                if (head != null)
                {
                    var glasses = MakeAccessoryMaterial("glasses", new Color(0.16f, 0.14f, 0.12f), 0.7f, 0.6f);
                    AccPart(head, "Halina / okulary", PrimitiveType.Cube, new Vector3(0, 0.05f, 0.115f), new Vector3(0.12f, 0.025f, 0.015f), glasses);
                }
                if (hand != null)
                {
                    var basket = MakeAccessoryMaterial("basket", new Color(0.62f, 0.42f, 0.22f), 0f, 0.15f);
                    AccPart(hand, "Halina / koszyk", PrimitiveType.Cube, new Vector3(0, -0.10f, 0.02f), new Vector3(0.18f, 0.16f, 0.24f), basket);
                }
            }
            else if (resource.EndsWith("Dozorca", StringComparison.Ordinal))
            {
                if (chest != null)
                {
                    var vest = MakeAccessoryMaterial("vest", new Color(0.95f, 0.56f, 0.08f), 0.05f, 0.35f);
                    vest.EnableKeyword("_EMISSION");
                    vest.SetColor("_EmissionColor", new Color(0.95f, 0.56f, 0.08f) * 0.25f);
                    AccPart(chest, "Dozorca / pas odblaskowy", PrimitiveType.Cube, new Vector3(0, 0.0f, 0.0f), new Vector3(0.32f, 0.05f, 0.24f), vest);
                }
                if (hand != null)
                {
                    var board = MakeAccessoryMaterial("clipboard", new Color(0.48f, 0.32f, 0.16f));
                    AccPart(hand, "Dozorca / podkładka", PrimitiveType.Cube, new Vector3(0.02f, -0.02f, 0.06f), new Vector3(0.16f, 0.22f, 0.02f), board);
                }
            }
            else if (resource.EndsWith("Sprzedawczyni", StringComparison.Ordinal))
            {
                if (chest != null)
                {
                    var badge = MakeAccessoryMaterial("badge", new Color(0.96f, 0.94f, 0.88f), 0.1f, 0.4f);
                    AccPart(chest, "Sprzedawczyni / identyfikator", PrimitiveType.Cube, new Vector3(-0.08f, 0.05f, 0.125f), new Vector3(0.075f, 0.045f, 0.012f), badge);
                }
            }
            else if (resource.EndsWith("Tesciowa", StringComparison.Ordinal))
            {
                if (chest != null)
                {
                    var pearls = MakeAccessoryMaterial("pearls", new Color(0.95f, 0.93f, 0.88f), 0.3f, 0.8f);
                    AccPart(chest, "Teściowa / naszyjnik", PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0.02f), new Vector3(0.15f, 0.018f, 0.15f), pearls);
                }
            }
        }

        private void AddShoppingBag(){
            // The folded kraft bag stays upright under the moving wrist.
            _bagHandle=new GameObject("Piotr / torba z piekarni").transform;
            _bagHandle.SetParent(transform,false);
            var paper=new Material(Shader.Find("Standard")){color=new Color(.79f,.54f,.30f)};
            paper.SetFloat("_Glossiness",.13f);_ownedMaterials.Add(paper);
            var logo=new Material(paper){color=new Color(.28f,.12f,.064f)};_ownedMaterials.Add(logo);
            var crumb=new Material(paper){color=new Color(.93f,.63f,.25f)};_ownedMaterials.Add(crumb);
            void Part(string name,PrimitiveType type,Vector3 position,Vector3 size,Material mat,float tilt=0){
                var go=GameObject.CreatePrimitive(type);
                go.GetComponent<Collider>().enabled=false;UnityEngine.Object.Destroy(go.GetComponent<Collider>());
                go.name=name;go.transform.SetParent(_bagHandle,false);
                go.transform.localPosition=position;go.transform.localScale=size;
                go.transform.localRotation=Quaternion.Euler(0,0,tilt);
                go.GetComponent<Renderer>().sharedMaterial=mat;
            }
            Part("Papier",PrimitiveType.Cube,new Vector3(0,-.268f,0),new Vector3(.247f,.31f,.164f),paper);
            Part("Zakładka",PrimitiveType.Cube,new Vector3(0,-.125f,0),new Vector3(.254f,.034f,.17f),logo);
            Part("Pieczęć piekarni",PrimitiveType.Cylinder,new Vector3(0,-.26f,.084f),new Vector3(.102f,.002f,.102f),logo);
            _bagHandle.GetChild(2).localRotation=Quaternion.Euler(90,0,0);
            for(int side=-1;side<=1;side+=2){
                Part("Uchwyt",PrimitiveType.Cube,new Vector3(side*.044f,-.057f,0),new Vector3(.014f,.15f,.012f),logo,side*27f);
                Part("Bułka",PrimitiveType.Sphere,new Vector3(side*.069f,-.119f,.023f),new Vector3(.106f,.135f,.108f),crumb,side*18f);
            }
            // Tiny iconic long receipt peeking out of Piotr's bakery bag!
            var receipt=new Material(Shader.Find("Standard")){color=new Color(.96f,.93f,.82f)};
            receipt.EnableKeyword("_EMISSION");receipt.SetColor("_EmissionColor",new Color(.42f,.38f,.28f));
            _ownedMaterials.Add(receipt);
            Part("Paragon",PrimitiveType.Cube,new Vector3(-.05f,-.085f,.068f),new Vector3(.055f,.17f,.006f),receipt,-14f);
        }

        private void AddKluskaCollar(GameObject wrapper, GameObject model)
        {
            Transform neck = FindBone(model.transform, "neck_01") ??
                FindBone(model.transform, "neck1");
            if (neck == null) return;

            var leather = new Material(Shader.Find("Standard"));
            leather.name = "Kluska / red leather collar";
            leather.color = new Color(.31f, .045f, .035f, 1f);
            leather.SetFloat("_Glossiness", .30f);
            // Reuse the project's imported leather texture; torus UVs below
            // follow the collar bend instead of sampling one flat pixel.
            var leatherTexture=Resources.Load<Texture2D>("Art/Office/leather");
            if(leatherTexture!=null){
                leather.mainTexture=leatherTexture;
                leather.mainTextureScale=new Vector2(4f,1f);
                leather.color=new Color(.58f,.19f,.13f,1f);
            }
            _ownedMaterials.Add(leather);

            var brass = new Material(Shader.Find("Standard"));
            brass.name = "Kluska / brass name tag";
            brass.color = new Color(.79f, .57f, .24f, 1f);
            brass.SetFloat("_Metallic", .74f);
            brass.SetFloat("_Glossiness", .62f);
            _ownedMaterials.Add(brass);

            // Thin red ring around the neck. The dog model faces local +Z and the
            // collar is parented to the neck joint, so it follows the head naturally.
            const int majorSegments = 24;
            const int minorSegments = 6;
            float unit = Mathf.Max(.001f, neck.lossyScale.x);
            float majorRadius = .069f / unit;
            float tubeRadius = .006f / unit;
            // Duplicate the seam vertices so the textured ring does not smear.
            var vertices = new Vector3[(majorSegments+1)*(minorSegments+1)];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[majorSegments * minorSegments * 6];
            for (int major = 0; major <= majorSegments; major++)
            {
                float a = Mathf.PI * 2f * major / majorSegments;
                for (int minor = 0; minor <= minorSegments; minor++)
                {
                    float b = Mathf.PI * 2f * minor / minorSegments;
                    float radius = majorRadius + tubeRadius * Mathf.Cos(b);
                    int index = major * (minorSegments+1) + minor;
                    vertices[index] = new Vector3(radius * Mathf.Cos(a), radius * Mathf.Sin(a),
                        tubeRadius * Mathf.Sin(b));
                    uvs[index]=new Vector2((float)major/majorSegments,(float)minor/minorSegments);
                }
            }
            int triangle = 0;
            for (int major = 0; major < majorSegments; major++)
            {
                int nextMajor = major + 1;
                for (int minor = 0; minor < minorSegments; minor++)
                {
                    int nextMinor = minor + 1;
                    int a = major * (minorSegments+1) + minor;
                    int b = nextMajor * (minorSegments+1) + minor;
                    int d = major * (minorSegments+1) + nextMinor;
                    int e = nextMajor * (minorSegments+1) + nextMinor;
                    triangles[triangle++] = a; triangles[triangle++] = b; triangles[triangle++] = e;
                    triangles[triangle++] = a; triangles[triangle++] = e; triangles[triangle++] = d;
                }
            }
            var mesh = new Mesh { name = "LOBO / Kluska collar ring" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _ownedMeshes.Add(mesh);
            var ring = new GameObject("Kluska / czerwona obroża");
            ring.transform.SetParent(neck, false);
            ring.transform.localPosition = new Vector3(0f, -.006f / unit, .008f / unit);
            ring.AddComponent<MeshFilter>().sharedMesh = mesh;
            ring.AddComponent<MeshRenderer>().sharedMaterial = leather;

            var tag = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _dogTag=tag.transform;
            tag.name = "Kluska / mosiężny medalik";
            tag.transform.SetParent(neck, false);
            tag.transform.localPosition = new Vector3(0f, -.061f / unit, .068f / unit);
            tag.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            tag.transform.localScale = new Vector3(.032f / unit, .006f / unit, .032f / unit);
            tag.GetComponent<Renderer>().sharedMaterial = brass;
            var collider = tag.GetComponent<Collider>();
            if (collider != null) collider.enabled = false;
        }

        private static Transform FindBone(Transform root, string name)
        {
            foreach (var bone in root.GetComponentsInChildren<Transform>(true))
                if (string.Equals(bone.name, name, StringComparison.OrdinalIgnoreCase))
                    return bone;
            return null;
        }

        private static void AddCoatSleeve(Transform bone, Transform end, Material material, string label)
        {
            if (bone == null || end == null) return;
            Vector3 direction = bone.InverseTransformPoint(end.position);
            float length = direction.magnitude;
            if (length < .035f) return;

            var sleeve = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            sleeve.name = label;
            sleeve.transform.SetParent(bone, false);
            sleeve.transform.localPosition = direction * .5f;
            sleeve.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            float unitScale = Mathf.Max(.001f, bone.lossyScale.x);
            float worldLength = length * unitScale;
            float worldDiameter = Mathf.Clamp(worldLength * .39f, .045f, .095f);
            float diameter = worldDiameter / unitScale;
            sleeve.transform.localScale = new Vector3(diameter,
                Mathf.Max(.012f, length * .5f), diameter);
            sleeve.GetComponent<Renderer>().sharedMaterial = material;
            // Purely visual cloth geometry must never enter movement or interaction raycasts.
            var collider = sleeve.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.Destroy(collider);
        }

        private void AddCoatTriangle(Transform parent, string name, Material material,
            Vector3 a, Vector3 b, Vector3 c)
        {
            var mesh = new Mesh { name = "LOBO / " + name };
            _ownedMeshes.Add(mesh);
            mesh.vertices = new[] { a, b, c };
            mesh.uv = new[] { new Vector2(0,1),new Vector2(.5f,0),new Vector2(1,1) };
            mesh.triangles = Vector3.Cross(b-a,c-a).z >= 0f ? new[] { 0, 1, 2 } : new[] { 0, 2, 1 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void AddCoatBox(Transform parent, string name, Material material,
            Vector3 position, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            var collider = go.GetComponent<Collider>();
            if (collider != null) collider.enabled = false;
        }

        private static void AddCoatButton(Transform parent, Material material, Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Guzik płaszcza";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(.018f, .018f, .008f);
            go.GetComponent<Renderer>().sharedMaterial = material;
            var collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.Destroy(collider);
        }

        private AnimationClip Find(string id)
        {
            if(_clipCache.TryGetValue(id,out var cached))return cached;
            if(_clips==null)return null;
            foreach(var clip in _clips)
            {
                string n=clip.name.ToLowerInvariant();
                if(n==id || n.EndsWith("|"+id) || n.StartsWith(id+"_") || n.EndsWith("_"+id))return _clipCache[id]=clip;
            }
            return _clipCache[id]=null;
        }
        public void Locomotion(string id)
        {
            if(Time.unscaledTime<_oneShotUntil)return;
            Play(id,true);
        }
        public void OneShot(string id,float seconds)
        {
            _oneShotUntil=Time.unscaledTime+seconds;
            if(id=="wave" && Find(id)==null){_gestureStart=Time.unscaledTime;return;}
            if(id=="punch" && Find(id)==null)
            {
                _swingStart=Time.unscaledTime;
                _armOverride=true;
                return;
            }
            Play(id,false);
        }
        private void Play(string id,bool loop)
        {
            var clip=Find(id);
            if(clip==null)
            {
                // In the supplied realistic human model idle is a relaxed walk
                // frame held still, rather than a looping walk while stationary.
                if(id=="idle" && Find("walk") is AnimationClip walk)
                {
                    _idlePose=true;
                    if(_current==walk && !_loop)return;
                    Select(walk,false);
                    if(_graph.IsValid())_play.SetSpeed(0);
                    else if(_legacy!=null&&_legacy[walk.name]!=null){
                        _legacy[walk.name].time=0;_legacy[walk.name].speed=0;_legacy.Sample();
                    }
                }
                return;
            }
            _idlePose=false;
            if(clip==_current && loop && _loop)return;
            Select(clip,loop);
        }
        private void ClearOutgoing()
        {
            if(!_graph.IsValid() || !_mixer.IsValid() || !_outgoing.IsValid())return;
            int slot=1-_activeSlot;
            _mixer.DisconnectInput(slot);
            _mixer.SetInputWeight(slot,0f);
            _graph.DestroyPlayable(_outgoing);
            _outgoing=default;_outgoingContactClip=null;_outgoingContactCurve=null;
        }
        private void Select(AnimationClip clip,bool loop)
        {
            // Walk-to-run transitions keep their gait phase; the next clip does
            // not restart from frame zero and plant the same foot twice.
            float phase=0f;
            bool keepPhase=loop&&_loop&&_current!=null&&_current.length>.01f&&_play.IsValid()&&
                (_current==Find("walk")||_current==Find("run"))&&(clip==Find("walk")||clip==Find("run"));
            if(keepPhase)phase=(float)(_play.GetTime()%_current.length)/_current.length;
            var priorClip=_current;var priorCurve=_contactCurve;bool priorLoop=_loop;
            _current=clip;_loop=loop;
            _contactCurve=LoboAdventureFooting.Profile(_footingAsset,clip.name);
            if(clip.legacy)
            {
                if(_graph.IsValid())_graph.Destroy();
                _play=default;_outgoing=default;_mixer=default;
                if(_legacy!=null){
                    _legacy.wrapMode=loop?WrapMode.Loop:WrapMode.Once;
                    if(_legacy[clip.name]!=null){_legacy[clip.name].speed=1;_legacy[clip.name].time=0;}
                    _legacy.Play(clip.name);
                }
                return;
            }
            if(!_graph.IsValid())
            {
                if(_legacy!=null)_legacy.Stop();
                _graph=PlayableGraph.Create("LOBO adventure movement");
                _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                var output=AnimationPlayableOutput.Create(_graph,"Character",_animator);
                _mixer=AnimationMixerPlayable.Create(_graph,2);
                output.SetSourcePlayable(_mixer);
                _activeSlot=0;
                _play=AnimationClipPlayable.Create(_graph,clip);
                _play.SetApplyFootIK(false);
                _graph.Connect(_play,0,_mixer,_activeSlot);
                _mixer.SetInputWeight(_activeSlot,1f);
                _graph.Play();
                return;
            }
            ClearOutgoing();
            _outgoing=_play;_outgoingContactClip=priorClip;_outgoingContactCurve=priorCurve;_outgoingContactLoop=priorLoop;
            _mixer.SetInputWeight(_activeSlot,1f);
            _activeSlot=1-_activeSlot;
            _play=AnimationClipPlayable.Create(_graph,clip);
            _play.SetApplyFootIK(false);
            if(keepPhase)_play.SetTime(phase*clip.length);
            _graph.Connect(_play,0,_mixer,_activeSlot);
            _mixer.SetInputWeight(_activeSlot,0f);
            _blendStart=Time.unscaledTime;
        }
        private void LateUpdate()
        {
            if(_loop && _graph.IsValid() && _current!=null && _current.length>.01f && _play.GetTime()>=_current.length)
                _play.SetTime(_play.GetTime()%_current.length);
            if(_graph.IsValid() && _mixer.IsValid() && _outgoing.IsValid()){
                float alpha=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((Time.unscaledTime-_blendStart)/BlendSeconds));
                _mixer.SetInputWeight(_activeSlot,alpha);
                _mixer.SetInputWeight(1-_activeSlot,1f-alpha);
                if(alpha>=1f)ClearOutgoing();
            }
            ApplyFooting();
            if(_bagHandle!=null&&_grip!=null){
                _bagHandle.position=_grip.position+transform.right*(-.085f)+transform.forward*.055f;
                _bagHandle.rotation=transform.rotation*Quaternion.Euler(3*Mathf.Sin(Time.time*1.6f),0,-5);
            }
            if(_dogTag!=null){
                float swingAngle=Mathf.Sin(Time.time*(5+_stride))*Mathf.Min(28,4+_stride*7);
                _dogTag.localRotation=Quaternion.Euler(90+swingAngle,0,0);
            }
            if(_dogHead!=null&&(Time.unscaledTime<_talkUntil||_sniffWeight>0||_restWeight>0)){
                float phase=Time.unscaledTime;
                _beforeNod=_dogHead.localRotation;_nodding=true;
                _dogHead.localRotation=_beforeNod*(phase<_talkUntil
                    ?Quaternion.Euler(4*Mathf.Sin(phase*7),0,8*Mathf.Sin(phase*2.7f))
                    :Quaternion.Euler(_sniffWeight*(21+4*Mathf.Sin(phase*12))+_restWeight*(8+2*Mathf.Sin(phase*2)),
                        _sniffWeight*13*Mathf.Sin(phase*4),_restWeight*7));
            }
            if(_idlePose && _head!=null && _chest!=null){
                float phase=Time.unscaledTime+_phase;
                float breath=Mathf.Sin(phase*1.72f);
                float reply=Mathf.Clamp01((Time.unscaledTime-_gestureStart)/1.1f);
                float nod=Mathf.Sin(reply*Mathf.PI)*Mathf.Sin(reply*Mathf.PI*3f);
                float speak=Time.unscaledTime<_talkUntil?1:0;
                _head.localRotation=_headRest*Quaternion.Euler(1.25f*breath+8*nod+2.7f*speak*Mathf.Sin(phase*6),4.2f*Mathf.Sin(phase*.75f),speak*3.5f);
                _chest.localRotation=_chestRest*Quaternion.Euler(.85f*breath+2*nod,0,0);
            }
            if(!_idlePose&&_chest!=null&&_stride>.25f&&Time.unscaledTime>=_oneShotUntil){
                _beforeLean=_chest.localRotation;_leanApplied=true;
                _chest.localRotation=_beforeLean*Quaternion.Euler(_leanPitch,0,0);
            }
            if(!_armOverride)return;
            float t=(Time.unscaledTime-_swingStart)/.4f;
            if(t>=1){_armOverride=false;return;}
            float swing=Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI);
            if(_rightArm!=null)_rightArm.localRotation=_armBase*Quaternion.Euler(-65*swing,0,-30*swing);
            if(_rightFore!=null)_rightFore.localRotation=_foreBase*Quaternion.Euler(-65*swing,0,0);
        }
        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
            foreach (var material in _ownedMaterials)
                if (material != null) UnityEngine.Object.Destroy(material);
            foreach (var mesh in _ownedMeshes)
                if (mesh != null) UnityEngine.Object.Destroy(mesh);
            foreach (var texture in _ownedTextures)
                if (texture != null) UnityEngine.Object.Destroy(texture);
            _ownedMaterials.Clear();
            _ownedMeshes.Clear();
            _ownedTextures.Clear();
        }
    }
}
