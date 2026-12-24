using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Data-driven base stats for an arena NPC enemy.
    /// Edit values in the Unity Inspector without modifying enemy logic scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyStats_Basic", menuName = "MonsterKnight/Enemy Stats")]
    public class EnemyStats : ScriptableObject
    {
        [Header("Vitality")]
        [Min(1f)]
        public float maxHp = 60f;

        [Header("Movement")]
        [Min(0.1f)]
        public float moveSpeed = 3.5f;

        [Header("Melee Attack")]
        [Min(0f)]
        public float attackDamage = 12f;

        [Tooltip("Number of attacks per second.")]
        [Min(0.1f)]
        public float attackSpeed = 1f;

        [Tooltip("Melee attack reach in meters.")]
        [Min(0.5f)]
        public float attackRange = 1.8f;

        [Header("Rewards")]
        [Tooltip("Number of Classic Green Monster cans dropped when this enemy dies.")]
        [Min(0)]
        public int classicCanDrops = 2;

        /// <summary>
        /// Seconds between consecutive attacks (safe against division by zero).
        /// </summary>
        public float AttackInterval => 1f / Mathf.Max(0.1f, attackSpeed);
    }
}
