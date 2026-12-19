using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SunkenCurse.Player;
using SunkenCurse.UI;

namespace SunkenCurse.Core
{
    public enum GameState
    {
        Intro,
        Playing,
        Paused,
        Victory,
        Defeat
    }

    /// <summary>
    /// Single owner of game state. Gameplay systems must gate on GameManager.IsPlaying
    /// so that pause/victory/defeat stop movement, oxygen drain and interaction.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public static bool IsPlaying => Instance != null && Instance.State == GameState.Playing;

        public GameState State { get; private set; } = GameState.Intro;

        public bool HasKey { get; private set; }
        public bool HasTreasure { get; private set; }

        public const string ObjectiveFindKey = "Enter the sunken ship.";
        public const string ObjectiveFindKeyInside = "Find the ancient key.";
        public const string ObjectiveUnlock = "Unlock the captain's cabin.";
        public const string ObjectiveTakeTreasure = "Enter the captain's cabin and take the treasure.";
        public const string ObjectiveEscape = "ESCAPE WITH THE TREASURE";
        public const string NoTreasureMessage = "Find the legendary treasure first!";

        [Header("Systems")]
        public HUDController hud;
        public PlayerSwimController playerController;
        public PlayerStats playerStats;
        public PlayerInteractor playerInteractor;

        [Header("Panels")]
        public GameObject pausePanel;
        public GameObject victoryPanel;
        public GameObject defeatPanel;
        public Text defeatReasonText;

        [Header("Buttons")]
        public Button pauseResumeButton;
        public Button pauseRestartButton;
        public Button victoryRestartButton;
        public Button defeatRestartButton;
        public Button[] quitButtons = new Button[0];

        [Header("End screens")]
        public GameObject level2Panel;
        public GameObject mainMenuPanel;
        public Button victoryExploreButton;
        public Button victoryPlayAgainButton;
        public Button victoryMainMenuButton;
        public Button defeatRetryButton;
        public Button defeatMainMenuButton;
        public Button level2BackButton;
        public Button mainMenuStartButton;
        public Button mainMenuQuitButton;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            WireButtons();
            EnterPlaying();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            switch (State)
            {
                case GameState.Playing:
                    if (keyboard.escapeKey.wasPressedThisFrame)
                    {
                        Pause();
                    }
                    break;

                case GameState.Paused:
                    if (keyboard.escapeKey.wasPressedThisFrame)
                    {
                        Resume();
                    }
                    break;

                case GameState.Victory:
                case GameState.Defeat:
                    if (keyboard.rKey.wasPressedThisFrame)
                    {
                        RestartGame();
                    }
                    break;
            }
        }

        private void WireButtons()
        {
            if (pauseResumeButton != null) pauseResumeButton.onClick.AddListener(Resume);
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(RestartGame);
            if (victoryRestartButton != null) victoryRestartButton.onClick.AddListener(RestartGame);
            if (defeatRestartButton != null) defeatRestartButton.onClick.AddListener(RestartGame);
            if (victoryPlayAgainButton != null) victoryPlayAgainButton.onClick.AddListener(RestartGame);
            if (victoryExploreButton != null) victoryExploreButton.onClick.AddListener(ShowLevel2Panel);
            if (victoryMainMenuButton != null) victoryMainMenuButton.onClick.AddListener(ShowMainMenu);
            if (defeatRetryButton != null) defeatRetryButton.onClick.AddListener(RestartGame);
            if (defeatMainMenuButton != null) defeatMainMenuButton.onClick.AddListener(ShowMainMenu);
            if (level2BackButton != null) level2BackButton.onClick.AddListener(ShowVictoryPanel);
            if (mainMenuStartButton != null) mainMenuStartButton.onClick.AddListener(RestartGame);
            if (mainMenuQuitButton != null) mainMenuQuitButton.onClick.AddListener(QuitGame);

            if (quitButtons != null)
            {
                foreach (Button button in quitButtons)
                {
                    if (button != null)
                    {
                        button.onClick.AddListener(QuitGame);
                    }
                }
            }
        }

        public void EnterPlaying()
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
            SetPanel(pausePanel, false);
            SetPanel(victoryPanel, false);
            SetPanel(defeatPanel, false);
            SetPanel(level2Panel, false);
            SetPanel(mainMenuPanel, false);
            Debug.Log("[SunkenCurse] State -> Playing");

            if (hud != null) hud.SetGameplayVisible(true);
            if (playerController != null) playerController.SetInputEnabled(true);
            if (playerInteractor != null) playerInteractor.SetInputEnabled(true);

            LockCursor(true);

            HasKey = false;
            HasTreasure = false;

            if (hud != null)
            {
                hud.SetKeyStatus(false);
                hud.SetTreasureStatus(false);
                hud.SetObjective(ObjectiveFindKey);
            }
        }

        public void GrantKey()
        {
            if (HasKey)
            {
                return;
            }

            HasKey = true;
            if (SunkenCurse.Audio.AudioController.Instance != null) SunkenCurse.Audio.AudioController.Instance.PlayPickup();

            if (hud != null)
            {
                hud.SetKeyStatus(true);
                hud.SetObjective(ObjectiveUnlock);
                hud.ShowNotification("ANCIENT KEY ACQUIRED");
            }
        }

        public void CollectTreasure()
        {
            if (HasTreasure)
            {
                return;
            }

            HasTreasure = true;
            if (SunkenCurse.Audio.AudioController.Instance != null) SunkenCurse.Audio.AudioController.Instance.PlayTreasure();

            if (hud != null)
            {
                hud.SetTreasureStatus(true);
                hud.ShowNotification("LEGENDARY TREASURE ACQUIRED");
                hud.SetObjective(ObjectiveEscape);
            }

            Debug.Log("[SunkenCurse] Treasure collected.");
        }

        public bool TryEscape()
        {
            if (State != GameState.Playing)
            {
                return false;
            }

            if (!HasTreasure)
            {
                Notify(NoTreasureMessage);
                return false;
            }

            Victory();
            return true;
        }

        public void Notify(string message)
        {
            if (hud != null)
            {
                hud.ShowNotification(message);
            }
        }

        public void SetObjective(string text)
        {
            if (hud != null)
            {
                hud.SetObjective(text);
            }
        }

        public void Pause()
        {
            if (State != GameState.Playing)
            {
                return;
            }

            State = GameState.Paused;
            Time.timeScale = 0f;
            SetPanel(pausePanel, true);
            Debug.Log("[SunkenCurse] State -> Paused");

            if (playerController != null) playerController.SetInputEnabled(false);
            if (playerInteractor != null) playerInteractor.SetInputEnabled(false);

            LockCursor(false);
        }

        public void Resume()
        {
            if (State != GameState.Paused)
            {
                return;
            }

            State = GameState.Playing;
            Time.timeScale = 1f;
            SetPanel(pausePanel, false);

            if (playerController != null) playerController.SetInputEnabled(true);
            if (playerInteractor != null) playerInteractor.SetInputEnabled(true);

            LockCursor(true);
            Debug.Log("[SunkenCurse] State -> Playing (resumed)");
        }

        public void Victory()
        {
            if (State != GameState.Playing)
            {
                return;
            }

            if (SunkenCurse.Audio.AudioController.Instance != null) SunkenCurse.Audio.AudioController.Instance.PlayVictory();
            EndRun(GameState.Victory, victoryPanel);
        }

        public void Defeat(string reason)
        {
            if (State != GameState.Playing)
            {
                return;
            }

            if (defeatReasonText != null)
            {
                defeatReasonText.text = string.IsNullOrEmpty(reason) ? "You were lost to the deep." : reason;
            }

            if (SunkenCurse.Audio.AudioController.Instance != null) SunkenCurse.Audio.AudioController.Instance.PlayDefeat();
            EndRun(GameState.Defeat, defeatPanel);
        }

        private void EndRun(GameState endState, GameObject panel)
        {
            State = endState;
            Time.timeScale = 0f;
            Debug.Log($"[SunkenCurse] State -> {endState}");

            if (playerController != null) playerController.SetInputEnabled(false);
            if (playerInteractor != null) playerInteractor.SetInputEnabled(false);
            if (hud != null) hud.SetPrompt(string.Empty);

            SetPanel(panel, true);
            LockCursor(false);
        }

        public void ShowLevel2Panel()
        {
            HideEndPanels();
            SetPanel(level2Panel, true);
            LockCursor(false);
            Debug.Log("[SunkenCurse] Level 2 preview shown");
        }

        public void ShowVictoryPanel()
        {
            HideEndPanels();
            SetPanel(victoryPanel, true);
            Debug.Log("[SunkenCurse] Victory screen shown");
            State = GameState.Victory;
            Time.timeScale = 0f;
            LockCursor(false);
        }

        public void ShowMainMenu()
        {
            HideEndPanels();
            SetPanel(mainMenuPanel, true);
            Debug.Log("[SunkenCurse] Main menu shown");
            State = GameState.Intro;
            Time.timeScale = 0f;
            LockCursor(false);
        }

        private void HideEndPanels()
        {
            SetPanel(pausePanel, false);
            SetPanel(victoryPanel, false);
            SetPanel(defeatPanel, false);
            SetPanel(level2Panel, false);
            SetPanel(mainMenuPanel, false);

            if (hud != null)
            {
                hud.SetPrompt(string.Empty);
            }
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            LockCursor(false);

            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(active.name);
            }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private static void SetPanel(GameObject panel, bool visible)
        {
            if (panel != null)
            {
                panel.SetActive(visible);
            }
        }
    }
}
