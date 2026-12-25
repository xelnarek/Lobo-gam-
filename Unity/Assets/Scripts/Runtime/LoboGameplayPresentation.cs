using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private VisualElement _interrogationTimerFill;
        private VisualElement _gameNav;
        private Label _privateVoteTimerLabel;
        private VisualElement _privateVoteTimerFill;

        private void SwitchGameTab(int index)
        {
            if (_busy || _showSecret || _ballotOpen || !LoboClientRules.ModeTabs(_mode).Contains(index)) return;
            _fileTab = Mathf.Clamp(index, 0, 5);if(_collapseOnSelect)_gameNavCollapsed=true;
            NightVoice();
            if(_fileTab==2)TryCommonCue("interview-ready");
            if(_fileTab==5)TryCommonCue("report-ready");
            SaveCurrentProgress();
            ShowGame();
        }

        private void DrawGameNavigation()
        {
            if(_gameNavCollapsed){_gameNav=null;FrameOffice();return;}
            var bar=new VisualElement();_gameNav=bar;
            bar.style.flexDirection=FlexDirection.Row;bar.style.flexWrap=Wrap.Wrap;bar.style.flexShrink=0;
            bar.style.alignSelf=Align.Center;bar.style.width=Length.Percent(100);bar.style.maxWidth=1040;
            bar.style.backgroundColor=Ink;bar.style.marginBottom=5;bar.style.paddingLeft=2;bar.style.paddingRight=2;
            string[] labels={_mode=="solo_action"?"Akcja":_mode=="solo_interrogate"?"Runda":_mode=="pass_play"?"Drużyna":"Akta","Dowody","Świadkowie","Lab","Notatki","Raport"};
            string[] icons={"folder","map","user","adjustments-horizontal","database","settings"};
            int[] tabs=LoboClientRules.ModeTabs(_mode);var buttons=new Button[tabs.Length];
            for(int i=0;i<tabs.Length;i++){
                int current=tabs[i];var button=ControlButton(bar,labels[current],()=>SwitchGameTab(current),current==_fileTab,icons[current]);
                button.style.minHeight=48;button.style.flexGrow=0;button.style.flexShrink=0;button.style.marginLeft=0;button.style.marginTop=1;button.style.marginBottom=1;
                buttons[i]=button;
            }
            bar.RegisterCallback<GeometryChangedEvent>(evt=>{
                int columns=Math.Min(tabs.Length,LoboClientRules.MenuNavigationColumns(evt.newRect.width));
                float width=LoboClientRules.NavigationCellWidth(evt.newRect.width-4,columns,4);
                for(int i=0;i<buttons.Length;i++){buttons[i].style.width=width;buttons[i].style.marginRight=i%columns==columns-1?0:4;}
            });
            _root.Insert(_root.IndexOf(_body), bar); FrameOffice();
        }

        private VisualElement AddProgress(VisualElement parent, string label, int complete, int total, Color color)
        {
            Text(parent,label,13,true,color);
            var track = new VisualElement();
            track.style.height = 9; track.style.marginBottom = 9;
            track.style.backgroundColor = new Color(.14f,.18f,.21f);
            track.style.borderTopLeftRadius = track.style.borderTopRightRadius = track.style.borderBottomLeftRadius = track.style.borderBottomRightRadius = 4;
            track.style.overflow = Overflow.Hidden;
            var fill = new VisualElement();
            fill.style.height = Length.Percent(100);
            fill.style.width = Length.Percent(LoboClientRules.ProgressPercent(complete,total));
            fill.style.backgroundColor = color;
            track.Add(fill); parent.Add(track);
            return fill;
        }

        private void DrawModeProgress(VisualElement parent)
        {
            int done, total, target;
            string title, instruction, next;
            Color accent = _amber;
            LoboMissionStep step=CurrentMissionStep();
            switch (_mode)
            {
                case "solo_action":
                    title = "AKCJA TERENOWA";
                    done = _actionSceneIndex; total = _caseData?.actionScenes?.Length ?? 0;
                    target = CanFinalizeCurrentMode() ? 5 : 0;
                    instruction = _suspicion >= 95 ? "Przykrywka spalona. Złóż raport." : "Wybierz taktykę. Obserwuj nerwy i podejrzenia; każda decyzja ma konsekwencje.";
                    next = target == 5 ? "RAPORT" : "SCENA TERENOWA"; accent = Color.Lerp(_amber,new Color(1f,.42f,.25f),.42f);
                    break;
                case "solo_interrogate":
                    title = NoRoundClock?"PRZESŁUCHANIE":"PRZESŁUCHANIE NA CZAS";
                    done = _interrogationRoundIndex; total = InterrogationTotal;
                    target = CanFinalizeCurrentMode() ? 5 : 0;
                    instruction = "Przeczytaj trop i wybierz sprzeczne zeznanie. Ocenę poznasz dopiero w raporcie.";
                    next = target == 5 ? "RAPORT" : "RUNDA PRZESŁUCHANIA"; accent = new Color(.48f,.88f,.95f);
                    break;
                case "pass_play":
                    total = _seats.Count;
                    int roles = _seats.Count(s=>s.IsRevealed);
                    bool ready = LoboClientRules.CanStartPrivateVoting(total,roles);
                    title = ready ? "TAJNE GŁOSOWANIE" : "ODPRAWA DRUŻYNY";
                    done = ready ? _currentVoterIndex : roles;
                    target = ready && done>=total ? 5 : 0;
                    instruction = ready ? "Przekazuj urządzenie kolejno. Każdy głos jest zapieczętowany przed oddaniem telefonu." : "Każda osoba musi przeczytać własną kopertę przed głosowaniem.";
                    next = target == 5 ? "URNA" : "DRUŻYNA"; accent = new Color(.61f,.9f,.73f);
                    break;
                default:
                    title = "ŚLEDZTWO NOIR";
                    done = UsableEvidenceCount(); total = _caseData?.evidence?.Length ?? 0;
                    target = MissionTarget(step);
                    instruction = step==LoboMissionStep.Field ? "Zabezpiecz dowód w rekonstrukcji 3D. Koszt: jedna czynność." :
                        step==LoboMissionStep.Witness ? "Wybierz świadka i sprawdź jego alibi." :
                        step==LoboMissionStep.Lab ? "Porównaj dowód z innym tropem lub zeznaniem." :
                        step==LoboMissionStep.Board ? "Połącz tropy, zanim wybierzesz hipotezę." :
                        "Możesz złożyć raport albo nadal badać dostępne tropy.";
                    next = MissionLabel(step);
                    break;
            }
            var mode = new VisualElement();
            mode.style.paddingTop = 9; mode.style.paddingBottom = 7; mode.style.paddingLeft = 10; mode.style.paddingRight = 10;
            mode.style.borderLeftWidth = 3; mode.style.borderLeftColor = accent;
            mode.style.backgroundColor = new Color(.025f,.039f,.048f,.8f);
            parent.Add(mode);
            Text(mode,title,15,true,accent);
            AddProgress(mode, done + " / " + total + (_mode == "solo_noir" ? " dowodów" : " ukończone"),done,total,accent);
            if (_fileTab == 0 || _fileTab == 5) Text(mode,instruction,13,false,_paper);
            if(_fileTab==0&&!_busy&&_contextHelp)DrawModeVoice(mode,_mode);
            Text(mode,LoboDirector.Dispatch(step),11,false,_muted);
            if (_fileTab != target && !_busy && !_hardcoreFailed)
                Action(mode,"→ " + next,()=>{ if(_mode=="solo_noir") NavigateMissionStep(step); else SwitchGameTab(target); },true);
        }

        private void DrawModeVoice(VisualElement parent,string mode)
        {
            string line=LoboClientRules.ModeGuideText(mode),path=LoboClientRules.ModeGuideResource(mode);
            if(_tts==null||string.IsNullOrEmpty(line)||!_tts.HasPreparedClip(path,line))return;
            ControlButton(parent,"ODSŁUCHAJ ZASADY / PL",()=>{
                if(!NarrationAllowed()||(mode=="online"&&_onlineEnvelopeOpen))return;
                NightVoice();_tts.TryPlayPreparedClip(path,line,_narrationVolume,_settings.speechRate);
            },false,"microphone").SetEnabled(NarrationAllowed()&&(mode!="online"||!_onlineEnvelopeOpen));
            var captions=new Foldout{text="Zasady / tekst nagrania",value=false};Text(captions,line,13,false,_paper);parent.Add(captions);
        }

        private LoboMissionStep CurrentMissionStep() => LoboDirector.Next(_mode,CanFinalizeCurrentMode(),
            _hardcoreFailed,_actionsRemaining,UsableEvidenceCount(),!string.IsNullOrEmpty(_selectedSuspectId),
            _labComparisonsDone,_boardThreads.Count);

        private static int MissionTarget(LoboMissionStep step)
        {
            switch(step) {
                case LoboMissionStep.Field: return 1;
                case LoboMissionStep.Witness: return 2;
                case LoboMissionStep.Lab: return 3;
                case LoboMissionStep.Board: return 4;
                case LoboMissionStep.Verdict: return 5;
                default: return 0;
            }
        }

        private static string MissionLabel(LoboMissionStep step)
        {
            switch(step) {
                case LoboMissionStep.Field: return "TEREN 3D";
                case LoboMissionStep.Witness: return "ŚWIADEK";
                case LoboMissionStep.Lab: return "LABORATORIUM";
                case LoboMissionStep.Board: return "TABLICA";
                case LoboMissionStep.Verdict: return "WERDYKT";
                case LoboMissionStep.Action: return "SCENA AKCJI";
                case LoboMissionStep.Interview: return "RUNDA PRZESŁUCHANIA";
                default: return "DRUŻYNA";
            }
        }

        private void NavigateMissionStep(LoboMissionStep step)
        {
            if (_busy || _showSecret || _ballotOpen) return;
            if (step==LoboMissionStep.Field && CanEnterField()) OpenFieldScene();
            else SwitchGameTab(MissionTarget(step));
        }

        private void DrawMissionShortcut(VisualElement parent)
        {
            if (!_contextHelp || _fileTab==0 || _busy || _showSecret || _ballotOpen || _introActive || _hardcoreFailed) return;
            var step=CurrentMissionStep();
            if (_fileTab==MissionTarget(step) || step==LoboMissionStep.Team) return;
            var strip=new VisualElement();
            strip.style.flexDirection=FlexDirection.Row;
            strip.style.flexWrap=Wrap.Wrap;
            strip.style.alignItems=Align.Center;
            strip.style.backgroundColor=new Color(.025f,.045f,.055f,.92f);
            strip.style.marginBottom=5;strip.style.paddingLeft=6;strip.style.paddingRight=6;
            parent.Add(strip);
            Text(strip,"SUGEROWANY KROK / NIEOBOWIĄZKOWY",10,true,_muted);
            Action(strip,"→ "+MissionLabel(step),()=>NavigateMissionStep(step),true).style.minHeight=44;
        }

        private void DrawPrivateVoteCurtain(VisualElement parent)
        {
            var player = _seats[Mathf.Clamp(_currentVoterIndex,0,_seats.Count-1)];
            var card = Surface(parent,"PRYWATNA KARTA GŁOSOWANIA");
            card.style.backgroundColor = new Color(.035f,.055f,.065f,1f);
            Text(card,player.Name.ToUpperInvariant(),28,true,new Color(.61f,.9f,.73f));
            Text(card,"Pozostali gracze nie powinni widzieć tego ekranu. Po zatwierdzeniu karta zostanie automatycznie schowana.",14,false,_paper);
            DrawBallot(card);
        }
    }
}
