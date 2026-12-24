using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    // Baked procedural art: generated once, no network requests or per-frame textures.
    public sealed partial class LoboUnityShell
    {
        private GameObject _decor;
        private int _qualityProfile;
        private string _litTheme;
        private Color _keyTint, _lampTint, _ambientTint;
        private float _keyPower = .82f, _lampPower = 1.45f;
        private Material _cityGlass;
        private Texture2D TextureArt(string name, int w, int h, System.Func<int,int,Color> color)
        {
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,true);
            tex.name=name; tex.wrapMode=TextureWrapMode.Repeat; tex.filterMode=FilterMode.Bilinear;
            var data=new Color32[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) data[y*w+x]=color(x,y);
            tex.SetPixels32(data); tex.Apply(true,true); return tex;
        }

        private void TextureDesk(Material floor, Material wood, Material cork, Material paper)
        {
            floor.color=new Color(.27f,.29f,.31f);
            floor.mainTexture=TextureArt("Concrete / scored tiles",128,128,(x,y)=>{
                float n=Mathf.PerlinNoise(x*.11f,y*.11f)*.38f+.25f;
                if(x%64<2||y%64<2)n*=.45f;
                return new Color(n,n,n);
            });
            floor.mainTextureScale=new Vector2(8,8);
            wood.color=new Color(.60f,.39f,.23f);
            wood.mainTexture=TextureArt("Walnut / figured grain",128,128,(x,y)=>{
                float n=.38f+.26f*Mathf.PerlinNoise(x*.34f,y*.035f)+.09f*Mathf.Sin(x*.57f+Mathf.PerlinNoise(x*.03f,y*.04f)*9f);
                return new Color(n,n*.77f,n*.51f);
            });
            wood.SetFloat("_Glossiness",.38f);
            cork.color=new Color(.57f,.36f,.20f);
            cork.mainTexture=TextureArt("Cork / granules",128,128,(x,y)=>{
                float n=.34f+Mathf.PerlinNoise(x*.68f,y*.68f)*.49f; return new Color(n,n*.72f,n*.46f);
            });
            cork.mainTextureScale=new Vector2(5,3);
            paper.mainTexture=TextureArt("Archive paper / foxing",128,128,(x,y)=>{
                float n=.78f+.15f*Mathf.PerlinNoise(x*.06f,y*.06f);
                float edge=Mathf.Min(Mathf.Min(x,127-x),Mathf.Min(y,127-y));
                n*=Mathf.Lerp(.70f,1f,Mathf.Clamp01(edge/9f));
                return new Color(n,n*.96f,n*.83f);
            });
        }

        private Material CityMaterial()
        {
            var m=MakeMaterial(new Color(.37f,.61f,.72f),new Color(.14f,.34f,.48f));
            var tex=TextureArt("Midnight skyline",128,192,(x,y)=>{
                int tower=x/16; int top=48+(tower*47%99);
                float n=Mathf.PerlinNoise(x*.04f,y*.035f);
                if(y>top) return new Color(.035f+n*.04f,.07f+n*.07f,.13f+n*.13f);
                bool window=x%16>2&&x%16<7&&y%12>2&&y%12<7&&((tower*13+y/12*7)%5<3);
                if(window)return new Color(.73f,.48f,.19f);
                return new Color(.035f,.055f,.077f);
            });
            m.mainTexture=tex; m.SetTexture("_EmissionMap",tex); _cityGlass=m; return m;
        }

        private Material ContactPrint(int index)
        {
            var m=MakeMaterial(Color.white,Color.black);
            m.mainTexture=TextureArt("Contact print "+index,64,96,(x,y)=>{
                if(x<3||x>60||y<5||y>91)return new Color(.72f,.67f,.54f);
                float cx=31+(index%3-1)*3, cy=55+index%2*4;
                float nx=(x-cx)/(10f+index%3),ny=(y-cy)/16f;
                bool head=nx*nx+ny*ny<1;
                float width=18f-(y-16)*.30f;
                bool coat=y>12&&y<40&&Mathf.Abs(x-cx)<width;
                bool tie=y>16&&y<36&&Mathf.Abs(x-cx)<2;
                float noise=Mathf.PerlinNoise(x*.32f,y*.28f)*.10f;
                float n=head?.37f+noise:coat?(tie?.67f:.14f)+noise:.55f+noise;
                if(head && y>cy+8 && index%2==0)n=.12f+noise;
                return new Color(n,n*.94f,n*.79f);
            });
            return m;
        }

        private bool LowGraphics => _qualityProfile==1 || (_qualityProfile==0 && IsCompactDevice);

        private void ApplyGraphics()
        {
            bool low=LowGraphics;
            Application.targetFrameRate=low?30:60;
            QualitySettings.shadowDistance=low?12f:34f;
            QualitySettings.antiAliasing=low?0:4;
            if(_keyLight!=null) _keyLight.shadows=low?LightShadows.None:LightShadows.Soft;
            if(_dust!=null){
                var main=_dust.main; main.maxParticles=low?28:112;
                var emission=_dust.emission; emission.rateOverTime=low?2f:8f;
                if(_motionReduced || low) _dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                else if(!_dust.isPlaying)_dust.Play();
            }
        }

        private void DrawMeter(VisualElement parent,string label,int amount,Color fill)
        {
            var row=new VisualElement(); row.style.flexDirection=FlexDirection.Row;
            row.style.alignItems=Align.Center; row.style.marginBottom=6; parent.Add(row);
            var caption=Text(row,label+"  "+Mathf.Clamp(amount,0,100)+"%",13,true,_paper);
            caption.style.width=155;caption.style.flexShrink=0;caption.style.marginBottom=0;
            var track=new VisualElement();track.style.height=7;track.style.flexGrow=1;
            track.style.backgroundColor=new Color(.14f,.17f,.19f);row.Add(track);
            var progress=new VisualElement(); progress.style.height=7;
            progress.style.width=Length.Percent(Mathf.Clamp(amount,0,100));
            progress.style.backgroundColor=fill;track.Add(progress);
        }

        private void DrawGraphicsSettings(VisualElement parent)
        {
            var options=new System.Collections.Generic.List<string>{"Automatyczna","Wydajność / 30 FPS","Filmowa / 60 FPS"};
            var profile=new DropdownField("Jakość sceny 3D",options,Mathf.Clamp(_qualityProfile,0,2));
            profile.RegisterValueChangedCallback(evt=>{
                _qualityProfile=Mathf.Max(0,options.IndexOf(evt.newValue));
                PlayerPrefs.SetInt("lobo.graphics",_qualityProfile); PlayerPrefs.Save(); ApplyGraphics();
            });
            parent.Add(profile);
            Text(parent,"Wydajność ogranicza cienie, antyaliasing i cząsteczki. Filmowa zwiększa jakość; liczba FPS zależy od urządzenia.",13,false,_muted);
        }

        private void UpdateThemeLighting()
        {
            if(_keyLight==null||_lampLight==null)return;
            if(_litTheme!=_theme) {
                _litTheme=_theme;
                // Separate cold fill and warm practical light for every setting.
                switch(_theme){
                    case "prl": SetPalette(new Color(.65f,.73f,.70f),new Color(1f,.66f,.31f));break;
                    case "classic":SetPalette(new Color(.66f,.74f,.95f),new Color(1f,.72f,.38f));break;
                    case "spy":SetPalette(new Color(.31f,.70f,.76f),new Color(.98f,.38f,.20f));break;
                    case "wesele":SetPalette(new Color(.76f,.58f,.8f),new Color(1f,.81f,.5f));break;
                    case "biuro":SetPalette(new Color(.57f,.82f,.91f),new Color(.91f,.93f,.74f));break;
                    case "rod":SetPalette(new Color(.47f,.71f,.49f),new Color(.93f,.68f,.32f));break;
                    case "hotel":SetPalette(new Color(.53f,.49f,.78f),new Color(1f,.73f,.39f));break;
                    case "horror":SetPalette(new Color(.33f,.49f,.61f),new Color(.85f,.18f,.12f));break;
                    case "occult":SetPalette(new Color(.49f,.38f,.82f),new Color(.88f,.30f,.50f));break;
                    case "scifi":SetPalette(new Color(.35f,.83f,1f),new Color(.55f,1f,.86f));break;
                    case "cyber":SetPalette(new Color(.24f,.75f,1f),new Color(1f,.25f,.66f));break;
                    case "fantasy":SetPalette(new Color(.47f,.73f,.57f),new Color(1f,.80f,.37f));break;
                    default:SetPalette(new Color(.64f,.72f,.86f),new Color(1f,.55f,.22f));break;
                }
            }
            float threat=_screen=="game"?Mathf.Clamp01((_heat+_suspicion)/200f):0f;
            _keyLight.color=Color.Lerp(_keyTint,new Color(.84f,.30f,.24f),threat*.34f);
            _lampLight.color=Color.Lerp(_lampTint,new Color(1f,.24f,.13f),threat*.48f);
            float t=Time.unscaledTime;
            _keyLight.intensity=_keyPower+(_motionReduced?0:Mathf.Sin(t*.63f)*.035f);
            _lampLight.intensity=_lampPower+(_motionReduced?0:Mathf.PerlinNoise(_flickerSeed,t*1.7f)*.14f);
        }

        private void SetPalette(Color key,Color lamp)
        {
            _keyTint=key; _lampTint=lamp; _ambientTint=Color.Lerp(new Color(.09f,.10f,.13f),key,.13f);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=_ambientTint;
            if(_cityGlass!=null)_cityGlass.SetColor("_EmissionColor",key*.38f);
        }

        private void CameraComposition(out Vector3 eye,out Vector3 focus)
        {
            if(_screen=="menu"){eye=new Vector3(3.75f,2.45f,-5.3f);focus=new Vector3(-1.6f,2.25f,1.8f);return;}
            if(_screen=="finale"){eye=new Vector3(0,3.8f,-7.2f);focus=new Vector3(0,2.8f,2.7f);return;}
            switch(_fileTab){
                case 1:eye=new Vector3(-2.8f,3.5f,-5.8f);focus=new Vector3(-.9f,3.4f,2.8f);break;
                case 2:eye=new Vector3(2.8f,2.65f,-5.8f);focus=new Vector3(.4f,3.3f,2.8f);break;
                case 3:eye=new Vector3(-.8f,3.25f,-5.1f);focus=new Vector3(.2f,3.4f,2.8f);break;
                case 4:eye=new Vector3(.7f,3.5f,-6.8f);focus=new Vector3(0,2.8f,2.7f);break;
                default:eye=new Vector3(-1.3f,2.75f,-6.5f);focus=new Vector3(.3f,2.8f,2f);break;
            }
        }
    }
}
