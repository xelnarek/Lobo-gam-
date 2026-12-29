using UnityEngine;

namespace Lobo.UnityRuntime
{
    // A compact, optional neighbourhood investigation on Bulwar Ikara.
    // The case is independent from the main chronology and stays inside the v1 save.
    public sealed partial class LoboUnityShell
    {
        private static readonly Vector3[] IkarNeighborRoute =
        {
            new Vector3(10.2f,0,-47.5f),
            new Vector3(7.7f,0,-51.8f),
            new Vector3(10.0f,0,-56.7f),
            new Vector3(12.0f,0,-53.4f)
        };
        private static readonly Vector3[] IkarCaretakerRoute =
        {
            new Vector3(-10.2f,0,-62.2f),
            new Vector3(-6.8f,0,-64.7f),
            new Vector3(-8.8f,0,-67.0f),
            new Vector3(-12.0f,0,-65.1f)
        };
        // Routes stay in the open park corridors, clear of the main path, pond and clue points.
        private static readonly Vector3[] ParkAdaRoute={new Vector3(6.7f,0,-77.6f),new Vector3(6.8f,0,-84.4f),new Vector3(8.9f,0,-84.4f),new Vector3(9.0f,0,-77.6f)};
        private static readonly Vector3[] ParkMirekRoute={new Vector3(-12.2f,0,-99.2f),new Vector3(-12.2f,0,-103.7f),new Vector3(-10.2f,0,-103.7f),new Vector3(-10.2f,0,-109),new Vector3(7,0,-109),new Vector3(7,0,-114),
            new Vector3(8,0,-128),new Vector3(8,0,-135),new Vector3(8,0,-128),
            new Vector3(7,0,-114),new Vector3(7,0,-109),new Vector3(-10.2f,0,-109),new Vector3(-10.2f,0,-99.2f)};
        private static readonly Vector3[] ParkIrenaRoute={new Vector3(5.5f,0,-96f),new Vector3(5.6f,0,-100.3f),new Vector3(6,0,-115),new Vector3(-9,0,-116),
            new Vector3(-9,0,-121),new Vector3(-7,0,-121.4f),new Vector3(-9,0,-121),
            new Vector3(-9,0,-116),new Vector3(6,0,-115),new Vector3(6,0,-101)};
        private int _parkAdaStop,_parkMirekStop,_parkIrenaStop;
        private float _parkAdaWait,_parkMirekWait,_parkIrenaWait;
        private int _ikarNeighborStop,_ikarCaretakerStop;
        private float _ikarNeighborWait,_ikarCaretakerWait;

        private void BuildIkarLife()
        {
            // The second courtyard gets its own residents instead of remaining a dead set.
            EstateActorAt("Sasiad","estate-ikar-neighbor","Pan Tadeusz / antena",IkarNeighborRoute[0],1.77f);
            EstateActorAt("Sprzedawczyni","estate-ikar-shop","Pani z punktu odbioru",new Vector3(10.1f,0,-60.4f),1.69f);
            EstateActorAt("Dozorca","estate-ikar-watch","Pan Staszek / konserwator",IkarCaretakerRoute[0],1.72f);
            // Keep each route clear of the main gates and the queue for the till.
            for(int i=0;i<Promenades.Length;i++){
                _promenadeStop[i]=1;_promenadeWait[i]=Time.unscaledTime+2+i*3;
                EstateActorAt(PromenadeModels[i],PromenadeIds[i],PromenadeNames[i],Promenades[i][0],PromenadeHeight[i]);
            }
            // Three interactive residents use the already bundled adult rigs; no extra skin textures or new packages.
            EstateActorAt("Tesciowa","estate-park-ada","Ada / wraca z pracy",ParkAdaRoute[0],1.66f);
            EstateActorAt("Dozorca","estate-park-mirek","Mirek / spacerowicz",ParkMirekRoute[0],1.75f);
            EstateActorAt("Halina","estate-park-irena","Irena / sąsiadka",ParkIrenaRoute[0],1.60f);
            _parkAdaStop=_parkMirekStop=_parkIrenaStop=1;
            _parkAdaWait=Time.unscaledTime+2.6f;_parkMirekWait=Time.unscaledTime+4f;_parkIrenaWait=Time.unscaledTime+6f;

            // A real 3D notice board and readable paper slips form the first investigation station.
            var wood=new Color(.27f,.18f,.12f);
            var paper=new Color(.84f,.79f,.65f);
            var board=_adventureCreateBlock("Bulwar Ikara / gablota wspólnoty",
                new Vector3(-2.2f,1.58f,-65.2f),new Vector3(2.15f,1.32f,.16f),wood);
            board.transform.localRotation=Quaternion.Euler(0,0,0);
            _adventureCreateBlock("Gablota / daszek",new Vector3(-2.2f,2.28f,-65.2f),
                new Vector3(2.34f,.09f,.25f),new Color(.14f,.17f,.18f),false);
            EstateSign("RADA OSIEDLA  /  IKARA",new Vector3(-2.2f,2.08f,-65.295f),.095f,0);
            for(int i=0;i<4;i++)
            {
                float x=-2.92f+(i%2)*.73f;
                float y=1.48f-(i/2)*.43f;
                var notice=_adventureCreateBlock("Gablota / ogłoszenie mieszkańców",
                    new Vector3(x,y,-65.295f),new Vector3(.62f,.31f,.012f),i==1?new Color(.86f,.77f,.53f):paper,false);
                notice.transform.localRotation=Quaternion.Euler(0,0,(i%2==0?1:-2));
            }
            var boardTarget=AdventureTarget("Protokół wspólnoty","estate-ikar-board",
                "Zbadaj ogłoszenie o zaginionej kopercie i uchwale dotyczącej ławki.",
                new Vector3(-2.2f,1.58f,-65.10f),new Vector3(1.7f,1.0f,.16f),new Color(.42f,.31f,.20f));
            boardTarget.GetComponent<Renderer>().enabled=false;

            // The scent clue sits beside the existing bench, not inside its collision space.
            var scent=AdventureTarget("Ślad koperty pod ławką","estate-ikar-scent",
                "Kluska może sprawdzić papierowy ślad pod ławką.",
                new Vector3(-5.3f,.12f,-54.4f),new Vector3(.27f,.035f,.19f),new Color(.76f,.68f,.48f));
            scent.SetActive((_adventureProgress.ikarClues&LoboAdventureRules.IkarScent)==0);
            _adventureClueTargets.Add(scent.GetComponent<LoboAdventureInteractable>());

            // A few physical details make the second courtyard read as a lived-in place.
            _adventureCreateBlock("Ikara / skrzynki pocztowe",new Vector3(15.7f,1.08f,-51.8f),
                new Vector3(.34f,1.65f,2.7f),new Color(.22f,.25f,.25f));
            _adventureCreateBlock("Ikara / panel domofonu",new Vector3(15.48f,1.12f,-51.8f),
                new Vector3(.10f,.75f,.42f),new Color(.12f,.17f,.19f));
            for(int i=0;i<8;i++)
            {
                _adventureCreateBlock("Ikara / wizytówka skrzynki",
                    new Vector3(15.40f,1.65f-(i/2)*.18f,-52.55f+(i%2)*.65f),
                    new Vector3(.05f,.09f,.43f),i==3?new Color(.76f,.57f,.24f):paper,false);
            }
            EstateSign("DOMOFON  /  AWARIE: 7B",new Vector3(15.3f,2.05f,-51.8f),.085f,90);

            BuildSeasonalSet();
            BuildJarekCase();
            _ikarNeighborStop=1;_ikarCaretakerStop=1;
            _ikarNeighborWait=Time.unscaledTime+2.2f;
            _ikarCaretakerWait=Time.unscaledTime+4f;
        }

        private bool TryIkarInteraction(string id)
        {
            if(TryJarekInteraction(id)||TrySeasonalInteraction(id))return true;
            switch(id)
            {
                case "estate-park-ada":
                    OpenEstateDialogue("Ada",_adventureProgress.tramBellStage==3?
                        "Widziałam dziś pana Jurka na pętli. Wreszcie ktoś we Wrocławiu trzyma się rozkładu.":
                        "Na tej alejce zadzwonił tramwaj. Odruchowo skasowałam bilet. Asiu, tu od wojny nie ma torów.",
                        new[]{"Jak wrócić pod blok Piotra?","Kto jeszcze słyszał ten dzwonek?","Złożyłaś reklamację?"},choice=>{
                            if(choice==1)LoboAdventureRules.AdvanceBell(_adventureProgress,1);
                            SetAdventureStatus(choice==0?"Idź główną aleją na Bulwar. Za przerwą w murze zobaczysz podwórko Piotra.":
                                choice==2?"Tak. Zwrócą mi cztery pięćdziesiąt, jak podam numer boczny drzewa.":
                                _adventureProgress.tramBellStage>=2?"Mirek już mi puścił nagranie. Dwa razy dzyń, raz hau. Irena zna ten kurs.":
                                "Mirek nagrywa spacery, bo mu żona nie wierzy. Ten w turkusowych słuchawkach. Zapytaj go o ostatni kurs.");
                            return false;});return true;
                case "estate-park-mirek":
                    OpenEstateDialogue("Mirek","Żona dała mi krokomierz. Przypiąłem go psu. Wczoraj lekarz pogratulował mi kondycji i spytał, czemu o trzeciej w nocy gonię listonosza.",
                        new[]{"Gdzie są garaże?","Czego Kluska szuka w trawie?","Puścisz nam nagranie ze spaceru?"},choice=>{
                            if(choice==2&&_adventureProgress.tramBellStage==0){
                                SetAdventureStatus("Najpierw zapytaj Adę, co tu wczoraj jeździło. Potem ci puszczę. Nie chcę sugerować zeznań.");return false;
                            }
                            if(choice==2){
                                LoboAdventureRules.AdvanceBell(_adventureProgress,2);
                                _audio?.PlayPin();
                                bool near=_adventureKluska!=null&&(_adventureKluska.transform.position-_adventurePlayer.transform.position).sqrMagnitude<16f;
                                if(near){
                                    _kluskaMotion?.SpeakFor(.8f);_kluskaMotion?.OneShot("wag-tail",1);
                                    EnsureKluskaBark();
                                    TryPlayKluskaBark(.45f);
                                }
                                SetAdventureStatus(near?"Słyszysz? Dwa dzwonki. Szczeknięcie było na żywo. Irena wie, kto tu jeździ po zmroku.":"Dwa dzwonki, potem szczeknięcie. Irena z parku zna ten sygnał. Mówi, że to ostatni kurs.");return false;
                            }
                            SetAdventureStatus(choice==0?"Wróć na pierwsze podwórze. Garaż Michała jest po prawej od starej bramy.":
                                _adventureProgress.foundWinder?"Już masz kluczyk. Teraz ona szuka mojej kanapki.":"Zenek zgubił coś w trawie przy wschodniej alejce. Od strony garaży, tam gdzie zawraca.");return false;});return true;
                case "estate-park-irena":
                    if(_adventureProgress.tramBellStage==2){
                        OpenEstateDialogue("Irena","Dwa dzwonki? To pan Jurek. Czterdzieści lat woził ludzi na Pilczyce. Teraz do ławki ma trzy przystanki.",
                            new[]{"A co ma z tym wspólnego Piotr?","Dlaczego akurat dwa?"},choice=>{
                                if(choice==1){SetAdventureStatus("Jeden znaczy, że wsiadamy. Dwa, że rusza. Trzy, że na chodniku znów stoi czyjeś audi.");return false;}
                                LoboAdventureRules.AdvanceBell(_adventureProgress,3);
                                SetAdventureStatus(_adventureProgress.foundWinder?"Piotr zamontował mu dzwonek na balkoniku. A ten kluczyk, co znalazłaś, pasuje do zegara u Michała.":
                                    "Piotr zamontował mu dzwonek na balkoniku. Jurek widział, jak Zenek zgubił kluczyk do zegara przy wschodniej alejce, od strony garaży.");
                                return true;},recordedOnly:true);return true;
                    }
                    if(_adventureProgress.parishEvidence!=0){
                        ShowAmbientLine(_adventureFocus.transform,_adventureProgress.parishDecision switch {
                            1=>"Piotr żyje? Zaraz odwołam stypę. Sałatkę, niestety, już wymieszałam.",
                            2=>"Zatrzymałaś protokół? To zostawię w oknie światło, gdyby wrócił.",
                            _=>"Znicz z mojej kasy? Piotr pożyczył go dozorcy. Sprawdź księgę w kościele."
                        },5,true);
                        SetAdventureStatus(LoboAdventureRules.ParishGoal(_adventureProgress));return true;
                    }
                    OpenEstateDialogue("Irena","Wieczór w parku jest piękny. Dopóki ktoś nie mówi, że wystawił psa na balkon, żeby się sam wyprowadził.",
                        new[]{"Widzisz coś dziwnego przy fontannie?","Gdzie znaleźć ławkę?"},choice=>{
                            SetAdventureStatus(choice==0?"Przejdź do końca alei. Woda nie leci, ale podobno lis potrafi tam zniknąć.":"Po prawej masz ławki. Zanim usiądziesz, Kluska sprawdzi, czy nie ma okruszków.");return false;});return true;

                case "estate-ikar-board":
                    if(_adventureProgress.ikarSolved)
                    {
                        SetAdventureStatus("Sprawa 7B jest już zamknięta. Ławka nadal czeka na przegląd za trzy lata.");
                        return true;
                    }
                    if((_adventureProgress.ikarClues&LoboAdventureRules.IkarAll)==LoboAdventureRules.IkarAll)
                    {
                        OpenEstateDialogue("Rada Osiedla / protokół 02-17",
                            "Cztery ślady, jedna koperta. Co naprawdę stało się z uchwałą o naprawie ławki?",
                            new[]{
                                "Michał użył koperty jako klina pod chwiejącą się ławkę.",
                                "Sąsiad zabrał dokument do skrzynki numer 12.",
                                "Kopertę wywiał wiatr w stronę kiosku."
                            },choice=>{
                                if(!LoboAdventureRules.SolveIkarCase(_adventureProgress,choice))
                                {
                                    SetAdventureStatus("Wniosek odrzucony. Porównaj ślad smaru, drewna i zeznanie Michała.");
                                    SaveAdventureProgress();return false;
                                }
                                _audio?.PlayStamp();
                                SetAdventureStatus("Sprawa rozwiązana: koperta była podkładką pod ławkę. Naprawa zatwierdzona jednogłośnie przez trzy osoby, z których dwie nie przyszły.");
                                SaveAdventureProgress();return true;
                            });
                        return true;
                    }
                    if((_adventureProgress.ikarClues&LoboAdventureRules.IkarNotice)==0)
                    {
                        OpenEstateDialogue("Rada Osiedla / ogłoszenie",
                            "ZGŁOSZENIE 7B. Zaginęła koperta z uchwałą o naprawie ławki przy latarni. Ostatni wpis w książce: 19:17. Dokument należy odnaleźć przed kolejnym posiedzeniem, czyli przed końcem kadencji.",
                            new[]{"Zabezpiecz ogłoszenie jako poszlakę.","Zostaw. I tak jest już po terminie."},choice=>{
                                if(choice!=0)return false;
                                LoboAdventureRules.RecordIkarClue(_adventureProgress,LoboAdventureRules.IkarNotice);
                                SetAdventureStatus("Ogłoszenie zapisane. Porozmawiaj z sąsiadem krążącym po bulwarze.");
                                SaveAdventureProgress();return true;
                            });
                        return true;
                    }
                    SetAdventureStatus("Protokół jest w notatniku. Zbierz zeznanie, ślad Kluski i wyjaśnienie Michała.");
                    return true;

                case "estate-ikar-neighbor":
                    OpenEstateDialogue("Pan Tadeusz / antena",
                        "Ja niczego nie widziałem. Tylko stałem przy oknie, bo antena odbiera lepiej, gdy człowiek trzyma ją za kabel. Kopertę widziałem przy ławce, a Michał kręcił się obok.",
                        new[]{"Zapisz zeznanie o kopercie.","A remont anteny ma zgodę wspólnoty?"},choice=>{
                            if(choice!=0){SetAdventureStatus("Sąsiad: zgoda jest w drodze. Wyszła z urzędu w 2019 roku.");return false;}
                            bool added=LoboAdventureRules.RecordIkarClue(_adventureProgress,LoboAdventureRules.IkarWitness);
                            SetAdventureStatus(added?"Zeznanie zapisane. Ślad papieru prowadzi w okolice ławki.":"To zeznanie jest już w aktach.");
                            SaveAdventureProgress();return true;
                        });
                    return true;

                case "estate-ikar-michal":
                    if((_adventureProgress.ikarClues&LoboAdventureRules.IkarScent)==0)
                    {
                        OpenEstateDialogue("Michał / złota rączka",
                            "Ławka kiwała się od zeszłego zebrania. Zgłosiłem naprawę, ale system pokazuje: „oczekuje na akceptację”. Bez papieru niczego nie dotykam. Prawie niczego.",
                            new[]{"Co pan robił przy ławce?","Gdzie jest dział techniczny?"},choice=>{
                                SetAdventureStatus(choice==0?"Michał: niczego nie ruszałem. Tylko sprawdzałem, czy koperta wytrzyma obciążenie.":"Michał: za blokiem. Drzwi otwierają się po złożeniu wniosku.");
                                return false;
                            });
                        return true;
                    }
                    if((_adventureProgress.ikarClues&LoboAdventureRules.IkarRepair)==0)
                    {
                        OpenEstateDialogue("Michał / złota rączka",
                            "Dobra, podłożyłem kopertę pod krótszą nogę ławki. Miałem zamówić podkładkę, ale wniosek o podkładkę wymagał numeru ławki. Numer ławki jest na formularzu, który leży pod ławką.",
                            new[]{"Zapisz wyjaśnienie i porównaj je z kopertą.","Zgłoś go do komisji."},choice=>{
                                if(choice!=0)return false;
                                LoboAdventureRules.RecordIkarClue(_adventureProgress,LoboAdventureRules.IkarRepair);
                                _audio?.PlayPaperFlip();
                                SetAdventureStatus("Wyjaśnienie Michała zapisane. Została analiza na tablicy wspólnoty.");
                                SaveAdventureProgress();return true;
                            });
                        return true;
                    }
                    SetAdventureStatus("Michał: ławka już się nie kiwa. Teraz kiwa się tylko termin rozpatrzenia.");
                    return true;

                case "estate-ikar-scent":
                    if(!LoboAdventureRules.CanTrackIkar(_adventureProgress)){
                        SetAdventureStatus("Zapach zginął w proszku do prania. Sprawdź ogłoszenie i zbierz zeznanie.");
                        return true;
                    }
                    if(!_adventureProgress.trackingIkar){
                        if(LoboAdventureRules.CanOfferIkarEnvelope(_adventureProgress)&&
                            LoboAdventureRules.ToggleScentTracking(_adventureProgress,true)){
                            _audio?.PlayPaperFlip();
                            SetAdventureStatus("Kluska łapie zapach z koperty. Podejdź do śladu razem z nią.");
                        }else SetAdventureStatus("Kluska ma już zadanie. W torbie sprawdź jej komendy i wybierz kopertę.");
                        return true;
                    }
                    if(_adventureKluska==null || _adventureFocus==null ||
                       Vector3.Distance(_adventureKluska.transform.position,_adventureFocus.transform.position)>3.15f)
                    {
                        SetAdventureStatus("Kluska jeszcze prowadzi. Daj jej chwilę i nie wyprzedzaj tropu.");
                        return true;
                    }
                    if(LoboAdventureRules.RecordIkarClue(_adventureProgress,LoboAdventureRules.IkarScent))
                    {
                        _adventureFocus.gameObject.SetActive(false);
                        _kluskaMotion?.OneShot("eat",1.1f);_audio?.PlayStamp();
                        SetAdventureStatus("Kluska znalazła kopertę pod ławką. Na rogu został grafit i smar; Michał ma coś do wyjaśnienia.");
                    }
                    else SetAdventureStatus("Ten ślad jest już zabezpieczony.");
                    SaveAdventureProgress();return true;

                case "estate-ikar-bombel":
                    OpenEstateDialogue("Bombel / komisja ławkowa",
                        "Ławka jest wspólna, więc nikt nie może na niej siedzieć bez zgody pozostałych. Zwołaliśmy zebranie w tej sprawie. Potrwa do przyszłego zebrania.",
                        new[]{"Kto ostatnio naprawiał ławkę?","Czy można na niej usiąść?"},choice=>{
                            SetAdventureStatus(choice==0?"Bombel: Michał miał klucz do schowka. Ale klucz jest wspólny, czyli niczyj.":"Bombel: można, ale trzeba zgłosić zamiar siedzenia.");
                            return false;
                        });
                    return true;

                case "estate-ikar-halina":
                    string rumor=LoboAdventureRules.CallsHalinaResponse(_adventureProgress);
                    var questions=string.IsNullOrEmpty(rumor)?
                        new[]{"Co pani wie o zaginionej kopercie?","Czy zebranie już się odbyło?"}:
                        new[]{"Co pani wie o zaginionej kopercie?","Czy zebranie już się odbyło?","A co mówią na klatce?"};
                    OpenEstateDialogue("Pani Halina / rada osiedla",
                        "Ja tylko przyszłam przypilnować, żeby ławka była przesunięta dokładnie tam, gdzie stała. Wrocławskie powietrze robi swoje, ale protokół musi być na papierze.",
                        questions,choice=>{
                            if(choice==2){SetAdventureStatus(LoboAdventureRules.CallsHalinaResponse(_adventureProgress));return false;}
                            SetAdventureStatus(choice==0?"Halina: widziałam Michała z papierem. Powiedział, że to dokument techniczny.":"Halina: odbyło się trzy razy. Za każdym razem ustaliliśmy termin następnego.");
                            return false;
                        },voiceSelectedChoice:choice=>choice==2);
                    return true;

                case "estate-ikar-shop":
                    OpenEstateDialogue("Punkt odbioru / okienko",
                        "Tu można odebrać paczkę, awizo, decyzję i numer do kolejki. Nie wydajemy tylko świętego spokoju — skończył się w zeszłym kwartale.",
                        new[]{"Czy ktoś oddawał kopertę?","Poproszę numer do administracji."},choice=>{
                            SetAdventureStatus(choice==0?"Pani z okienka: nie. Ale koperty wracają, gdy brakuje im pieczątki.":"Pani z okienka: proszę wypełnić formularz 7B, żeby dostać numer telefonu.");
                            return false;
                        });
                    return true;

                case "estate-ikar-watch":
                    OpenEstateDialogue("Pan Staszek / konserwator",
                        "Zgłaszanie napraw odbywa się w godzinach pracy. Godziny pracy wyznacza zegar, który spieszy pięć minut. To nie błąd, tylko standard.",
                        new[]{"Czy ktoś zgłaszał naprawę ławki?","Gdzie jest skrzynka narzędziowa?"},choice=>{
                            SetAdventureStatus(choice==0?"Staszek: Michał składał wniosek. Wniosek czeka na zgodę na wniosek.":"Staszek: za garażem. Klucz ma Michał, ale Michał jest na urlopie.");
                            return false;
                        });
                    return true;
            }
            return false;
        }

        private static readonly string[] PromenadeIds={"estate-park-bombel","estate-park-shop","estate-park-neighbor","estate-park-michal"};
        private static readonly string[] PromenadeNames={"Krzysiek / ostatni w kolejce","Jola / zmiana nocna","Marian / przewodnik","Radek / złota rączka"};
        private static readonly string[] PromenadeModels={"Bombel","Sprzedawczyni","Sasiad","Michal"};
        private static readonly float[] PromenadeHeight={1.79f,1.69f,1.77f,1.81f};
        private static readonly Vector3[][] Promenades={
            new[]{new Vector3(-12,0,-115),new Vector3(-6,0,-115),new Vector3(-6,0,-116.6f),new Vector3(-12,0,-116.6f)},
            new[]{new Vector3(-5.3f,0,-124.7f),new Vector3(-10.6f,0,-124.7f),new Vector3(-5.3f,0,-124.7f),new Vector3(-5.3f,0,-120)},
            new[]{new Vector3(12,0,-108),new Vector3(12,0,-116),new Vector3(14,0,-116),new Vector3(14,0,-108)},
            new[]{new Vector3(5,0,-127),new Vector3(5,0,-121),new Vector3(10,0,-121),new Vector3(10,0,-127)}
        };
        private readonly int[] _promenadeStop=new int[4];
        private readonly float[] _promenadeWait=new float[4];
        private bool TryPromenade(string id){
            int i=System.Array.IndexOf(PromenadeIds,id);
            if(i<0)return false;
            string line=i switch{
                0=>"Pani spokojnie wejdzie. Ja tu tylko trzymam miejsce. Dla kogo? To się okaże, jak otworzą drugą kasę.",
                1=>"Nasz sklep pracuje do ostatniego klienta. Krzysiek wie. Trzeci rok nie możemy zamknąć.",
                2=>"Po prawej kościół, po lewej cmentarz. W obie strony idzie się na skróty, tylko z jednej można zawrócić.",
                _=>"Dzwony przestały bić. Przeniosłem je do aplikacji. Parafianie dzwonią teraz do mnie."
            };
            OpenEstateDialogue(PromenadeNames[i],line,new[]{"Co wiesz o Piotrze?","Gdzie obraduje rada?"},choice=>{
                var p=_adventureProgress;
                // Both default and later-state replies use actor-specific recorded keys.
                // Keep the investigation flags and choice semantics unchanged.
                string response=choice==1
                    ?p.covenVerdict==1?i switch{
                        0=>"Lidka oddała ci paragon? To cud. Normalnie wystawia tylko klątwy.",
                        1=>"Lidka oddała paragon? Niech pani go schowa, bo jeszcze zażąda zwrotu klątwy.",
                        2=>"Lidka zwróciła paragon? Zapisz datę. W kronice cudów nie ma jeszcze takiej pozycji.",
                        _=>"Lidka oddała paragon? To cud. Dodam do aplikacji przycisk: cofnięcie klątwy."
                    }:i switch{
                        0=>"Za kryptą przy zachodnim murze szukaj zielonej łuny. Miotły stoją na zakazie.",
                        1=>"Za kryptą, przy zachodnim murze, zobaczysz zieloną łunę. Miotły zaparkowane pod zakazem.",
                        2=>"Za kryptą od zachodniego muru zobaczysz zieloną łunę. Miotły stoją pod zakazem postoju.",
                        _=>"Za kryptą przy zachodnim murze świeci zielona łuna. Miotły mają zakaz parkowania."
                    }
                    :p.parishDecision!=0?i switch{
                        0=>"Piotr oddał czas dozorcy. Na Gądowie taki człowiek to już zabytek.",
                        1=>"Piotr podarował czas dozorcy. Na osiedlu nikt nawet kolejki nie oddaje.",
                        2=>"Piotr oddał swój czas dozorcy. Wreszcie ktoś zostawił po sobie coś poza rachunkiem.",
                        _=>"Piotr oddał czas dozorcy. W aplikacji zaznaczę, że to przypadek niezwykły."
                    }:i switch{
                        0=>"Sprawdź kasę w sklepie i godzinę w kościele. Piotra wpisali do dwóch kolejek, a mnie do żadnej.",
                        1=>"Na kasie w sklepie jest ślad, w kościele sprawdź godzinę. Piotr trafił do dwóch kolejek naraz.",
                        2=>"Widziałem, że Piotrowi przy kracie wypadł klucz. Kluska się zmieści, ja nie.",
                        _=>"Piotrowi wypadł klucz przy kracie. Ja tam nie wlezę, ale Kluska powinna się zmieścić."
                    };
                SetAdventureStatus(response);
                return true;
            },recordedOnly:true);return true;
        }

        private void UpdateIkarResidents()
        {
            UpdateIkarWalker("estate-ikar-neighbor",IkarNeighborRoute,ref _ikarNeighborStop,ref _ikarNeighborWait,.9f);
            UpdateIkarWalker("estate-ikar-watch",IkarCaretakerRoute,ref _ikarCaretakerStop,ref _ikarCaretakerWait,.72f);
            UpdateIkarWalker("estate-park-ada",ParkAdaRoute,ref _parkAdaStop,ref _parkAdaWait,1.18f);
            UpdateIkarWalker("estate-park-mirek",ParkMirekRoute,ref _parkMirekStop,ref _parkMirekWait,.88f);
            UpdateIkarWalker("estate-park-irena",ParkIrenaRoute,ref _parkIrenaStop,ref _parkIrenaWait,.70f);
            for(int i=0;i<Promenades.Length;i++)
                UpdateIkarWalker(PromenadeIds[i],Promenades[i],ref _promenadeStop[i],ref _promenadeWait[i],.8f+.095f*i);
            UpdateSeasonalEvent();
        }

        // A shared short look-ahead keeps walkers outside shop counters and other routes.
        private readonly RaycastHit[] _walkerHits=new RaycastHit[12];
        private bool WalkerClear(Transform actor,Vector3 direction,float reach){
            Vector3 foot=actor.position+Vector3.up*.39f;
            int n=Physics.CapsuleCastNonAlloc(foot,foot+Vector3.up*.97f,.31f,direction,_walkerHits,reach,~0,QueryTriggerInteraction.Ignore);
            if(n==_walkerHits.Length)return false;
            for(int i=0;i<n;i++){
                var hit=_walkerHits[i].collider;
                if(hit!=null&&!hit.transform.IsChildOf(actor))return false;
            }
            if(_adventureKluska!=null){
                var gap=_adventureKluska.transform.position-actor.position;
                if(Vector3.Dot(gap,direction)>0&&(gap-direction*reach).sqrMagnitude<.65f)return false;
            }
            return true;
        }

        private void GreetWalker(string id,EstateActor actor){
            if(Time.unscaledTime<actor.lastGreeting||_adventureRadioOpen||_adventureEnding)return;
            var t=actor.root.transform;
            if(!CanHear(t,_adventurePlayer.transform,3f))return;
            actor.lastGreeting=Time.unscaledTime+42+actor.walkSlot%15;
            actor.greetEndAt=Time.unscaledTime+.85f;
            actor.motion?.FilmLookAt(_adventurePlayer.transform,.65f);
            FaceListener(t,_adventurePlayer.transform);
            if((actor.walkSlot&1)==0)actor.motion?.OneShot("wave",.67f);
            else actor.motion?.Acknowledge();
            if(Time.unscaledTime<_socialNextAt||_adventureKluska==null||AmbientSpeechBusy())return;
            bool nearby=(_adventureKluska.transform.position-t.position).sqrMagnitude<10;
            var p=_adventureProgress;
            string line=id switch {
                "estate-courier" when p.estateSecretFound&&!p.courierStamped=>"Paragon zero? Znam adres. Mieszkanie też zero. Winda odmawia współpracy.",
                "estate-park-mirek" when p.parishDecision!=0=>"Dali mi z powrotem siedemnaście minut. Zdążyłem zadzwonić do córki.",
                "estate-park-irena" when p.dogCarrying=>"Kluska! Klucz się oddaje, to nie jest kość z wkładką.",
                "estate-cine-usher" when p.cinemaShown=>"Recenzje świetne. Jedna gwiazdka od każdego z pięciu widzów.",
                "estate-neighbor" when p.estateSolved=>"Od kiedy wyłączyli antenę, odbieram tylko sąsiada. W stereo.",
                "estate-mother" when nearby=>"Kluska, pilnuj Asi. Piotra ostatnio puściłam samego po chleb.",
                "estate-ikar-watch" when nearby=>"Tylko pies czyta tabliczkę o zakazie wstępu. I on jeden ma tu meldunek.",
                _=>""
            };
            if(!CanSpeakAmbient(line,Time.unscaledTime)||!TryShowAmbientLine(t,line,5,true))return;
            _ambientLastPlayed[line]=Time.unscaledTime;_socialNextAt=Time.unscaledTime+17;
            if(nearby&&!p.dogStay&&!p.dogCarrying&&LoboAdventureRules.ActiveScent(p)=="")_kluskaMotion?.OneShot("wag-tail",.9f);
        }

        private void UpdateIkarWalker(string id,Vector3[] route,ref int stop,ref float wait,float speed)
        {
            if(!_estateActors.TryGetValue(id,out var actor)||actor.root==null||_adventurePlayer==null)return;
            var t=actor.root.transform;
            float clock=Time.unscaledTime;
            if(InConversation(t)||ResidentGestureBusy(t)||_adventureRadioOpen||clock<actor.retryWalkAt){actor.walkElapsed=0;actor.motion?.Locomotion("idle");return;}
            if(actor.greetEndAt>0){
                if(clock<actor.greetEndAt){actor.walkElapsed=0;actor.motion?.Locomotion("idle");return;}
                actor.greetEndAt=0;actor.motion?.FilmLookRelease();
            }
            var toPlayer=_adventurePlayer.transform.position-t.position;toPlayer.y=0;
            float distanceSq=toPlayer.sqrMagnitude;
            bool focused=_adventureFocus!=null&&_adventureFocus.Id==id;
            var destination=route[stop]-t.localPosition;destination.y=0;
            if(distanceSq<9.0f)GreetWalker(id,actor);
            // Close passersby continue their route unless actually crossing our
            // lane or selected for interaction. No radius-wide freeze.
            if(clock<actor.greetEndAt||focused&&distanceSq<4f||LoboAdventureRules.ResidentYield(Mathf.Sqrt(distanceSq),
                Vector3.Dot(destination.normalized,toPlayer.normalized))){
                actor.walkElapsed=0;actor.motion?.Locomotion("idle");return;
            }
            if(clock<wait){actor.walkElapsed=0;actor.motion?.Locomotion("idle");return;}
            bool distant=distanceSq>=400f&&actor.motion!=null&&actor.motion.OffscreenResident;
            float dt=LoboAdventureRules.WalkerStep(ref actor.walkElapsed,Time.frameCount,actor.walkSlot,distant?distanceSq:0f,Time.unscaledDeltaTime);
            if(dt<=0f)return;
            Vector3 delta=route[stop]-t.localPosition;
            if(delta.sqrMagnitude<.035f)
            {
                float dwell=LoboAdventureRules.ResidentDwell(actor.walkSlot,stop,false);
                if(stop==0){
                    if(route==MotherRoute)dwell=17;
                    else if(route==CourierRoute)dwell=6;
                    else if(route==NeighborRoute)dwell=11;
                    else for(int i=0;i<Promenades.Length;i++)if(route==Promenades[i])dwell=7+3*i;
                }
                // The courier checks the returns cabinet. His neighbour audits the queue
                // from the other end of the lane, without leaving their collision-tested paths.
                bool pickup=route==CourierRoute&&stop==1;
                bool audit=route==MotherRoute&&stop==3;
                bool search=route==ParkAdaRoute&&stop==0&&!_adventureProgress.foundWinder;
                if(pickup||audit||search){
                    var interest=search?new Vector3(7.43f,0,-78.6f):new Vector3(-14.97f,0,-62.2f);
                    var direction=interest-t.localPosition;direction.y=0;
                    if(direction.sqrMagnitude>.001f)t.localRotation=Quaternion.LookRotation(direction);
                    dwell=pickup&&_adventureProgress.parcelChoice==0?8:LoboAdventureRules.ResidentDwell(actor.walkSlot,stop,true);
                    actor.motion?.OneShot(audit?"clapping":"wave",1.25f);
                    float now=Time.unscaledTime;
                    if(now>=_socialNextAt&&now>=_adventureToastUntil&&!AmbientSpeechBusy()&&CanHear(_adventurePlayer.transform,t,8)){
                        string line=search?"Kluska, błyszczy coś w trawie. Albo kluczyk, albo ząb prezesa.":
                            audit&&_adventureProgress.jarStage==2?"Na 7C cicho jak makiem zasiał. Kto teraz będzie świadkiem?":
                            audit?(_adventureProgress.parcelChoice==2?"Zięć zaginął, córka prezesem. Wreszcie jakiś awans.":"Sprawdzam, czy Zenek liczy minuty z przerwą na papierosa."):
                            _adventureProgress.parcelChoice==1?"Minuty wróciły do ludzi. Za pobraniem, bo cudów nie ma.":
                            _adventureProgress.parcelChoice==2?"Awizo dla pani prezes. Nie budzić do wyborów.":
                            UnityEngine.Random.value<.5f?"Paczka dla całego bloku. Proszę podpisać jednym charakterem pisma.":"Adresat zbiorowy. Wszyscy w domu, nikogo nie zastałem.";
                        if(CanSpeakAmbient(line,now)&&TryShowAmbientLine(t,line,4,true)){
                            _ambientLastPlayed[line]=now;_socialNextAt=now+18;
                        }
                    }
                }
                bool buying=route==ParkIrenaRoute&&stop==5;
                bool vigil=route==ParkMirekRoute&&stop==7;
                stop=(stop+1)%route.Length;
                wait=Time.unscaledTime+(buying?14f:vigil?21f:dwell);
                if(!buying&&!vigil&&!pickup&&!audit&&!search&&distanceSq<225f){
                    // Stroll, pause, adjust a sleeve, glance toward a landmark.
                    // Distinct poses, no fabricated audio or perpetual waving.
                    if((actor.walkSlot+stop)%3==0)actor.motion?.Acknowledge();
                }
                if(buying||vigil){
                    t.localRotation=Quaternion.Euler(0,180,0);
                    actor.motion?.OneShot("wave",1);
                    if(CanHear(t,_adventurePlayer.transform,9)&&Time.unscaledTime>=_socialNextAt&&!AmbientSpeechBusy()){
                        bool dog=_adventureKluska!=null&&Vector3.Distance(t.position,_adventureKluska.transform.position)<5;
                        string line=dog&&vigil?"Kluska, łapa. O, pierwsza osoba na tym osiedlu, co sama podaje rękę.":dog?"Dla Kluski parówka. Dla pani wydruk składu na własne ryzyko.":vigil?
                            "Miałem minutę ciszy. Urząd potrącił mi ją z wypłaty.":UnityEngine.Random.value<.5f?
                            "Bułki są z dziś. Cena już z przyszłego roku.":"Poproszę reklamówkę. Zakupy się nie zmieszczą, ale paragon może.";
                        if(CanSpeakAmbient(line,Time.unscaledTime)&&TryShowAmbientLine(t,line,4,true)){
                            _ambientLastPlayed[line]=Time.unscaledTime;_socialNextAt=Time.unscaledTime+14;
                        }
                    }
                }
                actor.motion?.Locomotion("idle");return;
            }
            Vector3 old=t.localPosition;
            Vector3 heading=Time.unscaledTime<actor.detourUntil?actor.detour:delta.normalized;
            float stride=Mathf.Min(speed*dt,delta.magnitude);
            if(!WalkerClear(t,heading,stride+.10f)){
                Vector3 side=Vector3.Cross(Vector3.up,delta.normalized);
                // Passing walkers pick the right-hand diagonal first. Opposite
                // headings therefore separate rather than choose the same lane.
                Vector3 diagonal=(delta.normalized+side*.85f).normalized;
                if(!WalkerClear(t,diagonal,.88f)){
                    side=-side;diagonal=(delta.normalized+side*.85f).normalized;
                }
                if(!WalkerClear(t,diagonal,.88f)){
                    diagonal=side;
                    if(!WalkerClear(t,diagonal,.88f))diagonal=-side;
                }
                if(!WalkerClear(t,diagonal,.88f)){
                    actor.retryWalkAt=Time.unscaledTime+.38f+(actor.walkSlot%5)*.11f;
                    actor.motion?.Locomotion("idle");return;
                }
                heading=actor.detour=diagonal;actor.detourUntil=Time.unscaledTime+.82f/Mathf.Max(.3f,speed);
            }
            stride*=LoboAdventureRules.TurnStride(Vector3.Dot(t.localRotation*Vector3.forward,heading));
            t.localPosition=old+heading*stride;
            t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.LookRotation(heading,Vector3.up),1-Mathf.Exp(-7f*dt));
            actor.motion?.MoveAt(Vector3.Distance(old,t.localPosition)/Mathf.Max(.001f,dt),false,dt);
        }
    }
}
