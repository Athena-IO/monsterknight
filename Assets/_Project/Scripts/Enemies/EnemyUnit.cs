using System;
using MonsterKnight.Combat;
using MonsterKnight.Economy;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Central enemy unit coordinator linking <see cref="EnemyStats"/>, <see cref="HealthComponent"/>,
    /// and <see cref="LootDropper"/>. Emits <see cref="OnEnemyDied"/> and destroys the unit on death.
    /// </summary>
    public class EnemyUnit : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private EnemyStats stats;

        [Header("Components")]
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private LootDropper lootDropper;

        /// <summary>
        /// Fired once when this enemy's HP reaches zero, right before the object is destroyed.
        /// </summary>
        public event Action<EnemyUnit> OnEnemyDied;

        /// <summary>
        /// Active stat profile for this enemy.
        /// </summary>
        public EnemyStats Stats => stats;

        /// <summary>
        /// Health component attached to this enemy.
        /// </summary>
        public HealthComponent Health => healthComponent;

        /// <summary>
        /// True while this enemy has not died and its health is above zero.
        /// </summary>
        public bool IsAlive => !_isDead && healthComponent != null && healthComponent.IsAlive;

        private bool _initializedStats;
        private bool _isDead;

        private void Awake()
        {
            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }

            if (lootDropper == null)
            {
                lootDropper = GetComponent<LootDropper>();
            }
        }

        private void OnEnable()
        {
            _isDead = false;

            if (healthComponent != null)
            {
                healthComponent.OnDied += HandleDied;
            }
        }

        private void Start()
        {
            if (!_initializedStats && stats != null)
            {
                ApplyStats(stats);
            }
        }

        private void OnDisable()
        {
            if (healthComponent != null)
            {
                healthComponent.OnDied -= HandleDied;
            }
        }

        /// <summary>
        /// Applies <paramref name="newStats"/> to health and loot components (called by WaveSpawner or Start).
        /// </summary>
        public void ApplyStats(EnemyStats newStats)
        {
            if (newStats == null)
            {
                return;
            }

            stats = newStats;
            _initializedStats = true;
            _isDead = false;

            if (healthComponent != null)
            {
                healthComponent.Initialize(newStats.maxHp);
            }

            if (lootDropper != null)
            {
                lootDropper.SetStats(newStats);
            }
        }

        private void HandleDied()
        {
            if (_isDead)
            {
                return;
            }

            _isDead = true;

            if (lootDropper != null)
            {
                lootDropper.DropLoot();
            }

            Debug.Log($"[EnemyUnit] {name} died.", this);
            OnEnemyDied?.Invoke(this);
            Destroy(gameObject);
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Take 20 Damage")]
        private void DebugTakeTwentyDamage()
        {
            if (healthComponent == null)
            {
                Debug.LogWarning("[EnemyUnit] Missing HealthComponent.", this);
                return;
            }

            healthComponent.TakeDamage(20f, transform.position);
            if (healthComponent != null)
            {
                Debug.Log($"[EnemyUnit] Remaining HP = {healthComponent.CurrentHp}/{healthComponent.MaxHp}", this);
            }
        }
#endif
    }
}
