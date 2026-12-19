using UnityEngine;

namespace SunkenCurse.Diagnostics
{
    /// <summary>
    /// Optional screenshot aid: launch the player with "-tour" plus
    /// "-tourpos x,y,z" and "-tourrot yaw,pitch" to frame a location for verification.
    /// Does nothing without the flag and never runs in normal play.
    /// </summary>
    public class TourSpawn : MonoBehaviour
    {
        private System.Collections.IEnumerator ShowVictoryLater()
        {
            yield return new WaitForSeconds(1f);
            if (Core.GameManager.Instance != null) Core.GameManager.Instance.Victory();
        }

        private System.Collections.IEnumerator ShowLevel2Later()
        {
            yield return new WaitForSeconds(1f);
            if (Core.GameManager.Instance != null)
            {
                Core.GameManager.Instance.Victory();
                Core.GameManager.Instance.ShowLevel2Panel();
            }
        }
        private void Start()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            bool tour = false;
            Vector3 position = Vector3.zero;
            Vector2 rotation = Vector2.zero;
            bool hasPosition = false;
            bool hasRotation = false;

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-tour")
                {
                    tour = true;
                }
                else if (args[i] == "-tourpos" && i + 1 < args.Length)
                {
                    string[] parts = args[i + 1].Split(',');
                    if (parts.Length == 3)
                    {
                        position = new Vector3(float.Parse(parts[0]), float.Parse(parts[1]), float.Parse(parts[2]));
                        hasPosition = true;
                    }
                }
                else if (args[i] == "-tourrot" && i + 1 < args.Length)
                {
                    string[] parts = args[i + 1].Split(',');
                    if (parts.Length == 2)
                    {
                        rotation = new Vector2(float.Parse(parts[0]), float.Parse(parts[1]));
                        hasRotation = true;
                    }
                }
            }

            if (!tour)
            {
                return;
            }

            Player.PlayerSwimController controller = Object.FindFirstObjectByType<Player.PlayerSwimController>();
            if (controller == null)
            {
                return;
            }

            CharacterController character = controller.GetComponent<CharacterController>();
            if (character != null)
            {
                character.enabled = false;
            }

            if (hasPosition)
            {
                controller.transform.position = position;
            }

            if (hasRotation)
            {
                controller.SnapView(rotation.x, rotation.y);
            }

            if (character != null)
            {
                character.enabled = true;
            }

            Debug.Log("[SunkenCurse] Tour camera placed.");

            string[] all = System.Environment.GetCommandLineArgs();
            foreach (string a in all)
            {
                if (a == "-tourwin")
                {
                    StartCoroutine(ShowVictoryLater());
                }
                else if (a == "-tourlevel2")
                {
                    StartCoroutine(ShowLevel2Later());
                }
            }
        }
    }
}
