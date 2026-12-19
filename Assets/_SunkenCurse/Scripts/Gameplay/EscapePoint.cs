using UnityEngine;
using SunkenCurse.Player;

namespace SunkenCurse.Gameplay
{
    /// <summary>
    /// Escape beacon. Only wins when the player carries the treasure.
    /// </summary>
    public class EscapePoint : Interactable
    {
        public override string Prompt => "E — Escape";

        public override void Interact(PlayerInteractor interactor)
        {
            Core.GameManager manager = Core.GameManager.Instance;
            if (manager != null)
            {
                manager.TryEscape();
            }
        }
    }
}
