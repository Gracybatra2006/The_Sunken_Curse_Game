using UnityEngine;
using SunkenCurse.Player;

namespace SunkenCurse.AI
{
    /// <summary>
    /// Original cursed Guardian. Four states only: Patrol, Chase, Attack, Return.
    /// Line-of-sight detection, CharacterController movement (no wall clipping), damage with cooldown.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class GuardianAI : MonoBehaviour
    {
        public enum GuardianState
        {
            Patrol,
            Chase,
            Attack,
            Return
        }

        [Header("Routing")]
        public Transform[] waypoints;
        public float patrolSpeed = 1.8f;
        public float chaseSpeed = 3.2f;

        [Header("Senses")]
        public float detectionRange = 12f;
        public float attackRange = 2.4f;
        public LayerMask sightMask = ~0;

        [Header("Combat")]
        public float damage = 22f;
        public float attackCooldown = 2f;

        [Header("References")]
        public Transform player;
        public PlayerStats playerStats;
        public Transform eyeGlow;

        public GuardianState State { get; private set; } = GuardianState.Patrol;

        private CharacterController controller;
        private int waypointIndex;
        private float cooldown;
        private float lostSightTimer;
        private float baseEyeScale = 1f;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();

            if (player == null)
            {
                PlayerSwimController swimmer = Object.FindFirstObjectByType<PlayerSwimController>();
                if (swimmer != null)
                {
                    player = swimmer.transform;
                }
            }

            if (playerStats == null && player != null)
            {
                playerStats = player.GetComponent<PlayerStats>();
            }

            if (eyeGlow != null)
            {
                baseEyeScale = eyeGlow.localScale.x;
            }
        }

        private void Update()
        {
            if (!Core.GameManager.IsPlaying || player == null)
            {
                return;
            }

            float dt = Time.deltaTime;

            if (cooldown > 0f)
            {
                cooldown -= dt;
            }

            bool visible = CanSeePlayer(out float distance);

            switch (State)
            {
                case GuardianState.Patrol:
                    Patrol(dt);
                    if (visible)
                    {
                        EnterChase();
                    }
                    break;

                case GuardianState.Chase:
                    lostSightTimer = visible ? 0f : lostSightTimer + dt;

                    if (distance <= attackRange)
                    {
                        State = GuardianState.Attack;
                    }
                    else
                    {
                        MoveToward(player.position, chaseSpeed, dt);
                    }

                    if (lostSightTimer > 2.5f)
                    {
                        State = GuardianState.Return;
                    }
                    break;

                case GuardianState.Attack:
                    FaceToward(player.position, dt, 8f);

                    if (cooldown <= 0f && distance <= attackRange + 0.5f)
                    {
                        cooldown = attackCooldown;
                        if (playerStats != null)
                        {
                            playerStats.TakeDamage(damage);
                        }

                        Telegraph();
                    }

                    if (!visible || distance > attackRange + 1.5f)
                    {
                        State = GuardianState.Chase;
                    }
                    break;

                case GuardianState.Return:
                    Vector3 home = CurrentWaypoint();
                    MoveToward(home, patrolSpeed, dt);

                    if (Vector3.Distance(transform.position, home) < 1.2f)
                    {
                        State = GuardianState.Patrol;
                    }

                    if (visible)
                    {
                        EnterChase();
                    }
                    break;
            }
        }

        private void EnterChase()
        {
            State = GuardianState.Chase;
            lostSightTimer = 0f;
            Debug.Log("[SunkenCurse] Guardian detected the player.");
            if (SunkenCurse.Audio.AudioController.Instance != null) SunkenCurse.Audio.AudioController.Instance.PlayDetect();
        }

        private void Patrol(float dt)
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                return;
            }

            Vector3 target = CurrentWaypoint();
            MoveToward(target, patrolSpeed, dt);

            if (Vector3.Distance(transform.position, target) < 1.2f)
            {
                waypointIndex = (waypointIndex + 1) % waypoints.Length;
            }
        }

        private Vector3 CurrentWaypoint()
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                return transform.position;
            }

            Transform waypoint = waypoints[Mathf.Clamp(waypointIndex, 0, waypoints.Length - 1)];
            return waypoint != null ? waypoint.position : transform.position;
        }

        private void MoveToward(Vector3 destination, float speed, float dt)
        {
            Vector3 delta = destination - transform.position;

            if (delta.sqrMagnitude < 0.01f)
            {
                return;
            }

            Vector3 direction = delta.normalized;
            controller.Move(direction * (speed * dt));
            FaceToward(destination, dt, 4f);
        }

        private void FaceToward(Vector3 destination, float dt, float speed)
        {
            Vector3 flat = destination - transform.position;
            flat.y = 0f;

            if (flat.sqrMagnitude < 0.01f)
            {
                return;
            }

            Quaternion target = Quaternion.LookRotation(flat.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-speed * dt));
        }

        private bool CanSeePlayer(out float distance)
        {
            distance = Vector3.Distance(transform.position, player.position);

            if (distance > detectionRange)
            {
                return false;
            }

            Vector3 eye = transform.position + Vector3.up * 0.8f;
            Vector3 target = player.position + Vector3.up * 1.2f;

            if (Physics.Linecast(eye, target, out RaycastHit hit, sightMask, QueryTriggerInteraction.Ignore))
            {
                return hit.transform == player || hit.transform.IsChildOf(player);
            }

            return true;
        }

        private void Telegraph()
        {
            Debug.Log("[SunkenCurse] Guardian attacks.");
            if (SunkenCurse.Audio.AudioController.Instance != null) SunkenCurse.Audio.AudioController.Instance.PlayAttack();

            if (eyeGlow != null)
            {
                eyeGlow.localScale = Vector3.one * (baseEyeScale * 1.8f);
                Invoke(nameof(ResetEyes), 0.35f);
            }
        }

        private void ResetEyes()
        {
            if (eyeGlow != null)
            {
                eyeGlow.localScale = Vector3.one * baseEyeScale;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.9f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
