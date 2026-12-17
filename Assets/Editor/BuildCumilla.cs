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

    public static void BuildAndroid()
    {
        CreateScene();
        PlayerSettings.companyName = "XENO Technology";
        PlayerSettings.bundleVersion = "0.4.0";
        PlayerSettings.Android.bundleVersionCode = 4;
        PlayerSettings.productName = "CUMILLA CITY";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.04f, 0.07f, 0.12f);
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.xeno.cumillacity");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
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
}
