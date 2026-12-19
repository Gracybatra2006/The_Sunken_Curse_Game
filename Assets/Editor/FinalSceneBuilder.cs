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
using SunkenCurse.AI;
using SunkenCurse.Audio;
using SunkenCurse.Core;
using SunkenCurse.Diagnostics;
using SunkenCurse.Gameplay;
using SunkenCurse.Player;
using SunkenCurse.UI;

namespace SunkenCurse.EditorTools
{
    /// <summary>
    /// Builds the final competition scene procedurally: sunken pirate ship, key/door/treasure loop,
    /// Guardian, styled HUD and menus. No hand-authored scene YAML.
    /// </summary>
    public static class FinalSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SunkenCurse.unity";
        private const string RootFolder = "Assets/_SunkenCurse";
        private const string MaterialFolder = RootFolder + "/Materials";

        private static readonly Color DeepWater = new Color(0.015f, 0.07f, 0.10f);
        private static readonly Color Cyan = new Color(0.20f, 0.85f, 0.92f);
        private static readonly Color Gold = new Color(0.95f, 0.72f, 0.22f);
        private static readonly Color Danger = new Color(0.92f, 0.30f, 0.24f);
        private static readonly Color TextColor = new Color(0.93f, 0.97f, 0.97f);
        private static readonly Color MutedText = new Color(0.60f, 0.75f, 0.78f);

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
            public Button victoryExplore;
            public Button victoryMenu;
            public Button defeatMenu;
            public Button level2Back;
            public Button mainMenuStart;
            public Button mainMenuQuit;
            public GameObject level2Panel;
            public GameObject mainMenuPanel;
            public readonly List<Button> quitButtons = new List<Button>();
        }

        [MenuItem("SunkenCurse/Setup/Create Final Scene")]
        public static void CreateFinalScene()
        {
            try
            {
                BuildScene();
                Debug.Log("[SunkenCurse] SunkenCurse scene created and saved.");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("[SunkenCurse] Final scene creation failed: " + exception);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("SunkenCurse/Open Final Scene")]
        public static void OpenFinalScene()
        {
            if (System.IO.File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
        }

        private static void BuildScene()
        {
            EnsureFolders();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureRendering();

            Material sand = CreateMaterial("M_SandFloor", new Color(0.34f, 0.40f, 0.38f), null, "sand", 10f);
            Material hull = CreateMaterial("M_HullWood", new Color(0.27f, 0.20f, 0.14f), null, "wood", 4f);
            Material plank = CreateMaterial("M_DeckPlank", new Color(0.33f, 0.24f, 0.15f), null, "wood", 6f);
            Material trim = CreateMaterial("M_HullTrim", new Color(0.38f, 0.27f, 0.16f), null, "wood", 3f);
            Material rock = CreateMaterial("M_Rock", new Color(0.10f, 0.14f, 0.15f), null, "rock", 3f);
            Material coral = CreateMaterial("M_Coral", new Color(0.10f, 0.45f, 0.45f), Cyan * 1.6f);
            Material goldMat = CreateMaterial("M_TreasureGold", new Color(1f, 0.78f, 0.25f), Gold * 1.3f);
            Material lantern = CreateMaterial("M_Lantern", new Color(0.3f, 0.9f, 1f), Cyan * 3f);
            Material guardianBody = CreateMaterial("M_Guardian", new Color(0.10f, 0.30f, 0.32f));
            Material guardianEye = CreateMaterial("M_GuardianEye", new Color(0.4f, 1f, 0.8f), new Color(0.3f, 1f, 0.75f) * 2.2f);
            Material doorMat = CreateMaterial("M_CabinDoor", new Color(0.18f, 0.13f, 0.09f), null, "wood", 2f);
            Material rust = CreateMaterial("M_RustedIron", new Color(0.32f, 0.20f, 0.14f));
            Material sail = CreateMaterial("M_TornSail", new Color(0.26f, 0.24f, 0.20f));

            CreateLighting();
            CreateShip(sand, hull, plank, trim, rock, coral, lantern);
            CreateDetails(trim, hull, sail, rust, coral, goldMat);
            CreateParticles();
            CreateVegetation();
            CreateExitBeacon(goldMat);

            GameObject player = CreatePlayer();
            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerSwimController swim = player.GetComponent<PlayerSwimController>();
            PlayerInteractor interactor = player.GetComponent<PlayerInteractor>();

            CreateOxygenPickup(new Vector3(2.6f, 2.2f, -10.5f), coral);
            CreateOxygenPickup(new Vector3(6f, 2.2f, 1.5f), coral);

                        AttachModel("crate", new Vector3(-5.4f, 1.6f, -9f), Quaternion.Euler(0f, 12f, 0f), 1.0f);
            KeyPickup key = CreateKey(new Vector3(-5.4f, 2.45f, -9f), goldMat);
            LockedDoor door = CreateDoor(doorMat, goldMat);
            TreasureChest chest = CreateChest(goldMat, trim);
            GuardianAI guardian = CreateGuardian(guardianBody, guardianEye);

            HudRefs hudRefs = CreateHud(stats);
            CreateMinimap(hudRefs.hud, player.transform);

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
            manager.level2Panel = hudRefs.level2Panel;
            manager.mainMenuPanel = hudRefs.mainMenuPanel;
            manager.victoryExploreButton = hudRefs.victoryExplore;
            manager.victoryPlayAgainButton = hudRefs.victoryRestart;
            manager.victoryMainMenuButton = hudRefs.victoryMenu;
            manager.defeatRetryButton = hudRefs.defeatRestart;
            manager.defeatMainMenuButton = hudRefs.defeatMenu;
            manager.level2BackButton = hudRefs.level2Back;
            manager.mainMenuStartButton = hudRefs.mainMenuStart;
            manager.mainMenuQuitButton = hudRefs.mainMenuQuit;

            guardian.player = player.transform;
            guardian.playerStats = stats;

            GameObject audioGo = new GameObject("AudioController");
            AudioController audio = audioGo.AddComponent<AudioController>();
            audio.musicSource = audioGo.AddComponent<AudioSource>();
            audio.chaseSource = audioGo.AddComponent<AudioSource>();
            audio.sfxSource = audioGo.AddComponent<AudioSource>();
            audio.ambience = LoadClip("ambience");
            audio.chase = LoadClip("chase");
            audio.bubbles = LoadClip("bubbles");
            audio.pickup = LoadClip("pickup");
            audio.warning = LoadClip("warning");
            audio.detect = LoadClip("detect");
            audio.attack = LoadClip("attack");
            audio.treasure = LoadClip("treasure");
            audio.victory = LoadClip("victory");
            audio.defeat = LoadClip("defeat");
            audio.click = LoadClip("click");

            MissionTracker missionTracker = new GameObject("MissionTracker").AddComponent<MissionTracker>();
            missionTracker.player = player.transform;
            new GameObject("Phase1SelfTest").AddComponent<Phase1SelfTest>();
            new GameObject("TourSpawn").AddComponent<TourSpawn>();

            if (key == null || door == null || chest == null)
            {
                throw new InvalidOperationException("Gameplay objects were not created.");
            }

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException("Failed to save " + ScenePath);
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
            RenderSettings.fogColor = new Color(0.02f, 0.09f, 0.12f);
            RenderSettings.fogDensity = 0.022f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.15f, 0.20f, 0.25f);
            RenderSettings.skybox = null;
        }

        private static void CreateLighting()
        {
            GameObject sunGo = new GameObject("Sunbeams");
            sunGo.transform.rotation = Quaternion.Euler(60f, -30f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.62f, 0.75f, 0.82f);
            sun.intensity = 0.85f;
            sun.shadows = LightShadows.None;

            CreatePointLight("Spawn Glow", new Vector3(0f, 4f, -32f), Cyan, 2.5f, 18f);
            CreatePointLight("Hall Lantern", new Vector3(-4f, 5f, -1f), Cyan, 3f, 16f);
            CreatePointLight("Treasure Light", new Vector3(0f, 4.5f, 11.5f), Gold, 12f, 20f);
            CreatePointLight("Cabin Lantern", new Vector3(3.5f, 4.5f, 7f), new Color(1f, 0.6f, 0.2f), 6f, 12f);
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

        private static void CreateShip(Material sand, Material hull, Material plank, Material trim, Material rock, Material coral, Material lantern)
        {
            // Ocean floor
            CreateBox("OceanFloor", new Vector3(0f, -0.5f, -5f), new Vector3(120f, 1f, 120f), sand);

            // --- Hull shell (bow open at z = -14) ---
            CreateBox("Hull_Left", new Vector3(-7.5f, 3.5f, 3f), new Vector3(1f, 7f, 34f), hull);
            CreateBox("Hull_Right", new Vector3(7.5f, 3.5f, 3f), new Vector3(1f, 7f, 34f), hull);
            CreateBox("Hull_Stern", new Vector3(0f, 3.5f, 19.5f), new Vector3(16f, 7f, 1f), hull);
            CreateBox("Hull_Bow_L", new Vector3(-5f, 3.5f, -14.5f), new Vector3(5f, 7f, 1f), hull);
            CreateBox("Hull_Bow_R", new Vector3(5f, 3.5f, -14.5f), new Vector3(5f, 7f, 1f), hull);

            // Deck floor inside hull
            CreateBox("DeckFloor", new Vector3(0f, 0.8f, 3f), new Vector3(14f, 0.6f, 34f), plank);

            // Deck planks (visual)
            for (int i = 0; i < 10; i++)
            {
                CreateBox("Plank_" + i, new Vector3(0f, 1.12f, -12f + i * 3.2f), new Vector3(13f, 0.08f, 2.6f), trim);
            }

            // --- Interior walls ---
            CreateBox("Corridor_L1", new Vector3(-3f, 4f, -12.5f), new Vector3(0.6f, 6f, 3f), hull);
            CreateBox("Corridor_L2", new Vector3(-3f, 4f, -6.6f), new Vector3(0.6f, 6f, 1.2f), hull);
            CreateBox("Corridor_R", new Vector3(3f, 4f, -10f), new Vector3(0.6f, 6f, 8f), hull);

            // Crew room (left side)
            CreateBox("Crew_Back", new Vector3(-8.5f, 4f, -12.8f), new Vector3(11f, 6f, 0.6f), hull);
            CreateBox("Crew_Front", new Vector3(-8.5f, 4f, -6.2f), new Vector3(11f, 6f, 0.6f), hull);
            CreateBox("Crew_OuterWall", new Vector3(-14f, 4f, -9.5f), new Vector3(0.6f, 6f, 7f), hull);
            CreateBox("Crew_Roof", new Vector3(-8.5f, 7.1f, -9.5f), new Vector3(11.5f, 0.6f, 7f), hull);

            // Hall transition walls
            CreateBox("Hall_Wall_L", new Vector3(-5f, 4f, -6f), new Vector3(4f, 6f, 0.6f), hull);
            CreateBox("Hall_Wall_R", new Vector3(5f, 4f, -6f), new Vector3(4f, 6f, 0.6f), hull);
            CreateBox("Hall_Wall_L2", new Vector3(-6f, 4f, 4f), new Vector3(3f, 6f, 0.6f), hull);
            CreateBox("Hall_Wall_R2", new Vector3(6f, 4f, 4f), new Vector3(3f, 6f, 0.6f), hull);
            CreateBox("Hall_Roof", new Vector3(0f, 7.1f, -1f), new Vector3(14f, 0.6f, 10f), hull);

            // Treasure chamber walls (captain's cabin)
            CreateBox("Cabin_Left", new Vector3(-5f, 4f, 10f), new Vector3(0.6f, 6f, 12f), hull);
            CreateBox("Cabin_Right", new Vector3(5f, 4f, 10f), new Vector3(0.6f, 6f, 12f), hull);
            CreateBox("Cabin_Back", new Vector3(0f, 4f, 16f), new Vector3(10f, 6f, 0.6f), hull);
            CreateBox("Cabin_Roof", new Vector3(0f, 7.1f, 10f), new Vector3(10f, 0.6f, 12f), hull);

            // --- Broken mast + rigging ---
            GameObject mast = AttachModel("mast", new Vector3(-2f, 5.5f, -2f), Quaternion.Euler(12f, 0f, 18f), 5.5f);

            GameObject mast2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mast2.name = "FallenMast";
            mast2.transform.position = new Vector3(2.5f, 1.6f, 2f);
            mast2.transform.localScale = new Vector3(0.5f, 4f, 0.5f);
            mast2.transform.rotation = Quaternion.Euler(90f, 25f, 0f);
            ApplyMaterial(mast2, trim);

            // --- Props: crates, barrels, rocks, coral ---
            AttachModel("crate", new Vector3(-5.6f, 1.6f, -8.6f), Quaternion.Euler(0f, 18f, 0f), 1.3f);
            AttachModel("crate-bottles", new Vector3(-6.8f, 1.5f, -10.6f), Quaternion.Euler(0f, -30f, 0f), 1.0f);
            AttachModel("crate", new Vector3(5.5f, 1.7f, 2.2f), Quaternion.Euler(0f, 55f, 0f), 1.5f);

            CreateBarrel("Barrel_A", new Vector3(-4.5f, 2f, -11.8f), trim);
            CreateBarrel("Barrel_B", new Vector3(4.2f, 2f, -5.2f), trim);
            CreateBarrel("Barrel_C", new Vector3(-3.8f, 2f, 10.5f), trim);

            CreateRock("Rock_A", new Vector3(-16f, 1.2f, -20f), rock);
            CreateRock("Rock_B", new Vector3(12f, 1f, -18f), rock);
            CreateRock("Rock_C", new Vector3(14f, 1.6f, -8f), rock);
            CreateRock("Rock_D", new Vector3(-13f, 1.4f, 6f), rock);

            CreateCoral("Coral_A", new Vector3(-9.5f, 2.2f, -13.5f), coral);
            CreateCoral("Coral_B", new Vector3(9f, 2.4f, -3f), coral);
            CreateCoral("Coral_C", new Vector3(-2.5f, 2f, 15.2f), coral);

            AttachModel("ship-wreck", new Vector3(40f, 0.4f, -8f), Quaternion.Euler(0f, -28f, 0f), 9f);
            AttachModel("ship-pirate-medium", new Vector3(-42f, 0.4f, 4f), Quaternion.Euler(0f, 145f, 0f), 7f);
            AttachModel("flag-pirate", new Vector3(-2f, 7.6f, -2f), Quaternion.Euler(0f, 30f, 0f), 1.6f);

            CreateGlowOrb("Lantern_A", new Vector3(2.8f, 6.4f, -9f), lantern);
            CreateGlowOrb("Lantern_B", new Vector3(-2.8f, 6.4f, 3f), lantern);
            CreateGlowOrb("Lantern_C", new Vector3(0f, 6.4f, 13.5f), lantern);
        }

        private static void CreateDetails(Material trim, Material hull, Material sail, Material rust, Material coral, Material gold)
        {
            for (int i = 0; i < 8; i++)
            {
                float z = -13f + i * 4.2f;
                float wobble = Mathf.Sin(i * 0.8f) * 0.45f;

                GameObject left = CreateBox("HullPlank_L" + i, new Vector3(-7.9f, 3.2f + wobble, z), new Vector3(0.45f, 1.2f, 4.1f), trim);
                left.transform.rotation = Quaternion.Euler(0f, 0f, 14f);

                GameObject right = CreateBox("HullPlank_R" + i, new Vector3(7.9f, 3.2f - wobble, z), new Vector3(0.45f, 1.2f, 4.1f), trim);
                right.transform.rotation = Quaternion.Euler(0f, 0f, -14f);
            }

            for (int i = 0; i < 5; i++)
            {
                GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                beam.name = "Beam_" + i;
                beam.transform.position = new Vector3(i % 2 == 0 ? -3.6f : 3.6f, 4.3f, -12f + i * 6f);
                beam.transform.localScale = new Vector3(0.24f, 2.6f, 0.24f);
                beam.transform.rotation = Quaternion.Euler(i % 2 == 0 ? 9f : -9f, 0f, i % 2 == 0 ? 12f : -12f);
                ApplyMaterial(beam, hull);
            }

            CreateSail("Sail_A", new Vector3(-2.4f, 5.6f, 1.6f), new Vector3(2.8f, 2.6f, 0.08f), sail, 14f);
            CreateSail("Sail_B", new Vector3(2.8f, 5.9f, -4.2f), new Vector3(2.1f, 1.9f, 0.08f), sail, -20f);

            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "Anchor";
            shaft.transform.position = new Vector3(-9.6f, 2.6f, -16f);
            shaft.transform.localScale = new Vector3(0.22f, 1.7f, 0.22f);
            shaft.transform.rotation = Quaternion.Euler(0f, 0f, 32f);
            ApplyMaterial(shaft, rust);

            GameObject arm = CreateBox("AnchorArm", new Vector3(-10.5f, 1.2f, -16f), new Vector3(1.9f, 0.22f, 0.22f), rust);
            arm.transform.rotation = Quaternion.Euler(0f, 0f, 22f);

            for (int i = 0; i < 4; i++)
            {
                GameObject rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rope.name = "Rope_" + i;
                rope.transform.position = new Vector3(-4f + i * 2.6f, 4.5f, -8f + i * 2.2f);
                rope.transform.localScale = new Vector3(0.06f, 2.2f, 0.06f);
                rope.transform.rotation = Quaternion.Euler(18f + i * 7f, i * 32f, 16f);
                ApplyMaterial(rope, trim);
            }

            for (int i = 0; i < 8; i++)
            {
                GameObject debris = CreateBox("Debris_" + i,
                    new Vector3(-14f + (i % 4) * 9f, 0.3f, -26f + (i / 4) * 11f),
                    new Vector3(2.4f, 0.18f, 0.55f), trim);
                debris.transform.rotation = Quaternion.Euler(0f, i * 37f, i * 6f);
            }

            for (int i = 0; i < 12; i++)
            {
                GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                coin.name = "Coin_" + i;
                coin.transform.position = new Vector3(-2.4f + (i % 4) * 1.6f, 1.28f, 8.6f + (i / 4) * 1.3f);
                coin.transform.localScale = new Vector3(0.26f, 0.03f, 0.26f);
                coin.transform.rotation = Quaternion.Euler(0f, i * 29f, 0f);
                ApplyMaterial(coin, gold);
            }

            CreateBox("CabinPillar_L", new Vector3(-4.2f, 4f, 13.6f), new Vector3(0.6f, 6f, 0.6f), trim);
            CreateBox("CabinPillar_R", new Vector3(4.2f, 4f, 13.6f), new Vector3(0.6f, 6f, 0.6f), trim);

            CreateCoral("Coral_Hull", new Vector3(7.6f, 3.4f, -6f), coral);
            CreateCoral("Coral_Deck", new Vector3(-6.5f, 1.6f, -3f), coral);

            GameObject spotGo = new GameObject("TreasureSpotlight");
            spotGo.transform.position = new Vector3(0f, 6.2f, 11.5f);
            spotGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Light spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.78f, 0.3f);
            spot.intensity = 14f;
            spot.range = 12f;
            spot.spotAngle = 55f;
            spot.shadows = LightShadows.None;
        }

        private static void CreateSail(string name, Vector3 position, Vector3 scale, Material material, float tilt)
        {
            GameObject sail = CreateBox(name, position, scale, material);
            sail.transform.rotation = Quaternion.Euler(0f, 0f, tilt);
        }

        private static void CreateParticles()
        {
            CreateParticleSystem("Bubbles", new Vector3(0f, 1.6f, -10f), new Vector3(18f, 1f, 26f), 16f, 0.1f, 1.5f, new Color(0.7f, 0.95f, 1f, 0.5f), "M_BubbleParticle");
            CreateParticleSystem("Sediment", new Vector3(0f, 2.6f, 0f), new Vector3(26f, 6f, 36f), 20f, 0.05f, 0.18f, new Color(0.75f, 0.88f, 0.88f, 0.3f), "M_SedimentParticle");
        }

        private static void CreateVegetation()
        {
            string[] plants = { "grass", "grass-patch", "grass-plant", "patch-sand-foliage" };
            int plantCount = 0;

            for (int i = 0; i < 30; i++)
            {
                float angle = i * 0.62f;
                float radius = 22f + (i % 6) * 3.4f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * radius, 0.25f, -5f + Mathf.Sin(angle) * radius);
                GameObject plant = AttachModel(plants[i % plants.Length], position, Quaternion.Euler(0f, i * 47f, 0f), 0.9f + (i % 4) * 0.25f);
                if (plant != null)
                {
                    PlantSway sway = plant.AddComponent<PlantSway>();
                    sway.phase = i * 0.7f;
                    sway.amplitude = 2.5f + (i % 4);
                    plantCount++;
                }
            }

            // Vegetation hugging the wreck exterior
            for (int i = 0; i < 10; i++)
            {
                float z = -13f + i * 3.1f;
                AttachModel(plants[i % plants.Length], new Vector3(-9.2f - (i % 2) * 0.6f, 0.35f, z), Quaternion.Euler(0f, i * 63f, 0f), 0.8f);
                GameObject plant2 = AttachModel(plants[(i + 2) % plants.Length], new Vector3(9.2f + (i % 2) * 0.6f, 0.35f, z), Quaternion.Euler(0f, i * 31f, 0f), 0.85f);
                if (plant2 != null)
                {
                    plantCount++;
                }
            }

            Debug.Log("[SunkenCurse] Vegetation instances created: " + plantCount);
        }
        private static void CreateParticleSystem(string name, Vector3 position, Vector3 area, float rate, float size, float rise, Color color, string materialName)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                return;
            }

            string path = MaterialFolder + "/" + materialName + ".mat";
            AssetDatabase.DeleteAsset(path);
            Material particleMaterial = new Material(shader) { name = materialName };

            if (particleMaterial.HasProperty("_BaseColor"))
            {
                particleMaterial.SetColor("_BaseColor", color);
            }

            particleMaterial.color = color;
            Texture2D bubbleTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_SunkenCurse/Textures/bubble.png");
            if (bubbleTexture != null)
            {
                particleMaterial.mainTexture = bubbleTexture;
            }
            AssetDatabase.CreateAsset(particleMaterial, path);

            GameObject go = new GameObject(name);
            go.transform.position = position;

            ParticleSystem system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = 7f;
            main.startSpeed = 0.05f;
            main.startSize = size;
            main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;

            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = new ParticleSystem.MinMaxCurve(rise);

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = particleMaterial;
        }

        private static AudioClip LoadClip(string clipName)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_SunkenCurse/Audio/" + clipName + ".wav");
        }

        private static GameObject AttachModel(string modelName, Vector3 position, Quaternion rotation, float targetHeight)
        {
            string path = "Assets/_SunkenCurse/Models/Kenney/" + modelName + ".fbx";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (prefab == null)
            {
                Debug.LogWarning("[SunkenCurse] Model not found: " + path);
                return null;
            }

            GameObject root = new GameObject(modelName);
            root.transform.position = position;
            root.transform.rotation = rotation;

            MeshFilter[] meshes = prefab.GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter source in meshes)
            {
                if (source.sharedMesh == null)
                {
                    continue;
                }

                MeshRenderer sourceRenderer = source.GetComponent<MeshRenderer>();
                GameObject part = new GameObject(source.name);
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = root.transform.InverseTransformPoint(source.transform.position);
                part.transform.localRotation = Quaternion.Inverse(root.transform.rotation) * source.transform.rotation;
                part.transform.localScale = source.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                MeshRenderer renderer = part.AddComponent<MeshRenderer>();
                if (sourceRenderer != null)
                {
                    renderer.sharedMaterials = sourceRenderer.sharedMaterials;
                }
            }

            Bounds bounds = CalculateBounds(root);
            if (bounds.size.y > 0.001f)
            {
                root.transform.localScale = root.transform.localScale * (targetHeight / bounds.size.y);
            }

            return root;
        }
        private static Bounds CalculateBounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(go.transform.position, Vector3.one);
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        private static void CreateBarrel(string name, Vector3 position, Material material)
        {
            AttachModel("barrel", position, Quaternion.Euler(0f, 25f, 0f), 1.2f);
        }

        private static void CreateRock(string name, Vector3 position, Material material)
        {
            string[] rocks = { "rocks-a", "rocks-b", "rocks-c" };
            string model = rocks[Mathf.Abs(name.GetHashCode()) % rocks.Length];
            AttachModel(model, position, Quaternion.Euler(0f, name.GetHashCode() % 360, 0f), 1.1f);
        }

        private static void CreateCoral(string name, Vector3 position, Material material)
        {
            for (int i = 0; i < 3; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = name + "_" + i;
                go.transform.position = position + new Vector3(i * 0.35f - 0.35f, i * 0.25f, i * 0.2f);
                go.transform.localScale = new Vector3(0.16f, 0.7f + i * 0.25f, 0.16f);
                go.transform.rotation = Quaternion.Euler(i * 12f, i * 40f, i * 8f);
                ApplyMaterial(go, material);
            }
        }

        private static void CreateGlowOrb(string name, Vector3 position, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.35f;
            ApplyMaterial(go, material);
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
            }
        }

        private static void CreateExitBeacon(Material goldMaterial)
        {
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "EscapeBeacon";
            pillar.transform.position = new Vector3(4.5f, 3.5f, -27f);
            pillar.transform.localScale = new Vector3(0.4f, 3f, 0.4f);
            ApplyMaterial(pillar, goldMaterial);

            Collider collider = pillar.GetComponent<Collider>();
            if (collider != null)
            {
                collider.isTrigger = true;
            }

            pillar.AddComponent<EscapePoint>();
            CreatePointLight("Beacon Light", new Vector3(4.5f, 5f, -27f), Gold, 3f, 14f);
        }

        private static GameObject CreatePlayer()
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 3f, -34f);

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
            camera.farClipPlane = 300f;
            camera.fieldOfView = 70f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = DeepWater;

            cameraGo.AddComponent<AudioListener>();

            PlayerSwimController swim = player.AddComponent<PlayerSwimController>();
            swim.cameraTransform = cameraGo.transform;
            swim.swimSpeed = 3.6f;
            swim.sprintMultiplier = 1.8f;
            swim.mouseSensitivity = 0.12f;

            PlayerStats stats = player.AddComponent<PlayerStats>();
            stats.maxOxygen = 100f;
            stats.maxHealth = 100f;
            stats.oxygenDrainPerSecond = 0.75f;
            stats.suffocationDamagePerSecond = 15f;

            PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
            interactor.playerCamera = camera;
            interactor.interactionRange = 4f;

            return player;
        }

        private static OxygenPickup CreateOxygenPickup(Vector3 position, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "OxygenPickup";
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.7f;
            ApplyMaterial(go, material);

            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                collider.isTrigger = true;
            }

            OxygenPickup pickup = go.AddComponent<OxygenPickup>();
            pickup.oxygenAmount = 40f;

            CreatePointLight("Oxygen Glow", position, Cyan, 2.5f, 5f);
            return pickup;
        }

        private static KeyPickup CreateKey(Vector3 position, Material material)
        {
            GameObject root = new GameObject("AncientKey");
            root.transform.position = position;

            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "KeyShaft";
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.localPosition = new Vector3(0f, -0.12f, 0f);
            shaft.transform.localScale = new Vector3(0.09f, 0.38f, 0.09f);
            ApplyMaterial(shaft, material);
            DestroyCollider(shaft);

            GameObject bow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bow.name = "KeyBow";
            bow.transform.SetParent(root.transform, false);
            bow.transform.localPosition = new Vector3(0f, 0.34f, 0f);
            bow.transform.localScale = new Vector3(0.34f, 0.05f, 0.34f);
            bow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ApplyMaterial(bow, material);
            DestroyCollider(bow);

            for (int i = 0; i < 2; i++)
            {
                GameObject tooth = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tooth.name = "KeyTooth_" + i;
                tooth.transform.SetParent(root.transform, false);
                tooth.transform.localPosition = new Vector3(0.14f, -0.42f + i * 0.16f, 0f);
                tooth.transform.localScale = new Vector3(0.22f, 0.07f, 0.07f);
                ApplyMaterial(tooth, material);
                DestroyCollider(tooth);
            }

            BoxCollider keyCollider = root.AddComponent<BoxCollider>();
            keyCollider.size = new Vector3(1.4f, 2.0f, 1.0f);
            keyCollider.isTrigger = true;

            root.AddComponent<KeyPickup>();
            root.AddComponent<KeyVisual>();
            CreatePointLight("Key Glow", position + new Vector3(0f, 0.3f, 0f), Gold, 5f, 7f);

            GameObject keyLightGo = new GameObject("KeySpotlight");
            keyLightGo.transform.position = position + new Vector3(0f, 2.4f, 0f);
            keyLightGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Light keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Spot;
            keyLight.color = new Color(1f, 0.82f, 0.35f);
            keyLight.intensity = 9f;
            keyLight.range = 7f;
            keyLight.spotAngle = 60f;
            keyLight.shadows = LightShadows.None;

            return root.GetComponent<KeyPickup>();
        }

        private static LockedDoor CreateDoor(Material doorMaterial, Material trimMaterial)
        {
            // Door frame at z = 4, opening between x = -1.5 and 1.5
            CreateBox("DoorFrame_L", new Vector3(-1.9f, 4f, 4f), new Vector3(0.8f, 6f, 0.8f), trimMaterial);
            CreateBox("DoorFrame_R", new Vector3(1.9f, 4f, 4f), new Vector3(0.8f, 6f, 0.8f), trimMaterial);
            CreateBox("DoorFrame_Top", new Vector3(0f, 6.9f, 4f), new Vector3(4.6f, 0.8f, 0.8f), trimMaterial);

                        GameObject doorVisual = CreateBox("CabinDoor", new Vector3(0f, 3.6f, 4f), new Vector3(3f, 5.4f, 0.4f), doorMaterial);
            GameObject lockPlate = CreateBox("CabinLock", new Vector3(0f, 3.2f, 3.7f), new Vector3(0.35f, 0.55f, 0.12f), trimMaterial);
            CreatePointLight("Cabin Lantern", new Vector3(0f, 5.6f, 2.6f), new Color(1f, 0.62f, 0.25f), 6f, 10f);

            BoxCollider blocker = doorVisual.GetComponent<BoxCollider>();
            LockedDoor door = doorVisual.AddComponent<LockedDoor>();
            door.doorVisual = doorVisual;
            door.blocker = blocker;
            return door;
        }

        private static TreasureChest CreateChest(Material goldMaterial, Material woodMaterial)
        {
            GameObject root = new GameObject("TreasureChest");
            root.transform.position = new Vector3(0f, 1.8f, 11.5f);

            GameObject body = new GameObject("ChestTrigger");
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.4f, 0f);

            BoxCollider collider = body.AddComponent<BoxCollider>();
            collider.size = new Vector3(3.4f, 3.4f, 2.8f);
            collider.isTrigger = true;

                        CreateBox("ChestPedestal", new Vector3(0f, 1.35f, 11.5f), new Vector3(3.2f, 0.5f, 2.4f), goldMaterial);
            GameObject chestModel = AttachModel("chest", new Vector3(0f, 2.05f, 11.5f), Quaternion.Euler(0f, 180f, 0f), 2.2f);
            if (chestModel != null)
            {
                chestModel.transform.SetParent(root.transform, true);
                Bounds chestBounds = CalculateBounds(chestModel);
                float chestLength = Mathf.Max(chestBounds.size.x, chestBounds.size.z);
                if (chestLength > 0.01f)
                {
                    chestModel.transform.localScale *= 2.2f / chestLength;
                }

                Bounds centred = CalculateBounds(chestModel);
                chestModel.transform.position += (root.transform.position + Vector3.up * 0.2f) - centred.center;
            }
            CreatePointLight("Chest Glow", new Vector3(0f, 2.6f, 11.5f), new Color(1f, 0.78f, 0.3f), 10f, 12f);

            TreasureChest chest = root.AddComponent<TreasureChest>();
            chest.lid = null;
            return chest;
        }

        private static GuardianAI CreateGuardian(Material bodyMaterial, Material eyeMaterial)
        {
            GameObject root = new GameObject("Guardian");
            root.transform.position = new Vector3(0f, 3f, -7.5f);

            CharacterController controller = root.AddComponent<CharacterController>();
            controller.height = 2.4f;
            controller.radius = 0.7f;
            controller.center = new Vector3(0f, 0f, 0f);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(1.1f, 1.5f, 1.4f);
            ApplyMaterial(body, bodyMaterial);
            DestroyCollider(body);

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.1f, 0.9f);
            head.transform.localScale = new Vector3(0.9f, 0.8f, 1.1f);
            ApplyMaterial(head, bodyMaterial);
            DestroyCollider(head);

            GameObject eyes = new GameObject("Eyes");
            eyes.transform.SetParent(head.transform, false);
            eyes.transform.localPosition = new Vector3(0f, 0.12f, 0.45f);

            for (int i = 0; i < 2; i++)
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = "Eye_" + i;
                eye.transform.SetParent(eyes.transform, false);
                eye.transform.localPosition = new Vector3(i == 0 ? -0.22f : 0.22f, 0f, 0f);
                eye.transform.localScale = Vector3.one * 0.18f;
                ApplyMaterial(eye, eyeMaterial);
                DestroyCollider(eye);

                Light eyeLight = eye.AddComponent<Light>();
                eyeLight.type = LightType.Point;
                eyeLight.color = new Color(0.3f, 1f, 0.8f);
                eyeLight.intensity = 2.5f;
                eyeLight.range = 4f;
                eyeLight.shadows = LightShadows.None;
            }

            // Fins
            for (int i = 0; i < 2; i++)
            {
                GameObject fin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fin.name = "Fin_" + i;
                fin.transform.SetParent(root.transform, false);
                fin.transform.localPosition = new Vector3(i == 0 ? -0.75f : 0.75f, -0.2f, -0.4f);
                fin.transform.localScale = new Vector3(0.9f, 0.12f, 0.9f);
                fin.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 25f : -25f);
                ApplyMaterial(fin, bodyMaterial);
                DestroyCollider(fin);
            }

            GameObject[] waypointObjects = new GameObject[4];
            Vector3[] waypointPositions =
            {
                new Vector3(0f, 3f, -5f),
                new Vector3(4.5f, 3f, 1f),
                new Vector3(0f, 3f, 10f),
                new Vector3(-4.5f, 3f, 0f)
            };

            Transform[] waypoints = new Transform[waypointObjects.Length];
            for (int i = 0; i < waypointObjects.Length; i++)
            {
                GameObject waypoint = new GameObject("GuardianWaypoint_" + i);
                waypoint.transform.position = waypointPositions[i];
                waypoints[i] = waypoint.transform;
            }

            GuardianAI guardian = root.AddComponent<GuardianAI>();
            guardian.waypoints = waypoints;
            guardian.eyeGlow = eyes.transform;
            guardian.patrolSpeed = 1.8f;
            guardian.chaseSpeed = 3.2f;
            guardian.detectionRange = 13f;
            guardian.attackRange = 2.6f;
            guardian.damage = 22f;
            guardian.attackCooldown = 2f;

            // Ancient armor plating and bioluminescent markings
            GameObject armorPlate = CreateBox("GuardianArmor", Vector3.zero, new Vector3(1.25f, 0.35f, 1.5f), bodyMaterial);
            armorPlate.transform.SetParent(root.transform, false);
            armorPlate.transform.localPosition = new Vector3(0f, 0.55f, 0.1f);
            DestroyCollider(armorPlate);

            for (int i = 0; i < 3; i++)
            {
                GameObject marking = CreateBox("Marking_" + i, Vector3.zero, new Vector3(0.09f, 0.5f, 0.09f), eyeMaterial);
                marking.transform.SetParent(root.transform, false);
                marking.transform.localPosition = new Vector3(-0.3f + i * 0.3f, -0.1f, -0.65f);
                DestroyCollider(marking);
            }

            GuardianVisuals visuals = root.AddComponent<GuardianVisuals>();
            visuals.body = body.transform;
            visuals.eyeLight = eyes.GetComponentInChildren<Light>();
            visuals.fins = new[]
            {
                root.transform.Find("Fin_0"),
                root.transform.Find("Fin_1")
            };

            return guardian;
        }

        private static void DestroyCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }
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
            refs.hud = hud;

            RectTransform gameplayRoot = CreateRect(canvasGo.transform, "GameplayHUD", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            hud.gameplayRoot = gameplayRoot.gameObject;

            // Objective (top centre)
            hud.objectiveText = CreateText(gameplayRoot, "ObjectiveText", GameManager.ObjectiveFindKey, 22, TextColor, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(1100f, 40f));

            // Key / treasure status (top right)
            hud.keyStatusText = CreateText(gameplayRoot, "KeyStatus", "KEY: MISSING", 15, MutedText, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -252f), new Vector2(360f, 26f));

            hud.treasureStatusText = CreateText(gameplayRoot, "TreasureStatus", "TREASURE: UNFOUND", 15, MutedText, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -278f), new Vector2(360f, 26f));

            // Oxygen / health (bottom left)
            hud.oxygenLabel = CreateText(gameplayRoot, "OxygenLabel", "OXYGEN 100%", 16, Cyan, TextAnchor.LowerLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 96f), new Vector2(340f, 28f));

            hud.oxygenFill = CreateBar(gameplayRoot, "OxygenBar", new Vector2(40f, 66f), new Vector2(260f, 8f), Cyan, new Vector2(0f, 0f));

            hud.healthLabel = CreateText(gameplayRoot, "HealthLabel", "HEALTH 100%", 14, MutedText, TextAnchor.LowerLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(340f, 24f));

            hud.healthFill = CreateBar(gameplayRoot, "HealthBar", new Vector2(40f, 16f), new Vector2(260f, 6f), Gold, new Vector2(0f, 0f));

            // Warning (centre, above crosshair)
            hud.warningText = CreateText(gameplayRoot, "WarningText", string.Empty, 20, Gold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(900f, 40f));

            // Prompt (centre, below crosshair)
            hud.promptText = CreateText(gameplayRoot, "PromptText", string.Empty, 20, Cyan, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1000f, 40f));

            // Notification (centre upper)
            GameObject notification = CreateRect(gameplayRoot, "NotificationRoot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 210f), new Vector2(820f, 74f)).gameObject;
            Image notificationBg = notification.AddComponent<Image>();
            notificationBg.color = new Color(0.02f, 0.08f, 0.10f, 0.86f);
            hud.notificationRoot = notification;
            hud.notificationText = CreateText(notification.transform, "NotificationText", string.Empty, 30, Gold, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            notification.SetActive(false);

            // Crosshair
            CreateImage(gameplayRoot, "CrosshairDot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(6f, 6f), Vector2.zero, Cyan);
            CreateImage(gameplayRoot, "CrosshairH", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(28f, 2f), Vector2.zero, new Color(Cyan.r, Cyan.g, Cyan.b, 0.5f));
            CreateImage(gameplayRoot, "CrosshairV", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(2f, 28f), Vector2.zero, new Color(Cyan.r, Cyan.g, Cyan.b, 0.5f));

            // Damage overlay
            GameObject damage = CreateRect(canvasGo.transform, "DamageOverlay", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject;
            Image damageImage = damage.AddComponent<Image>();
            damageImage.color = new Color(0.75f, 0.08f, 0.08f, 0f);
            damageImage.raycastTarget = false;
            hud.damageOverlay = damageImage;

            // Panels
            refs.pausePanel = CreateMenuPanel(canvasGo.transform, "PausePanel", "PAUSED", "Esc resumes the dive.", Cyan, out RectTransform pauseContent);
            refs.pauseResume = CreateButton(pauseContent, "ResumeButton", "RESUME", new Vector2(0f, 20f), new Vector2(340f, 64f), Cyan, out _);
            refs.pauseRestart = CreateButton(pauseContent, "RestartButton", "RESTART", new Vector2(0f, -58f), new Vector2(340f, 64f), new Color(0.10f, 0.28f, 0.32f), out _);
            refs.quitButtons.Add(CreateButton(pauseContent, "QuitButton", "QUIT", new Vector2(0f, -136f), new Vector2(340f, 64f), new Color(0.08f, 0.18f, 0.20f), out _));

            refs.victoryPanel = CreateMenuPanel(canvasGo.transform, "VictoryPanel", "CONGRATULATIONS!", "LEVEL 1 COMPLETED", Gold, out RectTransform victoryContent);
            CreateText(victoryContent, "VictoryBody", "You have recovered the legendary treasure\nand escaped the Sunken Curse!", 26, TextColor, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 88f), new Vector2(1100f, 84f));
            refs.victoryExplore = CreateButton(victoryContent, "ExploreButton", "EXPLORE LEVEL 2", new Vector2(0f, -6f), new Vector2(390f, 64f), Gold, out _);
            refs.victoryRestart = CreateButton(victoryContent, "PlayAgainButton", "PLAY AGAIN", new Vector2(0f, -84f), new Vector2(390f, 64f), new Color(0.16f, 0.42f, 0.46f), out _);
            refs.victoryMenu = CreateButton(victoryContent, "MainMenuButton", "MAIN MENU", new Vector2(0f, -162f), new Vector2(390f, 64f), new Color(0.10f, 0.22f, 0.24f), out _);

            refs.defeatPanel = CreateMenuPanel(canvasGo.transform, "DefeatPanel", "MISSION FAILED", "LEVEL 1", Danger, out RectTransform defeatContent);
            refs.defeatReasonText = CreateText(defeatContent, "ReasonText", "You ran out of oxygen.", 24, MutedText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 62f), new Vector2(900f, 34f));
            refs.defeatRestart = CreateButton(defeatContent, "RetryButton", "RETRY LEVEL 1", new Vector2(0f, -36f), new Vector2(390f, 64f), Danger, out _);
            refs.defeatMenu = CreateButton(defeatContent, "MainMenuButton", "MAIN MENU", new Vector2(0f, -114f), new Vector2(390f, 64f), new Color(0.10f, 0.22f, 0.24f), out _);

            refs.level2Panel = CreateMenuPanel(canvasGo.transform, "Level2Panel", "LEVEL 2 - THE LOST KINGDOM", "COMING SOON", Gold, out RectTransform level2Content);
            CreateText(level2Content, "PreviewBody",
                "- Explore a mysterious underwater kingdom.\n- Discover an ancient magical trident.\n- Survive dangerous sea creatures.\n- Face a powerful new Guardian.\n- Unlock the secrets of the cursed ocean.",
                24, TextColor, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1150f, 230f));
            refs.level2Back = CreateButton(level2Content, "BackButton", "BACK TO MENU", new Vector2(0f, -210f), new Vector2(390f, 64f), new Color(0.16f, 0.42f, 0.46f), out _);

            refs.mainMenuPanel = CreateMenuPanel(canvasGo.transform, "MainMenuPanel", "THE SUNKEN CURSE", "An underwater pirate survival adventure", Gold, out RectTransform menuContent);
            refs.mainMenuStart = CreateButton(menuContent, "StartButton", "BEGIN DIVE", new Vector2(0f, 0f), new Vector2(390f, 64f), Gold, out _);
            refs.mainMenuQuit = CreateButton(menuContent, "QuitButton", "QUIT", new Vector2(0f, -78f), new Vector2(390f, 64f), new Color(0.10f, 0.22f, 0.24f), out _);

            refs.pausePanel.SetActive(false);
            refs.victoryPanel.SetActive(false);
            refs.defeatPanel.SetActive(false);
            refs.level2Panel.SetActive(false);
            refs.mainMenuPanel.SetActive(false);

            CreateEventSystem();
            return refs;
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
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f);
            button.colors = colors;

            labelText = CreateText(rect, "Label", label, 24, new Color(0.02f, 0.08f, 0.09f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return button;
        }

        private static Image CreateBar(Transform parent, string name, Vector2 position, Vector2 size, Color fillColor, Vector2 anchor)
        {
            RectTransform background = CreateRect(parent, name, anchor, anchor, anchor, position, size);
            Image backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.color = new Color(0.02f, 0.06f, 0.07f, 0.72f);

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

        private static GameObject CreateMenuPanel(Transform parent, string name, string title, string subtitle, Color accent, out RectTransform content, string extraLine = null)
        {
            RectTransform root = CreateRect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Image background = root.gameObject.AddComponent<Image>();
            background.color = new Color(0.01f, 0.05f, 0.07f, 0.93f);

            content = CreateRect(root, "Content", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 820f));

            CreateText(content, "Title", title, 66, accent, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1200f, 90f));

            CreateText(content, "Subtitle", subtitle, 34, TextColor, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1200f, 48f));

            if (!string.IsNullOrEmpty(extraLine))
            {
                CreateText(content, "ExtraLine", extraLine, 26, MutedText, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 105f), new Vector2(1200f, 36f));
            }

            return root.gameObject;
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

        private static RectTransform CreateMarker(RectTransform parent, string name, Color color, Vector2 size)
        {
            RectTransform rect = CreateRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static void CreateMinimap(HUDController hud, Transform player)
        {
            string rtPath = "Assets/_SunkenCurse/MinimapRT.renderTexture";
            AssetDatabase.DeleteAsset(rtPath);
            RenderTexture renderTexture = new RenderTexture(256, 256, 16) { name = "MinimapRT" };
            renderTexture.Create();
            AssetDatabase.CreateAsset(renderTexture, rtPath);

            GameObject cameraGo = new GameObject("MinimapCamera");
            cameraGo.transform.position = new Vector3(0f, 16f, -5f);
            cameraGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 48f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.07f, 0.09f);
            camera.cullingMask = ~0;
            camera.depth = -20;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 90f;
            camera.targetTexture = renderTexture;
            camera.allowHDR = false;
            camera.allowMSAA = false;

            RectTransform root = CreateRect(hud.transform, "Minimap", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-26f, -26f), new Vector2(214f, 214f));
            Image background = root.gameObject.AddComponent<Image>();
            background.color = new Color(0.01f, 0.05f, 0.06f, 0.82f);

            RectTransform imageRect = CreateRect(root, "MapImage", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            imageRect.offsetMin = new Vector2(4f, 4f);
            imageRect.offsetMax = new Vector2(-4f, -4f);

            RawImage rawImage = imageRect.gameObject.AddComponent<RawImage>();
            rawImage.texture = renderTexture;
            rawImage.raycastTarget = false;

            RectTransform markerRect = CreateRect(root, "PlayerMarker", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9f, 9f));
            Image marker = markerRect.gameObject.AddComponent<Image>();
            marker.color = Cyan;
            marker.raycastTarget = false;

            MinimapController controller = hud.gameObject.AddComponent<MinimapController>();
            controller.player = player;
            controller.marker = markerRect;
            controller.worldCenter = new Vector2(0f, -5f);
            controller.worldSize = 92f;
            controller.mapPixelSize = 206f;

            controller.keyMarker = CreateMarker(root, "KeyMarker", Gold, new Vector2(10f, 10f));
            controller.treasureMarker = CreateMarker(root, "TreasureMarker", Gold, new Vector2(11f, 11f));
            controller.exitMarker = CreateMarker(root, "ExitMarker", Cyan, new Vector2(9f, 9f));

            KeyPickup sceneKey = UnityEngine.Object.FindFirstObjectByType<KeyPickup>();
            TreasureChest sceneChest = UnityEngine.Object.FindFirstObjectByType<TreasureChest>();
            EscapePoint sceneExit = UnityEngine.Object.FindFirstObjectByType<EscapePoint>();
            controller.keyTarget = sceneKey != null ? sceneKey.transform : null;
            controller.treasureTarget = sceneChest != null ? sceneChest.transform : null;
            controller.exitTarget = sceneExit != null ? sceneExit.transform : null;
        }
        private static void CreateEventSystem()
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            InputSystemUIInputModule module = go.GetComponent<InputSystemUIInputModule>();
            MethodInfo assign = module.GetType().GetMethod("AssignDefaultActions", BindingFlags.Public | BindingFlags.Instance);

            if (assign != null)
            {
                assign.Invoke(module, null);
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

        private static Material CreateMaterial(string name, Color color, Color? emission = null, string texturePrefix = null, float tiling = 2f)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            AssetDatabase.DeleteAsset(path);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material material = new Material(shader) { name = name };

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            material.color = color;

            if (!string.IsNullOrEmpty(texturePrefix))
            {
                Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_SunkenCurse/Textures/" + texturePrefix + "_diff.jpg");
                Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_SunkenCurse/Textures/" + texturePrefix + "_nor.jpg");
                Texture2D rough = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_SunkenCurse/Textures/" + texturePrefix + "_rough.jpg");

                if (albedo != null)
                {
                    material.SetTexture("_BaseMap", albedo);
                    material.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
                    material.SetColor("_BaseColor", Color.white);
                }

                if (normal != null)
                {
                    material.SetTexture("_BumpMap", normal);
                    material.SetFloat("_BumpScale", 0.85f);
                    material.EnableKeyword("_NORMALMAP");
                }

                if (rough != null)
                {
                    material.SetTexture("_MetallicGlossMap", rough);
                }

                material.SetFloat("_Metallic", 0.05f);
                material.SetFloat("_Smoothness", 0.22f);
                material.SetFloat("_GlossMapScale", 0.5f);
            }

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
            scenes.RemoveAll(scene => scene.path == scenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
