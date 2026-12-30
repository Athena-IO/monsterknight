using System;
using System.Collections.Generic;
using MonsterKnight.Combat;
using MonsterKnight.Economy;
using MonsterKnight.Match;
using MonsterKnight.Player;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Coordinates clean online Rematch resets on MatchManager.
    /// Tracks rematch votes, resets stats/cards/health/progress/UI focus on both players,
    /// teleports both knights back to Arena_A / Arena_B, and transitions MatchPhase back to Waves.
    /// </summary>
    public class NetworkRematchController : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private NetworkMatchManager matchManager;
        [SerializeField] private PvPTeleportController teleportController;
        [SerializeField] private PvPDuelCountdown duelCountdown;
        [SerializeField] private NetworkDuelEndHandler duelEndHandler;
        [SerializeField] private BestOfThreeMatchTracker bestOfThree;
        [SerializeField] private PreDuelSafeHubController safeHubController;

        [Header("Settings")]
        [Tooltip("If true, all connected players must request Rematch before resetting.")]
        [SerializeField] private bool requireAllPlayersVote = true;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private int rematchVotesView;
        [SerializeField] private int rematchCountView;

        public readonly NetworkVariable<int> RematchVotesCount = new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        /// <summary>
        /// Fired on all clients when rematch vote count changes: (currentVotes, connectedPlayerCount).
        /// </summary>
        public event Action<int, int> OnRematchVotesChanged;

        /// <summary>
        /// Fired on Host and all clients when a rematch resets the match (hook for WaveSpawner/Wallet/DraftFlow in SYNC-P3).
        /// </summary>
        public event Action OnMatchReset;

        private readonly HashSet<ulong> _rematchVotes = new();

        private void Awake()
        {
            ResolveReferences();
        }

        public override void OnNetworkSpawn()
        {
            ResolveReferences();
            RematchVotesCount.OnValueChanged -= HandleVotesChanged;
            RematchVotesCount.OnValueChanged += HandleVotesChanged;

            if (IsServer && NetworkManager != null)
            {
                NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
                NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;
            }

            rematchVotesView = RematchVotesCount.Value;
        }

        public override void OnNetworkDespawn()
        {
            RematchVotesCount.OnValueChanged -= HandleVotesChanged;

            if (NetworkManager != null)
            {
                NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            }

            _rematchVotes.Clear();
        }

        /// <summary>
        /// Client/Host UI entry point: requests a rematch vote for the local player.
        /// </summary>
        public void RequestRematch()
        {
            if (!IsSpawned)
            {
                return;
            }

            RequestRematchServerRpc();
        }

        /// <summary>
        /// Server-only: forces an immediate clean rematch reset regardless of vote count.
        /// </summary>
        public void ForceRematch()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            ExecuteRematchServer();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void RequestRematchServerRpc(RpcParams rpcParams = default)
        {
            if (!IsServer || NetworkManager == null)
            {
                return;
            }

            ResolveReferences();
            if (matchManager == null || matchManager.CurrentPhase.Value != MatchPhase.MatchOver)
            {
                return;
            }

            ulong senderId = rpcParams.Receive.SenderClientId;
            _rematchVotes.Add(senderId);
            RematchVotesCount.Value = _rematchVotes.Count;
            rematchVotesView = _rematchVotes.Count;

            int requiredVotes = requireAllPlayersVote
                ? Mathf.Max(1, NetworkManager.ConnectedClientsList.Count)
                : 1;

            if (_rematchVotes.Count >= requiredVotes)
            {
                ExecuteRematchServer();
            }
        }

        private void ExecuteRematchServer()
        {
            ResolveReferences();

            _rematchVotes.Clear();
            RematchVotesCount.Value = 0;
            rematchVotesView = 0;

            if (bestOfThree != null)
            {
                bestOfThree.ResetMatchScoresServer();
            }

            if (safeHubController != null)
            {
                safeHubController.ResetHubForRematchServer();
            }

            if (duelCountdown != null)
            {
                duelCountdown.ResetCountdown();
            }

            if (duelEndHandler != null)
            {
                duelEndHandler.ResetOutcomeState();
            }

            if (NetworkManager != null)
            {
                IReadOnlyList<NetworkClient> clients = NetworkManager.ConnectedClientsList;
                for (int i = 0; i < clients.Count; i++)
                {
                    NetworkObject playerObj = clients[i].PlayerObject;
                    if (playerObj != null && playerObj.TryGetComponent(out NetworkPlayerStatsSync statsSync))
                    {
                        statsSync.ResetAuthoritativeStatsServer();
                    }
                }
            }

            ResetPlayersForRematchRpc();

            if (teleportController != null)
            {
                teleportController.TeleportBackToWaveArenas();
            }

            if (matchManager != null)
            {
                matchManager.ResetMatchState(MatchPhase.Waves);
            }
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ResetPlayersForRematchRpc()
        {
            if (NetworkManager == null)
            {
                return;
            }

            MonsterKnight.Enemies.WaveSpawner spawner = FindFirstObjectByType<MonsterKnight.Enemies.WaveSpawner>(FindObjectsInactive.Include);
            if (spawner != null)
            {
                spawner.StopInterWaveCountdown();
                spawner.ResetSequence();
            }

            NetworkObject localPlayer = NetworkManager.LocalClient?.PlayerObject;
            if (localPlayer != null)
            {
                ResetPlayerObject(localPlayer, isLocalOwner: true);
            }

            if (IsServer)
            {
                IReadOnlyList<NetworkClient> clients = NetworkManager.ConnectedClientsList;
                for (int i = 0; i < clients.Count; i++)
                {
                    NetworkObject playerObj = clients[i].PlayerObject;
                    if (playerObj != null && playerObj != localPlayer)
                    {
                        ResetPlayerObject(playerObj, isLocalOwner: false);
                    }
                }
            }

            rematchCountView++;
            OnMatchReset?.Invoke();
        }

        private static void ResetPlayerObject(NetworkObject playerObject, bool isLocalOwner)
        {
            if (playerObject.TryGetComponent(out RuntimePlayerStats runtimeStats))
            {
                runtimeStats.ResetToBase();
            }

            if (playerObject.TryGetComponent(out PlayerUpgradeReceiver upgradeReceiver))
            {
                upgradeReceiver.ClearAppliedCards();
            }

            if (playerObject.TryGetComponent(out CurrencyWallet wallet))
            {
                wallet.ResetWallet();
            }

            if (playerObject.TryGetComponent(out NetworkSkillSync skillSync))
            {
                skillSync.ResetForRematch();
            }
            else
            {
                if (playerObject.TryGetComponent(out PlayerSwordSkills skills))
                {
                    skills.ResetForRematch();
                }

                if (playerObject.TryGetComponent(out SwordEnchantSystem enchants))
                {
                    enchants.ResetForRematch();
                }
            }

            if (playerObject.TryGetComponent(out MeleeComboState comboState))
            {
                comboState.ResetCombo();
            }

            if (playerObject.TryGetComponent(out PlayerBlockParry blockParry))
            {
                blockParry.CancelBlock();
            }

            if (playerObject.TryGetComponent(out NetworkPvPCombat pvpCombat))
            {
                pvpCombat.ClearLastServerHit();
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

        private void HandleClientDisconnected(ulong clientId)
        {
            if (!IsServer)
            {
                return;
            }

            if (_rematchVotes.Remove(clientId))
            {
                RematchVotesCount.Value = _rematchVotes.Count;
                rematchVotesView = _rematchVotes.Count;
            }
        }

        private void HandleVotesChanged(int previous, int next)
        {
            rematchVotesView = next;
            int totalPlayers = NetworkManager != null ? Mathf.Max(1, NetworkManager.ConnectedClientsList.Count) : 2;
            OnRematchVotesChanged?.Invoke(next, totalPlayers);
        }

        private void ResolveReferences()
        {
            if (matchManager == null)
            {
                matchManager = GetComponent<NetworkMatchManager>() ?? NetworkMatchManager.Instance;
            }

            if (teleportController == null)
            {
                teleportController = GetComponent<PvPTeleportController>();
            }

            if (duelCountdown == null)
            {
                duelCountdown = GetComponent<PvPDuelCountdown>();
            }

            if (duelEndHandler == null)
            {
                duelEndHandler = GetComponent<NetworkDuelEndHandler>();
            }

            if (bestOfThree == null)
            {
                bestOfThree = GetComponent<BestOfThreeMatchTracker>() ?? FindFirstObjectByType<BestOfThreeMatchTracker>();
            }

            if (safeHubController == null)
            {
                safeHubController = GetComponent<PreDuelSafeHubController>() ?? FindFirstObjectByType<PreDuelSafeHubController>();
            }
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
