using UnityEngine;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Data-driven base stats for a Knight player.
    /// Edit values in the Unity Inspector without changing gameplay scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultKnightStats", menuName = "MonsterKnight/Player Stats")]
    public class PlayerStats : ScriptableObject
    {
        [Header("Vitality")]
        [Min(1f)]
        public float maxHp = 100f;

        [Header("Movement")]
        [Min(0.1f)]
        public float moveSpeed = 6f;

        [Header("Melee Attack")]
        [Min(0f)]
        public float attackDamage = 20f;

        [Tooltip("Number of attacks per second.")]
        [Min(0.1f)]
        public float attackSpeed = 1.5f;

        [Tooltip("Melee reach in meters from the camera forward.")]
        [Min(0.5f)]
        public float attackRange = 2.4f;

        [Header("Dash")]
        [Min(0.1f)]
        public float dashSpeed = 14f;

        [Min(0.05f)]
        public float dashDuration = 0.2f;

        [Min(0f)]
        public float dashCooldown = 1.5f;

        [Header("First-Person Look")]
        [Min(0.01f)]
        public float mouseSensitivity = 0.15f;

        [Range(10f, 89f)]
        public float maxLookPitch = 80f;

        /// <summary>
        /// Seconds between consecutive attacks (safe against division by zero).
        /// </summary>
        public float AttackInterval => 1f / Mathf.Max(0.1f, attackSpeed);
    }
}
