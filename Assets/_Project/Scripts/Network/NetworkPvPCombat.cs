using System;
using Fusion;
using MonsterKnight.Combat;
using MonsterKnight.Core;
using MonsterKnight.Match;
using MonsterKnight.Player;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Handles PvP melee hit registration, Block/Parry evaluation, and Parry stagger under Photon Fusion 2 (Shared Mode).
    /// Suppresses local direct damage on networked knights and routes hits directly to the victim's StateAuthority via RPC.
    /// </summary>
    public class NetworkPvPCombat : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private PlayerBlockParry blockParry;
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private RuntimePlayerStats runtimeStats;
        [SerializeField] private NetworkPlayerStatsSync statsSync;
        [SerializeField] private NetworkKnightOwner knightOwner;

        [Header("Validation")]
        [Min(0f)]
        [SerializeField] private float lagRangeBuffer = 1.5f;
        [Min(0.5f)]
        [SerializeField] private float fallbackAttackRange = 2.4f;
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

        [Networked, OnChangedRender(nameof(HandleBlockRender))]
        private NetworkBool NetIsBlocking { get; set; }

        public FusionNetValue<bool> SyncedIsBlocking { get; private set; }

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsOwner => IsSpawned && (Object.HasStateAuthority || Object.HasInputAuthority);

        public Func<NetworkObject, NetworkObject, float, Vector3, float> ServerDamageModifier;

        public event Action<ulong, ulong, float, Vector3> OnPvPHitConfirmed;
        public event Action<ulong, ulong, float, Vector3> OnPvPBlockConfirmed;
        public event Action<ulong, ulong, Vector3> OnPvPParryConfirmed;

        private float _ownerParryUntil = -1f;
        private float _nextOwnerParryAllowedTime = -1f;

        private void Awake()
        {
            ResolveReferences();
            EnsureWrapper();
        }

        public override void Spawned()
        {
            ResolveReferences();
            EnsureWrapper();

            SyncedIsBlocking.SyncBaseline();
            syncedIsBlockingView = SyncedIsBlocking.Value;

            if (IsOwner)
            {
                if (meleeAttack != null)
                {
                    meleeAttack.ShouldApplyLocalDamage = HandleShouldApplyLocalDamage;
                    meleeAttack.OnHitTarget -= HandleLocalHitTarget;
                    meleeAttack.OnHitTarget += HandleLocalHitTarget;
                }

                if (blockParry != null)
                {
                    blockParry.OnBlockStateChanged -= HandleLocalBlockStateChanged;
                    blockParry.OnBlockStateChanged += HandleLocalBlockStateChanged;
                    NetIsBlocking = blockParry.IsBlocking;
                    HandleBlockRender();
                }
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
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

        private void EnsureWrapper()
        {
            if (SyncedIsBlocking == null)
            {
                SyncedIsBlocking = new FusionNetValue<bool>(() => IsSpawned && (bool)NetIsBlocking, false);
            }
        }

        private bool HandleShouldApplyLocalDamage(IDamageable target)
        {
            return !TryGetNetworkKnight(target, out _);
        }

        private void HandleLocalBlockStateChanged(bool isBlocking)
        {
            if (!IsOwner || !IsSpawned || !Object.HasStateAuthority)
            {
                return;
            }

            NetIsBlocking = isBlocking;
            HandleBlockRender();

            if (!isBlocking)
            {
                _ownerParryUntil = -1f;
                return;
            }

            float now = Time.unscaledTime;
            if (now >= _nextOwnerParryAllowedTime)
            {
                float parryWindow = blockParry != null ? blockParry.ParryWindow : 0.22f;
                _ownerParryUntil = now + parryWindow + parryLatencyGrace;
                _nextOwnerParryAllowedTime = now + fallbackParryCooldown;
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

            if (targetKnight.Object == null || targetKnight.Object == Object)
            {
                return;
            }

            if (targetKnight.TryGetComponent(out NetworkPvPCombat targetCombat))
            {
                ulong attackerId = knightOwner != null ? knightOwner.OwnerClientId : 0UL;
                bool isHeavy = meleeAttack != null && meleeAttack.LastSwingWasHeavy;
                targetCombat.RPC_ReceivePvPHit(Object.Id, attackerId, hitPoint, isHeavy);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReceivePvPHit(NetworkId attackerObjectId, ulong attackerClientId, Vector3 hitPoint, bool isHeavy)
        {
            if (!Object.HasStateAuthority || Runner == null)
            {
                return;
            }

            NetworkMatchManager matchManager = NetworkMatchManager.Instance;
            if (matchManager == null || matchManager.CurrentPhase.Value != MatchPhase.PvP)
            {
                return;
            }

            if (!Runner.TryFindObject(attackerObjectId, out NetworkObject attackerNetObj) || attackerNetObj == null || attackerNetObj == Object)
            {
                return;
            }

            ResolveReferences();
            HealthComponent attackerHealth = attackerNetObj.GetComponent<HealthComponent>();
            if (attackerHealth == null || !attackerHealth.IsAlive || healthComponent == null || !healthComponent.IsAlive || healthComponent.IsInvulnerable)
            {
                return;
            }

            RuntimePlayerStats attackerRuntimeStats = attackerNetObj.GetComponent<RuntimePlayerStats>();
            NetworkPlayerStatsSync attackerStatsSync = attackerNetObj.GetComponent<NetworkPlayerStatsSync>();
            float attackRange = attackerRuntimeStats != null ? attackerRuntimeStats.AttackRange : fallbackAttackRange;
            float maxAllowedDistance = attackRange + lagRangeBuffer;
            if (Vector3.Distance(transform.position, attackerNetObj.transform.position) > maxAllowedDistance)
            {
                return;
            }

            float baseDamage = attackerStatsSync != null
                ? attackerStatsSync.AuthoritativeDamage.Value
                : (attackerRuntimeStats != null ? attackerRuntimeStats.AttackDamage : 0f);

            if (baseDamage <= 0f)
            {
                return;
            }

            float finalDamage = EvaluateOwnDefense(baseDamage, out bool wasParried, out bool wasBlocked, out float staggerDuration);
            ulong victimId = knightOwner != null ? knightOwner.OwnerClientId : 0UL;

            if (wasParried)
            {
                confirmedHitsCountView++;
                lastHitDamageView = 0f;
                lastDefenseResultView = "Parried";
                lastVictimClientIdView = victimId;

                if (attackerNetObj.TryGetComponent(out NetworkPvPCombat attackerCombat))
                {
                    attackerCombat.RPC_ApplyStagger(staggerDuration);
                }

                OnPvPParryConfirmed?.Invoke(attackerClientId, victimId, hitPoint);
                return;
            }

            if (ServerDamageModifier != null)
            {
                finalDamage = ServerDamageModifier(attackerNetObj, Object, finalDamage, hitPoint);
            }

            if (finalDamage <= 0f)
            {
                return;
            }

            healthComponent.TakeDamage(finalDamage, hitPoint);

            confirmedHitsCountView++;
            lastHitDamageView = finalDamage;
            lastDefenseResultView = wasBlocked ? "Blocked" : "Hit";
            lastVictimClientIdView = victimId;

            if (wasBlocked)
            {
                OnPvPBlockConfirmed?.Invoke(attackerClientId, victimId, finalDamage, hitPoint);
            }

            OnPvPHitConfirmed?.Invoke(attackerClientId, victimId, finalDamage, hitPoint);
        }

        private float EvaluateOwnDefense(float rawDamage, out bool wasParried, out bool wasBlocked, out float staggerDuration)
        {
            wasParried = false;
            wasBlocked = false;
            staggerDuration = blockParry != null ? blockParry.StaggerDuration : 0.6f;

            bool isCurrentlyBlocking = (bool)NetIsBlocking || (blockParry != null && blockParry.IsBlocking);
            if (isCurrentlyBlocking && Time.unscaledTime <= _ownerParryUntil)
            {
                wasParried = true;
                return 0f;
            }

            if (isCurrentlyBlocking)
            {
                wasBlocked = true;
                float blockMultiplier = blockParry != null ? blockParry.BlockDamageMultiplier : 0.25f;
                return rawDamage * blockMultiplier;
            }

            return rawDamage;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ApplyStagger(float duration)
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

        private void HandleBlockRender()
        {
            SyncedIsBlocking?.NotifyIfChanged();
            syncedIsBlockingView = SyncedIsBlocking != null && SyncedIsBlocking.Value;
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
            if (meleeAttack == null) meleeAttack = GetComponent<MeleeAttack>();
            if (blockParry == null) blockParry = GetComponent<PlayerBlockParry>();
            if (healthComponent == null) healthComponent = GetComponent<HealthComponent>();
            if (runtimeStats == null) runtimeStats = GetComponent<RuntimePlayerStats>();
            if (statsSync == null) statsSync = GetComponent<NetworkPlayerStatsSync>();
            if (knightOwner == null) knightOwner = GetComponent<NetworkKnightOwner>();
        }
    }
}
