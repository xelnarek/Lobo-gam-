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
        private readonly float[] _propRadius=new float[4];
        private readonly float[] _clearance=new float[4];
        private GameObject _nightScenery;
        private GameObject _nightCorridor;
        private const float NightZoneSpacing=16f;
        private readonly GameObject[] _nightDocuments=new GameObject[3];
        private readonly GameObject[] _nightLockPoints=new GameObject[3];
        private readonly Material[] _nightPointMaterials=new Material[3];
        private Light _nightScanLight;
        private int CurrentNightZone => _night==null?0:_night.zone;
        private static float NightZoneX(int zone) => zone*NightZoneSpacing;
        private int _frameCount;
        private float _sampleTime;
        private bool _nightEconomy;
        private Label _nightPerf;

        private void MeasureScene()
        {
            _sampleTime+=Time.unscaledDeltaTime;
            _frameCount++;
            if(_sampleTime<3)return;
            int fps=Mathf.RoundToInt(_frameCount/_sampleTime);
            _sampleTime=0;
            _frameCount=0;
            if(_qualityProfile==0 && fps<(IsCompactDevice?24:40) && !_nightEconomy)
            {
                _nightEconomy=true;
                QualitySettings.antiAliasing=0;
                QualitySettings.shadows=ShadowQuality.Disable;
                if(_nightLight!=null)_nightLight.renderMode=LightRenderMode.ForceVertex;
            }
            if(_nightPerf!=null)_nightPerf.text=fps+" FPS";
        }
        private bool _titleShown;
        private float _titleStart=-20;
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
            BuildBureau();
            _fieldRoot.transform.position=new Vector3(110,0,0);
            _nightEconomy=false;
            _sampleTime=0;_frameCount=0;
            var leather=FieldMaterial(new Color(.19f,.32f,.42f),Color.black);
            leather.mainTexture=Resources.Load<Texture2D>("Art/Office/leather");
            leather.mainTextureScale=new Vector2(6,6);
            leather.SetFloat("_Glossiness",.27f);
            FieldPart("Blat reżyserki",PrimitiveType.Cube,new Vector3(0,-.12f,0),new Vector3(12,.24f,10),leather);
            var corridorMetal=FieldMaterial(new Color(.16f,.21f,.24f),Color.black);
            corridorMetal.mainTexture=Resources.Load<Texture2D>("Art/Office/plaster");
            corridorMetal.mainTextureScale=new Vector2(3,3);
            FieldPart("Stół dozoru",PrimitiveType.Cube,new Vector3(NightZoneSpacing,-.12f,0),new Vector3(10,.24f,8),corridorMetal);
            var floor=FieldMaterial(new Color(.06f,.085f,.105f),Color.black);
            FieldPart("Posadzka studia",PrimitiveType.Cube,new Vector3(0,-1.2f,0),new Vector3(14,.22f,12),floor);
            FieldPart("Posadzka korytarza",PrimitiveType.Cube,new Vector3(NightZoneSpacing,-1.2f,0),new Vector3(12,.22f,10),floor);
            var strip=FieldMaterial(new Color(.63f,.41f,.19f),Color.black);
            strip.SetFloat("_Metallic",.72f);
            foreach(float z in new[]{-3.25f,3.25f})
                FieldPart("Inkrustacja",PrimitiveType.Cube,new Vector3(0,.002f,z),new Vector3(12,.005f,.016f),strip);
            _nightScenery=new GameObject("Archiwum stacji");
            _nightScenery.transform.SetParent(_fieldRoot.transform,false);
            var border=FieldMaterial(new Color(.63f,.62f,.56f),Color.black);
            var print=FieldMaterial(Color.white,Color.black);
            SetPrint(print,"classic");
            void PrintLayer(string name,Vector3 pos,Vector3 scale,Material material,float angle)
            {
                var sheet=FieldPart(name,PrimitiveType.Cube,pos,scale,material);
                sheet.transform.SetParent(_nightScenery.transform,true);
                sheet.transform.localRotation=Quaternion.Euler(0,angle,0);
            }
            PrintLayer("Odbitka",new Vector3(-3.7f,.012f,1.3f),new Vector3(2.42f,.016f,1.7f),border,-16);
            PrintLayer("Studio B",new Vector3(-3.68f,.024f,1.38f),new Vector3(2.24f,.006f,1.35f),print,-16);
            PrintLayer("Odbitka",new Vector3(3.84f,.012f,-1.7f),new Vector3(2.43f,.016f,1.7f),border,17);
            var second=FieldMaterial(Color.white,Color.black);
            SetPrint(second,"spy");
            PrintLayer("Korytarz",new Vector3(3.86f,.026f,-1.64f),new Vector3(2.24f,.006f,1.35f),second,17);
            // Physical surroundings distinguish studio from the service corridor.
            var wall=FieldMaterial(new Color(.11f,.17f,.22f),Color.black);
            wall.mainTexture=Resources.Load<Texture2D>("Art/Office/plaster");
            wall.mainTextureScale=new Vector2(3,2);
            var screen=FieldMaterial(new Color(.08f,.23f,.25f),new Color(.025f,.12f,.15f));
            GameObject StudioPart(string title,Vector3 position,Vector3 size,Material mat)
            {var part=FieldPart(title,PrimitiveType.Cube,position,size,mat);part.transform.SetParent(_nightScenery.transform,true);return part;}
            StudioPart("Akustyczna ściana studia",new Vector3(0,1.10f,4.6f),new Vector3(12,4,.28f),wall);
            for(int i=0;i<7;i++)StudioPart("Panel akustyczny",new Vector3(-4.2f+i*1.4f,1.4f,4.38f),new Vector3(1.16f,2.4f,.12f),leather);
            StudioPart("Szyba reżyserki",new Vector3(-3.8f,1.1f,4.0f),new Vector3(3.3f,1.65f,.14f),screen);
            StudioPart("Konsola radiowa",new Vector3(1.9f,.42f,3.55f),new Vector3(3.0f,.84f,.9f),corridorMetal);
            for(int i=0;i<6;i++)StudioPart("Podświetlony kanał audio",new Vector3(.73f+.46f*i,.85f,3.42f),new Vector3(.25f,.025f,.52f),screen);
            _nightCorridor=new GameObject("Korytarz techniczny / Chłodnia B");_nightCorridor.transform.SetParent(_fieldRoot.transform,false);
            GameObject HallPart(string title,Vector3 position,Vector3 size,Material mat)
            {position.x+=NightZoneSpacing;var part=FieldPart(title,PrimitiveType.Cube,position,size,mat);part.transform.SetParent(_nightCorridor.transform,true);return part;}
            HallPart("Ściana chłodni",new Vector3(0,1.0f,3.4f),new Vector3(10,4,.3f),wall);
            HallPart("Metalowe drzwi",new Vector3(0,1.0f,3.19f),new Vector3(2.5f,3.5f,.16f),corridorMetal);
            HallPart("Rygiel zewnętrzny",new Vector3(.98f,1.07f,3.04f),new Vector3(.60f,.18f,.18f),strip);
            HallPart("Kontrolka zamka",new Vector3(1.65f,1.6f,3.08f),new Vector3(.20f,.30f,.065f),screen);
            HallPart("Regał dozoru",new Vector3(-3.6f,.68f,2f),new Vector3(2.0f,1.35f,.80f),wall);
            for(int i=0;i<3;i++)
            {
                var paper=FieldMaterial(new Color(.72f,.73f,.68f),Color.black);
                _nightDocuments[i]=FieldPart("Dokument z kieszeni "+(i+1),PrimitiveType.Cube,new Vector3(0,0,0),new Vector3(.72f,.035f,.46f),paper);
                _nightDocuments[i].SetActive(false);
                _nightPointMaterials[i]=FieldMaterial(new Color(.16f,.22f,.25f),Color.black);
                _nightLockPoints[i]=FieldPart("Miejsce sprawdzenia rygla "+(i+1),PrimitiveType.Cube,new Vector3(0,0,0),new Vector3(.64f,.08f,.49f),_nightPointMaterials[i]);
                _nightLockPoints[i].SetActive(false);
            }
            var searchLight=new GameObject("Latarka dowodowa");searchLight.transform.SetParent(_fieldRoot.transform,false);
            _nightScanLight=searchLight.AddComponent<Light>();_nightScanLight.type=LightType.Spot;_nightScanLight.color=new Color(.72f,.88f,1);_nightScanLight.range=5;_nightScanLight.spotAngle=30;_nightScanLight.intensity=4;_nightScanLight.shadows=LightShadows.None;_nightScanLight.enabled=false;
            var lamp=ImportFieldProp("field_lamp",new Vector3(3.36f,.02f,1.44f),2.16f,-48);
            if(lamp!=null)lamp.transform.SetParent(_nightScenery.transform,true);
            for(int i=0;i<4;i++)
            {
                var joint=new GameObject(NightModels[i]).transform;
                joint.SetParent(_fieldRoot.transform,false);
                _nightProps[i]=joint;
                var obj=ImportFieldProp(NightModels[i],Vector3.zero,i==1?1.95f:1.55f,0);
                if(obj==null) continue;
                var mesh=obj.GetComponentInChildren<Renderer>();
                obj.transform.SetParent(joint,true);

                mesh.sharedMaterial.SetFloat("_Metallic",i==2?.32f:.12f);
                mesh.sharedMaterial.SetFloat("_Glossiness",i==2?.52f:.33f);
                // Face the recorder and dial up. Keep the handle and torch on the desk.
                obj.transform.localRotation=Quaternion.Euler(i==0||i==3?180:-90,0,0);
                Bounds bounds=mesh.bounds;
                foreach(var part in obj.GetComponentsInChildren<Renderer>(true))bounds.Encapsulate(part.bounds);
                obj.transform.position+=joint.position-bounds.center;
                _clearance[i]=bounds.extents.y+.012f;
                _propRadius[i]=bounds.extents.magnitude;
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
            Pool(new Color(.30f,.72f,.78f),new Vector3(NightZoneSpacing+2,3,1),3.5f);
            Pool(new Color(1,.68f,.38f),new Vector3(-2,3,-1),3.4f);
        }

        private GameObject _bureau;
        private Transform _tray,_safeDoor;
        private int _dial;
        private int _hoverProp=-1;
        private float _inspectZoom=1;
        private void BuildBureau()
        {
            _bureau=new GameObject("Dyżurka");
            _bureau.transform.SetParent(_fieldRoot.transform,false);
            var steel=FieldMaterial(new Color(.12f,.23f,.27f),Color.black);
            steel.SetFloat("_Metallic",.45f);
            var enamel=FieldMaterial(new Color(.36f,.43f,.43f),Color.black);
            var brass=FieldMaterial(new Color(.78f,.49f,.2f),Color.black);
            brass.SetFloat("_Metallic",.6f);
            var ink=FieldMaterial(new Color(.035f,.055f,.08f),Color.black);
            Transform Part(Transform parent,string label,Vector3 position,Vector3 size,Material mat,PrimitiveType shape=PrimitiveType.Cube)
            {
                var part=FieldPart(label,shape,position,size,mat);
                part.transform.SetParent(parent,false);
                return part.transform;
            }
            Transform Pivot(string label,Vector3 pos)
            {
                var joint=new GameObject(label).transform;
                joint.SetParent(_bureau.transform,false);joint.localPosition=pos;
                return joint;
            }
            Part(_bureau.transform,"Kaseta",new Vector3(-.84f,.25f,.2f),new Vector3(1.48f,.5f,1.22f),steel);
            _tray=Pivot("Szuflada",new Vector3(-.84f,.28f,-.41f));
            Part(_tray,"Dno",new Vector3(0,-.16f,.53f),new Vector3(1.35f,.04f,1.06f),ink);
            Part(_tray,"Akta",new Vector3(0,-.11f,.48f),new Vector3(.84f,.05f,.62f),enamel);
            Part(_tray,"Front",Vector3.zero,new Vector3(1.38f,.4f,.07f),enamel);
            Part(_tray,"Uchwyt",new Vector3(0,0,-.08f),new Vector3(.44f,.06f,.08f),brass);
            Part(_bureau.transform,"Sejf",new Vector3(.83f,.34f,.2f),new Vector3(1.38f,.68f,1.32f),steel);
            Part(_bureau.transform,"Wnętrze",new Vector3(.83f,.69f,.2f),new Vector3(1.17f,.03f,1.12f),ink);
            Part(_bureau.transform,"Kopia",new Vector3(.85f,.72f,.2f),new Vector3(.76f,.02f,.71f),enamel);
            _safeDoor=Pivot("Zawias",new Vector3(.24f,.77f,.2f));
            Part(_safeDoor,"Pokrywa",new Vector3(.59f,0,0),new Vector3(1.19f,.08f,1.15f),enamel);
            Part(_safeDoor,"Tarcza",new Vector3(.61f,.07f,0),new Vector3(.47f,.06f,.47f),ink,PrimitiveType.Cylinder);
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/5;
                Part(_safeDoor,"Podziałka",new Vector3(.61f+.17f*Mathf.Sin(a),.135f,.17f*Mathf.Cos(a)),new Vector3(.022f,.012f,.04f),brass).localRotation=Quaternion.Euler(0,36*i,0);
            }
            _bureau.SetActive(false);
        }

        private void TickBureau(float blend)
        {
            bool open=_page==NightPage.Bureau;
            if(_bureau.activeSelf!=open)_bureau.SetActive(open);
            if(!open)return;
            _bureau.transform.localPosition=new Vector3(NightZoneX(CurrentNightZone),0,.2f);
            _tray.localPosition=Vector3.Lerp(_tray.localPosition,new Vector3(-.84f,.28f,_night.drawer?-1.24f:-.41f),blend);
            _safeDoor.localRotation=Quaternion.Slerp(_safeDoor.localRotation,Quaternion.Euler(0,0,_night.unlocked?104:0),blend);
            if(_nightLight!=null)_nightLight.color=_night.ultraviolet?new Color(.44f,.25f,1f):new Color(1,.68f,.38f);
        }

        private void LayoutNight()
        {
            bool vertical=NW<NH;
            for(int i=0;i<4;i++)
            {
                float x=NightZoneX(LoboNightCase.ZoneOf(i))+(i%2==0?-1:1)*(vertical?.93f:1.55f);
                float z=vertical?(i%2==0?.62f:-.64f):.08f;
                _rest[i]=new Vector3(x,_clearance[i],z);
                if(_page==NightPage.Home || _page==NightPage.Desk)
                {
                    _nightProps[i].localPosition=_rest[i];
                    _nightProps[i].localRotation=Quaternion.Euler(0,NightAngles[i],0);
                }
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
            MeasureScene();
            bool home=_page==NightPage.Home || _page==NightPage.Reset;
            bool inspect=_page==NightPage.Detail;
            bool field=_page==NightPage.Desk;
            bool replay=_page==NightPage.Replay;
            int zone=home?0:CurrentNightZone;
            if(replay)zone=LoboNightCase.ZoneOf(Time.unscaledTime-_cut<2?1:Time.unscaledTime-_cut<4?0:2);
            bool bureau=_page==NightPage.Bureau;
            bool studioVisible=!bureau && !inspect && zone==0;
            bool corridorVisible=!bureau && !inspect && zone==1;
            if(_nightScenery.activeSelf!=studioVisible)_nightScenery.SetActive(studioVisible);
            if(_nightCorridor.activeSelf!=corridorVisible)_nightCorridor.SetActive(corridorVisible);
            float elapsed=Time.unscaledTime-_cut;
            float t=_motionReduced?0:Time.unscaledTime;
            float blend=_motionReduced?1:1-Mathf.Exp(-Time.unscaledDeltaTime*10);
            TickBureau(blend);
            if(!bureau && _nightLight!=null)_nightLight.color=new Color(1,.68f,.38f);
            var origin=_fieldRoot.transform.position;
            int focus=inspect?_item:replay?elapsed<2?1:elapsed<4?0:2:-1;
            var center=new Vector3(NightZoneX(zone)+(home && WideNight?.35f:0),0,.2f);
            if(replay)center=_rest[focus];
            if(inspect)center=new Vector3(NightZoneX(zone),1.04f,0);
            var tilt=home?49:inspect?64:65;
            float aspect=_office.aspect;
            float distance=inspect?Mathf.Max(5.5f,3.35f/aspect):
                home?Mathf.Max(8.2f,4.8f/aspect):replay?5.5f:Mathf.Max(7.8f,4.65f/aspect);
            // Enclose the rotating model in a sphere with a 10% horizontal margin.
            if(inspect)
            {
                float halfAngle=Mathf.Atan(Mathf.Tan(22*Mathf.Deg2Rad)*Mathf.Min(.58f,aspect*.9f));
                distance=Mathf.Max(distance,.25f+_propRadius[_item]/Mathf.Sin(halfAngle));
            }
            else if(!replay && aspect<1)
            {
                float radius=Mathf.Max(_propRadius[zone*2],_propRadius[zone*2+1]);
                distance=Mathf.Max(distance,1.3f+(1.15f+radius)/(.36f*aspect));
            }
            if(inspect)distance*=_inspectZoom;
            float drift=Mathf.Sin(t*.31f);
            float sweep=home && !_motionReduced?1-Mathf.SmoothStep(0,1,(t-_titleStart)/9f):0;
            float dolly=home?sweep*1.55f:0;
            distance+=dolly;
            float yaw=home?-19+drift*4+32*sweep:drift*1.6f;
            var rot=Quaternion.Euler(tilt+drift*.7f-14*sweep,yaw,0);
            if(home)center+=new Vector3(-.6f*sweep,.25f*sweep,1.05f*sweep);
            var eye=origin+center-rot*Vector3.forward*distance;
            if(_motionReduced || home || elapsed<.15f || Vector3.Distance(_office.transform.position,eye)>25) _office.transform.SetPositionAndRotation(eye,rot);
            else _office.transform.SetPositionAndRotation(Vector3.Lerp(_office.transform.position,eye,blend),Quaternion.Slerp(_office.transform.rotation,rot,blend));
            var lens=Matrix4x4.Perspective(44-4*sweep,aspect,.12f,Mathf.Max(18,distance+10));
            lens.m02=bureau?0:home && WideNight?-.32f:!field && !home && !inspect && !replay && WideNight?.32f:0;
            lens.m12=bureau?-.29f:home?(WideNight?0:-.49f):field?-.11f:inspect||replay?-.20f:WideNight?0:-.40f;
            _office.projectionMatrix=lens;
            if(_nightLight!=null)
            {
                _nightLight.transform.localPosition=new Vector3(NightZoneX(zone)-1.6f+drift*.5f,3,-1);
                if(home)_nightLight.transform.localPosition+=new Vector3(3*sweep,0,1.5f*sweep);
                _nightLight.intensity=_page==NightPage.Radio && !_motionReduced?3.5f+Mathf.Sin(t*4):3.5f;
            }
            for(int i=0;i<4;i++)
            {
                Transform tr=_nightProps[i];
                bool close=inspect && i==_item;
                bool visible=bureau?false:inspect?close:LoboNightCase.ZoneOf(i)==zone;
                if(tr.gameObject.activeSelf!=visible)tr.gameObject.SetActive(visible);
                if(!visible)continue;
                tr.localScale=Vector3.Lerp(tr.localScale,Vector3.one*(field && _hoverProp==i && !_motionReduced?1.05f:1f),blend);
                var target=close?new Vector3(NightZoneX(zone),1.04f,.25f):_rest[i];
                var rotation=Quaternion.Euler(0,NightAngles[i],0);
                // For close-ups turn about the screen vertical, exposing the underside.
                if(close)rotation=rot*Quaternion.Euler(_pitch,_spin,0)*Quaternion.Euler(-90,0,0);
                tr.localPosition=Vector3.Lerp(tr.localPosition,target,blend);
                tr.localRotation=Quaternion.Slerp(tr.localRotation,rotation,blend);
                if(field && _nightTags[i]!=null)
                {
                    Vector3 pixel=_office.WorldToViewportPoint(tr.position);
                    _nightTags[i].style.left=Mathf.Round(Mathf.Clamp(pixel.x*NW-65,3,NW-133));
                    _nightTags[i].style.top=Mathf.Round(Mathf.Clamp((1-pixel.y)*NH-39,49,Mathf.Max(49,NH-225)));
                }
            }
            UpdateNightPhysicalTools(inspect,zone);
            if(inspect && _item==LoboNightCase.Clock && _angleHint!=null)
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
            PublishNightFrame();
        }

        private void UpdateNightPhysicalTools(bool inspect,int zone)
        {
            bool documents=inspect && _item==LoboNightCase.Kit && _night.kitOpened && !_night.Has(_item);
            bool lights=inspect && _item==LoboNightCase.Torch && !_night.Has(_item);
            int selected=lights && _night.IsPrepared(LoboNightCase.Torch)?_night.ScanTarget:_nightToolChoice;
            for(int i=0;i<3;i++)
            {
                var pos=new Vector3(NightZoneX(zone)+(i-1)*1.03f,1.02f,-.77f);
                _nightDocuments[i].transform.localPosition=pos;
                _nightLockPoints[i].transform.localPosition=pos;
                if(_nightDocuments[i].activeSelf!=documents)_nightDocuments[i].SetActive(documents);
                if(_nightLockPoints[i].activeSelf!=lights)_nightLockPoints[i].SetActive(lights);
                bool illuminated=lights && selected==i;
                _nightPointMaterials[i].color=illuminated?(_night.IsPrepared(LoboNightCase.Torch)?new Color(.51f,.86f,.72f):new Color(.52f,.61f,.67f)):new Color(.16f,.22f,.25f);
                _nightPointMaterials[i].SetColor("_EmissionColor",illuminated&&_night.IsPrepared(LoboNightCase.Torch)?new Color(.12f,.38f,.24f):Color.black);
                if((lights||documents)&&_nightToolTags[i]!=null)
                {
                    var marker=lights?_nightLockPoints[i]:_nightDocuments[i];
                    Vector3 pixel=_office.WorldToViewportPoint(marker.transform.position);
                    _nightToolTags[i].style.left=Mathf.Round(Mathf.Clamp(pixel.x*NW-52,2,NW-106));
                    _nightToolTags[i].style.top=Mathf.Round(Mathf.Clamp((1-pixel.y)*NH-22,60,Mathf.Max(60,NH-240)));
                }
            }
            if(_nightScanLight!=null)
            {
                _nightScanLight.enabled=lights && selected>=0 && selected<3;
                if(_nightScanLight.enabled){_nightScanLight.transform.position=_nightProps[_item].position+Vector3.up*1.7f;_nightScanLight.transform.LookAt(_nightLockPoints[selected].transform.position);}
            }
        }

        private Vector3 NightPhotoSubject()
        {
            if(_item==LoboNightCase.Torch && _night.IsPrepared(_item))return _nightLockPoints[_night.ScanTarget].transform.position;
            if(_item==LoboNightCase.Kit && _night.IsPrepared(_item))return _nightDocuments[2].transform.position;
            return _nightProps[_item].position;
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
