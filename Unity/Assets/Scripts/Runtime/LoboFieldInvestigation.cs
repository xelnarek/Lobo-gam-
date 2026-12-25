using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lobo.UnityRuntime
{
    // One playable 3D reconstruction uses only the actual public evidence list.
    // The existing round, action, reveal, notebook and verdict state is authoritative.
    public sealed partial class LoboUnityShell
    {
        private bool _fieldActive;
        private int _fieldPage;
        private string _fieldSelectedId = "";
        private GameObject _fieldRoot;
        private Light _fieldInspectionLight;
        private Texture2D _fieldPhoto;
        private readonly List<Material> _fieldMaterials = new List<Material>();
        private readonly Dictionary<string, Renderer> _fieldMarkers = new Dictionary<string, Renderer>();
        private Material _fieldReady, _fieldCollected, _fieldLocked, _fieldSelected;
        private const float FieldX = 36f;

        private bool CanEnterField() => LoboFieldRules.CanEnter(_mode, _caseData != null,
            _busy, _showSecret, _ballotOpen, _introActive, _hardcoreFailed);

        private LoboEvidence[] FieldEvidence() => (_caseData?.evidence ?? Array.Empty<LoboEvidence>())
            .Where(e => e != null && !string.IsNullOrEmpty(e.id)).GroupBy(e => e.id)
            .Select(g => g.First()).ToArray();

        private LoboFieldEvidenceState FieldState(LoboEvidence e) => LoboFieldRules.StateOf(
            e?.id, e == null || e.burned, e?.unlockRound ?? 1, _round,
            e != null && _revealedEvidence.Contains(e.id), e != null && _burnedEvidence.Contains(e.id), _actionsRemaining);

        // Both conventional list and the 3D reconstruction call this exact action.
        private bool SelectOrRevealEvidence(LoboEvidence evidence, bool fromField)
        {
            if (evidence == null || !LoboClientRules.CanRevealEvidence(evidence.id, evidence.burned,
                evidence.unlockRound, _round, _burnedEvidence)) return false;
            bool wasRevealed = IsUsableEvidence(evidence);
            if (!wasRevealed)
            {
                if (!SpendInvestigationAction((fromField ? "Zabezpieczenie w rekonstrukcji 3D: " : "Odtajnienie dowodu: ") + evidence.title))
                    return false;
                _revealedEvidence.Add(evidence.id);
            }
            _selectedEvidenceId = evidence.id;
            _status = wasRevealed ? "Wybrano dowód: " + evidence.title :
                (fromField ? "Zabezpieczono i odtajniono: " : "Odtajniono: ") + evidence.title;
            SaveCurrentProgress();
            return true;
        }

        private void OpenFieldScene()
        {
            if (!CanEnterField()) return;
            _fieldActive = true;
            _fieldPage = 0;
            _fieldSelectedId = "";
            _tour = false;
            BuildFieldScene();
            FieldCamera(out var eye, out var focus);
            if (_office != null) { _office.transform.position = eye; _office.transform.rotation = Quaternion.LookRotation(focus-eye); }
            DrawFieldView();
        }

        private void ReleaseFieldGeometry()
        {
            if (_fieldRoot != null) { _fieldRoot.SetActive(false); Destroy(_fieldRoot); }
            _fieldRoot = null;
            _fieldInspectionLight=null;
            _fieldMarkers.Clear();
            foreach (var m in _fieldMaterials) if (m != null) Destroy(m);
            _fieldMaterials.Clear();
        }

        private void ReleaseFieldScene()
        {
            _fieldActive = false;
            _fieldSelectedId = "";
            _fieldPage = 0;
            ReleaseFieldGeometry();
            if (_fieldPhoto != null) Destroy(_fieldPhoto);
            _fieldPhoto = null;
        }

        private void LeaveFieldScene(int tab)
        {
            // Carry the actual secured packet into its next investigative station.
            // A locked/unrevealed item must never become the selected usable clue.
            var packet=FieldEvidence().FirstOrDefault(e=>e.id==_fieldSelectedId);
            if (IsUsableEvidence(packet))
            {
                _selectedEvidenceId=packet.id;
                if (tab==3) _labFirstEvidenceId=packet.id;
            }
            ReleaseFieldScene();
            _fileTab = tab;
            ShowGame();
            if (_office != null)
            {
                CameraComposition(out var eye, out var focus);
                _office.transform.position = eye;
                _office.transform.rotation = Quaternion.LookRotation(focus-eye);
            }
        }

        private Material FieldMaterial(Color tint, Color emission)
        {
            var m = MakeMaterial(tint, emission);
            _fieldMaterials.Add(m);
            return m;
        }

        private GameObject FieldPart(string name, PrimitiveType type, Vector3 position, Vector3 scale,
            Material material, bool interactive = false)
        {
            var o = GameObject.CreatePrimitive(type);
            o.name = name;
            o.transform.SetParent(_fieldRoot.transform, false);
            o.transform.localPosition = position;
            o.transform.localScale = scale;
            o.GetComponent<Renderer>().sharedMaterial = material;
            if (!interactive && o.GetComponent<Collider>() != null) Destroy(o.GetComponent<Collider>());
            return o;
        }

        // Imported CC0 scenery is local, static and non-interactive. Evidence markers
        // remain the only actionable targets; a prop never fabricates a clue.
        private GameObject ImportFieldProp(string asset,Vector3 position,float maxSize,float yaw)
        {
            var prefab=Resources.Load<GameObject>("Art/Field/"+asset);
            var texture=Resources.Load<Texture2D>("Art/Field/"+asset+"_diffuse");
            if(prefab==null || texture==null || _fieldRoot==null)return null;
            var instance=Instantiate(prefab,_fieldRoot.transform);
            instance.name="LOBO Field CC0 "+asset;
            instance.transform.localPosition=Vector3.zero;
            instance.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var renderers=instance.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length==0){Destroy(instance);return null;}
            var mat=FieldMaterial(new Color(.83f,.85f,.88f),Color.black);
            mat.mainTexture=texture;
            if(texture.mipmapCount>1){texture.anisoLevel=4;texture.filterMode=FilterMode.Trilinear;}
            mat.SetFloat("_Glossiness",.27f);
            foreach(var renderer in renderers)
            {
                var mf=renderer.GetComponent<MeshFilter>();
                int count=mf!=null&&mf.sharedMesh!=null?mf.sharedMesh.subMeshCount:Mathf.Max(1,renderer.sharedMaterials.Length);
                var slots=new Material[Mathf.Max(1,count)];
                for(int i=0;i<slots.Length;i++)slots[i]=mat;
                renderer.sharedMaterials=slots;
            }
            foreach(var c in instance.GetComponentsInChildren<Collider>(true)){c.enabled=false;Destroy(c);}
            foreach(var a in instance.GetComponentsInChildren<Animator>(true))a.enabled=false;
            Bounds BoundsForProp(){
                Bounds b=renderers[0].bounds;
                for(int j=1;j<renderers.Length;j++)b.Encapsulate(renderers[j].bounds);
                return b;
            }
            var bounds=BoundsForProp();
            float size=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
            if(size<.001f || float.IsNaN(size) || float.IsInfinity(size)){Destroy(instance);return null;}
            instance.transform.localScale*=maxSize/size;
            bounds=BoundsForProp();
            instance.transform.position += _fieldRoot.transform.TransformPoint(position)-
                new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            return instance;
        }

        private void FieldCamera(out Vector3 eye, out Vector3 focus)
        {
            float shift = 0f;
            if (!_motionReduced && _fieldMarkers.TryGetValue(_fieldSelectedId, out var selected) && selected != null)
                shift = Mathf.Clamp(selected.bounds.center.x-FieldX,-1.5f,1.5f)*.18f;
            eye = new Vector3(FieldX+shift, 7.6f, -8.7f);
            focus = new Vector3(FieldX+shift, -.75f, 2.0f);
        }

        private void BuildFieldScene()
        {
            ReleaseFieldGeometry();
            _fieldRoot = new GameObject("LOBO Field Reconstruction");
            _fieldRoot.transform.position = new Vector3(FieldX,0,0);
            var concrete = FieldMaterial(new Color(.12f,.15f,.17f), Color.black);
            var metal = FieldMaterial(new Color(.19f,.23f,.25f), Color.black);
            var tape = FieldMaterial(new Color(.93f,.68f,.18f), new Color(.13f,.08f,.02f));
            var dark = FieldMaterial(new Color(.05f,.065f,.08f), Color.black);
            _fieldReady = FieldMaterial(new Color(.95f,.61f,.22f), new Color(.33f,.14f,.02f));
            _fieldCollected = FieldMaterial(new Color(.23f,.78f,.59f), new Color(.05f,.24f,.13f));
            _fieldLocked = FieldMaterial(new Color(.32f,.35f,.38f), Color.black);
            _fieldSelected = FieldMaterial(new Color(.37f,.82f,.97f), new Color(.18f,.45f,.68f));

            FieldPart("Reconstruction floor", PrimitiveType.Cube, new Vector3(0,-.12f,2), new Vector3(9,.2f,9), concrete);
            FieldPart("Reconstruction backdrop", PrimitiveType.Cube, new Vector3(0,1.8f,6.35f), new Vector3(9,3.8f,.18f), dark);
            for (int i=0; i<3; i++)
            {
                FieldPart("Survey grid", PrimitiveType.Cube, new Vector3(0,.01f,.3f+i*2.15f), new Vector3(8.4f,.02f,.025f), metal);
                FieldPart("Perimeter marker", PrimitiveType.Cube, new Vector3(-3.9f,.04f,.3f+i*2.15f), new Vector3(.10f,.045f,1.4f), tape);
                FieldPart("Perimeter marker", PrimitiveType.Cube, new Vector3(3.9f,.04f,.3f+i*2.15f), new Vector3(.10f,.045f,1.4f), tape);
            }
            // Real CC0 camera and lamp make the reconstruction feel like a working facility.
            // These are scenery, not photo or video evidence from the fictional case.
            ImportFieldProp("field_camera",new Vector3(-2.95f,1.8f,6.1f),.80f,20);
            ImportFieldProp("field_lamp",new Vector3(3.1f,.02f,3.8f),1.25f,40);
            // Props sit behind the playable stations and never receive evidence colliders.
            if(_qualityProfile==2 || (_qualityProfile==0 && !IsCompactDevice && !_nightEconomy))
            {
                var oak=FieldMaterial(new Color(.44f,.31f,.23f),Color.black);
                oak.mainTexture=Resources.Load<Texture2D>("Art/polyhaven_wood_planks");
                oak.mainTextureScale=new Vector2(2,1);
                var strip=FieldMaterial(SceneAccent*.64f,SceneAccent*.44f);
                FieldPart("Blat technika",PrimitiveType.Cube,new Vector3(0,.82f,5.75f),new Vector3(4.6f,.10f,.94f),oak);
                for(int side=-1;side<=1;side+=2)
                    FieldPart("Szafka technika",PrimitiveType.Cube,new Vector3(side*1.72f,.375f,5.75f),new Vector3(.94f,.79f,.84f),metal);
                FieldPart("Listwa robocza",PrimitiveType.Cube,new Vector3(0,.755f,5.32f),new Vector3(4.54f,.025f,.03f),strip);
                ImportFieldProp("medical_box",new Vector3(-1.65f,.87f,5.76f),.73f,12);
                ImportFieldProp("portable_cassette_player",new Vector3(.07f,.87f,5.68f),.62f,-14);
                ImportFieldProp("alarm_clock_01",new Vector3(1.7f,.87f,5.72f),.48f,18);
            }
            var lightObject=new GameObject("LOBO Field Inspection Light");
            lightObject.transform.SetParent(_fieldRoot.transform,false);
            _fieldInspectionLight=lightObject.AddComponent<Light>();
            _fieldInspectionLight.type=LightType.Point;
            _fieldInspectionLight.shadows=LightShadows.None;
            _fieldInspectionLight.range=2.8f;
            _fieldInspectionLight.intensity=.85f;
            _fieldInspectionLight.color=new Color(.68f,.84f,1f);
            _fieldInspectionLight.enabled=false;
            var entries = FieldEvidence();
            _fieldPage = LoboFieldRules.ClampPage(_fieldPage, entries.Length);
            var page = entries.Skip(_fieldPage * LoboFieldRules.PageSize).Take(LoboFieldRules.PageSize).ToArray();
            for(int i=0;i<page.Length;i++)
            {
                var e = page[i];
                float x=(i%2==0?-1.35f:1.35f), z=.6f+(i/2)*1.95f;
                FieldPart("Evidence station " + e.id, PrimitiveType.Cube, new Vector3(x,.26f,z), new Vector3(1.55f,.52f,1.20f), metal);
                FieldPart("Evidence station surface", PrimitiveType.Cube, new Vector3(x,.55f,z), new Vector3(1.42f,.07f,1.07f), dark);
                // This is a coded evidence packet, NOT a factual model of a weapon or crime-scene object.
                var packet=FieldPart("Evidence packet "+e.id, PrimitiveType.Cube, new Vector3(x,.86f,z), new Vector3(.94f,.48f,.78f), _fieldReady, true);
                TagProp(packet,"field:"+e.id,"Pakiet dowodowy");
                _fieldMarkers[e.id]=packet.GetComponent<Renderer>();
                var number=new GameObject("Evidence number");
                number.transform.SetParent(_fieldRoot.transform,false);
                number.transform.localPosition=new Vector3(x,.96f,z-.405f);
                var mesh=number.AddComponent<TextMesh>();
                mesh.text=(_fieldPage*LoboFieldRules.PageSize+i+1).ToString("00");
                var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if(font!=null){mesh.font=font;number.GetComponent<MeshRenderer>().sharedMaterial=font.material;}
                mesh.fontSize=72; mesh.characterSize=.075f; mesh.anchor=TextAnchor.MiddleCenter;
                mesh.color=new Color(.97f,.99f,1f);
                mesh.alignment=TextAlignment.Center;
                var icon=LoboIcons.GetCategoryIcon(e.category);
                if(icon!=null)
                {
                    var screenMat=FieldMaterial(Color.white,new Color(.16f,.16f,.16f));
                    screenMat.mainTexture=icon;
                    var iconPanel=FieldPart("Evidence category",PrimitiveType.Quad,new Vector3(x,1.36f,z),new Vector3(.57f,.57f,1f),screenMat);
                    iconPanel.transform.localRotation=Quaternion.identity;
                }
            }
            RefreshFieldMarkers();
        }

        private void RefreshFieldMarkers()
        {
            foreach(var e in FieldEvidence())
            {
                if(!_fieldMarkers.TryGetValue(e.id,out var marker) || marker==null) continue;
                var state=FieldState(e);
                marker.sharedMaterial=e.id==_fieldSelectedId?_fieldSelected:
                    state==LoboFieldEvidenceState.Collected?_fieldCollected:
                    state==LoboFieldEvidenceState.Ready?_fieldReady:_fieldLocked;
            }
            if (_fieldInspectionLight!=null)
            {
                bool focused=_fieldMarkers.TryGetValue(_fieldSelectedId,out var mark)&&mark!=null;
                _fieldInspectionLight.enabled=focused;
                if(focused) _fieldInspectionLight.transform.position=mark.bounds.center+new Vector3(.35f,1.05f,-.5f);
            }
        }

        private void FrameFieldView()
        {
            _framing=0f;
            _body.style.display=DisplayStyle.Flex;
            _body.style.flexGrow=0f;
            _body.style.flexShrink=1f;
            _body.style.height=Length.Percent(IsCompactDevice?39f:36f);
            _body.style.marginTop=StyleKeyword.Auto;
            _body.style.alignSelf=Align.Center;
            _body.style.width=Length.Percent(100f);
            _body.style.maxWidth=1050;
            _body.style.backgroundColor=new Color(.022f,.036f,.048f,.97f);
            _tourBar.style.display=DisplayStyle.None;
            _tourButton.style.display=DisplayStyle.None;
        }

        private string FieldStateLabel(LoboFieldEvidenceState state)
        {
            switch(state)
            {
                case LoboFieldEvidenceState.Ready: return "DO ANALIZY";
                case LoboFieldEvidenceState.Collected: return "ODTAJNIONY";
                case LoboFieldEvidenceState.Locked: return "BLOKADA RUNDY";
                case LoboFieldEvidenceState.NoActions: return "BRAK AKCJI";
                default: return "UTRACONY";
            }
        }

        private void PickFieldEvidence(string id)
        {
            if(!_fieldActive || !CanEnterField() || !FieldEvidence().Any(e=>e.id==id))return;
            _fieldSelectedId=id;
            if(_fieldPhoto!=null)Destroy(_fieldPhoto);
            _fieldPhoto=null;
            _audio?.PlayPaperFlip();
            RefreshFieldMarkers();
            DrawFieldView();
        }

        private void SecureFieldEvidence()
        {
            if(!_fieldActive || !CanEnterField())return;
            var e=FieldEvidence().FirstOrDefault(x=>x.id==_fieldSelectedId);
            if(e==null || LoboFieldRules.Cost(FieldState(e))<0)return;
            if(SelectOrRevealEvidence(e,true))
            {
                _audio?.PlayPin();
                RefreshFieldMarkers();
                CaptureFieldPhoto();
            }
            DrawFieldView();
        }

        // A small actual Unity camera image, session-only. No upload or generated evidence.
        private void CaptureFieldPhoto(bool closeUp=false)
        {
            Renderer marker=null;
            if(_office==null || (!closeUp && (!_fieldMarkers.TryGetValue(_fieldSelectedId,out marker) || marker==null)))return;
            RenderTexture previousActive=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(320,180,16,RenderTextureFormat.ARGB32);
            GameObject cameraObject=null;
            try
            {
                cameraObject=new GameObject("LOBO Field Evidence Camera");
                var camera=cameraObject.AddComponent<Camera>();
                camera.CopyFrom(_office);
                camera.enabled=false;
                var subject=closeUp?NightPhotoSubject():marker.bounds.center;
                camera.transform.position=subject+(closeUp?-_office.transform.forward*3.4f:new Vector3(1.25f,1.45f,-2.45f));
                camera.transform.LookAt(subject);
                camera.fieldOfView=39f;
                camera.ResetProjectionMatrix();
                camera.targetTexture=rt;
                camera.Render();
                RenderTexture.active=rt;
                if(_fieldPhoto!=null)Destroy(_fieldPhoto);
                _fieldPhoto=new Texture2D(320,180,TextureFormat.RGB24,false);
                _fieldPhoto.ReadPixels(new Rect(0,0,320,180),0,0);
                _fieldPhoto.Apply();
            }
            catch(Exception)
            {
                if(_fieldPhoto!=null)Destroy(_fieldPhoto);
                _fieldPhoto=null;
            }
            finally
            {
                if(cameraObject!=null)Destroy(cameraObject);
                RenderTexture.active=previousActive;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        private void FieldPage(int delta)
        {
            _fieldPage=LoboFieldRules.ClampPage(_fieldPage+delta, FieldEvidence().Length);
            _fieldSelectedId="";
            if(_fieldPhoto!=null)Destroy(_fieldPhoto);
            _fieldPhoto=null;
            BuildFieldScene();
            DrawFieldView();
        }

        private void DrawFieldView()
        {
            if(!_fieldActive)return;
            _screen="game";
            var body=NewRoot();
            FrameFieldView();
            var items=FieldEvidence();
            var page=items.Skip(_fieldPage*LoboFieldRules.PageSize).Take(LoboFieldRules.PageSize).ToArray();
            var strip=new VisualElement(); strip.style.flexDirection=FlexDirection.Row; strip.style.flexWrap=Wrap.Wrap; body.Add(strip);
            Action(strip,"← BIURO",()=>LeaveFieldScene(0),true);
            Action(strip,"LAB",()=>LeaveFieldScene(3));
            Action(strip,"ŚWIADKOWIE",()=>LeaveFieldScene(2));
            Action(strip,"TABLICA",()=>LeaveFieldScene(4));
            Text(body,"REKONSTRUKCJA TERENOWA  /  AKCJE "+_actionsRemaining+"  ·  "+UsableEvidenceCount()+"/"+items.Length+" ODT.",14,true,_amber);
            Text(body,"Kliknij pakiet w scenie albo wybierz numer poniżej. Znaczniki przedstawiają istniejące dowody, nie dodatkowe fakty.",12,false,_muted);
            var row=new VisualElement(); row.style.flexDirection=FlexDirection.Row; row.style.flexWrap=Wrap.Wrap; body.Add(row);
            for(int i=0;i<page.Length;i++)
            {
                var entry=page[i];
                string id=entry.id;
                var action=Action(row,(_fieldPage*LoboFieldRules.PageSize+i+1).ToString("00")+"  "+FieldStateLabel(FieldState(entry)),()=>PickFieldEvidence(id),id==_fieldSelectedId);
                action.style.flexGrow=0;
                action.style.minHeight=44;
            }
            if(LoboFieldRules.PageCount(items.Length)>1)
            {
                var pages=new VisualElement(); pages.style.flexDirection=FlexDirection.Row; body.Add(pages);
                Action(pages,"‹",()=>FieldPage(-1)).SetEnabled(_fieldPage>0);
                Text(pages,(_fieldPage+1)+"/"+LoboFieldRules.PageCount(items.Length),13,true,_paper);
                Action(pages,"›",()=>FieldPage(1)).SetEnabled(_fieldPage+1<LoboFieldRules.PageCount(items.Length));
            }
            var selected=items.FirstOrDefault(e=>e.id==_fieldSelectedId);
            if(selected==null){Text(body,"CENTRALA: zbierz materiał. Kawa złożyła już swoje zeznania.",13,false,_paper);return;}
            var state=FieldState(selected);
            var card=Surface(body,selected.title);
            Text(card,selected.category+"  ·  "+selected.foundAt+"  ·  "+FieldStateLabel(state),12,true,_muted);
            if(state==LoboFieldEvidenceState.Collected)Text(card,selected.description,14,false,_paper);
            else if(state==LoboFieldEvidenceState.Locked)Text(card,"Dostępny w rundzie "+selected.unlockRound+".",13,false,_muted);
            Text(card,LoboFieldRules.DispatchLine(state),12,false,_amber);
            var b=Action(card,state==LoboFieldEvidenceState.Collected?"PODGLĄD KADRU / 0 AKCJI":"UDOKUMENTUJ I ODTAJNIJ / 1 AKCJA",SecureFieldEvidence,true);
            b.SetEnabled(LoboFieldRules.Cost(state)>=0);
            if(state==LoboFieldEvidenceState.Collected)
                Action(card,"PRZENIEŚ DOWÓD DO LABORATORIUM",()=>LeaveFieldScene(3),true);
            if(_fieldPhoto!=null)
            {
                var img=new Image{image=_fieldPhoto,scaleMode=ScaleMode.ScaleToFit};
                img.style.height=120; card.Add(img);
                Text(card,"KADR Z REKONSTRUKCJI · PODGLĄD BIEŻĄCEJ SESJI",10,true,_muted);
            }
        }

        private void UpdateFieldInteraction()
        {
            if(!CanEnterField()){ReleaseFieldScene();ShowGame();return;}
            if(_fieldSelected!=null)
            {
                float glow=_motionReduced?.85f:.82f+Mathf.Sin(Time.unscaledTime*1.7f)*.14f;
                _fieldSelected.SetColor("_EmissionColor",new Color(.18f,.45f,.68f)*glow);
            }
            if(_office==null || !Input.GetMouseButtonDown(0) || _root?.panel==null)return;
            Vector3 p=Input.mousePosition;
            if(p.x<0||p.y<0)return;
            Vector2 ui=RuntimePanelUtils.ScreenToPanel(_root.panel,new Vector2(p.x,Screen.height-p.y));
            if((_mast!=null&&_mast.worldBound.Contains(ui)) || (_body!=null&&_body.worldBound.Contains(ui)))return;
            if(!Physics.Raycast(_office.ScreenPointToRay(p),out RaycastHit hit,28f))return;
            var tag=hit.collider!=null?hit.collider.GetComponent<LoboDeskProp>():null;
            if(tag!=null && tag.PropId.StartsWith("field:",StringComparison.Ordinal))
                PickFieldEvidence(tag.PropId.Substring("field:".Length));
        }
    }
}
