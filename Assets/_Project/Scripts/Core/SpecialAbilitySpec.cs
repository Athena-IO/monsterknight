using UnityEngine;

namespace MonsterKnight.Core
{
    /// <summary>
    /// Data-driven definition for a Monster Energy special on-hit ability (GDD 3.F / Phase 5).
    /// Deliberately independent of NGO so both Track A combat and Track B UI/NPCs can reference it cleanly.
    /// </summary>
    [CreateAssetMenu(fileName = "Ability_New", menuName = "MonsterKnight/Special Ability Spec")]
    public class SpecialAbilitySpec : ScriptableObject
    {
        [Header("Identity")]
        public SpecialAbilityType abilityType = SpecialAbilityType.Burn;
        public string displayName = "Monster Burn";
        public string shortBadge = "BURN";
        public string valueDisplayText = "Burn: 8 DMG / 2.0s";

        [TextArea(2, 3)]
        public string description = "Ignites targets on hit.";

        [Header("Visuals")]
        public Color accentColor = new Color(1f, 0.3529f, 0.1216f, 1f);
        public Color canColorTint = new Color(0.6157f, 0.3059f, 0.8667f, 1f);
        public Sprite icon;

        [Header("Status Parameters")]
        [Tooltip("Effect duration in seconds for Burn or Slow. Reapplying refreshes duration without stacking.")]
        [Min(0f)]
        public float duration = 2f;

        [Tooltip("Seconds between Burn DOT ticks.")]
        [Min(0.1f)]
        public float tickInterval = 0.5f;

        [Tooltip("Damage dealt per Burn tick.")]
        [Min(0f)]
        public float damagePerTick = 2f;

        [Tooltip("Movement speed multiplier while Slowed (0.7 = -30% move speed).")]
        [Range(0.1f, 1f)]
        public float moveSpeedMultiplier = 1f;

        [Tooltip("Fraction of unblocked melee damage healed back to attacker (0.15 = 15%).")]
        [Range(0f, 1f)]
        public float lifestealPercent = 0f;

        [Tooltip("Blocked damage multiplier when attacking with ShieldBreaker (0.60 = -40% guard instead of -75%; ignored on Parry).")]
        [Range(0f, 1f)]
        public float blockedDamageMultiplierOverride = 0.25f;

        public float TotalBurnDamage =>
            abilityType == SpecialAbilityType.Burn && tickInterval > 0f
                ? Mathf.FloorToInt(duration / tickInterval) * damagePerTick
                : 0f;
    }
}
