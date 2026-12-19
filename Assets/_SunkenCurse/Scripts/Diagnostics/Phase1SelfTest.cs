using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using SunkenCurse.AI;
using SunkenCurse.Core;
using SunkenCurse.Gameplay;
using SunkenCurse.Player;

namespace SunkenCurse.Diagnostics
{
    /// <summary>
    /// Headless verification harness. Only runs when the player is launched with "-autotest".
    /// Exercises state transitions, oxygen drain, pickup, pause freeze, defeat, victory and restart,
    /// then writes a report and quits with a non-zero code if any check fails.
    /// This is a test aid, not gameplay.
    /// </summary>
    public class Phase1SelfTest : MonoBehaviour
    {
        private readonly List<string> lines = new List<string>();

        private static bool s_instanceStarted;

        private void Awake()
        {
            if (!HasArgument("-autotest") || s_instanceStarted)
            {
                Destroy(gameObject);
                return;
            }

            s_instanceStarted = true;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            StartCoroutine(RunAll());
        }

        private static bool HasArgument(string argument)
        {
            foreach (string candidate in Environment.GetCommandLineArgs())
            {
                if (string.Equals(candidate, argument, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private void Check(string name, bool condition, string detail = "")
        {
            string line = (condition ? "PASS" : "FAIL") + " | " + name + (string.IsNullOrEmpty(detail) ? string.Empty : " | " + detail);
            lines.Add(line);

            if (condition)
            {
                Debug.Log("[SelfTest] " + line);
            }
            else
            {
                Debug.LogError("[SelfTest] " + line);
            }
        }

        private IEnumerator RunAll()
        {
            // One frame so Awake/Start have run everywhere, but before oxygen has drained.
            yield return null;

            GameManager gm = GameManager.Instance;
            Check("GameManager exists", gm != null);
            if (gm == null)
            {
                Finish();
                yield break;
            }

            Check("Starts in Playing state", gm.State == GameState.Playing, gm.State.ToString());
            Check("HUD is wired", gm.hud != null);

            EventSystem eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            Check("EventSystem present", eventSystem != null);
            InputSystemUIInputModule uiModule = eventSystem != null ? eventSystem.GetComponent<InputSystemUIInputModule>() : null;
            Check("UI input module has actions", uiModule != null && uiModule.actionsAsset != null);

            Camera playerCamera = gm.playerInteractor != null ? gm.playerInteractor.playerCamera : null;
            Check("Player camera present", playerCamera != null && playerCamera.CompareTag("MainCamera"));

            PlayerStats stats = gm.playerStats;
            Check("PlayerStats is wired", stats != null);
            if (stats == null)
            {
                Finish();
                yield break;
            }

            // Oxygen begins draining on the first Update, so allow a frame of drain here.
            Check("Oxygen initialised at maximum", stats.Oxygen >= stats.maxOxygen - 1f, stats.Oxygen.ToString("F1"));
            Check("Health starts at max", Mathf.Approximately(stats.Health, stats.maxHealth), stats.Health.ToString("F1"));

            // --- Oxygen drain ---
            float before = stats.Oxygen;
            yield return new WaitForSecondsRealtime(1.5f);
            Check("Oxygen drains while playing", stats.Oxygen < before, $"{before:F1} -> {stats.Oxygen:F1}");

            // --- Pause freezes oxygen ---
            gm.Pause();
            Check("Pause switches state", gm.State == GameState.Paused, gm.State.ToString());
            float pausedOxygen = stats.Oxygen;
            yield return new WaitForSecondsRealtime(1f);
            Check("Oxygen frozen while paused", Mathf.Abs(stats.Oxygen - pausedOxygen) < 0.01f, $"{pausedOxygen:F1} -> {stats.Oxygen:F1}");
            gm.Resume();
            Check("Resume returns to Playing", gm.State == GameState.Playing, gm.State.ToString());

            // --- Escape key path through the real Input System ---
            yield return PressKey(Key.Escape);
            Check("Escape pauses via Input System", gm.State == GameState.Paused, gm.State.ToString());

            if (HasArgument("-holdpause"))
            {
                // Keeps the pause menu on screen so an external capture can verify it renders.
                yield return new WaitForSecondsRealtime(10f);
            }

            yield return PressKey(Key.Escape);
            Check("Escape resumes via Input System", gm.State == GameState.Playing, gm.State.ToString());

            // --- Pickup restores oxygen and is consumed ---
            OxygenPickup pickup = UnityEngine.Object.FindFirstObjectByType<OxygenPickup>();
            Check("Oxygen pickup present", pickup != null);
            if (pickup != null && gm.playerInteractor != null)
            {
                stats.SetOxygen(20f);
                pickup.Interact(gm.playerInteractor);
                Check("Pickup restores oxygen", stats.Oxygen > 20f, stats.Oxygen.ToString("F1"));
                Check("Pickup deactivates after use", !pickup.gameObject.activeSelf);
            }

            // --- Clamp ---
            stats.SetOxygen(95f);
            stats.AddOxygen(40f);
            Check("Oxygen clamps at maximum", Mathf.Approximately(stats.Oxygen, stats.maxOxygen), stats.Oxygen.ToString("F1"));

            // --- Suffocation ---
            stats.SetOxygen(0f);
            yield return new WaitForSecondsRealtime(1.2f);
            Check("Zero oxygen drains health", stats.Health < stats.maxHealth, stats.Health.ToString("F1"));

            // --- Defeat ---
            stats.TakeDamage(1000f);
            yield return null;
            Check("Zero health triggers Defeat", gm.State == GameState.Defeat, gm.State.ToString());

            // --- Restart resets state ---
            gm.RestartGame();
            yield return WaitForNewPlaying(gm);
            GameManager afterRestart = GameManager.Instance;
            Check("Restart returns to Playing", afterRestart != null && afterRestart.State == GameState.Playing);
            Check("Restart restores oxygen", afterRestart != null && afterRestart.playerStats != null &&
                                             afterRestart.playerStats.Oxygen >= afterRestart.playerStats.maxOxygen - 3f,
                  afterRestart != null && afterRestart.playerStats != null ? afterRestart.playerStats.Oxygen.ToString("F1") : "n/a");
            Check("Restart restores health", afterRestart != null && afterRestart.playerStats != null &&
                                             Mathf.Approximately(afterRestart.playerStats.Health, afterRestart.playerStats.maxHealth),
                  afterRestart != null && afterRestart.playerStats != null ? afterRestart.playerStats.Health.ToString("F1") : "n/a");

            if (afterRestart == null)
            {
                Finish();
                yield break;
            }

            // --- Treasure gating chain ---
            EscapePoint escape = UnityEngine.Object.FindFirstObjectByType<EscapePoint>();
            KeyPickup key = UnityEngine.Object.FindFirstObjectByType<KeyPickup>();
            LockedDoor door = UnityEngine.Object.FindFirstObjectByType<LockedDoor>();
            TreasureChest chest = UnityEngine.Object.FindFirstObjectByType<TreasureChest>();
            GuardianAI guardian = UnityEngine.Object.FindFirstObjectByType<GuardianAI>();

            Check("Escape point present", escape != null);
            Check("Ancient key present", key != null);
            Check("Locked cabin door present", door != null);
            Check("Treasure chest present", chest != null);
            Check("Guardian present", guardian != null);

            if (escape != null && afterRestart.playerInteractor != null)
            {
                escape.Interact(afterRestart.playerInteractor);
                yield return null;
                Check("Escape blocked without treasure", afterRestart.State == GameState.Playing && !afterRestart.HasTreasure, afterRestart.State.ToString());

                if (door != null)
                {
                    door.Interact(afterRestart.playerInteractor);
                    yield return null;
                }
                Check("Door stays locked without key", door != null && !door.IsOpen);

                if (key != null)
                {
                    key.Interact(afterRestart.playerInteractor);
                    yield return null;
                }
                Check("Key grants key flag", afterRestart.HasKey);

                if (door != null)
                {
                    door.Interact(afterRestart.playerInteractor);
                    yield return null;
                }
                Check("Door unlocks with key", door != null && door.IsOpen);

                if (chest != null)
                {
                    chest.Interact(afterRestart.playerInteractor);
                    yield return null;
                }
                Check("Chest grants treasure", afterRestart.HasTreasure);

                escape.Interact(afterRestart.playerInteractor);
                yield return null;
                Check("Escape wins with treasure", afterRestart.State == GameState.Victory, afterRestart.State.ToString());
            }

            // --- Restart from victory ---
            afterRestart.RestartGame();
            yield return WaitForNewPlaying(afterRestart);
            Check("Restart from Victory returns to Playing", GameManager.Instance != null && GameManager.Instance.State == GameState.Playing);

            // --- Collision sanity: the CharacterController must not tunnel through the north wall ---
            GameManager final = GameManager.Instance;
            if (final != null && final.playerController != null)
            {
                GameObject player = final.playerController.gameObject;
                CharacterController controller = player.GetComponent<CharacterController>();
                Vector3 startPosition = player.transform.position;

                controller.enabled = false;
                player.transform.position = new Vector3(0f, 2f, 17f);
                controller.enabled = true;

                for (int i = 0; i < 120; i++)
                {
                    controller.Move(Vector3.forward * 0.1f);
                }

                float wallZ = player.transform.position.z;
                Check("Wall collision blocks the player", wallZ < 19.6f, "z=" + wallZ.ToString("F2"));

                Vector3 beforeMove = player.transform.position;
                controller.Move(Vector3.right * 1f);
                Check("CharacterController responds to movement", Vector3.Distance(player.transform.position, beforeMove) > 0.5f);

                controller.enabled = false;
                player.transform.position = startPosition;
                controller.enabled = true;
            }

            // --- Guardian engagement: a nearby player must actually take damage ---
            GameManager combat = GameManager.Instance;
            GuardianAI hunter = UnityEngine.Object.FindFirstObjectByType<GuardianAI>();

            if (combat != null && hunter != null && combat.playerStats != null && combat.playerController != null)
            {
                CharacterController playerCollider = combat.playerController.GetComponent<CharacterController>();
                float healthBefore = combat.playerStats.Health;

                playerCollider.enabled = false;
                combat.playerController.transform.position = hunter.transform.position + new Vector3(0f, 0f, 2.2f);
                playerCollider.enabled = true;

                yield return new WaitForSecondsRealtime(6f);

                Check("Guardian damages a nearby player", combat.playerStats.Health < healthBefore,
                      healthBefore.ToString("F1") + " -> " + combat.playerStats.Health.ToString("F1"));
                Check("Guardian does not one-shot the player", combat.playerStats.Health > 0f, combat.playerStats.Health.ToString("F1"));
            }

            Finish();
        }

        private IEnumerator WaitForNewPlaying(GameManager previous)
        {
            float elapsed = 0f;

            while (elapsed < 10f && (GameManager.Instance == null || GameManager.Instance == previous))
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            while (elapsed < 10f && (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing))
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// <summary>Injects a key press through the Input System (verifies bindings, not the OS layer).</summary>
        private IEnumerator PressKey(Key key)
        {
            if (Keyboard.current == null)
            {
                yield break;
            }

            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            yield return null;
            yield return null;
        }

        private void Finish()
        {
            int failures = 0;
            foreach (string line in lines)
            {
                if (line.StartsWith("FAIL", StringComparison.Ordinal))
                {
                    failures++;
                }
            }

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("THE SUNKEN CURSE - Phase 1 automated checks");
            builder.AppendLine(DateTime.Now.ToString("o"));
            builder.AppendLine("Result: " + (failures == 0 ? "ALL PASSED" : failures + " FAILED") + " (" + lines.Count + " checks)");
            builder.AppendLine();

            foreach (string line in lines)
            {
                builder.AppendLine(line);
            }

            string report = builder.ToString();
            Debug.Log(report);

            try
            {
                string path = Path.Combine(Application.persistentDataPath, "phase1-autotest.txt");
                File.WriteAllText(path, report);
                Debug.Log("[SelfTest] Report written to " + path);
            }
            catch (Exception exception)
            {
                Debug.LogError("[SelfTest] Could not write report: " + exception.Message);
            }

            Application.Quit(failures == 0 ? 0 : 1);
        }
    }
}
