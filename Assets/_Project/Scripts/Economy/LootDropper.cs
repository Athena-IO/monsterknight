using MonsterKnight.Combat;
using MonsterKnight.Enemies;
using UnityEngine;

namespace MonsterKnight.Economy
{
    /// <summary>
    /// Spawns Classic Green Monster can pickups when an enemy dies (or via manual DropLoot call).
    /// Reads drop count from <see cref="EnemyStats"/> without hardcoding reward values.
    /// </summary>
    public class LootDropper : MonoBehaviour
    {
        [Header("Loot Configuration")]
        [SerializeField]
        private EnemyStats enemyStats;

        [SerializeField]
        private GameObject canPickupPrefab;

        [Header("Spawn Layout")]
        [SerializeField, Min(0f)]
        private float dropHeightOffset = 0.6f;

        [SerializeField, Min(0f)]
        private float scatterRadius = 0.6f;

        [Header("Lifecycle")]
        [SerializeField]
        private bool autoSubscribeToHealth = true;

        private HealthComponent _health;
        private bool _hasDropped;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
        }

        private void OnEnable()
        {
            _hasDropped = false;

            if (autoSubscribeToHealth && _health != null)
            {
                _health.OnDied += DropLoot;
            }
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.OnDied -= DropLoot;
            }
        }

        /// <summary>
        /// Assigns or updates the <see cref="EnemyStats"/> profile at runtime (e.g., from WaveSpawner).
        /// </summary>
        public void SetStats(EnemyStats stats)
        {
            enemyStats = stats;
        }

        /// <summary>
        /// Clears drop lock state if an enemy instance is reused or reset.
        /// </summary>
        public void ResetDropper()
        {
            _hasDropped = false;
        }

        /// <summary>
        /// Spawns Classic Green can pickups at this object's position according to <see cref="EnemyStats.classicCanDrops"/>.
        /// </summary>
        public void DropLoot()
        {
            if (_hasDropped)
            {
                return;
            }

            if (enemyStats == null || canPickupPrefab == null)
            {
                Debug.LogWarning("[LootDropper] Missing EnemyStats or CanPickupPrefab reference.", this);
                return;
            }

            int count = enemyStats.classicCanDrops;
            if (count <= 0)
            {
                _hasDropped = true;
                return;
            }

            _hasDropped = true;
            Vector3 basePosition = transform.position + Vector3.up * dropHeightOffset;

            for (int i = 0; i < count; i++)
            {
                Vector3 offset = Vector3.zero;
                if (count > 1 && scatterRadius > 0f)
                {
                    float angle = (i / (float)count) * Mathf.PI * 2f;
                    offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * scatterRadius;
                }

                Instantiate(canPickupPrefab, basePosition + offset, Quaternion.identity);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Drop Loot Now")]
        private void DebugDropLootNow()
        {
            _hasDropped = false;
            DropLoot();
        }
#endif
    }
}
