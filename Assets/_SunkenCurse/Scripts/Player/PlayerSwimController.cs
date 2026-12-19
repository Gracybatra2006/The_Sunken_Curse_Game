using UnityEngine;
using UnityEngine.InputSystem;

namespace SunkenCurse.Player
{
    /// <summary>
    /// First-person underwater swim controller. CharacterController based, no gravity.
    /// WASD horizontal, Space/Ctrl vertical, Shift sprint, mouse look with clamped pitch.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerSwimController : MonoBehaviour
    {
        [Header("Movement")]
        public float swimSpeed = 3.5f;
        public float sprintMultiplier = 1.8f;
        [Tooltip("How quickly velocity reaches the input direction. Higher = snappier.")]
        public float acceleration = 12f;

        [Header("Look")]
        public float mouseSensitivity = 0.12f;
        public float minPitch = -85f;
        public float maxPitch = 85f;
        public Transform cameraTransform;

        private CharacterController controller;
        private Vector3 velocity;
        private float yaw;
        private float pitch;
        private bool inputEnabled = true;

        public Vector3 Velocity => velocity;

        /// <summary>Immediately sets look direction (used by verification tours).</summary>
        public void SnapView(float newYaw, float newPitch)
        {
            yaw = newYaw;
            pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (cameraTransform != null)
            {
                cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;

            if (cameraTransform == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null)
                {
                    cameraTransform = cam.transform;
                }
            }
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;

            if (!enabled)
            {
                velocity = Vector3.zero;
            }
        }

        private void Update()
        {
            if (!inputEnabled || !Core.GameManager.IsPlaying)
            {
                return;
            }

            HandleLook();
            HandleMove();
        }

        private void HandleLook()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || cameraTransform == null)
            {
                return;
            }

            Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);

            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMove()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            float strafe = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float forward = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            float vertical = (keyboard.spaceKey.isPressed ? 1f : 0f) - (keyboard.leftCtrlKey.isPressed ? 1f : 0f);

            // Normalize the horizontal component so diagonals are not faster.
            Vector3 planar = new Vector3(strafe, 0f, forward);
            if (planar.sqrMagnitude > 1f)
            {
                planar.Normalize();
            }

            Vector3 direction = transform.right * planar.x + transform.forward * planar.z + Vector3.up * vertical;
            if (direction.sqrMagnitude > 1f)
            {
                direction.Normalize();
            }

            float speed = swimSpeed * (keyboard.leftShiftKey.isPressed ? sprintMultiplier : 1f);
            Vector3 targetVelocity = direction * speed;

            velocity = Vector3.Lerp(velocity, targetVelocity, 1f - Mathf.Exp(-acceleration * Time.deltaTime));
            controller.Move(velocity * Time.deltaTime);
        }
    }
}
