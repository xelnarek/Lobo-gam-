using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private sealed class StationThreat
        {
            public int index, health;
            public string name;
            public GameObject root, warning;
            public CharacterController controller;
            public AdventureModelMotion motion;
            public Vector3 spawn;
            public float strikeAt, cooldown, staggerUntil, deathAt;
            public bool winding, dead;
        }
        private readonly List<StationThreat> _threats=new List<StationThreat>();
        private bool _threatsSpawned;
        private float _stamina=100, _nextStrike, _dodgeMoveUntil, _invulnerableUntil;
        private Vector3 _dodgeDirection;
        private Label _combatVitals;
        private AdventureModelMotion _joannaMotion,_kluskaMotion;

        #if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebAdventureResume(float x,float y);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebAdventureStart(float x,float y);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebAdventureFrame(float x,float y,float z,float exitX,float exitY,int models,string focus,int entrance,int estateClues);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebAdventureHud(float missionBottom,float promptTop,float ix,float iy,int combat,int modal,int expanded,float tx,float ty,string action);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebAdventureDialogue(float ax,float ay,float cx,float cy,float ux,float uy);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebAdventureDog(float x,float y,float z,string scent,float tx,float ty);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebAdventureFilm(string mode,float skipX,float skipY,int parkMusic,int parkScuffle,int accordionPlaying);
        #endif

        private void PublishAdventureStart(VisualElement panel,Button start)
        {
            #if UNITY_WEBGL && !UNITY_EDITOR
            panel.schedule.Execute(()=>{
                if(panel.panel==null || _screen!="adventure-menu")return;
                var point=ControlTarget(start);
                if(point.x>0)LoboWebAdventureStart(point.x,point.y);
            }).Every(250);
            #endif
        }

        private void PublishAdventureFrame(VisualElement panel,Button exit)
        {
            #if UNITY_WEBGL && !UNITY_EDITOR
            int rigged=(_adventureJoanna.GetComponentInChildren<SkinnedMeshRenderer>()!=null?1:0)+
                (_adventureKluska.GetComponentInChildren<SkinnedMeshRenderer>()!=null?1:0);
            panel.schedule.Execute(()=>{
                if(panel.panel==null || !_adventureActive || _adventurePlayer==null)return;
                var point=ControlTarget(exit);
                // Publish the real scene even while the layout settles. The
                // smoke test still independently requires a visible exit.
                var pos=_adventurePlayer.transform.localPosition;
                LoboWebAdventureFrame(pos.x,pos.y,pos.z,point.x,point.y,rigged,_adventureFocus?.Id??"",_adventureProgress.entryOpened?1:0,_adventureProgress.estateClues);
                PublishAdventureTouch();PublishAdventureMap();
                var interact=_adventureInteractControl!=null&&_adventureInteractControl.resolvedStyle.display==DisplayStyle.Flex?ControlTarget(_adventureInteractControl):new Vector2(-1,-1);
                var task=ControlTarget(_adventureTaskToggle);
                LoboWebAdventureHud((_adventureMissionPanel?.worldBound.yMax??0)/Mathf.Max(1,NH),
                    (_adventurePromptPanel?.worldBound.yMin??NH)/Mathf.Max(1,NH),
                    interact.x,interact.y,_adventureInCombat?1:0,_adventureRadioOpen?1:0,_adventureTaskExpanded?1:0,task.x,task.y,_adventureInteractControl?.text??"");
                var answer=ControlTarget(_adventureDialogChoice);var close=ControlTarget(_adventureDialogClose);
                var back=ControlTarget(_adventureDialogUndo);
                LoboWebAdventureDialogue(answer.x,answer.y,close.x,close.y,back.x,back.y);
                var dog=_adventureKluska.transform.position;
                var guide=_requiredScentControl!=null&&_requiredScentControl.resolvedStyle.display==DisplayStyle.Flex&&_adventureTaskExpanded?ControlTarget(_requiredScentControl):
                    !_adventureRadioOpen&&!_adventureEnding&&_finaleTravelControl!=null&&_finaleTravelControl.resolvedStyle.display==DisplayStyle.Flex?ControlTarget(_finaleTravelControl):new Vector2(-1,-1);
                LoboWebAdventureDog(dog.x,dog.y,dog.z,_scentId,guide.x,guide.y);
                var skip=ControlTarget(_interludeSkip);
                LoboWebAdventureFilm(_shot.ToString(),skip.x,skip.y,_adventureProgress.parkMusicChoice,_adventureProgress.parkScuffleState,Time.unscaledTime<_accordionUntil?1:0);
                LoboWebSceneReady("adventure-active",point.x,point.y);
            }).Every(250);
            #endif
        }

        private static GameObject LoadAdventureCharacter(string name)
            => Resources.Load<GameObject>("AdventureCC0/"+name) ?? Resources.Load<GameObject>("Adventure/"+name);

        private GameObject SpawnAdventureModel(GameObject prefab,Transform parent,string name,float targetHeight)
        {
            var wrapper=new GameObject(name);wrapper.transform.SetParent(parent,false);
            var model=Instantiate(prefab,wrapper.transform,false);model.name="Model";
            model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;
            model.transform.localScale=Vector3.one;
            bool any=false;Bounds b=new Bounds();
            foreach(var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if(!r.enabled)continue;
                if(!any){b=r.bounds;any=true;}else b.Encapsulate(r.bounds);
            }
            if(any && b.size.y>.01f)
            {
                model.transform.localScale*=targetHeight/b.size.y;
                any=false;
                foreach(var r in model.GetComponentsInChildren<Renderer>(true))
                {if(!r.enabled)continue;if(!any){b=r.bounds;any=true;}else b.Encapsulate(r.bounds);}
                if(any)model.transform.position+=wrapper.transform.position-new Vector3(b.center.x,b.min.y,b.center.z);
            }
            // Existing rigged models retain their geometry, skin and materials.
            // Filter actual imported maps rather than generating replacement textures.
            foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                foreach(var mat in skin.sharedMaterials){
                    if(mat==null)continue;
                    foreach(var property in mat.GetTexturePropertyNames()){
                        if(!(mat.GetTexture(property) is Texture2D tex))continue;
                        tex.filterMode=tex.mipmapCount>1?FilterMode.Trilinear:FilterMode.Bilinear;
                        if(tex.mipmapCount>1)tex.anisoLevel=Mathf.Max(tex.anisoLevel,IsCompactDevice?4:8);
                    }
                }
            }
            foreach(var hit in model.GetComponentsInChildren<Collider>())hit.enabled=false;
            return wrapper;
        }

        // A static model is centered and scaled once by SpawnAdventureModel.
        // Derive its actual local footprint after import instead of enabling
        // arbitrary embedded colliders or applying invisible global walls.
        private void AddModeledObstacle(GameObject root)
        {
            if(root==null||root.GetComponent<Collider>()!=null)return;
            Bounds local=new Bounds();bool any=false;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true)){
                if(!renderer.enabled)continue;
                var b=renderer.localBounds;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2){
                    Vector3 corner=b.center+Vector3.Scale(b.extents,new Vector3(x,y,z));
                    Vector3 point=root.transform.InverseTransformPoint(renderer.transform.TransformPoint(corner));
                    if(!any){local=new Bounds(point,Vector3.zero);any=true;}else local.Encapsulate(point);
                }
            }
            if(!any||local.size.sqrMagnitude<.01f)return;
            var hit=root.AddComponent<BoxCollider>();hit.center=local.center;
            // Keep the collider just inside the rendered envelope.
            hit.size=Vector3.Max(local.size-Vector3.one*.02f,Vector3.one*.03f);
        }

        private void AddLampObstacle(GameObject root)
        {
            if(root==null||root.GetComponent<Collider>()!=null)return;
            // The authored Lamp GLB has its shaft at local x=z=0, whereas
            // SpawnAdventureModel centers the whole overhanging arm. Use the actual
            // imported mesh transform to locate the shaft, not the wrapper centre.
            var part=root.GetComponentInChildren<MeshFilter>(true);
            if(part==null||part.sharedMesh==null)return;
            Vector3 foot=root.transform.InverseTransformPoint(part.transform.TransformPoint(new Vector3(0,part.sharedMesh.bounds.min.y,0)));
            var mesh=part.sharedMesh;
            var bounds=mesh.bounds;
            // The second primitive of Lamp.glb is the lens. Project its lower
            // face into estate coordinates, including each pole's placement yaw.
            // Some glTF imports split the lens into another renderer. In
            // that case use its measured centre relative to the pole bounds.
            var localLens=new Vector3(0,bounds.min.y+.948f*bounds.size.y,bounds.min.z+.875f*bounds.size.z);
            if(mesh.subMeshCount>1){
                var lens=mesh.GetSubMesh(1).bounds;
                if(lens.size.sqrMagnitude>0f&&lens.center.y>bounds.center.y)
                    localLens=new Vector3(lens.center.x,lens.min.y,lens.center.z);
            }
            var socket=root.transform.parent.InverseTransformPoint(part.transform.TransformPoint(localLens));
            var basePos=root.transform.localPosition;
            _estateLampSockets[new Vector2(basePos.x,basePos.z)]=socket-Vector3.up*.016f;
            // The original shaft uses only one atlas texel, which renders
            // white on some WebGL imports. Preserve all remaining slots.
            if(part.TryGetComponent<MeshRenderer>(out var pole)){
                var slots=pole.sharedMaterials;
                if(slots.Length>0){
                    slots[0]=EstateMaterial(new Color(.184f,.245f,.265f),1);
                    pole.sharedMaterials=slots;
                }
            }
            float height=Mathf.Abs(part.transform.TransformVector(Vector3.up*bounds.size.y).y);
            var hit=root.AddComponent<CapsuleCollider>();hit.direction=1;hit.radius=.13f;
            hit.height=Mathf.Max(2.30f,height);hit.center=foot+Vector3.up*(hit.height*.5f);
        }

        private void DressAdventureWorld()
        {
            void Place(string asset,Vector3 at,float height,float yaw)
            {
                var prefab=LoadAdventureCharacter(asset);if(prefab==null)return;
                var go=SpawnAdventureModel(prefab,_adventureRoot.transform,asset,height);
                go.transform.localPosition=at;go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            }
            Place("Pallet",new Vector3(-7.3f,0,-6.5f),.18f,8);
            Place("Barrel",new Vector3(8,0,-6.7f),.85f,0);
            Place("Pipes",new Vector3(-7.8f,0,5.3f),.55f,90);
            Place("Lamp",new Vector3(-5,0,-13),3.7f,0);
            Place("Lamp",new Vector3(5,0,-13),3.7f,180);
        }

        private void ResetAdventureCombat()
        {
            _threats.Clear();_threatsSpawned=false;_stamina=100;
            _nextStrike=_dodgeMoveUntil=_invulnerableUntil=0;
        }
        private void ClearAdventureCombat()
        {
            _threats.Clear();_threatsSpawned=false;
            _joannaMotion=_kluskaMotion=null;_combatVitals=null;
        }
        private void ActivateThreats()
        {
            if(_threatsSpawned || !_adventureProgress.powerRestored)return;
            _threatsSpawned=true;
            if(LoboAdventureRules.CombatCleared(_adventureProgress))return;
            AddThreat(0,"Cień technika","Cien",new Vector3(-3.3f,0,-5.8f));
            AddThreat(1,"Strażnik częstotliwości","Straznik",new Vector3(4.5f,0,1.3f));
        }
        private void AddThreat(int index,string name,string asset,Vector3 spawn)
        {
            if((_adventureProgress.defeatedMask&(1<<index))!=0)return;
            var prefab=LoadAdventureCharacter(asset);
            if(prefab==null){SetAdventureStatus("Brak assetu przeciwnika — wersja niekompletna.");return;}
            var go=SpawnAdventureModel(prefab,_adventureRoot.transform,name,index==0?1.64f:1.82f);
            go.transform.localPosition=spawn;
            foreach(var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                var shade=new MaterialPropertyBlock();
                renderer.GetPropertyBlock(shade);shade.SetColor("_Color",new Color(.44f,.56f,.67f,1));shade.SetColor("_BaseColor",new Color(.44f,.56f,.67f,1));
                renderer.SetPropertyBlock(shade);
            }
            var cc=go.AddComponent<CharacterController>();cc.height=1.65f;cc.radius=.29f;cc.center=Vector3.up*.83f;
            var warning=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            warning.name="Zapowiedź ataku";warning.transform.SetParent(go.transform,false);
            warning.transform.localPosition=Vector3.up*.018f;warning.transform.localScale=new Vector3(1.7f,.018f,1.7f);
            var col=warning.GetComponent<Collider>();if(col!=null)col.enabled=false;
            var mat=new Material(Shader.Find("Standard"));mat.color=new Color(.9f,.12f,.06f);
            mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",new Color(.85f,.12f,.05f));
            warning.GetComponent<Renderer>().sharedMaterial=mat;_adventureMaterials[new Color(.9f,.12f,.06f,index==0?.97f:.98f)]=mat;
            warning.SetActive(false);
            _threats.Add(new StationThreat{index=index,health=LoboAdventureRules.EnemyHealth(index),name=name,root=go,warning=warning,controller=cc,
                motion=AdventureModelMotion.Attach(go,"AdventureCC0/"+asset,index==0?1.64f:1.82f,true),spawn=go.transform.position});
        }

        private bool ClearStrike(Vector3 start,Vector3 end,GameObject target)
        {
            var delta=end-start;
            if(delta.sqrMagnitude<.0001f)return false;
            int count=Physics.RaycastNonAlloc(start,delta.normalized,_adventureRayHits,
                delta.magnitude,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                var collider=_adventureRayHits[i].collider;
                if(collider==null)continue;
                if(collider.transform.IsChildOf(_adventurePlayer.transform) || collider.transform.IsChildOf(target.transform))continue;
                return false;
            }
            // If there were too many hits for the shared buffer, fail closed.
            return count<_adventureRayHits.Length;
        }

        private void TryAdventureStrike()
        {
            if(!_adventureActive || !_adventureInCombat || _adventureRadioOpen || _adventureEnding || Time.unscaledTime<_nextStrike || _stamina<16)return;
            _stamina-=16;_nextStrike=Time.unscaledTime+.55f;_joannaMotion?.OneShot("punch",.45f);
            StationThreat best=null;float range=2.15f;
            foreach(var t in _threats)
            {
                if(t.dead || t.root==null)continue;
                Vector3 v=t.root.transform.position-_adventurePlayer.transform.position;v.y=0;
                if(v.magnitude>=range || Vector3.Dot(v.normalized,_adventurePlayer.transform.forward)<.12f)continue;
                if(!ClearStrike(_adventurePlayer.transform.position+Vector3.up,t.root.transform.position+Vector3.up,t.root))continue;
                best=t;range=v.magnitude;
            }
            if(best==null){_audio?.PlayPin();SetAdventureStatus("Chybienie. Podejdź do przeciwnika.");return;}
            best.health--;best.winding=false;best.warning.SetActive(false);best.staggerUntil=Time.unscaledTime+.42f;best.cooldown=Time.unscaledTime+.6f;
            if(best.health<=0)
            {
                best.dead=true;best.deathAt=Time.unscaledTime+1.6f;best.controller.enabled=false;
                best.motion?.OneShot("death",1.6f);LoboAdventureRules.MarkDefeated(_adventureProgress,best.index);
                _audio?.PlayStamp();SetAdventureStatus(best.name+" zniknął. Kluska jest bezpieczna.");
                SaveAdventureProgress();
            }
            else {best.motion?.OneShot("hitreact",.38f);_audio?.PlayAlert();SetAdventureStatus(best.name+" — osłabiony.");}
        }
        private void TryAdventureDodge()
        {
            if(!_adventureActive || !_adventureInCombat || _adventureRadioOpen || _adventureEnding || _stamina<24 || Time.unscaledTime<_invulnerableUntil)return;
            _stamina-=24;_invulnerableUntil=Time.unscaledTime+.48f;_dodgeMoveUntil=Time.unscaledTime+.28f;
            var move=_adventureMobileMove.sqrMagnitude>.01f?_adventureMobileMove:new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            _dodgeDirection=move.sqrMagnitude>.01f?(_adventurePlayer.transform.rotation*new Vector3(move.x,0,move.y)).normalized:-_adventurePlayer.transform.forward;
            SetAdventureStatus("Unik!");
        }
        private StationThreat NearbyRecipient(int index)
        {
            if(!LoboAdventureRules.CanRelease(_adventureProgress,index))return null;
            foreach(var t in _threats)
            {
                if(t.index!=index || t.dead || t.root==null)continue;
                var origin=_adventurePlayer.transform.position+Vector3.up;
                var target=t.root.transform.position+Vector3.up;
                if((target-origin).sqrMagnitude<=16f && ClearStrike(origin,target,t.root))return t;
            }
            return null;
        }

        private void HandOverProof(int index)
        {
            var t=NearbyRecipient(index);
            if(t==null || !LoboAdventureRules.Release(_adventureProgress,index))return;
            t.warning.SetActive(false);t.winding=false;t.controller.enabled=false;
            t.dead=true;t.deathAt=Time.unscaledTime+2.3f;
            t.motion?.Locomotion("walk");
            _audio?.PlayStamp();
            string line=index==0?"Technik: Odbiór godziny? To ja zdążę na ostatni tramwaj.":"Strażnik: Moje nadgodziny! Wiedziałem, że nie zmarłem na etacie.";
            NightVoice(line);SetAdventureStatus(line);
            UpdateAdventureHud();SaveAdventureProgress();
        }

        private void UpdateAdventureCombat()
        {
            ActivateThreats();float now=Time.unscaledTime;
            bool nearby=false;
            foreach(var threat in _threats)if(!threat.dead&&threat.root!=null&&Vector3.Distance(threat.root.transform.position,_adventurePlayer.transform.position)<9f){nearby=true;break;}
            if(_adventureInCombat!=nearby){
                _adventureInCombat=nearby;
                var display=nearby?DisplayStyle.Flex:DisplayStyle.None;
                if(_adventureStrikeControl!=null)_adventureStrikeControl.style.display=display;
                if(_adventureDodgeControl!=null)_adventureDodgeControl.style.display=display;
                if(_combatVitals!=null)_combatVitals.style.display=display;
                UpdateAdventureTask();
            }
            _stamina=Mathf.Min(100,_stamina+Time.unscaledDeltaTime*23);
            if(_combatVitals!=null&&nearby)_combatVitals.text="ŻYCIE "+_adventureProgress.health+" • ENERGIA "+Mathf.RoundToInt(_stamina);
            foreach(var t in _threats)
            {
                if(t.root==null)continue;
                if(t.dead){
                    if(!t.root.activeSelf)continue;
                    if(now>=t.deathAt)t.root.SetActive(false);
                    else if((_adventureProgress.releasedMask&(1<<t.index))!=0){
                        var retreatDir=t.root.transform.position-_adventurePlayer.transform.position;retreatDir.y=0;
                        if(retreatDir.sqrMagnitude>.001f){
                            retreatDir.Normalize();
                            t.root.transform.rotation=Quaternion.Slerp(t.root.transform.rotation,Quaternion.LookRotation(retreatDir),Time.deltaTime*6);
                            if(!Physics.SphereCast(t.root.transform.position+Vector3.up,.32f,retreatDir,out _,.45f))
                                t.root.transform.position+=retreatDir*Mathf.Min(Time.deltaTime,.10f);
                            else t.motion?.Locomotion("idle");
                        }
                    }
                    continue;
                }
                if(now<t.staggerUntil)continue;
                var delta=_adventurePlayer.transform.position-t.root.transform.position;delta.y=0;
                float dist=delta.magnitude;
                if(t.winding)
                {
                    if(now<t.strikeAt)continue;
                    t.winding=false;t.warning.SetActive(false);t.cooldown=now+(t.index==0?1.15f:1.65f);
                    if(dist<1.6f && ClearStrike(t.root.transform.position+Vector3.up,_adventurePlayer.transform.position+Vector3.up,t.root))
                    {
                        bool dodged=now<_invulnerableUntil;
                        LoboAdventureRules.ApplyDamage(_adventureProgress,t.index==0?14:22,dodged);
                        if(!dodged){_audio?.PlayAlert();_joannaMotion?.OneShot("hitreact",.3f);SetAdventureStatus("Trafienie! Unikaj czerwonego pola.");}
                        if(_adventureProgress.health<=0){RecoverAdventureCombat();break;}
                    }
                    t.motion?.OneShot("punch",.4f);continue;
                }
                bool canSee=dist<9f && ClearStrike(t.root.transform.position+Vector3.up,_adventurePlayer.transform.position+Vector3.up,t.root);
                if(canSee && dist<1.45f && now>=t.cooldown)
                {
                    t.winding=true;t.strikeAt=now+(t.index==0?.55f:.9f);t.warning.SetActive(true);
                    t.motion?.Locomotion("idle");SetAdventureStatus(t.name+" szykuje atak — UNIK!");continue;
                }
                Vector3 dir=canSee && dist>1.1f?delta:t.spawn-t.root.transform.position;dir.y=0;
                bool moving=dir.sqrMagnitude>.15f && (!canSee || dist>1.1f);
                if(moving){dir.Normalize();t.root.transform.rotation=Quaternion.Slerp(t.root.transform.rotation,Quaternion.LookRotation(dir),Time.deltaTime*6);
                    t.controller.Move((dir*(t.index==0?2.45f:1.5f)+Vector3.down*2)*Time.deltaTime);}
                t.motion?.Locomotion(moving?(t.index==0&&canSee?"run":"walk"):"idle");
            }
        }
        private void RecoverAdventureCombat()
        {
            LoboAdventureRules.RecoverCheckpoint(_adventureProgress);
            _adventureController.enabled=false;_adventurePlayer.transform.localPosition=new Vector3(0,.08f,-12f);_adventureController.enabled=true;
            _adventureYaw=0;_adventureVerticalVelocity=0;_stamina=100;_invulnerableUntil=Time.unscaledTime+2;
            if(_adventureKluska!=null)_adventureKluska.transform.position=_adventurePlayer.transform.position-Vector3.right*.8f;
            foreach(var t in _threats)
            {if(t.dead)continue;t.winding=false;t.warning.SetActive(false);t.controller.enabled=false;t.root.transform.position=t.spawn;t.controller.enabled=true;t.health=LoboAdventureRules.EnemyHealth(t.index);}
            SetAdventureStatus("Kluska wyprowadziła Joannę na zewnątrz. Tropy zachowane; spróbuj ponownie.");
            SaveAdventureProgress();
        }
    }
}
