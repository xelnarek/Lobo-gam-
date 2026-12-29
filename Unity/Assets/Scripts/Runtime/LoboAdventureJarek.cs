using UnityEngine;

namespace Lobo.UnityRuntime
{
    // One small independent street case. No radio, supernatural event or main clue mutation.
    public sealed partial class LoboUnityShell
    {
        private const string JarekGreeting="Siemano, Soprano! Ktoś ukradł ciszę na Ikarze. Najpierw zniknęła, potem przyszło rozliczenie za trzy megawaty spokoju.";
        private const string JarekBread="Raz kupiłem tak stare bułki, że włożone do tostera odtworzyły hejnał z osiemdziesiątego siódmego. Na fakturze wpisano instrument dęty.";
        private const string JarekSetup="Mam trzy czujniki. A przy rurach, B przy wejściu do parku, C przy zachodniej alejce. Kluska znajdzie wskaźnik na ostatnim. Zapisz kolejność znaków i wróć do mojego rejestratora.";
        private void BuildJarekCase()
        {
            // North side of the Bulwar, off the main 4 m path and clear of the stairway.
            EstateActorAt("Dozorca","estate-jarek","Jarek / Dekoder",new Vector3(7.5f,0,-45.0f),1.79f);
            var navy=new Color(.085f,.14f,.22f);var amber=new Color(.83f,.57f,.23f);
            var steel=new Color(.40f,.48f,.52f);var cream=new Color(.92f,.89f,.76f);
            void Recorder(string id,string name,string caption,Vector3 at,bool desk){
                // One solid case; decorative knobs, grille and print have no colliders.
                AdventureTarget(name,id,"Sprawdź autonomiczny rejestrator Jarka",at+Vector3.up*.48f,
                    new Vector3(desk?.64f:.42f,.96f,.30f),navy);
                _adventureCreateBlock("Dekoder / panel z emalii",at+new Vector3(0,.69f,-.16f),new Vector3(desk?.58f:.36f,.25f,.025f),steel,false);
                _adventureCreateBlock("Dekoder / uszczelka",at+new Vector3(0,.965f,0),new Vector3(desk?.66f:.44f,.035f,.32f),amber,false);
                for(int i=0;i<3;i++)
                    _adventureCreateBlock("Dekoder / kontrolka",at+new Vector3((i-1)*.092f,.37f,-.17f),new Vector3(.05f,.05f,.026f),i==1?cream:amber,false);
                // Depth-tested close-readable plate on the panel, not a floating billboard.
                Line000Print(_adventureRoot.transform,caption,at+new Vector3(0,.72f,-.178f),desk?.54f:.33f,cream);
            }
            Recorder("estate-jarek-recorder","Rejestrator Dekodera","DEKODER",new Vector3(8.15f,0,-43.1f),true);
            Recorder("estate-jarek-a","Punkt A / echo rur","A / ECHO",new Vector3(-7.3f,0,-59.2f),false);
            Recorder("estate-jarek-b","Punkt B / nawiew","B / NAWIEW",new Vector3(5.1f,.07f,-75.5f),false);
            Recorder("estate-jarek-c","Punkt C / ślad Kluski","C / ŚLAD",new Vector3(-10.2f,.07f,-94.5f),false);
        }

        private bool TryJarekInteraction(string id)
        {
            if(!id.StartsWith("estate-jarek",System.StringComparison.Ordinal))return false;
            var p=_adventureProgress;
            if(p.finaleStarted)return true;
            if(id=="estate-jarek"){
                if(p.jarekStage==0){
                    OpenEstateDialogue("Jarek / Dekoder",JarekGreeting,new[]{"Podejmuję sprawę ciszy.","A co z tymi starymi bułkami?"},choice=>{
                        if(choice==0){LoboAdventureRules.BeginJarek(p);SetAdventureStatus(JarekSetup);}
                        else SetAdventureStatus(JarekBread);
                        return false;
                    },recordedOnly:true);
                }else if(p.jarekStage==1){
                    OpenEstateDialogue("Jarek / Dekoder","Moje słuchawki są białe, bo od dwóch lat nie zapłaciłem za kolor. Pokaż, który odgłos udało się złapać.",
                        new[]{"Gdzie następny punkt?","A anegdota o bułkach?"},choice=>{
                        SetAdventureStatus(choice==0?LoboAdventureRules.JarekHint(p):JarekBread);return false;
                    },recordedOnly:true);
                }else if(p.jarekStage==2){
                    OpenEstateDialogue("Jarek / Dekoder","Wyszło szyfrowanie ciszy. Ktoś skopiował ten sam odgłos do trzech głośników, żeby naliczyć trzy opłaty. Kluska wywęszyła prowizję.",
                        new[]{"Zamknijmy sprawę."},choice=>{
                        if(LoboAdventureRules.FinishJarek(p)){_audio?.PlayStamp();SetAdventureStatus(LoboAdventureRules.CanHearJarekGarage(p)?LoboAdventureRules.JarekGarageLead:LoboAdventureRules.JarekReward);}
                        return true;
                    },recordedOnly:true);
                }else{
                    OpenEstateDialogue("Jarek / Dekoder","Cisza odzyskana. Teraz sąsiedzi kłócą się, komu przypadnie. Za ścianą!",new[]{"Słyszałeś coś o Piotrze?","Co z certyfikatem?"},
                        choice=>{SetAdventureStatus(choice==0?(LoboAdventureRules.CanHearJarekGarage(p)?LoboAdventureRules.JarekGarageLead:
                            "Mam tylko wspomnienie sprzed dzisiejszego zniknięcia. Najpierw popytaj świadków, żebyśmy nie pogubili chronologii."):LoboAdventureRules.JarekReward);return false;},recordedOnly:true);
                }
                return true;
            }
            if(p.jarekStage==0){SetAdventureStatus("To niezależne czujniki Jarka. Porozmawiaj z nim na północnym Bulwarze Ikara.");return true;}
            if(id=="estate-jarek-recorder"){
                if(p.jarekStage!=1){SetAdventureStatus(LoboAdventureRules.JarekHint(p));return true;}
                if((p.jarekSignals&7)!=7){SetAdventureStatus(LoboAdventureRules.JarekHint(p));return true;}
                string notes=string.Join("\n",LoboAdventureRules.JarekNotes);
                OpenEstateDialogue("Rejestrator / trzy przyciski",notes+"\nUłóż sygnały zgodnie z kolejnością zapisu; dźwięk nie jest potrzebny.",
                    new[]{"▲  TRÓJKĄT","●  KOŁO","■  KWADRAT"},symbol=>{
                        bool correct=LoboAdventureRules.PressJarekRecorder(p,symbol);
                        if(correct)_audio?.PlayPin();
                        SetAdventureStatus(!correct?"Błędna kolejność. Licznik wrócił do 0/3. Odczytaj notatki; można próbować bez limitu.":
                            p.jarekStage==2?"3/3 • Kaseta odzyskana. To potrójnie naliczony odgłos, nie tajemnicza audycja. Wróć do Jarka.":"Prawidłowy symbol • "+p.jarekSequence+"/3. Wybierz następny.");
                        return p.jarekStage==2;
                    },recordedOnly:true,voiceGreeting:false);
                return true;
            }
            int point=id=="estate-jarek-a"?0:id=="estate-jarek-b"?1:id=="estate-jarek-c"?2:-1;
            if(point<0)return false;
            bool dogNear=_adventureKluska!=null&&_adventureFocus!=null&&
                (_adventureKluska.transform.position-_adventureFocus.transform.position).sqrMagnitude<16f;
            if(p.jarekStage==1&&point==2&&(p.jarekSignals&4)==0&&!dogNear){
                SetAdventureStatus("Kluska musi podejść pod osłonę. Przywołaj ją lub poczekaj tu chwilę.");return true;
            }
            bool added=LoboAdventureRules.RecordJarekSignal(p,point,dogNear);
            if(added){
                _audio?.PlayPin();
                if(point==2){_kluskaMotion?.OneShot("wag-tail",1);EnsureKluskaBark();TryPlayKluskaBark(.45f);}
            }
            SetAdventureStatus(LoboAdventureRules.JarekNotes[point]);
            return true;
        }
    }
}
