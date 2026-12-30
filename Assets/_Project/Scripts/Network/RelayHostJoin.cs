using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Creates and joins 2-player online sessions using Photon Fusion 2 (GameMode.Shared).
    /// Keeps MainMenuUI / LobbyRoomUI public API identical to the legacy Unity Relay controller
    /// and handles local Knight_FP spawning on OnPlayerJoined.
    /// </summary>
    public class RelayHostJoin : MonoBehaviour, INetworkRunnerCallbacks
    {
        private const string RoomCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static RelayHostJoin Instance { get; private set; }
        public static NetworkRunner ActiveRunner => Instance != null ? Instance._runner : null;

        [Min(2)]
        [SerializeField] private int maxPlayers = 2;

        [Header("Fusion Spawning")]
        [SerializeField] private NetworkObject playerPrefab;
        [SerializeField] private string player1SpawnPath = "Arena_A/SpawnPoint_P1";
        [SerializeField] private string player2SpawnPath = "Arena_B/SpawnPoint_P2";
        [SerializeField] private Vector3 player1FallbackPosition = new Vector3(-40f, 1f, 0f);
        [SerializeField] private Vector3 player2FallbackPosition = new Vector3(40f, 1f, 0f);

        private NetworkRunner _runner;
        private bool _hostCreatedSession;
        private bool _intentionalLeave;
        private bool _hasSpawnedLocalPlayer;

        public string CurrentJoinCode { get; private set; } = string.Empty;
        public bool IsBusy { get; private set; }
        public bool IsHost => _runner != null && _runner.IsRunning && (_runner.IsSharedModeMasterClient || _hostCreatedSession);
        public bool IsConnected => _runner != null && _runner.IsRunning;
        public NetworkRunner Runner => _runner;

        public int ConnectedPlayerCount
        {
            get
            {
                if (_runner == null || !_runner.IsRunning)
                {
                    return 0;
                }

                int activeCount = 0;
                foreach (PlayerRef _ in _runner.ActivePlayers)
                {
                    activeCount++;
                }

                if (_runner.SessionInfo.IsValid)
                {
                    return Mathf.Max(activeCount, _runner.SessionInfo.PlayerCount);
                }

                return Mathf.Max(1, activeCount);
            }
        }

        public ulong LocalPlayerId =>
            _runner != null && _runner.LocalPlayer.IsValid
                ? (ulong)_runner.LocalPlayer.PlayerId
                : ulong.MaxValue;

        public event Action<string> OnSessionStarted;
        public event Action OnSessionLeft;
        public event Action<string> OnError;
        public event Action OnPlayersUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[RelayHostJoin] Duplicate instance detected.", this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            CleanupRunnerObject();
        }

        /// <summary>
        /// Kept for API compatibility; Photon Fusion initializes automatically via PhotonAppSettings.
        /// </summary>
        public Task<bool> EnsureInitializedAsync()
        {
            return Task.FromResult(true);
        }

        /// <summary>
        /// Hosts a new 2-player Fusion Shared Mode room and exposes its 6-character join code.
        /// </summary>
        public async Task<string> HostMatchAsync()
        {
            if (IsBusy)
            {
                return string.Empty;
            }

            IsBusy = true;
            _intentionalLeave = false;
            _hostCreatedSession = true;
            _hasSpawnedLocalPlayer = false;

            try
            {
                string code = GenerateRoomCode(6);
                bool started = await StartFusionSessionAsync(code);
                if (!started)
                {
                    _hostCreatedSession = false;
                    return string.Empty;
                }

                CurrentJoinCode = _runner != null && _runner.SessionInfo.IsValid && !string.IsNullOrEmpty(_runner.SessionInfo.Name)
                    ? _runner.SessionInfo.Name
                    : code;

                OnSessionStarted?.Invoke(CurrentJoinCode);
                return CurrentJoinCode;
            }
            catch (Exception ex)
            {
                _hostCreatedSession = false;
                ReportError($"Fusion Host failed: {ex.Message}");
                return string.Empty;
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// Joins an existing Fusion Shared Mode room using its 6-character code.
        /// </summary>
        public async Task<bool> JoinMatchAsync(string joinCode)
        {
            if (IsBusy)
            {
                return false;
            }

            string cleanCode = (joinCode ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(cleanCode))
            {
                ReportError("Join code is empty.");
                return false;
            }

            IsBusy = true;
            _intentionalLeave = false;
            _hostCreatedSession = false;
            _hasSpawnedLocalPlayer = false;

            try
            {
                bool started = await StartFusionSessionAsync(cleanCode);
                if (!started)
                {
                    return false;
                }

                CurrentJoinCode = cleanCode;
                OnSessionStarted?.Invoke(CurrentJoinCode);
                return true;
            }
            catch (Exception ex)
            {
                ReportError($"Fusion Join failed: {ex.Message}");
                return false;
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// Shuts down the active Fusion NetworkRunner and leaves the room cleanly.
        /// </summary>
        public async Task LeaveSessionAsync()
        {
            _intentionalLeave = true;
            _hasSpawnedLocalPlayer = false;
            _hostCreatedSession = false;
            CurrentJoinCode = string.Empty;

            if (_runner != null)
            {
                NetworkRunner runnerToStop = _runner;
                _runner = null;

                try
                {
                    runnerToStop.RemoveCallbacks(this);
                    if (runnerToStop.IsRunning)
                    {
                        await runnerToStop.Shutdown();
                    }

                    if (runnerToStop != null && runnerToStop.gameObject != gameObject)
                    {
                        Destroy(runnerToStop.gameObject);
                    }
                    else if (runnerToStop != null)
                    {
                        Destroy(runnerToStop);
                    }
                }
                catch (Exception ex)
                {
                    ReportError($"Fusion Shutdown failed: {ex.Message}");
                }
            }

            OnSessionLeft?.Invoke();
        }

        private async Task<bool> StartFusionSessionAsync(string sessionName)
        {
            await CleanupPreviousRunnerAsync();

            GameObject runnerGo = new GameObject("FusionNetworkRunner");
            runnerGo.transform.SetParent(transform, false);

            _runner = runnerGo.AddComponent<NetworkRunner>();
            _runner.ProvideInput = true;
            _runner.AddCallbacks(this);

            NetworkSceneManagerDefault sceneManager = runnerGo.AddComponent<NetworkSceneManagerDefault>();
            Scene activeScene = SceneManager.GetActiveScene();
            SceneRef sceneRef = activeScene.buildIndex >= 0
                ? SceneRef.FromIndex(activeScene.buildIndex)
                : default;

            StartGameArgs args = new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = sessionName,
                PlayerCount = maxPlayers,
                Scene = sceneRef,
                SceneManager = sceneManager
            };

            StartGameResult result = await _runner.StartGame(args);
            if (!result.Ok)
            {
                ReportError($"Fusion connection failed: {result.ShutdownReason} ({result.ErrorMessage})");
                CleanupRunnerObject();
                return false;
            }

            if (!_hasSpawnedLocalPlayer && _runner.LocalPlayer.IsValid)
            {
                TrySpawnLocalPlayer(_runner, _runner.LocalPlayer);
            }

            return true;
        }

        private async Task CleanupPreviousRunnerAsync()
        {
            if (_runner == null)
            {
                return;
            }

            NetworkRunner old = _runner;
            _runner = null;
            old.RemoveCallbacks(this);
            if (old.IsRunning)
            {
                await old.Shutdown();
            }

            if (old != null && old.gameObject != gameObject)
            {
                Destroy(old.gameObject);
            }
        }

        private void CleanupRunnerObject()
        {
            if (_runner != null)
            {
                _runner.RemoveCallbacks(this);
                if (_runner.gameObject != gameObject)
                {
                    Destroy(_runner.gameObject);
                }

                _runner = null;
            }
        }

        private void TrySpawnLocalPlayer(NetworkRunner runner, PlayerRef player)
        {
            if (_hasSpawnedLocalPlayer || runner == null || player != runner.LocalPlayer)
            {
                return;
            }

            if (runner.TryGetPlayerObject(player, out NetworkObject existing) && existing != null)
            {
                _hasSpawnedLocalPlayer = true;
                return;
            }

            if (playerPrefab == null)
            {
                Debug.LogError("[RelayHostJoin] Fusion playerPrefab (Knight_FP) is not assigned!", this);
                return;
            }

            bool isFirstPlayer = _hostCreatedSession || runner.IsSharedModeMasterClient || ConnectedPlayerCount <= 1;
            string spawnPath = isFirstPlayer ? player1SpawnPath : player2SpawnPath;
            Vector3 fallbackPos = isFirstPlayer ? player1FallbackPosition : player2FallbackPosition;

            GameObject spawnObj = GameObject.Find(spawnPath);
            Vector3 spawnPos = spawnObj != null ? spawnObj.transform.position : fallbackPos;
            Quaternion spawnRot = spawnObj != null ? spawnObj.transform.rotation : Quaternion.identity;

            NetworkObject spawned = runner.Spawn(
                playerPrefab,
                spawnPos,
                spawnRot,
                player,
                (r, obj) =>
                {
                    if (obj.TryGetComponent(out NetworkKnightOwner knightOwner))
                    {
                        knightOwner.PreAssignFirstPlayer(isFirstPlayer);
                    }
                });

            if (spawned != null)
            {
                _hasSpawnedLocalPlayer = true;
                runner.SetPlayerObject(player, spawned);
            }
        }

        private static string GenerateRoomCode(int length)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder(length);
            for (int i = 0; i < length; i++)
            {
                sb.Append(RoomCodeAlphabet[UnityEngine.Random.Range(0, RoomCodeAlphabet.Length)]);
            }

            return sb.ToString();
        }

        private void ReportError(string message)
        {
            Debug.LogError($"[RelayHostJoin] {message}", this);
            OnError?.Invoke(message);
        }

        #region INetworkRunnerCallbacks

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (player == runner.LocalPlayer)
            {
                TrySpawnLocalPlayer(runner, player);
            }

            OnPlayersUpdated?.Invoke();
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            OnPlayersUpdated?.Invoke();
        }

        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            bool unexpected = !_intentionalLeave && shutdownReason != ShutdownReason.Ok;
            _hasSpawnedLocalPlayer = false;
            CurrentJoinCode = string.Empty;

            if (runner == _runner)
            {
                _runner = null;
            }

            if (unexpected)
            {
                ReportError($"Disconnected from Fusion ({shutdownReason}).");
                OnSessionLeft?.Invoke();
            }
        }

        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            if (!_intentionalLeave)
            {
                ReportError($"Disconnected from Photon server: {reason}");
            }
        }

        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
        {
            ReportError($"Connect failed: {reason}");
        }

        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }

        #endregion
    }
}
