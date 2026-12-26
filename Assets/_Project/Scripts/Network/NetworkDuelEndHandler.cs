using System;
using System.Collections.Generic;
using MonsterKnight.Combat;
using MonsterKnight.Match;
using MonsterKnight.Player;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Server-authoritative PvP duel outcome detector placed on MatchManager.
    /// Evaluates deaths at the end of the frame (LateUpdate) so simultaneous KOs cleanly resolve as a Draw,
    /// sets MatchOver on NetworkMatchManager, and unlocks the cursor on both clients via PlayerUiFocusBridge.
    /// </summary>
    public class NetworkDuelEndHandler : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private NetworkMatchManager matchManager;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private int trackedPlayersView;
        [SerializeField] private bool duelEndedFiredView;
        [SerializeField] private ulong lastWinnerClientIdView = NetworkMatchManager.NoWinnerClientId;
        [SerializeField] private bool lastIsDrawView;

        /// <summary>
        /// Fired on Host and all clients when a duel ends: (winnerClientId, isDraw).
        /// </summary>
        public event Action<ulong, bool> OnDuelEnded;

        private readonly Dictionary<ulong, HealthComponent> _trackedHealth = new();
        private bool _evaluationPending;

        private void Awake()
        {
            ResolveMatchManager();
        }

        public override void OnNetworkSpawn()
        {
            ResolveMatchManager();

            if (matchManager != null)
            {
                matchManager.OnPhaseChanged += HandlePhaseChanged;
            }

            if (IsServer && NetworkManager != null)
            {
                NetworkManager.OnClientConnectedCallback += HandleClientConnected;
                NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;
                BindConnectedPlayers();
            }
        }

        public override void OnNetworkDespawn()
        {
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
            }

            if (NetworkManager != null)
            {
                NetworkManager.OnClientConnectedCallback -= HandleClientConnected;
                NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            }

            _evaluationPending = false;
            UnsubscribeAll();
        }

        private void OnDestroy()
        {
            UnsubscribeAll();
        }

        private void LateUpdate()
        {
            if (!_evaluationPending || !IsServer || !IsSpawned)
            {
                return;
            }

            _evaluationPending = false;
            EvaluateDuelOutcome();
        }

        /// <summary>
        /// Clears local debug outcome flags cleanly (used by Rematch).
        /// </summary>
        public void ResetOutcomeState()
        {
            _evaluationPending = false;
            duelEndedFiredView = false;
            lastWinnerClientIdView = NetworkMatchManager.NoWinnerClientId;
            lastIsDrawView = false;
        }

        private void HandlePhaseChanged(MatchPhase phase)
        {
            if (phase == MatchPhase.PvP)
            {
                ResetOutcomeState();
                if (IsServer)
                {
                    BindConnectedPlayers();
                }
            }
            else if (phase == MatchPhase.Waves || phase == MatchPhase.Lobby)
            {
                ResetOutcomeState();
            }
        }

        private void HandleClientConnected(ulong clientId)
        {
            BindPlayer(clientId);
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            UnbindPlayer(clientId);
            trackedPlayersView = _trackedHealth.Count;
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

            trackedPlayersView = _trackedHealth.Count;
        }

        private void BindPlayer(ulong clientId)
        {
            if (NetworkManager == null || !NetworkManager.ConnectedClients.TryGetValue(clientId, out NetworkClient client))
            {
                return;
            }

            if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out HealthComponent health))
            {
                return;
            }

            if (_trackedHealth.TryGetValue(clientId, out HealthComponent existing))
            {
                if (existing == health)
                {
                    return;
                }

                if (existing != null)
                {
                    existing.OnDied -= HandleAnyPlayerDied;
                }
            }

            health.OnDied -= HandleAnyPlayerDied;
            health.OnDied += HandleAnyPlayerDied;
            _trackedHealth[clientId] = health;
        }

        private void UnbindPlayer(ulong clientId)
        {
            if (_trackedHealth.TryGetValue(clientId, out HealthComponent health))
            {
                if (health != null)
                {
                    health.OnDied -= HandleAnyPlayerDied;
                }

                _trackedHealth.Remove(clientId);
            }
        }

        private void UnsubscribeAll()
        {
            foreach (KeyValuePair<ulong, HealthComponent> pair in _trackedHealth)
            {
                if (pair.Value != null)
                {
                    pair.Value.OnDied -= HandleAnyPlayerDied;
                }
            }

            _trackedHealth.Clear();
            trackedPlayersView = 0;
        }

        private void HandleAnyPlayerDied()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            ResolveMatchManager();
            if (matchManager == null || matchManager.CurrentPhase.Value != MatchPhase.PvP)
            {
                return;
            }

            // Defer evaluation until LateUpdate so simultaneous same-frame deaths resolve as a Draw.
            _evaluationPending = true;
        }

        private void EvaluateDuelOutcome()
        {
            ResolveMatchManager();
            if (matchManager == null || matchManager.CurrentPhase.Value != MatchPhase.PvP || NetworkManager == null)
            {
                return;
            }

            IReadOnlyList<NetworkClient> clients = NetworkManager.ConnectedClientsList;
            int aliveCount = 0;
            int deadCount = 0;
            ulong lastAliveClientId = NetworkMatchManager.NoWinnerClientId;

            for (int i = 0; i < clients.Count; i++)
            {
                NetworkClient client = clients[i];
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out HealthComponent health))
                {
                    continue;
                }

                if (health.IsAlive)
                {
                    aliveCount++;
                    lastAliveClientId = client.ClientId;
                }
                else
                {
                    deadCount++;
                }
            }

            if (deadCount == 0)
            {
                return;
            }

            bool isDraw;
            ulong winnerClientId;

            if (aliveCount == 0)
            {
                isDraw = true;
                winnerClientId = NetworkMatchManager.NoWinnerClientId;
            }
            else if (aliveCount == 1)
            {
                isDraw = false;
                winnerClientId = lastAliveClientId;
            }
            else
            {
                return;
            }

            matchManager.SetMatchResult(winnerClientId, isDraw);
            NotifyDuelEndedRpc(winnerClientId, isDraw);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void NotifyDuelEndedRpc(ulong winnerClientId, bool isDraw)
        {
            duelEndedFiredView = true;
            lastWinnerClientIdView = winnerClientId;
            lastIsDrawView = isDraw;

            if (NetworkManager != null && NetworkManager.LocalClient?.PlayerObject != null)
            {
                if (NetworkManager.LocalClient.PlayerObject.TryGetComponent(out PlayerUiFocusBridge focusBridge))
                {
                    focusBridge.EnterUiMode(disableSecondWind: true);
                }
            }

            OnDuelEnded?.Invoke(winnerClientId, isDraw);
        }

        private void ResolveMatchManager()
        {
            if (matchManager == null)
            {
                matchManager = GetComponent<NetworkMatchManager>();
            }

            if (matchManager == null)
            {
                matchManager = NetworkMatchManager.Instance;
            }
        }

        [ContextMenu("Debug: Test End Duel (Enter PvP + Kill Local Player)")]
        private void DebugTestEndDuel()
        {
            if (!IsServer || !IsSpawned || NetworkManager == null)
            {
                Debug.LogWarning("[NetworkDuelEndHandler] Debug test only works on a spawned Server/Host.");
                return;
            }

            ResolveMatchManager();
            if (matchManager != null && matchManager.CurrentPhase.Value != MatchPhase.PvP)
            {
                matchManager.SetPhase(MatchPhase.PvP);
            }

            NetworkObject localPlayer = NetworkManager.LocalClient?.PlayerObject;
            if (localPlayer != null && localPlayer.TryGetComponent(out HealthComponent health))
            {
                health.TakeDamage(health.MaxHp + 100f, localPlayer.transform.position);
            }
        }
    }
}
