using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private bool _networkPolishVoice;
        private int _controlPage;
        private int _interfacePreset,_panelWidthPreset;
        private bool _collapseOnSelect,_showMascot=true,_contextHelp=true;
        private bool _menuNavCollapsed,_gameNavCollapsed,_homeMenuCollapsed;
        private void LoadInterfaceOptions(){
            _interfacePreset=Mathf.Clamp(PlayerPrefs.GetInt("lobo.ui_scale",0),0,3);
            _panelWidthPreset=Mathf.Clamp(PlayerPrefs.GetInt("lobo.panel_width",0),0,3);
            _collapseOnSelect=PlayerPrefs.GetInt("lobo.collapse_nav",0)==1;
            _showMascot=PlayerPrefs.GetInt("lobo.mascot",1)==1;
            _contextHelp=PlayerPrefs.GetInt("lobo.context_help",1)==1;
        }
        private void ToggleSectionNavigation(){
            if(_screen=="menu"){_menuNavCollapsed=!_menuNavCollapsed;RefreshMenuKeepingScroll();}
            else if(_screen=="game"){_gameNavCollapsed=!_gameNavCollapsed;ShowGame();}
        }
        private Label _deviceVoiceStatus;
        private Button _controlAudioTab,_controlDataTab,_controlBackButton,_controlVoiceTest;
        private readonly string[] _controlTitles={"Rozgrywka","Dźwięk","Grafika","Dane gracza"};
        private readonly string[] _controlIcons={"adjustments-horizontal","volume","device-desktop","database"};
        private Color ControlFill => new Color(.063f,.11f,.16f,.96f);
        private Color ControlEdge => new Color(.22f,.43f,.50f,.85f);

        private Image ControlIcon(string key,float size=24)
        {
            var tex=Resources.Load<Texture2D>("Art/Interface/"+key);
            var sprite=new Image{image=tex,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
            sprite.style.width=sprite.style.height=size;sprite.style.flexShrink=0;return sprite;
        }

        private Button ControlButton(VisualElement parent,string text,Action press,bool selected=false,string icon=null)
        {
            var button=new Button(()=>{_audio?.UnlockOnUserGesture();press?.Invoke();}){text=icon==null?text:""};
            button.tooltip=text;button.style.backgroundImage=StyleKeyword.None;
            button.style.minHeight=44;button.style.minWidth=0;button.style.flexShrink=1;button.style.flexGrow=1;
            button.style.paddingTop=6;button.style.paddingBottom=6;button.style.paddingLeft=6;button.style.paddingRight=6;
            button.style.marginLeft=2;button.style.marginRight=2;button.style.marginTop=2;button.style.marginBottom=2;
            button.style.fontSize=14;button.style.unityFontStyleAndWeight=FontStyle.Bold;button.style.whiteSpace=WhiteSpace.Normal;
            button.style.borderTopWidth=button.style.borderRightWidth=button.style.borderBottomWidth=0;button.style.borderLeftWidth=2;
            button.style.borderTopLeftRadius=button.style.borderTopRightRadius=button.style.borderBottomLeftRadius=button.style.borderBottomRightRadius=4;
            PaintControl(button,selected);
            if(icon!=null)
            {
                button.style.flexDirection=FlexDirection.Column;button.style.alignItems=Align.Center;button.style.justifyContent=Justify.Center;
                var glyph=ControlIcon(icon,22);if(selected)glyph.tintColor=Ink;button.Add(glyph);
                var label=new Label(text){pickingMode=PickingMode.Ignore};label.style.fontSize=12;label.style.whiteSpace=WhiteSpace.Normal;label.style.unityTextAlign=TextAnchor.MiddleCenter;label.style.marginTop=3;label.style.color=selected?Ink:Color.white;button.Add(label);
            }
            button.SetEnabled(!_busy);parent.Add(button);return button;
        }

        private void PaintControl(Button button,bool selected)
        {
            button.style.backgroundColor=selected?Gold:ControlFill;
            button.style.color=selected?Ink:Color.white;
            button.style.borderLeftColor=selected?Gold:ControlEdge;
        }

        private VisualElement ControlRow(VisualElement parent)
        {
            var row=new VisualElement();row.style.flexDirection=FlexDirection.Row;row.style.alignItems=Align.Center;row.style.flexShrink=0;row.style.minWidth=0;parent.Add(row);return row;
        }
        private Label ControlText(VisualElement parent,string text,int size=14,Color? color=null,bool bold=false)
        {
            var label=new Label(text);label.style.fontSize=size;label.style.color=color??Color.white;label.style.whiteSpace=WhiteSpace.Normal;label.style.minWidth=0;label.style.flexShrink=1;
            if(bold)label.style.unityFontStyleAndWeight=FontStyle.Bold;parent.Add(label);return label;
        }
        private VisualElement OptionBlock(VisualElement parent,string title,string hint=null)
        {
            var block=new VisualElement();block.style.paddingTop=9;block.style.paddingBottom=9;block.style.flexShrink=0;
            block.style.borderBottomWidth=1;block.style.borderBottomColor=new Color(.18f,.31f,.37f,.55f);parent.Add(block);
            ControlText(block,title,15,Color.white,true);
            if(!string.IsNullOrEmpty(hint)){var info=ControlText(block,hint,12,_muted);info.style.marginTop=3;info.style.marginBottom=3;}
            return block;
        }
        private void OptionSwitch(VisualElement parent,string title,bool value,Action<bool> changed,string hint=null)
        {
            var block=new VisualElement();block.style.paddingTop=7;block.style.paddingBottom=7;block.style.borderBottomWidth=1;block.style.borderBottomColor=ControlEdge;block.style.flexShrink=0;parent.Add(block);
            var row=ControlRow(block);var state=value;
            var copy=new VisualElement();copy.style.flexGrow=1;copy.style.minWidth=0;row.Add(copy);
            ControlText(copy,title,15,Color.white,true);
            if(!string.IsNullOrEmpty(hint))ControlText(copy,hint,12,_muted);
            Button toggle=null;toggle=ControlButton(row,state?"WŁ.":"WYŁ.",()=>{
                state=!state;changed(state);toggle.text=state?"WŁ.":"WYŁ.";PaintControl(toggle,state);
            },state);toggle.style.width=76;toggle.style.flexGrow=0;
        }
        private void OptionStepper(VisualElement parent,string title,float initial,float min,float max,float step,Func<float,string> format,Action<float> changed)
        {
            var block=OptionBlock(parent,title);var row=ControlRow(block);float value=initial;
            var center=new VisualElement();center.style.flexGrow=1;center.style.minWidth=0;center.style.paddingLeft=6;center.style.paddingRight=6;
            var valueLabel=ControlText(center,format(value),17,Ice,true);valueLabel.style.unityTextAlign=TextAnchor.MiddleCenter;
            var track=new VisualElement();track.style.height=5;track.style.backgroundColor=new Color(.13f,.23f,.27f);track.style.marginTop=5;center.Add(track);
            var fill=new VisualElement();fill.style.height=5;fill.style.backgroundColor=Ice;track.Add(fill);
            Button minus=null,plus=null;
            void UpdateValue(){valueLabel.text=format(value);fill.style.width=Length.Percent(100*Mathf.Clamp01((value-min)/Mathf.Max(.001f,max-min)));minus.SetEnabled(value>min+.001f);plus.SetEnabled(value<max-.001f);}
            void Change(int direction){value=LoboControlPolicy.Step(value,min,max,step,direction);changed(value);UpdateValue();}
            minus=ControlButton(row,"−",()=>Change(-1));minus.style.width=48;minus.style.flexGrow=0;row.Add(center);
            plus=ControlButton(row,"+",()=>Change(1));plus.style.width=48;plus.style.flexGrow=0;UpdateValue();
        }
        private void OptionChoices(VisualElement parent,string title,string[] choices,int current,Action<int> changed,string hint=null)
        {
            var block=OptionBlock(parent,title,hint);var buttons=new Button[choices.Length];
            VisualElement row=null;
            for(int i=0;i<choices.Length;i++){
                if(i%2==0)row=ControlRow(block);int index=i;
                buttons[i]=ControlButton(row,choices[i],()=>{current=index;for(int j=0;j<buttons.Length;j++)if(buttons[j]!=null)PaintControl(buttons[j],j==current);changed(index);},i==current);
                buttons[i].style.flexBasis=0;
            }
        }

        private void DrawUnifiedSubmenu(VisualElement body)
        {
            if(_menuNavCollapsed){_menuNav=null;FrameOffice();return;}
            var bar=new VisualElement();bar.style.flexDirection=FlexDirection.Row;bar.style.flexShrink=0;bar.style.paddingTop=3;bar.style.paddingBottom=3;bar.style.paddingLeft=3;bar.style.paddingRight=3;
            bar.style.backgroundColor=Ink;bar.style.marginBottom=5;bar.style.borderBottomWidth=1;bar.style.borderBottomColor=ControlEdge;
            string[] labels={"Graj","Akta","Kamp.","Online","Profil","Opcje"};string[] icons={"player-play","folder","map","users","user","settings"};
            for(int i=0;i<labels.Length;i++){int index=i;var button=ControlButton(bar,labels[i],()=>SelectMenuSection(index),i==_menuSection,icons[i]);button.style.flexBasis=0;button.style.minHeight=51;button.style.paddingLeft=1;button.style.paddingRight=1;}
            _menuNav=bar;_root.Insert(_root.IndexOf(body),bar);FrameOffice();
        }

        private void DrawControlCenter(VisualElement body)
        {
            _deviceVoiceStatus=null;_controlAudioTab=null;_controlDataTab=null;_controlVoiceTest=null;_controlPage=Mathf.Clamp(_controlPage,0,3);
            var header=Surface(body);var titleRow=ControlRow(header);titleRow.Add(ControlIcon(_controlIcons[_controlPage],34));
            var heading=ControlText(titleRow,"  "+_controlTitles[_controlPage],23,Color.white,true);heading.style.flexGrow=1;
            ControlText(header,"CENTRUM STEROWANIA / LOBO",11,Ice,true);
            for(int row=0;row<2;row++){
                var tabs=ControlRow(header);
                for(int col=0;col<2;col++){int index=row*2+col;var tab=ControlButton(tabs,_controlTitles[index],()=>{_controlPage=index;ShowMenu();},index==_controlPage,_controlIcons[index]);tab.style.flexBasis=0;if(index==1)_controlAudioTab=tab;if(index==3)_controlDataTab=tab;}
            }
            var panel=Surface(body);switch(_controlPage)
            {
                case 0: DrawControlGameplay(panel);break;
                case 1: DrawControlAudio(panel);break;
                case 2: DrawControlGraphics(panel);break;
                case 3: DrawControlData(panel);break;
            }
            PublishControlFrame(body);
        }

        private void DrawControlGameplay(VisualElement panel)
        {
            OptionChoices(panel,"Poziom intensywności",new[]{"Spokojna","Normalna","Trudna","Ekstremalna"},Mathf.Clamp(_settings.intensity-1,0,3),i=>_settings.intensity=i+1,"Wpływa na tempo i presję w sprawach.");
            int timer=Math.Max(0,Array.IndexOf(LoboClientRules.VoteTimerPresets,_voteTimerPresetSeconds));
            OptionChoices(panel,"Zegar głosowania / Pass & Play",new[]{"Bez limitu","30 s","60 s","90 s"},timer,i=>{_voteTimerPresetSeconds=LoboClientRules.VoteTimerPresets[i];PlayerPrefs.SetInt("lobo.vote_timer",_voteTimerPresetSeconds);PlayerPrefs.Save();});
            OptionSwitch(panel,"Pomiń wstęp do akt",PlayerPrefs.GetInt("lobo.skipIntro",0)==1,
                on=>{PlayerPrefs.SetInt("lobo.skipIntro",on?1:0);PlayerPrefs.Save();});
            OptionSwitch(panel,"Bez timera • Przesłuchanie",PlayerPrefs.GetInt("lobo.noTimer",0)==1,
                on=>{PlayerPrefs.SetInt("lobo.noTimer",on?1:0);PlayerPrefs.Save();},"Od następnej rundy. Zegar głosowania ma osobne ustawienie.");
            OptionSwitch(panel,"Wibracje",PlayerPrefs.GetInt("lobo.pulse",0)==1,
                on=>{PlayerPrefs.SetInt("lobo.pulse",on?1:0);PlayerPrefs.Save();if(on)PulseDevice();},"Na urządzeniach obsługujących wibracje w przeglądarce.");
            OptionSwitch(panel,"Cichy sabotaż",_settings.mechanics.silentSabotage,on=>_settings.mechanics.silentSabotage=on,"Opcja gier lokalnych z tajnymi rolami.");
        }

        private int DeviceVoiceStatus()
        {
            #if UNITY_WEBGL && !UNITY_EDITOR
            return LoboDeviceVoiceStatus(_networkPolishVoice?1:0);
            #else
            return 0;
            #endif
        }
        private string DeviceVoiceMessage()
        {
            if(!_settings.audioEnabled||_settings.subtitlesOnly)return "Narracja wyciszona. Napisy pozostają dostępne.";
            if(_nightPreparedPlayback)return _tts!=null && _tts.PreparedPlaybackActive?"Odtwarzanie nagranego polskiego lektora.":"Nagranie zakończone.";
            switch(DeviceVoiceStatus()){
                case 1:return "Ładowanie głosu / oczekiwanie na rozpoczęcie.";
                case 2:return "Polski głos lokalny dostępny.";
                case 3:return "Dostępny tylko głos sieciowy. Włącz opcję poniżej, jeśli chcesz go użyć.";
                case 4:return "Lektor odtwarza polską narrację.";
                case 6:return "Odtwarzanie zakończone.";
                case 7:return "Przeglądarka nie rozpoczęła mowy. Spróbuj testu lub sprawdź polski głos w urządzeniu.";
                case 8:return "Polski głos sieciowy urządzenia dostępny.";
                default:return _tts!=null && _tts.PreparedNarrationAvailable?"Nagrania polskiego lektora gotowe. Dodatkowe kwestie: napisy, jeśli urządzenie nie ma polskiego głosu.":"Brak dostępnego polskiego głosu. Dodaj polski pakiet mowy w ustawieniach urządzenia; napisy działają zawsze.";
            }
        }
        private void DrawControlAudio(VisualElement panel)
        {
            var test=OptionBlock(panel,"Test lektora");_deviceVoiceStatus=ControlText(test,DeviceVoiceMessage(),13,Ice);
            var statusLabel=_deviceVoiceStatus;statusLabel.schedule.Execute(()=>{if(statusLabel.panel!=null)statusLabel.text=DeviceVoiceMessage();}).Every(350);
            _controlVoiceTest=ControlButton(test,"ODTWÓRZ PRÓBKĘ",()=>{if(!NarrationAllowed()){statusLabel.text="Włącz narrację i wyłącz tryb tylko napisów.";return;}NightVoice(LoboNightCase.OpeningNarration);statusLabel.text=DeviceVoiceMessage();},true,"microphone");
            ControlButton(test,"Nagrania: AI Doc Maker / aidocmaker.com",()=>Application.OpenURL("https://www.aidocmaker.com"));
            OptionSwitch(panel,"Polski lektor",_settings.audioEnabled,on=>{_settings.audioEnabled=on;PlayerPrefs.SetInt("lobo.voice",on?1:0);PlayerPrefs.Save();if(!on){_tts?.Stop();NightVoice();}});
            OptionSwitch(panel,"Tylko napisy",_settings.subtitlesOnly,on=>{_settings.subtitlesOnly=on;PlayerPrefs.SetInt("lobo.captions",on?1:0);PlayerPrefs.Save();if(on){_tts?.Stop();NightVoice();}});
            OptionSwitch(panel,"Sieciowy głos urządzenia",_networkPolishVoice,on=>{NightVoice();_networkPolishVoice=on;PlayerPrefs.SetInt("lobo.voice_network",on?1:0);PlayerPrefs.Save();},"Opcjonalny głos polski przeglądarki. Może korzystać z internetu; nie używa płatnego API gry.");
            OptionStepper(panel,"Głośność lektora",_narrationVolume,0,1,.1f,v=>Mathf.RoundToInt(v*100)+"%",v=>{_narrationVolume=v;_tts?.ApplyPlaybackSettings(v,_settings.speechRate);if(v<=0)NightVoice();PlayerPrefs.SetFloat("lobo.narration_vol",v);PlayerPrefs.Save();});
            OptionStepper(panel,"Tempo lektora",_settings.speechRate,.75f,1.35f,.05f,v=>v.ToString("0.00")+"×",v=>{_settings.speechRate=v;_tts?.ApplyPlaybackSettings(_narrationVolume,v);PlayerPrefs.SetFloat("lobo.narration_rate",v);PlayerPrefs.Save();});
            OptionSwitch(panel,"Efekty dźwiękowe",_sfxEnabled,on=>{_sfxEnabled=on;PlayerPrefs.SetInt("lobo.sfx",on?1:0);PlayerPrefs.Save();UpdateAudioConfig();if(on)_audio?.PlayPin();});
            OptionStepper(panel,"Głośność efektów",_settings.sfxVolume,0,1,.1f,v=>Mathf.RoundToInt(v*100)+"%",v=>{_settings.sfxVolume=v;PlayerPrefs.SetFloat("lobo.sfx_vol",v);PlayerPrefs.Save();UpdateAudioConfig();});
        }

        private void DrawControlGraphics(VisualElement panel)
        {
            OptionChoices(panel,"Jakość grafiki",new[]{"Auto","Wydajna","Kinowa"},Mathf.Clamp(_qualityProfile,0,2),i=>{_qualityProfile=i;PlayerPrefs.SetInt("lobo.graphics",i);PlayerPrefs.Save();ApplyGraphics();},"Auto dopasowuje efekty do urządzenia.");
            OptionSwitch(panel,"Ogranicz ruch i migotanie",_motionReduced,on=>{_motionReduced=on;PlayerPrefs.SetInt("lobo.still",on?1:0);PlayerPrefs.Save();ApplyGraphics();});
            OptionChoices(panel,"Rozmiar elementów i tekstu",new[]{"Auto","Kompaktowy","Większy","Bardzo duży"},_interfacePreset,i=>{_interfacePreset=i;PlayerPrefs.SetInt("lobo.ui_scale",i);PlayerPrefs.Save();ScalePanel();FrameOffice();},"Skala menu niezależna od ostrości renderowania.");
            OptionChoices(panel,"Szerokość panelu na komputerze",new[]{"Auto","Wąski / widok 3D","Szeroki","Pełny"},_panelWidthPreset,i=>{_panelWidthPreset=i;PlayerPrefs.SetInt("lobo.panel_width",i);PlayerPrefs.Save();FrameOffice();},"Na telefonie panel sam dopasowuje się do ekranu.");
            OptionSwitch(panel,"Zwijaj zakładki po wyborze",_collapseOnSelect,on=>{_collapseOnSelect=on;PlayerPrefs.SetInt("lobo.collapse_nav",on?1:0);PlayerPrefs.Save();},"Pasek możesz zawsze pokazać ponownie w nagłówku.");
            OptionSwitch(panel,"Kapibara na ekranie głównym",_showMascot,on=>{_showMascot=on;PlayerPrefs.SetInt("lobo.mascot",on?1:0);PlayerPrefs.Save();});
            OptionSwitch(panel,"Podpowiedzi kontekstowe",_contextHelp,on=>{_contextHelp=on;PlayerPrefs.SetInt("lobo.context_help",on?1:0);PlayerPrefs.Save();},"Dodatkowe wskazówki do narzędzi śledczych; nie ujawniają sprawcy.");
            #if UNITY_WEBGL && !UNITY_EDITOR
            int current=Mathf.Clamp(LoboWebResolutionMode(),0,3);
            int[] modes={1,0,2,3};
            OptionChoices(panel,"Rozdzielczość WebGL",new[]{"Wydajny","Zbalansowany","Kinowy","4K (PC)"},Array.IndexOf(modes,current),i=>{
                int mode=modes[i];
                if(LoboResizeSurface(mode)==0){_status="Nie udało się zmienić rozmiaru obrazu.";ShowMenu();return;}
                _status=LoboSaveWebResolutionMode(mode)==1?"":"Ustawienie dostępne tylko do zamknięcia gry.";
            },"Zmiana na żywo. Na telefonie obowiązuje limit HD+.");
            #else
            ControlText(panel,"Aktualny obraz: "+Screen.width+" × "+Screen.height,13,Ice);
            #endif
        }

        private void DrawControlData(VisualElement panel)
        {
            OptionBlock(panel,"Historia lokalna","Rozegrane: "+PlayerPrefs.GetInt("lobo.cases",0)+" · rekord: "+PlayerPrefs.GetInt("lobo.best",0)+" pkt. Zresetuj wyniki, odznaki i postęp kampanii, pozostawiając aktywną sprawę oraz ustawienia.");
            ControlButton(panel,"WYCZYŚĆ LOKALNĄ HISTORIĘ",()=>ConfirmHistoryReset(false),false,"trash");
            OptionBlock(panel,"Historia w chmurze",_cloudIdentity==null?"Aby zarządzać historią konta online, połącz sesję w Profilu.":"Usunięcie historii chmurowej dotyczy tylko danych tej sesji konta.");
            ControlButton(panel,_cloudIdentity==null?"Przejdź do profilu":"WYCZYŚĆ HISTORIĘ W CHMURZE",()=>{if(_cloudIdentity==null)SelectMenuSection(4);else ConfirmHistoryReset(true);},false,_cloudIdentity==null?"user":"trash");
        }

        private void ConfirmHistoryReset(bool cloud)
        {
            if(cloud && _cloudIdentity==null)return;
            _screen="confirm";var card=Surface(NewRoot(),cloud?"Czy usunąć historię w chmurze?":"Czy zresetować lokalną historię?");
            Text(card,cloud?"Historia tego konta zostanie usunięta. Ustawienia i lokalne sprawy pozostają.":"Usuniesz lokalne wyniki, rekord, kampanię, odznaki i zakończony raport Martwej anteny. Aktywne zapisy, ustawienia oraz pokój online zostaną zachowane.",15,false,Color.white);
            ControlButton(card,"Zachowaj dane",()=>{_screen="menu";ShowMenu();},true);
            ControlButton(card,"Potwierdzam usunięcie",()=>{_screen="menu";if(cloud){_menuSection=4;ClearCloudArchive();return;}ResetLocalHistory();ShowMenu();},false,"trash");
        }
        private void ResetLocalHistory()
        {
            bool closed=false;
            try{if(PlayerPrefs.HasKey(NightSave)){var night=JsonUtility.FromJson<LoboNightCase>(PlayerPrefs.GetString(NightSave));closed=night!=null&&night.Valid&&night.Closed;}}catch(ArgumentException){}
            foreach(var key in LoboControlPolicy.HistoryKeys(closed))PlayerPrefs.DeleteKey(key);
            if(closed){_night=null;_nightFacts=null;ClearPrints();}
            _campaign=LoboCampaignStore.CreateDefault();SaveCampaignState();PlayerPrefs.Save();
            _status="Historia lokalna wyczyszczona. Aktywne zapisy i ustawienia pozostają bez zmian.";
        }

        private Vector2 ControlTarget(Button button)
        {
            if(button==null||button.panel==null)return new Vector2(-1,-1);
            var b=button.worldBound;float x=b.center.x/Mathf.Max(1,NW),y=b.center.y/Mathf.Max(1,NH);
            return b.width>=10&&b.height>=10&&x>0&&x<1&&y>0&&y<1?new Vector2(x,y):new Vector2(-1,-1);
        }
        private void PublishControlFrame(VisualElement body)
        {
            #if UNITY_WEBGL && !UNITY_EDITOR
            int page=_controlPage;
            body.schedule.Execute(()=>{
                if(body.panel==null||_screen!="menu"||_menuSection!=5||_controlPage!=page)return;
                Vector2 audio=ControlTarget(_controlAudioTab),data=ControlTarget(_controlDataTab),back=ControlTarget(_controlBackButton);
                var voice=ControlTarget(_controlVoiceTest);
                int playing=_nightPreparedPlayback && _tts!=null && _tts.PreparedPlaybackActive?1:0;
                if(audio.x>0&&data.x>0&&back.x>0)LoboWebControlCenterReady(page,audio.x,audio.y,data.x,data.y,back.x,back.y,voice.x,voice.y,playing,NW/Mathf.Max(1,NH));
            }).Every(300);
            #endif
        }
        #if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void LoboWebControlCenterReady(int page,float ax,float ay,float dx,float dy,float bx,float by,float vx,float vy,int playing,float aspect);
        #endif
    }
}
