using UnityEngine;
using SunkenCurse.Player;

namespace SunkenCurse.Gameplay
{
    /// <summary>
    /// Base class for anything the player can use with E.
    /// Kept intentionally small so treasure chests, keys and doors can reuse it later.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        /// <summary>Text shown in the HUD prompt, e.g. "E — Collect Oxygen".</summary>
        public abstract string Prompt { get; }

        /// <summary>False disables the prompt and interaction (e.g. already collected).</summary>
        public virtual bool CanInteract => isActiveAndEnabled;

        public abstract void Interact(PlayerInteractor interactor);
    }
}
