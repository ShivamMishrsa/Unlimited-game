using System.IO;
using Slidventure.Game;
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

        // ---- The version for Google Play ----

        /// <summary>Everything that is secret or belongs to an account. It lives outside the repo.</summary>
        [System.Serializable]
        sealed class Private
        {
            public string keystore = "", keyAlias = "", password = "", admobAppId = "", rewardUnit = "", fullUnit = "", policyAddress = "";
            public int versionCode = 1;
            public bool liveAds;
        }

        static string PrivateFile => Path.Combine(System.Environment.GetEnvironmentVariable("SLIDVENTURE_PRIVATE") ?? "C:/dev/slidventure-private", "release.json");
        const string LiveFile = "Assets/_Project/Resources/live-settings.json", AdsFile = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        const string TestAppId = "ca-app-pub-3940256099942544~3347511713";

        /// <summary>A signed file with the real shop. Ads stay test ads until "liveAds" is true in the private file.</summary>
        [MenuItem("Slidventure/Build for Google Play")]
        public static void Release()
        {
            if (!File.Exists(PrivateFile)) { Stop("There is no " + PrivateFile + ". Run Tools/make_signing_key.ps1 first."); return; }
            var p = JsonUtility.FromJson<Private>(File.ReadAllText(PrivateFile));
            if (!File.Exists(p.keystore)) { Stop("The signing key is missing: " + p.keystore); return; }
            bool ids = p.admobAppId.Contains("~") && p.rewardUnit.Contains("/") && p.fullUnit.Contains("/");
            if (p.liveAds && !ids) { Stop("liveAds is on, but the AdMob IDs are missing."); return; }
            if (p.liveAds && p.policyAddress == "") { Stop("liveAds is on, but there is no policyAddress."); return; }

            string ads = File.ReadAllText(AdsFile);
            int code = PlayerSettings.Android.bundleVersionCode;
            bool built = false;
            try
            {
                var live = new LiveSettings { realShop = true, realAds = p.liveAds, rewardUnit = p.rewardUnit, fullUnit = p.fullUnit, policyAddress = p.policyAddress };
                File.WriteAllText(LiveFile, JsonUtility.ToJson(live));
                if (p.admobAppId.Contains("~")) File.WriteAllText(AdsFile, ads.Replace(TestAppId, p.admobAppId));
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = p.keystore;
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = p.password;
                PlayerSettings.Android.keyaliasName = p.keyAlias;
                PlayerSettings.Android.bundleVersionCode = p.versionCode;
                EditorUserBuildSettings.buildAppBundle = true;
                built = TryBuild(BuildTarget.Android, $"Builds/Slidventure-{PlayerSettings.bundleVersion}-{p.versionCode}.aab");
                Debug.Log($"[Build] version code {p.versionCode}, real shop, {(p.liveAds ? "LIVE ads" : "test ads")}");
            }
            finally
            {
                // Nothing private may stay in the project.
                AssetDatabase.DeleteAsset(LiveFile);
                File.WriteAllText(AdsFile, ads);
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.Android.bundleVersionCode = code;
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
                AssetDatabase.Refresh();
                AssetDatabase.SaveAssets();
            }
            if (built)
            {
                // Google takes every number only once.
                p.versionCode++;
                File.WriteAllText(PrivateFile, JsonUtility.ToJson(p, true));
            }
            else if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        static void Stop(string why)
        {
            Debug.LogError("[Build] " + why);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        /// <summary>For Xcode on a Mac. Needs "iOS Build Support" in Unity Hub; not tried yet.</summary>
        [MenuItem("Slidventure/Export iPhone project")]
        public static void IPhone() => Build(BuildTarget.iOS, "Builds/iPhone", TestShop);

        static void Build(BuildTarget target, string path, params string[] defines)
        {
            if (!TryBuild(target, path, defines) && Application.isBatchMode) EditorApplication.Exit(1);
        }

        static bool TryBuild(BuildTarget target, string path, params string[] defines)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath }, locationPathName = path, target = target, extraScriptingDefines = defines
            });
            Debug.Log($"[Build] {target} {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / 1048576} MB");
            return report.summary.result == BuildResult.Succeeded;
        }
    }
}
