using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private enum NightPage { Bureau, Home, Reset, Desk, Detail, Radio, Board, Witness, Timeline, Replay, Suspect, Reason, Confirm, End }
        private NightPage _page;
        private const string NightSave="lobo.night.v1";
        private static readonly string[] Props={"Nagranie","Apteczka","Latarka","Budzik"};
        private static readonly string[] People={"Iga Kret","Olek Wrona","Portier"};
        private static readonly string[] Reasons={"Kradzież leków","Ukrycie wyłudzeń","Zemsta za audycję"};
        private LoboNightCase _night;
        private string[] _nightFacts;
        private int _item,_first=-1,_person,_reason;
        private int _nightToolChoice=-1;
        private readonly Button[] _nightToolTags=new Button[3];
        private Button _nightStartControl,_nightSettingsControl,_nightHomeToggle,_nightDeskToggle;
        private bool _nightDeskCollapsed;
        private string _nightPublishedState="";
        private float _nightPublishedAt;
        private string _reply="";
        private static Color Ink => new Color(.028f,.055f,.092f,.95f);
        private static Color Gold => new Color(1,.72f,.33f);
        private static Color Ice => new Color(.52f,.84f,.92f);
        private bool ShortNight => NH<490;
        private float UnitNight => ShortNight?39:47;

        #if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboDeviceVoice(string line,float volume,float speed,int allowNetwork,int voiceSlot,float pitch);
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int LoboDeviceVoiceStatus(int allowNetwork);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebSceneReady(string state,float x,float y);
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void LoboWebSettingsTarget(float x,float y,float aspect);
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void LoboWebHomePanelState(int collapsed,float x,float y,int mascotVisible);
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void LoboWebDeskPanelState(int collapsed,float x,float y,float aspect);
        #endif

        private bool _nightPreparedPlayback;
        private void NightVoice(string line="",bool recordedOnly=false,string speaker=null)
        {
            // Cancel both engines first: never overlap a recorded clip and device TTS.
            _nightPreparedPlayback=false;
            _tts?.Stop();
            #if UNITY_WEBGL && !UNITY_EDITOR
            LoboDeviceVoice("",_narrationVolume,_settings.speechRate,_networkPolishVoice?1:0,0,1f);
            #endif
            if(!NarrationAllowed() || string.IsNullOrWhiteSpace(line))return;
            // Adventure uses prepared recordings only. Do not assign arbitrary system voices
            // or alter a character recording with the device-speech profile.
            bool adventure=_adventureActive||(_screen?.StartsWith("adventure",StringComparison.Ordinal)??false);
            recordedOnly|=adventure;
            var profile=LoboAdventureRules.DialogueVoice(adventure?null:speaker);
            float tempo=Mathf.Clamp(_settings.speechRate,.75f,1.35f);
            string resource=LoboNightCase.NarrationResource(line);
            if(string.IsNullOrEmpty(resource))resource=LoboAdventureRules.AdventureNarrationResource(line);
            if(_tts!=null && _tts.TryPlayPreparedClip(resource,line,_narrationVolume,tempo))
            { _nightPreparedPlayback=true;return; }
            #if UNITY_WEBGL && !UNITY_EDITOR
            LoboDeviceVoice(line,_narrationVolume,tempo,recordedOnly?2:_networkPolishVoice?1:0,profile.slot,profile.pitch);
            #endif
        }

        private void NightHome()
        {
            _tts?.Stop();
            _audio?.StopAll();
            _tour=false;
            _remotePanelOpen=false;
            _cloudArchiveOpen=false;
            _status="";
            if(!NightActive)
            {
                ReleaseFieldScene();
                _screen="night";
                BuildNightStage();
                _night=null;
                if(PlayerPrefs.HasKey(NightSave))
                {
                    try { _night=JsonUtility.FromJson<LoboNightCase>(PlayerPrefs.GetString(NightSave)); }
                    catch(ArgumentException) { _night=null; }
                    if(_night!=null && !_night.Valid)_night=null;
                }
            }
            if(!_titleShown && !_motionReduced && PlayerPrefs.GetInt("lobo.skipIntro",0)==0)_titleStart=Time.unscaledTime;
            _titleShown=true;
            NightGo(NightPage.Home);
        }

        private void NightExit(int section,bool resume=false)
        {
            NightVoice();
            ClearPrints();
            ReleaseFieldScene();
            ApplyGraphics();
            _screen="menu";
            _menuSection=0;
            if(resume) ResumeSavedCase();
            else SelectMenuSection(section);
        }

        private void ClearPrints()
        {
            for(int i=0;i<4;i++){ if(_nightPrints[i]!=null) Destroy(_nightPrints[i]); _nightPrints[i]=null; }
        }

        private const string Opening=LoboNightCase.OpeningNarration;
        private const string Alarm=LoboNightCase.AlarmNarration;
        private void NightStart()
        {
            ClearPrints();
            _night=new LoboNightCase{variant=UnityEngine.Random.Range(0,2)};
            _nightDeskCollapsed=false;
            NightGo(NightPage.Desk);
            _audio?.Knock(_fieldRoot.transform.position+new Vector3(-3,1,0));
            NightVoice(Opening);
        }

        private void NightGo(NightPage page,string line="")
        {
            _hoverProp=-1;
            _page=page;
            _reply=line;
            _cut=Time.unscaledTime;
            if(page!=NightPage.Board)_first=-1;
            if(_night!=null)
            {
                _nightFacts=_night.Facts;
                if(page!=NightPage.Home && page!=NightPage.Reset)
                {
                    PlayerPrefs.SetString(NightSave,JsonUtility.ToJson(_night));
                    PlayerPrefs.Save();
                }
            }
            if(page==NightPage.Radio){_audio?.Knock(_fieldRoot.transform.position+new Vector3(-3,1,0));line=Alarm;}
            NightVoice(line);
            DrawNight();
        }

        private VisualElement NightRow(VisualElement parent)
        {
            var r=new VisualElement();
            r.style.flexDirection=FlexDirection.Row;
            r.style.alignItems=Align.Center;
            r.style.flexShrink=0;
            parent.Add(r);
            return r;
        }

        private Label NightText(VisualElement parent,string line,float size,Color color,bool bold=false)
        {
            var l=new Label(line);
            l.style.whiteSpace=WhiteSpace.Normal;
            l.style.fontSize=size;
            l.style.color=color;
            l.style.flexShrink=0;
            l.style.marginTop=2;
            l.style.marginBottom=ShortNight?3:7;
            if(bold)l.style.unityFontStyleAndWeight=FontStyle.Bold;
            parent.Add(l);
            return l;
        }

        private Button NightButton(VisualElement parent,string title,Action press,bool primary=false)
        {
            var b=new Button(()=>{_audio?.UnlockOnUserGesture();_audio?.PlayPin();press();}){text=title};
            b.style.backgroundImage=StyleKeyword.None;
            b.style.height=UnitNight;
            b.style.flexGrow=1;
            b.style.flexShrink=1;
            b.style.minWidth=0;
            b.style.marginLeft=b.style.marginRight=2;
            b.style.marginTop=b.style.marginBottom=2;
            b.style.paddingLeft=b.style.paddingRight=6;
            b.style.fontSize=ShortNight?14:16;
            b.style.unityFontStyleAndWeight=FontStyle.Bold;
            b.style.whiteSpace=WhiteSpace.Normal;
            b.style.borderTopWidth=b.style.borderBottomWidth=b.style.borderRightWidth=0;
            b.style.borderLeftWidth=primary?0:2;
            b.style.borderLeftColor=new Color(.27f,.52f,.61f);
            b.style.borderTopLeftRadius=b.style.borderTopRightRadius=b.style.borderBottomLeftRadius=b.style.borderBottomRightRadius=3;
            b.style.color=primary?Ink:Color.white;
            b.style.backgroundColor=primary?Gold:new Color(.063f,.11f,.16f,.94f);
            b.RegisterCallback<PointerEnterEvent>(_=>b.style.backgroundColor=primary?new Color(1,.82f,.52f):new Color(.12f,.25f,.31f));
            b.RegisterCallback<PointerLeaveEvent>(_=>b.style.backgroundColor=primary?Gold:new Color(.063f,.11f,.16f,.94f));
            parent.Add(b);
            return b;
        }

        private VisualElement NightPanel(bool full=false)
        {
            var panel=new VisualElement();
            panel.style.position=Position.Absolute;
            panel.style.bottom=ShortNight?5:14;
            panel.style.left=WideNight&&!full?StyleKeyword.Auto:(StyleLength)10;
            panel.style.right=10;
            if(WideNight&&!full)panel.style.width=Mathf.Min(460,NW*.48f);
            panel.style.paddingLeft=panel.style.paddingRight=ShortNight?8:14;
            panel.style.paddingTop=panel.style.paddingBottom=ShortNight?6:12;
            panel.style.backgroundColor=Ink;
            panel.style.borderTopWidth=2;
            panel.style.borderTopColor=Ice;
            _root.Add(panel);
            CinematicReveal(panel,"night"+_page);
            return panel;
        }

        private void NightTitle()
        {
            var col=new VisualElement();
            col.style.position=Position.Absolute;
            col.style.left=WideNight?NW*.061f:18;
            col.style.width=WideNight?Mathf.Min(NW*.41f,440):NW-36;
            col.style.bottom=ShortNight?5:WideNight?NH*.075f:14;
            col.style.paddingLeft=col.style.paddingRight=14;
            col.style.paddingTop=col.style.paddingBottom=ShortNight?6:16;
            col.style.backgroundColor=new Color(.012f,.032f,.065f,.78f);
            col.style.borderTopWidth=1;
            col.style.borderTopColor=new Color(.42f,.76f,.85f,.48f);
            col.style.borderLeftWidth=2;
            col.style.borderLeftColor=Gold;
            _root.Add(col);
            if(_page==NightPage.Home)
            {
                var bar=NightRow(col);
                var brand=NightText(bar,_homeMenuCollapsed?"LOBO / NOCNY DYŻUR":"RADIO / 98,4 FM  +  02:19",12,Ice,true);
                brand.style.flexGrow=1;brand.style.flexShrink=1;brand.style.minWidth=0;
                _nightHomeToggle=NightButton(bar,_homeMenuCollapsed?"Rozwiń":"Zwiń",()=>{
                    _homeMenuCollapsed=!_homeMenuCollapsed;DrawNight();
                });
                _nightHomeToggle.style.flexGrow=0;_nightHomeToggle.style.minWidth=76;_nightHomeToggle.style.height=36;
                var production=NightButton(bar,"Gry",ShowProductionLauncher);
                production.style.flexGrow=0;production.style.minWidth=54;production.style.height=36;
                production.tooltip="Wróć do wyboru produkcji";
                if(_homeMenuCollapsed)return;
            }
            var titleRow=NightRow(col);
            if(!_motionReduced && _page==NightPage.Home && !ShortNight)
            {
                var signal=NightRow(col);
                signal.style.height=15;signal.style.justifyContent=Justify.SpaceBetween;
                var bands=new VisualElement[32];
                for(int i=0;i<bands.Length;i++)
                {
                    var mark=new VisualElement{pickingMode=PickingMode.Ignore};
                    mark.style.width=3;mark.style.height=12;
                    mark.style.backgroundColor=i==19?Gold:Ice;
                    mark.style.opacity=i==19?1:.54f;
                    bands[i]=mark;signal.Add(mark);
                }
                signal.schedule.Execute(()=>{
                    float t=Time.unscaledTime;
                    for(int i=0;i<bands.Length;i++)
                    {
                        float h=.13f+.84f*Mathf.Abs(Mathf.Cos(t*2+i*.45f)*Mathf.Sin(t*3+i*1.3f));
                        bands[i].style.scale=new Scale(new Vector3(1,i==19?1:h,1));
                    }
                }).Every(100);
            }
            float cardWidth=WideNight?Mathf.Min(NW*.41f,440):NW-36;
            float titleSize=ShortNight?40:Mathf.Min(84,NH*.092f);
            if(_showMascot&&_page==NightPage.Home)titleSize=Mathf.Min(titleSize,Mathf.Max(29,(cardWidth-112)/3.5f));
            var word=NightText(titleRow,"LOBO",titleSize,Color.white,true);
            word.style.letterSpacing=5;word.style.flexGrow=1;word.style.flexShrink=1;word.style.minWidth=0;
            DrawMascotBadge(titleRow,col);
            if(!ShortNight)NightText(col,"WYDZIAŁ SPRAW NIEWYJAŚNIONYCH",12,Gold,true);
            if(_page==NightPage.Reset)
            {
                NightText(col,"Zastąpić zapis tej sprawy? Pozostałe akta zostaną zachowane.",16,Color.white);
                NightButton(col,"Wróć",NightHome);
                NightButton(col,"Zacznij od nowa",NightStart,true);
                return;
            }
            bool saved=_night!=null;
            if(saved || !string.IsNullOrEmpty(_savedSummary))
                NightButton(col,saved?(_night.Closed?"Ostatni raport":"WZNÓW"):"Kontynuuj z archiwum",()=>{
                    if(!saved)NightExit(0,true);
                    else NightGo(_night.Closed?NightPage.End:_night.Pending?NightPage.Radio:NightPage.Desk);
                },saved&&!_night.Closed);
            _nightStartControl=NightButton(col,"GRAJ    /    Martwa Antena",()=>{
                if(saved && !_night.Closed)NightGo(NightPage.Reset);else NightStart();
            },!saved||_night.Closed);
            _nightStartControl.style.unityTextAlign=TextAnchor.MiddleLeft;
            _nightStartControl.style.paddingLeft=16;
            _nightStartControl.style.letterSpacing=1;
            var archive=NightRow(col);
            NightButton(archive,"Tryby gry",()=>NightExit(0));
            NightButton(archive,"Scenariusze",()=>NightExit(1));
            var team=NightRow(col);
            NightButton(team,"Kampania",()=>NightExit(2));
            NightButton(team,"Multiplayer",()=>NightExit(3));
            var options=NightRow(col);
            NightButton(options,"Profil",()=>NightExit(4));
            _nightSettingsControl=NightButton(options,"Ustawienia",()=>NightExit(5));
            CinematicReveal(col,"air");
        }

        private void DrawNight()
        {
            _root.Clear();
            _nightStartControl=null;_nightSettingsControl=null;_nightHomeToggle=null;_nightDeskToggle=null;_mascotBadge=null;_mascotCaption=null;_nightPublishedState="";
            #if UNITY_WEBGL && !UNITY_EDITOR
            LoboWebSceneReady("night-transition",-1,-1);
            #endif
            _body=null; _mast=_menuNav=_menuFooter=_gameNav=_tourBar=null;
            _tourButton=null;
            _grab=-1;
            for(int i=0;i<3;i++)_nightToolTags[i]=null;
            _angleHint=null;
            _cameraTrigger=null;
            _nightPerf=null;
            _root.style.paddingLeft=_root.style.paddingRight=_root.style.paddingTop=_root.style.paddingBottom=0;
            LayoutNight();
            if(_page==NightPage.Home || _page==NightPage.Reset){NightTitle();return;}
            bool detail=_page==NightPage.Detail;
            bool field=_page==NightPage.Desk;
            if(detail)
            {
                var drag=new VisualElement();
                drag.style.position=Position.Absolute;
                drag.style.left=drag.style.right=drag.style.top=drag.style.bottom=0;
                _root.Add(drag);NightDragSurface(drag);
            }
            var head=NightRow(_root);
            head.style.paddingLeft=head.style.paddingRight=8;
            head.style.backgroundColor=Ink;
            var back=NightButton(head,field||_page==NightPage.End?"Menu":"Studio",()=>{
                if(field||_page==NightPage.End)NightHome();else NightGo(NightPage.Desk);
            });
            back.style.flexGrow=0;
            back.SetEnabled(!_night.Pending);
            var title=NightText(head,detail?Props[_item].ToUpperInvariant():"MARTWA ANTENA",14,Gold,true);
            title.style.marginLeft=10;
            title.style.flexGrow=1;title.style.flexShrink=1;title.style.minWidth=0;
            _nightPerf=NightText(head,"",11,Ice);
            _nightPerf.style.marginRight=6;
            if(NW<440)_nightPerf.style.display=DisplayStyle.None;
            if(!ShortNight && NW>=640)NightText(head,_night.zone==0?"STUDIO B / 02:19":"KORYTARZ / 02:19",13,Ice,true);
            if(detail)NightButton(head,"Zoom",()=>_inspectZoom=_inspectZoom<1f?1f:.85f).style.flexGrow=0;
            if(field){
                _nightDeskToggle=NightButton(head,_nightDeskCollapsed?"Pokaż":"Zwiń",()=>{
                    _nightDeskCollapsed=!_nightDeskCollapsed;DrawNight();
                });
                _nightDeskToggle.tooltip="Zwiń lub pokaż panel śledztwa";
                _nightDeskToggle.style.flexGrow=0;_nightDeskToggle.style.flexShrink=0;
                _nightDeskToggle.style.minWidth=62;_nightDeskToggle.style.fontSize=12;
            }
            if(field)
            {
                for(int i=0;i<4;i++)
                {
                    int id=i;
                    _nightTags[i]=null;
                    if(!_night.InZone(id))continue;
                    var tag=NightButton(_root,"",()=>{_inspectZoom=1;_item=id;_spin=_pitch=0;_nightToolChoice=-1;NightGo(NightPage.Detail);});
                    tag.style.position=Position.Absolute;
                    tag.style.width=130;tag.style.height=108;
                    tag.style.backgroundColor=Color.clear;
                    tag.style.borderLeftWidth=0;
                    tag.style.justifyContent=Justify.FlexEnd;
                    var caption=NightText(tag,(_night.Has(i)?"+  ":"0"+(i+1)+"  ")+Props[i],13,_night.Has(i)?Ice:Color.white,true);
                    caption.style.backgroundColor=Ink;
                    caption.style.paddingLeft=caption.style.paddingRight=7;
                    caption.style.paddingTop=caption.style.paddingBottom=4;
                    caption.pickingMode=PickingMode.Ignore;
                    tag.RegisterCallback<PointerEnterEvent>(_=>tag.style.backgroundColor=Color.clear);
                    tag.RegisterCallback<PointerLeaveEvent>(_=>tag.style.backgroundColor=Color.clear);
                    tag.RegisterCallback<PointerEnterEvent>(_=>_hoverProp=id);
                    tag.RegisterCallback<PointerLeaveEvent>(_=>_hoverProp=-1);
                    _nightTags[i]=tag;
                }
                if(_nightDeskCollapsed)return;
                var desk=NightPanel(true);
                string cue=!_night.alarm?Opening:!_night.Ready?"Sprawdź, co łączy głos Poli, przelewy i zamek.":
                    !_night.asked?"Zadzwoń do portiera. Sprawdź jego wersję.":_night.links==0?"Zestaw dwa ślady na tablicy.":"Odtwórz kolejność zdarzeń i wskaż sprawcę.";
                NightText(desk,(_night.zone==0?"STUDIO B":"KORYTARZ / CHŁODNIA")+"  •  "+NightEvidenceCount()+"/4 dowodów",12,Ice,true);
                NightText(desk,_reply!=""?_reply:cue,ShortNight?13:15,Color.white);
                var locations=NightRow(desk);
                NightButton(locations,"Sejf",()=>{_dial=0;NightGo(NightPage.Bureau);});
                NightButton(locations,"Studio B",()=>MoveNight(0),_night.zone==0).SetEnabled(_night.zone!=0&&!_night.Pending);
                NightButton(locations,"Korytarz",()=>MoveNight(1),_night.zone==1).SetEnabled(_night.zone!=1&&!_night.Pending);
                var actions=NightRow(desk);
                NightButton(actions,"Telefon",()=>NightGo(NightPage.Witness));
                NightButton(actions,"Tablica",()=>NightGo(NightPage.Board));
                NightButton(actions,_night.playback?"Raport":_night.CanFileIncomplete?"Raport wstępny":"Oś czasu",()=>NightGo(_night.playback||_night.CanFileIncomplete?NightPage.Suspect:NightPage.Timeline),_night.Ready);
                return;
            }
            var panel=NightPanel(detail || _page==NightPage.Replay);
            void Say(string line)=>NightText(panel,line,ShortNight?14:16,Color.white);
            void Kicker(string line)=>NightText(panel,line,13,Ice,true);
            void Studio()=>NightGo(NightPage.Desk);
            switch(_page)
            {
                case NightPage.Bureau:
                    Kicker("DYŻURKA   /   "+(3-_night.wrongCodes)+" PRÓBY");
                    Say(_night.unlocked?"W sejfie jest kopia dziennika. Odzyskujesz jedną analizę, jeśli była zużyta.":
                        !_night.drawer?"Odszukaj kluczyk i kartę serwisową.":!_night.ultraviolet?"Kluczyk pasuje. Karta jest pusta w zwykłym świetle.":
                        "UV / Ustaw godzinę zaryglowania. Ostatnie trzy cyfry bez dwukropka.");
                    var tools=NightRow(panel);
                    NightButton(tools,_night.drawer?"Zamknij":"Szuflada",()=>{_night.drawer=!_night.drawer;NightGo(NightPage.Bureau);});
                    NightButton(tools,_night.ultraviolet?"Lampka":"UV",()=>{_night.ultraviolet=!_night.ultraviolet;NightGo(NightPage.Bureau);});
                    if(_night.drawer && _night.ultraviolet && !_night.unlocked && _night.wrongCodes<3)
                    {
                        var digits=NightRow(panel);
                        foreach(int place in new[]{100,10,1})
                        {
                            int digit=_dial/place%10;
                            NightButton(digits,digit.ToString(),()=>{_dial+=place*(digit==9?-9:1);DrawNight();});
                        }
                        NightButton(digits,"Otwórz",()=>{_night.OpenSafe(_dial);NightGo(NightPage.Bureau);},true);
                    }
                    break;
                case NightPage.Detail:
                    if(_night.Has(_item))
                    {
                        Say(_nightFacts[_item]);
                        var row=NightRow(panel);
                        NightButton(row,"Odsłuchaj",()=>NightVoice(_nightFacts[_item]));
                        NightButton(row,"Tablica",()=>{_first=_item;NightGo(NightPage.Board);},true);
                    }
                    else DrawNightTool(panel);
                    break;
                case NightPage.Radio:
                    Kicker("PILNE    /    CENTRALA");
                    Say(Alarm);
                    void Rescue(bool rescue)
                    {
                        if(!_night.Respond(rescue))return;
                        NightGo(NightPage.Detail,rescue?"Pola żyje. Serwer wyczyszczony. Potrzebujesz zeznania.":"Kopia bezpieczna. Polę znaleziono późno, w stanie ciężkim.");
                    }
                    NightButton(panel,"Chłodnia   /   Ratuj Polę",()=>Rescue(true),true);
                    NightButton(panel,"Serwer   /   Chroń dane",()=>Rescue(false));
                    break;
                case NightPage.Board:
                    Kicker("LABORATORIUM    /    POZOSTAŁE ANALIZY   "+_night.tests);
                    Say(_reply!=""?_reply:_first<0?"Zestaw pary zdjęć. Sprawdź tożsamość oraz przebieg zdarzeń.":"Wybierz drugi ślad. Powtórki są bezpłatne.");
                    if(_first>=0)
                    {
                        if(_nightPrints[_first]!=null && NH>620)
                        {
                            var photo=new Image{image=_nightPrints[_first],scaleMode=ScaleMode.ScaleToFit};
                            photo.style.height=88;panel.Add(photo);
                        }
                        Say(_nightFacts[_first]);
                    }
                    NightGrid(panel,i=>_night.Has(i),i=>{
                        if(_first<0){_first=i;NightGo(NightPage.Board);}
                        else {var line=_night.Compare(_first,i);_first=-1;NightGo(NightPage.Board,line);}
                    },_first);
                    NightButton(panel,"Wróć do studia",Studio);
                    break;
                case NightPage.Witness:
                    Kicker("PORTIER    /    "+(_night.statement?"ZEZNANIE":_night.LostWitness?"ROZŁĄCZONO":"NAPIĘCIE   "+_night.pressure+" / 2"));
                    Say(_reply!=""?_reply:_night.asked?_night.Interview(-1):"«Zakład Ostatnie Słowo. W czym możemy nieodwracalnie pomóc?»");
                    void Ask(int id)=>NightGo(NightPage.Witness,_night.Interview(id));
                    if(!_night.asked)NightButton(panel,"Kto wchodził po drugiej?",()=>Ask(-1),true);
                    else if(!_night.statement && !_night.LostWitness)
                    {
                        Kicker("OKAŻ DOWÓD");
                        NightGrid(panel,i=>_night.Has(i),Ask);
                        NightButton(panel,"Zagroź kontrolą",()=>Ask(-2));
                    }
                    NightButton(panel,"Odłóż słuchawkę",Studio);
                    break;
                case NightPage.Timeline:
                    Kicker("REKONSTRUKCJA    /    "+_night.errors+" POMYŁEK");
                    if(!_night.Ready){Say("Ustal, skąd pochodziły pieniądze, co słyszała Pola i kto użył zamka.");NightButton(panel,"Zbadaj studio",Studio);break;}
                    Say(_reply!=""?_reply:"Od najwcześniejszej do ostatniej czynności. Drugi błąd podważy raport.");
                    string sequence="";
                    foreach(char digit in _night.order.ToString())if(digit!='0')sequence+=Props[digit-'1']+"   /   ";
                    Kicker(sequence+"…");
                    NightGrid(panel,i=>i!=3 && !_night.order.ToString().Contains((i+1).ToString()),i=>{
                        int before=_night.errors;
                        _night.Place(i);
                        NightGo(_night.playback?NightPage.Replay:NightPage.Timeline,before==_night.errors?"":"Godziny się wykluczają. Wróć do zdjęć.");
                    });
                    break;
                case NightPage.Replay:
                    Kicker("ODTWARZANIE    /    STUDIO B");
                    _angleHint=NightText(panel,"…",15,Color.white);
                    NightButton(panel,"Przejdź do raportu",()=>NightGo(NightPage.Suspect),true);
                    break;
                case NightPage.Suspect:
                    Kicker(_night.CanFileIncomplete?"RAPORT WSTĘPNY / RYZYKO":"RAPORT    /    01");
                    if(_night.CanFileIncomplete)Say("Brakuje kluczowego śladu z korytarza. Możesz jednak podpisać raport, biorąc odpowiedzialność za luki.");
                    if(!_night.asked || _night.links==0){Say("Potrzebujesz rozmowy z portierem i analizy pary zdjęć.");NightButton(panel,"Studio",Studio);break;}
                    Say("Kto zamknął Polę w chłodni? Księgowa znała faktury, technik rygiel, portier logi. Połącz motyw z dowodem.");
                    for(int i=0;i<3;i++){int id=i;NightButton(panel,People[i]+"  ·  "+LoboNightCase.SuspectRoles[i],()=>{_person=id;NightGo(NightPage.Reason);});}
                    break;
                case NightPage.Reason:
                    Kicker("RAPORT    /    02");
                    Say("Jaki był motyw?");
                    for(int i=0;i<3;i++){int id=i;NightButton(panel,Reasons[i],()=>{_reason=id;NightGo(NightPage.Confirm);});}
                    break;
                case NightPage.Confirm:
                    Kicker("RAPORT    /    PODPIS");
                    Say(People[_person]+"   /   "+Reasons[_reason]+". Po podpisaniu nie zmienisz decyzji.");
                    NightButton(panel,"Podpisz i zamknij",()=>{
                        if(_night.Submit(_person,_reason)){_audio?.PlayGavel();NightGo(NightPage.End);}
                    },true);
                    NightButton(panel,"Zmień zeznanie",()=>NightGo(NightPage.Suspect));
                    break;
                case NightPage.End:
                    Kicker("KONIEC    /    "+new[]{"","BŁĘDNY AKT","LUKA W AKTACH","CENA DOWODU","POWRÓT NA ANTENĘ"}[_night.verdict]);
                    Say(new[]{"","Niewłaściwe oskarżenie. Zakład oferuje ci rabat rodzinny.","Trafna hipoteza. Brak spójnej dokumentacji, potwierdzenia lub wiarygodnej chronologii. Sąd oddala sprawę.","Kopia ocalała. Zapadł wyrok. Pola wróciła do zdrowia po miesiącu.","Pola nadaje wyrok na żywo. Portier prosi o zmianę głosu. Na bardziej uczciwy."}[_night.verdict]);
                    Say(People[_night.variant]+" zamyka Polę, by ukryć wyłudzenia. Konto beneficjenta i karta z logu wskazują tę samą osobę. Taśma łączy spór o faktury z użyciem zamka.");
                    if(_night.earlyReport)Say("Raport złożony przed oględzinami korytarza. Niezabezpieczony ślad nie mógł zostać wykorzystany przez sąd.");
                    if(_night.verdict<3)Say(_night.rescued?"Pola ocalała. Serwer skasowano.":"Kopia ocalała. Pola trafiła na intensywną terapię.");
                    NightButton(panel,"Menu główne",NightHome,true);
                    break;
            }
            if(detail && _reply!="" && (_item!=LoboNightCase.Tape || _night.IsPrepared(_item)))Kicker(_reply);
        }

        // A read-only readiness signal for release smoke tests; coordinates identify
        // only already-visible local solo controls, never hidden clues or roles.
        private void PublishNightFrame()
        {
            #if UNITY_WEBGL && !UNITY_EDITOR
            if(Time.unscaledTime-_cut<.55f)return;
            if(_page==NightPage.Desk){
                var deskToggle=ControlTarget(_nightDeskToggle);
                if(deskToggle.x>0)LoboWebDeskPanelState(_nightDeskCollapsed?1:0,deskToggle.x,deskToggle.y,NW/Mathf.Max(1,NH));
            }
            string state=_page==NightPage.Home?(_homeMenuCollapsed?"night-home-collapsed":"night-home"):_page==NightPage.Desk?"night-desk-"+CurrentNightZone:_page==NightPage.Detail?"night-detail-"+_item:"night-"+_page;
            // UI Toolkit applies absolute styles during layout, after this Update. A
            // slow WebGL frame can already exceed the cut delay on its first
            // Update; never advertise the default top-left, unlaid-out tag.
            if(_nightPublishedState==state && (Time.unscaledTime-_nightPublishedAt<.25f || (_page!=NightPage.Desk && _page!=NightPage.Home)))return;
            Button target=_page==NightPage.Home?(_homeMenuCollapsed?_nightHomeToggle:_nightStartControl):_page==NightPage.Desk?_nightTags[CurrentNightZone*2]:null;
            float x=-1,y=-1;
            if(_page==NightPage.Home || _page==NightPage.Desk)
            {
                if(target==null || target.panel==null)return;
                var b=target.worldBound;
                if(!(b.width>=10 && b.height>=10 && NW>0 && NH>0))return;
                if(_page==NightPage.Desk)
                {
                    if(target.style.left.keyword!=StyleKeyword.Undefined || target.style.top.keyword!=StyleKeyword.Undefined)return;
                    var expectedLocal=new Vector2(target.style.left.value.value+target.resolvedStyle.marginLeft+b.width*.5f,
                        target.style.top.value.value+target.resolvedStyle.marginTop+b.height*.5f);
                    var expected=target.parent.LocalToWorld(expectedLocal);
                    if(!(Vector2.Distance(b.center,expected)<=8))return;
                    // Readiness means the same hit target the pointer will use,
                    // not merely a nonempty rectangle hidden under the HUD.
                    var hit=target.panel.Pick(b.center);
                    if(hit==null || (hit!=target && !target.Contains(hit)))return;
                }
                x=b.center.x/NW;y=b.center.y/NH;
                // NaN fails every positive range test, unlike negative comparisons.
                if(!(x>0 && x<1 && y>0 && y<1))return;
            }
            if(_page==NightPage.Home){
                var toggle=ControlTarget(_nightHomeToggle);if(toggle.x<=0)return;
                LoboWebHomePanelState(_homeMenuCollapsed?1:0,toggle.x,toggle.y,_mascotBadge!=null&&_mascotBadge.panel!=null?1:0);
                if(!_homeMenuCollapsed){var settings=ControlTarget(_nightSettingsControl);if(settings.x<=0)return;LoboWebSettingsTarget(settings.x,settings.y,NW/Mathf.Max(1,NH));}
            }
            _nightPublishedState=state;_nightPublishedAt=Time.unscaledTime;LoboWebSceneReady(state,x,y);
            #endif
        }

        private int NightEvidenceCount()
        {
            int count=0;for(int i=0;i<4;i++)if(_night.Has(i))count++;return count;
        }

        private void MoveNight(int zone)
        {
            if(_night.MoveTo(zone))NightGo(NightPage.Desk,zone==0?LoboNightCase.StudioNarration:LoboNightCase.CorridorNarration);
        }

        private void DrawNightTool(VisualElement panel)
        {
            if(_night.IsPrepared(_item))
            {
                NightText(panel,"USTALENIE / ZABEZPIECZ DOWÓD",12,Ice,true);
                NightText(panel,_nightFacts[_item],ShortNight?14:16,Color.white);
                NightButton(panel,"Zapisz w aktach / zdjęcie",NightPhoto,true);
                return;
            }
            if(_contextHelp && _night.CanHint(_item)){
                NightButton(panel,"Podpowiedź / "+(3-_night.hints)+" pozostało",()=>{
                    string hint=_night.UseHint(_item);if(hint.Length>0)NightGo(NightPage.Detail,hint);
                });
            }
            if(_reply.Length>0 && _item!=LoboNightCase.Tape)NightText(panel,_reply,13,Ice);
            switch(_item)
            {
                case LoboNightCase.Tape:
                    NightText(panel,"ANALIZATOR TAŚMY / 3 FRAGMENTY",12,Ice,true);
                    NightText(panel,"Szukaj dwóch impulsów i niskiego tonu agregatu. Przesłuchaj fragmenty i wskaż zapis odpowiadający opisowi.",14,Color.white);
                    var waveform=NightRow(panel);
                    int[][] waves={new[]{2,3,7,3,2,4,2,3},new[]{2,9,2,9,2,5,5,5},new[]{7,7,5,6,6,5,8,7}};
                    for(int i=0;i<3;i++)
                    {
                        int index=i;
                        var segment=NightButton(waveform,"",()=>{
                            _nightToolChoice=index;
                            if(index==1)_audio?.Knock(_fieldRoot.transform.position+new Vector3(0,1,1));
                            NightGo(NightPage.Detail,new[]{"Fragment A: rozmowa o dostawie.","Fragment B: dwa impulsy, niski ciągły dźwięk.","Fragment C: szum i muzyka z radia, bez impulsów."}[index]);
                        },_nightToolChoice==i);
                        segment.style.flexBasis=0;segment.style.height=60;
                        var bars=NightRow(segment);bars.pickingMode=PickingMode.Ignore;bars.style.justifyContent=Justify.Center;
                        foreach(int amp in waves[i]){
                            var bar=new VisualElement{pickingMode=PickingMode.Ignore};bar.style.width=3;bar.style.height=amp*2;bar.style.marginRight=2;bar.style.backgroundColor=_nightToolChoice==i?Ink:Ice;bars.Add(bar);
                        }
                    }
                    NightText(panel,_reply==""?"Wybierz fragment fali dźwiękowej.":_reply,13,Color.white);
                    NightButton(panel,"Zidentyfikuj sygnał",()=>{bool ok=_night.TuneRecorder(_nightToolChoice);NightGo(NightPage.Detail,ok?"Zapis zgodny z opisem.":"Brak zgodności. Sprawdź pozostałe fragmenty.");},true).SetEnabled(_nightToolChoice>=0);
                    break;
                case LoboNightCase.Kit:
                    NightText(panel,"APTECZKA / KIESZEŃ DOKUMENTÓW",12,Ice,true);
                    if(!_night.kitOpened)
                    {
                        NightText(panel,"Otwórz boczną kieszeń. Zawartość rozłóż na blacie.",14,Color.white);
                        NightButton(panel,"Otwórz kieszeń",()=>{if(_night.OpenKit())NightGo(NightPage.Detail);},true);
                    }
                    else
                    {
                        NightText(panel,"Wybierz dokument, który nie pasuje do działalności zakładu. Trzy kartki na blacie są odrębnymi obiektami.",14,Color.white);
                        AddNightToolTags(new[]{"Dostawa / 01:53","Dyżur / 02:00","Faktura / 02:06"},i=>{
                            _nightToolChoice=i;bool ok=_night.VerifyInvoice(i);
                            NightGo(NightPage.Detail,ok?"Kremacja żywego klienta. Faktura nie może być prawdziwa.":"Dokument prawidłowy. Szukaj sprzeczności.");
                        });
                    }
                    break;
                case LoboNightCase.Torch:
                    NightText(panel,"LATARKA / PRZESZUKANIE RYGLA",12,Ice,true);
                    NightText(panel,"Oświetl trzy miejsca przy drzwiach. Tylko jeden punkt kryje wydruk z zamka.",14,Color.white);
                    AddNightToolTags(new[]{"LEWY","ŚRODEK","PRAWY"},i=>{
                        _nightToolChoice=i;bool ok=_night.SweepTorch(i);
                        NightGo(NightPage.Detail,ok?"Pod światłem widoczny wydruk z rejestru rygla.":"Nie ma śladu. Przesuń wiązkę dalej.");
                    });
                    break;
                default:
                    _angleHint=NightText(panel,"Obejrzyj mechanizm zegara",14,Ice,true);
                    NightText(panel,"Obróć budzik na spód, wyrównaj pion i sprawdź sprężynę. Złamany mechanizm obala fałszywą godzinę.",14,Color.white);
                    var row=NightRow(panel);
                    NightButton(row,"Obróć 45°",()=>{_spin+=45;_pitch=0;});
                    _cameraTrigger=NightButton(row,"Sprawdź sprężynę",()=>{
                        if(_night.TestClock(Mathf.DeltaAngle(_spin,180),_pitch))NightGo(NightPage.Detail,"Sprężyna nie pracuje. Godzina jest fałszywym tropem.");
                    },true);_cameraTrigger.SetEnabled(false);
                    break;
            }
        }

        private void AddNightToolTags(string[] labels,Action<int> inspect)
        {
            for(int i=0;i<3;i++)
            {
                int index=i;
                var tag=NightButton(_root,labels[i],()=>inspect(index),_nightToolChoice==i);
                tag.style.position=Position.Absolute;tag.style.width=104;tag.style.height=48;
                tag.style.fontSize=12;_nightToolTags[i]=tag;
            }
        }

        private void NightGrid(VisualElement parent,Func<int,bool> available,Action<int> choose,int selected=-1)
        {
            VisualElement row=null;
            for(int i=0;i<4;i++)
            {
                if(i%2==0)row=NightRow(parent);
                int id=i;
                var b=NightButton(row,Props[i],()=>choose(id),i==selected);
                b.style.flexBasis=0;
                b.SetEnabled(available(i));
            }
        }
    }
}
