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

            // The /unity rewrite has no trailing slash. Resolve Build and
            // TemplateData relative to the player directory on both URLs.
            string index = Path.Combine(outputPath, "index.html");
            string html = File.ReadAllText(index);
            if (!html.Contains("<head>"))
                throw new BuildFailedException("Unexpected WebGL HTML template");
            string css = File.ReadAllText(Path.Combine(Application.dataPath, "Editor", "Player.css.txt"));
            html = html.Replace("</head>", "<style>" + css + "</style></head>")
                .Replace("en-us", "pl")
                .Replace("var script = document.createElement", "config.devicePixelRatio = 1; var script = document.createElement");
            File.WriteAllText(index, html.Replace("<head>", "<head><base href=\"/unity/\">"));

            Debug.Log($"LOBO WebGL ready: {outputPath} ({report.summary.totalSize / 1024 / 1024} MB)");
        }
    }
}
