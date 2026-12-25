using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Networking;

namespace Lobo.UnityEditor
{
    public static class LoboAdventureAssetSetup
    {
        private const string Root = "Assets/Resources/Adventure";
        private const string JoannaModel = Root + "/Joanna.glb";
        private const string JoannaPrefab = Root + "/Joanna.prefab";
        private const string KluskaPrefab = Root + "/Kluska.prefab";
        private const string KluskaController = Root + "/Kluska.controller";
        private const string JoannaUrl = "https://assets.stoicsoft.com/1designtool/3d/models/detective/223e611cdd/model.glb";

        private static UnityWebRequest _request;
        private static UnityWebRequestAsyncOperation _operation;
        private static bool _downloadComplete;

        [MenuItem("LOBO/Przygoda 3D/Pobierz Joannę i przygotuj Kluskę")]
        public static void PrepareCharacters()
        {
            EnsureFolders();
            if (File.Exists(JoannaModel))
            {
                ImportJoannaAndPrepareDog();
                return;
            }

            if (_request != null)
            {
                EditorUtility.DisplayDialog("LOBO", "Pobieranie modelu Joanny już trwa.", "OK");
                return;
            }

            _request = UnityWebRequest.Get(JoannaUrl);
            _operation = _request.SendWebRequest();
            _downloadComplete = false;
            EditorApplication.update += PollDownload;
            Debug.Log("[LOBO Adventure] Pobieram model Joanny z oficjalnego CDN 1DesignTool.");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(Root))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources/Adventure"))
                    AssetDatabase.CreateFolder("Assets/Resources", "Adventure");
            }
        }

        private static void PollDownload()
        {
            if (_operation == null || !_operation.isDone || _downloadComplete) return;
            _downloadComplete = true;
            EditorApplication.update -= PollDownload;

            try
            {
                if (_request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError("[LOBO Adventure] Nie udało się pobrać Joanny: " + _request.error);
                    return;
                }

                byte[] bytes = _request.downloadHandler.data;
                if (bytes == null || bytes.Length < 10000)
                {
                    Debug.LogError("[LOBO Adventure] Pobrany plik GLB jest pusty lub niekompletny.");
                    return;
                }

                File.WriteAllBytes(JoannaModel, bytes);
                AssetDatabase.ImportAsset(JoannaModel, ImportAssetOptions.ForceUpdate);
                EditorApplication.delayCall += ImportJoannaAndPrepareDog;
            }
            finally
            {
                _request.Dispose();
                _request = null;
                _operation = null;
                _downloadComplete = false;
            }
        }

        private static void ImportJoannaAndPrepareDog()
        {
            EnsureFolders();
            AssetDatabase.Refresh();

            GameObject joanna = AssetDatabase.LoadAssetAtPath<GameObject>(JoannaModel);
            if (joanna == null)
                joanna = AssetDatabase.LoadAllAssetsAtPath(JoannaModel).OfType<GameObject>().FirstOrDefault();

            if (joanna == null)
            {
                Debug.LogError("[LOBO Adventure] glTFast nie utworzył obiektu Joanny. Sprawdź błędy importera GLB w Console.");
                return;
            }

            GameObject joannaInstance = PrefabUtility.InstantiatePrefab(joanna) as GameObject;
            if (joannaInstance == null) joannaInstance = UnityEngine.Object.Instantiate(joanna);
            joannaInstance.name = "Joanna / detektywka";
            Bounds joannaBounds = CombinedBounds(joannaInstance);
            if (joannaBounds.size.y < .01f)
            {
                UnityEngine.Object.DestroyImmediate(joannaInstance);
                Debug.LogError("[LOBO Adventure] Model Joanny nie ma poprawnych wymiarów.");
                return;
            }
            joannaInstance.transform.localScale *= 1.68f / joannaBounds.size.y;
            joannaBounds = CombinedBounds(joannaInstance);
            joannaInstance.transform.position += new Vector3(
                -joannaBounds.center.x, -joannaBounds.min.y, -joannaBounds.center.z);
            PrefabUtility.SaveAsPrefabAsset(joannaInstance, JoannaPrefab);
            UnityEngine.Object.DestroyImmediate(joannaInstance);
            bool dogReady = PrepareKluskaPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (dogReady)
                EditorUtility.DisplayDialog("LOBO — modele przygotowane",
                    "Joanna i Kluska są gotowe do użycia w rozdziale 3D. Otwórz grę i wybierz „Przygoda 3D”.",
                    "Dobrze");
            else
                EditorUtility.DisplayDialog("Joanna gotowa — brakuje Kluski",
                    "Model Joanny został pobrany. Zaimportuj darmowy pakiet „3D Stylized Animated Dogs Kit” z Unity Asset Store, a następnie ponownie uruchom to polecenie.",
                    "Dobrze");
        }

        private static bool PrepareKluskaPrefab()
        {
            string modelPath = FindCurDogModel();
            if (string.IsNullOrEmpty(modelPath))
            {
                Debug.LogWarning("[LOBO Adventure] Nie znaleziono modelu „Cur”. Zaimportuj 3D Stylized Animated Dogs Kit z Unity Asset Store.");
                return false;
            }

            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (source == null)
            {
                Debug.LogWarning("[LOBO Adventure] Znaleziono plik psa, ale nie można go załadować jako modelu: " + modelPath);
                return false;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(source) as GameObject;
            if (instance == null) instance = UnityEngine.Object.Instantiate(source);
            instance.name = "Kluska";
            instance.transform.position = Vector3.zero;
            instance.transform.rotation = Quaternion.identity;

            Bounds bounds = CombinedBounds(instance);
            if (bounds.size.y > .001f)
                instance.transform.localScale *= .48f / bounds.size.y;
            bounds = CombinedBounds(instance);
            instance.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);

            Animator animator = instance.GetComponentInChildren<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar != null) animator.avatar = avatar;
            animator.applyRootMotion = false;

            var clips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
                .Where(c => c != null && c.length > .1f && !c.name.StartsWith("__", StringComparison.Ordinal))
                .ToArray();

            if (clips.Length == 0)
            {
                string folder = Path.GetDirectoryName(modelPath).Replace("\\", "/");
                string[] clipGuids = AssetDatabase.FindAssets("t:AnimationClip", new[] { folder });
                clips = clipGuids.Select(g => AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g)))
                    .Where(c => c != null && c.length > .1f).ToArray();
            }

            AnimatorController controller = BuildDogController(clips);
            if (controller != null) animator.runtimeAnimatorController = controller;

            PrefabUtility.SaveAsPrefabAsset(instance, KluskaPrefab);
            UnityEngine.Object.DestroyImmediate(instance);
            Debug.Log("[LOBO Adventure] Przygotowano Kluskę z modelu: " + modelPath);
            return true;
        }

        private static string FindCurDogModel()
        {
            string[] guids = AssetDatabase.FindAssets("t:Model");
            var candidates = guids.Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                .Select(p => new { Path = p, Name = Path.GetFileNameWithoutExtension(p).ToLowerInvariant() })
                .Where(x => x.Name == "cur" || x.Name == "curdog" ||
                    (x.Name.Contains("cur") && x.Path.ToLowerInvariant().Contains("dog")))
                .OrderBy(x => x.Name == "cur" ? 0 : 1)
                .ToArray();
            return candidates.Length > 0 ? candidates[0].Path : null;
        }

        private static Bounds CombinedBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.one);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static AnimatorController BuildDogController(AnimationClip[] clips)
        {
            if (clips == null) clips = Array.Empty<AnimationClip>();


            AnimationClip FindClip(params string[] keywords)
            {
                foreach (string key in keywords)
                {
                    var match = clips.FirstOrDefault(c => c.name.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (match != null) return match;
                }
                return null;
            }

            AnimationClip idle = FindClip("idle", "breathing") ?? (clips.Length > 0 ? clips[0] : null);
            AnimationClip walk = FindClip("walk", "walking", "move") ?? idle;
            AnimationClip run = FindClip("run", "running", "trot") ?? walk;
            AnimationClip sniff = FindClip("sniff", "sniffing", "smell", "eat");
            if (File.Exists(KluskaController)) AssetDatabase.DeleteAsset(KluskaController);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(KluskaController);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            if (sniff != null) controller.AddParameter("Sniff", AnimatorControllerParameterType.Trigger);
            var machine = controller.layers[0].stateMachine;
            var idleState = machine.AddState("Idle");
            idleState.motion = idle;
            machine.defaultState = idleState;

            if (walk != null && walk != idle)
            {
                var walkState = machine.AddState("Walk");
                walkState.motion = walk;
                var toWalk = idleState.AddTransition(walkState);
                toWalk.hasExitTime = false;
                toWalk.duration = .16f;
                toWalk.AddCondition(AnimatorConditionMode.Greater, .12f, "Speed");
                var toIdle = walkState.AddTransition(idleState);
                toIdle.hasExitTime = false;
                toIdle.duration = .18f;
                toIdle.AddCondition(AnimatorConditionMode.Less, .12f, "Speed");

                if (run != walk)
                {
                    var runState = machine.AddState("Run");
                    runState.motion = run;
                    var toRun = walkState.AddTransition(runState);
                    toRun.hasExitTime = false;
                    toRun.duration = .12f;
                    toRun.AddCondition(AnimatorConditionMode.Greater, 2.45f, "Speed");
                    var fromRun = runState.AddTransition(walkState);
                    fromRun.hasExitTime = false;
                    fromRun.duration = .16f;
                    fromRun.AddCondition(AnimatorConditionMode.Less, 2.45f, "Speed");
                }
            }

            if (sniff != null)
            {
                var sniffState = machine.AddState("Sniff");
                sniffState.motion = sniff;
                var enterSniff = machine.AddAnyStateTransition(sniffState);
                enterSniff.hasExitTime = false;
                enterSniff.duration = .12f;
                enterSniff.AddCondition(AnimatorConditionMode.If, 0, "Sniff");
                var exitSniff = sniffState.AddTransition(idleState);
                exitSniff.hasExitTime = true;
                exitSniff.exitTime = .92f;
                exitSniff.duration = .16f;
            }

            return controller;
        }
    }
}