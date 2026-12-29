using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
using UnityEngine.Rendering;

namespace Lobo.UnityRuntime
{
    public sealed class LoboAdventureInteractable : MonoBehaviour
    {
        public string Id = "";
        public string Prompt = "";
    }

    /// <summary>
    /// Lightweight procedural gait for the rigged Mixamo-compatible Joanna model.
    /// The imported GLB supplies the character mesh, coat, materials and skeleton.
    /// </summary>
    public sealed class LoboAdventureHumanoidMotion : MonoBehaviour
    {
        private Transform _leftLeg, _rightLeg, _leftArm, _rightArm, _spine;
        private Quaternion _leftLegBase, _rightLegBase, _leftArmBase, _rightArmBase, _spineBase;
        private float _speed;

        public void SetSpeed(float speed) => _speed = Mathf.Clamp01(speed);

        private Transform FindBone(string part)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
                if (child.name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0)
                    return child;
            return null;
        }

        private void Awake()
        {
            _leftLeg = FindBone("LeftUpLeg");
            _rightLeg = FindBone("RightUpLeg");
            _leftArm = FindBone("LeftArm");
            _rightArm = FindBone("RightArm");
            _spine = FindBone("Spine");
            if (_leftLeg != null) _leftLegBase = _leftLeg.localRotation;
            if (_rightLeg != null) _rightLegBase = _rightLeg.localRotation;
            if (_leftArm != null) _leftArmBase = _leftArm.localRotation;
            if (_rightArm != null) _rightArmBase = _rightArm.localRotation;
            if (_spine != null) _spineBase = _spine.localRotation;

            // Convert the exported T-pose to a relaxed detective stance using the
            // actual shoulder-to-elbow vectors, rather than assuming a rig axis.
            RelaxArm(_leftArm, "LeftForeArm");
            RelaxArm(_rightArm, "RightForeArm");
            if (_leftArm != null) _leftArmBase = _leftArm.localRotation;
            if (_rightArm != null) _rightArmBase = _rightArm.localRotation;
        }

        private void RelaxArm(Transform upper, string forearmName)
        {
            if (upper == null) return;
            Transform forearm = FindBone(forearmName);
            if (forearm == null) return;
            Vector3 current = forearm.position - upper.position;
            if (current.sqrMagnitude < .0001f) return;
            Quaternion delta = Quaternion.FromToRotation(current.normalized, Vector3.down);
            upper.rotation = delta * upper.rotation;
        }

        private void LateUpdate()
        {
            float phase = Time.time * Mathf.Lerp(1.7f, 8.5f, _speed);
            float stride = Mathf.Sin(phase) * 27f * _speed;
            float armSwing = Mathf.Sin(phase) * 12f * _speed;
            if (_leftLeg != null) _leftLeg.localRotation = _leftLegBase * Quaternion.Euler(stride, 0, 0);
            if (_rightLeg != null) _rightLeg.localRotation = _rightLegBase * Quaternion.Euler(-stride, 0, 0);
            if (_leftArm != null) _leftArm.localRotation = _leftArmBase * Quaternion.Euler(-armSwing, 0, 0);
            if (_rightArm != null) _rightArm.localRotation = _rightArmBase * Quaternion.Euler(armSwing, 0, 0);
            if (_spine != null)
                _spine.localRotation = _spineBase * Quaternion.Euler(0, 0, Mathf.Sin(phase * .5f) * 1.4f);
        }
    }

    /// <summary>
    /// A self-contained, third-person 3D adventure chapter. It deliberately keeps
    /// its save, objectives and clues separate from the existing LOBO case engine.
    /// </summary>
    public sealed partial class LoboUnityShell
    {
        private const string AdventureSaveKey = LoboAdventureRules.SaveKey;
        private const float AdventureWorldX = 220f;
        private const float AdventureUseDistance = 3.25f;

        private bool _adventureActive;
        private bool _adventureRadioOpen;
        private bool _adventureEnding;
        private bool _adventureFlashlightOn = true;
        private bool _adventureDogSniffing;
        private float _dogTravelSpeed,_nextNoseProbe;
        private LoboAdventureInteractable _sniffTarget;
        private string _adventureLastDogAlert = "";
        private float _adventureLastDogAlertAt;
        private float _adventureYaw;
        private float _adventurePitch = 13f;
        private float _adventureFrequency = 94.0f;
        private float _adventureSaveAt, _nextFocusProbe;
        private float _adventureVerticalVelocity;
        private Vector3 _joannaMovementVelocity;
        private Vector3 _adventureSafeGround;
        private GameObject _adventureCameraRig;
        private Vector3 _adventureCameraRigVelocity;
        private float _streetBoom,_streetBoomHold;
        private float _adventureCameraPitchVelocity;
        private Vector3 _adventureCameraPreviousPlayerPosition;
        private float _adventureCameraGaitPhase,_streetGait;
        private Vector3 _streetOffset;
        private bool _adventureCameraHasPlayerSample;
        private float _adventureCameraSensitivity=1f,_adventureCameraDistance=4.65f;
        private bool _adventureCameraSmooth=true,_adventureInvertLookY,_adventureClueHints=true;
        private readonly Dictionary<Color, Material> _adventureMaterials = new Dictionary<Color, Material>();
        private readonly List<Texture2D> _adventureGeneratedTextures = new List<Texture2D>();
        private readonly Vector3 _adventureCameraOffset = new Vector3(.35f, 2.48f, -4.65f);
        private readonly RaycastHit[] _adventureRayHits = new RaycastHit[24];
        private Vector2 _adventureMobileMove;
        private Vector2 _adventureMobileLook;
        private readonly Dictionary<int,Vector2> _adventureMovePointers = new Dictionary<int,Vector2>();
        private readonly Dictionary<int,Vector2> _adventureLookPointers = new Dictionary<int,Vector2>();

        private LoboAdventureProgress _adventureProgress;
        private string _adventureLastPersistedJson;
        private bool _adventureRecoveredBackup;
        private GameObject _adventureRoot;
        private GameObject _adventurePlayer;
        private GameObject _adventureJoanna;
        private GameObject _adventureKluska;
        private GameObject _adventureEntryDoor;
        private GameObject _adventureArchiveDoor;
        private GameObject _adventureArchiveFile;
        private CharacterController _adventureController;
        private Light _adventureFlashlight;
        private Animator _adventureDogAnimator;
        private LoboAdventureInteractable _adventureFocus;
        private readonly System.Collections.Generic.List<LoboAdventureInteractable> _adventureClueTargets =
            new System.Collections.Generic.List<LoboAdventureInteractable>();
        private Transform _adventureCameraOldParent;
        private Vector3 _adventureCameraOldPosition;
        private Quaternion _adventureCameraOldRotation;
        private float _adventureCameraOldFov;
        private float _adventureCameraOldNear;
        private float _adventureCameraOldFar;
        private CameraClearFlags _adventureCameraOldClear;
        private Color _adventureCameraOldBackground;
        private bool _adventureOldFog;
        private Color _adventureOldFogColor;
        private FogMode _adventureOldFogMode;
        private float _adventureOldFogDensity;
        private Color _adventureOldAmbient;
        private Color _adventureOldAmbientSky,_adventureOldAmbientEquator,_adventureOldAmbientGround;
        private AmbientMode _adventureOldAmbientMode;
        private bool _adventureOldCursorVisible;
        private CursorLockMode _adventureOldCursorLock;

        private VisualElement _adventureHud;
        private Label _adventureObjective;
        private Label _adventureClues;
        private Label _adventurePrompt;
        private Label _adventureStatus;
        private Label _adventureFrequencyLabel;
        private VisualElement _adventureModal;

        private GameObject _adventureCreateBlock(string name, Vector3 position, Vector3 scale,
            Color color, bool collider = true, PrimitiveType type = PrimitiveType.Cube)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(_adventureRoot.transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<Renderer>();
            if (renderer != null)
            {
                if (!_adventureMaterials.TryGetValue(color, out Material material))
                {
                    material = new Material(Shader.Find("Standard"));
                    material.color = color;
                    material.SetFloat("_Glossiness", .24f);
                    _adventureMaterials[color] = material;
                }
                // Primitive props and façade blocks must use the same adaptive surface
                // treatment as the grouped estate geometry, without extra renderers.
                ApplyEstateMaterialDetail(material,color);
                renderer.sharedMaterial = material;
                // Keep world-scale surface detail proportional on broad walkable slabs.
                // Property blocks leave the shared material, geometry and physics unchanged.
                if(type==PrimitiveType.Cube&&scale.y<=.45f&&scale.x>=1.8f&&scale.z>=1.8f&&
                    (collider||name.IndexOf("droga",StringComparison.OrdinalIgnoreCase)>=0))
                    ApplyWalkSurfaceDensity(renderer,material,scale);
                else if(type==PrimitiveType.Cube&&scale.y>=1.8f&&Mathf.Max(scale.x,scale.z)>=3.6f)
                    ApplyWalkSurfaceDensity(renderer,material,new Vector3(Mathf.Max(scale.x,scale.z),0,scale.y));
            }
            if (!collider)
            {
                MarkSmallDecoration(part,scale);
                var hit = part.GetComponent<Collider>();
                if (hit != null) {hit.enabled=false;Destroy(hit);}
            }
            return part;
        }

        private int _estateLevel,_estateResolution,_estateRequestedResolution,_previousResolution,_estateFrames;
        private int _estateSlow,_estateFast,_estateHeavyFrames;
        private float _estateWindow,_estateLastFps;
        private Light _estateSun;

        private void SetEstateResolution(int mode)
        {
            _estateResolution=mode;_refreshCells=true;
            #if UNITY_WEBGL && !UNITY_EDITOR
            LoboResizeSurface(mode);_viewportSampleFrame=-1;
            #endif
        }

        private static int ResolutionRank(int mode)=>mode==1?0:mode==0?1:mode;
        private static int ResolutionForRank(int rank)=>rank==0?1:rank==1?0:rank;
        private void RefreshEstateShadows()
        {
            int rank=ResolutionRank(_estateResolution);
            if(_estateSun!=null)_estateSun.shadows=IsCompactDevice?LightShadows.None:rank>=3?LightShadows.Soft:rank>=2?LightShadows.Hard:LightShadows.None;
            if(_adventureFlashlight!=null)_adventureFlashlight.shadows=rank>=3?LightShadows.Hard:LightShadows.None;
            RefreshAdventureDepthQuality();
        }
        private void UpdateEstateBudget()
        {
            if(_adventureRadioOpen || _adventureEnding || _shot!=Interlude.None || !Application.isFocused){
                _estateWindow=0;_estateFrames=0;return;
            }
            if(_estateFrames==0)_estateHeavyFrames=0;
            float dt=Time.unscaledDeltaTime;
            if(dt>.05f)_estateHeavyFrames++;
            _estateWindow+=dt;_estateFrames++;
            if(_estateFrames<6||_estateWindow<1.6f)return;
            int rank=ResolutionRank(_estateResolution),target=ResolutionRank(_estateRequestedResolution);
            bool compact=IsCompactDevice||(Application.targetFrameRate>0&&Application.targetFrameRate<=30);
            bool severe=LoboAdventureRules.HeavyMobileWindow(compact,rank,_estateFrames,_estateHeavyFrames,_estateWindow);
            if(!severe&&_estateWindow<4)return;
            float fps=_estateFrames/_estateWindow;_estateLastFps=fps;
            int change=severe?-1:LoboAdventureRules.EstateBudgetChange(fps,compact,ref _estateSlow,ref _estateFast);
            if(severe)_estateSlow=_estateFast=0;
            int next=Mathf.Clamp(rank+change,0,target);
            if(next!=rank){SetEstateResolution(ResolutionForRank(next));RefreshEstateShadows();}
            _estateWindow=0;_estateFrames=0;
        }

        // A compact game-cover menu, with the 3D street still visible around it.
        private bool _coverSplit;
        private Button FieldMenuButton(VisualElement parent,string text,System.Action callback,bool primary=false,string icon=null)
        {
            var button=new Button(()=>{_audio?.UnlockOnUserGesture();callback?.Invoke();});
            button.text=text;button.SetEnabled(!_busy);
            button.style.minHeight=44;button.style.flexShrink=1;button.style.minWidth=0;
            button.style.paddingTop=button.style.paddingBottom=7;button.style.paddingLeft=button.style.paddingRight=10;
            button.style.marginLeft=button.style.marginRight=0;button.style.marginTop=2;button.style.marginBottom=5;
            button.style.whiteSpace=WhiteSpace.Normal;button.style.fontSize=14;
            button.style.unityFontStyleAndWeight=FontStyle.Bold;button.style.unityTextAlign=TextAnchor.MiddleCenter;
            button.style.borderTopLeftRadius=button.style.borderTopRightRadius=button.style.borderBottomLeftRadius=button.style.borderBottomRightRadius=5;
            button.style.borderTopWidth=button.style.borderRightWidth=button.style.borderLeftWidth=1;button.style.borderBottomWidth=2;
            if(!string.IsNullOrEmpty(icon)){
                var texture=Resources.Load<Texture2D>("Art/Interface/"+icon);
                if(texture!=null){
                    var glyph=new Image{image=texture,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
                    glyph.style.position=Position.Absolute;glyph.style.left=8;glyph.style.width=20;glyph.style.height=20;
                    glyph.style.top=12;button.style.paddingLeft=34;button.Add(glyph);
                }
            }
            void Hover(bool over){
                // Derive hover from *current* selection, not from stale initial tab colors.
                bool selected=button.ClassListContains("field-selected");
                SetFieldButtonFace(button,selected,over);
            }
            button.EnableInClassList("field-selected",primary);SetFieldButtonFace(button,primary);
            button.RegisterCallback<PointerEnterEvent>(_=>Hover(true));
            button.RegisterCallback<PointerLeaveEvent>(_=>Hover(false));
            button.RegisterCallback<PointerDownEvent>(_=>{button.style.opacity=.84f;});
            button.RegisterCallback<PointerUpEvent>(_=>{button.style.opacity=1;Hover(false);});
            button.RegisterCallback<PointerCancelEvent>(_=>{button.style.opacity=1;Hover(false);});
            parent.Add(button);return button;
        }

        private void SetFieldButtonFace(Button button,bool selected,bool hover=false)
        {
            if(button==null)return;
            button.EnableInClassList("field-selected",selected);
            Color face=selected?FieldBrass:FieldCard;
            button.style.backgroundColor=hover?Color.Lerp(face,Color.white,.12f):face;
            button.style.color=selected?CoverInk:FieldText;
            Color edge=selected?new Color(1f,.89f,.64f):CoverBorder;
            button.style.borderTopColor=button.style.borderLeftColor=button.style.borderRightColor=edge;
            button.style.borderBottomColor=selected?new Color(.48f,.28f,.13f):new Color(.025f,.045f,.08f);
        }

        // Dark translucent chrome over the live estate. Keep the prologue colours separate.
        private static readonly Color CoverInk=new Color(.067f,.135f,.123f);
        private static readonly Color CoverPaper=new Color(.98f,.95f,.875f);
        private static readonly Color FieldNight=new Color(.027f,.061f,.108f,.965f);
        private static readonly Color FieldCard=new Color(.072f,.127f,.19f,.96f);
        private static readonly Color FieldBrass=new Color(1f,.735f,.31f);
        private static readonly Color FieldMint=new Color(.41f,.894f,.89f);
        private static readonly Color FieldText=new Color(.928f,.962f,1f);
        private static readonly Color CoverMuted=new Color(.67f,.76f,.847f);
        private static readonly Color CoverBorder=new Color(.18f,.31f,.42f);
        private static readonly Color PanelInset=new Color(.046f,.092f,.147f,.93f);
        private static readonly Color CoverBrick=new Color(.53f,.19f,.13f);

        private static void FieldIcon(VisualElement parent,string asset,Color tint,int size)
        {
            var texture=Resources.Load<Texture2D>("Art/Interface/"+asset);
            if(texture==null)return;
            var icon=new Image{image=texture,tintColor=tint,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
            icon.style.width=icon.style.height=size;icon.style.flexShrink=0;icon.style.marginRight=10;
            parent.Insert(0,icon);
        }

        // Leave the actual 3D camera running behind the drawer. Opacity keeps
        // existing scroll positions, layout and pointer geometry intact on return.
        private void HideBehindDrawer(VisualElement overlay)
        {
            var previous=new List<(VisualElement element,StyleFloat opacity)>();
            foreach(var item in _root.Children()){
                if(item==overlay)continue;
                previous.Add((item,item.style.opacity));item.style.opacity=0;
            }
            overlay.RegisterCallback<DetachFromPanelEvent>(evt=>{
                if(evt.target!=overlay)return;
                foreach(var item in previous)item.element.style.opacity=item.opacity;
            });
        }
        private VisualElement _fieldSettingsOverlay;
        private bool _adventureOptionsOpen;

        private Label CoverLabel(VisualElement parent,string text,float size,Color color,bool bold=false)
        {
            var label=new Label(text);label.style.fontSize=size;label.style.color=color;
            label.style.whiteSpace=WhiteSpace.Normal;label.style.flexShrink=1;label.style.minWidth=0;
            label.style.marginLeft=label.style.marginRight=0;label.style.marginTop=label.style.marginBottom=2;
            if(bold)label.style.unityFontStyleAndWeight=FontStyle.Bold;
            parent.Add(label);return label;
        }

        private void SetCoverButtonFace(Button button,bool selected,bool hover=false)
        {
            button.EnableInClassList("cover-active",selected);
            if(button.ClassListContains("field-tab")){
                button.style.backgroundColor=selected?FieldCard:hover?PanelInset:Color.clear;
                button.style.color=selected?FieldMint:FieldText;
                button.style.borderTopWidth=button.style.borderLeftWidth=button.style.borderRightWidth=0;
                button.style.borderBottomWidth=selected?3:1;
                button.style.borderBottomColor=selected?FieldMint:CoverBorder;
                return;
            }
            if(_screen!="adventure-intro"){
                SetFieldButtonFace(button,selected,hover);
                button.style.borderBottomWidth=selected?3:2;
                return;
            }
            Color bg=selected?CoverBrick:new Color(.93f,.90f,.80f);
            button.style.backgroundColor=hover?Color.Lerp(bg,Color.white,.12f):bg;
            button.style.color=selected?Color.white:CoverInk;
            button.style.borderTopColor=button.style.borderBottomColor=button.style.borderLeftColor=button.style.borderRightColor=selected?CoverBrick:CoverBorder;
        }

        private Button CoverButton(VisualElement parent,string text,System.Action action,bool selected=false)
        {
            var b=new Button(()=>{_audio?.UnlockOnUserGesture();action?.Invoke();}){text=text};
            b.style.minHeight=44;b.style.minWidth=0;b.style.flexShrink=1;b.style.marginLeft=b.style.marginRight=0;b.style.marginTop=3;b.style.marginBottom=3;
            b.style.paddingLeft=b.style.paddingRight=10;b.style.paddingTop=b.style.paddingBottom=8;
            b.style.fontSize=14;b.style.whiteSpace=WhiteSpace.Normal;b.style.unityFontStyleAndWeight=FontStyle.Bold;b.style.unityTextAlign=TextAnchor.MiddleCenter;
            b.style.borderTopWidth=b.style.borderBottomWidth=b.style.borderLeftWidth=b.style.borderRightWidth=1;
            b.style.borderTopLeftRadius=b.style.borderTopRightRadius=b.style.borderBottomLeftRadius=b.style.borderBottomRightRadius=6;
            SetCoverButtonFace(b,selected);
            b.RegisterCallback<PointerEnterEvent>(_=>SetCoverButtonFace(b,b.ClassListContains("cover-active"),true));
            b.RegisterCallback<PointerLeaveEvent>(_=>SetCoverButtonFace(b,b.ClassListContains("cover-active")));
            parent.Add(b);return b;
        }

        private static void LoadAdventureReducedMotion(LoboUnityShell shell)
        {
            // New Adventure-only default. Explicit choices survive restarts;
            // other modes keep their own existing lobo.still preference.
            shell._motionReduced=PlayerPrefs.GetInt("lobo.adventure.motion_reduced",1)==1;
        }

        private void DrawAdventureEntry(VisualElement parent)
        {
            var layout=new VisualElement();layout.style.flexDirection=FlexDirection.Column;layout.style.marginBottom=6;parent.Add(layout);
            // Frame the live estate between the title and the action dock.
            var cover=new VisualElement();cover.style.height=320;cover.style.flexShrink=0;cover.style.justifyContent=Justify.FlexStart;cover.style.paddingLeft=cover.style.paddingRight=13;cover.style.paddingTop=10;cover.style.paddingBottom=10;layout.Add(cover);
            var heading=new VisualElement();heading.style.alignSelf=Align.FlexStart;heading.style.maxWidth=Length.Percent(96);
            heading.style.paddingLeft=heading.style.paddingRight=14;heading.style.paddingTop=10;heading.style.paddingBottom=12;
            heading.style.backgroundColor=new Color(.02f,.045f,.09f,.77f);heading.style.borderLeftWidth=3;heading.style.borderLeftColor=FieldBrass;cover.Add(heading);
            // The timestamp now belongs in the masthead: a second lower ribbon
            // previously crossed Kluska in the 390×844 mobile frame.
            CoverLabel(heading,"WROCŁAW · BULWAR IKARA · 21:15",11,FieldBrass,true);
            var wordmark=CoverLabel(heading,"LOBO",25,FieldMint,true);wordmark.style.marginBottom=0;
            var name=CoverLabel(heading,"Dwie godziny\npo bułkach",39,CoverPaper,true);name.style.marginBottom=0;

            // Keep the investigation actions below the actors on narrow screens.
            var dock=new VisualElement();dock.style.backgroundColor=FieldNight;dock.style.paddingLeft=dock.style.paddingRight=14;dock.style.paddingTop=12;dock.style.paddingBottom=12;dock.style.flexShrink=0;dock.style.borderTopWidth=3;dock.style.borderTopColor=FieldBrass;dock.style.borderBottomLeftRadius=dock.style.borderBottomRightRadius=6;layout.Add(dock);
            var saved=LoadAdventureProgress();bool inProgress=saved!=null&&!LoboAdventureRules.CampaignFinished(saved);
            bool ready=LoadAdventureCharacter("Joanna")!=null&&LoadAdventureCharacter("Kluska")!=null;

            var dockTitle=CoverLabel(dock,inProgress?"Ostatni trop":"Zaginięcie Piotra",22,FieldText,true);
            var dockCopy=CoverLabel(dock,inProgress?LoboAdventureRules.Objective(saved):"Piotr wyszedł tylko po pieczywo. Telefon milczy. Osiedle ma własną wersję wydarzeń.",13,FieldMint);dockCopy.style.marginBottom=8;
            if(_adventureRecoveredBackup&&saved!=null)CoverLabel(dock,"Zapis odczytany z kopii zapasowej.",12,FieldBrass,true);
            if(ready){
                if(inProgress){
                    var resume=CoverButton(dock,"GRAJ DALEJ",()=>EnterAdventure(true),true);resume.style.minHeight=49;resume.style.fontSize=17;
                    #if UNITY_WEBGL && !UNITY_EDITOR
                    resume.schedule.Execute(()=>{if(_screen!="adventure-menu")return;var point=ControlTarget(resume);if(point.x>0)LoboWebAdventureResume(point.x,point.y);}).Every(250);
                    #endif
                }
                var start=CoverButton(dock,saved!=null?"NOWA PRZYGODA":"ROZPOCZNIJ PRZYGODĘ",()=>{if(inProgress)ConfirmNewAdventure();else ShowAdventureIntro();},!inProgress);
                start.style.minHeight=inProgress?44:49;start.style.fontSize=inProgress?14:17;PublishAdventureStart(layout,start);
            }else CoverLabel(dock,"Brakuje modeli bohaterów. Nie można rozpocząć gry.",13,FieldBrass,true);

            var actions=new VisualElement();actions.style.flexDirection=FlexDirection.Row;actions.style.marginTop=3;dock.Add(actions);
            var film=CoverButton(actions,"FILM WSTĘPNY",BeginAdventureTrailer);
            var options=CoverButton(actions,"USTAWIENIA",OpenAdventureSettings);
            var more=CoverButton(actions,saved!=null?"POSTĘP":"O GRZE",()=>{});
            void Shortcut(Button button,string symbol){
                button.style.flexGrow=1;button.style.flexBasis=0;button.style.marginLeft=2;button.style.marginRight=2;
                button.style.paddingLeft=button.style.paddingRight=1;button.style.fontSize=11;
                button.style.paddingTop=31;button.style.minHeight=59;button.style.paddingBottom=5;
                FieldIcon(button,symbol,FieldMint,20);
                if(button.childCount==0)return;
                var icon=button[0];icon.style.position=Position.Absolute;icon.style.top=7;
                icon.style.left=Length.Percent(50);icon.style.marginLeft=-10;
            }
            Shortcut(film,"player-play");Shortcut(options,"settings");Shortcut(more,"database");
            var details=new VisualElement();details.style.display=DisplayStyle.None;details.style.backgroundColor=FieldCard;details.style.paddingLeft=details.style.paddingRight=8;details.style.paddingTop=details.style.paddingBottom=6;dock.Add(details);
            // Register one independent click action; no state is lost by expanding.
            more.clicked+=()=>{
                bool shown=details.style.display.value==DisplayStyle.Flex;
                details.style.display=shown?DisplayStyle.None:DisplayStyle.Flex;
                more.text=shown?(saved!=null?"POSTĘP":"O GRZE"):"ZWIŃ";
            };
            if(saved!=null){
                int clues=0;for(int bit=0;bit<5;bit++)if((saved.estateClues&(1<<bit))!=0)clues++;
                CoverLabel(details,"Tropy "+clues+"/5 · Zadania "+LoboAdventureRules.TotalSideQuestsDone(saved)+"/"+LoboAdventureRules.SideQuestCount,13,FieldText,true);
                CoverLabel(details,"Krasnale "+LoboAdventureRules.TotalDwarvesFound(saved)+"/4 · Sekrety "+LoboAdventureRules.TotalDiscoveries(saved)+"/"+LoboAdventureRules.DiscoveryCount,12,FieldMint);

            }else CoverLabel(details,"Piotr wyszedł po pieczywo. Joanna rozpoczyna dochodzenie z Kluską. Eksploruj, rozmawiaj i odkrywaj sekrety.",13,FieldText);
            _coverSplit=LoboAdventureUiRules.WideCover(NW,NH);
            float lastCoverW=0,lastCoverH=0;
            void RefreshCoverLayout(){
                float w=layout.resolvedStyle.width;if(float.IsNaN(w)||w<10||Mathf.Abs(lastCoverW-w)<.5f&&Mathf.Abs(lastCoverH-NH)<.5f)return;
                lastCoverW=w;lastCoverH=NH;
                bool wide=LoboAdventureUiRules.WideCover(w,NH);_coverSplit=wide;
                layout.style.flexDirection=wide?FlexDirection.Row:FlexDirection.Column;
                cover.style.width=Length.Percent(wide?57:100);dock.style.width=Length.Percent(wide?43:100);
                cover.style.height=LoboAdventureUiRules.CoverHeight(NH,wide);
                // Spend spare height on the actors, without hiding actions on short phones.
                layout.style.minHeight=wide?0:Mathf.Max(0,NH-90);
                cover.style.flexGrow=wide?0:1;
                dock.style.justifyContent=wide?Justify.Center:Justify.FlexStart;
                // Portrait already has LOBO in its navbar. Repeating the wordmark
                // costs an entire line and covered Joanna’s face in the actual capture.
                wordmark.style.display=wide?DisplayStyle.Flex:DisplayStyle.None;
                wordmark.style.fontSize=30;
                heading.style.paddingTop=wide?10:7;heading.style.paddingBottom=wide?12:7;
                name.style.fontSize=wide?44:w<340?27:32;
                dockTitle.style.fontSize=wide?26:w<340?18:22;
                dockCopy.style.fontSize=wide?15:13;
            }
            layout.RegisterCallback<GeometryChangedEvent>(_=>RefreshCoverLayout());
            // Canvas height can change without altering the scroll content width.
            layout.schedule.Execute(RefreshCoverLayout).Every(250);
        }

        private void ConfirmNewAdventure()
        {
            var overlay=new VisualElement();overlay.style.position=Position.Absolute;overlay.style.left=overlay.style.right=overlay.style.top=overlay.style.bottom=0;
            overlay.style.backgroundColor=new Color(.055f,.095f,.075f,.87f);overlay.style.alignItems=Align.Center;overlay.style.justifyContent=Justify.Center;_root.Add(overlay);
            var prompt=new VisualElement();prompt.style.width=Length.Percent(89);prompt.style.maxWidth=400;prompt.style.backgroundColor=FieldNight;
            prompt.style.paddingLeft=prompt.style.paddingRight=18;prompt.style.paddingTop=prompt.style.paddingBottom=16;overlay.Add(prompt);
            CoverLabel(prompt,"Rozpocząć od nowa?",22,FieldText,true);
            CoverLabel(prompt,"Po rozpoczęciu nowej gry dotychczasowe śledztwo zostanie zastąpione.",14,CoverMuted);
            CoverButton(prompt,"ZACHOWAJ ZAPIS",()=>overlay.RemoveFromHierarchy());
            CoverButton(prompt,"NOWA PRZYGODA",()=>{overlay.RemoveFromHierarchy();ShowAdventureIntro();},true);
        }

        private void BeginAdventureTrailer()
        {
            if(!_adventureActive&&_screen=="adventure-menu")ShowAdventureIntro(true);
        }

        private void OpenAdventureSettings()
        {
            if(_fieldSettingsOverlay!=null)return;
            bool inGame=_adventureActive;
            if(inGame&&(_adventureRadioOpen||_adventureEnding||_shot!=Interlude.None))return;
            if(!inGame&&_screen!="adventure-menu")return;
            if(inGame){CancelAmbientConversation();ResetAdventureTouch();NightVoice();_adventureOptionsOpen=true;_adventureRadioOpen=true;}
            var overlay=_fieldSettingsOverlay=new VisualElement();overlay.style.position=Position.Absolute;overlay.style.left=overlay.style.right=overlay.style.top=overlay.style.bottom=0;
            overlay.style.backgroundColor=new Color(.006f,.02f,.05f,.09f);
            _root.Add(overlay);HideBehindDrawer(overlay);
            if(inGame)_adventureModal=overlay;
            var sheet=new VisualElement();sheet.style.minHeight=0;sheet.style.flexShrink=0;
            sheet.style.backgroundColor=new Color(FieldNight.r,FieldNight.g,FieldNight.b);
            sheet.style.paddingLeft=sheet.style.paddingRight=14;
            sheet.style.paddingTop=sheet.style.paddingBottom=10;
            sheet.style.borderTopColor=FieldMint;sheet.style.borderLeftColor=CoverBorder;
            overlay.Add(sheet);
            // Give the existing world camera exactly the visible part of the panel.
            // Framing and scene culling now match the preview, also in reduced motion.
            var preview=_office;
            var original=preview!=null?preview.rect:new Rect(0,0,1,1);
            overlay.RegisterCallback<DetachFromPanelEvent>(evt=>{
                if(evt.target==overlay&&preview!=null)preview.rect=original;
            });
            void SizeDrawer(float w,float h){
                if(w<1||h<1)return;
                bool side=w>h*1.12f&&w>=550;
                overlay.style.alignItems=side?Align.FlexEnd:Align.Center;
                overlay.style.justifyContent=side?Justify.Center:Justify.FlexEnd;
                float panelWidth=side?Mathf.Clamp(w*.47f,338,512):w;
                float panelHeight=side?h:Mathf.Min(h*.76f,Mathf.Clamp(h*.66f,365,670));
                sheet.style.width=panelWidth;sheet.style.height=panelHeight;
                sheet.style.borderTopWidth=side?0:2;sheet.style.borderLeftWidth=side?2:0;
                if(preview==null)return;
                // Keep a small overlap below the opaque edge for rounding and safe areas.
                float share=side?Mathf.Clamp01((w-panelWidth+3)/w):Mathf.Clamp01((h-panelHeight+3)/h);
                preview.rect=side?new Rect(original.x,original.y,original.width*share,original.height)
                    :new Rect(original.x,original.yMax-original.height*share,original.width,original.height*share);
            }
            SizeDrawer(NW,NH);
            overlay.RegisterCallback<GeometryChangedEvent>(evt=>SizeDrawer(evt.newRect.width,evt.newRect.height));
            var header=new VisualElement();header.style.flexDirection=FlexDirection.Row;header.style.alignItems=Align.Center;sheet.Add(header);
            var brand=new VisualElement();brand.style.flexGrow=1;brand.style.minWidth=0;header.Add(brand);
            header.style.flexShrink=0;
            FieldIcon(header,"settings",FieldMint,27);
            CoverLabel(brand,"Ustawienia",21,FieldText,true);
            CoverLabel(brand,"Automatyczny zapis",11,CoverMuted);
            var close=CoverButton(header,inGame?"WZNÓW":"WRÓĆ",CloseAdventureSettings,true);close.style.minWidth=78;close.style.flexShrink=0;
            var tabs=new VisualElement();tabs.style.flexDirection=FlexDirection.Row;tabs.style.flexShrink=0;tabs.style.marginTop=4;tabs.style.marginBottom=6;sheet.Add(tabs);
            var scroll=new ScrollView(ScrollViewMode.Vertical);scroll.style.flexGrow=1;scroll.style.minHeight=0;scroll.verticalScrollerVisibility=ScrollerVisibility.Hidden;sheet.Add(scroll);
            string[] names=new[]{"Obraz","Dźwięk","Kamera","Gra"};var buttons=new Button[names.Length];
            void Select(int tab){
                for(int i=0;i<buttons.Length;i++)if(buttons[i]!=null)SetCoverButtonFace(buttons[i],i==tab);
                scroll.Clear();DrawAdventureOptionsPage(scroll,tab);scroll.scrollOffset=Vector2.zero;
            }
            for(int i=0;i<names.Length;i++){int index=i;buttons[i]=CoverButton(tabs,names[i],()=>Select(index),i==0);buttons[i].AddToClassList("field-tab");buttons[i].style.flexGrow=1;buttons[i].style.flexBasis=0;buttons[i].style.paddingLeft=buttons[i].style.paddingRight=2;buttons[i].style.fontSize=12;buttons[i].style.marginLeft=buttons[i].style.marginRight=2;}
            Select(0);
        }

        private void CloseAdventureSettings()
        {
            if(_fieldSettingsOverlay==null)return;
            _fieldSettingsOverlay.RemoveFromHierarchy();_fieldSettingsOverlay=null;
            if(_adventureOptionsOpen){_adventureOptionsOpen=false;_adventureRadioOpen=false;_adventureModal=null;ResetAdventureTouch();UpdateAdventureHud();}
        }

        private VisualElement CoverOption(VisualElement parent,string title,string hint)
        {
            var item=new VisualElement();item.style.paddingTop=item.style.paddingBottom=9;item.style.paddingLeft=item.style.paddingRight=10;item.style.flexShrink=0;item.style.marginBottom=6;
            item.style.backgroundColor=PanelInset;item.style.borderLeftWidth=2;item.style.borderLeftColor=CoverBorder;parent.Add(item);
            CoverLabel(item,title,15,FieldText,true);CoverLabel(item,hint,12,CoverMuted);return item;
        }

        private void CoverSwitch(VisualElement parent,string title,string hint,bool current,System.Action<bool> change)
        {
            var row=new VisualElement();row.style.flexDirection=FlexDirection.Row;row.style.alignItems=Align.Center;
            row.style.paddingTop=row.style.paddingBottom=8;row.style.paddingLeft=row.style.paddingRight=10;row.style.marginBottom=6;row.style.backgroundColor=PanelInset;row.style.borderLeftWidth=2;row.style.borderLeftColor=CoverBorder;row.style.flexShrink=0;parent.Add(row);
            var copy=new VisualElement();copy.style.flexGrow=1;copy.style.minWidth=0;copy.style.paddingRight=7;row.Add(copy);
            CoverLabel(copy,title,14,FieldText,true);CoverLabel(copy,hint,12,CoverMuted);
            bool state=current;Button toggle=null;
            toggle=CoverButton(row,state?"WŁ.":"WYŁ.",()=>{state=!state;change(state);toggle.text=state?"WŁ.":"WYŁ.";SetCoverButtonFace(toggle,state);},state);
            toggle.style.width=68;toggle.style.flexShrink=0;
        }

        private void CoverStepper(VisualElement parent,string title,string hint,float initial,float min,float max,float step,System.Func<float,string> format,System.Action<float> change)
        {
            var item=CoverOption(parent,title,hint);var row=new VisualElement();row.style.flexDirection=FlexDirection.Row;row.style.alignItems=Align.Center;item.Add(row);
            float value=initial;Button minus=null,plus=null;var center=new VisualElement();center.style.flexGrow=1;center.style.minWidth=0;
            var label=CoverLabel(center,format(value),17,FieldText,true);label.style.unityTextAlign=TextAnchor.MiddleCenter;
            var track=new VisualElement();track.style.height=4;track.style.backgroundColor=CoverBorder;track.style.marginLeft=track.style.marginRight=8;center.Add(track);
            var fill=new VisualElement();fill.style.height=4;fill.style.backgroundColor=FieldMint;track.Add(fill);
            void Update(){label.text=format(value);fill.style.width=Length.Percent(100*Mathf.Clamp01((value-min)/Mathf.Max(.001f,max-min)));minus.SetEnabled(value>min+.001f);plus.SetEnabled(value<max-.001f);}
            void Step(int direction){value=LoboControlPolicy.Step(value,min,max,step,direction);change(value);Update();}
            minus=CoverButton(row,"-",()=>Step(-1));minus.style.width=44;minus.style.flexShrink=0;row.Add(center);
            plus=CoverButton(row,"+",()=>Step(1));plus.style.width=44;plus.style.flexShrink=0;Update();
        }

        private void CoverQualityChoices(VisualElement panel)
        {
            var block=CoverOption(panel,"Profil grafiki","Rozdzielczość dopasuje się do płynności. Nowe tekstury po ponownym wejściu.");
            string[] labels=IsCompactDevice?new[]{"Wydajny","Zbalansowany","Wysoki"}:new[]{"Wydajny","Zbalansowany","Wysoki","Ultra"};
            string[] desc={"Lżejsze cienie i najwyższa płynność.","Równowaga detali i płynności.","Ostrzejszy obraz i dokładniejsze cienie.", "Najwyższy dostępny profil PC; wymaga sprawnej karty graficznej."};
            int selected=Mathf.Clamp(PlayerPrefs.GetInt("lobo.adventure.graphics",1),0,labels.Length-1);var buttons=new Button[labels.Length];
            var profiles=new VisualElement();profiles.style.flexDirection=FlexDirection.Row;profiles.style.flexWrap=Wrap.Wrap;profiles.style.marginTop=4;block.Add(profiles);
            var note=CoverLabel(block,desc[selected],12,FieldMint,true);note.style.marginTop=5;
            Label applied=null;
            string ActiveSample(){
                int actual=Mathf.Clamp(ResolutionRank(_estateResolution),0,labels.Length-1);
                return "Rzeczywista jakość: "+labels[actual]+(actual<selected?" · adaptacja":"")+"\nBufor obrazu Unity: "+Screen.width+" × "+Screen.height+" px\n"+
                    (_estateLastFps>0?"Pomiar z ostatniego okna rozgrywki: "+(_estateLastFps<1?"poniżej 1":Mathf.RoundToInt(_estateLastFps).ToString())+" kl./s":"Pomiar rozpocznie się w trakcie rozgrywki.");
            }
            for(int i=0;i<labels.Length;i++){
                int index=i;buttons[i]=CoverButton(profiles,labels[i],()=>{selected=index;for(int j=0;j<buttons.Length;j++)if(buttons[j]!=null)SetCoverButtonFace(buttons[j],j==selected);note.text=desc[selected];ApplyFieldGraphics(index);if(applied!=null)applied.text=ActiveSample();},i==selected);buttons[i].style.width=Length.Percent(labels.Length==3?(i==1?38:27):47);buttons[i].style.flexGrow=1;buttons[i].style.marginRight=2;buttons[i].style.marginLeft=2;buttons[i].style.paddingLeft=buttons[i].style.paddingRight=3;buttons[i].style.fontSize=12;
            }
            if(_adventureActive){
                applied=CoverLabel(block,ActiveSample(),12,CoverMuted);
                applied.style.backgroundColor=FieldNight;applied.style.paddingLeft=applied.style.paddingRight=6;applied.style.paddingTop=applied.style.paddingBottom=5;
                applied.schedule.Execute(()=>{if(applied.panel!=null){string sample=ActiveSample();if(sample!=applied.text)applied.text=sample;}}).Every(500);
            }
        }

        private void ApplyFieldGraphics(int quality)
        {
            PlayerPrefs.SetInt("lobo.adventure.graphics",quality);PlayerPrefs.Save();
            if(!_adventureActive)return;
            int rank=Mathf.Clamp(quality,0,IsCompactDevice?2:3);_estateRequestedResolution=rank==0?1:rank==1?0:rank;
            _estateFrames=0;_estateSlow=_estateFast=0;_estateWindow=_estateLastFps=0;SetEstateResolution(_estateRequestedResolution);RefreshEstateShadows();
        }
        private void DrawAdventureOptionsPage(VisualElement panel,int page)
        {
            if(page==0){
                CoverQualityChoices(panel);
                CoverSwitch(panel,"Większy tekst","Cel, podpowiedzi i rozmowy.",PlayerPrefs.GetInt("lobo.adventure.largeText",0)==1,on=>{PlayerPrefs.SetInt("lobo.adventure.largeText",on?1:0);PlayerPrefs.Save();_captionBoost=on?2:0;if(_adventureObjective!=null)_adventureObjective.style.fontSize=14+_captionBoost;if(_adventurePrompt!=null)_adventurePrompt.style.fontSize=14+_captionBoost;if(_adventureStatus!=null)_adventureStatus.style.fontSize=15+_captionBoost;});
            }else if(page==1){
                CoverSwitch(panel,"Efekty dźwiękowe","Kroki, szczeknięcia, sygnały i odgłosy interakcji.",_sfxEnabled,on=>{_sfxEnabled=on;PlayerPrefs.SetInt("lobo.sfx",on?1:0);PlayerPrefs.Save();UpdateAudioConfig();});
                CoverSwitch(panel,"Polski lektor","Odtwarza przygotowane nagrania i narrację. Brak nagrania pozostaje tekstem. Wyłączenie zatrzymuje głos.",_settings.audioEnabled,on=>{_settings.audioEnabled=on;PlayerPrefs.SetInt("lobo.voice",on?1:0);PlayerPrefs.Save();if(!on){_tts?.Stop();NightVoice();}});
                CoverSwitch(panel,"Tylko napisy","Pozostawia tekst rozmów i scen, bez narracji głosowej.",_settings.subtitlesOnly,on=>{_settings.subtitlesOnly=on;PlayerPrefs.SetInt("lobo.captions",on?1:0);PlayerPrefs.Save();if(on){_tts?.Stop();NightVoice();}});
                CoverStepper(panel,"Głośność lektora","Reguluje głos postaci i narratora, nie efekty świata.",_narrationVolume,0,1,.1f,v=>Mathf.RoundToInt(v*100)+"%",v=>{_narrationVolume=v;PlayerPrefs.SetFloat("lobo.narration_vol",v);PlayerPrefs.Save();_tts?.ApplyPlaybackSettings(v,_settings.speechRate);if(v<=0)NightVoice();});
                CoverStepper(panel,"Głośność efektów","Reguluje dźwięki otoczenia i sygnały interakcji.",_settings.sfxVolume,0,1,.1f,v=>Mathf.RoundToInt(v*100)+"%",v=>{_settings.sfxVolume=v;PlayerPrefs.SetFloat("lobo.sfx_vol",v);PlayerPrefs.Save();UpdateAudioConfig();});
                CoverStepper(panel,"Tempo dialogów","Zmienia szybkość lektora w rozgrywce; filmowa zapowiedź zachowuje zsynchronizowane tempo.",_settings.speechRate,.75f,1.35f,.05f,v=>v.ToString("0.00")+"×",v=>{_settings.speechRate=v;PlayerPrefs.SetFloat("lobo.narration_rate",v);PlayerPrefs.Save();_tts?.ApplyPlaybackSettings(_narrationVolume,v);});
            }else if(page==2){
                CoverSwitch(panel,"Ogranicz ruch kamery","Domyślnie włączone. Mniej kołysania, automatycznych ruchów i efektów kamery podczas gry i scen.",_motionReduced,on=>{_motionReduced=on;PlayerPrefs.SetInt("lobo.adventure.motion_reduced",on?1:0);PlayerPrefs.Save();});
                CoverStepper(panel,"Czułość kamery","Określa szybkość obracania widoku myszą lub drążkiem.",_adventureCameraSensitivity,.5f,2f,.1f,v=>v.ToString("0.0")+"×",v=>{_adventureCameraSensitivity=v;PlayerPrefs.SetFloat("lobo.adventure.camera_sensitivity",v);PlayerPrefs.Save();});
                CoverStepper(panel,"Odległość od postaci","Większa daje szerszy widok otoczenia i Kluski.",_adventureCameraDistance,3.2f,5.8f,.2f,v=>v.ToString("0.0")+" m",v=>{_adventureCameraDistance=v;PlayerPrefs.SetFloat("lobo.adventure.camera_distance",v);PlayerPrefs.Save();});
                CoverSwitch(panel,"Płynne prowadzenie","Wygładza podążanie kamery za Joanną. Wyłączenie daje szybszą reakcję.",_adventureCameraSmooth,on=>{_adventureCameraSmooth=on;PlayerPrefs.SetInt("lobo.adventure.camera_smooth",on?1:0);PlayerPrefs.Save();});
                CoverSwitch(panel,"Odwróć oś pionową","Odwraca kierunek patrzenia w górę i w dół podczas przesuwania kamery.",_adventureInvertLookY,on=>{_adventureInvertLookY=on;PlayerPrefs.SetInt("lobo.adventure.invert_y",on?1:0);PlayerPrefs.Save();});
            }else{
                CoverSwitch(panel,"Podpowiedzi Kluski","Ślady łap, kierunek marszu i większy zasięg wykrywania tropów.",_adventureClueHints,on=>{_adventureClueHints=on;if(!on)ClearPawTrail();PlayerPrefs.SetInt("lobo.adventure.dog_hints",on?1:0);PlayerPrefs.Save();});
                CoverOption(panel,"Sterowanie PC","WASD: ruch · Shift: bieg · prawy przycisk myszy: kamera · E: interakcja · Q: zmień cel · I: torba · J: sprawy w toku · K: Kluska · M: mapa · F: latarka · Esc: ustawienia.");
                CoverOption(panel,"Sterowanie dotykowe","Lewy drążek: ruch. Prawy drążek: kamera. Przyciski akcji pojawiają się przy dostępnych obiektach.");
            }
        }

        private static LoboAdventureProgress TryReadAdventureSave(string json)
        {
            if(string.IsNullOrWhiteSpace(json)||json.Length>65536||json.IndexOf("\"version\"",StringComparison.Ordinal)<0||json.IndexOf("\"playerZ\"",StringComparison.Ordinal)<0)return null;
            try{
                var state=JsonUtility.FromJson<LoboAdventureProgress>(json);
                return LoboAdventureRules.ValidAdventureSnapshot(state)?state:null;
            }catch(Exception){return null;}
        }
        private LoboAdventureProgress LoadAdventureProgress()
        {
            _adventureRecoveredBackup=false;
            var state=TryReadAdventureSave(PlayerPrefs.GetString(AdventureSaveKey,""));
            if(state!=null)return state;
            if(LoboAdventureRules.TryDecodeSaveBackup(PlayerPrefs.GetString(LoboAdventureRules.BackupSaveKey,""),out var backup)){
                state=TryReadAdventureSave(backup);_adventureRecoveredBackup=state!=null;
            }
            return state;
        }

        private void SaveAdventureProgress()
        {
            if (!_adventureActive || _adventureProgress == null || _adventurePlayer == null) return;
            Vector3 p = _adventurePlayer.transform.localPosition;
            bool cellar=!_adventureProgress.finaleStarted&&LoboAdventureRules.InIkar15(p.x,p.z);
            if(p.y<-.6f&&!cellar){p=_adventureSafeGround;cellar=LoboAdventureRules.InIkar15(p.x,p.z);}
            float limit=LoboAdventureRules.AdventureSaveXLimit(p.z,_adventureProgress.finaleStarted);
            _adventureProgress.playerX = cellar||LoboAdventureRules.InRanch(p.x,p.z)||(!_adventureProgress.finaleStarted&&_adventureProgress.kryptaOpen&&LoboAdventureRules.InKrypta(p.x,p.z))?p.x:Mathf.Clamp(p.x,-limit,limit);
            _adventureProgress.playerY = cellar?LoboAdventureRules.Ikar15Floor(p.x):p.z < -148 ? Mathf.Clamp(p.y,0,1.18f) : 0f;
            _adventureProgress.playerZ = _adventureProgress.finaleStarted
                ? Mathf.Clamp(p.z,LoboAdventureRules.FinaleMinZ,LoboAdventureRules.FinaleMaxZ)
                : Mathf.Clamp(p.z,LoboAdventureRules.EstateWorldMinZ,8.2f);
            _adventureProgress.playerYaw = _adventureYaw;
            if(LoboAdventureMapRules.IsCase(_adventureProgress.atlasGuide)&&LoboAdventureMapRules.CaseStep(_adventureProgress,_adventureProgress.atlasGuide).District==null){
                _adventureProgress.atlasGuide="";
                UpdateAdventureHud();
            }
            string json=JsonUtility.ToJson(_adventureProgress);
            _adventureSaveAt=Time.unscaledTime;
            if(string.Equals(json,_adventureLastPersistedJson,StringComparison.Ordinal)&&PlayerPrefs.HasKey(AdventureSaveKey)&&PlayerPrefs.HasKey(LoboAdventureRules.BackupSaveKey))return;
            // Store a validated copy of the exact current generation. Starting a
            // new game writes both keys together, never restoring an old campaign.
            PlayerPrefs.SetString(LoboAdventureRules.BackupSaveKey,LoboAdventureRules.EncodeSaveBackup(json));
            PlayerPrefs.SetString(AdventureSaveKey,json);
            PlayerPrefs.Save();
            _adventureLastPersistedJson=json;
        }

        private void EnterAdventure(bool resume)
        {
            if (_adventureActive) return;
            var joannaPrefab = LoadAdventureCharacter("Joanna");
            var kluskaPrefab = LoadAdventureCharacter("Kluska");
            if (joannaPrefab == null || kluskaPrefab == null)
            {
                _status = "Brak modeli 3D Joanny lub Kluski. Przygotuj je w Unity Editor.";
                ShowAdventureMenu();
                return;
            }

            // The menu set is only a backdrop. Release its models before creating the playable world.
            ClearAdventureMenuScene();
            LoadAdventureReducedMotion(this);
            _tts?.Stop();
            _audio?.StopAll();
            ReleaseFieldScene();
            _adventureProgress = resume ? LoadAdventureProgress() : null;
            _adventureLastPersistedJson=null;
            bool oldSave=_adventureProgress!=null && !LoboAdventureRules.CampaignFinished(_adventureProgress);
            if (_adventureProgress == null || LoboAdventureRules.CampaignFinished(_adventureProgress))
                _adventureProgress = new LoboAdventureProgress();
            LoboAdventureRules.InitializeEstate(_adventureProgress,oldSave);
            // Adventure is an exploration game. Existing saves remain readable.
            _adventureProgress.combatInitialized = false;
            // A completed station chapter is not permission to leave the estate.
            // Legacy saves retain their position and may finish optional investigations.

            _adventureOldFog = RenderSettings.fog;
            _adventureOldFogColor = RenderSettings.fogColor;
            _adventureOldFogMode = RenderSettings.fogMode;
            _adventureOldFogDensity = RenderSettings.fogDensity;
            _adventureOldAmbient = RenderSettings.ambientLight;
            _adventureOldAmbientSky=RenderSettings.ambientSkyColor;
            _adventureOldAmbientEquator=RenderSettings.ambientEquatorColor;
            _adventureOldAmbientGround=RenderSettings.ambientGroundColor;
            _adventureOldAmbientMode = RenderSettings.ambientMode;
            _adventureOldCursorVisible = Cursor.visible;
            _adventureOldCursorLock = Cursor.lockState;

            if (_office == null) _office = Camera.main;
            if (_office != null)
            {
                _adventureCameraOldParent = _office.transform.parent;
                _adventureCameraOldPosition = _office.transform.position;
                _adventureCameraOldRotation = _office.transform.rotation;
                _adventureCameraOldFov = _office.fieldOfView;
                _adventureCameraOldNear = _office.nearClipPlane;
                _adventureCameraOldFar = _office.farClipPlane;
                _adventureCameraOldClear=_office.clearFlags;_adventureCameraOldBackground=_office.backgroundColor;
            }

            _estateLevel=Mathf.Clamp(PlayerPrefs.GetInt("lobo.adventure.graphics",1),0,IsCompactDevice?2:3);
            _adventureCameraSensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("lobo.adventure.camera_sensitivity",1f),.5f,2f);
            _adventureCameraDistance=Mathf.Clamp(PlayerPrefs.GetFloat("lobo.adventure.camera_distance",4.65f),3.2f,5.8f);
            _adventureCameraSmooth=PlayerPrefs.GetInt("lobo.adventure.camera_smooth",1)==1;
            _adventureInvertLookY=PlayerPrefs.GetInt("lobo.adventure.invert_y",0)==1;
            _adventureClueHints=PlayerPrefs.GetInt("lobo.adventure.dog_hints",1)==1;
            _adventureCameraRigVelocity=Vector3.zero;_streetBoom=_streetBoomHold=0;
            _adventureCameraPitchVelocity=0f;
            _adventureCameraPreviousPlayerPosition=_adventurePlayer!=null?_adventurePlayer.transform.position:Vector3.zero;
            _adventureCameraHasPlayerSample=_adventurePlayer!=null;_adventureCameraGaitPhase=0f;
            _estateFrames=0;_estateSlow=_estateFast=0;_estateWindow=_estateLastFps=0;
            #if UNITY_WEBGL && !UNITY_EDITOR
            _previousResolution=LoboWebResolutionMode();
            #endif
            _estateRequestedResolution=_estateLevel==0?1:_estateLevel==1?0:_estateLevel;
            SetEstateResolution(_estateRequestedResolution);
            BeginAdventureDepthLighting();
            _adventureYaw = _adventureProgress.playerYaw;
            _adventureVerticalVelocity = 0f;
            _adventurePitch = 13f;
            _adventureFrequency = 94f;
            _adventureFlashlightOn = true;
            _adventureRadioOpen = false;
            _adventureEnding = false;
            _adventureMobileMove = Vector2.zero;
            _adventureMobileLook = Vector2.zero;
            _adventureMovePointers.Clear();
            _adventureLookPointers.Clear();

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            // Keep the distant blocks readable: the old dense blue fog swallowed
            // façade detail and pushed mid-distance objects into one dark mass.
            RenderSettings.fogColor = new Color(.135f, .178f, .268f, 1f);
            RenderSettings.fogDensity = .0105f;
            // Night-noir palette with a real cool/warm split: readable faces and
            // props, cool sky fill, warm concrete bounce. Built-in pipeline stays.
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.50f,.58f,.72f);
            RenderSettings.ambientEquatorColor=new Color(.405f,.445f,.50f);
            RenderSettings.ambientGroundColor=new Color(.29f,.245f,.205f);

            if(_adventureProgress.finaleStarted){
                _adventureRoot=new GameObject("LOBO 3D / URZĄD RZECZY ZAGINIONYCH");
                _adventureRoot.transform.position=new Vector3(AdventureWorldX,0,0);
                BuildFinaleOffice();
            }else{
                BuildAdventureWorld();
                BuildHousingEstate();
            }
            ApplyAdventureProgressToWorld();
            BuildAdventurePlayer(joannaPrefab, kluskaPrefab);
            InitializeAdventureGround();
            if(!_adventureProgress.finaleStarted){
                SetupResidentLods();
                StreamEstateDetails(true);
            }
            BuildAdventureContactShadows();
            BuildAdventureHud();
            ResetAdventureCombat();
            _adventureActive = true;
            _screen = "adventure";
            UpdateAdventureHud();
            SetAdventureStatus(_adventureProgress.finaleStarted?"Urząd Rzeczy Zaginionych. Dowiedz się, gdzie utknął Piotr.":resume ? "Sprawa wznowiona. Kluska czeka na kolejny trop." :
                "Wrocław, 21:15. Piotr miał wrócić z zakupów dwie godziny temu. Telefon wyłączony. Asia i Kluska ruszają szukać.");
            SaveAdventureProgress();
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        private void BuildAdventureWorld()
        {
            _adventureRoot = new GameObject("LOBO 3D / WROCŁAW → MARTWA ANTENA");
            _adventureRoot.transform.position = new Vector3(AdventureWorldX, 0f, 0f);
            _adventureClueTargets.Clear();
            _adventureDogSniffing = false;
            _adventureLastDogAlert = "";

            Color concrete = new Color(.20f, .22f, .22f);
            Color wall = new Color(.26f, .27f, .25f);
            Color darkWall = new Color(.09f, .12f, .13f);
            Color floor = new Color(.13f, .15f, .15f);
            Color wood = new Color(.24f, .15f, .095f);
            Color steel = new Color(.24f, .28f, .29f);
            Color brass = new Color(.67f, .43f, .18f);
            Color paper = new Color(.79f, .73f, .59f);
            Color red = new Color(.53f, .12f, .09f);
            Color green = new Color(.19f, .49f, .32f);

            _adventureCreateBlock("Stacja / posadzka", new Vector3(0, -.20f, 0),
                new Vector3(19, .40f, 18), floor);
            _adventureCreateBlock("Plac przed stacją", new Vector3(0, -.35f, -14),
                new Vector3(34, .25f, 13), concrete);

            // Outer shell. The front opening is closed by a physical, interactive door.
            _adventureCreateBlock("Ściana zachodnia", new Vector3(-9.4f, 1.8f, 0),
                new Vector3(.35f, 3.6f, 18.5f), wall);
            _adventureCreateBlock("Ściana wschodnia", new Vector3(9.4f, 1.8f, 0),
                new Vector3(.35f, 3.6f, 18.5f), wall);
            _adventureCreateBlock("Ściana północna", new Vector3(0, 1.8f, 9.1f),
                new Vector3(19, 3.6f, .35f), wall);
            _adventureCreateBlock("Fasada lewa", new Vector3(-5.8f, 1.8f, -9.1f),
                new Vector3(7.2f, 3.6f, .35f), wall);
            _adventureCreateBlock("Fasada prawa", new Vector3(5.8f, 1.8f, -9.1f),
                new Vector3(7.2f, 3.6f, .35f), wall);
            _adventureCreateBlock("Nadproże wejścia", new Vector3(0, 3.3f, -9.1f),
                new Vector3(4.4f, .6f, .35f), darkWall);

            // Internal rooms and a clear central passage.
            _adventureCreateBlock("Przegroda zachodnia", new Vector3(-.25f, 1.7f, 4.7f),
                new Vector3(.25f, 3.4f, 8.8f), darkWall);
            _adventureCreateBlock("Przegroda wschodnia", new Vector3(.25f, 1.7f, -.6f),
                new Vector3(.25f, 3.4f, 5.2f), darkWall);
            // Leave real door-width passages into both rear rooms.
            _adventureCreateBlock("Ścianka archiwum / lewa", new Vector3(-8.1f, 1.55f, 6.6f),
                new Vector3(2.6f, 3.1f, .22f), darkWall);
            _adventureCreateBlock("Ścianka archiwum / prawa", new Vector3(-3.2f, 1.55f, 6.6f),
                new Vector3(3.9f, 3.1f, .22f), darkWall);
            _adventureCreateBlock("Ścianka reżyserki / lewa", new Vector3(2.9f, 1.55f, 6.6f),
                new Vector3(3.2f, 3.1f, .22f), darkWall);
            _adventureCreateBlock("Ścianka reżyserki / prawa", new Vector3(8.0f, 1.55f, 6.6f),
                new Vector3(2.6f, 3.1f, .22f), darkWall);

            _adventureEntryDoor = AdventureTarget("Drzwi wejściowe", "entry-door",
                "Drzwi są zamknięte. Spróbuj otworzyć je ręcznie.",
                new Vector3(0, 1.25f, -8.85f), new Vector3(2.4f, 2.5f, .18f), wood);

            // Security office: fuse and the breaker.
            _adventureCreateBlock("Biurko ochrony", new Vector3(-6.8f, .55f, -4.3f),
                new Vector3(3.0f, 1.05f, 1.4f), wood);
            AdventureTarget("Bezpiecznik 25A", "fuse",
                "Bezpiecznik 25A. Pasuje do starej rozdzielni.",
                new Vector3(-6.5f, 1.2f, -4.15f), new Vector3(.5f, .2f, .25f), brass,
                PrimitiveType.Cylinder);
            _adventureCreateBlock("Rozdzielnia", new Vector3(6.6f, 1.45f, -4.8f),
                new Vector3(1.35f, 2.4f, .34f), steel);
            AdventureTarget("Gniazdo bezpiecznika", "breaker",
                "Rozdzielnia. Potrzebuje bezpiecznika 25A.",
                new Vector3(6.6f, 1.35f, -4.58f), new Vector3(.54f, .48f, .18f), red);

            // Old archive: the maintenance log and an electrically controlled lock.
            _adventureCreateBlock("Stół konserwatora", new Vector3(-6.5f, .54f, 3.05f),
                new Vector3(3.4f, 1.0f, 1.4f), wood);
            AdventureTarget("Dziennik konserwatora", "maintenance-log",
                "Zabezpiecz dziennik konserwatora.",
                new Vector3(-6.4f, 1.16f, 3.0f), new Vector3(.78f, .14f, .55f), paper);
            _adventureArchiveDoor = AdventureTarget("Drzwi archiwum", "archive-door",
                "Elektroniczna blokada archiwum. Potrzebuje sygnału z nadajnika.",
                new Vector3(-6.1f, 1.25f, 7.7f), new Vector3(1.8f, 2.5f, .2f), red);
            _adventureArchiveFile = AdventureTarget("Tajne akta 02:17", "archive-file",
                "Zabezpiecz ostatni dokument z archiwum.",
                new Vector3(-6.1f, 1.0f, 8.45f), new Vector3(.72f, .14f, .48f), paper);
            _adventureArchiveFile.SetActive(false);

            // Studio B: cassette recorder and the station's radio console.
            _adventureCreateBlock("Stół reżyserki", new Vector3(6.25f, .56f, 3.0f),
                new Vector3(3.7f, 1.0f, 1.5f), wood);
            AdventureTarget("Kaseta magnetofonowa", "cassette",
                "Ostatnie nagranie ze studia. Zabezpiecz kasetę.",
                new Vector3(5.8f, 1.18f, 2.95f), new Vector3(.62f, .16f, .38f), brass);
            _adventureCreateBlock("Panel nadajnika", new Vector3(6.4f, 1.42f, 6.0f),
                new Vector3(2.6f, 1.85f, .45f), steel);
            AdventureTarget("Radio 98,4 FM", "radio",
                "Stary nadajnik. Otwórz strojenie pasma.",
                new Vector3(6.4f, 1.5f, 5.68f), new Vector3(1.12f, .58f, .20f), green);
            _adventureCreateBlock("Antena zewnętrzna", new Vector3(8.65f, 4.1f, 8.0f),
                new Vector3(.10f, 4.2f, .10f), steel);

            // Small environmental details: ceiling lamps, windows, cable trays and warning marks.
            for (int i = 0; i < 4; i++)
            {
                float x = -6f + i * 4f;
                _adventureCreateBlock("Okno stacji", new Vector3(x, 2.15f, -9.29f),
                    new Vector3(1.5f, 1.05f, .035f), new Color(.07f, .15f, .18f));
                _adventureCreateBlock("Oprawa sufitowa", new Vector3(x, 3.48f, 0f),
                    new Vector3(.75f, .08f, .28f), brass);
                FxPart(_adventureRoot.transform,"Stacja / mleczny klosz",PrimitiveType.Cube,
                    new Vector3(x,3.418f,0),new Vector3(.68f,.048f,.21f),
                    GraphicsEmissive("station-lens",new Color(1,.77f,.47f),.88f));
            }

            var panes=CreateAdventureTexture(LoboTextures.CreateWindowTexture(AdventureTextureSize(128),false,1));
            ApplyAdventureSurface(new Color(.07f,.15f,.18f),panes,Vector2.one,new Color(.72f,.88f,.99f),.61f,.14f);
            var key = new GameObject("LOBO Adventure ambient light");
            key.transform.SetParent(_adventureRoot.transform, false);
            key.transform.localPosition = new Vector3(0, 3.2f, -2f);
            var light = key.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .73f, .45f);
            light.intensity = .75f;
            light.range = 18f;
            _estateSun=light;
            // A point shadow needs six views. The directional key and contact
            // shadows already ground the cast on mobile.
            light.shadowResolution=LightShadowResolution.Medium;
            light.shadows=IsCompactDevice?LightShadows.None:_estateLevel==3?LightShadows.Soft:_estateLevel>=2?LightShadows.Hard:LightShadows.None;

            AddAdventureLight(new Vector3(-6.5f, 2.7f, 3.2f), new Color(.65f, .78f, 1f), .45f, 8f);
            AddAdventureLight(new Vector3(6.4f, 2.7f, 4.2f), new Color(.97f, .65f, .34f), .6f, 8f);

            // The chapter uses a compact, locally generated surface set: textured
            // concrete, real plaster and timber. No external runtime requests.
            ApplyAdventureSurface(floor, CreateAdventureTexture(LoboTextures.CreateConcrete(AdventureTextureSize(256))), new Vector2(4, 4),
                new Color(.88f, .91f, .94f), .10f, 0f);
            Texture2D plaster = Resources.Load<Texture2D>("Art/Office/plaster");
            if (plaster == null) plaster = CreateAdventureTexture(LoboTextures.CreateConcrete(AdventureTextureSize(256)));
            ApplyAdventureSurface(wall, plaster, new Vector2(3, 2),
                new Color(.57f, .58f, .56f), .20f, 0f);
            ApplyAdventureSurface(darkWall, plaster, new Vector2(2, 2),
                new Color(.30f, .34f, .36f), .16f, 0f);
            Texture2D timber = Resources.Load<Texture2D>("Art/polyhaven_wood_planks");
            if (timber == null) timber = CreateAdventureTexture(LoboTextures.CreateWood(AdventureTextureSize(256)));
            ApplyAdventureSurface(wood, timber, new Vector2(2, 1),
                new Color(.72f, .58f, .42f), .24f, .02f);
            ApplyAdventureSurface(concrete, CreateAdventureTexture(LoboTextures.CreateConcrete(AdventureTextureSize(256))), new Vector2(7, 4),
                new Color(.72f, .76f, .78f), .12f, 0f);
            ApplyAdventureSurface(paper, CreateAdventureTexture(LoboTextures.CreatePaper(AdventureTextureSize(128))), new Vector2(1, 1),
                Color.white, .18f, 0f);

            DressAdventureWorld();
            BuildAdventureDetails();
        }

        private int AdventureTextureSize(int sourceSize)
        {
            int rank=ResolutionRank(_estateResolution);
            if(IsCompactDevice)return Mathf.Clamp(rank>=2?sourceSize*2:sourceSize,64,512);
            if(rank>=3)return Mathf.Clamp(sourceSize*4,64,1024);
            if(rank>=2)return Mathf.Clamp(sourceSize*2,64,512);
            return Mathf.Clamp(sourceSize,64,256);
        }

        private Texture2D CreateAdventureTexture(Texture2D texture)
        {
            if (texture != null) _adventureGeneratedTextures.Add(texture);
            return texture;
        }

        private void ApplyAdventureSurface(Color key, Texture texture, Vector2 tiling,
            Color tint, float smoothness, float metallic)
        {
            if (texture == null || !_adventureMaterials.TryGetValue(key, out Material material) || material == null)
                return;
            if(texture is Texture2D tex){tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=IsCompactDevice?4:8;}
            material.mainTexture = texture;
            material.mainTextureScale = tiling;
            material.color = tint;
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
        }

        private void BuildAdventureDetails()
        {
            Color warning = new Color(.88f, .57f, .13f);
            Color darkSteel = new Color(.075f, .09f, .10f);
            Color indicator = new Color(.20f, .62f, .43f);
            // Cable trays, floor guides and service markings give the station scale.
            _adventureCreateBlock("Korytko kablowe / zachód", new Vector3(-8.95f, 2.75f, 1.1f),
                new Vector3(.10f, .14f, 13.5f), darkSteel, false);
            _adventureCreateBlock("Korytko kablowe / wschód", new Vector3(8.95f, 2.75f, -1.0f),
                new Vector3(.10f, .14f, 13.5f), darkSteel, false);
            _adventureCreateBlock("Linia techniczna / północ", new Vector3(0, .012f, 8.35f),
                new Vector3(17.2f, .018f, .055f), warning, false);
            _adventureCreateBlock("Linia techniczna / centrum", new Vector3(0, .012f, -1.5f),
                new Vector3(.055f, .018f, 13.4f), warning, false);
            _adventureCreateBlock("Oznaczenie rozdzielni", new Vector3(6.6f, 2.73f, -4.58f),
                new Vector3(.72f, .035f, .035f), warning, false);
            _adventureCreateBlock("Kontrolka zasilania", new Vector3(6.6f, 1.97f, -4.58f),
                new Vector3(.12f, .10f, .035f), indicator, false);
            _adventureCreateBlock("Skrzynka serwisowa", new Vector3(8.0f, .48f, 4.5f),
                new Vector3(.72f, .92f, .65f), darkSteel, false);
            _adventureCreateBlock("Pokrywa skrzynki", new Vector3(8.0f, .96f, 4.5f),
                new Vector3(.76f, .06f, .69f), warning, false);
            _adventureCreateBlock("Podest pod radio", new Vector3(6.4f, .07f, 5.93f),
                new Vector3(3.1f, .14f, 1.0f), darkSteel, false);
        }

        private void ApplyAdventureProgressToWorld()
        {
            if (_adventureRoot == null || _adventureProgress == null) return;
            foreach (var target in _adventureRoot.GetComponentsInChildren<LoboAdventureInteractable>(true))
            {
                if (target == null) continue;
                switch (target.Id)
                {
                    case "estate-list":
                        target.gameObject.SetActive((_adventureProgress.estateClues & LoboAdventureRules.EstateList) == 0);
                        break;
                    case "estate-scent":
                        target.gameObject.SetActive((_adventureProgress.estateClues & LoboAdventureRules.EstateScent) == 0);
                        break;
                    case "estate-park-footprints":
                        target.gameObject.SetActive(!_adventureProgress.parkGoblinFootprintsFound);
                        break;
                    case "entry-door":
                        target.gameObject.SetActive(!_adventureProgress.entryOpened);
                        break;
                    case "fuse":
                        target.gameObject.SetActive(!_adventureProgress.fuseCollected);
                        break;
                    case "maintenance-log":
                        target.gameObject.SetActive(!_adventureProgress.maintenanceLogCollected);
                        break;
                    case "cassette":
                        target.gameObject.SetActive(!_adventureProgress.cassetteCollected);
                        break;
                    case "archive-door":
                        target.gameObject.SetActive(!_adventureProgress.archiveOpened);
                        break;
                    case "radio":
                        target.gameObject.SetActive(!_adventureProgress.radioTuned);
                        break;
                    case "archive-file":
                        target.gameObject.SetActive(_adventureProgress.archiveOpened && !_adventureProgress.completed);
                        break;
                }
            }
        }

        private void AddAdventureLight(Vector3 localPosition, Color color, float intensity, float range)
        {
            var go = new GameObject("LOBO room light");
            go.transform.SetParent(_adventureRoot.transform, false);
            go.transform.localPosition = localPosition;
            var lamp = go.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = color;
            lamp.intensity = intensity;
            lamp.range = range;
            lamp.shadows = LightShadows.None;
        }

        private GameObject AdventureTarget(string name, string id, string prompt,
            Vector3 pos, Vector3 size, Color tint, PrimitiveType type = PrimitiveType.Cube)
        {
            var go = _adventureCreateBlock(name, pos, size, tint, true, type);
            var tag = go.AddComponent<LoboAdventureInteractable>();
            tag.Id = id;
            tag.Prompt = prompt;
            string detail=id switch{
                "estate-list"=>"ShoppingList", "estate-secret"=>"Receipt", "estate-scent"=>"Scarf",
                "estate-grazyna-coin"=>"Coin", "estate-damian-stamp"=>"CoffeeSeal",
                "cassette"=>"Tape", "fuse"=>"Fuse", _=>null
            };
            if(detail!=null)MountEvidence(go,detail);
            if (id == "fuse" || id == "maintenance-log" || id == "cassette")
                _adventureClueTargets.Add(tag);
            return go;
        }

        private void BuildAdventurePlayer(GameObject joannaPrefab, GameObject kluskaPrefab)
        {
            _adventurePlayer = new GameObject("Joanna / Player Controller");
            _adventurePlayer.transform.SetParent(_adventureRoot.transform, false);
            Vector3 spawn = new Vector3(_adventureProgress.playerX, .08f+(_adventureProgress.playerZ < -148?Mathf.Clamp(_adventureProgress.playerY,0,1.18f):0f), _adventureProgress.playerZ);
            if(_adventureProgress.finaleStarted){
                if(spawn.z<LoboAdventureRules.FinaleMinZ||spawn.z>LoboAdventureRules.FinaleMaxZ||Mathf.Abs(spawn.x)>6.5f)
                    spawn=new Vector3(0,.08f,LoboAdventureRules.FinaleSpawnZ);
            }else if(LoboAdventureRules.InIkar15(spawn.x,spawn.z)){
                spawn.y=LoboAdventureRules.Ikar15Floor(spawn.x)+.12f;
            }else if (!LoboAdventureRules.InRanch(spawn.x,spawn.z)&&!(_adventureProgress.kryptaOpen&&LoboAdventureRules.InKrypta(spawn.x,spawn.z))&&(spawn.z > 8.2f || spawn.z < LoboAdventureRules.EstateWorldMinZ || Mathf.Abs(spawn.x) > LoboAdventureRules.AdventureSaveXLimit(spawn.z,false)))
                spawn = new Vector3(0, .08f, -12.8f);
            _adventurePlayer.transform.localPosition = spawn;
            _adventurePlayer.transform.localRotation = Quaternion.Euler(0, _adventureYaw, 0);

            _adventureController = _adventurePlayer.AddComponent<CharacterController>();
            _adventureController.height = 1.78f;
            _adventureController.radius = .31f;
            _adventureController.center = new Vector3(0, .89f, 0);
            _adventureController.stepOffset = .28f;
            _adventureController.slopeLimit = 48f;
            _adventureController.skinWidth = .045f;

            _adventureJoanna = SpawnAdventureModel(joannaPrefab, _adventurePlayer.transform, "Joanna / detektywka", 1.68f);
            _joannaMotion = AdventureModelMotion.Attach(_adventureJoanna, "AdventureCC0/Joanna",1.68f,true);

            _adventureKluska = SpawnAdventureModel(kluskaPrefab, _adventureRoot.transform, "Kluska / pies tropiący", .53f);
            _adventureKluska.transform.position = _adventurePlayer.transform.position -
                _adventurePlayer.transform.forward * .9f - _adventurePlayer.transform.right * .75f;
            if(!_adventureProgress.finaleStarted){
                if(_adventureProgress.dogStay)_adventureKluska.transform.position=new Vector3(_adventureProgress.waitX,_adventureProgress.waitY,_adventureProgress.waitZ);
                else if(LoboAdventureRules.InRanch(spawn.x,spawn.z)){
                    var companion=spawn;
                    companion.z=Mathf.MoveTowards(spawn.z,-92f,.85f);
                    companion.x=Mathf.MoveTowards(spawn.x,25f,.45f);
                    _adventureKluska.transform.localPosition=companion;
                }
                else if(LoboAdventureRules.InIkar15(spawn.x,spawn.z)){
                    var companion=_adventureKluska.transform.localPosition;
                    companion.z=Mathf.Clamp(companion.z,-50.75f,-48.85f);
                    if(spawn.x>27.8f)companion.z=spawn.z;
                    companion.x=Mathf.Clamp(companion.x,18.1f,35.14f);
                    companion.y=LoboAdventureRules.Ikar15Floor(companion.x)+.02f;
                    _adventureKluska.transform.localPosition=companion;
                }
                // The normal follow offset above is already world-space; keep it on reload.
            }
            _kluskaMotion = AdventureModelMotion.Attach(_adventureKluska, "AdventureCC0/Kluska",.53f,true);
            _adventureDogAnimator = _adventureKluska.GetComponentInChildren<Animator>();
            if (_adventureDogAnimator != null) _adventureDogAnimator.applyRootMotion = false;

            if (_office != null)
            {
                _adventureCameraRig=new GameObject("Kamera / miękki rig");
                _adventureCameraRig.transform.SetParent(_adventureRoot.transform,false);
                _adventureCameraRig.transform.position=_adventurePlayer.transform.position;
                _adventureCameraRig.transform.rotation=Quaternion.Euler(0,_adventureYaw,0);
                _adventureCameraPreviousPlayerPosition=_adventurePlayer.transform.position;
                _adventureCameraHasPlayerSample=true;_adventureCameraGaitPhase=0f;
                _streetOffset=_adventureCameraOffset;_streetGait=0;
                _office.transform.SetParent(_adventureCameraRig.transform, false);
                _office.transform.localPosition = _adventureCameraOffset;
                _office.transform.localRotation = Quaternion.Euler(_adventurePitch, 0, 0);
                _office.fieldOfView = 64f;
                _office.clearFlags=CameraClearFlags.SolidColor;_office.backgroundColor=new Color(.055f,.075f,.115f);
                _office.nearClipPlane = .08f;
                _office.farClipPlane = 90f;
                _office.enabled = true;
            }

            var torch = new GameObject("Latarka Joanny");
            torch.transform.SetParent(_office != null ? _office.transform : _adventurePlayer.transform, false);
            torch.transform.localPosition = new Vector3(.20f, -.16f, .35f);
            _adventureFlashlight = torch.AddComponent<Light>();
            _adventureFlashlight.type = LightType.Spot;
            _adventureFlashlight.color = new Color(1f, .84f, .66f);
            _adventureFlashlight.intensity = 1.65f;
            _adventureFlashlight.range = 19f;
            _adventureFlashlight.spotAngle = 52f;
            _adventureFlashlight.innerSpotAngle = 23f;
            _adventureFlashlight.shadowStrength = .62f;
            _adventureFlashlight.shadowBias = .024f;
            _adventureFlashlight.shadowNormalBias = .14f;
            _adventureFlashlight.shadows = _estateLevel == 3 ? LightShadows.Hard : LightShadows.None;
            _adventureFlashlight.enabled = _adventureFlashlightOn;
        }

        private Button _adventureTaskToggle,_requiredScentControl,_finaleTravelControl,_adventureInteractControl,_adventureStrikeControl,_adventureDodgeControl,_adventureTorchControl;
        private Button _adventureDialogChoice,_adventureDialogClose,_adventureDialogUndo;
        private VisualElement _adventureActionRow,_adventureTaskBody;
        private float _adventureToastUntil;
        private int _captionBoost;
        private string _lastAdventureLine="";
        // The built-in font lacks some punctuation. Keep the original line for voice lookup.
        private static string AdventureCopy(string value){
            return string.IsNullOrEmpty(value)?"":value.Replace("→",">");
        }
        private bool _adventureTaskExpanded;
        private bool _adventureInCombat;

        private Label AdventureLabel(VisualElement parent,string text,int size,Color color,bool bold=false)
        {
            var label=new Label(AdventureCopy(text)){pickingMode=PickingMode.Ignore,enableRichText=false};
            label.style.fontSize=size;label.style.color=color;
            label.style.whiteSpace=WhiteSpace.Normal;label.style.marginBottom=0;
            if(bold)label.style.unityFontStyleAndWeight=FontStyle.Bold;
            parent.Add(label);return label;
        }

        private void StyleAdventurePlate(Button button,bool primary=false)
        {
            if(button==null)return;
            Color face=primary?FieldBrass:FieldCard;
            Color edge=primary?new Color(1f,.89f,.64f):new Color(.29f,.42f,.35f);
            button.style.backgroundColor=face;button.style.color=primary?CoverInk:FieldText;
            button.style.borderTopWidth=1;button.style.borderLeftWidth=1;
            button.style.borderRightWidth=1;button.style.borderBottomWidth=2;
            button.style.borderTopColor=Color.Lerp(edge,Color.white,.22f);
            button.style.borderLeftColor=edge;
            button.style.borderRightColor=edge;
            button.style.borderBottomColor=primary?new Color(.48f,.28f,.13f):new Color(.04f,.08f,.07f);
            button.style.borderTopLeftRadius=6;button.style.borderTopRightRadius=6;
            button.style.borderBottomLeftRadius=6;button.style.borderBottomRightRadius=6;
            button.style.unityFontStyleAndWeight=FontStyle.Bold;
            button.style.unityTextAlign=TextAnchor.MiddleCenter;
            button.RegisterCallback<PointerEnterEvent>(_=>{button.style.backgroundColor=Color.Lerp(face,edge,.22f);});
            button.RegisterCallback<PointerLeaveEvent>(_=>{button.style.backgroundColor=face;});
            button.RegisterCallback<PointerDownEvent>(_=>{button.style.opacity=.82f;});
            button.RegisterCallback<PointerUpEvent>(_=>{button.style.opacity=1;});
            button.RegisterCallback<PointerCancelEvent>(_=>{button.style.opacity=1;});
        }

        private void StyleAdventurePanel(VisualElement panel,Color face,Color accent)
        {
            if(panel==null)return;
            panel.style.backgroundColor=face;
            panel.style.borderTopWidth=2;panel.style.borderLeftWidth=1;
            panel.style.borderRightWidth=1;panel.style.borderBottomWidth=1;
            panel.style.borderTopColor=accent;panel.style.borderLeftColor=new Color(.28f,.40f,.33f,.92f);
            panel.style.borderRightColor=new Color(.28f,.40f,.33f,.92f);
            panel.style.borderBottomColor=new Color(.055f,.085f,.075f,.98f);
            panel.style.borderTopLeftRadius=7;panel.style.borderTopRightRadius=7;
            panel.style.borderBottomLeftRadius=7;panel.style.borderBottomRightRadius=7;
        }

        private Button AdventureAction(VisualElement parent,string label,System.Action callback,bool primary=false)
        {
            var button=Action(parent,label,callback,primary);
            StyleAdventurePlate(button,primary);
            button.style.minHeight=38;button.style.height=38;button.style.fontSize=12;
            button.style.paddingTop=button.style.paddingBottom=3;
            button.style.paddingLeft=button.style.paddingRight=10;
            button.style.marginBottom=button.style.marginTop=1;button.style.marginRight=5;
            button.style.whiteSpace=WhiteSpace.NoWrap;
            return button;
        }

        private void BuildAdventureHud()
        {
            ResetAdventureMap();
            _adventureProgress.atlasGuide=LoboAdventureMapRules.ValidGuide(_adventureProgress,_adventureProgress.atlasGuide);
            _root.Clear();
            _root.style.flexGrow=1;
            _root.style.backgroundColor=Color.clear;
            _root.style.color=Color.white;
            _captionBoost=PlayerPrefs.GetInt("lobo.adventure.largeText",0)==1?2:0;
            _lastAdventureLine="";_adventureToastUntil=0;
            _adventureTaskExpanded=true;_adventureInCombat=false;
            var top=_adventureHeader=new VisualElement();
            top.style.position=Position.Absolute;top.style.left=6;top.style.right=6;top.style.top=4;
            top.style.flexDirection=FlexDirection.Row;top.style.alignItems=Align.Center;
            top.style.paddingTop=top.style.paddingBottom=3;
            StyleAdventurePanel(top,FieldNight,FieldBrass);
            top.style.paddingLeft=8;top.style.paddingRight=8;_root.Add(top);
            var title=_adventureHeaderTitle=AdventureLabel(top,"LOBO / 3D",13,FieldBrass,true);
            title.style.flexGrow=1;title.style.flexShrink=1;title.style.flexBasis=0;title.style.minWidth=0;
            title.style.whiteSpace=WhiteSpace.NoWrap;title.style.overflow=Overflow.Hidden;title.style.textOverflow=TextOverflow.Ellipsis;
            _adventureMapControl=AdventureAction(top,"MAPA",OpenAdventureMap);
            _adventureJournalControl=AdventureAction(top,"TORBA",OpenAdventureJournal);
            _adventureOptionsControl=AdventureAction(top,"OPCJE",OpenAdventureSettings);
            _adventureExitControl=AdventureAction(top,"WYJDŹ",ExitAdventure);
            LayoutAdventureHeader();PublishAdventureFrame(top,_adventureExitControl);

            _adventureHud=new VisualElement{pickingMode=PickingMode.Ignore};
            _adventureHud.style.position=Position.Absolute;
            _adventureHud.style.left=6;_adventureHud.style.right=6;_adventureHud.style.top=50;_adventureHud.style.bottom=8;_root.Add(_adventureHud);

            var mission=_adventureMissionPanel=new VisualElement{pickingMode=PickingMode.Ignore};
            mission.style.position=Position.Absolute;mission.style.top=0;mission.style.left=0;
            mission.style.paddingLeft=mission.style.paddingRight=8;mission.style.paddingTop=mission.style.paddingBottom=7;
            StyleAdventurePanel(mission,new Color(.055f,.105f,.095f,.91f),FieldBrass);_adventureHud.Add(mission);
            var missionRow=new VisualElement{pickingMode=PickingMode.Ignore};missionRow.style.flexDirection=FlexDirection.Row;missionRow.style.alignItems=Align.Center;mission.Add(missionRow);
            _adventureTaskToggle=AdventureAction(missionRow,"CEL +",()=>{
                _adventureTaskExpanded=!_adventureTaskExpanded;UpdateAdventureTask();
            });
            _adventureTaskToggle.style.width=60;_adventureTaskToggle.style.flexShrink=0;
            _adventureClues=AdventureLabel(missionRow,"",12,FieldMint,true);
            _adventureClues.style.flexGrow=1;_adventureClues.style.flexShrink=1;_adventureClues.style.minWidth=0;
            _finaleTravelControl=AdventureAction(missionRow,"URZĄD",ShowFinaleTravelChoice,true);
            _finaleTravelControl.style.width=70;_finaleTravelControl.style.flexShrink=0;
            _finaleTravelControl.style.display=DisplayStyle.None;
            _waypointHint=AdventureLabel(mission,"",11,FieldMint,true);_waypointHint.style.display=DisplayStyle.None;
            _trailHint=AdventureLabel(mission,"",12,FieldBrass,true);_trailHint.style.display=DisplayStyle.None;
            _trail.Reset();_trailRetry=_nextHint=_dogRecallUntil=0;_scentId="";_adventureLastDogAlert="";
            _dogTravelSpeed=_nextNoseProbe=0;_sniffTarget=null;_adventureLastDogAlertAt=-2f;
            _adventureTaskBody=new VisualElement{pickingMode=PickingMode.Ignore};mission.Add(_adventureTaskBody);
            _adventureObjective=AdventureLabel(_adventureTaskBody,"",14+_captionBoost,FieldText,true);
            _requiredScentControl=AdventureAction(_adventureTaskBody,"TROP Z KLUSKĄ",ToggleRequiredScent,true);
            _requiredScentControl.style.alignSelf=Align.FlexStart;
            _requiredScentControl.style.display=DisplayStyle.None;
            _combatVitals=AdventureLabel(_adventureTaskBody,"",11,Gold,true);_combatVitals.style.display=DisplayStyle.None;
            UpdateAdventureTask();

            var promptPanel=_adventurePromptPanel=new VisualElement{pickingMode=PickingMode.Ignore};
            promptPanel.style.position=Position.Absolute;promptPanel.style.alignItems=Align.Center;_adventureHud.Add(promptPanel);
            var focusRow=new VisualElement{pickingMode=PickingMode.Ignore};
            focusRow.style.flexDirection=FlexDirection.Row;focusRow.style.alignItems=Align.Center;
            focusRow.style.maxWidth=Length.Percent(100);promptPanel.Add(focusRow);
            _adventurePrompt=AdventureLabel(focusRow,"",14+_captionBoost,Color.white,true);
            _adventurePrompt.style.flexShrink=1;_adventurePrompt.style.minWidth=0;
            _cycleControl=AdventureAction(focusRow,"ZMIEŃ",CycleAdventureFocus);
            _cycleControl.style.minHeight=42;_cycleControl.style.flexShrink=0;_cycleControl.style.marginLeft=4;
            _cycleControl.style.fontSize=11;_cycleControl.style.paddingLeft=_cycleControl.style.paddingRight=6;
            _cycleControl.style.display=DisplayStyle.None;
            StyleAdventurePanel(_adventurePrompt,FieldNight,FieldMint);
            _adventurePrompt.style.paddingLeft=_adventurePrompt.style.paddingRight=10;
            _adventurePrompt.style.paddingTop=_adventurePrompt.style.paddingBottom=4;
            _adventurePrompt.style.unityTextAlign=TextAnchor.MiddleCenter;
            _adventurePrompt.style.display=DisplayStyle.None;
            var actions=_adventureActionRow=new VisualElement{pickingMode=PickingMode.Ignore};
            actions.style.flexDirection=FlexDirection.Row;actions.style.flexWrap=Wrap.Wrap;actions.style.justifyContent=Justify.Center;
            actions.style.width=Length.Percent(100);actions.style.maxWidth=360;
            promptPanel.Add(actions);
            _adventureInteractControl=AdventureAction(actions,"ZBADAJ",UsePressedTarget,true);
            _adventureInteractControl.RegisterCallback<PointerDownEvent>(_=>{
                _pressTarget=_adventureFocus;_pressAction=_adventureInteractControl.text;
            },TrickleDown.TrickleDown);
            _adventureInteractControl.RegisterCallback<PointerCancelEvent>(_=>_pressTarget=null);
            string dogActionAtPress=null;
            _petControl=AdventureAction(actions,"POGŁASZCZ",()=>{
                // A moving dog may leave reach between touch-down and release.
                string requested=dogActionAtPress??_petControl.text;
                dogActionAtPress=null;
                if(requested==_petControl.text&&(requested=="POGŁASZCZ")==CanPetNow())PetKluska();
                RefreshPetAction();
            });
            _petControl.RegisterCallback<PointerDownEvent>(_=>dogActionAtPress=_petControl.text,TrickleDown.TrickleDown);
            _petControl.RegisterCallback<PointerCancelEvent>(_=>dogActionAtPress=null);
            _adventureTorchControl=AdventureAction(actions,"LATARKA",ToggleAdventureFlashlight);
            _adventureTorchControl.style.color=_adventureFlashlightOn?FieldBrass:FieldText;
            _adventureInteractControl.style.display=DisplayStyle.None;

            var statusPanel=_adventureStatusPanel=new VisualElement{pickingMode=PickingMode.Ignore};
            statusPanel.style.position=Position.Absolute;statusPanel.style.right=0;
            statusPanel.style.paddingLeft=statusPanel.style.paddingRight=8;statusPanel.style.paddingTop=statusPanel.style.paddingBottom=5;
            StyleAdventurePanel(statusPanel,FieldNight,FieldBrass);_adventureHud.Add(statusPanel);
            _adventureStatus=AdventureLabel(statusPanel,"",15+_captionBoost,new Color(1f,.96f,.86f));
            _adventureStatus.style.unityTextAlign=TextAnchor.MiddleLeft;
            _adventureStatus.style.paddingTop=_adventureStatus.style.paddingBottom=3;
            _adventureStatus.style.minWidth=0;_adventureStatus.style.flexShrink=1;
            statusPanel.style.display=DisplayStyle.None;
            BuildAdventureMobileControls();
            mission.RegisterCallback<GeometryChangedEvent>(evt=>{
                if(_adventureStatusPanel!=null&&NW<=NH*1.16f)_adventureStatusPanel.style.top=evt.newRect.height+5;
            });
            LayoutAdventureViewport();
        }

        private void UpdateAdventureTask()
        {
            if(_adventureTaskToggle==null||_adventureTaskBody==null)return;
            _adventureTaskToggle.text=_adventureTaskExpanded?"CEL -":"CEL +";
            _adventureTaskBody.style.display=_adventureTaskExpanded||_adventureInCombat?DisplayStyle.Flex:DisplayStyle.None;
            if(_adventureObjective!=null)_adventureObjective.style.display=_adventureTaskExpanded?DisplayStyle.Flex:DisplayStyle.None;
        }

        private VisualElement _adventureHeader;
        private Label _adventureHeaderTitle;
        private Button _adventureJournalControl,_adventureOptionsControl,_adventureExitControl;

        private void LayoutAdventureHeader()
        {
            if(_adventureHeader==null||_adventureHeaderTitle==null)return;
            bool narrow=NW<540;
            _adventureHeader.style.flexWrap=Wrap.NoWrap;
            _adventureHeader.style.paddingLeft=_adventureHeader.style.paddingRight=5;
            _adventureHeaderTitle.text=LoboAdventureUiRules.HeaderTitle(NW);
            _adventureHeaderTitle.style.minWidth=0;_adventureHeaderTitle.style.flexBasis=0;
            _adventureHeaderTitle.style.fontSize=LoboAdventureUiRules.HeaderTitleSize(NW);
            foreach(var button in new[]{_adventureMapControl,_adventureJournalControl,_adventureOptionsControl,_adventureExitControl}){
                if(button==null)continue;
                button.style.width=button.style.minWidth=LoboAdventureUiRules.HeaderButtonWidth(NW);
                button.style.fontSize=NW<325?10:narrow?11:13;button.style.paddingLeft=button.style.paddingRight=narrow?2:8;button.style.marginRight=NW<325?2:4;
                button.style.flexShrink=0;button.style.flexGrow=0;
            }
            LayoutAdventureDialogue();
        }

        private VisualElement _adventureMoveStick,_adventureLookStick;
        private readonly List<System.Action> _adventureStickResets=new List<System.Action>();
        private bool _adventureTouchMode;
        #if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int LoboWebTouchCapable();
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebAdventureTouch(float mx,float my,float mr,float lx,float ly,float lr,float yaw,int touch,float aspect);
        #endif

        private bool AdventureTouchDevice()
        {
            #if UNITY_WEBGL && !UNITY_EDITOR
            return LoboWebTouchCapable()!=0;
            #else
            return Application.isMobilePlatform || Input.touchSupported;
            #endif
        }

        private void BuildAdventureMobileControls()
        {
            _adventureStickResets.Clear();
            _adventureTouchMode=AdventureTouchDevice();
            var controls = _adventureMobileControls = new VisualElement();
            controls.pickingMode=PickingMode.Ignore;
            controls.style.position=Position.Absolute;
            controls.style.left=4;controls.style.right=4;controls.style.bottom=0;
            controls.style.flexDirection=FlexDirection.Row;
            controls.style.justifyContent=Justify.SpaceBetween;controls.style.alignItems=Align.FlexEnd;
            _adventureHud.Add(controls);
            _adventureMoveStick=CreateAdventureStick("RUCH",false);
            _adventureLookStick=CreateAdventureStick("KAMERA",true);
            controls.Add(_adventureMoveStick);controls.Add(_adventureLookStick);
        }

        private VisualElement CreateAdventureStick(string label,bool look)
        {
            var zone=new VisualElement();
            zone.pickingMode=PickingMode.Position;
            zone.style.width=zone.style.height=116;
            zone.style.flexShrink=0;
            zone.style.backgroundColor=new Color(.045f,.10f,.09f,.46f);
            zone.style.borderTopWidth=zone.style.borderBottomWidth=zone.style.borderLeftWidth=zone.style.borderRightWidth=1;
            zone.style.borderTopColor=zone.style.borderBottomColor=zone.style.borderLeftColor=zone.style.borderRightColor=FieldMint;
            zone.style.borderTopLeftRadius=zone.style.borderTopRightRadius=zone.style.borderBottomLeftRadius=zone.style.borderBottomRightRadius=80;
            var thumb=new VisualElement{pickingMode=PickingMode.Ignore};thumb.style.position=Position.Absolute;
            thumb.style.width=thumb.style.height=25;thumb.style.backgroundColor=new Color(.98f,.76f,.40f,.90f);
            thumb.style.borderTopLeftRadius=thumb.style.borderTopRightRadius=thumb.style.borderBottomLeftRadius=thumb.style.borderBottomRightRadius=24;
            thumb.usageHints=UsageHints.DynamicTransform;
            thumb.style.left=thumb.style.top=Length.Percent(50);
            thumb.style.marginTop=thumb.style.marginLeft=-12.5f;
            zone.Add(thumb);
            var legend=new Label(label){pickingMode=PickingMode.Ignore};
            legend.style.position=Position.Absolute;legend.style.left=legend.style.right=0;legend.style.bottom=4;
            legend.style.fontSize=10;legend.style.color=Color.white;legend.style.unityTextAlign=TextAnchor.MiddleCenter;zone.Add(legend);
            int held=-1;
            void SetValue(Vector2 value){
                if(look)_adventureMobileLook=value;else _adventureMobileMove=value;
                float size=zone.resolvedStyle.width,height=zone.resolvedStyle.height;
                if(float.IsNaN(size)||size<40)size=116;if(float.IsNaN(height)||height<40)height=116;
                float r=Mathf.Max(1f,(Mathf.Min(size,height)-25f)*.5f);
                thumb.style.translate=new Translate(value.x*r,-value.y*r,0);
            }
            void Drive(Vector2 world){
                Vector2 local=zone.WorldToLocal(world);
                Vector2 center=new Vector2(zone.resolvedStyle.width,zone.resolvedStyle.height)*.5f;
                Vector2 delta=local-center;float radius=Mathf.Max(12f,Mathf.Min(center.x,center.y)*.80f);
                var axis=LoboAdventureRules.TouchVector(delta.x,delta.y,radius);
                SetValue(new Vector2(axis.X,axis.Y));
            }
            void Release(){
                if(held<0)return;
                int id=held;held=-1;SetValue(Vector2.zero);
                if(id>=0 && zone.HasPointerCapture(id))zone.ReleasePointer(id);
            }
            zone.RegisterCallback<PointerDownEvent>(evt=>{
                if(held>=0||!_adventureActive||_adventureRadioOpen||_adventureEnding)return;
                held=evt.pointerId;zone.CapturePointer(held);Drive((Vector2)evt.position);evt.StopPropagation();
            });
            zone.RegisterCallback<PointerMoveEvent>(evt=>{if(held==evt.pointerId){Drive((Vector2)evt.position);evt.StopPropagation();}});
            zone.RegisterCallback<PointerUpEvent>(evt=>{if(held==evt.pointerId)Release();});
            zone.RegisterCallback<PointerCancelEvent>(evt=>{if(held==evt.pointerId)Release();});
            zone.RegisterCallback<PointerCaptureOutEvent>(evt=>{if(held==evt.pointerId)Release();});
            zone.RegisterCallback<DetachFromPanelEvent>(evt=>Release());
            zone.RegisterCallback<GeometryChangedEvent>(evt=>{if(held<0)SetValue(Vector2.zero);});
            _adventureStickResets.Add(Release);
            return zone;
        }

        private void ResetAdventureTouch()
        {
            _adventureMovePointers.Clear();_adventureLookPointers.Clear();
            foreach(var reset in _adventureStickResets)reset();
            _adventureMobileMove=_adventureMobileLook=Vector2.zero;_joannaMovementVelocity=Vector3.zero;
        }
        private void SaveAdventureOnInterrupt()
        {
            if(!_adventureActive)return;
            ResetAdventureTouch();Input.ResetInputAxes();
            _estateFrames=0;_estateWindow=0;_estateSlow=_estateFast=0;
            SaveAdventureProgress();
        }
        private void OnApplicationFocus(bool focused){if(!focused)SaveAdventureOnInterrupt();}
        private void OnApplicationPause(bool paused){if(paused)SaveAdventureOnInterrupt();}

        private void PublishAdventureTouch()
        {
            #if UNITY_WEBGL && !UNITY_EDITOR
            if(_adventureMoveStick==null||_adventureLookStick==null)return;
            var m=_adventureMoveStick.worldBound;var l=_adventureLookStick.worldBound;
            LoboWebAdventureTouch(m.center.x/Mathf.Max(1,NW),m.center.y/Mathf.Max(1,NH),m.width*.4f/Mathf.Max(1,NW),
                l.center.x/Mathf.Max(1,NW),l.center.y/Mathf.Max(1,NH),l.width*.4f/Mathf.Max(1,NW),_adventureYaw,_adventureTouchMode?1:0,NW/Mathf.Max(1,NH));
            #endif
        }

        private void ToggleRequiredScent()
        {
            if(!LoboAdventureRules.CanOrderSearch(_adventureProgress)||!LoboAdventureRules.CanTrackList(_adventureProgress))return;
            bool active=LoboAdventureRules.ToggleScentTracking(_adventureProgress,false);
            _kluskaMotion?.OneShot(active?"eat":"wag-tail",.9f);
            SetAdventureStatus(active?"Kluska szuka szala Piotra. Rusz za nią.":"Kluska wraca do nogi.");
            UpdateAdventureHud();SaveAdventureProgress();
        }

        private bool _inParish,_inRanch,_inBasement,_inKrypta;
        private bool AtKrypta()=>_adventurePlayer!=null&&!_adventureProgress.finaleStarted&&LoboAdventureRules.InKrypta(_adventurePlayer.transform.localPosition.x,_adventurePlayer.transform.localPosition.z);
        private bool AtBasement(){
            if(_adventurePlayer==null||_adventureProgress.finaleStarted)return false;
            var at=_adventurePlayer.transform.localPosition;
            return LoboAdventureRules.InIkar15(at.x,at.z);
        }
        private bool AtRanch(){
            if(_adventurePlayer==null||_adventureProgress.finaleStarted)return false;
            var at=_adventurePlayer.transform.localPosition;
            return LoboAdventureRules.InRanch(at.x,at.z);
        }
        private void UpdateAdventureHud()
        {
            if (!_adventureActive || _adventureProgress == null) return;
            if(_finaleTravelControl!=null)_finaleTravelControl.style.display=LoboAdventureRules.CanEnterFinale(_adventureProgress)?DisplayStyle.Flex:DisplayStyle.None;
            if(_requiredScentControl!=null){
                _requiredScentControl.style.display=LoboAdventureRules.CanOrderSearch(_adventureProgress)&&LoboAdventureRules.RequiredScentPending(_adventureProgress)?DisplayStyle.Flex:DisplayStyle.None;
                _requiredScentControl.text=_adventureProgress.trackingList?"PRZYWOŁAJ KLUSKĘ":"TROP Z KLUSKĄ";
            }
            _inParish=_adventurePlayer!=null&&_adventurePlayer.transform.localPosition.z< -112.35f;
            _inRanch=AtRanch();
            _inBasement=AtBasement();_inKrypta=AtKrypta();
            var lead=LoboAdventureMapRules.CaseStep(_adventureProgress,_adventureProgress.atlasGuide);
            if(lead.Title!=null){
                if(_requiredScentControl!=null)_requiredScentControl.style.display=DisplayStyle.None;
                if(_adventureClues!=null)_adventureClues.text=lead.Title;
                if(_adventureObjective!=null)_adventureObjective.text=lead.Hint;
                return;
            }
            if(_inKrypta){
                if(_requiredScentControl!=null)_requiredScentControl.style.display=DisplayStyle.None;
                if(_adventureClues!=null)_adventureClues.text="KRYPTA 13 • TAJNE POSIEDZENIE";
                if(_adventureObjective!=null)_adventureObjective.text=LoboAdventureRules.KryptaGoal(_adventureProgress);
                return;
            }
            if(_inBasement){
                if(_requiredScentControl!=null)_requiredScentControl.style.display=DisplayStyle.None;
                if(_adventureObjective!=null)_adventureObjective.text=LoboAdventureMapRules.BasementTask(_adventureProgress);
                if(_adventureClues!=null)_adventureClues.text="IKARA 15 • PIWNICE";
                return;
            }
            if(_inRanch){
                if(_requiredScentControl!=null)_requiredScentControl.style.display=DisplayStyle.None;
                if(_adventureObjective!=null)_adventureObjective.text=LoboAdventureRules.RanchGoal(_adventureProgress);
                if(_adventureClues!=null)_adventureClues.text="RANCZO • PIECZĘĆ NARODU";
                return;
            }
            if(_inParish&&!_adventureProgress.finaleStarted&&_adventureProgress.parishDecision==0){
                if(_requiredScentControl!=null)_requiredScentControl.style.display=DisplayStyle.None;
                if(_adventureObjective!=null)_adventureObjective.text=AdventureCopy(
                    _adventureProgress.dogStay&&DogOnPad()&&!_adventureProgress.parishOpen&&(_adventureProgress.parishEvidence&7)==7
                    ?"Kluska trzyma wagę. Uruchom zamek po lewej stronie regału."
                    :LoboAdventureRules.ParishGoal(_adventureProgress));
                if(_adventureClues!=null)_adventureClues.text="GĄDÓW / NOCNY DYŻUR";
                return;
            }
            if (_adventureObjective != null)
                _adventureObjective.text = AdventureCopy(LoboAdventureRules.Objective(_adventureProgress));
            if (_adventureClues != null)
            {
                if(_adventureProgress.finaleStarted){
                    int count=0;for(int bit=0;bit<3;bit++)if((_adventureProgress.finaleClues&(1<<bit))!=0)count++;
                    _adventureClues.text="URZĄD • TROPY "+count+"/3";
                }else if(_adventureProgress.estateInitialized && !_adventureProgress.estateSolved)
                {
                    int clues=0;for(int bit=0;bit<5;bit++)if((_adventureProgress.estateClues&(1<<bit))!=0)clues++;
                    _adventureClues.text="OSIEDLE • TROPY "+clues+"/5";
                }
                else _adventureClues.text = "STACJA • TROPY " + LoboAdventureRules.ClueCount(_adventureProgress) + "/3";
            }
        }

        private void SetAdventureStatus(string message)
        {
            _lastAdventureLine=message??"";
            if (_adventureStatus != null) _adventureStatus.text = AdventureCopy(message);
            _adventureToastUntil=Time.unscaledTime+Mathf.Clamp(1.35f+_lastAdventureLine.Length/(_captionBoost>0?12f:15f),3.6f,13f);
            if(_adventureStatusPanel!=null)_adventureStatusPanel.style.display=DisplayStyle.Flex;
        }

        private void InitializeAdventureGround()
        {
            // Runtime-created floor and controller transforms must be synced
            // before the first movement/query, particularly after intro skip.
            _adventureVerticalVelocity=0f;_joannaMovementVelocity=Vector3.zero;
            _adventureSafeGround=_adventurePlayer.transform.localPosition;
            Physics.SyncTransforms();
            _adventureController.Move(Vector3.down*.40f);
            if(_adventureController.isGrounded)_adventureSafeGround=_adventurePlayer.transform.localPosition;
            Physics.SyncTransforms();
            // A saved shoulder offset can overlap a newly solid parked car or planter.
            // Resolve the initial placement before the dog's path casts begin.
            PlaceDogOnClearGround(_adventureKluska.transform.position,
                _adventureProgress.dogStay&&!_adventureProgress.finaleStarted);
        }

        private void RecoverAdventureGroundIfNeeded()
        {
            var pos=_adventurePlayer.transform.localPosition;
            float floor=LoboAdventureRules.InIkar15(pos.x,pos.z)?LoboAdventureRules.Ikar15Floor(pos.x):0;
            if(_adventureController.isGrounded&&pos.y>floor-.6f)_adventureSafeGround=pos;
            if(pos.y>=floor-1.0f)return;
            _adventureController.enabled=false;
            _adventurePlayer.transform.localPosition=_adventureSafeGround+Vector3.up*.08f;
            _adventureController.enabled=true;
            _adventureVerticalVelocity=0f;
            Physics.SyncTransforms();
            if(_adventureKluska!=null)PlaceDogOnClearGround(_adventurePlayer.transform.position-
                _adventurePlayer.transform.forward*.9f-_adventurePlayer.transform.right*.75f,false);
        }

        private void UpdateAdventure()
        {
            if (!_adventureActive || _adventurePlayer == null || _adventureController == null) return;
            RefreshAdventureViewport();
            TickTideVision();TickKryptaHatch();
            if(_shot!=Interlude.None){TickInterlude();return;}
            if(_evidenceOverlay!=null){
                if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.I))_evidenceOverlay.RemoveFromHierarchy();
                return;
            }
            MoveShutter();UpdateEstateBudget();StreamEstateDetails();
            if(_adventureStatusPanel!=null&&Time.unscaledTime>_adventureToastUntil&&
               _adventureStatusPanel.style.display.value!=DisplayStyle.None)_adventureStatusPanel.style.display=DisplayStyle.None;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if(_adventureAtlas!=null){CloseAdventureMap();return;}
                if(_adventureOptionsOpen){CloseAdventureSettings();return;}
                if(_adventureEnding&&LoboAdventureRules.CanEnterFinale(_adventureProgress)){ContinueAdventureExploration();return;}
                if (_adventureRadioOpen)
                {
                    NightVoice();
                    _adventureRadioOpen = false;
                    if (_adventureModal != null) _adventureModal.RemoveFromHierarchy();
                    _adventureModal = null;
                    _adventureDialogChoice=_adventureDialogClose=_adventureDialogUndo=null;
                }
                else OpenAdventureSettings();
                return;
            }
            if(Input.GetKeyDown(KeyCode.M)){if(_adventureAtlas!=null)CloseAdventureMap();else OpenAdventureMap();return;}
            bool dogOrders=Input.GetKeyDown(KeyCode.K)&&!_adventureProgress.finaleStarted;
            bool openCases=Input.GetKeyDown(KeyCode.J)&&!_adventureProgress.finaleStarted;
            if(dogOrders||openCases||Input.GetKeyDown(KeyCode.I)){
                if(_adventureModal!=null&&_adventureModal.ClassListContains("field-journal")){
                    CloseFieldJournal();
                }else if(!_adventureRadioOpen&&!_adventureEnding)OpenAdventureJournal(dogOrders,openCases);
                return;
            }
            if(!_adventureRadioOpen&&Input.GetKeyDown(KeyCode.G)) PetKluska();
            if(Input.GetKeyDown(KeyCode.Q)&&!_adventureRadioOpen&&!_adventureEnding)CycleAdventureFocus();
            else if(Input.GetKeyDown(KeyCode.E)) TryAdventureInteract();
            if(_shot!=Interlude.None)return;
            if(!_adventureRadioOpen&&Input.GetKeyDown(KeyCode.F)) ToggleAdventureFlashlight();
            bool modal=_adventureEnding||_adventureRadioOpen;
            if(_adventureMissionPanel!=null)_adventureMissionPanel.style.display=modal?DisplayStyle.None:DisplayStyle.Flex;
            if(_adventurePromptPanel!=null)_adventurePromptPanel.style.display=modal?DisplayStyle.None:DisplayStyle.Flex;
            if(_adventureMobileControls!=null)_adventureMobileControls.style.display=!modal&&_adventureTouchMode?DisplayStyle.Flex:DisplayStyle.None;
            if(!_sfxEnabled||_settings.sfxVolume<=0)_kluskaBarkSource?.Stop();
            if(modal){
                Cursor.visible=true;
                _adventureFootDistance=0;
                if(_adventureStatusPanel!=null)_adventureStatusPanel.style.display=DisplayStyle.None;
                // One-shot gestures must settle into idle while the dialogue is open.
                _joannaMotion?.Locomotion("idle");_kluskaMotion?.Locomotion("idle");
                if(_adventureFocus!=null&&_estateActors.TryGetValue(_adventureFocus.Id,out var speakingActor))
                    speakingActor.motion?.Locomotion("idle");
                UpdateAccordionVisual();ResetAdventureTouch();return;
            }

            Vector2 keyboard = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            Vector2 move = _adventureMobileMove.sqrMagnitude > .01f ? _adventureMobileMove : keyboard;
            move = Vector2.ClampMagnitude(move, 1f);

            if (Input.GetMouseButton(1))
            {
                float invertY=_adventureInvertLookY?-1f:1f;
                _adventureYaw += Input.GetAxis("Mouse X") * 2.1f * _adventureCameraSensitivity;
                _adventurePitch = Mathf.Clamp(_adventurePitch - Input.GetAxis("Mouse Y") * 1.5f * _adventureCameraSensitivity * invertY, 4f, 34f);
                if (Input.GetKeyDown(KeyCode.Mouse1)) Cursor.visible = false;
            }
            else Cursor.visible = true;

            float step=LoboAdventureRules.AdventureFrameStep(Time.unscaledDeltaTime);
            float invertMobileY=_adventureInvertLookY?-1f:1f;
            _adventureYaw += _adventureMobileLook.x * 110f * step * _adventureCameraSensitivity;
            _adventurePitch=Mathf.Clamp(_adventurePitch-_adventureMobileLook.y*50f*step*_adventureCameraSensitivity*invertMobileY,4f,34f);
            // The camera can orbit a stationary Joanna without turning her on the spot.
            Quaternion facing=_adventureJoanna.transform.rotation;
            _adventurePlayer.transform.localRotation = Quaternion.Euler(0f, _adventureYaw, 0f);
            _adventureJoanna.transform.rotation=facing;
            if (_adventureController.isGrounded) _adventureVerticalVelocity = -1.5f;
            else _adventureVerticalVelocity = Mathf.Max(-18f, _adventureVerticalVelocity - 9.81f * step);

            Vector3 beforeMove=_adventurePlayer.transform.position;
            bool sprint=Input.GetKey(KeyCode.LeftShift)||(_adventureTouchMode&&_adventureMobileMove.magnitude>.90f);
            Vector3 desired=Quaternion.Euler(0,_adventureYaw,0)*new Vector3(move.x,0,move.y)*(sprint?5.1f:2.8f);
            // Accelerate and brake quickly without instantaneous gait jumps. Use the same
            // clamped gameplay frame step as the controller and animation speed sampling.
            _joannaMovementVelocity=Vector3.MoveTowards(_joannaMovementVelocity,desired,(desired.sqrMagnitude>.001f?18f:28f)*step);
            _adventureController.Move((_joannaMovementVelocity+Vector3.up*_adventureVerticalVelocity)*step);
            var displacement=_adventurePlayer.transform.position-beforeMove;displacement.y=0;
            _joannaMotion?.MoveAt(displacement.magnitude/Mathf.Max(.001f,step),false,step);

            if(Time.unscaledTime<_petUntil){
                if(_adventureKluska==null||move.sqrMagnitude>.001f)EndPetPose();
                else{
                    var dogOffset=_adventureKluska.transform.position-_adventureJoanna.transform.position;
                    dogOffset.y=0;
                    if(dogOffset.sqrMagnitude>.01f)_adventureJoanna.transform.rotation=Quaternion.Slerp(
                        _adventureJoanna.transform.rotation,Quaternion.LookRotation(dogOffset),1-Mathf.Exp(-12*step));
                }
            }
            if(move.sqrMagnitude>.001f&&displacement.sqrMagnitude>.000001f){
                var heading=Quaternion.LookRotation(displacement);
                _adventureJoanna.transform.rotation=Quaternion.RotateTowards(facing,
                    Quaternion.Slerp(facing,heading,1-Mathf.Exp(-16*step)),625f*step);
            }
            UpdateAdventureFootsteps(displacement.magnitude,step,_adventureController.isGrounded);
            RecoverAdventureGroundIfNeeded();
            if(_inKrypta!=AtKrypta()||_inBasement!=AtBasement()||_inRanch!=AtRanch()||_inParish!=(_adventurePlayer.transform.localPosition.z< -112.35f))UpdateAdventureHud();
            TickWhistler();TickLetters();
            UpdateKluskaFollow();
            UpdateAdventureContactShadows();
            UpdateKluskaSense();
            if(Time.unscaledTime>=_nextFocusProbe){
                _nextFocusProbe=Time.unscaledTime+.045f;
                RefreshPetAction();
                UpdateAdventureFocus();
            }
            UpdateEstate();UpdateAdventureWaypoint();
            if (Time.unscaledTime - _adventureSaveAt > 5f) SaveAdventureProgress();
        }

        private void LateUpdate()
        {
            if(_shot!=Interlude.None){FrameInterlude();RefreshAdventureWorldText();return;}
            if(_adventureActive){if(!_adventureEnding)UpdateAdventureCamera();RefreshAdventureWorldText();}
        }

        private readonly LoboAdventureRules.ScentPath _trail=new LoboAdventureRules.ScentPath();
        private Vector3 _trailStart,_trailGoal;
        private float _trailRetry,_nextHint,_dogRecallUntil;
        private string _scentId="";
        private Label _trailHint;
        private readonly RaycastHit[] _trailHits=new RaycastHit[12];
        private readonly RaycastHit[] _dogGroundHits=new RaycastHit[8];
        // SpawnAdventureModel aligns the paws with the wrapper's zero-height plane.
        // Only accept a real, walkable surface within the dog's step/drop range.
        private bool TryDogGround(Vector3 point,out Vector3 grounded)
            =>TryDogGround(point,out grounded,out _);
        private bool TryDogGround(Vector3 point,out Vector3 grounded,out Vector3 normal){
            grounded=point;normal=Vector3.up;
            int n=Physics.RaycastNonAlloc(point+Vector3.up*.34f,Vector3.down,_dogGroundHits,.78f,~0,QueryTriggerInteraction.Ignore);
            float best=float.PositiveInfinity;
            for(int i=0;i<n;i++){
                var hit=_dogGroundHits[i];var col=hit.collider;
                if(col==null||hit.normal.y<.72f||col.transform.IsChildOf(_adventurePlayer.transform)||col.transform.IsChildOf(_adventureKluska.transform))continue;
                if(col.GetComponentInParent<LoboAdventureInteractable>()!=null)continue;
                float dy=hit.point.y-point.y;
                if(dy>.24f||dy<-.36f||hit.distance>=best)continue;
                best=hit.distance;grounded.y=hit.point.y+.012f;normal=hit.normal;
            }
            return !float.IsPositiveInfinity(best);
        }
        private readonly Collider[] _dogSpawnHits=new Collider[20];
        private bool TryDogSpawnPoint(Vector3 candidate,Vector3 anchor,bool checkRoute,out Vector3 grounded)
        {
            if(!TryDogGround(candidate,out grounded))return false;
            int n=Physics.OverlapSphereNonAlloc(grounded+Vector3.up*.39f,.24f,_dogSpawnHits,~0,QueryTriggerInteraction.Ignore);
            if(n==_dogSpawnHits.Length)return false;
            for(int i=0;i<n;i++){
                var hit=_dogSpawnHits[i];
                if(hit!=null&&!hit.transform.IsChildOf(_adventurePlayer.transform)&&!hit.transform.IsChildOf(_adventureKluska.transform))return false;
            }
            return !checkRoute||DogClear(anchor,grounded);
        }
        private bool FindClearDogSpawn(Vector3 anchor,bool checkRoute,out Vector3 grounded)
        {
            var owner=_adventurePlayer.transform;
            // Only initialization / falling-through-world recovery uses this search.
            // The moving dog still uses DogWaypoint and its ordinary collision casts.
            for(int ring=0;ring<4;ring++){
                float radius=.95f+.45f*ring;
                for(int direction=0;direction<12;direction++){
                    float angle=direction*Mathf.PI/6f;
                    var spot=anchor+owner.rotation*new Vector3(Mathf.Sin(angle)*radius,0,-Mathf.Cos(angle)*radius);
                    if(TryDogSpawnPoint(spot,anchor,checkRoute,out grounded))return true;
                }
            }
            grounded=anchor;return false;
        }
        private void PlaceDogOnClearGround(Vector3 preferred,bool keepWait)
        {
            if(_adventureKluska==null||_adventurePlayer==null)return;
            var owner=_adventurePlayer.transform.position;
            bool safe=TryDogSpawnPoint(preferred,owner,!keepWait,out var grounded);
            if(!safe&&keepWait)safe=FindClearDogSpawn(preferred,false,out grounded);
            if(!safe)safe=FindClearDogSpawn(owner,true,out grounded);
            if(!safe)return;
            _adventureKluska.transform.position=grounded;
            if(keepWait){_adventureProgress.waitX=grounded.x;_adventureProgress.waitY=grounded.y;_adventureProgress.waitZ=grounded.z;}
            _trail.Reset();_trailRetry=0;
            Physics.SyncTransforms();
        }
        private Vector3 TrailPoint(int x,int z)=>_trailStart+new Vector3(.65f*x,0,.65f*z);

        private bool DogClear(Vector3 a,Vector3 b){
            var v=b-a;v.y=0;
            if(v.sqrMagnitude<.0001f)return true;
            int n=Physics.SphereCastNonAlloc(a+Vector3.up*.39f,.20f,v.normalized,_trailHits,v.magnitude,~0,QueryTriggerInteraction.Ignore);
            if(n==_trailHits.Length)return false;
            for(int i=0;i<n;i++){
                var hit=_trailHits[i].collider;
                if(hit!=null&&!hit.transform.IsChildOf(_adventurePlayer.transform)&&!hit.transform.IsChildOf(_adventureKluska.transform))return false;
            }
            return true;
        }
        private bool TrailEdge(int x,int z,int u,int v){
            var end=TrailPoint(u,v);
            return DogClear(TrailPoint(x,z),end) && TryDogGround(end,out _);
        }
        private Vector3 DogWaypoint(Vector3 from,Vector3 goal){
            if(DogClear(from,goal)){
                if(_trail.Searching||_trail.Steps.Count>0)_trail.Reset();
                _trailRetry=0;return goal;
            }
            if((_trailGoal-goal).sqrMagnitude>2.25f){_trail.Reset();_trailRetry=0;}
            if(!_trail.Searching&&_trail.Steps.Count==0&&Time.unscaledTime>=_trailRetry){
                _trailStart=from;_trailGoal=goal;
                _trail.Begin(Mathf.RoundToInt((goal.x-from.x)/.65f),Mathf.RoundToInt((goal.z-from.z)/.65f));
            }
            if(_trail.Searching){
                _trail.Advance(TrailEdge,20);
                if(!_trail.Searching && _trail.Steps.Count==0)_trailRetry=Time.unscaledTime+1.25f;
            }
            while(_trail.Steps.Count>0){
                var p=_trail.Steps.Peek();var next=TrailPoint(p.x,p.z);
                if((next-from).sqrMagnitude<.025f){_trail.Steps.Pop();continue;}
                if(DogClear(from,next))return next;
                _trail.Reset();_trailRetry=Time.unscaledTime+.15f;break;
            }
            return from;
        }

        // One dynamic mesh for the last ten actual footfalls, no per-step objects or colliders.
        private const int PawSlots=10,PawSides=8,PawSize=5*(PawSides+1);
        private Mesh _pawMesh;
        private MeshRenderer _pawSurface;
        private Vector3[] _pawVertices,_pawStamp;
        private Vector3 _pawLast;
        private int _pawCursor;
        private bool _pawStarted;
        private void CreatePawTrail()
        {
            var trail=new GameObject("Kluska / ślady łap");
            trail.transform.SetParent(_adventureRoot.transform,false);
            _pawMesh=new Mesh{name=trail.name};_pawMesh.MarkDynamic();_estateMeshes.Add(_pawMesh);
            _pawVertices=new Vector3[PawSlots*PawSize];_pawStamp=new Vector3[PawSize];
            var indices=new int[PawSlots*5*PawSides*3];
            var normals=new Vector3[_pawVertices.Length];
            void Pad(int index,float x,float z,float width,float depth)
            {
                int start=index*(PawSides+1);
                _pawStamp[start]=new Vector3(x,0,z);
                for(int i=0;i<PawSides;i++){
                    float a=2*Mathf.PI*i/PawSides;
                    _pawStamp[start+1+i]=_pawStamp[start]+new Vector3(Mathf.Sin(a)*width,0,Mathf.Cos(a)*depth);
                }
            }
            Pad(0,0,-.021f,.046f,.035f);
            for(int side=-1;side<=1;side+=2){
                Pad(side+2,side*.048f,.022f,.013f,.019f);
                Pad(side+3,side*.017f,.045f,.014f,.021f);
            }
            for(int i=0;i<normals.Length;i++)normals[i]=Vector3.up;
            for(int i=0;i<indices.Length/3;i++){
                int start=i/PawSides*(PawSides+1);
                indices[3*i]=start;indices[3*i+1]=start+1+i%PawSides;indices[3*i+2]=start+1+(i+1)%PawSides;
            }
            _pawMesh.vertices=_pawVertices;_pawMesh.normals=normals;_pawMesh.triangles=indices;
            trail.AddComponent<MeshFilter>().sharedMesh=_pawMesh;
            _pawSurface=trail.AddComponent<MeshRenderer>();
            _pawSurface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            _pawSurface.receiveShadows=false;
            _pawSurface.sharedMaterial=GraphicsEmissive("trop",new Color(.25f,.76f,.72f),.62f);
        }
        private void ClearPawTrail()
        {
            if(_pawStarted&&_pawSurface!=null)_pawSurface.enabled=false;
            _pawCursor=0;_pawStarted=false;
            if(_trailHint!=null&&_trailHint.style.display.value!=DisplayStyle.None)_trailHint.style.display=DisplayStyle.None;
        }
        private void MarkPawTrail(Vector3 previous,Vector3 position)
        {
            if(!_pawStarted){_pawLast=previous;_pawStarted=true;}
            Vector3 step=position-_pawLast;
            if(step.sqrMagnitude<.21f)return;
            if(step.sqrMagnitude>1.44f||Mathf.Abs(step.y)>.045f){ClearPawTrail();return;}
            if(_pawSurface==null)CreatePawTrail();
            if(_pawCursor==0&&!_pawSurface.enabled)System.Array.Clear(_pawVertices,0,_pawVertices.Length);
            step.y=0;
            var rotation=Quaternion.LookRotation(step);
            var centre=_pawLast+Vector3.up*.016f+rotation*Vector3.right*(_pawCursor%2==0?.068f:-.068f);
            for(int i=0;i<PawSize;i++)_pawVertices[_pawCursor*PawSize+i]=centre+rotation*_pawStamp[i];
            _pawCursor=(_pawCursor+1)%PawSlots;_pawLast=position;
            _pawMesh.vertices=_pawVertices;_pawMesh.RecalculateBounds();_pawSurface.enabled=true;
        }

        private void UpdateKluskaFollow()
        {
            if (_adventureKluska == null || _adventurePlayer == null) return;
            var dog=_adventureKluska.transform;var owner=_adventurePlayer.transform;
            var from=dog.position;
            _dogTravelSpeed=0;
            if(Time.unscaledTime<_petUntil){
                ClearPawTrail();
                var toward=owner.position-from;toward.y=0;
                if(toward.sqrMagnitude>.01f)dog.rotation=Quaternion.Slerp(dog.rotation,Quaternion.LookRotation(toward),1-Mathf.Exp(-10*Time.deltaTime));
                _kluskaMotion?.DogPose(false,false);
                return;
            }
            string command=LoboAdventureRules.ActiveScent(_adventureProgress);
            bool stay=_adventureProgress.dogStay&&!_adventureProgress.finaleStarted;
            if(stay||command!=_scentId||_adventureProgress.dogCarrying||_sniffTarget==null||
                !_sniffTarget.gameObject.activeInHierarchy){
                _adventureDogSniffing=false;_sniffTarget=null;
            }
            _kluskaMotion?.DogPose(stay,!stay&&(command!=""||_adventureDogSniffing));
            if(stay){
                ClearPawTrail();_kluskaMotion?.Locomotion("idle");return;
            }
            if(command!=_scentId){
                ClearPawTrail();
                if(command==""&&_scentId!="")_dogRecallUntil=Time.unscaledTime+5f;
                else if(command!="")_dogRecallUntil=0;
                _scentId=command;_trail.Reset();_nextHint=_trailRetry=0;_adventureLastDogAlert="";
                _trailHint.style.display=DisplayStyle.None;
            }
            LoboAdventureInteractable found=null;
            float radius=_adventureProgress.dogCarrying&&!_adventureProgress.finaleStarted?0:command!=""?float.PositiveInfinity:Time.unscaledTime<_dogRecallUntil?0f:3.0f;
            if(radius>0){
                Vector3 ownerPosition=owner.position;
                float bestSq=radius*radius;
                foreach(var clue in _adventureClueTargets){
                    if(clue==null||(command!=""&&clue.Id!=command)||
                       !LoboAdventureRules.CanApproachScent(_adventureProgress,clue.Id)||
                       !clue.gameObject.activeInHierarchy)continue;
                    var point=clue.transform.position;
                    float sq=(point-ownerPosition).sqrMagnitude;
                    if(sq>=bestSq||(command==""&&!DogClear(from,point)))continue;
                    found=clue;bestSq=sq;
                }
                if(found!=null)radius=Mathf.Sqrt(bestSq);
            }
            var goal=found!=null?found.transform.position:owner.position-owner.forward*.68f-owner.right*.85f;
            // Keep the destination outside solid props. Follow the doorway centre if the shoulder slot is in a wall.
            if(found!=null){
                float approach=found.Id switch {
                    "estate-par-till"=>.96f,"estate-par-book"=>.82f,"estate-par-file"=>1.08f,
                    "estate-par-door"=>1.12f,"estate-par-lock"=>.76f,"estate-par-grate"=>1.05f,_=>0
                };
                goal+=Vector3.forward*approach;
                // The west bench faces east. Approach the sealed tin from the path,
                // clear of its own solid collider and the adjacent two tins.
                if(found.Id==LoboAdventureRules.GymTin)goal+=new Vector3(.54f,0,-.26f);
            }else if(!DogClear(owner.position,goal)||!TryDogGround(goal,out _)){
                goal=owner.position-owner.forward;
                if(!DogClear(owner.position,goal)||!TryDogGround(goal,out _))goal=owner.position;
            }
            goal.y=from.y;
            var ownerGap=from-owner.position;ownerGap.y=0;
            float separation=ownerGap.magnitude;
            bool guiding=command!=""&&found!=null;
            // If Joanna walks onto a stopped dog, step aside before continuing the scent.
            if(separation<.66f){
                var away=ownerGap.sqrMagnitude>.0001f?ownerGap.normalized:owner.right;
                var side=from+away*.85f;
                if(DogClear(from,side)&&TryDogGround(side,out _))goal=side;
                else{
                    side=from+owner.right*.85f;
                    if(DogClear(from,side)&&TryDogGround(side,out _))goal=side;
                    else {side=from-owner.right*.85f;if(DogClear(from,side)&&TryDogGround(side,out _))goal=side;}
                }
            }
            if(_adventureProgress.dogCarrying&&!_adventureProgress.finaleStarted){goal=owner.position;goal.y=from.y;}
            bool waiting=!_adventureProgress.dogFetch&&guiding&&separation>4.1f&&Vector3.Dot(goal-from,owner.position-from)<0;
            if(!guiding&&separation>6f){goal=owner.position;goal.y=from.y;}
            // The trail grid samples a single height. Follow the stair centreline
            // in short supported steps instead of routing through the ramp.
            var root=_adventureRoot.transform;
            var local=root.InverseTransformPoint(from);
            var target=root.InverseTransformPoint(goal);
            var passage=LoboAdventureMapRules.DogPassage(local.x,local.z,target.x,target.z,_adventureProgress.finaleStarted);
            var route=passage.Via==""?goal:root.TransformPoint(new Vector3(passage.X,local.y,passage.Z));
            bool stair=local.x>18.3f&&local.x<28.4f&&Mathf.Abs(local.z+49.8f)<1.4f;
            var next=stair&&Mathf.Abs(route.x-from.x)>.65f?
                root.TransformPoint(new Vector3(local.x+Mathf.Sign(route.x-from.x)*.65f,local.y,Mathf.MoveTowards(local.z,-49.8f,.32f))):
                DogWaypoint(from,route);
            Vector3 delta=next-from;delta.y=0;
            float distance=delta.magnitude;
            bool arrived=(goal-from).sqrMagnitude<(found!=null?.64f:.25f);
            float speed=arrived||waiting||distance<.015f?0:separation>4.8f?5.8f:guiding?3.5f:Mathf.Lerp(1.55f,4.2f,separation/4f);
            float dt=LoboAdventureRules.AdventureFrameStep(Time.unscaledDeltaTime);
            var direction=waiting?owner.position-from:arrived&&found!=null?goal-from:delta;
            direction.y=0;
            if(speed>0){
                var dir=delta.normalized;
                var away=from-owner.position;away.y=0;
                if(!_adventureProgress.dogCarrying && away.sqrMagnitude<.86f && Vector3.Dot(dir,away)<0){
                    var tangent=Vector3.Cross(Vector3.up,dir);
                    if(Vector3.Dot(tangent,away)<0)tangent=-tangent;
                    var side=(dir*.28f+tangent).normalized;
                    if(DogClear(from,from+side*.4f)){dir=side;direction=side;}
                    else speed=0;
                }
                if(speed>0){
                    float alignment=Vector3.Dot(dog.forward,dir);
                    float braking=Mathf.Lerp(.48f,1f,Mathf.InverseLerp(.48f,1.50f,(goal-from).magnitude));
                    speed*=LoboAdventureRules.TurnStride(alignment)*braking;
                    var proposed=from+dir*Mathf.Min(distance,speed*dt);
                    if(DogClear(from,proposed)&&TryDogGround(proposed,out var supported))dog.position=supported;
                    else {_trail.Reset();_trailRetry=Time.unscaledTime+.15f;}
                }
            }else if(TryDogGround(from,out var grounded))dog.position=grounded;
            Vector3 travel=dog.position-from;travel.y=0;
            if(direction.sqrMagnitude>.0001f&&(!_adventureDogSniffing||travel.sqrMagnitude>.000001f))
                dog.rotation=Quaternion.Slerp(dog.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-10f*dt));
            _dogTravelSpeed=travel.magnitude/Mathf.Max(.001f,dt);
            _kluskaMotion?.MoveAt(_dogTravelSpeed,true,dt);
            if(!_adventureClueHints||!guiding){ClearPawTrail();return;}
            if(!stair)MarkPawTrail(local,root.InverseTransformPoint(dog.position));
            else if(_pawStarted)ClearPawTrail();
            if(Time.unscaledTime<_nextHint)return;
            _nextHint=Time.unscaledTime+.35f;
            var aim=separation>1.4f||waiting?dog.position:next;
            string way=LoboAdventureMapRules.Bearing(owner.position.x,owner.position.z,aim.x,aim.z,_adventureYaw,.15f);
            _trailHint.text=_adventureProgress.dogToPad?"Kluska • zostaw wolne miejsce na wadze":
                radius<2.6f&&arrived?"Kluska • zbadaj ślad obok niej":
                waiting?"Kluska czeka • "+way+" · "+Mathf.CeilToInt(separation)+" m":
                _trail.Searching?"Kluska • szuka przejścia":"Kluska • "+way+" · do tropu "+Mathf.CeilToInt(radius)+" m";
            _trailHint.style.display=DisplayStyle.Flex;
        }

        private GameObject _whistler;
        private Transform _cap;
        private Light _sporeLight;
        private TextMesh _mushroomSleep;

        private void BuildWhistler()
        {
            if(_adventureProgress.whistlerEaten)return;
            _whistler=new GameObject("Śpiący grzyb");
            _whistler.transform.SetParent(_adventureRoot.transform,false);
            _whistler.transform.localPosition=new Vector3(2.4f,.02f,-30.45f);
            var hit=_whistler.AddComponent<CapsuleCollider>();
            hit.radius=.33f;hit.height=.76f;hit.center=Vector3.up*.38f;
            var target=_whistler.AddComponent<LoboAdventureInteractable>();
            target.Id="estate-whistler";target.Prompt="Śpiący grzyb";
            // Individual rings describe the curved stem, gills, rim and asymmetric bell.
            Transform Grow(string title,Color color,params Vector2[] rings){
                const int segments=36;
                var vertices=new Vector3[rings.Length*segments];
                var triangles=new int[(rings.Length-1)*segments*6];
                int t=0;
                for(int r=0;r<rings.Length;r++)for(int j=0;j<segments;j++){
                    int k=r*segments+j;
                    float a=2*Mathf.PI*j/segments,y=rings[r].y;
                    float radius=rings[r].x*(1+.035f*Mathf.Sin(5*a));
                    vertices[k]=new Vector3(Mathf.Cos(a)*radius+.048f*Mathf.Sin(6*y),
                        y+radius*.07f*Mathf.Cos(3*a),Mathf.Sin(a)*radius*.95f);
                    if(r==0)continue;
                    int m=r*segments+(j+1)%segments;
                    triangles[t++]=k-segments;triangles[t++]=k;triangles[t++]=m;
                    triangles[t++]=k-segments;triangles[t++]=m;triangles[t++]=m-segments;
                }
                var mesh=new Mesh{name=title,vertices=vertices,triangles=triangles};
                mesh.RecalculateNormals();mesh.RecalculateBounds();_estateMeshes.Add(mesh);
                var part=new GameObject(title);part.transform.SetParent(_whistler.transform,false);
                part.AddComponent<MeshFilter>().sharedMesh=mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial=EstateMaterial(color);
                return part.transform;
            }
            Grow("Trzon",new Color(.84f,.72f,.55f),new Vector2(.12f,0),new Vector2(.13f,.08f),
                new Vector2(.074f,.23f),new Vector2(.062f,.36f),new Vector2(.09f,.48f));
            var glow=new Color(.14f,.79f,.69f);
            var gills=Grow("Blaszki",glow,new Vector2(.05f,.4f),new Vector2(.24f,.43f),new Vector2(.32f,.425f));
            _cap=Grow("Kapelusz",new Color(.61f,.11f,.27f),new Vector2(.31f,.42f),new Vector2(.33f,.45f),
                new Vector2(.30f,.50f),new Vector2(.21f,.60f),new Vector2(.12f,.644f),new Vector2(.001f,.66f));
            gills.SetParent(_cap,false);
            var luminous=EstateMaterial(glow);luminous.EnableKeyword("_EMISSION");luminous.SetColor("_EmissionColor",glow*1.35f);
            for(int i=0;i<11;i++){
                float a=i*2.4f,r=i%2==0?.24f:.148f;
                var fleck=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fleck.GetComponent<Collider>().enabled=false;Destroy(fleck.GetComponent<Collider>());
                fleck.transform.SetParent(_cap,false);
                fleck.transform.localPosition=new Vector3(Mathf.Cos(a)*r-.017f,r>.2f?.566f:.628f,Mathf.Sin(a)*r*.95f);
                fleck.transform.localScale=Vector3.one*(i%2==0?.047f:.033f);
                fleck.GetComponent<Renderer>().sharedMaterial=luminous;
            }
            _sporeLight=new GameObject("Poświata").AddComponent<Light>();
            _sporeLight.transform.SetParent(_whistler.transform,false);_sporeLight.transform.localPosition=Vector3.up*.33f;
            _sporeLight.range=2.5f;_sporeLight.color=glow;_sporeLight.shadows=LightShadows.None;
            // Comic-style sleeping cue, not another sound source or HUD overlay.
            var sleep=new GameObject("Grzyb / zZzZ");
            sleep.transform.SetParent(_whistler.transform,false);
            sleep.transform.localPosition=Vector3.up*1.04f;
            _mushroomSleep=sleep.AddComponent<TextMesh>();
            _mushroomSleep.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var letters=sleep.GetComponent<MeshRenderer>();
            BindAdventureWorldText(_mushroomSleep);
            letters.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            letters.receiveShadows=false;
            _mushroomSleep.text="zZzZ…";
            _mushroomSleep.fontSize=48;_mushroomSleep.characterSize=.085f;
            _mushroomSleep.fontStyle=FontStyle.Bold;
            _mushroomSleep.anchor=TextAnchor.MiddleCenter;_mushroomSleep.alignment=TextAlignment.Center;
            _mushroomSleep.color=new Color(.75f,1f,.88f);
            sleep.SetActive(false);
        }
        private void TickWhistler()
        {
            if(_whistler==null||!_whistler.activeSelf)return;
            float t=Time.unscaledTime;
            float distance=Vector3.Distance(_whistler.transform.position,_adventurePlayer.transform.position);
            _sporeLight.enabled=distance<14;
            if(_mushroomSleep!=null){
                float phase=_motionReduced?0:Mathf.Repeat(t*.52f,1f);
                var sleep=_mushroomSleep.transform;
                sleep.localPosition=new Vector3(.10f+phase*.18f,1.02f+phase*.32f,0f);
                bool visible=_shot==Interlude.None&&distance<11f&&_office!=null&&
                    !Physics.Linecast(_office.transform.position,sleep.position,~0,QueryTriggerInteraction.Ignore);
                sleep.gameObject.SetActive(visible);
                if(visible){
                    // TextMesh faces along -Z. Never show mirrored text or through walls.
                    sleep.rotation=_office.transform.rotation;
                    sleep.localScale=Vector3.one*(.92f+phase*.25f);
                    _mushroomSleep.color=new Color(.75f,1f,.88f,_motionReduced?1f:Mathf.Sin(Mathf.PI*Mathf.Clamp(phase,.12f,.88f)));
                }
            }
            if(distance>14)return;
            float breath=_motionReduced?0:Mathf.Sin(t*3);
            _cap.localRotation=Quaternion.Euler(0,0,breath*3);
            _sporeLight.intensity=1.35f+.42f*breath;
        }

        private enum Interlude { None, Whistler, Reunion, HomeMemory, HomeFinale, GarageFlashback, BombelBriefing, Cinema, Witness, Ranch, NightBus, Deposit, RanchPayroll, Shelter13, KryptaScene }
        private Interlude _shot;
        private VisualElement _film,_wash,_filmProgress;
        private Label _speaker,_subtitle;
        private Button _interludeSkip;
        private float _filmTime,_oldLens,_filmVoiceWaitUntil;
        private int _filmVoiceWaitBeat=-1;
        private AdventureModelMotion _filmSpeakerMotion;
        private bool FilmUsesActualVoice=>!_settings.subtitlesOnly&&NarrationAllowed()&&_narrationVolume>0;
        private void SetFilmSpeaker(AdventureModelMotion motion,float nominalSeconds){
            if(_filmSpeakerMotion!=motion)_filmSpeakerMotion?.SpeakFor(0);
            _filmSpeakerMotion=motion;
            motion?.SpeakFor(FilmUsesActualVoice?0:nominalSeconds);
        }
        private void UpdateFilmSpeechPose(){
            if(_filmSpeakerMotion==null||!FilmUsesActualVoice)return;
            bool playing=_nightPreparedPlayback?_tts!=null&&_tts.PreparedPlaybackActive:DeviceVoiceStatus()==4;
            // Do not move the lips while the actual recording buffers or has ended.
            _filmSpeakerMotion.SpeakFor(playing?.15f:0f);
        }

        private int _spoken;
        private Vector3 _oldEye;
        private Quaternion _oldView;
        private Transform _subject;
        private static readonly string[] Philosophy={
            "Joanno. Odłóż ten grzyb. Próbuję ci to powiedzieć od trzech lat.",
            "Jestem Kluska z rodu Klusek. Filozofka z dziada pradziada.",
            "Pradziad gonił własny ogon. Dopadł go i odkrył, że ból jest obustronny.",
            "Wy, ludzie, rzucacie nam patyk, a potem pytacie, po co wracamy.",
            "Wracamy po was. A cała prawda o tym świecie jest taka, że…"
        };
        private static readonly float[] WhistlerFilmTimes={0f,4.9f,9.5f,15.2f,20.6f,25.6f};
        // A reunion is an actual explanation of the investigation, not a greeting.
        private static readonly string[] Reunion={
            "Piotr! Miałeś iść po bułki. Czemu siedziałeś za tą bramką?",
            "U Michała odkurzacz wypluł moje wezwanie. Po zakupach przyszedłem się odwołać. Dostałem numerek dwieście siedemnaście.",
            "Telefon został w kuchni. Kluska znalazła twój szalik, a na kwitku numer kolejki. Otworzyłam bramkę.",
            "W raporcie są godziny potrącone mieszkańcom. Tyle czasu zbierali, że zabrakło im miejsca w szafie. Mamy dowód.",
            "Koniec czekania. Wyjdziemy stąd razem, tylko zdecydujemy, co zrobić z aktami. Kluska, prowadzisz.",
            "I tak, mam bułki. W torbie. Urząd jeszcze nie zdążył naliczyć im akcyzy."
        };
        private static readonly float[] ReunionFilmTimes={0,5.3f,14.0f,21.1f,28.9f,35.7f,41.9f};
        private void StartInterlude(Interlude kind,Transform subject)
        {
            if(_shot!=Interlude.None||subject==null)return;
            EndPetPose();
            _shot=kind;_subject=subject;_spoken=-1;_filmTime=0;
            _filmVoiceWaitBeat=-1;_filmVoiceWaitUntil=0;SetFilmSpeaker(null,0);
            BeginCinematicPresentation(kind);
            if(_mushroomSleep!=null)_mushroomSleep.gameObject.SetActive(false);
            _adventureRadioOpen=true;ResetAdventureTouch();NightVoice();
            CancelAmbientConversation();_socialNextAt=Time.unscaledTime+30;
            var facing=subject.position-_adventurePlayer.transform.position;facing.y=0;
            if(!HomeInterlude&&kind!=Interlude.GarageFlashback&&kind!=Interlude.BombelBriefing&&kind!=Interlude.Witness&&kind!=Interlude.Cinema&&kind!=Interlude.Deposit&&kind!=Interlude.RanchPayroll&&kind!=Interlude.Shelter13&&kind!=Interlude.KryptaScene&&facing.sqrMagnitude>.001f)_adventureJoanna.transform.rotation=Quaternion.LookRotation(facing);
            if(_adventureFocus!=null&&_estateActors.TryGetValue(_adventureFocus.Id,out var filmActor))
                filmActor.caption.gameObject.SetActive(false);
            if(_office!=null){
                _oldEye=_office.transform.localPosition;_oldView=_office.transform.localRotation;_oldLens=_office.fieldOfView;
                _filmCameraLastPosition=_office.transform.position;
                _filmCameraLastRotation=_office.transform.rotation;
                _filmCameraLastLens=_office.fieldOfView;
                _filmCameraBeat=-2;
            }
            _adventureHeader.style.display=DisplayStyle.None;_adventureHud.style.display=DisplayStyle.None;
            _film=new VisualElement();_film.style.position=Position.Absolute;
            _film.style.left=_film.style.right=_film.style.top=_film.style.bottom=0;
            _root.Add(_film);
            // Cinematic chrome is distinct from the play HUD and stays out of the picture.
            var head=new VisualElement();head.style.flexDirection=FlexDirection.Row;head.style.alignItems=Align.Center;
            head.style.paddingLeft=head.style.paddingRight=12;head.style.paddingTop=head.style.paddingBottom=6;
            head.style.backgroundColor=new Color(.025f,.045f,.069f,.88f);_film.Add(head);
            var title=AdventureLabel(head,FilmTitle(kind),12,CoverPaper,true);title.style.flexGrow=1;title.style.flexShrink=1;title.style.minWidth=0;
            var skip=_interludeSkip=CoverButton(head,"POMIŃ",EndInterlude);skip.style.minHeight=44;skip.style.flexShrink=0;
            _wash=new VisualElement{pickingMode=PickingMode.Ignore};_wash.style.flexGrow=1;_wash.style.minHeight=0;_film.Add(_wash);
            AddCinematicChrome(kind);
            var band=new VisualElement();band.style.backgroundColor=new Color(.014f,.025f,.041f,.985f);
            band.style.paddingLeft=band.style.paddingRight=IsCompactDevice?12:24;band.style.paddingTop=10;band.style.paddingBottom=14;
            band.style.flexShrink=0;band.style.alignItems=Align.Center;_film.Add(band);
            var track=new VisualElement();track.style.height=3;track.style.width=Length.Percent(100);track.style.maxWidth=1120;
            track.style.backgroundColor=new Color(.22f,.30f,.34f);track.style.marginBottom=9;band.Add(track);
            _filmProgress=new VisualElement();_filmProgress.style.height=3;_filmProgress.style.width=Length.Percent(0);_filmProgress.style.backgroundColor=new Color(.96f,.66f,.34f);track.Add(_filmProgress);
            _speaker=AdventureLabel(band,"",12,new Color(.96f,.69f,.43f),true);
            _speaker.style.width=Length.Percent(100);_speaker.style.maxWidth=1000;_speaker.style.marginBottom=3;
            _subtitle=AdventureLabel(band,"",IsCompactDevice?16+_captionBoost:19+_captionBoost,Color.white);
            _subtitle.style.width=Length.Percent(100);_subtitle.style.maxWidth=1080;_subtitle.style.alignSelf=Align.Center;
            _subtitle.style.whiteSpace=WhiteSpace.Normal;
            _subtitle.style.unityTextAlign=_speaker.style.unityTextAlign=TextAnchor.MiddleCenter;
            _joannaMotion?.Locomotion("idle");_kluskaMotion?.Locomotion("idle");
            _audio?.PlayPin();
        }
        // A recorded line can start late in WebGL (decode, network, mobile CPU).
        // Keep the current shot before its cut/fade while the real audio is
        // pending or playing. This also covers both home scenes and all endings.
        private float[] InterludeBeatTimes()=>_shot switch {
            Interlude.Whistler=>WhistlerFilmTimes,
            Interlude.Reunion=>ReunionFilmTimes,
            Interlude.HomeMemory=>_homeBeatTimes,
            Interlude.HomeFinale=>_homeBeatTimes,
            Interlude.GarageFlashback=>GarageFilmTimes,
            Interlude.BombelBriefing=>BombelFilmTimes,
            Interlude.Cinema=>CinemaFilmTimes,
            Interlude.Witness=>WitnessFilmTimes[_witnessReel],
            Interlude.Ranch=>RanchFilmTimes,
            Interlude.RanchPayroll=>PayrollTimes,
            Interlude.Shelter13=>ShelterTimes,
            Interlude.KryptaScene=>KryptaSceneTimes,
            Interlude.NightBus=>Line000Times,
            Interlude.Deposit=>DepositTimes,
            _=>null
        };
        private void TickInterlude()
        {
            if(Input.GetKeyDown(KeyCode.Escape)||_subject==null){EndInterlude();return;}
            float step=Mathf.Min(.15f,Time.unscaledDeltaTime)*(HomeInterlude?1f:Mathf.Clamp(_settings.speechRate,.75f,1.35f));
            float next=_filmTime+step;
            var times=InterludeBeatTimes();
            if(times!=null&&_spoken>=0&&_spoken+1<times.Length&&AmbientSpeechBusy()){
                float boundary=times[_spoken+1];
                float margin=Mathf.Abs(boundary-FilmLength())<.01f?.54f:.018f;
                if(next>=boundary-margin){
                    if(_filmVoiceWaitBeat!=_spoken){
                        _filmVoiceWaitBeat=_spoken;_filmVoiceWaitUntil=Time.unscaledTime+12f;
                    }
                    // A broken audio element must not trap the player; the skip
                    // button remains functional throughout this bounded wait.
                    if(Time.unscaledTime<_filmVoiceWaitUntil)
                        next=LoboAdventureRules.HoldFilmForVoice(_filmTime,next,boundary,margin);
                    else NightVoice();
                }
            }
            _filmTime=next;UpdateFilmSpeechPose();
            if(_filmProgress!=null)_filmProgress.style.width=Length.Percent(100*Mathf.Clamp01(_filmTime/FilmLength()));
            if(HomeInterlude){TickHomeScene();return;}
            if(_shot==Interlude.GarageFlashback){TickGarageFilm();return;}
            if(_shot==Interlude.BombelBriefing){TickBombelFilm();return;}
            if(_shot==Interlude.Witness){TickWitnessFilm();return;}
            if(_shot==Interlude.Deposit){TickDepositFilm();return;}
            if(_shot==Interlude.NightBus){TickLine000Film();return;}
            if(_shot==Interlude.RanchPayroll){TickPayroll();return;}
            if(_shot==Interlude.Shelter13){TickShelterFilm();return;}
            if(_shot==Interlude.KryptaScene){TickKryptaScene();return;}
            if(_shot==Interlude.Ranch){TickRanchFilm();return;}
            if(_shot==Interlude.Cinema){TickCinemaFilm();return;}
            if(_shot==Interlude.Reunion){TickReunionFilm();return;}
            // Remaining scene: Kluska's dream. Witnesses and Bombel use directed film sets.
            bool dog=_shot==Interlude.Whistler;
            int beat=0;while(beat+1<Philosophy.Length&&_filmTime>=WhistlerFilmTimes[beat+1])beat++;
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            Vector3 face=_adventurePlayer.transform.position-_subject.position;face.y=0;
            if(face.sqrMagnitude>.01f)_subject.rotation=Quaternion.Slerp(_subject.rotation,Quaternion.LookRotation(face),1-Mathf.Exp(-9*Time.unscaledDeltaTime));
            if(beat!=_spoken){
                _spoken=beat;_speaker.text="KLUSKA";_subtitle.text=AdventureCopy(Philosophy[beat]);NightVoice(Philosophy[beat],true);
                SetFilmSpeaker(_kluskaMotion,(WhistlerFilmTimes[beat+1]-WhistlerFilmTimes[beat])/Mathf.Max(.75f,_settings.speechRate));_kluskaMotion?.OneShot(beat==2?"eat":"wag-tail",1.3f);
                _kluskaMotion?.FilmLookAt(_adventureJoanna.transform.position+Vector3.up*1.52f,.42f);
                _joannaMotion?.FilmLookAt(_subject.position+Vector3.up*.40f,.34f);
            }
            _kluskaMotion?.Locomotion("idle");
            if(dog&&!_motionReduced)
                _wash.style.backgroundColor=Color.Lerp(new Color(.54f,.06f,.82f,.095f),new Color(.02f,.88f,.7f,.075f),.5f+.5f*Mathf.Sin(_filmTime*1.1f));
            else ApplyFilmFade(FilmLength());
        }

        private void FrameInterlude(){
            if(_office==null||_subject==null)return;
            if(HomeInterlude){FrameHomeScene();BlendInterludeCamera();return;}
            if(_shot==Interlude.GarageFlashback){FrameGarageFilm();BlendInterludeCamera();return;}
            if(_shot==Interlude.BombelBriefing){FrameBombelFilm();return;}
            if(_shot==Interlude.Witness){FrameWitnessFilm();return;}
            if(_shot==Interlude.Deposit){FrameDepositFilm();BlendInterludeCamera();return;}
            if(_shot==Interlude.NightBus){FrameLine000Film();BlendInterludeCamera();return;}
            if(_shot==Interlude.RanchPayroll){FramePayroll();BlendInterludeCamera();return;}
            if(_shot==Interlude.Shelter13){FrameShelterFilm();BlendInterludeCamera();return;}
            if(_shot==Interlude.KryptaScene){FrameKryptaScene();BlendInterludeCamera();return;}
            if(_shot==Interlude.Ranch){FrameRanchFilm();BlendInterludeCamera();return;}
            if(_shot==Interlude.Cinema){FrameCinemaFilm();BlendInterludeCamera();return;}
            if(_shot==Interlude.Reunion){FrameReunionFilm();BlendInterludeCamera();return;}
            // Whistler is the only remaining live dream scene. Keep Kluska's whole
            // silhouette in frame, with room for a reaction and a final two-shot.
            int beat=Mathf.Clamp(_spoken,0,Philosophy.Length-1);
            bool reaction=beat==3,wide=beat==4;
            Transform actor=reaction?_adventureJoanna.transform:_subject;
            Vector3 look=wide?Vector3.Lerp(_adventurePlayer.transform.position,_subject.position,.55f)+Vector3.up*.83f:
                actor.position+Vector3.up*(reaction?1.26f:.39f);
            Vector3 toward=(reaction?_subject.position:_adventurePlayer.transform.position)-actor.position;
            toward.y=0;if(toward.sqrMagnitude<.01f)toward=actor.forward;
            float t=_motionReduced?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(WhistlerFilmTimes[beat],WhistlerFilmTimes[beat+1],_filmTime));
            Vector3 ray=Quaternion.Euler(0,(reaction?-38f:46f)+t*5f,0)*toward.normalized;
            ray=(ray+Vector3.up*(reaction?.11f:.17f)).normalized;
            float dist=wide?3.30f:reaction?2.35f:2.05f;
            Vector3 eye=FilmSafeEye(look,ray,dist,actor);
            _office.fieldOfView=FilmLens(wide?48f:42f,wide?40f:32f);
            _office.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye,Vector3.up));
            BlendInterludeCamera();
        }

        private void EndInterlude(){
            if(_shot==Interlude.None)return;
            var ended=_shot;bool dream=ended==Interlude.Whistler,home=HomeInterlude,epilogue=ended==Interlude.HomeFinale;
            _joannaMotion?.FilmLookRelease();_kluskaMotion?.FilmLookRelease();
            foreach(var actor in _estateActors.Values)actor.motion?.FilmLookRelease();
            _garageMichalMotion?.FilmLookRelease();_garagePiotrMotion?.FilmLookRelease();
            _homeAsiaMotion?.FilmLookRelease();_homePiotrMotion?.FilmLookRelease();_homeDogMotion?.FilmLookRelease();
            SetFilmSpeaker(null,0);_shot=Interlude.None;_film?.RemoveFromHierarchy();_film=null;_filmProgress=null;_interludeSkip=null;_subject=null;
            _filmLetterboxTop=_filmLetterboxBottom=_filmColorGrade=null;
            _filmCameraBeat=-2;
            _adventureJoanna.transform.localRotation=Quaternion.identity;
            _socialNextAt=Time.unscaledTime+12;
            _adventureHeader.style.display=_adventureHud.style.display=DisplayStyle.Flex;
            _adventureRadioOpen=false;NightVoice();
            if(_office!=null){
                _office.fieldOfView=_oldLens;_office.transform.localPosition=_oldEye;_office.transform.localRotation=_oldView;
            }
            EndCinematicPresentation();
            _kluskaMotion?.SpeakFor(0);
            if(ended==Interlude.Deposit){FinishDepositFilm();return;}
            if(ended==Interlude.NightBus){
                _lineSet.gameObject.SetActive(false);
                _busSignalUntil=Time.unscaledTime+5f;
                _audio?.PlayPaperFlip();
                SetAdventureStatus("Bilet 000 • Otwórz torbę i odwróć bilet. Zdzisław rozpozna kasownik.");
                UpdateAdventureHud();SaveAdventureProgress();return;
            }
            if(ended==Interlude.RanchPayroll){FinishPayroll();return;}
            if(ended==Interlude.Shelter13){FinishShelterFilm();return;}
            if(ended==Interlude.KryptaScene){FinishKryptaScene();return;}
            if(ended==Interlude.Ranch){
                if(_ranchChair!=null)_ranchChair.SetActive(false);
                _adventureProgress.ranchMet=true;_adventureJoanna.transform.localRotation=Quaternion.identity;
                UpdateAdventureHud();SaveAdventureProgress();RanchTalk();return;
            }
            if(ended==Interlude.Witness){ClearHomeStage();TryEstateInteraction(WitnessIds[_witnessReel]);SaveAdventureProgress();return;}
            if(ended==Interlude.Cinema){FinishCinemaFilm();return;}
            if(ended==Interlude.GarageFlashback||ended==Interlude.BombelBriefing){CompleteCharacterFilm(ended);return;}
            if(home){ClearHomeStage();SaveAdventureProgress();if(epilogue)ShowCampaignEnding();else SetAdventureStatus("Wspomnienie: telefon został w domu. Kluska już zna kierunek do stacji.");return;}
            if(dream){
                _audio?.PlayStamp();_kluskaMotion?.OneShot("wag-tail",1.2f);
                EnsureKluskaBark();
                TryPlayKluskaBark(.64f);
                SetAdventureStatus("Hau. Koniec wykładu. W torbie został skrawek kapelusza. Daj go powąchać Klusce.");
            }else OpenPiotrChoice();
        }
        private void UpdateKluskaSense()
        {
            if (_adventureKluska == null || _kluskaMotion == null || _adventurePlayer == null)
                return;

            if(Time.unscaledTime<_petUntil||_dogTravelSpeed>=.22f||
               (!_adventureProgress.finaleStarted&&(_adventureProgress.dogStay||_adventureProgress.dogCarrying))||
               (_scentId==""&&Time.unscaledTime<_dogRecallUntil)){
                _sniffTarget=null;_adventureDogSniffing=false;_nextNoseProbe=0;
                return;
            }

            // Probe at rest only, at most ten times per second. Face the actual
            // object without interrupting the walk or restarting a clip each frame.
            var dog=_adventureKluska.transform;
            Vector3 origin=dog.position+Vector3.up*.32f;
            if(Time.unscaledTime>=_nextNoseProbe){
                _nextNoseProbe=Time.unscaledTime+.10f;
                float closest=float.PositiveInfinity;
                LoboAdventureInteractable sensed=null;
                foreach(var clue in _adventureClueTargets){
                    if(clue==null||(_scentId!=""&&clue.Id!=_scentId)||!clue.gameObject.activeInHierarchy)continue;
                    var delta=clue.transform.position+Vector3.up*.04f-origin;
                    float sq=delta.x*delta.x+delta.z*delta.z;
                    if(sq>=closest||!LoboAdventureRules.SniffInReach(sq,delta.y,_dogTravelSpeed,clue==_sniffTarget)||
                        !LoboAdventureRules.CanApproachScent(_adventureProgress,clue.Id))continue;
                    int hits=Physics.RaycastNonAlloc(origin,delta,_trailHits,delta.magnitude,~0,QueryTriggerInteraction.Ignore);
                    bool blocked=hits==_trailHits.Length;
                    for(int i=0;i<hits&&!blocked;i++){
                        var hit=_trailHits[i].collider;
                        if(hit!=null&&!hit.transform.IsChildOf(dog)&&!hit.transform.IsChildOf(_adventurePlayer.transform)&&
                           !hit.transform.IsChildOf(clue.transform))blocked=true;
                    }
                    if(!blocked){sensed=clue;closest=sq;}
                }
                _sniffTarget=sensed;
            }
            var best=_sniffTarget;
            _adventureDogSniffing=best!=null;
            if(best==null)return;
            Vector3 direction=best.transform.position-dog.position;
            direction.y=0f;
            if(direction.sqrMagnitude>.01f)
                dog.rotation=Quaternion.Slerp(dog.rotation,Quaternion.LookRotation(direction),
                    1-Mathf.Exp(-8f*LoboAdventureRules.AdventureFrameStep(Time.unscaledDeltaTime)));

            if (_adventureLastDogAlert != best.Id &&
                Time.unscaledTime - _adventureLastDogAlertAt > 1.2f)
            {
                // DogPose lowers the muzzle while the scent remains in reach.
                _adventureLastDogAlert = best.Id;
                _adventureLastDogAlertAt = Time.unscaledTime;
                if(_sfxEnabled){
                    EnsureKluskaBark();
                    TryPlayKluskaBark(.6f);
                    _kluskaBarkNextAt=Time.unscaledTime+32;
                }
                if(_adventureClueHints&&Time.unscaledTime>=_adventureToastUntil)
                    SetAdventureStatus("Kluska wskazuje trop • "+best.name+".");
            }
        }

        private readonly Collider[] _adventureNearby = new Collider[48];

        private readonly LoboAdventureInteractable[] _visibleTargets=new LoboAdventureInteractable[48];
        private readonly float[] _visibleScores=new float[48];
        private readonly Collider[] _targetShapes=new Collider[48];
        private int _visibleCount,_cycleIndex=-1;
        private Button _cycleControl;
        private bool _manualFocus,_promptTouch,_promptScent;
        private LoboAdventureInteractable _pressTarget;
        private string _pressAction;
        private Collider _focusShape;

        private void CycleAdventureFocus()
        {
            if(!_adventureActive||_adventureRadioOpen||_adventureEnding||_shot!=Interlude.None)return;
            UpdateAdventureFocus(true);
        }
        private void UsePressedTarget()
        {
            bool changed=!ReferenceEquals(_pressTarget,null)&&(_pressTarget!=_adventureFocus||_pressAction!=_adventureInteractControl.text);
            _pressTarget=null;
            if(!changed)TryAdventureInteract();
        }
        private void UpdateAdventureFocus(bool cycle=false)
        {
            if (_adventurePlayer == null || _adventurePrompt == null) return;
            Vector3 origin=_adventurePlayer.transform.position+Vector3.up*.9f;
            int count=Physics.OverlapSphereNonAlloc(origin,AdventureUseDistance,_adventureNearby,~0,QueryTriggerInteraction.Ignore);
            int visible=0;
            for(int i=0;i<count;i++)
            {
                var col=_adventureNearby[i];
                if(col==null)continue;
                var target=col.GetComponentInParent<LoboAdventureInteractable>();
                if(target==null||string.IsNullOrEmpty(target.Id)||!target.gameObject.activeInHierarchy)continue;
                Vector3 goal=col.ClosestPoint(origin);
                Vector3 delta=goal-origin;
                Vector3 flat=delta;flat.y=0;
                float alignment=flat.sqrMagnitude<.02f?1f:Vector3.Dot(_adventurePlayer.transform.forward,flat.normalized);
                if(alignment<-.05f || delta.sqrMagnitude<.0001f)continue;
                float distance=delta.magnitude;
                float score=distance+(1f-alignment)*1.5f;
                if(distance>AdventureUseDistance)continue;
                bool blocked=false;
                int rayCount=Physics.RaycastNonAlloc(origin,delta/distance,_adventureRayHits,
                    distance,~0,QueryTriggerInteraction.Ignore);
                for(int h=0;h<rayCount;h++)
                {
                    var collider=_adventureRayHits[h].collider;
                    if(collider==null || collider.transform.IsChildOf(_adventurePlayer.transform) ||
                       collider.transform.IsChildOf(target.transform))continue;
                    blocked=true;break;
                }
                // A saturated result buffer is treated as occluded, never as a free
                // line of sight; this keeps interaction robust in cluttered rooms.
                if(rayCount==_adventureRayHits.Length)blocked=true;
                if(blocked)continue;
                // Physics does not guarantee overlap order. Keep a single slot per target,
                // using its nearest visible collider and a stable order for manual cycling.
                int slot=0;
                while(slot<visible&&string.CompareOrdinal(_visibleTargets[slot].Id,target.Id)<0)slot++;
                if(slot<visible&&_visibleTargets[slot].Id==target.Id){
                    if(_visibleScores[slot]<=score)continue;
                }else{
                    for(int j=visible;j>slot;j--){
                        _visibleTargets[j]=_visibleTargets[j-1];_visibleScores[j]=_visibleScores[j-1];_targetShapes[j]=_targetShapes[j-1];
                    }
                    visible++;
                }
                _visibleTargets[slot]=target;_visibleScores[slot]=score;_targetShapes[slot]=col;
            }
            int previous=-1;
            for(int i=0;i<visible;i++)if(_visibleTargets[i]==_adventureFocus){previous=i;break;}
            for(int i=visible;i<_visibleCount;i++){_visibleTargets[i]=null;_targetShapes[i]=null;}
            int selected=LoboAdventureUiRules.ChooseTarget(_visibleScores,visible,previous,_manualFocus,cycle);
            _manualFocus=previous>=0&&(_manualFocus||(cycle&&visible>1));
            _focusShape=selected<0?null:_targetShapes[selected];
            var best=selected<0?null:_visibleTargets[selected];
            bool touchChanged=_promptTouch!=_adventureTouchMode;
            _promptTouch=_adventureTouchMode;
            if(visible!=_visibleCount||selected!=_cycleIndex||touchChanged){
                _visibleCount=visible;_cycleIndex=selected;
                _cycleControl.style.display=visible>1?DisplayStyle.Flex:DisplayStyle.None;
                if(visible>1)_cycleControl.text=(_promptTouch?"ZMIEŃ ":"[Q] ")+(selected+1)+"/"+visible;
            }
            bool talk=best!=null&&(_estateActors.ContainsKey(best.Id)||best.Id=="estate-park-goblin");
            string action=talk?"ROZMAWIAJ":best==null?"ZBADAJ":
                LoboAdventureUiRules.FieldAction(best.Id,_adventureProgress,
                    (best.Id=="estate-par-pad"||best.Id=="estate-par-lock")&&DogOnPad())??(best.Id switch{
                    "estate-coven"=>"GŁOSUJ","estate-cine-0" or "estate-cine-1" or "estate-cine-2"=>"WEŹ","estate-par-door"=>"OTWÓRZ","estate-par-book"=>"CZYTAJ","estate-whistler"=>"ZJEDZ","estate-letter"=>"OTWÓRZ","estate-board"=>"POŁĄCZ TROPY","estate-ikar-board"=>"ANALIZUJ AKTA","estate-carbon"=>"PRZESZUKAJ",
                    "estate-intercom"=>"ZADZWOŃ","estate-dumpsters"=>"CZYTAJ","estate-grazyna-coin"=>"PODNIEŚ","estate-damian-stamp"=>"PODNIEŚ",
                    "estate-dwarf-paragonek"=>"ODKRYJ","estate-dwarf-wiertarus"=>"ODKRYJ","estate-dwarf-zaginionek"=>"ODKRYJ",
                    "estate-lending"=>"CZYTAJ","estate-letterbox"=>"AWIZO","office-terminal"=>"WYPEŁNIJ",
                    "estate-scent"=>"WĄCHAJ","estate-bread-bag"=>"SPRAWDŹ Z KLUSKĄ",_=>"ZBADAJ"});
            bool scented=best!=null&&best==_sniffTarget&&_adventureClueHints;
            if(best!=_adventureFocus||touchChanged||_promptScent!=scented||
               (_adventurePrompt.style.display.value==DisplayStyle.Flex)!=(best!=null)){
                _adventureFocus=best;_promptScent=scented;
                _adventurePrompt.style.borderLeftColor=scented?FieldBrass:FieldMint;
                _adventurePrompt.text=best!=null?(scented?"Trop Kluski • ":"")+AdventureCopy(talk?best.Prompt:best.name)+(_promptTouch?"":" [E]"):"";
                _adventurePrompt.style.display=best!=null?DisplayStyle.Flex:DisplayStyle.None;
                _adventureInteractControl.style.display=_adventurePrompt.style.display;
            }
            if(_adventureInteractControl.text!=action)_adventureInteractControl.text=action;
        }

        private void TryAdventureInteract()
        {
            if(!_adventureActive||_adventureRadioOpen||_adventureEnding||_shot!=Interlude.None||_adventureInteractControl==null)return;
            var shown=_adventureFocus;
            string action=_adventureInteractControl.text;
            UpdateAdventureFocus();
            if(_adventureFocus==null||shown!=_adventureFocus||action!=_adventureInteractControl.text)return;
            string id = _adventureFocus.Id;
            if(TryFinaleInteraction(id)){UpdateAdventureHud();SaveAdventureProgress();return;}
            int previousEstateClues=_adventureProgress.estateClues;
            if(TryEstateInteraction(id)){
                if(previousEstateClues!=_adventureProgress.estateClues)_audio?.PlayStamp();
                UpdateAdventureHud();SaveAdventureProgress();return;
            }
            switch (id)
            {
                case "entry-door":
                    if(_adventureProgress.estateInitialized&&!_adventureProgress.estateSolved){SetAdventureStatus("Najpierw uporządkuj tropy na osiedlu.");return;}
                    _adventureProgress.entryOpened = true;
                    if (_adventureEntryDoor != null) _adventureEntryDoor.SetActive(false);
                    SetAdventureStatus("Drzwi ustąpiły. W środku czuć kurz i ozon.");
                    break;
                case "fuse":
                    if (LoboAdventureRules.Collect(_adventureProgress, "fuse"))
                    {
                        _adventureFocus.gameObject.SetActive(false);
                        SetAdventureStatus("Zabezpieczono bezpiecznik 25A.");
                    }
                    break;
                case "breaker":
                    if(_adventureProgress.powerRestored)
                        SetAdventureStatus("Zasilanie działa. Licznik kręci się na koszt spółdzielni.");
                    else if (LoboAdventureRules.RestorePower(_adventureProgress))
                    {
                        if (_adventureFlashlight != null) _adventureFlashlight.intensity = 2.4f;
                        SetAdventureStatus("Prąd wrócił. W dyżurce odezwał się magnetofon.");
                    }
                    else SetAdventureStatus("Puste gniazdo. Sprawdź biurko ochrony, potrzebujesz bezpiecznika 25 A.");
                    break;
                case "maintenance-log":
                    if (LoboAdventureRules.Collect(_adventureProgress, "maintenance-log"))
                    {
                        _adventureFocus.gameObject.SetActive(false);
                        SetAdventureStatus("Dziennik: „Sygnał wraca o 02:17. Pasmo kontrolne 98,4 MHz.”");
                    }
                    break;
                case "cassette":
                    if (LoboAdventureRules.Collect(_adventureProgress, "cassette"))
                    {
                        _adventureFocus.gameObject.SetActive(false);
                        SetAdventureStatus("Kaseta zabezpieczona. Na końcu nagrania słychać trzy krótkie impulsy.");
                    }
                    break;
                case "radio":
                    OpenAdventureRadio();
                    break;
                case "archive-door":
                    if (_adventureProgress.radioTuned) OpenAdventureArchive();
                    else SetAdventureStatus("Blokada aktywna. Najpierw uruchom nadajnik 98,4 FM.");
                    break;
                case "archive-file":
                    CompleteAdventure();
                    break;
            }
            UpdateAdventureHud();
            SaveAdventureProgress();
        }

        private void OpenAdventureRadio()
        {
            string requirement=LoboAdventureUiRules.RadioRequirement(_adventureProgress);
            if(requirement.Length!=0)
            {
                SetAdventureStatus(requirement);
                return;
            }
            _adventureRadioOpen = true;
            ResetAdventureTouch();
            _adventureFrequency = 94.0f;
            BuildRadioModal();
        }

        private void OpenLine000Radio(bool measured)
        {
            CancelAmbientConversation();
            NightVoice();ResetAdventureTouch();
            _adventureRadioOpen=true;
            _adventureFrequency=98f;
            _audio?.PlayPaperFlip();
            BuildRadioModal(true,measured);
        }

        private void BuildRadioModal(bool line=false,bool measured=false)
        {
            _adventureModal?.RemoveFromHierarchy();
            var panel=_adventureModal=new VisualElement();
            panel.AddToClassList("field-dialogue");
            panel.style.position=Position.Absolute;panel.style.bottom=8;
            panel.style.paddingLeft=panel.style.paddingRight=12;
            panel.style.paddingTop=panel.style.paddingBottom=9;
            StyleAdventurePanel(panel,FieldNight,FieldBrass);
            _adventureHud.Add(panel);LayoutAdventureDialogue();
            var content=new ScrollView(ScrollViewMode.Vertical);
            content.style.flexShrink=1;content.style.minHeight=0;panel.Add(content);
            AdventureLabel(content,line?(measured?"000  /  POMIAR ZDZISŁAWA ZAPISANY":"LINIA 000  /  ROZKŁAD NOCNY"):"NADAJNIK  /  PASMO FM",13,FieldBrass,true);
            if(line){
                var p=_adventureProgress;
                int index=Mathf.Max(0,p.busCheckCount-1)%LoboAdventureRules.BusScheduleJokes.Length;
                AdventureLabel(content,LoboAdventureRules.BusScheduleJokes[index],13,FieldText);
                AdventureLabel(content,"Na szybce „FM 98,?”. Kluska drapie cztery razy.",13,FieldMint,true);
                _audio?.PlayLine000Noise(false);
            }
            _adventureFrequencyLabel=AdventureLabel(content,"",23,Ice,true);
            var track=new VisualElement();
            track.style.height=24;track.style.marginTop=4;track.style.marginBottom=4;
            track.style.backgroundColor=FieldCard;content.Add(track);
            for(int i=1;i<36;i++){
                var mark=new VisualElement{pickingMode=PickingMode.Ignore};
                mark.style.position=Position.Absolute;mark.style.left=Length.Percent(i*100f/36);
                mark.style.bottom=1;mark.style.height=i%4==0?17:i%2==0?11:5;
                mark.style.width=1;mark.style.backgroundColor=FieldMint;track.Add(mark);
            }
            var needle=new VisualElement{pickingMode=PickingMode.Ignore};
            needle.style.position=Position.Absolute;needle.style.width=3;needle.style.top=0;needle.style.bottom=0;
            needle.style.backgroundColor=FieldBrass;track.Add(needle);
            var lamps=new VisualElement[3];var signals=new VisualElement();
            signals.style.flexDirection=FlexDirection.Row;signals.style.marginBottom=4;content.Add(signals);
            for(int i=0;i<lamps.Length;i++){
                var lamp=lamps[i]=new VisualElement();lamp.style.flexGrow=1;
                lamp.style.height=5;lamp.style.marginRight=3;signals.Add(lamp);
            }
            var status=AdventureLabel(content,"",13+_captionBoost,FieldText);
            int lastLit=-1;
            bool reacted=false;
            float lockStart=0;
            void UpdateSignal(){
                int lit=LoboAdventureRules.TunerLamps(_adventureFrequency,Time.unscaledTime-lockStart,_motionReduced);
                if(line){
                    if(!_motionReduced){
                        int phase=(int)(Time.unscaledTime*10f)%7;
                        needle.style.translate=new Translate(lit==0?(phase%3-1)*2f:0f,0f);
                        _adventureFrequencyLabel.style.opacity=lit==0&&(phase==1||phase==3)?.69f:1f;
                    }
                    if(lit==3&&!reacted){
                        reacted=true;_busSignalUntil=Time.unscaledTime+8f;
                        _kluskaMotion?.OneShot("wag-tail",1.3f);
                        _kluskaMotion?.SpeakFor(.65f);EnsureKluskaBark();TryPlayKluskaBark(.52f);
                    }
                    if(lit==3&&lastLit!=3)status.text="98,4 MHz  •  Kluska potwierdza. Datownik cofnął się do 1985.";
                }
                if(lastLit==lit)return;
                for(int i=0;i<3;i++)lamps[i].style.backgroundColor=i<lit?FieldMint:FieldCard;
                lastLit=lit;
            }
            void Tune(float value){
                float rounded=Mathf.Round(value*10f)/10f;
                if(lastLit>=0&&rounded==_adventureFrequency)return;
                _adventureFrequency=rounded;
                _adventureFrequencyLabel.text=_adventureFrequency.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture).Replace('.',',')+" MHz";
                needle.style.left=Length.Percent((_adventureFrequency-90)*100/18);
                status.text=line?LoboAdventureRules.Line000Hint(_adventureFrequency):LoboAdventureRules.SignalLocked(_adventureFrequency)
                    ?"Sygnał kasety rozpoznany. Zapisz częstotliwość."
                    :"Dziennik konserwatora • 98,4 MHz. Dostrój sygnał do trzech impulsów.";
                lockStart=Time.unscaledTime;UpdateSignal();
            }
            var slider=new Slider(90,108);
            slider.style.height=36;slider.showInputField=false;
            slider.SetValueWithoutNotify(_adventureFrequency);
            slider.RegisterValueChangedCallback(evt=>Tune(evt.newValue));
            content.Add(slider);Tune(_adventureFrequency);
            signals.schedule.Execute(UpdateSignal).Every(100);
            var row=new VisualElement();row.style.flexDirection=FlexDirection.Row;content.Add(row);
            foreach(float delta in new[]{-.1f,.1f}){
                var fine=AdventureAction(row,delta<0?"− 0,1":"+ 0,1",()=>SetAdventureFrequency(slider,delta));
                fine.style.flexGrow=1;fine.style.flexBasis=0;
            }
            var accept=AdventureAction(content,line?"WEZWIJ KURS 000":"ZAPISZ CZĘSTOTLIWOŚĆ",()=>{
                if(panel!=_adventureModal)return;
                if(line){
                    if(!LoboAdventureRules.ReceiveLine000(_adventureProgress,_adventureFrequency,Time.unscaledTime-lockStart,_motionReduced)){
                        status.text=LoboAdventureRules.Line000Hint(_adventureFrequency);
                        _audio?.PlayLine000Noise(false);return;
                    }
                    _adventureRadioOpen=false;panel.RemoveFromHierarchy();_adventureModal=null;
                    SaveAdventureProgress();StartLine000Film();return;
                }
                if(!LoboAdventureRules.TuneRadio(_adventureProgress,_adventureFrequency)){
                    status.text=_adventureFrequency<LoboAdventureRules.RequiredFrequency?
                        "Za nisko. Przesuń wskazówkę w prawo.":"Za wysoko. Przesuń wskazówkę w lewo.";
                    return;
                }
                _adventureRadioOpen=false;panel.RemoveFromHierarchy();_adventureModal=null;
                OpenAdventureArchive();
                SetAdventureStatus(LoboAdventureRules.CombatCleared(_adventureProgress) ? "Sygnał zsynchronizowany. Blokada archiwum została zwolniona." : "Sygnał poprawny. Najpierw odeprzyj Cienie, które blokują archiwum.");
                UpdateAdventureHud();SaveAdventureProgress();
            },true);
            var back=AdventureAction(panel,line?"WRÓĆ  /  SYGNAŁ W TORBIE":"WRÓĆ DO STACJI",()=>{
                _adventureRadioOpen=false;panel.RemoveFromHierarchy();_adventureModal=null;
            });
            back.style.flexShrink=0;
            if(line){
                _adventureDialogChoice=accept;_adventureDialogClose=back;
                panel.RegisterCallback<DetachFromPanelEvent>(evt=>{
                    if(evt.target==panel&&_adventureDialogChoice==accept)_adventureDialogChoice=_adventureDialogClose=null;
                });
            }
        }

        private void SetAdventureFrequency(Slider slider, float amount)
        {
            slider.value = Mathf.Clamp(Mathf.Round((_adventureFrequency + amount) * 10f) / 10f, 90f, 108f);
        }

        private void OpenAdventureArchive()
        {
            if (!LoboAdventureRules.CombatCleared(_adventureProgress)) { SetAdventureStatus("Archiwum blokują dwa Cienie stacji."); return; }
            if (!LoboAdventureRules.OpenArchive(_adventureProgress) && !_adventureProgress.archiveOpened) return;
            if (_adventureArchiveDoor != null) _adventureArchiveDoor.SetActive(false);
            if (_adventureArchiveFile != null) _adventureArchiveFile.SetActive(true);
            foreach (var target in _adventureRoot.GetComponentsInChildren<LoboAdventureInteractable>(true))
                if (target != null && target.Id == "radio") target.gameObject.SetActive(false);
        }

        private void CompleteAdventure()
        {
            if (!LoboAdventureRules.Complete(_adventureProgress)) return;
            if(_adventureArchiveFile!=null)_adventureArchiveFile.SetActive(false);
            SaveAdventureProgress();
            ShowFinaleTravelChoice();
        }

        private void ShowFinaleTravelChoice()
        {
            if(!_adventureActive||_adventureRadioOpen||_adventureEnding||_shot!=Interlude.None||!LoboAdventureRules.CanEnterFinale(_adventureProgress))return;
            CancelAmbientConversation();NightVoice();ResetAdventureTouch();
            _adventureEnding=_adventureRadioOpen=true;
            _adventureModal?.RemoveFromHierarchy();
            var panel=_adventureModal=new VisualElement();
            panel.AddToClassList("field-dialogue");
            panel.style.position=Position.Absolute;panel.style.bottom=8;
            panel.style.paddingLeft=panel.style.paddingRight=12;panel.style.paddingTop=panel.style.paddingBottom=9;
            StyleAdventurePanel(panel,new Color(.022f,.041f,.055f,.98f),Gold);
            _adventureHud.Add(panel);LayoutAdventureDialogue();
            var content=new ScrollView(ScrollViewMode.Vertical);content.style.flexShrink=1;content.style.minHeight=0;panel.Add(content);
            AdventureLabel(content,"AKTA ZABEZPIECZONE",20,Gold,true);
            AdventureLabel(content,"Piotr czeka w Urzędzie Rzeczy Zaginionych. Wybierz, kiedy tam pójdziecie.",14+_captionBoost,Color.white);
            AdventureLabel(content,LoboAdventureRules.FinaleTravelHint(_adventureProgress),13+_captionBoost,Ice);
            _adventureDialogChoice=FieldMenuButton(content,"IDŹ DO URZĘDU",EnterFinaleOffice,true);
            _adventureDialogClose=FieldMenuButton(content,"ZOSTAŃ NA OSIEDLU",ContinueAdventureExploration);
            FieldMenuButton(content,"ZAPISZ I WRÓĆ DO MENU",ExitAdventure);
        }

        private void ContinueAdventureExploration()
        {
            if(!LoboAdventureRules.CanEnterFinale(_adventureProgress))return;
            _adventureModal?.RemoveFromHierarchy();_adventureModal=null;
            _adventureDialogChoice=_adventureDialogClose=_adventureDialogUndo=null;
            _adventureRadioOpen=_adventureEnding=false;
            ResetAdventureTouch();UpdateAdventureHud();SaveAdventureProgress();
            SetAdventureStatus("Dokończ sprawy osiedla. Gdy zechcesz, wybierz URZĄD w panelu celu.");
        }

        private void ToggleAdventureFlashlight()
        {
            _adventureFlashlightOn = !_adventureFlashlightOn;
            if (_adventureFlashlight != null) _adventureFlashlight.enabled = _adventureFlashlightOn;
            if(_adventureTorchControl!=null)_adventureTorchControl.style.color=_adventureFlashlightOn?FieldBrass:FieldText;
            SetAdventureStatus(_adventureFlashlightOn ? "Latarka włączona." : "Latarka wyłączona.");
        }

        private void ExitAdventure()
        {
            if (!_adventureActive) return;
            NightVoice();
            _audio?.StopAll();
            SaveAdventureProgress();
            EndCinematicPresentation();
            SetEstateResolution(_previousResolution);
            ClearAdventureDepthLighting();ClearAdventureWorldText();ResetAdventureMap();
            _estateSun=null;
            CloseAdventureSettings();
            _adventureActive = false;
            _adventureRadioOpen = false;
            _adventureEnding = false;
            _adventureMobileMove = Vector2.zero;
            _adventureMobileLook = Vector2.zero;
            _adventureMovePointers.Clear();
            _adventureLookPointers.Clear();
            if (_adventureModal != null) _adventureModal.RemoveFromHierarchy();

            if (_adventureFlashlight != null) Destroy(_adventureFlashlight.gameObject);
            if (_office != null)
            {
                _office.transform.SetParent(_adventureCameraOldParent, true);
                _office.transform.position = _adventureCameraOldPosition;
                _office.transform.rotation = _adventureCameraOldRotation;
                _office.fieldOfView = _adventureCameraOldFov;
                _office.nearClipPlane = _adventureCameraOldNear;
                _office.farClipPlane = _adventureCameraOldFar;
                _office.clearFlags=_adventureCameraOldClear;_office.backgroundColor=_adventureCameraOldBackground;
            }

            ResetAdventureTouch();
            ClearAdventureSocialLife();
            _adventureOptionsControl=null;_finaleTravelControl=null;
            ClearParkComedy();
            SetFilmSpeaker(null,0);_shot=Interlude.None;_film?.RemoveFromHierarchy();_film=null;_filmProgress=null;_interludeSkip=null;_subject=null;
            ClearHomeStage();
            ClearAdventureCombat();
            _estateActors.Clear();_estateSigns.Clear();_estateGate=null;ClearEvidence();ClearEstateScenery();ClearParkVegetation();ClearAdventureGraphics();ClearNewWroclawQuests();ResetFinaleOffice();
            if (_adventureRoot != null) Destroy(_adventureRoot);
            foreach (var material in _adventureMaterials.Values)
                if (material != null) Destroy(material);
            _adventureMaterials.Clear();
            foreach (var texture in _adventureGeneratedTextures)
                if (texture != null) Destroy(texture);
            _adventureGeneratedTextures.Clear();
            _sniffTarget=null;_promptScent=false;
            _adventureRoot = _adventurePlayer = _adventureJoanna = _adventureKluska = null;
            _adventureCameraRig=null;
            _adventureController = null;
            _adventureDogAnimator = null;
            _adventureFocus=_pressTarget=null;_focusShape=null;_manualFocus=false;
            Array.Clear(_visibleTargets,0,_visibleCount);Array.Clear(_targetShapes,0,_visibleCount);
            _visibleCount=0;_cycleIndex=-1;_cycleControl=null;
            _adventureClueTargets.Clear();
            _adventureDogSniffing = false;
            _adventureLastDogAlert = "";
            _adventureFlashlight = null;
            _adventureHud = null;
            _adventureModal = null;
            RenderSettings.fog = _adventureOldFog;
            RenderSettings.fogColor = _adventureOldFogColor;
            RenderSettings.fogMode = _adventureOldFogMode;
            RenderSettings.fogDensity = _adventureOldFogDensity;
            RenderSettings.ambientMode=_adventureOldAmbientMode;
            RenderSettings.ambientSkyColor=_adventureOldAmbientSky;
            RenderSettings.ambientEquatorColor=_adventureOldAmbientEquator;
            RenderSettings.ambientGroundColor=_adventureOldAmbientGround;
            if(_adventureOldAmbientMode==AmbientMode.Flat)RenderSettings.ambientLight=_adventureOldAmbient;
            Cursor.visible = _adventureOldCursorVisible;
            Cursor.lockState = _adventureOldCursorLock;
            ScalePanel();
            ShowProductionLauncher();
        }
    }
}
