using System.Collections.Generic;
using UnityEngine;

namespace CumillaCity.City
{
    public enum DistrictType
    {
        Core, Civic, Lake, Government, Market, Residential, Transport,
        Highway, Park, Religious, Education, Medical
    }

    /// <summary>Static definition of one city district (v10 master-prompt expansion).</summary>
    public class DistrictDef
    {
        public string Id;
        public string NameEn;
        public string NameBn;
        public Vector3 Centre;
        public float Radius;
        public DistrictType Type;
        public DistrictDef(string id, string en, string bn, float x, float z, float radius, DistrictType type)
        {
            Id = id; NameEn = en; NameBn = bn;
            Centre = new Vector3(x, 0f, z); Radius = radius; Type = type;
        }
    }

    /// <summary>
    /// District architecture + distance streaming for CUMILLA CITY.
    ///
    /// How it works (honest scope): every district is built once at boot under
    /// its own root GameObject. This manager checks the player's distance to
    /// each district centre a few times per second and activates/deactivates
    /// the whole root with hysteresis, so far districts cost no draw calls,
    /// no physics and no Update time. Each district also has a "Detail"
    /// subgroup (small props, laundry, crates, benches...) that only turns on
    /// at closer range — a simple two-level LOD.
    ///
    /// Occlusion: the built-in render pipeline build has no baked occlusion
    /// culling data (the world is procedural, generated at runtime), so the
    /// occlusion strategy is district streaming + camera far-plane per
    /// quality + the existing distance fog. That is stated plainly rather
    /// than pretending baked occlusion exists.
    ///
    /// Quality radii come from the saved quality preset (GraphicsQualityManager
    /// / GameSystems auto-quality writes "cumilla_quality"): Low targets the
    /// Galaxy A07 at 30 fps with a short stream radius, High targets the
    /// Infinix NOTE 50S with a much larger one.
    /// </summary>
    public class DistrictManager : MonoBehaviour
    {
        public static DistrictManager Instance { get; private set; }

        /// <summary>All districts, including the always-on Kandirpar core.</summary>
        public static readonly DistrictDef[] Defs =
        {
            new DistrictDef("kandirpar",    "Kandirpar",     "কান্দিরপাড়",      0f,   35f, 55f, DistrictType.Core),
            new DistrictDef("townhall",     "Town Hall",     "টাউন হল",        -78f,   15f, 34f, DistrictType.Civic),
            new DistrictDef("dharmasagar",  "Dharmasagar",   "ধর্মসাগর",        88f,   60f, 42f, DistrictType.Lake),
            new DistrictDef("circuithouse", "Circuit House", "সার্কিট হাউস",   -82f,  100f, 34f, DistrictType.Government),
            new DistrictDef("market",       "Kandirpar Market", "কান্দিরপাড় বাজার", 72f, -28f, 32f, DistrictType.Market),
            new DistrictDef("residential",  "Residential Area", "আবাসিক এলাকা", -75f, -45f, 36f, DistrictType.Residential),
            new DistrictDef("busterminal",  "Bus Terminal",  "বাস টার্মিনাল",   78f,  125f, 36f, DistrictType.Transport),
            new DistrictDef("highway",      "Dhaka-Chattogram Highway", "ঢাকা-চট্টগ্রাম মহাসড়ক", 0f, 185f, 48f, DistrictType.Highway),
            new DistrictDef("park",         "City Park",     "সিটি পার্ক",     -78f,  165f, 32f, DistrictType.Park),
            new DistrictDef("mosque",       "Central Mosque", "কেন্দ্রীয় মসজিদ", 62f,  18f, 26f, DistrictType.Religious),
            new DistrictDef("school",       "Cumilla School", "কুমিল্লা স্কুল", -68f,   58f, 30f, DistrictType.Education),
            new DistrictDef("hospital",     "Cumilla Hospital", "কুমিল্লা হাসপাতাল", 58f, -72f, 32f, DistrictType.Medical),
            new DistrictDef("osmreal",      "Real Cumilla (OSM)", "আসল কুমিল্লা", 620f, 120f, 260f, DistrictType.Core),
        };

        public static DistrictDef Def(string id)
        {
            foreach (var d in Defs) if (d.Id == id) return d;
            return null;
        }

        private class Entry
        {
            public DistrictDef Def;
            public GameObject Root;
            public GameObject Detail;
            public bool Active;
            public bool DetailActive;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private Transform _player;
        private float _timer;
        private int _lastQuality = -1;

        /// <summary>Name of the district the player is currently inside (for HUD/minimap use).</summary>
        public string CurrentDistrictEn { get; private set; } = "Kandirpar";
        public string CurrentDistrictBn { get; private set; } = "কান্দিরপাড়";
        public int ActiveDistricts { get; private set; }
        public int TotalDistrictObjects { get; private set; }

        private void Awake() { Instance = this; }

        public void Register(DistrictDef def, GameObject root, GameObject detail, int objectCount)
        {
            _entries.Add(new Entry { Def = def, Root = root, Detail = detail, Active = true, DetailActive = true });
            TotalDistrictObjects += objectCount;
            // Start streamed out; the first Update tick turns on what is near.
            root.SetActive(false);
        }

        // Streaming radii per quality preset (Low..ExperimentalExtreme).
        // Low = Galaxy A07 30 fps target; High = Infinix NOTE 50S.
        private static void Radii(int quality, out float stream, out float detail, out float farClip)
        {
            switch (quality)
            {
                // Radii are distance to the district EDGE (centre - 0.8*radius).
                case 0: stream = 36f;  detail = 18f;  farClip = 175f; break; // Low (A07, 30fps)
                case 1: stream = 55f;  detail = 30f;  farClip = 215f; break; // Medium
                case 2: stream = 85f;  detail = 48f;  farClip = 260f; break; // High (Infinix)
                default: stream = 120f; detail = 70f; farClip = 315f; break; // Ultra+
            }
        }

        private bool _skylineCleaned;
        private void CleanSkylineBackdrop()
        {
            // RealismPass3 placed blank SkylineSide backdrop towers around the
            // old core; districts now occupy that space, so towers inside a
            // district would stand in plazas/lake. Hide those, keep the rest.
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name != "SkylineSide" || !go.scene.IsValid()) continue;
                foreach (var d in Defs)
                {
                    if (d.Id == "kandirpar" || d.Id == "osmreal") continue;
                    if (Vector3.Distance(go.transform.position, d.Centre) < d.Radius + 8f)
                    { go.SetActive(false); break; }
                }
            }
        }

        private void Update()
        {
            if (!_skylineCleaned) { _skylineCleaned = true; CleanSkylineBackdrop(); }
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.4f;

            if (_player == null)
            {
                var hero = GameObject.Find("Yasin_XENO_Hero");
                if (hero != null) _player = hero.transform;
                else if (Camera.main != null) _player = Camera.main.transform;
                if (_player == null) return;
            }

            int quality = PlayerPrefs.GetInt("cumilla_quality", (int)CumillaQuality.High);
            Radii(quality, out float stream, out float detail, out float farClip);
            if (quality != _lastQuality)
            {
                _lastQuality = quality;
                // Far plane is our per-quality culling distance; fog itself is
                // owned by GameSystems (day/night + weather), so don't fight it.
                if (Camera.main != null) Camera.main.farClipPlane = farClip;
            }

            Vector3 p = _player.position;
            int active = 0;
            DistrictDef nearest = null; float nearestDist = float.MaxValue;
            foreach (var e in _entries)
            {
                float centreDist = Vector3.Distance(p, e.Def.Centre);
                float d = Mathf.Max(0f, centreDist - e.Def.Radius * 0.8f); // edge distance
                if (centreDist < nearestDist) { nearestDist = centreDist; nearest = e.Def; }

                // Hysteresis: turn on at stream radius, off 20 m beyond it,
                // so standing on the boundary doesn't flicker the district.
                bool want = e.Active ? d < stream + 20f : d < stream;
                if (want != e.Active)
                {
                    e.Active = want;
                    if (e.Root != null) e.Root.SetActive(want);
                }
                if (e.Active)
                {
                    active++;
                    bool wantDetail = e.DetailActive ? d < detail + 14f : d < detail;
                    if (wantDetail != e.DetailActive)
                    {
                        e.DetailActive = wantDetail;
                        if (e.Detail != null) e.Detail.SetActive(wantDetail);
                    }
                }
            }
            ActiveDistricts = active;
            if (nearest != null && nearestDist < nearest.Radius + 25f)
            {
                CurrentDistrictEn = nearest.NameEn;
                CurrentDistrictBn = nearest.NameBn;
            }
        }
    }

    /// <summary>
    /// Tiny object pool: pre-created objects are handed out and reused instead
    /// of Instantiate/Destroy churn. Used for district pedestrians and props.
    /// </summary>
    public class SimplePool
    {
        private readonly Queue<GameObject> _free = new Queue<GameObject>();
        private readonly System.Func<GameObject> _create;
        public int Created { get; private set; }

        public SimplePool(System.Func<GameObject> create, int prewarm)
        {
            _create = create;
            for (int i = 0; i < prewarm; i++) { var go = Create(); go.SetActive(false); _free.Enqueue(go); }
        }

        private GameObject Create() { Created++; return _create(); }

        public GameObject Get(Transform parent)
        {
            var go = _free.Count > 0 ? _free.Dequeue() : Create();
            go.transform.SetParent(parent, false);
            go.SetActive(true);
            return go;
        }

        public void Release(GameObject go)
        {
            go.SetActive(false);
            go.transform.SetParent(null, false);
            _free.Enqueue(go);
        }
    }

    /// <summary>Simple ping-pong pedestrian for district streets (pooled).</summary>
    public class DistrictWalker : MonoBehaviour
    {
        public Vector3 A, B;
        public float Speed = 1.3f;
        private float _t, _phase;
        private Transform _body;

        public void Init(Vector3 a, Vector3 b, float speed, float phase)
        {
            A = a; B = b; Speed = speed; _phase = phase;
            _t = phase % 1f;
            _body = transform.childCount > 0 ? transform.GetChild(0) : transform;
        }

        private void Update()
        {
            float len = Vector3.Distance(A, B);
            if (len < 0.1f) return;
            _t += Time.deltaTime * Speed / len;
            float ping = Mathf.PingPong(_t, 1f);
            Vector3 pos = Vector3.Lerp(A, B, ping);
            pos.y += Mathf.Abs(Mathf.Sin(Time.time * 6f + _phase * 9f)) * 0.045f;
            Vector3 dir = (B - A).normalized * (Mathf.FloorToInt(_t) % 2 == 0 ? 1f : -1f);
            transform.position = pos;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), Time.deltaTime * 4f);
            if (_body != null)
                _body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 6f + _phase * 9f) * 3f);
        }
    }

    /// <summary>Simple ping-pong vehicle for district roads/highway (not drivable;
    /// drivable traffic stays in CumillaWorldBuilder, untouched).</summary>
    public class DistrictVehicle : MonoBehaviour
    {
        public Vector3 A, B;
        public float Speed = 9f;
        private float _t;

        public void Init(Vector3 a, Vector3 b, float speed, float phase)
        {
            A = a; B = b; Speed = speed; _t = phase;
        }

        private void Update()
        {
            float len = Vector3.Distance(A, B);
            if (len < 0.1f) return;
            _t += Time.deltaTime * Speed / len;
            float ping = Mathf.PingPong(_t, 1f);
            transform.position = Vector3.Lerp(A, B, ping);
            Vector3 dir = (B - A).normalized * (Mathf.FloorToInt(_t) % 2 == 0 ? 1f : -1f);
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), Time.deltaTime * 2.5f);
        }
    }
}
