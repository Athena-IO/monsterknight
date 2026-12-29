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
                nextPos += dir * (moveSpeed * Time.deltaTime);
            }
            else if (dist < minDist)
            {
                nextPos -= dir * (moveSpeed * retreatSpeedMultiplier * Time.deltaTime);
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
            Vector3 nextPos = transform.position - dir * (moveSpeed * retreatSpeedMultiplier * Time.deltaTime);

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
