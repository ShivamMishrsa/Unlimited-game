using System.IO;
using Slidventure.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Slidventure.EditorTools
{
    /// <summary>Creates every project setting, render asset and scene from code, so the project can be rebuilt from scratch.</summary>
    public static class ProjectSetup
    {
        // The one place that holds the working title. Change it here, then run Slidventure > Set Up Project.
        const string GameName = "Slidventure";
        // Placeholder. It becomes permanent at the first store upload, so settle it with the final name.
        const string AppId = "com.slidventure.game";

        const string Settings = "Assets/_Project/Settings";
        public const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        const string MaterialPath = "Assets/_Project/Resources/LowPoly.mat";
        const string SnowPath = "Assets/_Project/Resources/Snowflake.mat";

        [MenuItem("Slidventure/Set Up Project")]
        public static void Run()
        {
            SetUpPlayer();
            SetUpIcons();
            SetUpRendering();
            SetUpMaterials();
            SetUpScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] done");
        }

        static void SetUpPlayer()
        {
            PlayerSettings.companyName = "Slidventure";
            PlayerSettings.productName = GameName;
            PlayerSettings.bundleVersion = "0.13.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 450;
            PlayerSettings.defaultScreenHeight = 975;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            // 1 = the Input System package only.
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            so.FindProperty("activeInputHandler").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        const string Icons = "Assets/_Project/Icon/";

        static Texture2D Icon(string name)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Icons + name);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Icons + name);
        }

        /// <summary>One picture for everything; Android also gets a wider one, because every phone cuts its own shape out of it.</summary>
        static void SetUpIcons()
        {
            Texture2D icon = Icon("icon.png"), back = Icon("icon-back.png"), front = Icon("icon-front.png");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (var i in icons)
                    if (i.minLayerCount >= 2) i.SetTextures(back, front); else i.SetTextures(icon);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
        }

        static void SetUpRendering()
        {
            Directory.CreateDirectory(Settings);
            var rendererPath = Settings + "/Renderer.asset";
            var pipelinePath = Settings + "/Pipeline.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
                ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
            }
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            pipeline.shadowDistance = 95f;
            pipeline.shadowCascadeCount = 2;
            pipeline.msaaSampleCount = 4;
            pipeline.supportsHDR = false;
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.useSRPBatcher = true;
            var so = new SerializedObject(pipeline);
            Set(so, "m_MainLightShadowmapResolution", 2048);
            Set(so, "m_SoftShadowsSupported", true);
            Set(so, "m_AdditionalLightsRenderingMode", 0);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
                QualitySettings.vSyncCount = 0;
            }
        }

        static void Set(SerializedObject so, string name, object value)
        {
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning("[Setup] missing property " + name); return; }
            if (value is bool b) p.boolValue = b; else p.intValue = (int)value;
        }

        static void SetUpMaterials()
        {
            MakeMaterial(MaterialPath, "Slidventure/LowPoly");
            MakeMaterial("Assets/_Project/Resources/Leaf.mat", "Slidventure/Leaf");
            MakeMaterial(SnowPath, "Slidventure/Snowflake");
            MakeMaterial("Assets/_Project/Resources/Puff.mat", "Slidventure/Puff");
            MakeMaterial("Assets/_Project/Resources/Contact.mat", "Slidventure/Contact");
            MakeMaterial("Assets/_Project/Resources/Glow.mat", "Slidventure/Glow");
            MakeMaterial("Assets/_Project/Resources/Sky.mat", "Slidventure/Sky");
        }

        static void MakeMaterial(string path, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new System.Exception("Shader missing: " + shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(new Material(shader), path);
            else m.shader = shader;
        }

        static void SetUpScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Game").AddComponent<GameBootstrap>();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
