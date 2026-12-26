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
        private const string IntroStory="Piotr, mąż Asi, poszedł po zakupy. Dwie godziny później telefon milczy. Asia zakłada płaszcz. Kluska, szukaj!";
        private VideoPlayer _adventureIntroPlayer;
        private RenderTexture _adventureIntroTexture;
        private Label _adventureIntroStatus;
        private Button _adventureIntroSkip;
        private VisualElement _adventureIntroProgress;
        private float _adventureIntroDeadline;
        private bool _adventureIntroStarted,_adventureIntroClosing,_adventureIntroFallback;
        #if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebIntroMedia(int prepared,int playing,float seconds);
        #endif

        private string AdventureIntroUrl()
        {
            #if UNITY_WEBGL && !UNITY_EDITOR
            if(Uri.TryCreate(Application.absoluteURL,UriKind.Absolute,out var page))
                return new Uri(page,"/unity/Build/"+AdventureIntroFile).AbsoluteUri;
            return "/unity/Build/"+AdventureIntroFile;
            #elif UNITY_EDITOR
            return new Uri(System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName,"Media",AdventureIntroFile)).AbsoluteUri;
            #else
            return System.IO.Path.Combine(Application.streamingAssetsPath,AdventureIntroFile);
            #endif
        }

        private void ShowAdventureIntro()
        {
            if(_adventureActive || _screen=="adventure-intro")return;
            NightVoice();
            _audio?.StopAll();
            ReleaseFieldScene();
            _screen="adventure-intro";
            _adventureIntroStarted=false;_adventureIntroClosing=false;_adventureIntroFallback=false;
            _root.Clear();_body=null;_menuNav=_menuFooter=_gameNav=null;
            _root.style.flexDirection=FlexDirection.Column;
            _root.style.paddingLeft=_root.style.paddingRight=_root.style.paddingTop=_root.style.paddingBottom=0;
            var stage=new VisualElement();
            stage.style.flexGrow=1;stage.style.minHeight=0;stage.style.backgroundColor=new Color(.025f,.055f,.085f,1);
            stage.style.alignItems=Align.Stretch;
            _root.Add(stage);
            var header=new VisualElement();header.style.flexDirection=FlexDirection.Row;
            header.style.alignItems=Align.Center;header.style.paddingLeft=header.style.paddingRight=10;
            stage.Add(header);
            header.style.backgroundColor=new Color(.016f,.026f,.042f);
            var heading=Text(header,"LOBO / PROLOG",IsCompactDevice?13:18,true,Gold);heading.style.flexGrow=1;heading.style.flexShrink=1;
            _adventureIntroSkip=Action(header,"POMIŃ INTRO",FinishAdventureIntro);_adventureIntroSkip.style.minHeight=44;
            var picture=new Image{scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
            picture.style.flexGrow=1;picture.style.flexShrink=1;picture.style.minHeight=0;picture.style.width=Length.Percent(100);
            stage.Add(picture);
            var foot=new VisualElement();foot.style.paddingLeft=foot.style.paddingRight=12;foot.style.paddingBottom=8;
            foot.style.backgroundColor=new Color(.016f,.026f,.042f);stage.Add(foot);
            var track=new VisualElement();track.style.height=3;track.style.backgroundColor=new Color(.19f,.29f,.33f);foot.Add(track);
            _adventureIntroProgress=new VisualElement();_adventureIntroProgress.style.height=3;_adventureIntroProgress.style.width=Length.Percent(0);_adventureIntroProgress.style.backgroundColor=Gold;track.Add(_adventureIntroProgress);
            _adventureIntroStatus=Text(foot,"Wrocław / godzina 21:15",13,false,Ice);
            var play=Action(foot,"ODTWÓRZ / WZNÓW",()=>{if(_adventureIntroPlayer!=null&&_adventureIntroPlayer.isPrepared)_adventureIntroPlayer.Play();});
            play.style.minHeight=38;
            _adventureIntroTexture=new RenderTexture(720,1280,0,RenderTextureFormat.ARGB32);
            _adventureIntroTexture.Create();
            picture.image=_adventureIntroTexture;
            _adventureIntroDeadline=Time.unscaledTime+10f;
            try
            {
                _adventureIntroPlayer=gameObject.AddComponent<VideoPlayer>();
                _adventureIntroPlayer.playOnAwake=false;
                _adventureIntroPlayer.source=VideoSource.Url;
                _adventureIntroPlayer.url=AdventureIntroUrl();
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
            _adventureIntroStatus.text="Piotr zaginął. Asia i Kluska ruszają na trop.";
            v.Play();
        }
        private void OnAdventureIntroEnded(VideoPlayer v){if(v==_adventureIntroPlayer)FinishAdventureIntro();}
        private void OnAdventureIntroError(VideoPlayer v,string message){if(v==_adventureIntroPlayer)FallbackAdventureIntro();}
        private void FallbackAdventureIntro()
        {
            if(_adventureIntroClosing||_adventureIntroFallback)return;
            _adventureIntroFallback=true;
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
            if(v!=null&&v.isPrepared&&v.length>0&&_adventureIntroProgress!=null)
                _adventureIntroProgress.style.width=Length.Percent(100*Mathf.Clamp01((float)(v.time/v.length)));
            if(!_adventureIntroStarted&&Time.unscaledTime>_adventureIntroDeadline)FallbackAdventureIntro();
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
            EnterAdventure(false);
        }
    }
}
