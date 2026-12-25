using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Lobo.UnityRuntime
{
    // Baked non-legacy GLTF clips imported in the Editor. No network or controller
    // dependency when a WebGL player runs. The graph lives only in this chapter.
    public sealed class AdventureModelMotion : MonoBehaviour
    {
        private AnimationClip[] _clips;
        private PlayableGraph _graph;
        private AnimationClipPlayable _play;
        private AnimationClip _current;
        private Animator _animator;
        private Animation _legacy;
        private float _oneShotUntil;
        private bool _loop;
        private Transform _rightArm,_rightFore;
        private Quaternion _armBase,_foreBase;
        private float _swingStart=-100f;
        private bool _armOverride;
        private readonly List<Material> _ownedMaterials = new List<Material>();
        private readonly List<Mesh> _ownedMeshes = new List<Mesh>();

        public static AdventureModelMotion Attach(GameObject wrapper,string resource)
        {
            var motion=wrapper.AddComponent<AdventureModelMotion>();
            motion._clips=Resources.LoadAll<AnimationClip>(resource);
            var model=wrapper.transform.GetChild(0).gameObject;
            motion._animator=model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            motion._animator.applyRootMotion=false;
            motion._legacy=model.GetComponentInChildren<Animation>();
            foreach(var bone in model.GetComponentsInChildren<Transform>(true))
            {
                if(bone.name.EndsWith("RightArm",StringComparison.OrdinalIgnoreCase))motion._rightArm=bone;
                if(bone.name.EndsWith("RightForeArm",StringComparison.OrdinalIgnoreCase))motion._rightFore=bone;
            }
            if(motion._rightArm!=null)motion._armBase=motion._rightArm.localRotation;
            if(motion._rightFore!=null)motion._foreBase=motion._rightFore.localRotation;
            motion.Locomotion("idle");
            if (resource == "AdventureCC0/Joanna") AddDetectiveTrenchCoat(wrapper, model);
            return motion;
        }


        // The bundled rigged Joanna model is deliberately lightweight and neutral.
        // Add a double-breasted trench coat as real 3D geometry around its existing
        // skeleton, with articulated sleeves parented to the forearm bones.
        private void AddDetectiveTrenchCoat(GameObject wrapper, GameObject model)
        {
            var coatMaterial = new Material(Shader.Find("Standard"));
            coatMaterial.name = "Joanna / camel trench fabric";
            _ownedMaterials.Add(coatMaterial);
            coatMaterial.color = new Color(.40f, .245f, .145f, 1f);
            coatMaterial.SetFloat("_Glossiness", .22f);
            coatMaterial.SetFloat("_Metallic", .025f);

            var lapelMaterial = new Material(Shader.Find("Standard"));
            lapelMaterial.name = "Joanna / trench lapel";
            _ownedMaterials.Add(lapelMaterial);
            lapelMaterial.color = new Color(.25f, .145f, .085f, 1f);
            lapelMaterial.SetFloat("_Glossiness", .20f);

            var liningMaterial = new Material(Shader.Find("Standard"));
            liningMaterial.name = "Joanna / coat lining";
            _ownedMaterials.Add(liningMaterial);
            liningMaterial.color = new Color(.075f, .065f, .055f, 1f);
            liningMaterial.SetFloat("_Glossiness", .12f);

            var brassMaterial = new Material(Shader.Find("Standard"));
            brassMaterial.name = "Joanna / antique brass";
            _ownedMaterials.Add(brassMaterial);
            brassMaterial.color = new Color(.64f, .43f, .18f, 1f);
            brassMaterial.SetFloat("_Metallic", .68f);
            brassMaterial.SetFloat("_Glossiness", .55f);

            var coat = new GameObject("Joanna / długi płaszcz detektywa");
            coat.transform.SetParent(wrapper.transform, false);

            // Three tapered cross-sections create a tailored shoulder, narrow waist
            // and flared knee-length hem. The coat follows the character controller
            // while both arm sleeves follow the actual humanoid rig.
            var vertices = new Vector3[12];
            float[] heights = { .34f, .82f, 1.34f };
            float[] halfWidths = { .285f, .215f, .255f };
            float[] halfDepths = { .165f, .145f, .155f };
            for (int ring = 0; ring < 3; ring++)
            {
                float x = halfWidths[ring], z = halfDepths[ring], y = heights[ring];
                int offset = ring * 4;
                vertices[offset] = new Vector3(-x, y, z);
                vertices[offset + 1] = new Vector3(x, y, z);
                vertices[offset + 2] = new Vector3(x, y, -z);
                vertices[offset + 3] = new Vector3(-x, y, -z);
            }

            var triangles = new int[60];
            int t = 0;
            for (int ring = 0; ring < 2; ring++)
            {
                int lower = ring * 4, upper = (ring + 1) * 4;
                for (int side = 0; side < 4; side++)
                {
                    int next = (side + 1) % 4;
                    int a = lower + side, b = lower + next;
                    int d = upper + side, e = upper + next;
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = e;
                    triangles[t++] = a; triangles[t++] = e; triangles[t++] = d;
                }
            }
            // Close the bottom and shoulder rims to avoid paper-thin silhouettes.
            triangles[t++] = 0; triangles[t++] = 3; triangles[t++] = 2;
            triangles[t++] = 0; triangles[t++] = 2; triangles[t++] = 1;
            triangles[t++] = 8; triangles[t++] = 9; triangles[t++] = 10;
            triangles[t++] = 8; triangles[t++] = 10; triangles[t++] = 11;

            var bodyMesh = new Mesh { name = "LOBO / tailored trench body" };
            _ownedMeshes.Add(bodyMesh);
            bodyMesh.vertices = vertices;
            bodyMesh.triangles = triangles;
            bodyMesh.RecalculateNormals();
            bodyMesh.RecalculateBounds();
            var body = new GameObject("Płaszcz / korpus");
            body.transform.SetParent(coat.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
            body.AddComponent<MeshRenderer>().sharedMaterial = coatMaterial;

            // Double lapels, a narrow dark opening and stitched front seams.
            AddCoatTriangle(coat.transform, "Lewy wyłóg", lapelMaterial,
                new Vector3(-.235f, 1.32f, .161f),
                new Vector3(-.105f, .99f, .177f),
                new Vector3(-.035f, 1.27f, .188f));
            AddCoatTriangle(coat.transform, "Prawy wyłóg", lapelMaterial,
                new Vector3(.235f, 1.32f, .161f),
                new Vector3(.035f, 1.27f, .188f),
                new Vector3(.105f, .99f, .177f));
            AddCoatBox(coat.transform, "Podszewka pod wyłogami", liningMaterial,
                new Vector3(0f, 1.12f, .157f), new Vector3(.075f, .31f, .012f));

            // Belt and brass buckle at the natural waist.
            AddCoatBox(coat.transform, "Pas płaszcza", lapelMaterial,
                new Vector3(0f, .835f, .171f), new Vector3(.445f, .052f, .028f));
            AddCoatBox(coat.transform, "Klamra pasa", brassMaterial,
                new Vector3(0f, .835f, .193f), new Vector3(.082f, .066f, .018f));
            AddCoatBox(coat.transform, "Szlufka lewa", brassMaterial,
                new Vector3(-.235f, .835f, .164f), new Vector3(.024f, .075f, .022f));
            AddCoatBox(coat.transform, "Szlufka prawa", brassMaterial,
                new Vector3(.235f, .835f, .164f), new Vector3(.024f, .075f, .022f));

            foreach (float y in new[] { 1.17f, 1.045f, .92f, .68f })
            {
                AddCoatButton(coat.transform, brassMaterial, new Vector3(-.058f, y, .184f));
                AddCoatButton(coat.transform, brassMaterial, new Vector3(.058f, y, .184f));
            }

            // Shoulder tabs and restrained cuffs give the silhouette a detective coat
            // rather than a recoloured sweater.
            AddCoatBox(coat.transform, "Naramiennik lewy", coatMaterial,
                new Vector3(-.205f, 1.325f, .015f), new Vector3(.105f, .025f, .16f));
            AddCoatBox(coat.transform, "Naramiennik prawy", coatMaterial,
                new Vector3(.205f, 1.325f, .015f), new Vector3(.105f, .025f, .16f));

            Transform leftArm = FindBone(model.transform, "LeftArm");
            Transform leftForearm = FindBone(model.transform, "LeftForeArm");
            Transform leftHand = FindBone(model.transform, "LeftHand");
            Transform rightArm = FindBone(model.transform, "RightArm");
            Transform rightForearm = FindBone(model.transform, "RightForeArm");
            Transform rightHand = FindBone(model.transform, "RightHand");
            AddCoatSleeve(leftArm, leftForearm, coatMaterial, "Rękaw lewy / górny");
            AddCoatSleeve(leftForearm, leftHand, coatMaterial, "Rękaw lewy / dolny");
            AddCoatSleeve(rightArm, rightForearm, coatMaterial, "Rękaw prawy / górny");
            AddCoatSleeve(rightForearm, rightHand, coatMaterial, "Rękaw prawy / dolny");
        }

        private static Transform FindBone(Transform root, string name)
        {
            foreach (var bone in root.GetComponentsInChildren<Transform>(true))
                if (string.Equals(bone.name, name, StringComparison.OrdinalIgnoreCase))
                    return bone;
            return null;
        }

        private static void AddCoatSleeve(Transform bone, Transform end, Material material, string label)
        {
            if (bone == null || end == null) return;
            Vector3 direction = bone.InverseTransformPoint(end.position);
            float length = direction.magnitude;
            if (length < .035f) return;

            var sleeve = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            sleeve.name = label;
            sleeve.transform.SetParent(bone, false);
            sleeve.transform.localPosition = direction * .5f;
            sleeve.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            float unitScale = Mathf.Max(.001f, bone.lossyScale.x);
            float worldLength = length * unitScale;
            float worldDiameter = Mathf.Clamp(worldLength * .39f, .045f, .095f);
            float diameter = worldDiameter / unitScale;
            sleeve.transform.localScale = new Vector3(diameter,
                Mathf.Max(.012f, (length - diameter) * .5f), diameter);
            sleeve.GetComponent<Renderer>().sharedMaterial = material;
            var collider = sleeve.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.Destroy(collider);
        }

        private void AddCoatTriangle(Transform parent, string name, Material material,
            Vector3 a, Vector3 b, Vector3 c)
        {
            var mesh = new Mesh { name = "LOBO / " + name };
            _ownedMeshes.Add(mesh);
            mesh.vertices = new[] { a, b, c };
            mesh.triangles = new[] { 0, 1, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void AddCoatBox(Transform parent, string name, Material material,
            Vector3 position, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            var collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.Destroy(collider);
        }

        private static void AddCoatButton(Transform parent, Material material, Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Guzik płaszcza";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(.018f, .018f, .008f);
            go.GetComponent<Renderer>().sharedMaterial = material;
            var collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.Destroy(collider);
        }

        private AnimationClip Find(string id)
        {
            if(_clips==null)return null;
            foreach(var clip in _clips)
            {
                string n=clip.name.ToLowerInvariant();
                if(n==id || n.EndsWith("|"+id) || n.StartsWith(id+"_") || n.EndsWith("_"+id))return clip;
            }
            return null;
        }
        public void Locomotion(string id)
        {
            if(Time.unscaledTime<_oneShotUntil)return;
            Play(id,true);
        }
        public void OneShot(string id,float seconds)
        {
            _oneShotUntil=Time.unscaledTime+seconds;
            if(id=="punch" && Find(id)==null)
            {
                _swingStart=Time.unscaledTime;
                _armOverride=true;
                return;
            }
            Play(id,false);
        }
        private void Play(string id,bool loop)
        {
            var clip=Find(id);
            if(clip==null)
            {
                // In the supplied realistic human model idle is a relaxed walk
                // frame held still, rather than a looping walk while stationary.
                if(id=="idle" && Find("walk") is AnimationClip walk)
                {
                    if(_current==walk && !_loop)return;
                    Select(walk,false);if(_graph.IsValid())_play.SetSpeed(0);
                }
                return;
            }
            if(clip==_current && loop==_loop)return;
            Select(clip,loop);
        }
        private void Select(AnimationClip clip,bool loop)
        {
            if(_graph.IsValid())_graph.Destroy();
            _current=clip;_loop=loop;
            if(clip.legacy)
            {
                if(_legacy!=null){_legacy.wrapMode=loop?WrapMode.Loop:WrapMode.Once;_legacy.Play(clip.name);}
                return;
            }
            _graph=PlayableGraph.Create("LOBO adventure movement");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output=AnimationPlayableOutput.Create(_graph,"Character",_animator);
            _play=AnimationClipPlayable.Create(_graph,clip);
            _play.SetApplyFootIK(false);
            output.SetSourcePlayable(_play);
            _graph.Play();
        }
        private void LateUpdate()
        {
            if(_loop && _graph.IsValid() && _current!=null && _current.length>.01f && _play.GetTime()>=_current.length)
                _play.SetTime(_play.GetTime()%_current.length);
            if(!_armOverride)return;
            float t=(Time.unscaledTime-_swingStart)/.4f;
            if(t>=1){_armOverride=false;return;}
            float swing=Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI);
            if(_rightArm!=null)_rightArm.localRotation=_armBase*Quaternion.Euler(-65*swing,0,-30*swing);
            if(_rightFore!=null)_rightFore.localRotation=_foreBase*Quaternion.Euler(-65*swing,0,0);
        }
        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
            foreach (var material in _ownedMaterials)
                if (material != null) UnityEngine.Object.Destroy(material);
            foreach (var mesh in _ownedMeshes)
                if (mesh != null) UnityEngine.Object.Destroy(mesh);
            _ownedMaterials.Clear();
            _ownedMeshes.Clear();
        }
    }
}
