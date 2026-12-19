using UnityEngine;
using SunkenCurse.Player;

namespace SunkenCurse.Gameplay
{
    /// <summary>One-shot ancient key pickup. Grants the key flag used by LockedDoor.</summary>
    public class KeyPickup : Interactable
    {
        public override string Prompt => "E â€” Take Ancient Key";

        public override bool CanInteract => base.CanInteract && (Core.GameManager.Instance == null || !Core.GameManager.Instance.HasKey);

        public override void Interact(PlayerInteractor interactor)
        {
            Core.GameManager manager = Core.GameManager.Instance;
            if (manager == null || manager.HasKey)
            {
                return;
            }

            manager.GrantKey();
            gameObject.SetActive(false);
        }
    }
}
