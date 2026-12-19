using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using SunkenCurse.Player;

namespace SunkenCurse.UI
{
    /// <summary>
    /// Gameplay HUD: oxygen/health bars, objective, key/treasure status, interaction prompt,
    /// low-oxygen warning, damage flash and transient notifications.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Bars")]
        public Image oxygenFill;
        public Image healthFill;

        [Header("Text")]
        public Text oxygenLabel;
        public Text healthLabel;
        public Text objectiveText;
        public Text promptText;
        public Text warningText;
        public Text keyStatusText;
        public Text treasureStatusText;

        [Header("Notification")]
        public GameObject notificationRoot;
        public Text notificationText;

        [Header("Damage")]
        public Image damageOverlay;

        [Header("Roots")]
        public GameObject gameplayRoot;

        [Header("Theme")]
        public Color oxygenColor = new Color(0.20f, 0.85f, 0.92f);
        public Color warningColor = new Color(0.95f, 0.68f, 0.20f);
        public Color criticalColor = new Color(0.92f, 0.25f, 0.22f);
        public Color goldColor = new Color(0.95f, 0.72f, 0.22f);
        public Color mutedColor = new Color(0.55f, 0.68f, 0.70f);

        [Header("Data")]
        public PlayerStats stats;

        private Coroutine notificationRoutine;
        private Coroutine damageRoutine;

        private void Start()
        {
            if (stats != null)
            {
                stats.StatsChanged += Refresh;
                stats.Damaged += FlashDamage;
                Refresh(stats.Oxygen, stats.Health);
            }

            SetKeyStatus(false);
            SetTreasureStatus(false);

            if (warningText != null)
            {
                warningText.text = string.Empty;
            }

            if (notificationRoot != null)
            {
                notificationRoot.SetActive(false);
            }

            if (damageOverlay != null)
            {
                damageOverlay.color = new Color(0.7f, 0.1f, 0.1f, 0f);
            }
        }

        private void OnDestroy()
        {
            if (stats != null)
            {
                stats.StatsChanged -= Refresh;
                stats.Damaged -= FlashDamage;
            }
        }

        private void Refresh(float oxygen, float health)
        {
            if (stats == null)
            {
                return;
            }

            float oxygen01 = stats.OxygenNormalized;
            float health01 = stats.HealthNormalized;

            if (oxygenFill != null)
            {
                oxygenFill.fillAmount = oxygen01;
                oxygenFill.color = oxygen01 <= 0.1f ? criticalColor : (oxygen01 <= 0.25f ? warningColor : oxygenColor);
            }

            if (healthFill != null)
            {
                healthFill.fillAmount = health01;
                healthFill.color = health01 <= 0.3f ? criticalColor : new Color(0.95f, 0.72f, 0.22f);
            }

            if (oxygenLabel != null)
            {
                oxygenLabel.text = "OXYGEN " + Mathf.CeilToInt(oxygen) + "%";
                oxygenLabel.color = oxygen01 <= 0.1f ? criticalColor : (oxygen01 <= 0.25f ? warningColor : oxygenColor);
            }

            if (healthLabel != null)
            {
                healthLabel.text = "HEALTH " + Mathf.CeilToInt(health) + "%";
            }

            if (warningText != null)
            {
                if (oxygen01 <= 0.1f)
                {
                    warningText.text = "CRITICAL OXYGEN — REACH THE SURFACE";
                    warningText.color = criticalColor;
                }
                else if (oxygen01 <= 0.25f)
                {
                    warningText.text = "LOW OXYGEN";
                    warningText.color = warningColor;
                }
                else if (string.IsNullOrEmpty(warningText.text) == false && health01 > 0.3f)
                {
                    warningText.text = string.Empty;
                }
            }
        }

        public void SetPrompt(string text)
        {
            if (promptText != null)
            {
                promptText.text = text ?? string.Empty;
            }
        }

        public void SetObjective(string text)
        {
            if (objectiveText != null)
            {
                objectiveText.text = text ?? string.Empty;
            }
        }

        public void SetKeyStatus(bool hasKey)
        {
            if (keyStatusText != null)
            {
                keyStatusText.text = hasKey ? "KEY: ACQUIRED" : "KEY: MISSING";
                keyStatusText.color = hasKey ? goldColor : mutedColor;
            }
        }

        public void SetTreasureStatus(bool hasTreasure)
        {
            if (treasureStatusText != null)
            {
                treasureStatusText.text = hasTreasure ? "TREASURE: TAKEN" : "TREASURE: UNFOUND";
                treasureStatusText.color = hasTreasure ? goldColor : mutedColor;
            }
        }

        public void SetGameplayVisible(bool visible)
        {
            if (gameplayRoot != null)
            {
                gameplayRoot.SetActive(visible);
            }
        }

        public void ShowNotification(string message)
        {
            if (notificationRoot == null || notificationText == null)
            {
                return;
            }

            if (notificationRoutine != null)
            {
                StopCoroutine(notificationRoutine);
            }

            notificationRoutine = StartCoroutine(NotificationRoutine(message));
        }

        private IEnumerator NotificationRoutine(string message)
        {
            notificationText.text = message;
            notificationRoot.SetActive(true);

            CanvasGroup group = notificationRoot.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = notificationRoot.AddComponent<CanvasGroup>();
            }

            group.alpha = 1f;
            yield return new WaitForSecondsRealtime(2f);

            float t = 0f;
            const float fade = 0.6f;
            while (t < fade)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(1f, 0f, t / fade);
                yield return null;
            }

            notificationRoot.SetActive(false);
            group.alpha = 1f;
            notificationRoutine = null;
        }

        public void FlashDamage()
        {
            if (damageOverlay == null)
            {
                return;
            }

            if (damageRoutine != null)
            {
                StopCoroutine(damageRoutine);
            }

            damageRoutine = StartCoroutine(DamageRoutine());
        }

        private IEnumerator DamageRoutine()
        {
            float t = 0f;
            const float duration = 0.45f;

            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float alpha = Mathf.Lerp(0.38f, 0f, t / duration);
                damageOverlay.color = new Color(0.75f, 0.08f, 0.08f, alpha);
                yield return null;
            }

            damageOverlay.color = new Color(0.75f, 0.08f, 0.08f, 0f);
            damageRoutine = null;
        }
    }
}
