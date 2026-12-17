using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CumillaCity.City
{
    /// <summary>
    /// Realism pass 4 (additive, procedural, original assets only).
    /// 1024px generated albedo + height-derived normal maps (asphalt,
    /// concrete, plaster, brick, glass, foliage, fabric, tyre, canvas,
    /// worn paint, bark, shutter, curtain, shop interior), warmer
    /// late-afternoon light, and detail geometry for buildings,
    /// vehicles, hero/pedestrians, trees and road furniture.
    /// Runs after RealismPass3; idempotent; shared cached materials.
    /// GLES3 / HDR-off safe: plain Standard shader, no post FX.
    /// </summary>
    public class RealismPass4 : MonoBehaviour
    {
        private bool _built;
        private int _added;
        private static readonly Dictionary<string, Material> MatCache =
            new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> TexCache =
            new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Texture2D> BumpCache =
            new Dictionary<string, Texture2D>();

        // ---------------- deterministic value noise ----------------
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

        private delegate Color TexFunc(float u, float v, out float height);

        private static void MakeTex(string name, int size, TexFunc fn)
        {
            if (TexCache.ContainsKey(name)) return;
            var cols = new Color32[size * size];
            var heights = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float h;
                Color c = fn(x / (float)size, y / (float)size, out h);
                cols[y * size + x] = c;
                heights[y * size + x] = h;
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = "R4_" + name;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 4;
            tex.SetPixels32(cols);
            tex.Apply(true);
            TexCache[name] = tex;

            // Height -> tangent-space normal map (Sobel, wrapped).
            var ncols = new Color32[size * size];
            float strength = 2.2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float hl = heights[y * size + (x - 1 + size) % size];
                float hr = heights[y * size + (x + 1) % size];
                float hd = heights[((y - 1 + size) % size) * size + x];
                float hu = heights[((y + 1) % size) * size + x];
                var n = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
                ncols[y * size + x] = new Color(n.x * 0.5f + 0.5f,
                    n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            var bump = new Texture2D(size, size, TextureFormat.RGBA32, true);
            bump.name = "R4N_" + name;
            bump.wrapMode = TextureWrapMode.Repeat;
            bump.filterMode = FilterMode.Trilinear;
            bump.anisoLevel = 4;
            bump.SetPixels32(ncols);
            bump.Apply(true);
            BumpCache[name] = bump;
        }

        private static Color Gray(float v) { return new Color(v, v, v, 1f); }

        private static void BuildTextures()
        {
            const int S = 1024;
            // Asphalt: aggregate speckle, patch blotches, hairline cracks.
            MakeTex("asphalt", S, (float u, float v, out float h) =>
            {
                float n = Fbm(u * 9f, v * 9f, 11);
                float speck = Hash((int)(u * 1024), (int)(v * 1024), 21);
                float agg = speck > 0.93f ? 0.35f : (speck < 0.06f ? -0.12f : 0f);
                float crack = Mathf.Abs(Fbm(u * 5f, v * 5f, 31) - 0.5f);
                float crackDark = crack < 0.012f ? -0.22f : 0f;
                float patch = Fbm(u * 2.5f, v * 2.5f, 41) > 0.62f ? -0.07f : 0f;
                float g = 0.86f + (n - 0.5f) * 0.38f + agg + crackDark + patch;
                h = 0.5f + agg * 0.8f + crackDark + (n - 0.5f) * 0.25f;
                return new Color(g * 0.98f, g, g * 1.05f, 1f);
            });
            // Concrete pavement tiles with grout, per-tile tint, stains.
            MakeTex("concrete", S, (float u, float v, out float h) =>
            {
                float tx = u * 4f, ty = v * 4f;
                float grout = (Mathf.Abs(tx - Mathf.Round(tx)) < 0.035f ||
                               Mathf.Abs(ty - Mathf.Round(ty)) < 0.035f) ? -0.30f : 0f;
                float tileTint = (Hash((int)tx, (int)ty, 51) - 0.5f) * 0.13f;
                float n = Fbm(u * 14f, v * 14f, 52);
                float stain = Fbm(u * 3f, v * 3f, 53);
                float speck = Hash((int)(u * 1024), (int)(v * 1024), 54) > 0.96f ? -0.18f : 0f;
                float g = 0.83f + tileTint + (n - 0.5f) * 0.22f + grout + speck
                        - Mathf.Max(0f, stain - 0.58f) * 0.45f;
                h = 0.55f + grout + (n - 0.5f) * 0.2f;
                return new Color(g, g * 0.985f, g * 0.94f, 1f);
            });
            // Plaster: warm, vertical rain-grime streaks, blotches, cracks.
            MakeTex("plaster", S, (float u, float v, out float h) =>
            {
                float n = Fbm(u * 10f, v * 10f, 61);
                float streak = Fbm(u * 26f, v * 2.2f, 62);
                float blotch = Fbm(u * 3f, v * 3f, 63);
                float crack = Mathf.Abs(Fbm(u * 6f, v * 6f, 64) - 0.5f);
                float g = 0.90f + (n - 0.5f) * 0.16f
                        - Mathf.Max(0f, streak - 0.60f) * 0.55f
                        - Mathf.Max(0f, blotch - 0.62f) * 0.35f
                        - (crack < 0.008f ? 0.20f : 0f);
                h = 0.5f + (n - 0.5f) * 0.3f - (crack < 0.008f ? 0.25f : 0f);
                return new Color(g, g * 0.99f, g * 0.96f, 1f);
            });
            // Brick courses, offset rows, mortar, per-brick variation.
            MakeTex("brick", S, (float u, float v, out float h) =>
            {
                float rows = 14f, cols = 5f;
                float ry = v * rows;
                float row = Mathf.Floor(ry);
                float rx = u * cols + (row % 2f) * 0.5f;
                float mortar = (Mathf.Abs(ry - Mathf.Round(ry)) < 0.07f ||
                                Mathf.Abs(rx - Mathf.Round(rx)) < 0.035f) ? 1f : 0f;
                float bt = Hash((int)Mathf.Floor(rx), (int)row, 71);
                float n = Fbm(u * 30f, v * 30f, 72);
                Color brick = new Color(0.62f + bt * 0.22f, 0.34f + bt * 0.10f,
                    0.26f + bt * 0.07f) * (0.85f + n * 0.3f);
                Color mort = new Color(0.78f, 0.74f, 0.66f) * (0.85f + n * 0.25f);
                h = mortar > 0.5f ? 0.25f : 0.55f + (n - 0.5f) * 0.2f;
                Color c = Color.Lerp(brick, mort, mortar);
                c.a = 1f;
                return c;
            });
            // Glass: baked blue-grey gradient + diagonal reflection streaks.
            MakeTex("glass", S, (float u, float v, out float h) =>
            {
                float grad = Mathf.Lerp(0.55f, 1.05f, v);
                float streak = Mathf.Pow(Mathf.Max(0f,
                    Mathf.Sin((u * 1.4f + v * 0.7f) * 6.283f)), 6f) * 0.55f;
                float streak2 = Mathf.Pow(Mathf.Max(0f,
                    Mathf.Sin((u * 0.8f - v * 1.1f + 0.35f) * 6.283f)), 10f) * 0.4f;
                float n = Fbm(u * 6f, v * 6f, 81);
                h = 0.5f;
                return new Color(0.16f * grad + streak * 0.55f + streak2 * 0.4f,
                    0.26f * grad + streak * 0.62f + streak2 * 0.45f,
                    0.36f * grad + streak * 0.68f + streak2 * 0.5f)
                    * (0.92f + n * 0.16f);
            });
            // Foliage: layered leaf-cluster cells with dark gaps/highlights.
            MakeTex("foliage", S, (float u, float v, out float h) =>
            {
                float cell = Fbm(u * 22f, v * 22f, 91);
                float leaf = Fbm(u * 55f, v * 55f, 92);
                float speck = Hash((int)(u * 512), (int)(v * 512), 93);
                float lit = Mathf.Clamp01((cell - 0.32f) * 1.9f) * (0.65f + leaf * 0.6f);
                float hi = speck > 0.94f ? 0.30f : 0f;
                h = lit;
                return new Color(0.14f + lit * 0.40f + hi * 0.3f,
                    0.28f + lit * 0.52f + hi * 0.5f,
                    0.13f + lit * 0.32f + hi * 0.25f, 1f);
            });
            // Fabric weave (multiplies cloth colour; bump does the work).
            MakeTex("fabric", S, (float u, float v, out float h) =>
            {
                float weave = (Mathf.Sin(u * 6.283f * 180f) *
                               Mathf.Sin(v * 6.283f * 180f)) * 0.5f + 0.5f;
                float n = Fbm(u * 8f, v * 8f, 101);
                float g = 0.80f + weave * 0.20f + (n - 0.5f) * 0.10f;
                h = weave;
                return Gray(g);
            });
            // Tyre: chevron tread grooves wrapping the circumference.
            MakeTex("tyre", S, (float u, float v, out float h) =>
            {
                float chev = Mathf.Abs(((u * 18f + Mathf.Abs(v - 0.5f) * 2.2f) % 1f) - 0.5f);
                float groove = chev < 0.13f ? -0.35f : 0f;
                float centre = Mathf.Abs(v - 0.5f) < 0.035f ? -0.25f : 0f;
                float n = Fbm(u * 40f, v * 40f, 111);
                float g = 0.92f + groove + centre + (n - 0.5f) * 0.18f;
                h = 0.6f + groove + centre;
                return Gray(g);
            });
            // CNG canvas: coarse weave, seams, grime.
            MakeTex("canvas", S, (float u, float v, out float h) =>
            {
                float weave = (Mathf.Sin(u * 6.283f * 90f) *
                               Mathf.Sin(v * 6.283f * 90f)) * 0.5f + 0.5f;
                float seam = Mathf.Abs(u * 4f - Mathf.Round(u * 4f)) < 0.02f ? -0.22f : 0f;
                float grime = Fbm(u * 4f, v * 4f, 121);
                float g = 0.86f + weave * 0.14f + seam
                        - Mathf.Max(0f, grime - 0.58f) * 0.4f;
                h = weave * 0.7f + seam;
                return new Color(g, g * 0.99f, g * 0.95f, 1f);
            });
            // Worn road paint: white worn through to asphalt by noise mask.
            MakeTex("wornpaint", S, (float u, float v, out float h) =>
            {
                float wear = Fbm(u * 7f, v * 7f, 131);
                float speck = Hash((int)(u * 1024), (int)(v * 1024), 132);
                float gone = wear > 0.68f || speck > 0.985f ? 1f : 0f;
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                if (edge < 0.03f && wear > 0.45f) gone = 1f;
                float g = gone > 0.5f ? 0.30f : 0.96f - wear * 0.18f;
                h = gone > 0.5f ? 0.35f : 0.55f;
                return new Color(g, g, g * 0.98f, 1f);
            });
            // Bark: vertical furrows.
            MakeTex("bark", S, (float u, float v, out float h) =>
            {
                float furrow = Fbm(u * 30f, v * 3f, 141);
                float n = Fbm(u * 18f, v * 18f, 142);
                float g = 0.55f + furrow * 0.65f + (n - 0.5f) * 0.2f;
                h = furrow;
                return new Color(g, g * 0.94f, g * 0.86f, 1f);
            });
            // Roller shutter ribs.
            MakeTex("shutter", S, (float u, float v, out float h) =>
            {
                float rib = Mathf.Sin(v * 6.283f * 22f) * 0.5f + 0.5f;
                float grime = Fbm(u * 5f, v * 5f, 151);
                float g = 0.62f + rib * 0.38f - Mathf.Max(0f, grime - 0.6f) * 0.35f;
                h = rib;
                return Gray(g);
            });
            // Curtain folds.
            MakeTex("curtain", S, (float u, float v, out float h) =>
            {
                float fold = Mathf.Sin(u * 6.283f * 7f + Fbm(u * 3f, v * 3f, 161) * 2f)
                    * 0.5f + 0.5f;
                float g = 0.55f + fold * 0.45f;
                h = fold;
                return Gray(g);
            });
            // Shop interior: warm shelves with product silhouettes.
            MakeTex("shop", S, (float u, float v, out float h) =>
            {
                h = 0.5f;
                float shelfY = v * 5f;
                float shelf = Mathf.Abs(shelfY - Mathf.Round(shelfY)) < 0.05f ? 1f : 0f;
                int col = (int)(u * 26f), row = (int)shelfY;
                float prod = Hash(col, row, 171);
                float inBox = (u * 26f - col) > 0.15f && (u * 26f - col) < 0.85f &&
                              (shelfY - row) > 0.12f && (shelfY - row) < 0.82f ? 1f : 0f;
                Color bg = new Color(0.42f, 0.30f, 0.18f);
                Color[] prods = { new Color(0.85f,0.35f,0.25f), new Color(0.30f,0.55f,0.85f),
                    new Color(0.90f,0.75f,0.30f), new Color(0.35f,0.70f,0.40f),
                    new Color(0.92f,0.88f,0.80f), new Color(0.70f,0.35f,0.65f) };
                Color c = inBox > 0.5f && prod > 0.18f
                    ? prods[(int)(prod * 97f) % prods.Length] * (0.75f + prod * 0.4f) : bg;
                if (shelf > 0.5f) c = new Color(0.25f, 0.20f, 0.16f);
                float glow = 0.85f + v * 0.35f;
                c *= glow; c.a = 1f;
                return c;
            });
            // Signboard: subtle gradient + darker border frame.
            MakeTex("sign", S, (float u, float v, out float h) =>
            {
                float edge = Mathf.Min(Mathf.Min(u, 1f - u) * 3.2f,
                    Mathf.Min(v, 1f - v));
                float border = edge < 0.055f ? 0.55f : 1f;
                float n = Fbm(u * 6f, v * 6f, 181);
                float g = (0.92f + v * 0.10f + (n - 0.5f) * 0.08f) * border;
                h = border < 1f ? 0.7f : 0.5f;
                return Gray(g);
            });
            // Car paint flake: near-white micro speckle.
            MakeTex("paint", S, (float u, float v, out float h) =>
            {
                float speck = Hash((int)(u * 1024), (int)(v * 1024), 191);
                float g = 0.97f + (speck > 0.9f ? 0.10f : 0f)
                        + (Fbm(u * 5f, v * 5f, 192) - 0.5f) * 0.05f;
                h = 0.5f + (speck - 0.5f) * 0.06f;
                return Gray(g);
            });
            // Headlight lens fluting.
            MakeTex("lens", S, (float u, float v, out float h) =>
            {
                float flute = Mathf.Sin(u * 6.283f * 26f) * 0.5f + 0.5f;
                float ring = Mathf.Abs(Mathf.Sqrt((u - 0.5f) * (u - 0.5f) +
                    (v - 0.5f) * (v - 0.5f)) - 0.30f) < 0.03f ? 0.25f : 0f;
                float g = 0.80f + flute * 0.20f + ring;
                h = flute;
                return new Color(g, g * 0.99f, g * 0.94f, 1f);
            });
            // Grass blades speckle.
            MakeTex("grass", S, (float u, float v, out float h) =>
            {
                float blade = Hash((int)(u * 700), (int)(v * 90), 201);
                float n = Fbm(u * 16f, v * 16f, 202);
                float lit = blade * 0.6f + n * 0.55f;
                h = lit;
                return new Color(0.16f + lit * 0.34f, 0.32f + lit * 0.50f,
                    0.14f + lit * 0.28f, 1f);
            });
            // AO gradient (alpha) for wall bases; small is fine.
            MakeTex("aograd", 256, (float u, float v, out float h) =>
            {
                h = 0.5f;
                float a = Mathf.Pow(1f - v, 1.7f) * 0.55f;
                return new Color(0.05f, 0.045f, 0.04f, a);
            });
            // Puddle: dark sky-reflecting with soft edge alpha.
            MakeTex("puddle", 512, (float u, float v, out float h) =>
            {
                h = 0.5f;
                float d = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) * 1.4f +
                    (v - 0.5f) * (v - 0.5f) * 3.2f);
                float wob = Fbm(u * 6f, v * 6f, 211) * 0.16f;
                float a = Mathf.Clamp01((0.52f + wob - d) * 7f) * 0.88f;
                float streak = Mathf.Pow(Mathf.Max(0f,
                    Mathf.Sin((u * 2f + v) * 6.283f)), 4f) * 0.18f;
                return new Color(0.20f + streak, 0.27f + streak, 0.36f + streak, a);
            });
        }

        // ---------------- material helpers (cached/shared) ----------------
        private static Material TexMat(string tex, Color tint, Vector2 tile,
            float smooth, float metallic, float bump, float emission = 0f)
        {
            string key = tex + "|" + tint + "|" + tile + "|" + smooth + "|" +
                         metallic + "|" + bump + "|" + emission;
            Material m;
            if (MatCache.TryGetValue(key, out m)) return m;
            m = new Material(ShaderUtil.Lit) { color = tint };
            Texture2D t, b;
            if (TexCache.TryGetValue(tex, out t))
            {
                m.mainTexture = t;
                m.mainTextureScale = tile;
            }
            if (bump > 0f && BumpCache.TryGetValue(tex, out b) &&
                m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", b);
                m.SetTextureScale("_BumpMap", tile);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bump);
                m.EnableKeyword("_NORMALMAP");
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (emission > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", tint * emission);
                if (TexCache.TryGetValue(tex, out t))
                    m.SetTexture("_EmissionMap", t);
            }
            MatCache[key] = m;
            return m;
        }

        private static Material FlatMat(Color color, float smooth = 0.3f,
            float metallic = 0f, float emission = 0f)
        {
            string key = "flat|" + color + "|" + smooth + "|" + metallic + "|" + emission;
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

        private static void MakeTransparent(Material m)
        {
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 2f); // Standard Fade
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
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

        private GameObject Quad(string name, Vector3 pos, Vector2 size,
            Material mat, Transform parent, Quaternion rot)
        {
            var go = Part(PrimitiveType.Quad, name, pos,
                new Vector3(size.x, size.y, 1f), mat, parent);
            go.transform.localRotation = rot;
            return go;
        }

        private static void Text(string text, Vector3 pos, float size, Color color,
            Quaternion rotation, Transform parent)
        {
            var go = new GameObject("Label4_" + text);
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

        // ---------------- lifecycle ----------------
        private void Start()
        {
            StartCoroutine(WaitAndBuild());
        }

        private IEnumerator WaitAndBuild()
        {
            for (int i = 0; i < 900 &&
                 (GameObject.Find("MainRoad") == null ||
                  GameObject.Find("Realism3Details") == null); i++)
                yield return null;
            yield return null;
            BuildNow();
        }

        public void BuildNow()
        {
            if (_built || GameObject.Find("Realism4Details") != null)
            { _built = true; return; }
            _built = true;
            BuildTextures();
            var root = new GameObject("Realism4Details").transform;
            TuneLighting();
            ApplySurfaceTextures();
            BuildRoadDetail(root);
            BuildBuildingDetail(root);
            BuildTreeDetail(root);
            BuildVehicleDetail();
            BuildHeroDetail();
            BuildPedestrianDetail();
            Debug.Log("REALISM4_DONE added=" + _added +
                " objects=" + FindObjectsOfType<GameObject>().Length +
                " materials=" + MatCache.Count +
                " textures=" + TexCache.Count);
        }

        // ---------------- lighting: warm late afternoon ----------------
        private static void TuneLighting()
        {
            var sunGo = GameObject.Find("Sun");
            if (sunGo != null)
            {
                var sun = sunGo.GetComponent<Light>();
                sun.color = new Color(1f, 0.83f, 0.60f);
                sun.intensity = 1.52f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.94f;
                sun.shadowBias = 0.02f;
                sun.shadowNormalBias = 0.35f;
                sun.shadowNearPlane = 0.5f;
                sun.transform.rotation = Quaternion.Euler(39f, -54f, 0f);
            }
            QualitySettings.shadowDistance = 130f;
            QualitySettings.shadowCascades = 2;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.64f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.80f, 0.74f, 0.64f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.36f, 0.28f);
            RenderSettings.ambientIntensity = 0.68f;
            RenderSettings.reflectionIntensity = 0.9f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.85f, 0.82f, 0.75f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 235f;
            if (RenderSettings.skybox != null &&
                RenderSettings.skybox.HasProperty("_Exposure"))
            {
                RenderSettings.skybox.SetFloat("_Exposure", 1.12f);
                RenderSettings.skybox.SetFloat("_AtmosphereThickness", 0.72f);
                RenderSettings.skybox.SetColor("_SkyTint",
                    new Color(0.48f, 0.64f, 0.92f));
                RenderSettings.skybox.SetColor("_GroundColor",
                    new Color(0.55f, 0.50f, 0.42f));
            }
            if (Camera.main != null)
            {
                Camera.main.allowHDR = false; // crash fix: keep HDR off
                Camera.main.farClipPlane = 280f;
            }
        }

        // ---------------- texture pass over existing surfaces ----------------
        private static bool AncestorNamed(Transform t, string prefix)
        {
            for (var p = t; p != null; p = p.parent)
                if (p.name.StartsWith(prefix)) return true;
            return false;
        }

        private void ApplySurfaceTextures()
        {
            foreach (var r in FindObjectsOfType<Renderer>())
            {
                if (r == null || r.GetComponent<TextMesh>() != null) continue;
                if (AncestorNamed(r.transform, "Realism4")) continue;
                string n = r.gameObject.name;
                Color cur = r.sharedMaterial != null ? r.sharedMaterial.color
                    : Color.white;
                Material m = Classify(n, r.transform, cur);
                if (m != null) r.sharedMaterial = m;
            }
        }

        private static Material Classify(string n, Transform t, Color cur)
        {
            bool hero = AncestorNamed(t, "Yasin_XENO_Hero");
            bool ped = AncestorNamed(t, "Pedestrian_");
            switch (n)
            {
                case "MainRoad":
                    return TexMat("asphalt", new Color(0.21f, 0.22f, 0.24f),
                        new Vector2(4f, 40f), 0.42f, 0f, 0.7f);
                case "LeftFootpath": case "RightFootpath":
                    return TexMat("concrete", cur, new Vector2(2f, 50f),
                        0.25f, 0f, 0.6f);
                case "Tile":
                    return TexMat("concrete", cur, new Vector2(1f, 2f),
                        0.25f, 0f, 0.6f);
                case "Median": case "ShopStep": case "Parapet":
                    return TexMat("concrete", cur, new Vector2(3f, 3f),
                        0.3f, 0f, 0.5f);
                case "LaneDash": case "Zebra": case "EdgeLineL": case "EdgeLineR":
                    return TexMat("wornpaint", Color.white, Vector2.one,
                        0.35f, 0f, 0.4f);
                case "KerbWhite":
                    return TexMat("wornpaint", Color.white, Vector2.one,
                        0.3f, 0f, 0.5f);
                case "KerbBlack":
                    return TexMat("concrete", new Color(0.16f, 0.16f, 0.17f),
                        Vector2.one, 0.3f, 0f, 0.5f);
                case "ShopBuildingL": case "ShopBuildingR":
                    return TexMat("plaster", cur, new Vector2(3f, 4f),
                        0.22f, 0f, 0.55f);
                case "GatePillarL": case "GatePillarR":
                    return TexMat("brick", Color.white, new Vector2(1f, 5f),
                        0.25f, 0f, 0.9f);
                case "GateBeam":
                    return TexMat("plaster", cur, new Vector2(6f, 1f),
                        0.3f, 0f, 0.4f);
                case "Billboard":
                    return TexMat("plaster", cur, new Vector2(4f, 2f),
                        0.35f, 0f, 0.3f);
                case "Window": case "ShopfrontGlass": case "CabinGlass":
                case "Windshield": case "RearGlass": case "SideGlass":
                case "Sunroof": case "BusWindow": case "BusWindshield":
                case "BusRearWindow": case "BusDoorGlass":
                case "CngWindshield": case "HelmetVisor":
                    // Lit windows keep their warm colour via emission tint.
                    if (cur.r > 0.6f && cur.g > 0.45f)
                        return TexMat("glass", cur, Vector2.one, 0.85f, 0.05f,
                            0.15f, 0.55f);
                    return TexMat("glass", Color.white, Vector2.one,
                        0.94f, 0.12f, 0.15f);
                case "SignBoard":
                    return TexMat("sign", cur, Vector2.one, 0.45f, 0f, 0.35f);
                case "ShopShutter":
                    return TexMat("shutter", new Color(0.72f, 0.75f, 0.78f),
                        new Vector2(1f, 1f), 0.55f, 0.55f, 0.9f);
                case "Canopy": case "CanopyTop": case "MedianBush":
                    return TexMat("foliage",
                        new Color(cur.r * 3.4f, cur.g * 2.6f, cur.b * 3.4f),
                        new Vector2(3f, 3f), 0.18f, 0f, 0.85f);
                case "Trunk": case "Branch":
                    return TexMat("bark", new Color(0.62f, 0.50f, 0.38f),
                        new Vector2(2f, 3f), 0.2f, 0f, 1.0f);
                case "Tyre": case "MotoTyre": case "Wheel":
                    return TexMat("tyre", new Color(0.30f, 0.30f, 0.31f),
                        new Vector2(6f, 1f), 0.32f, 0f, 0.9f);
                case "TyreTread":
                    return FlatMat(new Color(0.05f, 0.05f, 0.055f), 0.25f);
                case "CngCanvasRoof": case "CngRoofValance":
                case "RickshawHoodTrim":
                    return TexMat("canvas", cur, new Vector2(3f, 3f),
                        0.3f, 0f, 0.6f);
                case "WaterTank":
                    return TexMat("plaster", new Color(0.14f, 0.14f, 0.15f),
                        new Vector2(4f, 2f), 0.5f, 0f, 0.3f);
                // Vehicle paint: flake texture + clearcoat-ish sheen.
                case "SedanBody": case "SedanShoulder": case "Hood":
                case "Roof": case "BusBody": case "BusRoof":
                case "CngBody": case "CngShoulder": case "CngCowl":
                case "Body": case "BodyShoulder": case "MotoTank":
                case "MotoMudguard": case "BusDoor":
                    return TexMat("paint", cur, new Vector2(2f, 2f),
                        0.94f, 0.32f, 0.12f);
                case "BusStripe": case "CngStripe": case "RickshawStripe":
                    return TexMat("paint", cur, new Vector2(4f, 1f),
                        0.85f, 0.2f, 0.1f);
                case "Headlight": case "BusHeadlight": case "CngHeadlight":
                case "MotoHeadlight": case "FogLamp":
                    return TexMat("lens", new Color(1f, 0.97f, 0.88f),
                        Vector2.one, 0.9f, 0.1f, 0.5f, 0.7f);
                case "Mirror": case "MirrorGlass": case "BusMirror":
                case "CngMirror": case "MotoMirror":
                    return FlatMat(new Color(0.72f, 0.80f, 0.88f), 0.97f, 0.9f);
                case "AlloyRim": case "RimSpoke": case "WheelHub":
                case "GrilleBadge": case "GrilleSlat":
                    return FlatMat(new Color(0.74f, 0.76f, 0.79f), 0.92f, 0.85f);
                case "Plate": case "FrontPlate": case "RearPlate":
                case "BusPlate": case "BusRearPlate": case "CngFrontPlate":
                case "CngRearPlate": case "MotoPlate":
                    return TexMat("sign", new Color(0.96f, 0.96f, 0.93f),
                        Vector2.one, 0.4f, 0f, 0.2f);
                case "Sneaker": case "SneakerToe":
                    return TexMat("fabric", Color.white, new Vector2(4f, 4f),
                        0.45f, 0f, 0.6f);
                case "SneakerSole":
                    return TexMat("tyre", new Color(0.35f, 0.35f, 0.36f),
                        new Vector2(3f, 1f), 0.4f, 0f, 0.7f);
                case "Sandal":
                    return TexMat("fabric", new Color(0.42f, 0.28f, 0.16f),
                        new Vector2(3f, 3f), 0.5f, 0f, 0.5f);
            }
            if (hero && (n == "HoodieTorso" || n == "Hood" || n == "Shoulders" ||
                         n == "Arm" || n == "HoodRim" || n == "CargoLeg" ||
                         n == "CargoPocket"))
                // Lift near-black cloth so weave/bump reads in sunlight.
                return TexMat("fabric", new Color(0.16f, 0.16f, 0.18f),
                    new Vector2(5f, 5f), 0.32f, 0f, 0.85f);
            if (ped && (n == "Panjabi" || n == "PanjabiSkirt" ||
                        n == "Shoulders" || n == "Arm" || n == "PanjabiCollar"))
                return TexMat("fabric", cur, new Vector2(5f, 5f),
                    0.3f, 0f, 0.7f);
            if (ped && n == "Lungi")
                return TexMat("canvas", cur, new Vector2(4f, 2f),
                    0.3f, 0f, 0.6f);
            return null;
        }

        // ---------------- road detail ----------------
        private void BuildRoadDetail(Transform root)
        {
            var puddleMat = TexMat("puddle", Color.white, Vector2.one,
                0.97f, 0.25f, 0f);
            MakeTransparent(puddleMat);
            float[,] puddles = { { -4.6f, 6f, 3.4f, 1.7f }, { 1.8f, 21f, 2.8f, 1.4f },
                { -2.2f, 40f, 3.8f, 1.8f }, { 5.9f, 55f, 2.4f, 1.2f },
                { -5.8f, 64f, 3.0f, 1.5f }, { 0.4f, -9f, 3.2f, 1.6f } };
            for (int i = 0; i < puddles.GetLength(0); i++)
                Quad("Puddle4", new Vector3(puddles[i, 0], 0.035f, puddles[i, 1]),
                    new Vector2(puddles[i, 2], puddles[i, 3]), puddleMat, root,
                    Quaternion.Euler(-90f, 0f, i * 37f));

            var grateMat = TexMat("shutter", new Color(0.30f, 0.31f, 0.33f),
                new Vector2(1f, 3f), 0.6f, 0.6f, 0.9f);
            for (int i = 0; i < 10; i++)
            {
                float z = -14f + i * 13f;
                Box("DrainGrate4", new Vector3(-6.95f, 0.025f, z),
                    new Vector3(0.55f, 0.04f, 0.95f), grateMat, root);
                Box("DrainGrate4", new Vector3(6.95f, 0.025f, z + 6f),
                    new Vector3(0.55f, 0.04f, 0.95f), grateMat, root);
            }
            var manholeMat = TexMat("concrete", new Color(0.34f, 0.34f, 0.35f),
                new Vector2(2f, 2f), 0.55f, 0.5f, 0.8f);
            float[,] manholes = { { -3.4f, 14f }, { 2.6f, 33f }, { -1.2f, 58f } };
            for (int i = 0; i < manholes.GetLength(0); i++)
            {
                var ring = Part(PrimitiveType.Cylinder, "ManholeRing4",
                    new Vector3(manholes[i, 0], 0.02f, manholes[i, 1]),
                    new Vector3(0.98f, 0.025f, 0.98f),
                    FlatMat(new Color(0.12f, 0.12f, 0.13f), 0.5f, 0.4f), root);
                var lid = Part(PrimitiveType.Cylinder, "Manhole4",
                    new Vector3(manholes[i, 0], 0.035f, manholes[i, 1]),
                    new Vector3(0.86f, 0.03f, 0.86f), manholeMat, root);
                Box("ManholeSlot4", new Vector3(manholes[i, 0], 0.055f, manholes[i, 1]),
                    new Vector3(0.4f, 0.012f, 0.07f),
                    FlatMat(new Color(0.08f, 0.08f, 0.09f), 0.5f), root);
            }
            // Speed breakers with worn yellow paint + black bands.
            var breakerMat = TexMat("wornpaint", new Color(0.95f, 0.72f, 0.12f),
                new Vector2(6f, 1f), 0.4f, 0f, 0.5f);
            foreach (float bz in new[] { 17f, 52f })
            {
                Box("SpeedBreaker4", new Vector3(-3.4f, 0.07f, bz),
                    new Vector3(7.6f, 0.14f, 0.75f), breakerMat, root);
                Box("SpeedBreaker4", new Vector3(6.1f, 0.07f, bz),
                    new Vector3(2.4f, 0.14f, 0.75f), breakerMat, root);
                for (int s = 0; s < 6; s++)
                    Box("BreakerBand4", new Vector3(-6.6f + s * 1.3f, 0.145f, bz),
                        new Vector3(0.55f, 0.012f, 0.72f),
                        FlatMat(new Color(0.07f, 0.07f, 0.08f), 0.4f), root);
            }
            // Grass tufts on median + footpath verges.
            var grassMat = TexMat("grass", Color.white, new Vector2(2f, 2f),
                0.2f, 0f, 0.7f);
            var rng = new System.Random(4242);
            for (int i = 0; i < 34; i++)
            {
                float z = -22f + i * 4.1f;
                float s = 0.45f + (float)rng.NextDouble() * 0.4f;
                Part(PrimitiveType.Sphere, "GrassTuft4",
                    new Vector3(4.8f + ((float)rng.NextDouble() - 0.5f) * 0.5f,
                        0.52f, z), new Vector3(s, s * 0.55f, s), grassMat, root);
                if (i % 2 == 0)
                {
                    float side = i % 4 == 0 ? -1f : 1f;
                    Part(PrimitiveType.Sphere, "GrassTuft4",
                        new Vector3(side * 13.05f, 0.34f, z + 1.8f),
                        new Vector3(s, s * 0.5f, s), grassMat, root);
                }
            }
        }

        // ---------------- building detail ----------------
        private void BuildBuildingDetail(Transform root)
        {
            var aoMat = TexMat("aograd", Color.white, Vector2.one, 0.2f, 0f, 0f);
            MakeTransparent(aoMat);
            var shopMat = TexMat("shop", Color.white, Vector2.one,
                0.35f, 0f, 0.2f, 0.5f);
            Color[] curtainTints = { new Color(0.88f, 0.84f, 0.76f),
                new Color(0.62f, 0.72f, 0.84f), new Color(0.84f, 0.66f, 0.60f),
                new Color(0.66f, 0.80f, 0.68f) };
            var copingMat = TexMat("concrete", new Color(0.80f, 0.78f, 0.72f),
                new Vector2(8f, 1f), 0.3f, 0f, 0.5f);
            var antennaMat = FlatMat(new Color(0.35f, 0.36f, 0.38f), 0.6f, 0.7f);
            var bulkMat = TexMat("plaster", new Color(0.76f, 0.72f, 0.64f),
                new Vector2(2f, 2f), 0.25f, 0f, 0.5f);

            for (int i = 0; i < 12; i++)
            {
                float zL = -18f + i * 11f, zR = zL + 5f;
                float height = 10f + (i % 4) * 3.5f;
                foreach (int sideSign in new[] { -1, 1 })
                {
                    float zz = sideSign < 0 ? zL : zR;
                    float faceX = sideSign * 13.38f;
                    var facing = Quaternion.Euler(0f, sideSign < 0 ? 90f : -90f, 0f);
                    // Shop interior shelves behind the mullions + warm glow.
                    if (i % 3 != 2)
                        Quad("ShopInterior4", new Vector3(sideSign * 13.33f, 1.45f, zz),
                            new Vector2(8.4f, 2.3f), shopMat, root, facing);
                    // Base AO / splash-grime gradient strip.
                    Quad("WallBaseAO4", new Vector3(sideSign * 13.30f, 0.62f, zz),
                        new Vector2(9.8f, 1.25f), aoMat, root, facing);
                    // Parapet coping strip along the street edge.
                    Box("ParapetCoping4",
                        new Vector3(sideSign * 13.62f, height + 0.56f, zz),
                        new Vector3(0.55f, 0.14f, 10.4f), copingMat, root);
                    // Curtains on a deterministic subset of windows.
                    if (zz < 72f)
                    {
                        int floors = (int)(height / 3f);
                        for (int floor = 0; floor < floors; floor++)
                        for (int w = -1; w <= 1; w++)
                        {
                            if ((i * 11 + floor * 5 + w + (sideSign > 0 ? 2 : 0)) % 3 != 0)
                                continue;
                            var cmat = TexMat("curtain",
                                curtainTints[(i + floor + w + 3) % curtainTints.Length],
                                Vector2.one, 0.3f, 0f, 0.6f);
                            Quad("Curtain4",
                                new Vector3(sideSign * 13.37f, 3.4f + floor * 3f,
                                    zz + w * 2.6f - 0.38f),
                                new Vector2(0.82f, 1.62f), cmat, root, facing);
                        }
                    }
                    // Rooftop stair bulkhead + TV antenna on some roofs.
                    if (i % 2 == 0)
                        Box("RoofBulkhead4",
                            new Vector3(sideSign * 19.8f, height + 1.05f, zz + 2.2f),
                            new Vector3(2.6f, 2.1f, 3.2f), bulkMat, root);
                    if (i % 3 == 1)
                    {
                        float ax = sideSign * 16.6f, az = zz - 3.4f;
                        Part(PrimitiveType.Cylinder, "Antenna4",
                            new Vector3(ax, height + 2.4f, az),
                            new Vector3(0.05f, 2.4f, 0.05f), antennaMat, root);
                        for (int bar = 0; bar < 3; bar++)
                            Box("AntennaBar4",
                                new Vector3(ax, height + 3.1f + bar * 0.55f, az),
                                new Vector3(0.04f, 0.04f, 1.15f - bar * 0.28f),
                                antennaMat, root);
                    }
                }
            }
        }

        // ---------------- tree detail ----------------
        private void BuildTreeDetail(Transform root)
        {
            Color[] tints = { new Color(0.55f, 0.95f, 0.58f),
                new Color(0.68f, 1.05f, 0.64f), new Color(0.46f, 0.85f, 0.50f) };
            var vineMat = TexMat("foliage", new Color(0.48f, 0.88f, 0.52f),
                new Vector2(1f, 3f), 0.2f, 0f, 0.7f);
            var rng = new System.Random(777);
            for (int i = 0; i < 14; i++)
            {
                foreach (int sideSign in new[] { -1, 1 })
                {
                    float x = sideSign * 12.6f;
                    float z = -20f + i * 10f + (sideSign > 0 ? 5f : 0f);
                    // Two lower layered clusters (sunlit rim + shade layer).
                    for (int c = 0; c < 2; c++)
                    {
                        float a = (float)rng.NextDouble() * 6.283f;
                        float s = 1.25f + (float)rng.NextDouble() * 0.8f;
                        var mat = TexMat("foliage", tints[(i + c) % tints.Length],
                            new Vector2(3f, 3f), 0.18f, 0f, 0.85f);
                        Part(PrimitiveType.Sphere, "CanopyLayer4",
                            new Vector3(x + Mathf.Cos(a) * 1.55f,
                                4.35f + c * 0.85f, z + Mathf.Sin(a) * 1.55f),
                            new Vector3(s, s * 0.62f, s), mat, root);
                    }
                    // Hanging vines from the canopy edge.
                    if (z < 75f)
                    for (int vI = 0; vI < 2; vI++)
                    {
                        float a = (float)rng.NextDouble() * 6.283f;
                        float len = 0.9f + (float)rng.NextDouble() * 0.9f;
                        Part(PrimitiveType.Cylinder, "Vine4",
                            new Vector3(x + Mathf.Cos(a) * 1.8f,
                                4.7f - len * 0.5f, z + Mathf.Sin(a) * 1.8f),
                            new Vector3(0.14f, len * 0.5f, 0.14f), vineMat, root);
                    }
                }
            }
        }

        // ---------------- vehicle detail ----------------
        private void BuildVehicleDetail()
        {
            string[] vehicles = { "BlackSedan", "WhiteCar", "OncomingCar",
                "GreenCNG", "GreenCNG2", "OncomingCNG", "RedBus", "OncomingBus",
                "Motorcycle", "Motorcycle2", "OncomingBike", "Rickshaw",
                "OncomingRickshaw", "OncomingTruck" };
            string[] plateTexts = { "ঢাকা মেট্রো-গ\n১২-৩৪৫৬", "কুমিল্লা-গ\n১১-২৮৪৭",
                "ঢাকা মেট্রো-খ\n১৫-৯০২১", "কুমিল্লা-থ\n১৩-৪৪৫৫" };
            var chrome = FlatMat(new Color(0.78f, 0.80f, 0.84f), 0.92f, 0.85f);
            var darkTrim = FlatMat(new Color(0.06f, 0.06f, 0.07f), 0.5f);
            int vi = 0;
            foreach (string name in vehicles)
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                Transform root = go.transform;
                vi++;
                // Bangla number-plate text on every existing plate.
                foreach (var child in root.GetComponentsInChildren<Transform>())
                {
                    if (!child.name.Contains("Plate")) continue;
                    Vector3 local = root.InverseTransformPoint(child.position);
                    bool front = local.z > 0f;
                    float w = Mathf.Max(child.localScale.x, 0.3f);
                    Text(plateTexts[(vi + (front ? 0 : 1)) % plateTexts.Length],
                        local + new Vector3(0f, 0f, front ? 0.035f : -0.035f),
                        w * 0.055f, new Color(0.08f, 0.10f, 0.14f),
                        front ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity,
                        root);
                }
                if (name.Contains("Bus"))
                {
                    // Second livery stripe + operator name on both flanks.
                    var stripe = TexMat("paint", new Color(0.94f, 0.94f, 0.92f),
                        new Vector2(6f, 1f), 0.8f, 0.15f, 0.1f);
                    Box("BusLivery4", new Vector3(0f, 1.62f, 0f),
                        new Vector3(2.54f, 0.16f, 9.04f), stripe, root);
                    foreach (float side in new[] { -1f, 1f })
                        Text("কুমিল্লা পরিবহন", new Vector3(side * 1.30f, 1.38f, -0.4f),
                            0.085f, Color.white,
                            Quaternion.Euler(0f, side > 0 ? -90f : 90f, 0f), root);
                    foreach (float side in new[] { -1f, 1f })
                    foreach (float wz in new[] { -2.9f, 2.9f })
                        Box("Mudflap4", new Vector3(side * 1.18f, 0.28f, wz - 0.62f),
                            new Vector3(0.42f, 0.5f, 0.05f), darkTrim, root);
                }
                else if (name.Contains("CNG"))
                {
                    Text("সিএনজি", new Vector3(0f, 1.28f, -1.34f), 0.07f,
                        new Color(0.95f, 0.85f, 0.25f), Quaternion.identity, root);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Box("Mudflap4", new Vector3(side * 0.68f, 0.24f, -1.36f),
                            new Vector3(0.34f, 0.42f, 0.04f), darkTrim, root);
                        // Chrome side guard rail.
                        Box("CngGuard4", new Vector3(side * 0.74f, 0.62f, -0.35f),
                            new Vector3(0.04f, 0.05f, 1.7f), chrome, root);
                    }
                }
                else if (name.Contains("Sedan") || name.Contains("Car"))
                {
                    // Shark-fin antenna, fuel flap, chrome beltline.
                    var fin = Box("SharkFin4", new Vector3(0f, 1.56f, -0.95f),
                        new Vector3(0.05f, 0.14f, 0.30f), darkTrim, root);
                    fin.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
                    var flap = Part(PrimitiveType.Cylinder, "FuelFlap4",
                        new Vector3(0.955f, 0.78f, -1.75f),
                        new Vector3(0.20f, 0.015f, 0.20f), chrome, root);
                    flap.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    foreach (float side in new[] { -1f, 1f })
                        Box("Beltline4", new Vector3(side * 0.955f, 0.90f, 0f),
                            new Vector3(0.025f, 0.035f, 3.9f), chrome, root);
                }
                else if (name.Contains("Rickshaw"))
                {
                    foreach (float side in new[] { -1f, 1f })
                        Box("RickshawTrim4", new Vector3(side * 0.64f, 0.55f, 0f),
                            new Vector3(0.04f, 0.10f, 2.3f),
                            TexMat("paint", new Color(0.92f, 0.72f, 0.18f),
                                new Vector2(4f, 1f), 0.7f, 0.1f, 0.1f), root);
                }
            }
        }

        // ---------------- hero detail ----------------
        private static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>())
                if (t.name == name) return t;
            return null;
        }

        private void BuildHeroDetail()
        {
            var heroGo = GameObject.Find("Yasin_XENO_Hero");
            if (heroGo == null) return;
            Transform hero = heroGo.transform;
            // Proportion refinement: slightly smaller head, longer neck,
            // broader/lower shoulder line.
            var head = FindDeep(hero, "Head");
            if (head != null)
            {
                head.localScale = new Vector3(0.43f, 0.52f, 0.45f);
                head.localPosition = new Vector3(0f, 1.83f, 0f);
                head.GetComponent<Renderer>().sharedMaterial =
                    FlatMat(new Color(0.63f, 0.43f, 0.29f), 0.38f);
            }
            var neck = FindDeep(hero, "Neck");
            if (neck != null)
            {
                neck.localScale = new Vector3(0.19f, 0.19f, 0.19f);
                neck.localPosition = new Vector3(0f, 1.61f, 0f);
            }
            var shoulders = FindDeep(hero, "Shoulders");
            if (shoulders != null)
            {
                shoulders.localScale = new Vector3(0.82f, 0.34f, 0.44f);
                shoulders.localPosition = new Vector3(0f, 1.45f, 0f);
            }
            var stitch = FlatMat(new Color(0.55f, 0.58f, 0.62f), 0.4f);
            var dark = FlatMat(new Color(0.10f, 0.10f, 0.11f), 0.35f);
            // Kangaroo-pocket outline stitching + zipper guard strip.
            Box("PocketStitchTop4", new Vector3(0f, 1.02f, -0.235f),
                new Vector3(0.34f, 0.018f, 0.015f), stitch, hero);
            foreach (float side in new[] { -1f, 1f })
            {
                var diag = Box("PocketStitchDiag4",
                    new Vector3(side * 0.185f, 0.94f, -0.235f),
                    new Vector3(0.018f, 0.20f, 0.015f), stitch, hero);
                diag.transform.localRotation = Quaternion.Euler(0f, 0f, side * 32f);
                // Drawstring metal eyelets.
                var eye = Part(PrimitiveType.Cylinder, "Eyelet4",
                    new Vector3(side * 0.10f, 1.52f, -0.215f),
                    new Vector3(0.045f, 0.012f, 0.045f),
                    FlatMat(new Color(0.70f, 0.72f, 0.75f), 0.9f, 0.85f), hero);
                eye.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            Box("ZipGuard4", new Vector3(0.035f, 1.20f, -0.228f),
                new Vector3(0.045f, 0.62f, 0.012f), dark, hero);
            // Cargo pocket buttons + sneaker toe cap / midsole stripe.
            foreach (float side in new[] { -1f, 1f })
            {
                Transform leg = hero.Find(side < 0 ? "LegPivotL" : "LegPivotR");
                if (leg == null) continue;
                var btn = Part(PrimitiveType.Cylinder, "CargoButton4",
                    new Vector3(side * 0.215f, -0.20f, -0.05f),
                    new Vector3(0.05f, 0.012f, 0.05f), stitch, leg);
                btn.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Box("MidsoleStripe4", new Vector3(0f, -0.845f, -0.10f),
                    new Vector3(0.275f, 0.022f, 0.50f),
                    FlatMat(new Color(0.05f, 0.65f, 0.85f), 0.5f), leg);
                Part(PrimitiveType.Sphere, "ToeCap4",
                    new Vector3(0f, -0.775f, -0.335f),
                    new Vector3(0.235f, 0.10f, 0.14f),
                    TexMat("fabric", new Color(0.88f, 0.88f, 0.90f),
                        new Vector2(4f, 4f), 0.5f, 0f, 0.6f), leg);
                // Crossed lace bars over the tongue.
                for (int lace = 0; lace < 3; lace++)
                {
                    var bar = Box("LaceCross4",
                        new Vector3(0f, -0.715f, -0.15f - lace * 0.075f),
                        new Vector3(0.17f, 0.016f, 0.035f),
                        FlatMat(new Color(0.92f, 0.92f, 0.94f), 0.45f), leg);
                    bar.transform.localRotation =
                        Quaternion.Euler(0f, lace % 2 == 0 ? 24f : -24f, 0f);
                }
            }
        }

        // ---------------- pedestrian detail ----------------
        private void BuildPedestrianDetail()
        {
            Color[] skins = { new Color(0.63f, 0.43f, 0.29f),
                new Color(0.54f, 0.35f, 0.23f), new Color(0.71f, 0.49f, 0.33f),
                new Color(0.47f, 0.30f, 0.20f), new Color(0.58f, 0.39f, 0.26f),
                new Color(0.67f, 0.46f, 0.31f) };
            Color[] straps = { new Color(0.35f, 0.20f, 0.12f),
                new Color(0.12f, 0.12f, 0.14f), new Color(0.45f, 0.16f, 0.14f),
                new Color(0.16f, 0.30f, 0.42f) };
            string[] skinParts = { "Head", "Hand", "Neck", "Nose", "Ear", "Foot" };
            for (int i = 0; i < 12; i++)
            {
                var npcGo = GameObject.Find("Pedestrian_" + i);
                if (npcGo == null) continue;
                Transform npc = npcGo.transform;
                var skinMat = FlatMat(skins[i % skins.Length], 0.38f);
                foreach (var t in npc.GetComponentsInChildren<Transform>())
                {
                    foreach (string sp in skinParts)
                        if (t.name == sp)
                            t.GetComponent<Renderer>().sharedMaterial = skinMat;
                    if (t.name == "SandalStrap")
                        t.GetComponent<Renderer>().sharedMaterial =
                            TexMat("fabric", straps[i % straps.Length],
                                new Vector2(3f, 3f), 0.5f, 0f, 0.5f);
                }
                // Panjabi hem band in a darker shade of the cloth.
                var body = FindDeep(npc, "Panjabi");
                if (body != null)
                {
                    Color cloth = body.GetComponent<Renderer>()
                        .sharedMaterial.color;
                    var hem = Part(PrimitiveType.Cylinder, "PanjabiHem4",
                        new Vector3(0f, 0.46f, 0f),
                        new Vector3(0.57f, 0.045f, 0.43f),
                        TexMat("fabric", cloth * 0.82f, new Vector2(6f, 1f),
                            0.3f, 0f, 0.7f), npc);
                }
            }
        }
    }
}
