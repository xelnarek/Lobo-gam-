using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private GameObject _nightMascot;
        private Label _mascotCaption;
        private int _mascotTip;
        private const string MascotGreeting="Komisarz Kapibara melduje gotowość. Dobra kawa nie jest dowodem, ale pomaga czytać akta.";
        private static readonly string[] MascotTips={MascotGreeting,"Najpierw dowody, potem podejrzenia. Pieczątka nie jest dowodem.","Nie każda teoria potrzebuje czerwonej nitki. Czasem wystarczy kawa."};

        private void BuildNightMascot()
        {
            var prefab=Resources.Load<GameObject>("Art/Office/capybara");
            if(prefab==null || _fieldRoot==null)return;
            var pivot=new GameObject("Komisarz Kapibara / CC0");
            pivot.transform.SetParent(_fieldRoot.transform,false);
            var model=Instantiate(prefab,pivot.transform);
            model.transform.localPosition=Vector3.zero;
            model.transform.localRotation=Quaternion.identity;
            var renderers=model.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length==0){Destroy(pivot);return;}
            var brown=FieldMaterial(new Color(.60f,.34f,.18f),Color.black);
            var dark=FieldMaterial(new Color(.13f,.095f,.07f),Color.black);
            foreach(var r in renderers){
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++){
                    string label=(r.name+" "+(slots[i]!=null?slots[i].name:"")).ToLowerInvariant();
                    slots[i]=label.Contains("dark")||label.Contains("eye")||label.Contains("black")?dark:brown;
                }
                r.sharedMaterials=slots;
            }
            Bounds BoundsForModel(){
                Bounds b=renderers[0].bounds;
                for(int i=1;i<renderers.Length;i++)b.Encapsulate(renderers[i].bounds);
                return b;
            }
            var bounds=BoundsForModel();
            float size=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
            if(!(size>.001f)||float.IsInfinity(size)){Destroy(pivot);return;}
            model.transform.localScale*=1.8f/size;
            bounds=BoundsForModel();
            model.transform.position+=pivot.transform.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            _nightMascot=pivot;
            pivot.SetActive(false);
        }

        private void UpdateNightMascot(float time)
        {
            if(_nightMascot==null)return;
            bool show=_page==NightPage.Home && _showMascot;
            if(_nightMascot.activeSelf!=show)_nightMascot.SetActive(show);
            if(!show)return;
            var surface=new Plane(Vector3.up,_fieldRoot.transform.position+Vector3.up*.025f);
            var ray=_office.ViewportPointToRay(new Vector3(WideNight?.79f:.54f,WideNight?.40f:.77f,0));
            if(surface.Raycast(ray,out float distance)){
                var pos=_fieldRoot.transform.InverseTransformPoint(ray.GetPoint(distance));
                _nightMascot.transform.localPosition=new Vector3(Mathf.Clamp(pos.x,-4.8f,4.8f),.025f,Mathf.Clamp(pos.z,-3.9f,3.8f));
            }
            _nightMascot.transform.localRotation=Quaternion.Euler(0,WideNight?(-32+Mathf.Sin(time*.85f)*8):(25+Mathf.Sin(time*.85f)*8),0);
            _nightMascot.transform.localScale=Vector3.one*(1+Mathf.Sin(time*1.6f)*.018f);
        }

        private void DrawMascotOverlay()
        {
            if(!_showMascot||_nightMascot==null)return;
            var panel=new VisualElement();
            panel.style.position=Position.Absolute;panel.style.top=12;panel.style.right=12;
            panel.style.width=Mathf.Min(240,NW*.57f);panel.style.paddingLeft=6;panel.style.paddingRight=6;
            panel.style.backgroundColor=new Color(.025f,.045f,.055f,.84f);
            _root.Add(panel);
            NightButton(panel,"Komisarz Kapibara",()=>{
                string line=MascotTips[_mascotTip++%MascotTips.Length];
                _mascotCaption.text=line;_mascotCaption.style.display=DisplayStyle.Flex;
                if(line==MascotGreeting){
                    NightVoice();
                    if(NarrationAllowed())_tts?.TryPlayPreparedClip("Narration/Mascot/greeting",line,_narrationVolume,_settings.speechRate);
                }
            });
            _mascotCaption=NightText(panel,"",13,Ice);_mascotCaption.style.display=DisplayStyle.None;
        }
    }
}
