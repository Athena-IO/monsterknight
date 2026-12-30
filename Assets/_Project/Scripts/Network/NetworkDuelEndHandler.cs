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
    /// Master-authoritative PvP duel outcome detector placed on MatchManager under Photon Fusion 2.
    /// Monitors NetworkPlayerHealth across active knights and evaluates KOs in LateUpdate so simultaneous KOs resolve as Draw.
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

        public event Action<ulong, bool> OnDuelEnded;

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsServer => IsSpawned && Object.HasStateAuthority;

        private readonly Dictionary<ulong, NetworkPlayerHealth> _trackedHealth = new Dictionary<ulong, NetworkPlayerHealth>();
        private bool _evaluationPending;

        private void Awake()
        {
            ResolveMatchManager();
        }

        public override void Spawned()
        {
            ResolveMatchManager();

            if (matchManager != null)
            {
                matchManager.OnPhaseChanged += HandlePhaseChanged;
            }

            NetworkKnightOwner.OnAnyKnightSpawned -= HandleKnightSpawned;
            NetworkKnightOwner.OnAnyKnightSpawned += HandleKnightSpawned;
            NetworkKnightOwner.OnAnyKnightDespawned -= HandleKnightDespawned;
            NetworkKnightOwner.OnAnyKnightDespawned += HandleKnightDespawned;

            BindConnectedPlayers();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
            }

            NetworkKnightOwner.OnAnyKnightSpawned -= HandleKnightSpawned;
            NetworkKnightOwner.OnAnyKnightDespawned -= HandleKnightDespawned;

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

        public void ResetOutcomeState()
        {
            _evaluationPending = false;
            duelEndedFiredView = false;
            lastWinnerClientIdView = NetworkMatchManager.NoWinnerClientId;
            lastIsDrawView = false;
        }

        /// <summary>
        /// Allows a knight owner to notify MasterClient immediately on local lethal damage in Shared Mode.
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_NotifyPlayerKnockedOut()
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

            _evaluationPending = true;
        }

        private void HandlePhaseChanged(MatchPhase phase)
        {
            if (phase == MatchPhase.PvP)
            {
                ResetOutcomeState();
                BindConnectedPlayers();
            }
            else if (phase == MatchPhase.Waves || phase == MatchPhase.Lobby)
            {
                ResetOutcomeState();
            }
        }

        private void HandleKnightSpawned(NetworkKnightOwner knight)
        {
            BindKnight(knight);
            trackedPlayersView = _trackedHealth.Count;
        }

        private void HandleKnightDespawned(NetworkKnightOwner knight)
        {
            if (knight != null)
            {
                UnbindPlayer(knight.OwnerClientId);
            }

            trackedPlayersView = _trackedHealth.Count;
        }

        private void BindConnectedPlayers()
        {
            IReadOnlyList<NetworkKnightOwner> knights = NetworkKnightOwner.ActiveKnights;
            for (int i = 0; i < knights.Count; i++)
            {
                BindKnight(knights[i]);
            }

            trackedPlayersView = _trackedHealth.Count;
        }

        private void BindKnight(NetworkKnightOwner knight)
        {
            if (knight == null || !knight.IsSpawned || !knight.TryGetComponent(out NetworkPlayerHealth netHealth))
            {
                return;
            }

            ulong playerId = knight.OwnerClientId;
            if (_trackedHealth.TryGetValue(playerId, out NetworkPlayerHealth existing))
            {
                if (existing == netHealth)
                {
                    return;
                }

                if (existing != null)
                {
                    existing.OnSyncedHealthChanged -= HandleAnyPlayerHealthChanged;
                }
            }

            netHealth.OnSyncedHealthChanged -= HandleAnyPlayerHealthChanged;
            netHealth.OnSyncedHealthChanged += HandleAnyPlayerHealthChanged;
            _trackedHealth[playerId] = netHealth;
        }

        private void UnbindPlayer(ulong clientId)
        {
            if (_trackedHealth.TryGetValue(clientId, out NetworkPlayerHealth health))
            {
                if (health != null)
                {
                    health.OnSyncedHealthChanged -= HandleAnyPlayerHealthChanged;
                }

                _trackedHealth.Remove(clientId);
            }
        }

        private void UnsubscribeAll()
        {
            foreach (KeyValuePair<ulong, NetworkPlayerHealth> pair in _trackedHealth)
            {
                if (pair.Value != null)
                {
                    pair.Value.OnSyncedHealthChanged -= HandleAnyPlayerHealthChanged;
                }
            }

            _trackedHealth.Clear();
            trackedPlayersView = 0;
        }

        private void HandleAnyPlayerHealthChanged(float currentHp, float maxHp)
        {
            if (!IsServer || !IsSpawned || currentHp > 0f)
            {
                return;
            }

            ResolveMatchManager();
            if (matchManager == null || matchManager.CurrentPhase.Value != MatchPhase.PvP)
            {
                return;
            }

            _evaluationPending = true;
        }

        private void EvaluateDuelOutcome()
        {
            ResolveMatchManager();
            if (matchManager == null || matchManager.CurrentPhase.Value != MatchPhase.PvP)
            {
                return;
            }

            IReadOnlyList<NetworkKnightOwner> knights = NetworkKnightOwner.ActiveKnights;
            int aliveCount = 0;
            int deadCount = 0;
            ulong lastAliveClientId = NetworkMatchManager.NoWinnerClientId;

            for (int i = 0; i < knights.Count; i++)
            {
                NetworkKnightOwner knight = knights[i];
                if (knight == null || !knight.IsSpawned || !knight.TryGetComponent(out NetworkPlayerHealth health))
                {
                    continue;
                }

                if (health.IsAlive)
                {
                    aliveCount++;
                    lastAliveClientId = knight.OwnerClientId;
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
            RPC_NotifyDuelEnded(winnerClientId, isDraw);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyDuelEnded(ulong winnerClientId, bool isDraw)
        {
            duelEndedFiredView = true;
            lastWinnerClientIdView = winnerClientId;
            lastIsDrawView = isDraw;

            NetworkKnightOwner localKnight = NetworkKnightOwner.LocalKnight;
            if (localKnight != null && localKnight.TryGetComponent(out PlayerUiFocusBridge focusBridge))
            {
                focusBridge.EnterUiMode(disableSecondWind: true);
            }

            OnDuelEnded?.Invoke(winnerClientId, isDraw);
        }

        private void ResolveMatchManager()
        {
            if (matchManager == null)
            {
                matchManager = GetComponent<NetworkMatchManager>() ?? NetworkMatchManager.Instance;
            }
        }

        [ContextMenu("Debug: Test End Duel (Enter PvP + Kill Local Player)")]
        private void DebugTestEndDuel()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[NetworkDuelEndHandler] Debug test only works on a spawned Master/Host.");
                return;
            }

            ResolveMatchManager();
            if (matchManager != null && matchManager.CurrentPhase.Value != MatchPhase.PvP)
            {
                matchManager.SetPhase(MatchPhase.PvP);
            }

            NetworkKnightOwner localPlayer = NetworkKnightOwner.LocalKnight;
            if (localPlayer != null && localPlayer.TryGetComponent(out HealthComponent health))
            {
                health.TakeDamage(health.MaxHp + 100f, localPlayer.transform.position);
            }
        }
    }
}
