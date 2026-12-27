using System.Collections.Generic;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private sealed class RanchAnimal
        {
            public Transform root,head,tail;
            public readonly Transform[] legs=new Transform[4];
            public Vector3 home;
            public int pen;
            public float phase,attention,stridePhase,strideWeight;
        }

        private readonly List<RanchAnimal> _herd=new List<RanchAnimal>();
        private static readonly string[] RanchSpecies={"Kapibara","Gniady","Lama","Krolik"};
        private static readonly string[] RanchPens={"Kapibary • poidło","Konie • podkowy","Lamy • paśnik","Króliki • tunel"};
        private GameObject _ranchSeal,_ranchChair;
        private Transform _ranchGateFlag;
        private float _ranchNextUpdate,_lastRanchTime;

        private void BuildRanch()
        {
            _herd.Clear();_ranchNextUpdate=0;_lastRanchTime=Time.unscaledTime;
            var timber=new Color(.40f,.233f,.123f);
            var red=new Color(.46f,.092f,.062f);
            var ivory=new Color(.88f,.81f,.66f);
            var iron=new Color(.14f,.18f,.19f);
            var hay=new Color(.72f,.52f,.22f);
            var root=_adventureRoot.transform;
            // The park ground ends at x=19. Keep a single continuous walking surface.
            var floor=_adventureCreateBlock("Ranczo / łąka",new Vector3(34,-.2f,-92),new Vector3(30,.4f,24),new Color(.20f,.30f,.19f));
            var cube=floor.GetComponent<MeshFilter>().sharedMesh;
            var boards=new List<Matrix4x4>();var trim=new List<Matrix4x4>();var siding=new List<Matrix4x4>();
            void Board(List<Matrix4x4> group,float x,float y,float z,float w,float h,float d,float tilt=0){
                group.Add(Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,0,tilt),new Vector3(w,h,d)));
            }
            void Fence(float x,float z,float span,bool alongX){
                int n=Mathf.CeilToInt(span/1.85f);
                for(int i=0;i<=n;i++){
                    float a=span*(i/(float)n-.5f);
                    Board(boards,x+(alongX?a:0),.66f,z+(alongX?0:a),.14f,1.32f,.14f);
                }
                for(int i=0;i<3;i++)Board(boards,x,.29f+i*.41f,z,alongX?span:.075f,.12f,alongX?.075f:span);
                var wall=new GameObject("Ranczo / granica wybiegu");wall.transform.SetParent(root,false);
                wall.transform.localPosition=new Vector3(x,.64f,z);
                wall.AddComponent<BoxCollider>().size=new Vector3(alongX?span:.13f,1.28f,alongX?.13f:span);
            }
            Fence(48.85f,-92,24,false);
            for(int side=-1;side<=1;side+=2){
                Fence(34,-92+side*11.85f,30,true);
                Fence(19.05f,-92+side*6.92f,9.94f,false);
                Fence(34,-92+side*3.4f,20,true);
                foreach(float x in new[]{24f,34f,44f})Fence(x,-92+side*7.6f,8.4f,false);
                Board(boards,19.24f,1.73f,-92+side*1.94f,.26f,3.46f,.26f);
                for(int n=0;n<3;n++)ParkTree(new Vector3(21.3f+n*12,-.02f,-92+side*10.4f),.76f+n*.1f);
                for(int n=0;n<4;n++){
                    float x=26+n*5;
                    _adventureCreateBlock("Ranczo / snop siana",new Vector3(x,.46f,-92+side*9.5f),
                        new Vector3(1,.7f,1),hay,false,PrimitiveType.Cylinder).transform.localRotation=Quaternion.Euler(0,0,90);
                }
            }
            _adventureCreateBlock("Ranczo / droga szutrowa",new Vector3(32,.01f,-92),new Vector3(29,.025f,3.7f),new Color(.44f,.35f,.234f),false);
            Board(boards,19.24f,3.24f,-92,.24f,.32f,4.4f);
            EstateSign("RANCZO RAFAŁA",new Vector3(19.24f,2.77f,-92),.29f,90,true);
            EstateSign("RANCZO  →",new Vector3(3.9f,1.47f,-90.1f),.24f,0,true);
            Board(boards,3.9f,.71f,-90.1f,.1f,1.42f,.1f);
            EstatePipe(root,"Ranczo / maszt",new Vector3(22,0,-94.5f),new Vector3(22,5,-94.5f),.043f,iron);
            _ranchGateFlag=new GameObject("Ranczo / biało-czerwona").transform;
            _ranchGateFlag.SetParent(root,false);_ranchGateFlag.localPosition=new Vector3(22,4.55f,-94.5f);
            for(int i=0;i<2;i++){
                var stripe=_adventureCreateBlock("Flaga",Vector3.zero,new Vector3(.026f,.37f,1.18f),i==0?Color.white:new Color(.83f,.02f,.095f),false);
                stripe.transform.SetParent(_ranchGateFlag,false);stripe.transform.localPosition=new Vector3(0,i==0?.185f:-.185f,.59f);
            }
            // Walk-in timber shed at the end of the lane.
            for(int s=-1;s<=1;s+=2){
                _adventureCreateBlock("Stajnia / ściana",new Vector3(46.43f,1.55f,-92+s*2.7f),new Vector3(4.78f,3.1f,.14f),red);
                for(int i=0;i<10;i++)Board(siding,44.22f+i*.47f,1.5f,-92+s*2.7f,.06f,3,.24f);
                var roof=_adventureCreateBlock("Stajnia / dach",new Vector3(46.45f,3.51f,-92+s*1.48f),new Vector3(5.58f,.17f,3.18f),iron,false);
                roof.transform.localRotation=Quaternion.Euler(s*18,0,0);
                Board(trim,44.07f,1.54f,-92+s*2.58f,.24f,3.08f,.24f);
                for(int i=0;i<3;i++)_adventureCreateBlock("Stajnia / bela",new Vector3(46.25f+i*.76f,.42f,-92+s*1.98f),new Vector3(.72f,.84f,1.01f),hay);
            }
            _adventureCreateBlock("Stajnia / tył",new Vector3(48.65f,1.56f,-92),new Vector3(.18f,3.12f,5.4f),red);
            Board(trim,44.07f,3,-92,.24f,.21f,5.4f);
            EstateSign("MINISTERSTWO SIANA",new Vector3(44,2.6f,-92),.21f,90,true);
            AddSeasonalPointLight(new Vector3(45.8f,2.64f,-92),new Color(1,.69f,.36f),1.6f,7);
            AddSeasonalPointLight(new Vector3(23,3.1f,-91),new Color(1,.81f,.58f),1.5f,9);
            _adventureCreateBlock("Kapibary / sadzawka",new Vector3(29,.055f,-84),new Vector3(6,.05f,2.9f),new Color(.12f,.39f,.46f),false,PrimitiveType.Cylinder);
            for(int i=0;i<4;i++){
                float x=i<2?29:39;int side=i%2==0?1:-1;
                float z=-92+side*3.18f;
                AdventureTarget(RanchPens[i],"estate-ranch-"+i,"Sprawdź zagrodę",new Vector3(x,.89f,z),new Vector3(1.6f,.63f,.19f),timber);
                EstateSign(RanchPens[i].Split(' ')[0],new Vector3(x,.92f,z-side*.115f),.19f,side==1?0:180);
                var prefab=LoadAdventureCharacter(RanchSpecies[i]);
                for(int j=0;j<2;j++){
                    var animal=new RanchAnimal{pen=i,phase=i*1.48f+j*3f,home=new Vector3(x+(j==0?-.92f:1.55f),0,-92+side*(j==0?5.4f:7.3f))};
                    var model=Instantiate(prefab,root,false);model.name=RanchSpecies[i]+" / "+j;
                    animal.root=model.transform;animal.root.localPosition=animal.home;
                    foreach(var part in model.GetComponentsInChildren<Transform>(true)){
                        if(part.name=="Head")animal.head=part;
                        else if(part.name=="Tail")animal.tail=part;
                        else if(part.name.StartsWith("Leg")&&int.TryParse(part.name.Substring(3),out int k)&&k>=0&&k<4)animal.legs[k]=part;
                    }
                    _herd.Add(animal);
                }
            }
            _ranchSeal=_adventureCreateBlock("Zguba Piotra",new Vector3(39.37f,.14f,-95.12f),new Vector3(.14f,.14f,.14f),red,false,PrimitiveType.Cylinder);
            _ranchSeal.SetActive((_adventureProgress.ranchClues&8)!=0&&_adventureProgress.ranchVerdict==0);
            _ranchChair=_adventureCreateBlock("Prezeska / podest",new Vector3(28,.18f,-87.77f),new Vector3(1.5f,.36f,.59f),red,false);
            _ranchChair.SetActive(_adventureProgress.ranchVerdict==2);
            // Backrest and brass finials sit just behind the capybara.
            var back=_adventureCreateBlock("Fotel / oparcie",new Vector3(28,.61f,-87.35f),new Vector3(1.46f,.84f,.12f),timber,false);
            back.transform.SetParent(_ranchChair.transform,true);
            FacadeBatch("Ranczo / ogrodzenia",cube,boards,timber);
            FacadeBatch("Ranczo / obramowania",cube,trim,ivory);
            FacadeBatch("Ranczo / deski",cube,siding,new Color(.63f,.148f,.087f));
            EstateActorAt("Rafal","estate-ranch-rafal","Rafał / gospodarz",new Vector3(23.3f,0,-90.84f),1.84f);
        }

        private void UpdateRanch(float now)
        {
            if(_adventurePlayer==null||_herd.Count==0||now<_ranchNextUpdate)return;
            var p=_adventurePlayer.transform.localPosition;
            float sq=(p-new Vector3(32,0,-92)).sqrMagnitude;
            _ranchNextUpdate=now+(sq>1600?.5f:sq>625?.1f:0);
            if(sq>1600||_ranchGateFlag==null)return;
            _ranchGateFlag.localRotation=Quaternion.Euler(0,Mathf.Sin(now*2)*9,0);
            float dt=Mathf.Clamp(now-_lastRanchTime,0,.12f);_lastRanchTime=now;
            foreach(var a in _herd){
                if(a.root==null)continue;
                int side=a.pen%2==0?1:-1;
                float t=now*.55f+a.phase;
                if(a==_herd[0]&&_adventureProgress.ranchVerdict==2){
                    SeatCapybara(now);continue;
                }
                bool alert=now<a.attention;
                float wave=Mathf.Sin(t),step=Mathf.Sin(t*8);
                float hop=a.pen==3?.115f*Mathf.Max(0,step):0;
                var walk=a.home+new Vector3(wave*.84f,hop,.55f*Mathf.Cos(t));
                var goal=alert?new Vector3(a.home.x,0,-92+side*4.68f):walk;
                Vector3 prior=a.root.localPosition;
                a.root.localPosition=Vector3.MoveTowards(prior,goal,1.8f*dt);
                Vector3 travel=a.root.localPosition-prior;travel.y=0;
                float metres=travel.magnitude;
                float stride=a.pen==1?1.35f:a.pen==2?.91f:.65f;
                a.stridePhase=Mathf.Repeat(a.stridePhase+metres*(2*Mathf.PI/stride),2*Mathf.PI);
                a.strideWeight=Mathf.MoveTowards(a.strideWeight,Mathf.Clamp01(metres/Mathf.Max(.001f,dt*.35f)),dt*6);
                if(a.pen!=3)step=Mathf.Sin(a.stridePhase)*a.strideWeight;
                Vector3 heading=new Vector3(.84f*Mathf.Cos(t),0,-.55f*wave);
                // Face the real path while walking to/from the fence, then face Asia.
                if(metres>.001f)heading=travel.normalized;
                else if(alert){heading=new Vector3(0,0,-side);step=0;}
                a.root.localRotation=Quaternion.Slerp(a.root.localRotation,Quaternion.LookRotation(heading),1-Mathf.Exp(-6*dt));
                if(a.head!=null)a.head.localRotation=Quaternion.Euler(alert?-12:8+13*Mathf.Sin(t*3),9*wave,0);
                if(a.tail!=null)a.tail.localRotation=Quaternion.Euler(0,18*Mathf.Sin(t*7),0);
                for(int i=0;i<4;i++)if(a.legs[i]!=null){
                    float direction=a.pen==3?(i<2?1:-1):(i==0||i==3?1:-1);
                    a.legs[i].localRotation=Quaternion.Euler(direction*step*13,0,0);
                }
            }
        }

        private bool TryRanch(string id)
        {
            if(!id.StartsWith("estate-ranch-"))return false;
            if(id=="estate-ranch-rafal"){
                if(!_adventureProgress.ranchMet)StartInterlude(Interlude.Ranch,_adventureFocus.transform);
                else RanchTalk();
                return true;
            }
            if(!int.TryParse(id.Substring("estate-ranch-".Length),out int pen)||pen<0||pen>=4)return false;
            if(!_adventureProgress.ranchMet){SetAdventureStatus("Najpierw zapytaj Rafała przy bramie, czemu zarządził apel.");return true;}
            foreach(var a in _herd)if(a.pen==pen)a.attention=Time.unscaledTime+3f;
            bool dog=_adventureKluska!=null&&(_adventureKluska.transform.position-_adventureFocus.transform.position).sqrMagnitude<16f;
            if(pen==3&&!dog&&(_adventureProgress.ranchClues&8)==0){SetAdventureStatus("Tunel jest za wąski. Przywołaj Kluskę z torby i podejdź z nią do królików.");return true;}
            if(LoboAdventureRules.RanchEvidence(_adventureProgress,pen,dog)){
                if(pen==3){_ranchSeal.SetActive(true);_kluskaMotion?.OneShot("eat",1.3f);}
                _audio?.PlayPin();
            }
            SetAdventureStatus(LoboAdventureRules.RanchFindings[pen]);return true;
        }

        private void RanchTalk()
        {
            var p=_adventureProgress;
            if(p.ranchVerdict!=0){
                SetAdventureStatus(p.ranchVerdict==1?"Rafał: Znów tu rządzę. Króliki odwołały się do Strasburga.":"Rafał: Pani prezes zjadła protokół. Pierwsze zebranie bez poprawek.");return;
            }
            if(p.ranchClues!=15){
                OpenEstateDialogue("Rafał / gospodarz","Piotr to mój kumpel. Wpadł po jajka, wyszedł jako świadek zamachu na pieczęć rancza.",
                    new[]{"Jakie jajka? Nie widzę kur.","Gdzie mam szukać?","Co to za topór na ramieniu?"},i=>{
                        SetAdventureStatus(i==0?"No właśnie. Też mi to powiedział. Znamy się od podstawówki, a zawsze wyłapie jakąś lukę w biznesplanie.":
                            i==1?LoboAdventureRules.RanchGoal(p):"Z czasów gildii. Wtedy broniłem twierdzy. Teraz bronię marchwi przed własnym elektoratem.");
                        return false;});return;
            }
            OpenEstateDialogue("Rafał / gospodarz","Sznurek przeszedł pod płotem. Kto zabrał pieczęć? I kto ma teraz prowadzić ranczo?",
                new[]{"Koń. Niech odda pieczęć.","Króliki. Oddaję pieczęć Rafałowi.","Króliki. Oddajmy władzę kapibarze."},i=>{
                    if(i==0){SetAdventureStatus("A kopyta w co włożył? W kapcie? Spójrz na błoto przy koniach.");return false;}
                    if(!LoboAdventureRules.DecideRanch(p,i))return false;
                    _ranchSeal.SetActive(false);_ranchChair.SetActive(i==2);_audio?.PlayStamp();
                    SetAdventureStatus(i==1?"Odzyskałem urząd! Piotr zostawił kopię kwitu u Michała. Niech żyje wolna zagroda!":
                        "Kapibara wygrała stosunkiem ośmiu głosów do jednej plwociny. Piotr zostawił kopię kwitu u Michała.");return true;});
        }

        private static readonly string[] RanchLines={
            "Asiu! Na mojej ziemi nikt mi nie będzie mówił, co mam robić.",
            "Rafał, kapibara siedzi na twoim krześle.",
            "Bo jest przewodniczącą. Ja jestem naród.",
            "A Piotr? Mówił, że idzie tylko po zakupy.",
            "Poszedł za pieczątką. Bez niej nawet koń nie może przejść na emeryturę."
        };
        private static readonly float[] RanchFilmTimes={0f,4.45f,7.55f,10.75f,13.9f,19.5f};
        private void TickRanchFilm()
        {
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            int beat=0;while(beat+1<RanchLines.Length&&_filmTime>=RanchFilmTimes[beat+1])beat++;
            if(_spoken!=beat){
                _spoken=beat;bool host=beat%2==0;
                _speaker.text=host?"RAFAŁ / NARÓD":"ASIA";
                _subtitle.text=RanchLines[beat];NightVoice(RanchLines[beat],true);
                var motion=host?_subject.GetComponent<AdventureModelMotion>():_joannaMotion;
                SetFilmSpeaker(motion,Mathf.Max(.4f,RanchFilmTimes[beat+1]-RanchFilmTimes[beat]-.3f));motion?.Acknowledge();
                _subject.GetComponent<AdventureModelMotion>()?.FilmLookAt(_adventureJoanna.transform,.56f,Vector3.up*1.52f);
                _joannaMotion?.FilmLookAt(_subject,.56f,Vector3.up*1.62f);
                if(beat==2)_audio?.PlayStamp();
            }
            if(_ranchChair!=null)_ranchChair.SetActive(true);
            SeatCapybara(_filmTime);
            ApplyFilmFade(FilmLength());
        }
        private void SeatCapybara(float t)
        {
            if(_herd.Count==0)return;
            var boss=_herd[0];boss.root.localPosition=new Vector3(28,.36f,-87.77f);
            boss.root.localRotation=Quaternion.Euler(0,180,0);
            if(boss.head!=null)boss.head.localRotation=Quaternion.Euler(8,Mathf.Sin(t*2)*22,0);
            foreach(var leg in boss.legs)if(leg!=null)leg.localRotation=Quaternion.identity;
        }
        private void FrameRanchFilm()
        {
            Vector3 eye,aim;
            float pan=_motionReduced?0:Mathf.Sin(_filmTime*.75f)*.18f;
            if(_spoken==1||_spoken==2){
                eye=new Vector3(29.12f+pan,1.12f,-88.45f);aim=new Vector3(28,.83f,-87.99f);
            }else{
                bool asia=_spoken==3;
                var actor=asia?_adventureJoanna.transform:_subject;
                aim=actor.position+Vector3.up*(asia?1.43f:1.52f);
                Vector3 side=Vector3.Cross(Vector3.up,actor.forward);
                eye=aim+actor.forward*(_spoken==0?2.65f:1.82f)+side*(1.12f+pan)+Vector3.up*.11f;
                eye=FilmSafeEye(aim,(eye-aim).normalized,(eye-aim).magnitude,actor);
                _office.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
                _office.fieldOfView=FilmLens(43,32);return;
            }
            _office.transform.SetPositionAndRotation(_adventureRoot.transform.TransformPoint(eye),Quaternion.LookRotation(aim-eye));
            _office.fieldOfView=FilmLens(46,37);
        }
    }
}
