using System.Collections.Generic;
using CumillaCity.City;
using CumillaCity.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CumillaCity.UI
{
    /// <summary>
    /// One transparent circular GTA-style touch button. Tracks its own
    /// pointer id so multitouch (joystick + look + buttons) never
    /// conflicts. In HUD-editor mode it can be dragged and resized.
    /// </summary>
    public class HudButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        public string Id;
        public bool Pressed { get; private set; }
        public System.Action OnDown;
        public System.Action OnUp;
        public MobileHud Hud;
        private int _pointerId = -1;
        private Image _image;
        private Color _baseColor;

        public void Setup(string id, MobileHud hud, Color color)
        {
            Id = id; Hud = hud; _baseColor = color;
            _image = GetComponent<Image>();
            _image.color = color;
        }

        public void SetOpacity(float opacity)
        {
            if (_image == null) _image = GetComponent<Image>();
            var c = _baseColor; c.a = opacity; _image.color = c;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId >= 0) return;
            _pointerId = eventData.pointerId;
            if (Hud != null && Hud.EditMode)
            {
                Hud.SelectForEdit(this);
                return;
            }
            Pressed = true;
            if (_image) _image.color = new Color(1f, 1f, 1f, Mathf.Min(1f, _baseColor.a + 0.35f));
            OnDown?.Invoke();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            if (Hud != null && Hud.EditMode)
            {
                var rect = (RectTransform)transform;
                rect.anchoredPosition += eventData.delta / Hud.CanvasScale;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            _pointerId = -1;
            if (Hud != null && Hud.EditMode) { Hud.SaveButtonLayout(this); return; }
            Pressed = false;
            SetOpacity(Hud != null ? Hud.ButtonOpacity : _baseColor.a);
            OnUp?.Invoke();
        }
    }

    /// <summary>
    /// Fully functional mobile HUD for CUMILLA CITY: analog joystick
    /// (camera-relative walk/run), right-side drag camera, jump /
    /// sprint / crouch / punch / interact-enter-exit, vehicle controls
    /// (steer, gas, brake/reverse, handbrake, speed), transparent
    /// circular buttons, no emoji, left/right-handed layouts, button
    /// size + opacity + sensitivity settings, HUD editor with
    /// PlayerPrefs persistence, benchmark/device screen, landscape.
    /// Every control drives the real player/vehicle systems.
    /// </summary>
    public class MobileHud : MonoBehaviour
    {
        public bool EditMode { get; private set; }
        public float ButtonOpacity { get; private set; } = 0.55f;
        public float CanvasScale { get; private set; } = 1f;

        private GameObject _hero;
        private CumillaPlayerController _player;
        private PlayerActions _actions;
        private Canvas _canvas;
        private readonly Dictionary<string, HudButton> _buttons = new Dictionary<string, HudButton>();
        private readonly Dictionary<string, Vector2> _defaultPos = new Dictionary<string, Vector2>();
        private readonly Dictionary<string, float> _defaultSize = new Dictionary<string, float>();
        private GameObject _onFootGroup;
        private GameObject _vehicleGroup;
        private GameObject _settingsPanel;
        private GameObject _benchmarkPanel;
        private TMP_Text _moneyText, _missionText, _toastText, _speedText,
            _interactLabel, _clockText, _wantedText, _benchmarkText, _playerText;
        private Image _healthFill;
        private RectTransform _joystickBase, _joystickKnob, _minimapMarker;
        private int _joystickPointer = -1;
        private int _lookPointer = -1;
        private Vector2 _lookLast;
        private bool _leftHanded;
        private float _buttonScale = 1f;
        private float _sensitivity = 1f;
        private HudButton _editSelected;
        private float _refreshTimer;

        private static Sprite _circle;
        private static Sprite CircleSprite()
        {
            if (_circle != null) return _circle;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - size / 2f) / (size / 2f);
                    float dy = (y - size / 2f) / (size / 2f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - d) * size * 0.5f);
                    float shade = d > 0.84f ? 1.35f : 1f; // rim ring
                    tex.SetPixel(x, y, new Color(shade, shade, shade, a));
                }
            tex.Apply();
            _circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _circle;
        }

        public void Init(GameObject hero)
        {
            _hero = hero;
            _player = hero.GetComponent<CumillaPlayerController>();
            _actions = hero.GetComponent<PlayerActions>();
            _leftHanded = PlayerPrefs.GetInt("cc_left_handed", 0) == 1;
            _buttonScale = PlayerPrefs.GetFloat("cc_button_scale", 1f);
            ButtonOpacity = PlayerPrefs.GetFloat("cc_button_opacity", 0.55f);
            _sensitivity = PlayerPrefs.GetFloat("cc_sensitivity", 1f);
            if (_player) _player.CameraSensitivity = _sensitivity;
            Build();
            ApplyLayout();
        }

        // ---------- construction helpers ----------
        private RectTransform Panel(Transform parent, string name, Vector2 anchor,
            Vector2 pos, Vector2 size, Color color, bool circle = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor; rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var image = go.AddComponent<Image>();
            image.color = color;
            if (circle) image.sprite = CircleSprite();
            image.raycastTarget = false;
            return rect;
        }

        private TMP_Text Label(Transform parent, string text, float fontSize, Vector2 anchor,
            Vector2 pos, Vector2 size, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor; rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var label = go.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.color = Color.white;
            label.alignment = align;
            label.fontStyle = FontStyles.Bold;
            label.raycastTarget = false;
            return label;
        }

        private HudButton MakeButton(Transform parent, string id, string text,
            Vector2 anchor, Vector2 pos, float size, Color color,
            System.Action onDown, System.Action onUp = null)
        {
            var go = new GameObject("Btn_" + id);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor; rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(size, size);
            var image = go.AddComponent<Image>();
            image.sprite = CircleSprite();
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.6f);
            outline.effectDistance = new Vector2(2f, -2f);
            var button = go.AddComponent<HudButton>();
            color.a = ButtonOpacity;
            button.Setup(id, this, color);
            button.OnDown = onDown;
            button.OnUp = onUp;
            Label(go.transform, text, size * 0.26f, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(size * 1.15f, size));
            _buttons[id] = button;
            _defaultPos[id] = pos;
            _defaultSize[id] = size;
            return button;
        }

        private void Build()
        {
            var canvasGo = new GameObject("GameHudCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            Transform root = canvasGo.transform;
            Color dark = new Color(0.01f, 0.03f, 0.06f, 0.62f);
            Color btnColor = new Color(0.03f, 0.05f, 0.08f, 1f);

            // Look-drag surface (behind buttons, right/left half by handedness
            // handled in pointer logic) + joystick surface: one full-screen
            // catcher that routes by pointer position/id.
            var catcher = new GameObject("TouchCatcher");
            catcher.transform.SetParent(root, false);
            var catcherRect = catcher.AddComponent<RectTransform>();
            catcherRect.anchorMin = Vector2.zero; catcherRect.anchorMax = Vector2.one;
            catcherRect.offsetMin = Vector2.zero; catcherRect.offsetMax = Vector2.zero;
            var catcherImage = catcher.AddComponent<Image>();
            catcherImage.color = new Color(0, 0, 0, 0);
            catcher.AddComponent<TouchCatcher>().Hud = this;

            // --- top-left player panel ---
            Panel(root, "PlayerPanel", new Vector2(0, 1), new Vector2(232, -78),
                new Vector2(424, 128), dark);
            var avatar = Panel(root, "Avatar", new Vector2(0, 1), new Vector2(82, -78),
                new Vector2(104, 104), new Color(0.08f, 0.10f, 0.14f, 0.95f), true);
            Label(root, "X", 58, new Vector2(0, 1), new Vector2(82, -78), new Vector2(104, 104));
            _playerText = Label(root, "YASIN  Lv. 1", 40, new Vector2(0, 1),
                new Vector2(292, -52), new Vector2(300, 52), TextAlignmentOptions.Left);
            Panel(root, "HealthBg", new Vector2(0, 1), new Vector2(292, -96),
                new Vector2(264, 22), new Color(0.05f, 0.05f, 0.06f, 0.85f));
            _healthFill = Panel(root, "HealthFill", new Vector2(0, 1), new Vector2(292, -96),
                new Vector2(258, 16), new Color(0.20f, 0.85f, 0.35f, 0.95f)).GetComponent<Image>();
            _moneyText = Label(root, "$ 2,500", 38, new Vector2(0, 1),
                new Vector2(150, -172), new Vector2(280, 50), TextAlignmentOptions.Left);
            _wantedText = Label(root, "", 40, new Vector2(0, 1),
                new Vector2(360, -172), new Vector2(220, 50), TextAlignmentOptions.Left);
            _wantedText.color = new Color(1f, 0.78f, 0.20f);

            // --- compass + clock/weather ---
            Panel(root, "CompassPanel", new Vector2(0.5f, 1), new Vector2(0, -50),
                new Vector2(660, 56), dark);
            Label(root, "W    NW    N    NE    E", 34, new Vector2(0.5f, 1),
                new Vector2(0, -50), new Vector2(640, 52));
            _clockText = Label(root, "10:30  Clear", 32, new Vector2(0.5f, 1),
                new Vector2(0, -104), new Vector2(420, 44));

            // --- mission panel ---
            Panel(root, "MissionPanel", new Vector2(0, 1), new Vector2(272, -292),
                new Vector2(520, 118), dark);
            _missionText = Label(root, "Main Mission", 33, new Vector2(0, 1),
                new Vector2(272, -292), new Vector2(492, 110), TextAlignmentOptions.Left);
            _toastText = Label(root, "", 40, new Vector2(0.5f, 1),
                new Vector2(0, -190), new Vector2(1200, 56));
            _toastText.color = new Color(1f, 0.85f, 0.35f);

            // --- minimap ---
            Panel(root, "Minimap", new Vector2(1, 1), new Vector2(-228, -250),
                new Vector2(404, 280), new Color(0.16f, 0.30f, 0.18f, 0.92f));
            Panel(root, "MinimapRoadV", new Vector2(1, 1), new Vector2(-228, -250),
                new Vector2(34, 280), new Color(0.85f, 0.84f, 0.78f, 0.9f));
            Panel(root, "MinimapRoadH", new Vector2(1, 1), new Vector2(-228, -250),
                new Vector2(404, 26), new Color(0.80f, 0.79f, 0.73f, 0.85f));
            Panel(root, "MinimapRiver", new Vector2(1, 1), new Vector2(-118, -250),
                new Vector2(30, 280), new Color(0.30f, 0.55f, 0.80f, 0.85f));
            Label(root, "CUMILLA CITY", 30, new Vector2(1, 1),
                new Vector2(-228, -132), new Vector2(400, 42));
            _minimapMarker = Panel(root, "MinimapMarker", new Vector2(1, 1),
                new Vector2(-228, -250), new Vector2(26, 26),
                new Color(1f, 0.80f, 0.15f, 1f), true);

            // --- joystick ---
            _joystickBase = Panel(root, "JoystickBase", new Vector2(0, 0),
                new Vector2(230, 230), new Vector2(320, 320),
                new Color(0.05f, 0.06f, 0.08f, 0.40f), true);
            _joystickKnob = Panel(_joystickBase, "JoystickKnob", new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(140, 140),
                new Color(0.92f, 0.94f, 0.96f, 0.80f), true);

            // --- on-foot buttons ---
            _onFootGroup = new GameObject("OnFootButtons");
            _onFootGroup.transform.SetParent(root, false);
            var foot = _onFootGroup.transform;
            MakeButton(foot, "jump", "JUMP", new Vector2(1, 0), new Vector2(-150, 300), 160, btnColor,
                () => { if (_player) _player.JumpQueued = true; });
            MakeButton(foot, "punch", "PUNCH", new Vector2(1, 0), new Vector2(-340, 210), 185,
                new Color(0.55f, 0.10f, 0.08f, 1f),
                () => { if (_actions) _actions.Punch(); });
            MakeButton(foot, "crouch", "CROUCH", new Vector2(1, 0), new Vector2(-520, 130), 150, btnColor,
                () => { if (_actions) _actions.ToggleCrouch(); });
            MakeButton(foot, "prone", "PRONE", new Vector2(1, 0), new Vector2(-170, 120), 145, btnColor,
                () => { if (_actions) _actions.ToggleProne(); });
            MakeButton(foot, "sprint", "SPRINT", new Vector2(0, 0), new Vector2(520, 150), 150, btnColor,
                () => { if (_player) _player.RunHeld = true; },
                () => { if (_player) _player.RunHeld = false; });
            var interact = MakeButton(foot, "interact", "ENTER", new Vector2(1, 0),
                new Vector2(-330, 470), 165, new Color(0.08f, 0.42f, 0.22f, 1f),
                () => { if (GameSystems.Instance) GameSystems.Instance.Interact(); });
            _interactLabel = interact.GetComponentInChildren<TMP_Text>();

            // --- vehicle buttons ---
            _vehicleGroup = new GameObject("VehicleButtons");
            _vehicleGroup.transform.SetParent(root, false);
            var veh = _vehicleGroup.transform;
            MakeButton(veh, "steerL", "<", new Vector2(0, 0), new Vector2(170, 240), 190, btnColor,
                () => SetSteer(-1f), () => SetSteer(0f));
            MakeButton(veh, "steerR", ">", new Vector2(0, 0), new Vector2(400, 240), 190, btnColor,
                () => SetSteer(1f), () => SetSteer(0f));
            MakeButton(veh, "gas", "GAS", new Vector2(1, 0), new Vector2(-170, 330), 205,
                new Color(0.08f, 0.45f, 0.20f, 1f),
                () => SetVehicleInput(gas: true), () => SetVehicleInput(gas: false));
            MakeButton(veh, "brake", "BRAKE", new Vector2(1, 0), new Vector2(-420, 220), 185,
                new Color(0.60f, 0.12f, 0.10f, 1f),
                () => SetVehicleInput(brake: true), () => SetVehicleInput(brake: false));
            MakeButton(veh, "handbrake", "HAND\nBRAKE", new Vector2(1, 0), new Vector2(-640, 150), 150, btnColor,
                () => SetVehicleInput(hand: true), () => SetVehicleInput(hand: false));
            MakeButton(veh, "exit", "EXIT", new Vector2(1, 0), new Vector2(-330, 570), 150,
                new Color(0.45f, 0.30f, 0.08f, 1f),
                () => { if (GameSystems.Instance) GameSystems.Instance.Interact(); });
            _speedText = Label(veh, "0 km/h", 54, new Vector2(1, 0),
                new Vector2(-300, 90), new Vector2(420, 70));
            _vehicleGroup.SetActive(false);

            // --- settings / benchmark buttons ---
            MakeButton(root, "settings", "SET", new Vector2(1, 1), new Vector2(-70, -470), 105, btnColor,
                ToggleSettings);
            BuildSettingsPanel(root);
            BuildBenchmarkPanel(root);
        }

        private void SetSteer(float value)
        {
            var vehicle = GameSystems.Instance ? GameSystems.Instance.CurrentVehicle : null;
            if (vehicle) vehicle.SteerInput = value;
        }

        private void SetVehicleInput(bool? gas = null, bool? brake = null, bool? hand = null)
        {
            var vehicle = GameSystems.Instance ? GameSystems.Instance.CurrentVehicle : null;
            if (!vehicle) return;
            if (gas.HasValue) vehicle.GasHeld = gas.Value;
            if (brake.HasValue) vehicle.BrakeHeld = brake.Value;
            if (hand.HasValue) vehicle.HandbrakeHeld = hand.Value;
        }

        // ---------- settings ----------
        private Slider MakeSlider(Transform parent, string label, float y,
            float min, float max, float value, System.Action<float> onChanged)
        {
            Label(parent, label, 32, new Vector2(0.5f, 0.5f), new Vector2(-260, y),
                new Vector2(380, 48), TextAlignmentOptions.Left);
            var go = new GameObject("Slider_" + label);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f); rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(190, y);
            rect.sizeDelta = new Vector2(460, 44);
            var bg = new GameObject("Background");
            bg.transform.SetParent(go.transform, false);
            var bgRect = bg.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero; bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero; bgRect.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.15f, 0.17f, 0.20f, 0.95f);
            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var faRect = fillArea.AddComponent<RectTransform>();
            faRect.anchorMin = Vector2.zero; faRect.anchorMax = Vector2.one;
            faRect.offsetMin = new Vector2(6, 6); faRect.offsetMax = new Vector2(-6, -6);
            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fillRect = fill.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
            fill.AddComponent<Image>().color = new Color(0.15f, 0.65f, 0.35f, 1f);
            var slider = go.AddComponent<Slider>();
            slider.fillRect = fillRect;
            slider.targetGraphic = bg.GetComponent<Image>();
            slider.minValue = min; slider.maxValue = max; slider.value = value;
            slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }

        private void BuildSettingsPanel(Transform root)
        {
            _settingsPanel = new GameObject("SettingsPanel");
            _settingsPanel.transform.SetParent(root, false);
            var rect = _settingsPanel.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f); rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(980, 760);
            _settingsPanel.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.07f, 0.94f);
            Transform p = _settingsPanel.transform;
            Label(p, "CUMILLA CITY - SETTINGS", 44, new Vector2(0.5f, 0.5f),
                new Vector2(0, 330), new Vector2(900, 60));
            MakeSlider(p, "Button size", 240, 0.7f, 1.5f, _buttonScale, v =>
            {
                _buttonScale = v;
                PlayerPrefs.SetFloat("cc_button_scale", v); PlayerPrefs.Save();
                ApplyLayout();
            });
            MakeSlider(p, "Button opacity", 160, 0.2f, 1f, ButtonOpacity, v =>
            {
                ButtonOpacity = v;
                PlayerPrefs.SetFloat("cc_button_opacity", v); PlayerPrefs.Save();
                foreach (var b in _buttons.Values) b.SetOpacity(v);
            });
            MakeSlider(p, "Camera sensitivity", 80, 0.3f, 2.5f, _sensitivity, v =>
            {
                _sensitivity = v;
                if (_player) _player.CameraSensitivity = v;
                PlayerPrefs.SetFloat("cc_sensitivity", v); PlayerPrefs.Save();
            });
            MakeSettingsButton(p, _leftHanded ? "Layout: LEFT-handed" : "Layout: RIGHT-handed",
                new Vector2(-240, -10), () =>
                {
                    _leftHanded = !_leftHanded;
                    PlayerPrefs.SetInt("cc_left_handed", _leftHanded ? 1 : 0);
                    PlayerPrefs.Save();
                    ApplyLayout();
                    ToggleSettings(); ToggleSettings(); // refresh label
                });
            MakeSettingsButton(p, "Graphics: cycle", new Vector2(240, -10), () =>
            {
                if (GameSystems.Instance == null) return;
                int next = ((int)GameSystems.Instance.CurrentQuality + 1) % 4; // Low..Ultra
                GameSystems.Instance.SetQualityManual((CumillaQuality)next);
                GameSystems.Instance.ShowToast("Graphics: " + (CumillaQuality)next);
            });
            MakeSettingsButton(p, "Edit HUD layout", new Vector2(-240, -110), () =>
            {
                EditMode = true;
                _settingsPanel.SetActive(false);
                if (GameSystems.Instance)
                    GameSystems.Instance.ShowToast("Drag buttons. SET to finish. +/- resize.");
            });
            MakeSettingsButton(p, "Benchmark / Device", new Vector2(240, -110), () =>
            {
                _benchmarkPanel.SetActive(true);
            });
            MakeSettingsButton(p, "Reset HUD layout", new Vector2(-240, -210), ResetLayout);
            MakeSettingsButton(p, "Close", new Vector2(240, -210), () =>
            {
                _settingsPanel.SetActive(false);
                EditMode = false;
            });
            // Editor resize controls live on the panel too.
            MakeSettingsButton(p, "Selected button +", new Vector2(-240, -310), () => ResizeSelected(1.12f));
            MakeSettingsButton(p, "Selected button -", new Vector2(240, -310), () => ResizeSelected(0.89f));
            _settingsPanel.SetActive(false);
        }

        private void MakeSettingsButton(Transform parent, string text, Vector2 pos, System.Action onClick)
        {
            var go = new GameObject("SetBtn_" + text);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f); rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(430, 78);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.10f, 0.16f, 0.22f, 0.98f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());
            Label(go.transform, text, 32, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(420, 74));
        }

        private void BuildBenchmarkPanel(Transform root)
        {
            _benchmarkPanel = new GameObject("BenchmarkPanel");
            _benchmarkPanel.transform.SetParent(root, false);
            var rect = _benchmarkPanel.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f); rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1020, 700);
            _benchmarkPanel.AddComponent<Image>().color = new Color(0.02f, 0.05f, 0.04f, 0.96f);
            Label(_benchmarkPanel.transform, "BENCHMARK - CUMILLA CITY", 44,
                new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(940, 60));
            _benchmarkText = Label(_benchmarkPanel.transform, "", 34,
                new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(940, 460),
                TextAlignmentOptions.Left);
            MakeSettingsButton(_benchmarkPanel.transform, "Close", new Vector2(0, -290),
                () => _benchmarkPanel.SetActive(false));
            _benchmarkPanel.SetActive(false);
        }

        private void ToggleSettings()
        {
            if (EditMode)
            {
                EditMode = false;
                if (GameSystems.Instance) GameSystems.Instance.ShowToast("HUD layout saved");
                return;
            }
            _settingsPanel.SetActive(!_settingsPanel.activeSelf);
        }

        // ---------- layout / editor ----------
        public void SelectForEdit(HudButton button)
        {
            _editSelected = button;
            if (GameSystems.Instance)
                GameSystems.Instance.ShowToast("Selected: " + button.Id);
        }

        private void ResizeSelected(float factor)
        {
            if (_editSelected == null) return;
            var rect = (RectTransform)_editSelected.transform;
            rect.sizeDelta *= factor;
            SaveButtonLayout(_editSelected);
        }

        public void SaveButtonLayout(HudButton button)
        {
            var rect = (RectTransform)button.transform;
            string prefix = "cc_btn_" + button.Id + (_leftHanded ? "_L" : "_R");
            PlayerPrefs.SetFloat(prefix + "_x", rect.anchoredPosition.x);
            PlayerPrefs.SetFloat(prefix + "_y", rect.anchoredPosition.y);
            PlayerPrefs.SetFloat(prefix + "_s", rect.sizeDelta.x / _buttonScale);
            PlayerPrefs.Save();
        }

        private void ResetLayout()
        {
            foreach (var id in _buttons.Keys)
                foreach (string side in new[] { "_L", "_R" })
                {
                    PlayerPrefs.DeleteKey("cc_btn_" + id + side + "_x");
                    PlayerPrefs.DeleteKey("cc_btn_" + id + side + "_y");
                    PlayerPrefs.DeleteKey("cc_btn_" + id + side + "_s");
                }
            PlayerPrefs.Save();
            ApplyLayout();
        }

        private void ApplyLayout()
        {
            foreach (var pair in _buttons)
            {
                string id = pair.Key;
                var rect = (RectTransform)pair.Value.transform;
                Vector2 pos = _defaultPos[id];
                float size = _defaultSize[id];
                // Mirror horizontally for left-handed layout: flip anchor
                // side and offset sign (settings button stays top-right).
                if (_leftHanded && id != "settings")
                {
                    rect.anchorMin = new Vector2(1f - rect.anchorMin.x, rect.anchorMin.y);
                    rect.anchorMax = rect.anchorMin;
                    pos = new Vector2(-pos.x, pos.y);
                }
                else if (!_leftHanded && id != "settings")
                {
                    // Restore default anchors by id group.
                    bool leftSide = id == "sprint" || id == "steerL" || id == "steerR";
                    rect.anchorMin = new Vector2(leftSide ? 0f : 1f, 0f);
                    rect.anchorMax = rect.anchorMin;
                }
                string prefix = "cc_btn_" + id + (_leftHanded ? "_L" : "_R");
                if (PlayerPrefs.HasKey(prefix + "_x"))
                {
                    pos = new Vector2(PlayerPrefs.GetFloat(prefix + "_x"),
                        PlayerPrefs.GetFloat(prefix + "_y"));
                    size = PlayerPrefs.GetFloat(prefix + "_s", size);
                }
                rect.anchoredPosition = pos;
                rect.sizeDelta = new Vector2(size, size) * _buttonScale;
                pair.Value.SetOpacity(ButtonOpacity);
            }
            // Joystick mirrors too.
            if (_joystickBase != null)
            {
                _joystickBase.anchorMin = new Vector2(_leftHanded ? 1f : 0f, 0f);
                _joystickBase.anchorMax = _joystickBase.anchorMin;
                _joystickBase.anchoredPosition = new Vector2(_leftHanded ? -230f : 230f, 230f);
            }
        }

        // ---------- touch routing (called by TouchCatcher) ----------
        public void PointerDown(PointerEventData eventData)
        {
            if (EditMode) return;
            bool joystickSide = _leftHanded
                ? eventData.position.x > Screen.width * 0.58f
                : eventData.position.x < Screen.width * 0.42f;
            bool driving = GameSystems.Instance != null && GameSystems.Instance.InVehicle;
            if (joystickSide && _joystickPointer < 0 && !driving)
            {
                _joystickPointer = eventData.pointerId;
                _joystickBase.position = eventData.position;
                UpdateJoystick(eventData.position);
            }
            else if (_lookPointer < 0)
            {
                _lookPointer = eventData.pointerId;
                _lookLast = eventData.position;
            }
        }

        public void PointerDrag(PointerEventData eventData)
        {
            if (eventData.pointerId == _joystickPointer)
                UpdateJoystick(eventData.position);
            else if (eventData.pointerId == _lookPointer && _player != null)
            {
                Vector2 delta = eventData.position - _lookLast;
                _lookLast = eventData.position;
                _player.LookInput += delta * 0.011f * _sensitivity;
            }
        }

        public void PointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _joystickPointer)
            {
                _joystickPointer = -1;
                if (_player) _player.MoveInput = Vector2.zero;
                if (_joystickKnob) _joystickKnob.anchoredPosition = Vector2.zero;
                ApplyLayout(); // joystick returns home
            }
            if (eventData.pointerId == _lookPointer)
                _lookPointer = -1;
        }

        private void UpdateJoystick(Vector2 screenPosition)
        {
            Vector2 delta = (screenPosition - (Vector2)_joystickBase.position) / CanvasScale;
            Vector2 clamped = Vector2.ClampMagnitude(delta, 95f);
            if (_joystickKnob) _joystickKnob.anchoredPosition = clamped;
            Vector2 value = clamped / 95f;
            if (value.magnitude < 0.10f) value = Vector2.zero;
            if (_player) _player.MoveInput = Vector2.ClampMagnitude(value, 1f);
        }

        private void Update()
        {
            CanvasScale = _canvas != null ? _canvas.scaleFactor : 1f;
            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer > 0f) return;
            _refreshTimer = 0.12f;
            var systems = GameSystems.Instance;
            if (systems == null) return;
            bool driving = systems.InVehicle;
            if (_onFootGroup.activeSelf == driving) _onFootGroup.SetActive(!driving);
            if (_vehicleGroup.activeSelf != driving) _vehicleGroup.SetActive(driving);
            if (_joystickBase) _joystickBase.gameObject.SetActive(!driving);
            _moneyText.text = "$ " + systems.Money.ToString("N0");
            _playerText.text = "YASIN  Lv. " + systems.Level;
            _healthFill.rectTransform.sizeDelta = new Vector2(258f * Mathf.Clamp01(systems.Health / 100f), 16f);
            _wantedText.text = systems.WantedStars > 0
                ? new string('★', systems.WantedStars) : "";
            _clockText.text = systems.ClockText + "   " + systems.WeatherName;
            _missionText.text = systems.AllMissionsDone
                ? "Main Mission\nAll missions complete. Free roam!"
                : "Main Mission\n" + systems.MissionTitle + "\n( " +
                  Mathf.RoundToInt(systems.MissionDistance) + " m )";
            _toastText.text = systems.Toast;
            if (_interactLabel) _interactLabel.text = systems.InteractLabel();
            if (driving && systems.CurrentVehicle)
                _speedText.text = Mathf.RoundToInt(systems.CurrentVehicle.SpeedKmh) + " km/h";
            if (_benchmarkPanel.activeSelf)
                _benchmarkText.text = systems.DeviceInfo +
                    "\nPreset: " + systems.ChosenPreset +
                    "\nFPS: " + systems.Fps.ToString("0") +
                    "\nQuality: " + systems.CurrentQuality;
            // Minimap marker follows hero along the street (z -20..80).
            if (_hero != null && _minimapMarker != null)
            {
                Vector3 focus = driving ? systems.CurrentVehicle.transform.position
                    : _hero.transform.position;
                float t = Mathf.Clamp01((focus.z + 20f) / 100f);
                float x = Mathf.Clamp(focus.x / 14f, -1f, 1f) * 60f;
                _minimapMarker.anchoredPosition = new Vector2(-228f + x, -370f + t * 240f);
            }
        }
    }

    /// <summary>Full-screen touch catcher behind the buttons.</summary>
    public class TouchCatcher : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public MobileHud Hud;
        public void OnPointerDown(PointerEventData e) { if (Hud) Hud.PointerDown(e); }
        public void OnDrag(PointerEventData e) { if (Hud) Hud.PointerDrag(e); }
        public void OnPointerUp(PointerEventData e) { if (Hud) Hud.PointerUp(e); }
    }
}
