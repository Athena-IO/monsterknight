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

        [Header("Ground Alignment & Wall Collision")]
        [Tooltip("Keeps the enemy's feet flush on the arena floor even if spawned slightly above Y=0.")]
        [SerializeField] private bool snapToGround = true;
        [SerializeField] private LayerMask groundMask = ~(1 << 6);
        [Tooltip("Blocks enemy movement through solid walls and obstacles.")]
        [SerializeField] private LayerMask obstacleMask = ~(1 << 6);
        [SerializeField, Min(0.01f)] private float wallSkinWidth = 0.08f;

        private CapsuleCollider _capsuleCollider;
        private readonly RaycastHit[] _wallCastHits = new RaycastHit[12];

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

            _capsuleCollider = GetComponent<CapsuleCollider>();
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
                Vector3 moveDelta = (toTarget / distance) * step;
                currentPos = MoveWithWallCollision(currentPos, moveDelta);
            }

            Vector3 postMoveToTarget = target.position - currentPos;
            postMoveToTarget.y = 0f;
            IsInAttackRange = postMoveToTarget.sqrMagnitude <= attackRange * attackRange;

            AlignToGround(ref currentPos);
            transform.position = currentPos;
        }

        private Vector3 MoveWithWallCollision(Vector3 startPos, Vector3 desiredDelta)
        {
            desiredDelta.y = 0f;
            float dist = desiredDelta.magnitude;
            if (dist < 0.0001f)
            {
                return startPos;
            }

            Vector3 dir = desiredDelta / dist;
            if (!TryCastWall(startPos, dir, dist, out RaycastHit firstHit))
            {
                return startPos + desiredDelta;
            }

            float safeDist = Mathf.Max(0f, firstHit.distance - wallSkinWidth);
            Vector3 posAfterFirst = startPos + dir * safeDist;
            float remaining = dist - safeDist;
            if (remaining <= 0.0001f)
            {
                return posAfterFirst;
            }

            Vector3 wallNormal = firstHit.normal;
            wallNormal.y = 0f;
            if (wallNormal.sqrMagnitude < 0.0001f)
            {
                return posAfterFirst;
            }

            wallNormal.Normalize();
            Vector3 slideDelta = Vector3.ProjectOnPlane(dir * remaining, wallNormal);
            slideDelta.y = 0f;
            float slideDist = slideDelta.magnitude;
            if (slideDist < 0.0001f)
            {
                return posAfterFirst;
            }

            Vector3 slideDir = slideDelta / slideDist;
            if (!TryCastWall(posAfterFirst, slideDir, slideDist, out RaycastHit slideHit))
            {
                return posAfterFirst + slideDelta;
            }

            float safeSlide = Mathf.Max(0f, slideHit.distance - wallSkinWidth);
            return posAfterFirst + slideDir * safeSlide;
        }

        private bool TryCastWall(Vector3 origin, Vector3 direction, float distance, out RaycastHit closestWallHit)
        {
            float radius = _capsuleCollider != null ? Mathf.Max(0.2f, _capsuleCollider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z)) : 0.45f;
            float height = _capsuleCollider != null ? Mathf.Max(radius * 2f + 0.2f, _capsuleCollider.height * transform.lossyScale.y) : 2.0f;
            float bottomY = origin.y + radius + 0.25f; // Above floor/small steps so ground never blocks movement.
            float topY = Mathf.Max(bottomY + 0.05f, origin.y + height - radius);

            Vector3 p1 = new Vector3(origin.x, bottomY, origin.z);
            Vector3 p2 = new Vector3(origin.x, topY, origin.z);

            int hitCount = Physics.CapsuleCastNonAlloc(
                p1,
                p2,
                radius,
                direction,
                _wallCastHits,
                distance + wallSkinWidth,
                obstacleMask,
                QueryTriggerInteraction.Ignore);

            bool found = false;
            float bestDist = float.MaxValue;
            closestWallHit = default;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _wallCastHits[i];
                if (hit.collider == null || hit.collider.isTrigger)
                {
                    continue;
                }

                // Skip floor/ramps; only collide against solid wall/pillar faces.
                if (Mathf.Abs(hit.normal.y) > 0.65f)
                {
                    continue;
                }

                Transform hitRoot = hit.collider.transform.root;
                if (hitRoot == transform.root || (target != null && hitRoot == target.root))
                {
                    continue;
                }

                if (hit.collider.GetComponentInParent<EnemyUnit>() != null || hit.collider.GetComponentInParent<HorsemanMount>() != null)
                {
                    continue;
                }

                if (hit.distance < bestDist)
                {
                    bestDist = hit.distance;
                    closestWallHit = hit;
                    found = true;
                }
            }

            return found;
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
