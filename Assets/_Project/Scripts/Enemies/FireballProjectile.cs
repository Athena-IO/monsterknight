using MonsterKnight.Core;
using MonsterKnight.Combat;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Glowing ranged fireball projectile (~9 m/s, 4s lifetime).
    /// Destroys on walls/obstacles, deals one-time IDamageable impact (excluding owner),
    /// and supports Deflect(newDir, newOwner) manually or via Perfect Parry.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class FireballProjectile : MonoBehaviour
    {
        [Header("Movement & Lifetime")]
        [SerializeField, Min(0.5f)] private float speed = 9f;
        [SerializeField, Min(0.2f)] private float lifetime = 4f;
        [SerializeField, Min(0.05f)] private float hitRadius = 0.25f;

        [Header("Damage & Deflect")]
        [SerializeField, Min(0f)] private float damage = 14f;
        [SerializeField, Min(1f)] private float deflectSpeedMultiplier = 1.35f;
        [SerializeField, Min(1f)] private float deflectDamageMultiplier = 1.5f;
        [SerializeField] private LayerMask hitLayers = ~0;

        [Header("VFX")]
        [SerializeField] private GameObject impactVfxPrefab;

        public bool IsDeflected => _isDeflected;
        public bool HasImpacted => _hasHit;
        public Vector3 CurrentDirection => _direction;
        public Transform OwnerRoot => _ownerRoot;

        private Vector3 _direction = Vector3.forward;
        private float _currentSpeed;
        private float _currentDamage;
        private float _age;
        private Transform _ownerRoot;
        private bool _isLaunched;
        private bool _isDeflected;
        private bool _firedByEnemy;
        private bool _hasHit;

        private void Awake()
        {
            _currentSpeed = speed;
            _currentDamage = damage;
            if (transform.forward.sqrMagnitude > 0.0001f)
            {
                _direction = transform.forward.normalized;
            }
        }

        /// <summary>
        /// Initializes direction, speed, damage, and shooter root so the projectile does not hit its own caster.
        /// </summary>
        public void Launch(Vector3 direction, float projectileDamage, float projectileSpeed = -1f, Transform owner = null)
        {
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward.normalized;
            _currentDamage = Mathf.Max(0f, projectileDamage);
            _currentSpeed = projectileSpeed > 0f ? projectileSpeed : speed;
            _ownerRoot = owner != null ? owner.root : null;
            _firedByEnemy = owner != null &&
                (owner.GetComponentInParent<EnemyUnit>() != null || owner.GetComponentInParent<HorsemanMount>() != null);
            _age = 0f;
            _hasHit = false;
            _isDeflected = false;
            _isLaunched = true;

            transform.rotation = Quaternion.LookRotation(_direction);
        }

        /// <summary>
        /// Reverses/redirects the fireball (e.g. on Perfect Parry) toward <paramref name="newDir"/>
        /// under <paramref name="newOwner"/> so it can damage enemies instead of the player.
        /// </summary>
        public void Deflect(Vector3 newDir, Transform newOwner)
        {
            if (_hasHit)
            {
                return;
            }

            _direction = newDir.sqrMagnitude > 0.0001f ? newDir.normalized : -_direction;
            _ownerRoot = newOwner != null ? newOwner.root : null;
            _age = 0f;
            _isLaunched = true;

            if (!_isDeflected)
            {
                _isDeflected = true;
                _currentSpeed = Mathf.Max(_currentSpeed, speed) * deflectSpeedMultiplier;
                _currentDamage *= deflectDamageMultiplier;
            }

            transform.rotation = Quaternion.LookRotation(_direction);
            FloatingTextPopup.Spawn("PARRY!", transform.position + Vector3.up * 0.4f, new Color(1f, 0.85f, 0.15f, 1f), 1.35f);
            Debug.Log($"[FireballProjectile] Deflected! NewDir={_direction}, NewOwner={(_ownerRoot != null ? _ownerRoot.name : "None")}", this);
        }

        private void Update()
        {
            if (_hasHit)
            {
                return;
            }

            if (!_isLaunched)
            {
                _direction = transform.forward.sqrMagnitude > 0.0001f ? transform.forward.normalized : Vector3.forward;
                _currentSpeed = speed;
                _currentDamage = damage;
                _isLaunched = true;
            }

            _age += Time.deltaTime;
            if (_age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            float step = _currentSpeed * Time.deltaTime;
            if (step > 0f && Physics.SphereCast(transform.position, hitRadius, _direction, out RaycastHit hit, step, hitLayers, QueryTriggerInteraction.Ignore))
            {
                if (!ShouldIgnoreCollider(hit.collider))
                {
                    transform.position = hit.point;
                    HandleCollision(hit.collider, hit.point);
                    return;
                }
            }

            transform.position += _direction * step;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_hasHit || other == null || other.isTrigger)
            {
                return;
            }

            if (ShouldIgnoreCollider(other))
            {
                return;
            }

            Vector3 hitPoint = other.ClosestPoint(transform.position);
            HandleCollision(other, hitPoint);
        }

        private bool ShouldIgnoreCollider(Collider col)
        {
            if (col == null)
            {
                return true;
            }

            if (_ownerRoot != null && col.transform.root == _ownerRoot)
            {
                return true;
            }

            // Enemy-fired fireballs pass through allied enemies unless deflected back by the player.
            if (!_isDeflected && _firedByEnemy &&
                (col.GetComponentInParent<EnemyUnit>() != null || col.GetComponentInParent<HorsemanMount>() != null))
            {
                return true;
            }

            return false;
        }

        private void HandleCollision(Collider col, Vector3 hitPoint)
        {
            if (_hasHit || col == null)
            {
                return;
            }

            PlayerBlockParry blockParry = col.GetComponentInParent<PlayerBlockParry>();
            if (blockParry != null)
            {
                float evaluated = blockParry.EvaluateIncomingDamage(_currentDamage, out bool wasParried, out _);
                if (wasParried)
                {
                    Vector3 deflectDir = ResolveParryDeflectDirection(blockParry.transform);
                    Deflect(deflectDir, blockParry.transform.root);
                    return;
                }

                _hasHit = true;
                IDamageable parryTarget = col.GetComponentInParent<IDamageable>();
                if (parryTarget != null && parryTarget.IsAlive && evaluated > 0f)
                {
                    parryTarget.TakeDamage(evaluated, hitPoint);
                    Debug.Log($"[FireballProjectile] Hit {col.name} (Blocked={evaluated:0.0} dmg).", this);
                }

                VfxAutoDestroy.Spawn(impactVfxPrefab, hitPoint, Quaternion.identity, 1.0f);
                Destroy(gameObject);
                return;
            }

            _hasHit = true;
            IDamageable damageable = col.GetComponentInParent<IDamageable>();
            if (damageable != null && damageable.IsAlive && _currentDamage > 0f)
            {
                damageable.TakeDamage(_currentDamage, hitPoint);
                Debug.Log($"[FireballProjectile] Hit {col.name} for {_currentDamage:0.0} dmg (Deflected={_isDeflected}).", this);
            }
            else
            {
                Debug.Log($"[FireballProjectile] Destroyed on obstacle '{col.name}'.", this);
            }

            VfxAutoDestroy.Spawn(impactVfxPrefab, hitPoint, Quaternion.identity, 1.0f);
            Destroy(gameObject);
        }

        private Vector3 ResolveParryDeflectDirection(Transform defenderTransform)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                return cam.transform.forward;
            }

            if (defenderTransform != null)
            {
                return defenderTransform.forward;
            }

            return -_direction;
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Launch Forward")]
        private void DebugLaunchForward()
        {
            Launch(transform.forward, damage, speed, null);
        }

        [ContextMenu("Test/AC: Deflect Reverse")]
        private void DebugDeflectReverse()
        {
            Deflect(-_direction, null);
        }
#endif
    }
}
