using System.Collections.Generic;
using MonsterKnight.Combat;
using MonsterKnight.Enemies;
using UnityEngine;

namespace MonsterKnight.Economy
{
    /// <summary>
    /// Collects a Classic Green Monster can when an object carrying <see cref="CurrencyWallet"/>
    /// enters its trigger (or enters the optional short magnet radius).
    /// Prevents double-collection and ignores enemies/walls without a wallet.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CanPickupCollector : MonoBehaviour
    {
        public static readonly List<CanPickupCollector> ActivePickups = new List<CanPickupCollector>();
        private static readonly Collider[] OverlapBuffer = new Collider[64];

        [Header("Reward")]
        [SerializeField, Min(1)] private int canValue = 1;

        [Header("VFX")]
        [SerializeField] private GameObject pickupVfxPrefab;

        [Header("Magnet Pull (Set Radius to 0 to Disable)")]
        [SerializeField, Min(0f)] private float magnetRadius = 2.5f;
        [SerializeField, Min(0.1f)] private float magnetSpeed = 10f;
        [SerializeField] private float magnetTargetYOffset = 0.6f;
        [SerializeField, Min(0.1f)] private float magnetCollectDistance = 0.75f;
        [SerializeField] private LayerMask collectorLayers = ~0;

        private Collider _triggerCollider;
        private bool _collected;

        public int CanValue => canValue;
        public float MagnetRadius => magnetRadius;

        private void Awake()
        {
            _triggerCollider = GetComponent<Collider>();
            if (_triggerCollider != null && !_triggerCollider.isTrigger)
            {
                _triggerCollider.isTrigger = true;
            }
        }

        private void OnEnable()
        {
            _collected = false;
            if (!ActivePickups.Contains(this))
            {
                ActivePickups.Add(this);
            }

            if (_triggerCollider != null)
            {
                _triggerCollider.enabled = true;
            }
        }

        private void OnDisable()
        {
            ActivePickups.Remove(this);
        }

        private void Update()
        {
            if (_collected || magnetRadius <= 0f)
            {
                return;
            }

            CurrencyWallet targetWallet = FindClosestWalletInRange(out Vector3 targetPoint);
            if (targetWallet == null)
            {
                return;
            }

            Vector3 nextPos = Vector3.MoveTowards(transform.position, targetPoint, magnetSpeed * Time.deltaTime);
            transform.position = nextPos;

            if (Vector3.SqrMagnitude(targetPoint - nextPos) <= magnetCollectDistance * magnetCollectDistance)
            {
                Collect(targetWallet);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected || other == null)
            {
                return;
            }

            CurrencyWallet wallet = ResolveEligibleWallet(other);
            if (wallet != null)
            {
                Collect(wallet);
            }
        }

        private CurrencyWallet FindClosestWalletInRange(out Vector3 closestTargetPoint)
        {
            closestTargetPoint = Vector3.zero;
            int hitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                magnetRadius,
                OverlapBuffer,
                collectorLayers,
                QueryTriggerInteraction.Ignore);

            CurrencyWallet bestWallet = null;
            float bestSqrDist = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider candidate = OverlapBuffer[i];
                if (candidate == null || candidate == _triggerCollider)
                {
                    continue;
                }

                CurrencyWallet wallet = ResolveEligibleWallet(candidate);
                if (wallet == null)
                {
                    continue;
                }

                Vector3 targetPoint = wallet.transform.position + Vector3.up * magnetTargetYOffset;
                float sqrDist = Vector3.SqrMagnitude(targetPoint - transform.position);
                if (sqrDist < bestSqrDist)
                {
                    bestSqrDist = sqrDist;
                    bestWallet = wallet;
                    closestTargetPoint = targetPoint;
                }
            }

            return bestWallet;
        }

        private static CurrencyWallet ResolveEligibleWallet(Collider other)
        {
            CurrencyWallet wallet = other.GetComponent<CurrencyWallet>() ?? other.GetComponentInParent<CurrencyWallet>();
            if (wallet == null)
            {
                return null;
            }

            // Dead players in Second Wind should not vacuum or collect cans until respawned.
            if (wallet.TryGetComponent(out HealthComponent health) && !health.IsAlive)
            {
                return null;
            }

            return wallet;
        }

        private void Collect(CurrencyWallet wallet)
        {
            if (_collected || wallet == null)
            {
                return;
            }

            _collected = true;
            if (_triggerCollider != null)
            {
                _triggerCollider.enabled = false;
            }

            wallet.Add(canValue);
            VfxAutoDestroy.Spawn(pickupVfxPrefab, transform.position, Quaternion.identity, 1.2f);
            Destroy(gameObject);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (magnetRadius <= 0f)
            {
                return;
            }

            Gizmos.color = new Color(0.22f, 1f, 0.08f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, magnetRadius);
        }
#endif
    }
}
