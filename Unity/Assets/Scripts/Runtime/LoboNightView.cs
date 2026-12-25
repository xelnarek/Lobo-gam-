using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private enum NightPage { Home, Reset, Desk, Detail, Radio, Board, Witness, Timeline, Replay, Suspect, Reason, Confirm, End }
        private NightPage _page;
        private const string NightSave="lobo.night.v1";
        private static readonly string[] Props={"Nagranie","Apteczka","Latarka","Budzik"};
        private static readonly string[] People={"Iga Kret","Olek Wrona","Portier"};
        private static readonly string[] Reasons={"Kradzież leków","Ukrycie wyłudzeń","Zemsta za audycję"};
        private LoboNightCase _night;
        private string[] _nightFacts;
        private int _item,_first=-1,_person,_reason;
        private string _reply="";
        private static Color Ink => new Color(.028f,.055f,.092f,.95f);
        private static Color Gold => new Color(1,.72f,.33f);
        private static Color Ice => new Color(.52f,.84f,.92f);
        private bool ShortNight => NH<490;
        private float UnitNight => ShortNight?39:47;

        #if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboDeviceVoice(string line,float volume,float speed);
        #endif

        private void NightVoice(string line="")
        {
            #if UNITY_WEBGL && !UNITY_EDITOR
            LoboDeviceVoice(NarrationAllowed()?line:"",_narrationVolume,_settings.speechRate);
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

        private const string Opening="Pola nadawała z zakładu pogrzebowego. Na antenie zostało tylko pukanie. Zbadaj rzeczy w reżyserce.";
        private const string Alarm="Pukanie z chłodni. Ktoś kasuje też serwer. Jeden patrol. Dokąd go wysyłasz?";
        private void NightStart()
        {
            ClearPrints();
            _night=new LoboNightCase{variant=UnityEngine.Random.Range(0,2)};
            NightGo(NightPage.Desk);
            _audio?.Knock(_fieldRoot.transform.position+new Vector3(-3,1,0));
            NightVoice(Opening);
        }

        private void NightGo(NightPage page,string line="")
        {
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
            col.style.bottom=WideNight?NH*.075f:22;
            col.style.paddingLeft=col.style.paddingRight=14;
            col.style.paddingTop=col.style.paddingBottom=ShortNight?6:16;
            col.style.backgroundColor=new Color(.012f,.032f,.065f,.87f);
            col.style.borderLeftWidth=2;
            col.style.borderLeftColor=Gold;
            _root.Add(col);
            if(!ShortNight && NH>525)NightText(col,"RADIO   /   98.4 FM      +      02:19",13,Ice,true);
            var word=NightText(col,"LOBO",ShortNight?40:Mathf.Min(84,NH*.092f),Color.white,true);
            word.style.letterSpacing=8;
            NightText(col,"01     MARTWA ANTENA     /     SOLO 3D",ShortNight?12:14,Gold,true);
            if(_page==NightPage.Reset)
            {
                NightText(col,"Zastąpić zapis tej sprawy? Pozostałe akta zostaną zachowane.",16,Color.white);
                NightButton(col,"Wróć",NightHome);
                NightButton(col,"Zacznij od nowa",NightStart,true);
                return;
            }
            bool saved=_night!=null;
            if(saved || !string.IsNullOrEmpty(_savedSummary))
                NightButton(col,saved?(_night.Closed?"Ostatni raport":"Kontynuuj"):"Kontynuuj z archiwum",()=>{
                    if(!saved)NightExit(0,true);
                    else NightGo(_night.Closed?NightPage.End:_night.Pending?NightPage.Radio:NightPage.Desk);
                },saved&&!_night.Closed);
            NightButton(col,"Nowa gra    /    Martwa antena",()=>{
                if(saved && !_night.Closed)NightGo(NightPage.Reset);else NightStart();
            },!saved||_night.Closed);
            NightButton(col,"Tryby i scenariusze",()=>NightExit(0));
            var team=NightRow(col);
            NightButton(team,"Kampania",()=>NightExit(2));
            NightButton(team,"Multiplayer",()=>NightExit(3));
            var options=NightRow(col);
            NightButton(options,"Profil",()=>NightExit(4));
            NightButton(options,"Ustawienia",()=>NightExit(5));
            CinematicReveal(col,"air");
        }

        private void DrawNight()
        {
            _root.Clear();
            _body=null; _mast=_menuNav=_menuFooter=_gameNav=_tourBar=null;
            _tourButton=null;
            _grab=-1;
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
            title.style.flexGrow=1;
            _nightPerf=NightText(head,"",11,Ice);
            _nightPerf.style.marginRight=6;
            if(!ShortNight && NW>=510)NightText(head,"STUDIO   B     /     02:19",13,Ice,true);
            if(field)
            {
                for(int i=0;i<4;i++)
                {
                    int id=i;
                    var tag=NightButton(_root,"",()=>{_item=id;_spin=_pitch=0;NightGo(NightPage.Detail);});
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
                    _nightTags[i]=tag;
                }
                var desk=NightPanel(true);
                string cue=!_night.alarm?Opening:!_night.Ready?"Sprawdź, co łączy głos Poli, przelewy i zamek.":
                    !_night.asked?"Zadzwoń do portiera. Sprawdź jego wersję.":_night.links==0?"Zestaw dwa ślady na tablicy.":"Odtwórz kolejność zdarzeń i wskaż sprawcę.";
                NightText(desk,cue,ShortNight?13:15,Color.white);
                var actions=NightRow(desk);
                NightButton(actions,"Telefon",()=>NightGo(NightPage.Witness));
                NightButton(actions,"Tablica",()=>NightGo(NightPage.Board));
                NightButton(actions,_night.playback?"Raport":"Oś czasu",()=>NightGo(_night.playback?NightPage.Suspect:NightPage.Timeline),_night.Ready);
                return;
            }
            var panel=NightPanel(detail || _page==NightPage.Replay);
            void Say(string line)=>NightText(panel,line,ShortNight?14:16,Color.white);
            void Kicker(string line)=>NightText(panel,line,13,Ice,true);
            void Studio()=>NightGo(NightPage.Desk);
            switch(_page)
            {
                case NightPage.Detail:
                    if(_night.Has(_item))
                    {
                        Say(_nightFacts[_item]);
                        var row=NightRow(panel);
                        NightButton(row,"Odsłuchaj",()=>NightVoice(_nightFacts[_item]));
                        NightButton(row,"Tablica",()=>{_first=_item;NightGo(NightPage.Board);},true);
                    }
                    else
                    {
                        _angleHint=NightText(panel,"Obróć na spód",14,Ice,true);
                        Say("Przeciągnij w bok lub obróć krokami. Złap ostrość i zrób zdjęcie.");
                        var row=NightRow(panel);
                        NightButton(row,"Obróć 45°",()=>{_spin+=45;_pitch=0;});
                        _cameraTrigger=NightButton(row,"Zrób zdjęcie",NightPhoto,true);
                        _cameraTrigger.SetEnabled(false);
                    }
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
                    Kicker("RAPORT    /    01");
                    if(!_night.asked || _night.links==0){Say("Potrzebujesz rozmowy z portierem i analizy pary zdjęć.");NightButton(panel,"Studio",Studio);break;}
                    Say("Kto zamknął Polę w chłodni?");
                    for(int i=0;i<3;i++){int id=i;NightButton(panel,People[i],()=>{_person=id;NightGo(NightPage.Reason);});}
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
                    Say(People[_night.variant]+" zamyka Polę, by ukryć wyłudzenia. Ten sam podpis na przelewach i ryglu. Taśma podważa alibi.");
                    if(_night.verdict<3)Say(_night.rescued?"Pola ocalała. Serwer skasowano.":"Kopia ocalała. Pola trafiła na intensywną terapię.");
                    NightButton(panel,"Menu główne",NightHome,true);
                    break;
            }
            if(detail && _reply!="")Kicker(_reply);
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
