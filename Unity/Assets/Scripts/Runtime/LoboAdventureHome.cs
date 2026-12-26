using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    // An isolated domestic set. The actual adventure player, quest objects and save never move here.
    public sealed partial class LoboUnityShell
    {
        private GameObject _homeStage;
        private Transform _homeAsia,_homePiotr,_homeDog,_homePhone;
        private AdventureModelMotion _homeAsiaMotion,_homePiotrMotion,_homeDogMotion;
        private static readonly string[] HomeMemoryLines={
            "Piotr, po chleb. Nie po przygodę życia.",
            "Zaraz wracam. Mam listę, portfel i plan. Czego więcej potrzeba?",
            "Telefon. Zostawiłeś go przy czajniku, geniuszu.",
            "Kluska, widziałaś? Plan miał wszystko oprócz planu B."
        };
        private static readonly string[] HomeFinaleLines={
            "Jestem! Bułki całe, ale paragon przeżył przygodę większą ode mnie.",
            "Dwie godziny. Następnym razem zamawiam ci eskortę do piekarni.",
            "Kluska dostaje premię. W końcu ma lepszą nawigację niż ja.",
            "Piotr, odłóż torbę. Kluska już przeprowadza kontrolę jakości."
        };
        private readonly float[] _homeBeatTimes=new float[5];
        private static readonly float[] HomeMemoryVoiceDurations={2.40f,3.72f,3.00f,3.38f};
        private static readonly float[] HomeFinaleVoiceDurations={4.66f,4.06f,4.10f,4.20f};
        private bool HomeInterlude => _shot==Interlude.HomeMemory||_shot==Interlude.HomeFinale;

        private GameObject HomePart(string name,Vector3 position,Vector3 scale,Color color,PrimitiveType shape=PrimitiveType.Cube,Vector3? rotation=null,Transform parent=null)
        {
            var go=GameObject.CreatePrimitive(shape);go.name=name;
            go.transform.SetParent(parent!=null?parent:_homeStage.transform,false);
            go.transform.localPosition=position;go.transform.localScale=scale;
            if(rotation.HasValue)go.transform.localRotation=Quaternion.Euler(rotation.Value);
            var collider=go.GetComponent<Collider>();if(collider!=null)collider.enabled=false;
            go.GetComponent<Renderer>().sharedMaterial=EstateMaterial(color);
            return go;
        }
        private void HomeLamp(string name,Vector3 position,Color color,float intensity,float range)
        {
            var go=new GameObject(name);go.transform.SetParent(_homeStage.transform,false);go.transform.localPosition=position;
            var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;
            light.shadows=LightShadows.None;
        }
        private void HomeCaption(string text,Vector3 position,float scale,Color color)
        {
            var go=new GameObject("Dom / napis");go.transform.SetParent(_homeStage.transform,false);go.transform.localPosition=position;
            go.transform.localRotation=Quaternion.identity;
            var label=go.AddComponent<TextMesh>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;label.text=text;label.color=color;label.fontSize=44;
            label.characterSize=scale;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
        }
        private bool BuildHomeStage(bool finale)
        {
            var asia=LoadAdventureCharacter("Joanna");var piotr=LoadAdventureCharacter("Piotr");var dog=LoadAdventureCharacter("Kluska");
            if(asia==null||piotr==null||dog==null||_office==null)return false;
            ClearHomeStage();
            _homeStage=new GameObject("LOBO / mieszkanie – plan filmowy");_homeStage.transform.SetParent(_adventureRoot.transform,false);
            _homeStage.transform.localPosition=new Vector3(0,0,180);
            var wood=new Color(.37f,.23f,.13f);var cream=new Color(.80f,.73f,.57f);var sage=new Color(.25f,.37f,.30f);
            var dark=new Color(.08f,.095f,.105f);var brass=new Color(.64f,.43f,.19f);var milk=new Color(.87f,.83f,.72f);
            var tile=new Color(.36f,.42f,.39f);var burgundy=new Color(.34f,.09f,.12f);
            HomePart("Podłoga / parkiet",new Vector3(0,-.08f,-1.7f),new Vector3(7,.16f,9f),wood);
            for(int i=0;i<17;i++)HomePart("Fuga parkietu",new Vector3(-3.2f+i*.4f,.004f,-1.7f),new Vector3(.012f,.008f,8.85f),new Color(.23f,.14f,.085f));
            HomePart("Ściana / tynk",new Vector3(0,1.5f,2.7f),new Vector3(7,3,.18f),cream);
            HomePart("Ściana / prawa",new Vector3(3.43f,1.5f,0),new Vector3(.16f,3,5.4f),sage);
            HomePart("Listwa przy ścianie",new Vector3(0,.1f,2.56f),new Vector3(7,.2f,.09f),wood);
            HomePart("Okno / nocne niebo",new Vector3(-1.6f,1.88f,2.58f),new Vector3(2.2f,1.38f,.06f),new Color(.035f,.09f,.17f));
            for(int i=0;i<7;i++){
                float x=-2.56f+i*.31f;float h=.28f+(i%3)*.17f;
                HomePart("Widok z okna / blok",new Vector3(x,1.20f+h*.5f,2.53f),new Vector3(.25f,h,.025f),dark);
                for(int j=0;j<2;j++)HomePart("Okno sąsiada",new Vector3(x-.045f+j*.094f,1.30f+(i%2)*.10f,2.51f),new Vector3(.05f,.07f,.02f),brass);
            }
            for(int i=-1;i<=1;i++)HomePart("Rama okienna",new Vector3(-1.6f+i*1.1f,1.88f,2.47f),new Vector3(.075f,1.45f,.10f),milk);
            HomePart("Parapet",new Vector3(-1.6f,1.15f,2.42f),new Vector3(2.35f,.10f,.24f),milk);
            HomePart("Firana / lewa",new Vector3(-2.78f,1.87f,2.43f),new Vector3(.26f,1.58f,.07f),burgundy);
            HomePart("Firana / prawa",new Vector3(-.43f,1.87f,2.43f),new Vector3(.26f,1.58f,.07f),burgundy);
            // A small kitchenette has actual shelves, handles, patterned tiles and a kettle.
            for(int i=0;i<3;i++){
                float x=.1f+i*.83f;
                HomePart("Szafka / korpus",new Vector3(x,.51f,2.12f),new Vector3(.79f,1.02f,.7f),sage);
                HomePart("Blat / drewno",new Vector3(x,1.04f,2.10f),new Vector3(.83f,.095f,.77f),wood);
                HomePart("Front szafki",new Vector3(x,.51f,1.75f),new Vector3(.72f,.89f,.025f),new Color(.32f,.45f,.37f));
                HomePart("Uchwyt szafki",new Vector3(x,.85f,1.70f),new Vector3(.28f,.028f,.055f),brass);
                for(int j=0;j<4;j++) HomePart("Kafel kuchenny",new Vector3(x-.3f+j*.2f,1.27f,2.57f),new Vector3(.19f,.20f,.025f),j%2==0?tile:milk);
            }
            HomePart("Czajnik / korpus",new Vector3(.25f,1.20f,1.96f),new Vector3(.30f,.29f,.30f),burgundy,PrimitiveType.Sphere);
            HomePart("Czajnik / pokrywa",new Vector3(.25f,1.36f,1.96f),new Vector3(.23f,.04f,.23f),dark,PrimitiveType.Cylinder);
            HomePart("Czajnik / dziobek",new Vector3(.45f,1.26f,1.96f),new Vector3(.10f,.18f,.10f),burgundy,PrimitiveType.Cylinder,new Vector3(0,0,-55));
            HomePart("Czajnik / uchwyt",new Vector3(.03f,1.22f,1.96f),new Vector3(.075f,.22f,.13f),dark);
            // The door is distinct in the wide shots. Existing character rigs are reused as actors.
            HomePart("Drzwi / skrzydło",new Vector3(2.80f,1.13f,2.52f),new Vector3(.95f,2.26f,.13f),wood);
            HomePart("Klamka",new Vector3(2.46f,1.12f,2.42f),new Vector3(.18f,.035f,.11f),brass);
            HomePart("Wycieraczka",new Vector3(2.66f,.02f,1.95f),new Vector3(.91f,.025f,.54f),dark);
            HomePart("Zegar / tarcza",new Vector3(.05f,2.30f,2.48f),new Vector3(.38f,.04f,.38f),milk,PrimitiveType.Cylinder,new Vector3(90,0,0));
            HomePart("Zegar / wskazówka",new Vector3(.02f,2.34f,2.43f),new Vector3(.025f,.12f,.018f),dark,PrimitiveType.Cube,new Vector3(0,0,28));
            // Small table, a real room arrangement, visible cups, plate, bread and phone.
            HomePart("Stół / blat",new Vector3(-.25f,.85f,-.05f),new Vector3(1.7f,.10f,.96f),wood);
            foreach(float x in new[]{-1.0f,.5f})foreach(float z in new[]{-.45f,.35f})HomePart("Noga stołu",new Vector3(x,.43f,z),new Vector3(.09f,.84f,.09f),wood);
            HomePart("Bieżnik",new Vector3(-.25f,.906f,-.05f),new Vector3(1.5f,.014f,.40f),burgundy);
            HomePart("Talerz",new Vector3(.10f,.93f,-.06f),new Vector3(.33f,.027f,.33f),milk,PrimitiveType.Cylinder);
            for(int i=0;i<3;i++)HomePart("Bułka",new Vector3(.00f+i*.095f,.995f,-.06f),new Vector3(.14f,.13f,.13f),new Color(.72f,.43f,.17f),PrimitiveType.Sphere);
            foreach(float x in new[]{-.85f,.55f}){
                HomePart("Kubek",new Vector3(x,.985f,-.06f),new Vector3(.105f,.13f,.105f),milk,PrimitiveType.Cylinder);
                HomePart("Herbata",new Vector3(x,1.055f,-.06f),new Vector3(.085f,.006f,.085f),new Color(.35f,.18f,.07f),PrimitiveType.Cylinder);
            }
            if(finale){
                HomePart("Torba / zakupy",new Vector3(.37f,1.08f,.20f),new Vector3(.26f,.28f,.22f),new Color(.67f,.46f,.24f));
                HomePart("Torba / zagięcie",new Vector3(.37f,1.23f,.20f),new Vector3(.27f,.045f,.22f),new Color(.48f,.33f,.19f));
            }
            _homePhone=HomePart("Telefon Piotra",new Vector3(.8f,1.098f,1.96f),new Vector3(.08f,.025f,.15f),dark).transform;
            HomePart("Ekran telefonu",new Vector3(0,.53f,0),new Vector3(.84f,.05f,.88f),new Color(.15f,.30f,.40f),PrimitiveType.Cube,null,_homePhone);
            HomePart("Miska Kluski",new Vector3(-1.9f,.06f,-.54f),new Vector3(.36f,.10f,.36f),brass,PrimitiveType.Cylinder);
            HomePart("Miska / wnętrze",new Vector3(-1.9f,.117f,-.54f),new Vector3(.27f,.013f,.27f),dark,PrimitiveType.Cylinder);
            HomePart("Dywan",new Vector3(0,.012f,-1.62f),new Vector3(2.65f,.022f,1.15f),sage);
            HomePart("Ramka / obraz",new Vector3(1.55f,1.91f,2.49f),new Vector3(.76f,.58f,.05f),wood);
            HomePart("Obraz / papier",new Vector3(1.55f,1.91f,2.455f),new Vector3(.66f,.49f,.018f),milk);
            HomeCaption("DOM / WROCŁAW",new Vector3(1.55f,1.91f,2.43f),.025f,dark);
            HomePart("Lampka wisząca / klosz",new Vector3(-.25f,2.66f,-.05f),new Vector3(.50f,.20f,.50f),new Color(.76f,.54f,.25f),PrimitiveType.Cylinder);
            HomeLamp("Dom / ciepłe światło",new Vector3(-.25f,2.35f,-.05f),new Color(1f,.82f,.62f),1.85f,6f);
            HomeLamp("Dom / niebieskie światło okna",new Vector3(-1.6f,1.9f,2.12f),new Color(.50f,.70f,1f),.75f,5.2f);
            HomeLamp("Dom / miękkie doświetlenie twarzy",new Vector3(0,1.8f,-2.1f),new Color(1f,.94f,.84f),.85f,5.8f);
            _homeAsia=SpawnAdventureModel(asia,_homeStage.transform,"Dom / Joanna",1.68f).transform;
            _homePiotr=SpawnAdventureModel(piotr,_homeStage.transform,"Dom / Piotr",1.85f).transform;
            _homeDog=SpawnAdventureModel(dog,_homeStage.transform,"Dom / Kluska",.53f).transform;
            _homeAsia.localPosition=new Vector3(-1.55f,0,.62f);_homeAsia.localRotation=Quaternion.Euler(0,110,0);
            _homePiotr.localPosition=new Vector3(2.62f,0,1.65f);_homePiotr.localRotation=Quaternion.Euler(0,-130,0);
            _homeDog.localPosition=new Vector3(-1.90f,0,-.83f);_homeDog.localRotation=Quaternion.Euler(0,45,0);
            _homeAsiaMotion=AdventureModelMotion.Attach(_homeAsia.gameObject,"AdventureCC0/Joanna",1.68f);
            _homePiotrMotion=AdventureModelMotion.Attach(_homePiotr.gameObject,"AdventureCC0/Piotr",1.85f);
            _homeDogMotion=AdventureModelMotion.Attach(_homeDog.gameObject,"AdventureCC0/Kluska",.53f);
            _homeAsiaMotion?.Locomotion("idle");_homePiotrMotion?.Locomotion("idle");_homeDogMotion?.Locomotion("idle");
            return true;
        }
        private bool StartHomeScene(bool finale)
        {
            if(!_adventureActive||_shot!=Interlude.None||_adventureProgress==null||_office==null)return false;
            if(finale?(_adventureProgress.homeFinaleSeen||!LoboAdventureRules.CampaignFinished(_adventureProgress)):
                (_adventureProgress.homeMemorySeen||_adventureProgress.finaleStarted||(_adventureProgress.estateClues&LoboAdventureRules.EstateScent)==0))return false;
            if(!BuildHomeStage(finale))return false;
            if(!LoboAdventureRules.TryMarkHomeScene(_adventureProgress,finale)){ClearHomeStage();return false;}
            if(finale){_adventureModal?.RemoveFromHierarchy();_adventureModal=null;}
            var durations=finale?HomeFinaleVoiceDurations:HomeMemoryVoiceDurations;
            float rate=Mathf.Clamp(_settings.speechRate,.75f,1.35f);_homeBeatTimes[0]=0;
            for(int i=0;i<4;i++)_homeBeatTimes[i+1]=_homeBeatTimes[i]+Mathf.Max(4.1f,durations[i]/rate+.85f);
            StartInterlude(finale?Interlude.HomeFinale:Interlude.HomeMemory,_homePiotr);
            SaveAdventureProgress();return true;
        }
        private void TickHomeScene()
        {
            bool finale=_shot==Interlude.HomeFinale;
            if(_filmTime>=_homeBeatTimes[4]){EndInterlude();return;}
            int beat=0;while(beat<3&&_filmTime>=_homeBeatTimes[beat+1])beat++;
            var lines=finale?HomeFinaleLines:HomeMemoryLines;
            if(beat!=_spoken){
                _spoken=beat;bool asia=finale?beat==1||beat==3:beat!=1;
                _speaker.text=(finale?"DOM / 23:17":"WSPOMNIENIE / 19:15")+"  ·  "+(asia?"ASIA":"PIOTR");
                _subtitle.text=AdventureCopy(lines[beat]);NightVoice(lines[beat]);
                var actor=asia?_homeAsiaMotion:_homePiotrMotion;actor?.SpeakFor(_homeBeatTimes[beat+1]-_homeBeatTimes[beat]);actor?.OneShot("wave",.9f);
                if(beat==3)_homeDogMotion?.OneShot("wag-tail",1.6f);
                _audio?.PlayPin();
            }
            if(finale){
                var target=new Vector3(1.25f,0,.65f);var old=_homePiotr.localPosition;
                _homePiotr.localPosition=Vector3.MoveTowards(old,target,Time.unscaledDeltaTime*1.0f);
                _homePiotrMotion?.MoveAt(Vector3.Distance(old,_homePiotr.localPosition)/Mathf.Max(.001f,Time.unscaledDeltaTime),false);
            }
            if(beat>=2){var old=_homeDog.localPosition;var target=new Vector3(-.7f,0,-.90f);_homeDog.localPosition=Vector3.MoveTowards(old,target,Time.unscaledDeltaTime*.62f);_homeDogMotion?.MoveAt(Vector3.Distance(old,_homeDog.localPosition)/Mathf.Max(.001f,Time.unscaledDeltaTime),true);}
            if(!finale&&beat==2&&_homePhone!=null)_homePhone.GetChild(0).GetComponent<Renderer>().sharedMaterial=EstateMaterial(new Color(.82f,.48f,.25f));
            ApplyFilmFade(_homeBeatTimes[4]);
        }
        private void FrameHomeScene()
        {
            if(_office==null||_homeStage==null)return;
            int beat=Mathf.Clamp(_spoken,0,3);float t=_motionReduced?0:Mathf.Clamp01((_filmTime-_homeBeatTimes[beat])/(_homeBeatTimes[beat+1]-_homeBeatTimes[beat]));
            Vector3 eye,look;float lens;
            switch(beat){
                case 0:eye=new Vector3(0,2.20f,-3.22f);look=new Vector3(0,1.12f,.56f);lens=54;break;
                case 1:if(_shot==Interlude.HomeFinale){eye=new Vector3(-.32f,1.59f,-.95f);look=_homeAsia.localPosition+Vector3.up*1.40f;}else{eye=new Vector3(2.10f,1.62f,-.77f);look=_homePiotr.localPosition+Vector3.up*1.48f;}lens=44;break;
                case 2:eye=new Vector3(-2.48f,1.21f,-1.70f);look=_shot==Interlude.HomeFinale?_homeDog.localPosition+Vector3.up*.39f:new Vector3(.55f,1.10f,1.95f);lens=42;break;
                default:eye=new Vector3(-.42f,2.06f,-3.06f);look=new Vector3(-.25f,1.08f,.42f);lens=54;break;
            }
            // Unity FOV is vertical: on a tall screen a landscape two-shot crops both actors.
            // Dolly back for wide shots and preserve a 39-degree horizontal field with a fitted lens.
            float aspect=Mathf.Max(.36f,NW/Mathf.Max(1f,NH));
            if(aspect<.92f&&(beat==0||beat==3)){
                eye=beat==0?new Vector3(.35f,2.22f,-5.75f):new Vector3(-.25f,2.20f,-5.35f);
                look=beat==0?new Vector3(.35f,1.12f,.72f):new Vector3(-.15f,1.10f,.6f);
                lens=Mathf.Clamp(2f*Mathf.Atan(Mathf.Tan(19.5f*Mathf.Deg2Rad)/aspect)*Mathf.Rad2Deg,55f,89f);
            }
            t=Mathf.SmoothStep(0,1,t);
            eye+=new Vector3(t*.20f,0,t*.19f);
            if(beat==1)lens-=t*5;
            if(beat==2&&_shot==Interlude.HomeFinale)look=Vector3.Lerp(look,_homeDog.localPosition+Vector3.up*.39f,t);
            var worldEye=_homeStage.transform.TransformPoint(eye);var worldLook=_homeStage.transform.TransformPoint(look);
            _office.fieldOfView=FilmLens(lens,beat==0||beat==3?39f:30f);_office.transform.SetPositionAndRotation(worldEye,Quaternion.LookRotation(worldLook-worldEye,Vector3.up));
        }
        private void ClearHomeStage()
        {
            if(_homeStage!=null){_homeStage.SetActive(false);Destroy(_homeStage);}
            _homeStage=null;_homeAsia=_homePiotr=_homeDog=_homePhone=null;_homeAsiaMotion=_homePiotrMotion=_homeDogMotion=null;
            _garageFilmMichal=_garageFilmPiotr=_garageFilmRadio=null;_garageMichalMotion=_garagePiotrMotion=null;_garageRadioLamp=null;
            _benchMotor=_sok=_carbonSlip=null;
        }
    }
}
