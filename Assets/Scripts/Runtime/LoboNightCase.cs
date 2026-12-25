using System;

namespace Lobo.UnityRuntime
{
    // One local story. These facts never enter the ranked server archive.
    [Serializable]
    public sealed class LoboNightCase
    {
        public const int Tape=0, Kit=1, Torch=2, Clock=3;
        public const string OpeningNarration="Tu centrala. Dobry wieczór, detektywie. Pola nadawała z zakładu pogrzebowego. Na antenie zostało tylko pukanie. Zbadaj nagranie i apteczkę w studiu. Korytarz prowadzi do chłodni.";
        public const string AlarmNarration="Pola jest uwięziona. Ktoś usuwa dane z serwera. Mamy jeden patrol. Wybierz: ratunek albo zabezpieczenie dowodów.";
        public const string StudioNarration="Pola zostawiła ostatnie nagranie w studiu. Sprawdź magnetofon, zanim zniknie kolejny ślad.";
        public const string CorridorNarration="Jesteś w korytarzu. Drzwi chłodni są zamknięte. Na metalowej powierzchni zostały ślady.";
        public static string[] SuspectRoles => new[]{"księgowa","technik","nocny portier"};
        public static string NarrationResource(string line)
        {
            switch(line)
            {
                case OpeningNarration:return "Narration/Night/opening";
                case AlarmNarration:return "Narration/Night/alarm";
                case StudioNarration:return "Narration/Night/studio";
                case CorridorNarration:return "Narration/Night/corridor";
                default:return "";
            }
        }
        public int version=1, variant, photos, links, tests=3, pressure, order, errors;
        public int zone, prepared, hints, hinted;
        public bool kitOpened, earlyReport;
        public bool asked, statement, alarm, rescued, protectedCopy, playback;
        public int verdict, accused=-1, motive=-1;

        public bool drawer,ultraviolet,unlocked;
        public int wrongCodes;
        public bool OpenSafe(int code)
        {
            if(Closed || Pending || !drawer || !ultraviolet || unlocked || wrongCodes>=3)return false;
            if(code!=217){wrongCodes++;return false;}
            unlocked=true;
            if(tests<3)tests++;
            return true;
        }

        public bool Closed => verdict!=0;
        public bool LostWitness => pressure>=2 && !statement;
        public bool Has(int i) => i>=0 && i<4 && (photos & (1<<i))!=0;
        public bool Ready => (photos&7)==7 && alarm;
        public bool CanFileIncomplete => !Ready && alarm && asked && links!=0 && !Closed;
        public static int ZoneOf(int id) => id<2 ? 0 : 1;
        public bool InZone(int id) => id>=0 && id<4 && ZoneOf(id)==zone;
        public bool IsPrepared(int id) => id>=0 && id<4 && ((prepared|photos)&(1<<id))!=0;
        public bool CanPhotograph(int id) => !Closed && !Pending && InZone(id) && IsPrepared(id) && !Has(id);
        public bool MoveTo(int target)
        {
            if(Closed || Pending || target<0 || target>1 || target==zone)return false;
            zone=target; return true;
        }
        private bool CanInspect(int id) => !Closed && !Pending && InZone(id) && !Has(id) && !IsPrepared(id);
        public bool CanHint(int id) => CanInspect(id) && hints<3 && (hinted&(1<<id))==0;
        public string UseHint(int id)
        {
            if(!CanHint(id))return "";
            hinted|=1<<id;hints++;
            return new[]{"Szukaj różnicy między szumem a krótkimi impulsami.","Szukaj dokumentu, którego treść jest niemożliwa w rzeczywistości.","Sprawdź powierzchnię zamka, nie samą klamkę.","Sprawdź tył mechanizmu zamiast wskazówek."}[id];
        }
        private bool MarkPrepared(int id)
        {
            if(!CanInspect(id))return false;
            prepared|=1<<id;return true;
        }
        // Different evidence, different rules. Selecting a card is never sufficient.
        public bool TuneRecorder(int segment) => segment==1 && MarkPrepared(Tape);
        public bool OpenKit()
        {
            if(!CanInspect(Kit) || kitOpened)return false;
            kitOpened=true;return true;
        }
        public bool VerifyInvoice(int document) => kitOpened && document==2 && MarkPrepared(Kit);
        public int ScanTarget => variant==0 ? 1 : 2;
        public bool SweepTorch(int target) => target==ScanTarget && MarkPrepared(Torch);
        public bool TestClock(float angle,float pitch) => Math.Abs(angle)<=32 && Math.Abs(pitch)<30 && MarkPrepared(Clock);
        public bool Pending => !alarm && (photos & (photos-1))!=0;
        public string Initials => variant==0 ? "I.K." : "O.W.";
        public string Other => variant==0 ? "O.W." : "I.K.";
        public string[] Facts => new[]{
            "02:14  /  Pola na taśmie: „To nie są pomyłki księgowe. Oddaj kopię faktur!” Potem dwa krótkie impulsy i odgłos agregatu. Sprawdź, co mogło je wywołać.",
            "02:06  /  W apteczce kopie faktur za kremacje osób, które nadal żyją. Beneficjent przelewów: "+Initials+". Sam przelew nie przesądza, kto zamknął Polę.",
            "02:17  /  Latarka ujawniła wydruk logu chłodni B: rygiel zewnętrzny, karta "+Initials+". Zapis potwierdza zgodny odcisk palca. Zestaw to z beneficjentem przelewów.",
            "01:40  /  Budzik miał potwierdzić godzinę śmierci. Sprężyna pękła w marcu. Dziś jest listopad."
        };

        public bool Photograph(int id, float backAngle)
        {
            if(!CanPhotograph(id) || float.IsNaN(backAngle) || float.IsInfinity(backAngle)) return false;
            photos |= 1<<id;
            return true;
        }

        public bool Respond(bool sendPatrol)
        {
            if(Closed || !Pending) return false;
            alarm=true;
            rescued=sendPatrol;
            protectedCopy=!sendPatrol;
            return true;
        }

        public string Compare(int a,int b)
        {
            if(Closed || Pending || !Has(a) || !Has(b) || a==b) return "Wybierz dwa różne zdjęcia.";
            int pair=(1<<a)|(1<<b);
            int bit=1<<pair;
            if((links&bit)==0)
            {
                if(tests==0) return "Laboratorium zamknęło dyżur. Możesz nadal złożyć raport.";
                tests--;
                links|=bit;
            }
            switch(pair)
            {
                case 3: return "Wspólny motyw. Taśma wyjaśnia, czego szukała Pola w dokumentach.";
                case 5: return "Dwa sygnały to autotest przed zaryglowaniem. Nagranie i zamek dzielą trzy minuty.";
                case 6: return "Ślad osobowy. Porównaj inicjały beneficjenta z kartą otwierającą chłodnię.";
                default: return "Brak wspólnej osi czasu. Mechanizm nie pracował tej nocy.";
            }
        }

        public string Interview(int exhibit)
        {
            if(Closed || Pending) return "";
            if(LostWitness) return "Portier odłożył słuchawkę. Wróci z adwokatem.";
            if(statement) return "„Widziałem "+Initials+" przy ryglu. Kłamałem, bo dostaję premię od każdego pogrzebu.”";
            if(exhibit==-1)
            {
                asked=true;
                return pressure>0 ? "„Ostatni raz. Po drugiej nikt nie używał zamka. Mam teraz pracę.”" :
                    "„Po drugiej nikt nie używał zamka. U nas nawet umarli są punktualni.”";
            }
            if(!asked || (exhibit!=-2 && !Has(exhibit))) return "Najpierw zapytaj o nocny dyżur.";
            if(exhibit==Torch)
            {
                statement=true;
                return Interview(-1);
            }
            pressure++;
            if(LostWitness) return Interview(-1);
            return exhibit==-2 ? "„Grozisz mi? Jeszcze raz i kończymy.”" : exhibit==Tape ? "„Słyszy pan szum? U nas agregaty chodzą nawet po godzinach. To nie jest nazwisko.”" : exhibit==Kit ? "„Faktury to księgowość. Ja tylko sprawdzam, kto przychodzi i kto nie wychodzi.”" : "„Ten budzik nawet pogrzebu nie zdążyłby rozpocząć. Zostało ci jedno pytanie.”";
        }

        // Decimal digits encode the player's three ordered exhibits (one based).
        public bool Place(int id)
        {
            if(!Ready || Closed || playback || !Has(id) || id==Clock) return false;
            int digit=id+1;
            if(order%10==digit || order/10==digit) return false;
            order=order*10+digit;
            if(order>=100)
            {
                playback=order==213;
                if(!playback){ order=0; errors++; }
            }
            return true;
        }

        public bool Submit(int suspect,int reason)
        {
            if(Closed || (!CanFileIncomplete && (!playback || !Ready || !asked || links==0)) ||
                suspect<0 || suspect>2 || reason<0 || reason>2) return false;
            earlyReport=!Ready;
            accused=suspect;
            motive=reason;
            bool documented=(links&(1<<6))!=0 && (links&(1<<5))!=0;
            if(suspect!=variant || reason!=1) verdict=1;
            else if(earlyReport || !documented || (!statement && !protectedCopy) || errors>1) verdict=2;
            else verdict=rescued ? 4 : 3;
            return true;
        }

        public bool Valid => version==1 && variant>=0 && variant<=1 && photos>=0 && photos<16 &&
            wrongCodes>=0 && wrongCodes<=3 && tests>=0 && tests<=3 && pressure>=0 && pressure<=2 && verdict>=0 && verdict<=4 &&
            order>=0 && order<=213 && (!playback || order==213) &&
            zone>=0 && zone<=1 && prepared>=0 && prepared<16 && hints>=0 && hints<=3 && hinted>=0 && hinted<16 &&
            (!earlyReport || (Closed && verdict<=2 && alarm && asked && links!=0 && !Ready)) && (!Closed || playback || earlyReport);
    }
}
