using MonsterKnight.Core;
using MonsterKnight.Network;
using Unity.Netcode;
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
    /// Spawns hit/block/parry particle VFX (e.g., Hit Impact Effects FREE) at exact contact points.
    /// Plays immediately for local wave targets (NPCs, TrainingDummy, Cube) and relays one-shot RPCs
    /// for server-confirmed PvP hits, blocks, and parries. Auto-destroys instances to prevent leaks.
    /// </summary>
    public class CombatVfxSpawner : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private NetworkPvPCombat pvpCombat;

        [Header("VFX Prefabs (From Assets/Travis Game Assets/)")]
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

        public override void OnNetworkSpawn()
        {
            ResolveReferences();

            if (IsOwner && meleeAttack != null)
            {
                meleeAttack.OnHitTarget += HandleLocalHitTarget;
            }

            if (IsServer && pvpCombat != null)
            {
                pvpCombat.OnPvPHitConfirmed += HandleServerHitConfirmed;
                pvpCombat.OnPvPBlockConfirmed += HandleServerBlockConfirmed;
                pvpCombat.OnPvPParryConfirmed += HandleServerParryConfirmed;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnHitTarget -= HandleLocalHitTarget;
            }

            if (pvpCombat != null)
            {
                pvpCombat.OnPvPHitConfirmed -= HandleServerHitConfirmed;
                pvpCombat.OnPvPBlockConfirmed -= HandleServerBlockConfirmed;
                pvpCombat.OnPvPParryConfirmed -= HandleServerParryConfirmed;
            }
        }

        private void HandleLocalHitTarget(IDamageable target, Vector3 hitPoint)
        {
            // Skip networked knights — PvP hits spawn via server-confirmed RPC so nothing plays twice.
            if (target is Component component && component.GetComponentInParent<NetworkKnightOwner>() != null)
            {
                return;
            }

            bool isHeavy = meleeAttack != null && meleeAttack.LastSwingWasHeavy;
            SpawnLocalVfx(isHeavy ? CombatVfxType.HeavyHit : CombatVfxType.LightHit, hitPoint);
        }

        private void HandleServerHitConfirmed(ulong attackerId, ulong victimId, float damage, Vector3 hitPoint)
        {
            if (_lastBlockedFrame == Time.frameCount)
            {
                return;
            }

            bool isHeavy = pvpCombat != null ? pvpCombat.LastServerHitWasHeavy : (meleeAttack != null && meleeAttack.LastSwingWasHeavy);
            SpawnVfxRpc(isHeavy ? CombatVfxType.HeavyHit : CombatVfxType.LightHit, hitPoint);
        }

        private void HandleServerBlockConfirmed(ulong attackerId, ulong victimId, float reducedDamage, Vector3 hitPoint)
        {
            _lastBlockedFrame = Time.frameCount;
            SpawnVfxRpc(CombatVfxType.Block, hitPoint);
        }

        private void HandleServerParryConfirmed(ulong attackerId, ulong victimId, Vector3 hitPoint)
        {
            SpawnVfxRpc(CombatVfxType.Parry, hitPoint);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void SpawnVfxRpc(CombatVfxType vfxType, Vector3 hitPoint)
        {
            SpawnLocalVfx(vfxType, hitPoint);
        }

        private void SpawnLocalVfx(CombatVfxType vfxType, Vector3 hitPoint)
        {
            GameObject prefab = GetPrefabForType(vfxType);
            if (prefab == null)
            {
                return;
            }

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
            if (meleeAttack == null)
            {
                meleeAttack = GetComponent<MeleeAttack>();
            }

            if (pvpCombat == null)
            {
                pvpCombat = GetComponent<NetworkPvPCombat>();
            }
        }

        [ContextMenu("Debug: Spawn Heavy Hit VFX Ahead")]
        private void DebugSpawnHeavyHit()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            SpawnLocalVfx(CombatVfxType.HeavyHit, transform.position + transform.forward * 2f + Vector3.up * 0.5f);
        }

        [ContextMenu("Debug: Spawn Parry VFX Ahead")]
        private void DebugSpawnParryVfx()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            SpawnLocalVfx(CombatVfxType.Parry, transform.position + transform.forward * 2f + Vector3.up * 0.5f);
        }
    }
}
