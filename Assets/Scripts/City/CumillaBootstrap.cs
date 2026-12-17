using CumillaCity.Player;
using CumillaCity.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CumillaCity.City
{
    /// <summary>
    /// Runtime bootstrap for the first playable Unity scene. Creates the hero,
    /// camera, pedestrians and target-screen HUD without manual scene setup.
    /// Imported skeletal models will replace the primitive hero in later phases.
    /// </summary>
    public class CumillaBootstrap : MonoBehaviour
    {
        private static Material Mat(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { color = color };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
            return m;
        }

        private static GameObject Part(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = Mat(color);
            var collider = go.GetComponent<Collider>();
            if (collider) Destroy(collider);
            return go;
        }

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (FindObjectOfType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<StandaloneInputModule>();
            }

            var world = new GameObject("CumillaWorld");
            world.AddComponent<CumillaWorldBuilder>();
            world.AddComponent<RealismPass>();

            GameObject hero = BuildHero();
            BuildPedestrians();
            BuildHud(hero);
        }

        private GameObject BuildHero()
        {
            var hero = new GameObject("Yasin_XENO_Hero");
            hero.transform.position = new Vector3(-9.2f, 0.25f, 0f);
            hero.transform.rotation = Quaternion.Euler(0, 0, 0);

            var controller = hero.AddComponent<CharacterController>();
            controller.height = 1.78f;
            controller.radius = 0.38f;
            controller.center = new Vector3(0, 0.92f, 0);
            var movement = hero.AddComponent<CumillaPlayerController>();
            hero.AddComponent<PlayerActions>();
            hero.AddComponent<OutfitManager>();

            Color skin = new Color(0.62f, 0.42f, 0.28f);
            Color black = new Color(0.055f, 0.055f, 0.065f);
            // Sculpted primitive hero: hoodie torso, arms, cargo legs, sneakers.
            Part(PrimitiveType.Capsule, "HoodieTorso", new Vector3(0, 1.22f, 0), new Vector3(0.62f, 0.48f, 0.40f), black, hero.transform);
            Part(PrimitiveType.Sphere, "Hood", new Vector3(0, 1.52f, 0.17f), new Vector3(0.52f, 0.34f, 0.34f), black, hero.transform);
            Part(PrimitiveType.Sphere, "Head", new Vector3(0, 1.82f, 0), new Vector3(0.46f, 0.54f, 0.48f), skin, hero.transform);
            Part(PrimitiveType.Sphere, "Hair", new Vector3(0, 1.98f, 0.035f), new Vector3(0.49f, 0.34f, 0.50f), new Color(0.04f, 0.035f, 0.035f), hero.transform);
            foreach (float side in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Capsule, "Arm", new Vector3(side * 0.40f, 1.12f, 0), new Vector3(0.22f, 0.42f, 0.22f), black, hero.transform);
                Part(PrimitiveType.Sphere, "Hand", new Vector3(side * 0.42f, 0.68f, -0.02f), new Vector3(0.17f, 0.24f, 0.12f), skin, hero.transform);
                Part(PrimitiveType.Capsule, "CargoLeg", new Vector3(side * 0.18f, 0.48f, 0), new Vector3(0.27f, 0.42f, 0.29f), black, hero.transform);
                Part(PrimitiveType.Cube, "CargoPocket", new Vector3(side * 0.34f, 0.55f, -0.05f), new Vector3(0.10f, 0.22f, 0.24f), new Color(0.09f, 0.09f, 0.10f), hero.transform);
                Part(PrimitiveType.Cube, "Sneaker", new Vector3(side * 0.18f, 0.08f, -0.08f), new Vector3(0.25f, 0.14f, 0.46f), Color.white, hero.transform);
                Part(PrimitiveType.Sphere, "SneakerToe", new Vector3(side * 0.18f, 0.08f, -0.30f), new Vector3(0.24f, 0.13f, 0.20f), Color.white, hero.transform);
            }
            // Shoulders, neck, eyes and hoodie details so the hero reads
            // less like stacked capsules. Hero front is local -Z (sneaker
            // toes point -Z), so face/logo details sit at negative Z.
            Part(PrimitiveType.Sphere, "Shoulders", new Vector3(0, 1.46f, 0), new Vector3(0.78f, 0.36f, 0.44f), black, hero.transform);
            Part(PrimitiveType.Cylinder, "Neck", new Vector3(0, 1.60f, 0), new Vector3(0.20f, 0.16f, 0.20f), skin, hero.transform);
            foreach (float side in new[] { -1f, 1f })
                Part(PrimitiveType.Sphere, "Eye", new Vector3(side * 0.09f, 1.86f, -0.225f),
                    new Vector3(0.045f, 0.055f, 0.03f), new Color(0.03f, 0.02f, 0.02f), hero.transform);
            Part(PrimitiveType.Cube, "HoodieZip", new Vector3(0, 1.18f, -0.215f),
                new Vector3(0.035f, 0.62f, 0.03f), new Color(0.22f, 0.22f, 0.24f), hero.transform);
            Part(PrimitiveType.Cube, "HoodiePocket", new Vector3(0, 0.92f, -0.20f),
                new Vector3(0.40f, 0.20f, 0.06f), new Color(0.085f, 0.085f, 0.095f), hero.transform);

            var logo = new GameObject("XENO_Logo");
            logo.transform.SetParent(hero.transform, false);
            // Chest (front, -Z) and no Y rotation: it was on his back at
            // +Z rotated 180, which showed "XENO" mirrored through him.
            logo.transform.localPosition = new Vector3(0, 1.30f, -0.215f);
            logo.transform.localRotation = Quaternion.identity;
            var logoText = logo.AddComponent<TextMesh>();
            logoText.text = "X\nXENO";
            logoText.fontSize = 96;
            logoText.characterSize = 0.019f;
            logoText.anchor = TextAnchor.MiddleCenter;
            logoText.alignment = TextAlignment.Center;
            logoText.color = Color.white;

            Camera camera = Camera.main;
            if (camera == null)
            {
                var cameraGo = new GameObject("Main Camera");
                cameraGo.tag = "MainCamera";
                camera = cameraGo.AddComponent<Camera>();
                cameraGo.AddComponent<AudioListener>();
            }
            camera.transform.position = hero.transform.position + new Vector3(2.5f, 3.2f, -7.5f);
            camera.transform.LookAt(hero.transform.position + Vector3.up * 1.6f);
            movement.CameraPivot = camera.transform;
            return hero;
        }

        private void BuildPedestrians()
        {
            Color[] panjabi =
            {
                new Color(0.92f, 0.88f, 0.78f), new Color(0.72f, 0.82f, 0.92f),
                new Color(0.88f, 0.80f, 0.68f), new Color(0.62f, 0.72f, 0.66f)
            };
            for (int i = 0; i < 10; i++)
            {
                var npc = new GameObject("Pedestrian_" + i).transform;
                npc.position = new Vector3(-11f + (i % 3) * 1.4f, 0.25f, 8f + i * 5.5f);
                Color cloth = panjabi[i % panjabi.Length];
                Part(PrimitiveType.Capsule, "Panjabi", new Vector3(0, 0.95f, 0), new Vector3(0.55f, 0.62f, 0.38f), cloth, npc);
                Part(PrimitiveType.Sphere, "Head", new Vector3(0, 1.78f, 0), new Vector3(0.44f, 0.52f, 0.46f), new Color(0.62f, 0.42f, 0.28f), npc);
                Part(PrimitiveType.Sphere, "Hair", new Vector3(0, 1.94f, 0.03f), new Vector3(0.47f, 0.30f, 0.48f), new Color(0.04f, 0.035f, 0.035f), npc);
                Part(PrimitiveType.Sphere, "Shoulders", new Vector3(0, 1.42f, 0), new Vector3(0.68f, 0.32f, 0.40f), cloth, npc);
                if (i % 3 == 0) // tupi cap on some pedestrians
                    Part(PrimitiveType.Cylinder, "Tupi", new Vector3(0, 2.02f, 0), new Vector3(0.42f, 0.14f, 0.42f),
                        new Color(0.94f, 0.93f, 0.90f), npc);
                foreach (float side in new[] { -1f, 1f })
                {
                    Part(PrimitiveType.Capsule, "Arm", new Vector3(side * 0.36f, 1.05f, 0), new Vector3(0.20f, 0.40f, 0.20f), cloth, npc);
                    Part(PrimitiveType.Sphere, "Hand", new Vector3(side * 0.38f, 0.66f, -0.02f),
                        new Vector3(0.15f, 0.21f, 0.11f), new Color(0.62f, 0.42f, 0.28f), npc);
                    Part(PrimitiveType.Capsule, "Leg", new Vector3(side * 0.16f, 0.34f, 0), new Vector3(0.22f, 0.34f, 0.24f), Color.white, npc);
                    Part(PrimitiveType.Cube, "Sandal", new Vector3(side * 0.16f, 0.05f, -0.07f),
                        new Vector3(0.20f, 0.07f, 0.38f), new Color(0.25f, 0.18f, 0.12f), npc);
                }
            }
        }

        private static RectTransform Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            var image = go.AddComponent<Image>();
            image.color = color;
            return rect;
        }

        private static TMP_Text Label(Transform parent, string text, float size, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            var label = go.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = Color.white;
            label.alignment = alignment;
            label.fontStyle = FontStyles.Bold;
            return label;
        }

        private static Button RoundButton(Transform parent, string text, Vector2 anchoredPosition, float size)
        {
            var go = new GameObject("Button_" + text);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1, 0);
            rect.anchorMax = new Vector2(1, 0);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(size, size);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.02f, 0.03f, 0.05f, 0.72f);
            var button = go.AddComponent<Button>();
            Label(go.transform, text, size * 0.34f, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            return button;
        }

        private void BuildHud(GameObject hero)
        {
            var canvasGo = new GameObject("GameHudCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            Color dark = new Color(0.01f, 0.03f, 0.06f, 0.68f);
            Panel(canvasGo.transform, "PlayerPanel", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(24, -150), new Vector2(430, -24), dark);
            Label(canvasGo.transform, "YASIN\nLv. 1", 42, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(150, -145), new Vector2(420, -30));
            Panel(canvasGo.transform, "XpBar", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(150, -150), new Vector2(410, -132), new Color(0.10f, 0.45f, 1f));
            Label(canvasGo.transform, "$ 2,500", 38, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(28, -215), new Vector2(300, -160));
            Panel(canvasGo.transform, "MissionPanel", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(24, -360), new Vector2(520, -230), dark);
            Label(canvasGo.transform, "Main Mission\nGo to Cumilla Circuit House\n( 1280 m )", 34,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -355), new Vector2(510, -235));

            Panel(canvasGo.transform, "LocationPanel", new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-620, -92), new Vector2(-250, -24), dark);
            Label(canvasGo.transform, "Cumilla City   ★★★★", 36, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-600, -88), new Vector2(-260, -28), TextAlignmentOptions.Center);
            Panel(canvasGo.transform, "Minimap", new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-430, -390), new Vector2(-24, -110), new Color(0.16f, 0.30f, 0.18f, 0.92f));
            Label(canvasGo.transform, "▲", 54, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-260, -300), new Vector2(-190, -220), TextAlignmentOptions.Center);

            var touch = canvasGo.AddComponent<TouchControls>();
            touch.Player = hero.GetComponent<CumillaPlayerController>();
            var joystickBase = Panel(canvasGo.transform, "JoystickBase", new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(70, 60), new Vector2(390, 380), new Color(0.05f, 0.06f, 0.08f, 0.45f));
            var joystickKnob = Panel(joystickBase, "JoystickKnob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-70, -70), new Vector2(70, 70), new Color(0.92f, 0.94f, 0.96f, 0.82f));
            touch.JoystickBase = joystickBase;
            touch.JoystickKnob = joystickKnob;

            var actions = hero.GetComponent<PlayerActions>();
            RoundButton(canvasGo.transform, "RUN", new Vector2(-1770, 470), 120)
                .onClick.AddListener(() => touch.SetRun(true));
            RoundButton(canvasGo.transform, "👊", new Vector2(-300, 300), 190)
                .onClick.AddListener(actions.Punch);
            RoundButton(canvasGo.transform, "JUMP", new Vector2(-130, 470), 150)
                .onClick.AddListener(touch.PressJump);
            RoundButton(canvasGo.transform, "CROUCH", new Vector2(-470, 130), 150)
                .onClick.AddListener(actions.ToggleCrouch);
            RoundButton(canvasGo.transform, "PRONE", new Vector2(-220, 120), 160)
                .onClick.AddListener(actions.ToggleProne);
            RoundButton(canvasGo.transform, "OUTFIT", new Vector2(-620, 300), 130)
                .onClick.AddListener(hero.GetComponent<OutfitManager>().NextOutfit);
        }
    }
}
