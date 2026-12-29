using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        private readonly Dictionary<string,Mesh> _evidenceMeshes=new Dictionary<string,Mesh>();
        private readonly Material[] _evidenceSurfaces=new Material[3];
        private VisualElement _evidenceOverlay;

        // Each entry is one mesh with a shared print sheet. The original interaction
        // transform, target ID, shape and save-driven active state stay authoritative.
        private Mesh EvidenceMesh(string name)
        {
            if(_evidenceMeshes.TryGetValue(name,out var mesh))return mesh;
            var part=AdventureModelMotion.FilmPart("Evidence",name);
            var filter=part==null?null:part.GetComponentInChildren<MeshFilter>(true);
            return _evidenceMeshes[name]=filter==null?null:filter.sharedMesh;
        }

        private Material EvidenceSurface(string name)
        {
            int kind=name=="Coin"||name=="Fuse"?2:name.StartsWith("Ration")||name=="Tape"||name=="CoffeeSeal"?1:0;
            if(_evidenceSurfaces[kind]!=null)return _evidenceSurfaces[kind];
            var sheet=Resources.Load<Texture2D>("AdventureMaterials/Evidence");
            var shader=Shader.Find("Standard");
            if(sheet==null||shader==null)return null;
            var m=new Material(shader){name="LOBO / przedmioty "+kind,mainTexture=sheet};
            m.SetFloat("_Metallic",kind==2?.51f:kind==1?.17f:0);
            m.SetFloat("_Glossiness",kind==2?.52f:kind==1?.33f:.12f);
            return _evidenceSurfaces[kind]=m;
        }

        private bool MountEvidence(GameObject target,string name)
        {
            var mesh=EvidenceMesh(name);
            var surface=EvidenceSurface(name);
            if(mesh==null||surface==null)return false;
            var holder=new GameObject(name);
            holder.transform.SetParent(target.transform,false);
            var scale=target.transform.localScale;
            holder.transform.localScale=new Vector3(1/scale.x,1/scale.y,1/scale.z);
            holder.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=surface;
            target.GetComponent<Renderer>().enabled=false;
            return true;
        }

        private void ClearEvidence()
        {
            _evidenceOverlay?.RemoveFromHierarchy();
            _evidenceMeshes.Clear();
            for(int i=0;i<_evidenceSurfaces.Length;i++){
                if(_evidenceSurfaces[i]!=null)Destroy(_evidenceSurfaces[i]);
                _evidenceSurfaces[i]=null;
            }
        }

        private void AddEvidenceViewerButton(VisualElement parent,System.Action refreshBag)
        {
            var p=_adventureProgress;
            var items=new List<(string model,string title)>();
            if((p.estateClues&LoboAdventureRules.EstateList)!=0)items.Add(("ShoppingList","Lista Piotra"));
            if((p.estateClues&LoboAdventureRules.EstateScent)!=0)items.Add(("Scarf","Szal Piotra"));
            if(p.estateSecretFound)items.Add(("Receipt","Paragon 0000"));
            if(p.breadLeadStage>=2)items.Add(("BreadBag","Torba z piekarni"));
            if(p.grazynaCoinFound)items.Add(("Coin","Złotówka Grażyny"));
            if(p.damianStampFound)items.Add(("CoffeeSeal","Pieczątka Damiana"));
            if(p.cassetteCollected)items.Add(("Tape","Kaseta ze studia B"));
            if(p.fuseCollected)items.Add(("Fuse","Bezpiecznik 25 A"));
            for(int n=0;n<5;n++)if((p.neighborhoodDiscoveries&(1<<n))!=0)
                items.Add(("Notice"+(n+1),"Ogłoszenie "+(n+1)));
            if(p.shelter13==2)for(int n=1;n<=3;n++)items.Add(("Ration"+n,"Krypta 13 • konserwa "+n));
            if(items.Count!=0)FieldMenuButton(parent,"OBEJRZYJ W 3D  •  "+items.Count,()=>InspectEvidence(items,refreshBag),true).style.flexShrink=0;
        }

        // Snapshot on demand, coalescing all input events into at most one render per frame.
        // No camera or render target is kept alive during exploration.
        private void InspectEvidence(List<(string model,string title)> items,System.Action refreshBag)
        {
            if(_evidenceOverlay!=null||_adventureModal==null||items.Count==0)return;
            var journal=_adventureModal;
            var page=_evidenceOverlay=new VisualElement();
            page.style.position=Position.Absolute;
            page.style.left=page.style.top=page.style.right=page.style.bottom=0;
            page.style.backgroundColor=new Color(.025f,.055f,.078f);
            page.style.paddingTop=page.style.paddingBottom=12;
            page.style.paddingLeft=page.style.paddingRight=12;
            _root.Add(page);
            var head=new VisualElement();head.style.flexDirection=FlexDirection.Row;
            head.style.alignItems=Align.Center;head.style.flexShrink=0;page.Add(head);
            var title=AdventureLabel(head,"",18,FieldBrass,true);
            title.style.flexGrow=1;title.style.flexShrink=1;title.style.minWidth=0;
            FieldMenuButton(head,"WRÓĆ",()=>page.RemoveFromHierarchy()).style.flexShrink=0;
            var image=new Image{scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Position};
            image.style.flexGrow=1;image.style.flexBasis=0;image.style.minHeight=0;page.Add(image);
            var hint=AdventureLabel(page,"Przeciągnij, aby obrócić przedmiot",12,FieldMint);
            hint.style.unityTextAlign=TextAnchor.MiddleCenter;hint.style.flexShrink=0;
            bool discovered=false;
            var stage=new GameObject("LOBO / oględziny");
            stage.transform.position=new Vector3(0,-95,-840);
            var pivot=CinemaNode(stage.transform,"Obrót",Vector3.zero);
            var model=CinemaNode(pivot,"Eksponat",Vector3.zero);
            var filter=model.gameObject.AddComponent<MeshFilter>();
            var renderer=model.gameObject.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            var camera=CinemaNode(stage.transform,"Obiektyw",Vector3.back*2).gameObject.AddComponent<Camera>();
            camera.enabled=false;camera.orthographic=true;camera.nearClipPlane=.1f;camera.farClipPlane=4;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=page.style.backgroundColor.value;
            camera.allowHDR=false;camera.allowMSAA=false;camera.useOcclusionCulling=false;
            var key=CinemaNode(stage.transform,"Światło",new Vector3(-.41f,.84f,-1.28f)).gameObject.AddComponent<Light>();
            key.type=LightType.Point;key.range=4;key.intensity=1.38f;key.color=new Color(1,.925f,.84f);
            key.renderMode=LightRenderMode.ForcePixel;
            int edge=IsCompactDevice?768:1024;
            var rt=new RenderTexture(edge,edge,16,RenderTextureFormat.ARGB32){name="LOBO / detal",filterMode=FilterMode.Bilinear};
            camera.targetTexture=rt;image.image=rt;
            int index=0,held=-1;
            float pitch=0,yaw=0,zoom=1;
            bool dirty=false;
            Vector2 previous=Vector2.zero;

            bool BackVisible()=> (Quaternion.Euler(pitch,yaw,0)*Vector3.up).z>.78f;
            void FlipSheet(){
                pitch=BackVisible()?-81:90;
                yaw=0;zoom=1;Refresh();_audio?.PlayPaperFlip();
            }
            Button flip=null;
            flip=FieldMenuButton(page,"ODWRÓĆ LISTĘ",FlipSheet,true);
            flip.style.flexShrink=0;
            var row=new VisualElement();row.style.flexDirection=FlexDirection.Row;row.style.flexShrink=0;page.Add(row);

            void Refresh(){
                if(dirty)return;
                dirty=true;
                page.schedule.Execute(()=>{
                    dirty=false;
                    if(page.panel==null||stage==null||filter.sharedMesh==null)return;
                    pivot.localRotation=Quaternion.Euler(pitch,yaw,0);
                    if(items[index].model=="ShoppingList"){
                        bool back=BackVisible();
                        if(back&&LoboAdventureRules.InspectCallNote(_adventureProgress)){
                            discovered=true;SaveAdventureProgress();_audio?.PlayPin();
                        }
                        flip.text=back?"POKAŻ ZAKUPY":"ODWRÓĆ LISTĘ";
                        hint.text=back&&LoboAdventureRules.CanAskCalls(_adventureProgress)?
                            "Piotr ma drugą  •  "+LoboAdventureRules.CallsHint(_adventureProgress):
                            "Przeciągnij, aby obrócić przedmiot";
                    }
                    camera.orthographicSize=.54f/zoom;
                    camera.Render();image.MarkDirtyRepaint();
                });
            }
            void Show(int at){
                index=(at+items.Count)%items.Count;
                var entry=items[index];var mesh=EvidenceMesh(entry.model);
                flip.style.display=entry.model=="ShoppingList"?DisplayStyle.Flex:DisplayStyle.None;
                hint.text="Przeciągnij, aby obrócić przedmiot";
                title.text=(index+1)+" / "+items.Count+"   "+entry.title;
                if(mesh==null){page.RemoveFromHierarchy();return;}
                var size=mesh.bounds.size;
                float scale=1/Mathf.Max(size.x,Mathf.Max(size.y,size.z));
                model.localScale=Vector3.one*scale;model.localPosition=-mesh.bounds.center*scale;
                filter.sharedMesh=mesh;renderer.sharedMaterial=EvidenceSurface(entry.model);
                pitch=entry.model=="BreadBag"||entry.model.StartsWith("Ration")?-11:
                    entry.model=="CoffeeSeal"||entry.model=="Fuse"?-40:-81;
                yaw=0;zoom=1;Refresh();
            }
            void Button(string caption,System.Action action){
                var b=FieldMenuButton(row,caption,action);b.style.flexGrow=1;b.style.flexBasis=0;
                b.style.marginLeft=b.style.marginRight=2;b.style.fontSize=13;
                b.style.paddingLeft=b.style.paddingRight=1;
            }
            if(items.Count>1)Button("‹  POPRZ.",()=>Show(index-1));
            Button("RESET",()=>Show(index));
            Button("ZOOM",()=>{zoom=zoom>1?1:1.55f;Refresh();});
            if(items.Count>1)Button("DALEJ  ›",()=>Show(index+1));
            image.RegisterCallback<PointerDownEvent>(e=>{
                if(held>=0)return;
                held=e.pointerId;previous=e.position;image.CapturePointer(held);e.StopPropagation();
            });
            image.RegisterCallback<PointerMoveEvent>(e=>{
                if(held!=e.pointerId)return;
                Vector2 pos=e.position,delta=pos-previous;previous=pos;
                yaw-=delta.x*.62f;pitch+=delta.y*.62f;
                Refresh();e.StopPropagation();
            });
            image.RegisterCallback<PointerUpEvent>(e=>{if(held==e.pointerId){image.ReleasePointer(held);held=-1;}});
            image.RegisterCallback<PointerCaptureOutEvent>(e=>{if(held==e.pointerId)held=-1;});
            void JournalClosed(DetachFromPanelEvent e){if(page.parent!=null)page.RemoveFromHierarchy();}
            journal.RegisterCallback<DetachFromPanelEvent>(JournalClosed);
            page.RegisterCallback<DetachFromPanelEvent>(_=>{
                journal.UnregisterCallback<DetachFromPanelEvent>(JournalClosed);
                _evidenceOverlay=null;image.image=null;
                if(camera!=null)camera.targetTexture=null;
                if(rt!=null){rt.Release();Destroy(rt);}
                if(discovered&&journal.panel!=null)journal.schedule.Execute(()=>{if(_adventureModal==journal)refreshBag();});
                if(stage!=null){stage.SetActive(false);Destroy(stage);}
            });
            Show(0);
        }
    }
}
