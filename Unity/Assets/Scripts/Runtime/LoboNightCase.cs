using System;

namespace Lobo.UnityRuntime
{
    // One local story. These facts never enter the ranked server archive.
    [Serializable]
    public sealed class LoboNightCase
    {
        public const int Tape=0, Kit=1, Torch=2, Clock=3;
        public int version=1, variant, photos, links, tests=3, pressure, order, errors;
        public bool asked, statement, alarm, rescued, protectedCopy, playback;
        public int verdict, accused=-1, motive=-1;

        public bool Closed => verdict!=0;
        public bool LostWitness => pressure>=2 && !statement;
        public bool Has(int i) => i>=0 && i<4 && (photos & (1<<i))!=0;
        public bool Ready => (photos&7)==7 && alarm;
        public bool Pending => !alarm && (photos & (photos-1))!=0;
        public string Initials => variant==0 ? "I.K." : "O.W.";
        public string Other => variant==0 ? "O.W." : "I.K.";
        public string[] Facts => new[]{
            "02:14  /  Głos Poli na taśmie. „Oddaj faktury za fikcyjne kremacje!” Potem dwa sygnały zamka i odgłos agregatu.",
            "02:06  /  W apteczce kopia faktur za kremacje żywych klientów. Przelewy na konto "+Initials+" Zlecenia podpisał dyrektor.",
            "02:17  /  Pod baterią wydruk z zamka. Chłodnia B, rygiel zewnętrzny. Karta "+Initials+" Posiadacz potwierdził odciskiem palca.",
            "01:40  /  Budzik miał potwierdzić godzinę śmierci. Sprężyna pękła w marcu. Dziś jest listopad."
        };

        public bool Photograph(int id, float backAngle)
        {
            if(Closed || Pending || id<0 || id>3 || Has(id) || !(Math.Abs(backAngle)<=32)) return false;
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
            return exhibit==-2 ? "„Grozisz mi? Jeszcze raz i kończymy.”" : "„To nie dowodzi użycia zamka. Zostało ci jedno pytanie.”";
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
            if(Closed || !playback || !Ready || !asked || links==0 ||
                suspect<0 || suspect>2 || reason<0 || reason>2) return false;
            accused=suspect;
            motive=reason;
            bool documented=(links&(1<<6))!=0 && (links&(1<<5))!=0;
            if(suspect!=variant || reason!=1) verdict=1;
            else if(!documented || (!statement && !protectedCopy) || errors>1) verdict=2;
            else verdict=rescued ? 4 : 3;
            return true;
        }

        public bool Valid => version==1 && variant>=0 && variant<=1 && photos>=0 && photos<16 &&
            tests>=0 && tests<=3 && pressure>=0 && pressure<=2 && verdict>=0 && verdict<=4 &&
            order>=0 && order<=213 && (!playback || order==213) && (!Closed || playback);
    }
}
