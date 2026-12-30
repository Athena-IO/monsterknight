using MonsterKnight.Core;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Moves the enemy across the arena toward a target transform (routing around platform walls
    /// and up stairs via NavMesh + physical step-up) and stops cleanly at <see cref="EnemyStats.attackRange"/>
    /// when within vertical attack reach.
    /// </summary>
    public class EnemyChaseAI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyUnit enemyUnit;
        [SerializeField] private Transform target;
        [SerializeField] private StatusEffectReceiver statusEffects;

        [Header("Movement Tuning")]
        [SerializeField, Min(1f)] private float turnSpeed = 12f;
        [SerializeField, Min(0.5f)] private float maxVerticalAttackDelta = 2.2f;

        [Header("Ground Alignment & Wall Collision")]
        [Tooltip("Keeps the enemy's feet flush on the arena floor/stairs even if spawned slightly above Y=0.")]
        [SerializeField] private bool snapToGround = true;
        [SerializeField] private LayerMask groundMask = ~(1 << 6);
        [Tooltip("Blocks enemy movement through solid walls and obstacles.")]
        [SerializeField] private LayerMask obstacleMask = ~(1 << 6);
        [SerializeField, Min(0.01f)] private float wallSkinWidth = 0.08f;

        private CapsuleCollider _capsuleCollider;
        private readonly EnemyNavigationHelper _nav = new EnemyNavigationHelper();

        /// <summary>
        /// Current chase target transform.
        /// </summary>
        public Transform Target => target;

        /// <summary>
        /// True when the enemy is alive, has a target, and is within <see cref="EnemyStats.attackRange"/> on XZ and vertical reach.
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

            _capsuleCollider = GetComponent<CapsuleCollider>();
        }

        private void OnDisable()
        {
            IsInAttackRange = false;
            _nav.Reset();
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
                _nav.Reset();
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
            float verticalDelta = Mathf.Abs(toTarget.y);
            toTarget.y = 0f;

            float sqrDist = toTarget.sqrMagnitude;
            float attackRange = enemyUnit.Stats.attackRange;
            bool inHorizontalRange = sqrDist <= attackRange * attackRange;
            bool inVerticalRange = verticalDelta <= maxVerticalAttackDelta;

            if (inHorizontalRange && inVerticalRange)
            {
                if (sqrDist > 0.0001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
                }

                IsInAttackRange = true;
                if (snapToGround)
                {
                    _nav.AlignToGround(transform, target, ref currentPos, groundMask);
                }
                transform.position = currentPos;
                return;
            }

            // Route along elevation graph (around platforms & up stairs, or drop off nearest ledge).
            Vector3 steerDir = _nav.ComputeMoveDirection(transform, target, obstacleMask);
            if (steerDir.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(steerDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }

            const float stopMargin = 0.02f;
            float speedMultiplier = statusEffects != null ? statusEffects.MoveSpeedMultiplier : 1f;
            float maxStep = enemyUnit.Stats.moveSpeed * speedMultiplier * Time.deltaTime;
            float step = maxStep;

            if (inVerticalRange)
            {
                float distance = Mathf.Sqrt(sqrDist);
                float targetDistance = Mathf.Max(0f, attackRange - stopMargin);
                float remainingToStop = Mathf.Max(0f, distance - targetDistance);
                step = Mathf.Min(maxStep, remainingToStop);
            }

            if (step > 0f && steerDir.sqrMagnitude > 0.0001f)
            {
                Vector3 moveDelta = steerDir * step;
                currentPos = _nav.MoveWithObstacles(
                    transform,
                    target,
                    _capsuleCollider,
                    currentPos,
                    moveDelta,
                    obstacleMask,
                    groundMask,
                    wallSkinWidth,
                    0.45f,
                    2.0f);
            }

            Vector3 postMoveToTarget = target.position - currentPos;
            float postVerticalDelta = Mathf.Abs(postMoveToTarget.y);
            postMoveToTarget.y = 0f;
            IsInAttackRange = postMoveToTarget.sqrMagnitude <= attackRange * attackRange && postVerticalDelta <= maxVerticalAttackDelta;

            if (snapToGround)
            {
                _nav.AlignToGround(transform, target, ref currentPos, groundMask);
            }

            transform.position = currentPos;
        }
    }
}
