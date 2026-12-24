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
        private bool _options, _ballotOpen, _nightFileHintUsed;
        private string _notebook = "", _dispatch = "", _nightFileChoice = "", _nightFileResolution = "";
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
                ApplyGraphics();
                // Recreate the responsive columns only when the viewport changes.
                if (_screen == "menu") ShowMenu();
                else if (_screen == "game" && !_busy && !_showSecret && !_ballotOpen) ShowGame();
                else if (_screen == "finale" && _finale != null) ShowFinale();
            }
            if (_office == null) return;
            float t = _motionReduced ? 0f : Time.unscaledTime;
            CameraComposition(out Vector3 eye,out Vector3 focus);
            eye.x += Mathf.Sin(t * .22f) * .17f;
            eye.y += Mathf.Sin(t * .34f) * .04f;
            float blend = _motionReduced ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f);
            _office.transform.position = Vector3.Lerp(_office.transform.position, eye, blend);
            _office.transform.rotation = Quaternion.Slerp(_office.transform.rotation,
                Quaternion.LookRotation(focus - _office.transform.position), blend);

        }

        private void DressRoom(Camera camera, Material brass, Material paper, Material wood)
        {
            _office = camera;
            camera.backgroundColor = new Color(.014f,.039f,.069f);
            if (!camera.GetComponent<AudioListener>()) camera.gameObject.AddComponent<AudioListener>();
            Material steel = MakeMaterial(new Color(.035f,.055f,.066f), Color.black);
            Material glass = CityMaterial();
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
                CreateBlock("Contact print", new Vector3(x,y+.06f,2.74f),new Vector3(.43f,.52f,.012f),ContactPrint(i));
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
            var clue=_caseData?.evidence?.FirstOrDefault(e=>e!=null && e.id==_selectedEvidenceId);
            if(witness==null || !IsUsableEvidence(clue)) return;
            string line=witness.name+"   /   "+clue.title+"   /   "+clue.foundAt;
            if(!_links.Contains(line)) _links.Add(line);
            RegisterStoryThread(witness.id,witness.name,clue.id,clue.title,clue.foundAt);
            _fileTab=3;
            ShowGame();
        }

        private void DrawNotebook(VisualElement parent)
        {
            var board=Surface(parent,"Czerwone nici   /   "+_links.Count);
            if(_links.Count==0) Text(board,"Wybierz przedmiot i świadka w zakładce Tropy. Połącz ich w zakładce Świadkowie.");
            foreach(string link in _links.ToArray()) {
                var linkCard = Surface(board);
                Text(linkCard,link,15,true,_amber);
                Action(linkCard,"ODEPNIJ POWIĄZANIE",()=>{_links.Remove(link); RemoveStoryThread(link); ShowGame();});
            }
            var note=new TextField("Własna hipoteza") { multiline=true, maxLength=600, value=_notebook };
            note.style.minHeight=94;
            note.RegisterValueChangedCallback(evt=>_notebook=evt.newValue);
            board.Add(note);
            Text(board,"Notatka pozostaje na tym urządzeniu do końca sprawy. Jest widoczna dla osób przy stole.",12,false,_muted);
            var log=Surface(parent,"Dziennik czynności");
            if (_actionNotes.Count == 0) Text(log,"Nie zarejestrowano jeszcze czynności.",14,false,_muted);
            if (_actionNotes.Count > 40) Text(log,"Ostatnie 40 z "+_actionNotes.Count+" czynności",13,false,_muted);
            foreach(string entry in _actionNotes.AsEnumerable().Reverse().Take(40)) Text(log,entry);
        }

        private void DrawDispatch(VisualElement parent)
        {
            var card=Surface(parent,"02:17   /   Zdjęcie z jutra");
            if (_dispatch.Length>0) { Text(card,_dispatch); return; }
            if (_hardcoreFailed) { Text(card,"Sprawa zakończona. Otwórz werdykt."); return; }
            Text(card,"Na odwrocie są dwie linie pisma. Jedna znika pod światłem. Zdążysz odczytać tylko jedną.");
            var lamp=Action(card,"POD LAMPĘ    /    +12 napięcia",()=>{
                var clue=_caseData.evidence?.FirstOrDefault(e=>e!=null && !_revealedEvidence.Contains(e.id) && LoboClientRules.CanRevealEvidence(e.id,e.burned,e.unlockRound,_round,_burnedEvidence));
                if(clue==null) { _status="Brak dostępnych śladów. Spróbuj w kolejnej rundzie."; ShowGame(); return; }
                if(!SpendInvestigationAction("Zdjęcie z jutra — pod lampę")) { ShowGame(); return; }
                _selectedEvidenceId=clue.id;
                _revealedEvidence.Add(clue.id);
                _heat=Mathf.Min(100,_heat+12);
                _dispatch="Na odbitce widać miejsce, gdzie znaleziono dowód: "+clue.title+". "+clue.description;
                _actionNotes.Add(_dispatch);
                ShowGame();
            });
            lamp.SetEnabled(_actionsRemaining > 0);
            var envelope=Action(card,"SCHOWAJ DO KOPERTY    /    −10 napięcia",()=>{
                if(!SpendInvestigationAction("Zdjęcie z jutra — schowaj do koperty")) { ShowGame(); return; }
                _dispatch="W ciemności wyczuwasz wytłoczone słowa: „Poczekaj, aż świadek drugi raz opowie tę samą historię”.";
                _heat=Mathf.Max(0,_heat-10);
                _actionNotes.Add(_dispatch);
                ShowGame();
            });
            envelope.SetEnabled(_actionsRemaining > 0);
        }

        private void DrawNightFile(VisualElement parent)
        {
            string title, scene, question, answer, firstDecoy, secondDecoy, clue, ending;
            switch (_mode)
            {
                case "solo_action":
                    title="Ostatni kurs";
                    scene="O 02:17 kurier wsiada do windy. Za cztery minuty zamknie bramę. Schody zajmą pięć minut. Tunel to dwie minuty biegu i minuta na kratę. Na windę czekasz cztery minuty.";
                    question="Którędy zdążysz przed zamknięciem?";
                    answer="Tunelem"; firstDecoy="Schodami"; secondDecoy="Windą";
                    clue="Musisz dotrzeć przed 02:21.";
                    ending="Za kratą leży otwarta torba. Kurier zabrał tylko jedną klatkę filmu.";
                    break;
                case "solo_interrogate":
                    title="Głuchy telefon";
                    scene="Recepcjonista rozmawiał z portierem od 02:14 do 02:19. Jedyna linia w hotelu była wtedy zajęta. Dzwonienie z zewnątrz nie było możliwe.";
                    question="Które zeznanie przeczy zapisowi centrali?";
                    answer="„Dodzwoniłem się z dworca o 02:17”.";
                    firstDecoy="„O 02:15 słyszałam rozmowę”."; secondDecoy="„O 02:20 nikt nie odebrał”.";
                    clue="Zwróć uwagę na kierunek i czas połączenia.";
                    ending="Rozmówca przyznaje, że znał numer z gazety. Ktoś opłacił mu fałszywe alibi.";
                    break;
                case "pass_play":
                    title="Ręka w rękawiczce";
                    scene="Przekażcie telefon po przeczytaniu jednego zdania na osobę. Koperta była u Izy przed Olkiem. Nina dostała ją po Olku. Tylko druga osoba dotykała jej bez rękawiczek.";
                    question="Czyich odcisków szukacie?";
                    answer="Olka"; firstDecoy="Izy"; secondDecoy="Niny";
                    clue="Zrekonstruujcie kolejność przekazania.";
                    ending="Drugi komplet odcisków należy do osoby, której dziś nie ma przy stole.";
                    break;
                default:
                    title="Drugi negatyw";
                    scene="Na zdjęciu peronu zegar wskazuje 02:17. W szybie kiosku widać tarczę tego samego zegara. Technik twierdzi, że fotografia jest montażem.";
                    question="Co powinna pokazać lustrzana tarcza na prawdziwym zdjęciu?";
                    answer="09:43"; firstDecoy="10:17"; secondDecoy="02:43";
                    clue="Odbij wskazówki względem osi od dwunastki do szóstej.";
                    ending="Odbicie się zgadza. W powiększeniu dostrzegasz za szybą zaginionego fotografa.";
                    break;
            }
            var card=Surface(parent,"02:17   /   Wątek poboczny");
            Text(card,title,17,true,_paper);
            Text(card,scene,13,false,_muted);
            Text(card,question,14,true,_amber);
            if(string.IsNullOrEmpty(_nightFileChoice))
            {
                if(_nightFileHintUsed) Text(card,clue,12,false,_muted);
                var options=new[]{answer,firstDecoy,secondDecoy};
                int offset=0;
                foreach(char ch in (_caseData.gameId ?? "")) offset=(offset*31+ch)%3;
                for(int i=0;i<options.Length;i++)
                {
                    string option=options[(i+offset)%options.Length];
                    Action(card,option,()=>{
                        _nightFileChoice=option;
                        _actionNotes.Add("Wątek poboczny — "+title+": "+(option==answer?"trafny trop":"fałszywy trop")+" ("+option+").");
                        ShowGame();
                    });
                }
                if(!_nightFileHintUsed)
                    Action(card,"POPROŚ O WSKAZÓWKĘ",()=>{ _nightFileHintUsed=true; ShowGame(); });
            }
            else
            {
                bool solved=_nightFileChoice==answer;
                Text(card,solved ? "TRAFNY TROP  /  "+_nightFileChoice : "FAŁSZYWY TROP  /  "+_nightFileChoice,14,true,solved?_amber:new Color(.92f,.42f,.34f));
                Text(card,solved ? ending : "Kurier zdążył wyjechać. W aktach zostaje tylko niewyraźny odcisk. Rozwiązanie: "+answer+". "+clue,13,false,_paper);
                if(solved && string.IsNullOrEmpty(_nightFileResolution))
                {
                    Action(card,"PRZEKAŻ PRASIE",()=>{ _nightFileResolution="Gazeta drukuje trop. Do redakcji zgłasza się kolejny świadek, ale fotograf znika z miasta."; _actionNotes.Add("Wątek poboczny: trop przekazano prasie."); ShowGame(); },true);
                    Action(card,"UTAJNIJ",()=>{ _nightFileResolution="Zostawiasz teczkę w sejfie. Nad ranem pod drzwiami ktoś kładzie kolejną odbitkę. Jesteś na niej."; _actionNotes.Add("Wątek poboczny: trop utajniono."); ShowGame(); });
                }
                if(!string.IsNullOrEmpty(_nightFileResolution)) Text(card,_nightFileResolution,13,true,_amber);
            }
            Text(card,"Osobna zagadka na tym urządzeniu. Nie zmienia wyniku sprawy ani biegu zegara.",10,false,_muted);
        }

        private void DrawBallot(VisualElement card)
        {
            Text(card,"Zapieczętowane głosy: "+_currentVoterIndex+" / "+_seats.Count,14,true,_amber);
            if(_currentVoterIndex>=_seats.Count) {
                Text(card,"Głosowanie zamknięte. Przejdź do werdyktu.");
                Text(card,"Najwięcej głosów: "+ResolvePassPlayBallot(),14,true,_amber);
                return;
            }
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
