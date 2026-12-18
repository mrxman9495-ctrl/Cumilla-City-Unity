using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CumillaCity.City;

public static class RenderPreview
{
    private static void CallPrivate(object target, string method)
    {
        var m = target.GetType().GetMethod(method,
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (m == null) { Debug.LogWarning("PREVIEW no method " + method + " on " + target.GetType()); return; }
        m.Invoke(target, null);
        Debug.Log("PREVIEW called " + target.GetType().Name + "." + method);
    }

    private static void Shoot(Camera cam, string path, Vector3 pos, Vector3 look, float fov)
    {
        cam.transform.position = pos;
        cam.transform.LookAt(look);
        cam.fieldOfView = fov;
        cam.aspect = 1280f / 720f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 300f;

        // Progress shots show the world only. The in-game HUD is
        // ScreenSpaceOverlay; forcing it into ScreenSpaceCamera at
        // planeDistance 1 rendered its panels as huge black/green
        // rectangles covering the scene, so exclude it cleanly here.
        foreach (var canvas in UnityEngine.Object.FindObjectsOfType<Canvas>())
            canvas.gameObject.SetActive(false);

        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        rt.Create();
        cam.targetTexture = rt;
        cam.Render();
        // Second render so canvas/TMP layout settles into the target.
        Canvas.ForceUpdateCanvases();
        cam.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = null;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log("PREVIEW wrote " + path);
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
    }

    private static void ShootHud(Camera cam, string path, Vector3 pos, Vector3 look, float fov)
    {
        cam.transform.position = pos;
        cam.transform.LookAt(look);
        cam.fieldOfView = fov;
        cam.aspect = 1280f / 720f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 300f;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        rt.Create();
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        Canvas.ForceUpdateCanvases();
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = null;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log("PREVIEW wrote " + path);
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
    }

    public static void ShootAll()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/CumillaCity.unity", OpenSceneMode.Single);

        var bootstrap = UnityEngine.Object.FindObjectOfType<CumillaBootstrap>();
        if (bootstrap == null) { Debug.LogError("PREVIEW no CumillaBootstrap"); EditorApplication.Exit(2); return; }

        if (GameObject.Find("CumillaWorld") == null)
            CallPrivate(bootstrap, "Awake");
        else
            Debug.Log("PREVIEW world already built by Awake on load");

        var world = UnityEngine.Object.FindObjectOfType<CumillaWorldBuilder>();
        if (world != null && GameObject.Find("MainRoad") == null)
            CallPrivate(world, "Start");

        var realism = UnityEngine.Object.FindObjectOfType<RealismPass>();
        if (realism != null && GameObject.Find("RealismDetails") == null)
            CallPrivate(realism, "Start");

        var realism3 = UnityEngine.Object.FindObjectOfType<RealismPass3>();
        if (realism3 != null && GameObject.Find("Realism3Details") == null)
            CallPrivate(realism3, "BuildNow");

        var realism4 = UnityEngine.Object.FindObjectOfType<RealismPass4>();
        if (realism4 != null && GameObject.Find("Realism4Details") == null)
            CallPrivate(realism4, "BuildNow");

        var realism5 = UnityEngine.Object.FindObjectOfType<RealismPass5>();
        if (realism5 != null && GameObject.Find("Realism5Details") == null)
            CallPrivate(realism5, "BuildNow");

        var realism6 = UnityEngine.Object.FindObjectOfType<RealismPass6>();
        if (realism6 != null && GameObject.Find("Realism6Details") == null)
            CallPrivate(realism6, "BuildNow");

        var realism7 = UnityEngine.Object.FindObjectOfType<RealismPass7>();
        if (realism7 != null && GameObject.Find("Realism7Details") == null)
            CallPrivate(realism7, "BuildNow");

        var districts = UnityEngine.Object.FindObjectOfType<DistrictBuilder>();
        if (districts != null && GameObject.Find("DistrictRoads") == null)
            CallPrivate(districts, "Start");
        // Preview only: streaming is distance-based in game; force every
        // district + detail group on so the shots can show them.
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene.IsValid() && (go.name.StartsWith("District_") || go.name == "Detail"))
                go.SetActive(true);
        var osm = UnityEngine.Object.FindObjectOfType<OsmCityLayer>();
        if (osm != null && GameObject.Find("District_OsmRealCumilla") == null)
            CallPrivate(osm, "Start");
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene.IsValid() && (go.name.StartsWith("District_") || go.name == "Detail"))
                go.SetActive(true);
        var dm = UnityEngine.Object.FindObjectOfType<DistrictManager>();
        Debug.Log("PREVIEW districtObjects=" + (dm != null ? dm.TotalDistrictObjects : -1));

        Debug.Log("PREVIEW objects=" + UnityEngine.Object.FindObjectsOfType<GameObject>().Length
            + " hero=" + (GameObject.Find("Yasin_XENO_Hero") != null)
            + " road=" + (GameObject.Find("MainRoad") != null)
            + " gate=" + (GameObject.Find("CumillaGate") != null)
            + " canvas=" + (UnityEngine.Object.FindObjectOfType<Canvas>() != null));

        var r6 = UnityEngine.Object.FindObjectOfType<RealismPass6>();
        if (r6 != null) CallPrivate(r6, "CleanupCartoon");
        var dmgr = UnityEngine.Object.FindObjectOfType<DistrictManager>();
        if (dmgr != null) CallPrivate(dmgr, "CleanSkylineBackdrop");
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("PreviewCamera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
        cam.clearFlags = CameraClearFlags.Skybox;
        QualitySettings.shadowDistance = 160f;

        string dir = "/tmp/cumilla-candidates";
        // 1: hero left-foreground, road + shops + gate down the street
        Shoot(cam, dir + "/shot1-hero-road.png",
            new Vector3(-4.5f, 3.0f, -10.5f), new Vector3(-6.5f, 1.9f, 25f), 55f);
        // 2: parent-suggested centre-road framing
        Shoot(cam, dir + "/shot2-centre-road.png",
            new Vector3(0f, 3.2f, -14f), new Vector3(0f, 2f, 20f), 55f);
        // 3: bootstrap default camera (hero close)
        Shoot(cam, dir + "/shot3-hero-close.png",
            new Vector3(-6.7f, 3.45f, -7.5f), new Vector3(-9.2f, 1.85f, 0f), 55f);
        // 4: from footpath, hero 3/4 front with street behind
        Shoot(cam, dir + "/shot4-footpath.png",
            new Vector3(-13.5f, 2.6f, -7f), new Vector3(-3f, 2.0f, 30f), 55f);

        // Final realism-5 progress shot (own build).
        Shoot(cam, "/home/hatch/workspace/proactivity/cumilla-real7.png",
            new Vector3(-6.2f, 2.55f, -6.4f), new Vector3(-2.6f, 1.95f, 26f), 56f);

        // v10 district shots (own build): Dharmasagar lake + Town Hall.
        Shoot(cam, dir + "/shot6-dharmasagar.png",
            new Vector3(46f, 11f, 44f), new Vector3(96f, 1f, 62f), 55f);
        Shoot(cam, dir + "/shot7-townhall.png",
            new Vector3(-42f, 18f, -22f), new Vector3(-86f, 4f, 16f), 55f);
        Shoot(cam, "/home/hatch/workspace/proactivity/cumilla-districts-v10.png",
            new Vector3(46f, 11f, 44f), new Vector3(96f, 1f, 62f), 55f);

        Shoot(cam, dir + "/shot8-osm-real-cumilla.png",
            new Vector3(560f, 42f, -55f), new Vector3(628f, 0f, 55f), 55f);

        // 5: same framing with the HUD composited (camera-space canvas).
        foreach (var canvas in UnityEngine.Object.FindObjectsOfType<Canvas>())
        {
            canvas.gameObject.SetActive(true);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 2f;
        }
        ShootHud(cam, "/home/hatch/workspace/proactivity/cumilla-real7-hud.png",
            new Vector3(-6.2f, 2.55f, -6.4f), new Vector3(-2.6f, 1.95f, 26f), 56f);

        Debug.Log("PREVIEW_DONE");
    }
}
