using UnityEngine;

namespace MonsterKnight.Match
{
    /// <summary>
    /// Exposes an arena's player spawn and enemy wave spawn points for WaveSpawner integration.
    /// </summary>
    public class ArenaSpawnRig : MonoBehaviour
    {
        [SerializeField] private Transform playerSpawn;
        [SerializeField] private Transform[] enemySpawnPoints;

        public Transform PlayerSpawn => playerSpawn;
        public Transform[] EnemySpawnPoints => enemySpawnPoints;

        /// <summary>
        /// Returns an enemy spawn point wrapping cleanly by index.
        /// </summary>
        public Transform GetEnemySpawn(int index)
        {
            if (enemySpawnPoints == null || enemySpawnPoints.Length == 0)
            {
                return transform;
            }

            int safeIndex = Mathf.Abs(index) % enemySpawnPoints.Length;
            return enemySpawnPoints[safeIndex] != null ? enemySpawnPoints[safeIndex] : transform;
        }

        private void OnDrawGizmos()
        {
            if (playerSpawn != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(playerSpawn.position, 0.6f);
            }

            if (enemySpawnPoints == null)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.45f, 0.1f, 0.9f);
            foreach (Transform point in enemySpawnPoints)
            {
                if (point != null)
                {
                    Gizmos.DrawWireSphere(point.position, 0.55f);
                }
            }
        }
    }
}
