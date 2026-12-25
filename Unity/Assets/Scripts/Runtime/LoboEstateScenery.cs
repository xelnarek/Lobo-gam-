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

        // A separate optional investigation: a full three-person clue chain and
        // physical garage console, with no change to the original chapter gate.
        private int _neighborStop;
        private float _neighborWait;
        private static readonly Vector3[] NeighborRoute={
            new Vector3(-6.3f,0,-33.5f),new Vector3(-5.3f,0,-34.9f),new Vector3(-5.25f,0,-32.9f)
        };
        private void BuildNeighborhoodCharacters()
        {
            EstateActorAt("Bombel","estate-bombel","Bombel",new Vector3(-2.8f,0,-29.3f),1.79f);
            EstateActorAt("Sasiad","estate-neighbor","Sąsiad z góry",NeighborRoute[0],1.77f);
            EstateActorAt("Michal","estate-michal","Michał",new Vector3(3.0f,0,-24.4f),1.81f);
            _neighborStop=1;_neighborWait=Time.unscaledTime+3f;
            Color wall=new Color(.37f,.37f,.33f),steel=new Color(.19f,.26f,.27f),roof=new Color(.13f,.15f,.16f),wood=new Color(.39f,.27f,.15f);
            _adventureCreateBlock("Garaż / tylna ściana",new Vector3(7.6f,1.3f,-23.0f),new Vector3(.20f,2.6f,3.8f),wall);
            _adventureCreateBlock("Garaż / ściana północna",new Vector3(5.75f,1.3f,-21.2f),new Vector3(3.9f,2.6f,.20f),wall);
            _adventureCreateBlock("Garaż / ściana południowa",new Vector3(5.75f,1.3f,-24.8f),new Vector3(3.9f,2.6f,.20f),wall);
            _adventureCreateBlock("Garaż / dach",new Vector3(5.75f,2.7f,-23),new Vector3(4.0f,.20f,4.0f),roof);
            _adventureCreateBlock("Garaż / brama segmentowa",new Vector3(3.85f,1.16f,-23),new Vector3(.12f,2.3f,3.10f),steel);
            for(int i=1;i<7;i++)
                _adventureCreateBlock("Garaż / prowadnica",new Vector3(3.76f,i*.30f,-23),new Vector3(.05f,.035f,3.05f),roof,false);
            EstateSign("GARAŻ MICHAŁA",new Vector3(3.73f,2.48f,-23),.15f,90);
            _adventureCreateBlock("Garaż / stolik",new Vector3(3.20f,.43f,-21.6f),new Vector3(.75f,.86f,.55f),wood);
            AdventureTarget("Skrzynka Michała","estate-garage","Zamek szyfrowy: odczytaj cztery cyfry z zeznań.",
                new Vector3(3.20f,.97f,-21.6f),new Vector3(.49f,.22f,.40f),steel);
            AddAdventureLight(new Vector3(3.65f,2.6f,-23),new Color(1f,.72f,.42f),.65f,5.5f);
        }

        private bool TryNeighborhoodInteraction(string id)
        {
            if(id=="estate-bombel"){
                _estateActors[id].motion?.OneShot("wave",.8f);
                OpenEstateDialogue("Bombel","05 Górka, mistrz maratonów towarzyskich. Piotr miał wpaść na pięć minut. Tu pięć minut to jednostka administracyjna.",
                    new[]{"Gdzie poszedł Piotr?","Co to za jednostka?","Pokaż mi konkretny trop."},choice=>{
                    if(choice==1){SetAdventureStatus("Bombel: pięć minut razy dwa krzesła i jedna historia z podstawówki.");return false;}
                    if(choice==0){SetAdventureStatus("Bombel: widziałem go przy garażu Michała. Nie wiem, co znalazł.");return false;}
                    LoboAdventureRules.RecordNeighborhoodClue(_adventureProgress,LoboAdventureRules.NeighborhoodBombel);
                    SetAdventureStatus("Bombel: zapamiętaj 05, jak nasza górka. Pierwsze dwie cyfry od skrzynki Michała.");return true;});
                return true;
            }
            if(id=="estate-neighbor"){
                _estateActors[id].motion?.OneShot("wave",.8f);
                OpenEstateDialogue("Sąsiad z góry","Dzień dobry! Niczego nie widziałem, ale na wszelki wypadek zapisałem wszystko. Z dźwiękiem i komentarzem.",
                    new[]{"Co zapisałeś przy garażu?","Czy wiesz, że jest noc?"},choice=>{
                    if(choice==1){SetAdventureStatus("Sąsiad: noc to pojęcie umowne. Mój remont jest poza czasem.");return false;}
                    LoboAdventureRules.RecordNeighborhoodClue(_adventureProgress,LoboAdventureRules.NeighborhoodNeighbor);
                    SetAdventureStatus("Sąsiad: zegar na skrzynce zatrzymał się na siedemnastej minucie. Druga część: 17.");return true;});
                return true;
            }
            if(id=="estate-michal"){
                _estateActors[id].motion?.OneShot("clapping",.6f);
                OpenEstateDialogue("Michał","Piotr wyszedł stąd z tajemniczym kwitkiem. Zostawił kopię w skrzynce. Zamek działa lepiej niż osiedlowy domofon.",
                    new[]{"Jak otworzyć skrzynkę?","Co robił Piotr w garażu?"},choice=>{
                    if(choice==1){SetAdventureStatus("Michał: próbowaliśmy naprawić radio. Ono chyba zaczęło naprawiać nas.");return false;}
                    LoboAdventureRules.RecordNeighborhoodClue(_adventureProgress,LoboAdventureRules.NeighborhoodMichal);
                    SetAdventureStatus("Michał: cztery cyfry. Najpierw numer górki, potem minuty z zegara. Popytaj pozostałych.");return true;});
                return true;
            }
            if(id!="estate-garage")return false;
            if(_adventureProgress.garageUnlocked){SetAdventureStatus("Kopia potwierdzenia odbioru jest już w notatniku.");return true;}
            if((_adventureProgress.neighborhoodClues&LoboAdventureRules.NeighborhoodAll)!=LoboAdventureRules.NeighborhoodAll){
                SetAdventureStatus("Brak tropów do szyfru. Odwiedź Bombla, sąsiada z góry i Michała.");return true;}
            OpenEstateDialogue("Skrzynka Michała","Cztery cyfry. Pierwsza para: górka. Druga: minuty z zegara.",
                new[]{"0517","1705","0521"},choice=>{
                if(!LoboAdventureRules.UnlockGarage(_adventureProgress,choice)){
                    SetAdventureStatus("Zamek nie puścił. Sprawdź kolejność w notatniku.");return false;}
                _audio?.PlayStamp();SetAdventureStatus("Kopia: Piotr miał odebrać zagubioną godzinę. Adres: administracja przy stacji nadawczej.");return true;});
            return true;
        }
        private void UpdateNeighborhoodCharacters()
        {
            if(!_estateActors.TryGetValue("estate-neighbor",out var actor)||actor.root==null||_adventurePlayer==null)return;
            var t=actor.root.transform;
            if(_adventureRadioOpen||Vector3.Distance(t.position,_adventurePlayer.transform.position)<2.4f||
                Time.unscaledTime<_neighborWait){actor.motion?.Locomotion("idle");return;}
            Vector3 delta=NeighborRoute[_neighborStop]-t.localPosition;
            if(delta.sqrMagnitude<.025f){
                _neighborStop=(_neighborStop+1)%NeighborRoute.Length;_neighborWait=Time.unscaledTime+3.3f;
                actor.motion?.Locomotion("idle");return;}
            t.localPosition=Vector3.MoveTowards(t.localPosition,NeighborRoute[_neighborStop],.95f*Time.unscaledDeltaTime);
            t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.LookRotation(delta.normalized,Vector3.up),Mathf.Clamp01(7f*Time.unscaledDeltaTime));
            actor.motion?.Locomotion("walk");
        }

        private bool TryEstateDetailInteraction(string id)
        {
            if(id=="estate-secret")
            {
                if(_adventureKluska==null||_adventureFocus==null||Vector3.Distance(_adventureKluska.transform.position,_adventureFocus.transform.position)>3.15f)
                {SetAdventureStatus("Kluska musi podejść do dziwnego papierka.");return true;}
                if(LoboAdventureRules.DiscoverEstateSecret(_adventureProgress)){
                    _kluskaMotion?.OneShot("eat",1.1f);_audio?.PlayStamp();
                    SetAdventureStatus("SEKRET: paragon 0000. Zakupiono godzinę czasu, wydano zero minut. Odbiór w administracji.");
                    _adventureFocus.gameObject.SetActive(false);
                }
                else SetAdventureStatus("Sekret już odkryty.");
                return true;
            }
            if(id=="estate-courier"){
                if(_estateActors.TryGetValue(id,out var courier))courier.motion?.OneShot("wave",.75f);
                OpenEstateDialogue("Kurier Zenek","Mam dostawę do klatki 4, ale na domofonie jest tylko numer komisji śledczej i jedno tajemnicze „nie działa”.",
                    new[]{"Czy widziałeś Piotra?","Co jest w tej torbie?"},choice=>{
                    if(choice==0){SetAdventureStatus("Zenek: Piotra nie widziałem. Ale Kluska coś węszyła przy koszu obok placu.");return true;}
                    SetAdventureStatus("To nie torba. To przenośne biuro reklamacji. Zamek jest na zwolnieniu.");return false;});
                return true;
            }
            if(id=="estate-clock")
            {
                _adventureProgress.estateClockSeen=true;
                SetAdventureStatus("Zegar przy huśtawce zgadza się z godziną 19:10. Monitoring Wieśka spieszył pięć minut.");
                return true;
            }
            if(id!="estate-mother")return false;
            if(_estateActors.TryGetValue(id,out var actor))actor.motion?.OneShot("wave",.9f);
            OpenEstateDialogue("Teściowa Joanny",LoboAdventureRules.EstateMotherLine,
                new[]{"Czy dzwonił do mamy?","Kiedyś też tak znikał?"},choice=>{
                    if(choice==0){_adventureProgress.estateMotherSeen=true;SetAdventureStatus("Teściowa: na placu widziałam go koło 19:10. Sprawdź zegar przy huśtawce; Wiesiek ma swoje czasy.");return true;}
                    SetAdventureStatus("Raz wyszedł po baterie do pilota. Wrócił z czajnikiem, psem sąsiada i trzema paragonami.");return false;
                });
            return true;
        }

        private int _estateCourierStop;
        private float _estateCourierWait;
        private void UpdateEstateCourier()
        {
            if(!_estateActors.TryGetValue("estate-courier",out var courier)||courier.root==null||_adventurePlayer==null)return;
            var t=courier.root.transform;
            if(Vector3.Distance(t.position,_adventurePlayer.transform.position)<2.6f||_adventureRadioOpen){
                courier.motion?.Locomotion("idle");return;
            }
            if(Time.unscaledTime<_estateCourierWait){courier.motion?.Locomotion("idle");return;}
            var target=new Vector3(-5.8f,0,_estateCourierStop==0?-34.7f:-32.1f);
            var delta=target-t.localPosition;
            if(delta.sqrMagnitude<.03f){_estateCourierStop=1-_estateCourierStop;_estateCourierWait=Time.unscaledTime+2.2f;courier.motion?.Locomotion("idle");return;}
            t.localPosition=Vector3.MoveTowards(t.localPosition,target,1.15f*Time.unscaledDeltaTime);
            t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.LookRotation(delta.normalized,Vector3.up),Mathf.Clamp01(7f*Time.unscaledDeltaTime));
            courier.motion?.Locomotion("walk");
        }

        private void UpdateEstateSwing()
        {
            if(_estateSwing!=null)_estateSwing.localRotation=Quaternion.Euler(_motionReduced?0:Mathf.Sin(Time.unscaledTime*1.25f)*7.5f,0,0);
        }

        private void LayoutAdventureViewport()
        {
            bool touch=AdventureTouchDevice();
            // The adventure is a full-screen viewport, not a document menu.
            // Cap oversized menu presets relative to the browser's CSS viewport.
            float render=WebViewportScale();
            if(touch)_panelSettings.scale=Mathf.Min(_panelSettings.scale,render*LoboAdventureRules.HudScale(Screen.width/render,Screen.height/render));
            LayoutAdventureHeader();
            bool landscape=NW>NH*1.16f;
            _adventureTouchMode=touch;
            float stick=Mathf.Clamp(Mathf.Min(NW*.205f,NH*.22f),60f,92f);
            float width=Mathf.Max(1,NW-12);
            if(_adventureMissionPanel!=null)_adventureMissionPanel.style.width=landscape?Mathf.Min(285,width*.42f):width;
            if(_adventureStatusPanel!=null){
                float missionHeight=_adventureMissionPanel!=null?_adventureMissionPanel.resolvedStyle.height:42;
                if(float.IsNaN(missionHeight)||missionHeight<1)missionHeight=42;
                _adventureStatusPanel.style.top=landscape?0:missionHeight+5;
                _adventureStatusPanel.style.maxWidth=landscape?Mathf.Min(300,width*.45f):Mathf.Min(285,width*.80f);
            }
            if(_adventurePromptPanel!=null){
                float inset=touch&&landscape?stick+9:0;
                _adventurePromptPanel.style.left=inset;_adventurePromptPanel.style.right=inset;
                _adventurePromptPanel.style.bottom=touch?(landscape?4f:stick+7):12;
                if(_adventurePrompt!=null)_adventurePrompt.style.maxWidth=Mathf.Max(90,Mathf.Min(280,width-inset*2));
            }
            if(_adventureMobileControls!=null)_adventureMobileControls.style.display=touch?DisplayStyle.Flex:DisplayStyle.None;
            if(_adventureMoveStick!=null)_adventureMoveStick.style.width=_adventureMoveStick.style.height=stick;
            if(_adventureLookStick!=null)_adventureLookStick.style.width=_adventureLookStick.style.height=stick;
            if(_office!=null)_office.fieldOfView=landscape?64f:77f;
            if(!touch)ResetAdventureTouch();
        }

        private void RefreshAdventureViewport()
        {
            if(_width!=Screen.width || _height!=Screen.height || Mathf.Abs(WebViewportScale()-_lastRenderScale)>.015f)
            {
                ResetAdventureTouch();ScalePanel();LayoutAdventureViewport();
            }
        }

        private void ClearEstateScenery()
        {
            foreach(var mesh in _estateMeshes)if(mesh!=null)Destroy(mesh);
            _estateMeshes.Clear();_estateBatch.Clear();_estateSwing=null;
            _adventureMissionPanel=_adventurePromptPanel=_adventureStatusPanel=_adventureMobileControls=null;
            _adventureMoveStick=_adventureLookStick=null;_adventureStickResets.Clear();
            _adventureHeader=null;_adventureHeaderTitle=null;_adventureJournalControl=_adventureExitControl=null;
        }
    }
}
