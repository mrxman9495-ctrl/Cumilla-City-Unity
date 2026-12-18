using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CumillaCity.City;

public static class BuildCumilla
{
    public static void CreateScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var bootstrap = new GameObject("CumillaBootstrap");
        bootstrap.AddComponent<CumillaBootstrap>();
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/CumillaCity.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/CumillaCity.unity", true) };
        AssetDatabase.SaveAssets();
        Debug.Log("CUMILLA_SCENE_OK");
    }

    public static void FixShaders()
    {
        string[] names = { "Standard", "Unlit/Color", "Unlit/Texture",
            "Sprites/Default", "UI/Default", "Skybox/Procedural",
            "Particles/Standard Unlit", "Legacy Shaders/Diffuse" };
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        foreach (var a in assets)
        {
            var so = new SerializedObject(a);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop == null) continue;
            var shaders = new System.Collections.Generic.List<Shader>();
            foreach (var n in names) { var s = Shader.Find(n); if (s != null && !shaders.Contains(s)) shaders.Add(s); Debug.Log("SHADER_CHECK " + n + " = " + (s != null)); }
            prop.arraySize = shaders.Count;
            for (int i = 0; i < shaders.Count; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = shaders[i];
            so.ApplyModifiedProperties();
            Debug.Log("ALWAYS_INCLUDED_SHADERS " + shaders.Count);
        }
        AssetDatabase.SaveAssets();
    }

    public static void BuildAndroid()
    {
        FixShaders();
        // stripEngineCode left default
        CreateScene();
        PlayerSettings.companyName = "XENO Technology";
        PlayerSettings.bundleVersion = "0.12.0";
        PlayerSettings.Android.bundleVersionCode = 12;
        PlayerSettings.productName = "CUMILLA CITY";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.04f, 0.07f, 0.12f);
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.xeno.cumillacity");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
        Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/CumillaCity.unity" },
            locationPathName = "Builds/AndroidProject",
            target = BuildTarget.Android,
            options = BuildOptions.None
        });
        Debug.Log("CUMILLA_BUILD_RESULT " + report.summary.result + " size=" + report.summary.totalSize);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    public static void BuildWebGL()
    {
        FixShaders();
        CreateScene();
        PlayerSettings.companyName = "XENO Technology";
        PlayerSettings.bundleVersion = "0.12.0";
        PlayerSettings.productName = "CUMILLA CITY";
        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.04f, 0.07f, 0.12f);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL,
            new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
        PlayerSettings.WebGL.initialMemorySize = 256;
        PlayerSettings.WebGL.maximumMemorySize = 1024;
        PlayerSettings.stripEngineCode = true;
        Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/CumillaCity.unity" },
            locationPathName = "Builds/WebGL",
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        });
        Debug.Log("CUMILLA_WEBGL_RESULT " + report.summary.result + " size=" + report.summary.totalSize);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
