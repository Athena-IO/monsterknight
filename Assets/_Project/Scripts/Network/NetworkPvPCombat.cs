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
    /// Handles server-authoritative melee hit registration during MatchPhase.PvP.
    /// Suppresses local damage on networked knights so damage is never applied twice,
    /// validates phase/alive/range/I-Frames on the server, and reads AuthoritativeDamage from NetworkPlayerStatsSync.
    /// </summary>
    public class NetworkPvPCombat : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private RuntimePlayerStats runtimeStats;
        [SerializeField] private NetworkPlayerStatsSync statsSync;

        [Header("Server Validation")]
        [Tooltip("Extra reach tolerance (meters) to compensate for online latency between attacker and target.")]
        [Min(0f)]
        [SerializeField] private float lagRangeBuffer = 1.5f;
        [Min(0.5f)]
        [SerializeField] private float fallbackAttackRange = 2.4f;

        [Header("Debug (Read-Only Server Snapshot)")]
        [SerializeField] private int confirmedHitsCountView;
        [SerializeField] private float lastHitDamageView;
        [SerializeField] private ulong lastVictimClientIdView = ulong.MaxValue;

        /// <summary>
        /// Optional server-side damage modifier hook: (attacker, victim, baseDamage, hitPoint) -> finalDamage.
        /// Used by Block/Parry integration (AM-P3-T14).
        /// </summary>
        public Func<NetworkObject, NetworkObject, float, Vector3, float> ServerDamageModifier;

        /// <summary>
        /// Fired on the server after a PvP hit is validated and applied: (attackerClientId, victimClientId, damage, hitPoint).
        /// </summary>
        public event Action<ulong, ulong, float, Vector3> OnPvPHitConfirmed;

        private void Awake()
        {
            ResolveReferences();
        }

        public override void OnNetworkSpawn()
        {
            ResolveReferences();

            if (IsOwner && meleeAttack != null)
            {
                meleeAttack.ShouldApplyLocalDamage = HandleShouldApplyLocalDamage;
                meleeAttack.OnHitTarget += HandleLocalHitTarget;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnHitTarget -= HandleLocalHitTarget;
                if (meleeAttack.ShouldApplyLocalDamage == HandleShouldApplyLocalDamage)
                {
                    meleeAttack.ShouldApplyLocalDamage = null;
                }
            }
        }

        private bool HandleShouldApplyLocalDamage(IDamageable target)
        {
            // Never apply raw local damage to another networked knight; PvP hits go through the server.
            if (TryGetNetworkKnight(target, out _))
            {
                return false;
            }

            return true;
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

            float finalDamage = ServerDamageModifier != null
                ? ServerDamageModifier(NetworkObject, targetNetObj, baseDamage, hitPoint)
                : baseDamage;

            if (finalDamage <= 0f)
            {
                return;
            }

            targetHealth.TakeDamage(finalDamage, hitPoint);

            confirmedHitsCountView++;
            lastHitDamageView = finalDamage;
            lastVictimClientIdView = targetNetObj.OwnerClientId;

            OnPvPHitConfirmed?.Invoke(OwnerClientId, targetNetObj.OwnerClientId, finalDamage, hitPoint);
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
