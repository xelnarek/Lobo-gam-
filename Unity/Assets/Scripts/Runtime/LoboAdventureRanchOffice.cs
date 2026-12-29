using System.Collections.Generic;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private Transform _ranchNose;
        private float _sealLiftAt;
        private static readonly Vector3 SealFound=new Vector3(39.56f,.025f,-94.58f);
        private static readonly string[] RanchGossip={
            "Kapibara przyjmuje interesantów w środy. W pozostałe dni przyjmuje arbuzy.",
            "Koń dostał emeryturę pomostową. Od jutra ciągnie most.",
            "Lama otworzyła punkt ksero. Pluje w kolorze.",
            "Króliki założyły partię. Zanim skończyły zebranie, miały większość."
        };
        private static readonly string[] RanchPressNames={"WODA","SZNUREK","PUCH"};
        private readonly Transform[] _ranchPistons=new Transform[3];
        private readonly GameObject[] _ranchChecks=new GameObject[3];

        private void MakeRanchStamp(Transform owner)
        {
            var wood=new Color(.40f,.135f,.055f);
            ParkPart(owner,"Stopa",new Vector3(0,.026f,0),new Vector3(.21f,.026f,.21f),new Color(.14f,.10f,.085f),PrimitiveType.Cylinder);
            ParkPart(owner,"Mosiądz",new Vector3(0,.065f,0),new Vector3(.17f,.016f,.17f),new Color(.86f,.57f,.17f),PrimitiveType.Cylinder);
            ParkPart(owner,"Trzonek",new Vector3(0,.142f,0),new Vector3(.077f,.076f,.077f),wood,PrimitiveType.Cylinder);
            ParkPart(owner,"Gałka",new Vector3(0,.235f,0),new Vector3(.153f,.16f,.153f),wood,PrimitiveType.Sphere);
        }

        private void DressRanch(Mesh cube)
        {
            var root=_adventureRoot.transform;
            var parts=new Dictionary<Material,List<CombineInstance>>();
            var oak=EstateMaterial(new Color(.37f,.19f,.091f));
            var brass=EstateMaterial(new Color(.86f,.53f,.17f));
            var soot=EstateMaterial(new Color(.085f,.064f,.052f));
            var red=EstateMaterial(new Color(.84f,.045f,.021f));
            var hay=EstateMaterial(new Color(.81f,.62f,.31f));
            var water=EstateMaterial(new Color(.16f,.53f,.61f));
            var bulb=GraphicsEmissive("Ranczo / żarówki",new Color(1,.63f,.24f),1.9f);
            var ball=ParkPart(root,"Kępka puchu",new Vector3(39.98f,.7f,-88.71f),new Vector3(.18f,.15f,.14f),
                new Color(.68f,.65f,.59f),PrimitiveType.Sphere);
            var round=ball.GetComponent<MeshFilter>().sharedMesh;
            void Plank(Material mat,float x,float y,float z,float w,float h,float d,float roll=0)
                =>QueueEstatePart(parts,cube,mat,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(0,0,roll));
            void Cord(Material mat,Vector3 start,Vector3 end,float size)
                =>QueueEstatePart(parts,cube,mat,(start+end)*.5f,new Vector3(size,size,(end-start).magnitude),Quaternion.LookRotation(end-start));
            // Follow the red string from below the horse rail to the hay rack.
            Plank(soot,30.43f,.024f,-95.31f,1.42f,.024f,.72f);
            Cord(red,new Vector3(29.85f,.046f,-95.69f),new Vector3(31,.043f,-94.44f),.038f);
            Cord(red,new Vector3(31,.043f,-94.44f),new Vector3(40,.042f,-89.33f),.035f);
            Cord(red,new Vector3(40,.042f,-89.33f),ball.transform.localPosition,.034f);
            Plank(hay,40.46f,.58f,-88.24f,.96f,.53f,.53f);
            for(int j=0;j<6;j++)Plank(oak,39.91f+.215f*j,.56f,-88.53f,.067f,.8f,.08f);
            Plank(oak,40.45f,.92f,-88.53f,1.22f,.093f,.08f);
            Plank(oak,30.52f,.18f,-88.12f,1.46f,.35f,.58f);
            Plank(water,30.52f,.361f,-88.12f,1.32f,.022f,.47f);
            foreach(int s in new[]{-1,1})Plank(brass,30.52f+s*.56f,.18f,-88.12f,.064f,.37f,.60f);
            QueueEstatePart(parts,round,oak,new Vector3(39.56f,.01f,-95.34f),new Vector3(1.43f,.78f,.96f),Quaternion.identity);
            QueueEstatePart(parts,round,soot,new Vector3(39.56f,0,-94.995f),new Vector3(.6f,.52f,.42f),Quaternion.identity);
            _ranchNose=CinemaNode(root,"Tunel królików",SealFound+Vector3.up*.12f);
            var scent=_ranchNose.gameObject.AddComponent<LoboAdventureInteractable>();
            scent.Id=LoboAdventureRules.RanchTunnel;scent.Prompt="Nora pod płotem królików";
            _adventureClueTargets.Add(scent);

            // Two strings of lamps share the ranch meshes, without per-bulb Lights.
            foreach(int side in new[]{-1,1}){
                Vector3 Last(int j)=>new Vector3(24+2*j,3.14f-.58f*Mathf.Sin(j*.31416f),-92+side*3.4f);
                for(int j=0;j<=10;j++){
                    var at=Last(j);
                    if(j%5==0)Plank(oak,at.x,1.58f,at.z,.103f,3.16f,.103f);
                    if(j>0)Cord(soot,Last(j-1),at,.025f);
                    Plank(soot,at.x,at.y-.08f,at.z,.077f,.18f,.077f);
                    QueueEstatePart(parts,round,bulb,at-Vector3.up*.21f,new Vector3(.117f,.154f,.117f),Quaternion.identity);
                }
            }
            var lit=GraphicsEmissive("Ranczo / zatwierdzono",new Color(.19f,.96f,.64f));
            for(int i=0;i<3;i++){
                float z=-92+(i-1)*1.17f;
                AdventureTarget("Prasa / "+RanchPressNames[i],"estate-ranch-ink-"+i,"Pieczęć • "+RanchPressNames[i],
                    new Vector3(47.83f,.5f,z),new Vector3(.76f,1,.95f),new Color(.11f,.19f,.19f));
                Line000Print(root,RanchPressNames[i],new Vector3(47.435f,.77f,z),.73f,Color.white,90);
                Plank(oak,47.82f,1.04f,z,.88f,.08f,1.02f);
                Plank(brass,48.08f,1.36f,z,.1f,.62f,.14f);
                Plank(soot,47.89f,1.64f,z,.51f,.11f,.23f);
                Plank(brass,47.72f,1.105f,z,.36f,.044f,.36f);
                Plank(soot,47.43f,.54f,z,.05f,.105f,.66f);
                _ranchPistons[i]=CinemaNode(root,"Tłok",new Vector3(47.72f,1.35f,z));
                ParkPart(_ranchPistons[i],"Pręt",new Vector3(0,.285f,0),new Vector3(.075f,.265f,.075f),brass.color,PrimitiveType.Cylinder);
                ParkPart(_ranchPistons[i],"Stempel",Vector3.zero,new Vector3(.29f,.04f,.29f),red.color,PrimitiveType.Cylinder);
                _ranchChecks[i]=FxPart(root,"Zatwierdzono",PrimitiveType.Cube,new Vector3(47.397f,.54f,z),new Vector3(.02f,.06f,.61f),lit);
            }
            AssembleEstateParts(root,"Ranczo / ślady i stajnia",parts);
            UpdateRanchProps(Time.unscaledTime);
        }

        private void UpdateRanchProps(float now)
        {
            var p=_adventureProgress;
            if(_ranchSeal!=null&&_ranchSeal.activeSelf&&_sealLiftAt>=0){
                float t=Mathf.Clamp01((now-_sealLiftAt)*1.8f);
                if(t>=1)_sealLiftAt=-10;
                _ranchSeal.transform.localPosition=SealFound+Vector3.back*(.42f*(1-t))+Vector3.up*(_motionReduced?0:1.26f*t*(1-t));
            }
            for(int i=0;i<3;i++){
                bool on=p.ranchPrint>(p.ranchVerdict==2?i:2-i);
                if(_ranchChecks[i].activeSelf!=on)_ranchChecks[i].SetActive(on);
                var piston=_ranchPistons[i];var target=piston.localPosition;target.y=on?1.17f:1.35f;
                if(target!=piston.localPosition)piston.localPosition=Vector3.MoveTowards(piston.localPosition,target,Time.unscaledDeltaTime*1.35f);
            }
        }

        private void PressRanchSeal(int press)
        {
            var p=_adventureProgress;
            if(p.ranchVerdict==0){SetAdventureStatus("Urząd nieczynny do wyborów. Rozwiąż sprawę pieczęci u Rafała.");return;}
            if(p.ranchPrint!=3){
                if(!LoboAdventureRules.StampRanch(p,press)){
                    _audio?.PlayPaperFlip();SetAdventureStatus("Druk do kosza. "+LoboAdventureRules.RanchPuzzle(p));return;
                }
                _audio?.PlayStamp();
                if(p.ranchPrint<3){SetAdventureStatus(LoboAdventureRules.RanchPuzzle(p));return;}
            }
            UpdateRanchProps(Time.unscaledTime);
            if(_payrollStage==null)BuildPayrollStage();
            _payrollStage.gameObject.SetActive(true);
            StartInterlude(Interlude.RanchPayroll,_payrollStage);
        }

        private static readonly string[] PayrollLines={
            "Odzyskałem stanowisko. Pierwszą decyzją przywróciłem sobie przerwę.",
            "Prezeska podpisała uchwałę. Zjadła oryginał, ale mamy odbitkę na marchewce.",
            "Czekaj. To kwit Piotra. Dwie godziny na zakupach, a tu wpisali mu nadgodziny.",
            "Bo u nas czas leci szybciej. Zwłaszcza ten, za który trzeba zapłacić.",
            "Kluska, patrz. Tobie też naliczyli. Węszenie na czarno.",
            "Pies dostanie wyrównanie. W dwóch ratach. Po pół parówki."
        };
        private static readonly float[] PayrollTimes={0f,5.75f,11.02f,16.14f,20.18f,25.2f};
        private Transform _payrollStage,_payrollStamp,_payrollSlip,_payrollInk;
        private AdventureModelMotion _payrollHost,_payrollAsia,_payrollDog;
        private readonly Transform[] _instalments=new Transform[2];

        private void BuildPayrollStage()
        {
            var set=_payrollStage=CinemaNode(_adventureRoot.transform,"Stajnia / kasa",new Vector3(0,0,-610));
            var timber=EstateMaterial(new Color(.35f,.159f,.081f));
            var roof=EstateMaterial(new Color(.095f,.18f,.18f));
            var gold=EstateMaterial(new Color(.87f,.52f,.19f));
            var light=GraphicsEmissive("Ranczo / zmierzch",new Color(.14f,.38f,.58f),1.3f);
            var desk=FxPart(set,"Kontuar",PrimitiveType.Cube,new Vector3(0,.82f,0),new Vector3(3.1f,.12f,.77f),timber);
            var cube=desk.GetComponent<MeshFilter>().sharedMesh;
            var parts=new Dictionary<Material,List<CombineInstance>>();
            void Panel(Material mat,float x,float y,float z,float w,float h,float d,float roll=0)
                =>QueueEstatePart(parts,cube,mat,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(0,0,roll));
            Panel(roof,0,-.08f,0,10,.16f,10);
            Panel(timber,0,1.9f,2.1f,9,4,.12f);
            Panel(roof,0,.39f,.08f,2.94f,.78f,.52f);
            Panel(gold,0,.74f,-.19f,2.93f,.032f,.037f);
            for(int i=-10;i<=10;i++)Panel(roof,i*.4f,1.9f,2,.028f,4,.08f);
            for(int side=-1;side<=1;side+=2){
                float x=side*1.53f;
                Panel(light,x,1.65f,1.89f,1.51f,1.74f,.09f);
                for(int j=-1;j<=1;j++){
                    Panel(timber,x+j*.73f,1.65f,1.8f,.064f,1.82f,.12f);
                    Panel(timber,x,1.65f+j*.86f,1.79f,1.55f,.071f,.12f);
                }
                Panel(timber,side*2.7f,1.95f,0,.19f,4.1f,5.1f);
                Panel(gold,x,2.77f,1.82f,2.16f,.115f,.14f,18*side);
                for(int j=0;j<4;j++)Panel(j%2==0?gold:roof,side*1.19f,.947f+j*.098f,.08f,.48f,.093f,.49f,j%2==0?0:3);
            }
            Panel(roof,0,1.84f,1.85f,1.35f,.48f,.09f);
            Line000Print(set,"KASA  •  217",new Vector3(0,1.84f,1.78f),1.09f,new Color(1,.83f,.44f));

            AdventureModelMotion Cast(string id,float height,Vector3 position,float yaw){
                var actor=SpawnAdventureModel(LoadAdventureCharacter(id),set,id,height);
                actor.transform.localPosition=position;actor.transform.localRotation=Quaternion.Euler(0,yaw,0);
                var motion=AdventureModelMotion.Attach(actor,"AdventureCC0/"+id,height);
                if(id=="Rafal"){
                    ApplyResidentWardrobe(actor,"estate-ranch-rafal");
                    motion?.DressResident("estate-ranch-rafal");
                }
                motion?.Locomotion("idle");return motion;
            }
            _payrollHost=Cast("Rafal",1.84f,new Vector3(-.6f,0,.81f),153);
            _payrollAsia=Cast("Joanna",1.68f,new Vector3(.65f,0,.77f),208);
            _payrollDog=Cast("Kluska",.53f,new Vector3(.45f,0,-.76f),203);
            Panel(roof,.307f,1.19f,.32f,.074f,.62f,.074f);
            Panel(roof,.307f,1.50f,.157f,.095f,.064f,.405f);
            _payrollStamp=CinemaNode(set,"Pieczęć",Vector3.zero);MakeRanchStamp(_payrollStamp);
            AssembleEstateParts(set,"Stajnia / kantorek",parts);
            ParkPart(_payrollStamp,"Tłoczysko",new Vector3(0,.416f,0),new Vector3(.052f,.175f,.052f),roof.color,PrimitiveType.Cylinder);
            _payrollSlip=CinemaNode(set,"Pokwitowanie",Vector3.zero);
            _payrollSlip.localRotation=Quaternion.Euler(90,0,0);
            ParkPart(_payrollSlip,"Druk",Vector3.zero,new Vector3(.47f,.31f,.006f),new Color(.99f,.87f,.67f));
            var ink=new Color(.085f,.115f,.17f);
            Line000Print(_payrollSlip,"KWIT   /   217",new Vector3(0,.105f,-.005f),.28f,ink);
            Line000Print(_payrollSlip,"PIOTR     + 2 h",new Vector3(0,.023f,-.005f),.36f,ink);
            Line000Print(_payrollSlip,"KLUSKA   ½ + ½",new Vector3(-.068f,-.079f,-.005f),.248f,ink);
            _payrollInk=CinemaNode(_payrollSlip,"Wypłacono",new Vector3(.137f,-.079f,-.006f));
            _payrollInk.localRotation=Quaternion.Euler(0,0,14);
            Line000Print(_payrollInk,"OK",Vector3.zero,.102f,new Color(.72f,.06f,.03f));
            var bowl=new Vector3(.27f,.052f,-1.47f);
            ParkPart(set,"Miska",bowl,new Vector3(.386f,.05f,.386f),new Color(.69f,.105f,.04f),PrimitiveType.Cylinder);
            ParkPart(set,"Emalia",bowl+Vector3.up*.05f,new Vector3(.322f,.006f,.322f),new Color(.96f,.85f,.68f),PrimitiveType.Cylinder);
            for(int i=0;i<2;i++){
                _instalments[i]=ParkPart(set,"Rata "+(i+1),Vector3.zero,new Vector3(.048f,.098f,.048f),
                    new Color(.86f,.36f,.18f),PrimitiveType.Capsule).transform;
            }
            var key=CinemaNode(set,"Lampa kasowa",new Vector3(-.18f,2.3f,-1.23f)).gameObject.AddComponent<Light>();
            key.type=LightType.Point;key.range=5;key.color=new Color(1,.8f,.58f);key.intensity=2.3f;
        }

        private void TickPayroll()
        {
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            int beat=0;while(beat<4&&_filmTime>=PayrollTimes[beat+1])beat++;
            float t=_filmTime-PayrollTimes[beat];
            if(beat!=_spoken){
                _spoken=beat;
                bool host=beat%2==0;
                string line=PayrollLines[beat==0?(_adventureProgress.ranchVerdict==2?1:0):beat+1];
                _speaker.text=host?"RAFAŁ  /  KADRY":"ASIA";
                _subtitle.text=AdventureCopy(line);NightVoice(line,true);
                var actor=host?_payrollHost:_payrollAsia;
                SetFilmSpeaker(actor,PayrollTimes[beat+1]-PayrollTimes[beat]-.3f);
                actor?.Acknowledge();
                _payrollHost?.FilmLookAt(beat>=3?_payrollDog.transform:_payrollAsia.transform,.45f,Vector3.up*(beat>=3?.41f:1.5f));
                _payrollAsia?.FilmLookAt(beat>=3?_payrollDog.transform:_payrollHost.transform,.54f,Vector3.up*(beat>=3?.41f:1.64f));
                if(beat==1)_audio?.PlayPaperFlip();
                if(beat==3)_payrollDog?.OneShot("wag-tail",2.4f);
            }
            float slide=Mathf.SmoothStep(0,1,(_filmTime-PayrollTimes[1])*1.75f);
            _payrollSlip.localPosition=new Vector3(-.57f+.74f*slide,.888f,.06f-.123f*slide);
            float down=Mathf.Clamp01(1-Mathf.Abs(_filmTime-PayrollTimes[1]-1.32f)*4);
            _payrollStamp.localPosition=new Vector3(.307f,1.185f-.29f*down,.016f);
            bool printed=_filmTime>=PayrollTimes[1]+1.32f;
            if(printed&&!_payrollInk.gameObject.activeSelf)_audio?.PlayStamp();
            _payrollInk.gameObject.SetActive(printed);
            for(int i=0;i<2;i++){
                float drop=t-(i==0?1.54f:3.18f);
                var piece=_instalments[i];bool visible=beat==4&&drop>=0;
                if(!visible){piece.gameObject.SetActive(false);continue;}
                float u=Mathf.Clamp01(drop/.44f);
                piece.gameObject.SetActive(true);
                piece.localPosition=new Vector3(.27f,.135f+.91f*(1-u*u),-1.42f-i*.095f);
                piece.localRotation=Quaternion.Euler(0,i==0?13:-12,90+150*(1-u));
            }
            ApplyFilmFade(FilmLength());
        }

        private void FramePayroll()
        {
            int beat=Mathf.Max(0,_spoken);
            Vector3 eye,aim;
            if(beat==1){
                eye=new Vector3(-.034f,1.53f,-.32f);aim=new Vector3(.17f,.89f,-.06f);
            }else if(beat==4){
                eye=new Vector3(-.27f,.38f,-2.16f);aim=new Vector3(.29f,.30f,-1.27f);
            }else if(beat==3){
                // Stay on Joanna's side of the press, including the portrait crop.
                eye=new Vector3(.59f,1.60f,-.49f);aim=new Vector3(.65f,1.45f,.77f);
            }else{
                eye=beat==0?new Vector3(.08f,1.54f,-1.26f):new Vector3(-.16f,1.57f,-.65f);
                aim=new Vector3(-.59f,1.53f,.78f);
            }
            if(!_motionReduced)eye=Vector3.Lerp(eye,aim,.087f*Mathf.InverseLerp(PayrollTimes[beat],PayrollTimes[beat+1],_filmTime));
            _office.fieldOfView=FilmLens(beat==4?53:beat==1?44:38,beat==1?47:beat==4?42:36);
            _office.transform.SetPositionAndRotation(_payrollStage.TransformPoint(eye),Quaternion.LookRotation(aim-eye));
        }

        private void FinishPayroll()
        {
            _payrollStage.gameObject.SetActive(false);
            _audio?.PlayPaperFlip();
            SetAdventureStatus("Kwit 217 w torbie. Kluska dostała obie raty i wniosła o trzynastkę.");
            UpdateAdventureHud();SaveAdventureProgress();
        }
    }
}
