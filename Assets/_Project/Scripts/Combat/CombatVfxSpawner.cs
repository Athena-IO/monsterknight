using Fusion;
using MonsterKnight.Core;
using MonsterKnight.Network;
using UnityEngine;

namespace MonsterKnight.Combat
{
    public enum CombatVfxType
    {
        LightHit = 0,
        HeavyHit = 1,
        Block = 2,
        Parry = 3
    }

    /// <summary>
    /// Spawns hit/block/parry particle VFX at exact contact points under Photon Fusion 2 (Shared Mode).
    /// </summary>
    public class CombatVfxSpawner : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private NetworkPvPCombat pvpCombat;

        [Header("VFX Prefabs")]
        [SerializeField] private GameObject lightHitVfxPrefab;
        [SerializeField] private GameObject heavyHitVfxPrefab;
        [SerializeField] private GameObject blockVfxPrefab;
        [SerializeField] private GameObject parryVfxPrefab;

        [Header("Cleanup Settings")]
        [Min(0.2f)]
        [SerializeField] private float vfxLifetime = 1.5f;

        private int _lastBlockedFrame = -1;

        private void Awake()
        {
            ResolveReferences();
        }

        public override void Spawned()
        {
            ResolveReferences();

            if (Object.HasInputAuthority && meleeAttack != null)
            {
                meleeAttack.OnHitTarget -= HandleLocalHitTarget;
                meleeAttack.OnHitTarget += HandleLocalHitTarget;
            }

            if (Object.HasStateAuthority && pvpCombat != null)
            {
                pvpCombat.OnPvPHitConfirmed -= HandleConfirmedHit;
                pvpCombat.OnPvPHitConfirmed += HandleConfirmedHit;
                pvpCombat.OnPvPBlockConfirmed -= HandleConfirmedBlock;
                pvpCombat.OnPvPBlockConfirmed += HandleConfirmedBlock;
                pvpCombat.OnPvPParryConfirmed -= HandleConfirmedParry;
                pvpCombat.OnPvPParryConfirmed += HandleConfirmedParry;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnHitTarget -= HandleLocalHitTarget;
            }

            if (pvpCombat != null)
            {
                pvpCombat.OnPvPHitConfirmed -= HandleConfirmedHit;
                pvpCombat.OnPvPBlockConfirmed -= HandleConfirmedBlock;
                pvpCombat.OnPvPParryConfirmed -= HandleConfirmedParry;
            }
        }

        private void HandleLocalHitTarget(IDamageable target, Vector3 hitPoint)
        {
            if (target is Component component && component.GetComponentInParent<NetworkKnightOwner>() != null)
            {
                return;
            }

            bool isHeavy = meleeAttack != null && meleeAttack.LastSwingWasHeavy;
            SpawnLocalVfx(isHeavy ? CombatVfxType.HeavyHit : CombatVfxType.LightHit, hitPoint);
        }

        private void HandleConfirmedHit(ulong attackerId, ulong victimId, float damage, Vector3 hitPoint)
        {
            if (_lastBlockedFrame == Time.frameCount)
            {
                return;
            }

            bool isHeavy = damage >= 25f;
            RPC_SpawnVfx(isHeavy ? CombatVfxType.HeavyHit : CombatVfxType.LightHit, hitPoint);
        }

        private void HandleConfirmedBlock(ulong attackerId, ulong victimId, float reducedDamage, Vector3 hitPoint)
        {
            _lastBlockedFrame = Time.frameCount;
            RPC_SpawnVfx(CombatVfxType.Block, hitPoint);
        }

        private void HandleConfirmedParry(ulong attackerId, ulong victimId, Vector3 hitPoint)
        {
            RPC_SpawnVfx(CombatVfxType.Parry, hitPoint);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SpawnVfx(CombatVfxType vfxType, Vector3 hitPoint)
        {
            SpawnLocalVfx(vfxType, hitPoint);
        }

        private void SpawnLocalVfx(CombatVfxType vfxType, Vector3 hitPoint)
        {
            GameObject prefab = GetPrefabForType(vfxType);
            if (prefab == null) return;

            GameObject instance = Instantiate(prefab, hitPoint, Quaternion.identity);
            if (instance != null)
            {
                Destroy(instance, vfxLifetime);
            }
        }

        private GameObject GetPrefabForType(CombatVfxType vfxType)
        {
            return vfxType switch
            {
                CombatVfxType.HeavyHit => heavyHitVfxPrefab != null ? heavyHitVfxPrefab : lightHitVfxPrefab,
                CombatVfxType.Block => blockVfxPrefab != null ? blockVfxPrefab : lightHitVfxPrefab,
                CombatVfxType.Parry => parryVfxPrefab != null ? parryVfxPrefab : heavyHitVfxPrefab,
                _ => lightHitVfxPrefab
            };
        }

        private void ResolveReferences()
        {
            if (meleeAttack == null) meleeAttack = GetComponent<MeleeAttack>();
            if (pvpCombat == null) pvpCombat = GetComponent<NetworkPvPCombat>();
        }

        [ContextMenu("Debug: Spawn Heavy Hit VFX Ahead")]
        private void DebugSpawnHeavyHit()
        {
            if (!Application.isPlaying) return;
            Vector3 ahead = transform.position + transform.forward * 1.5f + Vector3.up * 1.2f;
            SpawnLocalVfx(CombatVfxType.HeavyHit, ahead);
        }
    }
}
