using MonsterKnight.Core;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Ranged enemy AI that maintains 6-10m spacing, plays a clear 0.6s glowing fireball charge telegraph
    /// toward a locked target point (fairly dodgeable via Dash), then launches Projectile_Fireball.
    /// </summary>
    public class EnemyRangedAI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyUnit enemyUnit;
        [SerializeField] private Transform target;
        [SerializeField] private StatusEffectReceiver statusEffects;
        [SerializeField] private FireballProjectile fireballPrefab;
        [SerializeField] private Transform fireMuzzle;
        [SerializeField] private GameObject chargeOrbVisual;

        [Header("Ranged Spacing & Movement")]
        [SerializeField, Min(1f)] private float minPreferredDistance = 6f;
        [SerializeField, Min(2f)] private float maxPreferredDistance = 10f;
        [SerializeField, Min(0.1f)] private float fallbackMoveSpeed = 3.2f;
        [SerializeField, Min(0.1f)] private float retreatSpeedMultiplier = 0.85f;
        [SerializeField, Min(0.1f)] private float turnSpeed = 12f;
        [SerializeField] private bool snapToGround = true;
        [SerializeField] private LayerMask groundMask = ~(1 << 6);
        [SerializeField] private LayerMask obstacleMask = ~(1 << 6);
        [SerializeField, Min(0.01f)] private float wallSkinWidth = 0.08f;

        [Header("Fireball Telegraph & Pacing")]
        [SerializeField, Min(0.1f)] private float telegraphDuration = 0.6f;
        [SerializeField, Min(0.1f)] private float fallbackFireCooldown = 2.2f;
        [SerializeField, Min(0.5f)] private float projectileSpeed = 9f;
        [SerializeField, Min(0f)] private float fallbackDamage = 14f;
        [SerializeField] private bool kiteWhileTelegraphing = true;
        [SerializeField] private float targetAimHeightOffset = 1.0f;
        [SerializeField] private Vector3 chargeOrbStartScale = new Vector3(0.1f, 0.1f, 0.1f);
        [SerializeField] private Vector3 chargeOrbMaxScale = new Vector3(0.52f, 0.52f, 0.52f);

        public Transform Target => target;
        public bool IsTelegraphing => _isTelegraphing;

        private bool _isTelegraphing;
        private float _telegraphTimer;
        private float _cooldownTimer;
        private Vector3 _lockedAimPoint;
        private Light _chargeLight;
        private CapsuleCollider _capsuleCollider;
        private readonly RaycastHit[] _wallCastHits = new RaycastHit[12];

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
            EnsureChargeLight();
            SetChargeOrbVisible(false);
        }

        private void OnDisable()
        {
            CancelTelegraph();
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        private void Update()
        {
            if (enemyUnit != null && !enemyUnit.IsAlive)
            {
                CancelTelegraph();
                return;
            }

            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= Time.deltaTime;
            }

            if (target == null)
            {
                CancelTelegraph();
                return;
            }

            if (_isTelegraphing)
            {
                if (kiteWhileTelegraphing)
                {
                    UpdateRetreatOnlyWhileCharging();
                }

                UpdateTelegraph();
                return;
            }

            UpdateSpacingAndFacing();

            Vector3 flatToTarget = target.position - transform.position;
            flatToTarget.y = 0f;
            float dist = flatToTarget.magnitude;
            float maxShootDist = ResolveMaxShootDistance();

            if (_cooldownTimer <= 0f && dist <= maxShootDist + 0.25f)
            {
                BeginTelegraph();
            }
        }

        private void UpdateSpacingAndFacing()
        {
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            if (dist < 0.001f)
            {
                return;
            }

            Vector3 dir = toTarget / dist;
            Quaternion lookRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, turnSpeed * Time.deltaTime);

            float baseSpeed = enemyUnit != null && enemyUnit.Stats != null ? enemyUnit.Stats.moveSpeed : fallbackMoveSpeed;
            float moveSpeed = baseSpeed * (statusEffects != null ? statusEffects.MoveSpeedMultiplier : 1f);
            float maxDist = ResolveMaxShootDistance();
            float minDist = Mathf.Min(minPreferredDistance, maxDist - 0.5f);

            Vector3 nextPos = transform.position;
            if (dist > maxDist)
            {
                nextPos = MoveWithWallCollision(nextPos, dir * (moveSpeed * Time.deltaTime));
            }
            else if (dist < minDist)
            {
                nextPos = MoveWithWallCollision(nextPos, -dir * (moveSpeed * retreatSpeedMultiplier * Time.deltaTime));
            }

            if (snapToGround)
            {
                Vector3 rayOrigin = new Vector3(nextPos.x, nextPos.y + 1.5f, nextPos.z);
                if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 5f, groundMask, QueryTriggerInteraction.Ignore))
                {
                    nextPos.y = hit.point.y;
                }
            }

            transform.position = nextPos;
        }

        private void BeginTelegraph()
        {
            _isTelegraphing = true;
            _telegraphTimer = 0f;
            _lockedAimPoint = target.position + Vector3.up * targetAimHeightOffset;

            Vector3 flatAim = _lockedAimPoint - transform.position;
            flatAim.y = 0f;
            if (flatAim.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(flatAim.normalized);
            }

            SetChargeOrbVisible(true);
            UpdateChargeOrbScale(0f);
        }

        private void UpdateTelegraph()
        {
            _telegraphTimer += Time.deltaTime;
            float t = telegraphDuration > 0f ? Mathf.Clamp01(_telegraphTimer / telegraphDuration) : 1f;
            UpdateChargeOrbScale(t);

            if (_telegraphTimer >= telegraphDuration)
            {
                FireAtLockedPoint();
                CancelTelegraph();
                float cooldown = enemyUnit != null && enemyUnit.Stats != null
                    ? Mathf.Max(0.4f, enemyUnit.Stats.AttackInterval - telegraphDuration)
                    : fallbackFireCooldown;
                _cooldownTimer = cooldown;
            }
        }

        private void FireAtLockedPoint()
        {
            if (fireballPrefab == null)
            {
                Debug.LogWarning("[EnemyRangedAI] Cannot fire: fireballPrefab is not assigned.", this);
                return;
            }

            Vector3 spawnPos = fireMuzzle != null
                ? fireMuzzle.position
                : transform.position + Vector3.up * 1.35f + transform.forward * 0.7f;

            Vector3 shootDir = (_lockedAimPoint - spawnPos);
            if (shootDir.sqrMagnitude < 0.001f)
            {
                shootDir = transform.forward;
            }
            shootDir.Normalize();

            float dmg = enemyUnit != null && enemyUnit.Stats != null ? enemyUnit.Stats.attackDamage : fallbackDamage;
            FireballProjectile proj = Instantiate(fireballPrefab, spawnPos, Quaternion.LookRotation(shootDir));
            proj.Launch(shootDir, dmg, projectileSpeed, transform);
        }

        private void CancelTelegraph()
        {
            _isTelegraphing = false;
            _telegraphTimer = 0f;
            SetChargeOrbVisible(false);
        }

        private void SetChargeOrbVisible(bool visible)
        {
            if (chargeOrbVisual != null)
            {
                chargeOrbVisual.SetActive(visible);
            }
        }

        private void UpdateChargeOrbScale(float t)
        {
            if (chargeOrbVisual != null)
            {
                float pulse = 1f + 0.08f * Mathf.Sin(t * 24f);
                chargeOrbVisual.transform.localScale = Vector3.Lerp(chargeOrbStartScale, chargeOrbMaxScale, t) * pulse;
            }

            if (_chargeLight != null)
            {
                _chargeLight.intensity = Mathf.Lerp(0.6f, 3.4f, t);
            }
        }

        private void EnsureChargeLight()
        {
            if (chargeOrbVisual == null)
                return;

            _chargeLight = chargeOrbVisual.GetComponentInChildren<Light>(true);
            if (_chargeLight == null)
            {
                GameObject lightGo = new GameObject("ChargeTelegraphLight");
                lightGo.transform.SetParent(chargeOrbVisual.transform, false);
                _chargeLight = lightGo.AddComponent<Light>();
                _chargeLight.type = LightType.Point;
                _chargeLight.color = new Color(1f, 0.45f, 0.08f, 1f);
                _chargeLight.range = 3.2f;
                _chargeLight.intensity = 0.6f;
                _chargeLight.shadows = LightShadows.None;
            }
        }

        private void UpdateRetreatOnlyWhileCharging()
        {
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            if (dist < 0.001f)
            {
                return;
            }

            float maxDist = ResolveMaxShootDistance();
            float minDist = ResolveMinShootDistance(maxDist);
            if (dist >= minDist)
            {
                return;
            }

            Vector3 dir = toTarget / dist;
            float baseSpeed = enemyUnit != null && enemyUnit.Stats != null ? enemyUnit.Stats.moveSpeed : fallbackMoveSpeed;
            float moveSpeed = baseSpeed * (statusEffects != null ? statusEffects.MoveSpeedMultiplier : 1f);
            Vector3 nextPos = MoveWithWallCollision(transform.position, -dir * (moveSpeed * retreatSpeedMultiplier * Time.deltaTime));

            if (snapToGround)
            {
                Vector3 rayOrigin = new Vector3(nextPos.x, nextPos.y + 1.5f, nextPos.z);
                if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 5f, groundMask, QueryTriggerInteraction.Ignore))
                {
                    nextPos.y = hit.point.y;
                }
            }

            transform.position = nextPos;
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
            float radius = _capsuleCollider != null ? Mathf.Max(0.2f, _capsuleCollider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z)) : 0.42f;
            float height = _capsuleCollider != null ? Mathf.Max(radius * 2f + 0.2f, _capsuleCollider.height * transform.lossyScale.y) : 2.1f;
            float bottomY = origin.y + radius + 0.25f;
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

        private float ResolveMaxShootDistance()
        {
            if (enemyUnit != null && enemyUnit.Stats != null && enemyUnit.Stats.attackRange >= minPreferredDistance)
            {
                return enemyUnit.Stats.attackRange;
            }

            return maxPreferredDistance;
        }

        private float ResolveMinShootDistance(float maxShootDist)
        {
            return Mathf.Min(minPreferredDistance, maxShootDist - 0.5f);
        }
    }
}
