using System;
using System.Collections;
using System.Collections.Generic;
using MonsterKnight.Combat;
using UnityEngine;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Implements the locked Second Wind mid-wave death rule (GDD Section 4):
    /// 3s countdown -> teleport to arena spawn -> radial enemy pushback pulse -> 50% HP -> 2s invulnerable -> -25% cans event.
    /// Disabled automatically during 1v1 PvP when isWavePhaseActive is false.
    /// </summary>
    public class SecondWindRespawn : MonoBehaviour
    {
        [Header("Second Wind Rules (GDD Section 4)")]
        [SerializeField] private bool isWavePhaseActive = true;
        [Tooltip("If false (locked design), player revives in place and pushes nearby enemies away.")]
        [SerializeField] private bool teleportToSpawn = false;
        [Min(0.1f)]
        [SerializeField] private float respawnDelay = 3f;
        [Range(0.1f, 1f)]
        [SerializeField] private float respawnHpFraction = 0.5f;
        [Min(0f)]
        [SerializeField] private float invulnerableDuration = 2f;
        [Range(0f, 1f)]
        [SerializeField] private float canPenaltyFraction = 0.25f;

        [Header("Radial Pushback Pulse")]
        [Min(0.5f)]
        [SerializeField] private float pushbackRadius = 5f;
        [Min(0.5f)]
        [SerializeField] private float pushbackDistance = 4f;
        [Min(0.5f)]
        [SerializeField] private float pushbackImpulse = 10f;
        [Tooltip("Layer mask for NPC enemies (default Layer 6: Enemy).")]
        [SerializeField] private LayerMask enemyLayers = 1 << 6;
        [Tooltip("Optional wall mask used so non-CharacterController enemies are never pushed through walls.")]
        [SerializeField] private LayerMask wallLayers = 1;
        [Min(0.1f)]
        [SerializeField] private float wallClearance = 0.6f;

        [Header("References")]
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private FirstPersonLook firstPersonLook;
        [SerializeField] private FirstPersonMotor firstPersonMotor;
        [SerializeField] private PlayerDash playerDash;
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private PlayerSwordSkills playerSwordSkills;
        [SerializeField] private PlayerBlockParry playerBlockParry;

        [Header("Optional Spawn Override")]
        [SerializeField] private Transform spawnPoint;

        private readonly HashSet<Transform> _pushedRoots = new HashSet<Transform>();
        private Coroutine _respawnRoutine;

        public bool IsWavePhaseActive => isWavePhaseActive;
        public bool IsRespawning => _respawnRoutine != null;
        public float PushbackRadius => pushbackRadius;

        public event Action<float> OnRespawnTick;
        public event Action<float> OnCanPenaltyRequested;
        public event Action OnRespawnCompleted;

        private void Awake()
        {
            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }

            if (firstPersonLook == null)
            {
                firstPersonLook = GetComponent<FirstPersonLook>();
            }

            if (firstPersonMotor == null)
            {
                firstPersonMotor = GetComponent<FirstPersonMotor>();
            }

            if (playerDash == null)
            {
                playerDash = GetComponent<PlayerDash>();
            }

            if (meleeAttack == null)
            {
                meleeAttack = GetComponent<MeleeAttack>();
            }

            if (playerSwordSkills == null)
            {
                playerSwordSkills = GetComponent<PlayerSwordSkills>();
            }

            if (playerBlockParry == null)
            {
                playerBlockParry = GetComponent<PlayerBlockParry>();
            }
        }

        private void OnEnable()
        {
            if (healthComponent != null)
            {
                healthComponent.OnDied += HandleDied;
            }
        }

        private void OnDisable()
        {
            if (healthComponent != null)
            {
                healthComponent.OnDied -= HandleDied;
            }

            if (_respawnRoutine != null)
            {
                StopCoroutine(_respawnRoutine);
                _respawnRoutine = null;
                SetControlsEnabled(true);
            }
        }

        public void SetWavePhaseActive(bool active)
        {
            isWavePhaseActive = active;
            if (!active && _respawnRoutine != null)
            {
                StopCoroutine(_respawnRoutine);
                _respawnRoutine = null;
                SetControlsEnabled(true);
            }
        }

        public void SetSpawnPoint(Transform targetSpawn)
        {
            spawnPoint = targetSpawn;
        }

        private void HandleDied()
        {
            if (!isWavePhaseActive || _respawnRoutine != null)
            {
                return;
            }

            _respawnRoutine = StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            SetControlsEnabled(false);

            float remaining = respawnDelay;
            while (remaining > 0f)
            {
                OnRespawnTick?.Invoke(remaining);
                yield return null;
                remaining -= Time.deltaTime;
            }

            OnRespawnTick?.Invoke(0f);

            if (teleportToSpawn)
            {
                TeleportToSpawn();
            }

            ApplyRadialPushback();

            if (healthComponent != null)
            {
                healthComponent.RestoreToFraction(respawnHpFraction);
                healthComponent.SetInvulnerable(invulnerableDuration);
            }

            OnCanPenaltyRequested?.Invoke(canPenaltyFraction);
            SetControlsEnabled(true);

            _respawnRoutine = null;
            OnRespawnCompleted?.Invoke();
        }

        private void TeleportToSpawn()
        {
            if (spawnPoint == null)
            {
                return;
            }

            if (firstPersonMotor != null)
            {
                firstPersonMotor.Teleport(spawnPoint.position, spawnPoint.rotation);
            }
            else
            {
                transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
            }

            if (firstPersonLook != null)
            {
                firstPersonLook.ResetPitch();
            }
        }

        private void ApplyRadialPushback()
        {
            Collider[] hits = Physics.OverlapSphere(
                transform.position,
                pushbackRadius,
                enemyLayers,
                QueryTriggerInteraction.Ignore
            );

            _pushedRoots.Clear();

            foreach (Collider hit in hits)
            {
                Transform targetRoot = hit.transform.root;
                if (targetRoot == transform.root || !_pushedRoots.Add(targetRoot))
                {
                    continue;
                }

                Vector3 direction = targetRoot.position - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.001f)
                {
                    direction = transform.forward;
                    direction.y = 0f;
                }
                direction.Normalize();

                CharacterController enemyController = targetRoot.GetComponent<CharacterController>();
                if (enemyController != null)
                {
                    enemyController.Move(direction * pushbackDistance);
                    continue;
                }

                Rigidbody enemyBody = targetRoot.GetComponent<Rigidbody>();
                if (enemyBody != null && !enemyBody.isKinematic)
                {
                    enemyBody.AddForce(direction * pushbackImpulse, ForceMode.VelocityChange);
                    continue;
                }

                // Fallback for simple transform-based NPCs with wall collision safety.
                float allowedDistance = pushbackDistance;
                Vector3 rayOrigin = targetRoot.position + Vector3.up * 0.5f;
                if (Physics.Raycast(rayOrigin, direction, out RaycastHit wallHit, pushbackDistance + wallClearance, wallLayers, QueryTriggerInteraction.Ignore))
                {
                    allowedDistance = Mathf.Max(0f, wallHit.distance - wallClearance);
                }

                targetRoot.position += direction * allowedDistance;
            }
        }

        private void SetControlsEnabled(bool isEnabled)
        {
            if (firstPersonLook != null)
            {
                firstPersonLook.enabled = isEnabled;
            }

            if (firstPersonMotor != null)
            {
                firstPersonMotor.enabled = isEnabled;
            }

            if (playerDash != null)
            {
                playerDash.enabled = isEnabled;
            }

            if (meleeAttack != null)
            {
                meleeAttack.enabled = isEnabled;
            }

            if (playerSwordSkills != null)
            {
                if (!isEnabled) playerSwordSkills.CancelActiveSkill();
                playerSwordSkills.enabled = isEnabled;
            }

            if (playerBlockParry != null)
            {
                if (!isEnabled) playerBlockParry.CancelBlock();
                playerBlockParry.enabled = isEnabled;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, pushbackRadius);
        }

        [ContextMenu("Test Kill Player")]
        private void TestKillPlayer()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[SecondWindRespawn] Enter Play Mode before testing death.");
                return;
            }

            if (healthComponent == null)
            {
                Debug.LogWarning("[SecondWindRespawn] Missing HealthComponent reference.");
                return;
            }

            healthComponent.TakeDamage(healthComponent.MaxHp + 1f, transform.position);
            Debug.Log("[SecondWindRespawn] Test kill triggered — watch 3s pause, respawn, pushback, and 2s I-Frames.");
        }
    }
}
