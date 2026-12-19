using System;
using UnityEngine;

namespace SunkenCurse.Player
{
    /// <summary>
    /// Owns oxygen and health. Drains only while the game is Playing.
    /// At zero oxygen, health drains until rescue or defeat.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        [Header("Capacity")]
        public float maxOxygen = 100f;
        public float maxHealth = 100f;

        [Header("Tuning (per second)")]
        public float oxygenDrainPerSecond = 2f;
        public float suffocationDamagePerSecond = 15f;

        public float Oxygen { get; private set; }
        public float Health { get; private set; }
        public bool IsAlive => Health > 0f;
        public float OxygenNormalized => maxOxygen <= 0f ? 0f : Mathf.Clamp01(Oxygen / maxOxygen);
        public float HealthNormalized => maxHealth <= 0f ? 0f : Mathf.Clamp01(Health / maxHealth);

        /// <summary>Fired whenever oxygen or health change. Arguments: oxygen, health.</summary>
        public event Action<float, float> StatsChanged;

        public event Action Died;

        public event Action Damaged;

        private bool deathReported;

        private void Awake()
        {
            ResetStats();
        }

        public void ResetStats()
        {
            Oxygen = maxOxygen;
            Health = maxHealth;
            deathReported = false;
            StatsChanged?.Invoke(Oxygen, Health);
        }

        private void Update()
        {
            if (!Core.GameManager.IsPlaying)
            {
                return;
            }

            float dt = Time.deltaTime;

            if (Oxygen > 0f)
            {
                Oxygen = Mathf.Max(0f, Oxygen - oxygenDrainPerSecond * dt);
            }
            else
            {
                Health = Mathf.Max(0f, Health - suffocationDamagePerSecond * dt);

                if (Health <= 0f && !deathReported)
                {
                    deathReported = true;
                    Died?.Invoke();
                    Core.GameManager.Instance.Defeat("You ran out of oxygen.");
                }
            }

            StatsChanged?.Invoke(Oxygen, Health);
        }

        /// <summary>Restores oxygen, clamped to max. Returns false if ignored.</summary>
        public bool AddOxygen(float amount)
        {
            if (!Core.GameManager.IsPlaying || amount <= 0f)
            {
                return false;
            }

            Oxygen = Mathf.Min(maxOxygen, Oxygen + amount);
            StatsChanged?.Invoke(Oxygen, Health);
            return true;
        }

        /// <summary>Directly sets oxygen (used by tests and by future air pockets).</summary>
        public void SetOxygen(float value)
        {
            Oxygen = Mathf.Clamp(value, 0f, maxOxygen);
            StatsChanged?.Invoke(Oxygen, Health);
        }

        public void TakeDamage(float amount)
        {
            if (!Core.GameManager.IsPlaying || amount <= 0f)
            {
                return;
            }

            Health = Mathf.Max(0f, Health - amount);
            StatsChanged?.Invoke(Oxygen, Health);
            Damaged?.Invoke();

            if (Health <= 0f && !deathReported)
            {
                deathReported = true;
                Died?.Invoke();
                Core.GameManager.Instance.Defeat("The deep took you.");
            }
        }
    }
}
