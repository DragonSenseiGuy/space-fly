using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Spacefly.EditorTools
{
    /// <summary>
    /// One-click and batch-mode Android build for the Spacefly scene.
    /// PICO XR, hands-only, and SDK settings are already stored in the project.
    /// </summary>
    public static class SpaceflyBuild
    {
        private const string ScenePath = "Assets/Scenes/Spacefly.unity";
        private const string OutputPath = "Builds/Android/Spacefly.apk";

        [MenuItem("Spacefly/Build Android APK")]
        public static void BuildAndroid()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath) ?? "Builds/Android");

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("[Spacefly] Android build failed: " + report.summary.result);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            Debug.Log("[Spacefly] Android APK built at " + OutputPath + " (" + report.summary.totalSize + " bytes)");
        }
    }
}
