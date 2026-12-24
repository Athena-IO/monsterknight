using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Data-driven configuration for a single enemy wave in an arena.
    /// Edit enemy prefab, stats, count, and spawn pacing in the Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "Wave_01", menuName = "MonsterKnight/Wave Config")]
    public class WaveConfig : ScriptableObject
    {
        [Header("Display")]
        public string waveName = "Wave 1";

        [Header("Enemy")]
        [Tooltip("Enemy prefab to spawn for this wave (e.g., NPC_Basic).")]
        public GameObject enemyPrefab;

        [Tooltip("Stat profile applied to spawned enemies in this wave.")]
        public EnemyStats enemyStats;

        [Header("Pacing")]
        [Tooltip("Total number of enemies spawned in this wave.")]
        [Min(1)]
        public int enemyCount = 3;

        [Tooltip("Delay in seconds between consecutive enemy spawns.")]
        [Min(0f)]
        public float spawnInterval = 0.8f;

        [Tooltip("Brief preparation delay in seconds before the first enemy spawns.")]
        [Min(0f)]
        public float startDelay = 1.0f;
    }
}
