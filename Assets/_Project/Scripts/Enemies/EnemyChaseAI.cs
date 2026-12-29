using MonsterKnight.Core;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Moves the enemy across the horizontal XZ plane toward a target transform
    /// and stops cleanly at <see cref="EnemyStats.attackRange"/>.
    /// </summary>
    public class EnemyChaseAI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyUnit enemyUnit;
        [SerializeField] private Transform target;
        [SerializeField] private StatusEffectReceiver statusEffects;

        [Header("Movement Tuning")]
        [SerializeField, Min(1f)] private float turnSpeed = 12f;

        [Header("Ground Alignment")]
        [Tooltip("Keeps the enemy's feet flush on the arena floor even if spawned slightly above Y=0.")]
        [SerializeField] private bool snapToGround = true;
        [SerializeField] private LayerMask groundMask = ~(1 << 6);

        /// <summary>
        /// Current chase target transform.
        /// </summary>
        public Transform Target => target;

        /// <summary>
        /// True when the enemy is alive, has a target, and is within <see cref="EnemyStats.attackRange"/> on XZ.
        /// </summary>
        public bool IsInAttackRange { get; private set; }

        private void Awake()
        {
            if (enemyUnit == null)
            {
                enemyUnit = GetComponent<EnemyUnit>();
            }

            if (statusEffects == null)
            {
                statusEffects = GetComponent<StatusEffectReceiver>();
            }
        }

        private void OnDisable()
        {
            IsInAttackRange = false;
        }

        /// <summary>
        /// Assigns the target transform that this enemy will chase.
        /// </summary>
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target == null)
            {
                IsInAttackRange = false;
            }
        }

        private void Update()
        {
            if (enemyUnit == null || !enemyUnit.IsAlive || enemyUnit.Stats == null || target == null)
            {
                IsInAttackRange = false;
                return;
            }

            Vector3 currentPos = transform.position;
            Vector3 toTarget = target.position - currentPos;
            toTarget.y = 0f;

            float sqrDist = toTarget.sqrMagnitude;
            if (sqrDist > 0.0001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }

            float attackRange = enemyUnit.Stats.attackRange;
            if (sqrDist <= attackRange * attackRange)
            {
                IsInAttackRange = true;
                AlignToGround(ref currentPos);
                transform.position = currentPos;
                return;
            }

            // Step slightly inside attackRange so float32 rounding never leaves the enemy stuck just outside.
            const float stopMargin = 0.02f;
            float distance = Mathf.Sqrt(sqrDist);
            float targetDistance = Mathf.Max(0f, attackRange - stopMargin);
            float speedMultiplier = statusEffects != null ? statusEffects.MoveSpeedMultiplier : 1f;
            float maxStep = enemyUnit.Stats.moveSpeed * speedMultiplier * Time.deltaTime;
            float remainingToStop = Mathf.Max(0f, distance - targetDistance);
            float step = Mathf.Min(maxStep, remainingToStop);
            if (step > 0f)
            {
                currentPos += (toTarget / distance) * step;
            }

            Vector3 postMoveToTarget = target.position - currentPos;
            postMoveToTarget.y = 0f;
            IsInAttackRange = postMoveToTarget.sqrMagnitude <= attackRange * attackRange;

            AlignToGround(ref currentPos);
            transform.position = currentPos;
        }

        private void AlignToGround(ref Vector3 position)
        {
            if (!snapToGround)
            {
                return;
            }

            Vector3 rayOrigin = position + Vector3.up * 1.5f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 4f, groundMask, QueryTriggerInteraction.Ignore))
            {
                position.y = hit.point.y;
            }
        }
    }
}
