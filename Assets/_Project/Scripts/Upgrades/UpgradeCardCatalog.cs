using UnityEngine;

namespace MonsterKnight.Upgrades
{
    /// <summary>
    /// Lightweight Resources catalog referencing the 4 post-wave upgrade cards so their Sprites
    /// and UpgradeCardData assets are reliably included in both Unity Editor and standalone builds.
    /// </summary>
    [CreateAssetMenu(fileName = "UpgradeCardCatalog", menuName = "MonsterKnight/Upgrade Card Catalog")]
    public class UpgradeCardCatalog : ScriptableObject
    {
        public UpgradeCardData[] cards;
    }
}
