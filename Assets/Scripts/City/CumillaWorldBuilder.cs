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

        private static Material Mat(Color color, float smoothness = 0.25f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { color = color };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        private static GameObject Box(string name, Vector3 pos, Vector3 scale, Color color, Transform parent = null, float smoothness = 0.25f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = Mat(color, smoothness);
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

        private static GameObject Sphere(string name, Vector3 pos, Vector3 scale, Color color, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = Mat(color, 0.12f);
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
                Box("LaneDash", new Vector3(-1.8f, 0.015f, z), new Vector3(0.18f, 0.02f, 2f), Color.white);
                Box("KerbBlack", new Vector3(-7.35f, 0.16f, z), new Vector3(0.35f, 0.32f, 2f), new Color(0.08f, 0.09f, 0.10f));
                Box("KerbWhite", new Vector3(-7.35f, 0.16f, z + 2f), new Vector3(0.35f, 0.32f, 2f), Color.white);
                if (i % 2 == 0)
                    Sphere("MedianBush", new Vector3(4.8f, 0.75f, z), new Vector3(1.1f, 0.8f, 1.4f), new Color(0.13f, 0.42f, 0.18f));
            }
            // Footpath tiles
            for (int x = 0; x < 4; x++)
                for (int z = 0; z < 42; z++)
                    Box("Tile", new Vector3(-12.8f + x * 1.55f, 0.235f, -24f + z * 3.4f),
                        new Vector3(1.42f, 0.025f, 3.2f),
                        (x + z) % 2 == 0 ? new Color(0.76f, 0.71f, 0.63f) : new Color(0.70f, 0.65f, 0.57f));
        }

        private void BuildGate()
        {
            var gate = new GameObject("CumillaGate").transform;
            Box("GatePillarL", new Vector3(-8.5f, 4.5f, 72), new Vector3(1.6f, 9, 1.6f), new Color(0.78f, 0.76f, 0.70f), gate);
            Box("GatePillarR", new Vector3(8.5f, 4.5f, 72), new Vector3(1.6f, 9, 1.6f), new Color(0.78f, 0.76f, 0.70f), gate);
            Box("GateBeam", new Vector3(0, 9.3f, 72), new Vector3(19, 2.5f, 1.4f), new Color(0.10f, 0.13f, 0.16f), gate);
            Text("কুমিল্লা\nCUMILLA", new Vector3(0, 9.3f, 71.2f), 0.16f, Color.white, Quaternion.Euler(0, 180, 0));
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
                Color wall = i % 3 == 0 ? new Color(0.86f, 0.82f, 0.74f)
                    : i % 3 == 1 ? new Color(0.78f, 0.72f, 0.68f) : new Color(0.82f, 0.76f, 0.70f);
                Box("ShopBuildingL", new Vector3(-18f, height * 0.5f, z), new Vector3(9, height, 10), wall);
                Box("ShopBuildingR", new Vector3(18f, height * 0.5f, z + 5f), new Vector3(9, height, 10), wall);
                for (int floor = 0; floor < (int)(height / 3f); floor++)
                    for (int w = -1; w <= 1; w++)
                    {
                        Box("Window", new Vector3(-13.45f, 3.4f + floor * 3f, z + w * 2.6f),
                            new Vector3(0.12f, 1.7f, 1.7f), new Color(0.22f, 0.38f, 0.50f), smoothness: 0.85f);
                        Box("Window", new Vector3(13.45f, 3.4f + floor * 3f, z + 5f + w * 2.6f),
                            new Vector3(0.12f, 1.7f, 1.7f), new Color(0.22f, 0.38f, 0.50f), smoothness: 0.85f);
                    }
                if (i < signs.Length)
                {
                    Box("SignBoard", new Vector3(-13.35f, 3.1f, z), new Vector3(0.35f, 1.15f, 7.5f), signColors[i]);
                    Text(signs[i], new Vector3(-13.1f, 3.1f, z), 0.11f, Color.white, Quaternion.Euler(0, 90, 0));
                }
            }
            // Heritage billboard from the target screen.
            Box("Billboard", new Vector3(-15f, 10.5f, 28), new Vector3(0.4f, 5.5f, 13), new Color(0.72f, 0.84f, 0.94f));
            Text("Cumilla\nA City of Heritage", new Vector3(-14.7f, 10.5f, 28), 0.13f,
                new Color(0.08f, 0.16f, 0.28f), Quaternion.Euler(0, 90, 0));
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
            Cylinder("Trunk", pos + Vector3.up * 2.2f, 0.22f, 4.4f, new Color(0.36f, 0.27f, 0.19f), tree);
            Sphere("Canopy", pos + new Vector3(0, 5.6f, 0), new Vector3(4.6f, 3.6f, 4.6f), new Color(0.16f, 0.48f, 0.20f), tree);
            Sphere("Canopy", pos + new Vector3(1.2f, 4.8f, 0.5f), new Vector3(3.2f, 2.6f, 3.2f), new Color(0.20f, 0.55f, 0.22f), tree);
            Sphere("Canopy", pos + new Vector3(-1.1f, 4.9f, -0.6f), new Vector3(3f, 2.5f, 3f), new Color(0.13f, 0.44f, 0.18f), tree);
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
            Box("CartBody", cart.position + Vector3.up * 1f, new Vector3(2.6f, 1.1f, 1.6f), new Color(0.15f, 0.42f, 0.72f), cart);
            for (int i = 0; i < 18; i++)
                Sphere("Fruit", cart.position + new Vector3(-1f + (i % 6) * 0.4f, 1.75f, -0.5f + (i / 6) * 0.45f),
                    Vector3.one * 0.34f, new Color(0.55f, 0.72f, 0.25f), cart);
            Cylinder("UmbrellaPole", cart.position + Vector3.up * 2.2f, 0.05f, 3f, new Color(0.35f, 0.30f, 0.26f), cart);
            var umbrella = Cylinder("Umbrella", cart.position + Vector3.up * 3.7f, 2.1f, 0.18f, new Color(0.92f, 0.25f, 0.16f), cart);
            umbrella.transform.localScale = new Vector3(4.2f, 0.09f, 4.2f);
            Sphere("UmbrellaYellow", cart.position + Vector3.up * 3.82f, new Vector3(2.6f, 0.22f, 2.6f), new Color(0.98f, 0.78f, 0.16f), cart);
        }

        private Transform Vehicle(string name, Vector3 pos, Vector3 size, Color color, float speed)
        {
            var root = new GameObject(name).transform;
            root.position = pos;
            Box("Body", pos + Vector3.up * (size.y * 0.55f), size, color, root, 0.75f);
            Box("Cabin", pos + new Vector3(0, size.y * 1.05f, -size.z * 0.05f),
                new Vector3(size.x * 0.86f, size.y * 0.62f, size.z * 0.52f), new Color(0.10f, 0.16f, 0.24f), root, 0.9f);
            foreach (float x in new[] { -size.x * 0.42f, size.x * 0.42f })
                foreach (float z in new[] { -size.z * 0.34f, size.z * 0.34f })
                {
                    var wheel = Cylinder("Wheel", pos + new Vector3(x, 0.38f, z), 0.38f, 0.28f, new Color(0.05f, 0.05f, 0.06f), root);
                    wheel.transform.rotation = Quaternion.Euler(0, 0, 90);
                }
            if (speed < 0f) root.rotation = Quaternion.Euler(0, 180, 0);
            _traffic.Add(root);
            _trafficSpeed.Add(speed);
            return root;
        }

        private void BuildTraffic()
        {
            // Left-hand traffic, both directions: cars, CNGs, bus, truck,
            // motorcycles and a colourful rickshaw. Negative speed = oncoming.
            Vehicle("BlackSedan", new Vector3(1.6f, 0, 24), new Vector3(1.9f, 0.85f, 4.7f), new Color(0.05f, 0.06f, 0.08f), 9f);
            Vehicle("WhiteCar", new Vector3(2.2f, 0, 78), new Vector3(1.85f, 0.85f, 4.5f), new Color(0.92f, 0.92f, 0.94f), 8f);
            Vehicle("GreenCNG", new Vector3(-3.6f, 0, 38), new Vector3(1.45f, 1.25f, 2.7f), new Color(0.06f, 0.58f, 0.28f), 6.5f);
            Vehicle("GreenCNG2", new Vector3(-4.0f, 0, 92), new Vector3(1.45f, 1.25f, 2.7f), new Color(0.05f, 0.50f, 0.24f), 7f);
            Vehicle("RedBus", new Vector3(1.8f, 0, 62), new Vector3(2.5f, 2.2f, 9f), new Color(0.78f, 0.12f, 0.12f), 7.5f);
            Vehicle("Motorcycle", new Vector3(-4.2f, 0, 12), new Vector3(0.55f, 0.75f, 2.1f), new Color(0.12f, 0.12f, 0.16f), 11f);
            Vehicle("Motorcycle2", new Vector3(-3.2f, 0, 55), new Vector3(0.55f, 0.75f, 2.1f), new Color(0.65f, 0.10f, 0.12f), 12f);
            Vehicle("Rickshaw", new Vector3(-5.6f, 0, 30), new Vector3(1.25f, 1.05f, 2.6f), new Color(0.95f, 0.55f, 0.10f), 3.2f);
            Vehicle("OncomingCar", new Vector3(-1.6f, 0, 85), new Vector3(1.9f, 0.85f, 4.7f), new Color(0.15f, 0.30f, 0.65f), -8.5f);
            Vehicle("OncomingCNG", new Vector3(3.8f, 0, 8), new Vector3(1.45f, 1.25f, 2.7f), new Color(0.06f, 0.58f, 0.28f), -6f);
            Vehicle("OncomingBus", new Vector3(-1.8f, 0, 45), new Vector3(2.5f, 2.2f, 9f), new Color(0.10f, 0.45f, 0.30f), -7f);
            Vehicle("OncomingTruck", new Vector3(-2.0f, 0, 105), new Vector3(2.4f, 2.0f, 7.5f), new Color(0.85f, 0.45f, 0.10f), -6.5f);
            Vehicle("OncomingBike", new Vector3(4.4f, 0, 68), new Vector3(0.55f, 0.75f, 2.1f), new Color(0.10f, 0.10f, 0.12f), -11f);
            Vehicle("OncomingRickshaw", new Vector3(5.8f, 0, 18), new Vector3(1.25f, 1.05f, 2.6f), new Color(0.80f, 0.15f, 0.45f), -3f);
        }

        private void BuildLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientLight = new Color(0.62f, 0.70f, 0.82f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.74f, 0.84f, 0.94f);
            RenderSettings.fogDensity = 0.0035f;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 2.6f;
            sun.color = new Color(1f, 0.94f, 0.84f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(52, -38, 0);
            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = new Color(0.55f, 0.76f, 0.96f);
            }
        }

        private void Update()
        {
            for (int i = 0; i < _traffic.Count; i++)
            {
                _traffic[i].position += Vector3.forward * (_trafficSpeed[i] * Time.deltaTime);
                if (_traffic[i].position.z > 115f)
                    _traffic[i].position = new Vector3(_traffic[i].position.x, 0, -28f);
                else if (_traffic[i].position.z < -28f)
                    _traffic[i].position = new Vector3(_traffic[i].position.x, 0, 115f);
            }
        }
    }
}
