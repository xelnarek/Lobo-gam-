using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private Camera _office;
        private ParticleSystem _dust;
        private int _width, _height, _fileTab, _nerves;
        private bool _options, _ballotOpen;
        private string _notebook = "", _dispatch = "";
        private readonly List<string> _links = new List<string>();

        private void ScalePanel()
        {
            _width = Screen.width;
            _height = Screen.height;
            _panelSettings.scale = LoboClientRules.UiScale(_width, _height);
        }

        private void UpdateRoom()
        {
            if (_width != Screen.width || _height != Screen.height) {
                ScalePanel();
                // Recreate the responsive columns only when the viewport changes.
                if (_screen == "menu") ShowMenu();
                else if (_screen == "game" && !_busy && !_showSecret && !_ballotOpen) ShowGame();
                else if (_screen == "finale" && _finale != null) ShowFinale();
            }
            if (_office == null) return;
            float t = _motionReduced ? 0f : Time.unscaledTime;
            bool menu = _screen == "menu";
            Vector3 eye = menu ? new Vector3(3.75f, 2.45f, -5.3f) : new Vector3(-1.3f, 2.75f, -6.5f);
            eye.x += Mathf.Sin(t * .22f) * .17f;
            eye.y += Mathf.Sin(t * .34f) * .04f;
            float blend = _motionReduced ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f);
            _office.transform.position = Vector3.Lerp(_office.transform.position, eye, blend);
            Vector3 focus = menu ? new Vector3(-1.6f,2.25f,1.8f) : new Vector3(.3f,2.8f,2f);
            _office.transform.rotation = Quaternion.Slerp(_office.transform.rotation,
                Quaternion.LookRotation(focus - _office.transform.position), blend);

        }

        private void DressRoom(Camera camera, Material brass, Material paper, Material wood)
        {
            _office = camera;
            camera.backgroundColor = new Color(.014f,.039f,.069f);
            if (!camera.GetComponent<AudioListener>()) camera.gameObject.AddComponent<AudioListener>();
            Material steel = MakeMaterial(new Color(.035f,.055f,.066f), Color.black);
            Material glass = MakeMaterial(new Color(.06f,.15f,.2f),new Color(.05f,.24f,.32f));
            Material light = MakeMaterial(new Color(1f,.75f,.39f),new Color(1f,.52f,.16f));
            CreateBlock("Back wall",new Vector3(0,3,3.8f),new Vector3(22,9,.2f),steel);
            CreateBlock("Night window",new Vector3(5.5f,3.25f,3.55f),new Vector3(3.2f,4.7f,.1f),glass);
            for (int i=0;i<15;i++)
                CreateBlock("Venetian blind",new Vector3(5.5f,1.15f+i*.29f,3.4f),new Vector3(3.26f,.125f,.14f),steel)
                    .transform.localRotation = Quaternion.Euler(16,0,0);
            for(int i=0;i<2;i++) {
                CreateBlock("Frame",new Vector3(0,1.69f+3.42f*i,2.77f),new Vector3(7.7f,.09f,.15f),brass);
                CreateBlock("Frame",new Vector3(-3.8f+i*7.6f,3.4f,2.77f),new Vector3(.1f,3.5f,.15f),wood);
                CreateBlock("Leg",new Vector3(-3.8f+i*7.6f,.37f,-1.15f),new Vector3(.19f,.74f,.19f),wood);
            }
            for(int i=0;i<6;i++) {
                float x=-2.55f+i*1.02f, y=3.25f+(i%2)*.18f;
                CreateBlock("Contact print", new Vector3(x,y+.06f,2.74f),new Vector3(.43f,.44f,.012f),steel);
                CreateBlock("Portrait",new Vector3(x,y+.11f,2.72f),new Vector3(.14f,.18f,.012f),paper);
                CreateBlock("Coat",new Vector3(x,y-.10f,2.72f),new Vector3(.29f,.10f,.012f),paper);
                CreateBlock("Index",new Vector3(x,y-.24f,2.72f),new Vector3(.32f,.022f,.012f),steel);
            }
            // Simple static silhouettes add depth without adding runtime physics.
            for(int i=0;i<3;i++) {
                float x=-5.25f-i*.52f;
                CreateBlock("Archive cabinet",new Vector3(x,1.18f,2.7f),new Vector3(.46f,2.3f,.62f),steel);
                for(int drawer=0;drawer<4;drawer++) {
                    float y=.36f+drawer*.55f;
                    CreateBlock("Archive drawer",new Vector3(x,y,2.36f),new Vector3(.43f,.48f,.045f),wood);
                    CreateBlock("Drawer label",new Vector3(x,y+.09f,2.325f),new Vector3(.18f,.06f,.012f),paper);
                    CreateBlock("Drawer handle",new Vector3(x,y-.07f,2.29f),new Vector3(.17f,.035f,.055f),brass);
                }
            }
            CreateBlock("Lamp base",new Vector3(3.6f,.98f,-.4f),new Vector3(.55f,.13f,.52f),brass);
            CreateBlock("Lamp stem",new Vector3(3.6f,1.91f,-.4f),new Vector3(.048f,1.84f,.048f),brass);
            CreateBlock("Hinge",new Vector3(3.4f,2.9f,-.4f),new Vector3(.46f,.074f,.075f),brass);
            CreateBlock("Light",new Vector3(3.2f,2.77f,-.4f),new Vector3(.48f,.05f,.48f),light);
            for(int i=0;i<8;i++)
                CreateBlock("Case stack",new Vector3(2.35f,.94f+i*.064f,-.64f),new Vector3(.89f,.059f,.62f),i%2==0?wood:paper)
                    .transform.rotation=Quaternion.Euler(0,i*3-8,0);
        }

        private string Briefing()
        {
            switch (_mode) {
                case "solo_action": return "Pościg  /  Każdy ruch zamyka inne drogi. Obserwuj nerwy i podejrzenia, zanim wybierzesz dalszą trasę.";
                case "solo_interrogate": return "Pokój 4  /  Porównaj cztery relacje z dowodem. W każdej rundzie wskaż jedno kłamstwo.";
                case "pass_play": return "Kret  /  Podawajcie urządzenie po kolei. Odczytajcie role osobno, potem zagłosujcie na jedną osobę przy stole.";
                default: return "Czerwone nici  /  Zbadaj przedmioty, powiąż je ze świadkami i podważ alibi. Do werdyktu potrzebujesz metody i motywu.";
            }
        }

        private string[] Reports(int limit)
        {
            return _actionNotes.Skip(Math.Max(0,_actionNotes.Count-limit)).Select(n=>n.SubstringSafe(200)).ToArray();
        }

        private void PinLink()
        {
            var witness=FindSuspect(_selectedSuspectId);
            var clue=_caseData.evidence?.FirstOrDefault(e=>e.id==_selectedEvidenceId);
            if(witness==null || !IsUsableEvidence(clue)) return;
            string line=witness.name+"   /   "+clue.title+"   /   "+clue.foundAt;
            if(!_links.Contains(line)) _links.Add(line);
            _fileTab=3;
            ShowGame();
        }

        private void DrawNotebook(VisualElement parent)
        {
            var board=Surface(parent,"Czerwone nici   /   "+_links.Count);
            if(_links.Count==0) Text(board,"Wybierz przedmiot i świadka w zakładce Tropy. Połącz ich w zakładce Świadkowie.");
            foreach(string link in _links.ToArray()) {
                Text(board,link,15,true,_amber);
                Action(board,"ODEPNIJ",()=>{_links.Remove(link); ShowGame();});
            }
            var note=new TextField("Własna hipoteza") { multiline=true, maxLength=600, value=_notebook };
            note.style.minHeight=94;
            note.RegisterValueChangedCallback(evt=>_notebook=evt.newValue);
            board.Add(note);
            Text(board,"Notatka pozostaje na tym urządzeniu do końca sprawy. Jest widoczna dla osób przy stole.",12,false,_muted);
            var log=Surface(parent,"Dziennik czynności");
            foreach(string entry in _actionNotes.AsEnumerable().Reverse().Take(40)) Text(log,entry);
        }

        private void DrawDispatch(VisualElement parent)
        {
            var card=Surface(parent,"02:17   /   Zdjęcie z jutra");
            if (_dispatch.Length>0) { Text(card,_dispatch); return; }
            if (_hardcoreFailed) { Text(card,"Sprawa zakończona. Otwórz werdykt."); return; }
            Text(card,"Na odwrocie są dwie linie pisma. Jedna znika pod światłem. Zdążysz odczytać tylko jedną.");
            Action(card,"POD LAMPĘ    /    +12 napięcia",()=>{
                var clue=_caseData.evidence?.FirstOrDefault(e=>e!=null && !_revealedEvidence.Contains(e.id) && LoboClientRules.CanRevealEvidence(e.id,e.burned,e.unlockRound,_round,_burnedEvidence));
                if(clue==null) { _status="Brak dostępnych śladów. Spróbuj w kolejnej rundzie."; ShowGame(); return; }
                _selectedEvidenceId=clue.id;
                _revealedEvidence.Add(clue.id);
                _heat=Mathf.Min(100,_heat+12);
                _dispatch="Na odbitce widać miejsce, gdzie znaleziono dowód: "+clue.title+". "+clue.description;
                _actionNotes.Add(_dispatch);
                ShowGame();
            });
            Action(card,"SCHOWAJ DO KOPERTY    /    −10 napięcia",()=>{
                _dispatch="W ciemności wyczuwasz wytłoczone słowa: „Poczekaj, aż świadek drugi raz opowie tę samą historię”.";
                _heat=Mathf.Max(0,_heat-10);
                _actionNotes.Add(_dispatch);
                ShowGame();
            });
        }

        private void DrawBallot(VisualElement card)
        {
            Text(card,"Zapieczętowane głosy: "+_currentVoterIndex+" / "+_seats.Count,14,true,_amber);
            if(_currentVoterIndex>=_seats.Count) { Text(card,"Głosowanie zamknięte. Przejdź do werdyktu."); return; }
            Seat voter=_seats[_currentVoterIndex];
            if (!_ballotOpen) {
                Action(card,"GŁOSUJE: "+voter.Name+"   /   OTWÓRZ KARTĘ",()=>{
                    _ballotOpen=true; _currentSeatIndex=_currentVoterIndex; ShowGame();
                });
                return;
            }
            var names=_seats.Select((seat,i)=>(i+1)+". "+seat.Name).ToList();
            names.Insert(0,"Wybierz osobę przy stole");
            var vote=new DropdownField(voter.Name,names,0);
            card.Add(vote);
            var commit=Action(card,"ZAPIECZĘTUJ I PRZEKAŻ",()=>{
                if(vote.index<=0) return;
                voter.VoteTarget=_seats[vote.index-1].Identity.Uid;
                _currentVoterIndex++;
                _ballotOpen=false;
                _showSecret=false;
                _status="Głos zapisany. Przekaż urządzenie.";
                ShowGame();
            },true);
            commit.SetEnabled(false);
            vote.RegisterValueChangedCallback(evt=>commit.SetEnabled(vote.index>0));
        }
    }
}
