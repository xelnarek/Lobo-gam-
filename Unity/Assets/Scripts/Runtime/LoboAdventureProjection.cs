using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private Transform _projectionSet,_filmGate,_moonTram,_lunarInspector,_inspectorLids,_cinemaSlip,_cinemaStamp,_cinemaPaw;
        private Transform _supplyReel,_takeupReel,_projectorBeam;
        private Light _projectorLight;
        private int _cinemaCut;
        private bool _cinemaStamped;

        private static Transform CinemaNode(Transform parent,string label,Vector3 position)
        {
            var node=new GameObject(label).transform;
            node.SetParent(parent,false);node.localPosition=position;
            return node;
        }

        // Same model on the walkable square and on the close-up set. Batch fixed fittings by finish.
        private void BuildCinemaProjector(Transform stand,bool closeup)
        {
            Mesh Shape(PrimitiveType type){
                var temp=GameObject.CreatePrimitive(type);
                var mesh=temp.GetComponent<MeshFilter>().sharedMesh;
                temp.SetActive(false);Destroy(temp);return mesh;
            }
            var block=Shape(PrimitiveType.Cube);
            var wheel=Shape(PrimitiveType.Cylinder);
            var parts=new Dictionary<Material,List<CombineInstance>>();
            var body=EstateMaterial(new Color32(27,65,68,255),1);
            var dark=EstateMaterial(new Color32(20,25,36,255),1);
            var brass=EstateMaterial(new Color32(210,144,63,255),1);
            var lamp=GraphicsEmissive("7C / soczewka",new Color(1,.72f,.31f),1.6f);
            void Box(Material m,float x,float y,float z,float w,float h,float d,float angle=0)
                =>QueueEstatePart(parts,block,m,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(angle,0,0));
            void Disc(Material m,float x,float y,float z,float radius,float length,bool lens=false)
                =>QueueEstatePart(parts,wheel,m,new Vector3(x,y,z),new Vector3(radius*2,length*.5f,radius*2),
                    lens?Quaternion.Euler(90,0,0):Quaternion.Euler(0,0,90));
            void Bake(Transform owner){AssembleEstateParts(owner,"Kino / "+owner.name,parts);parts.Clear();}
            Box(dark,0,.04f,0,.64f,.08f,.75f);
            Box(body,0,.51f,0,.33f,.92f,.42f);
            Box(brass,0,.98f,0,.56f,.045f,.8f);
            Box(body,0,1.22f,0,.45f,.46f,.71f);
            Box(dark,0,1.22f,-.37f,.37f,.36f,.04f);
            for(int i=0;i<6;i++)Box(brass,0,1.14f+i*.033f,-.395f,.28f,.012f,.02f);
            Disc(dark,0,1.3f,.46f,.115f,.24f,true);
            Disc(brass,0,1.3f,.57f,.13f,.06f,true);
            Disc(lamp,0,1.3f,.607f,.102f,.02f,true);
            foreach(int s in new[]{-1,1}){
                Box(dark,0,1.53f,.215f*s,.068f,.42f,.055f,31*s);
                for(int i=0;i<5;i++)Box(dark,.228f*s,1.23f,-.22f+i*.065f,.016f,.19f,.032f);
                Disc(brass,.238f*s,1.25f,.2f,.074f,.029f);
            }
            Bake(stand);
            foreach(int s in new[]{-1,1}){
                var reel=CinemaNode(stand,"Szpula",new Vector3(0,1.75f,s*.312f));
                Disc(dark,0,0,0,.274f,.104f);
                Disc(brass,0,0,0,.065f,.156f);
                for(int i=0;i<4;i++)Box(brass,0,0,0,.13f,.54f,.023f,i*45);
                Bake(reel);
                if(closeup){if(s<0)_supplyReel=reel;else _takeupReel=reel;}
            }
        }

        // Original cut-paper illustration. Paint in order inside each mesh, then animate
        // whole layers, keeping the projector independent of frame rate and video codecs.
        private sealed class CinemaCel
        {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<int> indices=new List<int>();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 bottom,Color32 top){
                int n=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                colors.Add(bottom);colors.Add(bottom);colors.Add(top);colors.Add(top);
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);
                indices.Add(n+2);indices.Add(n+3);indices.Add(n);
            }
            public void Rect(float x,float y,float w,float h,Color32 color,float tilt=0){
                Vector3 u=new Vector3(w*.5f,tilt*.5f,0),v=new Vector3(0,h*.5f,0),p=new Vector3(x,y,0);
                Quad(p-u-v,p+u-v,p+u+v,p-u+v,color,color);
            }
            public void Oval(float x,float y,float rx,float ry,Color32 color,int segments=24){
                int n=vertices.Count;
                for(int i=0;i<segments;i++){
                    float a=2*Mathf.PI*i/segments;
                    vertices.Add(new Vector3(x+rx*Mathf.Cos(a),y+ry*Mathf.Sin(a),0));colors.Add(color);
                    if(i>=2){indices.Add(n);indices.Add(n+i-1);indices.Add(n+i);}
                }
            }
            public Mesh Finish(string label){
                var mesh=new Mesh{name=label};
                mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
                mesh.UploadMeshData(true);
                vertices.Clear();colors.Clear();indices.Clear();
                return mesh;
            }
        }

        private void BuildCinemaScreen()
        {
            _projectionSet=CinemaNode(_adventureRoot.transform,"7C / kino objazdowe",new Vector3(0,0,-485));
            var booth=CinemaNode(_projectionSet,"Aparat",new Vector3(0,0,-6));
            BuildCinemaProjector(booth,true);
            _projectorLight=CinemaNode(booth,"Żarówka",new Vector3(.65f,1.85f,.6f)).gameObject.AddComponent<Light>();
            _projectorLight.range=3.8f;_projectorLight.color=new Color(1,.73f,.38f);
            _projectorLight.shadows=LightShadows.None;
            var slate=new Color(.067f,.09f,.14f);
            ParkPart(_projectionSet,"Fasada",new Vector3(0,4,.34f),new Vector3(32,16,.48f),slate);
            ParkPart(_projectionSet,"Bruk",new Vector3(0,-.08f,-5),new Vector3(32,.16f,20),slate);
            ParkPart(_projectionSet,"Rama",new Vector3(0,3.2f,.06f),new Vector3(10.24f,4.24f,.1f),new Color(.44f,.32f,.22f));
            var cel=new CinemaCel();
            var paper=new Material(Resources.Load<Shader>("Art/Interface/WorldTextDepth")){mainTexture=Texture2D.whiteTexture};
            _adventureMaterials[new Color(.019f,.027f,.051f,.617f)]=paper;
            Transform Layer(Transform parent,string name,int order,float x=0,float y=0){
                var tr=CinemaNode(parent,name,new Vector3(x,y,-order*.002f));
                var mesh=cel.Finish(name);_estateMeshes.Add(mesh);
                tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=tr.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=paper;
                renderer.sortingOrder=order;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                return tr;
            }
            void Print(Transform tr,string caption,float x,float y,float width,Color color,int order){
                Line000Print(tr,caption,new Vector3(x,y,-.015f),width,color);
                tr.GetChild(tr.childCount-1).GetComponent<MeshRenderer>().sortingOrder=order;
            }
            var ink=new Color32(13,25,43,255);var blue=new Color32(18,96,142,255);
            var lagoon=new Color32(66,166,171,255);var orange=new Color32(243,100,57,255);
            var moon=new Color32(255,199,92,255);var cream=new Color32(255,235,184,255);
            _filmGate=CinemaNode(_projectionSet,"Okno taśmy",new Vector3(0,3.2f,0));
            cel.Quad(new Vector3(-5,-2,0),new Vector3(5,-2,0),new Vector3(5,2,0),new Vector3(-5,2,0),lagoon,ink);
            var rng=new System.Random(217);
            for(int i=0;i<114;i++){
                float x=(float)rng.NextDouble()*9.7f-4.85f,y=(float)rng.NextDouble()*3-1.1f;
                cel.Rect(x,y,.021f,i%9==0?.17f:.021f,cream);
                if(i%9==0)cel.Rect(x,y,.12f,.018f,cream);
            }
            for(int i=0;i<18;i++){
                float x=-4.72f+i*.554f;int floors=rng.Next(2,7);
                cel.Rect(x,-2+floors*.111f,.56f,floors*.222f,ink);
                for(int j=0;j<floors;j++)for(int k=0;k<3;k++)
                    cel.Rect(x-.16f+k*.16f,-1.9f+j*.218f,.088f,.1f,rng.Next(4)==0?moon:blue);
            }
            for(int i=0;i<32;i++)foreach(int s in new[]{-1,1})cel.Rect(-4.81f+i*.31f,1.91f*s,.13f,.07f,cream);
            Layer(_filmGate,"Gądów / noc",1);

            for(int i=4;i>0;i--)cel.Oval(0,0,.82f+i*.079f,.82f+i*.079f,new Color32(255,212,124,27),48);
            cel.Oval(0,0,.84f,.84f,moon,60);
            cel.Oval(.36f,-.29f,.19f,.145f,orange);
            cel.Oval(-.52f,-.04f,.12f,.096f,orange);
            cel.Oval(-.21f,-.32f,.23f,.09f,ink);cel.Oval(-.21f,-.36f,.25f,.081f,moon);
            cel.Rect(-.07f,.48f,1.4f,.12f,ink,.12f);
            cel.Oval(.02f,.72f,.83f,.263f,ink);cel.Rect(0,.63f,1.34f,.056f,orange,.11f);
            cel.Oval(-.12f,.73f,.091f,.091f,moon);
            _lunarInspector=Layer(_filmGate,"Księżyc / kanar",2,1.55f,.5f);
            foreach(float x in new[]{-.33f,.09f}){
                cel.Oval(x,0,.148f,.19f,cream);
                cel.Oval(x-.06f,-.038f,.066f,.112f,ink);
                cel.Rect(x,.23f,.29f,.05f,ink,x<0?-.08f:.08f);
            }
            _inspectorLids=Layer(_lunarInspector,"Kontrola",3,0,.11f);

            // Pantograph, roof vents, glazed doors, commuters and lights of the blue tram.
            cel.Rect(-.57f,.65f,.58f,.043f,ink,.36f);cel.Rect(-.12f,.65f,.4f,.043f,ink,-.36f);
            cel.Rect(-.27f,.84f,.74f,.052f,ink);
            for(int s=-1;s<=1;s+=2){
                cel.Oval(.87f*s,-.43f,.214f,.214f,ink);
                cel.Oval(.87f*s,-.43f,.103f,.103f,lagoon);
                cel.Oval(.87f*s,-.43f,.045f,.045f,ink);
            }
            cel.Rect(0,0,2.96f,.86f,ink);cel.Rect(0,.36f,2.92f,.21f,cream);
            cel.Rect(0,-.08f,2.9f,.61f,blue);cel.Rect(0,-.21f,2.92f,.08f,cream);
            for(int i=0;i<7;i++){
                float x=-1.2f+.4f*i;
                cel.Rect(x,.096f,.354f,.42f,ink);cel.Rect(x,.11f,.304f,.35f,moon);
                if(i==1||i==5){cel.Rect(x,-.2f,.325f,.33f,ink);cel.Rect(x,-.016f,.024f,.67f,cream);continue;}
                cel.Oval(x,.02f,.105f,.122f,ink);cel.Oval(x+.02f,.136f,.069f,.082f,ink);
                cel.Rect(x,.214f,.292f,.033f,new Color32(255,251,214,124),.11f);
            }
            cel.Rect(.66f,.4f,.54f,.25f,ink);cel.Oval(1.448f,-.18f,.084f,.09f,cream);
            cel.Oval(-1.447f,-.18f,.074f,.075f,orange);
            _moonTram=Layer(_filmGate,"Wrocław / kurs 217",4);
            Print(_moonTram,"217",.66f,.4f,.32f,cream,5);

            cel.Rect(0,0,4.14f,2.46f,ink);cel.Rect(0,0,4.04f,2.36f,cream);
            cel.Rect(-1.66f,0,.54f,2.34f,orange);cel.Rect(.22f,.07f,3.02f,.025f,ink);
            for(int i=-5;i<=5;i++)cel.Oval(-1.35f,i*.21f,.043f,.043f,ink,8);
            _cinemaSlip=Layer(_filmGate,"Wezwanie",6);
            Print(_cinemaSlip,"URZĄD RZECZY ZAGINIONYCH",.26f,.89f,2.76f,ink,7);
            Print(_cinemaSlip,"PIOTR    /    NR 217",.27f,.45f,2.7f,ink,7);
            Print(_cinemaSlip,"2 GODZ.",-1.67f,0,1.49f,ink,7);
            _cinemaSlip.GetChild(2).localRotation=Quaternion.Euler(0,0,90);
            foreach(int s in new[]{-1,1}){
                cel.Rect(0,s*.341f,2.98f,.055f,orange);cel.Rect(s*1.46f,0,.055f,.68f,orange);
            }
            _cinemaStamp=Layer(_cinemaSlip,"Pieczęć",8,.23f,-.49f);
            Print(_cinemaStamp,"BRAK RESZTY",0,0,2.63f,orange,9);
            cel.Oval(0,-.09f,.33f,.231f,ink);
            for(int i=0;i<4;i++)cel.Oval(-.34f+i*.225f,i==0||i==3?.118f:.289f,.092f,.132f,ink);
            _cinemaPaw=Layer(_cinemaSlip,"Podpis Kluski",8,1.14f,-.55f);
            Print(_cinemaPaw,"UZNAJĘ",-1.19f,.084f,1.53f,ink,9);

            var start=new Color32(255,219,131,62);var end=new Color32(255,242,179,8);
            for(int s=-1;s<=1;s+=2)
                cel.Quad(new Vector3(-.06f,1.3f,-5.39f),new Vector3(.06f,1.3f,-5.39f),
                    new Vector3(4.95f,3.2f+s*1.93f,-.1f),new Vector3(-4.95f,3.2f+s*1.93f,-.1f),start,end);
            _projectorBeam=Layer(_projectionSet,"Snop światła",10);
        }

        private void PrepareProjection(int cut)
        {
            if(_projectionSet==null)BuildCinemaScreen();
            _cinemaCut=cut;_cinemaStamped=false;
            _projectionSet.gameObject.SetActive(true);
            _filmGate.gameObject.SetActive(false);
            _projectorBeam.gameObject.SetActive(false);
            _cinemaSlip.gameObject.SetActive(false);
            _cinemaPaw.gameObject.SetActive(false);
            _cinemaStamp.gameObject.SetActive(false);
            _projectorLight.intensity=1;
        }

        private void AnimateProjection(float t)
        {
            float turn=_motionReduced?0:Mathf.Min(1,t)*t*174;
            _supplyReel.localRotation=Quaternion.Euler(turn,0,0);
            _takeupReel.localRotation=Quaternion.Euler(turn*1.25f,0,0);
            bool lit=t>.86f;
            if(_filmGate.gameObject.activeSelf!=lit)_filmGate.gameObject.SetActive(lit);
            bool beam=lit&&t<CinemaFilmTimes[1];
            if(_projectorBeam.gameObject.activeSelf!=beam)_projectorBeam.gameObject.SetActive(beam);
            _projectorLight.intensity=lit?2.45f+(_motionReduced?0:.09f*Mathf.Sin(t*19)):1;
            float travel=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,11,t));
            _moonTram.localPosition=new Vector3(-3.23f+3.01f*travel,-.55f+1.12f*travel*travel,-.008f);
            _moonTram.localRotation=Quaternion.Euler(0,0,_motionReduced?0:Mathf.Sin(travel*Mathf.PI)*18);
            _inspectorLids.localScale=new Vector3(1,!_motionReduced&&(Mathf.Abs(t-6.7f)<.11f||Mathf.Abs(t-11.2f)<.12f)?.085f:1,1);
            float card=Mathf.SmoothStep(0,1,Mathf.InverseLerp(12.1f,13.4f,t));
            if(_cinemaSlip.gameObject.activeSelf!=(card>0))_cinemaSlip.gameObject.SetActive(card>0);
            _cinemaSlip.localRotation=Quaternion.Euler(0,0,_motionReduced?0:12*(1-card)-3);
            _cinemaSlip.localScale=Vector3.one*(_motionReduced?1:card);
            if(t<15.2f)return;
            var mark=_cinemaCut==2?_cinemaPaw:_cinemaStamp;
            if(!_cinemaStamped){
                _cinemaStamped=true;mark.gameObject.SetActive(true);
                if(_cinemaCut==2){EnsureKluskaBark();TryPlayKluskaBark(.6f);}
                else _audio?.PlayStamp();
                _speaker.text="DOPISEK NA TAŚMIE  /  7C";
                _subtitle.text=_cinemaCut==2?
                    "Kluska zjadła wezwanie. Pierwsze odwołanie ustne, które urząd przyjął bez koperty.":
                    "Piotr chciał odzyskać dwie godziny. Kasjerka spytała, czy ma drobniej.";
            }
            mark.localScale=Vector3.one*(_motionReduced?1:Mathf.SmoothStep(1.48f,1,Mathf.InverseLerp(15.2f,15.46f,t)));
            mark.localRotation=Quaternion.Euler(0,0,_cinemaCut==2?-8:5);
        }
    }
}
