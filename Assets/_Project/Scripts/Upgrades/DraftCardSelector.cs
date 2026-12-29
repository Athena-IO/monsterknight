using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterKnight.Upgrades
{
    /// <summary>
    /// Pure gameplay helper that picks unique upgrade cards from a pool using Fisher-Yates shuffle.
    /// Guarantees exactly 1 Purple Special Ability card + (count - 1) standard stat cards per Draft
    /// whenever both pools are available.
    /// </summary>
    public static class DraftCardSelector
    {
        /// <summary>
        /// Selects up to <paramref name="count"/> distinct non-null cards from <paramref name="cardPool"/>:
        /// 1 random Purple Special Ability card and (<paramref name="count"/> - 1) unique stat cards,
        /// with graceful fallback if either pool lacks enough candidates.
        /// </summary>
        public static UpgradeCardData[] PickUniqueCards(IReadOnlyList<UpgradeCardData> cardPool, int count = 3)
        {
            if (cardPool == null || cardPool.Count == 0 || count <= 0)
            {
                return Array.Empty<UpgradeCardData>();
            }

            List<UpgradeCardData> uniqueAll = new List<UpgradeCardData>(cardPool.Count);
            List<UpgradeCardData> specialCards = new List<UpgradeCardData>();
            List<UpgradeCardData> standardCards = new List<UpgradeCardData>();

            for (int i = 0; i < cardPool.Count; i++)
            {
                UpgradeCardData card = cardPool[i];
                if (card == null || uniqueAll.Contains(card))
                {
                    continue;
                }

                uniqueAll.Add(card);
                if (IsSpecialAbilityCard(card))
                {
                    specialCards.Add(card);
                }
                else
                {
                    standardCards.Add(card);
                }
            }

            if (uniqueAll.Count == 0)
            {
                return Array.Empty<UpgradeCardData>();
            }

            int pickCount = Mathf.Min(count, uniqueAll.Count);
            List<UpgradeCardData> chosen = new List<UpgradeCardData>(pickCount);

            if (specialCards.Count > 0 && standardCards.Count > 0)
            {
                // Pick 1 random Purple Special Ability card.
                int specialPick = UnityEngine.Random.Range(0, specialCards.Count);
                chosen.Add(specialCards[specialPick]);
                specialCards.RemoveAt(specialPick);

                // Pick (pickCount - 1) unique standard stat cards via partial Fisher-Yates.
                int standardTarget = Mathf.Min(pickCount - 1, standardCards.Count);
                ShuffleFirstN(standardCards, standardTarget);
                for (int i = 0; i < standardTarget; i++)
                {
                    chosen.Add(standardCards[i]);
                }

                // Fallback only if standardCards had fewer than (pickCount - 1) items.
                if (chosen.Count < pickCount && specialCards.Count > 0)
                {
                    int extraNeeded = Mathf.Min(pickCount - chosen.Count, specialCards.Count);
                    ShuffleFirstN(specialCards, extraNeeded);
                    for (int i = 0; i < extraNeeded; i++)
                    {
                        chosen.Add(specialCards[i]);
                    }
                }
            }
            else
            {
                ShuffleFirstN(uniqueAll, pickCount);
                for (int i = 0; i < pickCount; i++)
                {
                    chosen.Add(uniqueAll[i]);
                }
            }

            // Shuffle slot order so the Purple card doesn't always sit in the same column.
            ShuffleFirstN(chosen, chosen.Count);
            return chosen.ToArray();
        }

        private static bool IsSpecialAbilityCard(UpgradeCardData card)
        {
            return card.statType == UpgradeStatType.SpecialAbility || card.canColor == MonsterCanColor.Purple;
        }

        private static void ShuffleFirstN(List<UpgradeCardData> list, int n)
        {
            int limit = Mathf.Min(n, list.Count);
            for (int i = 0; i < limit; i++)
            {
                int swapIndex = UnityEngine.Random.Range(i, list.Count);
                (list[i], list[swapIndex]) = (list[swapIndex], list[i]);
            }
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("MonsterKnight/Tests/Verify DraftCardSelector (100x)")]
        private static void EditorVerifyOneHundredDraws()
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:UpgradeCardData", new[] { "Assets/_Project/Data/Upgrades" });
            List<UpgradeCardData> pool = new List<UpgradeCardData>(guids.Length);

            for (int i = 0; i < guids.Length; i++)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                UpgradeCardData card = UnityEditor.AssetDatabase.LoadAssetAtPath<UpgradeCardData>(path);
                if (card != null)
                {
                    pool.Add(card);
                }
            }

            if (pool.Count == 0)
            {
                Debug.LogError("[DraftCardSelector] No UpgradeCardData assets found in Assets/_Project/Data/Upgrades.");
                return;
            }

            int expected = Mathf.Min(3, pool.Count);
            HashSet<UpgradeCardData> seenAbilities = new HashSet<UpgradeCardData>();

            for (int run = 0; run < 100; run++)
            {
                UpgradeCardData[] picked = PickUniqueCards(pool, 3);
                if (picked.Length != expected)
                {
                    Debug.LogError($"[DraftCardSelector] Run {run} returned {picked.Length} cards (expected {expected}).");
                    return;
                }

                HashSet<UpgradeCardData> seen = new HashSet<UpgradeCardData>();
                int purpleCount = 0;
                int statCount = 0;

                for (int j = 0; j < picked.Length; j++)
                {
                    if (picked[j] == null || !seen.Add(picked[j]))
                    {
                        Debug.LogError($"[DraftCardSelector] Run {run} produced null or duplicate card!");
                        return;
                    }

                    if (IsSpecialAbilityCard(picked[j]))
                    {
                        purpleCount++;
                        seenAbilities.Add(picked[j]);
                    }
                    else
                    {
                        statCount++;
                    }
                }

                if (purpleCount != 1 || statCount != 2)
                {
                    Debug.LogError($"[DraftCardSelector] Run {run} violated 1-Purple + 2-Stat rule (got {purpleCount} Purple, {statCount} Stat).");
                    return;
                }
            }

            // Edge-case checks: empty/null pool and smaller-than-3 pool.
            if (PickUniqueCards(null, 3).Length != 0 || PickUniqueCards(Array.Empty<UpgradeCardData>(), 3).Length != 0)
            {
                Debug.LogError("[DraftCardSelector] Empty/null pool edge case failed.");
                return;
            }

            if (pool.Count >= 2)
            {
                UpgradeCardData[] smallPool = new[] { pool[0], pool[1], pool[0] };
                UpgradeCardData[] smallPicked = PickUniqueCards(smallPool, 3);
                if (smallPicked.Length != 2 || smallPicked[0] == smallPicked[1])
                {
                    Debug.LogError("[DraftCardSelector] Small/duplicate pool edge case failed.");
                    return;
                }
            }

            Debug.Log($"[DraftCardSelector] PASS: 100/100 draws -> ALWAYS 1 Purple ({seenAbilities.Count} distinct seen) + 2 Stat cards (no duplicates, edge cases passed).");
        }
#endif
    }
}
