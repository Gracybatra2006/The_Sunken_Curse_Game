using UnityEngine;

namespace SunkenCurse.Gameplay
{
    /// <summary>Cheap procedural sway for seabed plants. Cosmetic only.</summary>
    public class PlantSway : MonoBehaviour
    {
        public float amplitude = 4f;
        public float speed = 1.1f;
        public float phase;

        private Quaternion baseRotation;

        private void Start()
        {
            baseRotation = transform.localRotation;
        }

        private void Update()
        {
            float angle = Mathf.Sin(Time.time * speed + phase) * amplitude;
            transform.localRotation = baseRotation * Quaternion.Euler(angle * 0.35f, 0f, angle);
        }
    }
}
