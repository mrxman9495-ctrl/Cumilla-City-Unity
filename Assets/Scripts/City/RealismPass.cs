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

        private static void ApplyTexture(string objectName, Texture2D texture, Vector2 tiling, float smoothness)
        {
            foreach (var go in GameObject.FindObjectsOfType<GameObject>())
            {
                if (go.name != objectName) continue;
                var renderer = go.GetComponent<Renderer>();
                if (renderer == null) continue;
                var material = renderer.material;
                material.mainTexture = texture;
                material.mainTextureScale = tiling;
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
                if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            }
        }

        private static Material Mat(Color color, float smoothness = 0.3f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { color = color };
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

        private static GameObject Box(string name, Vector3 pos, Vector3 scale, Color color, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = Mat(color);
            var collider = go.GetComponent<Collider>();
            if (collider) Destroy(collider);
            return go;
        }

        private void Start()
        {
            ApplyTexture("MainRoad", NoiseTexture(new Color(0.20f, 0.205f, 0.22f), 0.50f, 11), new Vector2(6, 60), 0.32f);
            ApplyTexture("LeftFootpath", NoiseTexture(new Color(0.66f, 0.61f, 0.53f), 0.22f, 23), new Vector2(4, 60), 0.28f);
            ApplyTexture("RightFootpath", NoiseTexture(new Color(0.66f, 0.61f, 0.53f), 0.22f, 29), new Vector2(4, 60), 0.28f);
            ApplyTexture("ShopBuildingL", NoiseTexture(new Color(0.82f, 0.79f, 0.72f), 0.18f, 37, true), new Vector2(3, 4), 0.22f);
            ApplyTexture("ShopBuildingR", NoiseTexture(new Color(0.78f, 0.74f, 0.68f), 0.18f, 41, true), new Vector2(3, 4), 0.22f);
            ApplyTexture("Window", NoiseTexture(new Color(0.16f, 0.30f, 0.42f), 0.35f, 53), new Vector2(1, 1), 0.92f);
            ApplyTexture("Canopy", NoiseTexture(new Color(0.13f, 0.29f, 0.14f), 0.85f, 61), new Vector2(3, 3), 0.03f);
            ApplyTexture("CanopyTop", NoiseTexture(new Color(0.14f, 0.30f, 0.15f), 0.85f, 67), new Vector2(3, 3), 0.03f);
            ApplyTexture("MedianBush", NoiseTexture(new Color(0.11f, 0.27f, 0.13f), 0.8f, 71), new Vector2(2, 2), 0.03f);
            ApplyTexture("Trunk", NoiseTexture(new Color(0.30f, 0.23f, 0.16f), 0.55f, 73, true), new Vector2(2, 4), 0.05f);
            ApplyTexture("Tile", NoiseTexture(new Color(0.60f, 0.56f, 0.49f), 0.20f, 79), new Vector2(3, 3), 0.18f);

            var root = new GameObject("RealismDetails").transform;
            BuildWires(root);
            BuildFacadeDetails(root);
            BuildWetPatches(root);
            BuildContactShadows(root);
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
                patch.transform.localScale = new Vector3(1.2f + (float)random.NextDouble() * 2.4f, 0.012f,
                    0.8f + (float)random.NextDouble() * 1.8f);
                patch.GetComponent<Renderer>().material =
                    Mat(new Color(0.24f, 0.29f, 0.34f, 0.08f), 0.85f);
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
    }
}
