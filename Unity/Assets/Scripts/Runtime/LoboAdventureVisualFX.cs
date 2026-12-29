using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lobo.UnityRuntime
{
    public sealed partial class LoboUnityShell
    {
        // Adventure-local lighting preset. Restore the original desk lighting
        // and quality settings on exit: neither production leaks into the other.
        private bool _depthLightingActive;
        private Color _depthOldKeyColor;
        private Quaternion _depthOldKeyRotation;
        private float _depthOldKeyIntensity,_depthOldKeyStrength,_depthOldBias,_depthOldNormalBias,_depthOldDistance;
        private LightShadows _depthOldKeyShadows;
        private ShadowResolution _depthOldShadowResolution;
        private int _depthOldCascades,_depthOldAA;
        private ShadowQuality _depthOldShadowQuality;
        private AnisotropicFiltering _depthOldAnisotropic;
        private bool _depthOldCameraAA;
        private int _oldPixelLights;
        private const int DecorationLayer=30;
        private float[] _oldDetailDistances;

        // Only nonphysical, metre-scale dressing. Never re-layer triggers,
        // NPCs, clue meshes, the ground or large pieces of architecture.
        private void MarkSmallDecoration(GameObject prop,Vector3 size)
        {
            if(_oldDetailDistances==null||prop.layer!=0||size.sqrMagnitude>.36f)return;
            float extent=prop.transform.lossyScale.sqrMagnitude;
            if(extent<=.36f)prop.layer=DecorationLayer;
            if(extent<=.04f&&prop.TryGetComponent<Renderer>(out var detail))
                detail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        private Material _depthContactMaterial;
        private Texture2D _depthContactTexture;
        private float _depthNextContact;
        private sealed class DepthContact
        {
            public Transform target,shadow;
            public MeshRenderer renderer;
            public bool hero,dog;
            public Vector3 support,normal;
            public float distanceSq;public int order;
        }
        private readonly List<DepthContact> _depthContacts=new List<DepthContact>();
        private readonly List<DepthContact> _depthVisible=new List<DepthContact>(12);
        private readonly List<DepthContact> _depthNearby=new List<DepthContact>();
        private static int CompareDepthContacts(DepthContact a,DepthContact b){
            int distance=a.distanceSq.CompareTo(b.distanceSq);return distance!=0?distance:a.order.CompareTo(b.order);
        }

        private void BeginAdventureDepthLighting()
        {
            if(_depthLightingActive||_keyLight==null)return;
            _depthLightingActive=true;
            _depthOldKeyColor=_keyLight.color;_depthOldKeyRotation=_keyLight.transform.rotation;
            _depthOldKeyIntensity=_keyLight.intensity;_depthOldKeyStrength=_keyLight.shadowStrength;
            _depthOldBias=_keyLight.shadowBias;_depthOldNormalBias=_keyLight.shadowNormalBias;
            _depthOldKeyShadows=_keyLight.shadows;
            _depthOldDistance=QualitySettings.shadowDistance;_depthOldShadowResolution=QualitySettings.shadowResolution;
            _depthOldCascades=QualitySettings.shadowCascades;
            _depthOldAA=QualitySettings.antiAliasing;_depthOldShadowQuality=QualitySettings.shadows;
            _depthOldAnisotropic=QualitySettings.anisotropicFiltering;
            _oldPixelLights=QualitySettings.pixelLightCount;
            if(_office!=null){
                _depthOldCameraAA=_office.allowMSAA;
                if(string.IsNullOrEmpty(LayerMask.LayerToName(DecorationLayer))&&
                   (_office.cullingMask&(1<<DecorationLayer))!=0)
                    _oldDetailDistances=_office.layerCullDistances;
            }
            // Low, cool moonlight gives silhouette definition. Warm street pools are separate.
            _keyLight.color=new Color(.76f,.84f,1f);_keyLight.intensity=1.04f;
            _keyLight.transform.rotation=Quaternion.Euler(43f,-38f,0f);
            _keyLight.shadowBias=.026f;_keyLight.shadowNormalBias=.16f;
            RefreshAdventureDepthQuality();
        }
        private void RefreshAdventureDepthQuality()
        {
            if(!_depthLightingActive||_keyLight==null)return;
            int rank=ResolutionRank(_estateResolution);bool compact=IsCompactDevice;
            QualitySettings.antiAliasing=rank==0?0:rank>=2&&!compact?4:2;
            QualitySettings.shadows=rank==0?ShadowQuality.Disable:rank>=2?ShadowQuality.All:ShadowQuality.HardOnly;
            QualitySettings.anisotropicFiltering=rank==0?AnisotropicFiltering.Disable:AnisotropicFiltering.Enable;
            QualitySettings.pixelLightCount=rank==0?Mathf.Min(1,_oldPixelLights):_oldPixelLights;
            if(_office!=null){
                _office.allowMSAA=rank>0;
                if(_oldDetailDistances!=null){
                    var distances=(float[])_oldDetailDistances.Clone();
                    distances[DecorationLayer]=rank==0?20f:compact?30f:rank==1?38f:rank==2?54f:0f;
                    _office.layerCullDistances=distances;
                }
            }
            _keyLight.shadows=rank==0?LightShadows.None:rank>=2?LightShadows.Soft:LightShadows.Hard;
            _keyLight.shadowStrength=rank>=2?.61f:.5f;
            QualitySettings.shadowDistance=rank==0?12f:compact?22f:rank>=2?38f:24f;
            QualitySettings.shadowResolution=rank>=3&&!compact?ShadowResolution.VeryHigh:rank>=2?ShadowResolution.High:ShadowResolution.Medium;
            QualitySettings.shadowCascades=rank>=2&&!compact?2:0;
        }
        private void BuildAdventureContactShadows()
        {
            if(_adventureRoot==null||_adventurePlayer==null||_adventureKluska==null)return;
            var shader=Shader.Find("Sprites/Default");
            // A missing transparent shader must not produce an opaque black disk.
            if(shader==null||!shader.isSupported)return;
            const int size=64;
            _depthContactTexture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            _depthContactTexture.name="LOBO / procedural contact shadow";
            _depthContactTexture.wrapMode=TextureWrapMode.Clamp;_depthContactTexture.filterMode=FilterMode.Bilinear;
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float r=new Vector2((x+.5f-size*.5f)/(size*.5f),(y+.5f-size*.5f)/(size*.5f)).magnitude;
                // Tight occlusion at the feet with a feathered outer penumbra.
                float radial=.56f*Mathf.Exp(-r*r*16f)+.52f*(1f-Mathf.SmoothStep(0f,1f,r));
                pixels[y*size+x]=new Color32(7,11,18,(byte)Mathf.RoundToInt(radial*110f));
            }
            _depthContactTexture.SetPixels32(pixels);_depthContactTexture.Apply(false,true);
            _depthContactMaterial=new Material(shader){name="LOBO / soft contact",mainTexture=_depthContactTexture,color=Color.white};
            ResetAdventureContacts();
        }
        private void ResetAdventureContacts(){
            if(_depthContactMaterial==null)return;
            foreach(var old in _depthContacts)if(old.shadow!=null)Destroy(old.shadow.gameObject);
            _depthContacts.Clear();_depthNearby.Clear();_depthVisible.Clear();
            AddDepthContact(_adventurePlayer.transform,true,false);
            AddDepthContact(_adventureKluska.transform,true,true);
            foreach(var actor in _estateActors.Values)if(actor.root!=null)AddDepthContact(actor.root.transform,false,false);
            _depthNextContact=0;
            UpdateAdventureContactShadows();
        }
        private void AddDepthContact(Transform target,bool hero,bool dog)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Quad);go.name="LOBO / cień kontaktowy";
            var hit=go.GetComponent<Collider>();if(hit!=null){hit.enabled=false;Destroy(hit);}
            go.transform.SetParent(_adventureRoot.transform,false);
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=_depthContactMaterial;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            r.enabled=false;
            _depthContacts.Add(new DepthContact{target=target,shadow=go.transform,renderer=r,hero=hero,dog=dog,order=_depthContacts.Count});
        }
        private void UpdateAdventureContactShadows()
        {
            if(_depthContactMaterial==null||_adventurePlayer==null||_adventureKluska==null)return;
            // Keep the physics budget. Between probes project the moving feet
            // onto the last support plane instead of leaving shadows 0.09 s behind.
            if(Time.unscaledTime<_depthNextContact){
                foreach(var d in _depthVisible)
                    if(d.renderer!=null&&d.renderer.enabled)PlaceDepthContact(d);
                return;
            }
            _depthNextContact=Time.unscaledTime+.09f;_depthVisible.Clear();
            // Keep the fill cost bounded even on the crowded estate. Contacts
            // never participate in physics, navigation or interaction raycasts.
            int budget=ResolutionRank(_estateResolution)>=2&&!IsCompactDevice?10:5;
            var player=_adventurePlayer.transform.position;_depthNearby.Clear();
            foreach(var d in _depthContacts){
                if(d.renderer==null)continue;
                if(d.target==null){d.renderer.enabled=false;continue;}
                d.distanceSq=(d.target.position-player).sqrMagnitude;
                if(!d.target.gameObject.activeInHierarchy||(!d.hero&&d.distanceSq>=100f)){d.renderer.enabled=false;continue;}
                if(d.hero)UpdateDepthContact(d);
                else _depthNearby.Add(d);
            }
            // Dictionary insertion order put distant people ahead of close ones.
            // Keep the same raycast budget, reusing a list and a stable tie break.
            _depthNearby.Sort(CompareDepthContacts);
            for(int i=0;i<_depthNearby.Count;i++){
                var d=_depthNearby[i];if(i<budget)UpdateDepthContact(d);else d.renderer.enabled=false;
            }
        }
        private void UpdateDepthContact(DepthContact d)
        {
            if(!TryDogGround(d.target.position,out d.support,out d.normal)){d.renderer.enabled=false;return;}
            d.renderer.enabled=true;
            PlaceDepthContact(d);
            if(d.renderer.enabled)_depthVisible.Add(d);
        }
        private void PlaceDepthContact(DepthContact d)
        {
            if(d.target==null||!d.target.gameObject.activeInHierarchy){d.renderer.enabled=false;return;}
            var feet=d.target.position;
            float lift=Vector3.Dot(feet-d.support,d.normal);
            if(Mathf.Abs(lift)>.38f||(feet-d.support).sqrMagnitude>1.44f){d.renderer.enabled=false;return;}
            var heading=!d.dog&&d.hero&&_adventureJoanna!=null?_adventureJoanna.transform.forward:d.target.forward;
            var along=Vector3.ProjectOnPlane(heading,d.normal);
            if(along.sqrMagnitude<.001f)along=Vector3.ProjectOnPlane(Vector3.forward,d.normal);
            d.shadow.SetPositionAndRotation(feet+d.normal*(.005f-lift),Quaternion.LookRotation(-d.normal,along));
            float weight=1f-.46f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,.36f,lift));
            d.shadow.localScale=(d.dog?new Vector3(.68f,1.19f,1f):new Vector3(.83f,.68f,1f))*weight;
        }
        private void ClearAdventureDepthLighting()
        {
            foreach(var c in _depthContacts)if(c.shadow!=null)Destroy(c.shadow.gameObject);
            _depthContacts.Clear();_depthNearby.Clear();_depthVisible.Clear();_depthNextContact=0;
            if(_depthContactMaterial!=null)Destroy(_depthContactMaterial);
            if(_depthContactTexture!=null)Destroy(_depthContactTexture);
            _depthContactMaterial=null;_depthContactTexture=null;
            if(!_depthLightingActive)return;
            _depthLightingActive=false;
            if(_keyLight!=null){
                _keyLight.color=_depthOldKeyColor;_keyLight.transform.rotation=_depthOldKeyRotation;
                _keyLight.intensity=_depthOldKeyIntensity;_keyLight.shadowStrength=_depthOldKeyStrength;
                _keyLight.shadowBias=_depthOldBias;_keyLight.shadowNormalBias=_depthOldNormalBias;
                _keyLight.shadows=_depthOldKeyShadows;
            }
            QualitySettings.shadowDistance=_depthOldDistance;QualitySettings.shadowResolution=_depthOldShadowResolution;
            QualitySettings.shadowCascades=_depthOldCascades;
            QualitySettings.antiAliasing=_depthOldAA;QualitySettings.shadows=_depthOldShadowQuality;
            QualitySettings.anisotropicFiltering=_depthOldAnisotropic;
            QualitySettings.pixelLightCount=_oldPixelLights;
            if(_office!=null){
                _office.allowMSAA=_depthOldCameraAA;
                if(_oldDetailDistances!=null)_office.layerCullDistances=_oldDetailDistances;
            }
            _oldDetailDistances=null;
        }
    }
}
