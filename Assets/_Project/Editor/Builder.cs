using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Slidventure.EditorTools
{
    public static class Builder
    {
        [MenuItem("Slidventure/Build Android APK (test)")]
        public static void Android() => Build(BuildTarget.Android, "Builds/Slidventure-test.apk", BuildOptions.Development);

        [MenuItem("Slidventure/Build Windows (test)")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Slidventure.exe", BuildOptions.Development);

        static void Build(BuildTarget target, string path, BuildOptions options)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath }, locationPathName = path, target = target, options = options
            });
            Debug.Log($"[Build] {target} {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / 1048576} MB");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
