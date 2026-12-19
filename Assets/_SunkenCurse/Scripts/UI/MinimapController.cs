using UnityEngine;
using UnityEngine.UI;

namespace SunkenCurse.UI
{
    /// <summary>
    /// Maps the player and objective markers onto the top-right minimap using real world
    /// positions. Key marker hides once collected; markers are restored by scene reload.
    /// </summary>
    public class MinimapController : MonoBehaviour
    {
        [Header("Player")]
        public Transform player;
        public RectTransform marker;

        [Header("Objective markers")]
        public Transform keyTarget;
        public RectTransform keyMarker;
        public Transform treasureTarget;
        public RectTransform treasureMarker;
        public Transform exitTarget;
        public RectTransform exitMarker;

        [Header("Mapping")]
        public Vector2 worldCenter = new Vector2(0f, -5f);
        public float worldSize = 92f;
        public float mapPixelSize = 206f;

        private void LateUpdate()
        {
            if (player == null)
            {
                return;
            }

            Place(player.position, marker);

            if (marker != null)
            {
                marker.localEulerAngles = new Vector3(0f, 0f, -player.eulerAngles.y);
            }

            Core.GameManager manager = Core.GameManager.Instance;
            bool hasKey = manager != null && manager.HasKey;
            bool hasTreasure = manager != null && manager.HasTreasure;

            SetTarget(keyTarget, keyMarker, !hasKey);
            SetTarget(treasureTarget, treasureMarker, !hasTreasure);
            SetTarget(exitTarget, exitMarker, true);
        }

        private void SetTarget(Transform target, RectTransform markerRect, bool visible)
        {
            if (markerRect == null)
            {
                return;
            }

            markerRect.gameObject.SetActive(visible && target != null);

            if (visible && target != null)
            {
                Place(target.position, markerRect);
            }
        }

        private void Place(Vector3 worldPosition, RectTransform markerRect)
        {
            if (markerRect == null)
            {
                return;
            }

            Vector2 planar = new Vector2(worldPosition.x, worldPosition.z);
            Vector2 normalized = (planar - worldCenter) / worldSize;
            normalized.x = Mathf.Clamp(normalized.x, -0.5f, 0.5f);
            normalized.y = Mathf.Clamp(normalized.y, -0.5f, 0.5f);
            markerRect.anchoredPosition = normalized * mapPixelSize;
        }
    }
}
