using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private readonly Transform[] _nightProps=new Transform[4];
        private readonly Button[] _nightTags=new Button[4];
        private readonly Texture2D[] _nightPrints=new Texture2D[4];
        private static readonly string[] NightModels={"portable_cassette_player","medical_box","vintage_flashlight","alarm_clock_01"};
        private static readonly float[] NightAngles={-16,14,-38,17};
        private readonly Vector3[] _rest=new Vector3[4];
        private Light _nightLight;
        private float _spin, _pitch, _cut, _lastX, _lastY;
        private int _grab=-1;
        private Label _angleHint;
        private Button _cameraTrigger;
        private bool NightActive => _screen=="night";
        private float NW => Screen.width / _panelSettings.scale;
        private float NH => Screen.height / _panelSettings.scale;
        private bool WideNight => NW>=720 && NW>NH*1.14f;

        private void BuildNightStage()
        {
            _fieldRoot=new GameObject("LOBO / Studio B");
            _fieldRoot.transform.position=new Vector3(110,0,0);
            var leather=FieldMaterial(new Color(.37f,.54f,.66f),Color.black);
            leather.mainTexture=Resources.Load<Texture2D>("Art/Office/leather");
            leather.mainTextureScale=new Vector2(6,6);
            leather.SetFloat("_Glossiness",.27f);
            FieldPart("Blat reżyserki",PrimitiveType.Cube,new Vector3(0,-.12f,0),new Vector3(38,.24f,24),leather);
            var strip=FieldMaterial(new Color(.63f,.41f,.19f),Color.black);
            strip.SetFloat("_Metallic",.72f);
            foreach(float z in new[]{-3.25f,3.25f})
                FieldPart("Inkrustacja",PrimitiveType.Cube,new Vector3(0,.002f,z),new Vector3(24,.005f,.016f),strip);
            for(int i=0;i<4;i++)
            {
                var joint=new GameObject(NightModels[i]).transform;
                joint.SetParent(_fieldRoot.transform,false);
                _nightProps[i]=joint;
                var obj=ImportFieldProp(NightModels[i],Vector3.zero,i==1?1.95f:1.55f,0);
                if(obj==null) continue;
                var mesh=obj.GetComponentInChildren<Renderer>();
                obj.transform.SetParent(joint,true);
                obj.transform.position+=joint.position-mesh.bounds.center;
                mesh.sharedMaterial.SetFloat("_Metallic",i==2?.32f:.12f);
                mesh.sharedMaterial.SetFloat("_Glossiness",i==2?.52f:.33f);
                // Face the recorder and dial up. Keep the handle and torch on the desk.
                obj.transform.localRotation=Quaternion.Euler(i==0||i==3?90:0,0,0);
            }

            void Pool(Color tint,Vector3 position,float strength)
            {
                var go=new GameObject("Practical");
                go.transform.SetParent(_fieldRoot.transform,false);
                go.transform.localPosition=position;
                var l=go.AddComponent<Light>();
                l.color=tint; l.type=LightType.Point; l.range=8; l.intensity=strength;
                l.shadows=LightShadows.None;
                _nightLight=l;
            }
            Pool(new Color(.32f,.64f,1),new Vector3(2,3,2),3.7f);
            Pool(new Color(1,.68f,.38f),new Vector3(-2,3,-1),3.4f);
        }

        private void LayoutNight()
        {
            bool vertical=NW<NH;
            for(int i=0;i<4;i++)
            {
                float x=(i%2==0?-1:1)*(vertical?1.13f:1.66f);
                float z=(i<2?1:-1)*1.12f;
                _rest[i]=new Vector3(x,i==0?.24f:i==1?.22f:i==2?.38f:.32f,z);
            }
        }

        private void NightDragSurface(VisualElement area)
        {
            area.RegisterCallback<PointerDownEvent>(e=>{
                if(_grab!=-1)return;
                _grab=e.pointerId; _lastX=e.position.x; _lastY=e.position.y;
                area.CapturePointer(_grab);
            });
            area.RegisterCallback<PointerMoveEvent>(e=>{
                if(e.pointerId!=_grab)return;
                _spin+=(e.position.x-_lastX)*320/Mathf.Min(NW,NH);
                _pitch=Mathf.Clamp(_pitch+(e.position.y-_lastY)*.45f,-48,48);
                _lastX=e.position.x; _lastY=e.position.y;
            });
            area.RegisterCallback<PointerUpEvent>(e=>{
                if(e.pointerId==_grab){area.ReleasePointer(_grab);_grab=-1;}
            });
            area.RegisterCallback<PointerCaptureOutEvent>(e=>_grab=-1);
        }

        private void UpdateNightStage()
        {
            if(_office==null || _fieldRoot==null)return;
            bool home=_page==NightPage.Home || _page==NightPage.Reset;
            bool inspect=_page==NightPage.Detail;
            bool field=_page==NightPage.Desk;
            bool replay=_page==NightPage.Replay;
            float elapsed=Time.unscaledTime-_cut;
            float t=_motionReduced?0:Time.unscaledTime;
            float blend=_motionReduced?1:1-Mathf.Exp(-Time.unscaledDeltaTime*10);
            var origin=_fieldRoot.transform.position;
            int focus=inspect?_item:replay?elapsed<2?1:elapsed<4?0:2:-1;
            var center=home?new Vector3(.35f,0,.2f):Vector3.zero;
            if(replay)center=_rest[focus];
            var tilt=home?48:inspect?64:72;
            float aspect=_office.aspect;
            float distance=inspect?Mathf.Max(4.5f,3.2f/aspect):
                home?Mathf.Max(6.7f,5.6f/aspect):replay?5.5f:Mathf.Max(9,6.35f/aspect);
            float drift=Mathf.Sin(t*.31f);
            var rot=Quaternion.Euler(tilt+drift*.7f,home?-19+drift*4:drift*1.6f,0);
            _office.transform.SetPositionAndRotation(origin+center-rot*Vector3.forward*distance,rot);
            var lens=Matrix4x4.Perspective(44,aspect,.1f,65f);
            lens.m02=home && WideNight?-.32f:!field && !home && !inspect && !replay && WideNight?.32f:0;
            lens.m12=home?(WideNight?0:-.49f):field?-.09f:inspect||replay?-.16f:WideNight?0:-.40f;
            _office.projectionMatrix=lens;
            if(_nightLight!=null)
            {
                _nightLight.transform.localPosition=new Vector3(-1.6f+drift*.5f,3,-1);
                _nightLight.intensity=_page==NightPage.Radio && !_motionReduced?3.5f+Mathf.Sin(t*4):3.5f;
            }
            for(int i=0;i<4;i++)
            {
                Transform tr=_nightProps[i];
                bool close=inspect && i==_item;
                tr.gameObject.SetActive(!inspect || close);
                if(inspect && !close)continue;
                var target=close?new Vector3(0,1.04f,0):_rest[i];
                var rotation=close?Quaternion.Euler(-26+_pitch,0,_spin):
                    Quaternion.Euler(0,NightAngles[i],0);
                // For close-ups turn about the screen vertical, exposing the underside.
                if(close)rotation=rot*Quaternion.Euler(_pitch,_spin,0)*Quaternion.Euler(-90,0,0);
                tr.localPosition=Vector3.Lerp(tr.localPosition,target,blend);
                tr.localRotation=Quaternion.Slerp(tr.localRotation,rotation,blend);
                if(field && _nightTags[i]!=null)
                {
                    Vector3 pixel=_office.WorldToViewportPoint(tr.position);
                    _nightTags[i].style.left=Mathf.Clamp(pixel.x*NW-65,3,NW-133);
                    _nightTags[i].style.top=Mathf.Clamp((1-pixel.y)*NH-49,49,NH-165);
                }
            }
            if(inspect && _angleHint!=null)
            {
                float delta=Mathf.DeltaAngle(_spin,180);
                bool hit=Mathf.Abs(delta)<=32 && Mathf.Abs(_pitch)<30 && elapsed>.35f;
                var line=hit?"Ostrość  /  ślad widoczny":Mathf.Abs(_pitch)>=30?"Wyrównaj pion":"Obróć na spód   /   "+Mathf.RoundToInt(Mathf.Abs(delta))+"°";
                if(_angleHint.text!=line)_angleHint.text=line;
                if(_cameraTrigger!=null && _cameraTrigger.enabledSelf!=hit)_cameraTrigger.SetEnabled(hit);
            }
            if(replay && _angleHint!=null)
            {
                if(_angleHint.text!=_nightFacts[focus]){_angleHint.text=_nightFacts[focus];_audio?.PlayPin();}
            }
        }

        private void NightPhoto()
        {
            if(!_night.Photograph(_item,Mathf.DeltaAngle(_spin,180)))return;
            _audio?.PlayStamp();
            CaptureFieldPhoto(true);
            _nightPrints[_item]=_fieldPhoto;
            _fieldPhoto=null;
            NightGo(_night.Pending?NightPage.Radio:NightPage.Detail);
        }
    }
}
