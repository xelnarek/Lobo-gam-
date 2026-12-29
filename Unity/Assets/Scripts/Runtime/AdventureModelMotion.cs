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
            public float lastBlink,lastSpeech;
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
            float phase=now*23+_phase+.65f*Mathf.Sin(now*4.8f);
            float syllable=Mathf.Clamp01(.38f+.37f*Mathf.Sin(phase)+.24f*Mathf.Sin(phase*.42f));
            // Subtle lip displacement remains within the authored morph; never extrapolate.
            float speech=Mathf.Clamp01(.72f*_speechWeight*syllable);
            foreach(var binding in _portraits){
                if((blink==binding.lastBlink&&speech==binding.lastSpeech)||binding.renderer==null||!binding.renderer.isVisible)continue;
                if(blink!=binding.lastBlink){
                    binding.renderer.SetBlendShapeWeight(binding.blink,binding.blinkFull*blink);
                    binding.lastBlink=blink;
                }
                if(speech!=binding.lastSpeech){
                    binding.renderer.SetBlendShapeWeight(binding.speech,binding.speechFull*speech);
                    binding.lastSpeech=speech;
                }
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

        public void MoveAt(float metresPerSecond,bool dog,float step=0f){
            if(Time.unscaledTime<_oneShotUntil)return;
            // Damp measured speed and preserve separate enter/exit thresholds so
            // joystick noise cannot alternate idle/walk/run every frame.
            float previousStride=_stride;
            _stride=Mathf.Lerp(_stride,Mathf.Max(0,metresPerSecond),1f-Mathf.Exp(-11f*Mathf.Min(.12f,Time.unscaledDeltaTime)));
            float acceleration=(_stride-previousStride)/Mathf.Max(.015f,Time.unscaledDeltaTime);
            float targetLean=dog?0f:Mathf.Clamp(acceleration*.32f,-2.8f,3.8f);
            _leanPitch=Mathf.Lerp(_leanPitch,targetLean,1f-Mathf.Exp(-9f*Time.unscaledDeltaTime));
            bool gameplay=step>0;
            bool joanna=gameplay&&_footingAsset=="Joanna";
            float runAt=gameplay&&dog?1.38f:joanna?2.48f:dog?2.75f:3.55f;
            if(_gaitState=="idle") { if(_stride>.24f)_gaitState=_stride>runAt?"run":"walk"; }
            else if(_stride<.12f)_gaitState="idle";
            else if(_gaitState=="run"&&_stride<runAt-.35f)_gaitState="walk";
            else if(_gaitState=="walk"&&_stride>runAt)_gaitState="run";
            string gait=_gaitState;
            Play(gait,true);
            if(gait=="idle"||_current==null)return;
            float reference=dog?(gait=="run"?3.6f:1.55f):(gait=="run"?5.1f:2.5f);
            float speed=Mathf.Clamp(_stride/reference,dog ? .48f : .28f,1.48f);
            if(gameplay){
                speed=LoboAdventureRules.GroundRate(metresPerSecond,dog,gait=="run",joanna,step,Time.deltaTime);
                _lastTravelFrame=Time.frameCount;
            }
            if(_graph.IsValid()&&_play.IsValid()){
                _play.SetSpeed(speed);
                // Keep both feet in phase during a walk/run crossfade.
                if(gameplay&&_outgoing.IsValid()&&_outgoingContactLoop&&_current.length>.01f&&
                   (_outgoingContactClip==Find("walk")||_outgoingContactClip==Find("run"))&&_outgoingContactClip!=null)
                    _outgoing.SetSpeed(speed*_outgoingContactClip.length/_current.length);
            }
            else if(_legacy!=null&&_legacy[_current.name]!=null)_legacy[_current.name].speed=speed;
        }
        private int _lastTravelFrame=-1;
        private Transform _leftToe,_rightToe,_supportToe;
        private Vector3 _supportPoint,_soleCorrection;
        private float _visualFloor;
        private bool _floorValid;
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

        public static AdventureModelMotion Attach(GameObject wrapper,string resource,float targetHeight=0,bool terrainContact=false,bool civilianVariant=false,bool residentAccessories=true,bool garageStyle=false)
        {
            var motion=wrapper.AddComponent<AdventureModelMotion>();
            motion._phase=(unchecked(_nextPhase++)&255)*2.399963f;
            motion._clips=Resources.LoadAll<AnimationClip>(resource);
            var model=wrapper.transform.GetChild(0).gameObject;
            motion.ConfigureFooting(model,resource,targetHeight,terrainContact);
            if(garageStyle&&resource=="AdventureCC0/Michal"){
                var atlas=Resources.Load<Texture2D>("AdventureMaterials/MichalGarage-atlas");
                if(MichalGarageAppearance.TryApply(model,atlas,out var mesh,out var material,out _)){motion._ownedMeshes.Add(mesh);motion._ownedMaterials.Add(material);}
                else Debug.LogError("Michał garage appearance could not use the original rig");
            }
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
                var face=FilmPart("Portraits",garageStyle&&resource=="AdventureCC0/Michal"?"MichalGarage":resource.Substring(resource.LastIndexOf('/')+1));
                if(face!=null&&!civilianVariant)motion.AttachPortrait(face);
            }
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
                if(residentAccessories)motion.AddResidentAccessories(model, resource);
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
            if(terrain&&_footingAsset=="Joanna"){
                _leftToe=FindBone(model.transform,"LeftToeBase");
                _rightToe=FindBone(model.transform,"RightToeBase");
            }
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
            float floor=_terrainReady?_terrainOffset:0;
            float dt=Mathf.Min(.1f,Time.deltaTime);
            _visualFloor=_floorValid?Mathf.MoveTowards(_visualFloor,floor,dt*1.7f):floor;
            _floorValid=true;
            float shift=_visualFloor-_restGap-gap*_footingHeight;
            var p=_footingRestPosition;p.y+=Mathf.Clamp(shift,-.26f,.26f)/Mathf.Max(.01f,Mathf.Abs(transform.lossyScale.y));
            _footingModel.localPosition=p;
            if(_leftToe!=null&&_rightToe!=null)StabiliseSole(dt);
        }

        private void StabiliseSole(float dt)
        {
            // The pose starts from the rest offset on each frame. Lock only the
            // lowest toe during contact, then let go on flight, turns or a stall.
            var toe=_leftToe.position.y<_rightToe.position.y?_leftToe:_rightToe;
            var point=toe.position;
            float height=point.y-transform.position.y-_visualFloor;
            bool planted=_lastTravelFrame==Time.frameCount&&_stride>.15f&&height<.10f&&height>-.08f&&
                Mathf.Abs(_turnWeight)<.65f&&Time.deltaTime<.10f;
            if(!planted)_supportToe=null;
            else if(_supportToe!=toe){
                _supportToe=toe;_supportPoint=point+_soleCorrection;
            }
            var target=_supportToe==null?Vector3.zero:_supportPoint-point;
            target.y=0;
            if(target.sqrMagnitude>.04f){target=Vector3.zero;_supportToe=null;}
            _soleCorrection=Vector3.MoveTowards(_soleCorrection,Vector3.ClampMagnitude(target,.043f),dt*.68f);
            _footingModel.position+=_soleCorrection;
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

        private Transform _satchel;
        private Texture2D _hideGrain;
        private float _gearPhase,_gearWeight,_idleWeight;

        // Work in metres at the joint. The bag hangs from its top seam, so
        // the flap and clasp stay attached through turns and changes of gait.
        private GameObject FittedProp(Transform parent,string label,Mesh mesh,Vector3 centre,Vector3 size,Material material)
        {
            _ownedMeshes.Add(mesh);
            var part=new GameObject(label);
            part.transform.SetParent(parent,false);
            float unit=Mathf.Max(.001f,Mathf.Abs(parent.lossyScale.x));
            part.transform.localPosition=centre/unit;
            part.transform.localScale=size/unit;
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial=material;
            return part;
        }

        private static Mesh LeatherPanel(float height,float top)
        {
            // Rounded rectangular sections, rolled edge and a raised seam.
            var mesh=LoboUnityShell.RevolveEstateProfile(24,new Vector2(0,top-height),
                new Vector2(.41f,top-height),new Vector2(.48f,top-height*.93f),
                new Vector2(.49f,top-height*.87f),new Vector2(.47f,top-height*.82f),
                new Vector2(.5f,top-height*.24f),new Vector2(.46f,top-height*.06f),
                new Vector2(.38f,top),new Vector2(0,top));
            var points=mesh.vertices;
            for(int i=0;i<points.Length;i++){
                var v=points[i];
                float radius=Mathf.Sqrt(v.x*v.x+v.z*v.z);
                if(radius<.001f)continue;
                v.x=radius*Mathf.Sign(v.x)*Mathf.Pow(Mathf.Abs(v.x/radius),.42f);
                v.z=radius*Mathf.Sign(v.z)*Mathf.Pow(Mathf.Abs(v.z/radius),.42f);
                points[i]=v;
            }
            mesh.vertices=points;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            return mesh;
        }

        private void AnimateGear(float dt)
        {
            if(_satchel==null&&_dogTag==null)return;
            _gearWeight=Mathf.Lerp(_gearWeight,Mathf.Clamp01(_stride*.26f),1f-Mathf.Exp(-8f*dt));
            // Integrate speed rather than multiplying absolute time by it.
            // A sprint transition cannot jump to a different swing phase.
            _gearPhase=Mathf.Repeat(_gearPhase+dt*(4.8f+_gearWeight*5.7f),2f*Mathf.PI);
            if(_satchel!=null)
                _satchel.localRotation=Quaternion.Euler(_gearWeight*8f*Mathf.Sin(_gearPhase),
                    -_turnWeight*5f,4f+_gearWeight*(2f+1.6f*Mathf.Cos(2*_gearPhase)));
            if(_dogTag!=null)
                _dogTag.localRotation=Quaternion.Euler(90+(2+23*_gearWeight)*Mathf.Sin(_gearPhase),0,0);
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

            var hips=FindBone(model.transform,"Hips")??FindBone(model.transform,"Spine");
            if(hips!=null){
                _satchel=new GameObject("Joanna / zaczep paska").transform;
                _satchel.SetParent(hips,false);
                _satchel.localPosition=new Vector3(.204f,.068f,-.062f)/Mathf.Max(.001f,Mathf.Abs(hips.lossyScale.x));
                _hideGrain=LoboTextures.CreateEstateSurfaceDetail(3,128);
                leather.mainTexture=_hideGrain;
                leather.mainTextureScale=new Vector2(3,1);
                var flap=MakeAccessoryMaterial("koniakowa skóra",new Color(.47f,.25f,.125f),.01f,.36f);
                flap.mainTexture=_hideGrain;
                FittedProp(_satchel,"Joanna / torba detektywki",LeatherPanel(.195f,0),Vector3.zero,new Vector3(.084f,1,.215f),leather);
                FittedProp(_satchel,"Joanna / klapa",LeatherPanel(.106f,.009f),new Vector3(.004f,0,0),new Vector3(.093f,1,.222f),flap);
                FittedProp(_satchel,"Joanna / klamra torby",LeatherPanel(.037f,-.071f),new Vector3(.051f,0,0),new Vector3(.013f,1,.048f),brass);
            }
            var hand=FindBone(model.transform,"RightHand");
            if(hand!=null){
                var shell=LoboUnityShell.RevolveEstateProfile(16,new Vector2(0,-.091f),new Vector2(.021f,-.091f),
                    new Vector2(.023f,-.085f),new Vector2(.023f,-.073f),new Vector2(.018f,-.07f),
                    new Vector2(.018f,.033f),new Vector2(.022f,.038f),new Vector2(.022f,.044f),
                    new Vector2(.031f,.058f),new Vector2(.033f,.081f),new Vector2(.032f,.09f),
                    new Vector2(.027f,.09f),new Vector2(.025f,.084f),new Vector2(0,.084f));
                var torch=FittedProp(hand,"Joanna / latarka",shell,new Vector3(0,.05f,.04f),Vector3.one,torchMetal);
                torch.transform.localRotation=Quaternion.Euler(90,0,0);
                AccPart(hand,"Joanna / soczewka",PrimitiveType.Sphere,new Vector3(0,.05f,.126f),new Vector3(.05f,.05f,.008f),torchLens);
            }
        }

        private bool WearResidentArt(Transform joint,string part,Vector3 position,Color? tint=null)
        {
            if(joint==null)return false;
            var source=FilmPart("ResidentDetails",part);
            var filter=source==null?null:source.GetComponentInChildren<MeshFilter>(true);
            var original=filter==null?null:filter.GetComponent<MeshRenderer>();
            if(filter==null||filter.sharedMesh==null||original==null)return false;
            var materials=original.sharedMaterials;
            if(materials.Length!=filter.sharedMesh.subMeshCount)return false;
            foreach(var m in materials)if(m==null)return false;
            var visual=new GameObject("LOBO / "+part);visual.transform.SetParent(joint,false);
            float unit=Mathf.Max(.001f,Mathf.Abs(joint.lossyScale.x));
            visual.transform.localPosition=position/unit;
            visual.transform.localScale=Vector3.one/unit;
            visual.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
            var renderer=visual.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;
            if(tint.HasValue)for(int i=0;i<materials.Length;i++){
                var m=materials[i];string n=m.name;
                bool cloth=n.StartsWith("ResidentCloth",StringComparison.Ordinal);
                bool trim=n.StartsWith("ResidentTrim",StringComparison.Ordinal);
                bool seam=n.StartsWith("ResidentSeam",StringComparison.Ordinal);
                if(!cloth&&!trim&&!seam)continue;
                Color c=seam?Color.Lerp(tint.Value,Color.black,.30f):tint.Value;
                var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block,i);
                if(m.HasProperty("baseColorFactor"))block.SetColor("baseColorFactor",c);
                if(m.HasProperty("_BaseColor"))block.SetColor("_BaseColor",c);
                if(m.HasProperty("_Color"))block.SetColor("_Color",c);
                renderer.SetPropertyBlock(block,i);
            }
            return true;
        }

        public void DressResident(string id)
        {
            if(id=="estate-jarek"){
                if(_chest!=null){
                    var white=MakeAccessoryMaterial("Jarek / porcelanowe słuchawki",new Color(.92f,.94f,.92f),.03f,.42f);
                    var cushion=MakeAccessoryMaterial("Jarek / pianka",new Color(.24f,.27f,.30f),0,.28f);
                    var navy=MakeAccessoryMaterial("Jarek / płótno torby",new Color(.075f,.10f,.15f),0,.30f);
                    var zip=MakeAccessoryMaterial("Jarek / zamek",new Color(.49f,.52f,.55f),.35f,.48f);
                    // A padded yoke and earcups resting against the clavicles.
                    for(int side=-1;side<=1;side+=2){
                        AccPart(_chest,"Dekoder / muszla",PrimitiveType.Sphere,new Vector3(side*.105f,.126f,.123f),new Vector3(.075f,.093f,.043f),white,new Vector3(12,side*14,side*18));
                        AccPart(_chest,"Dekoder / poduszka",PrimitiveType.Sphere,new Vector3(side*.105f,.128f,.105f),new Vector3(.064f,.080f,.025f),cushion);
                        AccPart(_chest,"Dekoder / zawias",PrimitiveType.Capsule,new Vector3(side*.088f,.183f,.078f),new Vector3(.023f,.065f,.025f),white,new Vector3(22,0,-side*21));
                    }
                    AccPart(_chest,"Dekoder / łuk słuchawek",PrimitiveType.Sphere,new Vector3(0,.204f,-.044f),new Vector3(.181f,.022f,.033f),white);
                    AccPart(_chest,"Dekoder / pas przez ramię",PrimitiveType.Cube,new Vector3(.012f,-.035f,.128f),new Vector3(.037f,.357f,.018f),navy,new Vector3(0,0,39));
                    AccPart(_chest,"Dekoder / pas tył",PrimitiveType.Cube,new Vector3(.012f,-.035f,-.112f),new Vector3(.037f,.357f,.018f),navy,new Vector3(0,0,-39));
                    FittedProp(_chest,"Dekoder / torba",LeatherPanel(.168f,0),new Vector3(.156f,-.206f,.015f),new Vector3(.075f,1,.202f),navy);
                    FittedProp(_chest,"Dekoder / klapa",LeatherPanel(.083f,.012f),new Vector3(.174f,-.197f,.017f),new Vector3(.065f,1,.210f),navy);
                    AccPart(_chest,"Dekoder / suwak",PrimitiveType.Capsule,new Vector3(.205f,-.142f,.026f),new Vector3(.013f,.04f,.012f),zip);
                }
                return;
            }
            if(_head==null)return;
            // Parts follow the existing head joint. Dimensions are in metres.
            if(id=="estate-gym-lutek"){
                var terry=MakeAccessoryMaterial("frotka",new Color(.045f,.395f,.415f));
                var seam=MakeAccessoryMaterial("lamówka",new Color(.95f,.84f,.57f));
                AccPart(_head,"Opaska klubowa",PrimitiveType.Cylinder,new Vector3(0,.098f,0),new Vector3(.218f,.021f,.228f),terry);
                AccPart(_head,"Pasek klubowy",PrimitiveType.Cylinder,new Vector3(0,.098f,0),new Vector3(.221f,.005f,.231f),seam);
                return;
            }
            if(id=="estate-park-mirek"||id=="estate-park-ada"){
                var accent=id=="estate-park-ada"?new Color(.83f,.34f,.18f):new Color(.09f,.48f,.5f);
                if(WearResidentArt(_head,"ResidentHeadphones",Vector3.zero,accent))return;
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
                case "estate-gym-roman":cloth=new Color(.18f,.28f,.22f);break;
                case "estate-courier":cloth=new Color(.12f,.29f,.58f);break;
                case "estate-park-waldek":cloth=new Color(.5f,.14f,.09f);break;
                case "estate-marek15":cloth=new Color(.24f,.27f,.15f);break;
                case "estate-zdzislaw":cloth=new Color(.34f,.22f,.13f);break;
                case "estate-park-leon":cloth=new Color(.16f,.12f,.19f);break;
                default:return;
            }
            bool flat=id=="estate-gym-roman"||id=="estate-zdzislaw"||id=="estate-park-leon";
            if(WearResidentArt(_head,flat||id=="estate-courier"?"ResidentFlatCap":"ResidentBeanie",Vector3.zero,cloth))return;
            var crown=MakeAccessoryMaterial("wełna",cloth);
            var brim=MakeAccessoryMaterial("lamówka",Color.Lerp(cloth,Color.black,.35f));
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
                if (head != null&&!WearResidentArt(head,"ResidentGlasses",new Vector3(0,.05f,.115f)))
                {
                    var glasses = MakeAccessoryMaterial("glasses", new Color(0.16f, 0.14f, 0.12f), 0.7f, 0.6f);
                    AccPart(head, "Halina / okulary", PrimitiveType.Cube, new Vector3(0, 0.05f, 0.115f), new Vector3(0.12f, 0.025f, 0.015f), glasses);
                }
                if (hand != null&&!WearResidentArt(hand,"ResidentBasket",new Vector3(0,-.10f,.02f)))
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
                if(_outgoingContactLoop&&_outgoingContactClip!=null&&_outgoingContactClip.length>.01f&&
                    _outgoing.GetTime()>=_outgoingContactClip.length)
                    _outgoing.SetTime(_outgoing.GetTime()%_outgoingContactClip.length);
                float alpha=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((Time.unscaledTime-_blendStart)/BlendSeconds));
                _mixer.SetInputWeight(_activeSlot,alpha);
                _mixer.SetInputWeight(1-_activeSlot,1f-alpha);
                if(alpha>=1f)ClearOutgoing();
            }
            if(OffscreenResident && _reachTarget==null && _bagHandle==null && !_armOverride && _filmLookWeight<=.002f){
                _hasYaw=false;_turnWeight=0f;_floorValid=false;
                return;
            }
            ApplyFooting();
            if(_bagHandle!=null&&_grip!=null){
                _bagHandle.position=_grip.position+transform.right*(-.085f)+transform.forward*.055f;
                _bagHandle.rotation=transform.rotation*Quaternion.Euler(3*Mathf.Sin(Time.time*1.6f),0,-5);
            }
            AnimateGear(Mathf.Min(.08f,Time.deltaTime));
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
            // Fade from the sampled pose without snapping back to the bind
            // pose on the first frame of a stop. Update restores both offsets.
            _idleWeight=Mathf.MoveTowards(_idleWeight,_idlePose?1f:0f,filmDt*4.5f);
            if(_idleWeight>0&&_head!=null&&_chest!=null&&_reachTarget==null){
                float phase=Time.unscaledTime+_phase;
                float breath=Mathf.Sin(phase*1.72f)+.19f*Mathf.Sin(phase*3.44f);
                float settleSide=Mathf.Sin(phase*.89f)*_idleWeight;
                float reply=Mathf.Clamp01((Time.unscaledTime-_gestureStart)/1.1f);
                float nod=Mathf.Sin(reply*Mathf.PI)*Mathf.Sin(reply*Mathf.PI*3f);
                float tilt=Mathf.Sin(reply*Mathf.PI)*Mathf.Sin(_phase+_gestureStart)*_idleWeight;
                _beforeLook=_head.localRotation;_lookApplied=true;
                _beforeLean=_chest.localRotation;_leanApplied=true;
                _head.localRotation=_beforeLook*Quaternion.Euler(_idleWeight*(1.1f*breath+8*nod+2.7f*_speechWeight*Mathf.Sin(phase*6)),
                    1.3f*settleSide+4.5f*tilt,_idleWeight*_speechWeight*3f-.74f*settleSide+2*tilt);
                _chest.localRotation=_beforeLean*Quaternion.Euler(_idleWeight*(.85f*breath+2*nod),0,1.1f*settleSide);
            }
            if(!_idlePose&&_chest!=null&&_stride>.25f&&Time.unscaledTime>=_oneShotUntil){
                if(!_leanApplied){_beforeLean=_chest.localRotation;_leanApplied=true;}
                _chest.localRotation*=Quaternion.Euler(_leanPitch,0,0);
            }
            if(_head!=null&&(_reachTarget==null||_filmLookWeight>.002f)){
                if(!_lookApplied){_beforeLook=_head.localRotation;_lookApplied=true;}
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
            if(_hideGrain!=null)Destroy(_hideGrain);
        }
    }
}
