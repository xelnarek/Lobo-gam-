using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        // Layered silhouettes in a 96 × 112 design space. Geometry is static;
        // the eyes, head and shoulders move independently on the compositor.
        private void DispatchPortrait(VisualElement parent,int actor,string line)
        {
            var row=new VisualElement();
            row.style.flexDirection=FlexDirection.Row;
            row.style.alignItems=Align.Center;
            row.style.marginBottom=8;
            row.style.backgroundColor=new Color(.025f,.055f,.095f,.94f);
            parent.Add(row);
            var window=new VisualElement();
            window.style.width=96;window.style.height=112;window.style.flexShrink=0;
            window.style.overflow=Overflow.Hidden;
            window.pickingMode=PickingMode.Ignore;
            row.Add(window);
            var copy=new VisualElement();
            copy.style.flexGrow=1;copy.style.minWidth=0;
            copy.style.paddingLeft=copy.style.paddingRight=9;
            row.Add(copy);
            Color rim=actor==0?Gold:actor==1?Ice:new Color(.97f,.46f,.34f);
            Text(copy,actor==0?"WITEK   /   POCZTA":actor==1?"ECHO   /   RADIO":"MIRA   /   ARCHIWUM",12,true,rim);
            Text(copy,line,14,false,Color.white);
            var dark=new Color(.03f,.055f,.10f);
            var shadow=new Color(.14f,.22f,.31f);
            var light=new Color(.95f,.71f,.49f);
            VisualElement Layer(VisualElement host)
            {
                var node=new VisualElement{pickingMode=PickingMode.Ignore};
                node.style.position=Position.Absolute;node.style.left=0;node.style.top=0;
                node.style.width=96;node.style.height=112;host.Add(node);
                return node;
            }
            void Shape(Painter2D p,Color color,params float[] pts)
            {
                p.fillColor=color;p.BeginPath();p.MoveTo(new Vector2(pts[0],pts[1]));
                for(int i=2;i<pts.Length;i+=2)p.LineTo(new Vector2(pts[i],pts[i+1]));
                p.ClosePath();p.Fill();
            }
            window.generateVisualContent+=ctx=>{
                var p=ctx.painter2D;
                Shape(p,shadow,0,0,96,0,96,112,0,112);
                Shape(p,rim,0,57,96,7,96,30,0,80);
                Shape(p,rim,0,85,96,35,96,39,0,89);
            };
            var shoulders=Layer(window);
            shoulders.generateVisualContent+=ctx=>{
                var p=ctx.painter2D;
                Shape(p,dark,0,116,7,92,34,76,37,59,61,56,66,79,87,89,99,116);
                Shape(p,shadow,7,93,33,78,50,112,24,94,29,91);
                Shape(p,rim,64,78,86,88,96,109,82,91,66,86,55,106);
            };
            var head=Layer(shoulders);
            head.generateVisualContent+=ctx=>{
                var p=ctx.painter2D;
                if(actor==2)Shape(p,dark,13,91,19,30,37,10,62,12,76,34,82,90,54,71);
                Shape(p,dark,19,39,26,20,50,12,70,25,71,55,58,79,43,82,26,66);
                Shape(p,light,37,35,64,29,71,50,77,57,69,59,65,72,56,79,40,67);
                Shape(p,shadow,28,40,50,31,45,48,57,57,46,57,44,66,57,79,35,70,24,54);
                Shape(p,dark,55,65,67,63,64,67);
                Shape(p,dark,52,43,66,40,68,44,56,46);
                if(actor==0){
                    Shape(p,dark,12,21,51,7,72,18,65,29,89,35,64,38,19,34);
                    Shape(p,rim,18,26,65,25,64,28,19,29);
                    Shape(p,dark,46,64,57,59,69,61,70,65,57,63);
                }else if(actor==1){
                    Shape(p,dark,15,54,17,25,42,8,66,16,75,31,58,24,36,51,32,76);
                    Shape(p,rim,19,42,31,37,35,60,24,64);
                    Shape(p,dark,29,59,57,68,63,67,63,72,56,72,27,62);
                }else{
                    Shape(p,dark,23,51,24,20,51,11,74,25,72,38,60,24,40,38);
                    Shape(p,rim,29,47,51,48,68,46,70,48,52,51,29,50);
                    Shape(p,rim,29,62,33,62,31,74);
                }
            };
            var eye=Layer(head);
            eye.generateVisualContent+=ctx=>Shape(ctx.painter2D,dark,54,49,66,47,62,51);
            if(_motionReduced)return;
            float start=Time.unscaledTime;
            window.schedule.Execute(()=>{
                float t=Time.unscaledTime-start;
                shoulders.style.translate=new Translate(0,1.8f*Mathf.Sin(2*t),0);
                head.style.translate=new Translate(2.5f*Mathf.Sin(t*1.25f),Mathf.Sin(t*3),0);
                eye.style.opacity=Mathf.Repeat(t+actor,3.8f)<.16f?0:1;
            }).Every(66);
        }

        private Color SceneAccent
        {
            get
            {
                switch(_theme)
                {
                    case "cyber":return new Color(.32f,1f,.85f);
                    case "scifi":return new Color(.48f,.78f,1f);
                    case "fantasy":case "occult":return new Color(.83f,.66f,1f);
                    case "horror":return new Color(1f,.54f,.45f);
                    case "wesele":case "hotel":return new Color(1f,.68f,.65f);
                    case "rod":return new Color(.66f,.92f,.56f);
                    case "prl":case "classic":return new Color(1f,.77f,.43f);
                    default:return Ice;
                }
            }
        }

        // Draw the instruments once. Only the reticle moves during a scan.
        private void Instrument(VisualElement parent,string type,string caption)
        {
            Color accent=type=="UV"?new Color(.78f,.62f,1f):SceneAccent;
            var frame=new VisualElement{pickingMode=PickingMode.Ignore};
            frame.style.height=64;frame.style.marginBottom=8;
            frame.style.flexShrink=0;frame.style.overflow=Overflow.Hidden;
            frame.style.backgroundColor=new Color(.018f,.05f,.085f);
            frame.style.borderLeftWidth=2;frame.style.borderLeftColor=accent;
            parent.Add(frame);
            var art=new VisualElement{pickingMode=PickingMode.Ignore};
            art.style.position=Position.Absolute;art.style.right=0;
            art.style.width=124;art.style.height=64;frame.Add(art);
            art.generateVisualContent+=ctx=>{
                var pen=ctx.painter2D;
                void Line(float x,float y,float a,float b)
                {
                    pen.BeginPath();pen.MoveTo(new Vector2(x,y));
                    pen.LineTo(new Vector2(a,b));pen.Stroke();
                }
                pen.lineWidth=1;pen.strokeColor=new Color(.28f,.72f,.91f,.16f);
                for(int i=0;i<124;i+=12)Line(i,0,i,64);
                for(int i=8;i<64;i+=12)Line(0,i,124,i);
                pen.lineWidth=1.5f;pen.strokeColor=accent;
                if(type=="RADIO")
                {
                    for(int i=0;i<29;i++){
                        float h=2+22*Mathf.Abs(Mathf.Cos(i*.61f)*Mathf.Sin(i*.24f));
                        Line(5+i*4,32-h,5+i*4,32+h);
                    }
                }
                else if(type=="MAP")
                {
                    Vector2[] nodes={new Vector2(11,38),new Vector2(39,12),new Vector2(59,50),new Vector2(79,20),new Vector2(110,40)};
                    for(int i=1;i<nodes.Length;i++){
                        var a=nodes[i-1];var b=nodes[i];Line(a.x,a.y,b.x,b.y);
                    }
                    Line(11,38,79,20);Line(39,12,110,40);
                    pen.strokeColor=Gold;pen.lineWidth=6;
                    foreach(var node in nodes)Line(node.x,node.y-3,node.x,node.y+3);
                }
                else
                {
                    for(int n=0;n<8;n++){
                        float radius=5+3.8f*n;
                        pen.BeginPath();
                        for(int j=0;j<=42;j++){
                            float a=-2.6f+j*.124f;
                            float x=63+radius*Mathf.Sin(a)+5*Mathf.Cos(a);
                            float y=40-radius*Mathf.Cos(a)+2*Mathf.Sin(3*a);
                            if(j==0 || (n%3==0 && j==29))pen.MoveTo(new Vector2(x,y));
                            else pen.LineTo(new Vector2(x,y));
                        }
                        pen.Stroke();
                    }
                }
            };
            var label=NightText(frame,caption,12,accent,true);
            label.style.marginLeft=10;label.style.marginRight=127;
            label.style.flexGrow=1;label.style.unityTextAlign=TextAnchor.MiddleLeft;
            if(_motionReduced)return;
            var cursor=new VisualElement{pickingMode=PickingMode.Ignore};
            cursor.style.width=2;cursor.style.height=64;
            cursor.style.backgroundColor=new Color(1,.95f,.8f,.78f);
            art.Add(cursor);
            cursor.schedule.Execute(()=>cursor.style.translate=new Translate(120*Mathf.PingPong(Time.unscaledTime*.34f,1),0,0)).Every(50);
        }

        private void CaseFrame(VisualElement parent,string theme,string tag)
        {
            var poster=new Image{image=LoboIcons.LoadThemeBackdrop(theme),scaleMode=ScaleMode.ScaleAndCrop,pickingMode=PickingMode.Ignore};
            poster.style.height=IsCompactDevice?88:128;poster.style.flexShrink=0;
            poster.style.overflow=Overflow.Hidden;
            poster.style.borderBottomWidth=2;poster.style.borderBottomColor=Gold;
            parent.Add(poster);
            var stamp=NightText(poster,tag,12,Ice,true);
            stamp.style.position=Position.Absolute;stamp.style.left=9;stamp.style.bottom=4;
            stamp.style.backgroundColor=Ink;stamp.style.paddingLeft=stamp.style.paddingRight=8;
            stamp.style.paddingTop=stamp.style.paddingBottom=4;
        }

        // A single brand palette; story worlds change the scenery, not basic controls.
        private Color MenuAccent => Gold;

        private void RefreshMenuKeepingScroll()
        {
            float y=_body==null?0:_body.scrollOffset.y;
            ShowMenu();
            var view=_body;
            if(view!=null) view.schedule.Execute(()=>{
                if(_body==view && _screen=="menu")view.scrollOffset=new Vector2(0,y);
            }).ExecuteLater(1);
        }

        private void ChooseMenuWorld(int index)
        {
            index=LoboClientRules.WrapMenuIndex(index,_themeIds.Length);
            if(_theme==_themeIds[index])return;
            _presetId="";
            _theme=_themeIds[index];
            _catalogPage=0;
            ApplyThemePalette(_theme);
            RefreshMenuKeepingScroll();
        }

        private void DrawMenuIllustration(VisualElement parent)
        {
            var frame=new VisualElement();
            float logicalHeight=_height/Mathf.Max(.1f,_panelSettings.scale);
            frame.style.height=logicalHeight<520?88:logicalHeight<750?135:175;
            frame.style.flexShrink=0;
            frame.style.marginBottom=9;
            frame.style.overflow=Overflow.Hidden;
            frame.style.borderTopLeftRadius=frame.style.borderTopRightRadius=frame.style.borderBottomLeftRadius=frame.style.borderBottomRightRadius=8;
            frame.style.borderTopWidth=1;
            frame.style.borderTopColor=new Color(.8f,.55f,.26f,.55f);
            frame.style.borderBottomWidth=3;
            frame.style.borderBottomColor=MenuAccent;
            parent.Add(frame);
            var art=new Image {image=LoboIcons.LoadThemeBackdrop(_theme),scaleMode=ScaleMode.ScaleAndCrop,pickingMode=PickingMode.Ignore};
            art.style.flexGrow=1;
            frame.Add(art);
            var tag=new Label("●  AKTA / 02:17"){pickingMode=PickingMode.Ignore};
            tag.style.position=Position.Absolute;tag.style.top=7;tag.style.right=7;
            tag.style.paddingLeft=tag.style.paddingRight=8;tag.style.paddingTop=tag.style.paddingBottom=4;
            tag.style.backgroundColor=new Color(.025f,.035f,.043f,.92f);tag.style.color=MenuAccent;
            tag.style.fontSize=11;tag.style.unityFontStyleAndWeight=FontStyle.Bold;
            frame.Add(tag);
            var badge=new Label("ŚWIAT  /  "+LoboThemePalettes.Get(_theme).Label.ToUpperInvariant());
            badge.pickingMode=PickingMode.Ignore;
            badge.style.position=Position.Absolute;
            badge.style.left=8;
            badge.style.bottom=8;
            badge.style.maxWidth=Length.Percent(94);
            badge.style.backgroundColor=new Color(.025f,.035f,.043f,.94f);
            badge.style.color=MenuAccent;
            badge.style.paddingLeft=9;badge.style.paddingRight=9;badge.style.paddingTop=6;badge.style.paddingBottom=6;
            badge.style.fontSize=13;
            badge.style.whiteSpace=WhiteSpace.Normal;
            badge.style.unityFontStyleAndWeight=FontStyle.Bold;
            frame.Add(badge);
        }

        // Real UI Toolkit buttons: keyboard, touch and pointer use the same callback.
        private Button MenuTile(VisualElement parent,string title,string description,Texture2D art,bool selected,bool thumbnail,Action activate)
        {
            Color accent=MenuAccent;
            Color idle=selected?Color.Lerp(new Color(.07f,.10f,.12f),accent,.16f):new Color(.071f,.098f,.119f);
            Color over=Color.Lerp(idle,accent,.18f);
            Color pressed=Color.Lerp(idle,accent,.33f);
            var button=new Button(()=>{
                _audio?.UnlockOnUserGesture();
                activate?.Invoke();
            }){text="",tooltip=title+" — "+description};
            button.SetEnabled(!_busy);
            button.style.flexDirection=FlexDirection.Column;
            button.style.alignItems=Align.Stretch;
            button.style.justifyContent=Justify.FlexStart;
            button.style.flexShrink=0;
            button.style.marginLeft=0;
            button.style.marginRight=6;
            button.style.marginBottom=7;
            button.style.paddingTop=7;
            button.style.paddingBottom=7;
            button.style.paddingLeft=7;
            button.style.paddingRight=7;
            button.style.minHeight=thumbnail?100:108;
            button.style.backgroundColor=idle;
            LeatherPanel(button,.21f);
            button.style.borderTopWidth=button.style.borderLeftWidth=button.style.borderRightWidth=1;
            button.style.borderBottomWidth=selected?3:1;
            Color edge=selected?accent:new Color(.24f,.31f,.34f,.95f);
            button.style.borderTopColor=button.style.borderLeftColor=button.style.borderRightColor=button.style.borderBottomColor=edge;
            button.style.borderTopLeftRadius=button.style.borderTopRightRadius=button.style.borderBottomLeftRadius=button.style.borderBottomRightRadius=8;
            if(art!=null){
                var image=new Image{image=art,scaleMode=thumbnail?ScaleMode.ScaleAndCrop:ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};
                image.style.height=thumbnail?50:34;
                image.style.flexShrink=0;
                image.style.marginBottom=4;
                button.Add(image);
            }
            var headline=Text(button,(selected?"✓ ":"")+title,thumbnail?13:15,true,selected?accent:_paper);
            headline.pickingMode=PickingMode.Ignore;
            headline.style.unityTextAlign=TextAnchor.MiddleCenter;
            var detail=Text(button,selected?"WYBRANO":description,13,false,_muted);
            detail.pickingMode=PickingMode.Ignore;
            detail.style.unityTextAlign=TextAnchor.MiddleCenter;
            detail.style.marginBottom=0;
            button.RegisterCallback<PointerEnterEvent>(_=>button.style.backgroundColor=over);
            button.RegisterCallback<PointerLeaveEvent>(_=>button.style.backgroundColor=idle);
            button.RegisterCallback<PointerDownEvent>(_=>button.style.backgroundColor=pressed);
            button.RegisterCallback<PointerUpEvent>(_=>button.style.backgroundColor=over);
            button.RegisterCallback<FocusInEvent>(_=>{
                button.style.borderTopColor=button.style.borderLeftColor=button.style.borderRightColor=button.style.borderBottomColor=Color.white;
            });
            button.RegisterCallback<FocusOutEvent>(_=>{
                button.style.borderTopColor=button.style.borderLeftColor=button.style.borderRightColor=button.style.borderBottomColor=edge;
                button.style.backgroundColor=idle;
            });
            parent.Add(button);
            return button;
        }

        private void DrawWorldCarousel(VisualElement card)
        {
            int chosen=Math.Max(0,Array.IndexOf(_themeIds,_theme));
            var p=LoboThemePalettes.Get(_theme);
            Text(card,p.Label+"  /  "+(chosen+1)+" z "+_themeIds.Length,17,true,MenuAccent);
            Text(card,p.Tagline,13,false,_muted);
            var grid=new VisualElement();
            grid.style.flexDirection=FlexDirection.Row;
            grid.style.flexWrap=Wrap.Wrap;
            card.Add(grid);
            for(int offset=-1;offset<=1;offset++){
                int index=LoboClientRules.WrapMenuIndex(chosen+offset,_themeIds.Length);
                var palette=LoboThemePalettes.Get(_themeIds[index]);
                MenuTile(grid,_themeLabels[index],offset==0?"USTAWIONY ŚWIAT":palette.StampCode,LoboIcons.LoadThemeBackdrop(_themeIds[index]),offset==0,true,()=>ChooseMenuWorld(index));
            }
            grid.RegisterCallback<GeometryChangedEvent>(evt=>{
                int columns=LoboClientRules.WorldGalleryColumns(evt.newRect.width);
                float unit=Mathf.Floor((evt.newRect.width-6*(columns-1)-2)/columns);
                for(int i=0;i<grid.childCount;i++){
                    grid[i].style.width=Mathf.Max(0,unit);
                    grid[i].style.marginRight=i%columns==columns-1?0:6;
                }
            });
            // Direct access to all thirteen worlds remains available.
            var all=new DropdownField("Wszystkie światy",new System.Collections.Generic.List<string>(_themeLabels),chosen);
            all.RegisterValueChangedCallback(_=>{if(all.index>=0)ChooseMenuWorld(all.index);});
            card.Add(all);
        }
    }
}
