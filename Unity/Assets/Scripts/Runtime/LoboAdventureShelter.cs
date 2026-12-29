using UnityEngine;
using System.Collections.Generic;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private Transform _shelterStage,_shelterNeedle,_shelterSwitch,_shelterDoorLeft,_shelterDoorRight;
        private AdventureModelMotion _shelterJoanna,_shelterJadzia,_shelterStefan,_shelterDog;
        private GameObject _shelterVote,_shelterAccepted;
        private readonly GameObject[] _shelterLamps=new GameObject[3];

        private void BuildShelterShelf(float floor)
        {
            var root=_adventureRoot.transform;
            var metal=new Color(.53f,.52f,.45f);
            var lit=GraphicsEmissive("Schron / lampka",new Color(.97f,.46f,.08f));
            for(int i=0;i<3;i++){
                var at=new Vector3(28.88f+1.22f*i,floor+1.226f,-47.025f);
                AdventureTarget("Konserwa nr "+(i+1),"estate-tin13-"+(i+1),"Stuknij w puszkę",at,
                    new Vector3(.291f,.16f,.291f),i==1?new Color(.51f,.11f,.07f):new Color(.12f,.29f,.27f),PrimitiveType.Cylinder);
                foreach(int side in new[]{-1,1})
                    ParkPart(root,"Rant",at+Vector3.up*(side*.151f),new Vector3(.31f,.012f,.31f),metal,PrimitiveType.Cylinder);
                Line000Print(root,(i+1).ToString(),at+Vector3.back*.151f,.078f,new Color(1,.83f,.56f));
                _shelterLamps[i]=FxPart(root,"Dioda",PrimitiveType.Sphere,at+new Vector3(0,-.196f,-.145f),Vector3.one*.052f,lit);
            }
            var plate=new Vector3(30.10f,floor+1.68f,-47.155f);
            ParkPart(root,"Tabliczka ewakuacyjna",plate,new Vector3(1.69f,.32f,.039f),new Color(.1f,.19f,.17f));
            Line000Print(root,"W RAZIE ALARMU",plate+new Vector3(0,.068f,-.025f),.84f,Color.white);
            Line000Print(root,"STUKAĆ   •   1  —  3",plate+new Vector3(0,-.065f,-.025f),1.02f,new Color(1,.77f,.35f));
            RefreshShelterLights();
        }

        private void RefreshShelterLights()
        {
            for(int i=0;i<3;i++)_shelterLamps[i].SetActive(_adventureProgress.shelter13==2||(i==0&&_adventureProgress.shelter13==1));
        }

        private void TapShelterCan(int can)
        {
            var p=_adventureProgress;
            bool replay=p.shelter13==2;
            _audio?.PlayPin();
            if(replay&&can!=3){
                SetAdventureStatus(can==1?"Z głębi słychać kłótnię o to, kto teraz wyprowadza radną.":"W puszce leży dieta radnej. Pachnie pasztetem.");return;
            }
            if(!replay&&!LoboAdventureRules.KnockShelter(p,can)){
                RefreshShelterLights();
                SetAdventureStatus(can==1?"Za regałem ktoś odstukuje trzy razy. Kluska patrzy na ostatnią puszkę.":
                    can==2?"Zamiast mielonki jest mikrofon. Na regale wisi instrukcja alarmowa.":"Ktoś za ścianą: Od początku, pani kochana! To nie jest koncert życzeń.");
                return;
            }
            RefreshShelterLights();
            if(_shelterStage==null)BuildShelterStage();
            _shelterStage.gameObject.SetActive(true);
            StartInterlude(Interlude.Shelter13,_shelterStage);
        }

        private static readonly string[] ShelterLines={
            "Krypta trzynaście? Co to jest, Fallout?",
            "Gorzej. Zebranie wspólnoty. Zeszliśmy tu na pięć minut w osiemdziesiątym szóstym.",
            "Stwierdzam brak kworum. Proszę nikogo nie wypuszczać do odwołania.",
            "Ostatni brakujący lokator to jamnik spod siódemki. Od lat mieszka w Świdnicy.",
            "Kluska, łapa. Będziesz głosować z pełnomocnictwa.",
            "Wniosek przeszedł. Otwieram schron. Kto jest za tym, żeby zamknąć zebranie?",
            "Nie podnoś łapy, kochanie. Jeszcze cię wybiorą do zarządu."
        };
        private static readonly string[] ShelterSpeakers={"ASIA","JADZIA  /  LOKATORKA","MISTRZ ROZLICZEŃ","STEFAN  /  PROTOKOLANT","ASIA","MISTRZ ROZLICZEŃ","JADZIA"};
        private static readonly float[] ShelterTimes={0f,3.2f,9.3f,14.4f,20.2f,24.3f,30.1f,35.1f};

        // An emergency heating station behind the pantry. Only instantiate its cast after solving the knock.
        private void BuildShelterStage()
        {
            var set=_shelterStage=CinemaNode(_adventureRoot.transform,"Zebranie pod Ikara 15",new Vector3(0,0,-675));
            var enamel=EstateMaterial(new Color(.115f,.355f,.30f));
            var oxide=EstateMaterial(new Color(.61f,.155f,.07f));
            var coal=EstateMaterial(new Color(.065f,.084f,.09f));
            var nickel=EstateMaterial(new Color(.51f,.515f,.43f));
            var cream=new Color(1,.861f,.57f);
            var glow=GraphicsEmissive("Schron / świetlówka",new Color(.49f,.95f,.89f),1.6f);
            var amber=GraphicsEmissive("Schron / amperomierz",new Color(1,.62f,.22f),1.1f);
            var parts=new Dictionary<Material,List<CombineInstance>>();
            var cube=FxPart(set,"Posadzka",PrimitiveType.Cube,new Vector3(0,-.08f,0),new Vector3(10,.16f,13),coal).GetComponent<MeshFilter>().sharedMesh;
            var drum=FxPart(set,"Licznik",PrimitiveType.Cylinder,new Vector3(-1.79f,1.66f,1.91f),new Vector3(.84f,.07f,.84f),coal,Quaternion.Euler(90,0,0)).GetComponent<MeshFilter>().sharedMesh;
            void Bar(Material m,float x,float y,float z,float w,float h,float d,float roll=0)
                =>QueueEstatePart(parts,cube,m,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(0,0,roll));
            void Pipe(Material m,float x,float y,float z,float diameter,float length,float roll=0)
                =>QueueEstatePart(parts,drum,m,new Vector3(x,y,z),new Vector3(diameter,length/2,diameter),Quaternion.Euler(0,0,roll));
            Bar(coal,0,3.31f,0,10,.21f,13);
            Bar(nickel,0,1.59f,5.04f,7,3.3f,.11f);
            Bar(glow,0,1.47f,4.94f,2.1f,2.94f,.03f);
            Bar(enamel,0,1.96f,4.86f,1.98f,.54f,.05f);
            Line000Print(set,"WYJŚCIE",new Vector3(0,1.96f,4.815f),1.53f,cream);
            for(int j=0;j<7;j++)Bar(coal,(j-3)*.31f,1.28f,4.87f,.035f,.77f,.04f);
            for(int j=0;j<6;j++)Bar(coal,0,.074f+j*.14f,3.29f+j*.26f,2,.15f,.27f);
            for(int i=-8;i<=8;i++)Bar(nickel,.48f*i,.002f,.71f,.009f,.004f,7.8f);
            foreach(int s in new[]{-1,1}){
                Bar(enamel,2.26f*s,1.61f,2.31f,2.49f,3.22f,.13f);
                Bar(coal,3.08f*s,1.6f,-.2f,.17f,3.2f,6.1f);
                Bar(oxide,s*1.03f,1.31f,2.26f,.13f,2.62f,.31f);
                Bar(glow,s*.936f,1.31f,2.21f,.028f,2.59f,.085f);
                for(int j=0;j<3;j++){
                    float x=s*(2.5f+j*.19f);
                    Pipe(j==1?oxide:nickel,x,1.55f,2.175f,.142f,3.1f);
                    for(int k=0;k<4;k++)Pipe(coal,x,.26f+k*.68f,2.175f,.173f,.065f);
                }
                for(int j=0;j<6;j++)Bar(enamel,2.94f*s,1.46f,1.54f-j*.86f,.09f,2.92f,.1f);
                Pipe(oxide,1.5f*s,2.92f,-.34f,.125f,3.19f,90);
                Bar(glow,1.08f*s,3.02f,.91f,.165f,.049f,2.78f);
                var door=CinemaNode(set,"Grodź",new Vector3(.508f*s,0,2.48f));
                if(s==-1)_shelterDoorLeft=door;else _shelterDoorRight=door;
                FxPart(door,"Stal",PrimitiveType.Cube,new Vector3(0,1.32f,0),new Vector3(1.02f,2.68f,.13f),nickel);
                FxPart(door,"Pas",PrimitiveType.Cube,new Vector3(0,1.48f,-.08f),new Vector3(1.02f,.94f,.042f),oxide);
                Line000Print(door,s<0?"1":"3",new Vector3(-s*.193f,1.48f,-.109f),.32f,cream);
                for(int j=0;j<3;j++)FxPart(door,"Żebro",PrimitiveType.Cube,new Vector3(0,.29f+j*.28f,-.083f),new Vector3(.86f,.073f,.065f),coal);
            }
            Bar(coal,0,2.93f,2.37f,2.08f,.65f,.4f);
            Line000Print(set,"SCHRON  •  IKARA",new Vector3(0,2.86f,2.151f),1.81f,cream);
            Bar(coal,1.8f,1.69f,2.23f,1.15f,1.11f,.12f);
            Line000Print(set,"DYŻUR",new Vector3(1.8f,1.97f,2.155f),.75f,cream);
            Line000Print(set,"1986",new Vector3(1.8f,1.53f,2.155f),.81f,cream);

            // The administrator is a municipal meter with a moving pointer and speaker grille.
            Bar(oxide,-1.79f,1.15f,2.14f,1.15f,2.3f,.36f);
            Bar(coal,-1.79f,.85f,1.91f,.87f,.56f,.16f);
            for(int j=0;j<6;j++)Bar(nickel,-1.79f,.64f+j*.082f,1.814f,.76f,.019f,.027f);
            QueueEstatePart(parts,drum,amber,new Vector3(-1.79f,1.66f,1.827f),new Vector3(.738f,.02f,.738f),Quaternion.Euler(90,0,0));
            for(int j=-5;j<=5;j++){
                float angle=j*14f*Mathf.Deg2Rad;
                Bar(coal,-1.79f+Mathf.Sin(angle)*.315f,1.66f+Mathf.Cos(angle)*.315f,1.793f,.012f,j%5==0?.083f:.04f,.012f,-j*14);
            }
            _shelterNeedle=CinemaNode(set,"Ciśnienie czynszu",new Vector3(-1.79f,1.66f,1.77f));
            FxPart(_shelterNeedle,"Wskazówka",PrimitiveType.Cube,new Vector3(0,.125f,0),new Vector3(.025f,.30f,.02f),coal);
            Line000Print(set,"CZYNSZ",new Vector3(-1.79f,1.51f,1.785f),.365f,Color.black);
            _shelterAccepted=FxPart(set,"Kworum",PrimitiveType.Cube,new Vector3(-1.79f,2.20f,1.90f),new Vector3(.81f,.073f,.14f),glow);
            Bar(nickel,0,.022f,-.83f,.55f,.044f,.39f);
            _shelterSwitch=FxPart(set,"Pedał do głosowania",PrimitiveType.Cube,new Vector3(0,.066f,-.83f),new Vector3(.48f,.05f,.33f),oxide).transform;
            _shelterVote=FxPart(set,"Głos",PrimitiveType.Cube,new Vector3(0,.046f,-1.04f),new Vector3(.53f,.063f,.051f),glow);
            AssembleEstateParts(set,"Rozdzielnia",parts);

            AdventureModelMotion Resident(string asset,string name,float height,Vector3 position,float yaw){
                var go=SpawnAdventureModel(LoadAdventureCharacter(asset),set,name,height);
                go.transform.localPosition=position;go.transform.localRotation=Quaternion.Euler(0,yaw,0);
                // These residents use the existing rigs without their street props.
                var actor=AdventureModelMotion.Attach(go,"AdventureCC0/"+asset,height,residentAccessories:false);
                actor.Locomotion("idle");return actor;
            }
            _shelterJoanna=Resident("Joanna","Asia",1.68f,new Vector3(1.22f,0,-1.27f),-45);
            _shelterJadzia=Resident("Halina","Jadzia",1.62f,new Vector3(1.56f,0,1.02f),202);
            _shelterStefan=Resident("Sasiad","Stefan",1.71f,new Vector3(-1.57f,0,.22f),139);
            _shelterDog=Resident("Kluska","Kluska",.53f,new Vector3(0,0,-.04f),180);
            var key=CinemaNode(set,"Żarówka",new Vector3(-.14f,2.16f,-.99f)).gameObject.AddComponent<Light>();
            key.type=LightType.Point;key.range=5.8f;key.color=new Color(1,.79f,.52f);key.intensity=1.27f;
            var rim=CinemaNode(set,"Awaryjne",new Vector3(.03f,2.32f,1.62f)).gameObject.AddComponent<Light>();
            rim.type=LightType.Point;rim.range=4.2f;rim.color=new Color(.27f,.77f,.87f);rim.intensity=1.1f;
        }

        private void TickShelterFilm()
        {
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            int beat=0;while(beat+1<ShelterLines.Length&&_filmTime>=ShelterTimes[beat+1])beat++;
            if(_spoken!=beat){
                _spoken=beat;
                _speaker.text=ShelterSpeakers[beat];
                _subtitle.text=AdventureCopy(ShelterLines[beat]);NightVoice(ShelterLines[beat],true);
                var actor=beat==0||beat==4?_shelterJoanna:beat==1||beat==6?_shelterJadzia:beat==3?_shelterStefan:null;
                SetFilmSpeaker(actor,ShelterTimes[beat+1]-ShelterTimes[beat]-.3f);
                actor?.Acknowledge();
                var gaze=beat>=4?_shelterDog.transform:_shelterJoanna.transform;
                _shelterStefan.FilmLookAt(gaze,.48f,Vector3.up*(beat>=4?.37f:1.55f));
                _shelterJadzia.FilmLookAt(gaze,.44f,Vector3.up*(beat>=4?.37f:1.55f));
                _shelterJoanna.FilmLookAt(beat>=4?_shelterDog.transform:_shelterNeedle,.51f,Vector3.up*(beat>=4?.33f:0));
                if(beat==0)_audio?.PlayLine000Noise(false);
                if(beat==2)_audio?.PlayAlert();
                if(beat==6)_shelterJadzia.OneShot("wave",1.3f);
            }
            float t=_filmTime-ShelterTimes[4];
            // The dog's forefeet reach the switch only after Joanna asks for a vote.
            float step=Mathf.SmoothStep(0,1,(t-1.42f)/1.15f);
            _shelterDog.transform.localPosition=new Vector3(0,0,-.04f-step*.58f);
            _shelterDog.Locomotion(step>0&&step<1?"walk":"idle");
            _shelterDog.DogPose(false,t>1&&t<3.36f);
            bool voted=t>=2.44f;
            if(voted&&!_shelterVote.activeSelf){
                _audio?.PlayGavel();_shelterDog.OneShot("wag-tail",1.42f);
            }
            if(voted!=_shelterVote.activeSelf){
                _shelterVote.SetActive(voted);_shelterAccepted.SetActive(voted);
            }
            _shelterSwitch.localPosition=new Vector3(0,voted?.03f:.066f,-.83f);
            float needle=voted?-61:beat==2?44:7;
            if(!_motionReduced)needle+=Mathf.Sin(_filmTime*15)*(beat==2||beat==5?17:3);
            _shelterNeedle.localRotation=Quaternion.Euler(0,0,needle);
            float open=Mathf.SmoothStep(0,1,(_filmTime-ShelterTimes[5]-1.46f)/1.68f);
            _shelterDoorLeft.localPosition=new Vector3(-.508f-open,0,2.48f);
            _shelterDoorRight.localPosition=new Vector3(.508f+open,0,2.48f);
            ApplyFilmFade(FilmLength());
        }

        private void FrameShelterFilm()
        {
            int beat=Mathf.Max(0,_spoken);
            Vector3 eye,aim;
            float lens=39,width=35;
            switch(beat){
                case 1:case 6:
                    eye=beat==1?new Vector3(.57f,1.53f,-.62f):new Vector3(1.05f,1.23f,-.4f);
                    aim=new Vector3(1.56f,1.29f,1.02f);break;
                case 2:
                    eye=new Vector3(-1.28f,1.29f,.58f);aim=new Vector3(-1.79f,1.48f,1.83f);
                    width=53;lens=66;break;
                case 3:
                    eye=new Vector3(-.49f,1.49f,-.99f);aim=new Vector3(-1.57f,1.48f,.22f);break;
                case 4:
                    eye=new Vector3(-.52f,.37f,-1.7f);aim=new Vector3(0,.27f,-.66f);width=46;lens=46;break;
                case 5:
                    eye=new Vector3(-.28f,1.28f,-1.57f);aim=new Vector3(0,1.35f,2.36f);width=55;lens=51;break;
                default:
                    eye=new Vector3(.04f,1.38f,-2.61f);aim=new Vector3(0,1.52f,2.32f);width=58;lens=53;break;
            }
            if(!_motionReduced)eye=Vector3.Lerp(eye,aim,.113f*Mathf.InverseLerp(ShelterTimes[beat],ShelterTimes[beat+1],_filmTime));
            _office.fieldOfView=FilmLens(lens,width);
            _office.transform.SetPositionAndRotation(_shelterStage.TransformPoint(eye),Quaternion.LookRotation(aim-eye));
        }

        private void FinishShelterFilm()
        {
            _shelterStage.gameObject.SetActive(false);
            _audio?.PlayStamp();
            SetAdventureStatus(LoboAdventureRules.Shelter13Reward);
            UpdateAdventureHud();SaveAdventureProgress();
        }
    }
}
