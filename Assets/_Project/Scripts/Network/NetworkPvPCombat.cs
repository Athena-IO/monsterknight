using System;
using MonsterKnight.Combat;
using MonsterKnight.Core;
using MonsterKnight.Match;
using MonsterKnight.Player;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Handles server-authoritative melee hit registration, Block/Parry state sync, and Parry stagger
    /// during MatchPhase.PvP. Suppresses local damage on networked knights so damage is never applied twice.
    /// </summary>
    public class NetworkPvPCombat : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private PlayerBlockParry blockParry;
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private RuntimePlayerStats runtimeStats;
        [SerializeField] private NetworkPlayerStatsSync statsSync;

        [Header("Server Validation")]
        [Tooltip("Extra reach tolerance (meters) to compensate for online latency between attacker and target.")]
        [Min(0f)]
        [SerializeField] private float lagRangeBuffer = 1.5f;
        [Min(0.5f)]
        [SerializeField] private float fallbackAttackRange = 2.4f;
        [Tooltip("Small server-side forgiveness window (seconds) added to ParryWindow for online latency.")]
        [Min(0f)]
        [SerializeField] private float parryLatencyGrace = 0.05f;
        [Min(0f)]
        [SerializeField] private float fallbackParryCooldown = 0.35f;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private bool syncedIsBlockingView;
        [SerializeField] private int confirmedHitsCountView;
        [SerializeField] private float lastHitDamageView;
        [SerializeField] private string lastDefenseResultView = "None";
        [SerializeField] private ulong lastVictimClientIdView = ulong.MaxValue;

        public readonly NetworkVariable<bool> SyncedIsBlocking = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        /// <summary>
        /// Optional server-side damage modifier hook: (attacker, victim, baseDamage, hitPoint) -> finalDamage.
        /// </summary>
        public Func<NetworkObject, NetworkObject, float, Vector3, float> ServerDamageModifier;

        /// <summary>
        /// Fired on the server after a PvP hit is validated and applied: (attackerClientId, victimClientId, damage, hitPoint).
        /// </summary>
        public event Action<ulong, ulong, float, Vector3> OnPvPHitConfirmed;

        /// <summary>
        /// Fired on the server when a PvP hit is blocked (-75%): (attackerClientId, victimClientId, reducedDamage, hitPoint).
        /// </summary>
        public event Action<ulong, ulong, float, Vector3> OnPvPBlockConfirmed;

        /// <summary>
        /// Fired on the server when a PvP hit is parried (0% damage + attacker staggered): (attackerClientId, victimClientId, hitPoint).
        /// </summary>
        public event Action<ulong, ulong, Vector3> OnPvPParryConfirmed;

        private double _serverParryUntil = -1.0;
        private double _nextServerParryAllowedTime = -1.0;

        private void Awake()
        {
            ResolveReferences();
        }

        public override void OnNetworkSpawn()
        {
            ResolveReferences();

            SyncedIsBlocking.OnValueChanged += HandleSyncedBlockingChanged;
            syncedIsBlockingView = SyncedIsBlocking.Value;

            if (IsOwner)
            {
                if (meleeAttack != null)
                {
                    meleeAttack.ShouldApplyLocalDamage = HandleShouldApplyLocalDamage;
                    meleeAttack.OnHitTarget += HandleLocalHitTarget;
                }

                if (blockParry != null)
                {
                    blockParry.OnBlockStateChanged += HandleLocalBlockStateChanged;
                    SetBlockingStateServerRpc(blockParry.IsBlocking);
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            SyncedIsBlocking.OnValueChanged -= HandleSyncedBlockingChanged;

            if (meleeAttack != null)
            {
                meleeAttack.OnHitTarget -= HandleLocalHitTarget;
                if (meleeAttack.ShouldApplyLocalDamage == HandleShouldApplyLocalDamage)
                {
                    meleeAttack.ShouldApplyLocalDamage = null;
                }
            }

            if (blockParry != null)
            {
                blockParry.OnBlockStateChanged -= HandleLocalBlockStateChanged;
            }
        }

        private bool HandleShouldApplyLocalDamage(IDamageable target)
        {
            // Never apply raw local damage to another networked knight; PvP hits go through the server.
            return !TryGetNetworkKnight(target, out _);
        }

        private void HandleLocalBlockStateChanged(bool isBlocking)
        {
            if (!IsOwner || !IsSpawned)
            {
                return;
            }

            SetBlockingStateServerRpc(isBlocking);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SetBlockingStateServerRpc(bool isBlocking)
        {
            if (!IsServer || NetworkManager == null)
            {
                return;
            }

            SyncedIsBlocking.Value = isBlocking;

            if (!isBlocking)
            {
                _serverParryUntil = -1.0;
                return;
            }

            double now = NetworkManager.ServerTime.Time;
            if (now >= _nextServerParryAllowedTime)
            {
                float parryWindow = blockParry != null ? blockParry.ParryWindow : 0.22f;
                _serverParryUntil = now + parryWindow + parryLatencyGrace;
                _nextServerParryAllowedTime = now + fallbackParryCooldown;
            }
        }

        private void HandleLocalHitTarget(IDamageable target, Vector3 hitPoint)
        {
            if (!IsOwner || !IsSpawned)
            {
                return;
            }

            NetworkMatchManager matchManager = NetworkMatchManager.Instance;
            if (matchManager == null || matchManager.CurrentPhase.Value != MatchPhase.PvP)
            {
                return;
            }

            if (!TryGetNetworkKnight(target, out NetworkKnightOwner targetKnight))
            {
                return;
            }

            if (targetKnight.NetworkObject == null || targetKnight.NetworkObject == NetworkObject)
            {
                return;
            }

            ReportPvPHitServerRpc(targetKnight.NetworkObjectId, hitPoint);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ReportPvPHitServerRpc(ulong targetNetworkObjectId, Vector3 hitPoint)
        {
            if (!IsServer || NetworkManager == null)
            {
                return;
            }

            NetworkMatchManager matchManager = NetworkMatchManager.Instance;
            if (matchManager == null || matchManager.CurrentPhase.Value != MatchPhase.PvP)
            {
                return;
            }

            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetNetworkObjectId, out NetworkObject targetNetObj))
            {
                return;
            }

            if (targetNetObj == null || targetNetObj == NetworkObject)
            {
                return;
            }

            if (!targetNetObj.TryGetComponent(out NetworkKnightOwner _))
            {
                return;
            }

            if (!targetNetObj.TryGetComponent(out HealthComponent targetHealth))
            {
                return;
            }

            ResolveReferences();
            if (healthComponent == null || !healthComponent.IsAlive || !targetHealth.IsAlive || targetHealth.IsInvulnerable)
            {
                return;
            }

            float attackRange = runtimeStats != null ? runtimeStats.AttackRange : fallbackAttackRange;
            float maxAllowedDistance = attackRange + lagRangeBuffer;
            if (Vector3.Distance(transform.position, targetNetObj.transform.position) > maxAllowedDistance)
            {
                return;
            }

            float baseDamage = statsSync != null
                ? statsSync.AuthoritativeDamage.Value
                : (runtimeStats != null ? runtimeStats.AttackDamage : 0f);

            if (baseDamage <= 0f)
            {
                return;
            }

            bool wasParried = false;
            bool wasBlocked = false;
            float finalDamage = baseDamage;

            if (targetNetObj.TryGetComponent(out NetworkPvPCombat targetCombat))
            {
                finalDamage = targetCombat.EvaluateServerDefense(baseDamage, out wasParried, out wasBlocked, out float staggerDuration);

                if (wasParried)
                {
                    confirmedHitsCountView++;
                    lastHitDamageView = 0f;
                    lastDefenseResultView = "Parried";
                    lastVictimClientIdView = targetNetObj.OwnerClientId;

                    ApplyStaggerRpc(staggerDuration);
                    OnPvPParryConfirmed?.Invoke(OwnerClientId, targetNetObj.OwnerClientId, hitPoint);
                    return;
                }
            }

            if (ServerDamageModifier != null)
            {
                finalDamage = ServerDamageModifier(NetworkObject, targetNetObj, finalDamage, hitPoint);
            }

            if (finalDamage <= 0f)
            {
                return;
            }

            targetHealth.TakeDamage(finalDamage, hitPoint);

            confirmedHitsCountView++;
            lastHitDamageView = finalDamage;
            lastDefenseResultView = wasBlocked ? "Blocked" : "Hit";
            lastVictimClientIdView = targetNetObj.OwnerClientId;

            if (wasBlocked)
            {
                OnPvPBlockConfirmed?.Invoke(OwnerClientId, targetNetObj.OwnerClientId, finalDamage, hitPoint);
            }

            OnPvPHitConfirmed?.Invoke(OwnerClientId, targetNetObj.OwnerClientId, finalDamage, hitPoint);
        }

        private float EvaluateServerDefense(float rawDamage, out bool wasParried, out bool wasBlocked, out float staggerDuration)
        {
            wasParried = false;
            wasBlocked = false;
            staggerDuration = blockParry != null ? blockParry.StaggerDuration : 0.6f;

            double now = NetworkManager != null ? NetworkManager.ServerTime.Time : 0.0;
            if (SyncedIsBlocking.Value && now <= _serverParryUntil)
            {
                wasParried = true;
                return 0f;
            }

            if (SyncedIsBlocking.Value)
            {
                wasBlocked = true;
                float blockMultiplier = blockParry != null ? blockParry.BlockDamageMultiplier : 0.25f;
                return rawDamage * blockMultiplier;
            }

            return rawDamage;
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ApplyStaggerRpc(float duration)
        {
            if (!IsOwner)
            {
                return;
            }

            ResolveReferences();
            if (blockParry != null)
            {
                blockParry.CancelBlock();
            }

            if (meleeAttack != null)
            {
                meleeAttack.ApplyStagger(duration);
            }
        }

        private void HandleSyncedBlockingChanged(bool previous, bool next)
        {
            syncedIsBlockingView = next;
        }

        private static bool TryGetNetworkKnight(IDamageable target, out NetworkKnightOwner knight)
        {
            knight = null;
            if (target is Component component)
            {
                knight = component.GetComponentInParent<NetworkKnightOwner>();
                return knight != null;
            }

            return false;
        }

        private void ResolveReferences()
        {
            if (meleeAttack == null)
            {
                meleeAttack = GetComponent<MeleeAttack>();
            }

            if (blockParry == null)
            {
                blockParry = GetComponent<PlayerBlockParry>();
            }

            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }

            if (runtimeStats == null)
            {
                runtimeStats = GetComponent<RuntimePlayerStats>();
            }

            if (statsSync == null)
            {
                statsSync = GetComponent<NetworkPlayerStatsSync>();
            }
        }
    }
}
