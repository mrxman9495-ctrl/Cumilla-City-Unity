using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CumillaCity.City
{
    /// <summary>
    /// Realism pass 5 (additive, procedural, original assets only).
    /// Fixes the most visible pass-4 screenshot flaws: mirrored blade
    /// signs, cartoon-white pancake clouds, saturated pennant flags,
    /// bright lollipop tree canopies, dirty zebra paint, floating
    /// vehicles (no contact shadow), flat shopfront bases and a gate
    /// sign too small to read. Plus facade plinth/pilasters, tree
    /// planters, kerb drainage channel and softer warm haze.
    /// Runs after RealismPass4; idempotent; shared cached materials;
    /// modest object count for Mali GPUs. GLES3 / HDR-off safe.
    /// </summary>
    public class RealismPass5 : MonoBehaviour
    {
        private bool _built;
        private int _added;
        private static readonly Dictionary<string, Material> MatCache =
            new Dictionary<string, Material>();

        // ---------- small procedural textures (512, cheap) ----------
        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        private static float Noise(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
            float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed);
            float c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private static float Fbm(float x, float y, int seed)
        {
            return Noise(x, y, seed) * 0.55f
                 + Noise(x * 2.13f, y * 2.13f, seed + 7) * 0.28f
                 + Noise(x * 4.41f, y * 4.41f, seed + 13) * 0.17f;
        }

        private delegate Color TexFunc(float u, float v);

        private static Texture2D MakeTex(string name, int size, TexFunc fn)
        {
            var cols = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                cols[y * size + x] = fn(x / (float)size, y / (float)size);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = "R5_" + name;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 4;
            tex.SetPixels32(cols);
            tex.Apply(true);
            return tex;
        }

        private Texture2D _foliageTex, _blobTex, _paintTex, _stoneTex;

        private void BuildTextures()
        {
            // Darker, less saturated foliage: deep shade gaps, muted
            // sunlit clusters (pass 4 read as bright lime speckles).
            _foliageTex = MakeTex("foliage", 512, (u, v) =>
            {
                float cell = Fbm(u * 18f, v * 18f, 311);
                float leaf = Fbm(u * 48f, v * 48f, 312);
                float lit = Mathf.Clamp01((cell - 0.36f) * 1.8f) * (0.55f + leaf * 0.65f);
                return new Color(0.07f + lit * 0.20f, 0.15f + lit * 0.30f,
                    0.07f + lit * 0.16f, 1f);
            });
            // Soft radial contact-shadow blob (alpha).
            _blobTex = MakeTex("blob", 256, (u, v) =>
            {
                float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a) * 0.52f;
                return new Color(0.02f, 0.02f, 0.025f, a);
            });
            // Cleaner worn paint: light wear only, no dirt blobs.
            _paintTex = MakeTex("paint", 512, (u, v) =>
            {
                float wear = Fbm(u * 6f, v * 6f, 321);
                float speck = Hash((int)(u * 512), (int)(v * 512), 322);
                float g = 0.94f - Mathf.Max(0f, wear - 0.55f) * 0.55f
                        - (speck > 0.992f ? 0.25f : 0f);
                return new Color(g, g, g * 0.97f, 1f);
            });
            // Dark stone plinth tiles.
            _stoneTex = MakeTex("stone", 512, (u, v) =>
            {
                float tx = u * 6f, ty = v * 2f;
                float grout = (Mathf.Abs(tx - Mathf.Round(tx)) < 0.03f ||
                               Mathf.Abs(ty - Mathf.Round(ty)) < 0.06f) ? -0.16f : 0f;
                float n = Fbm(u * 16f, v * 16f, 331);
                float g = 0.34f + grout + (n - 0.5f) * 0.14f;
                return new Color(g, g * 0.98f, g * 0.94f, 1f);
            });
        }

        // ---------- material / part helpers (cached, shared) ----------
        private static void MakeTransparent(Material m)
        {
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 2f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        private static Material Flat(Color color, float smooth = 0.3f,
            float metallic = 0f, float emission = 0f)
        {
            string key = "f|" + color + "|" + smooth + "|" + metallic + "|" + emission;
            Material m;
            if (MatCache.TryGetValue(key, out m)) return m;
            m = new Material(ShaderUtil.Lit) { color = color };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (emission > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * emission);
            }
            if (color.a < 0.99f) MakeTransparent(m);
            MatCache[key] = m;
            return m;
        }

        private static Material Tex(Texture2D tex, Color tint, Vector2 tile,
            float smooth)
        {
            string key = "t|" + tex.name + "|" + tint + "|" + tile + "|" + smooth;
            Material m;
            if (MatCache.TryGetValue(key, out m)) return m;
            m = new Material(ShaderUtil.Lit) { color = tint };
            m.mainTexture = tex;
            m.mainTextureScale = tile;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (tint.a < 0.99f) MakeTransparent(m);
            MatCache[key] = m;
            return m;
        }

        private GameObject Part(PrimitiveType type, string name, Vector3 pos,
            Vector3 scale, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col) Destroy(col);
            _added++;
            return go;
        }

        private GameObject Box(string name, Vector3 pos, Vector3 scale,
            Material mat, Transform parent)
        {
            return Part(PrimitiveType.Cube, name, pos, scale, mat, parent);
        }

        private void Blob(Transform parent, Vector3 localPos, Vector2 size)
        {
            var go = Part(PrimitiveType.Quad, "ContactShadow5", localPos,
                new Vector3(size.x, size.y, 1f),
                Tex(_blobTex, Color.white, Vector2.one, 0.1f), parent);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void Text(string text, Vector3 pos, float size,
            Color color, Quaternion rotation, Transform parent)
        {
            var go = new GameObject("Label5_" + text);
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

        // ---------- lifecycle ----------
        private void Start() { StartCoroutine(WaitAndBuild()); }

        private IEnumerator WaitAndBuild()
        {
            for (int i = 0; i < 900 &&
                 (GameObject.Find("MainRoad") == null ||
                  GameObject.Find("Realism4Details") == null); i++)
                yield return null;
            yield return null;
            BuildNow();
        }

        public void BuildNow()
        {
            if (_built || GameObject.Find("Realism5Details") != null)
            { _built = true; return; }
            _built = true;
            BuildTextures();
            var root = new GameObject("Realism5Details").transform;
            TuneAtmosphere();
            FixBladeSigns(root);
            SoftenSkyProps();
            RestyleTrees(root);
            GroundVehiclesAndPeople(root);
            RefreshRoadPaint(root);
            FacadeDepth(root);
            GatePresence(root);
            StreetClutter(root);
            HeroFaceTune();
            Debug.Log("REALISM5_DONE added=" + _added +
                " objects=" + FindObjectsOfType<GameObject>().Length +
                " materials=" + MatCache.Count);
        }

        // Softer warm haze + less saturated sky so distance melts
        // instead of ending in flat cartoon blue.
        private static void TuneAtmosphere()
        {
            var sunGo = GameObject.Find("Sun");
            if (sunGo != null)
            {
                var sun = sunGo.GetComponent<Light>();
                sun.color = new Color(1f, 0.86f, 0.68f);
                sun.intensity = 1.38f;
                sun.shadowStrength = 0.88f;
            }
            RenderSettings.ambientIntensity = 0.74f;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.60f, 0.80f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.84f, 0.82f, 0.76f);
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 195f;
            if (RenderSettings.skybox != null &&
                RenderSettings.skybox.HasProperty("_Exposure"))
            {
                RenderSettings.skybox.SetFloat("_Exposure", 1.02f);
                RenderSettings.skybox.SetFloat("_AtmosphereThickness", 0.85f);
                RenderSettings.skybox.SetColor("_SkyTint",
                    new Color(0.52f, 0.66f, 0.88f));
            }
        }

        // Blade signs faced +Z, so approaching traffic saw every word
        // mirrored ("Raymond", "SAMSUNG", "HOTEL" in the v8 shot).
        // Turn the front text to face -Z and add a readable back copy.
        private void FixBladeSigns(Transform root)
        {
            string[] blade = { "OPPO", "SAMSUNG", "Raymond", "HOTEL", "CAFE", "PHARMACY" };
            foreach (var tm in FindObjectsOfType<TextMesh>())
            {
                if (!tm.gameObject.name.StartsWith("Label3_")) continue;
                bool isBlade = false;
                foreach (string b in blade) if (tm.text == b) isBlade = true;
                Vector3 p = tm.transform.position;
                if (!isBlade || Mathf.Abs(Mathf.Abs(p.x) - 12.55f) > 0.1f ||
                    Mathf.Abs(p.y - 4.6f) > 0.1f) continue;
                tm.transform.rotation = Quaternion.identity; // readable from -Z
                Text(tm.text, new Vector3(p.x, p.y, p.z + 0.19f), 0.055f,
                    Color.white, Quaternion.Euler(0f, 180f, 0f), root);
            }
        }

        // Clouds: translucent, flatter, no hard white pancake edge.
        // Pennants: muted cloth colours instead of saturated plastic.
        private void SoftenSkyProps()
        {
            var cloudMat = Flat(new Color(0.96f, 0.97f, 1f, 0.34f), 0.05f);
            Color[] muted = { new Color(0.16f, 0.42f, 0.28f),
                new Color(0.62f, 0.22f, 0.20f), new Color(0.78f, 0.62f, 0.26f),
                new Color(0.30f, 0.42f, 0.62f), new Color(0.88f, 0.86f, 0.80f) };
            int pi = 0;
            foreach (var r in FindObjectsOfType<Renderer>())
            {
                if (r.gameObject.name == "Cloud")
                {
                    r.sharedMaterial = cloudMat;
                    r.shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    var s = r.transform.localScale;
                    r.transform.localScale = new Vector3(s.x, s.y * 0.72f, s.z);
                }
                else if (r.gameObject.name == "Pennant")
                {
                    r.sharedMaterial = Flat(muted[pi++ % muted.Length], 0.25f);
                    var s = r.transform.localScale;
                    r.transform.localScale = new Vector3(s.x * 0.85f, s.y * 0.9f, s.z);
                }
            }
        }

        // Darker irregular canopies + planter ring / soil / root flare
        // so trees sit in the footpath instead of floating lollipops.
        private void RestyleTrees(Transform root)
        {
            Color[] tints = { new Color(0.85f, 1.0f, 0.88f),
                new Color(0.72f, 0.92f, 0.76f), new Color(0.95f, 1.05f, 0.90f),
                new Color(0.65f, 0.85f, 0.70f) };
            var rng = new System.Random(5151);
            int ci = 0;
            foreach (var r in FindObjectsOfType<Renderer>())
            {
                string n = r.gameObject.name;
                if (n != "Canopy" && n != "CanopyTop" && n != "CanopyLayer4" &&
                    n != "MedianBush" && n != "BalconyPlant") continue;
                r.sharedMaterial = Tex(_foliageTex, tints[ci++ % tints.Length],
                    new Vector2(3f, 3f), 0.16f);
                if (n == "Canopy" || n == "CanopyLayer4")
                {
                    var s = r.transform.localScale;
                    float j = 0.88f + (float)rng.NextDouble() * 0.28f;
                    r.transform.localScale = new Vector3(s.x * j, s.y * (2f - j) * 0.92f,
                        s.z * (0.9f + (float)rng.NextDouble() * 0.25f));
                    r.transform.localRotation = Quaternion.Euler(
                        (float)rng.NextDouble() * 24f - 12f,
                        (float)rng.NextDouble() * 180f,
                        (float)rng.NextDouble() * 24f - 12f);
                }
            }
            var soil = Flat(new Color(0.16f, 0.12f, 0.09f), 0.15f);
            var ring = Tex(_stoneTex, new Color(1.5f, 1.45f, 1.35f),
                new Vector2(6f, 1f), 0.3f);
            var bark = Flat(new Color(0.30f, 0.23f, 0.17f), 0.2f);
            for (int i = 0; i < 14; i++)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * 12.6f;
                    float z = -20f + i * 10f + (side > 0 ? 5f : 0f);
                    Part(PrimitiveType.Cylinder, "TreePlanter5",
                        new Vector3(x, 0.30f, z), new Vector3(1.7f, 0.16f, 1.7f),
                        ring, root);
                    Part(PrimitiveType.Cylinder, "TreeSoil5",
                        new Vector3(x, 0.39f, z), new Vector3(1.45f, 0.05f, 1.45f),
                        soil, root);
                    Part(PrimitiveType.Cylinder, "RootFlare5",
                        new Vector3(x, 0.55f, z), new Vector3(0.62f, 0.35f, 0.62f),
                        bark, root);
                    Blob(root, new Vector3(x + 0.7f, 0.27f, z + 0.5f),
                        new Vector2(4.6f, 4.6f));
                }
            }
        }

        // Contact shadows parented to movers so nothing floats.
        private void GroundVehiclesAndPeople(Transform root)
        {
            var sizes = new Dictionary<string, Vector2>
            {
                { "BlackSedan", new Vector2(2.5f, 5.4f) },
                { "WhiteCar", new Vector2(2.5f, 5.3f) },
                { "OncomingCar", new Vector2(2.5f, 5.4f) },
                { "GreenCNG", new Vector2(2.0f, 3.4f) },
                { "GreenCNG2", new Vector2(2.0f, 3.4f) },
                { "OncomingCNG", new Vector2(2.0f, 3.4f) },
                { "RedBus", new Vector2(3.2f, 9.8f) },
                { "OncomingBus", new Vector2(3.2f, 9.8f) },
                { "OncomingTruck", new Vector2(3.1f, 8.3f) },
                { "Motorcycle", new Vector2(1.0f, 2.5f) },
                { "Motorcycle2", new Vector2(1.0f, 2.5f) },
                { "OncomingBike", new Vector2(1.0f, 2.5f) },
                { "Rickshaw", new Vector2(1.8f, 3.3f) },
                { "OncomingRickshaw", new Vector2(1.8f, 3.3f) },
            };
            foreach (var kv in sizes)
            {
                var go = GameObject.Find(kv.Key);
                if (go != null)
                    Blob(go.transform, new Vector3(0.18f, 0.03f, 0f), kv.Value);
            }
            var hero = GameObject.Find("Yasin_XENO_Hero");
            if (hero != null)
                Blob(hero.transform, new Vector3(0.10f, 0.02f, 0.06f),
                    new Vector2(1.15f, 1.15f));
            for (int i = 0; i < 12; i++)
            {
                var ped = GameObject.Find("Pedestrian_" + i);
                if (ped != null)
                    Blob(ped.transform, new Vector3(0.08f, 0.02f, 0.05f),
                        new Vector2(0.95f, 0.95f));
            }
            var cart = GameObject.Find("FruitCart");
            if (cart != null)
                Blob(root, new Vector3(-11.3f, 0.27f, 4.3f), new Vector2(3.6f, 2.6f));
        }

        // Cleaner zebra overlay, kerb drainage channel, patched tar
        // seams and a worn centre line near the crossing.
        private void RefreshRoadPaint(Transform root)
        {
            var paint = Tex(_paintTex, Color.white, Vector2.one, 0.38f);
            for (int i = 0; i < 7; i++)
                Box("Zebra5", new Vector3(-5.4f + i * 1.8f, 0.045f, -4f),
                    new Vector3(0.94f, 0.015f, 3.05f), paint, root);
            // Stop line before the crossing.
            Box("StopLine5", new Vector3(-3.6f, 0.045f, -6.4f),
                new Vector3(6.4f, 0.015f, 0.42f), paint, root);
            var channel = Flat(new Color(0.10f, 0.105f, 0.11f), 0.55f);
            foreach (float side in new[] { -1f, 1f })
                Box("DrainChannel5", new Vector3(side * 7.02f, 0.028f, 45f),
                    new Vector3(0.34f, 0.02f, 148f), channel, root);
            // Tar patch seams across lanes (thin dark strips).
            var tar = Flat(new Color(0.13f, 0.135f, 0.14f), 0.5f);
            var rng = new System.Random(606);
            for (int i = 0; i < 9; i++)
            {
                float z = -12f + i * 15f + (float)rng.NextDouble() * 5f;
                Box("TarSeam5", new Vector3(-3.4f, 0.032f, z),
                    new Vector3(7.2f, 0.012f, 0.16f), tar, root);
                if (i % 2 == 0)
                    Box("TarPatch5", new Vector3(2.2f, 0.030f, z + 6f),
                        new Vector3(2.6f, 0.012f, 3.4f), tar, root);
            }
            // Kerb ramps at the crossing.
            var rampMat = Tex(_stoneTex, new Color(1.7f, 1.65f, 1.55f),
                new Vector2(2f, 1f), 0.3f);
            foreach (float side in new[] { -1f, 1f })
            {
                var ramp = Box("KerbRamp5", new Vector3(side * 7.55f, 0.13f, -4f),
                    new Vector3(0.85f, 0.06f, 2.6f), rampMat, root);
                ramp.transform.localRotation = Quaternion.Euler(0f, 0f, side * -16f);
            }
        }

        // Ground-floor stone plinth, pilasters between shops, cornice
        // shadow line and signboard top light bars: facade depth.
        private void FacadeDepth(Transform root)
        {
            var plinth = Tex(_stoneTex, Color.white, new Vector2(10f, 1f), 0.35f);
            var pilaster = Flat(new Color(0.62f, 0.58f, 0.52f), 0.28f);
            var shadowLine = Flat(new Color(0.30f, 0.28f, 0.25f), 0.25f);
            var lightBar = Flat(new Color(1f, 0.88f, 0.66f), 0.4f, 0f, 0.8f);
            for (int i = 0; i < 12; i++)
            {
                float height = 10f + (i % 4) * 3.5f;
                foreach (int side in new[] { -1, 1 })
                {
                    float z = -18f + i * 11f + (side > 0 ? 5f : 0f);
                    Box("Plinth5", new Vector3(side * 13.40f, 0.42f, z),
                        new Vector3(0.22f, 0.62f, 10.1f), plinth, root);
                    foreach (float dz in new[] { -5.05f, 5.05f })
                        Box("Pilaster5", new Vector3(side * 13.38f, height * 0.5f, z + dz),
                            new Vector3(0.30f, height, 0.55f), pilaster, root);
                    Box("CorniceShadow5", new Vector3(side * 13.42f, height - 0.18f, z),
                        new Vector3(0.20f, 0.30f, 10.1f), shadowLine, root);
                    if (i < 6)
                        Box("SignLightBar5", new Vector3(side * 13.05f, 3.80f, z),
                            new Vector3(0.10f, 0.07f, 7.3f), lightBar, root);
                }
            }
        }

        // Gate: readable sign, green/white trim, pillar caps + lamps.
        private void GatePresence(Transform root)
        {
            foreach (var tm in FindObjectsOfType<TextMesh>())
            {
                if (tm.text != null && tm.text.Contains("CUMILLA") &&
                    tm.transform.position.z > 65f)
                    tm.characterSize = 0.21f;
            }
            var green = Flat(new Color(0.05f, 0.42f, 0.26f), 0.4f);
            var white = Flat(new Color(0.92f, 0.92f, 0.90f), 0.4f);
            var red = Flat(new Color(0.72f, 0.14f, 0.16f), 0.4f);
            Box("GateTrimTop5", new Vector3(0f, 10.68f, 71.25f),
                new Vector3(19.2f, 0.28f, 0.22f), green, root);
            Box("GateTrimBottom5", new Vector3(0f, 7.95f, 71.25f),
                new Vector3(19.2f, 0.22f, 0.22f), white, root);
            Box("GateTrimRed5", new Vector3(0f, 8.22f, 71.25f),
                new Vector3(19.2f, 0.10f, 0.22f), red, root);
            var lamp = Flat(new Color(1f, 0.90f, 0.70f), 0.5f, 0f, 1.2f);
            foreach (float side in new[] { -1f, 1f })
            {
                Box("GateCap5", new Vector3(side * 8.5f, 9.15f, 72f),
                    new Vector3(2.1f, 0.35f, 2.1f), green, root);
                Part(PrimitiveType.Sphere, "GateLamp5",
                    new Vector3(side * 8.5f, 9.62f, 72f),
                    new Vector3(0.55f, 0.55f, 0.55f), lamp, root);
                Box("GatePlinth5", new Vector3(side * 8.5f, 0.45f, 72f),
                    new Vector3(2.2f, 0.9f, 2.2f),
                    Tex(_stoneTex, Color.white, new Vector2(3f, 1f), 0.35f), root);
            }
        }

        // Foreground clutter: bollards with reflective bands, crates,
        // tea stools and a parked bicycle silhouette near the shops.
        private void StreetClutter(Transform root)
        {
            var steel = Flat(new Color(0.22f, 0.24f, 0.27f), 0.55f, 0.6f);
            var band = Flat(new Color(0.92f, 0.80f, 0.25f), 0.5f, 0f, 0.35f);
            for (int i = 0; i < 8; i++)
            {
                float z = -10f + i * 11f;
                foreach (float side in new[] { -1f, 1f })
                {
                    Part(PrimitiveType.Cylinder, "Bollard5",
                        new Vector3(side * 7.95f, 0.62f, z),
                        new Vector3(0.22f, 0.75f, 0.22f), steel, root);
                    Part(PrimitiveType.Cylinder, "BollardBand5",
                        new Vector3(side * 7.95f, 0.88f, z),
                        new Vector3(0.235f, 0.12f, 0.235f), band, root);
                }
            }
            var crate = Flat(new Color(0.48f, 0.36f, 0.24f), 0.3f);
            var crate2 = Flat(new Color(0.20f, 0.38f, 0.55f), 0.35f);
            float[,] crates = { { -12.2f, 13.5f }, { 12.3f, 24f }, { -12.4f, 36f } };
            for (int i = 0; i < crates.GetLength(0); i++)
            {
                for (int c = 0; c < 3; c++)
                {
                    var b = Box("Crate5", new Vector3(crates[i, 0],
                        0.48f + c * 0.46f, crates[i, 1] + (c % 2) * 0.15f),
                        new Vector3(0.78f, 0.44f, 0.62f),
                        c == 1 ? crate2 : crate, root);
                    b.transform.localRotation = Quaternion.Euler(0f, c * 9f - 6f, 0f);
                }
                Blob(root, new Vector3(crates[i, 0], 0.27f, crates[i, 1]),
                    new Vector2(1.5f, 1.3f));
            }
            // Tea-stall stools + table (left, near CHA STALL z=8.6).
            var stool = Flat(new Color(0.65f, 0.20f, 0.18f), 0.4f);
            foreach (float dz in new[] { -1.1f, 0f, 1.1f })
                Part(PrimitiveType.Cylinder, "TeaStool5",
                    new Vector3(-11.6f, 0.48f, 8.6f + dz),
                    new Vector3(0.42f, 0.45f, 0.42f), stool, root);
            Box("TeaTable5", new Vector3(-12.2f, 0.78f, 8.6f),
                new Vector3(0.8f, 0.06f, 2.4f),
                Flat(new Color(0.55f, 0.44f, 0.32f), 0.35f), root);
        }

        // Smaller eye-whites / thinner brows: less cartoon face.
        private void HeroFaceTune()
        {
            var hero = GameObject.Find("Yasin_XENO_Hero");
            if (hero == null) return;
            foreach (var t in hero.GetComponentsInChildren<Transform>())
            {
                if (t.name == "EyeWhite")
                    t.localScale = new Vector3(0.058f, 0.045f, 0.022f);
                else if (t.name == "Eyebrow")
                    t.localScale = new Vector3(0.10f, 0.016f, 0.018f);
            }
        }
    }
}
