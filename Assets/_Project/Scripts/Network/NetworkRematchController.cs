using System;
using System.Collections.Generic;
using Fusion;
using MonsterKnight.Combat;
using MonsterKnight.Match;
using MonsterKnight.Player;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Coordinates clean online Rematch resets on MatchManager under Photon Fusion 2 (Shared Mode).
    /// </summary>
    public class NetworkRematchController : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private NetworkMatchManager matchManager;
        [SerializeField] private PvPTeleportController teleportController;
        [SerializeField] private PvPDuelCountdown duelCountdown;
        [SerializeField] private NetworkDuelEndHandler duelEndHandler;

        [Header("Settings")]
        [SerializeField] private bool requireAllPlayersVote = true;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private int rematchVotesView;
        [SerializeField] private int rematchCountView;

        [Networked, OnChangedRender(nameof(HandleVotesRender))]
        private int NetRematchVotesCount { get; set; }

        public FusionNetValue<int> RematchVotesCount { get; private set; }

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsServer => IsSpawned && Object.HasStateAuthority;

        public event Action<int, int> OnRematchVotesChanged;
        public event Action OnMatchReset;

        private readonly HashSet<ulong> _rematchVotes = new HashSet<ulong>();

        private void Awake()
        {
            ResolveReferences();
            EnsureWrapper();
        }

        public override void Spawned()
        {
            ResolveReferences();
            EnsureWrapper();

            if (Object.HasStateAuthority)
            {
                NetRematchVotesCount = 0;
            }

            RematchVotesCount.SyncBaseline();
            rematchVotesView = RematchVotesCount.Value;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _rematchVotes.Clear();
        }

        private void EnsureWrapper()
        {
            if (RematchVotesCount == null)
            {
                RematchVotesCount = new FusionNetValue<int>(() => IsSpawned ? NetRematchVotesCount : 0, 0);
            }
        }

        public void RequestRematch()
        {
            if (!IsSpawned)
            {
                return;
            }

            ulong senderId = NetworkKnightOwner.LocalKnight != null
                ? NetworkKnightOwner.LocalKnight.OwnerClientId
                : (Runner != null && Runner.LocalPlayer.IsValid ? (ulong)Runner.LocalPlayer.PlayerId : 0UL);
            RPC_RequestRematch(senderId);
        }

        public void ForceRematch()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            ExecuteRematchServer();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestRematch(ulong senderId)
        {
            if (!IsServer)
            {
                return;
            }

            ResolveReferences();
            if (matchManager == null || matchManager.CurrentPhase.Value != MatchPhase.MatchOver)
            {
                return;
            }

            _rematchVotes.Add(senderId);
            NetRematchVotesCount = _rematchVotes.Count;
            rematchVotesView = _rematchVotes.Count;
            HandleVotesRender();

            int activeCount = Mathf.Max(1, NetworkKnightOwner.ActiveKnights.Count);
            int requiredVotes = requireAllPlayersVote ? activeCount : 1;

            if (_rematchVotes.Count >= requiredVotes)
            {
                ExecuteRematchServer();
            }
        }

        private void ExecuteRematchServer()
        {
            ResolveReferences();

            _rematchVotes.Clear();
            NetRematchVotesCount = 0;
            rematchVotesView = 0;
            HandleVotesRender();

            if (duelCountdown != null)
            {
                duelCountdown.ResetCountdown();
            }

            if (duelEndHandler != null)
            {
                duelEndHandler.ResetOutcomeState();
            }

            BestOfThreeMatchTracker bo3 = GetComponent<BestOfThreeMatchTracker>();
            if (bo3 != null && bo3.IsServer)
            {
                bo3.ResetMatchScoresServer();
            }

            RPC_ResetPlayersForRematch();

            if (teleportController != null)
            {
                teleportController.TeleportBackToWaveArenas();
            }

            if (matchManager != null)
            {
                matchManager.ResetMatchState(MatchPhase.Waves);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ResetPlayersForRematch()
        {
            IReadOnlyList<NetworkKnightOwner> knights = NetworkKnightOwner.ActiveKnights;
            for (int i = 0; i < knights.Count; i++)
            {
                NetworkKnightOwner knight = knights[i];
                if (knight != null && knight.IsSpawned)
                {
                    ResetPlayerObject(knight.gameObject, knight.IsOwner);
                }
            }

            rematchCountView++;
            OnMatchReset?.Invoke();
        }

        private static void ResetPlayerObject(GameObject playerObject, bool isLocalOwner)
        {
            if (playerObject.TryGetComponent(out RuntimePlayerStats runtimeStats))
            {
                runtimeStats.ResetToBase();
            }

            if (playerObject.TryGetComponent(out PlayerUpgradeReceiver upgradeReceiver))
            {
                upgradeReceiver.ClearAppliedCards();
            }

            if (playerObject.TryGetComponent(out HealthComponent health))
            {
                float baseMaxHp = runtimeStats != null ? runtimeStats.MaxHp : health.MaxHp;
                health.Initialize(baseMaxHp);
            }

            if (isLocalOwner)
            {
                if (playerObject.TryGetComponent(out PlayerMatchProgress progress))
                {
                    progress.ResetForRematch();
                }

                if (playerObject.TryGetComponent(out NetworkSkillSync skillSync))
                {
                    skillSync.ResetForRematch();
                }

                if (playerObject.TryGetComponent(out PlayerUiFocusBridge focusBridge))
                {
                    focusBridge.ExitUiMode(wavePhaseActive: true);
                }
                else if (playerObject.TryGetComponent(out SecondWindRespawn secondWind))
                {
                    secondWind.SetWavePhaseActive(true);
                }
            }
            else if (playerObject.TryGetComponent(out SecondWindRespawn remoteSecondWind))
            {
                remoteSecondWind.SetWavePhaseActive(true);
            }
        }

        private void HandleVotesRender()
        {
            RematchVotesCount?.NotifyIfChanged();
            rematchVotesView = NetRematchVotesCount;
            int totalPlayers = Mathf.Max(1, NetworkKnightOwner.ActiveKnights.Count);
            OnRematchVotesChanged?.Invoke(NetRematchVotesCount, totalPlayers);
        }

        private void ResolveReferences()
        {
            if (matchManager == null) matchManager = GetComponent<NetworkMatchManager>() ?? NetworkMatchManager.Instance;
            if (teleportController == null) teleportController = GetComponent<PvPTeleportController>();
            if (duelCountdown == null) duelCountdown = GetComponent<PvPDuelCountdown>();
            if (duelEndHandler == null) duelEndHandler = GetComponent<NetworkDuelEndHandler>();
        }

        [ContextMenu("Debug: Request Rematch")]
        private void DebugRequestRematch()
        {
            if (!IsSpawned)
            {
                Debug.LogWarning("[NetworkRematchController] Request Rematch only works on a spawned session.");
                return;
            }

            RequestRematch();
        }
    }
}
