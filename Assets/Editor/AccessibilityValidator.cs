using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SunkenCurse.Gameplay;

namespace SunkenCurse.EditorTools
{
    /// <summary>
    /// Physics-based accessibility validation: renderer visibility, capsule clearance,
    /// line of sight and the exact PlayerInteractor raycast from reachable stand points.
    /// </summary>
    public static class AccessibilityValidator
    {
        private const string ScenePath = "Assets/Scenes/SunkenCurse.unity";

        [MenuItem("SunkenCurse/Validate/Accessibility")]
        public static void Validate()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            KeyPickup key = Object.FindFirstObjectByType<KeyPickup>();
            TreasureChest chest = Object.FindFirstObjectByType<TreasureChest>();
            LockedDoor door = Object.FindFirstObjectByType<LockedDoor>();

            StringBuilder report = new StringBuilder();
            bool ok = true;

            report.AppendLine("=== ACCESSIBILITY VALIDATION ===");

            ok &= Check(key != null ? key.gameObject : null, new Vector3(-4.0f, 2.3f, -9f), "KEY", report);
            ok &= Check(chest != null ? chest.gameObject : null, new Vector3(0f, 2.6f, 9.2f), "CHEST", report);

            if (door != null)
            {
                float opening = door.blocker != null ? door.blocker.bounds.size.x : 0f;
                bool clear = opening > 1.6f;
                report.AppendLine((clear ? "PASS" : "FAIL") + " | DOOR OPENING WIDTH | " + opening.ToString("F2") + " m");
                ok &= clear;
            }
            else
            {
                report.AppendLine("FAIL | DOOR MISSING");
                ok = false;
            }

            report.AppendLine("RESULT: " + (ok ? "ALL PASSED" : "FAILURES PRESENT"));
            Debug.Log(report.ToString());

            System.IO.File.WriteAllText("C:/saviskar game/Logs/accessibility.txt", report.ToString());
            EditorApplication.Exit(ok ? 0 : 1);
        }

        private static bool Check(GameObject target, Vector3 standPoint, string label, StringBuilder report)
        {
            if (target == null)
            {
                report.AppendLine("FAIL | " + label + " | object missing");
                return false;
            }

            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            bool anyVisible = false;
            Bounds bounds = new Bounds(target.transform.position, Vector3.zero);

            foreach (Renderer renderer in renderers)
            {
                if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                {
                    anyVisible = true;
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            report.AppendLine((anyVisible ? "PASS" : "FAIL") + " | " + label + " RENDERER | count=" + renderers.Length +
                              " size=" + bounds.size.ToString("F2"));
            bool ok = anyVisible && bounds.size.magnitude > 0.3f;

            Vector3 capsuleBottom = standPoint + Vector3.up * 0.4f;
            Vector3 capsuleTop = standPoint + Vector3.up * 1.6f;
            bool blocked = Physics.CheckCapsule(capsuleBottom, capsuleTop, 0.34f, ~0, QueryTriggerInteraction.Ignore);
            report.AppendLine((blocked ? "FAIL" : "PASS") + " | " + label + " STAND POINT CLEARANCE | " + standPoint.ToString("F2"));
            ok &= !blocked;

            Vector3 eye = standPoint + Vector3.up * 1.5f;
            Vector3 targetPoint = bounds.center;
            Vector3 direction = targetPoint - eye;
            float distance = direction.magnitude;

            if (Physics.Raycast(eye, direction.normalized, out RaycastHit hit, distance + 0.5f, ~0, QueryTriggerInteraction.Collide))
            {
                Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
                bool correct = interactable != null && interactable.gameObject == target;
                report.AppendLine((correct ? "PASS" : "FAIL") + " | " + label + " RAYCAST | hit=" + hit.collider.name +
                                  " dist=" + hit.distance.ToString("F2") + (correct ? "" : " (blocked/mismatch)"));
                ok &= correct;
            }
            else
            {
                report.AppendLine("FAIL | " + label + " RAYCAST | nothing hit");
                ok = false;
            }

            return ok;
        }
    }
}
