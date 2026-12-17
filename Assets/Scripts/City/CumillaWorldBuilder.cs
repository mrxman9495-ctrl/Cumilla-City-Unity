using System.Collections.Generic;
using UnityEngine;

namespace CumillaCity.City
{
    /// <summary>
    /// Builds the first target-screen street at runtime: Cumilla gate road,
    /// footpaths, shops, billboards, trees, lamps, fruit cart and traffic.
    /// Detailed imported models will replace these blockout meshes in phases.
    /// </summary>
    public class CumillaWorldBuilder : MonoBehaviour
    {
        private readonly List<Transform> _traffic = new List<Transform>();
        private readonly List<float> _trafficSpeed = new List<float>();
        public static CumillaWorldBuilder Instance { get; private set; }
        /// <summary>Vehicles the player is driving; traffic AI skips them.</summary>
        public static readonly HashSet<Transform> PlayerDriven = new HashSet<Transform>();
        public IReadOnlyList<Transform> Traffic => _traffic;

        private static Material Mat(Color color, float smoothness = 0.25f, float emission = 0f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { color = color };
            if (emission > 0f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            return material;
        }

        private static GameObject Box(string name, Vector3 pos, Vector3 scale, Color color, Transform parent = null, float smoothness = 0.25f, float emission = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = Mat(color, smoothness, emission);
            if (parent) go.transform.SetParent(parent, true);
            return go;
        }

        private static GameObject Cylinder(string name, Vector3 pos, float radius, float height, Color color, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            go.GetComponent<Renderer>().material = Mat(color);
            if (parent) go.transform.SetParent(parent, true);
            return go;
        }

        private static GameObject Sphere(string name, Vector3 pos, Vector3 scale, Color color, Transform parent = null, float emission = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = Mat(color, 0.04f, emission);
            if (parent) go.transform.SetParent(parent, true);
            return go;
        }

        private static void Text(string text, Vector3 pos, float size, Color color, Quaternion rotation)
        {
            var go = new GameObject("Label_" + text);
            go.transform.position = pos;
            go.transform.rotation = rotation;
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
            Instance = this;
            BuildRoad();
            BuildGate();
            BuildShops();
            BuildStreetFurniture();
            BuildFruitCart();
            BuildTraffic();
            BuildLighting();
        }

        private void BuildRoad()
        {
            Box("MainRoad", new Vector3(0, -0.06f, 45), new Vector3(15, 0.12f, 150), new Color(0.16f, 0.17f, 0.19f), smoothness: 0.45f);
            Box("LeftFootpath", new Vector3(-10.5f, 0.08f, 45), new Vector3(6, 0.28f, 150), new Color(0.72f, 0.68f, 0.60f));
            Box("RightFootpath", new Vector3(10.5f, 0.08f, 45), new Vector3(6, 0.28f, 150), new Color(0.72f, 0.68f, 0.60f));
            Box("Median", new Vector3(4.8f, 0.22f, 45), new Vector3(1.1f, 0.45f, 150), new Color(0.62f, 0.64f, 0.62f));
            for (int i = 0; i < 36; i++)
            {
                float z = -25f + i * 4f;
                Box("LaneDash", new Vector3(-1.8f, 0.015f, z), new Vector3(0.18f, 0.02f, 2f), new Color(0.82f,0.83f,0.80f));
                Box("KerbBlack", new Vector3(-7.35f, 0.16f, z), new Vector3(0.35f, 0.32f, 2f), new Color(0.08f, 0.09f, 0.10f));
                Box("KerbWhite", new Vector3(-7.35f, 0.16f, z + 2f), new Vector3(0.35f, 0.32f, 2f), Color.white);
                if (i % 2 == 0)
                {
                    // Clustered, darker hedge instead of one bright blob.
                    Sphere("MedianBush", new Vector3(4.8f, 0.72f, z), new Vector3(1.0f, 0.72f, 1.25f), new Color(0.09f, 0.27f, 0.12f));
                    Sphere("MedianBush", new Vector3(4.65f, 0.88f, z + 0.45f), new Vector3(0.75f, 0.55f, 0.85f), new Color(0.12f, 0.33f, 0.14f));
                    Sphere("MedianBush", new Vector3(4.95f, 0.85f, z - 0.5f), new Vector3(0.7f, 0.5f, 0.8f), new Color(0.07f, 0.23f, 0.10f));
                }
            }
            Box("EdgeLineL", new Vector3(-6.9f, 0.015f, 45), new Vector3(0.16f, 0.02f, 150), new Color(0.80f,0.81f,0.78f));
            Box("EdgeLineR", new Vector3(6.9f, 0.015f, 45), new Vector3(0.16f, 0.02f, 150), new Color(0.80f,0.81f,0.78f));
            for (int i = 0; i < 7; i++)
                Box("Zebra", new Vector3(-5.4f + i * 1.8f, 0.02f, -4f), new Vector3(1.0f, 0.02f, 3.2f), new Color(0.78f,0.79f,0.76f));
            // Footpath tiles
            for (int x = 0; x < 4; x++)
                for (int z = 0; z < 42; z++)
                    Box("Tile", new Vector3(-12.8f + x * 1.55f, 0.235f, -24f + z * 3.4f),
                        new Vector3(1.42f, 0.025f, 3.2f),
                        (x + z) % 2 == 0 ? new Color(0.62f, 0.58f, 0.51f) : new Color(0.56f, 0.52f, 0.46f));
        }

        private void BuildGate()
        {
            var gate = new GameObject("CumillaGate").transform;
            Box("GatePillarL", new Vector3(-8.5f, 4.5f, 72), new Vector3(1.6f, 9, 1.6f), new Color(0.78f, 0.76f, 0.70f), gate);
            Box("GatePillarR", new Vector3(8.5f, 4.5f, 72), new Vector3(1.6f, 9, 1.6f), new Color(0.78f, 0.76f, 0.70f), gate);
            Box("GateBeam", new Vector3(0, 9.3f, 72), new Vector3(19, 2.5f, 1.4f), new Color(0.10f, 0.13f, 0.16f), gate);
            // TextMesh reads correctly from its local -Z side: no Y rotation
            // for a viewer approaching the gate from -Z (180 mirrored it).
            Text("কুমিল্লা\nCUMILLA", new Vector3(0, 9.3f, 71.2f), 0.16f, Color.white, Quaternion.identity);
            Cylinder("GateEmblem", new Vector3(-5.6f, 9.5f, 71.2f), 0.55f, 0.12f, new Color(0.05f, 0.55f, 0.30f), gate)
                .transform.rotation = Quaternion.Euler(90, 0, 0);
        }

        private void BuildShops()
        {
            string[] signs = { "OPPO", "SAMSUNG", "Raymond", "TEA STALL", "PHARMACY", "BOOK HOUSE" };
            Color[] signColors =
            {
                new Color(0.05f, 0.62f, 0.32f), new Color(0.08f, 0.25f, 0.78f),
                new Color(0.82f, 0.06f, 0.10f), new Color(0.92f, 0.55f, 0.10f),
                new Color(0.10f, 0.55f, 0.72f), new Color(0.45f, 0.25f, 0.65f)
            };
            for (int i = 0; i < 12; i++)
            {
                float z = -18f + i * 11f;
                float height = 10f + (i % 4) * 3.5f;
                Color[] wallPalette = { new Color(0.80f,0.76f,0.68f), new Color(0.76f,0.66f,0.60f),
                    new Color(0.70f,0.74f,0.76f), new Color(0.82f,0.72f,0.62f), new Color(0.74f,0.70f,0.66f) };
                Color wall = wallPalette[i % wallPalette.Length];
                Color wallR = wallPalette[(i + 2) % wallPalette.Length];
                Box("ShopBuildingL", new Vector3(-18f, height * 0.5f, z), new Vector3(9, height, 10), wall);
                Box("ShopBuildingR", new Vector3(18f, height * 0.5f, z + 5f), new Vector3(9, height, 10), wallR);
                // Ground-floor shopfront glass + step, so buildings meet the
                // footpath like shops instead of flat walls to the ground.
                Box("ShopfrontGlass", new Vector3(-13.42f, 1.45f, z), new Vector3(0.14f, 2.5f, 8.6f),
                    new Color(0.13f, 0.22f, 0.28f), smoothness: 0.9f);
                Box("ShopfrontGlass", new Vector3(13.42f, 1.45f, z + 5f), new Vector3(0.14f, 2.5f, 8.6f),
                    new Color(0.13f, 0.22f, 0.28f), smoothness: 0.9f);
                Box("ShopStep", new Vector3(-13.15f, 0.30f, z), new Vector3(0.7f, 0.18f, 9f),
                    new Color(0.55f, 0.52f, 0.47f));
                Box("ShopStep", new Vector3(13.15f, 0.30f, z + 5f), new Vector3(0.7f, 0.18f, 9f),
                    new Color(0.55f, 0.52f, 0.47f));
                // Mullions over the glass, warm interior glow strip under
                // the sign, and a ribbed roller shutter on every 3rd shop.
                foreach (float sideX in new[] { -13.32f, 13.32f })
                {
                    float zz = sideX < 0 ? z : z + 5f;
                    for (int m = -3; m <= 3; m++)
                        Box("ShopMullion", new Vector3(sideX, 1.45f, zz + m * 1.25f),
                            new Vector3(0.07f, 2.5f, 0.09f), new Color(0.16f,0.17f,0.18f), smoothness: 0.6f);
                    Box("ShopGlowStrip", new Vector3(sideX, 2.62f, zz),
                        new Vector3(0.06f, 0.10f, 8.4f), new Color(1.0f, 0.82f, 0.55f), smoothness: 0.4f);
                    if (i % 3 == 2)
                        Box("ShopShutter", new Vector3(sideX, 1.35f, zz + 2.6f),
                            new Vector3(0.08f, 2.3f, 2.6f), new Color(0.52f,0.55f,0.58f), smoothness: 0.55f);
                }
                // Rooftop water tanks, very Cumilla.
                Cylinder("WaterTank", new Vector3(-19.5f, height + 1.15f, z - 2.5f), 0.95f, 1.35f, new Color(0.07f,0.07f,0.08f));
                Cylinder("WaterTank", new Vector3(19.5f, height + 1.15f, z + 2.5f), 0.95f, 1.35f, new Color(0.07f,0.07f,0.08f));
                Box("Parapet", new Vector3(-18f, height + 0.25f, z), new Vector3(9.4f, 0.5f, 10.4f), wall * 0.82f);
                Box("Parapet", new Vector3(18f, height + 0.25f, z + 5f), new Vector3(9.4f, 0.5f, 10.4f), wallR * 0.82f);
                for (int floor = 0; floor < (int)(height / 3f); floor++)
                {
                    Box("FloorSlab", new Vector3(-13.42f, 2.95f + floor * 3f, z), new Vector3(0.18f, 0.16f, 10f), wall * 0.78f);
                    Box("FloorSlab", new Vector3(13.42f, 2.95f + floor * 3f, z + 5f), new Vector3(0.18f, 0.16f, 10f), wallR * 0.78f);
                }
                for (int floor = 0; floor < (int)(height / 3f); floor++)
                    for (int w = -1; w <= 1; w++)
                    {
                        Box("WindowFrame", new Vector3(-13.48f, 3.4f + floor * 3f, z + w * 2.6f),
                            new Vector3(0.10f, 1.9f, 1.9f), new Color(0.30f,0.30f,0.32f));
                        Box("WindowFrame", new Vector3(13.48f, 3.4f + floor * 3f, z + 5f + w * 2.6f),
                            new Vector3(0.10f, 1.9f, 1.9f), new Color(0.30f,0.30f,0.32f));
                        bool litL = (i * 7 + floor * 3 + w) % 5 == 0;
                        bool litR = (i * 5 + floor * 4 + w) % 6 == 0;
                        Box("Window", new Vector3(-13.45f, 3.4f + floor * 3f, z + w * 2.6f),
                            new Vector3(0.12f, 1.7f, 1.7f),
                            litL ? new Color(0.85f,0.70f,0.42f) : new Color(0.20f, 0.34f, 0.46f), smoothness: 0.85f);
                        Box("Window", new Vector3(13.45f, 3.4f + floor * 3f, z + 5f + w * 2.6f),
                            new Vector3(0.12f, 1.7f, 1.7f),
                            litR ? new Color(0.82f,0.68f,0.40f) : new Color(0.18f, 0.32f, 0.44f), smoothness: 0.85f);
                        // Window cross bars.
                        Box("WindowBar", new Vector3(-13.40f, 3.4f + floor * 3f, z + w * 2.6f),
                            new Vector3(0.05f, 1.7f, 0.07f), new Color(0.28f,0.28f,0.30f));
                        Box("WindowBar", new Vector3(13.40f, 3.4f + floor * 3f, z + 5f + w * 2.6f),
                            new Vector3(0.05f, 1.7f, 0.07f), new Color(0.28f,0.28f,0.30f));
                    }
                if (i < signs.Length)
                {
                    Box("SignBoard", new Vector3(-13.35f, 3.1f, z), new Vector3(0.35f, 1.15f, 7.5f), signColors[i]);
                    // -90 puts the TextMesh readable side (+local -Z) toward
                    // the road; +90 showed every shop sign mirrored.
                    Text(signs[i], new Vector3(-13.1f, 3.1f, z), 0.11f, Color.white, Quaternion.Euler(0, -90, 0));
                    Box("SignBoard", new Vector3(13.35f, 3.1f, z + 5f), new Vector3(0.35f, 1.15f, 7.5f), signColors[(i + 3) % signColors.Length]);
                    Text(signs[(i + 3) % signs.Length], new Vector3(13.1f, 3.1f, z + 5f), 0.11f, Color.white, Quaternion.Euler(0, 90, 0));
                }
            }
            // Heritage billboard from the target screen.
            Box("Billboard", new Vector3(-15f, 10.5f, 28), new Vector3(0.4f, 5.5f, 13), new Color(0.72f, 0.84f, 0.94f));
            Text("Cumilla\nA City of Heritage", new Vector3(-14.7f, 10.5f, 28), 0.13f,
                new Color(0.08f, 0.16f, 0.28f), Quaternion.Euler(0, -90, 0));
            Cylinder("MobileTower", new Vector3(-24, 18, 58), 0.35f, 36, new Color(0.45f, 0.30f, 0.28f));
        }

        private void BuildStreetFurniture()
        {
            for (int i = 0; i < 14; i++)
            {
                float z = -20f + i * 10f;
                Tree(new Vector3(-12.6f, 0, z));
                Tree(new Vector3(12.6f, 0, z + 5f));
                Lamp(new Vector3(-7.8f, 0, z + 3f), 1f);
                Lamp(new Vector3(7.8f, 0, z + 8f), -1f);
            }
        }

        private static void Tree(Vector3 pos)
        {
            var tree = new GameObject("Tree").transform;
            tree.position = pos;
            // Deterministic per-tree variation so the row is not identical.
            var rng = new System.Random(Mathf.RoundToInt(pos.x * 31f + pos.z * 17f) + 7919);
            Cylinder("Trunk", pos + Vector3.up * 2.2f, 0.20f, 4.4f, new Color(0.30f, 0.23f, 0.16f), tree);
            foreach (float side in new[] { -1f, 1f })
            {
                var branch = Cylinder("Branch", pos + new Vector3(side * 0.55f, 4.35f, side * 0.2f),
                    0.09f, 1.9f, new Color(0.28f, 0.21f, 0.15f), tree);
                branch.transform.rotation = Quaternion.Euler(side * 18f, 0, side * 42f);
            }
            // Many small, darker, offset canopy clusters instead of three
            // big bright-green cartoon spheres.
            Color[] greens =
            {
                new Color(0.10f, 0.24f, 0.12f), new Color(0.13f, 0.29f, 0.14f),
                new Color(0.16f, 0.33f, 0.16f), new Color(0.11f, 0.26f, 0.13f),
                new Color(0.19f, 0.36f, 0.18f)
            };
            for (int i = 0; i < 26; i++)
            {
                float angle = (float)(rng.NextDouble() * System.Math.PI * 2.0);
                float radius = (float)rng.NextDouble() * 1.7f;
                float y = 4.8f + (float)rng.NextDouble() * 1.9f - radius * 0.30f;
                float s = 0.85f + (float)rng.NextDouble() * 0.95f;
                Sphere("Canopy",
                    pos + new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius),
                    new Vector3(s, s * 0.78f, s), greens[rng.Next(greens.Length)], tree);
            }
            Sphere("CanopyTop", pos + new Vector3(0, 6.2f, 0),
                new Vector3(2.1f, 1.35f, 2.1f), greens[1], tree);
        }

        private static void Lamp(Vector3 pos, float direction)
        {
            Cylinder("LampPole", pos + Vector3.up * 4.5f, 0.09f, 9f, new Color(0.28f, 0.32f, 0.36f));
            Box("LampArm", pos + new Vector3(direction * 1.1f, 9f, 0), new Vector3(2.4f, 0.14f, 0.14f), new Color(0.28f, 0.32f, 0.36f));
            Sphere("LampHead", pos + new Vector3(direction * 2.2f, 8.9f, 0), new Vector3(0.55f, 0.22f, 0.35f), new Color(0.95f, 0.92f, 0.78f));
        }

        private void BuildFruitCart()
        {
            var cart = new GameObject("FruitCart").transform;
            cart.position = new Vector3(-11.5f, 0.25f, 4f);
            Box("CartBody", cart.position + Vector3.up * 1f, new Vector3(2.6f, 1.1f, 1.6f), new Color(0.16f, 0.36f, 0.52f), cart);
            for (int i = 0; i < 18; i++)
                Sphere("Fruit", cart.position + new Vector3(-1f + (i % 6) * 0.4f, 1.75f, -0.5f + (i / 6) * 0.45f),
                    Vector3.one * 0.34f, new Color(0.55f, 0.72f, 0.25f), cart);
            Cylinder("UmbrellaPole", cart.position + Vector3.up * 2.2f, 0.05f, 3f, new Color(0.35f, 0.30f, 0.26f), cart);
            var umbrella = Cylinder("Umbrella", cart.position + Vector3.up * 3.7f, 2.1f, 0.18f, new Color(0.92f, 0.25f, 0.16f), cart);
            umbrella.transform.localScale = new Vector3(4.2f, 0.09f, 4.2f);
            Sphere("UmbrellaYellow", cart.position + Vector3.up * 3.82f, new Vector3(2.6f, 0.22f, 2.6f), new Color(0.98f, 0.78f, 0.16f), cart);
            // Varied fruit piles, crates beside the cart, hanging bulb,
            // weighing scale and cart wheels.
            Color[] fruitColors = { new Color(0.85f,0.45f,0.12f), new Color(0.75f,0.15f,0.12f),
                new Color(0.95f,0.75f,0.20f), new Color(0.45f,0.65f,0.20f) };
            for (int pile = 0; pile < 4; pile++)
                for (int f = 0; f < 7; f++)
                    Sphere("FruitPile", cart.position + new Vector3(-0.95f + pile * 0.62f + (f % 3) * 0.16f,
                        1.92f + (f / 3) * 0.14f, 0.35f + (f % 2) * 0.18f),
                        Vector3.one * 0.20f, fruitColors[pile], cart);
            for (int c = 0; c < 3; c++)
                Box("FruitCrate", cart.position + new Vector3(1.7f, 0.35f + c * 0.42f, -0.4f + (c % 2) * 0.5f),
                    new Vector3(0.85f, 0.38f, 0.65f), new Color(0.55f,0.38f,0.22f), cart);
            Sphere("CartBulb", cart.position + new Vector3(0.7f, 3.15f, 0.5f), Vector3.one * 0.14f,
                new Color(1f,0.85f,0.55f), cart);
            Box("WeighScale", cart.position + new Vector3(-1.15f, 1.85f, 0.55f),
                new Vector3(0.45f, 0.10f, 0.45f), new Color(0.55f,0.57f,0.60f), cart, 0.7f);
            Cylinder("ScalePost", cart.position + new Vector3(-1.15f, 2.05f, 0.55f), 0.035f, 0.4f,
                new Color(0.4f,0.42f,0.45f), cart);
            foreach (float wx in new[] { -1.0f, 1.0f })
            {
                var cw = Cylinder("CartWheel", cart.position + new Vector3(wx, 0.32f, 0.85f), 0.32f, 0.10f,
                    new Color(0.08f,0.08f,0.09f), cart);
                cw.transform.rotation = Quaternion.Euler(0, 0, 90);
            }
        }

        private Transform Vehicle(string name, Vector3 pos, Vector3 size, Color color, float speed)
        {
            if (name.Contains("CNG")) return CngVehicle(name, pos, color, speed);
            if (name.Contains("Bus")) return BusVehicle(name, pos, color, speed);
            if (name.Contains("Sedan") || name.Contains("Car")) return SedanVehicle(name, pos, size, color, speed);
            var root = new GameObject(name).transform;
            root.position = pos;
            bool tall = size.z > 6f; // only bus/truck keep a boxy cabin; CNG gets a car-like cabin
            // Lower body, slightly tapered look via a rounded shoulder slab.
            Box("Body", pos + Vector3.up * (size.y * 0.52f), size, color, root, 0.8f);
            Sphere("BodyShoulder", pos + Vector3.up * (size.y * 0.94f),
                new Vector3(size.x * 0.98f, size.y * 0.42f, size.z * 0.94f), color, root)
                .GetComponent<Renderer>().material = Mat(color, 0.8f);
            // Glass cabin with a rounded body-colour roof (not a plain box).
            Box("CabinGlass", pos + new Vector3(0, size.y * 1.08f, -size.z * 0.04f),
                new Vector3(size.x * 0.84f, size.y * (tall ? 0.55f : 0.58f), size.z * (tall ? 0.92f : 0.50f)),
                new Color(0.07f, 0.13f, 0.20f), root, 0.95f);
            Sphere("Roof", pos + new Vector3(0, size.y * 1.36f, -size.z * 0.04f),
                new Vector3(size.x * 0.88f, size.y * 0.34f, size.z * (tall ? 0.94f : 0.54f)), color, root)
                .GetComponent<Renderer>().material = Mat(color, 0.8f);
            // Bumpers, grille, head/tail lights (front is +Z).
            Box("BumperF", pos + new Vector3(0, size.y * 0.34f, size.z * 0.51f),
                new Vector3(size.x * 0.96f, size.y * 0.30f, 0.16f), new Color(0.10f, 0.10f, 0.11f), root, 0.5f);
            Box("BumperR", pos + new Vector3(0, size.y * 0.34f, -size.z * 0.51f),
                new Vector3(size.x * 0.96f, size.y * 0.30f, 0.16f), new Color(0.10f, 0.10f, 0.11f), root, 0.5f);
            foreach (float x in new[] { -size.x * 0.32f, size.x * 0.32f })
            {
                Sphere("Headlight", pos + new Vector3(x, size.y * 0.68f, size.z * 0.505f),
                    new Vector3(0.34f, 0.20f, 0.10f), new Color(0.92f, 0.90f, 0.76f), root);
                Box("Taillight", pos + new Vector3(x, size.y * 0.68f, -size.z * 0.505f),
                    new Vector3(0.36f, 0.16f, 0.08f), new Color(0.55f, 0.06f, 0.06f), root, 0.6f);
            }
            foreach (float x in new[] { -size.x * 0.52f, size.x * 0.52f })
            {
                Box("Mirror", pos + new Vector3(x, size.y * 1.02f, size.z * 0.24f),
                    new Vector3(0.10f, 0.16f, 0.22f), new Color(0.06f,0.06f,0.07f), root, 0.6f);
                Box("SideTrim", pos + new Vector3(x * 0.99f, size.y * 0.42f, 0),
                    new Vector3(0.04f, 0.07f, size.z * 0.86f), new Color(0.08f,0.08f,0.09f), root, 0.5f);
                Box("DoorSeam", pos + new Vector3(x * 0.99f, size.y * 0.62f, size.z * 0.10f),
                    new Vector3(0.03f, size.y * 0.62f, 0.035f), new Color(0.05f,0.05f,0.06f), root, 0.4f);
            }
            Box("Plate", pos + new Vector3(0, size.y * 0.36f, size.z * 0.60f),
                new Vector3(0.52f, 0.15f, 0.03f), new Color(0.88f,0.88f,0.86f), root, 0.4f);
            // Wheels proud of the body sides, with visible hubcaps.
            foreach (float x in new[] { -size.x * 0.50f, size.x * 0.50f })
                foreach (float z in new[] { -size.z * 0.34f, size.z * 0.34f })
                {
                    var wheel = Cylinder("Wheel", pos + new Vector3(x, 0.38f, z), 0.38f, 0.26f, new Color(0.04f, 0.04f, 0.045f), root);
                    wheel.transform.rotation = Quaternion.Euler(0, 0, 90);
                    var hub = Cylinder("Hubcap", pos + new Vector3(x * 1.03f, 0.38f, z), 0.19f, 0.28f, new Color(0.55f, 0.57f, 0.60f), root);
                    hub.transform.rotation = Quaternion.Euler(0, 0, 90);
                    for (int spoke = 0; spoke < 3; spoke++)
                    {
                        var sp = Box("WheelSpoke", pos + new Vector3(x * 1.045f, 0.38f, z),
                            new Vector3(0.03f, 0.62f, 0.09f), new Color(0.42f,0.44f,0.47f), root, 0.7f);
                        sp.transform.rotation = Quaternion.Euler(spoke * 60f, 0, 0);
                    }
                }
            // Grille slats, indicators, door handles, window pillars.
            for (int g = 0; g < 3; g++)
                Box("GrilleSlat", pos + new Vector3(0, size.y * (0.52f + g * 0.11f), size.z * 0.515f),
                    new Vector3(size.x * 0.44f, 0.045f, 0.04f), new Color(0.55f,0.57f,0.60f), root, 0.8f);
            foreach (float x in new[] { -size.x * 0.44f, size.x * 0.44f })
            {
                Box("Indicator", pos + new Vector3(x, size.y * 0.66f, size.z * 0.51f),
                    new Vector3(0.16f, 0.10f, 0.05f), new Color(0.95f,0.55f,0.10f), root, 0.6f);
                Box("DoorHandle", pos + new Vector3(x * 1.13f, size.y * 0.80f, size.z * 0.02f),
                    new Vector3(0.04f, 0.05f, 0.28f), new Color(0.10f,0.10f,0.11f), root, 0.6f);
                Box("WindowPillar", pos + new Vector3(x * 0.95f, size.y * 1.08f, -size.z * 0.04f),
                    new Vector3(0.05f, size.y * 0.55f, 0.09f), color * 0.9f, root, 0.7f);
            }
            // Windshield wipers + rear plate light.
            foreach (float x in new[] { -size.x * 0.20f, size.x * 0.20f })
            {
                var wiper = Box("Wiper", pos + new Vector3(x, size.y * 0.98f, size.z * (tall ? 0.475f : 0.225f)),
                    new Vector3(0.035f, size.y * 0.42f, 0.03f), new Color(0.05f,0.05f,0.06f), root);
                wiper.transform.rotation = Quaternion.Euler(-14f, 0, x < 0 ? 24f : -24f);
            }
            if (name.Contains("CNG"))
            {
                // CNG auto-rickshaw: black cage bars, canvas roof, rear
                // engine grille, yellow plate, passenger bench hint.
                foreach (float x in new[] { -size.x * 0.46f, size.x * 0.46f })
                    for (int bar = 0; bar < 4; bar++)
                        Box("CngCageBar", pos + new Vector3(x, size.y * 1.02f, -size.z * 0.38f + bar * size.z * 0.24f),
                            new Vector3(0.045f, size.y * 0.72f, 0.045f), new Color(0.05f,0.05f,0.06f), root, 0.5f);
                foreach (float x in new[] { -size.x * 0.46f, size.x * 0.46f })
                    Box("CngCageRail", pos + new Vector3(x, size.y * 1.30f, 0),
                        new Vector3(0.045f, 0.045f, size.z * 0.85f), new Color(0.05f,0.05f,0.06f), root, 0.5f);
                Box("CngCanvasRoof", pos + new Vector3(0, size.y * 1.42f, -size.z * 0.04f),
                    new Vector3(size.x * 0.94f, 0.10f, size.z * 0.72f), new Color(0.10f,0.22f,0.14f), root, 0.25f);
                for (int g = 0; g < 4; g++)
                    Box("CngRearGrille", pos + new Vector3(0, size.y * (0.45f + g * 0.13f), -size.z * 0.515f),
                        new Vector3(size.x * 0.55f, 0.05f, 0.04f), new Color(0.06f,0.06f,0.07f), root, 0.5f);
                Box("CngWindshield", pos + new Vector3(0, size.y * 1.12f, size.z * 0.30f),
                    new Vector3(size.x * 0.78f, size.y * 0.52f, 0.05f), new Color(0.35f,0.50f,0.58f), root, 0.95f);
            }
            if (name.Contains("Bus"))
            {
                // Side window row with frames, colour stripe, route board.
                foreach (float x in new[] { -size.x * 0.505f, size.x * 0.505f })
                {
                    Box("BusStripe", pos + new Vector3(x, size.y * 0.62f, 0),
                        new Vector3(0.04f, 0.28f, size.z * 0.96f), new Color(0.92f,0.78f,0.25f), root, 0.6f);
                    for (int w = 0; w < 6; w++)
                        Box("BusWindow", pos + new Vector3(x, size.y * 1.12f, -size.z * 0.38f + w * size.z * 0.155f),
                            new Vector3(0.05f, size.y * 0.42f, size.z * 0.115f),
                            w % 3 == 0 ? new Color(0.55f,0.62f,0.55f) : new Color(0.14f,0.24f,0.32f), root, 0.9f);
                }
                Box("RouteBoard", pos + new Vector3(0, size.y * 1.52f, size.z * 0.505f),
                    new Vector3(size.x * 0.72f, 0.42f, 0.06f), new Color(0.94f,0.92f,0.85f), root, 0.4f);
                var route = new GameObject("RouteText");
                route.transform.SetParent(root, false);
                route.transform.localPosition = new Vector3(0, size.y * 1.52f, size.z * 0.545f);
                route.transform.localRotation = Quaternion.Euler(0, 180, 0);
                var rtm = route.AddComponent<TextMesh>();
                rtm.text = "CUMILLA - DHAKA";
                rtm.fontSize = 64; rtm.characterSize = 0.045f;
                rtm.anchor = TextAnchor.MiddleCenter; rtm.alignment = TextAlignment.Center;
                rtm.color = new Color(0.08f,0.10f,0.14f);
            }
            if (speed < 0f) root.rotation = Quaternion.Euler(0, 180, 0);
            _traffic.Add(root);
            _trafficSpeed.Add(speed);
            return root;
        }


        // ---------- Detailed vehicles (target-picture pass) ----------
        private static void AlloyWheel(Transform root, Vector3 pos, float x, float y, float z,
            float radius, float width)
        {
            // Dark arch disc behind the tyre reads as the wheel arch.
            var arch = Cylinder("WheelArch", pos + new Vector3(x * 0.96f, y, z), radius * 1.22f, width * 0.55f,
                new Color(0.03f, 0.03f, 0.035f), root);
            arch.transform.rotation = Quaternion.Euler(0, 0, 90);
            var tyre = Cylinder("Tyre", pos + new Vector3(x, y, z), radius, width,
                new Color(0.035f, 0.035f, 0.04f), root);
            tyre.transform.rotation = Quaternion.Euler(0, 0, 90);
            // Tread blocks around the circumference.
            for (int t = 0; t < 12; t++)
            {
                float a = t * Mathf.PI * 2f / 12f;
                var tread = Box("TyreTread", pos + new Vector3(x, y + Mathf.Sin(a) * radius, z + Mathf.Cos(a) * radius),
                    new Vector3(width * 0.92f, 0.045f, radius * 0.34f), new Color(0.06f, 0.06f, 0.065f), root, 0.2f);
                tread.transform.rotation = Quaternion.Euler(-a * Mathf.Rad2Deg, 0, 0);
            }
            float outX = x + Mathf.Sign(x) * width * 0.52f;
            var rim = Cylinder("AlloyRim", pos + new Vector3(outX, y, z), radius * 0.62f, 0.05f,
                new Color(0.62f, 0.64f, 0.67f), root);
            rim.transform.rotation = Quaternion.Euler(0, 0, 90);
            rim.GetComponent<Renderer>().material = Mat(new Color(0.62f, 0.64f, 0.67f), 0.9f);
            for (int spoke = 0; spoke < 5; spoke++)
            {
                var sp = Box("RimSpoke", pos + new Vector3(outX + Mathf.Sign(x) * 0.03f, y, z),
                    new Vector3(0.04f, radius * 1.12f, radius * 0.20f), new Color(0.72f, 0.74f, 0.77f), root, 0.9f);
                sp.transform.rotation = Quaternion.Euler(spoke * 72f, 0, 0);
            }
            var hub = Cylinder("WheelHub", pos + new Vector3(outX + Mathf.Sign(x) * 0.04f, y, z),
                radius * 0.20f, 0.06f, new Color(0.30f, 0.31f, 0.33f), root);
            hub.transform.rotation = Quaternion.Euler(0, 0, 90);
        }

        private Transform SedanVehicle(string name, Vector3 pos, Vector3 size, Color color, float speed)
        {
            var root = new GameObject(name).transform;
            root.position = pos;
            float W = size.x, L = size.z;
            Color glass = new Color(0.08f, 0.14f, 0.20f);
            Color chrome = new Color(0.70f, 0.72f, 0.75f);
            Color darkTrim = new Color(0.05f, 0.05f, 0.06f);
            // Lower body + rounded shoulders + side skirts.
            Box("SedanBody", pos + new Vector3(0, 0.52f, 0), new Vector3(W, 0.58f, L), color, root, 0.88f);
            Sphere("SedanShoulder", pos + new Vector3(0, 0.80f, 0), new Vector3(W * 0.99f, 0.34f, L * 0.97f), color, root)
                .GetComponent<Renderer>().material = Mat(color, 0.88f);
            foreach (float side in new[] { -1f, 1f })
                Box("SideSkirt", pos + new Vector3(side * W * 0.50f, 0.30f, 0), new Vector3(0.07f, 0.20f, L * 0.62f), darkTrim, root, 0.6f);
            // Sloped hood and trunk deck.
            var hood = Box("Hood", pos + new Vector3(0, 0.84f, L * 0.33f), new Vector3(W * 0.90f, 0.14f, L * 0.34f), color, root, 0.88f);
            hood.transform.rotation = Quaternion.Euler(7f, 0, 0);
            var trunk = Box("Trunk", pos + new Vector3(0, 0.88f, -L * 0.38f), new Vector3(W * 0.92f, 0.16f, L * 0.24f), color, root, 0.88f);
            trunk.transform.rotation = Quaternion.Euler(-6f, 0, 0);
            Box("RearSpoiler", pos + new Vector3(0, 1.02f, -L * 0.47f), new Vector3(W * 0.86f, 0.06f, 0.30f), darkTrim, root, 0.7f);
            // Glass cabin: windshield slope, side glass, roof, pillars.
            var windshield = Box("Windshield", pos + new Vector3(0, 1.12f, L * 0.17f),
                new Vector3(W * 0.82f, 0.62f, 0.07f), glass, root, 0.96f);
            windshield.transform.rotation = Quaternion.Euler(-32f, 0, 0);
            var rearGlass = Box("RearGlass", pos + new Vector3(0, 1.14f, -L * 0.24f),
                new Vector3(W * 0.82f, 0.58f, 0.07f), glass, root, 0.96f);
            rearGlass.transform.rotation = Quaternion.Euler(30f, 0, 0);
            foreach (float side in new[] { -1f, 1f })
            {
                Box("SideGlass", pos + new Vector3(side * W * 0.44f, 1.14f, -L * 0.03f),
                    new Vector3(0.06f, 0.50f, L * 0.42f), glass, root, 0.96f);
                // Reflection streak across the side glass.
                var streak = Box("GlassStreak", pos + new Vector3(side * W * 0.475f, 1.16f, -L * 0.03f),
                    new Vector3(0.02f, 0.10f, L * 0.34f), new Color(0.55f, 0.68f, 0.78f), root, 0.95f, 0.25f);
                streak.transform.rotation = Quaternion.Euler(18f, 0, 0);
                // A/C pillars in body colour.
                var aPillar = Box("APillar", pos + new Vector3(side * W * 0.43f, 1.12f, L * 0.16f),
                    new Vector3(0.08f, 0.66f, 0.10f), color, root, 0.85f);
                aPillar.transform.rotation = Quaternion.Euler(-32f, 0, 0);
                var cPillar = Box("CPillar", pos + new Vector3(side * W * 0.43f, 1.12f, -L * 0.23f),
                    new Vector3(0.08f, 0.62f, 0.16f), color, root, 0.85f);
                cPillar.transform.rotation = Quaternion.Euler(30f, 0, 0);
                Box("BPillar", pos + new Vector3(side * W * 0.45f, 1.14f, -L * 0.03f),
                    new Vector3(0.05f, 0.52f, 0.07f), darkTrim, root, 0.7f);
                // Mirror on a stalk, door seams/handles, chrome waistline.
                Box("MirrorStalk", pos + new Vector3(side * W * 0.53f, 1.02f, L * 0.15f),
                    new Vector3(0.16f, 0.05f, 0.05f), color, root, 0.85f);
                Box("Mirror", pos + new Vector3(side * W * 0.60f, 1.06f, L * 0.15f),
                    new Vector3(0.09f, 0.17f, 0.26f), color, root, 0.85f);
                Box("MirrorGlass", pos + new Vector3(side * W * 0.60f, 1.06f, L * 0.15f - 0.14f),
                    new Vector3(0.07f, 0.14f, 0.02f), new Color(0.45f, 0.58f, 0.68f), root, 0.96f);
                Box("Waistline", pos + new Vector3(side * W * 0.505f, 0.86f, 0),
                    new Vector3(0.03f, 0.045f, L * 0.78f), chrome, root, 0.9f);
                foreach (float dz in new[] { L * 0.10f, -L * 0.16f })
                {
                    Box("DoorSeam", pos + new Vector3(side * W * 0.505f, 0.62f, dz),
                        new Vector3(0.025f, 0.52f, 0.03f), darkTrim, root, 0.5f);
                    Box("DoorHandle", pos + new Vector3(side * W * 0.515f, 0.80f, dz - 0.28f),
                        new Vector3(0.04f, 0.045f, 0.26f), chrome, root, 0.9f);
                }
            }
            Sphere("Roof", pos + new Vector3(0, 1.42f, -L * 0.03f), new Vector3(W * 0.88f, 0.20f, L * 0.40f), color, root)
                .GetComponent<Renderer>().material = Mat(color, 0.88f);
            Box("Sunroof", pos + new Vector3(0, 1.50f, L * 0.02f), new Vector3(W * 0.52f, 0.04f, L * 0.18f), glass, root, 0.96f);
            // Front: grille, swept emissive headlights, DRL, intake, plate.
            Box("Grille", pos + new Vector3(0, 0.62f, L * 0.505f), new Vector3(W * 0.52f, 0.30f, 0.07f), darkTrim, root, 0.7f);
            for (int g = 0; g < 3; g++)
                Box("GrilleSlat", pos + new Vector3(0, 0.53f + g * 0.10f, L * 0.545f),
                    new Vector3(W * 0.48f, 0.035f, 0.03f), chrome, root, 0.9f);
            Sphere("GrilleBadge", pos + new Vector3(0, 0.64f, L * 0.55f), new Vector3(0.14f, 0.14f, 0.05f), chrome, root);
            foreach (float side in new[] { -1f, 1f })
            {
                var lamp = Box("Headlight", pos + new Vector3(side * W * 0.36f, 0.74f, L * 0.50f),
                    new Vector3(W * 0.30f, 0.15f, 0.10f), new Color(0.92f, 0.95f, 1.0f), root, 0.95f, 1.6f);
                lamp.transform.rotation = Quaternion.Euler(0, side * -14f, 0);
                Box("DrlStrip", pos + new Vector3(side * W * 0.36f, 0.80f, L * 0.515f),
                    new Vector3(W * 0.28f, 0.04f, 0.04f), new Color(0.75f, 0.90f, 1.0f), root, 0.95f, 2.2f);
                Sphere("FogLamp", pos + new Vector3(side * W * 0.38f, 0.36f, L * 0.51f),
                    new Vector3(0.16f, 0.12f, 0.06f), new Color(0.95f, 0.90f, 0.75f), root, 1.0f);
            }
            Box("FrontIntake", pos + new Vector3(0, 0.34f, L * 0.505f), new Vector3(W * 0.70f, 0.18f, 0.06f), darkTrim, root, 0.6f);
            Box("FrontPlate", pos + new Vector3(0, 0.44f, L * 0.545f), new Vector3(0.56f, 0.16f, 0.03f),
                new Color(0.92f, 0.92f, 0.90f), root, 0.4f);
            // Rear: full-width emissive tail strip, plate, twin exhausts.
            Box("TailStrip", pos + new Vector3(0, 0.78f, -L * 0.51f), new Vector3(W * 0.86f, 0.13f, 0.06f),
                new Color(0.85f, 0.08f, 0.10f), root, 0.9f, 1.8f);
            Box("RearPlate", pos + new Vector3(0, 0.58f, -L * 0.515f), new Vector3(0.56f, 0.16f, 0.03f),
                new Color(0.92f, 0.92f, 0.90f), root, 0.4f);
            Box("RearDiffuser", pos + new Vector3(0, 0.30f, -L * 0.50f), new Vector3(W * 0.80f, 0.20f, 0.08f), darkTrim, root, 0.6f);
            foreach (float side in new[] { -1f, 1f })
            {
                var exhaust = Cylinder("Exhaust", pos + new Vector3(side * W * 0.34f, 0.30f, -L * 0.53f),
                    0.055f, 0.22f, chrome, root);
                exhaust.transform.rotation = Quaternion.Euler(90, 0, 0);
            }
            foreach (float x in new[] { -W * 0.50f, W * 0.50f })
                foreach (float z in new[] { -L * 0.33f, L * 0.33f })
                    AlloyWheel(root, pos, x, 0.37f, z, 0.37f, 0.27f);
            if (speed < 0f) root.rotation = Quaternion.Euler(0, 180, 0);
            _traffic.Add(root); _trafficSpeed.Add(speed);
            return root;
        }

        private Transform CngVehicle(string name, Vector3 pos, Color color, float speed)
        {
            var root = new GameObject(name).transform;
            root.position = pos;
            Color darkTrim = new Color(0.05f, 0.05f, 0.06f);
            Color canvas = new Color(0.08f, 0.16f, 0.11f);
            // Rear passenger tub with rounded shoulders.
            Box("CngBody", pos + new Vector3(0, 0.72f, -0.35f), new Vector3(1.42f, 0.95f, 1.85f), color, root, 0.75f);
            Sphere("CngShoulder", pos + new Vector3(0, 1.18f, -0.35f), new Vector3(1.44f, 0.36f, 1.88f), color, root)
                .GetComponent<Renderer>().material = Mat(color, 0.75f);
            Box("CngStripe", pos + new Vector3(0, 0.92f, -0.35f), new Vector3(1.45f, 0.14f, 1.86f),
                new Color(0.92f, 0.78f, 0.25f), root, 0.6f);
            // Bench seat + backrest visible through the open sides.
            Box("CngBench", pos + new Vector3(0, 0.88f, -0.85f), new Vector3(1.15f, 0.14f, 0.55f),
                new Color(0.35f, 0.20f, 0.14f), root, 0.35f);
            Box("CngBackrest", pos + new Vector3(0, 1.18f, -1.12f), new Vector3(1.15f, 0.55f, 0.12f),
                new Color(0.35f, 0.20f, 0.14f), root, 0.35f);
            // Driver saddle + front cowl sloping to the single front wheel.
            Box("CngSaddle", pos + new Vector3(0, 0.92f, 0.42f), new Vector3(0.62f, 0.16f, 0.70f), darkTrim, root, 0.4f);
            var cowl = Sphere("CngCowl", pos + new Vector3(0, 0.78f, 1.02f), new Vector3(0.95f, 1.05f, 0.85f), color, root);
            cowl.GetComponent<Renderer>().material = Mat(color, 0.75f);
            Box("CngFloor", pos + new Vector3(0, 0.38f, 0.55f), new Vector3(1.05f, 0.10f, 1.15f), darkTrim, root, 0.5f);
            // Windshield in a frame, raked back.
            var shield = Box("CngWindshield", pos + new Vector3(0, 1.48f, 0.88f),
                new Vector3(1.08f, 0.78f, 0.05f), new Color(0.38f, 0.52f, 0.60f), root, 0.96f);
            shield.transform.rotation = Quaternion.Euler(-16f, 0, 0);
            foreach (float side in new[] { -1f, 1f })
            {
                var post = Box("CngShieldPost", pos + new Vector3(side * 0.56f, 1.48f, 0.88f),
                    new Vector3(0.06f, 0.84f, 0.06f), darkTrim, root, 0.6f);
                post.transform.rotation = Quaternion.Euler(-16f, 0, 0);
                // Cage bars + rails around the passenger opening.
                for (int bar = 0; bar < 4; bar++)
                    Box("CngCageBar", pos + new Vector3(side * 0.70f, 1.42f, -1.12f + bar * 0.52f),
                        new Vector3(0.045f, 0.78f, 0.045f), darkTrim, root, 0.5f);
                Box("CngCageRail", pos + new Vector3(side * 0.70f, 1.78f, -0.35f),
                    new Vector3(0.045f, 0.045f, 1.75f), darkTrim, root, 0.5f);
                Box("CngCageRailLow", pos + new Vector3(side * 0.70f, 1.22f, -0.35f),
                    new Vector3(0.04f, 0.04f, 1.75f), darkTrim, root, 0.5f);
                // Rear mudguard + mirror.
                Sphere("CngMudguard", pos + new Vector3(side * 0.68f, 0.52f, -0.92f),
                    new Vector3(0.30f, 0.42f, 0.95f), color, root)
                    .GetComponent<Renderer>().material = Mat(color, 0.75f);
                Box("CngMirror", pos + new Vector3(side * 0.72f, 1.62f, 0.80f),
                    new Vector3(0.07f, 0.16f, 0.22f), darkTrim, root, 0.6f);
            }
            // Curved canvas roof over driver + passengers.
            Sphere("CngCanvasRoof", pos + new Vector3(0, 1.92f, -0.12f), new Vector3(1.52f, 0.34f, 2.55f), canvas, root)
                .GetComponent<Renderer>().material = Mat(canvas, 0.25f);
            Box("CngRoofValance", pos + new Vector3(0, 1.80f, 1.02f), new Vector3(1.30f, 0.20f, 0.06f), canvas, root, 0.25f);
            // Handlebar, round emissive headlight, indicators, horn grille.
            var bars = Cylinder("CngHandlebar", pos + new Vector3(0, 1.22f, 0.72f), 0.03f, 0.66f, darkTrim, root);
            bars.transform.rotation = Quaternion.Euler(0, 0, 90);
            Sphere("CngHeadlight", pos + new Vector3(0, 0.92f, 1.42f), new Vector3(0.30f, 0.30f, 0.16f),
                new Color(0.98f, 0.94f, 0.80f), root, 1.8f);
            var lampRing = Cylinder("CngLampRing", pos + new Vector3(0, 0.92f, 1.40f), 0.19f, 0.07f,
                new Color(0.70f, 0.72f, 0.75f), root);
            lampRing.transform.rotation = Quaternion.Euler(90, 0, 0);
            foreach (float side in new[] { -1f, 1f })
                Sphere("CngIndicator", pos + new Vector3(side * 0.42f, 0.78f, 1.32f),
                    Vector3.one * 0.11f, new Color(0.95f, 0.55f, 0.10f), root, 1.2f);
            Box("CngFrontPlate", pos + new Vector3(0, 0.52f, 1.40f), new Vector3(0.44f, 0.15f, 0.03f),
                new Color(0.95f, 0.80f, 0.20f), root, 0.4f);
            // Rear engine grille, taillights, yellow plate, exhaust.
            for (int g = 0; g < 4; g++)
                Box("CngRearGrille", pos + new Vector3(0, 0.55f + g * 0.16f, -1.29f),
                    new Vector3(0.85f, 0.06f, 0.04f), darkTrim, root, 0.5f);
            foreach (float side in new[] { -1f, 1f })
                Box("CngTaillight", pos + new Vector3(side * 0.52f, 0.98f, -1.29f),
                    new Vector3(0.22f, 0.14f, 0.05f), new Color(0.85f, 0.08f, 0.10f), root, 0.9f, 1.4f);
            Box("CngRearPlate", pos + new Vector3(0, 0.38f, -1.30f), new Vector3(0.48f, 0.16f, 0.03f),
                new Color(0.95f, 0.80f, 0.20f), root, 0.4f);
            var exhaust = Cylinder("CngExhaust", pos + new Vector3(0.45f, 0.28f, -1.25f), 0.05f, 0.4f,
                new Color(0.55f, 0.57f, 0.60f), root);
            exhaust.transform.rotation = Quaternion.Euler(90, 0, 0);
            // Three wheels: single front, pair at rear.
            AlloyWheel(root, pos, 0f, 0.34f, 1.08f, 0.34f, 0.20f);
            AlloyWheel(root, pos, -0.68f, 0.36f, -0.92f, 0.36f, 0.24f);
            AlloyWheel(root, pos, 0.68f, 0.36f, -0.92f, 0.36f, 0.24f);
            if (speed < 0f) root.rotation = Quaternion.Euler(0, 180, 0);
            _traffic.Add(root); _trafficSpeed.Add(speed);
            return root;
        }

        private Transform BusVehicle(string name, Vector3 pos, Color color, float speed)
        {
            var root = new GameObject(name).transform;
            root.position = pos;
            Color glass = new Color(0.10f, 0.18f, 0.26f);
            Color darkTrim = new Color(0.06f, 0.06f, 0.07f);
            // Main shell, rounded roof, skirt stripe.
            Box("BusBody", pos + new Vector3(0, 1.55f, 0), new Vector3(2.5f, 2.5f, 9f), color, root, 0.72f);
            Sphere("BusRoof", pos + new Vector3(0, 2.82f, 0), new Vector3(2.52f, 0.42f, 9.02f), color, root)
                .GetComponent<Renderer>().material = Mat(color, 0.72f);
            Box("BusStripe", pos + new Vector3(0, 1.02f, 0), new Vector3(2.54f, 0.34f, 9.04f),
                new Color(0.94f, 0.80f, 0.28f), root, 0.6f);
            Box("BusSkirt", pos + new Vector3(0, 0.42f, 0), new Vector3(2.52f, 0.45f, 9.02f), darkTrim, root, 0.55f);
            Box("BusRoofAc", pos + new Vector3(0, 3.08f, -0.6f), new Vector3(1.5f, 0.22f, 3.6f),
                new Color(0.78f, 0.80f, 0.82f), root, 0.5f);
            // Front: two-pane windshield, Bangla route board, grille, lamps.
            foreach (float side in new[] { -1f, 1f })
            {
                var pane = Box("BusWindshield", pos + new Vector3(side * 0.58f, 2.18f, 4.52f),
                    new Vector3(1.08f, 1.05f, 0.06f), glass, root, 0.96f);
                pane.transform.rotation = Quaternion.Euler(-6f, 0, 0);
                var streak = Box("BusGlassStreak", pos + new Vector3(side * 0.58f, 2.24f, 4.57f),
                    new Vector3(0.85f, 0.13f, 0.02f), new Color(0.55f, 0.68f, 0.78f), root, 0.95f, 0.25f);
                streak.transform.rotation = Quaternion.Euler(0, 0, side * 16f);
                Sphere("BusHeadlight", pos + new Vector3(side * 0.82f, 1.02f, 4.54f),
                    new Vector3(0.34f, 0.30f, 0.10f), new Color(0.98f, 0.94f, 0.80f), root, 1.7f);
                Box("BusIndicator", pos + new Vector3(side * 1.12f, 1.02f, 4.53f),
                    new Vector3(0.18f, 0.22f, 0.06f), new Color(0.95f, 0.55f, 0.10f), root, 0.9f, 1.2f);
                // Big mirrors on arms.
                Box("BusMirrorArm", pos + new Vector3(side * 1.38f, 2.55f, 4.35f),
                    new Vector3(0.34f, 0.05f, 0.05f), darkTrim, root, 0.6f);
                Box("BusMirror", pos + new Vector3(side * 1.52f, 2.32f, 4.35f),
                    new Vector3(0.09f, 0.52f, 0.30f), darkTrim, root, 0.6f);
            }
            Box("RouteBoard", pos + new Vector3(0, 2.92f, 4.50f), new Vector3(1.95f, 0.46f, 0.07f),
                new Color(0.96f, 0.94f, 0.88f), root, 0.4f);
            var route = new GameObject("RouteText");
            route.transform.SetParent(root, false);
            route.transform.localPosition = new Vector3(0, 2.92f, 4.56f);
            route.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var rtm = route.AddComponent<TextMesh>();
            rtm.text = "কুমিল্লা - ঢাকা";
            rtm.fontSize = 72; rtm.characterSize = 0.052f;
            rtm.anchor = TextAnchor.MiddleCenter; rtm.alignment = TextAlignment.Center;
            rtm.color = new Color(0.10f, 0.12f, 0.16f);
            Box("BusGrille", pos + new Vector3(0, 0.98f, 4.53f), new Vector3(1.05f, 0.42f, 0.06f), darkTrim, root, 0.65f);
            for (int g = 0; g < 3; g++)
                Box("BusGrilleSlat", pos + new Vector3(0, 0.86f + g * 0.13f, 4.57f),
                    new Vector3(0.95f, 0.04f, 0.03f), new Color(0.65f, 0.67f, 0.70f), root, 0.85f);
            Box("BusBumper", pos + new Vector3(0, 0.48f, 4.56f), new Vector3(2.45f, 0.30f, 0.14f), darkTrim, root, 0.55f);
            Box("BusPlate", pos + new Vector3(0, 0.72f, 4.60f), new Vector3(0.62f, 0.18f, 0.03f),
                new Color(0.92f, 0.92f, 0.90f), root, 0.4f);
            // Side window row with frames + streaks, entry door outline.
            foreach (float side in new[] { -1f, 1f })
            {
                for (int w = 0; w < 7; w++)
                {
                    float z = -3.55f + w * 1.18f;
                    Box("BusWindowFrame", pos + new Vector3(side * 1.26f, 2.22f, z),
                        new Vector3(0.05f, 0.92f, 1.02f), darkTrim, root, 0.6f);
                    Box("BusWindow", pos + new Vector3(side * 1.275f, 2.22f, z),
                        new Vector3(0.04f, 0.82f, 0.92f),
                        w % 3 == 0 ? new Color(0.42f, 0.52f, 0.50f) : glass, root, 0.94f);
                    var streak = Box("BusWindowStreak", pos + new Vector3(side * 1.30f, 2.30f, z),
                        new Vector3(0.02f, 0.11f, 0.72f), new Color(0.55f, 0.68f, 0.78f), root, 0.95f, 0.2f);
                    streak.transform.rotation = Quaternion.Euler(20f, 0, 0);
                }
                Box("BusDoor", pos + new Vector3(side * 1.26f, 1.45f, 3.95f),
                    new Vector3(0.05f, 2.05f, 0.92f), color * 0.88f, root, 0.65f);
                Box("BusDoorGlass", pos + new Vector3(side * 1.285f, 2.05f, 3.95f),
                    new Vector3(0.04f, 0.85f, 0.78f), glass, root, 0.94f);
                Box("BusDoorSeam", pos + new Vector3(side * 1.29f, 1.45f, 3.95f),
                    new Vector3(0.03f, 2.05f, 0.035f), darkTrim, root, 0.5f);
            }
            // Rear window, taillights, plate, exhaust.
            Box("BusRearWindow", pos + new Vector3(0, 2.25f, -4.52f), new Vector3(1.9f, 0.95f, 0.06f), glass, root, 0.94f);
            foreach (float side in new[] { -1f, 1f })
                Box("BusTaillight", pos + new Vector3(side * 0.95f, 1.05f, -4.53f),
                    new Vector3(0.30f, 0.42f, 0.06f), new Color(0.85f, 0.08f, 0.10f), root, 0.9f, 1.5f);
            Box("BusRearPlate", pos + new Vector3(0, 0.72f, -4.54f), new Vector3(0.62f, 0.18f, 0.03f),
                new Color(0.92f, 0.92f, 0.90f), root, 0.4f);
            var exhaust = Cylinder("BusExhaust", pos + new Vector3(-0.85f, 0.30f, -4.55f), 0.07f, 0.35f,
                new Color(0.40f, 0.41f, 0.43f), root);
            exhaust.transform.rotation = Quaternion.Euler(90, 0, 0);
            foreach (float x in new[] { -1.18f, 1.18f })
                foreach (float z in new[] { -2.9f, 2.9f })
                    AlloyWheel(root, pos, x, 0.52f, z, 0.52f, 0.38f);
            if (speed < 0f) root.rotation = Quaternion.Euler(0, 180, 0);
            _traffic.Add(root); _trafficSpeed.Add(speed);
            return root;
        }

        private Transform Motorcycle(string name, Vector3 pos, Color color, float speed)
        {
            var root = new GameObject(name).transform;
            root.position = pos;
            foreach (float z in new[] { -0.72f, 0.72f })
            {
                var tyre = Cylinder("MotoTyre", pos + new Vector3(0, 0.34f, z), 0.34f, 0.11f,
                    new Color(0.04f,0.04f,0.045f), root);
                tyre.transform.rotation = Quaternion.Euler(0, 0, 90);
                var hub = Cylinder("MotoHub", pos + new Vector3(0, 0.34f, z), 0.13f, 0.13f,
                    new Color(0.55f,0.57f,0.60f), root);
                hub.transform.rotation = Quaternion.Euler(0, 0, 90);
                for (int spoke = 0; spoke < 3; spoke++)
                {
                    var sp = Box("MotoSpoke", pos + new Vector3(0.07f, 0.34f, z),
                        new Vector3(0.025f, 0.56f, 0.05f), new Color(0.45f,0.47f,0.50f), root, 0.7f);
                    sp.transform.rotation = Quaternion.Euler(spoke * 60f, 0, 0);
                }
            }
            var frame = Box("MotoFrame", pos + new Vector3(0, 0.58f, 0), new Vector3(0.16f, 0.22f, 1.15f), color, root, 0.8f);
            frame.transform.rotation = Quaternion.Euler(-6f, 0, 0);
            Sphere("MotoTank", pos + new Vector3(0, 0.82f, 0.22f), new Vector3(0.34f, 0.30f, 0.62f), color, root)
                .GetComponent<Renderer>().material = Mat(color, 0.85f);
            Box("MotoSeat", pos + new Vector3(0, 0.86f, -0.38f), new Vector3(0.30f, 0.12f, 0.72f),
                new Color(0.06f,0.06f,0.07f), root, 0.4f);
            var fork = Cylinder("MotoFork", pos + new Vector3(0, 0.72f, 0.66f), 0.035f, 0.95f,
                new Color(0.55f,0.57f,0.60f), root);
            fork.transform.rotation = Quaternion.Euler(24f, 0, 0);
            var bars = Cylinder("MotoBars", pos + new Vector3(0, 1.12f, 0.48f), 0.03f, 0.62f,
                new Color(0.10f,0.10f,0.11f), root);
            bars.transform.rotation = Quaternion.Euler(0, 0, 90);
            Sphere("MotoHeadlight", pos + new Vector3(0, 0.98f, 0.72f), new Vector3(0.20f, 0.20f, 0.14f),
                new Color(0.95f,0.92f,0.78f), root);
            Box("MotoTail", pos + new Vector3(0, 0.80f, -0.78f), new Vector3(0.16f, 0.10f, 0.06f),
                new Color(0.60f,0.06f,0.06f), root, 0.6f);
            var exhaust = Cylinder("MotoExhaust", pos + new Vector3(0.16f, 0.34f, -0.35f), 0.055f, 0.85f,
                new Color(0.62f,0.64f,0.67f), root);
            exhaust.transform.rotation = Quaternion.Euler(90f, 0, 0);
            // Rider with helmet, leaning slightly forward.
            Color skin = new Color(0.60f,0.40f,0.27f);
            var torso = PartCapsule(pos + new Vector3(0, 1.28f, -0.18f), new Vector3(0.44f,0.42f,0.32f),
                new Color(0.16f,0.28f,0.48f), root);
            torso.transform.rotation = Quaternion.Euler(16f, 0, 0);
            Sphere("RiderHead", pos + new Vector3(0, 1.72f, -0.02f), new Vector3(0.34f,0.38f,0.36f), skin, root);
            Sphere("Helmet", pos + new Vector3(0, 1.80f, -0.05f), new Vector3(0.42f,0.36f,0.44f),
                new Color(0.75f,0.12f,0.12f), root).GetComponent<Renderer>().material =
                Mat(new Color(0.75f,0.12f,0.12f), 0.85f);
            Box("HelmetVisor", pos + new Vector3(0, 1.74f, 0.16f), new Vector3(0.30f,0.12f,0.05f),
                new Color(0.08f,0.12f,0.16f), root, 0.95f);
            foreach (float side in new[] { -1f, 1f })
            {
                var arm = PartCapsule(pos + new Vector3(side * 0.28f, 1.22f, 0.12f),
                    new Vector3(0.15f,0.34f,0.15f), new Color(0.16f,0.28f,0.48f), root);
                arm.transform.rotation = Quaternion.Euler(52f, 0, side * -10f);
                var leg = PartCapsule(pos + new Vector3(side * 0.22f, 0.72f, -0.05f),
                    new Vector3(0.18f,0.34f,0.18f), new Color(0.12f,0.12f,0.15f), root);
                leg.transform.rotation = Quaternion.Euler(-38f, 0, side * 8f);
            }
            // Engine block, mudguards, indicators, mirrors, plate.
            Box("MotoEngine", pos + new Vector3(0, 0.42f, -0.05f), new Vector3(0.34f, 0.34f, 0.55f),
                new Color(0.22f,0.23f,0.25f), root, 0.75f);
            foreach (float z in new[] { -0.72f, 0.72f })
                Sphere("MotoMudguard", pos + new Vector3(0, 0.62f, z), new Vector3(0.24f, 0.30f, 0.85f), color, root)
                    .GetComponent<Renderer>().material = Mat(color, 0.8f);
            foreach (float side in new[] { -1f, 1f })
            {
                Sphere("MotoIndicator", pos + new Vector3(side * 0.24f, 0.92f, 0.66f), Vector3.one * 0.09f,
                    new Color(0.95f,0.55f,0.10f), root, 1.2f);
                var stalk = Cylinder("MotoMirrorStalk", pos + new Vector3(side * 0.30f, 1.28f, 0.46f), 0.018f, 0.34f,
                    new Color(0.10f,0.10f,0.11f), root);
                stalk.transform.rotation = Quaternion.Euler(0, 0, side * -24f);
                Box("MotoMirror", pos + new Vector3(side * 0.38f, 1.44f, 0.46f), new Vector3(0.20f, 0.13f, 0.04f),
                    new Color(0.08f,0.09f,0.10f), root, 0.7f);
            }
            Box("MotoPlate", pos + new Vector3(0, 0.62f, -0.86f), new Vector3(0.30f, 0.14f, 0.03f),
                new Color(0.92f,0.92f,0.90f), root, 0.4f);
            if (speed < 0f) root.rotation = Quaternion.Euler(0, 180, 0);
            _traffic.Add(root); _trafficSpeed.Add(speed);
            return root;
        }

        private static GameObject PartCapsule(Vector3 pos, Vector3 scale, Color color, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = Mat(color, 0.3f);
            if (parent) go.transform.SetParent(parent, true);
            return go;
        }

        private void BuildTraffic()
        {
            // Left-hand traffic, both directions: cars, CNGs, bus, truck,
            // motorcycles and a colourful rickshaw. Negative speed = oncoming.
            Vehicle("BlackSedan", new Vector3(2.0f, 0, 11), new Vector3(1.9f, 0.85f, 4.7f), new Color(0.05f, 0.06f, 0.08f), 9f);
            Vehicle("WhiteCar", new Vector3(2.2f, 0, 78), new Vector3(1.85f, 0.85f, 4.5f), new Color(0.78f, 0.79f, 0.81f), 8f);
            Vehicle("GreenCNG", new Vector3(-3.7f, 0, 23), new Vector3(1.45f, 1.25f, 2.7f), new Color(0.05f, 0.30f, 0.16f), 6.5f);
            Vehicle("GreenCNG2", new Vector3(-4.0f, 0, 92), new Vector3(1.45f, 1.25f, 2.7f), new Color(0.04f, 0.33f, 0.17f), 7f);
            Vehicle("RedBus", new Vector3(2.1f, 0, 36), new Vector3(2.5f, 2.2f, 9f), new Color(0.52f, 0.10f, 0.10f), 7.5f);
            Motorcycle("Motorcycle", new Vector3(-4.2f, 0, 12), new Color(0.12f, 0.12f, 0.16f), 11f);
            Motorcycle("Motorcycle2", new Vector3(-3.2f, 0, 55), new Color(0.65f, 0.10f, 0.12f), 12f);
            Vehicle("Rickshaw", new Vector3(-5.6f, 0, 30), new Vector3(1.25f, 1.05f, 2.6f), new Color(0.68f, 0.38f, 0.10f), 3.2f);
            Vehicle("OncomingCar", new Vector3(-1.6f, 0, 85), new Vector3(1.9f, 0.85f, 4.7f), new Color(0.10f, 0.20f, 0.42f), -8.5f);
            Vehicle("OncomingCNG", new Vector3(5.7f, 0, 3), new Vector3(1.45f, 1.25f, 2.7f), new Color(0.05f, 0.30f, 0.16f), -6f);
            Vehicle("OncomingBus", new Vector3(-1.9f, 0, 58), new Vector3(2.5f, 2.2f, 9f), new Color(0.08f, 0.32f, 0.22f), -7f);
            Vehicle("OncomingTruck", new Vector3(-2.0f, 0, 105), new Vector3(2.4f, 2.0f, 7.5f), new Color(0.60f, 0.33f, 0.10f), -6.5f);
            Motorcycle("OncomingBike", new Vector3(4.4f, 0, 68), new Color(0.10f, 0.10f, 0.12f), -11f);
            Vehicle("OncomingRickshaw", new Vector3(5.8f, 0, 18), new Vector3(1.25f, 1.05f, 2.6f), new Color(0.55f, 0.13f, 0.32f), -3f);
        }

        private void BuildLighting()
        {
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                sky.SetColor("_SkyTint", new Color(0.50f, 0.66f, 0.90f));
                sky.SetColor("_GroundColor", new Color(0.52f, 0.55f, 0.52f));
                sky.SetFloat("_AtmosphereThickness", 0.62f);
                sky.SetFloat("_Exposure", 0.95f);
                sky.SetFloat("_SunSize", 0.045f);
                RenderSettings.skybox = sky;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.90f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.74f, 0.72f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.38f, 0.34f);
            RenderSettings.ambientIntensity = 0.62f;
            RenderSettings.reflectionIntensity = 0.7f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.84f, 0.88f);
            RenderSettings.fogStartDistance = 55f;
            RenderSettings.fogEndDistance = 205f;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.32f;
            sun.shadowStrength = 0.86f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.25f;
            sun.color = new Color(1f, 0.92f, 0.79f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(47, -44, 0);
            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.Skybox;
                Camera.main.farClipPlane = 260f;
                Camera.main.allowHDR = true;
                Camera.main.backgroundColor = new Color(0.55f, 0.76f, 0.96f);
            }
        }

        private void Update()
        {
            var hero = GameObject.Find("Yasin_XENO_Hero");
            for (int i = 0; i < _traffic.Count; i++)
            {
                if (PlayerDriven.Contains(_traffic[i])) continue;
                float speed = _trafficSpeed[i];
                // Traffic AI: brake when the hero or a slower vehicle is
                // directly ahead in the same lane; honk-distance stop.
                Vector3 pos = _traffic[i].position;
                float dir = Mathf.Sign(speed);
                if (hero != null)
                {
                    Vector3 toHero = hero.transform.position - pos;
                    if (Mathf.Abs(toHero.x) < 1.6f && toHero.z * dir > 0f && toHero.z * dir < 9f)
                        speed *= Mathf.Clamp01((toHero.z * dir - 3.2f) / 5.8f);
                }
                for (int j = 0; j < _traffic.Count; j++)
                {
                    if (j == i || PlayerDriven.Contains(_traffic[j])) continue;
                    Vector3 toOther = _traffic[j].position - pos;
                    if (Mathf.Abs(toOther.x) < 1.5f && toOther.z * dir > 0f && toOther.z * dir < 8f)
                        speed = Mathf.Min(Mathf.Abs(speed), Mathf.Abs(_trafficSpeed[j])) * dir
                            * Mathf.Clamp01((toOther.z * dir - 4.5f) / 3.5f);
                }
                _traffic[i].position += Vector3.forward * (speed * Time.deltaTime);
                if (_traffic[i].position.z > 115f)
                    _traffic[i].position = new Vector3(_traffic[i].position.x, 0, -28f);
                else if (_traffic[i].position.z < -28f)
                    _traffic[i].position = new Vector3(_traffic[i].position.x, 0, 115f);
            }
        }
    }
}
