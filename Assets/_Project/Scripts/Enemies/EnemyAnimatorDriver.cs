using MonsterKnight.Core;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Drives a simple enemy Animator (IsMoving bool and Attack trigger)
    /// from frame-to-frame horizontal movement and EnemyMeleeAttack / EnemyRangedAI events.
    /// </summary>
    public class EnemyAnimatorDriver : MonoBehaviour
    {
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int AttackHash = Animator.StringToHash("Attack");

        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private Animator secondaryAnimator;
        [SerializeField] private EnemyUnit enemyUnit;
        [SerializeField] private EnemyMeleeAttack meleeAttack;
        [SerializeField] private EnemyRangedAI rangedAI;
        [SerializeField] private StatusEffectReceiver statusEffects;

        [Header("Tuning")]
        [SerializeField, Min(0.01f)] private float moveSpeedThreshold = 0.25f;
        [Tooltip("Keep false for mounted riders so only the horse plays Run while the rider stays seated.")]
        [SerializeField] private bool driveSecondaryMovement = false;

        private Vector3 _lastPosition;
        private bool _hasLastPosition;
        private bool _wasRangedTelegraphing;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            _lastPosition = transform.position;
            _hasLastPosition = true;
            _wasRangedTelegraphing = false;

            if (animator != null)
            {
                animator.applyRootMotion = false;
            }

            if (secondaryAnimator != null)
            {
                secondaryAnimator.applyRootMotion = false;
            }

            if (meleeAttack != null)
            {
                meleeAttack.OnTelegraphStarted += HandleAttackStarted;
            }
        }

        private void OnDisable()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnTelegraphStarted -= HandleAttackStarted;
            }

            if (animator != null)
            {
                animator.SetBool(IsMovingHash, false);
            }

            if (secondaryAnimator != null)
            {
                secondaryAnimator.SetBool(IsMovingHash, false);
            }
        }

        private void LateUpdate()
        {
            if (animator == null && secondaryAnimator == null)
            {
                return;
            }

            bool alive = enemyUnit == null || enemyUnit.IsAlive;
            bool isMoving = false;

            if (alive && _hasLastPosition && Time.deltaTime > 0.0001f)
            {
                Vector3 delta = transform.position - _lastPosition;
                delta.y = 0f;
                float speed = delta.magnitude / Time.deltaTime;
                isMoving = speed >= moveSpeedThreshold;
            }

            _lastPosition = transform.position;
            _hasLastPosition = true;

            float animSpeed = statusEffects != null ? statusEffects.MoveSpeedMultiplier : 1f;
            if (animator != null)
            {
                animator.speed = animSpeed;
                animator.SetBool(IsMovingHash, isMoving);
            }
            if (secondaryAnimator != null)
            {
                secondaryAnimator.speed = animSpeed;
                secondaryAnimator.SetBool(IsMovingHash, driveSecondaryMovement && isMoving);
            }

            if (rangedAI != null)
            {
                bool telegraphing = alive && rangedAI.IsTelegraphing;
                if (telegraphing && !_wasRangedTelegraphing)
                {
                    HandleAttackStarted();
                }
                _wasRangedTelegraphing = telegraphing;
            }
        }

        private void HandleAttackStarted()
        {
            if (animator != null)
            {
                animator.SetTrigger(AttackHash);
            }

            if (secondaryAnimator != null)
            {
                secondaryAnimator.SetTrigger(AttackHash);
            }
        }

        private void ResolveReferences()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (enemyUnit == null)
                enemyUnit = GetComponent<EnemyUnit>();
            if (meleeAttack == null)
                meleeAttack = GetComponent<EnemyMeleeAttack>();
            if (rangedAI == null)
                rangedAI = GetComponent<EnemyRangedAI>();
            if (statusEffects == null)
                statusEffects = GetComponent<StatusEffectReceiver>();
        }
    }
}
