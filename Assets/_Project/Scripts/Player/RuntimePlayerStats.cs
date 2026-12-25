using System;
using UnityEngine;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Holds per-match runtime copies of PlayerStats so Draft upgrades and Shop purchases
    /// never mutate the base ScriptableObject asset.
    /// </summary>
    public class RuntimePlayerStats : MonoBehaviour
    {
        [Header("Base Asset")]
        [SerializeField] private PlayerStats baseStats;

        [Header("Runtime Snapshot (Live View)")]
        [SerializeField] private float maxHp = 100f;
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float attackDamage = 20f;
        [SerializeField] private float attackSpeed = 1.5f;
        [SerializeField] private float attackRange = 2.4f;
        [SerializeField] private float dashSpeed = 14f;
        [SerializeField] private float dashDuration = 0.2f;
        [SerializeField] private float dashCooldown = 1.5f;
        [SerializeField] private float mouseSensitivity = 0.15f;
        [SerializeField] private float maxLookPitch = 80f;

        public PlayerStats BaseStats => baseStats;

        public float MaxHp => maxHp;
        public float MoveSpeed => moveSpeed;
        public float AttackDamage => attackDamage;
        public float AttackSpeed => attackSpeed;
        public float AttackRange => attackRange;
        public float DashSpeed => dashSpeed;
        public float DashDuration => dashDuration;
        public float DashCooldown => dashCooldown;
        public float MouseSensitivity => mouseSensitivity;
        public float MaxLookPitch => maxLookPitch;

        /// <summary>
        /// Seconds between consecutive attacks (safe against division by zero).
        /// </summary>
        public float AttackInterval => 1f / Mathf.Max(0.1f, attackSpeed);

        public event Action OnStatsChanged;
        public event Action<float> OnMaxHpIncreased;

        private void Awake()
        {
            ResetToBase();
        }

        /// <summary>
        /// Restores all runtime stats back to the base PlayerStats asset (used on Awake and Rematch).
        /// </summary>
        public void ResetToBase()
        {
            if (baseStats == null)
            {
                return;
            }

            maxHp = baseStats.maxHp;
            moveSpeed = baseStats.moveSpeed;
            attackDamage = baseStats.attackDamage;
            attackSpeed = baseStats.attackSpeed;
            attackRange = baseStats.attackRange;
            dashSpeed = baseStats.dashSpeed;
            dashDuration = baseStats.dashDuration;
            dashCooldown = baseStats.dashCooldown;
            mouseSensitivity = baseStats.mouseSensitivity;
            maxLookPitch = baseStats.maxLookPitch;

            OnStatsChanged?.Invoke();
        }

        public void AddMaxHp(float delta)
        {
            if (Mathf.Approximately(delta, 0f))
            {
                return;
            }

            float previous = maxHp;
            maxHp = Mathf.Max(1f, maxHp + delta);
            float actualDelta = maxHp - previous;

            OnStatsChanged?.Invoke();
            if (actualDelta > 0f)
            {
                OnMaxHpIncreased?.Invoke(actualDelta);
            }
        }

        public void AddAttackDamage(float delta)
        {
            if (Mathf.Approximately(delta, 0f))
            {
                return;
            }

            attackDamage = Mathf.Max(0f, attackDamage + delta);
            OnStatsChanged?.Invoke();
        }

        public void AddAttackSpeed(float delta)
        {
            if (Mathf.Approximately(delta, 0f))
            {
                return;
            }

            attackSpeed = Mathf.Max(0.1f, attackSpeed + delta);
            OnStatsChanged?.Invoke();
        }

        public void AddMoveSpeed(float delta)
        {
            if (Mathf.Approximately(delta, 0f))
            {
                return;
            }

            moveSpeed = Mathf.Max(0.1f, moveSpeed + delta);
            OnStatsChanged?.Invoke();
        }
    }
}
