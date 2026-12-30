using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Spawns enemy waves from <see cref="WaveConfig"/> assets, tracks live enemies,
    /// and drives the Wave 1 -> 2 -> 3 progression with <see cref="OnWaveCleared"/> and <see cref="OnAllWavesCleared"/>.
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        [Header("Wave Sequence (Wave 1 -> 2 -> 3)")]
        [SerializeField] private WaveConfig[] waves;
        [SerializeField] private bool autoStartSequence = true;
        [Tooltip("Automatically advances to the next wave on clear for standalone Phase 1 testing. Disable when controlled by Draft flow.")]
        [SerializeField] private bool autoAdvanceOnClear = true;
        [Tooltip("0 = run all waves continuously (legacy UI_Sandbox). 3 = pause after every 3 waves (Waves 1-3, 4-6, 7-9) and fire OnRoundWavesCleared for Safe Shop + Duel!")]
        [Min(0)] [SerializeField] private int wavesPerRound = 3;
        [Tooltip("Countdown break (seconds) between waves inside a round, shown on screen.")]
        [Min(0f)] [SerializeField] private float interWaveBreakSeconds = 5f;

        [Header("Spawn Locations")]
        [Tooltip("Transforms where enemies spawn in round-robin order. Falls back to this object if empty.")]
        [SerializeField] private Transform[] spawnPoints;

        [Header("Targeting")]
        [Tooltip("Target passed to spawned EnemyChaseAI instances (e.g. local Knight_FP or test dummy).")]
        [SerializeField] private Transform playerTarget;

        [Header("Single-Wave Fallback Test")]
        [SerializeField] private WaveConfig testWave;

        /// <summary>
        /// Fired when a wave begins (1-based wave number, first spawn point world position).
        /// </summary>
        public event Action<int, Vector3> OnWaveStarted;

        /// <summary>
        /// Fired once per wave when all enemies in that wave have spawned and died (1-based wave number).
        /// </summary>
        public event Action<int> OnWaveCleared;

        /// <summary>
        /// Fired every frame during the 5-second inter-wave break: (nextWaveNumber, remainingSeconds).
        /// Fires (nextWaveNumber, 0f) when the break finishes.
        /// </summary>
        public event Action<int, float> OnInterWaveCountdown;

        /// <summary>
        /// Fired after every <see cref="wavesPerRound"/> waves (1-based round number: 1 after Wave 3, 2 after Wave 6, 3 after Wave 9).
        /// </summary>
        public event Action<int> OnRoundWavesCleared;

        /// <summary>
        /// Fired once after the final wave in <see cref="waves"/> is cleared.
        /// </summary>
        public event Action OnAllWavesCleared;

        private readonly List<GameObject> _spawnedEnemies = new List<GameObject>();
        private readonly List<EnemyUnit> _subscribedUnits = new List<EnemyUnit>();
        private readonly List<HorsemanMount> _subscribedMounts = new List<HorsemanMount>();
        private readonly List<WaveEnemyEntry> _resolvedEntries = new List<WaveEnemyEntry>();
        private Coroutine _spawnRoutine;
        private Coroutine _interWaveRoutine;
        private int _currentWaveIndex = -1;
        private bool _waveActive;

        public Transform PlayerTarget => playerTarget;
        public bool IsWaveActive => _waveActive;

        /// <summary>
        /// Returns the world position of the first configured spawn point (falls back to spawner transform).
        /// </summary>
        public Vector3 GetFirstSpawnPosition() => GetSpawnPoint(0).position;

        /// <summary>
        /// Finds the nearest living spawned enemy to <paramref name="origin"/>.
        /// </summary>
        public bool TryGetNearestLiveEnemyPosition(Vector3 origin, out Vector3 position)
        {
            PruneDestroyedEnemies();
            float bestDistSq = float.MaxValue;
            position = Vector3.zero;
            bool found = false;

            for (int i = 0; i < _spawnedEnemies.Count; i++)
            {
                GameObject enemy = _spawnedEnemies[i];
                if (enemy == null)
                {
                    continue;
                }

                float dSq = (enemy.transform.position - origin).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    position = enemy.transform.position;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>
        /// True while the current wave is still spawning its enemy count.
        /// </summary>
        public bool IsSpawning { get; private set; }

        /// <summary>
        /// Total enemies instantiated in the active wave so far.
        /// </summary>
        public int SpawnedCount { get; private set; }

        /// <summary>
        /// 1-based active wave number (0 before sequence starts).
        /// </summary>
        public int CurrentWaveNumber => _currentWaveIndex >= 0 ? _currentWaveIndex + 1 : 0;

        /// <summary>
        /// Total configured waves in <see cref="waves"/>.
        /// </summary>
        public int TotalWaves => waves != null ? waves.Length : 0;

        /// <summary>
        /// Number of enemies from the active wave that are still alive in the scene.
        /// </summary>
        public int AliveCount
        {
            get
            {
                PruneDestroyedEnemies();
                return _spawnedEnemies.Count;
            }
        }

        private void Start()
        {
            if (!autoStartSequence)
            {
                return;
            }

            if (TotalWaves > 0)
            {
                StartWaveSequence();
            }
            else if (testWave != null)
            {
                SpawnWave(testWave);
            }
        }

        private void OnDisable()
        {
            StopInterWaveCountdown();
            UnsubscribeAllUnits();
        }

        private void Update()
        {
            TryCompleteActiveWave();
        }

        /// <summary>
        /// Assigns the target chased by spawned enemies (and updates any currently alive enemies).
        /// </summary>
        public void SetPlayerTarget(Transform target)
        {
            playerTarget = target;
            PruneDestroyedEnemies();

            for (int i = 0; i < _spawnedEnemies.Count; i++)
            {
                GameObject enemy = _spawnedEnemies[i];
                if (enemy == null)
                {
                    continue;
                }

                if (enemy.TryGetComponent(out EnemyChaseAI chaseAI))
                {
                    chaseAI.SetTarget(playerTarget);
                }

                if (enemy.TryGetComponent(out EnemyRangedAI rangedAI))
                {
                    rangedAI.SetTarget(playerTarget);
                }
            }
        }

        /// <summary>
        /// Enables or disables automatic progression between waves.
        /// </summary>
        public void SetAutoAdvance(bool enabled)
        {
            autoAdvanceOnClear = enabled;
        }

        /// <summary>
        /// Starts a specific 1-based Best-of-3 round (Round 1 => Wave 1, Round 2 => Wave 4, Round 3 => Wave 7).
        /// </summary>
        public bool StartRound(int roundNumber)
        {
            if (TotalWaves == 0)
            {
                Debug.LogWarning("[WaveSpawner] Cannot start round: waves array is empty.", this);
                return false;
            }

            int perRound = wavesPerRound > 0 ? wavesPerRound : 3;
            int startIndex = Mathf.Clamp((Mathf.Max(1, roundNumber) - 1) * perRound, 0, TotalWaves - 1);
            ResetSpawner();
            _currentWaveIndex = startIndex;
            WaveConfig wave = waves[_currentWaveIndex];
            Debug.Log($"[WaveSpawner] Starting Round {roundNumber} at Wave {CurrentWaveNumber}/{TotalWaves}", this);
            SpawnWave(wave);
            return true;
        }

        /// <summary>
        /// Resets progression and starts from Wave 1.
        /// </summary>
        public void StartWaveSequence()
        {
            if (TotalWaves == 0)
            {
                Debug.LogWarning("[WaveSpawner] Cannot start wave sequence: waves array is empty.", this);
                return;
            }

            ResetSequence();
            StartNextWave();
        }

        /// <summary>
        /// Advances to the next configured wave and begins spawning it.
        /// </summary>
        public bool StartNextWave()
        {
            int nextIndex = _currentWaveIndex + 1;
            if (waves == null || nextIndex >= waves.Length)
            {
                return false;
            }

            _currentWaveIndex = nextIndex;
            WaveConfig wave = waves[_currentWaveIndex];
            Debug.Log($"[WaveSpawner] Starting Wave {CurrentWaveNumber}/{TotalWaves}: {(wave != null ? wave.waveName : "Null")}", this);
            SpawnWave(wave);
            return true;
        }

        /// <summary>
        /// Clears previous wave state and begins spawning <paramref name="wave"/> (single or multi-enemy entries).
        /// </summary>
        public void SpawnWave(WaveConfig wave)
        {
            if (wave == null || !wave.HasValidSpawns())
            {
                Debug.LogWarning("[WaveSpawner] Cannot spawn wave: WaveConfig has no valid enemyPrefab/entries.", this);
                return;
            }

            ResetSpawner();
            _waveActive = true;
            int waveNum = CurrentWaveNumber > 0 ? CurrentWaveNumber : 1;
            OnWaveStarted?.Invoke(waveNum, GetFirstSpawnPosition());
            _spawnRoutine = StartCoroutine(SpawnWaveRoutine(wave));
        }

        /// <summary>
        /// Resets wave sequence index back to the beginning and clears active enemies.
        /// </summary>
        public void ResetSequence()
        {
            _currentWaveIndex = -1;
            ResetSpawner();
        }

        /// <summary>
        /// Resets wave progression and clears all enemies and countdowns for a clean match Rematch.
        /// </summary>
        public void ResetForRematch()
        {
            ResetSequence();
        }

        /// <summary>
        /// Stops any active spawn or inter-wave countdown coroutine and destroys remaining enemies from this spawner.
        /// </summary>
        public void ResetSpawner()
        {
            StopInterWaveCountdown();

            if (_spawnRoutine != null)
            {
                StopCoroutine(_spawnRoutine);
                _spawnRoutine = null;
            }

            _waveActive = false;
            IsSpawning = false;
            SpawnedCount = 0;

            UnsubscribeAllUnits();

            for (int i = _spawnedEnemies.Count - 1; i >= 0; i--)
            {
                if (_spawnedEnemies[i] != null)
                {
                    Destroy(_spawnedEnemies[i]);
                }
            }

            _spawnedEnemies.Clear();
        }

        public void StopInterWaveCountdown()
        {
            if (_interWaveRoutine != null)
            {
                StopCoroutine(_interWaveRoutine);
                _interWaveRoutine = null;
                OnInterWaveCountdown?.Invoke(0, 0f);
            }
        }

        private void HandleActiveWaveCleared()
        {
            _waveActive = false;

            int clearedWaveNumber = CurrentWaveNumber > 0 ? CurrentWaveNumber : 1;
            Debug.Log($"[WaveSpawner] OnWaveCleared({clearedWaveNumber})", this);
            OnWaveCleared?.Invoke(clearedWaveNumber);

            // Pause at round boundaries (Wave 3, Wave 6, Wave 9) for Safe Shop Hub + PvP Duel!
            if (wavesPerRound > 0 && clearedWaveNumber % wavesPerRound == 0)
            {
                int clearedRound = clearedWaveNumber / wavesPerRound;
                Debug.Log($"[WaveSpawner] OnRoundWavesCleared(Round {clearedRound})", this);
                OnRoundWavesCleared?.Invoke(clearedRound);

                if (_currentWaveIndex + 1 >= TotalWaves)
                {
                    OnAllWavesCleared?.Invoke();
                }
                return;
            }

            if (_currentWaveIndex >= 0 && _currentWaveIndex + 1 < TotalWaves)
            {
                if (autoAdvanceOnClear)
                {
                    if (interWaveBreakSeconds > 0.05f)
                    {
                        StopInterWaveCountdown();
                        _interWaveRoutine = StartCoroutine(InterWaveBreakRoutine(clearedWaveNumber + 1));
                    }
                    else
                    {
                        StartNextWave();
                    }
                }
            }
            else if (_currentWaveIndex >= 0 && _currentWaveIndex + 1 >= TotalWaves)
            {
                Debug.Log("[WaveSpawner] OnAllWavesCleared!", this);
                OnAllWavesCleared?.Invoke();
            }
        }

        private IEnumerator InterWaveBreakRoutine(int nextWaveNumber)
        {
            float remaining = interWaveBreakSeconds;
            while (remaining > 0f)
            {
                OnInterWaveCountdown?.Invoke(nextWaveNumber, remaining);
                yield return null;
                remaining -= Time.deltaTime;
            }

            _interWaveRoutine = null;
            OnInterWaveCountdown?.Invoke(nextWaveNumber, 0f);
            StartNextWave();
        }

        private IEnumerator SpawnWaveRoutine(WaveConfig wave)
        {
            IsSpawning = true;
            SpawnedCount = 0;

            wave.ResolveEntries(_resolvedEntries);
            int totalToSpawn = 0;
            for (int e = 0; e < _resolvedEntries.Count; e++)
            {
                totalToSpawn += _resolvedEntries[e].count;
            }

            if (wave.startDelay > 0f)
            {
                yield return new WaitForSeconds(wave.startDelay);
            }

            int globalSpawnIndex = 0;
            for (int e = 0; e < _resolvedEntries.Count; e++)
            {
                WaveEnemyEntry entry = _resolvedEntries[e];
                for (int i = 0; i < entry.count; i++)
                {
                    Transform point = GetSpawnPoint(globalSpawnIndex);
                    GameObject enemy = Instantiate(entry.enemyPrefab, point.position, point.rotation);
                    _spawnedEnemies.Add(enemy);
                    SpawnedCount++;
                    globalSpawnIndex++;
                    RegisterSpawnedEnemy(enemy, entry.enemyStats);

                    bool hasMoreToSpawn = globalSpawnIndex < totalToSpawn;
                    if (hasMoreToSpawn && entry.spawnInterval > 0f)
                    {
                        yield return new WaitForSeconds(entry.spawnInterval);
                    }
                }
            }

            IsSpawning = false;
            _spawnRoutine = null;
            TryCompleteActiveWave();
        }

        private void RegisterSpawnedEnemy(GameObject enemy, EnemyStats waveStats)
        {
            if (enemy == null)
            {
                return;
            }

            if (enemy.TryGetComponent(out EnemyUnit enemyUnit))
            {
                if (waveStats != null)
                {
                    enemyUnit.ApplyStats(waveStats);
                }

                enemyUnit.OnEnemyDied += HandleEnemyDied;
                _subscribedUnits.Add(enemyUnit);
            }

            if (enemy.TryGetComponent(out HorsemanMount horsemanMount))
            {
                horsemanMount.OnRiderSpawned += HandleRiderSpawned;
                _subscribedMounts.Add(horsemanMount);
            }

            if (enemy.TryGetComponent(out EnemyChaseAI chaseAI))
            {
                chaseAI.SetTarget(playerTarget);
            }

            if (enemy.TryGetComponent(out EnemyRangedAI rangedAI))
            {
                rangedAI.SetTarget(playerTarget);
            }
        }

        private void HandleEnemyDied(EnemyUnit deadUnit)
        {
            if (deadUnit != null)
            {
                if (deadUnit.TryGetComponent(out HorsemanMount horsemanMount))
                {
                    if (!horsemanMount.HasSpawnedRider)
                    {
                        horsemanMount.SpawnRiderNow();
                    }

                    horsemanMount.OnRiderSpawned -= HandleRiderSpawned;
                    _subscribedMounts.Remove(horsemanMount);
                }

                deadUnit.OnEnemyDied -= HandleEnemyDied;
                _subscribedUnits.Remove(deadUnit);
                _spawnedEnemies.Remove(deadUnit.gameObject);
            }

            TryCompleteActiveWave();
        }

        private void HandleRiderSpawned(GameObject riderObj, EnemyStats riderStats)
        {
            if (riderObj == null)
            {
                return;
            }

            if (!_spawnedEnemies.Contains(riderObj))
            {
                _spawnedEnemies.Add(riderObj);
            }

            RegisterSpawnedEnemy(riderObj, riderStats);
        }

        private void TryCompleteActiveWave()
        {
            if (!_waveActive || IsSpawning)
            {
                return;
            }

            if (AliveCount > 0)
            {
                return;
            }

            HandleActiveWaveCleared();
        }

        private void UnsubscribeAllUnits()
        {
            for (int i = 0; i < _subscribedUnits.Count; i++)
            {
                EnemyUnit unit = _subscribedUnits[i];
                if (unit != null)
                {
                    unit.OnEnemyDied -= HandleEnemyDied;
                }
            }

            _subscribedUnits.Clear();

            for (int i = 0; i < _subscribedMounts.Count; i++)
            {
                HorsemanMount mount = _subscribedMounts[i];
                if (mount != null)
                {
                    mount.OnRiderSpawned -= HandleRiderSpawned;
                }
            }

            _subscribedMounts.Clear();
        }

        private Transform GetSpawnPoint(int spawnIndex)
        {
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                Transform candidate = spawnPoints[spawnIndex % spawnPoints.Length];
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return transform;
        }

        private void PruneDestroyedEnemies()
        {
            for (int i = _spawnedEnemies.Count - 1; i >= 0; i--)
            {
                if (_spawnedEnemies[i] == null)
                {
                    _spawnedEnemies.RemoveAt(i);
                }
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Kill One Active NPC")]
        private void DebugKillOneNpc()
        {
            PruneDestroyedEnemies();
            if (_spawnedEnemies.Count == 0)
            {
                Debug.Log("[WaveSpawner] No active NPCs to kill.", this);
                return;
            }

            GameObject target = _spawnedEnemies[0];
            KillEnemyForTest(target);
        }

        [ContextMenu("Test/Kill All Active NPCs")]
        private void DebugKillAllNpcs()
        {
            PruneDestroyedEnemies();
            if (_spawnedEnemies.Count == 0)
            {
                Debug.Log("[WaveSpawner] No active NPCs to kill.", this);
                return;
            }

            List<GameObject> snapshot = new List<GameObject>(_spawnedEnemies);
            for (int i = 0; i < snapshot.Count; i++)
            {
                KillEnemyForTest(snapshot[i]);
            }
        }

        private static void KillEnemyForTest(GameObject enemy)
        {
            if (enemy == null)
            {
                return;
            }

            if (enemy.TryGetComponent(out EnemyUnit unit) && unit.Health != null)
            {
                unit.Health.TakeDamage(unit.Health.MaxHp + 100f, enemy.transform.position);
                return;
            }

            Destroy(enemy);
        }

        [ContextMenu("Test/Log Alive Count")]
        private void DebugLogAliveCount()
        {
            Debug.Log($"[WaveSpawner] Wave={CurrentWaveNumber}/{TotalWaves}, Spawned={SpawnedCount}, Alive={AliveCount}, IsSpawning={IsSpawning}", this);
        }
#endif
#if UNITY_EDITOR
        [ContextMenu("Test/Spawn Wave 1 (Legacy Single Entry)")]
        private void DebugSpawnLegacyWaveOne()
        {
            if (waves != null && waves.Length > 0 && waves[0] != null)
            {
                autoAdvanceOnClear = false;
                _currentWaveIndex = 0;
                SpawnWave(waves[0]);
            }
        }

        [ContextMenu("Test/AC: Spawn Mixed Wave (2 + 1 Entries)")]
        private void DebugSpawnMixedWaveTest()
        {
            GameObject fallbackPrefab = (waves != null && waves.Length > 0 && waves[0] != null) ? waves[0].enemyPrefab : null;
            EnemyStats fallbackStats = (waves != null && waves.Length > 0 && waves[0] != null) ? waves[0].enemyStats : null;
            if (fallbackPrefab == null)
            {
                Debug.LogWarning("[WaveSpawner] Cannot build mixed wave test: waves[0].enemyPrefab is null.", this);
                return;
            }

            WaveConfig mixedWave = ScriptableObject.CreateInstance<WaveConfig>();
            mixedWave.waveName = "MixedTest (2 + 1)";
            mixedWave.startDelay = 0.25f;
            mixedWave.entries.Add(new WaveEnemyEntry
            {
                enemyPrefab = fallbackPrefab,
                enemyStats = fallbackStats,
                count = 2,
                spawnInterval = 0.4f
            });
            mixedWave.entries.Add(new WaveEnemyEntry
            {
                enemyPrefab = fallbackPrefab,
                enemyStats = fallbackStats,
                count = 1,
                spawnInterval = 0.4f
            });

            autoAdvanceOnClear = false;
            _currentWaveIndex = 0;
            Debug.Log($"[WaveSpawner] Mixed wave total={mixedWave.GetTotalEnemyCount()} (2 + 1). Kill all 3 to verify OnWaveCleared fires only once at 0 alive.", this);
            SpawnWave(mixedWave);
        }

        [ContextMenu("Test/AC: Spawn Horseman 2-Phase Wave")]
        private void DebugSpawnHorsemanWaveTest()
        {
            GameObject horsemanPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/NPC_Horseman.prefab");
            EnemyStats horseStats = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyStats>("Assets/_Project/Data/Enemies/EnemyStats_Horse.asset");
            if (horsemanPrefab == null)
            {
                Debug.LogWarning("[WaveSpawner] NPC_Horseman.prefab not found.", this);
                return;
            }

            WaveConfig bossWave = ScriptableObject.CreateInstance<WaveConfig>();
            bossWave.waveName = "Horseman 2-Phase Test";
            bossWave.startDelay = 0.25f;
            bossWave.entries.Add(new WaveEnemyEntry
            {
                enemyPrefab = horsemanPrefab,
                enemyStats = horseStats,
                count = 1,
                spawnInterval = 0.5f
            });

            autoAdvanceOnClear = false;
            _currentWaveIndex = 0;
            Debug.Log("[WaveSpawner] Spawned 1 NPC_Horseman! Kill Mount -> 2 Cans + NPC_Rider spawns -> Wave clears ONLY after NPC_Rider dies.", this);
            SpawnWave(bossWave);
        }

        [ContextMenu("Test/Kill Active Snapshot (Phase-Safe)")]
        private void DebugKillActiveSnapshot()
        {
            PruneDestroyedEnemies();
            List<GameObject> snapshot = new List<GameObject>(_spawnedEnemies);
            int killedCount = 0;
            for (int i = 0; i < snapshot.Count; i++)
            {
                GameObject enemy = snapshot[i];
                if (enemy != null && enemy.TryGetComponent(out MonsterKnight.Combat.HealthComponent hp) && hp.IsAlive)
                {
                    hp.TakeDamage(9999f, enemy.transform.position);
                    killedCount++;
                }
            }

            Debug.Log($"[WaveSpawner] Damaged {killedCount} snapshot enemy(s). AliveCount={AliveCount}", this);
        }
#endif
    }
}
