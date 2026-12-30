using System;
using System.Collections.Generic;
using MonsterKnight.Core;
using MonsterKnight.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Handles first-person melee attacks with cooldown, input buffering, and a forward OverlapBox hitbox.
    /// Reads damage, reach, and interval from PlayerStats and damages any IDamageable target.
    /// </summary>
    public class MeleeAttack : MonoBehaviour
    {
        [Header("Input & Data")]
        [Tooltip("Reference to Player/Attack action in PlayerInputActions.")]
        [SerializeField] private InputActionReference attackAction;
        [SerializeField] private PlayerStats stats;
        [Tooltip("Optional runtime stats copy. Falls back to base Stats if unset.")]
        [SerializeField] private RuntimePlayerStats runtimeStats;

        [Header("References")]
        [SerializeField] private Transform attackOrigin;
        [SerializeField] private CursorController cursorController;
        [Tooltip("Optional 3-hit combo state. Falls back to a single 1.0x swing if unset.")]
        [SerializeField] private MeleeComboState comboState;
        [Tooltip("Optional block/parry state. Blocks attacks while guarding or staggered.")]
        [SerializeField] private PlayerBlockParry blockParry;

        [Header("Hitbox Settings")]
        [Tooltip("Width (X) and height (Y) of the forward melee box. Depth (Z) comes from PlayerStats.attackRange.")]
        [SerializeField] private Vector2 hitboxCrossSection = new Vector2(1.2f, 1.0f);
        [SerializeField] private LayerMask hitLayers = ~0;

        [Header("Game Feel")]
        [Tooltip("Seconds before cooldown ends where an attack press is remembered and executed automatically.")]
        [Min(0f)]
        [SerializeField] private float inputBufferDuration = 0.15f;

        private readonly HashSet<IDamageable> _hitTargetsThisSwing = new HashSet<IDamageable>();
        private float _cooldownTimer;
        private float _bufferTimer;
        private float _staggerTimer;
        private PlayerSwordSkills _swordSkills;
        private HealthComponent _healthComponent;

        public event Action OnAttackStarted;
        public event Action<IDamageable, Vector3> OnHitTarget;

        /// <summary>
        /// Optional filter returning false to suppress local TakeDamage (e.g., server-authoritative PvP hits).
        /// OnHitTarget still fires so network handlers and feedback hooks can react.
        /// </summary>
        public Func<IDamageable, bool> ShouldApplyLocalDamage;

        public int LastSwingStep { get; private set; }
        public float LastDamageMultiplier { get; private set; } = 1f;
        public float LastFinalDamage { get; private set; }
        public bool LastSwingWasHeavy { get; private set; }
        public bool IsStaggered => _staggerTimer > 0f;

        private bool HasStats => runtimeStats != null || stats != null;
        private float CurrentDamage => runtimeStats != null ? runtimeStats.AttackDamage : stats.attackDamage;
        private float CurrentRange => runtimeStats != null ? runtimeStats.AttackRange : stats.attackRange;
        private float CurrentInterval => runtimeStats != null ? runtimeStats.AttackInterval : stats.AttackInterval;

        private void Awake()
        {
            if (runtimeStats == null)
            {
                runtimeStats = GetComponent<RuntimePlayerStats>();
            }

            if (comboState == null)
            {
                comboState = GetComponent<MeleeComboState>();
            }

            if (blockParry == null)
            {
                blockParry = GetComponent<PlayerBlockParry>();
            }

            if (_swordSkills == null)
            {
                _swordSkills = GetComponent<PlayerSwordSkills>();
            }

            if (_healthComponent == null)
            {
                _healthComponent = GetComponent<HealthComponent>();
            }
        }

        private void OnEnable()
        {
            if (attackAction != null && attackAction.action != null)
            {
                attackAction.action.performed += HandleAttackPerformed;
                attackAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (attackAction != null && attackAction.action != null)
            {
                attackAction.action.performed -= HandleAttackPerformed;
                // Do NOT disable shared attackAction: remote spawned knights share the same asset.
            }

            _bufferTimer = 0f;
            _staggerTimer = 0f;
        }

        private void Update()
        {
            if (_staggerTimer > 0f)
            {
                _staggerTimer = Mathf.Max(0f, _staggerTimer - Time.deltaTime);
            }

            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= Time.deltaTime;
            }

            if (_bufferTimer > 0f)
            {
                _bufferTimer -= Time.deltaTime;

                if (_cooldownTimer <= 0f && CanAttack())
                {
                    _bufferTimer = 0f;
                    PerformAttack();
                }
            }
        }

        /// <summary>
        /// Interrupts attacking and resets combo for the given duration (e.g., when parried in PvP).
        /// </summary>
        public void ApplyStagger(float duration)
        {
            if (duration <= 0f)
            {
                return;
            }

            _staggerTimer = Mathf.Max(_staggerTimer, duration);
            _bufferTimer = 0f;
            if (comboState != null)
            {
                comboState.ResetCombo();
            }
        }

        private void HandleAttackPerformed(InputAction.CallbackContext context)
        {
            if (!CanAttack())
            {
                return;
            }

            if (_cooldownTimer <= 0f)
            {
                PerformAttack();
            }
            else
            {
                _bufferTimer = inputBufferDuration;
            }
        }

        private bool CanAttack()
        {
            bool isBlocking = blockParry != null && blockParry.IsBlocking;
            bool isCastingSkill = _swordSkills != null && _swordSkills.IsSkillActive;
            bool isDead = _healthComponent != null && !_healthComponent.IsAlive;
            return HasStats &&
                   attackOrigin != null &&
                   !isDead &&
                   !isCastingSkill &&
                   !IsStaggered &&
                   !isBlocking &&
                   (cursorController == null || cursorController.IsGameplayInputActive);
        }

        private void PerformAttack()
        {
            _cooldownTimer = CurrentInterval;

            int stepIndex = 0;
            float damageMultiplier = 1f;
            bool isHeavy = false;

            if (comboState != null)
            {
                comboState.ConsumeNextSwing(out stepIndex, out damageMultiplier, out isHeavy);
            }

            LastSwingStep = stepIndex;
            LastDamageMultiplier = damageMultiplier;
            LastSwingWasHeavy = isHeavy;

            float finalDamage = CurrentDamage * damageMultiplier;
            LastFinalDamage = finalDamage;
            OnAttackStarted?.Invoke();

            float range = CurrentRange;
            Vector3 center = attackOrigin.position + attackOrigin.forward * (range * 0.5f);
            Vector3 halfExtents = new Vector3(
                hitboxCrossSection.x * 0.5f,
                hitboxCrossSection.y * 0.5f,
                range * 0.5f
            );

            Collider[] hits = Physics.OverlapBox(
                center,
                halfExtents,
                attackOrigin.rotation,
                hitLayers,
                QueryTriggerInteraction.Ignore
            );

            _hitTargetsThisSwing.Clear();

            foreach (Collider hit in hits)
            {
                if (hit.transform.root == transform.root)
                {
                    continue;
                }

                IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                if (damageable == null || !damageable.IsAlive || !_hitTargetsThisSwing.Add(damageable))
                {
                    continue;
                }

                Vector3 hitPoint = hit.ClosestPoint(attackOrigin.position);
                if (ShouldApplyLocalDamage == null || ShouldApplyLocalDamage(damageable))
                {
                    damageable.TakeDamage(finalDamage, hitPoint);
                }

                OnHitTarget?.Invoke(damageable, hitPoint);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (attackOrigin == null || !HasStats)
            {
                return;
            }

            float range = CurrentRange;
            Vector3 center = attackOrigin.position + attackOrigin.forward * (range * 0.5f);
            Vector3 size = new Vector3(hitboxCrossSection.x, hitboxCrossSection.y, range);

            Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.35f);
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(center, attackOrigin.rotation, Vector3.one);
            Gizmos.DrawCube(Vector3.zero, size);
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(Vector3.zero, size);
            Gizmos.matrix = previousMatrix;
        }
    }
}
