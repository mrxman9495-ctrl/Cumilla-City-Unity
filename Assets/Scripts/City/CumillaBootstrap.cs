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
            var shader = ShaderUtil.Lit;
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

        public static string BootStatus = "CUMILLA CITY loading...";
        private void OnGUI()
        {
            if (BootStatus == null) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(0, Screen.height * 0.42f, Screen.width, 80), BootStatus, style);
        }
        private void Awake()
        {
            try { Boot(); }
            catch (System.Exception e) { BootStatus = "Error: " + e.Message; Debug.LogException(e); }
        }
        private void Boot()
        {
            // Camera first with sky-blue clear so first frame is never black.
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.76f, 0.96f);
            cam.allowHDR = false; cam.farClipPlane = 260f;
            camGo.AddComponent<AudioListener>();
            cam.transform.position = new Vector3(-6.7f, 3.45f, -7.5f);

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
            world.AddComponent<RealismPass3>();
            world.AddComponent<RealismPass4>();
            world.AddComponent<RealismPass5>();
            world.AddComponent<RealismPass6>();
            world.AddComponent<RealismPass7>();
            // v10: district architecture + streaming (additive).
            world.AddComponent<DistrictManager>();
            world.AddComponent<DistrictBuilder>();
            world.AddComponent<OsmCityLayer>(); // optional OSM layer, streamed

            GameObject hero = BuildHero();
            BuildPedestrians();
            var systems = new GameObject("GameSystems");
            systems.AddComponent<GameSystems>().Init(hero);
            var hud = new GameObject("MobileHud");
            hud.AddComponent<CumillaCity.UI.MobileHud>().Init(hero);
            BootStatus = null;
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
            hero.AddComponent<CharacterAnimator>().IsHero = true;

            Color skin = new Color(0.62f, 0.42f, 0.28f);
            Color black = new Color(0.055f, 0.055f, 0.065f);
            // Sculpted primitive hero: hoodie torso, arms, cargo legs, sneakers.
            Part(PrimitiveType.Capsule, "HoodieTorso", new Vector3(0, 1.22f, 0), new Vector3(0.62f, 0.48f, 0.40f), black, hero.transform);
            Part(PrimitiveType.Sphere, "Hood", new Vector3(0, 1.52f, 0.17f), new Vector3(0.52f, 0.34f, 0.34f), black, hero.transform);
            Part(PrimitiveType.Sphere, "Head", new Vector3(0, 1.82f, 0), new Vector3(0.46f, 0.54f, 0.48f), skin, hero.transform);
            Part(PrimitiveType.Sphere, "Hair", new Vector3(0, 1.98f, 0.035f), new Vector3(0.49f, 0.34f, 0.50f), new Color(0.04f, 0.035f, 0.035f), hero.transform);
            foreach (float side in new[] { -1f, 1f })
            {
                string lr = side < 0 ? "L" : "R";
                var armPivot = new GameObject("ArmPivot" + lr).transform;
                armPivot.SetParent(hero.transform, false);
                armPivot.localPosition = new Vector3(side * 0.40f, 1.44f, 0);
                var arm = Part(PrimitiveType.Capsule, "Arm", new Vector3(side * 0.03f, -0.32f, 0), new Vector3(0.21f, 0.40f, 0.21f), black, armPivot);
                arm.transform.localRotation = Quaternion.Euler(0, 0, side * 6f);
                Part(PrimitiveType.Cylinder, "SleeveCuff", new Vector3(side * 0.055f, -0.66f, 0), new Vector3(0.20f, 0.07f, 0.20f), new Color(0.10f,0.10f,0.11f), armPivot);
                Part(PrimitiveType.Sphere, "Hand", new Vector3(side * 0.06f, -0.80f, -0.02f), new Vector3(0.15f, 0.23f, 0.11f), skin, armPivot);
                // Sleeve fold creases.
                for (int f = 0; f < 3; f++)
                    Part(PrimitiveType.Cube, "SleeveFold", new Vector3(side * 0.03f, -0.25f - f * 0.18f, -0.105f),
                        new Vector3(0.16f, 0.018f, 0.02f), new Color(0.13f,0.13f,0.14f), armPivot);
                var legPivot = new GameObject("LegPivot" + lr).transform;
                legPivot.SetParent(hero.transform, false);
                legPivot.localPosition = new Vector3(side * 0.18f, 0.88f, 0);
                Part(PrimitiveType.Capsule, "CargoLeg", new Vector3(0, -0.40f, 0), new Vector3(0.26f, 0.40f, 0.28f), black, legPivot);
                Part(PrimitiveType.Cube, "CargoPocket", new Vector3(side * 0.16f, -0.33f, -0.05f), new Vector3(0.10f, 0.22f, 0.24f), new Color(0.09f, 0.09f, 0.10f), legPivot);
                Part(PrimitiveType.Cube, "PantSeam", new Vector3(0, -0.42f, -0.145f), new Vector3(0.02f, 0.62f, 0.015f), new Color(0.14f,0.14f,0.15f), legPivot);
                Part(PrimitiveType.Cylinder, "PantCuff", new Vector3(0, -0.74f, 0), new Vector3(0.25f, 0.06f, 0.27f), new Color(0.10f,0.10f,0.11f), legPivot);
                Part(PrimitiveType.Cube, "Sneaker", new Vector3(0, -0.80f, -0.08f), new Vector3(0.25f, 0.14f, 0.46f), Color.white, legPivot);
                Part(PrimitiveType.Sphere, "SneakerToe", new Vector3(0, -0.80f, -0.30f), new Vector3(0.24f, 0.13f, 0.20f), Color.white, legPivot);
                Part(PrimitiveType.Cube, "SneakerSole", new Vector3(0, -0.875f, -0.10f), new Vector3(0.27f, 0.045f, 0.52f), new Color(0.08f,0.08f,0.09f), legPivot);
                for (int lace = 0; lace < 3; lace++)
                    Part(PrimitiveType.Cube, "SneakerLace", new Vector3(0, -0.725f, -0.16f - lace * 0.07f),
                        new Vector3(0.17f, 0.02f, 0.035f), new Color(0.75f,0.76f,0.78f), legPivot);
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
            // Face: nose, brows, mouth, ears, hair fringe.
            Part(PrimitiveType.Sphere, "Nose", new Vector3(0, 1.79f, -0.235f), new Vector3(0.07f, 0.11f, 0.07f), skin * 0.92f, hero.transform);
            Part(PrimitiveType.Cube, "Mouth", new Vector3(0, 1.685f, -0.215f), new Vector3(0.11f, 0.018f, 0.02f), new Color(0.30f,0.16f,0.13f), hero.transform);
            foreach (float side in new[] { -1f, 1f })
            {
                var brow = Part(PrimitiveType.Cube, "Eyebrow", new Vector3(side * 0.095f, 1.925f, -0.215f),
                    new Vector3(0.11f, 0.022f, 0.02f), new Color(0.03f,0.025f,0.025f), hero.transform);
                brow.transform.localRotation = Quaternion.Euler(0, side * -18f, side * 6f);
                Part(PrimitiveType.Sphere, "Ear", new Vector3(side * 0.23f, 1.82f, 0), new Vector3(0.06f, 0.11f, 0.09f), skin * 0.95f, hero.transform);
                Part(PrimitiveType.Sphere, "EyeWhite", new Vector3(side * 0.09f, 1.86f, -0.218f),
                    new Vector3(0.075f, 0.06f, 0.025f), new Color(0.92f,0.90f,0.88f), hero.transform);
                // Hoodie drawstrings with aglets, pocket stitching, torso folds.
                var cord = Part(PrimitiveType.Cylinder, "Drawstring", new Vector3(side * 0.10f, 1.44f, -0.225f),
                    new Vector3(0.02f, 0.10f, 0.02f), new Color(0.85f,0.85f,0.86f), hero.transform);
                cord.transform.localRotation = Quaternion.Euler(4f, 0, side * 7f);
                Part(PrimitiveType.Sphere, "Aglets", new Vector3(side * 0.115f, 1.33f, -0.235f), Vector3.one * 0.035f, new Color(0.6f,0.62f,0.65f), hero.transform);
                var fold = Part(PrimitiveType.Cube, "HoodieFold", new Vector3(side * 0.19f, 1.08f, -0.195f),
                    new Vector3(0.025f, 0.42f, 0.02f), new Color(0.13f,0.13f,0.14f), hero.transform);
                fold.transform.localRotation = Quaternion.Euler(0, side * 25f, side * 10f);
                var stitch = Part(PrimitiveType.Cube, "PocketStitch", new Vector3(side * 0.17f, 0.96f, -0.235f),
                    new Vector3(0.02f, 0.17f, 0.015f), new Color(0.35f,0.36f,0.38f), hero.transform);
                stitch.transform.localRotation = Quaternion.Euler(0, 0, side * -28f);
            }
            for (int spike = -2; spike <= 2; spike++)
            {
                var fringe = Part(PrimitiveType.Sphere, "HairFringe",
                    new Vector3(spike * 0.085f, 2.06f - Mathf.Abs(spike) * 0.018f, -0.13f),
                    new Vector3(0.13f, 0.16f, 0.16f), new Color(0.045f,0.04f,0.04f), hero.transform);
                fringe.transform.localRotation = Quaternion.Euler(18f, 0, spike * -8f);
            }
            // Zipper teeth + pull, hood rim.
            for (int tooth = 0; tooth < 9; tooth++)
                Part(PrimitiveType.Cube, "ZipTooth", new Vector3(0, 0.94f + tooth * 0.065f, -0.235f),
                    new Vector3(0.045f, 0.022f, 0.015f), new Color(0.45f,0.47f,0.50f), hero.transform);
            Part(PrimitiveType.Cube, "ZipPull", new Vector3(0, 1.47f, -0.245f), new Vector3(0.04f, 0.09f, 0.02f), new Color(0.55f,0.57f,0.60f), hero.transform);
            var hoodRim = Part(PrimitiveType.Sphere, "HoodRim", new Vector3(0, 1.58f, 0.05f), new Vector3(0.5f,0.3f,0.4f), new Color(0.09f,0.09f,0.10f), hero.transform);

            var logo = new GameObject("XENO_Logo");
            logo.transform.SetParent(hero.transform, false);
            // Chest (front, -Z) and no Y rotation: it was on his back at
            // +Z rotated 180, which showed "XENO" mirrored through him.
            logo.transform.localPosition = new Vector3(0, 1.24f, -0.225f);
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
                new Color(0.88f, 0.80f, 0.68f), new Color(0.62f, 0.72f, 0.66f),
                new Color(0.85f, 0.72f, 0.62f), new Color(0.58f, 0.66f, 0.80f)
            };
            Color[] skins =
            {
                new Color(0.62f,0.42f,0.28f), new Color(0.55f,0.36f,0.24f),
                new Color(0.70f,0.48f,0.32f), new Color(0.48f,0.31f,0.21f)
            };
            Color[] lungiColors =
            {
                new Color(0.25f,0.45f,0.55f), new Color(0.55f,0.30f,0.22f),
                new Color(0.30f,0.50f,0.35f), new Color(0.45f,0.38f,0.60f)
            };
            for (int i = 0; i < 12; i++)
            {
                var npc = new GameObject("Pedestrian_" + i).transform;
                float laneX = i < 10 ? -11f + (i % 3) * 1.4f : 10.6f - (i % 2) * 1.5f;
                npc.position = new Vector3(laneX, 0.25f, 8f + i * 5.0f);
                float scale = 0.94f + (i % 4) * 0.035f;
                npc.localScale = Vector3.one * scale;
                Color cloth = panjabi[i % panjabi.Length];
                Color skin = skins[i % skins.Length];
                bool lungi = i % 3 == 1;
                // Panjabi body: torso + flared skirt hem to the knees.
                Part(PrimitiveType.Capsule, "Panjabi", new Vector3(0, 1.08f, 0), new Vector3(0.53f, 0.52f, 0.37f), cloth, npc);
                Part(PrimitiveType.Cylinder, "PanjabiSkirt", new Vector3(0, 0.72f, 0), new Vector3(0.56f, 0.30f, 0.42f), cloth * 0.97f, npc);
                Part(PrimitiveType.Sphere, "Shoulders", new Vector3(0, 1.42f, 0), new Vector3(0.66f, 0.31f, 0.39f), cloth, npc);
                Part(PrimitiveType.Cylinder, "Neck", new Vector3(0, 1.58f, 0), new Vector3(0.17f, 0.14f, 0.17f), skin, npc);
                // Collar band + button placket + chest pocket (front = -Z).
                Part(PrimitiveType.Cylinder, "PanjabiCollar", new Vector3(0, 1.52f, 0), new Vector3(0.30f, 0.07f, 0.28f), cloth * 0.88f, npc);
                Part(PrimitiveType.Cube, "Placket", new Vector3(0, 1.28f, -0.195f), new Vector3(0.07f, 0.42f, 0.02f), cloth * 0.90f, npc);
                for (int b = 0; b < 4; b++)
                    Part(PrimitiveType.Sphere, "PanjabiButton", new Vector3(0, 1.44f - b * 0.11f, -0.21f),
                        Vector3.one * 0.032f, new Color(0.25f,0.22f,0.20f), npc);
                Part(PrimitiveType.Cube, "ChestPocket", new Vector3(-0.15f, 1.30f, -0.185f), new Vector3(0.13f, 0.15f, 0.02f), cloth * 0.92f, npc);
                // Head, face, hair/beard variety.
                Part(PrimitiveType.Sphere, "Head", new Vector3(0, 1.78f, 0), new Vector3(0.42f, 0.52f, 0.45f), skin, npc);
                Part(PrimitiveType.Sphere, "Nose", new Vector3(0, 1.76f, -0.225f), new Vector3(0.065f, 0.10f, 0.065f), skin * 0.92f, npc);
                foreach (float side in new[] { -1f, 1f })
                {
                    Part(PrimitiveType.Sphere, "Eye", new Vector3(side * 0.085f, 1.83f, -0.21f),
                        new Vector3(0.04f, 0.05f, 0.025f), new Color(0.03f,0.02f,0.02f), npc);
                    Part(PrimitiveType.Sphere, "Ear", new Vector3(side * 0.215f, 1.79f, 0),
                        new Vector3(0.055f, 0.10f, 0.085f), skin * 0.95f, npc);
                }
                if (i % 4 == 2) // beard
                    Part(PrimitiveType.Sphere, "Beard", new Vector3(0, 1.62f, -0.10f),
                        new Vector3(0.36f, 0.30f, 0.30f), new Color(0.10f,0.09f,0.09f), npc);
                if (i % 3 == 0) // tupi cap
                {
                    Part(PrimitiveType.Cylinder, "Tupi", new Vector3(0, 2.02f, 0), new Vector3(0.42f, 0.15f, 0.42f),
                        new Color(0.94f, 0.93f, 0.90f), npc);
                    Part(PrimitiveType.Cylinder, "TupiBand", new Vector3(0, 1.96f, 0), new Vector3(0.44f, 0.05f, 0.44f),
                        new Color(0.80f, 0.78f, 0.72f), npc);
                }
                else if (i % 5 != 4) // hair (some balding)
                {
                    Part(PrimitiveType.Sphere, "Hair", new Vector3(0, 1.95f, 0.035f), new Vector3(0.45f, 0.29f, 0.47f),
                        i % 6 == 5 ? new Color(0.35f,0.34f,0.33f) : new Color(0.04f, 0.035f, 0.035f), npc);
                }
                if (i % 4 == 1) // glasses
                    foreach (float side in new[] { -1f, 1f })
                        Part(PrimitiveType.Cube, "Glasses", new Vector3(side * 0.09f, 1.83f, -0.225f),
                            new Vector3(0.11f, 0.09f, 0.015f), new Color(0.08f,0.08f,0.09f), npc);
                foreach (float side in new[] { -1f, 1f })
                {
                    string lr = side < 0 ? "L" : "R";
                    var armPivot = new GameObject("ArmPivot" + lr).transform;
                    armPivot.SetParent(npc, false);
                    armPivot.localPosition = new Vector3(side * 0.35f, 1.40f, 0);
                    Part(PrimitiveType.Capsule, "Arm", new Vector3(side * 0.03f, -0.30f, 0), new Vector3(0.19f, 0.38f, 0.19f), cloth, armPivot);
                    Part(PrimitiveType.Cylinder, "Cuff", new Vector3(side * 0.05f, -0.60f, 0), new Vector3(0.18f, 0.06f, 0.18f), cloth * 0.9f, armPivot);
                    Part(PrimitiveType.Sphere, "Hand", new Vector3(side * 0.055f, -0.73f, -0.02f),
                        new Vector3(0.14f, 0.21f, 0.10f), skin, armPivot);
                    if (side > 0 && i % 3 == 2) // shopping bag in right hand
                    {
                        Part(PrimitiveType.Cube, "Bag", new Vector3(0.10f, -0.95f, 0), new Vector3(0.30f, 0.38f, 0.14f),
                            new Color(0.85f,0.55f,0.20f), armPivot);
                        Part(PrimitiveType.Cube, "BagHandle", new Vector3(0.07f, -0.74f, 0), new Vector3(0.03f, 0.14f, 0.03f),
                            new Color(0.4f,0.3f,0.2f), armPivot);
                    }
                    var legPivot = new GameObject("LegPivot" + lr).transform;
                    legPivot.SetParent(npc, false);
                    legPivot.localPosition = new Vector3(side * 0.15f, 0.62f, 0);
                    if (lungi)
                    {
                        // Striped lungi wrap over both legs reads as one cloth;
                        // per-leg cylinders with band rings approximate it.
                        Part(PrimitiveType.Cylinder, "Lungi", new Vector3(0, -0.20f, 0), new Vector3(0.27f, 0.24f, 0.29f),
                            lungiColors[i % lungiColors.Length], legPivot);
                        for (int band = 0; band < 3; band++)
                            Part(PrimitiveType.Cylinder, "LungiStripe", new Vector3(0, -0.08f - band * 0.13f, 0),
                                new Vector3(0.285f, 0.025f, 0.305f), Color.white * 0.85f, legPivot);
                        Part(PrimitiveType.Capsule, "Shin", new Vector3(0, -0.48f, 0), new Vector3(0.16f, 0.16f, 0.17f), skin, legPivot);
                    }
                    else
                    {
                        Part(PrimitiveType.Capsule, "Leg", new Vector3(0, -0.26f, 0), new Vector3(0.21f, 0.30f, 0.23f),
                            i % 2 == 0 ? Color.white * 0.94f : new Color(0.30f,0.32f,0.36f), legPivot);
                    }
                    // Sandal sole + toe strap.
                    Part(PrimitiveType.Cube, "Sandal", new Vector3(0, -0.585f, -0.06f),
                        new Vector3(0.19f, 0.045f, 0.36f), new Color(0.25f, 0.18f, 0.12f), legPivot);
                    var strap = Part(PrimitiveType.Cube, "SandalStrap", new Vector3(0, -0.545f, -0.14f),
                        new Vector3(0.17f, 0.025f, 0.06f), new Color(0.35f,0.24f,0.15f), legPivot);
                    strap.transform.localRotation = Quaternion.Euler(-18f, 0, 0);
                    Part(PrimitiveType.Sphere, "Foot", new Vector3(0, -0.555f, -0.10f),
                        new Vector3(0.16f, 0.07f, 0.28f), skin, legPivot);
                }
                var animator = npc.gameObject.AddComponent<CharacterAnimator>();
                animator.WalkSpeed = 0.85f + (i % 4) * 0.16f;
                animator.Direction = i % 2 == 0 ? 1f : -1f;
                animator.Phase = i * 1.37f;
            }
        }

        private static Sprite _circleSprite;
        private static Sprite CircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - size / 2f) / (size / 2f);
                    float dy = (y - size / 2f) / (size / 2f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - d) * size * 0.5f);
                    // Soft inner ring shading so buttons read as discs.
                    float shade = d > 0.86f ? 1.25f : 1f;
                    tex.SetPixel(x, y, new Color(shade, shade, shade, a));
                }
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _circleSprite;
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
            image.sprite = CircleSprite();
            image.color = new Color(0.02f, 0.03f, 0.05f, 0.72f);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.55f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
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
            Panel(canvasGo.transform, "HealthBarBg", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(150, -185), new Vector2(410, -162), new Color(0.05f,0.05f,0.06f,0.8f));
            Panel(canvasGo.transform, "HealthBar", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(152, -183), new Vector2(392, -164), new Color(0.20f,0.85f,0.35f,0.95f));
            Panel(canvasGo.transform, "CompassPanel", new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(-330, -78), new Vector2(330, -22), dark);
            Label(canvasGo.transform, "W   NW   N   NE   E", 34, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(-320, -74), new Vector2(320, -26), TextAlignmentOptions.Center);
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
            // Minimap roads + river + player ring (pass 3 polish).
            Panel(canvasGo.transform, "MinimapRoadV", new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-245, -390), new Vector2(-215, -110), new Color(0.85f, 0.84f, 0.78f, 0.9f));
            Panel(canvasGo.transform, "MinimapRoadH", new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-430, -270), new Vector2(-24, -246), new Color(0.80f, 0.79f, 0.73f, 0.85f));
            Panel(canvasGo.transform, "MinimapRiver", new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-150, -390), new Vector2(-118, -110), new Color(0.30f, 0.55f, 0.80f, 0.85f));
            Label(canvasGo.transform, "KANDIRPAR", 24, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-420, -150), new Vector2(-250, -118), TextAlignmentOptions.Left);
            // Avatar disc with X emblem in the player panel.
            var avatar = Panel(canvasGo.transform, "Avatar", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(38, -138), new Vector2(136, -40), new Color(0.08f, 0.10f, 0.14f, 0.95f));
            avatar.GetComponent<Image>().sprite = CircleSprite();
            Label(canvasGo.transform, "X", 62, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(38, -138), new Vector2(136, -40), TextAlignmentOptions.Center);
            // Mission marker + weapon/ammo panel + alive counter.
            var missionMark = Panel(canvasGo.transform, "MissionMark", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(452, -320), new Vector2(504, -268), new Color(0.95f, 0.65f, 0.10f, 0.95f));
            missionMark.GetComponent<Image>().sprite = CircleSprite();
            Label(canvasGo.transform, "!", 40, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(452, -320), new Vector2(504, -268), TextAlignmentOptions.Center);
            Panel(canvasGo.transform, "WeaponPanel", new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-560, 24), new Vector2(-24, 108), dark);
            Label(canvasGo.transform, "RIFLE   30 / 90", 40, new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-540, 34), new Vector2(-44, 100), TextAlignmentOptions.Center);
            Label(canvasGo.transform, "ALIVE 20", 32, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(-110, -132), new Vector2(110, -88), TextAlignmentOptions.Center);

            var touch = canvasGo.AddComponent<TouchControls>();
            touch.Player = hero.GetComponent<CumillaPlayerController>();
            var joystickBase = Panel(canvasGo.transform, "JoystickBase", new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(70, 60), new Vector2(390, 380), new Color(0.05f, 0.06f, 0.08f, 0.45f));
            var joystickKnob = Panel(joystickBase, "JoystickKnob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-70, -70), new Vector2(70, 70), new Color(0.92f, 0.94f, 0.96f, 0.82f));
            joystickBase.GetComponent<Image>().sprite = CircleSprite();
            joystickKnob.GetComponent<Image>().sprite = CircleSprite();
            touch.JoystickBase = joystickBase;
            touch.JoystickKnob = joystickKnob;

            var actions = hero.GetComponent<PlayerActions>();
            RoundButton(canvasGo.transform, "RUN", new Vector2(-1770, 470), 120)
                .onClick.AddListener(() => touch.SetRun(true));
            RoundButton(canvasGo.transform, "PUNCH", new Vector2(-300, 300), 190)
                .onClick.AddListener(actions.Punch);
            RoundButton(canvasGo.transform, "JUMP", new Vector2(-130, 470), 150)
                .onClick.AddListener(touch.PressJump);
            RoundButton(canvasGo.transform, "CROUCH", new Vector2(-470, 130), 150)
                .onClick.AddListener(actions.ToggleCrouch);
            RoundButton(canvasGo.transform, "PRONE", new Vector2(-220, 120), 160)
                .onClick.AddListener(actions.ToggleProne);
            var fire = RoundButton(canvasGo.transform, "FIRE", new Vector2(-300, 560), 170);
            fire.GetComponent<Image>().color = new Color(0.75f, 0.12f, 0.10f, 0.85f);
            fire.onClick.AddListener(actions.Punch);
            RoundButton(canvasGo.transform, "OUTFIT", new Vector2(-620, 300), 130)
                .onClick.AddListener(hero.GetComponent<OutfitManager>().NextOutfit);
        }
    }
    /// <summary>
    /// Procedural walk/idle: limb swing from shoulder/hip pivots plus a
    /// small body bob. Pedestrians stroll the footpath and turn at the
    /// ends; the hero idles with a sway and swings when the controller
    /// actually moves him. No Animator/clips needed.
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        public bool IsHero;
        public float WalkSpeed = 1f;
        public float Direction = 1f;
        public float Phase;
        private float _fleeTimer;
        private Vector3 _fleeFrom;
        public void FleeFrom(Vector3 from) { _fleeFrom = from; _fleeTimer = 3.5f; }
        private Transform _armL, _armR, _legL, _legR, _head;
        private Transform[] _visual;
        private Vector3[] _basePos;
        private Vector3 _lastPos;
        private float _cycle;

        private void Start()
        {
            _armL = transform.Find("ArmPivotL"); _armR = transform.Find("ArmPivotR");
            _legL = transform.Find("LegPivotL"); _legR = transform.Find("LegPivotR");
            _head = transform.Find("Head");
            int n = transform.childCount;
            _visual = new Transform[n]; _basePos = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                _visual[i] = transform.GetChild(i);
                _basePos[i] = _visual[i].localPosition;
            }
            _lastPos = transform.position;
            _cycle = Phase;
        }

        private void Update()
        {
            float speed;
            if (IsHero)
            {
                Vector3 delta = transform.position - _lastPos;
                delta.y = 0f;
                speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
                _lastPos = transform.position;
            }
            else if (_fleeTimer > 0f)
            {
                _fleeTimer -= Time.deltaTime;
                speed = 4.6f;
                Vector3 away = transform.position - _fleeFrom;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                away.Normalize();
                // Keep fleeing on the footpath band.
                Vector3 next = transform.position + away * (speed * Time.deltaTime);
                next.x = Mathf.Clamp(next.x, -12.8f, 12.8f);
                next.z = Mathf.Clamp(next.z, -6f, 70f);
                transform.position = next;
                Direction = away.z >= 0f ? 1f : -1f;
                float fleeYaw = Mathf.Atan2(-away.x, -away.z) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.Euler(0, fleeYaw, 0), Time.deltaTime * 8f);
            }
            else
            {
                speed = WalkSpeed;
                transform.position += Vector3.forward * (Direction * WalkSpeed * Time.deltaTime);
                if (transform.position.z > 64f) Direction = -1f;
                if (transform.position.z < 1f) Direction = 1f;
                // Front of the model is local -Z.
                float targetYaw = Direction > 0f ? 180f : 0f;
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.Euler(0, targetYaw, 0), Time.deltaTime * 3f);
            }
            float moving = Mathf.Clamp01(speed / 1.2f);
            _cycle += Time.deltaTime * (2.2f + speed * 2.6f);
            float swing = Mathf.Sin(_cycle) * 26f * moving;
            float idleSway = IsHero ? Mathf.Sin(Time.time * 1.4f) * 2.2f : 0f;
            if (_armL) _armL.localRotation = Quaternion.Euler(swing + idleSway, 0, 4f);
            if (_armR) _armR.localRotation = Quaternion.Euler(-swing - idleSway, 0, -4f);
            if (_legL) _legL.localRotation = Quaternion.Euler(-swing * 0.85f, 0, 0);
            if (_legR) _legR.localRotation = Quaternion.Euler(swing * 0.85f, 0, 0);
            // Pass 3: head glances around while walking/idle, shoulders
            // counter-rotate slightly, feet pitch through the stride.
            if (_head) _head.localRotation = Quaternion.Euler(
                Mathf.Sin(_cycle * 0.5f) * 2.5f * moving,
                Mathf.Sin(Time.time * 0.45f + Phase) * (IsHero ? 7f : 13f), 0f);
            if (_legL) _legL.localRotation *= Quaternion.Euler(Mathf.Cos(_cycle) * 9f * moving, 0, 0);
            if (_legR) _legR.localRotation *= Quaternion.Euler(-Mathf.Cos(_cycle) * 9f * moving, 0, 0);
            float bob = Mathf.Abs(Mathf.Sin(_cycle)) * 0.035f * moving
                + (IsHero ? Mathf.Sin(Time.time * 1.4f) * 0.008f : 0f);
            for (int i = 0; i < _visual.Length; i++)
                if (_visual[i]) _visual[i].localPosition = _basePos[i] + Vector3.up * bob;
        }
    }
}
