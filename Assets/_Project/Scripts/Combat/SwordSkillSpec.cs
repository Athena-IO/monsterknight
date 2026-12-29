using UnityEngine;

namespace MonsterKnight.Combat
{
    public enum SwordSkillId
    {
        None = 0,
        DashThrust = 1,
        WhirlwindSpin = 2,
        LeapSlam = 3
    }

    public enum SwordEnchantType
    {
        None = 0,
        Fire = 1,
        Slow = 2,
        Lightning = 3,
        Lifesteal = 4,
        Bleed = 5,
        GuardBreaker = 6
    }

    /// <summary>
    /// Data-driven tuning asset for Keys 1/2/3 sword skills and on-hit Sword Enchants.
    /// Defaults match docs/BALANCE_TABLE.md Section 8 (anchored at 150 Max HP / 18 Base DMG).
    /// </summary>
    [CreateAssetMenu(menuName = "MonsterKnight/Sword Skill Spec", fileName = "DefaultSwordSkills")]
    public class SwordSkillSpec : ScriptableObject
    {
        [Header("Skill 1 — Dash Thrust (Key 1)")]
        [Min(0.5f)] public float thrustCooldown = 5.0f;
        [Min(0f)] public float thrustWindup = 0.08f;
        [Min(0.08f)] public float thrustDuration = 0.24f;
        [Min(1f)] public float thrustDistance = 4.5f;
        [Min(0.5f)] public float thrustHitRadius = 1.6f;
        [Min(0.5f)] public float thrustDamageMultiplier = 1.45f; // ~26 DMG @18 base
        public float thrustKnockback = 1.2f;

        [Header("Skill 2 — Whirlwind Spin (Key 2)")]
        [Min(1f)] public float spinCooldown = 11.0f;
        [Tooltip("Telegraph time holding both arms overhead before spinning. Default 0.55s; adjustable up to 5s.")]
        [Range(0.1f, 5.0f)] public float spinWindup = 0.55f;
        [Min(0.5f)] public float spinDuration = 2.6f;
        [Min(0.15f)] public float spinTickInterval = 0.35f; // ~7 ticks
        [Min(1f)] public float spinRadius = 2.6f;
        [Min(0.1f)] public float spinDamageMultiplierPerTick = 0.45f; // ~8 DMG/tick @18 base
        [Range(0.2f, 1.0f)] public float spinMoveSpeedMultiplier = 0.7f;

        [Header("Skill 3 — Leap Slam (Key 3)")]
        [Min(1f)] public float leapCooldown = 9.0f;
        [Min(0.25f)] public float leapAirDuration = 0.50f;
        [Min(0.5f)] public float leapHeight = 2.2f;
        [Min(0.5f)] public float leapForwardDistance = 4.0f;
        [Min(0f)] public float leapRecovery = 0.15f;
        [Min(1f)] public float leapImpactRadius = 3.2f;
        [Min(0.5f)] public float leapDamageMultiplier = 2.22f; // ~40 DMG @18 base
        public float leapKnockback = 1.8f;

        [Header("Sword Enchants — On-Hit Cooldowns & Values (Section 8.2)")]
        [Min(0.5f)] public float fireCooldown = 6.0f;
        [Min(0.5f)] public float fireDuration = 2.0f;
        [Min(0.2f)] public float fireTickInterval = 0.5f;
        [Min(0.5f)] public float fireDamagePerTick = 2.0f; // 8 DMG total

        [Min(0.5f)] public float slowCooldown = 5.0f;
        [Min(0.2f)] public float slowDuration = 1.0f;
        [Range(0.2f, 0.95f)] public float slowSpeedMultiplier = 0.65f; // -35% move speed (Dash still allowed!)

        [Min(1f)] public float lightningCooldown = 10.0f;
        [Min(0.2f)] public float lightningDelay = 2.0f;
        [Min(1f)] public float lightningDamage = 20.0f;

        [Min(0.5f)] public float lifestealCooldown = 4.0f;
        [Range(0.05f, 0.5f)] public float lifestealFraction = 0.20f;

        [Min(0.5f)] public float bleedCooldown = 7.0f;
        [Min(0.5f)] public float bleedDuration = 3.0f;
        [Min(0.25f)] public float bleedTickInterval = 1.0f;
        [Min(0.5f)] public float bleedDamagePerTick = 3.0f; // 9 DMG total

        [Min(0.5f)] public float guardBreakerCooldown = 8.0f;
        [Range(0.25f, 0.9f)] public float guardBreakerBlockDamageMultiplier = 0.55f; // -45% instead of -75%
    }
}
