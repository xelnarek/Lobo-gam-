using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private VisualElement _adventureAtlas,_atlasDiagram,_atlasContent;
        private ScrollView _atlasPlaces;
        private Label _atlasSelection,_waypointHint;
        private Button _adventureMapControl,_atlasObjectiveButton,_atlasCloseButton,_atlasClearButton;
        #if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebAdventureMap(int open,float mx,float my,float ox,float oy,float cx,float cy,float rx,float ry,string selection);
        #endif
        private void PublishAdventureMap()
        {
            #if UNITY_WEBGL && !UNITY_EDITOR
            var map=ControlTarget(_adventureMapControl);var objective=ControlTarget(_atlasObjectiveButton);
            var close=ControlTarget(_atlasCloseButton);var clear=ControlTarget(_atlasClearButton);
            string chosen=LoboAdventureMapRules.Find(_adventureProgress,CurrentAtlasDestination(),out var place)?place.Id:"";
            LoboWebAdventureMap(_adventureAtlas!=null?1:0,map.x,map.y,objective.x,objective.y,close.x,close.y,clear.x,clear.y,chosen);
            #endif
        }
        private bool TrackingObjective => _adventureProgress?.atlasGuide==LoboAdventureMapRules.TrackObjective;
        private void SelectGuide(string id)
        {
            _adventureProgress.atlasGuide=LoboAdventureMapRules.ValidGuide(_adventureProgress,id);
            _nextMapHint=0;
            RefreshAtlasSelection();
            UpdateAdventureHud();
            SaveAdventureProgress();
        }
        private float _nextMapHint;
        private static readonly Color AtlasGround=new Color(.14f,.29f,.42f),AtlasPark=new Color(.075f,.33f,.34f),
            AtlasRoad=new Color(.38f,.76f,.82f),AtlasBuilding=new Color(.42f,.60f,.76f);
        private RenderTexture _atlasTile;
        private Vector2 _atlasSize;
        private void ReleaseAtlasTile()
        {
            if(_atlasTile==null)return;
            _atlasTile.Release();Destroy(_atlasTile);_atlasTile=null;
        }

        private void ResetAdventureMap()
        {
            _adventureAtlas?.RemoveFromHierarchy();_adventureAtlas=_atlasDiagram=_atlasContent=null;_atlasPlaces=null;
            _atlasSelection=_waypointHint=null;_atlasObjectiveButton=_atlasCloseButton=_atlasClearButton=null;_nextMapHint=0;
        }
        private string CurrentAtlasDestination()
        {
            if(TrackingObjective)return LoboAdventureMapRules.ObjectiveDistrict(_adventureProgress,AtRanch(),_inParish,_inBasement);
            var id=_adventureProgress?.atlasGuide;
            return LoboAdventureMapRules.IsCase(id)?LoboAdventureMapRules.CaseStep(_adventureProgress,id).District:id;
        }

        private void OpenAdventureMap()
        {
            if(!_adventureActive||_adventureEnding||_shot!=Interlude.None||_adventureRadioOpen||_adventureRoot==null)return;
            CancelAmbientConversation();NightVoice();ResetAdventureTouch();_joannaMovementVelocity=Vector3.zero;UnityEngine.Cursor.visible=true;
            _adventureRadioOpen=true;
            var overlay=_adventureAtlas=new VisualElement();_adventureModal=overlay;
            overlay.style.position=Position.Absolute;overlay.style.left=overlay.style.right=overlay.style.top=overlay.style.bottom=0;
            overlay.style.backgroundColor=new Color(.006f,.018f,.035f,1f);overlay.style.alignItems=Align.Center;overlay.style.justifyContent=Justify.Center;
            _root.Add(overlay);HideBehindDrawer(overlay);
            // The atlas fully covers the scene. Suppress only the world draw;
            // panel, atlas camera, player progress and the original mask survive.
            var sceneCamera=_office;
            int mask=sceneCamera!=null?sceneCamera.cullingMask:0;
            if(sceneCamera!=null)sceneCamera.cullingMask=0;
            overlay.RegisterCallback<DetachFromPanelEvent>(evt=>{
                if(evt.target!=overlay)return;
                if(sceneCamera!=null)sceneCamera.cullingMask=mask;
                ReleaseAtlasTile();
            });
            var sheet=new VisualElement();sheet.style.width=Length.Percent(96);sheet.style.height=Length.Percent(96);sheet.style.maxWidth=920;sheet.style.maxHeight=800;
            sheet.style.backgroundColor=FieldNight;sheet.style.paddingLeft=sheet.style.paddingRight=10;sheet.style.paddingTop=sheet.style.paddingBottom=6;
            sheet.style.borderTopWidth=2;sheet.style.borderTopColor=FieldMint;sheet.style.borderTopLeftRadius=sheet.style.borderTopRightRadius=sheet.style.borderBottomLeftRadius=sheet.style.borderBottomRightRadius=8;overlay.Add(sheet);
            var header=new VisualElement();header.style.flexDirection=FlexDirection.Row;header.style.alignItems=Align.Center;header.style.flexShrink=0;sheet.Add(header);
            var brand=new VisualElement();brand.style.flexGrow=1;brand.style.minWidth=0;header.Add(brand);
            FieldIcon(header,"map",FieldMint,28);CoverLabel(brand,"MAPA  /  WROCŁAW",10,FieldMint,true);
            CoverLabel(brand,_adventureProgress.finaleStarted?"Urząd • plan sal":"Bulwar Ikara",20,FieldText,true);
            var close=_atlasCloseButton=CoverButton(header,"WZNÓW",CloseAdventureMap,true);close.style.flexShrink=0;close.style.minWidth=73;
            var legendRow=new VisualElement();legendRow.style.flexDirection=FlexDirection.Row;legendRow.style.flexWrap=Wrap.Wrap;legendRow.style.flexShrink=0;sheet.Add(legendRow);
            void Key(string name,Color dot){var tag=CoverLabel(legendRow,name,12,dot,true);tag.style.marginRight=14;tag.style.marginBottom=6;}
            Key("A  Asia",FieldBrass);Key("K  Kluska",FieldMint);Key("1–"+LoboAdventureMapRules.Places(_adventureProgress.finaleStarted).Length+(_adventureProgress.finaleStarted?"   Sale":"   Miejsca"),CoverMuted);
            _atlasContent=new VisualElement();_atlasContent.style.flexGrow=1;_atlasContent.style.minHeight=0;sheet.Add(_atlasContent);
            _atlasDiagram=new VisualElement();_atlasDiagram.style.backgroundColor=PanelInset;_atlasDiagram.style.overflow=Overflow.Hidden;
            _atlasDiagram.style.borderTopWidth=_atlasDiagram.style.borderBottomWidth=_atlasDiagram.style.borderLeftWidth=_atlasDiagram.style.borderRightWidth=1;
            _atlasDiagram.style.borderTopColor=_atlasDiagram.style.borderBottomColor=_atlasDiagram.style.borderLeftColor=_atlasDiagram.style.borderRightColor=CoverBorder;
            _atlasContent.Add(_atlasDiagram);
            _atlasPlaces=new ScrollView(ScrollViewMode.Vertical);_atlasPlaces.style.minHeight=0;_atlasPlaces.style.minWidth=0;_atlasPlaces.verticalScrollerVisibility=ScrollerVisibility.Hidden;_atlasContent.Add(_atlasPlaces);
            _atlasSelection=CoverLabel(sheet,"",13,FieldText,true);_atlasSelection.style.flexShrink=0;_atlasSelection.style.backgroundColor=PanelInset;_atlasSelection.style.paddingLeft=_atlasSelection.style.paddingRight=7;_atlasSelection.style.paddingTop=_atlasSelection.style.paddingBottom=5;_atlasSelection.style.borderLeftWidth=3;_atlasSelection.style.borderLeftColor=FieldMint;
            var buttons=new VisualElement();buttons.style.flexShrink=0;buttons.style.flexDirection=FlexDirection.Row;sheet.Add(buttons);
            _atlasObjectiveButton=CoverButton(buttons,"PROWADŹ DO CELU",()=>{
                SelectGuide(LoboAdventureMapRules.TrackObjective);
            });_atlasObjectiveButton.style.flexGrow=1;_atlasObjectiveButton.style.marginRight=4;_atlasObjectiveButton.style.fontSize=11;
            var clear=_atlasClearButton=CoverButton(buttons,"WYCZYŚĆ TRASĘ",()=>{SelectGuide("");});clear.style.flexGrow=1;clear.style.fontSize=11;
            _atlasDiagram.RegisterCallback<GeometryChangedEvent>(evt=>{
                if(Mathf.Abs(evt.oldRect.width-evt.newRect.width)>.5f||Mathf.Abs(evt.oldRect.height-evt.newRect.height)>.5f)DrawAdventureAtlas();
            });
            LayoutAdventureMap();RefreshAtlasSelection();
        }

        private void CloseAdventureMap()
        {
            if(_adventureAtlas==null)return;
            var overlay=_adventureAtlas;overlay.RemoveFromHierarchy();_adventureAtlas=_atlasDiagram=_atlasContent=null;
            _atlasPlaces=null;_atlasSelection=null;_atlasObjectiveButton=_atlasCloseButton=_atlasClearButton=null;
            if(_adventureModal==overlay){_adventureModal=null;_adventureRadioOpen=false;}
            ResetAdventureTouch();_joannaMovementVelocity=Vector3.zero;_nextMapHint=0;UpdateAdventureWaypoint();
        }
        private void LayoutAdventureMap()
        {
            if(_atlasDiagram==null||_atlasPlaces==null||_atlasContent==null)return;
            bool landscape=NW>NH*1.16f;
            _atlasContent.style.flexDirection=landscape?FlexDirection.Row:FlexDirection.Column;
            _atlasDiagram.style.minWidth=0;_atlasDiagram.style.minHeight=0;_atlasDiagram.style.flexBasis=0;
            _atlasDiagram.style.flexGrow=landscape?2:4;_atlasPlaces.style.flexBasis=0;_atlasPlaces.style.flexGrow=1;
            _atlasPlaces.contentContainer.style.flexDirection=landscape?FlexDirection.Column:FlexDirection.Row;
            _atlasPlaces.contentContainer.style.flexWrap=landscape?Wrap.NoWrap:Wrap.Wrap;
            foreach(var item in _atlasPlaces.Children()){
                item.style.width=Length.Percent(landscape?100:49);item.style.marginRight=Length.Percent(landscape?0:1);
                if(item is Button row&&row.userData is string[] labels)row.text=labels[landscape?1:0];
            }
            _atlasPlaces.style.marginLeft=landscape?7:0;_atlasPlaces.style.marginTop=landscape?0:4;
        }
        private void ChooseAtlasDestination(string id)
        {
            if(!LoboAdventureMapRules.Selectable(_adventureProgress,id))return;
            SelectGuide(id);
        }
        private void RefreshAtlasSelection()
        {
            if(_atlasPlaces==null||_atlasSelection==null)return;
            var p=_adventureProgress;string selected=CurrentAtlasDestination();
            bool has=LoboAdventureMapRules.Find(p,selected,out var destination);
            if(has){
                var local=_adventureRoot.transform.InverseTransformPoint(_adventurePlayer.transform.position);
                float distance=LoboAdventureMapRules.Distance(local.x,local.z,destination.X,destination.Z);
                var lead=LoboAdventureMapRules.CaseStep(p,p.atlasGuide);
                _atlasSelection.text=(TrackingObjective?"Cel: ":lead.Title!=null?lead.Title+" • ":"")+destination.Name+" • "+Mathf.RoundToInt(distance)+" m";
                var step=LoboAdventureMapRules.NextPassage(local.x,local.z,destination,p.finaleStarted);
                if(step.Via!="")_atlasSelection.text+="  /  Przez "+step.Via;
            }else _atlasSelection.text="Wybierz numer na mapie lub nazwę miejsca.";
            _atlasClearButton.SetEnabled(!string.IsNullOrEmpty(p.atlasGuide));
            SetCoverButtonFace(_atlasObjectiveButton,TrackingObjective&&has);
            _atlasObjectiveButton.SetEnabled(LoboAdventureMapRules.Selectable(p,LoboAdventureMapRules.ObjectiveDistrict(p,AtRanch(),_inParish,_inBasement)));
            Vector2 offset=_atlasPlaces.scrollOffset;
            _atlasPlaces.Clear();int index=0;
            foreach(var place in LoboAdventureMapRules.Places(p.finaleStarted)){
                int number=++index;string id=place.Id;
                bool enabled=LoboAdventureMapRules.Selectable(p,id);
                bool wide=NW>NH*1.16f;
                string title=number.ToString("00")+"  "+place.Name;
                string detail=title+"\n"+(enabled?place.Details:"Przejście zamknięte");
                var b=CoverButton(_atlasPlaces,wide?detail:title,()=>ChooseAtlasDestination(id),has&&selected==id);
                b.userData=new[]{title,detail};
                b.style.width=Length.Percent(wide?100:49);b.style.marginRight=Length.Percent(wide?0:1);
                b.style.paddingLeft=b.style.paddingRight=6;b.style.flexShrink=0;
                b.style.unityTextAlign=TextAnchor.MiddleLeft;b.style.fontSize=12;b.style.minHeight=44;b.style.paddingTop=b.style.paddingBottom=4;
                b.SetEnabled(enabled);
            }
            _atlasPlaces.scrollOffset=offset;
            if(has)foreach(var row in _atlasPlaces.Children())if(row.ClassListContains("cover-active")){
                var list=_atlasPlaces;var target=row;
                list.schedule.Execute(()=>{if(target.parent==list.contentContainer)list.ScrollTo(target);});break;
            }
            DrawAdventureAtlas();
        }
        private void DrawAdventureAtlas()
        {
            if(_atlasDiagram==null||_adventureRoot==null)return;
            float w=_atlasDiagram.resolvedStyle.width,h=_atlasDiagram.resolvedStyle.height;
            if(float.IsNaN(w)||float.IsNaN(h)||w<45||h<45)return;
            _atlasDiagram.Clear();bool office=_adventureProgress.finaleStarted,rotate=w>h*1.35f&&!office;
            // The pins and the model use the same local-to-plan transform. Rotate only
            // when the longest dimension has room, including a margin for the pins.
            float angle=office?0:Mathf.Clamp(((rotate?h/w:w/h)-.44f)*.85f,0,.39f);
            float cos=Mathf.Cos(angle),sin=Mathf.Sin(angle);
            float roofRoom=Mathf.Min(28,h*.10f);
            float planHeight=h-roofRoom;
            Vector2 Point(float x,float z){
                var p=LoboAdventureMapRules.Project(x,z,w,planHeight,office,rotate);
                float dx=p.X-w*.5f,dy=p.Y-planHeight*.5f;
                return new Vector2(w*.5f+dx*cos-dy*sin,roofRoom+planHeight*.5f+dy*cos+dx*sin);
            }
            float scale=LoboAdventureMapRules.Project(0,0,w,planHeight,office,rotate).Scale;
            if(_atlasTile==null||(_atlasSize-new Vector2(w,h)).sqrMagnitude>.25f){
                ReleaseAtlasTile();_atlasSize=new Vector2(w,h);
                var model=new EstateRelief(w,h);
                void Rect(float x,float z,float width,float depth,Color color){
                    float dx=width*.5f,dz=depth*.5f;
                    Vector2 a=Point(x-dx,z+dz),b=Point(x+dx,z+dz),c=Point(x+dx,z-dz),d=Point(x-dx,z-dz);
                    if(rotate)model.Block(d,a,b,c,color);
                    else model.Block(a,b,c,d,color);
                }
                if(office){
                    Rect(0,36.5f,14,18.5f,AtlasGround);Rect(0,36.5f,2.4f,18,AtlasRoad);
                    Rect(-4.05f,39,5.7f,.45f,AtlasBuilding);Rect(4.05f,39,5.7f,.45f,AtlasBuilding);
                    if(!_adventureProgress.finaleGateOpened)Rect(0,39,2.4f,.55f,CoverBrick);
                    Rect(-3.65f,33.8f,3,1.2f,AtlasBuilding);
                }else{
                    Rect(0,-14,34,13,AtlasGround);Rect(0,0,19,18,AtlasBuilding);Rect(0,-31,23,22,AtlasGround);
                    Rect(0,-54,38,34,AtlasGround);Rect(0,-91.5f,38,42.5f,AtlasPark);Rect(34,-92,30,24,AtlasPark);
                    Rect(0,-139.25f,38,53.5f,AtlasPark);
                    Rect(27.9f,-159,17.8f,11.4f,AtlasBuilding);Rect(19.2f,-159,2.4f,3.2f,AtlasRoad);
                    Rect(0,-28,3.2f,22,AtlasRoad);Rect(0,-54,4,34,AtlasRoad);Rect(0,-91.5f,6.6f,42,AtlasRoad);Rect(0,-92,35,3.8f,AtlasRoad);
                    Rect(32,-92,29,3.7f,AtlasRoad);Rect(0,-139.25f,4,53,AtlasRoad);
                    foreach(float z in new[]{-116f,-130f,-146f})Rect(0,z,28,3,AtlasRoad);
                    Rect(-5.4f,-37.4f,7.2f,.6f,AtlasBuilding);Rect(5.4f,-37.4f,7.2f,.6f,AtlasBuilding);
                    Rect(-7.5f,-112.35f,23,.9f,AtlasBuilding);Rect(13.5f,-112.35f,11,.9f,AtlasBuilding);Rect(6,-112.35f,4,6,AtlasRoad);
                    if(!LoboAdventureMapRules.Selectable(_adventureProgress,"station"))Rect(0,-19.8f,19,.9f,CoverBrick);
                    Rect(-9,-122,10,8,AtlasBuilding);Rect(8,-138,11,14,AtlasBuilding);Rect(-9,-156,12,16,AtlasBuilding);
                    Rect(5.75f,-23,4,4,AtlasBuilding);Rect(46.43f,-92,4.78f,5.4f,AtlasBuilding);
                    Rect(31.7f,-49.8f,8.6f,7.6f,AtlasGround);
                    Rect(23.2f,-49.8f,8.6f,2.8f,AtlasRoad);
                    // Major permanent geometry only; no quest items, passwords or hidden routes.
                    Rect(-17,-54,2,32,AtlasBuilding);Rect(19,-60.6f,2,18.8f,AtlasBuilding);Rect(19,-43.2f,2,10.4f,AtlasBuilding);
                }
                if(!office){
                    for(int i=0;i<11;i++){
                        float z=-76-i*3.1f;
                        Rect(-14+(i%3)*3,z,2.2f,2.2f,AtlasPark);
                        Rect(12+(i%2)*3,z,2.6f,2.6f,AtlasPark);
                    }
                    for(int i=0;i<4;i++){
                        Rect(-11,-43-i*7.7f,5,4,AtlasBuilding);
                        Rect(13,-43-i*7.7f,4,5,AtlasBuilding);
                    }
                }
                _atlasTile=model.Render();
            }
            if(_atlasTile!=null){
                var image=new Image{image=_atlasTile,scaleMode=ScaleMode.StretchToFill,pickingMode=PickingMode.Ignore};
                image.style.position=Position.Absolute;image.style.left=image.style.right=image.style.top=image.style.bottom=0;
                _atlasDiagram.Add(image);
            }
            var occupied=new List<Vector2>(16);
            Vector2 Pin(Vector2 origin,float size){
                float half=size*.5f+2;
                for(int attempt=0;attempt<=32;attempt++){
                    float a=attempt*Mathf.PI*.25f;
                    float radius=attempt==0?0:27+((attempt-1)/8)*17;
                    Vector2 candidate=origin+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                    candidate.x=Mathf.Clamp(candidate.x,half,w-half);candidate.y=Mathf.Clamp(candidate.y,half,h-half);
                    bool free=true;
                    foreach(var mark in occupied)if((candidate-mark).sqrMagnitude<25*25){free=false;break;}
                    if(!free&&attempt<32)continue;
                    occupied.Add(candidate);
                    Vector2 delta=candidate-origin;
                    if(delta.sqrMagnitude>4){
                        var line=new VisualElement{pickingMode=PickingMode.Ignore};
                        line.style.position=Position.Absolute;line.style.height=1.5f;line.style.width=delta.magnitude;
                        line.style.left=origin.x+(delta.x-delta.magnitude)*.5f;line.style.top=origin.y+delta.y*.5f;
                        line.style.rotate=new Rotate(new Angle(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg));
                        line.style.backgroundColor=FieldMint;_atlasDiagram.Insert(_atlasTile==null?0:1,line);
                    }
                    return candidate;
                }
                return origin;
            }
            void Dot(string label,Vector2 pt,Color fill,Color text,float size,System.Action cb=null){
                pt=Pin(pt,size);
                VisualElement node;
                if(cb!=null){var b=new Button(cb){text=label};b.style.paddingLeft=b.style.paddingRight=b.style.paddingTop=b.style.paddingBottom=0;node=b;}
                else node=new Label(label){pickingMode=PickingMode.Ignore};
                node.style.position=Position.Absolute;node.style.left=Mathf.Clamp(pt.x-size/2,1,w-size-1);node.style.top=Mathf.Clamp(pt.y-size/2,1,h-size-1);
                node.style.width=node.style.height=size;node.style.minWidth=node.style.minHeight=size;
                node.style.marginLeft=node.style.marginRight=node.style.marginTop=node.style.marginBottom=0;
                node.style.backgroundColor=fill;node.style.color=text;node.style.fontSize=Mathf.Min(12,size*.63f);node.style.unityFontStyleAndWeight=FontStyle.Bold;
                node.style.unityTextAlign=TextAnchor.MiddleCenter;node.style.borderTopLeftRadius=node.style.borderTopRightRadius=node.style.borderBottomLeftRadius=node.style.borderBottomRightRadius=size/2;
                node.style.borderTopWidth=node.style.borderBottomWidth=node.style.borderLeftWidth=node.style.borderRightWidth=1;
                node.style.borderTopColor=node.style.borderBottomColor=node.style.borderLeftColor=node.style.borderRightColor=cb!=null?FieldMint:CoverBorder;
                _atlasDiagram.Add(node);
            }
            int index=0;string selected=CurrentAtlasDestination();
            foreach(var place in LoboAdventureMapRules.Places(office)){
                string id=place.Id;bool enabled=LoboAdventureMapRules.Selectable(_adventureProgress,id);
                Dot((++index).ToString(),Point(place.X,place.Z),id==selected&&enabled?FieldMint:enabled?FieldCard:FieldNight,id==selected&&enabled?FieldNight:enabled?FieldText:CoverMuted,24,enabled?(System.Action)(()=>ChooseAtlasDestination(id)):null);
            }
            var asia=_adventureRoot.transform.InverseTransformPoint(_adventurePlayer.transform.position);
            Vector2 aPos=Point(asia.x,asia.z);
            if(_adventureKluska!=null){
                var dog=_adventureRoot.transform.InverseTransformPoint(_adventureKluska.transform.position);
                var dogPos=Point(dog.x,dog.z);
                Dot("K",dogPos,FieldMint,FieldNight,21);
            }
            Dot("A",aPos,FieldBrass,FieldNight,23);
            var ruler=new VisualElement{pickingMode=PickingMode.Ignore};ruler.style.position=Position.Absolute;ruler.style.left=7;ruler.style.bottom=5;
            ruler.style.width=(office?5:20)*scale;ruler.style.height=4;ruler.style.backgroundColor=FieldText;_atlasDiagram.Add(ruler);
            var meter=new Label(office?"5 m":"20 m"){pickingMode=PickingMode.Ignore};meter.style.position=Position.Absolute;meter.style.left=6;meter.style.bottom=9;meter.style.fontSize=10;meter.style.color=FieldText;_atlasDiagram.Add(meter);
        }
        // A single, unlit miniature photographed once per map size. No second
        // live camera, per-building GameObjects or extra WebGL asset downloads.
        private sealed class EstateRelief
        {
            private readonly float width,height;
            private readonly List<Vector3> vertices=new List<Vector3>(2048);
            private readonly List<Color32> colors=new List<Color32>(2048);
            private readonly List<int> indices=new List<int>(3072);
            private const float Pitch=56;
            private readonly float stretch=1f/Mathf.Sin(Pitch*Mathf.Deg2Rad);
            public EstateRelief(float w,float h)
            {
                width=w;height=h;
                var grid=new Color(.075f,.15f,.23f);
                for(float x=w*.5f%22;x<w;x+=22)
                    Face(V(x,0),V(x+.6f,0),V(x+.6f,h),V(x,h),grid);
                for(float y=h*.5f%22;y<h;y+=22)
                    Face(V(0,y),V(w,y),V(w,y+.6f),V(0,y+.6f),grid);
            }
            private Vector3 V(float x,float y)=>new Vector3(x-width*.5f,0,(height*.5f-y)*stretch);
            private void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint)
            {
                int n=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                tint.a=1;
                for(int i=0;i<4;i++)colors.Add(tint);
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);
                indices.Add(n);indices.Add(n+2);indices.Add(n+3);
            }
            public void Block(Vector2 p,Vector2 q,Vector2 r,Vector2 s,Color tint)
            {
                Vector3 a=V(p.x,p.y),b=V(q.x,q.y),c=V(r.x,r.y),d=V(s.x,s.y);
                bool building=tint==AtlasBuilding;
                float width=(p-q).magnitude,depth=(q-r).magnitude;
                bool tree=tint==AtlasPark&&Mathf.Max(width,depth)<13;
                float rise=building?Mathf.Clamp(Mathf.Min(width,depth)*.9f,5,24):tree?9:tint==AtlasRoad?1:4;
                Vector3 up=Vector3.up*rise;
                if(tree){
                    Vector3 top=(a+c)*.5f+up;
                    Face(a,b,top,top,FieldMint*.8f);Face(b,c,top,top,AtlasPark*1.6f);
                    Face(c,d,top,top,AtlasPark*1.3f);Face(d,a,top,top,AtlasPark*.8f);
                    return;
                }
                Face(d,a,a+up,d+up,tint*.42f);Face(d,c,c+up,d+up,tint*.64f);
                if(building){
                    Vector3 along=(c-d).normalized;
                    for(float x=2;x<width-2;x+=4)for(float y=2;y<rise-1;y+=5){
                        Vector3 corner=d+along*x+Vector3.up*y;
                        Vector3 right=along*1.9f,above=Vector3.up*1.8f;
                        Face(corner,corner+right,corner+right+above,corner+above,(x+y)%3<1?FieldBrass:FieldNight);
                    }
                }
                Face(a+up,b+up,c+up,d+up,tint);
                if(building&&rise>8){
                    Vector3 center=(a+c)*.5f;
                    Face(Vector3.Lerp(a,center,.18f)+up,Vector3.Lerp(b,center,.18f)+up,
                         Vector3.Lerp(c,center,.18f)+up,Vector3.Lerp(d,center,.18f)+up,tint*.74f);
                }
            }
            public RenderTexture Render()
            {
                var shader=Resources.Load<Shader>("Art/Interface/WorldTextDepth")??Shader.Find("Sprites/Default");
                if(shader==null)return null;
                var stage=new GameObject("LOBO / makieta osiedla");
                var mesh=new Mesh{name="Bulwar Ikara"};
                var mat=new Material(shader){mainTexture=Texture2D.whiteTexture};
                var camNode=new GameObject("Obiektyw atlasu");
                var cam=camNode.AddComponent<Camera>();cam.enabled=false;
                var previous=RenderTexture.active;
                float density=Mathf.Min(2f,1024f/Mathf.Max(width,height));
                var tile=new RenderTexture(Mathf.CeilToInt(width*density),Mathf.CeilToInt(height*density),16,RenderTextureFormat.ARGB32){name="LOBO / atlas",filterMode=FilterMode.Bilinear};
                try{
                    stage.transform.position=new Vector3(0,-5000,-5000);
                    mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
                    stage.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=stage.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
                    cam.orthographic=true;cam.orthographicSize=height*.5f;cam.aspect=width/height;
                    cam.transform.rotation=Quaternion.Euler(Pitch,0,0);
                    cam.transform.position=stage.transform.position-cam.transform.forward*1500f;
                    cam.nearClipPlane=1;cam.farClipPlane=3000;cam.clearFlags=CameraClearFlags.SolidColor;
                    cam.backgroundColor=new Color(.024f,.062f,.113f);
                    cam.allowMSAA=false;cam.allowHDR=false;cam.useOcclusionCulling=false;
                    cam.targetTexture=tile;cam.Render();
                    return tile;
                }catch(System.Exception ex){
                    Debug.LogWarning("LOBO / atlas: "+ex.Message);
                    tile.Release();UnityEngine.Object.Destroy(tile);return null;
                }finally{
                    cam.targetTexture=null;RenderTexture.active=previous;
                    UnityEngine.Object.Destroy(stage);UnityEngine.Object.Destroy(mesh);
                    UnityEngine.Object.Destroy(mat);UnityEngine.Object.Destroy(camNode);
                }
            }
        }

        private void UpdateAdventureWaypoint()
        {
            if(_waypointHint==null||_adventureRoot==null||_adventurePlayer==null||Time.unscaledTime<_nextMapHint)return;
            _nextMapHint=Time.unscaledTime+.15f;
            if(!LoboAdventureMapRules.Find(_adventureProgress,CurrentAtlasDestination(),out var destination)){
                if(LoboAdventureMapRules.IsCase(_adventureProgress.atlasGuide)){
                    _adventureProgress.atlasGuide="";
                    UpdateAdventureHud();
                }
                if(_waypointHint.style.display.value!=DisplayStyle.None)_waypointHint.style.display=DisplayStyle.None;
                return;
            }
            var local=_adventureRoot.transform.InverseTransformPoint(_adventurePlayer.transform.position);
            float d=LoboAdventureMapRules.Distance(local.x,local.z,destination.X,destination.Z);
            var step=LoboAdventureMapRules.NextPassage(local.x,local.z,destination,_adventureProgress.finaleStarted);
            string bearing=LoboAdventureMapRules.Bearing(local.x,local.z,step.X,step.Z,_adventureYaw,step.Via==""?4:.65f);
            // Close to a gate, continue indicating its direction rather than
            // falsely declaring arrival in a still-distant district.
            if(bearing=="na miejscu"&&step.Via!="")bearing="przejdź przez";
            var lead=LoboAdventureMapRules.CaseStep(_adventureProgress,_adventureProgress.atlasGuide);
            bool nearby=step.Via==""&&d<4;
            string direction=nearby?"na miejscu":Mathf.RoundToInt(d)+" m · "+bearing+(step.Via==""?"":" / "+step.Via);
            if(lead.Title!=null&&_adventureObjective!=null&&_adventureObjective.text!=lead.Hint)
                _adventureObjective.text=lead.Hint;
            _waypointHint.text=(lead.Title==null?"MAPA  •  ":"")+destination.Name+"  |  "+direction;
            _waypointHint.style.display=DisplayStyle.Flex;
        }
    }
}
