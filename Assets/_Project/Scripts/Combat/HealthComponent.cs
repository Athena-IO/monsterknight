using System;
using MonsterKnight.Core;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Reusable health component implementing IDamageable.
    /// Shared across players, NPC enemies, and test dummies without coupling to stats assets.
    /// </summary>
    public class HealthComponent : MonoBehaviour, IDamageable
    {
        [Min(1f)]
        [SerializeField] private float maxHp = 100f;

        public float MaxHp => maxHp;
        public float CurrentHp { get; private set; }
        public bool IsAlive => CurrentHp > 0f;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, Vector3> OnDamaged;
        public event Action OnDied;

        private void Awake()
        {
            ResetHealth();
        }

        /// <summary>
        /// Sets a new max HP (e.g. from PlayerStats or EnemyStats) and restores full health.
        /// </summary>
        public void Initialize(float newMaxHp)
        {
            maxHp = Mathf.Max(1f, newMaxHp);
            ResetHealth();
        }

        public void ResetHealth()
        {
            CurrentHp = maxHp;
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        public void TakeDamage(float amount, Vector3 hitPoint)
        {
            if (!IsAlive || amount <= 0f)
            {
                return;
            }

            CurrentHp = Mathf.Max(0f, CurrentHp - amount);
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
            OnDamaged?.Invoke(amount, hitPoint);

            if (CurrentHp <= 0f)
            {
                OnDied?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f)
            {
                return;
            }

            CurrentHp = Mathf.Min(maxHp, CurrentHp + amount);
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        /// <summary>
        /// Raises max HP at runtime and optionally restores the newly added HP immediately.
        /// </summary>
        public void IncreaseMaxHp(float delta, bool healAddedAmount = true)
        {
            if (delta <= 0f)
            {
                return;
            }

            maxHp += delta;
            if (healAddedAmount && IsAlive)
            {
                CurrentHp = Mathf.Min(maxHp, CurrentHp + delta);
            }

            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }
    }
}
