using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CumillaCity.City
{
    /// <summary>
    /// Realism pass 6 — target-screen composition pass.
    /// Rebuilds the spawn street to match the user's reference as closely
    /// as procedural Unity allows: hero from behind (XENO hoodie) on a
    /// tiled footpath, black/white kerb, median hedge + railing, OPPO /
    /// SAMSUNG shops, heritage billboard, fruit cart, panjabi pedestrians,
    /// black sedan / green CNG / motorcycle / red bus staged in frame,
    /// and a readable কুমিল্লা / CUMILLA gate (embedded Noto Sans Bengali,
    /// SIL OFL). Removes cartoon pennants / pancake clouds / duplicate
    /// floating signs. Additive; GLES3 safe; shared materials.
    /// </summary>
    public class RealismPass6 : MonoBehaviour
    {
        private bool _built;
        private int _added;
        private static readonly Dictionary<string, Material> Cache =
            new Dictionary<string, Material>();
        private Font _bangla;
        private Texture2D _asphalt, _tiles, _plaster, _foliage, _billboard;

        private static float Hash(int x, int y, int s)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + s * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }
        private static float Noise(float x, float y, int s)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            return Mathf.Lerp(
                Mathf.Lerp(Hash(xi, yi, s), Hash(xi + 1, yi, s), u),
                Mathf.Lerp(Hash(xi, yi + 1, s), Hash(xi + 1, yi + 1, s), u), v);
        }
        private static float Fbm(float x, float y, int s)
        {
            return Noise(x, y, s) * .55f + Noise(x * 2.17f, y * 2.17f, s + 7) * .28f
                 + Noise(x * 4.53f, y * 4.53f, s + 13) * .17f;
        }
        private delegate Color Fn(float u, float v);
        private static Texture2D Tex(string n, int size, Fn fn, bool repeat = true)
        {
            var c = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                c[y * size + x] = fn(x / (float)size, y / (float)size);
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "R6_" + n,
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            t.SetPixels32(c); t.Apply(true);
            return t;
        }

        private void BuildTextures()
        {
            _asphalt = Tex("asphalt", 1024, (u, v) =>
            {
                float agg = Hash((int)(u * 1024), (int)(v * 1024), 61);
                float patch = Fbm(u * 5, v * 5, 62);
                float crack = Mathf.Abs(Fbm(u * 9, v * 9, 63) - .5f) < .012f ? -.045f : 0f;
                float g = .205f + (patch - .5f) * .075f + (agg - .5f) * .11f + crack;
                return new Color(g, g * 1.01f, g * 1.05f);
            });
            _tiles = Tex("tiles", 1024, (u, v) =>
            {
                float tx = u * 4, ty = v * 4;
                float grout = (Mathf.Abs(tx - Mathf.Round(tx)) < .025f ||
                               Mathf.Abs(ty - Mathf.Round(ty)) < .025f) ? -.20f : 0f;
                float cell = Hash((int)tx, (int)ty, 71);
                float n = Fbm(u * 22, v * 22, 72);
                float speck = Hash((int)(u * 1024), (int)(v * 1024), 73);
                float g = .66f + (cell - .5f) * .10f + (n - .5f) * .12f
                        + (speck - .5f) * .06f + grout;
                return new Color(g, g * .955f, g * .875f);
            });
            _plaster = Tex("plaster", 512, (u, v) =>
            {
                float n = Fbm(u * 14, v * 14, 81);
                float streak = Fbm(u * 60, v * 3, 82);
                float g = .94f + (n - .5f) * .16f - Mathf.Max(0, streak - .62f) * .35f;
                return new Color(g, g * .985f, g * .95f);
            });
            _foliage = Tex("foliage", 512, (u, v) =>
            {
                float cell = Fbm(u * 20, v * 20, 91);
                float leaf = Fbm(u * 64, v * 64, 92);
                float lit = Mathf.Clamp01((cell - .34f) * 1.9f) * (.5f + leaf * .7f);
                return new Color(.055f + lit * .17f, .13f + lit * .27f, .06f + lit * .13f);
            });
            // Heritage billboard art: sky, red-brick domed building, lawn.
            _billboard = Tex("billboard", 1024, (u, v) =>
            {
                Color sky = Color.Lerp(new Color(.78f, .88f, .97f),
                    new Color(.45f, .68f, .92f), v);
                if (v < .16f) return Color.Lerp(new Color(.25f, .45f, .22f),
                    new Color(.42f, .60f, .30f), v * 4f);
                float bx = Mathf.Abs(u - .30f);
                bool body = bx < .24f && v > .16f && v < .58f;
                bool dome = Mathf.Pow((u - .30f) / .11f, 2) +
                            Mathf.Pow((v - .66f) / .16f, 2) < 1f && v > .54f;
                bool tower = (Mathf.Abs(u - .10f) < .035f || Mathf.Abs(u - .50f) < .035f)
                             && v > .16f && v < .72f;
                if (body || dome || tower)
                {
                    float brick = .85f + (Hash((int)(u * 512), (int)(v * 512), 99) - .5f) * .15f;
                    bool win = Mathf.Abs(((u * 18f) % 1f) - .5f) < .16f &&
                               Mathf.Abs(((v * 9f) % 1f) - .5f) < .22f && body;
                    return win ? new Color(.18f, .22f, .30f)
                        : new Color(.62f * brick, .30f * brick, .22f * brick);
                }
                if (u > .58f && v > .30f && v < .92f) return new Color(.96f, .97f, .98f);
                return sky;
            }, false);
        }

        private static Material Flat(Color c, float smooth = .3f, float metal = 0f,
            float emission = 0f)
        {
            string k = "f" + c + smooth + metal + emission;
            Material m;
            if (Cache.TryGetValue(k, out m)) return m;
            m = new Material(ShaderUtil.Lit) { color = c };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (emission > 0 && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            Cache[k] = m; return m;
        }
        private static Material TMat(Texture2D t, Color tint, Vector2 tile, float smooth)
        {
            string k = "t" + t.name + tint + tile + smooth;
            Material m;
            if (Cache.TryGetValue(k, out m)) return m;
            m = new Material(ShaderUtil.Lit) { color = tint, mainTexture = t };
            m.mainTextureScale = tile;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            Cache[k] = m; return m;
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
        private GameObject Box(string n, Vector3 p, Vector3 s, Material m, Transform parent)
        { return Part(PrimitiveType.Cube, n, p, s, m, parent); }

        private void Label(string text, Vector3 pos, float size, Color color,
            Quaternion rot, Transform parent, bool bangla = false)
        {
            var go = new GameObject("Label6_" + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 128;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            if (bangla && _bangla != null)
            {
                tm.font = _bangla;
                var r = go.GetComponent<MeshRenderer>();
                if (r != null) r.sharedMaterial = _bangla.material;
            }
        }

        private void Start() { StartCoroutine(Wait()); }
        private IEnumerator Wait()
        {
            for (int i = 0; i < 900 && GameObject.Find("Realism5Details") == null; i++)
                yield return null;
            yield return null;
            BuildNow();
        }

        public void BuildNow()
        {
            if (_built || GameObject.Find("Realism6Details") != null)
            { _built = true; return; }
            _built = true;
            _bangla = Resources.Load<Font>("Fonts/NotoSansBengali-Bold");
            BuildTextures();
            var root = new GameObject("Realism6Details").transform;
            CleanupCartoon();
            Lighting();
            RoadAndFootpath(root);
            Gate(root);
            ShopsAndBillboard(root);
            Trees(root);
            FruitCartDetail(root);
            PanjabiPedestrians(root);
            StageVehicles();
            HeroTargetPose();
            StartCoroutine(LateCleanup());
            Debug.Log("REALISM6_DONE added=" + _added + " banglaFont=" +
                (_bangla != null) + " objects=" +
                FindObjectsOfType<GameObject>().Length);
        }

        private IEnumerator LateCleanup()
        {
            yield return new WaitForSeconds(1.5f);
            CleanupCartoon();
            var hero = GameObject.Find("Yasin_XENO_Hero");
            if (hero != null)
                foreach (var t in hero.GetComponentsInChildren<Transform>())
                    if (t.name.StartsWith("ContactShadow"))
                        t.gameObject.SetActive(false);
        }

        private void CleanupCartoon()
        {
            foreach (var go in FindObjectsOfType<GameObject>())
            {
                if (go.name == "Pennant" || go.name == "Cloud" ||
                    go.name.StartsWith("Bollard") ||
                    go.name.StartsWith("Skyline") ||
                    go.name.StartsWith("Tactile") ||
                    go.name.StartsWith("Cone"))
                    go.SetActive(false);
            }
            // Duplicate floating blade signs from pass 3 read as clutter.
            foreach (var tm in FindObjectsOfType<TextMesh>())
            {
                // Only pass-6 signs + hero logo stay: earlier passes left
                // duplicate floating labels all over the street.
                if (!tm.gameObject.name.StartsWith("Label6_") &&
                    tm.gameObject.name != "XENO_Logo")
                    tm.gameObject.SetActive(false);
            }
        }

        private void Lighting()
        {
            var sunGo = GameObject.Find("Sun");
            if (sunGo != null)
            {
                var sun = sunGo.GetComponent<Light>();
                sun.color = new Color(1f, .93f, .82f);
                sun.intensity = 1.55f;
                sun.shadowStrength = .92f;
                sunGo.transform.rotation = Quaternion.Euler(52f, -38f, 0f);
            }
            RenderSettings.ambientMode =
                UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.55f, .68f, .90f);
            RenderSettings.ambientEquatorColor = new Color(.62f, .60f, .52f);
            RenderSettings.ambientGroundColor = new Color(.38f, .34f, .28f);
            RenderSettings.ambientIntensity = .85f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.78f, .85f, .93f);
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 240f;
            if (RenderSettings.skybox != null &&
                RenderSettings.skybox.HasProperty("_Exposure"))
            {
                RenderSettings.skybox.SetFloat("_Exposure", 1.12f);
                RenderSettings.skybox.SetFloat("_AtmosphereThickness", .72f);
                RenderSettings.skybox.SetColor("_SkyTint",
                    new Color(.42f, .62f, .92f));
                RenderSettings.skybox.SetColor("_GroundColor",
                    new Color(.45f, .44f, .40f));
            }
            QualitySettings.shadowDistance = 130f;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.antiAliasing = 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        }

        private void RoadAndFootpath(Transform root)
        {
            // Fresh asphalt + tiled footpath overlays (target surfaces).
            Box("Asphalt6", new Vector3(0, .035f, 40), new Vector3(15f, .03f, 150f),
                TMat(_asphalt, Color.white, new Vector2(5f, 50f), .42f), root);
            foreach (float side in new[] { -1f, 1f })
                Box("FootpathTiles6", new Vector3(side * 10.5f, .245f, 40),
                    new Vector3(6f, .03f, 150f),
                    TMat(_tiles, new Color(.80f,.79f,.76f), new Vector2(3f, 75f), .30f), root);
            // Lane dashes + edge lines over the new asphalt.
            var paint = Flat(new Color(.88f, .88f, .85f), .4f);
            for (int i = 0; i < 34; i++)
            {
                float z = -22f + i * 4.2f;
                Box("LaneDash6", new Vector3(-1.9f, .058f, z),
                    new Vector3(.17f, .012f, 2.1f), paint, root);
                Box("LaneDash6", new Vector3(2.6f, .058f, z + 2.1f),
                    new Vector3(.17f, .012f, 2.1f), paint, root);
            }
            foreach (float x in new[] { -6.95f, 6.95f })
                Box("EdgeLine6", new Vector3(x, .058f, 40),
                    new Vector3(.16f, .012f, 150f), paint, root);
            // Black/white kerb blocks both footpaths + median (target).
            var kb = Flat(new Color(.07f, .075f, .085f), .35f);
            var kw = Flat(new Color(.90f, .90f, .88f), .35f);
            for (int i = 0; i < 62; i++)
            {
                float z = -24f + i * 2.2f;
                Material m = i % 2 == 0 ? kb : kw;
                foreach (float x in new[] { -7.38f, 7.38f, 4.08f, 5.52f })
                    Box("Kerb6", new Vector3(x, .17f, z),
                        new Vector3(.34f, .34f, 2.18f), m, root);
            }
            // Median hedge (dark, textured) + steel railing like target.
            var hedge = TMat(_foliage, new Color(.9f, 1f, .9f),
                new Vector2(2f, 8f), .15f);
            var steel = Flat(new Color(.30f, .33f, .36f), .6f, .7f);
            for (int i = 0; i < 30; i++)
            {
                float z = -20f + i * 4.4f;
                var h = Part(PrimitiveType.Sphere, "MedianHedge6",
                    new Vector3(4.8f, .78f, z), new Vector3(1.15f, .68f, 4.3f),
                    hedge, root);
                h.transform.localRotation = Quaternion.Euler(0, i * 37f % 40f, 0);
                Box("MedianRailPost6", new Vector3(4.02f, .85f, z),
                    new Vector3(.07f, 1.1f, .07f), steel, root);
            }
            Box("MedianRailTop6", new Vector3(4.02f, 1.38f, 42),
                new Vector3(.06f, .07f, 132f), steel, root);
            Box("MedianRailMid6", new Vector3(4.02f, .95f, 42),
                new Vector3(.05f, .05f, 132f), steel, root);
        }

        private void Gate(Transform root)
        {
            var old = GameObject.Find("CumillaGate");
            if (old != null) old.SetActive(false);
            foreach (var tm in FindObjectsOfType<TextMesh>())
                if (tm.text != null && tm.text.Contains("CUMILLA") &&
                    tm.transform.position.z > 65f)
                    tm.gameObject.SetActive(false);
            float gz = 44f;
            var stone = TMat(_plaster, new Color(.82f, .80f, .74f),
                new Vector2(2f, 6f), .3f);
            var dark = Flat(new Color(.09f, .11f, .14f), .45f);
            var trim = Flat(new Color(.85f, .84f, .80f), .4f);
            foreach (float side in new[] { -1f, 1f })
            {
                Box("GatePillar6", new Vector3(side * 8.6f, 4.1f, gz),
                    new Vector3(1.7f, 8.2f, 1.7f), stone, root);
                Box("GatePillarCap6", new Vector3(side * 8.6f, 8.35f, gz),
                    new Vector3(2.15f, .35f, 2.15f), trim, root);
                Box("GatePillarBase6", new Vector3(side * 8.6f, .5f, gz),
                    new Vector3(2.2f, 1f, 2.2f), stone, root);
                // Vertical groove lines on pillars.
                Box("GateGroove6", new Vector3(side * 8.6f, 4.6f, gz - .87f),
                    new Vector3(.18f, 8.4f, .04f),
                    Flat(new Color(.55f, .53f, .48f), .35f), root);
            }
            Box("GateBeam6", new Vector3(0, 8.55f, gz),
                new Vector3(19.4f, 3.1f, 1.5f), dark, root);
            Box("GateBeamTrim6", new Vector3(0, 10.18f, gz),
                new Vector3(19.6f, .18f, 1.65f), trim, root);
            // Emblem: green disc + red centre (flag colours).
            var emblem = Part(PrimitiveType.Cylinder, "GateEmblem6",
                new Vector3(-6.4f, 8.9f, gz - .82f), new Vector3(1.15f, .08f, 1.15f),
                Flat(new Color(.02f, .42f, .24f), .4f), root);
            emblem.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            var centre = Part(PrimitiveType.Cylinder, "GateEmblemRed6",
                new Vector3(-6.4f, 8.9f, gz - .88f), new Vector3(.62f, .08f, .62f),
                Flat(new Color(.72f, .12f, .16f), .4f), root);
            centre.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Label("কুমিল্লা", new Vector3(.6f, 9.30f, gz - .82f), .13f,
                Color.white, Quaternion.identity, root, true);
            Label("CUMILLA", new Vector3(.6f, 8.25f, gz - .82f), .09f,
                Color.white, Quaternion.identity, root);
        }

        private void ShopsAndBillboard(Transform root)
        {
            // Plaster texture on shop buildings.
            foreach (var r in FindObjectsOfType<Renderer>())
            {
                if (r.gameObject.name == "ShopBuildingL" ||
                    r.gameObject.name == "ShopBuildingR")
                {
                    Color tint = r.sharedMaterial != null
                        ? r.sharedMaterial.color : Color.white;
                    r.sharedMaterial = TMat(_plaster, tint,
                        new Vector2(4f, 4f), .28f);
                }
                if (r.gameObject.name == "Window")
                    r.sharedMaterial = Flat(new Color(.16f, .30f, .44f), .92f, .35f);
            }
            // Target OPPO (green) + SAMSUNG (blue) on the left, in frame.
            Sign(root, "OPPO", new Vector3(-13.25f, 3.4f, 21f),
                new Color(.02f, .62f, .30f));
            Sign(root, "SAMSUNG", new Vector3(-13.25f, 3.4f, 29.5f),
                new Color(.05f, .22f, .72f));
            Sign(root, "Raymond", new Vector3(13.25f, 3.25f, 20f),
                new Color(.78f, .06f, .10f));
            // Heritage billboard with painted art, left side like target.
            var frame = Flat(new Color(.22f, .24f, .27f), .5f, .5f);
            Box("BillboardFrame6", new Vector3(-14.6f, 8.6f, 30f),
                new Vector3(.35f, 4.9f, 12.6f), frame, root);
            Box("BillboardArt6", new Vector3(-14.35f, 8.6f, 30f),
                new Vector3(.18f, 4.5f, 12.2f),
                TMat(_billboard, Color.white, Vector2.one, .35f), root);
            foreach (float dz in new[] { -4.5f, 4.5f })
                Box("BillboardPost6", new Vector3(-14.8f, 3.1f, 30f + dz),
                    new Vector3(.3f, 6.2f, .3f), frame, root);
            Label("Cumilla", new Vector3(-14.30f, 9.55f, 33.6f), .17f,
                new Color(.07f, .14f, .26f), Quaternion.Euler(0, -90f, 0), root);
            Label("A City of Heritage", new Vector3(-14.30f, 8.45f, 33.6f), .085f,
                new Color(.07f, .14f, .26f), Quaternion.Euler(0, -90f, 0), root);
            // Mobile tower lattice hint behind billboard (target).
            var towerMat = Flat(new Color(.42f, .30f, .28f), .5f, .5f);
            for (int i = 0; i < 7; i++)
            {
                float y = 8f + i * 3.4f, w = 2.6f - i * .28f;
                Box("TowerRing6", new Vector3(-26f, y, 52f),
                    new Vector3(w, .16f, w), towerMat, root);
            }
            Box("TowerMast6", new Vector3(-26f, 17f, 52f),
                new Vector3(.28f, 34f, .28f), towerMat, root);
        }

        private void Sign(Transform root, string text, Vector3 pos, Color bg)
        {
            Box("Sign6_" + text, pos, new Vector3(.32f, 1.25f, 7.6f),
                Flat(bg, .38f), root);
            float x = pos.x < 0 ? pos.x + .20f : pos.x - .20f;
            Label(text, new Vector3(x, pos.y, pos.z), .13f, Color.white,
                Quaternion.Euler(0, pos.x < 0 ? -90f : 90f, 0), root);
        }

        private void Trees(Transform root)
        {
            var rng = new System.Random(6606);
            foreach (var r in FindObjectsOfType<Renderer>())
            {
                string n = r.gameObject.name;
                if (n == "Canopy" || n == "CanopyTop" || n == "CanopyLayer4")
                {
                    r.sharedMaterial = TMat(_foliage,
                        new Color(.92f, 1.02f, .92f), new Vector2(3f, 3f), .14f);
                    var s = r.transform.localScale;
                    r.transform.localScale = new Vector3(s.x * .74f, s.y * .72f, s.z * .74f);
                }
            }
            // Leaf-card detail + dappled shadow blobs near spawn trees.
            var leaf = TMat(_foliage, Color.white, new Vector2(2f, 2f), .12f);
            for (int i = 0; i < 10; i++)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * 12.6f, z = -16f + i * 9f + (side > 0 ? 4.5f : 0f);
                    for (int c = 0; c < 7; c++)
                    {
                        float a = (float)rng.NextDouble() * 6.283f;
                        float rad = 1.1f + (float)rng.NextDouble() * 1.5f;
                        var card = Part(PrimitiveType.Quad, "LeafCard6",
                            new Vector3(x + Mathf.Cos(a) * rad,
                                5.1f + (float)rng.NextDouble() * 1.9f,
                                z + Mathf.Sin(a) * rad),
                            new Vector3(1.7f, 1.3f, 1f), leaf, root);
                        card.transform.localRotation = Quaternion.Euler(
                            (float)rng.NextDouble() * 50f - 25f,
                            (float)rng.NextDouble() * 180f, 0f);
                        card.GetComponent<Renderer>().shadowCastingMode =
                            UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                    }
                }
            }
        }

        private void FruitCartDetail(Transform root)
        {
            var cart = GameObject.Find("FruitCart");
            if (cart == null) return;
            cart.transform.position = new Vector3(-11.6f, .25f, 5.5f);
            // Red/yellow umbrella segments around the rim.
            var red = Flat(new Color(.85f, .16f, .12f), .45f);
            var yellow = Flat(new Color(.96f, .72f, .12f), .45f);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * 6.283f;
                var seg = Box("UmbrellaSeg6",
                    new Vector3(-11.6f + Mathf.Cos(a) * 1.85f, 4.02f,
                        5.5f + Mathf.Sin(a) * 1.85f),
                    new Vector3(.95f, .07f, .62f), i % 2 == 0 ? red : yellow, root);
                seg.transform.localRotation = Quaternion.Euler(0, -a * 57.3f, 12f);
            }
            // Green mango piles.
            var mango = Flat(new Color(.55f, .70f, .28f), .35f);
            var mango2 = Flat(new Color(.72f, .78f, .35f), .35f);
            for (int i = 0; i < 26; i++)
            {
                float px = -12.7f + (i % 7) * .38f;
                float pz = 4.9f + (i / 7) * .42f;
                Part(PrimitiveType.Sphere, "Mango6",
                    new Vector3(px, 1.95f + (i % 3) * .07f, pz),
                    new Vector3(.34f, .30f, .34f), i % 2 == 0 ? mango : mango2, root);
            }
            // Vendor behind cart.
            Person(root, new Vector3(-12.9f, .25f, 5.5f), 90f,
                new Color(.45f, .38f, .30f), new Color(.55f, .36f, .24f), false);
        }

        private void Person(Transform root, Vector3 pos, float yaw, Color cloth,
            Color skin, bool cap)
        {
            var p = new GameObject("Panjabi6").transform;
            p.SetParent(root, false);
            p.localPosition = pos;
            p.localRotation = Quaternion.Euler(0, yaw, 0);
            var clothMat = TMat(_plaster, cloth, new Vector2(2f, 3f), .5f);
            var skinMat = Flat(skin, .45f);
            // Long panjabi body (tapered look via two capsules), pajama legs
            // in stride, arms swinging, head + hair/cap + beard.
            Part(PrimitiveType.Capsule, "PanjabiBody", new Vector3(0, 1.08f, 0),
                new Vector3(.52f, .62f, .38f), clothMat, p);
            Part(PrimitiveType.Cylinder, "PanjabiSkirt", new Vector3(0, .62f, 0),
                new Vector3(.56f, .42f, .42f), clothMat, p);
            foreach (float side in new[] { -1f, 1f })
            {
                var leg = Part(PrimitiveType.Capsule, "PajamaLeg",
                    new Vector3(side * .15f, .38f, side * .14f),
                    new Vector3(.20f, .38f, .20f),
                    Flat(new Color(.92f, .90f, .84f), .5f), p);
                leg.transform.localRotation = Quaternion.Euler(side * 16f, 0, 0);
                Part(PrimitiveType.Cube, "Sandal",
                    new Vector3(side * .15f, .045f, side * .30f - .06f),
                    new Vector3(.17f, .05f, .34f),
                    Flat(new Color(.30f, .20f, .13f), .5f), p);
                var arm = Part(PrimitiveType.Capsule, "Arm6",
                    new Vector3(side * .34f, 1.12f, -side * .10f),
                    new Vector3(.17f, .42f, .17f), clothMat, p);
                arm.transform.localRotation = Quaternion.Euler(-side * 14f, 0, side * 7f);
                Part(PrimitiveType.Sphere, "Hand6",
                    new Vector3(side * .38f, .72f, -side * .20f),
                    new Vector3(.13f, .19f, .10f), skinMat, p);
            }
            Part(PrimitiveType.Sphere, "Head6", new Vector3(0, 1.74f, 0),
                new Vector3(.40f, .48f, .42f), skinMat, p);
            if (cap)
                Part(PrimitiveType.Cylinder, "TupiCap", new Vector3(0, 1.97f, 0),
                    new Vector3(.42f, .14f, .42f),
                    Flat(new Color(.94f, .93f, .89f), .5f), p);
            else
                Part(PrimitiveType.Sphere, "Hair6", new Vector3(0, 1.90f, .03f),
                    new Vector3(.43f, .30f, .45f),
                    Flat(new Color(.05f, .045f, .04f), .35f), p);
            Part(PrimitiveType.Sphere, "Beard6", new Vector3(0, 1.60f, -.15f),
                new Vector3(.30f, .26f, .20f),
                Flat(new Color(.07f, .06f, .055f), .5f), p);
            // Chest buttons placket.
            Box("Placket6", new Vector3(0, 1.28f, -.205f),
                new Vector3(.07f, .55f, .03f),
                Flat(cloth * .82f, .5f), p);
        }

        private void PanjabiPedestrians(Transform root)
        {
            Color[] cloth = { new Color(.93f, .89f, .79f), new Color(.74f, .83f, .92f),
                new Color(.89f, .82f, .70f), new Color(.80f, .86f, .80f),
                new Color(.92f, .88f, .82f), new Color(.68f, .76f, .88f) };
            Color[] skins = { new Color(.62f, .42f, .28f), new Color(.55f, .36f, .24f),
                new Color(.70f, .48f, .32f) };
            float[,] spots = { { -10.6f, 9f }, { -11.8f, 14f }, { -10.2f, 20f },
                { -12.0f, 27f }, { 11.2f, 16f }, { 12.1f, 30f } };
            for (int i = 0; i < 6; i++)
                Person(root, new Vector3(spots[i, 0], .25f, spots[i, 1]),
                    i % 2 == 0 ? 180f : 0f, cloth[i], skins[i % 3], i % 3 == 0);
        }

        private void StageVehicles()
        {
            Place("BlackSedan", new Vector3(.8f, 0, 13.5f), 0f);
            Place("GreenCNG", new Vector3(6.15f, 0, 19f), 0f);
            Place("Motorcycle", new Vector3(6.25f, 0, 9f), 0f);
            Place("RedBus", new Vector3(-.6f, 0, 33f), 0f);
            Place("WhiteCar", new Vector3(-3.4f, 0, 34f), 0f);
        }
        private static void Place(string name, Vector3 pos, float yaw)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        private void HeroTargetPose()
        {
            var hero = GameObject.Find("Yasin_XENO_Hero");
            if (hero == null) return;
            hero.transform.position = new Vector3(-9.0f, .25f, 1.5f);
            hero.transform.rotation = Quaternion.Euler(0, 180f, 0); // face gate (+Z)
            var logo = hero.transform.Find("XENO_Logo");
            if (logo != null)
            {
                // Back print like target: local +Z is his back.
                logo.localPosition = new Vector3(0, 1.26f, .235f);
                logo.localRotation = Quaternion.Euler(0, 180f, 0);
                var tm = logo.GetComponent<TextMesh>();
                if (tm != null) { tm.text = "X\nXENO"; tm.characterSize = .024f; }
            }
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(-6.4f, 2.6f, -6.2f);
                cam.transform.LookAt(new Vector3(-2.8f, 1.9f, 26f));
                cam.fieldOfView = 56f;
            }
        }
    }
}
