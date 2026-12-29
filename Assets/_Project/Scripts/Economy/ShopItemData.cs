using MonsterKnight.Core;
using MonsterKnight.Upgrades;
using UnityEngine;

namespace MonsterKnight.Economy
{
    /// <summary>
    /// Data-driven definition for one pre-duel Shop item purchased with Classic Green Monster cans.
    /// Shares <see cref="UpgradeStatType"/> and <see cref="MonsterCanColor"/> with Draft upgrade cards.
    /// </summary>
    [CreateAssetMenu(fileName = "Shop_NewItem", menuName = "MonsterKnight/Shop Item")]
    public class ShopItemData : ScriptableObject
    {
        [Header("Shop Copy")]
        public string itemTitle = "Max Health Boost";

        [TextArea(2, 3)]
        public string description = "Increases maximum HP and heals before the 1v1 duel.";

        [Tooltip("Short stat badge shown on the shop card (e.g., '+30 Max HP').")]
        public string valueDisplayText = "+30 Max HP";

        [Header("Pricing & Stock")]
        [Tooltip("Price in Classic Green Monster cans.")]
        [Min(1)]
        public int classicCanCost = 8;

        [Tooltip("Maximum times a player can buy this item in one match.")]
        [Min(1)]
        public int maxPurchasesPerMatch = 3;

        [Header("Stat Payload")]
        public UpgradeStatType statType = UpgradeStatType.MaxHealth;

        [Min(0f)]
        public float upgradeAmount = 30f;

        [Tooltip("Marks reserved placeholder items (e.g., Special Ability) before Phase 5 implementation.")]
        public bool isReservedPlaceholder;

        [Header("Monster Can Visual")]
        public MonsterCanColor canColor = MonsterCanColor.Red;

        [Tooltip("Hex tint from STYLE_BIBLE.md used for placeholder UI badges and borders.")]
        public Color canColorTint = Color.white;

        [Tooltip("Optional Monster can sprite.")]
        public Sprite canIcon;

        [Tooltip("Optional stat icon sprite (e.g., from Assets/_Project/media/pics/cards/).")]
        public Sprite itemIcon;

        [Header("Special Ability (Phase 5)")]
        [Tooltip("Special ability definition unlocked when StatType is SpecialAbility.")]
        public SpecialAbilitySpec specialAbilitySpec;
    }
}
