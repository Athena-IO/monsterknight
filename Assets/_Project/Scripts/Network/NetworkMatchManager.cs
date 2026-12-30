using System;
using System.Collections.Generic;
using Fusion;
using MonsterKnight.Match;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Master-authoritative match state controller for a 2-player online MonsterKnight match under Photon Fusion 2 (Shared Mode).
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

        [Networked, OnChangedRender(nameof(OnNetPhaseChanged))]
        private MatchPhase NetPhase { get; set; } = MatchPhase.Lobby;

        [Networked, OnChangedRender(nameof(OnNetWinnerChanged))]
        private ulong NetWinnerClientId { get; set; } = NoWinnerClientId;

        [Networked, OnChangedRender(nameof(OnNetDrawChanged))]
        private NetworkBool NetIsDraw { get; set; }

        [Networked]
        private int NetConnectedCount { get; set; } = 1;

        public FusionNetValue<MatchPhase> CurrentPhase { get; private set; }
        public FusionNetValue<ulong> WinnerClientId { get; private set; }
        public FusionNetValue<bool> IsDraw { get; private set; }
        public FusionNetValue<int> SyncedConnectedCount { get; private set; }

        public event Action<MatchPhase> OnPhaseChanged;
        public event Action<ulong, bool> OnMatchResultChanged;

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsServer => IsSpawned && Object.HasStateAuthority;
        public int RequiredPlayers => requiredPlayers;

        private readonly Dictionary<ulong, PlayerMatchProgress> _trackedPlayers = new Dictionary<ulong, PlayerMatchProgress>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[NetworkMatchManager] Duplicate instance detected in scene.", this);
                return;
            }

            Instance = this;
            EnsureWrappersInitialized();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            UnsubscribeAllTrackedPlayers();
            NetworkKnightOwner.OnAnyKnightSpawned -= HandleKnightSpawned;
            NetworkKnightOwner.OnAnyKnightDespawned -= HandleKnightDespawned;
            if (RelayHostJoin.Instance != null)
            {
                RelayHostJoin.Instance.OnPlayersUpdated -= HandlePlayersUpdated;
            }
        }

        private void Update()
        {
            if (!IsSpawned || Runner == null)
            {
                return;
            }

            // Ensure SharedModeMasterClient always retains authority over MatchManager if original host leaves.
            if (Runner.IsSharedModeMasterClient && !Object.HasStateAuthority)
            {
                Object.RequestStateAuthority();
            }
        }

        public override void Spawned()
        {
            EnsureWrappersInitialized();

            if (Runner != null && Runner.IsSharedModeMasterClient && !Object.HasStateAuthority)
            {
                Object.RequestStateAuthority();
            }

            if (Object.HasStateAuthority)
            {
                NetWinnerClientId = NoWinnerClientId;
                NetIsDraw = false;
                NetPhase = MatchPhase.Lobby;
                RefreshConnectedCount();
            }

            CurrentPhase.SyncBaseline();
            WinnerClientId.SyncBaseline();
            IsDraw.SyncBaseline();
            SyncedConnectedCount.SyncBaseline();

            SyncDebugViews();
            OnPhaseChanged?.Invoke(CurrentPhase.Value);
            OnMatchResultChanged?.Invoke(WinnerClientId.Value, IsDraw.Value);

            NetworkKnightOwner.OnAnyKnightSpawned -= HandleKnightSpawned;
            NetworkKnightOwner.OnAnyKnightSpawned += HandleKnightSpawned;
            NetworkKnightOwner.OnAnyKnightDespawned -= HandleKnightDespawned;
            NetworkKnightOwner.OnAnyKnightDespawned += HandleKnightDespawned;

            if (RelayHostJoin.Instance != null)
            {
                RelayHostJoin.Instance.OnPlayersUpdated -= HandlePlayersUpdated;
                RelayHostJoin.Instance.OnPlayersUpdated += HandlePlayersUpdated;
            }

            BindConnectedPlayers();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            NetworkKnightOwner.OnAnyKnightSpawned -= HandleKnightSpawned;
            NetworkKnightOwner.OnAnyKnightDespawned -= HandleKnightDespawned;
            if (RelayHostJoin.Instance != null)
            {
                RelayHostJoin.Instance.OnPlayersUpdated -= HandlePlayersUpdated;
            }

            UnsubscribeAllTrackedPlayers();
        }

        private void EnsureWrappersInitialized()
        {
            if (CurrentPhase == null)
            {
                CurrentPhase = new FusionNetValue<MatchPhase>(() => IsSpawned ? NetPhase : MatchPhase.Lobby, MatchPhase.Lobby);
            }

            if (WinnerClientId == null)
            {
                WinnerClientId = new FusionNetValue<ulong>(() => IsSpawned ? NetWinnerClientId : NoWinnerClientId, NoWinnerClientId);
            }

            if (IsDraw == null)
            {
                IsDraw = new FusionNetValue<bool>(() => IsSpawned && (bool)NetIsDraw, false);
            }

            if (SyncedConnectedCount == null)
            {
                SyncedConnectedCount = new FusionNetValue<int>(() => IsSpawned ? NetConnectedCount : 1, 1);
            }
        }

        /// <summary>
        /// Master-only: transitions from Lobby/MatchOver into Waves and clears previous match result.
        /// </summary>
        public void StartWavesPhase()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            NetWinnerClientId = NoWinnerClientId;
            NetIsDraw = false;
            NetPhase = MatchPhase.Waves;
            RPC_BroadcastPhase(MatchPhase.Waves);
        }

        /// <summary>
        /// Master-only: sets the authoritative match phase.
        /// </summary>
        public void SetPhase(MatchPhase nextPhase)
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            if (NetPhase == nextPhase)
            {
                return;
            }

            NetPhase = nextPhase;
            RPC_BroadcastPhase(nextPhase);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastPhase(MatchPhase phase)
        {
            currentPhaseView = phase;
            CurrentPhase?.NotifyExplicit(CurrentPhase.Value, phase);
            OnPhaseChanged?.Invoke(phase);
        }

        /// <summary>
        /// Master-only: records duel winner/draw outcome and enters MatchOver.
        /// </summary>
        public void SetMatchResult(ulong winnerClientId, bool isDraw)
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            NetIsDraw = isDraw;
            NetWinnerClientId = isDraw ? NoWinnerClientId : winnerClientId;
            NetPhase = MatchPhase.MatchOver;
            RPC_BroadcastPhase(MatchPhase.MatchOver);
        }

        /// <summary>
        /// Master-only: resets winner/draw fields and sets the next phase cleanly (used by Rematch).
        /// </summary>
        public void ResetMatchState(MatchPhase nextPhase = MatchPhase.Waves)
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            NetIsDraw = false;
            NetWinnerClientId = NoWinnerClientId;
            NetPhase = nextPhase;
            RPC_BroadcastPhase(nextPhase);
        }

        /// <summary>
        /// Master-only: checks whether all connected players (meeting requiredPlayers) are Ready for PvP.
        /// Transitions once to DuelCountdown when ready.
        /// </summary>
        public void NotifyReadyStateChanged()
        {
            if (!IsServer || !IsSpawned || Runner == null)
            {
                return;
            }

            MatchPhase phase = NetPhase;
            if (phase != MatchPhase.Waves && phase != MatchPhase.Shop && phase != MatchPhase.WaitingForOpponent)
            {
                return;
            }

            BindConnectedPlayers();

            IReadOnlyList<NetworkKnightOwner> knights = NetworkKnightOwner.ActiveKnights;
            if (knights.Count < requiredPlayers)
            {
                return;
            }

            for (int i = 0; i < knights.Count; i++)
            {
                NetworkKnightOwner knight = knights[i];
                if (knight == null || !knight.IsSpawned || !knight.TryGetComponent(out PlayerMatchProgress progress))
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

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RequestCheckReadyState()
        {
            NotifyReadyStateChanged();
        }

        private void HandlePlayersUpdated()
        {
            RefreshConnectedCount();
            BindConnectedPlayers();
        }

        private void RefreshConnectedCount()
        {
            if (!IsServer || !IsSpawned || Runner == null)
            {
                return;
            }

            int count = 0;
            foreach (PlayerRef _ in Runner.ActivePlayers)
            {
                count++;
            }

            if (Runner.SessionInfo.IsValid)
            {
                count = Mathf.Max(count, Runner.SessionInfo.PlayerCount);
            }

            NetConnectedCount = Mathf.Max(1, count);
        }

        private void HandleKnightSpawned(NetworkKnightOwner knight)
        {
            RefreshConnectedCount();
            BindKnight(knight);
            trackedPlayerCountView = _trackedPlayers.Count;
        }

        private void HandleKnightDespawned(NetworkKnightOwner knight)
        {
            RefreshConnectedCount();
            if (knight != null)
            {
                UnbindPlayer(knight.OwnerClientId);
            }

            trackedPlayerCountView = _trackedPlayers.Count;
        }

        private void BindConnectedPlayers()
        {
            IReadOnlyList<NetworkKnightOwner> knights = NetworkKnightOwner.ActiveKnights;
            for (int i = 0; i < knights.Count; i++)
            {
                BindKnight(knights[i]);
            }

            trackedPlayerCountView = _trackedPlayers.Count;
        }

        private void BindKnight(NetworkKnightOwner knight)
        {
            if (knight == null || !knight.IsSpawned || !knight.TryGetComponent(out PlayerMatchProgress progress))
            {
                return;
            }

            ulong playerId = knight.OwnerClientId;
            if (_trackedPlayers.TryGetValue(playerId, out PlayerMatchProgress existing))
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
            _trackedPlayers[playerId] = progress;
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
            if (isReady && IsServer)
            {
                NotifyReadyStateChanged();
            }
        }

        private void OnNetPhaseChanged()
        {
            SyncDebugViews();
            CurrentPhase?.NotifyIfChanged();
            OnPhaseChanged?.Invoke(NetPhase);
        }

        private void OnNetWinnerChanged()
        {
            SyncDebugViews();
            WinnerClientId?.NotifyIfChanged();
            OnMatchResultChanged?.Invoke(NetWinnerClientId, (bool)NetIsDraw);
        }

        private void OnNetDrawChanged()
        {
            SyncDebugViews();
            IsDraw?.NotifyIfChanged();
            OnMatchResultChanged?.Invoke(NetWinnerClientId, (bool)NetIsDraw);
        }

        private void SyncDebugViews()
        {
            currentPhaseView = CurrentPhase != null ? CurrentPhase.Value : MatchPhase.Lobby;
            winnerClientIdView = WinnerClientId != null ? WinnerClientId.Value : NoWinnerClientId;
            isDrawView = IsDraw != null && IsDraw.Value;
        }

        [ContextMenu("Debug: Start Waves Phase")]
        private void DebugStartWavesPhase()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[NetworkMatchManager] Start Waves Phase only works on a spawned Master/Host.");
                return;
            }

            StartWavesPhase();
        }

        [ContextMenu("Debug: Force Check Ready")]
        private void DebugCheckReady()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[NetworkMatchManager] Force Check Ready only works on a spawned Master/Host.");
                return;
            }

            NotifyReadyStateChanged();
        }

        [ContextMenu("Debug: Reset To Lobby")]
        private void DebugResetToLobby()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[NetworkMatchManager] Reset To Lobby only works on a spawned Master/Host.");
                return;
            }

            ResetMatchState(MatchPhase.Lobby);
        }
    }
}
