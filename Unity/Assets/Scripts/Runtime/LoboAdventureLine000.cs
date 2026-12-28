using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private Transform _lineSet,_lineBus,_lineSlip;
        private Transform[] _lineDoors,_lineWheels;
        private Light _lineLantern;
        // Give each recorded line sufficient screen time while retaining the original visual choreography.
        private static readonly float[] Line000Times={0,3.8f,8.7f,14.2f,17.8f,21.6f};
        private static readonly float[] Line000VisualTimes={0,2.1f,5.9f,9.7f,13.4f,16.3f};
        private static float Line000VisualTime(float time)
        {
            int beat=0;
            while(beat+1<Line000Times.Length-1 && time>=Line000Times[beat+1])beat++;
            return Mathf.Lerp(Line000VisualTimes[beat],Line000VisualTimes[beat+1],
                Mathf.InverseLerp(Line000Times[beat],Line000Times[beat+1],time));
        }
        private static readonly string[] Line000Speakers={"WIATA  /  98,4 MHz","DYSPOZYTORNIA  /  1985","ASIA","KASOWNIK","KLUSKA / KASOWNIK"};
        private static readonly string[] Line000Lines={
            "Kluska słyszy silnik. Na jezdni ani śladu opon.",
            "Tu kurs zerowy. Przepraszamy za przyjazd trzydzieści lat za wcześnie.",
            "Mieliście być w 2015! Kto wam podpisał ten rozkład?",
            "Zastępca. Kierownik jeszcze się nie urodził.",
            "Hau!  •  Bilet na okaziciela. Pies jedzie na słowo."
        };

        private void Line000TicketCard(VisualElement parent,bool back)
        {
            var paper=new VisualElement();
            paper.style.flexShrink=0;paper.style.paddingLeft=paper.style.paddingRight=14;
            paper.style.paddingTop=paper.style.paddingBottom=9;paper.style.marginBottom=6;
            paper.style.backgroundColor=(Color)new Color32(236,218,172,255);
            paper.style.borderLeftWidth=7;paper.style.borderLeftColor=(Color)new Color32(144,51,37,255);
            parent.Add(paper);
            Color ink=new Color32(24,46,57,255),stamp=new Color32(132,41,28,255);
            AdventureLabel(paper,back?"AKTA WIATY  •  ZAŁĄCZNIK 15":"WROCŁAW  /  BULWAR IKARA",12,stamp,true);
            AdventureLabel(paper,back?"Ostatnia zmiana":"000   DO NIGDZIE",20,ink,true);
            var punches=new VisualElement();
            punches.style.flexDirection=FlexDirection.Row;punches.style.justifyContent=Justify.SpaceBetween;
            punches.style.marginTop=punches.style.marginBottom=7;paper.Add(punches);
            for(int i=0;i<17;i++){
                var hole=new VisualElement();
                hole.style.width=hole.style.height=5;
                hole.style.borderTopLeftRadius=hole.style.borderTopRightRadius=5;
                hole.style.borderBottomLeftRadius=hole.style.borderBottomRightRadius=5;
                hole.style.backgroundColor=back?stamp:i==3||i==9||i==12?FieldNight:(Color)new Color32(182,153,110,255);
                punches.Add(hole);
            }
            if(back){
                AdventureLabel(paper,"1985  /  Pod piętnastką zlikwidowano nocny kurs. Pani Genia przez miesiąc stawiała na parapecie lampkę, żeby kierowca wiedział, że ktoś czeka.",14+_captionBoost,ink);
                AdventureLabel(paper,"2015  /  Po trzydziestu latach dozorca zgasił lampkę. Spod drzwi wysunął się bilet. Na nim, ołówkiem, jedno zdanie.",14+_captionBoost,ink);
                AdventureLabel(paper,"„Gieniu, dzisiaj ja na ciebie poczekam”.",15+_captionBoost,stamp,true);
            }else{
                AdventureLabel(paper,"Wydano   17 XI 1985      02:17",14,ink,true);
                AdventureLabel(paper,"Ważny od 17 XI 2015    •    1 osoba + pies",14,ink);
                AdventureLabel(paper,"SKASOWANO   /   seria ZD  000217",13,stamp,true);
            }
        }

        // A shared depth-tested font prevents labels from shining through the coach.
        private void Line000Print(Transform parent,string value,Vector3 position,float width,Color tint,float yaw=0)
        {
            var face=new GameObject("Druk / "+value).transform;
            face.SetParent(parent,false);face.localPosition=position;face.localRotation=Quaternion.Euler(0,yaw,0);
            var text=face.gameObject.AddComponent<TextMesh>();
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=56;
            text.characterSize=.1f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
            text.color=tint;text.text=value;BindAdventureWorldText(text);
            float measured=face.GetComponent<MeshRenderer>().localBounds.size.x;
            face.localScale=Vector3.one*(width/(measured>.001f?measured:.31f*value.Length));
        }

        private void StartLine000Film()
        {
            if(_shot!=Interlude.None||!_adventureProgress.line000Ticket||_adventureProgress.finaleStarted)return;
            if(_lineSet==null)BuildLine000Set();
            _lineSet.gameObject.SetActive(true);
            _busSignalUntil=Time.unscaledTime+8f;
            _busNormal.SetActive(false);_busAnomaly.SetActive(true);
            StartInterlude(Interlude.NightBus,_busAnomaly.transform);
            TickLine000Film();
        }

        private void BuildLine000Set()
        {
            // An isolated street beyond the playable district. No traffic colliders,
            // no teleporting actors, and no new camera or per-frame mesh allocation.
            Transform Parent(Transform owner,string name,Vector3 at){
                var tr=new GameObject(name).transform;
                tr.SetParent(owner,false);tr.localPosition=at;return tr;
            }
            _lineSet=Parent(_adventureRoot.transform,"000 / ulica w 1985",new Vector3(0,0,-410));
            _lineBus=Parent(_lineSet,"Autobus / służba nocna",Vector3.zero);
            Mesh Shape(PrimitiveType type){
                var source=GameObject.CreatePrimitive(type);
                var mesh=source.GetComponent<MeshFilter>().sharedMesh;
                source.SetActive(false);Destroy(source);return mesh;
            }
            var cube=Shape(PrimitiveType.Cube);
            var cylinder=Shape(PrimitiveType.Cylinder);
            var parts=new Dictionary<Material,List<CombineInstance>>();
            var blue=EstateMaterial(new Color32(23,39,55,255),1);
            var rubber=EstateMaterial(new Color32(16,21,28,255),0);
            var red=EstateMaterial(new Color32(155,44,35,255),1);
            var ivory=EstateMaterial(new Color32(230,204,152,255),1);
            var steel=EstateMaterial(new Color32(99,131,139,255),1);
            var amber=GraphicsEmissive("000 / żarówki",new Color(1f,.58f,.21f),1.85f);
            var mint=GraphicsEmissive("000 / poświata",new Color(.14f,.72f,.68f),1.17f);
            var glass=GraphicsEmissive("000 / okna",new Color(.071f,.29f,.33f),.78f);
            var paper=GraphicsEmissive("000 / papier",new Color(.91f,.76f,.48f),.71f);
            void Box(Material m,float x,float y,float z,float w,float h,float d,float roll=0)
                =>QueueEstatePart(parts,cube,m,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(0,0,roll));
            void Disk(Material m,float x,float y,float z,float radius,float depth,bool front=false)
                =>QueueEstatePart(parts,cylinder,m,new Vector3(x,y,z),new Vector3(radius*2,depth*.5f,radius*2),
                    front?Quaternion.Euler(0,0,90):Quaternion.Euler(90,0,0));
            void Finish(Transform tr){
                AssembleEstateParts(tr,"Kurs 000 / "+tr.name,parts);parts.Clear();
            }
            // Wet tarmac, a row of tenements and a lit window under number fifteen.
            Box(blue,0,-.09f,0,90,.16f,60);
            Box(steel,0,.033f,3.55f,66,.08f,.23f);
            for(int i=-7;i<=7;i++){
                Box(ivory,i*4,.005f,-2.38f,1.65f,.012f,.064f);
                Box(i%2==0?blue:rubber,i*6,5,10,5.98f,11+(i%3)*1.4f,3);
                for(int level=0;level<5;level++)for(int col=0;col<3;col++){
                    float x=i*6+col*1.52f-1.52f,y=1.5f+level*1.88f;
                    Box((i*3+level+col+31)%7==0?amber:glass,x,y,8.48f,.78f,1.01f,.045f);
                    Box(blue,x,y,8.44f,.045f,1.02f,.06f);
                }
            }
            for(int i=-2;i<=2;i++){
                float x=i*8+1.4f;
                Box(steel,x,2.45f,3.74f,.088f,4.9f,.088f);
                Box(steel,x,4.83f,3.07f,.09f,.09f,1.35f);
                Box(amber,x,4.74f,2.42f,.38f,.085f,.72f);
                for(int j=0;j<7;j++)Box(glass,x+.07f*Mathf.Sin(j*7),.009f,-3.1f-j*.28f,.42f-j*.038f,.009f,.094f);
            }
            Finish(_lineSet);

            // Enamel waist, split windscreen with two wipers, louvres and running lights.
            Box(blue,0,1.54f,0,9.48f,2.21f,2.29f);
            Box(red,0,1.17f,0,9.61f,1.12f,2.40f);
            Box(ivory,0,1.69f,0,9.64f,.19f,2.43f);
            Box(ivory,0,2.78f,0,9.53f,.36f,2.40f);
            Box(steel,0,2.986f,0,9.12f,.105f,2.21f);
            Box(mint,0,.59f,0,9.44f,.035f,2.42f);
            for(int i=0;i<3;i++)Box(steel,2.9f*i-3,3.07f,0,1.14f,.1f,1.48f);
            for(int side=-1;side<=1;side+=2){
                float z=side*1.16f;
                for(int i=0;i<10;i++){
                    float x=-4.22f+.93f*i;
                    if(side<0&&(i==1||i==2||i==7||i==8))continue;
                    Box(glass,x,2.17f,z,.845f,.80f,.045f);
                    Box(steel,x,2.39f,z*1.025f,.85f,.038f,.032f);
                    Box(mint,x,2.54f,z*1.026f,.72f,.026f,.02f);
                    Box(blue,x+.11f,1.89f,z*1.026f,.47f,.23f,.044f);
                    if(i%3==0)Disk(blue,x+.14f,2.06f,z*1.025f,.123f,.06f);
                }
                Box(steel,0,1.45f,side*1.21f,9.58f,.055f,.025f);
                Box(rubber,side*4.8f,.69f,0,.21f,.19f,2.44f);
                Box(glass,-4.76f,2.175f,side*.553f,.05f,.82f,1.035f);
                Box(blue,-4.80f,1.92f,side*.558f,.026f,.028f,.82f);
                Disk(steel,-4.829f,1.15f,side*.85f,.2f,.06f,true);
                Disk(amber,-4.88f,1.15f,side*.85f,.147f,.064f,true);
                Box(amber,-4.49f,1.29f,side*1.227f,.20f,.063f,.042f);
                Box(steel,-4.52f,2.54f,side*1.32f,.048f,.057f,.44f);
                Box(rubber,-4.51f,2.37f,side*1.51f,.11f,.30f,.13f);
            }
            for(int i=0;i<6;i++)Box(rubber,-4.823f,1.04f+i*.059f,0,.03f,.029f,1.14f);
            Box(rubber,-4.792f,2.779f,0,.049f,.32f,2.08f);
            Box(rubber,.38f,2.775f,-1.216f,3.54f,.29f,.04f);
            Box(rubber,-4.934f,.716f,0,.071f,.17f,.82f);
            Box(blue,-2.83f,1.57f,-1.234f,1.70f,2.11f,.05f);
            Box(mint,-2.83f,1.56f,-1.269f,1.46f,1.97f,.032f);
            for(int j=0;j<3;j++)Box(steel,-2.83f,.54f+j*.14f,-1.302f,1.54f,.094f,.073f);
            Box(amber,-2.83f,2.52f,-1.297f,1.66f,.058f,.044f);
            for(int i=0;i<7;i++)Box(steel,4.13f,.91f+i*.073f,-1.224f,.83f,.044f,.045f);
            for(int i=0;i<12;i++)
                Box(glass,-3.42f+.66f*i,.02f,-1.73f-.13f*Mathf.Sin(i*2),.61f,.009f,.081f);
            Finish(_lineBus);
            var honey=new Color(1,.83f,.44f);
            Line000Print(_lineBus,"000   IKARA",-Vector3.right*4.839f+Vector3.up*2.78f,1.63f,honey,90);
            Line000Print(_lineBus,"000    DO NIGDZIE    •    1985",new Vector3(.38f,2.78f,-1.245f),3.12f,honey);
            Line000Print(_lineBus,"WR  0217",new Vector3(-4.977f,.72f,0),.55f,Color.white,90);
            _lineWheels=new Transform[4];_lineDoors=new Transform[4];
            for(int i=0;i<4;i++){
                int side=i<2?-1:1;
                var wheel=_lineWheels[i]=Parent(_lineBus,"Koło",new Vector3(i%2==0?-1.49f:1.55f,.506f,side*1.16f));
                Disk(rubber,0,0,0,.506f,.30f);
                Disk(steel,0,0,side*.16f,.334f,.06f);
                Disk(blue,0,0,side*.20f,.17f,.04f);
                for(int j=0;j<8;j++){
                    float angle=j*Mathf.PI/4;
                    Disk(rubber,Mathf.Sin(angle)*.253f,Mathf.Cos(angle)*.253f,side*.20f,.042f,.02f);
                }
                Finish(wheel);
                var leaf=_lineDoors[i]=Parent(_lineBus,"Skrzydło drzwi",Vector3.zero);
                Box(blue,0,0,0,.80f,2.024f,.085f);Box(ivory,0,0,-.048f,.714f,1.93f,.03f);
                Box(glass,0,.35f,-.076f,.593f,1.01f,.047f);Box(red,0,-.556f,-.079f,.718f,.54f,.05f);
                Box(steel,0,-.69f,-.116f,.37f,.046f,.06f);Finish(leaf);
            }
            _lineLantern=Parent(_lineBus,"Reflektory",new Vector3(-5.46f,.81f,0)).gameObject.AddComponent<Light>();
            _lineLantern.type=LightType.Point;_lineLantern.range=5f;_lineLantern.shadows=LightShadows.None;
            _lineLantern.color=new Color(.61f,.92f,1);
            _lineSlip=Parent(_lineSet,"Bilet ZD 000217",Vector3.zero);
            Box(paper,0,0,0,.51f,.265f,.007f);
            Box(red,-.209f,0,-.005f,.036f,.265f,.004f);
            Box(red,.018f,-.027f,-.006f,.438f,.004f,.003f);
            for(int i=0;i<3;i++)Disk(blue,-.21f,-.076f+i*.076f,-.009f,.011f,.006f);
            Finish(_lineSlip);
            var ink=new Color(.10f,.13f,.16f);
            Line000Print(_lineSlip,"000   IKARA",new Vector3(.017f,.051f,-.011f),.356f,ink);
            Line000Print(_lineSlip,"1985    •    02:17    •    2015",new Vector3(.016f,-.074f,-.011f),.36f,ink);
        }

        private void TickLine000Film()
        {
            if(_filmTime>=FilmLength()){EndInterlude();return;}
            float t=Line000VisualTime(_filmTime);
            int beat=0;
            while(beat+1<Line000Lines.Length&&_filmTime>=Line000Times[beat+1])beat++;
            if(beat!=_spoken){
                _spoken=beat;_speaker.text=Line000Speakers[beat];_subtitle.text=AdventureCopy(Line000Lines[beat]);
                NightVoice(Line000Lines[beat],true);
                if(beat==0){
                    _audio?.PlayLine000Noise(false);
                    _kluskaMotion?.OneShot("wag-tail",1.3f);
                    _joannaMotion?.FilmLookAt(_subject.TransformPoint(new Vector3(2.35f,2.2f,-.45f)));
                }
                if(beat==1)_audio?.PlayLine000Noise(true);
                if(beat==2)_audio?.PlayLine000Noise(false);
                if(beat==3)_audio?.PlayStamp();
                if(beat==4){EnsureKluskaBark();TryPlayKluskaBark(.56f);_audio?.PlayLine000Noise(true);}
            }
            if(beat==0){
                bool noise=!_motionReduced&&((t>.19f&&t<.29f)||(t>.46f&&t<.58f));
                if(_busNormal.activeSelf!=noise){_busNormal.SetActive(noise);_busAnomaly.SetActive(!noise);}
            }else if(!_busAnomaly.activeSelf){_busNormal.SetActive(false);_busAnomaly.SetActive(true);}
            float approach=1-Mathf.InverseLerp(2.1f,5.9f,t);
            float departure=Mathf.InverseLerp(13.45f,16.3f,t);
            float x=12f*approach*approach-18f*departure*departure;
            _lineBus.localPosition=Vector3.right*x;
            float open=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.96f,7f,t))-
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(12.32f,13.28f,t));
            for(int i=0;i<4;i++){
                _lineWheels[i].localRotation=Quaternion.Euler(0,0,-x/.506f*Mathf.Rad2Deg);
                float slide=i<2?open:0;
                _lineDoors[i].localPosition=new Vector3((i<2?-2.83f:2.79f)+(i%2==0?-1:1)*(.406f+.74f*slide),1.52f,-1.364f-.092f*slide);
            }
            _lineLantern.intensity=_motionReduced?2:2.12f+.21f*Mathf.Sin(t*9);
            float flight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(8.13f,10.43f,t));
            bool slip=t>8.13f&&t<13.4f;
            if(_lineSlip.gameObject.activeSelf!=slip)_lineSlip.gameObject.SetActive(slip);
            if(slip){
                float arc=_motionReduced?0:Mathf.Sin(flight*Mathf.PI);
                _lineSlip.localPosition=new Vector3(-2.83f+.24f*arc,1.63f-.38f*flight+.21f*arc,-1.37f-1.6f*flight);
                _lineSlip.localRotation=Quaternion.Euler(18*arc,29*arc,3+arc*32);
            }
            ApplyFilmFade(FilmLength());
        }

        private void FrameLine000Film()
        {
            float t=Line000VisualTime(_filmTime),portrait=Mathf.InverseLerp(1.34f,.48f,_office.aspect);
            float drift=_motionReduced?0:Mathf.Sin(.62f*t)*.22f;
            Vector3 eye,aim;
            float lens=Mathf.Lerp(47,60,portrait);
            if(_spoken<=0){
                aim=_subject.TransformPoint(new Vector3(2.35f,2.22f,-.45f));
                eye=aim+_subject.forward*(1.46f+.96f*portrait)-Vector3.up*.12f;
            }else{
                Vector3 localEye,localAim;
                if(_spoken==1){
                    localEye=new Vector3(-9.85f-5f*portrait,1.41f+drift,-5.24f-2f*portrait);
                    localAim=new Vector3(_lineBus.localPosition.x*.57f-1.75f,1.53f,0);
                }else if(_spoken==2){
                    localEye=new Vector3(-3.79f+drift,1.45f,-4.88f-1.22f*portrait);
                    localAim=new Vector3(-2.83f,1.49f,-1.35f);
                }else if(_spoken==3){
                    localAim=_lineSlip.localPosition;
                    localEye=localAim+new Vector3(0,.044f,-.69f-.64f*portrait);
                }else{
                    localEye=new Vector3(-3.18f,1.34f,-8.16f-4.7f*portrait);
                    localAim=new Vector3(-1.44f-1.1f*portrait,1.47f,0);
                }
                eye=_lineSet.TransformPoint(localEye);aim=_lineSet.TransformPoint(localAim);
            }
            _office.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
            _office.fieldOfView=lens;
        }
    }
}
