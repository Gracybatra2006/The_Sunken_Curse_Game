using UnityEngine;

namespace SunkenCurse.Gameplay
{
    /// <summary>Slow idle animation for the ancient key so it reads as a pickup.</summary>
    public class KeyVisual : MonoBehaviour
    {
        public float spinSpeed = 35f;
        public float bobAmplitude = 0.08f;
        public float bobSpeed = 1.4f;

        private Vector3 basePosition;

        private void Start()
        {
            basePosition = transform.localPosition;
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
            transform.localPosition = basePosition + new Vector3(0f, Mathf.Sin(Time.time * bobSpeed) * bobAmplitude, 0f);
        }
    }
}
