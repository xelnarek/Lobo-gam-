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
        private float _eyeDrift,_lastYaw,_turnWeight,_speechWeight,_gaze,_nextLook;
        private bool _hasYaw,_lookApplied;
        private Quaternion _beforeLook;
        // glTFast 6.20 imports a full morph as frame weight 1, not 100.
        // Use the actual imported frame weight, so this also supports rigs using 100.
        private sealed class PortraitBinding
        {
            public SkinnedMeshRenderer renderer;
            public int blink,speech;
            public float blinkFull,speechFull;
        }
        private readonly List<PortraitBinding> _portraits=new List<PortraitBinding>();
        private float _nextBlink,_filmYaw,_filmPitch;
        public void Acknowledge()=>_gestureStart=Time.unscaledTime;

        private static float FullMorphWeight(Mesh mesh,int index)
        {
            int frames=mesh.GetBlendShapeFrameCount(index);
            if(frames<=0)return 0;
            float w=mesh.GetBlendShapeFrameWeight(index,frames-1);
            return float.IsNaN(w)||float.IsInfinity(w)||w<=0?0:w;
        }

        private void AttachPortrait(Transform face)
        {
            var detail=Instantiate(face,_head,false);
            foreach(var renderer in detail.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                var mesh=renderer.sharedMesh;
                if(mesh==null||mesh.blendShapeCount!=2){renderer.enabled=false;continue;}
                int blink=mesh.GetBlendShapeIndex("Blink"),speech=mesh.GetBlendShapeIndex("Speech");
                // Portraits.glb exports these in fixed Blink, Speech order.
                if(blink<0)blink=speech==0?1:0;
                if(speech<0)speech=1-blink;
                float blinkFull=FullMorphWeight(mesh,blink),speechFull=FullMorphWeight(mesh,speech);
                if(blink==speech||blinkFull<=0||speechFull<=0){renderer.enabled=false;continue;}
                renderer.SetBlendShapeWeight(blink,0);renderer.SetBlendShapeWeight(speech,0);
                _portraits.Add(new PortraitBinding{renderer=renderer,blink=blink,speech=speech,blinkFull=blinkFull,speechFull=speechFull});
            }
            if(_portraits.Count==0){Destroy(detail.gameObject);return;}
            _nextBlink=Time.unscaledTime+2.6f+Mathf.Sin(_phase);
        }

        private void AnimatePortrait(float now)
        {
            if(_portraits.Count==0)return;
            float t=now-_nextBlink;
            float blink=t<0?0:Mathf.SmoothStep(0,1,Mathf.Clamp01(t<.065f?t/.065f:1-(t-.065f)/.115f));
            if(t>=.18f)_nextBlink=now+3.9f+1.4f*Mathf.Sin(now+_phase);
            float phase=now*23+_phase;
            float syllable=Mathf.Clamp01(.38f+.37f*Mathf.Sin(phase)+.24f*Mathf.Sin(phase*.42f));
            // Subtle lip displacement remains within the authored morph; never extrapolate.
            float speech=Mathf.Clamp01(.72f*_speechWeight*syllable);
            foreach(var binding in _portraits){
                if(binding.renderer==null||!binding.renderer.isVisible)continue;
                binding.renderer.SetBlendShapeWeight(binding.blink,binding.blinkFull*blink);
                binding.renderer.SetBlendShapeWeight(binding.speech,binding.speechFull*speech);
            }
        }

        private Transform _filmLookTarget;
        private Vector3 _filmLookPoint,_filmLookOffset;
        private float _filmLookTargetWeight,_filmLookWeight;
        private bool _filmLookPointValid;
        private Quaternion _beforeLean;
        private bool _leanApplied;
        private Quaternion _beforeNod;
        private bool _nodding;
        private float _sniffWeight,_restWeight;
        private Transform _footingModel;
        private Renderer _footingRenderer;
        public bool OffscreenResident => !_alwaysFooting && _footingRenderer!=null && !_footingRenderer.isVisible;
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
            RestoreShowingArm();
            RestoreBodyClearance();
            if(_lookApplied&&_head!=null)_head.localRotation=_beforeLook;
            _lookApplied=false;
            if(_leanApplied&&_chest!=null)_chest.localRotation=_beforeLean;
            _leanApplied=false;
            if(_nodding&&_dogHead!=null)_dogHead.localRotation=_beforeNod;
            _nodding=false;
        }
        public void SpeakFor(float seconds)=>_talkUntil=Time.unscaledTime+seconds;

        // Film doubles keep their body animation; only the head receives a small,
        // eased gaze correction so dialogue feels directed rather than mannequin-still.
        public void FilmLookAt(Transform target,float weight=.56f,Vector3? offset=null)
        {
            // Explicit world offsets from authored shots win; otherwise use the actual partner head.
            var partner=!offset.HasValue&&target!=null?target.GetComponentInChildren<AdventureModelMotion>():null;
            _filmLookTarget=partner==null?target:partner._head!=null?partner._head:
                partner._dogHead!=null?partner._dogHead:target;
            _filmLookOffset=offset??Vector3.zero;
            _filmLookPointValid=false;
            _filmLookTargetWeight=target!=null?Mathf.Clamp01(weight):0f;
        }
        public void FilmLookAt(Vector3 worldPoint,float weight=.56f)
        {
            _filmLookTarget=null;
            _filmLookPoint=worldPoint;
            _filmLookPointValid=true;
            _filmLookTargetWeight=Mathf.Clamp01(weight);
        }
        public void FilmLookRelease()
        {
            _filmLookTarget=null;
            _filmLookPointValid=false;
            _filmLookTargetWeight=0f;
        }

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
            Play(gait,true);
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
        private Transform _clearanceLeftUpper,_clearanceLeftLower,_clearanceRightUpper,_clearanceRightLower;
        private Quaternion _clearanceLeftBefore,_clearanceRightBefore;
        private bool _clearanceLeftApplied,_clearanceRightApplied;
        private void RestoreBodyClearance(){
            if(_clearanceLeftApplied&&_clearanceLeftUpper!=null)_clearanceLeftUpper.localRotation=_clearanceLeftBefore;
            if(_clearanceRightApplied&&_clearanceRightUpper!=null)_clearanceRightUpper.localRotation=_clearanceRightBefore;
            _clearanceLeftApplied=_clearanceRightApplied=false;
        }
        private bool ClearLowArm(Transform upper,Transform lower,out Quaternion before){
            before=Quaternion.identity;
            if(upper==null||lower==null)return false;
            var direction=(lower.position-upper.position).normalized;
            float side=Mathf.Sign(Vector3.Dot(upper.position-transform.position,transform.right));
            float down=Mathf.Clamp01((-Vector3.Dot(direction,Vector3.up)-.45f)/.45f);
            float outward=Vector3.Dot(direction,transform.right)*side;
            float angle=10f*down*Mathf.Clamp01((.74f-outward)/.44f);
            if(angle<.01f)return false;
            before=upper.localRotation;
            upper.rotation=Quaternion.AngleAxis(side*angle,transform.forward)*upper.rotation;
            return true;
        }
        private void ApplyBodyClearance(){
            // Avoid altering authored hand contact, shown objects, or action override.
            if((_clearanceLeftUpper==null&&_clearanceRightUpper==null)||_shownProp!=null||_reachTarget!=null||_armOverride)return;
            _clearanceLeftApplied=ClearLowArm(_clearanceLeftUpper,_clearanceLeftLower,out _clearanceLeftBefore);
            _clearanceRightApplied=ClearLowArm(_clearanceRightUpper,_clearanceRightLower,out _clearanceRightBefore);
        }
        private Quaternion _armBase,_foreBase;
        private float _swingStart=-100f;
        private bool _armOverride;
        private readonly List<Material> _ownedMaterials = new List<Material>();
        private readonly List<Mesh> _ownedMeshes = new List<Mesh>();

        public static AdventureModelMotion Attach(GameObject wrapper,string resource,float targetHeight=0,bool terrainContact=false,bool civilianVariant=false)
        {
            var motion=wrapper.AddComponent<AdventureModelMotion>();
            motion._phase=(unchecked(_nextPhase++)&255)*2.399963f;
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
                if(resource=="AdventureCC0/Bombel"){
                    if(bone.name=="UpperArm.L")motion._clearanceLeftUpper=bone;
                    if(bone.name=="LowerArm.L")motion._clearanceLeftLower=bone;
                    if(bone.name=="UpperArm.R")motion._clearanceRightUpper=bone;
                    if(bone.name=="LowerArm.R")motion._clearanceRightLower=bone;
                }
            }
            if(motion._head!=null){
                motion._headRest=motion._head.localRotation;
                var face=FilmPart("Portraits",resource.Substring(resource.LastIndexOf('/')+1));
                if(face!=null&&!civilianVariant)motion.AttachPortrait(face);
            }
            if(motion._chest!=null)motion._chestRest=motion._chest.localRotation;
            if(motion._rightArm!=null)motion._armBase=motion._rightArm.localRotation;
            if(motion._rightFore!=null)motion._foreBase=motion._rightFore.localRotation;
            motion.Locomotion("idle");
            if (resource == "AdventureCC0/Joanna") {
                motion.ApplyHeroTexture(model,"AdventureMaterials/Joanna-albedo");
                // The fitted coat is part of Joanna's original skinned GLB: open tails,
                // fitted shoulders/sleeves, lapels and belt. No separate runtime shell.
                motion.AddJoannaAccessories(model);
            } else if (resource == "AdventureCC0/Kluska") {
                motion.ApplyHeroTexture(model,"AdventureMaterials/Kluska-albedo");
                motion.AddKluskaCollar(wrapper, model);
                motion.WearDetail(motion._dogHead,"KluskaEyes");
            } else if (resource=="AdventureCC0/Halina"||resource=="AdventureCC0/Tesciowa"||
                       resource=="AdventureCC0/Dozorca"||resource=="AdventureCC0/Sprzedawczyni"||resource=="AdventureCC0/Piotr") {
                motion.ApplyHeroTexture(model,"AdventureMaterials/"+resource.Substring("AdventureCC0/".Length)+"-albedo");
                motion.AddResidentAccessories(model, resource);
                if(!civilianVariant&&resource=="AdventureCC0/Piotr")motion.WearDetail(motion._chest,"PiotrChain");
            }
            if(resource=="AdventureCC0/Rafal")motion.ApplyRafalInk(model);
            if(motion._grip!=null&&!civilianVariant)motion.AddShoppingBag();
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
            if(OffscreenResident)return;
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
        // The GLB contains the actual tattoo atlas, but the WebGL imported
        // material renders its arm slot white. Bind the byte-identical atlas
        // explicitly on the Standard shader, leaving all other material slots intact.
        private void ApplyRafalInk(GameObject model)
        {
            var texture=Resources.Load<Texture2D>("AdventureMaterials/Rafal-ink");
            var shader=Shader.Find("Standard");
            if(texture==null||shader==null)return;
            texture.filterMode=FilterMode.Trilinear;texture.anisoLevel=4;
            Material ink=null;
            foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                var slots=renderer.sharedMaterials;bool changed=false;
                for(int i=0;i<slots.Length;i++){
                    if(slots[i]==null||!slots[i].name.StartsWith("Rafal_Ink",StringComparison.OrdinalIgnoreCase))continue;
                    if(ink==null){
                        ink=new Material(shader){name="LOBO / Rafał / skóra i tatuaże",color=Color.white,mainTexture=texture};
                        ink.SetFloat("_Metallic",0f);ink.SetFloat("_Glossiness",.13f);
                        _ownedMaterials.Add(ink);
                    }
                    slots[i]=ink;changed=true;
                }
                if(changed)renderer.sharedMaterials=slots;
            }
        }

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
                if(_portraits.Exists(binding=>binding.renderer==renderer))continue;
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

        private void WearDetail(Transform joint,string part){
            if(joint==null)return;
            Transform detail=FilmPart("CastDetails",part);
            if(detail!=null)Instantiate(detail,joint,false);
        }

        private void AddJoannaAccessories(GameObject model)
        {
            WearDetail(_chest,"AsiaCowl");
            var leather = MakeAccessoryMaterial("satchel", new Color(0.32f, 0.18f, 0.09f), 0.05f, 0.32f);
            var brass = MakeAccessoryMaterial("brass", new Color(0.84f, 0.62f, 0.22f), 0.78f, 0.65f);
            var torchMetal = MakeAccessoryMaterial("torch", new Color(0.12f, 0.14f, 0.16f), 0.72f, 0.45f);
            var torchLens = MakeAccessoryMaterial("lens", new Color(1f, 0.90f, 0.64f), 0f, 0.8f);
            torchLens.EnableKeyword("_EMISSION");
            torchLens.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.55f) * 1.4f);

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

        public void DressResident(string id)
        {
            if(_head==null)return;
            // Parts follow the existing head joint. Dimensions are in metres.
            if(id=="estate-park-mirek"||id=="estate-park-ada"){
                var band=MakeAccessoryMaterial("słuchawki",new Color(.045f,.058f,.082f));
                var trim=MakeAccessoryMaterial("muszle",id=="estate-park-ada"?new Color(.83f,.34f,.18f):new Color(.09f,.48f,.5f));
                for(int side=-1;side<=1;side+=2){
                    AccPart(_head,"Słuchawki / ramię",PrimitiveType.Capsule,new Vector3(side*.096f,.106f,0),new Vector3(.016f,.062f,.027f),band,new Vector3(0,0,side*10));
                    AccPart(_head,"Słuchawki / poduszka",PrimitiveType.Sphere,new Vector3(side*.103f,.055f,0),new Vector3(.054f,.09f,.077f),band);
                    AccPart(_head,"Słuchawki / emalia",PrimitiveType.Sphere,new Vector3(side*.126f,.055f,0),new Vector3(.018f,.062f,.054f),trim);
                }
                AccPart(_head,"Słuchawki / pałąk",PrimitiveType.Sphere,new Vector3(0,.162f,0),new Vector3(.189f,.028f,.034f),band);
                return;
            }
            Color cloth;
            switch(id){
                case "estate-courier":cloth=new Color(.12f,.29f,.58f);break;
                case "estate-park-waldek":cloth=new Color(.5f,.14f,.09f);break;
                case "estate-marek15":cloth=new Color(.24f,.27f,.15f);break;
                case "estate-zdzislaw":cloth=new Color(.34f,.22f,.13f);break;
                case "estate-park-leon":cloth=new Color(.16f,.12f,.19f);break;
                default:return;
            }
            var crown=MakeAccessoryMaterial("wełna",cloth);
            var brim=MakeAccessoryMaterial("lamówka",Color.Lerp(cloth,Color.black,.35f));
            bool flat=id=="estate-zdzislaw"||id=="estate-park-leon";
            AccPart(_head,"Czapka / otok",PrimitiveType.Cylinder,new Vector3(0,.109f,0),new Vector3(.217f,.014f,.222f),brim);
            AccPart(_head,"Czapka / korona",PrimitiveType.Sphere,new Vector3(flat?.014f:0,.14f,0),
                flat?new Vector3(.248f,.077f,.237f):new Vector3(.222f,.135f,.23f),crown,new Vector3(0,0,flat?-9:0));
            if(id=="estate-courier"||flat)
                AccPart(_head,"Czapka / daszek",PrimitiveType.Sphere,new Vector3(0,.108f,.094f),new Vector3(.18f,.015f,flat?.105f:.173f),brim,new Vector3(6,0,0));
            if(id=="estate-marek15")
                AccPart(_head,"Czapka / pompon",PrimitiveType.Sphere,new Vector3(0,.215f,0),Vector3.one*.047f,brim);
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

        internal static Transform FilmPart(string asset,string part)
        {
            var prefab=Resources.Load<GameObject>("AdventureCC0/"+asset);
            return prefab==null?null:FindBone(prefab.transform,part);
        }

        private static Transform FindBone(Transform root, string name)
        {
            foreach (var bone in root.GetComponentsInChildren<Transform>(true))
                if (string.Equals(bone.name, name, StringComparison.OrdinalIgnoreCase))
                    return bone;
            return null;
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
            if(id=="idle"){_stride=_leanPitch=0;_gaitState="idle";}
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
        // A separate target avoids parenting an IK objective to the moving hand.
        private Transform _shownProp;
        private float _showStart,_showLength;
        private bool _phonePose;
        private Quaternion _beforeUpper,_beforeLower;
        private bool _showApplied;

        public void PresentToNeighbour(Transform prop,float seconds,bool phone)
        {
            if(prop==null||_reachTarget!=null)return;
            _reachUpper=_rightArm!=null?_rightArm:FindBone(transform,"UpperArm.R");
            _reachLower=_rightFore!=null?_rightFore:FindBone(transform,"LowerArm.R");
            _reachHand=FindBone(transform,"RightHand")??FindBone(transform,"Wrist.R")??FindBone(transform,"MiddleHand.R");
            if(_reachUpper==null||_reachLower==null||_reachHand==null)return;
            _shownProp=prop;_phonePose=phone;
            _showStart=Time.unscaledTime;_showLength=Mathf.Max(1,seconds);
            prop.gameObject.SetActive(true);
        }

        public void FinishExchange()
        {
            if(_shownProp!=null)_shownProp.gameObject.SetActive(false);
            _shownProp=null;_talkUntil=0;
            FilmLookRelease();
        }

        private void RestoreShowingArm()
        {
            if(!_showApplied)return;
            if(_reachUpper!=null)_reachUpper.localRotation=_beforeUpper;
            if(_reachLower!=null)_reachLower.localRotation=_beforeLower;
            _showApplied=false;
        }

        private Transform _petPartner;
        private float _petEnd;
        public void StopPetting()=>_petPartner=null;
        public void PetCompanion(Transform partner,float until){
            if(_reachTarget!=null||_shownProp!=null||_chest==null)return;
            _reachUpper=_rightArm;_reachLower=_rightFore;_reachHand=FindBone(transform,"RightHand");
            if(_reachUpper==null||_reachLower==null||_reachHand==null)return;
            _petPartner=partner;_petEnd=until;
        }
        private void StrokeCompanion(){
            float remaining=_petEnd-Time.unscaledTime;
            if(remaining<=0){StopPetting();return;}
            float weight=Mathf.SmoothStep(0,1,Mathf.Min(1.35f-remaining,remaining)/.38f);
            if(!_leanApplied){_beforeLean=_chest.localRotation;_leanApplied=true;}
            _chest.rotation=Quaternion.AngleAxis(weight*38,transform.right)*_chest.rotation;
            var target=_petPartner.position+Vector3.up*.47f+_petPartner.forward*(.29f+.085f*Mathf.Sin(remaining*12));
            _beforeUpper=_reachUpper.localRotation;_beforeLower=_reachLower.localRotation;_showApplied=true;
            SolveArm(target,weight);
        }

        private void ShowNeighbourProp()
        {
            float t=Time.unscaledTime-_showStart;
            if(t>=_showLength){_shownProp.gameObject.SetActive(false);_shownProp=null;return;}
            float amount=Mathf.SmoothStep(0,1,Mathf.Min(t,_showLength-t)/.52f);
            float turn=Mathf.SmoothStep(0,1,(t-.72f)/.65f);
            var point=_reachUpper.position+transform.forward*(_phonePose?.30f:.43f)
                +transform.right*Mathf.Lerp(-.09f,.04f,turn)
                +Vector3.up*((_phonePose?-.075f:-.23f)+.024f*Mathf.Sin(4*t));
            _beforeUpper=_reachUpper.localRotation;_beforeLower=_reachLower.localRotation;_showApplied=true;
            SolveArm(point,amount);
            _shownProp.SetPositionAndRotation(_reachHand.position+transform.forward*.048f+Vector3.up*.053f,
                transform.rotation*Quaternion.Euler(_phonePose?16:6,Mathf.Lerp(-145,-15,turn),6*Mathf.Sin(3*t)));
        }

        // Only used on isolated film doubles. The animator continues to drive the torso.
        private Transform _reachUpper,_reachLower,_reachHand,_reachTarget;
        private float _reachWeight;private bool _reachReleasing;
        private Vector3 _graspOffset;
        public void FilmGrip(Transform prop, Vector3 offset, bool mechanic)
        {
            RestoreShowingArm();
            if(_bagHandle!=null)_bagHandle.gameObject.SetActive(false);
            _reachTarget=prop;_graspOffset=offset;_reachReleasing=false;
            _reachUpper=FindBone(transform,mechanic?"UpperArm.R":"RightArm");
            _reachLower=FindBone(transform,mechanic?"LowerArm.R":"RightForeArm");
            _reachHand=FindBone(transform,mechanic?"MiddleHand.R":"RightHand");
        }

        public void FilmRelease()=>_reachReleasing=true;
        private void ReachForProp()
        {
            if(_reachTarget==null||_reachUpper==null||_reachLower==null||_reachHand==null)return;
            if(!_reachTarget.gameObject.activeInHierarchy){_reachWeight=0f;return;}
            _reachWeight=Mathf.MoveTowards(_reachWeight,_reachReleasing?0f:1f,Mathf.Min(.08f,Time.unscaledDeltaTime)*5f);
            if(_reachReleasing&&_reachWeight<=.001f){_reachTarget=null;return;}
            SolveArm(_reachTarget.TransformPoint(_graspOffset),_reachWeight);
        }

        private void SolveArm(Vector3 point,float weight)
        {
            var shoulder=_reachUpper.position;
            var delta=point-shoulder;
            float a=Vector3.Distance(shoulder,_reachLower.position),b=Vector3.Distance(_reachLower.position,_reachHand.position);
            if(a<.01f||b<.01f||delta.sqrMagnitude<.0001f)return;
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
            var axis=delta.normalized;
            float along=(d*d+a*a-b*b)/(2*d);
            var pole=Vector3.ProjectOnPlane(transform.right*.64f-Vector3.up,axis).normalized;
            var elbow=axis*along+pole*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            var upper=_reachUpper.rotation;
            _reachUpper.rotation=Quaternion.Slerp(upper,Quaternion.FromToRotation(_reachLower.position-shoulder,elbow)*upper,weight);
            var lower=_reachLower.rotation;var targetHand=shoulder+axis*d;
            _reachLower.rotation=Quaternion.Slerp(lower,Quaternion.FromToRotation(_reachHand.position-_reachLower.position,targetHand-_reachLower.position)*lower,weight);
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
            if(OffscreenResident && _reachTarget==null && _bagHandle==null && !_armOverride && _filmLookWeight<=.002f){
                _hasYaw=false;_turnWeight=0f;
                return;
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
            // Ease into a corner, then recover. Work in world axes because the rigs
            // have different local bone orientations. Restore offsets in Update.
            if(_head!=null){
                float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
                float yaw=transform.eulerAngles.y;
                float change=_hasYaw?Mathf.DeltaAngle(_lastYaw,yaw):0;
                _lastYaw=yaw;_hasYaw=true;
                float target=Mathf.Abs(change)>40?0:Mathf.Clamp(change/(Mathf.Max(.001f,dt)*180),-1,1);
                _turnWeight=Mathf.Lerp(_turnWeight,target,1-Mathf.Exp(-8*dt));
                float now=Time.unscaledTime;
                _speechWeight=Mathf.MoveTowards(_speechWeight,now<_talkUntil?1:0,dt*6);
                AnimatePortrait(now);
                if(now>=_nextLook){
                    _nextLook=now+2.6f+1.25f*Mathf.Sin(now+_phase);
                    _gaze=6f*Mathf.Sin(_phase+now*1.7f);
                }
                float rest=Mathf.Clamp01(1-_stride*2)*(1-_speechWeight);
                _eyeDrift=Mathf.Lerp(_eyeDrift,rest*_gaze,1-Mathf.Exp(-4*dt));
            }
            float filmDt=Mathf.Min(.08f,Time.unscaledDeltaTime);
            float filmWeightTarget=(_filmLookTarget!=null||_filmLookPointValid)?_filmLookTargetWeight:0f;
            _filmLookWeight=Mathf.MoveTowards(_filmLookWeight,filmWeightTarget,filmDt*3.6f);
            // Dampen the actual angles, including changes between two live targets.
            var pivot=_head!=null?_head:_dogHead;
            float desiredYaw=0,desiredPitch=0;
            if(pivot!=null&&filmWeightTarget>0){
                var point=_filmLookTarget!=null?_filmLookTarget.position+_filmLookOffset:_filmLookPoint;
                Vector3 local=transform.InverseTransformDirection((point-pivot.position).normalized);
                if(local.z>-.7f){
                    desiredYaw=Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-36,36)*_filmLookWeight;
                    desiredPitch=Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(local.y,-1,1))*Mathf.Rad2Deg,-23,23)*_filmLookWeight;
                }
            }
            float settle=1-Mathf.Exp(-9*filmDt);
            _filmYaw=Mathf.Lerp(_filmYaw,desiredYaw,settle);
            _filmPitch=Mathf.Lerp(_filmPitch,desiredPitch,settle);
            if(_dogHead!=null&&Mathf.Abs(_filmPitch)+Mathf.Abs(_filmYaw)>.01f){
                if(!_nodding){_beforeNod=_dogHead.localRotation;_nodding=true;}
                _dogHead.rotation=Quaternion.AngleAxis(_filmYaw,Vector3.up)*Quaternion.AngleAxis(_filmPitch,transform.right)*_dogHead.rotation;
            }
            if(_idlePose && _head!=null && _chest!=null){
                float phase=Time.unscaledTime+_phase;
                float breath=Mathf.Sin(phase*1.72f);
                float reply=Mathf.Clamp01((Time.unscaledTime-_gestureStart)/1.1f);
                float nod=Mathf.Sin(reply*Mathf.PI)*Mathf.Sin(reply*Mathf.PI*3f);
                float speak=_speechWeight;
                _head.localRotation=_headRest*Quaternion.Euler(1.25f*breath+8*nod+2.7f*speak*Mathf.Sin(phase*6),1.3f*Mathf.Sin(phase*.75f),speak*3.5f);
                _chest.localRotation=_chestRest*Quaternion.Euler(.85f*breath+2*nod,0,0);
            }
            if(!_idlePose&&_chest!=null&&_stride>.25f&&Time.unscaledTime>=_oneShotUntil){
                _beforeLean=_chest.localRotation;_leanApplied=true;
                _chest.localRotation=_beforeLean*Quaternion.Euler(_leanPitch,0,0);
            }
            if(_head!=null&&(_reachTarget==null||_filmLookWeight>.002f)){
                _beforeLook=_head.localRotation;_lookApplied=true;
                float nod=_idlePose?0:_speechWeight*2.7f*Mathf.Sin(Time.unscaledTime*6+_phase);
                float reply=Mathf.Clamp01((Time.unscaledTime-_gestureStart)/.85f);
                if(!_idlePose)nod+=6*Mathf.Sin(reply*Mathf.PI)*Mathf.Sin(reply*Mathf.PI*2);
                _head.rotation=Quaternion.AngleAxis(_filmYaw+_eyeDrift*(1-_filmLookWeight)+_turnWeight*9,Vector3.up)*
                    Quaternion.AngleAxis(nod+_filmPitch,transform.right)*_head.rotation;
                if(_leanApplied)_chest.rotation=Quaternion.AngleAxis(-3.8f*_turnWeight*Mathf.Clamp01(_stride*.6f),transform.forward)*_chest.rotation;
            }
            ApplyBodyClearance();
            // The film gaze must still run while a character's hand is held on a prop.
            if(_petPartner!=null&&_reachTarget==null)StrokeCompanion();
            if(_shownProp!=null&&_reachTarget==null)ShowNeighbourProp();
            if(_reachTarget!=null)ReachForProp();
            if(_reachTarget!=null)return;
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
            _ownedMaterials.Clear();
            _ownedMeshes.Clear();
        }
    }
}
