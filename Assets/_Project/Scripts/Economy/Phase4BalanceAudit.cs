#if UNITY_EDITOR
using System.Collections.Generic;
using MonsterKnight.Enemies;
using UnityEditor;
using UnityEngine;

namespace MonsterKnight.Economy
{
    /// <summary>
    /// Verifies Wave_01..03 drops (18-26 Classic Cans), EnemyStats TTK (hits at 20 base damage),
    /// and Shop affordability for at least two upgrades without modifying Track A files.
    /// </summary>
    public static class Phase4BalanceAudit
    {
        private const float BaseSwordDamage = 20f;
        private const int MinEconomyCans = 18;
        private const int MaxEconomyCans = 26;

        [MenuItem("MonsterKnight/Phase 4/Audit Wave & Shop Balance")]
        public static void RunAudit()
        {
            string[] enemyPaths =
            {
                "Assets/_Project/Data/Enemies/EnemyStats_Basic.asset",
                "Assets/_Project/Data/Enemies/EnemyStats_Ranged.asset",
                "Assets/_Project/Data/Enemies/EnemyStats_Horse.asset",
                "Assets/_Project/Data/Enemies/EnemyStats_Rider.asset"
            };

            Debug.Log("=== [Phase4BalanceAudit] Enemy TTK (Base Sword = 20 DMG) ===");
            foreach (string path in enemyPaths)
            {
                EnemyStats stats = AssetDatabase.LoadAssetAtPath<EnemyStats>(path);
                if (stats == null)
                {
                    Debug.LogWarning($"[Phase4BalanceAudit] Missing EnemyStats: {path}");
                    continue;
                }

                int hitsToKill = Mathf.CeilToInt(stats.maxHp / BaseSwordDamage);
                float dps = stats.attackDamage * stats.attackSpeed;
                Debug.Log(
                    $"  {stats.name}: HP={stats.maxHp:0} ({hitsToKill} hits) | DMG={stats.attackDamage:0} @ {stats.attackSpeed:0.##}/s (DPS={dps:0.0}) | Speed={stats.moveSpeed:0.#} | Drops={stats.classicCanDrops} Cans",
                    stats);
            }

            string[] wavePaths =
            {
                "Assets/_Project/Data/Waves/Wave_01.asset",
                "Assets/_Project/Data/Waves/Wave_02.asset",
                "Assets/_Project/Data/Waves/Wave_03.asset"
            };

            EnemyStats riderStats = AssetDatabase.LoadAssetAtPath<EnemyStats>("Assets/_Project/Data/Enemies/EnemyStats_Rider.asset");
            int totalMatchCans = 0;
            List<WaveEnemyEntry> buffer = new List<WaveEnemyEntry>();

            Debug.Log("=== [Phase4BalanceAudit] Wave 1-3 Economy ===");
            foreach (string path in wavePaths)
            {
                WaveConfig wave = AssetDatabase.LoadAssetAtPath<WaveConfig>(path);
                if (wave == null)
                {
                    Debug.LogWarning($"[Phase4BalanceAudit] Missing WaveConfig: {path}");
                    continue;
                }

                wave.ResolveEntries(buffer);
                int waveCans = 0;
                int spawnUnits = 0;

                foreach (WaveEnemyEntry entry in buffer)
                {
                    spawnUnits += entry.count;
                    int perUnitDrops = entry.enemyStats != null ? entry.enemyStats.classicCanDrops : 0;

                    if (entry.enemyPrefab != null && entry.enemyPrefab.GetComponent<HorsemanMount>() != null && riderStats != null)
                    {
                        perUnitDrops += riderStats.classicCanDrops;
                    }

                    waveCans += perUnitDrops * entry.count;
                }

                totalMatchCans += waveCans;
                Debug.Log($"  {wave.name}: Entries={buffer.Count}, InitialSpawns={spawnUnits}, TotalDrops={waveCans} Classic Cans", wave);
            }

            ShopItemData red = AssetDatabase.LoadAssetAtPath<ShopItemData>("Assets/_Project/Data/Shop/Shop_Red_Health.asset");
            ShopItemData gold = AssetDatabase.LoadAssetAtPath<ShopItemData>("Assets/_Project/Data/Shop/Shop_Gold_Damage.asset");
            ShopItemData blue = AssetDatabase.LoadAssetAtPath<ShopItemData>("Assets/_Project/Data/Shop/Shop_Blue_AttackSpeed.asset");
            ShopItemData silver = AssetDatabase.LoadAssetAtPath<ShopItemData>("Assets/_Project/Data/Shop/Shop_Silver_MoveSpeed.asset");
            ShopItemData purple = AssetDatabase.LoadAssetAtPath<ShopItemData>("Assets/_Project/Data/Shop/Shop_Purple_Special.asset");

            int redPlusGold = (red != null ? red.classicCanCost : 0) + (gold != null ? gold.classicCanCost : 0);
            int goldPlusBlue = (gold != null ? gold.classicCanCost : 0) + (blue != null ? blue.classicCanCost : 0);
            int redPlusSilver = (red != null ? red.classicCanCost : 0) + (silver != null ? silver.classicCanCost : 0);
            int purpleCost = purple != null ? purple.classicCanCost : 0;

            bool economyInRange = totalMatchCans >= MinEconomyCans && totalMatchCans <= MaxEconomyCans;
            bool canBuyTwoStandard = totalMatchCans >= redPlusGold && totalMatchCans >= goldPlusBlue && totalMatchCans >= redPlusSilver;

            Debug.Log(
                $"=== [Phase4BalanceAudit] Summary: TotalDrops={totalMatchCans} Cans (Target {MinEconomyCans}-{MaxEconomyCans}) | " +
                $"Red+Gold={redPlusGold}, Gold+Blue={goldPlusBlue}, Red+Silver={redPlusSilver}, Purple={purpleCost} | " +
                $"InRange={economyInRange}, CanBuy2Standard={canBuyTwoStandard} ===");
        }
    }
}
#endif
