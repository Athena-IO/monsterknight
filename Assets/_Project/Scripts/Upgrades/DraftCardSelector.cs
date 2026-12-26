using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterKnight.Upgrades
{
    /// <summary>
    /// Pure gameplay helper that picks unique upgrade cards from a pool using Fisher-Yates shuffle.
    /// Completely decoupled from UI so it can be reused across Draft panels and unit tests.
    /// </summary>
    public static class DraftCardSelector
    {
        /// <summary>
        /// Selects up to <paramref name="count"/> distinct non-null cards from <paramref name="cardPool"/>.
        /// If the pool contains fewer unique cards than <paramref name="count"/>, returns all available cards.
        /// </summary>
        public static UpgradeCardData[] PickUniqueCards(IReadOnlyList<UpgradeCardData> cardPool, int count = 3)
        {
            if (cardPool == null || cardPool.Count == 0 || count <= 0)
            {
                return Array.Empty<UpgradeCardData>();
            }

            List<UpgradeCardData> candidates = new List<UpgradeCardData>(cardPool.Count);
            for (int i = 0; i < cardPool.Count; i++)
            {
                UpgradeCardData card = cardPool[i];
                if (card != null && !candidates.Contains(card))
                {
                    candidates.Add(card);
                }
            }

            if (candidates.Count == 0)
            {
                return Array.Empty<UpgradeCardData>();
            }

            int pickCount = Mathf.Min(count, candidates.Count);

            // Partial Fisher-Yates shuffle: O(pickCount) swaps with uniform distribution.
            for (int i = 0; i < pickCount; i++)
            {
                int swapIndex = UnityEngine.Random.Range(i, candidates.Count);
                (candidates[i], candidates[swapIndex]) = (candidates[swapIndex], candidates[i]);
            }

            UpgradeCardData[] result = new UpgradeCardData[pickCount];
            for (int i = 0; i < pickCount; i++)
            {
                result[i] = candidates[i];
            }

            return result;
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
            for (int run = 0; run < 100; run++)
            {
                UpgradeCardData[] picked = PickUniqueCards(pool, 3);
                if (picked.Length != expected)
                {
                    Debug.LogError($"[DraftCardSelector] Run {run} returned {picked.Length} cards (expected {expected}).");
                    return;
                }

                HashSet<UpgradeCardData> seen = new HashSet<UpgradeCardData>();
                for (int j = 0; j < picked.Length; j++)
                {
                    if (picked[j] == null || !seen.Add(picked[j]))
                    {
                        Debug.LogError($"[DraftCardSelector] Run {run} produced null or duplicate card!");
                        return;
                    }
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

            Debug.Log($"[DraftCardSelector] PASS: 100/100 draws from {pool.Count} cards returned {expected} unique cards (edge cases passed).");
        }
#endif
    }
}
