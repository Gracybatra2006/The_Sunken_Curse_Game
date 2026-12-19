using UnityEngine;

namespace SunkenCurse.Core
{
    /// <summary>
    /// Minimal context-aware mission guidance. Only ticks the objective forward when the
    /// player actually reaches the relevant area; key/door/treasure steps are driven by GameManager.
    /// </summary>
    public class MissionTracker : MonoBehaviour
    {
        public Transform player;
        public float wreckEntryZ = -13f;

        private bool enteredWreck;

        private void Update()
        {
            if (!GameManager.IsPlaying || player == null || enteredWreck)
            {
                return;
            }

            if (player.position.z > wreckEntryZ)
            {
                enteredWreck = true;
                GameManager manager = GameManager.Instance;

                if (manager != null && !manager.HasKey)
                {
                    manager.SetObjective(GameManager.ObjectiveFindKeyInside);
                    manager.Notify("Entering the wreck. Find the ancient key.");
                }
            }
        }
    }
}
