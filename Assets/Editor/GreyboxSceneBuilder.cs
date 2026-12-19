using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SunkenCurse.Core;
using SunkenCurse.Diagnostics;
using SunkenCurse.Gameplay;
using SunkenCurse.Player;
using SunkenCurse.UI;

namespace SunkenCurse.EditorTools
{
    /// <summary>
    /// Builds the Phase 1 greybox scene entirely through Unity editor APIs
    /// (no hand-authored .unity YAML).
    /// </summary>
    public static class GreyboxSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/GameplayGreybox.unity";
        private const string RootFolder = "Assets/_SunkenCurse";
        private const string MaterialFolder = RootFolder + "/Materials";

        private static readonly Color DeepTeal = new Color(0.02f, 0.07f, 0.09f);
        private static readonly Color Cyan = new Color(0.20f, 0.85f, 0.92f);
        private static readonly Color Gold = new Color(0.95f, 0.72f, 0.22f);
        private static readonly Color TextColor = new Color(0.92f, 0.97f, 0.97f);
        private static readonly Color MutedText = new Color(0.62f, 0.78f, 0.80f);

        private static Font uiFont;

        private sealed class HudRefs
        {
            public HUDController hud;
            public GameObject pausePanel;
            public GameObject victoryPanel;
            public GameObject defeatPanel;
            public Text defeatReasonText;
            public Button pauseResume;
            public Button pauseRestart;
            public Button victoryRestart;
            public Button defeatRestart;
            public readonly List<Button> quitButtons = new List<Button>();
        }

        [MenuItem("SunkenCurse/Setup/Create Gameplay Greybox Scene")]
        public static void CreateGreyboxScene()
        {
            try
            {
                BuildScene();
                Debug.Log("[SunkenCurse] GameplayGreybox scene created and saved.");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("[SunkenCurse] Greybox scene creation failed: " + exception);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("SunkenCurse/Open Gameplay Greybox Scene")]
        public static void OpenGreyboxScene()
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                Debug.LogError("[SunkenCurse] " + ScenePath + " does not exist. Create it first.");
                return;
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("[SunkenCurse] Opened " + ScenePath);
        }

        private static void BuildScene()
        {
            EnsureFolders();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ConfigureRendering();

            Material floorMaterial = CreateMaterial("M_GreyboxFloor", new Color(0.10f, 0.21f, 0.23f));
            Material wallMaterial = CreateMaterial("M_GreyboxWall", new Color(0.07f, 0.15f, 0.18f));
            Material obstacleMaterial = CreateMaterial("M_GreyboxObstacle", new Color(0.16f, 0.29f, 0.31f));
            Material pickupMaterial = CreateMaterial("M_OxygenPickup", new Color(0.25f, 0.9f, 1f), new Color(0.2f, 0.85f, 1f) * 2.4f);
            Material exitMaterial = CreateMaterial("M_ExitBeacon", new Color(1f, 0.75f, 0.22f), new Color(1f, 0.62f, 0.1f) * 3f);

            CreateLighting();
            CreateEnvironment(floorMaterial, wallMaterial, obstacleMaterial);

            GameObject player = CreatePlayer();

            OxygenPickup pickup = CreateOxygenPickup(pickupMaterial);
            CreateEscapePoint(exitMaterial);

            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerSwimController swim = player.GetComponent<PlayerSwimController>();
            PlayerInteractor interactor = player.GetComponent<PlayerInteractor>();

            HudRefs hudRefs = CreateHud(stats);

            GameObject managerGo = new GameObject("GameManager");
            GameManager manager = managerGo.AddComponent<GameManager>();
            manager.hud = hudRefs.hud;
            manager.playerController = swim;
            manager.playerStats = stats;
            manager.playerInteractor = interactor;
            manager.pausePanel = hudRefs.pausePanel;
            manager.victoryPanel = hudRefs.victoryPanel;
            manager.defeatPanel = hudRefs.defeatPanel;
            manager.defeatReasonText = hudRefs.defeatReasonText;
            manager.pauseResumeButton = hudRefs.pauseResume;
            manager.pauseRestartButton = hudRefs.pauseRestart;
            manager.victoryRestartButton = hudRefs.victoryRestart;
            manager.defeatRestartButton = hudRefs.defeatRestart;
            manager.quitButtons = hudRefs.quitButtons.ToArray();

            new GameObject("Phase1SelfTest").AddComponent<Phase1SelfTest>();

            if (pickup == null)
            {
                throw new InvalidOperationException("Oxygen pickup was not created.");
            }

            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                throw new InvalidOperationException("Failed to save scene to " + ScenePath);
            }

            RegisterScene(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                if (!AssetDatabase.IsValidFolder(RootFolder))
                {
                    AssetDatabase.CreateFolder("Assets", "_SunkenCurse");
                }

                AssetDatabase.CreateFolder(RootFolder, "Materials");
            }
        }

        private static void ConfigureRendering()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.12f, 0.15f);
            RenderSettings.fogDensity = 0.035f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.26f, 0.30f);
            RenderSettings.skybox = null;
        }

        private static void CreateLighting()
        {
            GameObject sunGo = new GameObject("Directional Light");
            sunGo.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.55f, 0.85f, 0.95f);
            sun.intensity = 0.7f;
            sun.shadows = LightShadows.None;

            CreatePointLight("Exit Beacon Light", new Vector3(0f, 3.5f, 14f), Gold, 8f, 16f);
            CreatePointLight("Pickup Glow", new Vector3(6f, 2.5f, -4f), Cyan, 3f, 7f);
        }

        private static void CreatePointLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.position = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private static void CreateEnvironment(Material floorMaterial, Material wallMaterial, Material obstacleMaterial)
        {
            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), floorMaterial);
            CreateBox("Wall_North", new Vector3(0f, 5f, 20f), new Vector3(40f, 10f, 1f), wallMaterial);
            CreateBox("Wall_South", new Vector3(0f, 5f, -20f), new Vector3(40f, 10f, 1f), wallMaterial);
            CreateBox("Wall_East", new Vector3(20f, 5f, 0f), new Vector3(1f, 10f, 40f), wallMaterial);
            CreateBox("Wall_West", new Vector3(-20f, 5f, 0f), new Vector3(1f, 10f, 40f), wallMaterial);
            CreateBox("Ceiling", new Vector3(0f, 10.5f, 0f), new Vector3(40f, 1f, 40f), wallMaterial);

            CreateBox("Obstacle_A", new Vector3(5f, 1.5f, 2f), new Vector3(3f, 3f, 3f), obstacleMaterial);
            CreateBox("Obstacle_B", new Vector3(-6f, 2f, 6f), new Vector3(4f, 4f, 4f), obstacleMaterial);
            CreateBox("Obstacle_C", new Vector3(0f, 1f, -6f), new Vector3(6f, 2f, 2f), obstacleMaterial);
            CreateBox("Obstacle_D", new Vector3(9f, 4f, -9f), new Vector3(2f, 4f, 2f), obstacleMaterial);
        }

        private static GameObject CreatePlayer()
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 2f, -12f);

            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.02f;

            GameObject cameraGo = new GameObject("PlayerCamera");
            cameraGo.transform.SetParent(player.transform, false);
            cameraGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            cameraGo.tag = "MainCamera";

            Camera camera = cameraGo.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 250f;
            camera.fieldOfView = 70f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = DeepTeal;

            cameraGo.AddComponent<AudioListener>();

            PlayerSwimController swim = player.AddComponent<PlayerSwimController>();
            swim.cameraTransform = cameraGo.transform;
            swim.swimSpeed = 3.5f;
            swim.sprintMultiplier = 1.8f;
            swim.mouseSensitivity = 0.12f;

            PlayerStats stats = player.AddComponent<PlayerStats>();
            stats.maxOxygen = 100f;
            stats.maxHealth = 100f;
            stats.oxygenDrainPerSecond = 2f;
            stats.suffocationDamagePerSecond = 15f;

            PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
            interactor.playerCamera = camera;
            interactor.interactionRange = 3f;

            return player;
        }

        private static OxygenPickup CreateOxygenPickup(Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "OxygenPickup";
            go.transform.position = new Vector3(6f, 2f, -4f);
            go.transform.localScale = Vector3.one * 0.8f;
            ApplyMaterial(go, material);

            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                collider.isTrigger = true;
            }

            OxygenPickup pickup = go.AddComponent<OxygenPickup>();
            pickup.oxygenAmount = 40f;
            return pickup;
        }

        private static void CreateEscapePoint(Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "EscapeBeacon";
            go.transform.position = new Vector3(0f, 2.5f, 14f);
            go.transform.localScale = new Vector3(1.2f, 2.5f, 1.2f);
            ApplyMaterial(go, material);

            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                collider.isTrigger = true;
            }

            go.AddComponent<EscapePoint>();
        }

        private static HudRefs CreateHud(PlayerStats stats)
        {
            HudRefs refs = new HudRefs();

            GameObject canvasGo = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            HUDController hud = canvasGo.AddComponent<HUDController>();
            hud.stats = stats;
            hud.oxygenColor = Cyan;
            hud.warningColor = new Color(0.95f, 0.68f, 0.20f);
            hud.criticalColor = new Color(0.92f, 0.25f, 0.22f);
            refs.hud = hud;

            RectTransform gameplayRoot = CreateRect(canvasGo.transform, "GameplayHUD", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            hud.gameplayRoot = gameplayRoot.gameObject;

            // --- Oxygen ---
            hud.oxygenLabel = CreateText(gameplayRoot, "OxygenLabel", "OXYGEN 100%", 22, Cyan, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -22f), new Vector2(320f, 28f));

            hud.oxygenFill = CreateBar(gameplayRoot, "OxygenBar", new Vector2(28f, -56f), new Vector2(300f, 18f), Cyan);

            // --- Health ---
            hud.healthLabel = CreateText(gameplayRoot, "HealthLabel", "HEALTH 100%", 18, MutedText, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -88f), new Vector2(320f, 24f));

            hud.healthFill = CreateBar(gameplayRoot, "HealthBar", new Vector2(28f, -116f), new Vector2(300f, 12f), Gold);

            // --- Objective ---
            hud.objectiveText = CreateText(gameplayRoot, "ObjectiveText", "Objective: collect oxygen, then reach the gold beacon.", 24, TextColor, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(1100f, 34f));

            // --- Prompt ---
            hud.promptText = CreateText(gameplayRoot, "PromptText", string.Empty, 26, Cyan, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(900f, 40f));

            // --- Crosshair ---
            CreateCrosshair(gameplayRoot);

            // --- Panels ---
            refs.pausePanel = CreateMenuPanel(canvasGo.transform, "PausePanel", "PAUSED", "Esc resumes the dive.",
                Cyan, out RectTransform pauseContent);
            refs.pauseResume = CreateButton(pauseContent, "ResumeButton", "RESUME", new Vector2(0f, 20f), new Vector2(320f, 62f), Cyan, out _);
            refs.pauseRestart = CreateButton(pauseContent, "RestartButton", "RESTART", new Vector2(0f, -56f), new Vector2(320f, 62f), new Color(0.12f, 0.30f, 0.34f), out _);
            refs.quitButtons.Add(CreateButton(pauseContent, "QuitButton", "QUIT", new Vector2(0f, -132f), new Vector2(320f, 62f), new Color(0.10f, 0.20f, 0.22f), out _));

            refs.victoryPanel = CreateMenuPanel(canvasGo.transform, "VictoryPanel", "ESCAPED THE DEEP", "You reached the beacon and made it out.",
                Gold, out RectTransform victoryContent);
            refs.victoryRestart = CreateButton(victoryContent, "RestartButton", "RESTART", new Vector2(0f, -40f), new Vector2(320f, 62f), Gold, out _);
            refs.quitButtons.Add(CreateButton(victoryContent, "QuitButton", "QUIT", new Vector2(0f, -116f), new Vector2(320f, 62f), new Color(0.14f, 0.24f, 0.26f), out _));

            refs.defeatPanel = CreateMenuPanel(canvasGo.transform, "DefeatPanel", "LOST TO THE DEEP", "You ran out of oxygen.",
                new Color(0.92f, 0.35f, 0.28f), out RectTransform defeatContent);
            refs.defeatReasonText = CreateText(defeatContent, "ReasonText", "You ran out of oxygen.", 24, MutedText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(900f, 34f));
            refs.defeatRestart = CreateButton(defeatContent, "RestartButton", "RESTART", new Vector2(0f, -80f), new Vector2(320f, 62f), new Color(0.92f, 0.35f, 0.28f), out _);
            refs.quitButtons.Add(CreateButton(defeatContent, "QuitButton", "QUIT", new Vector2(0f, -156f), new Vector2(320f, 62f), new Color(0.14f, 0.24f, 0.26f), out _));

            refs.pausePanel.SetActive(false);
            refs.victoryPanel.SetActive(false);
            refs.defeatPanel.SetActive(false);

            CreateEventSystem();

            return refs;
        }

        private static void CreateCrosshair(Transform parent)
        {
            CreateImage(parent, "CrosshairDot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(6f, 6f), new Vector2(0f, 0f), Cyan);
            CreateImage(parent, "CrosshairH", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26f, 2f), new Vector2(0f, 0f), new Color(Cyan.r, Cyan.g, Cyan.b, 0.55f));
            CreateImage(parent, "CrosshairV", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(2f, 26f), new Vector2(0f, 0f), new Color(Cyan.r, Cyan.g, Cyan.b, 0.55f));
        }

        private static GameObject CreateMenuPanel(Transform parent, string name, string title, string subtitle, Color accent, out RectTransform content)
        {
            RectTransform root = CreateRect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Image background = root.gameObject.AddComponent<Image>();
            background.color = new Color(0.01f, 0.05f, 0.06f, 0.92f);

            content = CreateRect(root, "Content", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 800f));

            CreateText(content, "Title", title, 64, accent, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(1200f, 90f));

            CreateText(content, "Subtitle", subtitle, 24, MutedText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 105f), new Vector2(1200f, 36f));

            return root.gameObject;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color color, out Text labelText)
        {
            RectTransform rect = CreateRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            button.colors = colors;

            labelText = CreateText(rect, "Label", label, 26, new Color(0.02f, 0.09f, 0.10f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            return button;
        }

        private static Image CreateBar(Transform parent, string name, Vector2 position, Vector2 size, Color fillColor)
        {
            RectTransform background = CreateRect(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), position, size);
            Image backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.color = new Color(0f, 0f, 0f, 0.55f);

            RectTransform fill = CreateRect(background, "Fill", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.offsetMin = new Vector2(2f, 2f);
            fill.offsetMax = new Vector2(-2f, -2f);

            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = fillColor;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 1f;

            return fillImage;
        }

        private static Image CreateImage(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 position, Color color)
        {
            RectTransform rect = CreateRect(parent, name, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor anchor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = CreateRect(parent, name, anchorMin, anchorMax, pivot, position, size);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = UiFont;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            if (anchorMin == Vector2.zero && anchorMax == Vector2.one)
            {
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            return rect;
        }

        private static void CreateEventSystem()
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            InputSystemUIInputModule module = go.GetComponent<InputSystemUIInputModule>();

            // The module needs default actions, otherwise UI clicks are never routed.
            MethodInfo assign = module.GetType().GetMethod("AssignDefaultActions", BindingFlags.Public | BindingFlags.Instance);
            if (assign != null)
            {
                assign.Invoke(module, null);
            }
            else
            {
                Debug.LogWarning("[SunkenCurse] InputSystemUIInputModule.AssignDefaultActions not found; menu buttons may need keyboard fallback.");
            }
        }

        private static Font UiFont
        {
            get
            {
                if (uiFont == null)
                {
                    uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }

                if (uiFont == null)
                {
                    uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }

                if (uiFont == null)
                {
                    uiFont = Font.CreateDynamicFontFromOSFont("Segoe UI", 16);
                }

                return uiFont;
            }
        }

        private static GameObject CreateBox(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            ApplyMaterial(go, material);
            return go;
        }

        private static void ApplyMaterial(GameObject go, Material material)
        {
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static Material CreateMaterial(string name, Color color, Color? emission = null)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            AssetDatabase.DeleteAsset(path);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                throw new InvalidOperationException("No usable lit shader found.");
            }

            Material material = new Material(shader) { name = name };

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            material.color = color;

            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void RegisterScene(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

            if (!scenes.Exists(scene => scene.path == scenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
