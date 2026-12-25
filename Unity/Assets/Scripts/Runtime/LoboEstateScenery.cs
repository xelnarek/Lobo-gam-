using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private readonly List<Mesh> _estateMeshes=new List<Mesh>();
        private Transform _estateSwing;
        private VisualElement _adventureMissionPanel,_adventurePromptPanel,_adventureStatusPanel,_adventureMobileControls;
        private readonly List<CombineInstance> _estateBatch=new List<CombineInstance>();

        private Material EstateMaterial(Color color)
        {
            if(_adventureMaterials.TryGetValue(color,out var material))return material;
            material=new Material(Shader.Find("Standard"));material.color=color;material.SetFloat("_Glossiness",.15f);
            _adventureMaterials[color]=material;return material;
        }

        private void FacadeBatch(string name,Mesh cube,List<Matrix4x4> transforms,Color color,bool emission=false)
        {
            _estateBatch.Clear();
            foreach(var matrix in transforms)_estateBatch.Add(new CombineInstance{mesh=cube,transform=matrix});
            if(_estateBatch.Count==0)return;
            var mesh=new Mesh{name=name};mesh.CombineMeshes(_estateBatch.ToArray(),true,true);mesh.RecalculateBounds();
            _estateMeshes.Add(mesh);
            var go=new GameObject(name);go.transform.SetParent(_adventureRoot.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var material=EstateMaterial(color);
            if(emission){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*.55f);}
            go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }

        private void BuildTallEstateFacades(Color plaster,Color glass,Color warm,Color concrete)
        {
            var temp=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var cube=temp.GetComponent<MeshFilter>().sharedMesh;
            temp.SetActive(false);Destroy(temp);
            var darkWindows=new List<Matrix4x4>();var litWindows=new List<Matrix4x4>();
            var frames=new List<Matrix4x4>();var balconies=new List<Matrix4x4>();
            var dividers=new List<Matrix4x4>();
            // A real 10-storey residential scale (~28 m), not ten low LOD floors drawn independently.
            const float floorHeight=2.8f,height=28f;
            for(int side=-1;side<=1;side+=2)
            {
                _adventureCreateBlock("Wielka płyta / 10 pięter",new Vector3(side*10.4f,height/2,-31.7f),new Vector3(3.0f,height,19.5f),plaster);
                for(int row=0;row<10;row++)
                {
                    float floorY=row*floorHeight;
                    dividers.Add(Matrix4x4.TRS(new Vector3(side*8.86f,floorY+.10f,-31.7f),Quaternion.identity,new Vector3(.10f,.12f,19.4f)));
                    for(int bay=0;bay<6;bay++)
                    {
                        float z=-39+bay*2.9f,y=floorY+1.57f;
                        var m=Matrix4x4.TRS(new Vector3(side*8.84f,y,z),Quaternion.identity,new Vector3(.07f,1.42f,1.78f));
                        if((row*7+bay*3+side)%5==0)litWindows.Add(m);else darkWindows.Add(m);
                        frames.Add(Matrix4x4.TRS(new Vector3(side*8.78f,y,z),Quaternion.identity,new Vector3(.10f,1.44f,.055f)));
                        frames.Add(Matrix4x4.TRS(new Vector3(side*8.72f,y+.72f,z),Quaternion.identity,new Vector3(.12f,.09f,1.88f)));
                        frames.Add(Matrix4x4.TRS(new Vector3(side*8.72f,y-.72f,z),Quaternion.identity,new Vector3(.12f,.09f,1.88f)));
                        if(row>0 && bay%2==0)
                        {
                            balconies.Add(Matrix4x4.TRS(new Vector3(side*8.20f,floorY+.82f,z),Quaternion.identity,new Vector3(1.25f,.18f,2.0f)));
                            frames.Add(Matrix4x4.TRS(new Vector3(side*7.61f,floorY+1.30f,z),Quaternion.identity,new Vector3(.075f,.10f,2.0f)));
                            for(int rail=-2;rail<=2;rail++)frames.Add(Matrix4x4.TRS(new Vector3(side*7.61f,floorY+1.08f,z+rail*.40f),Quaternion.identity,new Vector3(.06f,.54f,.06f)));
                        }
                    }
                }
                // Visible human-sized front entrance and plaque, not walk-through into invisible interior.
                _adventureCreateBlock("Klatka / drzwi",new Vector3(side*8.80f,1.12f,-38.1f),new Vector3(.15f,2.24f,1.35f),new Color(.14f,.22f,.24f),false);
            }
            FacadeBatch("Osiedle / grupowane zimne okna",cube,darkWindows,glass);
            FacadeBatch("Osiedle / światło mieszkań",cube,litWindows,warm,true);
            FacadeBatch("Osiedle / grupowane ramy i poręcze",cube,frames,new Color(.19f,.22f,.23f));
            FacadeBatch("Osiedle / grupowane balkony",cube,balconies,concrete);
            FacadeBatch("Osiedle / pasy kondygnacji",cube,dividers,new Color(.34f,.34f,.32f));
        }

        private GameObject EstatePipe(Transform parent,string name,Vector3 a,Vector3 b,float radius,Color color)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=(a+b)*.5f;go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            go.transform.localScale=new Vector3(radius*2,(b-a).magnitude*.5f,radius*2);
            go.GetComponent<Renderer>().sharedMaterial=EstateMaterial(color);
            var collider=go.GetComponent<Collider>();if(collider!=null)collider.enabled=false;
            return go;
        }

        private void BuildEstatePlayground()
        {
            Color paint=new Color(.30f,.44f,.30f),metal=new Color(.24f,.27f,.29f),wood=new Color(.47f,.31f,.16f);
            // Real-scale A-frame and moving seat; optional investigation hotspot by the swing.
            var swing=new GameObject("Plac zabaw / huśtawka");swing.transform.SetParent(_adventureRoot.transform,false);swing.transform.localPosition=new Vector3(3.8f,0,-35.3f);
            for(int side=-1;side<=1;side+=2)
            {
                EstatePipe(swing.transform,"Huśtawka / noga",new Vector3(side*1.35f,0,-.8f),new Vector3(side*1.35f,2.3f,0),.055f,paint);
                EstatePipe(swing.transform,"Huśtawka / noga",new Vector3(side*1.35f,0,.8f),new Vector3(side*1.35f,2.3f,0),.055f,paint);
            }
            EstatePipe(swing.transform,"Huśtawka / belka",new Vector3(-1.43f,2.3f,0),new Vector3(1.43f,2.3f,0),.065f,paint);
            _estateSwing=new GameObject("Huśtawka / zawiesie").transform;_estateSwing.SetParent(swing.transform,false);_estateSwing.localPosition=new Vector3(0,2.3f,0);
            for(int side=-1;side<=1;side+=2)EstatePipe(_estateSwing,"Huśtawka / łańcuch",new Vector3(side*.27f,0,0),new Vector3(side*.27f,-1.85f,0),.018f,metal);
            var seat=GameObject.CreatePrimitive(PrimitiveType.Cube);seat.name="Huśtawka / siedzisko";seat.transform.SetParent(_estateSwing,false);
            seat.transform.localPosition=new Vector3(0,-1.85f,0);seat.transform.localScale=new Vector3(.62f,.09f,.34f);seat.GetComponent<Renderer>().sharedMaterial=EstateMaterial(wood);
            seat.GetComponent<Collider>().enabled=false;
            // Small readable, physically approachable observation marker beside the playground.
            AdventureTarget("Zegar przy placu","estate-clock","Zegar przy placu zabaw. Porównaj z zegarem monitoringu.",
                new Vector3(1.8f,1.07f,-34.9f),new Vector3(.32f,.32f,.14f),new Color(.78f,.69f,.48f));
            EstateSign("19:10",new Vector3(1.8f,1.07f,-34.99f),.08f);
            // Familiar Polish clothes-beating frame, now a physical landmark for Kluska's scent clue.
            var rack=new GameObject("Osiedle / trzepak");rack.transform.SetParent(_adventureRoot.transform,false);rack.transform.localPosition=new Vector3(-6.3f,0,-22.5f);
            for(int side=-1;side<=1;side+=2)EstatePipe(rack.transform,"Trzepak / słup",new Vector3(side*1.1f,0,0),new Vector3(side*1.1f,2.2f,0),.045f,metal);
            EstatePipe(rack.transform,"Trzepak / górna poprzeczka",new Vector3(-1.1f,2.15f,0),new Vector3(1.1f,2.15f,0),.045f,paint);
            EstatePipe(rack.transform,"Trzepak / dolna poprzeczka",new Vector3(-1.1f,1.10f,0),new Vector3(1.1f,1.10f,0),.038f,paint);
            void Place(string asset,Vector3 pos,float scale,float yaw)
            {
                var prefab=LoadAdventureCharacter(asset);if(prefab==null)return;
                var go=SpawnAdventureModel(prefab,_adventureRoot.transform,asset,scale);
                go.transform.localPosition=pos;go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            }
            Place("ParkBench",new Vector3(5.8f,0,-34.0f),.85f,90);
            Place("ParkBench",new Vector3(-6.8f,0,-30.5f),.85f,90);
            Place("TrashBin",new Vector3(7.2f,0,-24.3f),.85f,0);
            Place("TrashBin",new Vector3(-7.3f,0,-36.0f),.9f,0);
        }

        private void BuildBiedronkaFront()
        {
            Color cream=new Color(.84f,.72f,.42f),red=new Color(.64f,.08f,.055f),glass=new Color(.13f,.23f,.27f);
            // Detached low retail volume separates human-scale storefront from 28m residential slabs.
            _adventureCreateBlock("Sklep / pawilon",new Vector3(6.8f,1.65f,-27.6f),new Vector3(3.7f,3.3f,4.0f),cream);
            _adventureCreateBlock("Sklep / czerwony pas",new Vector3(6.8f,2.78f,-29.65f),new Vector3(3.7f,.65f,.14f),red,false);
            EstateSign("BIEDRONKA",new Vector3(6.8f,2.78f,-29.74f),.22f);
            _adventureCreateBlock("Sklep / witryna",new Vector3(7.25f,1.46f,-29.67f),new Vector3(2.2f,1.55f,.08f),glass,false);
            _adventureCreateBlock("Sklep / szyba wejścia",new Vector3(5.6f,1.17f,-29.67f),new Vector3(.95f,2.25f,.10f),glass,false);
            _adventureCreateBlock("Sklep / próg",new Vector3(5.6f,.06f,-30.05f),new Vector3(1.3f,.12f,.75f),new Color(.40f,.38f,.37f),false);
            EstateSign("BUŁKI  •  OSTATNIA SZTUKA",new Vector3(7.22f,1.7f,-29.78f),.11f);
        }

        private bool TryEstateDetailInteraction(string id)
        {
            if(id=="estate-clock")
            {
                _adventureProgress.estateClockSeen=true;
                SetAdventureStatus("Zegar przy huśtawce zgadza się z godziną 19:10. Monitoring Wieśka spieszył pięć minut.");
                return true;
            }
            if(id!="estate-mother")return false;
            if(_estateActors.TryGetValue(id,out var actor))actor.motion?.OneShot("wave",.9f);
            OpenEstateDialogue("Teściowa Joanny","Asia? Piotruś wyszedł tylko po chleb. Jak on mówi „zaraz”, to trzeba doliczyć korektę kalendarzową.",
                new[]{"Czy dzwonił do mamy?","Kiedyś też tak znikał?"},choice=>{
                    if(choice==0){_adventureProgress.estateMotherSeen=true;SetAdventureStatus("Teściowa: na placu widziałam go koło 19:10. Sprawdź zegar przy huśtawce; Wiesiek ma swoje czasy.");return true;}
                    SetAdventureStatus("Raz wyszedł po baterie do pilota. Wrócił z czajnikiem, psem sąsiada i trzema paragonami.");return false;
                });
            return true;
        }

        private void UpdateEstateSwing()
        {
            if(_estateSwing!=null)_estateSwing.localRotation=Quaternion.Euler(_motionReduced?0:Mathf.Sin(Time.unscaledTime*1.25f)*7.5f,0,0);
        }

        private void LayoutAdventureViewport()
        {
            bool compact=IsCompactDevice;
            if(_adventureMissionPanel!=null)_adventureMissionPanel.style.width=compact?Mathf.Min(250,NW-24):360;
            if(_adventureStatusPanel!=null){_adventureStatusPanel.style.top=compact?112:0;_adventureStatusPanel.style.maxWidth=compact?Mathf.Min(250,NW-24):310;}
            if(_adventurePromptPanel!=null)_adventurePromptPanel.style.bottom=compact?98:20;
            if(_adventureMobileControls!=null)_adventureMobileControls.style.display=compact?DisplayStyle.Flex:DisplayStyle.None;
            if(!compact){_adventureMobileMove=Vector2.zero;_adventureMobileLook=Vector2.zero;}
        }

        private void RefreshAdventureViewport()
        {
            if(_width!=Screen.width || _height!=Screen.height || Mathf.Abs(WebViewportScale()-_lastRenderScale)>.015f)
            {
                ScalePanel();LayoutAdventureViewport();
            }
        }

        private void ClearEstateScenery()
        {
            foreach(var mesh in _estateMeshes)if(mesh!=null)Destroy(mesh);
            _estateMeshes.Clear();_estateBatch.Clear();_estateSwing=null;
            _adventureMissionPanel=_adventurePromptPanel=_adventureStatusPanel=_adventureMobileControls=null;
        }
    }
}
