using System.Collections;
using CumillaCity.Player;
using CumillaCity.Vehicles;
using UnityEngine;

namespace CumillaCity.City
{
    /// <summary>
    /// CUMILLA CITY core systems (pass 3 / v5): save game, missions with
    /// waypoint, day-night cycle, weather (clear/cloudy/rain), police
    /// wanted system, enter/exit vehicles, interact (tea stall), device
    /// detection + auto graphics preset, distance LOD culling.
    /// All procedural/original; no external assets.
    /// </summary>
    public class GameSystems : MonoBehaviour
    {
        public static GameSystems Instance { get; private set; }

        // ---- player state (saved) ----
        public int Money = 2500;
        public int Xp;
        public int Level = 1;
        public float Health = 100f;
        public int MissionIndex;
        public int WantedStars;
        public float TimeOfDay = 10.5f; // hours
        public string WeatherName = "Clear";

        public string MissionTitle => _missions[Mathf.Min(MissionIndex, _missions.Length - 1)].Title;
        public float MissionDistance { get; private set; }
        public bool AllMissionsDone => MissionIndex >= _missions.Length;
        public VehicleController CurrentVehicle { get; private set; }
        public bool InVehicle => CurrentVehicle != null;
        public string Toast { get; private set; } = "";
        private float _toastUntil;

        private struct Mission { public string Title; public Vector3 Target; public int Reward; public int XpReward; }
        private readonly Mission[] _missions =
        {
            new Mission { Title = "Go to Cumilla Gate", Target = new Vector3(0, 0, 68), Reward = 300, XpReward = 40 },
            new Mission { Title = "Visit Kandirpar Tea Stall", Target = new Vector3(-11.5f, 0, 8.6f), Reward = 200, XpReward = 30 },
            new Mission { Title = "Go to Cumilla Hospital", Target = new Vector3(11.5f, 0, 38), Reward = 350, XpReward = 50 },
            new Mission { Title = "Visit the School", Target = new Vector3(-11.5f, 0, 52), Reward = 350, XpReward = 50 },
            new Mission { Title = "Shop at Kandirpar Market", Target = new Vector3(11.5f, 0, 18), Reward = 400, XpReward = 60 },
            new Mission { Title = "Return to the Fruit Cart", Target = new Vector3(-10.5f, 0, 4), Reward = 500, XpReward = 80 },
            new Mission { Title = "Visit Dharmasagar Lake", Target = new Vector3(58f, 0, 60f), Reward = 600, XpReward = 90 },
            new Mission { Title = "Go to Cumilla Circuit House", Target = new Vector3(-52f, 0, 100f), Reward = 700, XpReward = 110 },
            new Mission { Title = "Reach the Bus Terminal", Target = new Vector3(78f, 0, 108f), Reward = 800, XpReward = 130 },
        };

        private GameObject _hero;
        private CumillaPlayerController _player;
        private Transform _waypoint;
        private Light _sun;
        private ParticleSystem _rain;
        private int _weather; // 0 clear 1 cloudy 2 rain
        private float _weatherTimer = 75f;
        private float _wantedDecay;
        private Transform _policeCar;
        private float _policeSpeed;
        private float _saveTimer = 15f;
        private float _cullTimer;
        private GraphicsQualityManager _quality;

        // ---- device / benchmark ----
        public string DeviceInfo { get; private set; } = "";
        public string ChosenPreset { get; private set; } = "";
        public float Fps { get; private set; }
        private float _fpsAccum; private int _fpsFrames; private float _fpsTimer;

        public void Init(GameObject hero)
        {
            Instance = this;
            _hero = hero;
            _player = hero.GetComponent<CumillaPlayerController>();
            _quality = gameObject.AddComponent<GraphicsQualityManager>();
            LoadGame();
            DetectDeviceAndPreset();
            BuildWaypoint();
            BuildRain();
            PlayerActions.OnPunchHit += OnPunchHit;
            VehicleController.OnPedestrianHit += OnVehicleHitPedestrian;
            ShowToast("Welcome to CUMILLA CITY");
        }

        private void OnDestroy()
        {
            PlayerActions.OnPunchHit -= OnPunchHit;
            VehicleController.OnPedestrianHit -= OnVehicleHitPedestrian;
            SaveGame();
        }

        private void OnApplicationPause(bool paused) { if (paused) SaveGame(); }

        // ---------- save / load ----------
        public void SaveGame()
        {
            PlayerPrefs.SetInt("cc_money", Money);
            PlayerPrefs.SetInt("cc_xp", Xp);
            PlayerPrefs.SetInt("cc_level", Level);
            PlayerPrefs.SetInt("cc_mission", MissionIndex);
            PlayerPrefs.SetFloat("cc_time", TimeOfDay);
            if (_hero != null && !InVehicle)
            {
                PlayerPrefs.SetFloat("cc_px", _hero.transform.position.x);
                PlayerPrefs.SetFloat("cc_pz", _hero.transform.position.z);
            }
            PlayerPrefs.Save();
        }

        private void LoadGame()
        {
            Money = PlayerPrefs.GetInt("cc_money", 2500);
            Xp = PlayerPrefs.GetInt("cc_xp", 0);
            Level = PlayerPrefs.GetInt("cc_level", 1);
            MissionIndex = PlayerPrefs.GetInt("cc_mission", 0);
            TimeOfDay = PlayerPrefs.GetFloat("cc_time", 10.5f);
            if (PlayerPrefs.HasKey("cc_px") && _hero != null)
                _hero.transform.position = new Vector3(
                    PlayerPrefs.GetFloat("cc_px"), 0.25f, PlayerPrefs.GetFloat("cc_pz"));
        }

        public void ShowToast(string text)
        {
            Toast = text;
            _toastUntil = Time.time + 3.2f;
        }

        // ---------- device detection / auto preset ----------
        private void DetectDeviceAndPreset()
        {
            int ramMb = SystemInfo.systemMemorySize;
            int cores = SystemInfo.processorCount;
            string gpu = SystemInfo.graphicsDeviceName;
            string cpu = SystemInfo.processorType;
            long storageMb = 0;
            try
            {
                var drive = new System.IO.DriveInfo(Application.persistentDataPath);
                storageMb = drive.AvailableFreeSpace / (1024 * 1024);
            }
            catch { storageMb = -1; }
            DeviceInfo =
                "Device: " + SystemInfo.deviceModel + "\n" +
                "CPU: " + cpu + " (" + cores + " cores)\n" +
                "GPU: " + gpu + "\n" +
                "RAM: " + ramMb + " MB\n" +
                "Android/API: " + SystemInfo.operatingSystem + "\n" +
                "Free storage: " + (storageMb >= 0 ? storageMb + " MB" : "unknown") + "\n" +
                "Screen: " + Screen.width + "x" + Screen.height;

            // Respect a manual choice; otherwise auto-select.
            if (PlayerPrefs.GetInt("cc_quality_manual", 0) == 1)
            {
                ChosenPreset = ((CumillaQuality)PlayerPrefs.GetInt("cumilla_quality", 2)).ToString() + " (manual)";
                return;
            }
            CumillaQuality preset;
            int targetFps;
            if (ramMb <= 3072 || cores <= 4)
            {
                preset = CumillaQuality.Low; targetFps = 30;
            }
            else if (ramMb <= 6144 || cores <= 6)
            {
                preset = CumillaQuality.Medium; targetFps = 45;
            }
            else if (ramMb <= 8192)
            {
                preset = CumillaQuality.High; targetFps = 60;
            }
            else
            {
                preset = CumillaQuality.Ultra; targetFps = 60;
            }
            _quality.SetQuality(preset);
            Application.targetFrameRate = targetFps;
            ChosenPreset = preset + " (auto, target " + targetFps + " fps)";
            // Low-end: thinner traffic so gameplay stays smooth.
            if (preset == CumillaQuality.Low)
                StartCoroutine(ThinTraffic());
        }

        private IEnumerator ThinTraffic()
        {
            yield return new WaitForSeconds(0.5f);
            if (CumillaWorldBuilder.Instance == null) yield break;
            var traffic = CumillaWorldBuilder.Instance.Traffic;
            for (int i = 0; i < traffic.Count; i++)
                if (i % 2 == 1 && traffic[i] != null)
                    traffic[i].gameObject.SetActive(false);
        }

        public void SetQualityManual(CumillaQuality quality)
        {
            PlayerPrefs.SetInt("cc_quality_manual", 1);
            _quality.SetQuality(quality);
            Application.targetFrameRate =
                quality == CumillaQuality.Low ? 30 :
                quality == CumillaQuality.Medium ? 45 : 60;
            ChosenPreset = quality + " (manual)";
            PlayerPrefs.Save();
        }

        public CumillaQuality CurrentQuality => _quality != null ? _quality.Current : CumillaQuality.High;

        // ---------- waypoint / missions ----------
        private void BuildWaypoint()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "MissionWaypoint";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = new Vector3(3.2f, 7f, 3.2f);
            var shader = ShaderUtil.Lit;
            var mat = new Material(shader) { color = new Color(1f, 0.72f, 0.12f, 0.30f) };
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(1f, 0.6f, 0.1f) * 0.8f);
            }
            go.GetComponent<Renderer>().material = mat;
            _waypoint = go.transform;
            UpdateWaypointPosition();
        }

        private void UpdateWaypointPosition()
        {
            if (_waypoint == null) return;
            if (AllMissionsDone) { _waypoint.gameObject.SetActive(false); return; }
            var target = _missions[MissionIndex].Target;
            _waypoint.position = new Vector3(target.x, 7f, target.z);
        }

        private void UpdateMissions()
        {
            if (AllMissionsDone || _hero == null) { MissionDistance = 0f; return; }
            Vector3 focus = InVehicle ? CurrentVehicle.transform.position : _hero.transform.position;
            var target = _missions[MissionIndex].Target;
            MissionDistance = Vector3.Distance(
                new Vector3(focus.x, 0, focus.z), new Vector3(target.x, 0, target.z));
            if (_waypoint != null)
                _waypoint.Rotate(0f, 40f * Time.deltaTime, 0f);
            if (MissionDistance < 4.2f)
            {
                var mission = _missions[MissionIndex];
                Money += mission.Reward;
                AddXp(mission.XpReward);
                MissionIndex++;
                ShowToast("Mission complete: +" + mission.Reward + " taka");
                UpdateWaypointPosition();
                SaveGame();
            }
        }

        private void AddXp(int amount)
        {
            Xp += amount;
            while (Xp >= Level * 100)
            {
                Xp -= Level * 100;
                Level++;
                ShowToast("Level up! Lv. " + Level);
            }
        }

        // ---------- interact / vehicles ----------
        public VehicleController NearestEnterableVehicle()
        {
            if (_hero == null) return null;
            VehicleController best = null;
            float bestDist = 4.2f;
            foreach (var vehicle in FindObjectsOfType<VehicleController>())
            {
                if (!vehicle.gameObject.activeInHierarchy) continue;
                float dist = Vector3.Distance(_hero.transform.position, vehicle.transform.position);
                if (dist < bestDist) { bestDist = dist; best = vehicle; }
            }
            return best;
        }

        public string InteractLabel()
        {
            if (InVehicle) return "EXIT";
            if (NearestEnterableVehicle() != null) return "ENTER";
            if (_hero != null && Vector3.Distance(_hero.transform.position,
                    new Vector3(-12.6f, 0, 8.6f)) < 3.4f) return "TEA 20tk";
            if (_hero != null && Vector3.Distance(_hero.transform.position,
                    new Vector3(-11.5f, 0, 4f)) < 3.4f) return "FRUIT 50tk";
            return "USE";
        }

        public void Interact()
        {
            if (InVehicle) { ExitVehicle(); return; }
            var vehicle = NearestEnterableVehicle();
            if (vehicle != null) { EnterVehicle(vehicle); return; }
            if (_hero == null) return;
            if (Vector3.Distance(_hero.transform.position, new Vector3(-12.6f, 0, 8.6f)) < 3.4f)
            {
                if (Money >= 20) { Money -= 20; Health = Mathf.Min(100f, Health + 25f); ShowToast("Tea +25 health"); }
                else ShowToast("Not enough money");
                return;
            }
            if (Vector3.Distance(_hero.transform.position, new Vector3(-11.5f, 0, 4f)) < 3.4f)
            {
                if (Money >= 50) { Money -= 50; Health = Mathf.Min(100f, Health + 45f); ShowToast("Fruit +45 health"); }
                else ShowToast("Not enough money");
            }
        }

        private void EnterVehicle(VehicleController vehicle)
        {
            CurrentVehicle = vehicle;
            vehicle.SetDriven(true);
            _player.InVehicle = true;
            _player.CameraTargetOverride = vehicle.transform;
            _player.CameraDistance = vehicle.name.Contains("Bus") ? 11f : 8.5f;
            foreach (var renderer in _hero.GetComponentsInChildren<Renderer>())
                renderer.enabled = false;
            ShowToast("Driving: " + vehicle.name);
        }

        private void ExitVehicle()
        {
            var vehicle = CurrentVehicle;
            CurrentVehicle = null;
            vehicle.SetDriven(false);
            _player.InVehicle = false;
            _player.CameraTargetOverride = null;
            _player.CameraDistance = 7.5f;
            Vector3 side = vehicle.transform.position - vehicle.transform.right * 2.1f;
            side.x = Mathf.Clamp(side.x, -12.4f, 12.4f);
            side.y = 0.25f;
            var controller = _hero.GetComponent<CharacterController>();
            if (controller) controller.enabled = false;
            _hero.transform.position = side;
            if (controller) controller.enabled = true;
            foreach (var renderer in _hero.GetComponentsInChildren<Renderer>())
                renderer.enabled = true;
            ShowToast("Exited vehicle");
            SaveGame();
        }

        // ---------- police / wanted ----------
        private void AddWanted(int stars, string reason)
        {
            WantedStars = Mathf.Clamp(WantedStars + stars, 0, 5);
            _wantedDecay = 0f;
            ShowToast("Police alert: " + reason + " (" + WantedStars + " star)");
            if (_policeCar == null) SpawnPolice();
        }

        private void OnPunchHit(GameObject ped)
        {
            var animator = ped.GetComponent<CharacterAnimator>();
            if (animator && _hero) animator.FleeFrom(_hero.transform.position);
            AddWanted(1, "assault");
        }

        private void OnVehicleHitPedestrian(GameObject ped)
        {
            var animator = ped.GetComponent<CharacterAnimator>();
            if (animator && CurrentVehicle) animator.FleeFrom(CurrentVehicle.transform.position);
            Health = Mathf.Max(5f, Health - 4f);
            AddWanted(2, "hit pedestrian");
        }

        private void SpawnPolice()
        {
            var root = new GameObject("PoliceCar").transform;
            root.position = new Vector3(2f, 0f, (_hero ? _hero.transform.position.z : 0f) - 42f);
            var shader = ShaderUtil.Lit;
            System.Action<string, Vector3, Vector3, Color> box = (name, pos, scale, color) =>
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(root, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                go.GetComponent<Renderer>().material = new Material(shader) { color = color };
                Destroy(go.GetComponent<Collider>());
            };
            box("PoliceBody", new Vector3(0, 0.55f, 0), new Vector3(1.9f, 0.75f, 4.7f), Color.white);
            box("PoliceStripe", new Vector3(0, 0.62f, 0), new Vector3(1.94f, 0.28f, 4.72f), new Color(0.08f, 0.20f, 0.55f));
            box("PoliceCabin", new Vector3(0, 1.15f, -0.2f), new Vector3(1.65f, 0.6f, 2.3f), new Color(0.08f, 0.13f, 0.20f));
            box("PoliceLightRed", new Vector3(-0.4f, 1.58f, -0.2f), new Vector3(0.7f, 0.18f, 0.4f), new Color(0.9f, 0.1f, 0.1f));
            box("PoliceLightBlue", new Vector3(0.4f, 1.58f, -0.2f), new Vector3(0.7f, 0.18f, 0.4f), new Color(0.1f, 0.25f, 0.95f));
            foreach (float x in new[] { -0.92f, 0.92f })
                foreach (float z in new[] { -1.6f, 1.6f })
                {
                    var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    wheel.name = "PoliceWheel";
                    wheel.transform.SetParent(root, false);
                    wheel.transform.localPosition = new Vector3(x, 0.38f, z);
                    wheel.transform.localScale = new Vector3(0.76f, 0.13f, 0.76f);
                    wheel.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                    wheel.GetComponent<Renderer>().material =
                        new Material(shader) { color = new Color(0.05f, 0.05f, 0.06f) };
                    Destroy(wheel.GetComponent<Collider>());
                }
            _policeCar = root;
            _policeSpeed = 0f;
        }

        private void UpdatePolice()
        {
            if (WantedStars <= 0)
            {
                if (_policeCar != null) { Destroy(_policeCar.gameObject); _policeCar = null; }
                return;
            }
            _wantedDecay += Time.deltaTime;
            if (_wantedDecay > 45f)
            {
                _wantedDecay = 0f;
                WantedStars--;
                ShowToast(WantedStars > 0 ? "Wanted level down" : "Police lost you");
                return;
            }
            if (_policeCar == null || _hero == null) return;
            Vector3 focus = InVehicle ? CurrentVehicle.transform.position : _hero.transform.position;
            Vector3 to = focus - _policeCar.position;
            to.y = 0f;
            float dist = to.magnitude;
            float maxSpeed = 13f + WantedStars * 2.2f;
            _policeSpeed = Mathf.MoveTowards(_policeSpeed,
                dist > 5f ? maxSpeed : 0f, 9f * Time.deltaTime);
            if (dist > 0.5f)
            {
                Quaternion look = Quaternion.LookRotation(to.normalized, Vector3.up);
                _policeCar.rotation = Quaternion.Slerp(_policeCar.rotation, look, Time.deltaTime * 2.4f);
                Vector3 next = _policeCar.position + _policeCar.forward * (_policeSpeed * Time.deltaTime);
                next.x = Mathf.Clamp(next.x, -12.2f, 12.2f);
                next.y = 0f;
                _policeCar.position = next;
            }
            // Flashing light bar.
            bool flash = Mathf.FloorToInt(Time.time * 6f) % 2 == 0;
            var red = _policeCar.Find("PoliceLightRed");
            var blue = _policeCar.Find("PoliceLightBlue");
            if (red) red.gameObject.SetActive(flash);
            if (blue) blue.gameObject.SetActive(!flash);
            if (dist < 3.4f && !InVehicle)
            {
                int fine = 200 * WantedStars;
                Money = Mathf.Max(0, Money - fine);
                WantedStars = 0;
                ShowToast("Caught by police. Fine " + fine + " taka");
                SaveGame();
            }
        }

        // ---------- day / night + weather ----------
        private void BuildRain()
        {
            var go = new GameObject("Rain");
            _rain = go.AddComponent<ParticleSystem>();
            var main = _rain.main;
            main.loop = true;
            main.startLifetime = 0.55f;
            main.startSpeed = 16f;
            main.startSize = 0.035f;
            main.startColor = new Color(0.75f, 0.85f, 1f, 0.55f);
            main.maxParticles = 2500;
            var emission = _rain.emission;
            emission.rateOverTime = 0f;
            var shape = _rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(46f, 1f, 46f);
            var velocity = _rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = new ParticleSystem.MinMaxCurve(-17f);
            velocity.x = new ParticleSystem.MinMaxCurve(2.2f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = ShaderUtil.Mat(Color.white);
            _rain.Play();
        }

        private void UpdateEnvironment()
        {
            // 1 game hour = 60 real seconds (full day 24 min).
            TimeOfDay = (TimeOfDay + Time.deltaTime / 60f) % 24f;
            if (_sun == null)
            {
                var sunGo = GameObject.Find("Sun");
                if (sunGo) _sun = sunGo.GetComponent<Light>();
            }
            float sunAngle = (TimeOfDay - 6f) / 12f * 180f; // 06:00 rise, 18:00 set
            float daylight = Mathf.Clamp01(Mathf.Sin(sunAngle * Mathf.Deg2Rad) * 1.6f);
            if (_sun != null)
            {
                _sun.transform.rotation = Quaternion.Euler(
                    Mathf.Clamp(sunAngle, -12f, 95f), -40f, 0f);
                float weatherDim = _weather == 2 ? 0.55f : _weather == 1 ? 0.78f : 1f;
                _sun.intensity = Mathf.Lerp(0.06f, 1.45f, daylight) * weatherDim;
                _sun.color = Color.Lerp(new Color(1f, 0.55f, 0.30f),
                    new Color(1f, 0.90f, 0.74f), daylight);
            }
            RenderSettings.ambientIntensity = Mathf.Lerp(0.22f, 0.66f, daylight)
                * (_weather == 2 ? 0.8f : 1f);
            RenderSettings.fogColor = Color.Lerp(new Color(0.05f, 0.07f, 0.13f),
                _weather == 2 ? new Color(0.62f, 0.68f, 0.74f) : new Color(0.80f, 0.85f, 0.88f),
                daylight);
            RenderSettings.fogStartDistance = _weather == 2 ? 26f : _weather == 1 ? 48f : 68f;
            RenderSettings.fogEndDistance = _weather == 2 ? 120f : _weather == 1 ? 175f : 235f;
            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
                RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(0.18f, 1.08f, daylight));

            _weatherTimer -= Time.deltaTime;
            if (_weatherTimer <= 0f)
            {
                _weatherTimer = 70f + Random.value * 70f;
                _weather = Random.Range(0, 3);
                WeatherName = _weather == 0 ? "Clear" : _weather == 1 ? "Cloudy" : "Rain";
                ShowToast("Weather: " + WeatherName);
            }
            if (_rain != null)
            {
                var emission = _rain.emission;
                emission.rateOverTime = _weather == 2 ? 1600f : 0f;
                Vector3 focus = InVehicle ? CurrentVehicle.transform.position
                    : _hero ? _hero.transform.position : Vector3.zero;
                _rain.transform.position = focus + Vector3.up * 17f;
            }
        }

        public string ClockText
        {
            get
            {
                int h = Mathf.FloorToInt(TimeOfDay);
                int m = Mathf.FloorToInt((TimeOfDay - h) * 60f);
                return h.ToString("00") + ":" + m.ToString("00");
            }
        }

        // ---------- LOD / distance culling ----------
        private void UpdateCulling()
        {
            _cullTimer -= Time.deltaTime;
            if (_cullTimer > 0f || _hero == null) return;
            _cullTimer = 0.6f;
            float cullDist = CurrentQuality == CumillaQuality.Low ? 55f
                : CurrentQuality == CumillaQuality.Medium ? 85f
                : CurrentQuality == CumillaQuality.High ? 125f : 190f;
            Vector3 focus = InVehicle ? CurrentVehicle.transform.position : _hero.transform.position;
            foreach (string rootName in new[] { "RealismDetails", "Realism3Details" })
            {
                var rootGo = GameObject.Find(rootName);
                if (rootGo == null) continue;
                foreach (Transform child in rootGo.transform)
                {
                    // Never cull skyline/clouds/wires (far by design).
                    if (child.name.StartsWith("Skyline") || child.name == "Cloud"
                        || child.name.Contains("Wire") || child.name == "BirdWing")
                        continue;
                    float dist = Vector3.Distance(focus, child.position);
                    bool visible = dist < cullDist;
                    if (child.gameObject.activeSelf != visible)
                        child.gameObject.SetActive(visible);
                }
            }
        }

        private void Update()
        {
            // Attach driving controllers to traffic once it exists.
            if (CumillaWorldBuilder.Instance != null)
            {
                foreach (var vehicle in CumillaWorldBuilder.Instance.Traffic)
                {
                    if (vehicle == null) continue;
                    if (vehicle.GetComponent<VehicleController>() == null)
                        vehicle.gameObject.AddComponent<VehicleController>();
                }
            }
            UpdateMissions();
            UpdatePolice();
            UpdateEnvironment();
            UpdateCulling();
            if (Time.time > _toastUntil) Toast = "";
            _saveTimer -= Time.deltaTime;
            if (_saveTimer <= 0f) { _saveTimer = 15f; SaveGame(); }
            // FPS meter for benchmark screen.
            _fpsAccum += Time.unscaledDeltaTime;
            _fpsFrames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.5f)
            {
                Fps = _fpsFrames / Mathf.Max(0.001f, _fpsAccum);
                _fpsAccum = 0f; _fpsFrames = 0; _fpsTimer = 0f;
            }
        }
    }
}
