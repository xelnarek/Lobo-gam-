using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    // Short, skippable live 3D scenes. The flashback set contains copies of actors,
    // never the playable character or evidence. No extra video download.
    public sealed partial class LoboUnityShell
    {
        private Transform _garageFilmMichal,_garageFilmPiotr,_garageFilmRadio;
        private AdventureModelMotion _garageMichalMotion,_garagePiotrMotion;
        private Renderer _garageRadioLamp;

        private static readonly string[] GarageFilmLines={
            "Piotr, radio złapało audycję, która jest dopiero jutro.",
            "To może wreszcie podadzą wynik meczu przed pierwszym gwizdkiem.",
            "Komunikat: planowana chwila wolnego została przesunięta na przyszły tydzień.",
            "Wyjąłem baterie, a ono podziękowało za oszczędzanie energii. Wtedy Piotr poszedł sprawdzić kwitek."
        };
        private static readonly string[] BombelFilmLines={
            "Piotr powiedział, że wyskoczy po bułki. Mówił poważnie. Nawet zapiął kurtkę.",
            "Bombel, u was ile właściwie trwa chwila?",
            "Zależy, czy zegar stoi w garażu, czy w lodówce. Dobra, mówmy o konkretach."
        };
        private static readonly string[] CinemaFilmLines={
            "Premiera: Ostatni na Księżyce. Tramwaj opóźniony z przyczyn kosmicznych.",
            "Proszę trzymać się poręczy. Następny przystanek: ciemna strona Księżyca.",
            "Koniec trasy. Wysiadać! Dalej jest już druga strefa."
        };
        private static readonly float[] GarageFilmTimes={0,5.1f,10.6f,16.3f,23.5f};

        private string FilmTitle(Interlude kind)
        {
            switch(kind){
                case Interlude.GarageFlashback:return "RETROSPEKCJA / GARAŻ MICHAŁA";
                case Interlude.BombelBriefing:return "BULWAR IKARA / ŚWIADEK 05";
                case Interlude.Cinema:return "KINO POD BLOKIEM / PREMIERA";
                case Interlude.Whistler:return "KLUSKA / SEN FILOZOFICZNY";
                case Interlude.Reunion:return "ODNALEZIONY / PIOTR";
                case Interlude.HomeMemory:return "19:15 / WCZEŚNIEJ W DOMU";
                case Interlude.HomeFinale:return "23:17 / POWRÓT DO DOMU";
                default:return "LOBO / PRZERYWNIK";
            }
        }

        private float FilmLength()
        {
            switch(_shot){
                case Interlude.GarageFlashback:return GarageFilmTimes[4];
                case Interlude.BombelBriefing:return 14.5f;
                case Interlude.Cinema:return 14f;
                case Interlude.Whistler:return 25.6f;
                case Interlude.Reunion:return 12f;
                case Interlude.HomeMemory:
                case Interlude.HomeFinale:return Mathf.Max(1f,_homeBeatTimes[4]);
                default:return 1f;
            }
        }

        private float FilmLens(float vertical,float minimumHorizontal)
        {
            float aspect=Mathf.Max(.36f,NW/Mathf.Max(1f,NH));
            float fitted=2f*Mathf.Atan(Mathf.Tan(minimumHorizontal*.5f*Mathf.Deg2Rad)/aspect)*Mathf.Rad2Deg;
            return Mathf.Clamp(Mathf.Max(vertical,fitted),35,89);
        }

        private void ApplyFilmFade(float duration)
        {
            if(_wash==null)return;
            float fade=_motionReduced?0:Mathf.Max(Mathf.Clamp01(1-_filmTime/.48f),Mathf.Clamp01(1-(duration-_filmTime)/.52f));
            _wash.style.backgroundColor=new Color(.014f,.019f,.028f,fade*.72f);
        }

        private bool TryStartCharacterFilm(string id)
        {
            if(!_adventureActive||_shot!=Interlude.None||_office==null||_adventureProgress==null)return false;
            int bit=id=="estate-michal"?LoboAdventureRules.FilmMichal:id=="estate-bombel"?LoboAdventureRules.FilmBombel:0;
            if(!LoboAdventureRules.CanMarkCharacterFilm(_adventureProgress,bit)||!_estateActors.TryGetValue(id,out var actor)||actor.root==null)return false;
            bool garage=bit==LoboAdventureRules.FilmMichal;
            if(garage&&!BuildGarageFilmStage())return false;
            if(!LoboAdventureRules.TryMarkCharacterFilm(_adventureProgress,bit)){if(garage)ClearHomeStage();return false;}
            StartInterlude(garage?Interlude.GarageFlashback:Interlude.BombelBriefing,garage?_garageFilmMichal:actor.root.transform);
            SaveAdventureProgress();return true;
        }

        private void CompleteCharacterFilm(Interlude ended)
        {
            bool garage=ended==Interlude.GarageFlashback;
            if(garage)ClearHomeStage();
            _garageRadioLamp=null;
            SaveAdventureProgress();
            // The very same normal dialogue opens after finishing OR skipping.
            // No clue is granted merely by watching the film.
            TryNeighborhoodInteraction(garage?"estate-michal":"estate-bombel");
        }

        private bool BuildGarageFilmStage()
        {
            var michal=LoadAdventureCharacter("Michal");var piotr=LoadAdventureCharacter("Piotr");
            if(michal==null||piotr==null||_adventureRoot==null)return false;
            ClearHomeStage();
            _homeStage=new GameObject("LOBO / garaż – plan filmowy");
            _homeStage.transform.SetParent(_adventureRoot.transform,false);
            _homeStage.transform.localPosition=new Vector3(0,0,180);
            var concrete=new Color(.31f,.34f,.34f);var steel=new Color(.13f,.19f,.22f);
            var rust=new Color(.49f,.23f,.12f);var timber=new Color(.33f,.21f,.13f);
            var cream=new Color(.80f,.76f,.63f);var dark=new Color(.055f,.069f,.08f);
            var glow=new Color(.95f,.61f,.25f);
            HomePart("Warsztat / posadzka",new Vector3(0,-.08f,-.5f),new Vector3(6.5f,.16f,7),concrete);
            HomePart("Warsztat / tylna ściana",new Vector3(0,2.15f,2.4f),new Vector3(6.5f,4.3f,.18f),new Color(.44f,.42f,.36f));
            HomePart("Warsztat / ściana boczna",new Vector3(-3.17f,2.15f,0),new Vector3(.16f,4.3f,4.8f),concrete);
            HomePart("Warsztat / sufit",new Vector3(0,4.25f,0),new Vector3(6.5f,.15f,6f),steel);
            HomePart("Warsztat / brama",new Vector3(2.2f,1.18f,2.30f),new Vector3(1.7f,2.36f,.09f),steel);
            for(int i=0;i<8;i++)HomePart("Brama / lamela",new Vector3(2.2f,.17f+i*.29f,2.24f),new Vector3(1.7f,.035f,.055f),dark);
            HomePart("Stół warsztatowy / blat",new Vector3(-.25f,1.02f,1.77f),new Vector3(3.1f,.12f,.85f),timber);
            for(int i=0;i<3;i++)HomePart("Stół / noga stalowa",new Vector3(-1.65f+i*1.40f,.51f,1.74f),new Vector3(.12f,1.02f,.65f),steel);
            HomePart("Ściana narzędzi",new Vector3(-.65f,1.94f,2.27f),new Vector3(2.65f,.92f,.075f),steel);
            for(int i=0;i<6;i++){
                float x=-1.60f+i*.36f;
                HomePart("Tablica / narzędzie",new Vector3(x,1.94f,2.21f),new Vector3(.065f,.49f-(i%3)*.07f,.05f),i%2==0?cream:rust,PrimitiveType.Cube,new Vector3(0,0,i%2==0?-15:15));
                HomePart("Tablica / uchwyt",new Vector3(x,2.16f,2.19f),new Vector3(.11f,.065f,.06f),dark);
            }
            HomePart("Skrzynka narzędziowa",new Vector3(-1.22f,1.18f,1.65f),new Vector3(.52f,.25f,.37f),rust);
            HomePart("Skrzynka / uchwyt",new Vector3(-1.22f,1.33f,1.65f),new Vector3(.29f,.07f,.055f),steel);
            HomePart("Kwitek",new Vector3(.76f,1.09f,1.55f),new Vector3(.26f,.015f,.18f),cream,PrimitiveType.Cube,new Vector3(0,12,0));
            for(int i=0;i<3;i++)HomePart("Nadruk na kwitku",new Vector3(.76f,1.101f,1.51f+i*.04f),new Vector3(.17f,.005f,.011f),dark);
            _garageFilmRadio=new GameObject("Radio z przyszłości").transform;_garageFilmRadio.SetParent(_homeStage.transform,false);
            _garageFilmRadio.localPosition=new Vector3(-.12f,1.23f,1.66f);
            HomePart("Radio / drewniana obudowa",Vector3.zero,new Vector3(.63f,.36f,.25f),timber,PrimitiveType.Cube,null,_garageFilmRadio);
            HomePart("Radio / skala",new Vector3(-.10f,.072f,-.134f),new Vector3(.32f,.11f,.018f),dark,PrimitiveType.Cube,null,_garageFilmRadio);
            _garageRadioLamp=HomePart("Radio / święcąca skala",new Vector3(-.10f,.072f,-.148f),new Vector3(.28f,.034f,.009f),glow,PrimitiveType.Cube,null,_garageFilmRadio).GetComponent<Renderer>();
            for(int i=0;i<5;i++)HomePart("Radio / głośnik",new Vector3(.14f+i*.026f,-.025f,-.137f),new Vector3(.012f,.18f,.014f),steel,PrimitiveType.Cube,null,_garageFilmRadio);
            HomePart("Radio / pokrętło",new Vector3(-.20f,-.10f,-.145f),new Vector3(.080f,.025f,.080f),cream,PrimitiveType.Cylinder,new Vector3(90,0,0),_garageFilmRadio);
            HomePart("Radio / antena",new Vector3(.25f,.30f,0),new Vector3(.022f,.35f,.022f),cream,PrimitiveType.Cylinder,new Vector3(0,0,-12),_garageFilmRadio);
            HomePart("Półka / puszki",new Vector3(1.70f,1.54f,2.12f),new Vector3(1.25f,.075f,.40f),timber);
            for(int i=0;i<3;i++)HomePart("Puszka oleju",new Vector3(1.35f+i*.35f,1.70f,2.10f),new Vector3(.20f,.22f,.20f),i%2==0?rust:steel,PrimitiveType.Cylinder);
            HomePart("Świetlówka warsztatowa",new Vector3(-.35f,2.62f,.60f),new Vector3(1.5f,.10f,.15f),cream);
            HomeLamp("Garaż / ciepła świetlówka",new Vector3(-.35f,2.42f,.60f),new Color(1f,.81f,.62f),1.85f,6f);
            HomeLamp("Garaż / chłodne wypełnienie",new Vector3(2.1f,2.1f,-1.2f),new Color(.48f,.65f,1f),.95f,5.6f);
            HomeLamp("Garaż / doświetlenie radia",new Vector3(-.15f,1.9f,.85f),new Color(1f,.72f,.41f),.55f,2.8f);
            _garageFilmMichal=SpawnAdventureModel(michal,_homeStage.transform,"Garaż / Michał",1.81f).transform;
            _garageFilmPiotr=SpawnAdventureModel(piotr,_homeStage.transform,"Garaż / Piotr",1.85f).transform;
            _garageFilmMichal.localPosition=new Vector3(-.92f,0,.52f);_garageFilmMichal.localRotation=Quaternion.Euler(0,110,0);
            _garageFilmPiotr.localPosition=new Vector3(.94f,0,.54f);_garageFilmPiotr.localRotation=Quaternion.Euler(0,-110,0);
            _garageMichalMotion=AdventureModelMotion.Attach(_garageFilmMichal.gameObject,"AdventureCC0/Michal",1.81f);
            _garagePiotrMotion=AdventureModelMotion.Attach(_garageFilmPiotr.gameObject,"AdventureCC0/Piotr",1.85f);
            _garageMichalMotion?.Locomotion("idle");_garagePiotrMotion?.Locomotion("idle");
            return true;
        }

        private void TickGarageFilm()
        {
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            int beat=0;while(beat<3&&_filmTime>=GarageFilmTimes[beat+1])beat++;
            if(beat!=_spoken){
                _spoken=beat;_speaker.text=beat==1?"PIOTR":beat==2?"RADIO":"MICHAŁ";
                _subtitle.text=AdventureCopy(GarageFilmLines[beat]);NightVoice(GarageFilmLines[beat]);
                var motion=beat==1?_garagePiotrMotion:beat==2?null:_garageMichalMotion;
                motion?.SpeakFor(GarageFilmTimes[beat+1]-GarageFilmTimes[beat]);motion?.OneShot("wave",.9f);
                if(beat==2)_audio?.PlayPin();
                if(beat==3)_garagePiotrMotion?.OneShot("wave",.8f);
                // One material change per beat, no per-frame material creation or strobe.
                if(_garageRadioLamp!=null)
                    _garageRadioLamp.sharedMaterial=EstateMaterial(beat==2?new Color(.97f,.72f,.33f):new Color(.47f,.36f,.19f));
            }
            ApplyFilmFade(FilmLength());
        }

        private void FrameGarageFilm()
        {
            if(_office==null||_homeStage==null)return;
            int beat=Mathf.Clamp(_spoken,0,3);
            float t=_motionReduced?0:Mathf.Clamp01((_filmTime-GarageFilmTimes[beat])/(GarageFilmTimes[beat+1]-GarageFilmTimes[beat]));
            Vector3 eye,look;float lens;
            if(beat==0||beat==3){eye=new Vector3(0,1.78f,-3.15f);look=new Vector3(0,1.13f,.72f);lens=50;}
            else if(beat==1){eye=new Vector3(-.20f,1.66f,-1.0f);look=_garageFilmPiotr.localPosition+Vector3.up*1.43f;lens=45;}
            else{eye=new Vector3(-.15f,1.65f,.48f);look=_garageFilmRadio.localPosition;lens=42;}
            eye+=new Vector3(t*.13f,0,t*.11f);
            var worldEye=_homeStage.transform.TransformPoint(eye);var worldLook=_homeStage.transform.TransformPoint(look);
            _office.fieldOfView=FilmLens(lens,beat==0||beat==3?39:28);
            _office.transform.SetPositionAndRotation(worldEye,Quaternion.LookRotation(worldLook-worldEye,Vector3.up));
        }

        private void TickCinemaFilm()
        {
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            float t=Mathf.Clamp01(_filmTime/10f);
            _moonTram.localPosition=new Vector3(4+6*t,2+1.95f*t*t,-162.43f);
            _moonTram.localRotation=Quaternion.Euler(0,0,_motionReduced?0:30*t);
            int beat=_filmTime<4.6f?0:_filmTime<9.5f?1:2;
            if(beat!=_spoken){
                _spoken=beat;_speaker.text=beat==0?"FELEK / PROJEKCJA":"ZAPOWIEDŹ TRAMWAJOWA";
                _subtitle.text=AdventureCopy(CinemaFilmLines[beat]);NightVoice(CinemaFilmLines[beat]);_audio?.PlayPin();
            }
            ApplyFilmFade(FilmLength());
        }

        private void FrameCinemaFilm()
        {
            if(_office==null||_adventureRoot==null||_moonTram==null)return;
            float t=_motionReduced?0:Mathf.Clamp01(_filmTime/FilmLength());
            bool close=_spoken==1;
            var eye=close?new Vector3(7.7f+t,3.55f,-155.8f):new Vector3(8,3.20f,-148.7f);
            var look=close?_moonTram.localPosition:new Vector3(8,3.5f,-162.6f);
            var worldEye=_adventureRoot.transform.TransformPoint(eye);var worldLook=_adventureRoot.transform.TransformPoint(look);
            _office.fieldOfView=FilmLens(close?43:53,close?30:43);
            _office.transform.SetPositionAndRotation(worldEye,Quaternion.LookRotation(worldLook-worldEye,Vector3.up));
        }

        private void FinishCinemaFilm()
        {
            if(_moonTram!=null){_moonTram.localPosition=new Vector3(10,3.95f,-162.43f);_moonTram.localRotation=Quaternion.Euler(0,0,_motionReduced?0:30);}
            _adventureProgress.cinemaShown=true;SaveAdventureProgress();
            SetAdventureStatus("Koniec trasy. Wysiadać! Dalej jest już druga strefa.");
        }
    }
}
