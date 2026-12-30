using System;
using System.Collections;
using System.Collections.Generic;
using MonsterKnight.Match;
using Unity.Netcode;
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
        [Tooltip("Max allowed XZ distance from the local player's arena anchor before rejecting a spawn point (prevents Client P2 spawning in Host's Arena_A!).")]
        [Min(10f)] [SerializeField] private float maxSpawnDistanceFromArena = 45f;
        [Tooltip("Fallback ring radius (meters) around local arena anchor when no valid local EnemySpawn_* points exist.")]
        [Min(4f)] [SerializeField] private float fallbackRingRadius = 11f;
        [SerializeField] private string hostArenaName = "Arena_A";
        [SerializeField] private string clientArenaName = "Arena_B";
        [SerializeField] private string hostPlayerSpawnName = "SpawnPoint_P1";
        [SerializeField] private string clientPlayerSpawnName = "SpawnPoint_P2";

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
        private readonly List<Transform> _activeSpawnPoints = new List<Transform>();
        private Coroutine _spawnRoutine;
        private Coroutine _interWaveRoutine;
        private int _currentWaveIndex = -1;
        private bool _waveActive;
        private bool _pauseAfterWaveForDraft;
        private Vector3 _activeArenaAnchor;
        private bool _hasActiveArenaAnchor;
        private bool _spawnPointsResolvedForRole;
        private bool _resolvedAsClient;

        public Transform PlayerTarget => playerTarget;
        public bool IsWaveActive => _waveActive;
        public bool IsAwaitingDraftSelection { get; private set; }

        /// <summary>
        /// Returns the world position of the first local arena spawn point.
        /// </summary>
        public Vector3 GetFirstSpawnPosition()
        {
            GetSpawnPose(0, out Vector3 pos, out _);
            return pos;
        }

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
        /// When enabled, HandleActiveWaveCleared fires OnWaveCleared and pauses before the 5s break
        /// or OnRoundWavesCleared until ProceedAfterWaveCleared(clearedWave) is called (after card pick).
        /// </summary>
        public void SetPauseAfterWaveForDraft(bool enabled)
        {
            _pauseAfterWaveForDraft = enabled;
            if (!enabled)
            {
                IsAwaitingDraftSelection = false;
            }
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
            ResolveLocalSpawnPoints();
            ArenaNavigationGraph.WarmUpAt(_hasActiveArenaAnchor ? _activeArenaAnchor : (playerTarget != null ? playerTarget.position : transform.position));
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
            _activeSpawnPoints.Clear();
            _hasActiveArenaAnchor = false;
            _spawnPointsResolvedForRole = false;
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
            IsAwaitingDraftSelection = false;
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

            if (_pauseAfterWaveForDraft)
            {
                IsAwaitingDraftSelection = true;
                return;
            }

            ContinueAfterWaveCleared(clearedWaveNumber);
        }

        /// <summary>
        /// Resumes wave progression (5s break -> next wave, or OnRoundWavesCleared on Waves 3/6/9)
        /// after the local player selects a post-wave upgrade card.
        /// </summary>
        public void ProceedAfterWaveCleared(int clearedWaveNumber)
        {
            if (!IsAwaitingDraftSelection)
            {
                return;
            }

            IsAwaitingDraftSelection = false;
            ContinueAfterWaveCleared(clearedWaveNumber > 0 ? clearedWaveNumber : Mathf.Max(1, CurrentWaveNumber));
        }

        private void ContinueAfterWaveCleared(int clearedWaveNumber)
        {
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
                    GetSpawnPose(globalSpawnIndex, out Vector3 spawnPos, out Quaternion spawnRot);
                    GameObject enemy = Instantiate(entry.enemyPrefab, spawnPos, spawnRot);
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

        /// <summary>
        /// Resolves wave spawn points strictly for the local peer's arena:
        /// Host P1 -> Arena_A, Client P2 -> Arena_B (never spawns Client P2's waves 210m away in Arena_A!).
        /// Skips blocking-wall / Safe Shop transforms and falls back to a local XZ ring if none are valid.
        /// </summary>
        private void ResolveLocalSpawnPoints()
        {
            _activeSpawnPoints.Clear();
            _hasActiveArenaAnchor = false;

            NetworkManager netMgr = NetworkManager.Singleton;
            bool isNetworked = netMgr != null && netMgr.IsListening;
            if (!isNetworked)
            {
                _spawnPointsResolvedForRole = false;
                if (spawnPoints != null)
                {
                    for (int i = 0; i < spawnPoints.Length; i++)
                    {
                        if (spawnPoints[i] != null)
                        {
                            _activeSpawnPoints.Add(spawnPoints[i]);
                        }
                    }
                }
                return;
            }

            bool isClient = !netMgr.IsServer;
            _resolvedAsClient = isClient;
            _spawnPointsResolvedForRole = true;

            string targetArenaName = isClient ? clientArenaName : hostArenaName;
            string otherArenaName = isClient ? hostArenaName : clientArenaName;
            string targetPlayerSpawnName = isClient ? clientPlayerSpawnName : hostPlayerSpawnName;

            GameObject arenaGo = !string.IsNullOrEmpty(targetArenaName) ? GameObject.Find(targetArenaName) : null;
            ArenaSpawnRig arenaRig = arenaGo != null ? arenaGo.GetComponent<ArenaSpawnRig>() : null;

            if (arenaRig != null && arenaRig.PlayerSpawn != null)
            {
                _activeArenaAnchor = arenaRig.PlayerSpawn.position;
                _hasActiveArenaAnchor = true;
            }
            else if (arenaGo != null)
            {
                Transform playerSpawnTf = FindChildByTrimmedName(arenaGo.transform, targetPlayerSpawnName);
                _activeArenaAnchor = playerSpawnTf != null ? playerSpawnTf.position : arenaGo.transform.position;
                _hasActiveArenaAnchor = true;
            }
            else if (playerTarget != null)
            {
                _activeArenaAnchor = playerTarget.position;
                _hasActiveArenaAnchor = true;
            }

            // On Host, keep explicitly wired valid Arena_A spawnPoints if present.
            if (!isClient && spawnPoints != null)
            {
                for (int i = 0; i < spawnPoints.Length; i++)
                {
                    TryAddCandidateSpawn(spawnPoints[i], otherArenaName);
                }
            }

            // On Client P2 (or Host fallback), read local ArenaSpawnRig enemy spawn points first.
            if (_activeSpawnPoints.Count == 0 && arenaRig != null && arenaRig.EnemySpawnPoints != null)
            {
                Transform[] rigSpawns = arenaRig.EnemySpawnPoints;
                for (int i = 0; i < rigSpawns.Length; i++)
                {
                    TryAddCandidateSpawn(rigSpawns[i], otherArenaName);
                }
            }

            // Next fallback: scan clean EnemySpawn_* children inside the local arena.
            if (_activeSpawnPoints.Count == 0 && arenaGo != null)
            {
                Transform[] children = arenaGo.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < children.Length; i++)
                {
                    Transform child = children[i];
                    if (child != null && child.name.Trim().StartsWith("EnemySpawn_", StringComparison.Ordinal))
                    {
                        TryAddCandidateSpawn(child, otherArenaName);
                    }
                }
            }

            Debug.Log(
                $"[WaveSpawner] Local spawn resolve for {(isClient ? "Client P2" : "Host P1")} ({targetArenaName}): " +
                $"anchor={(_hasActiveArenaAnchor ? _activeArenaAnchor.ToString("F1") : "None")}, " +
                $"validSpawns={_activeSpawnPoints.Count} (fallbackRing={_activeSpawnPoints.Count == 0}).",
                this);
        }

        private void TryAddCandidateSpawn(Transform candidate, string otherArenaName)
        {
            if (candidate == null || _activeSpawnPoints.Contains(candidate))
            {
                return;
            }

            string path = GetHierarchyPath(candidate);
            string lower = path.ToLowerInvariant();
            if (lower.Contains("buildtest_b") || lower.Contains("blocking wall") || lower.Contains("block doors"))
            {
                return;
            }

            if (!string.IsNullOrEmpty(otherArenaName) && path.Contains(otherArenaName))
            {
                return;
            }

            if (_hasActiveArenaAnchor && PlanarDistance(candidate.position, _activeArenaAnchor) > maxSpawnDistanceFromArena)
            {
                return;
            }

            _activeSpawnPoints.Add(candidate);
        }

        private void GetSpawnPose(int spawnIndex, out Vector3 position, out Quaternion rotation)
        {
            NetworkManager netMgr = NetworkManager.Singleton;
            bool isNetworked = netMgr != null && netMgr.IsListening;
            bool isClient = isNetworked && !netMgr.IsServer;
            if (isNetworked && (!_spawnPointsResolvedForRole || _resolvedAsClient != isClient))
            {
                ResolveLocalSpawnPoints();
            }

            if (_activeSpawnPoints.Count > 0)
            {
                Transform candidate = _activeSpawnPoints[Mathf.Abs(spawnIndex) % _activeSpawnPoints.Count];
                if (candidate != null &&
                    (!isNetworked || !_hasActiveArenaAnchor || PlanarDistance(candidate.position, _activeArenaAnchor) <= maxSpawnDistanceFromArena))
                {
                    position = candidate.position;
                    rotation = candidate.rotation;
                    return;
                }
            }

            if (!isNetworked && spawnPoints != null && spawnPoints.Length > 0)
            {
                Transform legacy = spawnPoints[Mathf.Abs(spawnIndex) % spawnPoints.Length];
                if (legacy != null)
                {
                    position = legacy.position;
                    rotation = legacy.rotation;
                    return;
                }
            }

            Vector3 anchor = _hasActiveArenaAnchor
                ? _activeArenaAnchor
                : (playerTarget != null ? playerTarget.position : transform.position);

            // Safe 4-point XZ ring inside the local arena facing the player spawn anchor.
            float angleDeg = (Mathf.Abs(spawnIndex) % 4) * 90f;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad)) * fallbackRingRadius;
            position = anchor + offset;

            Vector3 rayOrigin = position + Vector3.up * 3f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 8f, ~(1 << 6), QueryTriggerInteraction.Ignore))
            {
                position.y = hit.point.y + 0.05f;
            }

            Vector3 lookDir = anchor - position;
            lookDir.y = 0f;
            rotation = lookDir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(lookDir.normalized, Vector3.up) : Quaternion.identity;
        }

        private static float PlanarDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static Transform FindChildByTrimmedName(Transform root, string targetName)
        {
            if (root == null || string.IsNullOrEmpty(targetName))
            {
                return null;
            }

            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name.Trim() == targetName)
                {
                    return all[i];
                }
            }

            return null;
        }

        private static string GetHierarchyPath(Transform t)
        {
            string path = t.name;
            Transform cur = t.parent;
            while (cur != null)
            {
                path = cur.name + "/" + path;
                cur = cur.parent;
            }
            return path;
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
