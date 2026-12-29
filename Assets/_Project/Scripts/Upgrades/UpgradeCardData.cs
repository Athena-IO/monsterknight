using MonsterKnight.Core;
using UnityEngine;

namespace MonsterKnight.Upgrades
{
    /// <summary>
    /// Gameplay stat affected by a post-wave Draft upgrade card.
    /// </summary>
    public enum UpgradeStatType
    {
        MaxHealth,
        AttackDamage,
        AttackSpeed,
        MoveSpeed,
        SpecialAbility
    }

    /// <summary>
    /// Locked Monster Energy can color identity (GDD Section 3.B / KM-P1-T01).
    /// </summary>
    public enum MonsterCanColor
    {
        ClassicGreen,
        Red,
        Blue,
        Silver,
        Gold,
        Purple
    }

    /// <summary>
    /// Data-driven definition for one post-wave 1-of-3 Draft upgrade card.
    /// Includes both stat payload and visual Monster can badge metadata.
    /// </summary>
    [CreateAssetMenu(fileName = "Card_NewUpgrade", menuName = "MonsterKnight/Upgrade Card")]
    public class UpgradeCardData : ScriptableObject
    {
        [Header("Card Copy")]
        public string cardTitle = "Max Health";

        [TextArea(2, 3)]
        public string description = "Increases maximum HP and restores health.";

        [Tooltip("Short stat badge shown on the card UI (e.g., '+25 Max HP').")]
        public string valueDisplayText = "+25 Max HP";

        [Header("Stat Payload")]
        public UpgradeStatType statType = UpgradeStatType.MaxHealth;

        [Min(0f)]
        public float upgradeAmount = 25f;

        [Tooltip("Marks placeholder slots (e.g., SpecialAbility) before Phase 5 implementation.")]
        public bool isReservedPlaceholder;

        [Header("Monster Can Visual")]
        public MonsterCanColor canColor = MonsterCanColor.Red;

        [Tooltip("Hex tint from STYLE_BIBLE.md used on placeholder card UI before final sprites.")]
        public Color canColorTint = Color.white;

        [Tooltip("Optional Monster can sprite assigned in Phase 4.")]
        public Sprite canIcon;

        [Tooltip("Optional stat icon assigned in Phase 4.")]
        public Sprite cardIcon;

        [Header("Special Ability (Phase 5)")]
        [Tooltip("Special ability definition applied when StatType is SpecialAbility.")]
        public SpecialAbilitySpec specialAbilitySpec;
    }
}
