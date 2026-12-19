using UnityEngine;
using SunkenCurse.Player;

namespace SunkenCurse.Gameplay
{
    /// <summary>One-shot legendary treasure. Sets the treasure flag that gates the escape point.</summary>
    public class TreasureChest : Interactable
    {
        public Transform lid;
        public float lidOpenAngle = -70f;

        private bool collected;

        public override string Prompt => "E — Take Treasure";

        public override bool CanInteract => !collected && base.CanInteract;

        public override void Interact(PlayerInteractor interactor)
        {
            Core.GameManager manager = Core.GameManager.Instance;
            if (manager == null || collected)
            {
                return;
            }

            collected = true;
            manager.CollectTreasure();

            if (lid != null)
            {
                lid.localRotation = Quaternion.Euler(lidOpenAngle, 0f, 0f);
            }
        }
    }
}
