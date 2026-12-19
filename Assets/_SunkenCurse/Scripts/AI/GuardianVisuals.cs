using UnityEngine;

namespace SunkenCurse.AI
{
    /// <summary>
    /// Purely cosmetic animation for the Guardian: idle bob, fin sway, and eye-light pulse.
    /// Reads GuardianAI.State for feedback but never alters AI logic.
    /// </summary>
    public class GuardianVisuals : MonoBehaviour
    {
        public Transform body;
        public Transform[] fins = new Transform[0];
        public Light eyeLight;

        public float bobAmplitude = 0.14f;
        public float bobSpeed = 1.1f;
        public float finSway = 18f;

        private GuardianAI guardian;
        private Vector3 bodyBase;
        private Vector3[] finBases;
        private float time;
        private float eyeBaseIntensity = 2.5f;

        private void Awake()
        {
            guardian = GetComponent<GuardianAI>();

            if (body != null)
            {
                bodyBase = body.localPosition;
            }

            if (eyeLight != null)
            {
                eyeBaseIntensity = eyeLight.intensity;
            }

            if (fins != null)
            {
                finBases = new Vector3[fins.Length];
                for (int i = 0; i < fins.Length; i++)
                {
                    if (fins[i] != null)
                    {
                        finBases[i] = fins[i].localEulerAngles;
                    }
                }
            }
        }

        private void Update()
        {
            time += Time.deltaTime;

            if (body != null)
            {
                body.localPosition = bodyBase + new Vector3(0f, Mathf.Sin(time * bobSpeed) * bobAmplitude, 0f);
            }

            if (fins != null)
            {
                for (int i = 0; i < fins.Length; i++)
                {
                    if (fins[i] == null)
                    {
                        continue;
                    }

                    Vector3 baseEuler = finBases[i];
                    float sway = Mathf.Sin(time * 1.7f + i * 1.3f) * finSway;
                    fins[i].localEulerAngles = new Vector3(baseEuler.x, baseEuler.y, baseEuler.z + sway);
                }
            }

            if (eyeLight != null && guardian != null)
            {
                float target = guardian.State == GuardianAI.GuardianState.Attack ? eyeBaseIntensity * 3.5f
                             : guardian.State == GuardianAI.GuardianState.Chase ? eyeBaseIntensity * 2f
                             : eyeBaseIntensity;

                eyeLight.intensity = Mathf.Lerp(eyeLight.intensity, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
            }
        }
    }
}
