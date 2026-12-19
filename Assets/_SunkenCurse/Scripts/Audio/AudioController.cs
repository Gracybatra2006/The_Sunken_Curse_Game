using UnityEngine;
using SunkenCurse.AI;

namespace SunkenCurse.Audio
{
    /// <summary>
    /// Music + SFX owner. Ambient bed, tension layer that fades in when the Guardian hunts,
    /// and one-shot feedback. Clips are assigned by the scene builder.
    /// </summary>
    public class AudioController : MonoBehaviour
    {
        public static AudioController Instance { get; private set; }

        [Header("Sources")]
        public AudioSource musicSource;
        public AudioSource chaseSource;
        public AudioSource sfxSource;

        [Header("Clips")]
        public AudioClip ambience;
        public AudioClip chase;
        public AudioClip bubbles;
        public AudioClip pickup;
        public AudioClip warning;
        public AudioClip detect;
        public AudioClip attack;
        public AudioClip treasure;
        public AudioClip victory;
        public AudioClip defeat;
        public AudioClip click;
        public AudioClip tick;

        [Header("Mix")]
        public float ambientVolume = 0.26f;
        public float tenseVolume = 0.30f;
        public float duckedVolume = 0.12f;

        private GuardianAI guardian;
        private SunkenCurse.Player.PlayerStats playerStats;
        private float tickTimer;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (musicSource != null && ambience != null)
            {
                musicSource.clip = ambience;
                musicSource.loop = true;
                musicSource.volume = ambientVolume;
                musicSource.spatialBlend = 0f;
                musicSource.Play();
            }

            if (chaseSource != null && chase != null)
            {
                chaseSource.clip = chase;
                chaseSource.loop = true;
                chaseSource.volume = 0f;
                chaseSource.spatialBlend = 0f;
                chaseSource.Play();
            }

            if (sfxSource != null)
            {
                sfxSource.spatialBlend = 0f;
            }
        }

        private void Update()
        {
            if (guardian == null)
            {
                guardian = Object.FindFirstObjectByType<GuardianAI>();
            }

            bool tense = guardian != null &&
                         (guardian.State == GuardianAI.GuardianState.Chase || guardian.State == GuardianAI.GuardianState.Attack);

            if (chaseSource != null)
            {
                float target = tense ? tenseVolume : 0f;
                chaseSource.volume = Mathf.MoveTowards(chaseSource.volume, target, Time.unscaledDeltaTime * 0.55f);
            }

            if (musicSource != null)
            {
                float target = tense ? duckedVolume : ambientVolume;
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, Time.unscaledDeltaTime * 0.55f);
            }

            UpdateTicking();
        }

        private void UpdateTicking()
        {
            if (tick == null)
            {
                return;
            }

            if (playerStats == null)
            {
                playerStats = Object.FindFirstObjectByType<SunkenCurse.Player.PlayerStats>();
            }

            if (playerStats == null || !Core.GameManager.IsPlaying)
            {
                tickTimer = 0f;
                return;
            }

            float oxygen = playerStats.OxygenNormalized;
            float interval = oxygen <= 0.10f ? 0.42f : (oxygen <= 0.25f ? 0.68f : 1.0f);
            float volume = oxygen <= 0.10f ? 0.42f : (oxygen <= 0.25f ? 0.32f : 0.24f);

            tickTimer -= Time.unscaledDeltaTime;

            if (tickTimer <= 0f)
            {
                tickTimer = interval;
                Play(tick, volume);
            }
        }

        private void Play(AudioClip clip, float volume)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volume);
            }
        }

        public void PlayPickup() => Play(pickup, 0.55f);
        public void PlayWarning() => Play(warning, 0.40f);
        public void PlayDetect() => Play(detect, 0.50f);
        public void PlayAttack() => Play(attack, 0.60f);
        public void PlayTreasure() => Play(treasure, 0.70f);
        public void PlayVictory() => Play(victory, 0.70f);
        public void PlayDefeat() => Play(defeat, 0.70f);
        public void PlayClick() => Play(click, 0.40f);
        public void PlayBubbles() => Play(bubbles, 0.22f);
    }
}
