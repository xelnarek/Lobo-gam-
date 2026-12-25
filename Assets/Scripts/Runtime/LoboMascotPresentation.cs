using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private Button _mascotBadge;
        private Label _mascotCaption;
        private int _mascotTip;
        private const string MascotGreeting="Komisarz Kapibara melduje gotowość. Dobra kawa nie jest dowodem, ale pomaga czytać akta.";
        private static readonly string[] MascotTips={MascotGreeting,"Najpierw dowody, potem podejrzenia. Pieczątka nie jest dowodem.","Nie każda teoria potrzebuje czerwonej nitki. Czasem wystarczy kawa."};

        // An intentional character dossier in the title card, not an animal on
        // top of the evidence. No world-space positioning or floating overlay.
        private void DrawMascotBadge(VisualElement row,VisualElement card)
        {
            if(!_showMascot||_page!=NightPage.Home)return;
            var portrait=Resources.Load<Texture2D>("Art/Office/capybara_portrait");
            if(portrait==null)return;
            float size=ShortNight?60:76;
            var badge=NightButton(row,"",()=>{
                string line=MascotTips[_mascotTip++%MascotTips.Length];
                _mascotCaption.text=line;
                _mascotCaption.style.display=DisplayStyle.Flex;
                if(line==MascotGreeting){
                    NightVoice();
                    if(NarrationAllowed())_tts?.TryPlayPreparedClip("Narration/Mascot/greeting",line,_narrationVolume,_settings.speechRate);
                }
            });
            badge.tooltip="Komisarz Kapibara / wskazówki i komentarze";
            badge.style.flexGrow=0;badge.style.flexShrink=0;
            badge.style.width=size;badge.style.height=size+13;
            badge.style.paddingLeft=badge.style.paddingRight=3;
            badge.style.paddingTop=badge.style.paddingBottom=3;
            badge.style.backgroundColor=new Color(.065f,.105f,.14f,1);
            badge.style.borderLeftWidth=badge.style.borderRightWidth=badge.style.borderTopWidth=badge.style.borderBottomWidth=1;
            badge.style.borderLeftColor=badge.style.borderRightColor=badge.style.borderTopColor=badge.style.borderBottomColor=Gold;
            var photo=new Image{image=portrait,scaleMode=ScaleMode.ScaleAndCrop,pickingMode=PickingMode.Ignore};
            photo.style.width=Length.Percent(100);photo.style.flexGrow=1;photo.style.flexShrink=1;
            photo.style.minHeight=32;
            badge.Add(photo);
            var name=new Label("KAPIBARA"){pickingMode=PickingMode.Ignore};
            name.style.fontSize=ShortNight?8:9;name.style.color=Ice;
            name.style.unityTextAlign=TextAnchor.MiddleCenter;
            name.style.marginTop=2;name.style.marginBottom=0;
            badge.Add(name);
            _mascotBadge=badge;
            _mascotCaption=NightText(card,"",12,Ice);
            _mascotCaption.style.display=DisplayStyle.None;
        }
    }
}
