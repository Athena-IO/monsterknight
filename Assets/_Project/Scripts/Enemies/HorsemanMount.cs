using System;
using MonsterKnight.Combat;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Phase 1 (Mounted) controller for the 2-phase Horseman mini-boss.
    /// When the mount dies, LootDropper drops 2 Classic Cans and this component spawns
    /// the stronger dismounted Rider grounded at Y=0 and notifies WaveSpawner so the wave
    /// does not clear until the Rider is also defeated.
    /// </summary>
    public class HorsemanMount : MonoBehaviour
    {
        [Header("Mount References")]
        [SerializeField] private EnemyUnit mountUnit;
        [SerializeField] private EnemyChaseAI mountChaseAI;
        [SerializeField] private HealthComponent mountHealth;

        [Header("Phase 2 Rider Spawn")]
        [SerializeField] private GameObject riderPrefab;
        [SerializeField] private EnemyStats riderStats;
        [SerializeField] private string riderName = "NPC_Rider";
        [SerializeField] private Vector3 riderScale = new Vector3(1.1f, 1.15f, 1.1f);
        [SerializeField] private bool snapRiderToGround = true;
        [SerializeField] private float fallbackGroundY = 0f;
        [SerializeField] private LayerMask groundMask = ~(1 << 6);

        [Header("VFX")]
        [SerializeField] private GameObject mountDeathVfxPrefab;
        [SerializeField] private float mountDeathVfxYOffset = 0.55f;

        public bool HasSpawnedRider => _hasSpawnedRider;

        /// <summary>
        /// Raised immediately when the dismounted Rider is instantiated: (riderInstance, riderStats).
        /// WaveSpawner subscribes so the Rider is tracked before Mount death completes wave checks.
        /// </summary>
        public event Action<GameObject, EnemyStats> OnRiderSpawned;

        private bool _hasSpawnedRider;

        private void Awake()
        {
            if (mountUnit == null)
            {
                mountUnit = GetComponent<EnemyUnit>();
            }

            if (mountChaseAI == null)
            {
                mountChaseAI = GetComponent<EnemyChaseAI>();
            }

            if (mountHealth == null)
            {
                mountHealth = GetComponent<HealthComponent>();
            }
        }

        private void OnEnable()
        {
            _hasSpawnedRider = false;
            if (mountUnit != null)
            {
                mountUnit.OnEnemyDied += HandleMountDied;
            }
        }

        private void OnDisable()
        {
            if (mountUnit != null)
            {
                mountUnit.OnEnemyDied -= HandleMountDied;
            }
        }

        /// <summary>
        /// Spawns the dismounted Rider once on mount death (safe to call idempotently from WaveSpawner).
        /// </summary>
        public GameObject SpawnRiderNow()
        {
            if (_hasSpawnedRider)
            {
                return null;
            }

            _hasSpawnedRider = true;

            if (riderPrefab == null)
            {
                Debug.LogWarning("[HorsemanMount] Cannot spawn Rider: riderPrefab is not assigned.", this);
                return null;
            }

            Vector3 spawnPos = ResolveGroundedPosition(transform.position);
            VfxAutoDestroy.Spawn(mountDeathVfxPrefab, spawnPos + Vector3.up * mountDeathVfxYOffset, Quaternion.identity, 1.8f);
            GameObject riderObj = Instantiate(riderPrefab, spawnPos, transform.rotation);
            riderObj.name = string.IsNullOrEmpty(riderName) ? "NPC_Rider" : riderName;
            riderObj.transform.localScale = riderScale;

            if (riderObj.TryGetComponent(out EnemyUnit riderUnit) && riderStats != null)
            {
                riderUnit.ApplyStats(riderStats);
            }

            if (riderObj.TryGetComponent(out EnemyChaseAI riderChaseAI) && mountChaseAI != null && mountChaseAI.Target != null)
            {
                riderChaseAI.SetTarget(mountChaseAI.Target);
            }

            Debug.Log($"[HorsemanMount] Mount defeated! Spawned dismounted '{riderObj.name}' at {spawnPos}.", riderObj);
            OnRiderSpawned?.Invoke(riderObj, riderStats);
            return riderObj;
        }

        private void HandleMountDied(EnemyUnit _)
        {
            SpawnRiderNow();
        }

        private Vector3 ResolveGroundedPosition(Vector3 origin)
        {
            Vector3 result = new Vector3(origin.x, fallbackGroundY, origin.z);
            if (snapRiderToGround)
            {
                Vector3 rayStart = new Vector3(origin.x, origin.y + 2.0f, origin.z);
                if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 6f, groundMask, QueryTriggerInteraction.Ignore))
                {
                    result.y = hit.point.y;
                }
            }

            return result;
        }

#if UNITY_EDITOR
        [ContextMenu("Test/AC: Kill Mount Only (Drop 2 Cans + Spawn Rider)")]
        private void DebugKillMountOnly()
        {
            if (mountHealth == null)
            {
                Debug.LogWarning("[HorsemanMount] Missing HealthComponent.", this);
                return;
            }

            mountHealth.TakeDamage(9999f, transform.position);
        }
#endif
    }
}
