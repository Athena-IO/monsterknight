using MonsterKnight.Core;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Ranged enemy AI that maintains 6-10m spacing, climbs stairs / navigates around platforms
    /// via NavMesh when out of range or sightline is blocked, plays a 0.6s fireball telegraph,
    /// then launches Projectile_Fireball.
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
        private readonly EnemyNavigationHelper _nav = new EnemyNavigationHelper();

        private void Awake()
        {
            if (enemyUnit == null) enemyUnit = GetComponent<EnemyUnit>();
            if (statusEffects == null) statusEffects = GetComponent<StatusEffectReceiver>();
            _capsuleCollider = GetComponent<CapsuleCollider>();
            EnsureChargeLight();
            SetChargeOrbVisible(false);
        }

        private void OnDisable()
        {
            CancelTelegraph();
            _nav.Reset();
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target == null)
            {
                _nav.Reset();
            }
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

            bool hasLos = HasClearLineOfSight();
            UpdateSpacingAndFacing(hasLos);

            Vector3 flatToTarget = target.position - transform.position;
            flatToTarget.y = 0f;
            float dist = flatToTarget.magnitude;
            float maxShootDist = ResolveMaxShootDistance();

            if (_cooldownTimer <= 0f && dist <= maxShootDist + 0.25f && hasLos)
            {
                BeginTelegraph();
            }
        }

        private void UpdateSpacingAndFacing(bool hasLineOfSight)
        {
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            if (dist < 0.001f)
            {
                return;
            }

            Vector3 directDir = toTarget / dist;
            float baseSpeed = enemyUnit != null && enemyUnit.Stats != null ? enemyUnit.Stats.moveSpeed : fallbackMoveSpeed;
            float moveSpeed = baseSpeed * (statusEffects != null ? statusEffects.MoveSpeedMultiplier : 1f);
            float maxDist = ResolveMaxShootDistance();
            float minDist = ResolveMinShootDistance(maxDist);

            Vector3 nextPos = transform.position;
            Vector3 faceDir = directDir;

            // Advance along elevation graph (up stairs/around platforms, or drop off nearest edge) if too far OR blocked.
            if (dist > maxDist || !hasLineOfSight)
            {
                Vector3 navDir = _nav.ComputeMoveDirection(transform, target, obstacleMask);
                if (navDir.sqrMagnitude > 0.001f)
                {
                    faceDir = navDir;
                    nextPos = _nav.MoveWithObstacles(
                        transform,
                        target,
                        _capsuleCollider,
                        nextPos,
                        navDir * (moveSpeed * Time.deltaTime),
                        obstacleMask,
                        groundMask,
                        wallSkinWidth,
                        0.42f,
                        2.1f);
                }
            }
            else if (dist < minDist)
            {
                nextPos = _nav.MoveWithObstacles(
                    transform,
                    target,
                    _capsuleCollider,
                    nextPos,
                    -directDir * (moveSpeed * retreatSpeedMultiplier * Time.deltaTime),
                    obstacleMask,
                    groundMask,
                    wallSkinWidth,
                    0.42f,
                    2.1f);
            }

            Quaternion lookRot = Quaternion.LookRotation(faceDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, turnSpeed * Time.deltaTime);

            if (snapToGround)
            {
                _nav.AlignToGround(transform, target, ref nextPos, groundMask);
            }

            transform.position = nextPos;
        }

        private bool HasClearLineOfSight()
        {
            if (target == null) return false;

            Vector3 origin = fireMuzzle != null
                ? fireMuzzle.position
                : transform.position + Vector3.up * 1.35f;
            Vector3 aimPoint = target.position + Vector3.up * targetAimHeightOffset;
            Vector3 diff = aimPoint - origin;
            float len = diff.magnitude;
            if (len < 0.25f) return true;

            if (Physics.Raycast(origin, diff / len, out RaycastHit hit, len, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                Transform hitRoot = hit.collider.transform.root;
                if (hitRoot == target.root || hitRoot == transform.root)
                {
                    return true;
                }

                if (hit.collider.GetComponentInParent<EnemyUnit>() != null || hit.collider.GetComponentInParent<HorsemanMount>() != null)
                {
                    return true;
                }

                return false;
            }

            return true;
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

            Vector3 shootDir = _lockedAimPoint - spawnPos;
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
            if (chargeOrbVisual == null) return;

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
            Vector3 nextPos = _nav.MoveWithObstacles(
                transform,
                target,
                _capsuleCollider,
                transform.position,
                -dir * (moveSpeed * retreatSpeedMultiplier * Time.deltaTime),
                obstacleMask,
                groundMask,
                wallSkinWidth,
                0.42f,
                2.1f);

            if (snapToGround)
            {
                _nav.AlignToGround(transform, target, ref nextPos, groundMask);
            }

            transform.position = nextPos;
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
