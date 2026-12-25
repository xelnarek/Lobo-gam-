using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    // Office models are imported CC0 assets, not an externally loaded WebGL dependency.
    // The fold-out menu and case signals share the same visual language as the desk.
    public sealed partial class LoboUnityShell
    {
        private Texture2D _officeLeather;
        private Material _officeSignalMaterial;
        private Material _monitorScanMaterial;
        private GameObject _monitorScanLine;
        private float _officeSignal;
        private string _lastCinematicKey = "";
        private string _lastCaseSignalKey = "";
        private string _narrationCase = "", _narrationText = "", _narrationResource = "";
        private float _narrationVolume = .9f;
        private bool _narrationIsCommon;
        private string CommonCueText(string cue)
        {
            switch(cue) {
                case "desk-open": return "Akta na biurku. Zacznij od pierwszego tropu.";
                case "interview-ready": return "Świadek jest gotowy. Otwórz protokół, kiedy będziesz gotów.";
                case "case-update": return "Coś się zmieniło. Sprawdź najnowszą notatkę.";
                case "report-ready": return "Czas połączyć fakty. Werdykt należy do ciebie.";
                case "board-pin": return "Nowa czerwona nić na tablicy. Zobacz, czy domyka alibi.";
                case "lab-hit": return "Laboratorium wykryło zbieżność czasową. Przyjrzyj się aktom.";
                case "dispatch-0217": return "Połączenie z godziny drugiej siedemnaście. Zapisz szczegóły.";
                case "witness-cracked": return "Świadek traci spójność. Wykorzystaj to przy konfrontacji.";
                default:return "";
            }
        }

        private bool TryCommonCue(string cue)
        {
            if(_tts==null || _caseData==null || _showSecret || _ballotOpen || !UsesVercelNarration()
                || !NarrationAllowed())return false;
            string line=CommonCueText(cue),resource=LoboClientRules.NarrationCue("Common",cue);
            if(string.IsNullOrEmpty(line)||!_tts.TryPlayPreparedClip(resource,line,_narrationVolume,_settings.speechRate))return false;
            _narrationCase=_caseData.gameId;
            _narrationText=line;_narrationResource=resource;_narrationIsCommon=true;
            return true;
        }

        private bool UsesVercelNarration()
        {
            return LoboNarrationPolicy.PreparedOnly(_api?.ApiBaseUrl,IsVercelArchiveCase());
        }

        private bool NarrationAllowed() => LoboNarrationPolicy.CanPlay(_settings.audioEnabled,_settings.subtitlesOnly,
            _showSecret,_ballotOpen,_mode=="solo_interrogate" && _interrogationDeadline>=0);

        private void DrawNarrationControls(VisualElement parent)
        {
            if(_caseData==null || _showSecret || _ballotOpen)return;
            bool vercel=UsesVercelNarration();
            bool prepared=_narrationCase==_caseData.gameId && _tts!=null && _tts.HasPreparedClip(_narrationResource,_narrationText);
            // The current public line is replayable on any tab, not just Akta.
            if(vercel && !prepared && (string.IsNullOrWhiteSpace(_narrationText)||_narrationCase!=_caseData.gameId))return;
            if(!vercel && string.IsNullOrWhiteSpace(_narrationText))return;
            var panel=new VisualElement();
            panel.style.flexDirection=FlexDirection.Row;
            panel.style.flexWrap=Wrap.Wrap;
            panel.style.alignItems=Align.Center;
            panel.style.marginBottom=5;
            panel.style.paddingLeft=6;panel.style.paddingRight=6;
            panel.style.backgroundColor=new Color(.025f,.045f,.055f,.9f);
            parent.Add(panel);
            bool voiceActive=NarrationAllowed();
            Text(panel,prepared?(_narrationIsCommon?"KOMUNIKAT CENTRALI · PL":"NAGRANA NARRACJA · PL"):(vercel?"NAPISY  /  GŁOS URZĄDZENIA · PL":(voiceActive?"LEKTOR POLSKI · PL":"LEKTOR WYCISZONY · PL")),11,true,_muted);
            if((prepared && _narrationIsCommon) || (!vercel && !string.IsNullOrWhiteSpace(_narrationText)))
            {
                string preview=_narrationText.Length>130?_narrationText.Substring(0,127)+"...":_narrationText;
                Text(panel,preview,13,false,_paper);
            }
            if(vercel && !prepared && !string.IsNullOrWhiteSpace(_narrationText) && _narrationCase==_caseData.gameId)
            {
                var transcript=new Foldout { text="Pokaż tekst narracji (PL)", value=false };
                transcript.style.flexBasis=Length.Percent(100);
                Text(transcript,_narrationText,13,false,_paper);
                panel.Add(transcript);
            }
            if(_tts!=null && (prepared || !vercel || (_mode!="pass_play" && !string.IsNullOrWhiteSpace(_narrationText) && _caseData.gameId==_narrationCase)))
            {
                var replay=Action(panel,"ODTWÓRZ LEKTORA",ReplayCurrentNarration);
                replay.style.minHeight=44;
                replay.SetEnabled(voiceActive);
                Action(panel,voiceActive?"TYLKO NAPISY":"WŁĄCZ LEKTORA",()=>{
                    if(voiceActive){_settings.subtitlesOnly=true;_tts.Stop();NightVoice();}
                    else {_settings.audioEnabled=true;_settings.subtitlesOnly=false;PlayerPrefs.SetInt("lobo.voice",1);}
                    PlayerPrefs.SetInt("lobo.captions",_settings.subtitlesOnly?1:0);
                    PlayerPrefs.Save();
                    if(!_settings.subtitlesOnly)ReplayCurrentNarration();
                    if(_screen=="finale")ShowFinale(); else ShowGame();
                }).style.minHeight=36;
            }
        }

        private Texture2D OfficeLeather()
            => _officeLeather != null ? _officeLeather : (_officeLeather=Resources.Load<Texture2D>("Art/Office/leather"));

        private void LeatherPanel(VisualElement panel, float opacity)
        {
            var leather=OfficeLeather();
            if(leather==null) return;
            panel.style.backgroundImage=Background.FromTexture2D(leather);
            // Preserve readable contrast while sharing the office's tangible materials.
            panel.style.unityBackgroundImageTintColor=new Color(.18f,.22f,.24f,Mathf.Clamp01(opacity));
        }

        private GameObject ImportOfficeProp(string name,string asset,Vector3 anchor,float height,float yaw,Color tint)
        {
            GameObject prefab = Resources.Load<GameObject>("Art/Office/"+asset);
            Texture2D albedo = Resources.Load<Texture2D>("Art/Office/"+asset+"_diffuse");
            if(prefab==null || albedo==null) return null;
            var instance=Instantiate(prefab,_decor.transform);
            instance.name=name;instance.transform.localPosition=Vector3.zero;
            instance.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var renders=instance.GetComponentsInChildren<Renderer>(true);
            if(renders.Length==0){Destroy(instance);return null;}
            var mat=MakeMaterial(tint,Color.black);
            mat.mainTexture=albedo;
            mat.SetFloat("_Glossiness",.28f);
            foreach(var renderer in renders) {
                var slots=renderer.sharedMaterials;
                var meshFilter=renderer.GetComponent<MeshFilter>();
                int submeshes=meshFilter!=null&&meshFilter.sharedMesh!=null?meshFilter.sharedMesh.subMeshCount:1;
                if(slots.Length!=submeshes)slots=new Material[Mathf.Max(1,submeshes)];
                for(int i=0;i<slots.Length;i++)slots[i]=mat;
                renderer.sharedMaterials=slots;
            }
            foreach(var collider in instance.GetComponentsInChildren<Collider>(true)) {
                collider.enabled=false; Destroy(collider);
            }
            foreach(var animator in instance.GetComponentsInChildren<Animator>(true)) animator.enabled=false;
            Bounds GetBounds() {
                Bounds bounds=renders[0].bounds;
                for(int i=1;i<renders.Length;i++)bounds.Encapsulate(renders[i].bounds);
                return bounds;
            }
            var b=GetBounds();
            if(b.size.y<.001f || float.IsNaN(b.size.y)){Destroy(instance);Destroy(mat);return null;}
            instance.transform.localScale*=height/b.size.y;
            b=GetBounds();
            instance.transform.position += anchor - new Vector3(b.center.x,b.min.y,b.center.z);
            return instance;
        }

        private void BuildCinematicOfficeProps(Material brass, Material paper, Material wood)
        {
            ImportOfficeProp("Skanowane krzesło przesłuchań","chair",new Vector3(-3.28f,0f,-2.14f),1.2f,-20,new Color(.66f,.66f,.61f));
            var tv=ImportOfficeProp("Monitor centrali CRT","television",new Vector3(2.64f,.88f,1.58f),.78f,-13,new Color(.87f,.82f,.72f));
            if(tv==null) {
                var casing=CreateBlock("Receiver casing",new Vector3(2.64f,1.2f,1.58f),new Vector3(.9f,.62f,.6f),wood);
                casing.AddComponent<BoxCollider>();
                TagProp(casing,"monitor","Monitor centrali: sprawdź sygnał sprawy i ostatni zwrot.");
                CreateBlock("Receiver display",new Vector3(2.64f,1.22f,1.26f),new Vector3(.76f,.47f,.03f),paper);
            } else {
                var monitorHit=new GameObject("LOBO Prop MonitorHit");
                monitorHit.transform.SetParent(_decor.transform,false);
                monitorHit.transform.position=new Vector3(2.64f,1.27f,1.58f);
                monitorHit.transform.rotation=Quaternion.Euler(0,-13,0);
                monitorHit.AddComponent<BoxCollider>().size=new Vector3(.95f,.78f,.68f);
                TagProp(monitorHit,"monitor","Monitor centrali: sprawdź sygnał sprawy i ostatni zwrot.");
            }
            // A restrained moving CRT scan line gives the 3D office a living control-room backdrop.
            _monitorScanMaterial = MakeMaterial(new Color(.22f,.72f,.55f), new Color(.08f,.42f,.27f));
            _monitorScanLine = CreateBlock("Animated CRT scan line",
                new Vector3(2.64f,1.04f,1.235f), new Vector3(.68f,.012f,.012f), _monitorScanMaterial);
            _monitorScanLine.transform.rotation = Quaternion.Euler(0f,-13f,0f);

            // Small physical indicator beside the CRT, not a distracting full-screen flash.
            var signalBase=CreateBlock("Central signal housing",new Vector3(1.95f,.97f,1.4f),new Vector3(.34f,.16f,.24f),brass);
            _officeSignalMaterial=MakeMaterial(new Color(.3f,.7f,.44f),new Color(.14f,.38f,.21f));
            CreateBlock("Central signal indicator",signalBase.transform.position+new Vector3(0,.01f,-.127f),new Vector3(.23f,.075f,.014f),_officeSignalMaterial);
        }

        private void UpdateOfficeSignal()
        {
            if(_officeSignalMaterial==null)return;
            int level=_screen=="game"?LoboClientRules.CaseSignalLevel(_heat,_suspicion,_hardcoreFailed):0;
            Color target=level==2?new Color(.96f,.32f,.22f):level==1?new Color(.94f,.66f,.25f):new Color(.33f,.78f,.51f);
            // No rapid blink. A short fade on public actions, steady in reduced-motion mode.
            float glow=_motionReduced?1f:Mathf.Lerp(.68f,1.35f,_officeSignal);
            _officeSignalMaterial.color=target;
            _officeSignalMaterial.SetColor("_EmissionColor",target*glow);
            if(!_motionReduced)_officeSignal=Mathf.MoveTowards(_officeSignal,0,Time.unscaledDeltaTime*1.6f);
            else _officeSignal=0;

            if (_monitorScanLine != null)
            {
                float scan = _motionReduced ? .5f : Mathf.Repeat(Time.unscaledTime * .16f, 1f);
                Vector3 p = _monitorScanLine.transform.position;
                p.y = 1.02f + scan * .39f;
                _monitorScanLine.transform.position = p;
                if (_monitorScanMaterial != null)
                {
                    float scanGlow = _motionReduced ? .55f : .45f + Mathf.Sin(Time.unscaledTime * 1.4f) * .08f;
                    _monitorScanMaterial.SetColor("_EmissionColor", new Color(.08f,.42f,.27f) * scanGlow);
                }
            }
        }

        private void CinematicReveal(VisualElement element,string key,bool rail=false)
        {
            if(_motionReduced || string.Equals(_lastCinematicKey,key,StringComparison.Ordinal))return;
            _lastCinematicKey=key;
            float started=Time.unscaledTime;
            if(rail)element.style.width=Length.Percent(0);
            else element.style.opacity=.78f;
            IVisualElementScheduledItem schedule=null;
            schedule=element.schedule.Execute(()=>{
                float t=LoboClientRules.PresentationProgress(Time.unscaledTime-started,.34f,_motionReduced);
                if(rail)element.style.width=Length.Percent(100*t);
                else
                {
                    element.style.opacity=.78f+.22f*t;
                    element.style.translate=new Translate(0,12*(1-t),0);
                }
                if(t>=1f)schedule?.Pause();
            }).Every(25);
        }

        private void DecorateNavigationButton(Button button,string title,string icon,Color ink)
        {
            button.text="";
            button.tooltip=title;
            button.style.flexDirection=FlexDirection.Column;
            button.style.alignItems=Align.Center;
            button.style.justifyContent=Justify.Center;
            button.style.minHeight=IsCompactDevice?50:57;
            button.style.paddingTop=4;button.style.paddingBottom=4;
            var glyph=new Image{image=LoboIcons.GetCategoryIcon(icon),scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
            glyph.style.width=glyph.style.height=IsCompactDevice?20:24;
            glyph.style.flexShrink=0;glyph.style.marginBottom=2;
            button.Add(glyph);
            var label=new Label(title){pickingMode=PickingMode.Ignore};
            label.style.fontSize=IsCompactDevice?11:13;
            label.style.unityFontStyleAndWeight=FontStyle.Bold;
            label.style.unityTextAlign=TextAnchor.MiddleCenter;
            label.style.whiteSpace=WhiteSpace.Normal;
            label.style.color=ink;
            label.style.marginTop=label.style.marginBottom=0;
            button.Add(label);
        }

        private void EnterOfficeTour(int view)
        {
            if(_busy||_showSecret||_ballotOpen||_tourButton==null)return;
            _tour=true;_view=view;FrameOffice();
        }

        private void DrawOfficeStations(VisualElement parent)
        {
            var card=Surface(parent,"Biuro śledcze · widok na żywo");
            LeatherPanel(card,.26f);
            var row=new VisualElement();
            row.style.flexDirection=FlexDirection.Row;
            row.style.flexWrap=Wrap.Wrap;
            card.Add(row);
            string[] labels={"TELEFON","LAB","TABLICA","MONITOR"};
            string[] icons={"telefon","butelka","zdjecie","dysk"};
            int[] views={1,2,3,4};
            for(int i=0;i<labels.Length;i++){
                int view=views[i];
                var b=Action(row,labels[i],()=>EnterOfficeTour(view));
                b.style.flexShrink=0;
                b.style.minWidth=0;
                DecorateNavigationButton(b,labels[i],icons[i],_paper);
            }
            row.RegisterCallback<GeometryChangedEvent>(evt=>{
                int n=evt.newRect.width>=300?4:2;
                float w=LoboClientRules.NavigationCellWidth(evt.newRect.width,n,4);
                for(int i=0;i<row.childCount;i++){
                    row[i].style.width=w;
                    row[i].style.marginRight=i%n==n-1?0:4;
                }
            });
            Text(card,"Zajrzyj do stanowiska. Powrót do menu zachowuje wybrany tryb i świat.",13,false,_muted);
        }

        private void DrawCaseSignal(VisualElement parent)
        {
            if(_caseData==null || _showSecret || _ballotOpen) return;
            int level=LoboClientRules.CaseSignalLevel(_heat,_suspicion,_hardcoreFailed);
            Color tone=level==2?new Color(.98f,.4f,.3f):level==1?new Color(.98f,.72f,.35f):new Color(.44f,.83f,.64f);
            var band=new VisualElement();
            band.style.backgroundColor=new Color(.055f,.085f,.096f,.96f);
            band.style.borderLeftWidth=3;band.style.borderLeftColor=tone;
            band.style.paddingLeft=10;band.style.paddingRight=10;
            band.style.paddingTop=5;band.style.paddingBottom=5;band.style.marginBottom=6;
            parent.Add(band);
            var line=new VisualElement();line.style.flexDirection=FlexDirection.Row;line.style.flexWrap=Wrap.Wrap;line.style.justifyContent=Justify.SpaceBetween;band.Add(line);
            Text(line,_busy?"CENTRALA · ODBIÓR":level==2?"ALARM · WYSOKIE NAPIĘCIE":level==1?"CZUJNOŚĆ · ROSNĄCE NAPIĘCIE":"CENTRALA · AKTA AKTYWNE",13,true,tone);
            // Only public counts; no verdict judgement, private role or ballot disclosure.
            Text(line,"R "+_round+" · AKCJE "+_actionsRemaining+" · "+UsableEvidenceCount()+" TROPÓW",12,true,_muted);
            var rail=new VisualElement();
            rail.style.height=2;rail.style.width=Length.Percent(100);rail.style.backgroundColor=tone;band.Add(rail);
            string key=_caseData.gameId+"|"+_fileTab+"|"+_round+"|"+_actionsRemaining+"|"+_actionNotes.Count+"|"+_busy;
            if(!string.Equals(_lastCaseSignalKey,key,StringComparison.Ordinal)){
                _lastCaseSignalKey=key;
                _officeSignal=1f;
                CinematicReveal(rail,"case|"+key,true);
            }
        }
    }
}
