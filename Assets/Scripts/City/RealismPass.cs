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
                float patch = Mathf.Sin(x * 0.045f + seed) * Mathf.Cos(y * 0.038f) * variation * 0.55f;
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
            ApplyTexture("MainRoad", NoiseTexture(new Color(0.145f, 0.15f, 0.17f), 0.30f, 11), new Vector2(5, 50), 0.52f);
            ApplyTexture("LeftFootpath", NoiseTexture(new Color(0.66f, 0.61f, 0.53f), 0.22f, 23), new Vector2(4, 60), 0.28f);
            ApplyTexture("RightFootpath", NoiseTexture(new Color(0.66f, 0.61f, 0.53f), 0.22f, 29), new Vector2(4, 60), 0.28f);
            ApplyTexture("ShopBuildingL", NoiseTexture(new Color(0.82f, 0.79f, 0.72f), 0.18f, 37, true), new Vector2(3, 4), 0.22f);
            ApplyTexture("ShopBuildingR", NoiseTexture(new Color(0.78f, 0.74f, 0.68f), 0.18f, 41, true), new Vector2(3, 4), 0.22f);
            ApplyTexture("Window", NoiseTexture(new Color(0.16f, 0.30f, 0.42f), 0.35f, 53), new Vector2(1, 1), 0.92f);
            ApplyTexture("Canopy", LeafTexture(), new Vector2(3, 3), 0.08f);
            ApplyTexture("MedianBush", LeafTexture(), new Vector2(2, 2), 0.08f);
            ApplyTexture("Trunk", NoiseTexture(new Color(0.34f, 0.25f, 0.17f), 0.4f, 71, true), new Vector2(2, 4), 0.1f);
            SetupAtmosphere();
            PolishVehicles();

            var root = new GameObject("RealismDetails").transform;
            BuildWires(root);
            BuildFacadeDetails(root);
            BuildWetPatches(root);
            BuildContactShadows(root);
            QualitySettings.shadowDistance = 140f;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        }


        private static Texture2D LeafTexture()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var rnd = new System.Random(1234);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 0.6f
                        + Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.4f;
                float leaf = (float)rnd.NextDouble() > 0.92f ? 0.25f : 0f;
                tex.SetPixel(x, y, new Color(0.07f + n * 0.16f, 0.28f + n * 0.34f + leaf, 0.08f + n * 0.12f, 1f));
            }
            tex.Apply(true);
            return tex;
        }

        private static void SetupAtmosphere()
        {
            // Procedural sky, warm late-afternoon sun, distance haze (Kandirpar feel).
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                sky.SetFloat("_SunSize", 0.045f);
                sky.SetFloat("_SunSizeConvergence", 6f);
                sky.SetFloat("_AtmosphereThickness", 1.15f);
                sky.SetColor("_SkyTint", new Color(0.42f, 0.62f, 0.88f));
                sky.SetColor("_GroundColor", new Color(0.42f, 0.38f, 0.32f));
                sky.SetFloat("_Exposure", 1.25f);
                RenderSettings.skybox = sky;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.66f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.60f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.30f, 0.24f);
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.78f, 0.85f, 0.92f);
            RenderSettings.fogDensity = 0.0028f;
            QualitySettings.antiAliasing = 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowCascades = 4;
            QualitySettings.shadowDistance = 150f;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.softParticles = true;
            foreach (var light in FindObjectsOfType<Light>())
            {
                if (light.type != LightType.Directional) continue;
                light.intensity = 2.9f;
                light.color = new Color(1f, 0.93f, 0.80f);
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.92f;
                light.shadowBias = 0.03f;
                light.shadowNormalBias = 0.25f;
                light.transform.rotation = Quaternion.Euler(48f, -42f, 0f);
            }
            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.Skybox;
                Camera.main.farClipPlane = 420f;
                Camera.main.allowHDR = true;
                Camera.main.allowMSAA = true;
            }
            DynamicGI.UpdateEnvironment();
        }

        private static void PolishVehicles()
        {
            foreach (var go in GameObject.FindObjectsOfType<GameObject>())
            {
                var r = go.GetComponent<Renderer>();
                if (r == null) continue;
                if (go.name == "Body" || go.name == "CarBody")
                {
                    var m = r.material;
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.88f);
                    if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.88f);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.55f);
                }
                else if (go.name == "Cabin" || go.name == "CarCabin" || go.name == "Window")
                {
                    var m = r.material;
                    m.color = new Color(0.10f, 0.18f, 0.26f);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.95f);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.35f);
                }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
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
                new Color(0.88f, 0.22f, 0.18f), new Color(0.15f, 0.45f, 0.85f),
                new Color(0.95f, 0.72f, 0.15f), new Color(0.20f, 0.65f, 0.35f)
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
                        new Vector3(1.7f, 0.10f, 3.4f), posterColors[(i + 1) % posterColors.Length], root);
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
            for (int i = 0; i < 26; i++)
            {
                var patch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                patch.name = "WetPatch";
                patch.transform.SetParent(root, false);
                patch.transform.position = new Vector3(-6f + (float)random.NextDouble() * 11f, 0.025f,
                    -24f + i * 5.6f);
                patch.transform.localScale = new Vector3(1.2f + (float)random.NextDouble() * 2.4f, 0.012f,
                    0.8f + (float)random.NextDouble() * 1.8f);
                patch.GetComponent<Renderer>().material =
                    Mat(new Color(0.30f, 0.42f, 0.55f, 0.55f), 0.96f);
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
