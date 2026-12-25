using UnityEditor;
using UnityEngine;

namespace Lobo.UnityEditor
{
    public sealed class LoboPrefabSwapper : EditorWindow
    {
        private GameObject model;
        private float height = .22f;

        [MenuItem("Tools/LOBO/PrefabSwapper")]
        static void ShowTool() => GetWindow<LoboPrefabSwapper>("LOBO • Model");

        void OnGUI()
        {
            var root = Selection.activeTransform;
            EditorGUILayout.HelpBox("Zaznacz punkt interakcji w scenie. Narzędzie zastąpi tylko dziecko Visual i dopasuje BoxCollider.", MessageType.Info);
            model = (GameObject)EditorGUILayout.ObjectField("Prefab", model, typeof(GameObject), false);
            height = EditorGUILayout.Slider("Wysokość (m)", height, .01f, 4f);
            using (new EditorGUI.DisabledScope(!root || !root.gameObject.scene.IsValid() ||
                root.lossyScale != Vector3.one || !model || !PrefabUtility.IsPartOfPrefabAsset(model)))
                if (GUILayout.Button("Dopasuj do podstawy")) Replace(root);
        }

        void Replace(Transform root)
        {
            var old = root.Find("Visual");
            var item = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
            var t = item.transform;
            t.localPosition = Vector3.zero;
            var bounds = new Bounds();
            bool found = false;
            foreach (var renderer in item.GetComponentsInChildren<Renderer>())
            {
                var b = renderer.localBounds;
                var matrix = root.worldToLocalMatrix * renderer.localToWorldMatrix;
                for (int i=0; i<8; ++i)
                {
                    var p = matrix.MultiplyPoint3x4(new Vector3((i&1)==0?b.min.x:b.max.x,
                        (i&2)==0?b.min.y:b.max.y, (i&4)==0?b.min.z:b.max.z));
                    if (!found) bounds = new Bounds(p, Vector3.zero);
                    else bounds.Encapsulate(p);
                    found = true;
                }
            }
            if (bounds.size.y < .0001f)
            {
                DestroyImmediate(item);
                Debug.LogWarning("Brak widocznej geometrii.");
                return;
            }
            float scale = height / bounds.size.y;
            t.localScale *= scale;
            t.localPosition = -scale * new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            item.name = "Visual";
            foreach (var col in item.GetComponentsInChildren<Collider>(true)) {
                col.enabled=false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(col);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            Undo.RegisterCreatedObjectUndo(item, "Model LOBO");
            if (old) Undo.DestroyObjectImmediate(old.gameObject);
            var box = root.GetComponent<BoxCollider>() ?? Undo.AddComponent<BoxCollider>(root.gameObject);
            Undo.RecordObject(box, "Dopasuj obszar interakcji");
            box.center = Vector3.up * (height / 2);
            box.size = scale * bounds.size;
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
        }
    }
}
