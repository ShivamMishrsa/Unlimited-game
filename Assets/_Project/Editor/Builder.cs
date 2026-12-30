using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Slidventure.EditorTools
{
    public static class Builder
    {
        // The pretend shop of Unity without its own window, which needs the old input system; the game asks instead.
        const string TestShop = "IAP_FAKE_STORE_DEFAULT";

        [MenuItem("Slidventure/Build Android APK")]
        public static void Android() => Build(BuildTarget.Android, "Builds/Slidventure.apk", TestShop);

        /// <summary>The same as the phone version, plus the self-playing test mode.</summary>
        [MenuItem("Slidventure/Build Windows")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Slidventure.exe", TestShop, "SLIDVENTURE_DEMO");

        static void Build(BuildTarget target, string path, params string[] defines)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath }, locationPathName = path, target = target, extraScriptingDefines = defines
            });
            Debug.Log($"[Build] {target} {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / 1048576} MB");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
