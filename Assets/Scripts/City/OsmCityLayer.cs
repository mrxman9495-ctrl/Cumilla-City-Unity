using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CumillaCity.City
{
    /// <summary>
    /// Optional real-Cumilla layer from OpenStreetMap data.
    /// Map data (c) OpenStreetMap contributors, ODbL — attribution is shown
    /// on the in-world sign, in README and here. Raw tiles + converter live
    /// in Docs/osm/; the trimmed runtime JSON is Assets/Resources/cumilla-osm.json.txt
    /// (93 roads / 1050 segments, 650 building footprints, 36 water bodies,
    /// 30 named landmarks from Kandirpar, Dharmasagar-side and Gumti tiles).
    ///
    /// Alignment (documented, compressed-city scale): OSM origin is Kandirpar
    /// approx. 23.4650, 91.1800; local JSON coords are metres east/north of
    /// that origin. The layer is placed east of the procedural city at
    /// Offset (620, 30) with Scale 0.30 (1 game metre = ~3.3 real metres),
    /// so real layout (Town Hall, Circuit House, stadium side, Gumti) is
    /// recognisable without overlapping or breaking the gameplay districts.
    /// It registers with DistrictManager like any district, so streaming,
    /// detail-LOD and quality radii apply; at spawn it is streamed out and
    /// costs nothing. Toggle: PlayerPrefs "cc_osm_layer" (1 = on, default).
    ///
    /// Honest simplifications: building footprints are extruded as their
    /// bounding box (not the exact polygon), heights come from
    /// building:levels where mapped else a palette guess, roads are flat
    /// strips per segment, and only the largest 650 buildings / main roads
    /// survived trimming for the Galaxy A07 object budget.
    /// </summary>
    public class OsmCityLayer : MonoBehaviour
    {
        public static readonly Vector3 Offset = new Vector3(620f, 0f, 30f);
        public const float Scale = 0.30f;

        [Serializable] private class OsmRoad { public string c; public string n; public float[] p; }
        [Serializable] private class OsmBox { public float x, z, w, d, h; public string n; }
        [Serializable] private class OsmLandmark { public string n; public float x, z; }
        [Serializable] private class OsmData
        {
            public string attribution;
            public List<OsmRoad> roads;
            public List<OsmBox> buildings;
            public List<OsmBox> water;
            public List<OsmLandmark> landmarks;
        }

        private Transform _root, _detail;
        private int _count;
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        private static Material Mat(Color c, float smooth = 0.04f)
        {
            string key = $"{c.r:F2},{c.g:F2},{c.b:F2},{smooth:F2}";
            if (Cache.TryGetValue(key, out var m)) return m;
            m = new Material(ShaderUtil.Lit) { color = c };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            Cache[key] = m;
            return m;
        }

        private GameObject Box(string name, Vector3 pos, Vector3 scale, Color c,
            bool detail = false, bool solid = false, float yaw = 0f, float smooth = 0.04f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (yaw != 0f) go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Mat(c, smooth);
            if (Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)) < 3f)
                r.shadowCastingMode = ShadowCastingMode.Off;
            if (!solid)
            {
                var col = go.GetComponent<Collider>();
                if (col) Destroy(col);
            }
            go.transform.SetParent(detail ? _detail : _root, true);
            _count++;
            return go;
        }

        private void Label(string text, Vector3 pos, float size, Color color)
        {
            var go = new GameObject("OsmLabel");
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 72;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.transform.SetParent(_root, true);
            _count++;
        }

        private static Vector3 ToWorld(float x, float z) =>
            Offset + new Vector3(x * Scale, 0f, z * Scale);

        private void Start()
        {
            if (PlayerPrefs.GetInt("cc_osm_layer", 1) == 0) return;
            var asset = Resources.Load<TextAsset>("cumilla-osm.json");
            if (asset == null) { Debug.LogWarning("OSM layer: cumilla-osm.json not found"); return; }
            OsmData data;
            try { data = JsonUtility.FromJson<OsmData>(asset.text); }
            catch (Exception e) { Debug.LogWarning("OSM layer parse failed: " + e.Message); return; }
            if (data == null || data.roads == null) return;

            var root = new GameObject("District_OsmRealCumilla");
            root.transform.position = Offset;
            var detail = new GameObject("Detail");
            detail.transform.SetParent(root.transform, false);
            _root = root.transform; _detail = detail.transform; _count = 2;

            // Ground slab for the OSM zone + entry sign with attribution.
            Box("OsmGround", Offset + new Vector3(0f, -0.05f, 250f), new Vector3(430f, 0.10f, 760f),
                new Color(0.36f, 0.46f, 0.30f), solid: true, smooth: 0f);
            Box("OsmSign", Offset + new Vector3(-95f, 3.6f, -60f), new Vector3(0.4f, 3.2f, 22f),
                new Color(0.08f, 0.38f, 0.30f), solid: true);
            var signText = new GameObject("OsmSignText");
            signText.transform.position = Offset + new Vector3(-95.4f, 3.6f, -60f);
            signText.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var stm = signText.AddComponent<TextMesh>();
            stm.text = "আসল কুমিল্লা (OSM)\nREAL CUMILLA - OpenStreetMap\n(c) OpenStreetMap contributors";
            stm.fontSize = 72; stm.characterSize = 0.11f;
            stm.anchor = TextAnchor.MiddleCenter; stm.alignment = TextAlignment.Center;
            stm.color = Color.white;
            signText.transform.SetParent(_root, true); _count++;

            // Water (Dharmasagar-side ponds, Gumti river stretches).
            if (data.water != null)
                foreach (var w in data.water)
                {
                    Vector3 p = ToWorld(w.x, w.z);
                    Box("OsmWater", p + Vector3.up * 0.06f,
                        new Vector3(Mathf.Clamp(w.w * Scale, 2f, 80f), 0.10f, Mathf.Clamp(w.d * Scale, 2f, 80f)),
                        new Color(0.14f, 0.44f, 0.62f), solid: true, smooth: 0.9f);
                }

            // Roads: flat strip per segment, width by OSM highway class.
            foreach (var road in data.roads)
            {
                float width = road.c == "trunk" || road.c == "primary" ? 3.4f
                    : road.c == "secondary" ? 2.8f
                    : road.c == "tertiary" ? 2.3f : 1.7f;
                bool minor = width < 2.3f;
                for (int i = 0; i + 3 < road.p.Length; i += 2)
                {
                    Vector3 a = ToWorld(road.p[i], road.p[i + 1]);
                    Vector3 b = ToWorld(road.p[i + 2], road.p[i + 3]);
                    Vector3 mid = (a + b) * 0.5f + Vector3.up * 0.05f;
                    float len = Vector3.Distance(a, b);
                    if (len < 0.4f) continue;
                    float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                    Box("OsmRoad", mid, new Vector3(width, 0.08f, len + width * 0.6f),
                        new Color(0.17f, 0.18f, 0.20f), detail: minor, solid: !minor, yaw: yaw, smooth: 0.4f);
                }
            }

            // Buildings: footprint bbox extruded, Bangladeshi wall palette,
            // named ones get a sign label. Small ones go to Detail LOD.
            Color[] walls = { new Color(0.90f,0.82f,0.66f), new Color(0.84f,0.88f,0.84f),
                new Color(0.88f,0.76f,0.70f), new Color(0.80f,0.84f,0.92f),
                new Color(0.92f,0.88f,0.78f), new Color(0.86f,0.80f,0.88f) };
            if (data.buildings != null)
                foreach (var b in data.buildings)
                {
                    Vector3 p = ToWorld(b.x, b.z);
                    float w = Mathf.Max(1.2f, b.w * Scale), d = Mathf.Max(1.2f, b.d * Scale);
                    float h = Mathf.Clamp(b.h * Scale * 1.6f, 2.2f, 16f);
                    bool small = w * d < 26f && string.IsNullOrEmpty(b.n);
                    int hash = Mathf.Abs((int)(b.x * 7f + b.z * 13f));
                    Box("OsmBuilding", p + Vector3.up * h * 0.5f, new Vector3(w, h, d),
                        walls[hash % walls.Length], detail: small, solid: !small);
                    if (!small)
                        Box("OsmRoof", p + Vector3.up * (h + 0.18f), new Vector3(w + 0.3f, 0.36f, d + 0.3f),
                            new Color(0.52f, 0.48f, 0.44f));
                    if (!string.IsNullOrEmpty(b.n))
                        Label(b.n, p + Vector3.up * (h + 1.6f), 0.09f, Color.white);
                }

            if (data.landmarks != null)
                foreach (var lm in data.landmarks)
                    Label(lm.n, ToWorld(lm.x, lm.z) + Vector3.up * 7f, 0.10f, new Color(1f, 0.92f, 0.55f));

            var manager = FindObjectOfType<DistrictManager>();
            var def = DistrictManager.Def("osmreal");
            if (manager != null && def != null) manager.Register(def, root, detail, _count);
            Debug.Log("OSM_LAYER_BUILT objects=" + _count + " roads=" + data.roads.Count
                + " buildings=" + (data.buildings != null ? data.buildings.Count : 0));
            _root = null; _detail = null;
        }
    }
}
