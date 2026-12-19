using UnityEngine;
using UnityEngine.InputSystem;
using SunkenCurse.Gameplay;
using SunkenCurse.UI;

namespace SunkenCurse.Player
{
    /// <summary>
    /// Center-screen raycast interaction. Walls block the ray, so interactables cannot be
    /// used through geometry. Drives the HUD prompt and the E key.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public Camera playerCamera;
        public float interactionRange = 4f;
        public LayerMask interactionMask = ~0;

        private Interactable current;
        private bool inputEnabled = true;

        private HUDController Hud => Core.GameManager.Instance != null ? Core.GameManager.Instance.hud : null;

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;

            if (!enabled)
            {
                ClearCurrent();
            }
        }

        private void Update()
        {
            if (!inputEnabled || !Core.GameManager.IsPlaying)
            {
                return;
            }

            Detect();
            HandleInput();
        }

        private void Detect()
        {
            Interactable found = null;

            if (playerCamera != null)
            {
                Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

                if (Physics.Raycast(ray, out RaycastHit hit, interactionRange, interactionMask, QueryTriggerInteraction.Collide))
                {
                    found = hit.collider.GetComponentInParent<Interactable>();
                }

                // Forgiving fallback so a near-miss aim still registers on small props.
                if (found == null && Physics.SphereCast(ray, 0.35f, out RaycastHit softHit, interactionRange, interactionMask, QueryTriggerInteraction.Collide))
                {
                    found = softHit.collider.GetComponentInParent<Interactable>();
                }

                if (found != null && !found.CanInteract)
                {
                    found = null;
                }
            }

            if (found != current)
            {
                current = found;
                SetPrompt(current != null ? current.Prompt : string.Empty);
            }
        }

        private void HandleInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (current != null && keyboard.eKey.wasPressedThisFrame)
            {
                Interactable target = current;
                ClearCurrent();
                target.Interact(this);
            }
        }

        private void ClearCurrent()
        {
            current = null;
            SetPrompt(string.Empty);
        }

        private void SetPrompt(string text)
        {
            HUDController hud = Hud;
            if (hud != null)
            {
                hud.SetPrompt(text);
            }
        }
    }
}
