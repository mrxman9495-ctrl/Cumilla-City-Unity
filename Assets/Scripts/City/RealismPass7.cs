using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CumillaCity.City
{
    /// <summary>
    /// Realism pass 7 — beauty pass toward the user's target picture.
    /// Fixes what read as cartoon in v11: lollipop sphere trees become
    /// branched trees with clustered crowns + alpha leaf cards, the black
    /// oval contact shadows are removed, colours are graded down from
    /// saturated toy tones to hazy daylight, shopfronts get lit interiors
    /// behind glass, the heritage billboard is reframed into the shot,
    /// gate lettering is enlarged, hero hoodie gets fabric + hair clumps
    /// + a bigger X/XENO back print, vehicles get paint/glass/tyre
    /// material upgrades and staged closer to the target composition.
    /// Additive; GLES3 safe; shared materials; no new shaders.
    /// </summary>
    public class RealismPass7 : MonoBehaviour
    {
        private bool _built;
        private int _added;
        private static readonly Dictionary<string, Material> Cache =
            new Dictionary<string, Material>();
        private Font _bangla;
        private Texture2D _leaf, _bark, _fabric, _interior, _awning, _glass, _plaster, _foliage;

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
                name = "R7_" + n,
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            t.SetPixels32(c); t.Apply(true);
            return t;
        }

        private void BuildTextures()
        {
            // Alpha leaf-cluster card: many small leaf ellipses, gaps cut out.
            _leaf = Tex("leaf", 512, (u, v) =>
            {
                float cell = Fbm(u * 9, v * 9, 201);
                float leaf = Fbm(u * 46, v * 46, 202);
                float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                float a = (cell > .50f && leaf > .46f && edge > .06f) ? 1f : 0f;
                float lit = Mathf.Clamp01((cell - .3f) * 1.8f) * (.45f + leaf * .8f);
                return new Color(.05f + lit * .16f, .12f + lit * .26f,
                    .05f + lit * .11f, a);
            }, false);
            _foliage = Tex("foliage", 512, (u, v) =>
            {
                float cell = Fbm(u * 16, v * 16, 203);
                float leaf = Fbm(u * 58, v * 58, 204);
                float lit = Mathf.Clamp01((cell - .32f) * 1.9f) * (.4f + leaf * .85f);
                return new Color(.20f + lit * .30f, .38f + lit * .40f,
                    .20f + lit * .22f);
            });
            _bark = Tex("bark", 512, (u, v) =>
            {
                float ridge = Fbm(u * 26, v * 4, 211);
                float crack = Mathf.Abs(Fbm(u * 40, v * 6, 212) - .5f) < .03f ? -.12f : 0f;
                float g = .30f + (ridge - .5f) * .22f + crack;
                return new Color(g, g * .80f, g * .62f);
            });
            _fabric = Tex("fabric", 512, (u, v) =>
            {
                float weave = ((int)(u * 256) + (int)(v * 256)) % 2 == 0 ? .035f : -.035f;
                float n = Fbm(u * 18, v * 18, 221);
                float g = .92f + weave + (n - .5f) * .14f;
                return new Color(g, g, g * 1.02f);
            });
            // Lit shop interior: shelves of colourful product boxes, warm light.
            _interior = Tex("interior", 1024, (u, v) =>
            {
                Color wall = Color.Lerp(new Color(.86f, .82f, .74f),
                    new Color(.98f, .94f, .86f), v);
                if (v > .90f) return new Color(1f, .96f, .88f); // ceiling lights
                float shelf = v * 5f;
                float row = shelf - Mathf.Floor(shelf);
                if (row < .07f && v < .90f) return new Color(.42f, .38f, .34f);
                float col = u * 16f;
                float ci = Mathf.Floor(col), ri = Mathf.Floor(shelf);
                float h = Hash((int)ci, (int)ri, 231);
                if (h < .22f) return wall;
                Color[] pal = { new Color(.72f,.22f,.18f), new Color(.16f,.42f,.72f),
                    new Color(.20f,.58f,.34f), new Color(.88f,.66f,.20f),
                    new Color(.90f,.88f,.84f), new Color(.30f,.30f,.34f),
                    new Color(.78f,.44f,.62f), new Color(.24f,.62f,.66f) };
                Color p = pal[(int)(h * 97) % pal.Length];
                float shade = .82f + row * .30f;
                float label = (row > .42f && row < .62f &&
                    Mathf.Abs(col - ci - .5f) < .30f) ? 1.35f : 1f;
                return p * shade * label;
            }, false);
            _awning = Tex("awning", 512, (u, v) =>
            {
                float stripe = Mathf.Floor(u * 10f) % 2f;
                float n = Fbm(u * 20, v * 20, 241);
                float g = stripe < .5f ? 1f : .72f;
                g *= .92f + (n - .5f) * .12f - v * .10f;
                return new Color(g, g, g);
            });
            _glass = Tex("glass", 512, (u, v) =>
            {
                float streak = Mathf.Clamp01(1f - Mathf.Abs(u + v * .55f - .75f) * 3.2f);
                float n = Fbm(u * 12, v * 12, 251);
                float g = .30f + streak * .38f + (n - .5f) * .10f;
                return new Color(g * .82f, g * .98f, g * 1.18f);
            });
            _plaster = Tex("plaster", 512, (u, v) =>
            {
                float n = Fbm(u * 14, v * 14, 261);
                float streak = Fbm(u * 60, v * 3, 262);
                float g = .94f + (n - .5f) * .16f - Mathf.Max(0, streak - .60f) * .38f;
                return new Color(g, g * .985f, g * .95f);
            });
        }

        private static Material Flat(Color c, float smooth = .3f, float metal = 0f,
            float emission = 0f)
        {
            string k = "f7" + c + smooth + metal + emission;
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
        private static Material TMat(Texture2D t, Color tint, Vector2 tile,
            float smooth, float emission = 0f)
        {
            string k = "t7" + t.name + tint + tile + smooth + emission;
            Material m;
            if (Cache.TryGetValue(k, out m)) return m;
            m = new Material(ShaderUtil.Lit) { color = tint, mainTexture = t };
            m.mainTextureScale = tile;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (emission > 0 && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", tint * emission);
                if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", t);
            }
            Cache[k] = m; return m;
        }
        private Material LeafMat()
        {
            Material m;
            if (Cache.TryGetValue("leaf7", out m)) return m;
            m = new Material(ShaderUtil.Lit) { color = Color.white, mainTexture = _leaf };
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", .45f);
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 1f); // cutout
            m.EnableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", 1f);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", 0f);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 1f);
            m.renderQueue = 2450;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .12f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", .12f);
            Cache["leaf7"] = m; return m;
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

        private GameObject CylBetween(string n, Vector3 a, Vector3 b, float dia,
            Material m, Transform parent)
        {
            var go = Part(PrimitiveType.Cylinder, n, (a + b) * .5f,
                new Vector3(dia, Vector3.Distance(a, b) * .5f, dia), m, parent);
            go.transform.localRotation =
                Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
            return go;
        }

        private void Label(string text, Vector3 pos, float size, Color color,
            Quaternion rot, Transform parent, bool bangla = false)
        {
            var go = new GameObject("Label7_" + text);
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
            for (int i = 0; i < 900 && GameObject.Find("Realism6Details") == null; i++)
                yield return null;
            yield return null;
            yield return null;
            BuildNow();
        }

        public void BuildNow()
        {
            if (_built || GameObject.Find("Realism7Details") != null)
            { _built = true; return; }
            _built = true;
            _bangla = Resources.Load<Font>("Fonts/NotoSansBengali-Bold");
            BuildTextures();
            var root = new GameObject("Realism7Details").transform;
            Cleanup();
            Grade();
            Trees7(root);
            Hero7();
            Vehicles7();
            Shops7(root);
            Billboard7(root);
            Gate7(root);
            FruitCart7(root);
            Stage7();
            StartCoroutine(LateCleanup());
            Debug.Log("REALISM7_DONE added=" + _added + " objects=" +
                FindObjectsOfType<GameObject>().Length);
        }

        private IEnumerator LateCleanup()
        {
            yield return new WaitForSeconds(1.6f);
            Cleanup();
        }

        private void Cleanup()
        {
            foreach (var go in FindObjectsOfType<GameObject>())
            {
                string n = go.name;
                if (n.StartsWith("ContactShadow") || n == "Pennant" ||
                    n == "Cloud" || n.StartsWith("Cone") ||
                    n.StartsWith("Bollard") || n.StartsWith("Skyline") ||
                    n.StartsWith("Tactile"))
                    go.SetActive(false);
            }
        }

        private void Grade()
        {
            var sunGo = GameObject.Find("Sun");
            if (sunGo != null)
            {
                var sun = sunGo.GetComponent<Light>();
                sun.color = new Color(1f, .94f, .84f);
                sun.intensity = 1.38f;
                sun.shadowStrength = .96f;
                sunGo.transform.rotation = Quaternion.Euler(50f, -36f, 0f);
            }
            RenderSettings.ambientMode =
                UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.50f, .60f, .76f);
            RenderSettings.ambientEquatorColor = new Color(.56f, .54f, .47f);
            RenderSettings.ambientGroundColor = new Color(.34f, .31f, .26f);
            RenderSettings.ambientIntensity = .80f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.74f, .80f, .88f);
            RenderSettings.fogStartDistance = 58f;
            RenderSettings.fogEndDistance = 215f;
            if (RenderSettings.skybox != null &&
                RenderSettings.skybox.HasProperty("_Exposure"))
            {
                RenderSettings.skybox.SetFloat("_Exposure", .96f);
                RenderSettings.skybox.SetFloat("_AtmosphereThickness", 1.05f);
                RenderSettings.skybox.SetColor("_SkyTint",
                    new Color(.40f, .56f, .82f));
                RenderSettings.skybox.SetColor("_GroundColor",
                    new Color(.43f, .42f, .39f));
            }
            QualitySettings.shadowDistance = 140f;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.antiAliasing = 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            var cam = Camera.main;
            if (cam != null) cam.fieldOfView = 56f;
        }

        // ---- Trees: branched trunks, clustered crowns, leaf cards ----
        private void Trees7(Transform root)
        {
            foreach (var go in FindObjectsOfType<GameObject>())
            {
                string n = go.name;
                if ((n == "Canopy" || n == "CanopyTop" || n == "CanopyLayer4" ||
                     n == "LeafCard6" || n == "MedianHedge6") &&
                    Mathf.Abs(go.transform.position.x) < 20f &&
                    go.transform.position.z > -32f && go.transform.position.z < 95f)
                    go.SetActive(false);
            }
            var bark = TMat(_bark, new Color(.82f, .78f, .74f),
                new Vector2(2f, 3f), .25f);
            Color[] greens = { new Color(.16f,.34f,.16f), new Color(.20f,.42f,.19f),
                new Color(.13f,.30f,.14f), new Color(.24f,.46f,.21f) };
            var crownMats = new Material[greens.Length];
            for (int i = 0; i < greens.Length; i++)
                crownMats[i] = TMat(_foliage, greens[i] * 1.12f, new Vector2(3f, 3f), .12f);
            var leaf = LeafMat();
            var rng = new System.Random(7707);
            float[] zs = { -14f, -5f, 4f, 13f, 22f, 31f, 40f, 52f, 64f, 78f };
            foreach (float side in new[] { -1f, 1f })
            foreach (float z in zs)
            {
                float x = side * 12.7f;
                float zz = z + (side > 0 ? 4.5f : 0f);
                var tree = new GameObject("Tree7").transform;
                tree.SetParent(root, false);
                tree.localPosition = new Vector3(x, .25f, zz);
                float lean = ((float)rng.NextDouble() - .5f) * .35f;
                var baseP = Vector3.zero;
                var mid = new Vector3(lean * .5f, 2.4f, lean * .3f);
                var top = new Vector3(lean, 4.3f, lean * .6f);
                CylBetween("Trunk7", baseP, mid, .46f, bark, tree);
                CylBetween("Trunk7", mid, top, .32f, bark, tree);
                for (int rI = 0; rI < 4; rI++)
                {
                    float a = rI * 1.57f + .4f;
                    CylBetween("Root7", new Vector3(0, .34f, 0),
                        new Vector3(Mathf.Cos(a) * .55f, -.02f, Mathf.Sin(a) * .55f),
                        .13f, bark, tree);
                }
                var crownC = top + new Vector3(0, 1.55f, 0);
                for (int b = 0; b < 6; b++)
                {
                    float a = b / 6f * 6.283f + (float)rng.NextDouble() * .7f;
                    var end = crownC + new Vector3(Mathf.Cos(a) * 1.55f,
                        ((float)rng.NextDouble() - .35f) * 1.3f, Mathf.Sin(a) * 1.55f);
                    CylBetween("Branch7", top + Vector3.down * .35f, end, .13f, bark, tree);
                }
                for (int c = 0; c < 26; c++)
                {
                    float a = (float)rng.NextDouble() * 6.283f;
                    float rad = (float)Mathf.Sqrt((float)rng.NextDouble()) * 1.85f;
                    float y = ((float)rng.NextDouble() - .42f) * 2.1f - rad * .16f;
                    float s = .72f + (float)rng.NextDouble() * .85f;
                    var cl = Part(PrimitiveType.Sphere, "Crown7",
                        crownC + new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad),
                        new Vector3(s, s * .72f, s), crownMats[rng.Next(4)], tree);
                    cl.transform.localRotation = Quaternion.Euler(
                        (float)rng.NextDouble() * 40f, (float)rng.NextDouble() * 180f, 0f);
                }
                for (int c = 0; c < 12; c++)
                {
                    float a = (float)rng.NextDouble() * 6.283f;
                    float rad = 1.5f + (float)rng.NextDouble() * 1.15f;
                    var card = Part(PrimitiveType.Quad, "LeafCard7",
                        crownC + new Vector3(Mathf.Cos(a) * rad,
                            ((float)rng.NextDouble() - .45f) * 2.3f,
                            Mathf.Sin(a) * rad),
                        new Vector3(1.65f, 1.25f, 1f), leaf, tree);
                    card.transform.localRotation = Quaternion.Euler(
                        (float)rng.NextDouble() * 55f - 27f,
                        (float)rng.NextDouble() * 180f, 0f);
                    card.GetComponent<Renderer>().shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                }
            }
            // Median hedge: small clustered bushes instead of smooth blobs.
            var hedgeMats = crownMats;
            for (int i = 0; i < 34; i++)
            {
                float z = -20f + i * 3.6f;
                for (int c = 0; c < 3; c++)
                {
                    float s = .62f + (float)rng.NextDouble() * .4f;
                    Part(PrimitiveType.Sphere, "Hedge7",
                        new Vector3(4.8f + ((float)rng.NextDouble() - .5f) * .4f,
                            .72f + (float)rng.NextDouble() * .22f,
                            z + c * 1.15f),
                        new Vector3(s, s * .78f, s * 1.25f),
                        hedgeMats[rng.Next(4)], root);
                }
            }
        }

        // ---- Hero: fabric, hair clumps, bigger back print ----
        private void Hero7()
        {
            var hero = GameObject.Find("Yasin_XENO_Hero");
            if (hero == null) return;
            var hoodie = TMat(_fabric, new Color(.10f, .10f, .115f),
                new Vector2(4f, 4f), .38f);
            var cargo = TMat(_fabric, new Color(.085f, .085f, .095f),
                new Vector2(4f, 4f), .34f);
            foreach (var r in hero.GetComponentsInChildren<Renderer>())
            {
                string n = r.gameObject.name;
                if (n == "HoodieTorso" || n == "Shoulders" || n == "Hood" ||
                    n == "HoodRim" || n == "Arm")
                    r.sharedMaterial = hoodie;
                else if (n == "CargoLeg")
                    r.sharedMaterial = cargo;
                else if (n == "Sneaker" || n == "SneakerToe")
                    r.sharedMaterial = TMat(_fabric, new Color(.93f, .93f, .92f),
                        new Vector2(3f, 3f), .42f);
            }
            var hairMat = Flat(new Color(.045f, .04f, .04f), .42f);
            var rng = new System.Random(717);
            for (int i = 0; i < 26; i++)
            {
                float a = (float)rng.NextDouble() * 6.283f;
                float rad = (float)rng.NextDouble() * .17f;
                float y = 2.06f - rad * .45f + (float)rng.NextDouble() * .04f;
                var cl = Part(PrimitiveType.Sphere, "HairClump7",
                    new Vector3(Mathf.Cos(a) * rad * .95f, y,
                        .03f + Mathf.Sin(a) * rad * 1.3f),
                    new Vector3(.12f, .09f, .12f), hairMat, hero.transform);
                cl.transform.localRotation = Quaternion.Euler(
                    (float)rng.NextDouble() * 40f - 20f, a * 57.3f, 0f);
            }
            // Hood fold arc behind the neck + back seam lines.
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(-1.15f, 1.15f, i / 6f);
                Part(PrimitiveType.Sphere, "HoodFold7",
                    new Vector3(Mathf.Sin(a) * .27f, 1.56f - Mathf.Abs(a) * .05f,
                        .20f + Mathf.Cos(a) * .10f),
                    new Vector3(.17f, .13f, .15f), hoodie, hero.transform);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                var seam = Box("BackSeam7", new Vector3(side * .20f, 1.16f, .205f),
                    new Vector3(.022f, .52f, .018f),
                    Flat(new Color(.20f, .20f, .22f), .4f), hero.transform);
                seam.transform.localRotation = Quaternion.Euler(0, side * -22f, side * 4f);
                // Fingers under each hand.
                var pivot = hero.transform.Find(side < 0 ? "ArmPivotL" : "ArmPivotR");
                if (pivot != null)
                    for (int f = 0; f < 4; f++)
                        Part(PrimitiveType.Capsule, "Finger7",
                            new Vector3(side * .06f + (f - 1.5f) * .038f, -.94f, -.02f),
                            new Vector3(.032f, .055f, .032f),
                            Flat(new Color(.60f, .40f, .27f), .45f), pivot);
            }
            var logo = hero.transform.Find("XENO_Logo");
            if (logo != null)
            {
                logo.localPosition = new Vector3(0, 1.24f, .265f);
                logo.localRotation = Quaternion.Euler(0, 180f, 0);
                var tm = logo.GetComponent<TextMesh>();
                if (tm != null) { tm.text = "X\nXENO"; tm.characterSize = .031f; }
            }
        }

        // ---- Vehicles: paint / glass / tyre materials + trim ----
        private void Vehicles7()
        {
            var glass = TMat(_glass, new Color(.50f, .60f, .72f),
                new Vector2(1f, 1f), .95f);
            var tyre = TMat(_fabric, new Color(.05f, .05f, .055f),
                new Vector2(6f, 2f), .22f);
            string[] names = { "BlackSedan", "WhiteCar", "OncomingCar",
                "GreenCNG", "GreenCNG2", "OncomingCNG", "RedBus", "OncomingBus",
                "Motorcycle", "Motorcycle2", "OncomingBike", "Rickshaw",
                "OncomingRickshaw", "OncomingTruck" };
            foreach (string name in names)
            {
                var v = GameObject.Find(name);
                if (v == null) continue;
                bool black = name == "BlackSedan";
                var paint = black
                    ? Flat(new Color(.035f, .04f, .055f), .92f, .25f)
                    : null;
                foreach (var r in v.GetComponentsInChildren<Renderer>())
                {
                    string n = r.gameObject.name;
                    if (n.Contains("Glass") || n == "Windshield" || n == "RearGlass" ||
                        n == "SideGlass" || n == "Sunroof" || n == "BusWindow" ||
                        n == "BusWindshield" || n == "BusRearWindow" ||
                        n == "CabinGlass" || n == "HelmetVisor")
                    {
                        if (!n.Contains("Streak")) r.sharedMaterial = glass;
                    }
                    else if (n.Contains("Tyre") || n == "Wheel" || n.Contains("MotoTyre"))
                        r.sharedMaterial = tyre;
                    else if (black && (n == "SedanBody" || n == "SedanShoulder" ||
                        n == "Hood" || n == "Trunk" || n == "Roof" ||
                        n == "APillar" || n == "CPillar" || n == "Mirror"))
                        r.sharedMaterial = paint;
                }
            }
            // Sedan chrome window surround + door crease highlight.
            var sedan = GameObject.Find("BlackSedan");
            if (sedan != null)
            {
                var chrome = Flat(new Color(.72f, .74f, .78f), .9f, .8f);
                foreach (float side in new[] { -1f, 1f })
                {
                    Box("ChromeSill7", new Vector3(side * .90f, .90f, -.14f),
                        new Vector3(.03f, .035f, 2.05f), chrome, sedan.transform);
                    Box("DoorCrease7", new Vector3(side * .965f, .66f, -.1f),
                        new Vector3(.02f, .03f, 3.4f),
                        Flat(new Color(.16f, .17f, .20f), .8f, .3f), sedan.transform);
                }
            }
        }

        // ---- Shops: lit interiors, striped awnings, clearer signs ----
        private void Shops7(Transform root)
        {
            foreach (var r in FindObjectsOfType<Renderer>())
            {
                string n = r.gameObject.name;
                if (n == "ShopAwning" || n == "MarketCanopy")
                {
                    Color tint = r.sharedMaterial != null
                        ? r.sharedMaterial.color : Color.white;
                    tint = Color.Lerp(tint, new Color(.55f, .52f, .48f), .55f);
                    r.sharedMaterial = TMat(_awning, tint, new Vector2(3f, 1f), .4f);
                }
                else if (n == "Window")
                    r.sharedMaterial = TMat(_glass, new Color(.80f, .90f, 1f),
                        new Vector2(1f, 1f), .92f);
                else if (n == "ShopBuildingL" || n == "ShopBuildingR")
                {
                    Color tint = r.sharedMaterial != null
                        ? r.sharedMaterial.color : Color.white;
                    tint = Color.Lerp(tint, new Color(.78f, .76f, .72f), .30f);
                    r.sharedMaterial = TMat(_plaster, tint, new Vector2(4f, 4f), .28f);
                }
            }
            // Shopfront interiors behind glass, both sides of the street.
            var interior = TMat(_interior, Color.white, Vector2.one, .3f, .38f);
            var frameM = Flat(new Color(.16f, .17f, .19f), .5f, .4f);
            float[] leftZ = { 12f, 20.5f, 29f, 37.5f };
            float[] rightZ = { 16f, 24.5f, 33f };
            foreach (float z in leftZ) Shopfront(root, -12.82f, z, 1f, interior, frameM);
            foreach (float z in rightZ) Shopfront(root, 12.82f, z, -1f, interior, frameM);
            foreach (var go in FindObjectsOfType<GameObject>())
            {
                if (go.name == "Sign6_OPPO" || go.name == "Label6_OPPO")
                { var p = go.transform.localPosition; p.z = 17.5f; go.transform.localPosition = p; }
                if (go.name == "Sign6_SAMSUNG" || go.name == "Label6_SAMSUNG")
                { var p = go.transform.localPosition; p.z = 27f; go.transform.localPosition = p; }
            }
            // Enlarge OPPO / SAMSUNG / Raymond lettering.
            foreach (var tm in FindObjectsOfType<TextMesh>())
            {
                if (tm.gameObject.name == "Label6_OPPO" ||
                    tm.gameObject.name == "Label6_SAMSUNG" ||
                    tm.gameObject.name == "Label6_Raymond")
                    tm.characterSize = .165f;
            }
        }

        private void Shopfront(Transform root, float x, float z, float facing,
            Material interior, Material frameM)
        {
            var quad = Part(PrimitiveType.Quad, "ShopInterior7",
                new Vector3(x, 1.62f, z), new Vector3(7.4f, 2.75f, 1f),
                interior, root);
            quad.transform.localRotation = Quaternion.Euler(0, facing > 0 ? 90f : -90f, 0);
            for (int i = 0; i < 5; i++)
                Box("ShopMullion7", new Vector3(x + facing * .06f, 1.62f,
                    z - 3.7f + i * 1.85f), new Vector3(.07f, 2.85f, .09f),
                    frameM, root);
            Box("ShopHeader7", new Vector3(x + facing * .06f, 3.08f, z),
                new Vector3(.08f, .16f, 7.6f), frameM, root);
            Box("ShopSill7", new Vector3(x + facing * .06f, .20f, z),
                new Vector3(.08f, .14f, 7.6f), frameM, root);
        }

        // ---- Billboard reframed into the target shot ----
        private void Billboard7(Transform root)
        {
            foreach (var go in FindObjectsOfType<GameObject>())
            {
                if (go.name == "BillboardArt6" || go.name == "BillboardFrame6" ||
                    go.name == "BillboardPost6" ||
                    go.name == "Label6_Cumilla" || go.name == "Label6_A City of Heritage")
                    go.SetActive(false);
            }
            var art = Tex("billboard7", 1024, (u, v) =>
            {
                Color sky = Color.Lerp(new Color(.80f, .88f, .96f),
                    new Color(.42f, .64f, .90f), v);
                float cloud = Fbm(u * 6, v * 6, 271);
                if (v > .55f && cloud > .62f)
                    sky = Color.Lerp(sky, Color.white, (cloud - .62f) * 1.6f);
                if (v < .15f) return Color.Lerp(new Color(.24f, .44f, .22f),
                    new Color(.44f, .62f, .30f), v * 4f);
                float bx = Mathf.Abs(u - .27f);
                bool body = bx < .22f && v > .15f && v < .56f;
                bool dome = Mathf.Pow((u - .27f) / .105f, 2) +
                            Mathf.Pow((v - .64f) / .155f, 2) < 1f && v > .52f;
                bool tower = (Mathf.Abs(u - .08f) < .032f ||
                              Mathf.Abs(u - .46f) < .032f) && v > .15f && v < .70f;
                if (body || dome || tower)
                {
                    float brick = .86f + (Hash((int)(u * 512), (int)(v * 512), 272) - .5f) * .14f;
                    bool win = Mathf.Abs(((u * 18f) % 1f) - .5f) < .16f &&
                               Mathf.Abs(((v * 9f) % 1f) - .5f) < .22f && body;
                    bool arch = body && v < .34f &&
                        Mathf.Abs(((u * 9f) % 1f) - .5f) < .22f;
                    return (win || arch) ? new Color(.16f, .20f, .28f)
                        : new Color(.63f * brick, .31f * brick, .23f * brick);
                }
                if (u > .56f && v > .24f && v < .94f)
                {
                    float edge = (u < .575f || v < .26f || v > .925f) ? .90f : 1f;
                    return new Color(.965f, .97f, .975f) * edge;
                }
                return sky;
            }, false);
            var group = new GameObject("Billboard7").transform;
            group.SetParent(root, false);
            group.localPosition = new Vector3(-13.1f, 10.8f, 32f);
            group.localRotation = Quaternion.Euler(0, -14f, 0);
            var frame = Flat(new Color(.20f, .22f, .25f), .5f, .5f);
            Box("BillboardFrame7", Vector3.zero, new Vector3(.35f, 5.3f, 13.2f),
                frame, group);
            Box("BillboardArt7", new Vector3(.14f, 0, 0),
                new Vector3(.16f, 4.9f, 12.8f),
                TMat(art, Color.white, Vector2.one, .32f, .10f), group);
            foreach (float dz in new[] { -4.6f, 4.6f })
                Box("BillboardPost7", new Vector3(-.25f, -5.4f, dz),
                    new Vector3(.32f, 6.4f, .32f), frame, group);
            Label("Cumilla", new Vector3(.30f, 1.05f, 3.55f), .20f,
                new Color(.06f, .13f, .25f), Quaternion.Euler(0, -90f, 0), group);
            Label("A City of Heritage", new Vector3(.30f, -.15f, 3.55f), .10f,
                new Color(.06f, .13f, .25f), Quaternion.Euler(0, -90f, 0), group);
        }

        // ---- Gate: bigger lettering, gold trim ----
        private void Gate7(Transform root)
        {
            foreach (var tm in FindObjectsOfType<TextMesh>())
            {
                if (tm.gameObject.name == "Label6_কুমিল্লা")
                {
                    tm.characterSize = .140f;
                    tm.transform.localPosition = new Vector3(.45f, 9.72f, 43.16f);
                }
                else if (tm.gameObject.name == "Label6_CUMILLA")
                {
                    tm.characterSize = .110f;
                    tm.transform.localPosition = new Vector3(.45f, 8.02f, 43.16f);
                }
            }
            var gold = Flat(new Color(.78f, .62f, .26f), .45f, .6f);
            Box("GateGoldTrim7", new Vector3(0, 7.02f, 43.18f),
                new Vector3(19.5f, .14f, .10f), gold, root);
            Box("GateGoldTrim7", new Vector3(0, 10.02f, 43.18f),
                new Vector3(19.5f, .14f, .10f), gold, root);
        }

        // ---- Fruit cart: wooden body, crates, richer fruit ----
        private void FruitCart7(Transform root)
        {
            var cart = GameObject.Find("FruitCart");
            if (cart == null) return;
            var wood = TMat(_bark, new Color(1.15f, .92f, .70f),
                new Vector2(3f, 1f), .4f);
            foreach (var r in cart.GetComponentsInChildren<Renderer>())
            {
                if (r.gameObject.name == "CartBody") r.sharedMaterial = wood;
                else if (r.gameObject.name == "Umbrella")
                    r.sharedMaterial = TMat(_awning, new Color(.82f, .20f, .16f),
                        new Vector2(6f, 1f), .45f);
                else if (r.gameObject.name == "UmbrellaYellow")
                    r.sharedMaterial = TMat(_awning, new Color(.94f, .72f, .18f),
                        new Vector2(6f, 1f), .45f);
            }
            // Hanging price card + extra crates on the footpath.
            var card = Box("PriceCard7", new Vector3(-10.55f, 2.55f, 6.9f),
                new Vector3(.05f, .62f, .85f),
                Flat(new Color(.94f, .92f, .86f), .4f), root);
            card.transform.localRotation = Quaternion.Euler(0, 0, 4f);
            Label("আম ৳১২০", new Vector3(-10.50f, 2.55f, 6.9f), .055f,
                new Color(.16f, .14f, .12f), Quaternion.Euler(0, -90f, 0), root, true);
        }

        private void Stage7()
        {
            Place("BlackSedan", new Vector3(1.4f, 0, 15.5f), 0f);
            Place("GreenCNG", new Vector3(6.15f, 0, 21f), 0f);
            Place("Motorcycle", new Vector3(6.3f, 0, 10.5f), 0f);
            Place("RedBus", new Vector3(-.8f, 0, 34f), 0f);
            Place("WhiteCar", new Vector3(-3.6f, 0, 36f), 0f);
            var hero = GameObject.Find("Yasin_XENO_Hero");
            if (hero != null)
            {
                hero.transform.position = new Vector3(-9.0f, .25f, 1.5f);
                hero.transform.rotation = Quaternion.Euler(0, 180f, 0);
            }
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(-6.2f, 2.55f, -6.4f);
                cam.transform.LookAt(new Vector3(-2.6f, 1.95f, 26f));
                cam.fieldOfView = 56f;
            }
        }
        private static void Place(string name, Vector3 pos, float yaw)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }
    }
}
