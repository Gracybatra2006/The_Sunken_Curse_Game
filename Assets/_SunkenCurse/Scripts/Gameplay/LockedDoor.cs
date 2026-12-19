using UnityEngine;
using SunkenCurse.Player;

namespace SunkenCurse.Gameplay
{
    /// <summary>
    /// Cabin door that requires the ancient key. Disables its blocker collider and visual when unlocked.
    /// </summary>
    public class LockedDoor : Interactable
    {
        public GameObject doorVisual;
        public Collider blocker;
        public string lockedMessage = "The cabin door is locked. Find the ancient key.";

        private bool opened;

        public bool IsOpen => opened;

        public override string Prompt => "E â€” Unlock Cabin (Requires Key)";

        public override bool CanInteract => !opened && base.CanInteract;

        public override void Interact(PlayerInteractor interactor)
        {
            Core.GameManager manager = Core.GameManager.Instance;
            if (manager == null || opened)
            {
                return;
            }

            if (!manager.HasKey)
            {
                manager.Notify(lockedMessage);
                return;
            }

            opened = true;

            if (blocker != null)
            {
                blocker.enabled = false;
            }

            if (doorVisual != null)
            {
                doorVisual.SetActive(false);
            }

            manager.Notify("The cabin door unlocks.");
            manager.SetObjective("Enter the captain's cabin and take the treasure.");
        }
    }
}
