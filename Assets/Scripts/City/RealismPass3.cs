using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CumillaCity.City
{
    /// <summary>
    /// Realism pass 3 (additive, procedural, original): facade depth
    /// (balconies, AC fans, pipes, dishes, blade signs), road wear
    /// (tyre tracks, manholes, drains, patches), right footpath tiles,
    /// tactile paving, median kerb/flowers/reflectors, clouds and a
    /// distant skyline, vehicle trim (chrome, DRL, exhausts, glass
    /// highlights), hero/pedestrian detail (fingers, watch, sneaker
    /// stripes, umbrellas, phones, scarves) and warmer light/haze.
    /// Runs after CumillaWorldBuilder + RealismPass; idempotent.
    /// </summary>
    public class RealismPass3 : MonoBehaviour
    {
        private bool _built;
        private static readonly Dictionary<string, Material> Cache =
            new Dictionary<string, Material>();

        private static Material Mat(Color color, float smoothness = 0.3f,
            float emission = 0f, float metallic = 0f)
        {
            string key = color.ToString() + smoothness + emission + metallic;
            Material material;
            if (Cache.TryGetValue(key, out material)) return material;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { color = color };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (emission > 0f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            if (color.a < 0.99f)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            Cache[key] = material;
            return material;
        }

        private static GameObject Part(PrimitiveType type, string name, Vector3 pos,
            Vector3 scale, Color color, Transform parent, float smoothness = 0.3f,
            float emission = 0f, float metallic = 0f)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = Mat(color, smoothness, emission, metallic);
            var collider = go.GetComponent<Collider>();
            if (collider) Destroy(collider);
            return go;
        }

        private static GameObject Box(string name, Vector3 pos, Vector3 scale, Color color,
            Transform parent, float smoothness = 0.3f, float emission = 0f, float metallic = 0f)
        {
            return Part(PrimitiveType.Cube, name, pos, scale, color, parent, smoothness, emission, metallic);
        }

        private static GameObject Sphere(string name, Vector3 pos, Vector3 scale, Color color,
            Transform parent, float smoothness = 0.15f, float emission = 0f)
        {
            return Part(PrimitiveType.Sphere, name, pos, scale, color, parent, smoothness, emission);
        }

        private static GameObject Cyl(string name, Vector3 pos, float radius, float height,
            Color color, Transform parent, float smoothness = 0.35f, float metallic = 0f)
        {
            return Part(PrimitiveType.Cylinder, name, pos,
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), color, parent, smoothness, 0f, metallic);
        }

        private static void Text(string text, Vector3 pos, float size, Color color,
            Quaternion rotation, Transform parent)
        {
            var go = new GameObject("Label3_" + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rotation;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 96;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
        }

        private void Start()
        {
            if (GameObject.Find("MainRoad") != null) BuildNow();
            else StartCoroutine(WaitAndBuild());
        }

        private IEnumerator WaitAndBuild()
        {
            for (int i = 0; i < 600 && GameObject.Find("MainRoad") == null; i++)
                yield return null;
            // One extra frame so RealismPass details exist too.
            yield return null;
            BuildNow();
        }

        public void BuildNow()
        {
            if (_built || GameObject.Find("Realism3Details") != null) { _built = true; return; }
            _built = true;
            var root = new GameObject("Realism3Details").transform;
            BuildSkyAndLight(root);
            BuildRoadWear(root);
            BuildFootpaths(root);
            BuildMedian(root);
            BuildFacades(root);
            BuildStreetProps(root);
            BuildTreesAndLamps(root);
            BuildLandmarks(root);
            BuildVehicles();
            BuildHero();
            BuildPedestrians();
            Debug.Log("REALISM3_DONE objects=" + FindObjectsOfType<GameObject>().Length);
        }

        // ---------- sky, light, distance ----------
        private void BuildSkyAndLight(Transform root)
        {
            var sunGo = GameObject.Find("Sun");
            if (sunGo != null)
            {
                var sun = sunGo.GetComponent<Light>();
                sun.intensity = 1.45f;
                sun.color = new Color(1f, 0.90f, 0.74f);
                sun.shadowStrength = 0.92f;
                sun.transform.rotation = Quaternion.Euler(50f, -40f, 0f);
            }
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.70f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.74f, 0.73f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.36f, 0.31f);
            RenderSettings.ambientIntensity = 0.66f;
            RenderSettings.reflectionIntensity = 0.85f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.80f, 0.85f, 0.88f);
            RenderSettings.fogStartDistance = 68f;
            RenderSettings.fogEndDistance = 235f;
            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
            {
                RenderSettings.skybox.SetFloat("_Exposure", 1.08f);
                RenderSettings.skybox.SetFloat("_AtmosphereThickness", 0.55f);
                RenderSettings.skybox.SetColor("_SkyTint", new Color(0.45f, 0.63f, 0.92f));
            }
            // Soft procedural clouds: flattened translucent clusters.
            var rng = new System.Random(417);
            for (int c = 0; c < 14; c++)
            {
                float cx = -90f + (float)rng.NextDouble() * 180f;
                float cy = 52f + (float)rng.NextDouble() * 30f;
                float cz = 40f + (float)rng.NextDouble() * 150f;
                for (int p = 0; p < 6; p++)
                {
                    float s = 7f + (float)rng.NextDouble() * 11f;
                    Sphere("Cloud", new Vector3(cx + (p - 2.5f) * 5.5f,
                        cy + (float)rng.NextDouble() * 2.4f, cz + (float)rng.NextDouble() * 6f),
                        new Vector3(s, s * 0.24f, s * 0.55f),
                        new Color(0.97f, 0.98f, 1f, 0.55f), root, 0f);
                }
            }
            // Distant hazy skyline beyond the gate and behind rooftops,
            // so the street no longer ends in empty blue.
            Color[] haze = { new Color(0.62f,0.68f,0.74f), new Color(0.68f,0.70f,0.72f),
                new Color(0.58f,0.64f,0.72f), new Color(0.72f,0.70f,0.66f) };
            for (int i = 0; i < 26; i++)
            {
                float x = -85f + i * 6.8f + (i % 3) * 1.6f;
                float h = 14f + ((i * 37) % 23);
                Box("SkylineBlock", new Vector3(x, h * 0.5f, 150f + (i % 4) * 14f),
                    new Vector3(7f + (i % 3) * 2.5f, h, 8f), haze[i % haze.Length], root, 0.1f);
            }
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float h = 16f + ((i * 29) % 18);
                Box("SkylineSide", new Vector3(side * (38f + (i % 3) * 9f), h * 0.5f, -10f + i * 8f),
                    new Vector3(10f, h, 10f), haze[(i + 1) % haze.Length], root, 0.1f);
            }
            // A few distant birds (tiny dark chevrons).
            for (int i = 0; i < 9; i++)
            {
                float bx = -30f + i * 7f, by = 34f + (i % 3) * 3f, bz = 95f + (i % 4) * 9f;
                foreach (float s in new[] { -1f, 1f })
                {
                    var wing = Box("BirdWing", new Vector3(bx + s * 0.45f, by, bz),
                        new Vector3(0.95f, 0.05f, 0.14f), new Color(0.12f, 0.13f, 0.16f), root);
                    wing.transform.localRotation = Quaternion.Euler(0, 0, s * 24f);
                }
            }
        }

        // ---------- road wear ----------
        private void BuildRoadWear(Transform root)
        {
            var rng = new System.Random(523);
            // Polished tyre tracks along each lane.
            foreach (float laneX in new[] { -4.6f, -1.2f, 2.0f })
                foreach (float off in new[] { -0.72f, 0.72f })
                    Box("TyreTrack", new Vector3(laneX + off, 0.012f, 45f),
                        new Vector3(0.52f, 0.012f, 148f),
                        new Color(0.07f, 0.075f, 0.085f, 0.34f), root, 0.55f);
            // Tar patches, oil stains, cracks.
            for (int i = 0; i < 34; i++)
            {
                float x = -6.4f + (float)rng.NextDouble() * 12.8f;
                float z = -24f + (float)rng.NextDouble() * 140f;
                if (i % 3 == 0)
                    Cyl("OilStain", new Vector3(x, 0.014f, z),
                        0.35f + (float)rng.NextDouble() * 0.55f, 0.012f,
                        new Color(0.05f, 0.055f, 0.06f, 0.4f), root, 0.8f);
                else
                {
                    var patch = Box("TarPatch", new Vector3(x, 0.013f, z),
                        new Vector3(0.8f + (float)rng.NextDouble() * 1.8f, 0.012f,
                            0.7f + (float)rng.NextDouble() * 2.2f),
                        new Color(0.10f, 0.105f, 0.115f, 0.55f), root, 0.35f);
                    patch.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 24f - 12f, 0);
                }
                if (i % 4 == 0)
                {
                    var crack = Box("RoadCrack", new Vector3(x, 0.016f, z + 1.2f),
                        new Vector3(0.045f, 0.01f, 1.4f + (float)rng.NextDouble() * 1.6f),
                        new Color(0.04f, 0.04f, 0.045f, 0.65f), root);
                    crack.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 70f - 35f, 0);
                }
            }
            // Manhole covers with rim + slots.
            for (int i = 0; i < 8; i++)
            {
                float x = i % 2 == 0 ? -3.4f : 1.4f;
                float z = -14f + i * 17f;
                Cyl("Manhole", new Vector3(x, 0.02f, z), 0.46f, 0.035f,
                    new Color(0.16f, 0.165f, 0.175f), root, 0.55f, 0.35f);
                Cyl("ManholeInner", new Vector3(x, 0.032f, z), 0.36f, 0.02f,
                    new Color(0.11f, 0.115f, 0.125f), root, 0.5f, 0.3f);
                for (int s = -1; s <= 1; s++)
                    Box("ManholeSlot", new Vector3(x + s * 0.18f, 0.045f, z),
                        new Vector3(0.07f, 0.012f, 0.5f), new Color(0.05f, 0.05f, 0.055f), root);
            }
            // Drain grates along both kerbs.
            for (int i = 0; i < 18; i++)
            {
                float z = -20f + i * 8f;
                foreach (float side in new[] { -1f, 1f })
                {
                    Box("DrainBase", new Vector3(side * 6.95f, 0.018f, z),
                        new Vector3(0.55f, 0.02f, 1.15f), new Color(0.09f, 0.095f, 0.10f), root, 0.4f, 0f, 0.3f);
                    for (int s = 0; s < 5; s++)
                        Box("DrainBar", new Vector3(side * 6.95f, 0.032f, z - 0.44f + s * 0.22f),
                            new Vector3(0.5f, 0.014f, 0.07f), new Color(0.32f, 0.34f, 0.36f), root, 0.6f, 0f, 0.5f);
                }
            }
            // Worn specks on the zebra crossing.
            for (int i = 0; i < 42; i++)
            {
                float x = -6f + (float)rng.NextDouble() * 12f;
                Box("ZebraWear", new Vector3(x, 0.034f, -5.4f + (float)rng.NextDouble() * 2.8f),
                    new Vector3(0.16f + (float)rng.NextDouble() * 0.3f, 0.008f, 0.12f),
                    new Color(0.16f, 0.165f, 0.175f, 0.7f), root);
            }
            // Traffic cones near the crossing.
            foreach (Vector3 p in new[] { new Vector3(-6.2f, 0, -1.2f), new Vector3(6.1f, 0, -6.8f),
                new Vector3(-6.2f, 0, 2.6f) })
            {
                Cyl("ConeBase", p + Vector3.up * 0.03f, 0.24f, 0.06f, new Color(0.85f, 0.38f, 0.08f), root);
                var cone = Cyl("Cone", p + Vector3.up * 0.34f, 0.15f, 0.62f, new Color(0.92f, 0.42f, 0.09f), root);
                cone.transform.localScale = new Vector3(0.34f, 0.31f, 0.34f);
                Cyl("ConeBand", p + Vector3.up * 0.38f, 0.135f, 0.13f, Color.white, root, 0.5f);
            }
        }

        // ---------- footpaths ----------
        private void BuildFootpaths(Transform root)
        {
            // Right footpath tiles (only the left had them) + edge strips.
            for (int x = 0; x < 4; x++)
                for (int z = 0; z < 42; z++)
                    Box("TileR", new Vector3(8.15f + x * 1.55f, 0.235f, -24f + z * 3.4f),
                        new Vector3(1.42f, 0.025f, 3.2f),
                        (x + z) % 2 == 0 ? new Color(0.62f, 0.58f, 0.51f) : new Color(0.56f, 0.52f, 0.46f), root);
            var rng = new System.Random(631);
            foreach (float side in new[] { -1f, 1f })
            {
                // Yellow tactile paving strip with raised dots.
                Box("TactileStrip", new Vector3(side * 8.15f, 0.255f, 45f),
                    new Vector3(0.42f, 0.02f, 148f), new Color(0.78f, 0.62f, 0.18f), root);
                for (int i = 0; i < 90; i++)
                    Sphere("TactileDot", new Vector3(side * 8.15f, 0.272f, -26f + i * 1.6f),
                        new Vector3(0.11f, 0.035f, 0.11f), new Color(0.85f, 0.68f, 0.22f), root);
                // Right kerb black/white blocks (left existed already).
                if (side > 0)
                    for (int i = 0; i < 36; i++)
                    {
                        float z = -25f + i * 4f;
                        Box("KerbBlackR", new Vector3(7.35f, 0.16f, z), new Vector3(0.35f, 0.32f, 2f),
                            new Color(0.08f, 0.09f, 0.10f), root);
                        Box("KerbWhiteR", new Vector3(7.35f, 0.16f, z + 2f), new Vector3(0.35f, 0.32f, 2f),
                            Color.white, root);
                    }
                // Puddles, fallen leaves, litter specks.
                for (int i = 0; i < 16; i++)
                {
                    float x = side * (8.6f + (float)rng.NextDouble() * 3.6f);
                    float z = -22f + (float)rng.NextDouble() * 135f;
                    if (i % 3 == 0)
                        Cyl("Puddle", new Vector3(x, 0.256f, z),
                            0.4f + (float)rng.NextDouble() * 0.7f, 0.01f,
                            new Color(0.55f, 0.68f, 0.82f, 0.45f), root, 0.95f);
                    else
                        Box("LeafLitter", new Vector3(x, 0.258f, z),
                            new Vector3(0.16f, 0.008f, 0.12f),
                            i % 2 == 0 ? new Color(0.45f, 0.36f, 0.16f) : new Color(0.30f, 0.42f, 0.18f), root);
                }
            }
        }

        // ---------- median ----------
        private void BuildMedian(Transform root)
        {
            for (int i = 0; i < 36; i++)
            {
                float z = -25f + i * 4f;
                Box("MedianKerbB", new Vector3(4.8f, 0.30f, z), new Vector3(1.16f, 0.16f, 2f),
                    new Color(0.09f, 0.10f, 0.11f), root);
                Box("MedianKerbW", new Vector3(4.8f, 0.30f, z + 2f), new Vector3(1.16f, 0.16f, 2f),
                    new Color(0.88f, 0.88f, 0.85f), root);
                // Amber reflectors facing traffic.
                if (i % 2 == 0)
                    Box("Reflector", new Vector3(4.16f, 0.52f, z + 1f), new Vector3(0.05f, 0.12f, 0.22f),
                        new Color(1f, 0.62f, 0.10f), root, 0.6f, 0.9f);
            }
            // Extra hedge clusters + flower dots.
            var rng = new System.Random(719);
            Color[] flowers = { new Color(0.85f,0.30f,0.35f), new Color(0.95f,0.75f,0.25f),
                new Color(0.92f,0.55f,0.70f), Color.white };
            for (int i = 0; i < 70; i++)
            {
                float z = -24f + (float)rng.NextDouble() * 140f;
                Sphere("HedgeExtra", new Vector3(4.8f + ((float)rng.NextDouble() - 0.5f) * 0.55f,
                    0.66f + (float)rng.NextDouble() * 0.4f, z),
                    new Vector3(0.62f, 0.5f, 0.72f),
                    new Color(0.10f + (float)rng.NextDouble() * 0.07f, 0.27f + (float)rng.NextDouble() * 0.09f, 0.13f), root);
                if (i % 2 == 0)
                    Sphere("HedgeFlower", new Vector3(4.45f + (float)rng.NextDouble() * 0.7f,
                        0.92f + (float)rng.NextDouble() * 0.3f, z + 0.3f),
                        Vector3.one * 0.09f, flowers[i % flowers.Length], root);
            }
        }

        // ---------- buildings ----------
        private void BuildFacades(Transform root)
        {
            Color[] cloth = { new Color(0.75f,0.35f,0.30f), new Color(0.30f,0.50f,0.75f),
                new Color(0.85f,0.70f,0.30f), new Color(0.40f,0.65f,0.45f), new Color(0.90f,0.88f,0.84f) };
            string[] blade = { "OPPO", "SAMSUNG", "Raymond", "HOTEL", "CAFE", "PHARMACY" };
            Color[] bladeColors = { new Color(0.05f,0.62f,0.32f), new Color(0.08f,0.25f,0.78f),
                new Color(0.82f,0.06f,0.10f), new Color(0.55f,0.30f,0.65f),
                new Color(0.85f,0.45f,0.12f), new Color(0.10f,0.55f,0.72f) };
            for (int i = 0; i < 12; i++)
            {
                float zBase = -18f + i * 11f;
                float height = 10f + (i % 4) * 3.5f;
                foreach (float side in new[] { -1f, 1f })
                {
                    float z = zBase + (side > 0 ? 5f : 0f);
                    float faceX = side * 13.5f;
                    // Vertical drain/AC pipes down the facade.
                    Cyl("FacadePipe", new Vector3(faceX - side * 0.12f, height * 0.5f, z - 4.6f),
                        0.07f, height, new Color(0.55f, 0.56f, 0.57f), root, 0.5f);
                    // Balconies on alternating floors: slab, rails, plants,
                    // hanging clothes — the depth flat facades were missing.
                    for (int floor = 1; floor < (int)(height / 3f); floor++)
                    {
                        if ((i + floor) % 2 != 0) continue;
                        float y = 2.95f + floor * 3f;
                        float bz = z + ((floor % 2 == 0) ? -2.6f : 2.6f);
                        Box("BalconySlab", new Vector3(faceX - side * 0.55f, y, bz),
                            new Vector3(1.15f, 0.14f, 2.5f), new Color(0.66f, 0.62f, 0.56f), root);
                        Box("BalconyRailTop", new Vector3(faceX - side * 1.08f, y + 0.95f, bz),
                            new Vector3(0.06f, 0.07f, 2.5f), new Color(0.25f, 0.27f, 0.30f), root, 0.6f, 0f, 0.4f);
                        for (int bar = 0; bar < 7; bar++)
                            Box("BalconyBar", new Vector3(faceX - side * 1.08f, y + 0.5f, bz - 1.1f + bar * 0.37f),
                                new Vector3(0.035f, 0.9f, 0.035f), new Color(0.30f, 0.32f, 0.35f), root, 0.6f, 0f, 0.4f);
                        foreach (float end in new[] { -1f, 1f })
                            Box("BalconySideRail", new Vector3(faceX - side * 0.55f, y + 0.95f, bz + end * 1.22f),
                                new Vector3(1.1f, 0.07f, 0.06f), new Color(0.25f, 0.27f, 0.30f), root, 0.6f, 0f, 0.4f);
                        Sphere("BalconyPlant", new Vector3(faceX - side * 0.95f, y + 0.35f, bz - 0.9f),
                            new Vector3(0.5f, 0.45f, 0.5f), new Color(0.13f, 0.32f, 0.16f), root);
                        if ((i + floor) % 4 == 0)
                            for (int c = 0; c < 3; c++)
                                Box("HangingCloth", new Vector3(faceX - side * 1.02f, y + 0.68f, bz + 0.15f + c * 0.42f),
                                    new Vector3(0.03f, 0.55f, 0.36f), cloth[(i + floor + c) % cloth.Length], root);
                        // AC outdoor unit with fan disc + grille under window.
                        Box("ACUnit3", new Vector3(faceX - side * 0.30f, y + 0.55f, bz + (bz > z ? -2.6f : 2.6f) * 0.5f),
                            new Vector3(0.5f, 0.62f, 0.95f), new Color(0.80f, 0.82f, 0.84f), root, 0.45f);
                        var fan = Cyl("ACFan", new Vector3(faceX - side * 0.57f, y + 0.55f, bz + (bz > z ? -2.6f : 2.6f) * 0.5f),
                            0.24f, 0.05f, new Color(0.22f, 0.23f, 0.25f), root, 0.5f);
                        fan.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                    }
                    // Curtains on some windows (light half-panels).
                    for (int floor = 0; floor < (int)(height / 3f); floor++)
                        for (int w = -1; w <= 1; w++)
                            if ((i * 3 + floor + w + (side > 0 ? 1 : 0)) % 3 == 0)
                                Box("Curtain", new Vector3(faceX - side * 0.10f, 3.4f + floor * 3f,
                                    z + w * 2.6f - 0.42f), new Vector3(0.04f, 1.6f, 0.8f),
                                    new Color(0.88f, 0.84f, 0.76f), root);
                    // Signboard frame + under-glow + perpendicular blade sign.
                    if (i < 6)
                    {
                        Box("SignFrame", new Vector3(side * 13.32f, 3.72f, z),
                            new Vector3(0.42f, 0.10f, 7.7f), new Color(0.16f, 0.17f, 0.19f), root, 0.5f);
                        Box("SignUnderGlow", new Vector3(side * 13.18f, 2.48f, z),
                            new Vector3(0.10f, 0.07f, 7.4f), new Color(1f, 0.85f, 0.60f), root, 0.4f, 1.1f);
                        int b = (i + (side > 0 ? 3 : 0)) % blade.Length;
                        Box("BladeSign", new Vector3(side * 12.55f, 4.6f, z - 3.4f),
                            new Vector3(1.7f, 0.85f, 0.14f), bladeColors[b], root, 0.45f, 0.25f);
                        Text(blade[b], new Vector3(side * 12.55f, 4.6f, z - 3.49f), 0.055f,
                            Color.white, Quaternion.Euler(0, 180f, 0), root);
                        Box("BladeBracket", new Vector3(side * 13.15f, 5.15f, z - 3.4f),
                            new Vector3(0.9f, 0.07f, 0.07f), new Color(0.25f, 0.26f, 0.28f), root, 0.6f, 0f, 0.4f);
                    }
                    // Rooftop: tank lid + pipe, satellite dish, railing posts.
                    float roofZ = z + (side < 0 ? -2.5f : 2.5f);
                    Cyl("TankLid", new Vector3(side * 19.5f, height + 1.88f, roofZ),
                        0.98f, 0.12f, new Color(0.10f, 0.10f, 0.11f), root);
                    var dish = Sphere("SatDish", new Vector3(side * 15.2f, height + 1.15f, z + 3.6f),
                        new Vector3(1.15f, 1.15f, 0.28f), new Color(0.82f, 0.83f, 0.85f), root, 0.55f);
                    dish.transform.localRotation = Quaternion.Euler(-38f, side * 30f, 0);
                    Cyl("DishPole", new Vector3(side * 15.2f, height + 0.55f, z + 3.6f),
                        0.05f, 1.1f, new Color(0.4f, 0.42f, 0.45f), root, 0.6f, 0.4f);
                    // Shop display glow stands inside the glass line.
                    if (i % 3 != 2)
                        for (int d = 0; d < 3; d++)
                            Box("DisplayStand", new Vector3(side * 13.28f, 1.05f, z - 2.6f + d * 2.6f),
                                new Vector3(0.08f, 1.15f, 0.85f),
                                new Color(0.75f, 0.82f, 0.92f), root, 0.7f, 0.55f);
                }
            }
            // Heritage billboard frame, support poles and floodlights.
            Box("BillboardFrameT", new Vector3(-15f, 13.35f, 28f), new Vector3(0.5f, 0.22f, 13.4f),
                new Color(0.25f, 0.27f, 0.30f), root, 0.6f, 0f, 0.4f);
            Box("BillboardFrameB", new Vector3(-15f, 7.65f, 28f), new Vector3(0.5f, 0.22f, 13.4f),
                new Color(0.25f, 0.27f, 0.30f), root, 0.6f, 0f, 0.4f);
            foreach (float dz in new[] { -4.5f, 4.5f })
            {
                Cyl("BillboardPole", new Vector3(-15.6f, 3.8f, 28f + dz), 0.16f, 7.6f,
                    new Color(0.35f, 0.37f, 0.40f), root, 0.6f, 0.4f);
                Box("BillboardFlood", new Vector3(-14.4f, 7.45f, 28f + dz), new Vector3(0.3f, 0.18f, 0.42f),
                    new Color(1f, 0.9f, 0.7f), root, 0.5f, 0.8f);
            }
            // Gate trim: gold band, pillar caps, side lamps, red/green disc.
            Box("GateGoldBand", new Vector3(0, 8.02f, 71.25f), new Vector3(19f, 0.28f, 0.12f),
                new Color(0.85f, 0.65f, 0.20f), root, 0.65f, 0.15f, 0.6f);
            foreach (float side in new[] { -1f, 1f })
            {
                Box("GatePillarCap", new Vector3(side * 8.5f, 9.25f, 72f), new Vector3(2.0f, 0.5f, 2.0f),
                    new Color(0.55f, 0.20f, 0.16f), root);
                Sphere("GateLamp", new Vector3(side * 8.5f, 9.85f, 72f), Vector3.one * 0.42f,
                    new Color(1f, 0.88f, 0.62f), root, 0.4f, 1.2f);
                Box("GatePillarBand", new Vector3(side * 8.5f, 2.2f, 71.15f), new Vector3(1.7f, 0.35f, 0.1f),
                    new Color(0.05f, 0.45f, 0.28f), root);
            }
            var disc = Cyl("GateDisc", new Vector3(5.6f, 9.5f, 71.2f), 0.55f, 0.12f,
                new Color(0.80f, 0.12f, 0.14f), root, 0.5f);
            disc.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        }

        // ---------- street props ----------
        private void BuildStreetProps(Transform root)
        {
            // Festive banner strings across the street with pennant flags.
            Color[] flagColors = { new Color(0.05f,0.55f,0.30f), new Color(0.85f,0.15f,0.15f),
                new Color(0.95f,0.75f,0.20f), new Color(0.25f,0.45f,0.85f), Color.white };
            var wireMat = Mat(new Color(0.05f, 0.05f, 0.06f), 0.2f);
            for (int s = 0; s < 5; s++)
            {
                float z = -2f + s * 17f;
                var lineGo = new GameObject("BannerString");
                lineGo.transform.SetParent(root, false);
                var line = lineGo.AddComponent<LineRenderer>();
                line.material = wireMat;
                line.widthMultiplier = 0.03f;
                line.positionCount = 25;
                for (int p = 0; p < 25; p++)
                {
                    float t = p / 24f;
                    float x = Mathf.Lerp(-13f, 13f, t);
                    float y = 7.6f - Mathf.Sin(t * Mathf.PI) * 0.9f;
                    line.SetPosition(p, new Vector3(x, y, z));
                    if (p % 2 == 0 && p > 0 && p < 24)
                    {
                        var flag = Box("Pennant", new Vector3(x, y - 0.30f, z),
                            new Vector3(0.42f, 0.55f, 0.03f), flagColors[(p / 2 + s) % flagColors.Length], root);
                        flag.transform.localRotation = Quaternion.Euler(0, (p % 4 - 1.5f) * 9f, (p % 3 - 1) * 7f);
                    }
                }
            }
            // Round blue direction signs + no-parking signs on poles.
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -8f + i * 16f;
                Cyl("SignPole", new Vector3(side * 7.9f, 1.7f, z), 0.05f, 3.4f,
                    new Color(0.45f, 0.47f, 0.50f), root, 0.6f, 0.4f);
                var sign = Cyl("RoadSign", new Vector3(side * 7.9f, 3.35f, z), 0.42f, 0.06f,
                    i % 3 == 2 ? new Color(0.82f, 0.12f, 0.12f) : new Color(0.10f, 0.32f, 0.72f), root, 0.55f);
                sign.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                var inner = Cyl("RoadSignInner", new Vector3(side * 7.9f, 3.35f, z - 0.045f), 0.30f, 0.03f,
                    Color.white, root, 0.55f);
                inner.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                Box("RoadSignArrow", new Vector3(side * 7.9f, 3.35f, z - 0.07f),
                    new Vector3(0.36f, 0.11f, 0.02f),
                    i % 3 == 2 ? new Color(0.82f, 0.12f, 0.12f) : new Color(0.10f, 0.32f, 0.72f), root);
            }
            // Dustbins, tea-stall kettle/cups near the fruit cart, bench.
            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -14f + i * 13f;
                Cyl("Dustbin", new Vector3(side * 8.6f, 0.62f, z), 0.32f, 0.85f,
                    new Color(0.16f, 0.42f, 0.28f), root, 0.5f);
                Cyl("DustbinLid", new Vector3(side * 8.6f, 1.08f, z), 0.35f, 0.08f,
                    new Color(0.12f, 0.32f, 0.22f), root, 0.5f);
            }
            Sphere("TeaKettle", new Vector3(-12.6f, 1.55f, 8.6f), new Vector3(0.42f, 0.38f, 0.42f),
                new Color(0.62f, 0.64f, 0.67f), root, 0.75f);
            Box("TeaStallTable", new Vector3(-12.6f, 1.05f, 8.6f), new Vector3(1.5f, 0.09f, 0.9f),
                new Color(0.48f, 0.34f, 0.20f), root);
            for (int c = 0; c < 5; c++)
                Cyl("TeaCup", new Vector3(-13.1f + c * 0.26f, 1.17f, 8.35f), 0.055f, 0.11f,
                    Color.white, root, 0.6f);
            foreach (float bx in new[] { -0.8f, 0.8f })
                Box("BenchLeg", new Vector3(11.8f + bx * 0.2f, 0.45f, 16f + bx), new Vector3(0.5f, 0.45f, 0.12f),
                    new Color(0.30f, 0.31f, 0.33f), root);
            Box("BenchSeat", new Vector3(11.8f, 0.72f, 16f), new Vector3(0.55f, 0.08f, 2.1f),
                new Color(0.45f, 0.30f, 0.18f), root);
            Box("BenchBack", new Vector3(12.12f, 1.12f, 16f), new Vector3(0.07f, 0.5f, 2.1f),
                new Color(0.45f, 0.30f, 0.18f), root);
            // Parked bicycle silhouette by the left footpath.
            var bike = new GameObject("ParkedBicycle").transform;
            bike.SetParent(root, false);
            bike.localPosition = new Vector3(-12.9f, 0.25f, -3.5f);
            bike.localRotation = Quaternion.Euler(0, 8f, 6f);
            foreach (float wz in new[] { -0.55f, 0.55f })
            {
                var wheel = Cyl("BicycleWheel", new Vector3(0, 0.36f, wz), 0.36f, 0.045f,
                    new Color(0.08f, 0.08f, 0.09f), bike, 0.5f);
                wheel.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                var hub = Cyl("BicycleHub", new Vector3(0, 0.36f, wz), 0.07f, 0.07f,
                    new Color(0.6f, 0.62f, 0.65f), bike, 0.7f, 0.5f);
                hub.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
            var frameBar = Box("BicycleFrame", new Vector3(0, 0.68f, 0), new Vector3(0.05f, 0.05f, 1.0f),
                new Color(0.15f, 0.35f, 0.55f), bike, 0.7f, 0f, 0.3f);
            frameBar.transform.localRotation = Quaternion.Euler(-8f, 0, 0);
            Box("BicycleSeat", new Vector3(0, 0.92f, -0.42f), new Vector3(0.22f, 0.06f, 0.3f),
                new Color(0.10f, 0.08f, 0.07f), bike);
            var handle = Cyl("BicycleHandle", new Vector3(0, 1.0f, 0.52f), 0.025f, 0.5f,
                new Color(0.55f, 0.57f, 0.60f), bike, 0.7f, 0.5f);
            handle.transform.localRotation = Quaternion.Euler(0, 0, 90f);
        }

        // ---------- trees & lamps ----------
        private void BuildTreesAndLamps(Transform root)
        {
            var rng = new System.Random(811);
            Color[] greens = { new Color(0.11f,0.27f,0.13f), new Color(0.15f,0.34f,0.17f),
                new Color(0.19f,0.39f,0.20f), new Color(0.09f,0.23f,0.11f) };
            for (int i = 0; i < 14; i++)
            {
                float z = -20f + i * 10f;
                foreach (Vector3 pos in new[] { new Vector3(-12.6f, 0, z), new Vector3(12.6f, 0, z + 5f) })
                {
                    // Planter ring + root flare + finer leaf clusters.
                    Cyl("PlanterRing", pos + Vector3.up * 0.32f, 0.85f, 0.22f,
                        new Color(0.55f, 0.30f, 0.22f), root);
                    Cyl("RootFlare", pos + Vector3.up * 0.45f, 0.34f, 0.5f,
                        new Color(0.27f, 0.20f, 0.14f), root);
                    for (int leaf = 0; leaf < 12; leaf++)
                    {
                        float angle = (float)(rng.NextDouble() * System.Math.PI * 2.0);
                        float radius = 1.5f + (float)rng.NextDouble() * 1.15f;
                        float s = 0.55f + (float)rng.NextDouble() * 0.6f;
                        Sphere("LeafCluster", pos + new Vector3(Mathf.Cos(angle) * radius,
                            4.6f + (float)rng.NextDouble() * 2.1f, Mathf.Sin(angle) * radius),
                            new Vector3(s, s * 0.75f, s), greens[rng.Next(greens.Length)], root, 0.03f);
                    }
                    // Hanging vine strands.
                    for (int v = 0; v < 3; v++)
                        Cyl("Vine", pos + new Vector3(((float)rng.NextDouble() - 0.5f) * 2.6f, 3.9f,
                            ((float)rng.NextDouble() - 0.5f) * 2.6f), 0.035f, 1.1f,
                            new Color(0.14f, 0.32f, 0.16f), root, 0.05f);
                }
                foreach (Vector3 pos in new[] { new Vector3(-7.8f, 0, z + 3f), new Vector3(7.8f, 0, z + 8f) })
                {
                    float dir = pos.x < 0 ? 1f : -1f;
                    Cyl("LampBase", pos + Vector3.up * 0.35f, 0.22f, 0.7f,
                        new Color(0.24f, 0.27f, 0.30f), root, 0.55f, 0.3f);
                    Box("LampHousing", pos + new Vector3(dir * 2.2f, 9.02f, 0),
                        new Vector3(0.85f, 0.16f, 0.42f), new Color(0.22f, 0.25f, 0.28f), root, 0.6f, 0f, 0.4f);
                    Box("LampLens", pos + new Vector3(dir * 2.2f, 8.92f, 0),
                        new Vector3(0.72f, 0.06f, 0.34f), new Color(1f, 0.92f, 0.74f), root, 0.5f, 0.7f);
                    // Small banner bracket flag on alternate poles.
                    if (i % 2 == 0)
                        Box("PoleBanner", pos + new Vector3(0, 6.4f, 0.42f),
                            new Vector3(0.05f, 1.7f, 0.72f),
                            i % 4 == 0 ? new Color(0.05f, 0.50f, 0.28f) : new Color(0.80f, 0.14f, 0.14f), root, 0.4f, 0.12f);
                }
            }
        }

        // ---------- landmarks: hospital / school / market / tea stall ----------
        private void BuildLandmarks(Transform root)
        {
            // Hospital (right side, z=38): white board, red cross, ambulance bay lines.
            Box("HospitalSign", new Vector3(13.30f, 5.6f, 38f), new Vector3(0.35f, 1.5f, 8.5f),
                Color.white, root, 0.4f, 0.2f);
            Text("CUMILLA HOSPITAL", new Vector3(13.08f, 5.6f, 38f), 0.085f,
                new Color(0.75f, 0.10f, 0.12f), Quaternion.Euler(0, 90, 0), root);
            Box("HospitalCrossV", new Vector3(13.05f, 7.6f, 38f), new Vector3(0.18f, 1.5f, 0.5f),
                new Color(0.85f, 0.10f, 0.12f), root, 0.4f, 0.5f);
            Box("HospitalCrossH", new Vector3(13.05f, 7.6f, 38f), new Vector3(0.18f, 0.5f, 1.5f),
                new Color(0.85f, 0.10f, 0.12f), root, 0.4f, 0.5f);
            Box("AmbulanceBay", new Vector3(10.6f, 0.26f, 38f), new Vector3(3.4f, 0.03f, 7f),
                new Color(0.85f, 0.20f, 0.18f, 0.55f), root);
            // School (left side, z=52): green board, flag pole + flag, gate pillars.
            Box("SchoolSign", new Vector3(-13.30f, 5.2f, 52f), new Vector3(0.35f, 1.4f, 8.5f),
                new Color(0.08f, 0.42f, 0.24f), root, 0.4f, 0.15f);
            Text("CUMILLA SCHOOL", new Vector3(-13.08f, 5.2f, 52f), 0.09f,
                Color.white, Quaternion.Euler(0, -90, 0), root);
            Cyl("FlagPole", new Vector3(-12.4f, 3.6f, 47f), 0.05f, 7.2f,
                new Color(0.55f, 0.57f, 0.60f), root, 0.6f, 0.5f);
            Box("SchoolFlag", new Vector3(-11.75f, 6.75f, 47f), new Vector3(1.25f, 0.72f, 0.04f),
                new Color(0.02f, 0.42f, 0.24f), root, 0.35f);
            var flagDisc = Cyl("FlagDisc", new Vector3(-11.85f, 6.75f, 46.96f), 0.24f, 0.05f,
                new Color(0.85f, 0.12f, 0.16f), root, 0.35f);
            flagDisc.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            foreach (float dz in new[] { -3.2f, 3.2f })
                Box("SchoolGatePillar", new Vector3(-12.9f, 1.6f, 52f + dz),
                    new Vector3(0.7f, 3.2f, 0.7f), new Color(0.72f, 0.40f, 0.30f), root);
            // Kandirpar Market arch (right side, z=18) + stall canopies.
            Box("MarketArch", new Vector3(12.6f, 4.9f, 18f), new Vector3(1.6f, 1.15f, 9.5f),
                new Color(0.85f, 0.48f, 0.10f), root, 0.45f, 0.2f);
            Text("KANDIRPAR MARKET", new Vector3(11.72f, 4.9f, 18f), 0.085f,
                Color.white, Quaternion.Euler(0, 90, 0), root);
            Color[] canopy = { new Color(0.80f,0.25f,0.20f), new Color(0.15f,0.45f,0.65f),
                new Color(0.20f,0.60f,0.35f), new Color(0.90f,0.70f,0.20f) };
            for (int i = 0; i < 4; i++)
            {
                float z = 13.5f + i * 3.1f;
                var roof = Box("MarketCanopy", new Vector3(11.9f, 3.15f, z),
                    new Vector3(2.6f, 0.09f, 2.8f), canopy[i % canopy.Length], root, 0.35f);
                roof.transform.localRotation = Quaternion.Euler(0, 0, 9f);
                Box("MarketStall", new Vector3(12.3f, 1.15f, z), new Vector3(1.6f, 1.5f, 2.5f),
                    new Color(0.55f, 0.42f, 0.30f), root);
                for (int g = 0; g < 5; g++)
                    Sphere("MarketGoods", new Vector3(11.85f, 2.02f, z - 0.9f + g * 0.45f),
                        Vector3.one * 0.30f, canopy[(i + g) % canopy.Length], root, 0.4f);
            }
            // Tea stall sign + bench row near the fruit cart (left, z=8.6).
            Box("TeaStallSign", new Vector3(-12.9f, 3.35f, 8.6f), new Vector3(0.22f, 0.85f, 3.6f),
                new Color(0.92f, 0.55f, 0.10f), root, 0.45f, 0.3f);
            Text("CHA STALL", new Vector3(-12.75f, 3.35f, 8.6f), 0.085f,
                Color.white, Quaternion.Euler(0, -90, 0), root);
            var teaRoof = Box("TeaStallRoof", new Vector3(-12.55f, 2.95f, 8.6f),
                new Vector3(2.3f, 0.08f, 3.8f), new Color(0.25f, 0.50f, 0.35f), root, 0.35f);
            teaRoof.transform.localRotation = Quaternion.Euler(0, 0, -8f);
        }

        // ---------- vehicles ----------
        private void BuildVehicles()
        {
            foreach (string name in new[] { "BlackSedan", "WhiteCar", "OncomingCar" })
            {
                var car = GameObject.Find(name);
                if (car != null) DetailSedan(car.transform);
            }
            foreach (string name in new[] { "GreenCNG", "GreenCNG2", "OncomingCNG" })
            {
                var cng = GameObject.Find(name);
                if (cng != null) DetailCng(cng.transform);
            }
            foreach (string name in new[] { "RedBus", "OncomingBus" })
            {
                var bus = GameObject.Find(name);
                if (bus != null) DetailBus(bus.transform, name == "RedBus");
            }
            foreach (string name in new[] { "Motorcycle", "Motorcycle2", "OncomingBike" })
            {
                var moto = GameObject.Find(name);
                if (moto != null) DetailMotorcycle(moto.transform);
            }
            foreach (string name in new[] { "Rickshaw", "OncomingRickshaw" })
            {
                var r = GameObject.Find(name);
                if (r != null)
                {
                    Box("RickshawStripe", new Vector3(0, 0.72f, 0), new Vector3(1.32f, 0.14f, 2.2f),
                        new Color(0.92f, 0.72f, 0.18f), r.transform, 0.5f);
                    Sphere("RickshawHoodTrim", new Vector3(0, 1.62f, -0.55f),
                        new Vector3(1.25f, 0.5f, 1.1f), new Color(0.20f, 0.45f, 0.30f), r.transform, 0.4f);
                }
            }
        }

        private static void DetailSedan(Transform car)
        {
            Color chrome = new Color(0.78f, 0.80f, 0.84f);
            // LED daytime-running strips + fog lamps (front = local +Z).
            foreach (float side in new[] { -1f, 1f })
            {
                Box("DrlStrip", new Vector3(side * 0.60f, 0.66f, 2.38f),
                    new Vector3(0.52f, 0.055f, 0.05f), new Color(0.85f, 0.93f, 1f), car, 0.7f, 1.6f);
                Sphere("FogLamp", new Vector3(side * 0.68f, 0.30f, 2.40f),
                    new Vector3(0.20f, 0.14f, 0.07f), new Color(1f, 0.92f, 0.72f), car, 0.7f, 0.9f);
                // Chrome window surround + door crease + side skirt.
                Box("WindowChrome", new Vector3(side * 0.815f, 1.06f, -0.19f),
                    new Vector3(0.035f, 0.05f, 2.15f), chrome, car, 0.9f, 0f, 0.8f);
                Box("DoorCrease", new Vector3(side * 0.965f, 0.58f, 0.1f),
                    new Vector3(0.025f, 0.045f, 3.5f), new Color(0.30f, 0.32f, 0.36f), car, 0.8f, 0f, 0.5f);
                Box("SideSkirt", new Vector3(side * 0.94f, 0.17f, 0),
                    new Vector3(0.09f, 0.20f, 3.1f), new Color(0.06f, 0.065f, 0.075f), car, 0.6f);
                // Glass reflection streak on the side windows.
                var streak = Box("GlassStreak", new Vector3(side * 0.815f, 0.94f, 0.25f),
                    new Vector3(0.02f, 0.34f, 0.16f), new Color(0.85f, 0.92f, 1f, 0.35f), car, 0.95f);
                streak.transform.localRotation = Quaternion.Euler(28f, 0, 0);
                // Wheel-arch trim + red brake caliper.
                foreach (float wz in new[] { -1.60f, 1.60f })
                {
                    var arch = Cyl("WheelArch", new Vector3(side * 0.93f, 0.40f, wz), 0.47f, 0.07f,
                        new Color(0.05f, 0.055f, 0.065f), car, 0.5f);
                    arch.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                    Box("BrakeCaliper", new Vector3(side * 0.99f, 0.46f, wz - 0.14f),
                        new Vector3(0.05f, 0.18f, 0.10f), new Color(0.80f, 0.10f, 0.10f), car, 0.6f);
                }
                // Exhaust tips.
                var exhaust = Cyl("ExhaustTip", new Vector3(side * 0.62f, 0.22f, -2.42f), 0.065f, 0.22f,
                    chrome, car, 0.9f, 0.85f);
                exhaust.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            }
            // Shark-fin antenna, rear spoiler lip, windshield streak.
            var fin = Box("SharkFin", new Vector3(0, 1.34f, -1.05f), new Vector3(0.05f, 0.20f, 0.34f),
                new Color(0.07f, 0.08f, 0.10f), car, 0.8f);
            fin.transform.localRotation = Quaternion.Euler(-14f, 0, 0);
            Box("SpoilerLip", new Vector3(0, 0.94f, -2.34f), new Vector3(1.55f, 0.07f, 0.30f),
                new Color(0.06f, 0.065f, 0.08f), car, 0.8f);
            var shield = Box("WindshieldStreak", new Vector3(-0.32f, 1.02f, 0.92f),
                new Vector3(0.20f, 0.55f, 0.03f), new Color(0.85f, 0.92f, 1f, 0.30f), car, 0.95f);
            shield.transform.localRotation = Quaternion.Euler(-32f, 0, 18f);
            // Front plate text plate + grille badge.
            Sphere("GrilleBadge", new Vector3(0, 0.60f, 2.42f), new Vector3(0.20f, 0.20f, 0.05f),
                chrome, car, 0.9f);
        }

        private static void DetailCng(Transform cng)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Box("CngStripe", new Vector3(side * 0.745f, 0.78f, 0), new Vector3(0.03f, 0.16f, 2.35f),
                    new Color(0.95f, 0.78f, 0.18f), cng, 0.6f);
                Box("CngMudflap", new Vector3(side * 0.62f, 0.24f, -1.18f), new Vector3(0.30f, 0.42f, 0.05f),
                    new Color(0.07f, 0.07f, 0.08f), cng);
                // Headlamp guard bars.
                for (int g = 0; g < 3; g++)
                    Box("LampGuard", new Vector3(side * 0.45f, 0.72f + (g - 1) * 0.11f, 1.42f),
                        new Vector3(0.34f, 0.03f, 0.03f), new Color(0.35f, 0.37f, 0.40f), cng, 0.7f, 0f, 0.6f);
                var streak = Box("CngGlassStreak", new Vector3(side * 0.66f, 1.42f, 0.35f),
                    new Vector3(0.02f, 0.42f, 0.14f), new Color(0.85f, 0.92f, 1f, 0.32f), cng, 0.95f);
                streak.transform.localRotation = Quaternion.Euler(26f, 0, 0);
            }
            // Roof carrier rails + spare wheel at the back.
            foreach (float side in new[] { -1f, 1f })
                Box("RoofRail", new Vector3(side * 0.52f, 1.98f, -0.1f), new Vector3(0.06f, 0.08f, 1.7f),
                    new Color(0.30f, 0.32f, 0.35f), cng, 0.7f, 0f, 0.6f);
            for (int r = 0; r < 4; r++)
                Box("RoofRailBar", new Vector3(0, 1.98f, -0.85f + r * 0.5f), new Vector3(1.1f, 0.05f, 0.06f),
                    new Color(0.30f, 0.32f, 0.35f), cng, 0.7f, 0f, 0.6f);
            var spare = Cyl("SpareWheel", new Vector3(0, 0.85f, -1.48f), 0.34f, 0.16f,
                new Color(0.05f, 0.05f, 0.055f), cng, 0.5f);
            spare.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Box("CngPlateLight", new Vector3(0, 1.32f, -1.44f), new Vector3(0.4f, 0.07f, 0.04f),
                new Color(1f, 0.9f, 0.7f), cng, 0.6f, 0.9f);
        }

        private static void DetailBus(Transform bus, bool red)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Box("BusStripe", new Vector3(side * 1.27f, 1.15f, 0), new Vector3(0.03f, 0.30f, 8.7f),
                    red ? new Color(0.95f, 0.80f, 0.25f) : new Color(0.92f, 0.92f, 0.90f), bus, 0.6f);
                Box("BusSkirt", new Vector3(side * 1.26f, 0.42f, 0), new Vector3(0.04f, 0.5f, 8.6f),
                    new Color(0.12f, 0.12f, 0.13f), bus, 0.5f);
                // Window reflection streaks.
                for (int w = 0; w < 4; w++)
                {
                    var streak = Box("BusGlassStreak", new Vector3(side * 1.28f, 2.25f, -3.2f + w * 2.1f),
                        new Vector3(0.02f, 0.7f, 0.22f), new Color(0.85f, 0.92f, 1f, 0.28f), bus, 0.95f);
                    streak.transform.localRotation = Quaternion.Euler(24f, 0, 0);
                }
                // Mirror arm + mirror.
                var arm = Cyl("BusMirrorArm", new Vector3(side * 1.42f, 2.55f, 4.35f), 0.03f, 0.55f,
                    new Color(0.15f, 0.16f, 0.18f), bus, 0.6f, 0.4f);
                arm.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                Box("BusMirror", new Vector3(side * 1.62f, 2.42f, 4.35f), new Vector3(0.08f, 0.42f, 0.24f),
                    new Color(0.08f, 0.09f, 0.10f), bus, 0.8f);
            }
            // Destination board + headlamp cluster + wipers.
            Box("RouteBoard", new Vector3(0, 2.92f, 4.56f), new Vector3(1.7f, 0.42f, 0.06f),
                new Color(0.08f, 0.09f, 0.10f), bus, 0.5f);
            Text(red ? "কুমিল্লা - ঢাকা" : "CUMILLA CITY", new Vector3(0, 2.92f, 4.61f), 0.045f,
                new Color(1f, 0.80f, 0.30f), Quaternion.Euler(0, 180f, 0), bus);
            foreach (float side in new[] { -1f, 1f })
            {
                Sphere("BusHeadlamp", new Vector3(side * 0.88f, 0.95f, 4.56f),
                    new Vector3(0.42f, 0.30f, 0.09f), new Color(1f, 0.94f, 0.78f), bus, 0.8f, 1.1f);
                var wiper = Box("BusWiper", new Vector3(side * 0.45f, 1.95f, 4.58f),
                    new Vector3(0.05f, 0.85f, 0.03f), new Color(0.08f, 0.08f, 0.09f), bus);
                wiper.transform.localRotation = Quaternion.Euler(0, 0, side * 32f);
            }
            Box("BusRoofPod", new Vector3(0, 3.28f, -0.6f), new Vector3(1.5f, 0.22f, 3.4f),
                new Color(0.82f, 0.83f, 0.85f), bus, 0.55f);
        }

        private static void DetailMotorcycle(Transform moto)
        {
            // Chrome exhaust heat shield, tail box, rider jacket stripe,
            // helmet stripe, disc brake.
            var shield = Cyl("ExhaustShield", new Vector3(0.17f, 0.36f, -0.52f), 0.075f, 0.5f,
                new Color(0.80f, 0.82f, 0.85f), moto, 0.9f, 0.85f);
            shield.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Box("TailBox", new Vector3(0, 1.06f, -0.92f), new Vector3(0.42f, 0.34f, 0.40f),
                new Color(0.10f, 0.11f, 0.13f), moto, 0.7f);
            Box("TailBoxStripe", new Vector3(0, 1.06f, -1.13f), new Vector3(0.36f, 0.08f, 0.02f),
                new Color(0.85f, 0.15f, 0.15f), moto, 0.6f, 0.7f);
            var stripe = Box("JacketStripe", new Vector3(0, 1.34f, -0.36f),
                new Vector3(0.40f, 0.09f, 0.05f), new Color(0.85f, 0.88f, 0.90f), moto, 0.6f, 0.35f);
            stripe.transform.localRotation = Quaternion.Euler(16f, 0, 0);
            Box("HelmetStripe", new Vector3(0, 1.99f, -0.05f), new Vector3(0.12f, 0.05f, 0.42f),
                Color.white, moto, 0.8f);
            Sphere("HeadlampGlow", new Vector3(0, 0.98f, 0.80f), new Vector3(0.17f, 0.17f, 0.05f),
                new Color(1f, 0.94f, 0.78f), moto, 0.8f, 1.4f);
            foreach (float z in new[] { -0.72f, 0.72f })
            {
                var disc = Cyl("BrakeDisc", new Vector3(0.075f, 0.34f, z), 0.17f, 0.025f,
                    new Color(0.72f, 0.74f, 0.77f), moto, 0.85f, 0.8f);
                disc.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
        }

        // ---------- hero ----------
        private void BuildHero()
        {
            var heroGo = GameObject.Find("Yasin_XENO_Hero");
            if (heroGo == null) return;
            Transform hero = heroGo.transform;
            Color skin = new Color(0.62f, 0.42f, 0.28f);
            Color black = new Color(0.055f, 0.055f, 0.065f);
            // Jaw/chin volume + cheek shading so the head is not a ball.
            Sphere("Jaw", new Vector3(0, 1.66f, -0.07f), new Vector3(0.34f, 0.30f, 0.36f), skin, hero, 0.25f);
            foreach (float side in new[] { -1f, 1f })
            {
                Sphere("Cheek", new Vector3(side * 0.14f, 1.74f, -0.17f),
                    new Vector3(0.16f, 0.15f, 0.14f), skin * 1.04f, hero, 0.25f);
                // Hair side/back volume over the ears.
                Sphere("HairSide", new Vector3(side * 0.21f, 1.94f, 0.05f),
                    new Vector3(0.16f, 0.34f, 0.40f), new Color(0.04f, 0.035f, 0.035f), hero, 0.2f);
                // Shoulder seam + chest fold shading.
                var seam = Box("ShoulderSeam", new Vector3(side * 0.33f, 1.50f, -0.10f),
                    new Vector3(0.025f, 0.20f, 0.02f), new Color(0.16f, 0.16f, 0.17f), hero);
                seam.transform.localRotation = Quaternion.Euler(0, side * 30f, side * 24f);
            }
            Sphere("HairBack", new Vector3(0, 1.90f, 0.17f), new Vector3(0.46f, 0.42f, 0.24f),
                new Color(0.04f, 0.035f, 0.035f), hero, 0.2f);
            // Ribbed hoodie hem band + waist fold.
            var hem = Cyl("HoodieHem", new Vector3(0, 0.84f, 0), 0.315f, 0.13f,
                new Color(0.085f, 0.085f, 0.095f), hero, 0.35f);
            hem.transform.localScale = new Vector3(0.64f, 0.065f, 0.44f);
            for (int rib = 0; rib < 9; rib++)
                Box("HemRib", new Vector3(-0.24f + rib * 0.06f, 0.84f, -0.225f),
                    new Vector3(0.018f, 0.11f, 0.015f), new Color(0.15f, 0.15f, 0.16f), hero);
            // Fingers + thumb on each hand, watch on the left wrist.
            foreach (float side in new[] { -1f, 1f })
            {
                Transform pivot = hero.Find(side < 0 ? "ArmPivotL" : "ArmPivotR");
                if (pivot == null) continue;
                for (int f = 0; f < 4; f++)
                    Part(PrimitiveType.Capsule, "Finger",
                        new Vector3(side * 0.06f + (f - 1.5f) * 0.035f, -0.93f, -0.03f),
                        new Vector3(0.032f, 0.055f, 0.032f), skin, pivot, 0.3f);
                var thumb = Part(PrimitiveType.Capsule, "Thumb",
                    new Vector3(side * 0.005f, -0.85f, -0.06f),
                    new Vector3(0.034f, 0.05f, 0.034f), skin, pivot, 0.3f);
                thumb.transform.localRotation = Quaternion.Euler(0, 0, side * 38f);
                if (side < 0)
                {
                    var band = Cyl("WatchBand", new Vector3(side * 0.055f, -0.70f, -0.01f), 0.105f, 0.07f,
                        new Color(0.08f, 0.09f, 0.12f), pivot, 0.5f);
                    band.transform.localScale = new Vector3(0.21f, 0.035f, 0.21f);
                    Box("WatchFace", new Vector3(side * 0.055f, -0.70f, -0.115f),
                        new Vector3(0.11f, 0.13f, 0.03f), new Color(0.05f, 0.35f, 0.55f), pivot, 0.9f, 0.8f);
                }
            }
            // Sneaker side stripe + heel tab, cargo knee seams.
            foreach (float side in new[] { -1f, 1f })
            {
                Transform leg = hero.Find(side < 0 ? "LegPivotL" : "LegPivotR");
                if (leg == null) continue;
                var stripe = Box("SneakerStripe", new Vector3(side * 0.13f, -0.80f, -0.12f),
                    new Vector3(0.02f, 0.055f, 0.34f), new Color(0.05f, 0.65f, 0.85f), leg, 0.6f);
                stripe.transform.localRotation = Quaternion.Euler(-16f, 0, 0);
                Box("HeelTab", new Vector3(0, -0.74f, 0.155f), new Vector3(0.10f, 0.10f, 0.03f),
                    new Color(0.08f, 0.08f, 0.09f), leg);
                Box("KneeSeam", new Vector3(0, -0.44f, -0.15f), new Vector3(0.20f, 0.025f, 0.02f),
                    new Color(0.15f, 0.15f, 0.16f), leg);
                Box("CargoFlap", new Vector3(side * 0.16f, -0.20f, -0.05f),
                    new Vector3(0.11f, 0.07f, 0.26f), new Color(0.12f, 0.12f, 0.13f), leg);
            }
            // Small white X emblem on the hood back too.
            Text("X", new Vector3(0, 1.30f, 0.235f), 0.05f, Color.white,
                Quaternion.Euler(0, 180f, 0), hero);
        }

        // ---------- pedestrians ----------
        private void BuildPedestrians()
        {
            Color[] scarfColors = { new Color(0.75f,0.30f,0.25f), new Color(0.25f,0.45f,0.70f),
                new Color(0.85f,0.65f,0.25f), new Color(0.35f,0.60f,0.40f) };
            Color[] umbrellaColors = { new Color(0.15f,0.30f,0.65f), new Color(0.70f,0.18f,0.20f),
                new Color(0.12f,0.45f,0.30f) };
            for (int i = 0; i < 12; i++)
            {
                var npcGo = GameObject.Find("Pedestrian_" + i);
                if (npcGo == null) continue;
                Transform npc = npcGo.transform;
                if (i % 4 == 3) // scarf / muffler ring
                {
                    var scarf = Cyl("Scarf", new Vector3(0, 1.54f, 0), 0.19f, 0.13f,
                        scarfColors[i % scarfColors.Length], npc, 0.25f);
                    scarf.transform.localScale = new Vector3(0.40f, 0.065f, 0.36f);
                    Box("ScarfTail", new Vector3(0.13f, 1.34f, -0.17f), new Vector3(0.13f, 0.34f, 0.035f),
                        scarfColors[i % scarfColors.Length] * 0.92f, npc);
                }
                if (i % 5 == 2) // folded umbrella carried in the left hand
                {
                    Transform arm = npc.Find("ArmPivotL");
                    if (arm != null)
                    {
                        var shaft = Cyl("UmbrellaShaft", new Vector3(-0.10f, -0.95f, 0), 0.022f, 0.85f,
                            new Color(0.30f, 0.22f, 0.15f), arm, 0.5f);
                        shaft.transform.localRotation = Quaternion.Euler(6f, 0, 4f);
                        var canopy = Cyl("FoldedUmbrella", new Vector3(-0.13f, -0.78f, 0.02f), 0.085f, 0.62f,
                            umbrellaColors[i % umbrellaColors.Length], arm, 0.4f);
                        canopy.transform.localRotation = Quaternion.Euler(6f, 0, 4f);
                    }
                }
                if (i % 4 == 0) // phone glowing in the right hand
                {
                    Transform arm = npc.Find("ArmPivotR");
                    if (arm != null)
                    {
                        var phone = Box("Phone", new Vector3(0.09f, -0.80f, -0.10f),
                            new Vector3(0.11f, 0.20f, 0.025f), new Color(0.06f, 0.07f, 0.09f), arm, 0.8f);
                        phone.transform.localRotation = Quaternion.Euler(-24f, 0, 0);
                        var screen = Box("PhoneScreen", new Vector3(0.09f, -0.775f, -0.115f),
                            new Vector3(0.09f, 0.17f, 0.012f), new Color(0.65f, 0.80f, 0.95f), arm, 0.9f, 1.1f);
                        screen.transform.localRotation = Quaternion.Euler(-24f, 0, 0);
                    }
                }
                if (i % 6 == 4) // prayer beads loop in hand
                {
                    Transform arm = npc.Find("ArmPivotR");
                    if (arm != null)
                        for (int b = 0; b < 8; b++)
                        {
                            float a = b / 8f * Mathf.PI * 2f;
                            Sphere("Bead", new Vector3(0.10f + Mathf.Cos(a) * 0.055f,
                                -0.86f + Mathf.Sin(a) * 0.075f, -0.04f),
                                Vector3.one * 0.028f, new Color(0.35f, 0.22f, 0.12f), arm, 0.5f);
                        }
                }
                // Finger hints for everyone.
                foreach (float side in new[] { -1f, 1f })
                {
                    Transform arm = npc.Find(side < 0 ? "ArmPivotL" : "ArmPivotR");
                    if (arm == null) continue;
                    for (int f = 0; f < 4; f++)
                        Part(PrimitiveType.Capsule, "Finger",
                            new Vector3(side * 0.055f + (f - 1.5f) * 0.032f, -0.85f, -0.025f),
                            new Vector3(0.030f, 0.05f, 0.030f),
                            new Color(0.58f, 0.39f, 0.26f), arm, 0.3f);
                }
            }
        }
    }
}
