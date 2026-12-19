using UnityEngine;
using SunkenCurse.Player;

namespace SunkenCurse.Gameplay
{
    /// <summary>
    /// One-shot oxygen supply. Restores oxygen once, then deactivates itself.
    /// </summary>
    public class OxygenPickup : Interactable
    {
        public float oxygenAmount = 40f;

        public override string Prompt => "E — Collect Oxygen";

        public override void Interact(PlayerInteractor interactor)
        {
            PlayerStats stats = interactor != null ? interactor.GetComponent<PlayerStats>() : null;
            if (stats == null)
            {
                return;
            }

            if (!stats.AddOxygen(oxygenAmount))
            {
                return;
            }

            gameObject.SetActive(false);
        }
    }
}
