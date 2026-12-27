using System;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace Lobo.UnityRuntime
{
    // The user's edited film is a small, same-origin cutscene outside .data.
    // Unity controls play/skip and the transition; resuming a save skips it.
    public sealed partial class LoboUnityShell
    {
        private const string AdventureIntroFile="adventure-intro-9736b60e03ee.mp4";
        private const string AdventureTrailerFile="adventure-trailer-406edc4a07c7.mp4";
        private const string IntroStory="Piotr, mąż Asi, poszedł po zakupy. Dwie godziny później telefon milczy. Asia zakłada płaszcz. Kluska, szukaj!";
        private VideoPlayer _adventureIntroPlayer;
        private RenderTexture _adventureIntroTexture;
        private Label _adventureIntroStatus;
        private Button _adventureIntroSkip;
        private VisualElement _adventureIntroProgress;
        private float _adventureIntroDeadline;
        private bool _adventureIntroStarted,_adventureIntroClosing,_adventureIntroFallback,_adventureIntroPreview;
        private int _introCaptionBeat;
        private Image _previewFrame;
        private Label _previewSlate;
        private Button _previewPlayback;
        private static readonly string[] TrailerSlates={"BULWAR IKARA","LINIA WIDMO","PIĘTRO WYŻEJ","GARAŻ MICHAŁA","ŚWIADEK 05","OSTATNI ZAKUP","DWIE GODZINY CISZY","TROP KLUSKI","DWIE GODZINY PO BUŁKACH"};
        // Per-shot safe area from actual portrait frame checks: keep the tram
        // destination board, radio as well as Michał, and BOTH empty plate
        // and phone in the kitchen. Retain the full title frames.
        private static readonly float[] TrailerCentre={.50f,.42f,.49f,.382f,.50f,.50f,.40f,.54f,.50f};
        private static readonly float[] TrailerVisible={1,.66f,.46f,.76f,.54f,.46f,.65f,.57f,1};
        private void FrameTrailer(int beat,bool playing)
        {
            if(_previewFrame==null||_previewFrame.parent==null)return;
            var bounds=_previewFrame.parent.contentRect;
            if(bounds.width<=0||bounds.height<=0)return;
            float ratio=bounds.width/bounds.height;
            bool title=beat==0||beat==8;
            float visible=TrailerVisible[beat];
            float width=Mathf.Min(bounds.width/visible,bounds.height*16f/9f);
            float height=width*9f/16f;
            float left=Mathf.Clamp(bounds.width*.5f-width*TrailerCentre[beat],Mathf.Min(0,bounds.width-width),0);
            _previewFrame.style.left=width<bounds.width?(bounds.width-width)/2:left;
            _previewFrame.style.top=(bounds.height-height)/2;
            _previewFrame.style.width=width;_previewFrame.style.height=height;
            // In portrait the slate belongs in the upper letterbox, not across
            // the actors. Large opening/end titles stay readable on a phone.
            float safeGutter=(bounds.height-height)/2;
            _previewSlate.style.display=ratio<1&&safeGutter>=48?DisplayStyle.Flex:DisplayStyle.None;
            _previewSlate.style.fontSize=title&&safeGutter>=66?22:15;
            _previewSlate.text=TrailerSlates[beat];
            _previewPlayback.text=playing?"PAUZA":"ODTWÓRZ / WZNÓW";
        }
        // Menu remaster cut boundaries in seconds at 30 fps. Keep the shot label
        // and mobile framing synchronized with the actual visual edit.
        private static readonly float[] IntroCaptionTimes={0,3.6f,7.266667f,11.766667f,14.6f,17.266667f,20.866667f,24.4f,28.9f};
        private static readonly string[] IntroCaptions={
            "Wrocław. Bulwar Ikara i okolice. Tu życie toczy się własnym rytmem.",
            "Tramwaj jest za pięć minut. Od wczoraj.",
            "Sąsiad z góry wierci tak równo, że można według niego ustawiać zegarki.",
            "W garażu Michała nawet radio ma swoje zdanie.",
            "Bombel zarzeka się, że posiedzi tylko chwilę.",
            "I właśnie tu, pewnego wieczoru, Piotr wyszedł po bułki.",
            "Dwie godziny później: telefon milczy, pieczywa brak.",
            "Joanna uznaje, że czas rozpocząć śledztwo. Kluska już węszy.",
            "Wrocław, przygotuj się! Ktoś w końcu ustali, co znaczy: zaraz wracam."
        };
        #if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebIntroMedia(int prepared,int playing,float seconds);
        #endif

        private string AdventureIntroUrl(bool preview)
        {
            string movie=preview?AdventureTrailerFile:AdventureIntroFile;
            #if UNITY_WEBGL && !UNITY_EDITOR
            if(Uri.TryCreate(Application.absoluteURL,UriKind.Absolute,out var page))
                return new Uri(page,"/unity/Build/"+movie).AbsoluteUri;
            return "/unity/Build/"+movie;
            #elif UNITY_EDITOR
            return new Uri(System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName,"Media",movie)).AbsoluteUri;
            #else
            return System.IO.Path.Combine(Application.streamingAssetsPath,movie);
            #endif
        }

        private void ShowAdventureIntro()=>ShowAdventureIntro(false);
        private void ShowAdventureIntro(bool preview)
        {
            if(_adventureActive || _screen=="adventure-intro")return;
            _adventureIntroPreview=preview;_introCaptionBeat=-1;
            ClearAdventureMenuScene();
            NightVoice();
            _audio?.StopAll();
            ReleaseFieldScene();
            _screen="adventure-intro";
            _adventureIntroStarted=false;_adventureIntroClosing=false;_adventureIntroFallback=false;
            _root.Clear();_body=null;_menuNav=_menuFooter=_gameNav=null;
            _root.style.flexDirection=FlexDirection.Column;
            _root.style.paddingLeft=_root.style.paddingRight=_root.style.paddingTop=_root.style.paddingBottom=0;
            var stage=new VisualElement();
            stage.style.flexGrow=1;stage.style.minHeight=0;stage.style.backgroundColor=CoverInk;
            stage.style.alignItems=Align.Stretch;
            _root.Add(stage);
            var header=new VisualElement();header.style.flexDirection=FlexDirection.Row;
            header.style.alignItems=Align.Center;header.style.paddingLeft=header.style.paddingRight=10;
            stage.Add(header);
            header.style.backgroundColor=CoverInk;
            var heading=CoverLabel(header,preview?"LOBO / FILM WSTĘPNY":"LOBO / PROLOG",IsCompactDevice?13:18,CoverPaper,true);heading.style.flexGrow=1;heading.style.flexShrink=1;
            _adventureIntroSkip=CoverButton(header,preview?"WRÓĆ":"POMIŃ FILM",FinishAdventureIntro,true);_adventureIntroSkip.style.minHeight=44;
            var picture=new Image{scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
            picture.style.flexGrow=1;picture.style.flexShrink=1;picture.style.minHeight=0;picture.style.width=Length.Percent(100);
            if(preview){
                var frame=new VisualElement();frame.style.flexGrow=1;frame.style.minHeight=0;frame.style.overflow=Overflow.Hidden;
                frame.style.backgroundColor=new Color(.016f,.026f,.045f);stage.Add(frame);
                _previewFrame=picture;picture.style.position=Position.Absolute;frame.Add(picture);
                _previewSlate=CoverLabel(frame,"",15,new Color(1,.74f,.38f),true);
                _previewSlate.style.position=Position.Absolute;_previewSlate.style.left=_previewSlate.style.right=16;_previewSlate.style.top=12;
                _previewSlate.style.unityTextAlign=TextAnchor.MiddleCenter;
                header.style.backgroundColor=new Color(.034f,.062f,.09f);
            }else stage.Add(picture);
            var foot=new VisualElement();foot.style.paddingLeft=foot.style.paddingRight=12;foot.style.paddingBottom=8;
            foot.style.backgroundColor=CoverInk;stage.Add(foot);
            var track=new VisualElement();track.style.height=3;track.style.backgroundColor=new Color(.19f,.29f,.33f);foot.Add(track);
            _adventureIntroProgress=new VisualElement();_adventureIntroProgress.style.height=3;_adventureIntroProgress.style.width=Length.Percent(0);_adventureIntroProgress.style.backgroundColor=CoverBrick;track.Add(_adventureIntroProgress);
            _adventureIntroStatus=CoverLabel(foot,"Wrocław / Bulwar Ikara",13,CoverPaper);
            var play=CoverButton(foot,"ODTWÓRZ / WZNÓW",()=>{if(_adventureIntroPlayer!=null&&_adventureIntroPlayer.isPrepared){if(preview&&_adventureIntroPlayer.isPlaying){_adventureIntroPlayer.Pause();return;}NightVoice();_adventureIntroPlayer.Play();}});
            play.style.minHeight=38;
            if(preview){_previewPlayback=play;foot.style.backgroundColor=header.style.backgroundColor;
                _adventureIntroStatus.style.unityTextAlign=TextAnchor.MiddleCenter;_adventureIntroStatus.style.fontSize=15;}
            if(preview){
                // Only the menu film uses the profile-bounded HD surface. The
                // new-game prologue keeps its original portrait target below.
                int previewRank=ResolutionRank(Mathf.Clamp(PlayerPrefs.GetInt("lobo.adventure.graphics",1),0,3));
                int previewWidth=IsCompactDevice?1280:previewRank>=3?1920:previewRank>=2?1600:1280;
                int previewHeight=previewWidth*9/16;
                _adventureIntroTexture=new RenderTexture(previewWidth,previewHeight,0,RenderTextureFormat.ARGB32);
                _adventureIntroTexture.filterMode=FilterMode.Bilinear;
                _adventureIntroTexture.wrapMode=TextureWrapMode.Clamp;
                _adventureIntroTexture.useMipMap=false;
                _adventureIntroTexture.antiAliasing=1;
            }else{
                // Sacred authored prologue: unchanged source, portrait dimensions and texture setup.
                _adventureIntroTexture=new RenderTexture(720,1280,0,RenderTextureFormat.ARGB32);
            }
            _adventureIntroTexture.Create();
            picture.image=_adventureIntroTexture;
            _adventureIntroDeadline=Time.unscaledTime+18f;
            try
            {
                _adventureIntroPlayer=gameObject.AddComponent<VideoPlayer>();
                _adventureIntroPlayer.playOnAwake=false;
                _adventureIntroPlayer.source=VideoSource.Url;
                _adventureIntroPlayer.url=AdventureIntroUrl(preview);
                _adventureIntroPlayer.renderMode=VideoRenderMode.RenderTexture;
                _adventureIntroPlayer.targetTexture=_adventureIntroTexture;
                _adventureIntroPlayer.aspectRatio=VideoAspectRatio.FitInside;
                _adventureIntroPlayer.audioOutputMode=VideoAudioOutputMode.Direct;
                _adventureIntroPlayer.controlledAudioTrackCount=1;
                _adventureIntroPlayer.isLooping=false;
                _adventureIntroPlayer.prepareCompleted+=OnAdventureIntroPrepared;
                _adventureIntroPlayer.loopPointReached+=OnAdventureIntroEnded;
                _adventureIntroPlayer.errorReceived+=OnAdventureIntroError;
                _adventureIntroPlayer.Prepare();
            }
            catch(Exception){FallbackAdventureIntro();}
        }

        private void OnAdventureIntroPrepared(VideoPlayer v)
        {
            if(v!=_adventureIntroPlayer||_screen!="adventure-intro"||_adventureIntroClosing)return;
            bool mute=!_settings.audioEnabled||_settings.subtitlesOnly;
            if(v.audioTrackCount>0){v.SetDirectAudioMute(0,mute);v.SetDirectAudioVolume(0,_narrationVolume);}
            // A delayed prepare must not mix a fallback voice with either original video track.
            NightVoice();
            _adventureIntroStatus.text=_adventureIntroPreview?"Wrocław / Bulwar Ikara":"Piotr zaginął. Asia i Kluska ruszają na trop.";
            v.Play();
        }
        private void OnAdventureIntroEnded(VideoPlayer v){if(v==_adventureIntroPlayer)FinishAdventureIntro();}
        private void OnAdventureIntroError(VideoPlayer v,string message){if(v==_adventureIntroPlayer)FallbackAdventureIntro();}
        private void FallbackAdventureIntro()
        {
            if(_adventureIntroClosing||_adventureIntroFallback)return;
            _adventureIntroFallback=true;
            // The menu preview is optional and its prepared voice is already
            // inside the film. Never substitute the new-game story or TTS for it.
            if(_adventureIntroPreview){
                _adventureIntroStatus.text="Nie udało się odtworzyć zwiastuna. Wybierz ODTWÓRZ, jeśli film jest gotowy, albo wróć do menu.";
                return;
            }
            _adventureIntroStatus.text=IntroStory+"\nFilm nie jest dostępny na tym urządzeniu. Pomiń, aby zagrać.";
            NightVoice(IntroStory);
        }

        private void UpdateAdventureIntro()
        {
            if(_width!=Screen.width||_height!=Screen.height||Mathf.Abs(WebViewportScale()-_lastRenderScale)>.015f)ScalePanel();
            if(Input.GetKeyDown(KeyCode.Escape)){FinishAdventureIntro();return;}
            var v=_adventureIntroPlayer;
            bool playing=v!=null&&v.isPlaying&&v.time>.08;
            if(playing)_adventureIntroStarted=true;
            if(v!=null&&v.isPrepared&&v.length>0&&_adventureIntroProgress!=null){
                _adventureIntroProgress.style.width=Length.Percent(100*Mathf.Clamp01((float)(v.time/v.length)));
                if(_adventureIntroPreview){
                    int beat=0;while(beat+1<IntroCaptionTimes.Length&&v.time>=IntroCaptionTimes[beat+1])beat++;
                    FrameTrailer(beat,playing);
                    if(beat!=_introCaptionBeat){
                        _introCaptionBeat=beat;
                        bool silent=_adventureIntroPreview&&(_settings.subtitlesOnly||!_settings.audioEnabled||_narrationVolume<=0);
                        _adventureIntroStatus.text=silent?IntroCaptions[beat]:"Wrocław  /  "+TrailerSlates[beat];
                    }
                }
            }
            if(!_adventureIntroStarted&&Time.unscaledTime>_adventureIntroDeadline&&(!_adventureIntroPreview||v==null||!v.isPrepared))FallbackAdventureIntro();
            #if UNITY_WEBGL && !UNITY_EDITOR
            var point=ControlTarget(_adventureIntroSkip);
            if(point.x>0)
            {
                LoboWebIntroMedia(v!=null&&v.isPrepared?1:0,playing?1:0,v!=null?(float)v.time:0);
                LoboWebSceneReady("adventure-intro",point.x,point.y);
            }
            #endif
        }

        private void FinishAdventureIntro()
        {
            if(_screen!="adventure-intro"||_adventureIntroClosing)return;
            _adventureIntroClosing=true;
            NightVoice();
            if(_adventureIntroPlayer!=null)
            {
                _adventureIntroPlayer.prepareCompleted-=OnAdventureIntroPrepared;
                _adventureIntroPlayer.loopPointReached-=OnAdventureIntroEnded;
                _adventureIntroPlayer.errorReceived-=OnAdventureIntroError;
                _adventureIntroPlayer.Stop();_adventureIntroPlayer.targetTexture=null;
                Destroy(_adventureIntroPlayer);_adventureIntroPlayer=null;
            }
            if(_adventureIntroTexture!=null){_adventureIntroTexture.Release();Destroy(_adventureIntroTexture);_adventureIntroTexture=null;}
            _root.Clear();_adventureIntroStatus=null;_adventureIntroSkip=null;_adventureIntroProgress=null;
            bool preview=_adventureIntroPreview;_adventureIntroPreview=false;
            _previewFrame=null;_previewSlate=null;_previewPlayback=null;
            if(preview)ShowAdventureMenu();else EnterAdventure(false);
        }
    }
}
