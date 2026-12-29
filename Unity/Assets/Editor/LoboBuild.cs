using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Lobo.UnityEditor
{
    // Keep the 1K menu paintings at native size. Crunch affects transfer/storage
    // only, and is restricted to opaque WebGL backgrounds, never readable atlases.
    internal sealed class LoboBackgroundImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if(assetPath=="Assets/Resources/AdventureMaterials/Evidence.png"){
                var sheet=(TextureImporter)assetImporter;
                sheet.textureType=TextureImporterType.Default;
                sheet.sRGBTexture=true;sheet.alphaSource=TextureImporterAlphaSource.None;
                sheet.isReadable=false;sheet.mipmapEnabled=true;sheet.anisoLevel=8;
                sheet.filterMode=FilterMode.Trilinear;sheet.wrapMode=TextureWrapMode.Clamp;
                sheet.maxTextureSize=2048;sheet.textureCompression=TextureImporterCompression.CompressedHQ;
                return;
            }
            if(assetPath=="Assets/Resources/AdventureMaterials/MichalGarage-atlas.png"){
                var sheet=(TextureImporter)assetImporter;sheet.sRGBTexture=true;sheet.alphaSource=TextureImporterAlphaSource.None;
                sheet.mipmapEnabled=true;sheet.maxTextureSize=256;sheet.wrapMode=TextureWrapMode.Clamp;sheet.filterMode=FilterMode.Trilinear;
                var garageWeb=sheet.GetPlatformTextureSettings("WebGL");garageWeb.name="WebGL";garageWeb.overridden=true;garageWeb.maxTextureSize=256;garageWeb.format=TextureImporterFormat.DXT1Crunched;garageWeb.crunchedCompression=true;garageWeb.compressionQuality=90;sheet.SetPlatformTextureSettings(garageWeb);return;
            }
            if(assetPath=="Assets/Resources/AdventureMaterials/KryptaConcrete.jpg"||assetPath=="Assets/Resources/AdventureMaterials/KryptaFloor.jpg"){
                var sheet=(TextureImporter)assetImporter;
                sheet.textureType=TextureImporterType.Default;sheet.sRGBTexture=true;sheet.alphaSource=TextureImporterAlphaSource.None;
                sheet.isReadable=false;sheet.mipmapEnabled=true;sheet.anisoLevel=8;sheet.filterMode=FilterMode.Trilinear;
                sheet.wrapMode=TextureWrapMode.Repeat;sheet.maxTextureSize=1024;sheet.textureCompression=TextureImporterCompression.CompressedHQ;
                // Keep both opaque concrete textures at native 1024², with web-only
                // Crunch compression so the 30 MiB player data limit remains intact.
                var webSurface=sheet.GetPlatformTextureSettings("WebGL");
                webSurface.name="WebGL";webSurface.overridden=true;webSurface.maxTextureSize=1024;
                webSurface.format=TextureImporterFormat.DXT1Crunched;
                webSurface.crunchedCompression=true;webSurface.compressionQuality=90;
                sheet.SetPlatformTextureSettings(webSurface);
                return;
            }
            if(!assetPath.StartsWith("Assets/Resources/Art/theme_",System.StringComparison.Ordinal)
                || !assetPath.EndsWith(".jpg",System.StringComparison.Ordinal))return;
            var importer=(TextureImporter)assetImporter;
            var web=importer.GetPlatformTextureSettings("WebGL");
            web.name="WebGL";
            web.overridden=true;
            web.format=TextureImporterFormat.DXT1Crunched;
            web.crunchedCompression=true;
            web.compressionQuality=80;
            importer.SetPlatformTextureSettings(web);
        }
    }

    public static class LoboBuild
    {
        private static void ValidateOfficeAssets()
        {
            const string root = "Assets/Resources/Art/Office/";
            int vertices = 0;
            foreach (string model in new[] { "chair", "cabinet", "television" })
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(root + model + ".fbx");
                if (prefab == null) throw new BuildFailedException("Missing imported office FBX: " + model);
                var meshes = prefab.GetComponentsInChildren<MeshFilter>(true);
                if (meshes.Length == 0) throw new BuildFailedException("Office FBX contains no renderable mesh: " + model);
                foreach (var filter in meshes)
                    if (filter.sharedMesh != null) vertices += filter.sharedMesh.vertexCount;
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(root + model + "_diffuse.jpg") == null)
                    throw new BuildFailedException("Missing office diffuse texture: " + model);
            }
            if(vertices < 1 || vertices > 60000) throw new BuildFailedException("Office model vertex budget exceeded or empty");
            foreach(string texture in new[]{"leather","plaster"})
                if(AssetDatabase.LoadAssetAtPath<Texture2D>(root+texture+".jpg")==null)
                    throw new BuildFailedException("Missing office material texture: "+texture);
            Debug.Log("LOBO Office assets imported; combined mesh vertices: " + vertices);
        }

        private static void ValidateFieldAssets()
        {
            const string root="Assets/Resources/Art/Field/";
            int vertices=0;
            foreach(string model in new[]{"field_camera","field_lamp","portable_cassette_player","medical_box","vintage_flashlight","alarm_clock_01"})
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(root+model+".fbx");
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(root+model+"_diffuse.jpg");
                if(prefab==null || texture==null || texture.width>1024 || texture.height>1024)
                    throw new BuildFailedException("Missing or oversized field asset: "+model);
                var meshes=prefab.GetComponentsInChildren<MeshFilter>(true);
                if(meshes.Length==0) throw new BuildFailedException("Missing field renderable mesh: "+model);
                foreach(var f in meshes) if(f.sharedMesh!=null)vertices+=f.sharedMesh.vertexCount;
            }
            if(vertices<1 || vertices>75000)throw new BuildFailedException("Field mesh vertex budget exceeded or empty");
            Debug.Log("LOBO Field CC0 assets imported; combined mesh vertices: "+vertices);
        }

        [MenuItem("LOBO/Build/WebGL")]
        public static void BuildWebGl()
        {
            string unityProject = Directory.GetParent(Application.dataPath).FullName;
            string repositoryRoot = Directory.GetParent(unityProject).FullName;
            string outputPath = Path.Combine(repositoryRoot, "public", "unity");

            Directory.CreateDirectory(outputPath);

            // Keep the historic portrait prologue separate from the menu trailer.
            // Validate both exact runtime bindings before the expensive Unity build.
            string mediaRoot=Path.Combine(unityProject,"Media");
            string[] intros=Directory.GetFiles(mediaRoot,"adventure-intro-*.mp4");
            string[] trailers=Directory.GetFiles(mediaRoot,"adventure-trailer-*.mp4");
            if(intros.Length!=1 || trailers.Length!=1 || new FileInfo(intros[0]).Length<10000 || new FileInfo(trailers[0]).Length<10000)
                throw new BuildFailedException("Missing or duplicate adventure intro or trailer media");
            string introSource=intros[0],introName=Path.GetFileName(introSource);
            string trailerSource=trailers[0],trailerName=Path.GetFileName(trailerSource);
            string introRuntime=File.ReadAllText(Path.Combine(unityProject,"Assets","Scripts","Runtime","LoboAdventureIntro.cs"));
            if(!introRuntime.Contains("AdventureIntroFile=\""+introName+"\"") || !introRuntime.Contains("AdventureTrailerFile=\""+trailerName+"\""))
                throw new BuildFailedException("Adventure intro and trailer runtime filenames and media disagree");

            // The scene is created at runtime. Keep both Standard shader variants
            // in the WebGL build even when the editor scene has no mesh renderers.
            var standard = Shader.Find("Standard");
            if (standard == null) throw new BuildFailedException("Missing Standard shader");
            foreach (string name in new[] { "LoboSurface", "LoboGlow" })
            {
                string path = "Assets/Resources/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(standard);
                    if (name == "LoboGlow")
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", Color.white);
                    }
                    AssetDatabase.CreateAsset(mat, path);
                }
            }
            AssetDatabase.SaveAssets();
            var costume=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/AdventureCC0/CastDetails.glb");
            foreach(string part in new[]{"AsiaCowl","PiotrChain","KluskaEyes"})
                if(costume==null||!costume.GetComponentsInChildren<Transform>(true).Any(t=>t.name==part&&t.GetComponentInChildren<Renderer>(true)!=null))
                    throw new BuildFailedException("Missing costume geometry: "+part);
            var portraits=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/AdventureCC0/Portraits.glb");
            foreach(string role in new[]{"Michal","MichalGarage","Joanna","Piotr","Rafal","Bombel","Sasiad","Halina","Dozorca","Sprzedawczyni","Tesciowa"}){
                var face=portraits==null?null:portraits.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==role);
                var skin=face==null?null:face.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if(skin==null||skin.sharedMesh==null||skin.sharedMesh.blendShapeCount!=2)
                    throw new BuildFailedException("Missing blink/speech morphs for "+role);
                foreach(var renderer in face.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                    var mesh=renderer.sharedMesh;
                    if(mesh==null||mesh.blendShapeCount!=2)throw new BuildFailedException("Invalid facial mesh for "+role);
                    for(int i=0;i<mesh.blendShapeCount;i++){
                        int frames=mesh.GetBlendShapeFrameCount(i);
                        float full=frames>0?mesh.GetBlendShapeFrameWeight(i,frames-1):0;
                        if(float.IsNaN(full)||float.IsInfinity(full)||full<=0)
                            throw new BuildFailedException("Invalid facial morph frame weight for "+role);
                        Debug.Log("Portrait morph "+role+" / "+mesh.GetBlendShapeName(i)+" full="+full);
                    }
                }
            }
            var rafalInk=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/AdventureMaterials/Rafal-ink.png");
            if(rafalInk==null||rafalInk.width!=512||rafalInk.height!=256)
                throw new BuildFailedException("Missing or invalid Rafał tattoo material atlas");
            var rafal=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/AdventureCC0/Rafal.glb");
            if(rafal==null||!rafal.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r=>
                r.sharedMaterials.Any(m=>m!=null&&m.name.StartsWith("Rafal_Ink",System.StringComparison.OrdinalIgnoreCase))))
                throw new BuildFailedException("Rafał tattoo material slot not found");
            // Runtime uses the authored street dressing at its original metre scale;
            // abort a bad glTF import rather than silently ship primitive fallback props.
            var yard=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/AdventureCC0/IkaraYard.glb");
            foreach(string part in new[]{"YardClock","YardStand","GarageTrim","RollingLeaf","LockBox","ToolRack",
                                         "PigeonBody","PigeonHead","InspectorScarf","PigeonL","PigeonR",
                                         "GymTin1","GymTin2","GymTin3","GymBar"}){
                var node=yard==null?null:yard.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==part);
                var filter=node==null?null:node.GetComponentInChildren<MeshFilter>(true);
                var renderer=node==null?null:node.GetComponentInChildren<MeshRenderer>(true);
                bool indexed=part=="RollingLeaf"||part.StartsWith("Gym",System.StringComparison.Ordinal)||part.StartsWith("Pigeon",System.StringComparison.Ordinal);
                if(filter==null||filter.sharedMesh==null||filter.sharedMesh.vertexCount<20||renderer==null||
                    renderer.sharedMaterials.Length==0||renderer.sharedMaterials.Any(m=>m==null)||
                    !filter.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)||
                    (indexed&&(filter.sharedMesh.subMeshCount!=1||renderer.sharedMaterials.Length!=1)))
                    throw new BuildFailedException("Incomplete courtyard mesh, UVs or palette: "+part);
            }
            var streets=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/AdventureCC0/Streetscape.glb");
            foreach(string part in new[]{"StreetCar","StreetVan","StreetBike","StreetDumpster"})
            {
                var node=streets==null?null:streets.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==part);
                var mesh=node==null?null:node.GetComponentInChildren<MeshFilter>(true);
                var renderer=node==null?null:node.GetComponentInChildren<MeshRenderer>(true);
                if(mesh==null||mesh.sharedMesh==null||mesh.sharedMesh.vertexCount<20||renderer==null||
                    renderer.sharedMaterials.Length<3||renderer.sharedMaterials.Any(m=>m==null)||
                    !renderer.sharedMaterials.Any(m=>m.name.StartsWith("StreetPaint",System.StringComparison.OrdinalIgnoreCase)))
                    throw new BuildFailedException("Incomplete streetscape geometry or material: "+part);
            }
            var shopGlass=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/AdventureMaterials/ShopGlass.png");
            if(shopGlass==null||shopGlass.width!=256||shopGlass.height!=128||shopGlass.mipmapCount<2)
                throw new BuildFailedException("Missing or invalid retail display texture");
            var parkFurniture=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/AdventureCC0/ParkFurniture.glb");
            foreach(string part in new[]{"RetailFront","ParkSlide","ParkSpringRider","ParkFountain"}){
                var node=parkFurniture==null?null:parkFurniture.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==part);
                var mesh=node==null?null:node.GetComponentInChildren<MeshFilter>(true);
                var renderer=node==null?null:node.GetComponentInChildren<MeshRenderer>(true);
                if(mesh==null||mesh.sharedMesh==null||mesh.sharedMesh.vertexCount<20||renderer==null||
                    renderer.sharedMaterials.Length<3||renderer.sharedMaterials.Any(m=>m==null))
                    throw new BuildFailedException("Incomplete park furniture geometry or material: "+part);
                if(part=="RetailFront"&&!renderer.sharedMaterials.Any(m=>m.name.StartsWith("ShopGlass",System.StringComparison.OrdinalIgnoreCase)))
                    throw new BuildFailedException("Missing authored retail glass material");
                if(part=="ParkFountain"&&!renderer.sharedMaterials.Any(m=>m.name.StartsWith("ParkWater",System.StringComparison.OrdinalIgnoreCase)))
                    throw new BuildFailedException("Missing fountain water material");
            }
            var residents=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/AdventureCC0/ResidentDetails.glb");
            foreach(string name in new[]{"ResidentGlasses","ResidentHeadphones","ResidentBeanie","ResidentFlatCap","ResidentBasket"}){
                var node=residents==null?null:residents.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
                var mesh=node==null?null:node.GetComponentInChildren<MeshFilter>(true);
                var renderer=node==null?null:node.GetComponentInChildren<MeshRenderer>(true);
                if(mesh==null||mesh.sharedMesh==null||mesh.sharedMesh.vertexCount<20||renderer==null||
                    renderer.sharedMaterials.Length!=mesh.sharedMesh.subMeshCount||renderer.sharedMaterials.Any(m=>m==null))
                    throw new BuildFailedException("Incomplete resident accessory: "+name);
            }
            var krypta=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/AdventureCC0/KryptaProps.glb");
            foreach(string name in new[]{"KryptaHatch","KryptaIntercom","KryptaCabinet","KryptaRelay","KryptaRack","KryptaTable","KryptaPhone"}){
                var node=krypta==null?null:krypta.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
                var mesh=node==null?null:node.GetComponentInChildren<MeshFilter>(true);
                var renderer=node==null?null:node.GetComponentInChildren<MeshRenderer>(true);
                if(mesh==null||mesh.sharedMesh==null||mesh.sharedMesh.vertexCount<20||renderer==null||
                    renderer.sharedMaterials.Length!=mesh.sharedMesh.subMeshCount||renderer.sharedMaterials.Any(m=>m==null))
                    throw new BuildFailedException("Incomplete Krypta 13 model: "+name);
            }
            foreach(string name in new[]{"KryptaConcrete","KryptaFloor"}){
                var surface=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/AdventureMaterials/"+name+".jpg");
                if(surface==null||surface.width!=1024||surface.height!=1024||surface.mipmapCount<10)
                    throw new BuildFailedException("Incomplete Krypta 13 surface: "+name);
            }
            ValidateOfficeAssets();
            var evidence=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/AdventureCC0/Evidence.glb");
            var print=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/AdventureMaterials/Evidence.png");
            if(evidence==null||print==null||print.width!=2048||print.height!=1024||print.mipmapCount<10)
                throw new BuildFailedException("Missing Adventure evidence meshes or full resolution print sheet");
            var pieces=evidence.GetComponentsInChildren<MeshFilter>(true);
            foreach(string id in new[]{"ShoppingList","Notice1","Notice2","Notice3","Notice4","Notice5","Receipt","BreadBag",
                "Scarf","Coin","CoffeeSeal","Tape","Fuse","Ration1","Ration2","Ration3"}){
                if(!pieces.Any(f=>f.name==id&&f.sharedMesh!=null&&f.sharedMesh.subMeshCount==1&&
                    f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)))
                    throw new BuildFailedException("Invalid 3D evidence: "+id);
            }
            ValidateFieldAssets();
            foreach (string model in new[] {"Joanna","Kluska","Cien","Straznik","Pallet","Barrel","Pipes","Lamp","Halina","Sprzedawczyni","Dozorca","Kiosk","Blok","Tesciowa","ParkBench","TrashBin","Bombel","Sasiad","Michal","Piotr","Rafal","Gniady","Lama","Kapibara","Krolik"})
            {
                string path="Assets/Resources/AdventureCC0/"+model+".glb";
                if(new[]{"Joanna","Kluska","Halina","Sprzedawczyni","Dozorca","Tesciowa","Piotr"}.Contains(model) &&
                   AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/AdventureMaterials/"+model+"-albedo.jpg")==null)
                    throw new BuildFailedException("Missing Adventure albedo: "+model);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(prefab==null || prefab.GetComponentsInChildren<Renderer>(true).Length==0)
                    throw new BuildFailedException("Missing imported CC0 Adventure model: "+model);
                if(new[]{"Gniady","Lama","Kapibara","Krolik"}.Contains(model))
                {
                    // glTF import can leave a partially generated prefab even after
                    // logging an error. Verify every independently articulated part.
                    var parts=prefab.GetComponentsInChildren<Transform>(true);
                    foreach(var partName in new[]{"Body","Head","Tail","Leg0","Leg1","Leg2","Leg3"})
                    {
                        var part=parts.FirstOrDefault(x=>x.name==partName);
                        var filter=part!=null?part.GetComponentInChildren<MeshFilter>(true):null;
                        var renderer=part!=null?part.GetComponentInChildren<MeshRenderer>(true):null;
                        if(filter==null||filter.sharedMesh==null||filter.sharedMesh.vertexCount<3||
                           renderer==null||renderer.sharedMaterials.Length==0||renderer.sharedMaterials.Any(m=>m==null))
                            throw new BuildFailedException("Incomplete Ranch mesh import: "+model+"/"+partName);
                    }
                }
                if(model=="Joanna" || model=="Kluska" || model=="Cien" || model=="Straznik" || model=="Halina" || model=="Sprzedawczyni" || model=="Dozorca" || model=="Tesciowa" || model=="Rafal" || model=="Bombel" || model=="Sasiad" || model=="Michal" || model=="Piotr")
                {
                    if(prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length==0 ||
                       !AssetDatabase.LoadAllAssetsAtPath(path).Any(a=>a is AnimationClip))
                        throw new BuildFailedException("Missing rig or animation clips for Adventure: "+model);
                }
            }

            // Run the same instance-local transformation as the player on the
            // actual glTFast-imported rig before building, never on a fake mesh.
            var garageBase=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/AdventureCC0/Michal.glb");
            var garageAtlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/AdventureMaterials/MichalGarage-atlas.png");
            var garageProbe=Object.Instantiate(garageBase);
            Mesh garageMesh=null;Material garageMaterial=null;
            try{
                if(!Lobo.UnityRuntime.MichalGarageAppearance.TryApply(garageProbe,garageAtlas,out garageMesh,out garageMaterial,out var sleeves)||sleeves!=127)
                    throw new BuildFailedException("Michał garage appearance failed on original imported rig");
                Debug.Log("Michał shared rig: "+sleeves+" sleeve triangles; instance-local mesh, atlas 256²");
            }finally{
                Object.DestroyImmediate(garageProbe);
                if(garageMesh!=null)Object.DestroyImmediate(garageMesh);
                if(garageMaterial!=null)Object.DestroyImmediate(garageMaterial);
            }

            // Vercel and the isolated Cloudflare preview serve static player files.
            // Keep the build uncompressed until both hosts have matching .br/.gz MIME handling.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.productName = "LOBO — Tajne Akta";
            // Unity 6 allows an independent splash; LOBO retains its own HTML cover and cinematic intro.
            // Measure actual raw and Brotli sizes in CI before deployment, never relax the size cap.
            PlayerSettings.SplashScreen.show = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/LOBO.unity" },
                locationPathName = outputPath,
                target = BuildTarget.WebGL,
                // Public preview uses the server finale and no debugger.
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    $"LOBO WebGL build failed: {report.summary.result}; " +
                    $"errors={report.summary.totalErrors}; warnings={report.summary.totalWarnings}");
            }

            // The real film remains external to Unity .data.
            File.Copy(introSource,Path.Combine(outputPath,"Build",introName),true);
            File.Copy(trailerSource,Path.Combine(outputPath,"Build",trailerName),true);
            // Voice recordings are ordinary static release files, not part of Unity's initial .data.
            string voicePack=Path.Combine(unityProject,"Media","AdventureVoices");
            string voiceMap=Path.Combine(voicePack,"index.json");
            string voiceBootstrap="";
            if(Directory.Exists(voicePack)){
                if(!File.Exists(voiceMap))throw new BuildFailedException("Adventure voice index missing");
                foreach(var clip in Directory.GetFiles(voicePack,"adventure-voice-*.ogg")){
                    string name=Path.GetFileName(clip);
                    if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"^adventure-voice-[a-f0-9]{12}\.ogg$"))throw new BuildFailedException("Invalid voice clip name");
                    File.Copy(clip,Path.Combine(outputPath,"Build",name),true);
                }
                string map64=System.Convert.ToBase64String(File.ReadAllBytes(voiceMap));
                voiceBootstrap="window.loboAdventureVoiceCommit='__LOBO_VOICE_COMMIT__';window.loboAdventureRecordings=JSON.parse(new TextDecoder().decode(Uint8Array.from(atob('"+map64+"'),c=>c.charCodeAt(0))));\n";
                // Keep dialogue batches in at most three verified static JSON assets.
                // The release ZIP file-count and Unity data budgets remain unchanged.
                var packedClips=Directory.GetFiles(voicePack,"adventure-voice-pack-*.json");
                if(packedClips.Length>3)throw new BuildFailedException("Too many packed adventure voice batches");
                System.Array.Sort(packedClips,System.StringComparer.Ordinal);
                foreach(var pack in packedClips){
                    string name=Path.GetFileName(pack);
                    if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"^adventure-voice-pack-[a-f0-9]{12}\.json$"))throw new BuildFailedException("Invalid packed voice filename");
                    File.Copy(pack,Path.Combine(outputPath,"Build",name),true);
                    if(pack==packedClips[0])voiceBootstrap+="window.loboAdventurePackedFile='"+name+"';\n";
                }
                if(packedClips.Length>0)voiceBootstrap+="window.loboAdventurePackedFiles=["+
                    string.Join(",",packedClips.Select(path=>"\""+Path.GetFileName(path)+"\""))+"];\n";
            }


            // The loading artwork is served by HTML, never by the Unity player.
            // Keep its exact source outside Resources to avoid a second texture in unity.data.
            string coverSource = Path.Combine(Application.dataPath, "..", "ArtSource", "unity_loading_cover.jpg");
            if (!File.Exists(coverSource))throw new BuildFailedException("Missing original WebGL loading artwork");
            File.Copy(coverSource, Path.Combine(outputPath, "cover.jpg"), true);

            // The /unity rewrite has no trailing slash. Resolve Build and
            // TemplateData relative to the player directory on both URLs.
            long payload=0;
            foreach(string file in Directory.GetFiles(outputPath,"*.data",SearchOption.AllDirectories))payload+=new FileInfo(file).Length;
            if(payload==0 || payload>30L*1024*1024)throw new BuildFailedException("Unity data outside 1–30 MiB budget: "+payload);
            Debug.Log("LOBO data bytes: "+payload);
            string index = Path.Combine(outputPath, "index.html");
            string html = File.ReadAllText(index);
            if (!html.Contains("<head>"))
                throw new BuildFailedException("Unexpected WebGL HTML template");
            string css = File.ReadAllText(Path.Combine(Application.dataPath, "Editor", "Player.css.txt"));
            string resolutionJs = File.ReadAllText(Path.Combine(Application.dataPath, "Editor", "PlayerResolution.js.txt"));
            string inviteJs = File.ReadAllText(Path.Combine(Application.dataPath, "Editor", "PlayerInvite.js.txt"));
            string voiceJs = File.ReadAllText(Path.Combine(Application.dataPath, "Editor", "PlayerVoice.js.txt"));
            if (!html.Contains("var script = document.createElement"))
                throw new BuildFailedException("Unexpected Unity loader initialization");
            html = html.Replace("</head>", "<style>" + css + "</style></head>")
                .Replace("en-us", "pl")
                .Replace("var script = document.createElement",
                    resolutionJs + "\n" + inviteJs + "\n" + voiceBootstrap + voiceJs + "\nconfig.matchWebGLToCanvasSize = false; config.devicePixelRatio = window.loboRenderScale; var script = document.createElement");
            // Keep the failure visible and retryable; never clear player saves.
            string recoveryJs = File.ReadAllText(Path.Combine(Application.dataPath, "Editor", "PlayerRecovery.js.txt"));
            if (!html.Contains("}).then((unityInstance) => {") || !html.Contains("alert(message);"))
                throw new BuildFailedException("Unexpected Unity startup callbacks");
            html=html.Replace("var script = document.createElement", recoveryJs + "\nvar script = document.createElement")
                .Replace("}).then((unityInstance) => {", "}).then((unityInstance) => { document.documentElement.dataset.loboReady = 'true';")
                .Replace("alert(message);", "loboStartupError(message);");
            File.WriteAllText(index, html.Replace("<head>", "<head><base href=\"/unity/\">"));

            Debug.Log($"LOBO WebGL ready: {outputPath} ({report.summary.totalSize / 1024 / 1024} MB)");
        }
    }
}
