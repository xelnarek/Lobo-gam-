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
        private static readonly Color AtlasGround=new Color(.78f,.79f,.67f), AtlasPark=new Color(.55f,.68f,.50f),
            AtlasRoad=new Color(.99f,.96f,.86f),AtlasBuilding=new Color(.42f,.48f,.41f);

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
            overlay.style.backgroundColor=new Color(.055f,.095f,.075f,.87f);overlay.style.alignItems=Align.Center;overlay.style.justifyContent=Justify.Center;
            _root.Add(overlay);
            var sheet=new VisualElement();sheet.style.width=Length.Percent(96);sheet.style.height=Length.Percent(96);sheet.style.maxWidth=920;sheet.style.maxHeight=800;
            sheet.style.backgroundColor=CoverPaper;sheet.style.paddingLeft=sheet.style.paddingRight=10;sheet.style.paddingTop=sheet.style.paddingBottom=6;
            sheet.style.borderTopWidth=4;sheet.style.borderTopColor=CoverBrick;sheet.style.borderTopLeftRadius=sheet.style.borderTopRightRadius=sheet.style.borderBottomLeftRadius=sheet.style.borderBottomRightRadius=8;overlay.Add(sheet);
            var header=new VisualElement();header.style.flexDirection=FlexDirection.Row;header.style.alignItems=Align.Center;header.style.flexShrink=0;sheet.Add(header);
            var brand=new VisualElement();brand.style.flexGrow=1;brand.style.minWidth=0;header.Add(brand);
            CoverLabel(brand,"LOBO / ATLAS TERENU",10,CoverBrick,true);
            CoverLabel(brand,_adventureProgress.finaleStarted?"Urząd • plan sal":"Bulwar Ikara i okolice",20,CoverInk,true);
            var close=_atlasCloseButton=CoverButton(header,"WZNÓW",CloseAdventureMap,true);close.style.flexShrink=0;close.style.minWidth=73;
            var legendRow=new VisualElement();legendRow.style.flexDirection=FlexDirection.Row;legendRow.style.flexWrap=Wrap.Wrap;legendRow.style.flexShrink=0;sheet.Add(legendRow);
            void Key(string name,Color dot){var tag=CoverLabel(legendRow,name,11,CoverInk,true);tag.style.backgroundColor=dot;tag.style.paddingLeft=tag.style.paddingRight=5;tag.style.marginRight=4;}
            Key("A · Asia",new Color(.98f,.76f,.40f));Key("K · Kluska",new Color(.64f,.83f,.83f));Key("1–"+LoboAdventureMapRules.Places(_adventureProgress.finaleStarted).Length+(_adventureProgress.finaleStarted?" · sale":" · miejsca"),new Color(.86f,.88f,.76f));
            _atlasContent=new VisualElement();_atlasContent.style.flexGrow=1;_atlasContent.style.minHeight=0;sheet.Add(_atlasContent);
            _atlasDiagram=new VisualElement();_atlasDiagram.style.backgroundColor=new Color(.88f,.86f,.75f);_atlasDiagram.style.overflow=Overflow.Hidden;
            _atlasDiagram.style.borderTopWidth=_atlasDiagram.style.borderBottomWidth=_atlasDiagram.style.borderLeftWidth=_atlasDiagram.style.borderRightWidth=1;
            _atlasDiagram.style.borderTopColor=_atlasDiagram.style.borderBottomColor=_atlasDiagram.style.borderLeftColor=_atlasDiagram.style.borderRightColor=CoverBorder;
            _atlasContent.Add(_atlasDiagram);
            _atlasPlaces=new ScrollView(ScrollViewMode.Vertical);_atlasPlaces.style.minHeight=0;_atlasPlaces.style.minWidth=0;_atlasPlaces.verticalScrollerVisibility=_adventureTouchMode?ScrollerVisibility.Hidden:ScrollerVisibility.Auto;_atlasContent.Add(_atlasPlaces);
            _atlasSelection=CoverLabel(sheet,"",12,CoverInk,true);_atlasSelection.style.flexShrink=0;_atlasSelection.style.backgroundColor=new Color(.89f,.88f,.75f);_atlasSelection.style.paddingLeft=_atlasSelection.style.paddingRight=7;_atlasSelection.style.paddingTop=_atlasSelection.style.paddingBottom=5;_atlasSelection.style.borderLeftWidth=3;_atlasSelection.style.borderLeftColor=CoverBrick;
            var buttons=new VisualElement();buttons.style.flexShrink=0;buttons.style.flexDirection=FlexDirection.Row;sheet.Add(buttons);
            _atlasObjectiveButton=CoverButton(buttons,"WSKAŻ OKOLICĘ CELU",()=>{
                SelectGuide(LoboAdventureMapRules.TrackObjective);
            });_atlasObjectiveButton.style.flexGrow=1;_atlasObjectiveButton.style.marginRight=4;_atlasObjectiveButton.style.fontSize=11;
            var clear=_atlasClearButton=CoverButton(buttons,"USUŃ WSKAZANIE",()=>{SelectGuide("");});clear.style.flexGrow=1;clear.style.fontSize=11;
            CoverLabel(sheet,"Wskazanie zapisuje się razem z grą."+(_adventureTouchMode?"":"    M / Esc · zamknij"),10,CoverMuted);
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
            _atlasDiagram.style.flexGrow=landscape?2:3;_atlasPlaces.style.flexBasis=0;_atlasPlaces.style.flexGrow=landscape?1:2;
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
            }else _atlasSelection.text="Dotknij miejsca, aby włączyć wskazanie kierunku.";
            SetCoverButtonFace(_atlasObjectiveButton,TrackingObjective&&has);
            _atlasObjectiveButton.SetEnabled(LoboAdventureMapRules.Selectable(p,LoboAdventureMapRules.ObjectiveDistrict(p,AtRanch(),_inParish,_inBasement)));
            Vector2 offset=_atlasPlaces.scrollOffset;
            _atlasPlaces.Clear();int index=0;
            foreach(var place in LoboAdventureMapRules.Places(p.finaleStarted)){
                int number=++index;string id=place.Id;
                bool enabled=LoboAdventureMapRules.Selectable(p,id);
                var b=CoverButton(_atlasPlaces,number.ToString("00")+"  "+place.Name+"\n"+(enabled?place.Details:"Przejście zamknięte"),()=>ChooseAtlasDestination(id),has&&selected==id);
                b.style.unityTextAlign=TextAnchor.MiddleLeft;b.style.fontSize=12;b.style.minHeight=40;b.style.paddingTop=b.style.paddingBottom=4;
                b.SetEnabled(enabled);
            }
            _atlasPlaces.scrollOffset=offset;
            DrawAdventureAtlas();
        }
        private void DrawAdventureAtlas()
        {
            if(_atlasDiagram==null||_adventureRoot==null)return;
            float w=_atlasDiagram.resolvedStyle.width,h=_atlasDiagram.resolvedStyle.height;
            if(float.IsNaN(w)||float.IsNaN(h)||w<45||h<45)return;
            _atlasDiagram.Clear();bool office=_adventureProgress.finaleStarted,rotate=w>h*1.35f&&!office;
            Vector2 Point(float x,float z){var result=LoboAdventureMapRules.Project(x,z,w,h,office,rotate);return new Vector2(result.X,result.Y);}
            float scale=LoboAdventureMapRules.Project(0,0,w,h,office,rotate).Scale;
            void Rect(float x,float z,float width,float depth,Color color){
                Vector2 a=Point(x-width*.5f,z-depth*.5f),b=Point(x+width*.5f,z+depth*.5f);
                var ve=new VisualElement{pickingMode=PickingMode.Ignore};ve.style.position=Position.Absolute;
                ve.style.left=Mathf.Min(a.x,b.x);ve.style.top=Mathf.Min(a.y,b.y);ve.style.width=Mathf.Max(1,Mathf.Abs(b.x-a.x));ve.style.height=Mathf.Max(1,Mathf.Abs(b.y-a.y));
                ve.style.backgroundColor=color;_atlasDiagram.Add(ve);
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
            void Dot(string label,Vector2 pt,Color fill,Color text,float size,System.Action cb=null){
                VisualElement node;
                if(cb!=null){var b=new Button(cb){text=label};b.style.paddingLeft=b.style.paddingRight=b.style.paddingTop=b.style.paddingBottom=0;node=b;}
                else node=new Label(label){pickingMode=PickingMode.Ignore};
                node.style.position=Position.Absolute;node.style.left=Mathf.Clamp(pt.x-size/2,1,w-size-1);node.style.top=Mathf.Clamp(pt.y-size/2,1,h-size-1);
                node.style.width=node.style.height=size;node.style.minWidth=node.style.minHeight=size;
                node.style.marginLeft=node.style.marginRight=node.style.marginTop=node.style.marginBottom=0;
                node.style.backgroundColor=fill;node.style.color=text;node.style.fontSize=Mathf.Min(12,size*.63f);node.style.unityFontStyleAndWeight=FontStyle.Bold;
                node.style.unityTextAlign=TextAnchor.MiddleCenter;node.style.borderTopLeftRadius=node.style.borderTopRightRadius=node.style.borderBottomLeftRadius=node.style.borderBottomRightRadius=size/2;
                node.style.borderTopWidth=node.style.borderBottomWidth=node.style.borderLeftWidth=node.style.borderRightWidth=1;
                node.style.borderTopColor=node.style.borderBottomColor=node.style.borderLeftColor=node.style.borderRightColor=CoverPaper;
                _atlasDiagram.Add(node);
            }
            int index=0;string selected=CurrentAtlasDestination();
            foreach(var place in LoboAdventureMapRules.Places(office)){
                string id=place.Id;bool enabled=LoboAdventureMapRules.Selectable(_adventureProgress,id);
                Dot((++index).ToString(),Point(place.X,place.Z),id==selected&&enabled?CoverBrick:enabled?CoverInk:CoverMuted,Color.white,18,enabled?(System.Action)(()=>ChooseAtlasDestination(id)):null);
            }
            var asia=_adventureRoot.transform.InverseTransformPoint(_adventurePlayer.transform.position);
            Vector2 aPos=Point(asia.x,asia.z);
            if(_adventureKluska!=null){
                var dog=_adventureRoot.transform.InverseTransformPoint(_adventureKluska.transform.position);
                var dogPos=Point(dog.x,dog.z);
                // Offset only the label for two adjacent actors; the location is
                // still projected from actual root-local coordinates.
                if(Vector2.Distance(aPos,dogPos)<16)dogPos+=new Vector2(12,9);
                Dot("K",dogPos,new Color(.12f,.40f,.48f),Color.white,16);
            }
            Dot("A",aPos,new Color(.86f,.43f,.16f),CoverInk,19);
            var ruler=new VisualElement{pickingMode=PickingMode.Ignore};ruler.style.position=Position.Absolute;ruler.style.left=7;ruler.style.bottom=5;
            ruler.style.width=(office?5:20)*scale;ruler.style.height=4;ruler.style.backgroundColor=CoverInk;_atlasDiagram.Add(ruler);
            var meter=new Label(office?"5 m":"20 m"){pickingMode=PickingMode.Ignore};meter.style.position=Position.Absolute;meter.style.left=6;meter.style.bottom=9;meter.style.fontSize=10;meter.style.color=CoverInk;_atlasDiagram.Add(meter);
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
