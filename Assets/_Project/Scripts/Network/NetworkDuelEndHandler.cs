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
        /// Fired on Host and all clients ONLY when the full match ends (2-0, 2-1, or isolated duel with no Bo3 tracker).
        /// WinnerScreenUI listens to this so REMATCH cannot be clicked during mid-match round transitions.
        /// </summary>
        public event Action<ulong, bool> OnDuelEnded;

        /// <summary>
        /// Fired on Host and all clients after EVERY duel round ends (including Round 1->2 and 2->3 transitions):
        /// (winnerClientId, isDraw, p1Score, p2Score, currentOrNextRound, isMatchOver).
        /// </summary>
        public event Action<ulong, bool, int, int, int, bool> OnRoundEnded;

        private readonly Dictionary<ulong, HealthComponent> _trackedHealth = new();
        private bool _evaluationPending;
        private bool _hasEndedThisRound;
        private BestOfThreeMatchTracker _bestOfThree;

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
            _hasEndedThisRound = false;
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
            _hasEndedThisRound = false;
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
            if (_hasEndedThisRound || matchManager == null || matchManager.CurrentPhase.Value != MatchPhase.PvP || NetworkManager == null)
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

            _hasEndedThisRound = true;

            // Record Best-of-3 score on Server BEFORE notifying clients so both Host and Client
            // know whether this is a mid-match round transition or the true final MatchOver!
            bool isMatchOver = true;
            int p1Score = 0;
            int p2Score = 0;
            int roundNum = 1;

            if (_bestOfThree != null && _bestOfThree.IsSpawned)
            {
                isMatchOver = _bestOfThree.RecordDuelResultServer(winnerClientId, isDraw);
                p1Score = _bestOfThree.Player1Score.Value;
                p2Score = _bestOfThree.Player2Score.Value;
                roundNum = _bestOfThree.CurrentRound.Value;
            }

            if (isMatchOver)
            {
                matchManager.SetMatchResult(winnerClientId, isDraw);
            }

            NotifyDuelEndedRpc(winnerClientId, isDraw, p1Score, p2Score, roundNum, isMatchOver);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void NotifyDuelEndedRpc(
            ulong winnerClientId,
            bool isDraw,
            int p1Score,
            int p2Score,
            int roundNumber,
            bool isMatchOver)
        {
            _hasEndedThisRound = true;
            duelEndedFiredView = true;
            lastWinnerClientIdView = winnerClientId;
            lastIsDrawView = isDraw;

            // Immediately clear active DOTs/Lightning/Slow/skills on local player so nobody dies during transitions.
            if (NetworkManager != null && NetworkManager.LocalClient?.PlayerObject != null)
            {
                NetworkObject localObj = NetworkManager.LocalClient.PlayerObject;
                if (localObj.TryGetComponent(out NetworkSkillSync skillSync))
                {
                    skillSync.ClearCombatStateForNewRound();
                }
                else if (localObj.TryGetComponent(out SwordEnchantSystem enchants))
                {
                    enchants.ClearIncomingDebuffs();
                }

                if (localObj.TryGetComponent(out PlayerSwordSkills skills))
                {
                    skills.CancelActiveSkill();
                }

                if (localObj.TryGetComponent(out PlayerBlockParry blockParry))
                {
                    blockParry.CancelBlock();
                }

                if (localObj.TryGetComponent(out NetworkPvPCombat pvpCombat))
                {
                    pvpCombat.ClearLastServerHit();
                }

                if (isMatchOver && localObj.TryGetComponent(out PlayerUiFocusBridge focusBridge))
                {
                    focusBridge.EnterUiMode(disableSecondWind: true);
                }
            }

            if (IsServer && NetworkManager != null)
            {
                IReadOnlyList<NetworkClient> clients = NetworkManager.ConnectedClientsList;
                for (int i = 0; i < clients.Count; i++)
                {
                    NetworkObject pObj = clients[i].PlayerObject;
                    if (pObj == null) continue;
                    if (pObj.TryGetComponent(out NetworkSkillSync s)) s.ClearCombatStateForNewRound();
                    if (pObj.TryGetComponent(out NetworkPvPCombat c)) c.ClearLastServerHit();
                }
            }

            OnRoundEnded?.Invoke(winnerClientId, isDraw, p1Score, p2Score, roundNumber, isMatchOver);

            // Only raise OnDuelEnded (which opens WinnerScreenUI + clickable REMATCH) when the full match is over!
            if (isMatchOver)
            {
                OnDuelEnded?.Invoke(winnerClientId, isDraw);
            }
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

            if (_bestOfThree == null)
            {
                _bestOfThree = GetComponent<BestOfThreeMatchTracker>() ?? FindFirstObjectByType<BestOfThreeMatchTracker>();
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
