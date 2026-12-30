using System;
using System.Collections.Generic;
using MonsterKnight.Match;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Server-authoritative match state controller for a 2-player online MonsterKnight match.
    /// Owns MatchPhase, winner/draw state, and transitions into DuelCountdown when both players are Ready.
    /// </summary>
    public class NetworkMatchManager : NetworkBehaviour
    {
        public const ulong NoWinnerClientId = ulong.MaxValue;

        public static NetworkMatchManager Instance { get; private set; }

        [Header("Match Settings")]
        [SerializeField, Min(1)] private int requiredPlayers = 2;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private MatchPhase currentPhaseView = MatchPhase.Lobby;
        [SerializeField] private ulong winnerClientIdView = NoWinnerClientId;
        [SerializeField] private bool isDrawView;
        [SerializeField] private int trackedPlayerCountView;

        public readonly NetworkVariable<MatchPhase> CurrentPhase = new NetworkVariable<MatchPhase>(
            MatchPhase.Lobby,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public readonly NetworkVariable<ulong> WinnerClientId = new NetworkVariable<ulong>(
            NoWinnerClientId,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public readonly NetworkVariable<bool> IsDraw = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public readonly NetworkVariable<int> SyncedConnectedCount = new NetworkVariable<int>(
            1,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public event Action<MatchPhase> OnPhaseChanged;
        public event Action<ulong, bool> OnMatchResultChanged;

        public int RequiredPlayers => requiredPlayers;

        private readonly Dictionary<ulong, PlayerMatchProgress> _trackedPlayers = new();
        private bool _hasNotifiedPhase;
        private MatchPhase _lastNotifiedPhase = MatchPhase.Lobby;
#if UNITY_EDITOR
        private bool _soloEditorTestMode;
#endif

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[NetworkMatchManager] Duplicate instance detected in scene.", this);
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

            UnsubscribeAllTrackedPlayers();
        }

        public override void OnNetworkSpawn()
        {
            CurrentPhase.OnValueChanged -= HandlePhaseChanged;
            WinnerClientId.OnValueChanged -= HandleWinnerChanged;
            IsDraw.OnValueChanged -= HandleDrawChanged;

            CurrentPhase.OnValueChanged += HandlePhaseChanged;
            WinnerClientId.OnValueChanged += HandleWinnerChanged;
            IsDraw.OnValueChanged += HandleDrawChanged;

            SyncDebugViews();
            _hasNotifiedPhase = true;
            _lastNotifiedPhase = CurrentPhase.Value;
            OnPhaseChanged?.Invoke(CurrentPhase.Value);
            OnMatchResultChanged?.Invoke(WinnerClientId.Value, IsDraw.Value);

            if (IsServer && NetworkManager != null)
            {
                NetworkManager.OnClientConnectedCallback -= HandleClientConnected;
                NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
                NetworkManager.OnClientConnectedCallback += HandleClientConnected;
                NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;
                SyncedConnectedCount.Value = NetworkManager.ConnectedClientsList.Count;
                BindConnectedPlayers();
            }
        }

        public override void OnNetworkDespawn()
        {
            CurrentPhase.OnValueChanged -= HandlePhaseChanged;
            WinnerClientId.OnValueChanged -= HandleWinnerChanged;
            IsDraw.OnValueChanged -= HandleDrawChanged;

            if (NetworkManager != null)
            {
                NetworkManager.OnClientConnectedCallback -= HandleClientConnected;
                NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            }

            _hasNotifiedPhase = false;
            _lastNotifiedPhase = MatchPhase.Lobby;
#if UNITY_EDITOR
            _soloEditorTestMode = false;
#endif
            UnsubscribeAllTrackedPlayers();
        }

        /// <summary>
        /// Editor-only toggle set when Host explicitly launches Solo Test so clicking Ready in Shop works with 1 player.
        /// Builds always enforce requiredPlayers (2).
        /// </summary>
        public void SetSoloEditorTestMode(bool enabled)
        {
#if UNITY_EDITOR
            _soloEditorTestMode = enabled;
#endif
        }

        /// <summary>
        /// Server-only: transitions from Lobby/MatchOver into Waves and clears previous match result.
        /// </summary>
        public void StartWavesPhase()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            WinnerClientId.Value = NoWinnerClientId;
            IsDraw.Value = false;
            CurrentPhase.Value = MatchPhase.Waves;
            BroadcastPhaseRpc(MatchPhase.Waves);
        }

        /// <summary>
        /// Server-only: sets the authoritative match phase.
        /// </summary>
        public void SetPhase(MatchPhase nextPhase)
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            if (CurrentPhase.Value == nextPhase)
            {
                return;
            }

            CurrentPhase.Value = nextPhase;
            BroadcastPhaseRpc(nextPhase);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void BroadcastPhaseRpc(MatchPhase phase)
        {
            NotifyPhaseChangedOnce(phase);
        }

        private void NotifyPhaseChangedOnce(MatchPhase phase)
        {
            if (_hasNotifiedPhase && _lastNotifiedPhase == phase)
            {
                return;
            }

            _hasNotifiedPhase = true;
            _lastNotifiedPhase = phase;
            currentPhaseView = phase;
            OnPhaseChanged?.Invoke(phase);
        }

        /// <summary>
        /// Server-only: records duel winner/draw outcome and enters MatchOver.
        /// </summary>
        public void SetMatchResult(ulong winnerClientId, bool isDraw)
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            IsDraw.Value = isDraw;
            WinnerClientId.Value = isDraw ? NoWinnerClientId : winnerClientId;
            CurrentPhase.Value = MatchPhase.MatchOver;
            BroadcastPhaseRpc(MatchPhase.MatchOver);
        }

        /// <summary>
        /// Server-only: resets winner/draw fields and sets the next phase cleanly (used by Rematch).
        /// </summary>
        public void ResetMatchState(MatchPhase nextPhase = MatchPhase.Waves)
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            IsDraw.Value = false;
            WinnerClientId.Value = NoWinnerClientId;
            CurrentPhase.Value = nextPhase;
            BroadcastPhaseRpc(nextPhase);
        }

        /// <summary>
        /// Server-only: checks whether all connected players (meeting requiredPlayers) are Ready for PvP.
        /// Transitions once to DuelCountdown when ready.
        /// </summary>
        public void NotifyReadyStateChanged()
        {
            if (!IsServer || !IsSpawned || NetworkManager == null)
            {
                return;
            }

            MatchPhase phase = CurrentPhase.Value;
            if (phase != MatchPhase.Waves && phase != MatchPhase.Shop && phase != MatchPhase.WaitingForOpponent)
            {
                return;
            }

            BindConnectedPlayers();

            IReadOnlyList<NetworkClient> clients = NetworkManager.ConnectedClientsList;
            int minPlayers = requiredPlayers;
#if UNITY_EDITOR
            if (_soloEditorTestMode)
            {
                minPlayers = 1;
            }
#endif
            if (clients.Count < minPlayers)
            {
                return;
            }

            for (int i = 0; i < clients.Count; i++)
            {
                NetworkObject playerObject = clients[i].PlayerObject;
                if (playerObject == null || !playerObject.TryGetComponent(out PlayerMatchProgress progress))
                {
                    return;
                }

                if (!progress.IsReadyForPvP.Value)
                {
                    return;
                }
            }

            SetPhase(MatchPhase.DuelCountdown);
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (IsServer && NetworkManager != null)
            {
                int count = NetworkManager.ConnectedClientsList.Count;
                SyncedConnectedCount.Value = count;
#if UNITY_EDITOR
                if (count >= 2)
                {
                    _soloEditorTestMode = false;
                }
#endif
            }
            BindPlayer(clientId);
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (IsServer && NetworkManager != null)
            {
                // NGO may still list the disconnecting client inside this callback; exclude it explicitly.
                int remaining = 0;
                IReadOnlyList<NetworkClient> clients = NetworkManager.ConnectedClientsList;
                for (int i = 0; i < clients.Count; i++)
                {
                    if (clients[i].ClientId != clientId)
                    {
                        remaining++;
                    }
                }
                SyncedConnectedCount.Value = Mathf.Max(0, remaining);
            }
            UnbindPlayer(clientId);
            trackedPlayerCountView = _trackedPlayers.Count;
        }

        private void BindConnectedPlayers()
        {
            if (NetworkManager == null)
            {
                return;
            }

            IReadOnlyList<NetworkClient> clients = NetworkManager.ConnectedClientsList;
            for (int i = 0; i < clients.Count; i++)
            {
                BindPlayer(clients[i].ClientId);
            }

            trackedPlayerCountView = _trackedPlayers.Count;
        }

        private void BindPlayer(ulong clientId)
        {
            if (NetworkManager == null || !NetworkManager.ConnectedClients.TryGetValue(clientId, out NetworkClient client))
            {
                return;
            }

            if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out PlayerMatchProgress progress))
            {
                return;
            }

            if (_trackedPlayers.TryGetValue(clientId, out PlayerMatchProgress existing))
            {
                if (existing == progress)
                {
                    return;
                }

                if (existing != null)
                {
                    existing.OnReadyChanged -= HandleAnyPlayerReadyChanged;
                }
            }

            progress.OnReadyChanged -= HandleAnyPlayerReadyChanged;
            progress.OnReadyChanged += HandleAnyPlayerReadyChanged;
            _trackedPlayers[clientId] = progress;
        }

        private void UnbindPlayer(ulong clientId)
        {
            if (_trackedPlayers.TryGetValue(clientId, out PlayerMatchProgress progress))
            {
                if (progress != null)
                {
                    progress.OnReadyChanged -= HandleAnyPlayerReadyChanged;
                }

                _trackedPlayers.Remove(clientId);
            }
        }

        private void UnsubscribeAllTrackedPlayers()
        {
            foreach (KeyValuePair<ulong, PlayerMatchProgress> pair in _trackedPlayers)
            {
                if (pair.Value != null)
                {
                    pair.Value.OnReadyChanged -= HandleAnyPlayerReadyChanged;
                }
            }

            _trackedPlayers.Clear();
            trackedPlayerCountView = 0;
        }

        private void HandleAnyPlayerReadyChanged(bool isReady)
        {
            if (isReady)
            {
                NotifyReadyStateChanged();
            }
        }

        private void HandlePhaseChanged(MatchPhase previous, MatchPhase next)
        {
            SyncDebugViews();
            NotifyPhaseChangedOnce(next);
        }

        private void HandleWinnerChanged(ulong previous, ulong next)
        {
            SyncDebugViews();
            OnMatchResultChanged?.Invoke(next, IsDraw.Value);
        }

        private void HandleDrawChanged(bool previous, bool next)
        {
            SyncDebugViews();
            OnMatchResultChanged?.Invoke(WinnerClientId.Value, next);
        }

        private void SyncDebugViews()
        {
            currentPhaseView = CurrentPhase.Value;
            winnerClientIdView = WinnerClientId.Value;
            isDrawView = IsDraw.Value;
        }

        [ContextMenu("Debug: Start Waves Phase")]
        private void DebugStartWavesPhase()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[NetworkMatchManager] Start Waves Phase only works on a spawned Server/Host.");
                return;
            }

            StartWavesPhase();
        }

        [ContextMenu("Debug: Force Check Ready")]
        private void DebugCheckReady()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[NetworkMatchManager] Force Check Ready only works on a spawned Server/Host.");
                return;
            }

            NotifyReadyStateChanged();
        }

        [ContextMenu("Debug: Reset To Lobby")]
        private void DebugResetToLobby()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[NetworkMatchManager] Reset To Lobby only works on a spawned Server/Host.");
                return;
            }

            ResetMatchState(MatchPhase.Lobby);
        }
    }
}
