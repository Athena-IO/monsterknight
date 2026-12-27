using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Single enemy group inside a composite wave (prefab, optional stat override, count, and spawn pacing).
    /// </summary>
    [Serializable]
    public class WaveEnemyEntry
    {
        [Tooltip("Enemy prefab to spawn for this entry (e.g., NPC_Basic, NPC_Ranged, NPC_Horseman).")]
        public GameObject enemyPrefab;

        [Tooltip("Stat profile applied to enemies spawned by this entry.")]
        public EnemyStats enemyStats;

        [Tooltip("Number of enemies to spawn for this entry.")]
        [Min(1)]
        public int count = 1;

        [Tooltip("Delay in seconds between spawns in this entry.")]
        [Min(0f)]
        public float spawnInterval = 0.8f;
    }

    /// <summary>
    /// Data-driven configuration for a single enemy wave in an arena.
    /// Supports both legacy single-prefab fields (Wave_01..03) and multi-enemy composite entries.
    /// </summary>
    [CreateAssetMenu(fileName = "Wave_01", menuName = "MonsterKnight/Wave Config")]
    public class WaveConfig : ScriptableObject
    {
        [Header("Display")]
        public string waveName = "Wave 1";

        [Header("Multi-Enemy Entries (Used when non-empty)")]
        public List<WaveEnemyEntry> entries = new List<WaveEnemyEntry>();

        [Header("Legacy Single-Enemy Fallback")]
        [Tooltip("Enemy prefab to spawn when Entries is empty (e.g., NPC_Basic).")]
        public GameObject enemyPrefab;

        [Tooltip("Stat profile applied to spawned enemies when Entries is empty.")]
        public EnemyStats enemyStats;

        [Tooltip("Total number of enemies spawned when Entries is empty.")]
        [Min(1)]
        public int enemyCount = 3;

        [Tooltip("Delay in seconds between consecutive enemy spawns when Entries is empty.")]
        [Min(0f)]
        public float spawnInterval = 0.8f;

        [Header("Wave Start")]
        [Tooltip("Brief preparation delay in seconds before the first enemy spawns.")]
        [Min(0f)]
        public float startDelay = 1.0f;

        /// <summary>
        /// Populates <paramref name="buffer"/> with valid spawn entries, falling back to legacy fields when Entries is empty.
        /// </summary>
        public void ResolveEntries(List<WaveEnemyEntry> buffer)
        {
            if (buffer == null)
            {
                return;
            }

            buffer.Clear();

            if (entries != null && entries.Count > 0)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    WaveEnemyEntry entry = entries[i];
                    if (entry == null || entry.enemyPrefab == null || entry.count <= 0)
                    {
                        continue;
                    }

                    buffer.Add(entry);
                }

                return;
            }

            if (enemyPrefab != null && enemyCount > 0)
            {
                buffer.Add(new WaveEnemyEntry
                {
                    enemyPrefab = enemyPrefab,
                    enemyStats = enemyStats,
                    count = Mathf.Max(1, enemyCount),
                    spawnInterval = Mathf.Max(0f, spawnInterval)
                });
            }
        }

        /// <summary>
        /// Returns total number of enemies that will be spawned by this wave configuration.
        /// </summary>
        public int GetTotalEnemyCount()
        {
            if (entries != null && entries.Count > 0)
            {
                int total = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    WaveEnemyEntry entry = entries[i];
                    if (entry != null && entry.enemyPrefab != null && entry.count > 0)
                    {
                        total += entry.count;
                    }
                }

                return total;
            }

            return enemyPrefab != null ? Mathf.Max(1, enemyCount) : 0;
        }

        public bool HasValidSpawns()
        {
            return GetTotalEnemyCount() > 0;
        }
    }
}
