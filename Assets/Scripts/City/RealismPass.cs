using UnityEngine;

namespace CumillaCity.City
{
    /// <summary>
    /// Procedural realism layer for the target street: asphalt/concrete noise,
    /// facade grime, overhead wires, posters, AC units, wet patches and
    /// contact shadows. Photo PBR textures and imported models replace this
    /// progressively; this pass makes the blockout read like the target photo.
    /// </summary>
    public class RealismPass : MonoBehaviour
    {
        private static Texture2D NoiseTexture(Color baseColor, float variation, int seed, bool streaks = false)
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var random = new System.Random(seed);
            float[] columnGrime = new float[size];
            for (int x = 0; x < size; x++) columnGrime[x] = (float)random.NextDouble();
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float grain = ((float)random.NextDouble() - 0.5f) * variation;
                float patch = Mathf.Sin(x * 0.045f + seed) * Mathf.Cos(y * 0.038f) * variation * 0.18f
                    + Mathf.Sin(x * 0.29f + seed) * Mathf.Sin(y * 0.25f) * variation * 0.30f
                    + Mathf.Sin(x * 0.19f + y * 0.13f) * variation * 0.22f;
                float streak = streaks ? -(columnGrime[x] > 0.93f ? 0.16f * (1f - y / (float)size) : 0f) : 0f;
                float v = 1f + grain + patch + streak;
                texture.SetPixel(x, y, new Color(baseColor.r * v, baseColor.g * v, baseColor.b * v, 1f));
            }
            texture.Apply(true);
            return texture;
        }


        // ---- Higher-detail procedural textures (pass 2) ----
        private static Texture2D MakeTex(int size, System.Func<int,int,System.Random,Color> fn, int seed)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 8 };
            var rng = new System.Random(seed);
            // Pre-roll per-pixel randoms so fn stays deterministic per texel.
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = fn(x, y, rng);
            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }

        private static float HashNoise(int x, int y, int seed)
        {
            int h = x * 374761393 + y * 668265263 + seed * 1274126177;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }

        private static Texture2D AsphaltTexture()
        {
            // Aggregate stones, tar patches, hairline cracks, dust.
            return MakeTex(512, (x, y, rng) =>
            {
                float stone = HashNoise(x / 2, y / 2, 11);
                float fine = HashNoise(x, y, 12);
                float patch = Mathf.Sin(x * 0.021f + 2f) * Mathf.Cos(y * 0.017f) * 0.5f + 0.5f;
                float v = 0.16f + stone * 0.10f + fine * 0.05f + patch * 0.035f;
                if (stone > 0.93f) v += 0.16f;              // pale aggregate
                if (stone < 0.06f) v -= 0.05f;              // dark tar fleck
                bool crack = Mathf.Abs(Mathf.Sin(x * 0.05f + Mathf.Sin(y * 0.03f) * 3f)) < 0.012f && (x + y) % 97 < 60;
                if (crack) v *= 0.55f;
                float warm = patch * 0.012f;                // dusty brown tint
                return new Color(v + warm, v + warm * 0.6f, v + 0.012f, 1f);
            }, 11);
        }

        private static Texture2D ConcreteTexture(Color baseColor, int seed)
        {
            return MakeTex(512, (x, y, rng) =>
            {
                float grain = HashNoise(x, y, seed) * 0.10f - 0.05f;
                float blotch = Mathf.Sin(x * 0.03f + seed) * Mathf.Cos(y * 0.025f) * 0.045f
                    + Mathf.Sin(x * 0.11f + y * 0.07f) * 0.025f;
                float grime = Mathf.Pow(HashNoise(x / 16, 0, seed + 1), 3f) * (1f - y / 512f) * 0.28f; // streaks
                float pock = HashNoise(x / 3, y / 3, seed + 2) > 0.965f ? -0.10f : 0f;
                float v = 1f + grain + blotch - grime + pock;
                return new Color(baseColor.r * v, baseColor.g * v, baseColor.b * v * 0.99f, 1f);
            }, seed);
        }

        private static Texture2D BrickTexture()
        {
            // Exposed brick courses with mortar, per-brick hue shift, grime.
            return MakeTex(512, (x, y, rng) =>
            {
                int rowH = 32, brickW = 96;
                int row = y / rowH;
                int offset = (row % 2) * (brickW / 2);
                int bx = (x + offset) % brickW;
                bool mortar = (y % rowH) < 4 || bx < 4;
                float brickId = HashNoise((x + offset) / brickW, row, 41);
                float grain = HashNoise(x, y, 42) * 0.14f - 0.07f;
                if (mortar)
                {
                    float m = 0.62f + grain;
                    return new Color(m, m * 0.96f, m * 0.90f, 1f);
                }
                float r = 0.44f + brickId * 0.16f + grain;
                float g = 0.28f + brickId * 0.10f + grain * 0.7f;
                float b = 0.20f + brickId * 0.06f + grain * 0.5f;
                float soot = Mathf.Pow(HashNoise(x / 24, 0, 43), 2f) * 0.18f;
                return new Color(r - soot, g - soot, b - soot, 1f);
            }, 41);
        }

        private static Texture2D ShutterTexture()
        {
            // Corrugated roller-shutter ribs with rust at the bottom.
            return MakeTex(256, (x, y, rng) =>
            {
                float rib = Mathf.Sin(y * Mathf.PI * 2f / 18f) * 0.5f + 0.5f;
                float v = 0.42f + rib * 0.30f + (HashNoise(x, y, 51) - 0.5f) * 0.08f;
                float rust = y < 36 ? (1f - y / 36f) * HashNoise(x / 6, y / 6, 52) * 0.35f : 0f;
                return new Color(v + rust * 0.5f, v - rust * 0.15f, v + 0.03f - rust * 0.3f, 1f);
            }, 51);
        }

        private static Texture2D GlassTexture()
        {
            // Dark glass with diagonal sky-reflection streaks and mullion
            // shadow lines; slight green-blue tint like shopfront glass.
            return MakeTex(256, (x, y, rng) =>
            {
                float diag = Mathf.Sin((x + y * 1.6f) * 0.045f) * 0.5f + 0.5f;
                float streak = Mathf.Pow(diag, 6f) * 0.38f;
                float topGlow = (y / 256f) * 0.10f;
                float dust = HashNoise(x / 8, y / 8, 61) * 0.03f;
                return new Color(0.10f + streak * 0.75f + dust,
                                 0.17f + streak * 0.85f + topGlow * 0.5f,
                                 0.23f + streak + topGlow, 1f);
            }, 61);
        }

        private static Texture2D FoliageTexture()
        {
            return MakeTex(256, (x, y, rng) =>
            {
                float leaf = HashNoise(x / 3, y / 3, 71);
                float clump = Mathf.Sin(x * 0.09f) * Mathf.Cos(y * 0.08f) * 0.5f + 0.5f;
                float g = 0.10f + leaf * 0.15f + clump * 0.05f;
                return new Color(g * 0.45f, g, g * 0.5f, 1f);
            }, 71);
        }

        private static void ApplyTexture(string objectName, Texture2D texture, Vector2 tiling, float smoothness)
        {
            foreach (var go in GameObject.FindObjectsOfType<GameObject>())
            {
                if (go.name != objectName) continue;
                var renderer = go.GetComponent<Renderer>();
                if (renderer == null) continue;
                var material = renderer.material;
                // Texture carries the albedo now; keep only a hint of the
                // original flat colour so it does not multiply to black.
                material.color = Color.Lerp(Color.white, material.color, 0.22f);
                material.mainTexture = texture;
                material.mainTextureScale = tiling;
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
                if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            }
        }


        private static void ApplyTextureAlternate(string objectName, Texture2D a, Texture2D b,
            Vector2 tilingA, Vector2 tilingB, float smoothness)
        {
            int index = 0;
            foreach (var go in GameObject.FindObjectsOfType<GameObject>())
            {
                if (go.name != objectName) continue;
                var renderer = go.GetComponent<Renderer>();
                if (renderer == null) continue;
                bool useB = index++ % 3 == 1; // every 3rd building exposed brick
                var material = renderer.material;
                material.mainTexture = useB ? b : a;
                material.mainTextureScale = useB ? tilingB : tilingA;
                if (useB) material.color = Color.white;
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            }
        }

        private static Material Mat(Color color, float smoothness = 0.3f, float emission = 0f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { color = color };
            if (emission > 0f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (color.a < 0.99f)
            {
                // URP Lit is opaque by default, so alpha was ignored and
                // wet patches/contact shadows rendered as solid discs.
                material.SetFloat("_Surface", 1f); // Transparent
                material.SetFloat("_Blend", 0f);   // Alpha blend
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            return material;
        }

        private static GameObject Box(string name, Vector3 pos, Vector3 scale, Color color, Transform parent,
            float smoothness = 0.3f, float emission = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = Mat(color, smoothness, emission);
            var collider = go.GetComponent<Collider>();
            if (collider) Destroy(collider);
            return go;
        }

        private void Start()
        {
            ApplyTexture("MainRoad", AsphaltTexture(), new Vector2(5, 50), 0.30f);
            ApplyTexture("ShopfrontGlass", GlassTexture(), new Vector2(4, 1), 0.95f);
            ApplyTexture("ShopShutter", ShutterTexture(), new Vector2(2, 2), 0.55f);
            ApplyTexture("Zebra", ConcreteTexture(new Color(0.80f,0.80f,0.77f), 83), new Vector2(1, 2), 0.25f);
            ApplyTexture("LaneDash", ConcreteTexture(new Color(0.82f,0.82f,0.79f), 89), new Vector2(1, 2), 0.25f);
            ApplyTexture("KerbWhite", ConcreteTexture(new Color(0.78f,0.78f,0.75f), 97), new Vector2(1, 2), 0.3f);
            ApplyTexture("GatePillarL", ConcreteTexture(new Color(0.76f,0.74f,0.68f), 101), new Vector2(1, 4), 0.25f);
            ApplyTexture("GatePillarR", ConcreteTexture(new Color(0.76f,0.74f,0.68f), 103), new Vector2(1, 4), 0.25f);
            ApplyTexture("LeftFootpath", ConcreteTexture(new Color(0.64f, 0.59f, 0.51f), 23), new Vector2(3, 50), 0.28f);
            ApplyTexture("RightFootpath", ConcreteTexture(new Color(0.64f, 0.59f, 0.51f), 29), new Vector2(3, 50), 0.28f);
            ApplyTexture("ShopBuildingL", ConcreteTexture(new Color(0.80f, 0.76f, 0.69f), 37), new Vector2(3, 4), 0.22f);
            ApplyTextureAlternate("ShopBuildingR", ConcreteTexture(new Color(0.77f, 0.72f, 0.66f), 43), BrickTexture(), new Vector2(3, 4), new Vector2(2.5f, 5f), 0.25f);
            ApplyTexture("Window", GlassTexture(), new Vector2(1, 1), 0.92f);
            ApplyTexture("Canopy", FoliageTexture(), new Vector2(3, 3), 0.03f);
            ApplyTexture("CanopyTop", FoliageTexture(), new Vector2(3, 3), 0.03f);
            ApplyTexture("MedianBush", FoliageTexture(), new Vector2(2, 2), 0.03f);
            ApplyTexture("Trunk", NoiseTexture(new Color(0.30f, 0.23f, 0.16f), 0.55f, 73, true), new Vector2(2, 4), 0.05f);
            ApplyTexture("Tile", ConcreteTexture(new Color(0.60f, 0.56f, 0.49f), 79), new Vector2(2, 2), 0.18f);

            var root = new GameObject("RealismDetails").transform;
            BuildWires(root);
            BuildFacadeDetails(root);
            BuildWetPatches(root);
            BuildContactShadows(root);
            BuildShopInteriors(root);
            BuildStreetClutter(root);
            BuildRailings(root);
            BuildBanglaSigns(root);
            QualitySettings.shadowDistance = 140f;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        }

        private void BuildWires(Transform root)
        {
            var wireMaterial = Mat(new Color(0.03f, 0.03f, 0.035f), 0.15f);
            for (int side = -1; side <= 1; side += 2)
            for (int wire = 0; wire < 4; wire++)
            {
                var go = new GameObject("OverheadWire");
                go.transform.SetParent(root, false);
                var line = go.AddComponent<LineRenderer>();
                line.material = wireMaterial;
                line.widthMultiplier = 0.035f;
                line.positionCount = 49;
                for (int i = 0; i < 49; i++)
                {
                    float z = -28f + i * 3.1f;
                    float sag = Mathf.Abs(Mathf.Sin(i * 0.65f)) * -0.55f;
                    line.SetPosition(i, new Vector3(side * (13.1f + wire * 0.22f), 8.4f + wire * 0.38f + sag, z));
                }
            }
            // Cross-street tangled wires like Kandirpar reference photos.
            for (int i = 0; i < 14; i++)
            {
                var go = new GameObject("CrossWire");
                go.transform.SetParent(root, false);
                var line = go.AddComponent<LineRenderer>();
                line.material = wireMaterial;
                line.widthMultiplier = 0.03f;
                line.positionCount = 17;
                float z = -12f + i * 8.5f;
                for (int p = 0; p < 17; p++)
                {
                    float t = p / 16f;
                    float x = Mathf.Lerp(-13f, 13f, t);
                    float y = 8.8f + Mathf.Sin(t * Mathf.PI) * -1.15f + (i % 3) * 0.25f;
                    line.SetPosition(p, new Vector3(x, y, z + Mathf.Sin(t * 9f) * 0.35f));
                }
            }
        }

        private void BuildFacadeDetails(Transform root)
        {
            Color[] posterColors =
            {
                new Color(0.68f, 0.30f, 0.24f), new Color(0.28f, 0.42f, 0.62f),
                new Color(0.76f, 0.60f, 0.28f), new Color(0.30f, 0.52f, 0.36f)
            };
            var random = new System.Random(97);
            for (int i = 0; i < 46; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -22f + i * 3.15f;
                Box("Poster", new Vector3(side * 13.28f, 1.55f + (i % 3) * 0.55f, z),
                    new Vector3(0.06f, 1.05f, 0.78f), posterColors[i % posterColors.Length], root);
                if (i % 2 == 0)
                    Box("ACUnit", new Vector3(side * 13.25f, 4.4f + (i % 4) * 1.35f, z + 1.2f),
                        new Vector3(0.55f, 0.62f, 0.95f), new Color(0.78f, 0.80f, 0.82f), root);
                if (i % 3 == 0)
                    Box("ShopAwning", new Vector3(side * 12.55f, 3.05f, z + 0.6f),
                        new Vector3(1.15f, 0.08f, 3.0f), posterColors[(i + 1) % posterColors.Length], root);
            }
            // Utility poles with crossarms.
            for (int i = 0; i < 12; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -24f + i * 12f;
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "UtilityPole";
                pole.transform.SetParent(root, false);
                pole.transform.position = new Vector3(side * 13.35f, 4.6f, z);
                pole.transform.localScale = new Vector3(0.22f, 4.6f, 0.22f);
                pole.GetComponent<Renderer>().material = Mat(new Color(0.34f, 0.32f, 0.30f));
                Destroy(pole.GetComponent<Collider>());
                Box("Crossarm", new Vector3(side * 13.35f, 8.75f, z), new Vector3(1.7f, 0.14f, 0.14f),
                    new Color(0.30f, 0.28f, 0.26f), root);
            }
        }

        private void BuildWetPatches(Transform root)
        {
            var random = new System.Random(131);
            for (int i = 0; i < 14; i++)
            {
                var patch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                patch.name = "WetPatch";
                patch.transform.SetParent(root, false);
                patch.transform.position = new Vector3(-6f + (float)random.NextDouble() * 11f, 0.025f,
                    -24f + i * 5.6f);
                patch.transform.localScale = new Vector3(0.9f + (float)random.NextDouble() * 1.6f, 0.012f,
                    0.8f + (float)random.NextDouble() * 1.8f);
                patch.GetComponent<Renderer>().material =
                    Mat(new Color(0.18f, 0.22f, 0.26f, 0.16f), 0.85f);
                Destroy(patch.GetComponent<Collider>());
            }
        }

        private void BuildContactShadows(Transform root)
        {
            foreach (var go in GameObject.FindObjectsOfType<GameObject>())
            {
                if (!go.name.StartsWith("Pedestrian_") && go.name != "Yasin_XENO_Hero") continue;
                var shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shadow.name = "ContactShadow";
                shadow.transform.SetParent(root, false);
                shadow.transform.position = go.transform.position + new Vector3(0.28f, 0.03f, 0.18f);
                shadow.transform.localScale = new Vector3(0.95f, 0.012f, 0.72f);
                shadow.GetComponent<Renderer>().material = Mat(new Color(0.02f, 0.02f, 0.025f, 0.42f), 0.1f);
                Destroy(shadow.GetComponent<Collider>());
            }
        }
        private void BuildShopInteriors(Transform root)
        {
            // Warm interior glow + shelf silhouettes just behind the
            // shopfront line, visible through/above the glass band.
            Color[] goods = { new Color(0.62f,0.38f,0.28f), new Color(0.35f,0.48f,0.58f),
                new Color(0.68f,0.58f,0.34f), new Color(0.40f,0.55f,0.42f), new Color(0.60f,0.44f,0.50f),
                new Color(0.78f,0.74f,0.66f) };
            var rng = new System.Random(211);
            for (int i = 0; i < 12; i++)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    float z = -18f + i * 11f + (side > 0 ? 5f : 0f);
                    if (i % 3 == 2) continue; // shuttered shop, no interior
                    Box("ShopInteriorGlow", new Vector3(side * 13.30f, 1.55f, z),
                        new Vector3(0.05f, 2.1f, 8.2f), new Color(0.74f, 0.60f, 0.42f), root, 0.4f, 0.28f);
                    for (int shelf = 0; shelf < 3; shelf++)
                    {
                        Box("ShopShelf", new Vector3(side * 13.24f, 0.85f + shelf * 0.62f, z),
                            new Vector3(0.10f, 0.06f, 7.6f), new Color(0.35f,0.28f,0.22f), root);
                        for (int item = 0; item < 9; item++)
                        {
                            if (rng.NextDouble() < 0.22) continue;
                            Box("ShopGoods", new Vector3(side * 13.22f, 1.05f + shelf * 0.62f,
                                    z - 3.4f + item * 0.85f),
                                new Vector3(0.12f, 0.26f + (float)rng.NextDouble() * 0.12f, 0.34f),
                                goods[rng.Next(goods.Length)], root, 0.45f);
                        }
                    }
                }
            }
        }

        private void BuildStreetClutter(Transform root)
        {
            var rng = new System.Random(307);
            Color[] crateColors = { new Color(0.25f,0.42f,0.58f), new Color(0.58f,0.32f,0.24f),
                new Color(0.32f,0.50f,0.36f), new Color(0.62f,0.52f,0.30f) };
            for (int i = 0; i < 26; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -20f + i * 5.1f + (float)rng.NextDouble() * 2f;
                float x = side * (12.35f + (float)rng.NextDouble() * 0.5f);
                int kind = i % 4;
                if (kind == 0) // stacked plastic crates
                {
                    int stack = 2 + rng.Next(3);
                    for (int c = 0; c < stack; c++)
                    {
                        var crate = Box("StreetCrate", new Vector3(x, 0.45f + c * 0.38f, z),
                            new Vector3(0.62f, 0.36f, 0.62f), crateColors[rng.Next(crateColors.Length)], root, 0.5f);
                        crate.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 24f - 12f, 0);
                    }
                }
                else if (kind == 1) // dustbin with lid + litter sack
                {
                    var bin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    bin.name = "Dustbin"; bin.transform.SetParent(root, false);
                    bin.transform.position = new Vector3(x, 0.65f, z);
                    bin.transform.localScale = new Vector3(0.62f, 0.85f, 0.62f);
                    bin.GetComponent<Renderer>().material = Mat(new Color(0.16f,0.38f,0.28f), 0.5f);
                    Destroy(bin.GetComponent<Collider>());
                    var lid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    lid.name = "DustbinLid"; lid.transform.SetParent(root, false);
                    lid.transform.position = new Vector3(x, 1.12f, z);
                    lid.transform.localScale = new Vector3(0.68f, 0.08f, 0.68f);
                    lid.GetComponent<Renderer>().material = Mat(new Color(0.12f,0.30f,0.22f), 0.5f);
                    Destroy(lid.GetComponent<Collider>());
                    var sack = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    sack.name = "LitterSack"; sack.transform.SetParent(root, false);
                    sack.transform.position = new Vector3(x - side * 0.55f, 0.42f, z + 0.3f);
                    sack.transform.localScale = new Vector3(0.55f, 0.62f, 0.55f);
                    sack.GetComponent<Renderer>().material = Mat(new Color(0.08f,0.08f,0.09f), 0.35f);
                    Destroy(sack.GetComponent<Collider>());
                }
                else if (kind == 2) // cardboard / sacks pile
                {
                    for (int b = 0; b < 3; b++)
                    {
                        var box = Box("CardboardBox", new Vector3(x + (float)rng.NextDouble() * 0.4f - 0.2f,
                                0.42f + b * 0.34f, z + (float)rng.NextDouble() * 0.4f - 0.2f),
                            new Vector3(0.7f, 0.34f, 0.55f), new Color(0.62f,0.48f,0.32f), root, 0.15f);
                        box.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 40f - 20f, 0);
                    }
                }
                else // parked bicycle hint: two wheels + frame bar
                {
                    foreach (float dz in new[] { -0.42f, 0.42f })
                    {
                        var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        wheel.name = "BicycleWheel"; wheel.transform.SetParent(root, false);
                        wheel.transform.position = new Vector3(x, 0.62f, z + dz);
                        wheel.transform.localScale = new Vector3(0.68f, 0.035f, 0.68f);
                        wheel.transform.rotation = Quaternion.Euler(0, 0, 90);
                        wheel.GetComponent<Renderer>().material = Mat(new Color(0.06f,0.06f,0.07f), 0.4f);
                        Destroy(wheel.GetComponent<Collider>());
                    }
                    var frameBar = Box("BicycleFrame", new Vector3(x, 0.95f, z),
                        new Vector3(0.05f, 0.05f, 0.85f), new Color(0.55f,0.15f,0.15f), root, 0.6f);
                    frameBar.transform.rotation = Quaternion.Euler(8f, 0, 0);
                }
            }
            // Drain grates + manhole covers on the road edge.
            for (int i = 0; i < 12; i++)
            {
                float z = -18f + i * 11f;
                Box("DrainGrate", new Vector3(-6.55f, 0.03f, z), new Vector3(0.55f, 0.03f, 0.9f),
                    new Color(0.10f,0.10f,0.11f), root, 0.6f);
                var manhole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                manhole.name = "Manhole"; manhole.transform.SetParent(root, false);
                manhole.transform.position = new Vector3(5.9f, 0.025f, z + 5f);
                manhole.transform.localScale = new Vector3(0.85f, 0.03f, 0.85f);
                manhole.GetComponent<Renderer>().material = Mat(new Color(0.16f,0.16f,0.17f), 0.55f);
                Destroy(manhole.GetComponent<Collider>());
            }
        }

        private void BuildRailings(Transform root)
        {
            // Footpath-edge railing segments (gaps at crossings/shops) and
            // median guard rail, galvanised steel.
            Color steel = new Color(0.55f, 0.58f, 0.60f);
            for (int seg = 0; seg < 16; seg++)
            {
                if (seg % 4 == 3) continue; // gap
                float z0 = -22f + seg * 8.5f;
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * 7.75f;
                    Box("RailingTop", new Vector3(x, 1.02f, z0 + 3.4f), new Vector3(0.06f, 0.06f, 6.8f), steel, root, 0.75f);
                    Box("RailingMid", new Vector3(x, 0.62f, z0 + 3.4f), new Vector3(0.05f, 0.05f, 6.8f), steel, root, 0.75f);
                    for (int post = 0; post < 5; post++)
                        Box("RailingPost", new Vector3(x, 0.62f, z0 + 0.3f + post * 1.55f),
                            new Vector3(0.07f, 0.85f, 0.07f), steel * 0.9f, root, 0.7f);
                }
            }
        }

        private void BuildBanglaSigns(Transform root)
        {
            // Vertical Bangla shop boards + transformer cans on poles.
            string[] words = { "চা স্টল", "ফার্মেসি", "হোটেল", "বই ঘর", "মোবাইল", "কাপড়" };
            Color[] boardColors = { new Color(0.85f,0.45f,0.10f), new Color(0.10f,0.55f,0.45f),
                new Color(0.70f,0.15f,0.20f), new Color(0.20f,0.35f,0.70f) };
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -14f + i * 12f;
                Box("BanglaBoard", new Vector3(side * 12.85f, 3.6f, z),
                    new Vector3(0.14f, 2.4f, 0.95f), boardColors[i % boardColors.Length], root, 0.4f);
                var go = new GameObject("BanglaSignText");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(side * 12.75f, 3.6f, z);
                go.transform.rotation = Quaternion.Euler(0, side < 0 ? -90 : 90, 0);
                var tm = go.AddComponent<TextMesh>();
                tm.text = words[i % words.Length];
                tm.fontSize = 72; tm.characterSize = 0.055f;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
                tm.color = Color.white;
            }
            // Pole transformers with cooling fins + insulator stacks.
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -18f + i * 24f;
                Box("Transformer", new Vector3(side * 13.0f, 6.9f, z),
                    new Vector3(0.85f, 1.25f, 0.85f), new Color(0.32f,0.36f,0.38f), root, 0.6f);
                for (int fin = 0; fin < 4; fin++)
                    Box("TransformerFin", new Vector3(side * 12.55f, 6.9f, z - 0.33f + fin * 0.22f),
                        new Vector3(0.06f, 1.1f, 0.10f), new Color(0.26f,0.30f,0.32f), root, 0.6f);
                for (int ins = 0; ins < 3; ins++)
                {
                    var insulator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    insulator.name = "Insulator"; insulator.transform.SetParent(root, false);
                    insulator.transform.position = new Vector3(side * 13.0f, 7.72f, z - 0.28f + ins * 0.28f);
                    insulator.transform.localScale = new Vector3(0.13f, 0.22f, 0.13f);
                    insulator.GetComponent<Renderer>().material = Mat(new Color(0.45f,0.28f,0.20f), 0.7f);
                    Destroy(insulator.GetComponent<Collider>());
                }
            }
        }
    }
}
