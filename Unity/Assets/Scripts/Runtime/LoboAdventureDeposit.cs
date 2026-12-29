using System.Collections.Generic;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private Transform _collector,_collectorHead,_collectorArm,_collectorGrip,_collectorBrow,_collectorWheel;
        private Transform _depositStage,_depositPaper,_depositReceipt,_depositTariff;
        private GameObject _collectorHit;
        private static readonly Vector3 DepositParking=new Vector3(-13.73f,0,-61.94f);
        private static readonly Vector3 DepositSlot=new Vector3(-15.25f,1.14f,-58.35f);

        private void OfferDepositScent()
        {
            var p=_adventureProgress;
            if(!LoboAdventureRules.CanTrackDeposit(p))return;
            if(!LoboAdventureRules.CanOrderSearch(p)||LoboAdventureRules.ActiveScent(p)!=""){
                SetAdventureStatus("Kluska ma już zadanie. Zakończ je albo zmień trop w torbie.");return;
            }
            if(LoboAdventureRules.ToggleDepositScent(p)){
                _kluskaMotion?.OneShot("wag-tail",.9f);
                SetAdventureStatus(LoboAdventureRules.DepositHint(p));SaveAdventureProgress();
            }
        }

        private void TalkToKaucjusz()
        {
            var p=_adventureProgress;
            if(p.depositHeist!=1){
                SetAdventureStatus(p.depositHeist==3?"Kaucjusz: Na nowe kółka zabrakło. Od jutra chodzę na piechotę.":
                    "Kaucjusz: Po dymisji zostałem doradcą. Doradzam, żeby nie brać tej roboty.");return;
            }
            if(!p.depositLabelFound){
                SetAdventureStatus("Kaucjusz: Bez kodu nie wydam. Zgubiłem go przy koszu. I niech ten pies przestanie mnie audytować!");
                if(!p.trackingDeposit)OfferDepositScent();
                return;
            }
            OpenEstateDialogue("Kaucjusz / minister skarbu",
                "Pół złotego zwrotu, osiemdziesiąt groszy opłaty. Tu, przy łapie, piszą, że płaci ostatni posiadacz. Co wpisujemy?",
                new[]{"Zysk 30 groszy. Zostaw sobie butelkę.","Strata 30 groszy. Oddaj butelkę, Roman zapłaci.","Strata 30 groszy. Podpisz się jako posiadacz."},choice=>{
                    if(!LoboAdventureRules.RecoverDepositBottle(p,choice)){
                        SetAdventureStatus("Kaucjusz: Tak liczyłem przed kontrolą. Odejmij opłatę od zwrotu.");return false;
                    }
                    RestoreDepositCast();_audio?.PlayPaperFlip();
                    SetAdventureStatus(choice==2?"Podpisano kółkiem. Kaucjusz przejmuje opłatę. Zanieś butelkę Romanowi.":
                        "Kaucjusz oddał butelkę. Zanieś ją Romanowi. Koszty zostają przy nim.");return true;
                },true);
        }

        // Reuse the same articulated model and bottle on the square and on the film set.
        // Keep only moving joints separate. Fixed parts are baked once per material.
        private void BuildDepositCast()
        {
            var root=_adventureRoot.transform;
            _collectorHit=AdventureTarget("Kaucjusz","estate-deposit-collector","Kaucjusz / minister skarbu",
                DepositParking+Vector3.up*.71f,new Vector3(.69f,1.42f,.62f),Color.black);
            _collectorHit.GetComponent<Renderer>().enabled=false;
            _collector=CinemaNode(root,"Kaucjusz / urząd na kółkach",DepositParking);
            _depositBottle=CinemaNode(root,"Butelka Romana",DepositSlot).gameObject;
            var parts=new Dictionary<Material,List<CombineInstance>>();
            var mint=EstateMaterial(new Color32(23,119,107,255),1);
            var navy=EstateMaterial(new Color32(22,32,49,255),1);
            var brass=EstateMaterial(new Color32(224,143,41,255),1);
            var nickel=EstateMaterial(new Color32(157,175,182,255),1);
            var glass=EstateMaterial(new Color32(32,140,80,255),1);
            var paper=EstateMaterial(new Color32(247,223,164,255),0);
            var glow=GraphicsEmissive("Kaucjusz / optyka",new Color(1,.64f,.17f),1.25f);
            Mesh Shape(PrimitiveType type){
                var temp=GameObject.CreatePrimitive(type);
                var mesh=temp.GetComponent<MeshFilter>().sharedMesh;
                temp.SetActive(false);Destroy(temp);return mesh;
            }
            var block=Shape(PrimitiveType.Cube);
            var cylinder=Shape(PrimitiveType.Cylinder);
            var sphere=Shape(PrimitiveType.Sphere);
            void Part(Mesh shape,Material m,float x,float y,float z,float w,float h,float d,float roll=0,float pitch=0)
                =>QueueEstatePart(parts,shape,m,new Vector3(x,y,z),new Vector3(w,shape==cylinder?h*.5f:h,d),Quaternion.Euler(pitch,0,roll));
            void Bake(Transform owner){AssembleEstateParts(owner,"Kaucjusz / "+owner.name,parts);parts.Clear();}
            // Ribbed municipal green bin, amber lid and a brass monocle.
            Part(cylinder,mint,0,.57f,0,.64f,.69f,.56f);
            Part(cylinder,navy,0,.24f,0,.67f,.09f,.59f);
            Part(cylinder,brass,0,.86f,0,.67f,.058f,.59f);
            for(int i=-3;i<=3;i++)
                Part(block,navy,i*.073f,.41f,-.275f+i*i*.008f,.018f,.15f,.033f);
            Part(block,navy,0,.68f,-.276f,.42f,.178f,.046f);
            Part(block,brass,0,.68f,-.303f,.385f,.14f,.018f);
            Part(block,navy,0,.68f,-.319f,.29f,.035f,.022f);
            Part(cylinder,nickel,0,.957f,0,.19f,.17f,.19f);
            foreach(int s in new[]{-1,1}){
                Part(cylinder,navy,s*.29f,.18f,0,.36f,.118f,.36f,90);
                Part(cylinder,brass,s*.35f,.18f,0,.245f,.024f,.245f,90);
                Part(cylinder,navy,s*.24f,.18f,-.044f,.273f,.044f,.273f,0,90);
            }
            Bake(_collector);
            _collectorWheel=CinemaNode(_collector,"Oś",new Vector3(0,.18f,-.04f));
            foreach(int s in new[]{-1,1})Part(block,nickel,s*.367f,0,.04f,.019f,.216f,.032f);
            Bake(_collectorWheel);
            _collectorHead=CinemaNode(_collector,"Głowa",new Vector3(0,1.188f,0));
            Part(sphere,mint,0,0,0,.715f,.464f,.515f);
            Part(cylinder,brass,0,.19f,0,.79f,.064f,.6f);
            Part(sphere,brass,0,.212f,0,.68f,.187f,.52f);
            Part(block,navy,0,.31f,0,.2f,.062f,.068f);
            foreach(int s in new[]{-1,1}){
                Part(cylinder,navy,s*.143f,.015f,-.204f,.247f,.109f,.247f,0,90);
                Part(cylinder,s==1?brass:nickel,s*.143f,.015f,-.269f,.219f,.036f,.219f,0,90);
                Part(sphere,glow,s*.143f,.015f,-.288f,.17f,.165f,.04f);
                Part(sphere,navy,s*.143f-.018f,.012f,-.311f,.073f,.11f,.018f);
                Part(sphere,paper,s*.143f-.035f,.045f,-.32f,.022f,.023f,.009f);
                Part(sphere,navy,s*.098f,-.135f,-.267f,.245f,.094f,.092f,-16*s);
                Part(sphere,navy,s*.22f,-.148f,-.268f,.103f,.049f,.052f,34*s);
                Part(cylinder,nickel,s*.348f,0,0,.153f,.06f,.153f,90);
            }
            Part(sphere,brass,0,-.071f,-.306f,.112f,.09f,.093f);
            Bake(_collectorHead);
            _collectorBrow=CinemaNode(_collectorHead,"Brwi",new Vector3(0,.127f,-.306f));
            foreach(int s in new[]{-1,1})Part(block,navy,s*.15f,0,0,.215f,.039f,.028f,14*s);
            Bake(_collectorBrow);
            _collectorArm=CinemaNode(_collector,"Wysięgnik",new Vector3(-.25f,.82f,0));
            Part(cylinder,nickel,-.5f,0,0,.072f,1,.072f,90);
            Part(cylinder,navy,-.18f,0,0,.13f,.38f,.13f,90);
            Bake(_collectorArm);
            _collectorGrip=CinemaNode(_collector,"Chwytak",Vector3.zero);
            Part(sphere,brass,.135f,0,0,.125f,.125f,.125f);
            foreach(int s in new[]{-1,1})Part(block,brass,.048f,0,s*.094f,.196f,.054f,.035f);
            Bake(_collectorGrip);
            Part(cylinder,glass,0,-.037f,0,.171f,.306f,.171f);
            Part(sphere,glass,0,.109f,0,.171f,.103f,.171f);
            Part(cylinder,glass,0,.18f,0,.075f,.125f,.075f);
            Part(cylinder,brass,0,.246f,0,.089f,.036f,.089f);
            Part(cylinder,glass,0,-.188f,0,.181f,.022f,.181f);
            Part(cylinder,paper,0,-.026f,0,.175f,.122f,.175f);
            Part(cylinder,mint,0,-.047f,0,.178f,.038f,.178f);
            Bake(_depositBottle.transform);
        }

        private void PoseDepositArm(float reach,float lift)
        {
            Vector3 offset=new Vector3(-reach,lift,0);
            _collectorArm.localScale=new Vector3(offset.magnitude,1,1);
            _collectorArm.localRotation=Quaternion.FromToRotation(Vector3.left,offset);
            _collectorGrip.localPosition=_collectorArm.localPosition+offset+Vector3.left*.14f;
        }

        private void RestoreDepositCast()
        {
            var p=_adventureProgress;
            bool stolen=p.depositHeist==1&&!p.depositQuestDone;
            _collector.SetParent(_adventureRoot.transform,false);
            _collector.localPosition=DepositParking;
            _collector.localRotation=Quaternion.Euler(0,180,0);
            _collectorHead.localRotation=Quaternion.identity;
            _collectorBrow.localPosition=new Vector3(0,.127f,-.306f);
            PoseDepositArm(.25f,.045f);
            _collector.gameObject.SetActive(p.depositHeist!=0);
            _collectorHit.SetActive(p.depositHeist!=0);
            _depositBottle.transform.SetParent(stolen?_collectorGrip:_adventureRoot.transform,false);
            _depositBottle.transform.localPosition=stolen?Vector3.zero:DepositSlot;
            _depositBottle.transform.localRotation=stolen?Quaternion.identity:Quaternion.Euler(90,0,0);
            _depositBottle.SetActive(!p.depositQuestDone&&(p.depositHeist<2));
            if(_depositLed!=null)_depositLed.color=p.depositQuestDone?new Color(.18f,.85f,.36f):new Color(.54f,.08f,.055f);
        }

        private static readonly string[] DepositLines={
            "Móóój skarb… państwa! Proszę odsunąć się od budżetu.",
            "Kluska, patrz. Pół złotego, a już ma ochronę.",
            "Od dziś ta butelka jest rezerwą strategiczną Bulwaru Ikara.",
            "Kaucja, pięćdziesiąt groszy. Opłata za obsługę, osiemdziesiąt.",
            "O matko. Ukradłem dług."
        };
        private static readonly string[] DepositSpeakers={"KAUCJUSZ","ASIA","KAUCJUSZ","BUTELKOMAT  /  7B","KAUCJUSZ"};
        private static readonly float[] DepositTimes={0f,4.35f,8.05f,12.7f,17.1f,20.7f};

        private void BuildDepositStage()
        {
            _depositStage=CinemaNode(_adventureRoot.transform,"Zapis z monitoringu 7B",new Vector3(0,0,-550));
            var enamel=EstateMaterial(new Color32(68,96,98,255),1);
            var dark=EstateMaterial(new Color32(19,31,45,255),1);
            var ruby=EstateMaterial(new Color32(164,39,29,255),1);
            var paper=GraphicsEmissive("Rachunek",new Color(.97f,.85f,.63f),.65f);
            var led=GraphicsEmissive("Taryfa",new Color(.21f,.95f,.71f),1.35f);
            void Box(string name,Material mat,float x,float y,float z,float w,float h,float d)
                =>FxPart(_depositStage,name,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),mat);
            Box("Kostka",enamel,0,-.08f,0,20,.16f,20);
            Box("Elewacja",dark,0,3,2,18,8,.35f);
            for(int i=-4;i<=4;i++){
                Box("Fuga",enamel,i*1.6f,2,1.8f,.038f,5,.029f);
                Box("Okno",enamel,i*1.6f+.8f,2.1f,1.8f,1.17f,1.35f,.04f);
                for(int s=-1;s<=1;s+=2)Box("Szyba",i%2==0?paper:dark,i*1.6f+.8f+s*.27f,2.1f,1.76f,.48f,1.22f,.04f);
            }
            Box("Korpus",enamel,-.77f,1.12f,.47f,1.35f,2.24f,.84f);
            Box("Daszek",ruby,-.77f,2.19f,.01f,1.39f,.095f,.18f);
            Box("Ekran",dark,-.77f,1.74f,.015f,1.14f,.54f,.11f);
            Box("Czytnik",dark,-.77f,1.13f,.01f,.69f,.27f,.14f);
            Box("Laser",led,-.77f,1.25f,-.072f,.66f,.016f,.015f);
            Box("Drukarka",dark,-.77f,.78f,.01f,.49f,.096f,.14f);
            for(int i=0;i<5;i++)Box("Kratka",dark,-1.23f,.56f+i*.054f,.02f,.16f,.027f,.08f);
            for(int i=0;i<4;i++)Box("Skrzynki",i%2==0?ruby:enamel,1.45f,.142f+i*.28f,1.12f,.87f,.264f,.49f);
            _depositTariff=CinemaNode(_depositStage,"Opłata",new Vector3(-.77f,1.74f,-.05f));
            Line000Print(_depositTariff,"KAUCJA     + 0,50",new Vector3(0,.106f,0),.91f,new Color(.42f,1,.75f));
            Line000Print(_depositTariff,"OBSŁUGA  - 0,80",new Vector3(0,-.11f,0),.91f,new Color(1,.52f,.23f));
            _depositReceipt=CinemaNode(_depositStage,"Saldo",new Vector3(-.77f,.76f,-.085f));
            FxPart(_depositReceipt,"Rolka",PrimitiveType.Cube,new Vector3(0,-.21f,0),new Vector3(.38f,.42f,.01f),paper);
            Line000Print(_depositReceipt,"- 0,30 zł",new Vector3(0,-.21f,-.012f),.32f,Color.black);
            _depositPaper=CinemaNode(_depositStage,"Oderwany kod EAN",Vector3.zero);
            FxPart(_depositPaper,"Klej",PrimitiveType.Cube,Vector3.zero,new Vector3(.226f,.143f,.006f),paper);
            for(int i=-6;i<=6;i++)
                FxPart(_depositPaper,"Kod",PrimitiveType.Cube,new Vector3(i*.014f,0,-.006f),new Vector3(i%3==0?.011f:.005f,.103f,.005f),dark);
            var light=CinemaNode(_depositStage,"Latarnia",new Vector3(.72f,2.5f,-1.48f)).gameObject.AddComponent<Light>();
            light.type=LightType.Point;light.color=new Color(1,.77f,.51f);light.range=4.8f;light.intensity=2.4f;
        }

        private void StartDepositFilm()
        {
            if(_shot!=Interlude.None||_collector==null||!_adventureProgress.depositMachineInspected)return;
            if(_depositStage==null)BuildDepositStage();
            _depositStage.gameObject.SetActive(true);
            _collector.SetParent(_depositStage,false);
            _collector.gameObject.SetActive(true);
            _collectorHit.SetActive(false);
            _depositBottle.transform.SetParent(_depositStage,false);
            _depositBottle.SetActive(true);
            AnimateDeposit(0);
            StartInterlude(Interlude.Deposit,_collector);
        }

        private void AnimateDeposit(float t)
        {
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            float arrive=Ease(0,.76f),snatch=Ease(.76f,1.52f),raise=Ease(1.52f,2.4f);
            float shock=Ease(16.85f,17.35f),exit=Ease(19.2f,20.7f);
            float x=.31f+.91f*(1-arrive)+.34f*raise+exit*1.5f;
            _collector.localPosition=new Vector3(x,0,-.34f);
            _collector.localRotation=Quaternion.identity;
            _collectorWheel.localRotation=Quaternion.Euler(0,0,-x/.18f*Mathf.Rad2Deg);
            float bob=_motionReduced?0:Mathf.Sin(t*4)*2;
            _collectorHead.localRotation=Quaternion.Euler(7-13*raise+26*shock,23*(Ease(4,5)-Ease(7,8))+27*Ease(12,13),bob-13*shock);
            _collectorBrow.localPosition=new Vector3(0,.124f+.046f*shock+.004f*bob,-.306f);
            float stretch=.31f+.38f*(snatch-raise);
            PoseDepositArm(stretch,.31f*snatch+.12f*raise-.36f*shock);
            var atGrip=_collector.localPosition+_collectorGrip.localPosition;
            var atSlot=new Vector3(-.77f,1.13f,-.34f);
            _depositBottle.transform.localPosition=t<1.52f?atSlot:atGrip;
            _depositBottle.transform.localRotation=Quaternion.Euler(-90*(1-raise),0,-9*shock);
            float drop=Ease(2,4.8f);
            Vector3 peel=Vector3.Lerp(_depositBottle.transform.localPosition+Vector3.back*.097f,new Vector3(-.22f,.037f,-.75f),drop);
            _depositPaper.localPosition=peel+Vector3.left*(_motionReduced?0:.14f*Mathf.Sin(drop*9));
            _depositPaper.localRotation=Quaternion.Euler(drop*83,0,_motionReduced?0:drop*223);
            _depositReceipt.localScale=new Vector3(1,.01f+.99f*Ease(13,16.75f),1);
            _depositTariff.localScale=new Vector3(1,.02f+.98f*Ease(12.4f,12.87f),1);
        }

        private void TickDepositFilm()
        {
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            int beat=0;
            while(beat+1<DepositLines.Length&&_filmTime>=DepositTimes[beat+1])beat++;
            if(_spoken!=beat){
                _spoken=beat;_speaker.text=DepositSpeakers[beat];_subtitle.text=AdventureCopy(DepositLines[beat]);
                NightVoice(DepositLines[beat],true);
                if(beat==0)_audio?.PlayPin();
                if(beat==1){EnsureKluskaBark();TryPlayKluskaBark(.35f);}
                if(beat==3)_audio?.PlayPaperFlip();
                if(beat==4)_audio?.PlayStamp();
            }
            AnimateDeposit(_filmTime);ApplyFilmFade(FilmLength());
        }

        private void FrameDepositFilm()
        {
            if(_office==null||_depositStage==null)return;
            int beat=Mathf.Max(0,_spoken);
            Vector3 look=beat==0?new Vector3(-.14f,1.08f,-.27f):
                beat==1?new Vector3(-.07f,.73f,-.29f):
                beat==3?new Vector3(-.77f,1.2f,0):new Vector3(.38f,1.12f,-.34f);
            Vector3 eye=beat==0?new Vector3(-.36f,1.37f,-3.67f):
                beat==1?new Vector3(.84f,1.13f,-3.9f):
                beat==3?new Vector3(-.93f,1.36f,-2.8f):new Vector3(.06f,.94f,-2.54f);
            if(!_motionReduced)eye.z+=.13f*Mathf.InverseLerp(DepositTimes[beat],DepositTimes[beat+1],_filmTime);
            _office.fieldOfView=FilmLens(beat==3?59:beat==1?50:42,beat==0?44:beat==1?40:beat==3?30:37);
            _office.transform.SetPositionAndRotation(_depositStage.TransformPoint(eye),
                Quaternion.LookRotation(_depositStage.TransformDirection(look-eye),Vector3.up));
        }

        private void FinishDepositFilm()
        {
            RestoreDepositCast();_depositStage.gameObject.SetActive(false);
            UpdateAdventureHud();SaveAdventureProgress();
            SetAdventureStatus(LoboAdventureRules.DepositHint(_adventureProgress));
        }
    }
}
