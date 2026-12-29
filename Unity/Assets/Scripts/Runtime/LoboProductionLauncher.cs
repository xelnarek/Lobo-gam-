using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    // One front door, two independent productions. Never touch either save here.
    public sealed partial class LoboUnityShell
    {
        #if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LoboWebAdventureTarget(float x, float y);
        #endif

        private VisualElement ProductionRoot(string screen, string heading, string subtitle)
        {
            if(screen!="adventure-menu")ClearAdventureMenuScene();
            NightVoice();
            _audio?.StopAll();
            _tour=false;
            _remotePanelOpen=false;
            _cloudArchiveOpen=false;
            ReleaseFieldScene();
            _screen=screen;
            _root.Clear();
            _body=null; _menuNav=_menuFooter=_gameNav=null;
            _root.style.flexDirection=FlexDirection.Column;
            _root.style.paddingLeft=_root.style.paddingRight=12;
            _root.style.paddingTop=_root.style.paddingBottom=10;

            var scroll=new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow=1;
            scroll.style.minHeight=0;
            scroll.style.alignSelf=Align.Center;
            scroll.style.width=Length.Percent(100);
            scroll.style.maxWidth=1050;
            _root.Add(scroll);

            if(screen=="adventure-menu"){
                scroll.style.maxWidth=1120;
                scroll.verticalScrollerVisibility=ScrollerVisibility.Hidden;
                return scroll;
            }
            var header=Surface(scroll);
            header.style.backgroundColor=new Color(.025f,.045f,.065f,.98f);
            Text(header,"LOBO  /  WYBIERZ PRODUKCJĘ",12,true,Ice);
            Text(header,heading,IsCompactDevice?28:40,true,Color.white);
            Text(header,subtitle,14,false,_paper);
            return scroll;
        }

        private void ShowProductionLauncher()
        {
            if (_adventureActive) return;
            _motionReduced=PlayerPrefs.GetInt("lobo.still",0)==1;
            var content=ProductionRoot("production-selector","Dwie historie. Jedno uniwersum.",
                "Wybierz osobną grę. Każda zachowuje własny postęp.");
            var grid=new VisualElement();
            grid.style.flexDirection=FlexDirection.Row;
            grid.style.flexWrap=Wrap.Wrap;
            content.Add(grid);
            var classic=Surface(grid);
            var adventure=Surface(grid);
            foreach(var card in new[]{classic,adventure})
            {
                card.style.flexGrow=1;
                card.style.flexShrink=1;
                card.style.minWidth=0;
                card.style.marginLeft=card.style.marginRight=4;
            }
            grid.RegisterCallback<GeometryChangedEvent>(evt=>{
                var w=evt.newRect.width;
                if(w<1)return;
                float col=w<650?w-8:(w-16)/2;
                classic.style.width=adventure.style.width=Mathf.Max(0,col);
            });
            Text(classic,"01  /  ŚLEDZTWO",12,true,Gold);
            Text(classic,"LOBO — Tajne Akta",22,true,Color.white);
            Text(classic,"Kampania, śledztwa, zagadki oraz rozgrywka solo i multiplayer.",14,false,_paper);
            var main=Action(classic,"OTWÓRZ GŁÓWNĄ GRĘ",NightHome,true);
            main.style.minHeight=52;

            Text(adventure,"02  /  BULWAR IKARA",12,true,Ice);
            Text(adventure,"LOBO — Dwie godziny po bułkach",22,true,Color.white);
            Text(adventure,"Satyryczna przygodówka 3D/2D. Joanna i Kluska, mieszkańcy Wrocławia, tropienie, sekrety i absurdy polskiej codzienności.",14,false,_paper);
            var side=Action(adventure,"OTWÓRZ PRZYGODĘ 3D",ShowAdventureMenu,true);
            side.style.minHeight=52;
            PublishProductionSelection(content,"production-selector",main,side);
        }

        private void ShowAdventureMenu()
        {
            if (_adventureActive) return;
            var content=ProductionRoot("adventure-menu","","");
            LoadAdventureReducedMotion(this);
            BuildAdventureMenuScene();
            var nav=new VisualElement();nav.style.flexDirection=FlexDirection.Row;nav.style.backgroundColor=FieldNight;
            nav.style.alignItems=Align.Center;nav.style.paddingLeft=10;nav.style.paddingRight=4;nav.style.marginBottom=4;nav.style.borderBottomWidth=2;nav.style.borderBottomColor=FieldBrass;content.Add(nav);
            var brand=CoverLabel(nav,"LOBO  /  PRZYGODA 3D",13,CoverPaper,true);
            brand.style.flexGrow=1;brand.style.marginBottom=0;
            var back=CoverButton(nav,"WRÓĆ",ShowProductionLauncher);
            back.style.height=44;back.style.minHeight=44;back.style.minWidth=90;back.style.flexShrink=0;
            back.style.whiteSpace=WhiteSpace.NoWrap;
            DrawAdventureEntry(content);
            PublishProductionSelection(content,"adventure-menu",back,null);
        }

        private void PublishProductionSelection(VisualElement content,string screen,Button primary,Button secondary)
        {
            #if UNITY_WEBGL && !UNITY_EDITOR
            LoboWebSceneReady("production-transition",-1,-1);
            content.schedule.Execute(()=>{
                if(content.panel==null || _screen!=screen)return;
                var point=ControlTarget(primary);
                if(point.x<=0)return;
                var target=ControlTarget(secondary);
                LoboWebAdventureTarget(target.x,target.y);
                LoboWebSceneReady(screen,point.x,point.y);
            }).Every(250);
            #endif
        }
    }
}
