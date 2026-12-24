using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Lobo.UnityEditor
{
    public static class LoboBuild
    {
        [MenuItem("LOBO/Build/WebGL")]
        public static void BuildWebGl()
        {
            string unityProject = Directory.GetParent(Application.dataPath).FullName;
            string repositoryRoot = Directory.GetParent(unityProject).FullName;
            string outputPath = Path.Combine(repositoryRoot, "public", "unity");

            Directory.CreateDirectory(outputPath);

            // Vercel serves the Unity player as static files. Development builds
            // are uncompressed; keep release builds on the same safe MIME path
            // until the host is configured for pre-compressed .br/.gz assets.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.productName = "LOBO — Tajne Akta";

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/LOBO.unity" },
                locationPathName = outputPath,
                target = BuildTarget.WebGL,
                // Development-only until the verdict is verified against the
                // server-sealed solution. Never ship this sample build.
                options = BuildOptions.Development | BuildOptions.AllowDebugging
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    $"LOBO WebGL build failed: {report.summary.result}; " +
                    $"errors={report.summary.totalErrors}; warnings={report.summary.totalWarnings}");
            }

            Debug.Log($"LOBO WebGL ready: {outputPath} ({report.summary.totalSize / 1024 / 1024} MB)");
        }
    }
}
