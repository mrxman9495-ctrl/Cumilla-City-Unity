using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CumillaCity.City
{
    /// <summary>
    /// v10 master-prompt expansion: builds the districts around the existing
    /// Kandirpar core (Town Hall, Dharmasagar, Circuit House, market,
    /// residential alleys, bus terminal, highway, park, mosque, school,
    /// hospital) plus connector roads and a city ground plane.
    ///
    /// Additive only: the Kandirpar core, HUD, driving, missions, police,
    /// day-night, weather and save systems are untouched. Each district is
    /// built under its own root and streamed by DistrictManager.
    ///
    /// Performance rules for the Galaxy A07 (Mali GPU): shared cached
    /// materials (one per colour/smoothness), small props cast no shadows,
    /// small props have no colliders, window grids only on front faces, and
    /// far districts are inactive. Still stylized procedural geometry —
    /// photorealism needs imported GLB models, photo PBR textures and
    /// skeletal animation, which code alone cannot produce.
    /// </summary>
    public class DistrictBuilder : MonoBehaviour
    {
        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();
        private Transform _root;     // current district root
        private Transform _detail;   // current district detail subgroup
        private int _count;          // objects in current district
        private SimplePool _walkerPool;
        private System.Random _rng = new System.Random(20261217);

        private static Material Mat(Color c, float smooth = 0.04f, float emission = 0f)
        {
            string key = $"{c.r:F2},{c.g:F2},{c.b:F2},{smooth:F2},{emission:F2}";
            if (MatCache.TryGetValue(key, out var m)) return m;
            m = new Material(ShaderUtil.Lit) { color = c };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (emission > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            MatCache[key] = m;
            return m;
        }

        // ---------- primitive helpers (world-space pos, parented after) ----------
        private GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale,
            Color color, bool detail = false, bool solid = false, float smooth = 0.04f, float emission = 0f, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (yaw != 0f) go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Mat(color, smooth, emission);
            // Small props: no shadow casting (biggest Mali saving), no collider.
            float maxDim = Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            if (maxDim < 2.2f) r.shadowCastingMode = ShadowCastingMode.Off;
            if (!solid)
            {
                var col = go.GetComponent<Collider>();
                if (col) Destroy(col);
            }
            go.transform.SetParent(detail && _detail != null ? _detail : _root, true);
            _count++;
            return go;
        }

        private GameObject Box(string name, Vector3 pos, Vector3 scale, Color c,
            bool detail = false, bool solid = false, float smooth = 0.04f, float emission = 0f, float yaw = 0f)
            => Prim(PrimitiveType.Cube, name, pos, scale, c, detail, solid, smooth, emission, yaw);

        private GameObject Cyl(string name, Vector3 pos, float radius, float height, Color c,
            bool detail = false, bool solid = false, float smooth = 0.04f)
            => Prim(PrimitiveType.Cylinder, name, pos, new Vector3(radius * 2f, height * 0.5f, radius * 2f), c, detail, solid, smooth);

        private GameObject Sph(string name, Vector3 pos, Vector3 scale, Color c, bool detail = false, float emission = 0f)
            => Prim(PrimitiveType.Sphere, name, pos, scale, c, detail, false, 0.06f, emission);

        private void Label(string text, Vector3 pos, float size, Color color, float yaw)
        {
            var go = new GameObject("DistrictLabel");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 96;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.transform.SetParent(_root, true);
            _count++;
        }

        // Sign board + Bangla/English text. yaw: 0 readable from south,
        // 90 from west, -90 from east, 180 from north.
        private void Sign(Vector3 pos, string bn, string en, float yaw, Color board)
        {
            var b = Box("DistrictSign", pos, new Vector3(7.5f, 2.2f, 0.35f), board, solid: true);
            b.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, -1f);
            Label(bn + "\n" + en, pos + fwd * 0.25f, 0.13f, Color.white, yaw);
            foreach (float s in new[] { -3f, 3f })
            {
                Vector3 side = Quaternion.Euler(0f, yaw, 0f) * new Vector3(s, 0f, 0f);
                Cyl("SignPole", pos + side - Vector3.up * 2.2f, 0.09f, 3.4f, new Color(0.35f, 0.36f, 0.38f), detail: true);
            }
        }

        private void Tree(Vector3 pos, float s = 1f)
        {
            Cyl("TreeTrunk", pos + Vector3.up * 1.6f * s, 0.16f * s, 3.2f * s, new Color(0.30f, 0.23f, 0.16f));
            Sph("TreeCanopy", pos + Vector3.up * 4.1f * s, new Vector3(2.6f, 2.0f, 2.6f) * s, new Color(0.10f, 0.30f, 0.13f));
            Sph("TreeCanopy2", pos + new Vector3(0.7f, 4.9f, 0.3f) * s, new Vector3(1.8f, 1.4f, 1.8f) * s, new Color(0.13f, 0.36f, 0.15f), detail: true);
        }

        private void Lamp(Vector3 pos)
        {
            Cyl("LampPole", pos + Vector3.up * 2.6f, 0.07f, 5.2f, new Color(0.25f, 0.26f, 0.28f), detail: true);
            Sph("LampHead", pos + Vector3.up * 5.3f, new Vector3(0.42f, 0.30f, 0.42f), new Color(1f, 0.88f, 0.62f), detail: true, emission: 0.7f);
        }

        private void Bench(Vector3 pos, float yaw)
        {
            Box("BenchSeat", pos + Vector3.up * 0.45f, new Vector3(1.9f, 0.10f, 0.55f), new Color(0.42f, 0.30f, 0.18f), detail: true, yaw: yaw);
            Box("BenchBack", pos + Vector3.up * 0.85f + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, 0.26f),
                new Vector3(1.9f, 0.55f, 0.08f), new Color(0.42f, 0.30f, 0.18f), detail: true, yaw: yaw);
            foreach (float s in new[] { -0.8f, 0.8f })
                Box("BenchLeg", pos + Quaternion.Euler(0, yaw, 0) * new Vector3(s, 0.22f, 0),
                    new Vector3(0.10f, 0.45f, 0.50f), new Color(0.20f, 0.20f, 0.22f), detail: true, yaw: yaw);
        }

        private void FlagPole(Vector3 pos, float height = 9f)
        {
            Cyl("FlagPole", pos + Vector3.up * height * 0.5f, 0.07f, height, new Color(0.75f, 0.76f, 0.78f), solid: true);
            // Bangladesh flag: green field, red disc (slightly offset to hoist).
            Box("FlagGreen", pos + new Vector3(1.05f, height - 0.75f, 0f), new Vector3(2.0f, 1.2f, 0.04f), new Color(0.0f, 0.42f, 0.25f), detail: true);
            var disc = Cyl("FlagDisc", pos + new Vector3(0.95f, height - 0.75f, 0f), 0.38f, 0.06f, new Color(0.85f, 0.12f, 0.18f), detail: true);
            disc.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // Front-facing building: body, parapet, window grid on the facing
        // side only, door. facing: unit vector the front looks toward.
        private void Building(Vector3 centre, float w, float h, float d, Color wall, Vector3 facing, Color roof)
        {
            bool frontX = Mathf.Abs(facing.x) > 0.5f;
            Box("Building", centre + Vector3.up * h * 0.5f, new Vector3(w, h, d), wall, solid: true);
            Box("Parapet", centre + Vector3.up * (h + 0.22f), new Vector3(w + 0.4f, 0.45f, d + 0.4f), roof, solid: true);
            int floors = Mathf.Max(1, Mathf.FloorToInt(h / 3f));
            int cols = Mathf.Max(2, Mathf.FloorToInt((frontX ? d : w) / 2.6f));
            Color glass = new Color(0.16f, 0.24f, 0.34f);
            for (int f = 0; f < floors; f++)
                for (int i = 0; i < cols; i++)
                {
                    float along = (i - (cols - 1) * 0.5f) * 2.6f;
                    Vector3 p = centre + facing * ((frontX ? w : d) * 0.5f + 0.06f)
                        + (frontX ? new Vector3(0f, 0f, along) : new Vector3(along, 0f, 0f))
                        + Vector3.up * (2.1f + f * 3f);
                    if (f == 0 && i == cols / 2) continue; // door slot
                    Box("Window", p, frontX ? new Vector3(0.10f, 1.5f, 1.4f) : new Vector3(1.4f, 1.5f, 0.10f),
                        glass, detail: f > 0, smooth: 0.55f);
                }
            Vector3 doorP = centre + facing * ((frontX ? w : d) * 0.5f + 0.08f) + Vector3.up * 1.25f;
            Box("Door", doorP, frontX ? new Vector3(0.12f, 2.5f, 1.5f) : new Vector3(1.5f, 2.5f, 0.12f),
                new Color(0.24f, 0.16f, 0.10f));
        }

        private void Road(Vector3 centre, float length, float width, bool alongX)
        {
            Box("DistrictRoad", centre + Vector3.up * 0.02f,
                alongX ? new Vector3(length, 0.10f, width) : new Vector3(width, 0.10f, length),
                new Color(0.16f, 0.17f, 0.19f), solid: true, smooth: 0.4f);
            int dashes = Mathf.FloorToInt(length / 7f);
            for (int i = 0; i < dashes; i++)
            {
                float t = -length * 0.5f + 3.5f + i * 7f;
                Vector3 p = centre + (alongX ? new Vector3(t, 0.09f, 0f) : new Vector3(0f, 0.09f, t));
                Box("RoadDash", p, alongX ? new Vector3(2.2f, 0.03f, 0.20f) : new Vector3(0.20f, 0.03f, 2.2f),
                    new Color(0.82f, 0.83f, 0.80f), detail: true);
            }
        }

        // Lean bus/truck/car for parked + district traffic use.
        private Transform VehicleBody(string name, Vector3 pos, float yaw, Color body, bool bus, bool truck = false)
        {
            var root = new GameObject(name);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            root.transform.SetParent(_root, true);
            _count++;
            var keepRoot = _root; var keepDetail = _detail;
            _root = root.transform; _detail = root.transform;
            float L = bus ? 9f : truck ? 7.5f : 4.6f;
            float W = bus || truck ? 2.5f : 1.9f;
            float H = bus ? 2.6f : truck ? 2.4f : 0.85f;
            // Local-space parts: temporarily build at origin then offset via
            // parent transform (Prim uses world pos + SetParent(worldStays)).
            Vector3 o = pos;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 L2W(Vector3 v) => o + q * v;
            Box("VehBody", L2W(new Vector3(0, 0.55f + H * 0.5f, 0)), new Vector3(W, H, L), body, solid: true, smooth: 0.45f, yaw: yaw);
            if (!truck)
                Box("VehGlass", L2W(new Vector3(0, 0.55f + H * 0.78f, bus ? 0f : -0.2f)),
                    new Vector3(W + 0.04f, H * 0.34f, L * (bus ? 0.92f : 0.5f)), new Color(0.14f, 0.22f, 0.32f), smooth: 0.6f, yaw: yaw);
            else
                Box("TruckCab", L2W(new Vector3(0, 1.35f, L * 0.38f)), new Vector3(W, 1.7f, 1.8f), new Color(0.85f, 0.85f, 0.86f), solid: true, yaw: yaw);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    var wheel = Cyl("Wheel", L2W(new Vector3(sx * W * 0.48f, 0.42f, sz * L * 0.34f)), 0.42f, 0.30f, new Color(0.06f, 0.06f, 0.07f));
                    wheel.transform.rotation = q * Quaternion.Euler(0f, 0f, 90f);
                }
            Box("Headlight", L2W(new Vector3(0, 0.85f, L * 0.51f)), new Vector3(W * 0.8f, 0.28f, 0.08f),
                new Color(1f, 0.92f, 0.70f), emission: 0.5f, yaw: yaw);
            _root = keepRoot; _detail = keepDetail;
            return root.transform;
        }

        private void Walker(Vector3 a, Vector3 b, float speed)
        {
            var go = _walkerPool.Get(_root);
            var w = go.GetComponent<DistrictWalker>() ?? go.AddComponent<DistrictWalker>();
            w.Init(a, b, speed, (float)_rng.NextDouble() * 2f);
            _count++;
        }

        private void TrafficVehicle(Vector3 a, Vector3 b, float speed, Color body, bool bus, bool truck = false)
        {
            var t = VehicleBody("DistrictTraffic", a, 0f, body, bus, truck);
            var v = t.gameObject.AddComponent<DistrictVehicle>();
            v.Init(a, b, speed, (float)_rng.NextDouble());
        }

        // ---------- boot ----------
        private void Start()
        {
            var manager = GetComponent<DistrictManager>() ?? gameObject.AddComponent<DistrictManager>();

            int walkerVariant = 0;
            _walkerPool = new SimplePool(() =>
            {
                var person = new GameObject("DistrictPedestrian");
                var body = new GameObject("Body");
                body.transform.SetParent(person.transform, false);
                Color[] shirts = { new Color(0.75f,0.25f,0.20f), new Color(0.15f,0.40f,0.75f),
                    new Color(0.15f,0.60f,0.30f), new Color(0.90f,0.65f,0.15f), new Color(0.55f,0.25f,0.65f) };
                Color shirt = shirts[walkerVariant++ % shirts.Length];
                Color skin = new Color(0.62f, 0.42f, 0.28f);
                void Part(PrimitiveType t, Vector3 p, Vector3 s, Color c)
                {
                    var go = GameObject.CreatePrimitive(t);
                    go.transform.SetParent(body.transform, false);
                    go.transform.localPosition = p;
                    go.transform.localScale = s;
                    var r = go.GetComponent<Renderer>();
                    r.sharedMaterial = Mat(c);
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    var col = go.GetComponent<Collider>();
                    if (col) Destroy(col);
                }
                Part(PrimitiveType.Capsule, new Vector3(0, 1.15f, 0), new Vector3(0.52f, 0.45f, 0.34f), shirt);
                Part(PrimitiveType.Sphere, new Vector3(0, 1.78f, 0), new Vector3(0.42f, 0.50f, 0.44f), skin);
                Part(PrimitiveType.Sphere, new Vector3(0, 1.94f, 0.02f), new Vector3(0.45f, 0.30f, 0.47f), new Color(0.05f,0.04f,0.04f));
                foreach (float s in new[] { -1f, 1f })
                {
                    Part(PrimitiveType.Capsule, new Vector3(s * 0.36f, 1.05f, 0), new Vector3(0.17f, 0.36f, 0.17f), shirt);
                    Part(PrimitiveType.Capsule, new Vector3(s * 0.16f, 0.45f, 0), new Vector3(0.22f, 0.42f, 0.24f), new Color(0.16f,0.17f,0.22f));
                }
                return person;
            }, 14);

            BuildGroundAndRoads(manager);
            BuildDistrict(manager, "townhall", BuildTownHall);
            BuildDistrict(manager, "dharmasagar", BuildDharmasagar);
            BuildDistrict(manager, "circuithouse", BuildCircuitHouse);
            BuildDistrict(manager, "market", BuildMarket);
            BuildDistrict(manager, "residential", BuildResidential);
            BuildDistrict(manager, "busterminal", BuildBusTerminal);
            BuildDistrict(manager, "highway", BuildHighway);
            BuildDistrict(manager, "park", BuildPark);
            BuildDistrict(manager, "mosque", BuildMosque);
            BuildDistrict(manager, "school", BuildSchool);
            BuildDistrict(manager, "hospital", BuildHospital);
            Debug.Log("CUMILLA_DISTRICTS_BUILT objects=" + manager.TotalDistrictObjects
                + " sharedMaterials=" + MatCache.Count);
        }

        private void BuildDistrict(DistrictManager manager, string id, System.Action<DistrictDef> build)
        {
            var def = DistrictManager.Def(id);
            var root = new GameObject("District_" + def.NameEn.Replace(" ", ""));
            root.transform.position = def.Centre;
            var detail = new GameObject("Detail");
            detail.transform.SetParent(root.transform, false);
            _root = root.transform; _detail = detail.transform; _count = 2;
            build(def);
            Debug.Log("DISTRICT " + def.Id + " objects=" + _count);
            manager.Register(def, root, detail, _count);
            _root = null; _detail = null;
        }

        // Always-on: city ground + connector roads + entry signs, so the
        // streamed districts never float on skybox when inactive.
        private void BuildGroundAndRoads(DistrictManager manager)
        {
            var root = new GameObject("DistrictRoads");
            _root = root.transform; _detail = root.transform; _count = 1;
            Box("CityGround", new Vector3(260f, -0.16f, 55f), new Vector3(1100f, 0.12f, 460f),
                new Color(0.34f, 0.44f, 0.28f), solid: true, smooth: 0f);
            // East-west connector roads from the Kandirpar main road.
            Road(new Vector3(-20f, 0f, 15f), 130f, 9f, true);    // Town Hall <-> Mosque
            Road(new Vector3(10f, 0f, 60f), 170f, 9f, true);     // School <-> Dharmasagar
            Road(new Vector3(-5f, 0f, 100f), 165f, 9f, true);    // Circuit House <-> east
            Road(new Vector3(0f, 0f, -28f), 155f, 9f, true);     // Residential <-> Market
            Road(new Vector3(28f, 0f, -72f), 70f, 9f, true);     // Hospital
            Road(new Vector3(78f, 0f, 92f), 70f, 9f, false);     // up to Bus Terminal
            Road(new Vector3(-78f, 0f, 132f), 70f, 8f, false);   // up to Park
            Road(new Vector3(-75f, 0f, -36f), 30f, 7f, false);   // into Residential
            Debug.Log("DISTRICT roads objects=" + _count);
            _root = null; _detail = null;
        }

        // ---------- districts ----------
        private void BuildTownHall(DistrictDef d)
        {
            Vector3 c = d.Centre;
            Box("TownHallPlaza", c + new Vector3(6f, 0.06f, 0f), new Vector3(34f, 0.12f, 40f), new Color(0.70f, 0.66f, 0.58f), solid: true);
            Building(c + new Vector3(-14f, 0f, 0f), 16f, 13f, 30f, new Color(0.88f, 0.84f, 0.74f), Vector3.right, new Color(0.55f, 0.20f, 0.16f));
            // Portico columns + pediment facing the plaza (east).
            for (int i = -2; i <= 2; i++)
                Cyl("Column", c + new Vector3(-4.5f, 3.4f, i * 4.4f), 0.42f, 6.8f, Color.white, solid: true);
            Box("Pediment", c + new Vector3(-4.5f, 7.4f, 0f), new Vector3(3.2f, 1.1f, 24f), new Color(0.92f, 0.89f, 0.80f), solid: true);
            Box("TownHallSteps", c + new Vector3(-2.5f, 0.25f, 0f), new Vector3(4f, 0.5f, 16f), new Color(0.78f, 0.75f, 0.68f), solid: true);
            Sign(c + new Vector3(16f, 3.4f, 0f), d.NameBn, d.NameEn.ToUpper(), -90f, new Color(0.10f, 0.35f, 0.22f));
            FlagPole(c + new Vector3(8f, 0f, -10f), 11f);
            Cyl("FountainBasin", c + new Vector3(10f, 0.45f, 9f), 3.4f, 0.9f, new Color(0.72f, 0.70f, 0.66f), solid: true);
            Cyl("FountainWater", c + new Vector3(10f, 0.92f, 9f), 3.0f, 0.10f, new Color(0.20f, 0.50f, 0.72f), smooth: 0.85f);
            Cyl("FountainJet", c + new Vector3(10f, 1.7f, 9f), 0.16f, 1.6f, new Color(0.75f, 0.88f, 0.95f), detail: true);
            for (int i = 0; i < 6; i++)
            {
                Tree(c + new Vector3(20f, 0f, -18f + i * 7.2f));
                Lamp(c + new Vector3(2f, 0f, -17f + i * 6.8f));
                Bench(c + new Vector3(14f, 0f, -14f + i * 5.6f), -90f);
            }
            Walker(c + new Vector3(12f, 0f, -16f), c + new Vector3(12f, 0f, 16f), 1.2f);
            Walker(c + new Vector3(-1f, 0f, 14f), c + new Vector3(18f, 0f, 14f), 1.4f);
        }

        private void BuildDharmasagar(DistrictDef d)
        {
            Vector3 c = d.Centre;
            // Lake: water plane, embankment ring, walking path.
            Box("LakeWater", c + new Vector3(4f, 0.10f, 0f), new Vector3(56f, 0.18f, 64f),
                new Color(0.13f, 0.42f, 0.60f), solid: true, smooth: 0.9f);
            Box("LakeShine", c + new Vector3(-2f, 0.22f, -8f), new Vector3(30f, 0.04f, 8f),
                new Color(0.45f, 0.68f, 0.82f), detail: true, smooth: 0.95f);
            // Embankment (west shore facing the city + north/south ends).
            Box("EmbankmentW", c + new Vector3(-25.5f, 0.55f, 0f), new Vector3(4.5f, 1.1f, 68f), new Color(0.62f, 0.58f, 0.50f), solid: true);
            Box("EmbankmentN", c + new Vector3(4f, 0.55f, 34f), new Vector3(60f, 1.1f, 4.5f), new Color(0.62f, 0.58f, 0.50f), solid: true);
            Box("EmbankmentS", c + new Vector3(4f, 0.55f, -34f), new Vector3(60f, 1.1f, 4.5f), new Color(0.62f, 0.58f, 0.50f), solid: true);
            Box("LakePath", c + new Vector3(-30f, 0.08f, 0f), new Vector3(5f, 0.14f, 70f), new Color(0.74f, 0.68f, 0.58f), solid: true);
            // Boats: hull + canopy + mast.
            foreach (var bp in new[] { new Vector3(-12f, 0f, -16f), new Vector3(6f, 0f, 10f), new Vector3(16f, 0f, -24f), new Vector3(-4f, 0f, 24f) })
            {
                Box("BoatHull", c + bp + Vector3.up * 0.45f, new Vector3(2.0f, 0.7f, 6.5f), new Color(0.45f, 0.28f, 0.14f));
                Box("BoatCanopy", c + bp + Vector3.up * 1.55f, new Vector3(1.9f, 0.12f, 3.4f), new Color(0.80f, 0.30f, 0.22f), detail: true);
                Cyl("BoatMast", c + bp + Vector3.up * 1.6f, 0.06f, 2.6f, new Color(0.35f, 0.25f, 0.15f), detail: true);
            }
            // Stadium hint on the far (east) shore: stand arc + floodlights.
            Box("StadiumStand", c + new Vector3(36f, 3.2f, 0f), new Vector3(7f, 6.4f, 44f), new Color(0.78f, 0.78f, 0.80f), solid: true);
            Box("StadiumRoof", c + new Vector3(35f, 7.0f, 0f), new Vector3(9f, 0.5f, 46f), new Color(0.20f, 0.45f, 0.70f), solid: true);
            for (int i = 0; i < 5; i++)
                Box("StadiumSeatRow", c + new Vector3(32.2f, 1.2f + i * 1.1f, 0f), new Vector3(0.5f, 0.8f, 42f),
                    i % 2 == 0 ? new Color(0.80f, 0.25f, 0.20f) : new Color(0.20f, 0.40f, 0.80f), detail: true);
            foreach (float sz in new[] { -20f, 20f })
            {
                Cyl("FloodlightPole", c + new Vector3(30f, 6f, sz), 0.18f, 12f, new Color(0.40f, 0.41f, 0.43f), solid: true);
                Box("FloodlightHead", c + new Vector3(30f, 12.3f, sz), new Vector3(0.4f, 1.4f, 2.6f),
                    new Color(1f, 0.96f, 0.85f), emission: 0.6f);
            }
            Sign(c + new Vector3(-33f, 3.4f, 0f), d.NameBn, d.NameEn.ToUpper(), 90f, new Color(0.08f, 0.38f, 0.55f));
            for (int i = 0; i < 8; i++)
            {
                Tree(c + new Vector3(-31f, 0f, -30f + i * 8.6f), 1.15f);
                if (i % 2 == 0) Bench(c + new Vector3(-28.5f, 0f, -26f + i * 8.6f), 90f);
                Lamp(c + new Vector3(-27.5f, 0f, -28f + i * 8f));
            }
            Walker(c + new Vector3(-30f, 0.15f, -30f), c + new Vector3(-30f, 0.15f, 30f), 1.5f);
            Walker(c + new Vector3(-29f, 0.15f, 26f), c + new Vector3(-29f, 0.15f, -26f), 1.1f);
        }

        private void BuildCircuitHouse(DistrictDef d)
        {
            Vector3 c = d.Centre;
            Box("CircuitGarden", c + new Vector3(-4f, 0.05f, 0f), new Vector3(52f, 0.10f, 52f), new Color(0.24f, 0.48f, 0.22f), solid: true);
            // Colonial bungalow: wide veranda, pitched roof, chimneys.
            Building(c + new Vector3(-10f, 0f, 0f), 18f, 7.5f, 26f, new Color(0.94f, 0.90f, 0.80f), Vector3.right, new Color(0.60f, 0.24f, 0.16f));
            var roofL = Box("BungalowRoof", c + new Vector3(-13.5f, 9.3f, 0f), new Vector3(11f, 0.35f, 28f), new Color(0.62f, 0.26f, 0.17f), solid: true);
            roofL.transform.rotation = Quaternion.Euler(0f, 0f, 24f);
            var roofR = Box("BungalowRoof", c + new Vector3(-6.5f, 9.3f, 0f), new Vector3(11f, 0.35f, 28f), new Color(0.58f, 0.24f, 0.16f), solid: true);
            roofR.transform.rotation = Quaternion.Euler(0f, 0f, -24f);
            for (int i = -3; i <= 3; i++)
                Cyl("VerandaColumn", c + new Vector3(0.5f, 2.2f, i * 3.6f), 0.20f, 4.4f, Color.white, solid: true);
            Box("VerandaRoof", c + new Vector3(0.5f, 4.6f, 0f), new Vector3(3.4f, 0.25f, 26f), new Color(0.70f, 0.32f, 0.20f), solid: true);
            // Gate + boundary wall + driveway (mission destination).
            Box("CircuitWallN", c + new Vector3(8f, 1.1f, 24f), new Vector3(44f, 2.2f, 0.5f), new Color(0.85f, 0.80f, 0.68f), solid: true);
            Box("CircuitWallS", c + new Vector3(8f, 1.1f, -24f), new Vector3(44f, 2.2f, 0.5f), new Color(0.85f, 0.80f, 0.68f), solid: true);
            Box("CircuitWallE1", c + new Vector3(30f, 1.1f, 15f), new Vector3(0.5f, 2.2f, 18f), new Color(0.85f, 0.80f, 0.68f), solid: true);
            Box("CircuitWallE2", c + new Vector3(30f, 1.1f, -15f), new Vector3(0.5f, 2.2f, 18f), new Color(0.85f, 0.80f, 0.68f), solid: true);
            foreach (float s in new[] { -4.5f, 4.5f })
            {
                Box("GatePillar", c + new Vector3(30f, 2.4f, s), new Vector3(1.1f, 4.8f, 1.1f), new Color(0.88f, 0.83f, 0.70f), solid: true);
                Sph("GateBall", c + new Vector3(30f, 5.1f, s), Vector3.one * 0.8f, new Color(0.80f, 0.62f, 0.20f), detail: true);
            }
            Box("Driveway", c + new Vector3(16f, 0.09f, 0f), new Vector3(30f, 0.10f, 6f), new Color(0.55f, 0.53f, 0.50f), solid: true);
            Sign(c + new Vector3(33f, 3.2f, 8f), d.NameBn, d.NameEn.ToUpper(), -90f, new Color(0.16f, 0.30f, 0.18f));
            FlagPole(c + new Vector3(6f, 0f, -14f), 10f);
            for (int i = 0; i < 7; i++)
            {
                Tree(c + new Vector3(-22f + (i % 3) * 6f, 0f, -20f + i * 6.5f), 1.25f);
                Sph("GardenHedge", c + new Vector3(12f, 0.55f, -18f + i * 6f), new Vector3(1.6f, 1.0f, 2.6f), new Color(0.10f, 0.34f, 0.14f), detail: true);
                if (i % 2 == 0) Lamp(c + new Vector3(16f, 0f, -15f + i * 7.5f));
            }
            VehicleBody("OfficialCar", c + new Vector3(8f, 0f, 6f), 90f, new Color(0.08f, 0.08f, 0.10f), false);
            Walker(c + new Vector3(26f, 0f, -3f), c + new Vector3(4f, 0f, -3f), 1.2f);
        }

        private void BuildMarket(DistrictDef d)
        {
            Vector3 c = d.Centre;
            Box("MarketGround", c + Vector3.up * 0.05f, new Vector3(58f, 0.10f, 52f), new Color(0.66f, 0.60f, 0.50f), solid: true);
            Building(c + new Vector3(16f, 0f, -16f), 20f, 10f, 14f, new Color(0.85f, 0.72f, 0.55f), Vector3.left, new Color(0.50f, 0.45f, 0.40f));
            Building(c + new Vector3(16f, 0f, 14f), 20f, 13f, 14f, new Color(0.78f, 0.80f, 0.82f), Vector3.left, new Color(0.45f, 0.42f, 0.40f));
            // Stall rows with striped awnings and crates.
            Color[] awnings = { new Color(0.85f,0.30f,0.20f), new Color(0.15f,0.55f,0.30f),
                new Color(0.20f,0.40f,0.85f), new Color(0.95f,0.70f,0.15f) };
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 5; i++)
                {
                    Vector3 p = c + new Vector3(-16f + row * 11f, 0f, -16f + i * 8f);
                    Box("StallCounter", p + Vector3.up * 0.55f, new Vector3(3.4f, 1.1f, 5.2f), new Color(0.52f, 0.38f, 0.24f), solid: true);
                    Box("StallGoods", p + Vector3.up * 1.25f, new Vector3(3.0f, 0.35f, 4.6f), awnings[(row + i + 1) % 4], detail: true);
                    var awn = Box("StallAwning", p + Vector3.up * 2.75f, new Vector3(4.4f, 0.10f, 6.0f), awnings[(row + i) % 4]);
                    awn.transform.rotation = Quaternion.Euler(0f, 0f, row % 2 == 0 ? 9f : -9f);
                    foreach (float s in new[] { -2.4f, 2.4f })
                        Cyl("StallPole", p + new Vector3(1.8f, 1.35f, s), 0.06f, 2.7f, new Color(0.40f, 0.30f, 0.18f), detail: true);
                    Box("Crate", p + new Vector3(-2.4f, 0.35f, 1.6f), Vector3.one * 0.7f, new Color(0.62f, 0.46f, 0.28f), detail: true);
                    Box("Crate", p + new Vector3(-2.4f, 1.05f, 1.6f), Vector3.one * 0.62f, new Color(0.56f, 0.42f, 0.26f), detail: true, yaw: 18f);
                }
            Sign(c + new Vector3(-26f, 3.6f, 0f), d.NameBn, "KANDIRPAR MARKET", 90f, new Color(0.72f, 0.30f, 0.10f));
            for (int i = 0; i < 4; i++) Lamp(c + new Vector3(-22f + i * 13f, 0f, 22f));
            Walker(c + new Vector3(-20f, 0f, -18f), c + new Vector3(-20f, 0f, 18f), 1.3f);
            Walker(c + new Vector3(-9f, 0f, 18f), c + new Vector3(-9f, 0f, -18f), 1.1f);
            Walker(c + new Vector3(2f, 0f, -18f), c + new Vector3(2f, 0f, 18f), 1.4f);
        }

        private void BuildResidential(DistrictDef d)
        {
            Vector3 c = d.Centre;
            Box("ResiGround", c + Vector3.up * 0.04f, new Vector3(62f, 0.08f, 58f), new Color(0.58f, 0.56f, 0.46f), solid: true);
            // Narrow alleys between house rows.
            for (int a = 0; a < 3; a++)
                Box("Alley", c + new Vector3(-18f + a * 18f, 0.09f, 0f), new Vector3(3.2f, 0.06f, 54f),
                    new Color(0.48f, 0.46f, 0.42f), solid: true);
            Color[] walls = { new Color(0.90f,0.82f,0.66f), new Color(0.82f,0.88f,0.84f),
                new Color(0.88f,0.76f,0.72f), new Color(0.80f,0.84f,0.92f), new Color(0.92f,0.88f,0.78f) };
            int n = 0;
            for (int col = 0; col < 3; col++)
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = c + new Vector3(-26f + col * 18f, 0f, -21f + i * 14f);
                    float h = 6f + (n % 3) * 2.6f;
                    Building(p, 11f, h, 11f, walls[n % walls.Length],
                        col == 2 ? Vector3.right : Vector3.left, new Color(0.52f, 0.48f, 0.44f));
                    // Laundry line across the alley + clothes.
                    Vector3 lineP = p + new Vector3(7.5f, h - 1.2f, 0f);
                    Box("LaundryLine", lineP, new Vector3(5.5f, 0.03f, 0.03f), new Color(0.30f, 0.30f, 0.30f), detail: true);
                    for (int k = 0; k < 3; k++)
                        Box("Laundry", lineP + new Vector3(-1.8f + k * 1.8f, -0.55f, 0f),
                            new Vector3(1.2f, 1.1f, 0.05f), walls[(n + k + 2) % walls.Length], detail: true);
                    Cyl("WaterTank", p + new Vector3(2f, h + 1.1f, 2f), 0.9f, 1.3f, new Color(0.08f, 0.08f, 0.09f), detail: true);
                    n++;
                }
            // Tube-well + tea stall corner.
            Cyl("TubeWellPipe", c + new Vector3(24f, 0.7f, 18f), 0.14f, 1.4f, new Color(0.20f, 0.45f, 0.30f), solid: true);
            Box("TubeWellHandle", c + new Vector3(24.6f, 1.25f, 18f), new Vector3(1.3f, 0.08f, 0.08f), new Color(0.35f, 0.36f, 0.38f), detail: true);
            Box("TeaStall", c + new Vector3(24f, 1.1f, -16f), new Vector3(4.5f, 2.2f, 3.5f), new Color(0.70f, 0.45f, 0.20f), solid: true);
            Box("TeaStallRoof", c + new Vector3(24f, 2.5f, -16f), new Vector3(5.4f, 0.12f, 4.4f), new Color(0.55f, 0.58f, 0.60f), detail: true);
            Sign(c + new Vector3(28f, 3.4f, 2f), d.NameBn, "RESIDENTIAL AREA", -90f, new Color(0.30f, 0.42f, 0.55f));
            for (int i = 0; i < 5; i++) Tree(c + new Vector3(22f, 0f, -24f + i * 12f), 0.95f);
            Walker(c + new Vector3(-18f, 0f, -24f), c + new Vector3(-18f, 0f, 24f), 1.25f);
            Walker(c + new Vector3(0f, 0f, 24f), c + new Vector3(0f, 0f, -24f), 1.05f);
        }

        private void BuildBusTerminal(DistrictDef d)
        {
            Vector3 c = d.Centre;
            Box("TerminalApron", c + Vector3.up * 0.06f, new Vector3(64f, 0.12f, 56f), new Color(0.44f, 0.45f, 0.47f), solid: true, smooth: 0.35f);
            Building(c + new Vector3(0f, 0f, 20f), 34f, 8f, 12f, new Color(0.86f, 0.84f, 0.78f), Vector3.back, new Color(0.16f, 0.42f, 0.62f));
            Box("TerminalCanopy", c + new Vector3(0f, 5.6f, 11f), new Vector3(36f, 0.3f, 7f), new Color(0.16f, 0.42f, 0.62f), solid: true);
            for (int i = -3; i <= 3; i++)
                Cyl("CanopyColumn", c + new Vector3(i * 5.4f, 2.8f, 8.2f), 0.16f, 5.6f, new Color(0.55f, 0.56f, 0.58f), solid: true);
            // Parked buses in bays + bay markings.
            Color[] busColors = { new Color(0.12f,0.45f,0.25f), new Color(0.75f,0.20f,0.16f),
                new Color(0.15f,0.35f,0.75f), new Color(0.90f,0.55f,0.12f), new Color(0.45f,0.20f,0.60f) };
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = c + new Vector3(-22f + i * 11f, 0f, -4f);
                VehicleBody("ParkedBus", p, 0f, busColors[i], true);
                Box("BayLine", p + new Vector3(5.2f, 0.14f, 0f), new Vector3(0.22f, 0.03f, 13f), Color.white, detail: true);
                Box("BaySign", p + new Vector3(0f, 3.1f, 7.5f), new Vector3(3.2f, 0.9f, 0.15f), busColors[i], detail: true);
            }
            VehicleBody("ParkedBus2", c + new Vector3(-16f, 0f, -20f), 90f, busColors[1], true);
            VehicleBody("ParkedBus3", c + new Vector3(14f, 0f, -20f), 90f, busColors[2], true);
            Sign(c + new Vector3(-24f, 4.0f, -14f), d.NameBn, "BUS TERMINAL", 0f, new Color(0.10f, 0.32f, 0.58f));
            for (int i = 0; i < 4; i++) Lamp(c + new Vector3(-24f + i * 16f, 0f, 4f));
            Walker(c + new Vector3(-18f, 0f, 10f), c + new Vector3(18f, 0f, 10f), 1.5f);
            Walker(c + new Vector3(16f, 0f, -12f), c + new Vector3(-16f, 0f, -12f), 1.2f);
            TrafficVehicle(c + new Vector3(-3f, 0f, -34f), c + new Vector3(-3f, 0f, -70f), 8f, busColors[0], true);
        }

        private void BuildHighway(DistrictDef d)
        {
            Vector3 c = d.Centre;
            // Wide divided highway continuing north from the Cumilla gate.
            Box("HighwayRoad", new Vector3(0f, 0.02f, 178f), new Vector3(26f, 0.12f, 130f),
                new Color(0.15f, 0.16f, 0.18f), solid: true, smooth: 0.45f);
            Box("HighwayDivider", new Vector3(0f, 0.45f, 178f), new Vector3(1.2f, 0.9f, 130f),
                new Color(0.68f, 0.68f, 0.66f), solid: true);
            for (int i = 0; i < 16; i++)
            {
                float z = 120f + i * 8f;
                foreach (float x in new[] { -6.5f, 6.5f })
                    Box("HighwayDash", new Vector3(x, 0.10f, z), new Vector3(0.25f, 0.03f, 3f), Color.white, detail: true);
                if (i % 2 == 0)
                {
                    Sph("DividerBush", new Vector3(0f, 1.15f, z + 3f), new Vector3(1.1f, 0.7f, 1.6f), new Color(0.10f, 0.32f, 0.13f), detail: true);
                    Lamp(new Vector3(-13.5f, 0f, z));
                    Lamp(new Vector3(13.5f, 0f, z + 4f));
                }
            }
            // Sign gantry over the road.
            foreach (float s in new[] { -12.5f, 12.5f })
                Cyl("GantryPole", new Vector3(s, 3.6f, 150f), 0.22f, 7.2f, new Color(0.45f, 0.46f, 0.48f), solid: true);
            Box("GantryBeam", new Vector3(0f, 7.4f, 150f), new Vector3(27f, 0.5f, 0.5f), new Color(0.45f, 0.46f, 0.48f), solid: true);
            Box("GantrySign", new Vector3(0f, 6.0f, 150f), new Vector3(16f, 2.2f, 0.25f), new Color(0.05f, 0.42f, 0.25f), solid: true);
            Label("ঢাকা DHAKA  •  চট্টগ্রাম CHATTOGRAM", new Vector3(0f, 6.0f, 149.8f), 0.12f, Color.white, 0f);
            // Toll plaza hint.
            Box("TollCanopy", new Vector3(0f, 6.2f, 205f), new Vector3(30f, 0.4f, 8f), new Color(0.20f, 0.35f, 0.55f), solid: true);
            for (int i = -2; i <= 2; i++)
            {
                Box("TollBooth", new Vector3(i * 6f, 1.4f, 205f), new Vector3(2.2f, 2.8f, 3.2f), new Color(0.88f, 0.87f, 0.84f), solid: true);
                Cyl("TollColumn", new Vector3(i * 6f + 3f, 3.1f, 205f), 0.18f, 6.2f, new Color(0.50f, 0.51f, 0.53f), solid: true);
            }
            Sign(new Vector3(16f, 3.4f, 132f), d.NameBn, "DHAKA-CHATTOGRAM HIGHWAY", 0f, new Color(0.05f, 0.42f, 0.25f));
            for (int i = 0; i < 6; i++)
            {
                Tree(new Vector3(-19f, 0f, 128f + i * 18f), 1.2f);
                Tree(new Vector3(19f, 0f, 137f + i * 18f), 1.2f);
            }
            TrafficVehicle(new Vector3(6.5f, 0f, 125f), new Vector3(6.5f, 0f, 232f), 15f, new Color(0.65f, 0.35f, 0.12f), false, truck: true);
            TrafficVehicle(new Vector3(-6.5f, 0f, 232f), new Vector3(-6.5f, 0f, 125f), 14f, new Color(0.20f, 0.40f, 0.70f), false, truck: true);
            TrafficVehicle(new Vector3(9.5f, 0f, 160f), new Vector3(9.5f, 0f, 232f), 17f, new Color(0.80f, 0.80f, 0.82f), false);
            TrafficVehicle(new Vector3(-9.5f, 0f, 215f), new Vector3(-9.5f, 0f, 125f), 12f, new Color(0.15f, 0.50f, 0.28f), true);
        }

        private void BuildPark(DistrictDef d)
        {
            Vector3 c = d.Centre;
            Box("ParkGrass", c + Vector3.up * 0.05f, new Vector3(58f, 0.10f, 54f), new Color(0.22f, 0.50f, 0.20f), solid: true);
            Box("ParkPathNS", c + Vector3.up * 0.11f, new Vector3(4f, 0.06f, 54f), new Color(0.76f, 0.70f, 0.60f), solid: true);
            Box("ParkPathEW", c + Vector3.up * 0.11f, new Vector3(58f, 0.06f, 4f), new Color(0.76f, 0.70f, 0.60f), solid: true);
            Cyl("ParkPond", c + new Vector3(15f, 0.12f, 14f), 7f, 0.16f, new Color(0.16f, 0.46f, 0.64f), solid: true, smooth: 0.9f);
            Cyl("ParkPondRim", c + new Vector3(15f, 0.10f, 14f), 7.8f, 0.12f, new Color(0.70f, 0.66f, 0.58f), solid: true);
            // Gazebo.
            Cyl("GazeboBase", c + new Vector3(-14f, 0.25f, -12f), 4.2f, 0.5f, new Color(0.80f, 0.77f, 0.70f), solid: true);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Cyl("GazeboColumn", c + new Vector3(-14f + Mathf.Cos(a) * 3.6f, 2.2f, -12f + Mathf.Sin(a) * 3.6f),
                    0.14f, 3.6f, Color.white, solid: true);
            }
            Sph("GazeboRoof", c + new Vector3(-14f, 4.6f, -12f), new Vector3(9.5f, 2.6f, 9.5f), new Color(0.16f, 0.45f, 0.30f));
            // Flower beds + playground hint.
            Color[] flowers = { new Color(0.90f,0.30f,0.35f), new Color(0.95f,0.75f,0.20f), new Color(0.85f,0.45f,0.75f) };
            for (int i = 0; i < 6; i++)
                Box("FlowerBed", c + new Vector3(-20f + (i % 3) * 9f, 0.28f, 16f + (i / 3) * 7f),
                    new Vector3(6f, 0.35f, 3f), flowers[i % 3], detail: true);
            var slide = Box("Slide", c + new Vector3(16f, 1.1f, -14f), new Vector3(1.0f, 0.15f, 5f), new Color(0.90f, 0.55f, 0.12f), detail: true);
            slide.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
            Box("SlideSteps", c + new Vector3(16f, 1.0f, -17.5f), new Vector3(1.2f, 2.0f, 0.8f), new Color(0.30f, 0.50f, 0.80f), detail: true);
            Sign(c + new Vector3(10f, 3.2f, -24f), d.NameBn, "CITY PARK", 0f, new Color(0.14f, 0.45f, 0.22f));
            for (int i = 0; i < 10; i++)
            {
                float x = -24f + (i % 5) * 12f, z = i < 5 ? -21f : 22f;
                Tree(c + new Vector3(x, 0f, z), 1.1f);
                if (i % 2 == 0) Bench(c + new Vector3(3.4f, 0f, -20f + i * 4.4f), -90f);
                if (i % 3 == 0) Lamp(c + new Vector3(-3.4f, 0f, -18f + i * 4f));
            }
            Walker(c + new Vector3(0f, 0.12f, -24f), c + new Vector3(0f, 0.12f, 24f), 1.2f);
            Walker(c + new Vector3(-24f, 0.12f, 0f), c + new Vector3(24f, 0.12f, 0f), 1.0f);
        }

        private void BuildMosque(DistrictDef d)
        {
            // Respectful exterior only; no interior gameplay.
            Vector3 c = d.Centre;
            Box("MosqueCourtyard", c + Vector3.up * 0.06f, new Vector3(46f, 0.12f, 44f), new Color(0.78f, 0.75f, 0.68f), solid: true);
            Building(c + new Vector3(8f, 0f, 0f), 20f, 9f, 26f, new Color(0.95f, 0.94f, 0.90f), Vector3.left, new Color(0.12f, 0.45f, 0.32f));
            // Central dome + corner mini-domes.
            Cyl("DomeDrum", c + new Vector3(8f, 9.9f, 0f), 6.2f, 1.6f, new Color(0.93f, 0.92f, 0.88f), solid: true);
            Sph("MainDome", c + new Vector3(8f, 11.4f, 0f), new Vector3(12.5f, 7.5f, 12.5f), new Color(0.10f, 0.50f, 0.34f));
            Cyl("DomeFinial", c + new Vector3(8f, 15.6f, 0f), 0.10f, 1.8f, new Color(0.85f, 0.68f, 0.22f), detail: true);
            Sph("DomeFinialBall", c + new Vector3(8f, 16.6f, 0f), Vector3.one * 0.55f, new Color(0.85f, 0.68f, 0.22f), detail: true);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    Sph("MiniDome", c + new Vector3(8f + sx * 7.5f, 9.8f, sz * 10f), new Vector3(4.6f, 3.2f, 4.6f),
                        new Color(0.12f, 0.48f, 0.33f));
            // Minaret.
            Vector3 m = c + new Vector3(-8f, 0f, -14f);
            Box("MinaretBase", m + Vector3.up * 2f, new Vector3(3.4f, 4f, 3.4f), new Color(0.93f, 0.92f, 0.88f), solid: true);
            Cyl("MinaretShaft", m + Vector3.up * 12f, 1.15f, 16f, new Color(0.95f, 0.94f, 0.90f), solid: true);
            Cyl("MinaretBalcony", m + Vector3.up * 17.5f, 1.9f, 0.7f, new Color(0.12f, 0.45f, 0.32f), solid: true);
            Cyl("MinaretTop", m + Vector3.up * 19.6f, 0.95f, 3.4f, new Color(0.95f, 0.94f, 0.90f), solid: true);
            Sph("MinaretCap", m + Vector3.up * 22.2f, new Vector3(2.6f, 3.4f, 2.6f), new Color(0.10f, 0.50f, 0.34f));
            Cyl("MinaretFinial", m + Vector3.up * 24.4f, 0.08f, 1.6f, new Color(0.85f, 0.68f, 0.22f), detail: true);
            // Arched entrance hint + ablution fountain in courtyard.
            Box("MosqueArch", c + new Vector3(-2.2f, 3.2f, 0f), new Vector3(0.5f, 6.4f, 5.5f), new Color(0.12f, 0.45f, 0.32f), solid: true);
            Cyl("AblutionFountain", c + new Vector3(-12f, 0.55f, 8f), 2.6f, 1.1f, new Color(0.82f, 0.81f, 0.78f), solid: true);
            Cyl("AblutionWater", c + new Vector3(-12f, 1.12f, 8f), 2.2f, 0.08f, new Color(0.25f, 0.55f, 0.75f), smooth: 0.85f);
            Sign(c + new Vector3(-20f, 3.4f, 0f), d.NameBn, "CENTRAL MOSQUE", 90f, new Color(0.08f, 0.42f, 0.28f));
            for (int i = 0; i < 5; i++)
            {
                Tree(c + new Vector3(-18f, 0f, -18f + i * 9f), 1.0f);
                if (i % 2 == 0) Bench(c + new Vector3(-14f, 0f, -12f + i * 6f), 90f);
            }
            Walker(c + new Vector3(-16f, 0f, -16f), c + new Vector3(-16f, 0f, 16f), 1.0f);
        }

        private void BuildSchool(DistrictDef d)
        {
            Vector3 c = d.Centre;
            Box("SchoolGround", c + Vector3.up * 0.05f, new Vector3(58f, 0.10f, 52f), new Color(0.62f, 0.60f, 0.52f), solid: true);
            Building(c + new Vector3(-14f, 0f, 0f), 15f, 12f, 34f, new Color(0.92f, 0.86f, 0.70f), Vector3.right, new Color(0.65f, 0.30f, 0.18f));
            Box("SchoolSignBand", c + new Vector3(-6.2f, 10.6f, 0f), new Vector3(0.4f, 1.8f, 20f), new Color(0.15f, 0.40f, 0.65f), solid: true);
            Label(d.NameBn + "\nCUMILLA SCHOOL", c + new Vector3(-5.9f, 10.6f, 0f), 0.11f, Color.white, -90f);
            // Playing field with pitch markings + goal posts.
            Box("SchoolField", c + new Vector3(13f, 0.10f, 0f), new Vector3(26f, 0.08f, 40f), new Color(0.24f, 0.52f, 0.22f), solid: true);
            Box("FieldCentreLine", c + new Vector3(13f, 0.16f, 0f), new Vector3(24f, 0.03f, 0.3f), Color.white, detail: true);
            Cyl("FieldCentreCircle", c + new Vector3(13f, 0.15f, 0f), 3.2f, 0.04f, new Color(0.30f, 0.58f, 0.26f), detail: true);
            foreach (float sz in new[] { -18f, 18f })
            {
                foreach (float sx in new[] { -2.6f, 2.6f })
                    Cyl("GoalPost", c + new Vector3(13f + sx, 1.2f, sz), 0.07f, 2.4f, Color.white, detail: true);
                var bar = Cyl("GoalBar", c + new Vector3(13f, 2.4f, sz), 0.07f, 5.2f, Color.white, detail: true);
                bar.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            }
            FlagPole(c + new Vector3(-2f, 0f, -14f), 10f);
            Sign(c + new Vector3(24f, 3.4f, -16f), d.NameBn, "CUMILLA SCHOOL", -90f, new Color(0.15f, 0.40f, 0.65f));
            for (int i = 0; i < 6; i++)
            {
                Tree(c + new Vector3(-24f, 0f, -20f + i * 8f));
                if (i % 2 == 0) Bench(c + new Vector3(-3f, 0f, -16f + i * 6.5f), -90f);
            }
            Walker(c + new Vector3(2f, 0f, -18f), c + new Vector3(2f, 0f, 18f), 1.6f);
            Walker(c + new Vector3(13f, 0.15f, -14f), c + new Vector3(13f, 0.15f, 14f), 2.2f);
        }

        private void BuildHospital(DistrictDef d)
        {
            Vector3 c = d.Centre;
            Box("HospitalGround", c + Vector3.up * 0.05f, new Vector3(58f, 0.10f, 52f), new Color(0.68f, 0.68f, 0.66f), solid: true);
            Building(c + new Vector3(10f, 0f, 0f), 18f, 18f, 32f, new Color(0.93f, 0.94f, 0.95f), Vector3.left, new Color(0.75f, 0.18f, 0.18f));
            Building(c + new Vector3(12f, 0f, -22f), 16f, 10f, 14f, new Color(0.88f, 0.90f, 0.92f), Vector3.left, new Color(0.60f, 0.62f, 0.65f));
            // Red cross + EMERGENCY sign facing west (toward the city).
            Box("CrossV", c + new Vector3(0.7f, 15.5f, 0f), new Vector3(0.3f, 3.6f, 1.2f), new Color(0.85f, 0.12f, 0.14f), emission: 0.35f);
            Box("CrossH", c + new Vector3(0.7f, 15.5f, 0f), new Vector3(0.3f, 1.2f, 3.6f), new Color(0.85f, 0.12f, 0.14f), emission: 0.35f);
            Box("EmergencyBand", c + new Vector3(0.6f, 4.6f, 0f), new Vector3(0.4f, 1.7f, 18f), new Color(0.80f, 0.12f, 0.14f), solid: true);
            Label("জরুরি EMERGENCY", c + new Vector3(0.3f, 4.6f, 0f), 0.13f, Color.white, 90f);
            Box("EmergencyCanopy", c + new Vector3(-2.5f, 3.6f, 0f), new Vector3(7f, 0.3f, 14f), new Color(0.85f, 0.86f, 0.88f), solid: true);
            // Ambulance: white body, red stripe, light bar.
            var amb = VehicleBody("Ambulance", c + new Vector3(-8f, 0f, 2f), 90f, Color.white, false);
            Box("AmbulanceStripe", c + new Vector3(-8f, 1.05f, 1.02f), new Vector3(4.4f, 0.4f, 0.06f), new Color(0.85f, 0.12f, 0.14f), detail: true);
            Box("AmbulanceLights", c + new Vector3(-6.6f, 1.95f, 2f), new Vector3(0.5f, 0.22f, 1.4f), new Color(0.90f, 0.15f, 0.15f), detail: true, emission: 0.8f);
            VehicleBody("HospitalCar", c + new Vector3(-12f, 0f, -14f), 0f, new Color(0.70f, 0.72f, 0.75f), false);
            Sign(c + new Vector3(-24f, 3.6f, 10f), d.NameBn, "CUMILLA HOSPITAL", 90f, new Color(0.75f, 0.14f, 0.16f));
            for (int i = 0; i < 5; i++)
            {
                Tree(c + new Vector3(-20f, 0f, -20f + i * 10f));
                Lamp(c + new Vector3(-14f, 0f, -18f + i * 9f));
                if (i % 2 == 0) Bench(c + new Vector3(-6f, 0f, -16f + i * 8f), 90f);
            }
            Walker(c + new Vector3(-16f, 0f, -18f), c + new Vector3(-16f, 0f, 18f), 1.15f);
        }
    }
}
