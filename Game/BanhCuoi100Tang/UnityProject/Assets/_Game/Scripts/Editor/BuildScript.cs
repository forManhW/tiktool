using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BanhCuoi100Tang.EditorTools
{
    /// <summary>
    /// Build ra Game/BanhCuoi100Tang/Build/BanhCuoi100Tang.exe (đúng đường dẫn manifest.json trỏ tới).
    /// Menu: Banh Cuoi 100 Tang → Build Windows (.exe).
    /// Batchmode: -executeMethod BanhCuoi100Tang.EditorTools.BuildScript.BuildWindows
    /// </summary>
    public static class BuildScript
    {
        const string FallbackScene = "Assets/_Game/Scenes/Main.unity";

        [MenuItem("Banh Cuoi 100 Tang/Build Windows (.exe)")]
        public static void BuildWindows()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Build"));
            Directory.CreateDirectory(outDir);

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0 && File.Exists(Path.GetFullPath(FallbackScene)))
            {
                scenes = new[] { FallbackScene };
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(outDir, "BanhCuoi100Tang.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[Build] {s.result}: {options.locationPathName} ({s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0}s, {s.totalErrors} lỗi)");

            if (Application.isBatchMode && s.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
