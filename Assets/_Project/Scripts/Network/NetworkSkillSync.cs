using MonsterKnight.Combat;
using MonsterKnight.Core;
using MonsterKnight.Match;
using MonsterKnight.Player;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Syncs KnightProceduralAnimator skill poses (DashThrust, Whirlwind, LeapSlam),
    /// active Sword Enchant blade color, server-authoritative skill hits, and enchant procs
    /// across NGO 2.x. Automatically blocks PvP damage during Safe Shop Hub phases!
    /// </summary>
    public class NetworkSkillSync : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerSwordSkills swordSkills;
        [SerializeField] private SwordEnchantSystem enchantSystem;
        [SerializeField] private KnightProceduralAnimator proceduralAnimator;
        [SerializeField] private NetworkPvPCombat pvpCombat;
        [SerializeField] private NetworkMatchManager matchManager;

        [Header("Safety")]
        [Tooltip("Maximum valid server distance (meters) for skill hit validation.")]
        [SerializeField] private float maxSkillHitRange = 5.5f;

        public readonly NetworkVariable<int> SyncedEnchantType = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private void Awake()
        {
            ResolveReferences();
        }

        public override void OnNetworkSpawn()
        {
            ResolveReferences();
            SyncedEnchantType.OnValueChanged += HandleSyncedEnchantChanged;

            if (!IsOwner && enchantSystem != null)
            {
                enchantSystem.SetActiveEnchant((SwordEnchantType)SyncedEnchantType.Value);
            }

            if (IsOwner)
            {
                if (swordSkills != null)
                {
                    swordSkills.OnSkillPoseChanged += HandleLocalSkillPoseChanged;
                    swordSkills.OnSkillHitTarget += HandleLocalSkillHitTarget;
                }

                if (enchantSystem != null)
                {
                    enchantSystem.OnEnchantChanged += HandleLocalEnchantChanged;
                    enchantSystem.OnEnchantTriggeredOnTarget += HandleLocalEnchantTriggered;
                    SetEnchantServerRpc((int)enchantSystem.ActiveEnchant);
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            SyncedEnchantType.OnValueChanged -= HandleSyncedEnchantChanged;

            if (swordSkills != null)
            {
                swordSkills.OnSkillPoseChanged -= HandleLocalSkillPoseChanged;
                swordSkills.OnSkillHitTarget -= HandleLocalSkillHitTarget;
            }

            if (enchantSystem != null)
            {
                enchantSystem.OnEnchantChanged -= HandleLocalEnchantChanged;
                enchantSystem.OnEnchantTriggeredOnTarget -= HandleLocalEnchantTriggered;
            }
        }

        /// <summary>
        /// Clears all networked skill & enchant states (used on full Match Rematch).
        /// </summary>
        public void ResetForRematch()
        {
            if (IsOwner)
            {
                swordSkills?.ResetAllSkills(lockSkills: true);
                enchantSystem?.ResetAll(clearEnchant: true);
                if (IsSpawned) SetEnchantServerRpc(0);
            }
            else if (IsServer)
            {
                SyncedEnchantType.Value = 0;
            }
        }

        private void HandleSyncedEnchantChanged(int previous, int next)
        {
            if (!IsOwner && enchantSystem != null)
            {
                enchantSystem.SetActiveEnchant((SwordEnchantType)next);
            }
        }

        private void HandleLocalEnchantChanged(SwordEnchantType enchant)
        {
            if (IsSpawned)
            {
                SetEnchantServerRpc((int)enchant);
            }
        }

        private void HandleLocalSkillPoseChanged(KnightAnimPose pose, float duration)
        {
            if (IsSpawned)
            {
                BroadcastPoseServerRpc((int)pose, duration);
            }
        }

        private void HandleLocalSkillHitTarget(IDamageable target, Vector3 hitPoint, float damage, float knockback, SwordSkillId skillId)
        {
            if (!IsSpawned || !(target is Component comp))
            {
                return;
            }

            NetworkObject victimNetObj = comp.GetComponentInParent<NetworkObject>();
            if (victimNetObj == null || victimNetObj == NetworkObject)
            {
                return;
            }

            ReportSkillHitServerRpc(victimNetObj.NetworkObjectId, hitPoint, damage, (int)skillId);
        }

        private void HandleLocalEnchantTriggered(IDamageable target, Vector3 hitPoint, SwordEnchantType enchantType)
        {
            if (!IsSpawned || !(target is Component comp))
            {
                return;
            }

            NetworkObject victimNetObj = comp.GetComponentInParent<NetworkObject>();
            if (victimNetObj == null || victimNetObj == NetworkObject)
            {
                return;
            }

            ReportEnchantProcServerRpc(victimNetObj.NetworkObjectId, hitPoint, (int)enchantType);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SetEnchantServerRpc(int enchantValue)
        {
            SyncedEnchantType.Value = Mathf.Clamp(enchantValue, 0, 6);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void BroadcastPoseServerRpc(int poseValue, float duration)
        {
            ApplyPoseRpc(poseValue, duration);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ApplyPoseRpc(int poseValue, float duration)
        {
            if (IsOwner || proceduralAnimator == null)
            {
                return;
            }

            KnightAnimPose pose = (KnightAnimPose)poseValue;
            if (pose == KnightAnimPose.None)
            {
                proceduralAnimator.ClearSkillPose();
            }
            else
            {
                proceduralAnimator.SetSkillPose(pose, duration);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ReportSkillHitServerRpc(ulong victimNetId, Vector3 hitPoint, float requestedDamage, int skillId)
        {
            if (!IsPvPDamageAllowedNow())
            {
                return;
            }

            if (NetworkManager == null || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(victimNetId, out NetworkObject victimNetObj))
            {
                return;
            }

            if (Vector3.Distance(transform.position, victimNetObj.transform.position) > maxSkillHitRange)
            {
                return;
            }

            // Clamp server-side damage defensively against tampering
            float clampedDamage = Mathf.Clamp(requestedDamage, 1f, 80f);

            bool victimBlocking = false;
            if (victimNetObj.TryGetComponent(out NetworkPvPCombat victimPvP))
            {
                victimBlocking = victimPvP.SyncedIsBlocking.Value;
            }

            if (victimBlocking)
            {
                float blockMult = 0.25f;
                if (enchantSystem != null && enchantSystem.TryConsumeGuardBreaker(out float breakerMult))
                {
                    blockMult = breakerMult;
                }
                clampedDamage *= blockMult;
            }

            if (victimNetObj.TryGetComponent(out HealthComponent victimHealth))
            {
                victimHealth.TakeDamage(clampedDamage, hitPoint);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ReportEnchantProcServerRpc(ulong victimNetId, Vector3 hitPoint, int enchantValue)
        {
            if (!IsPvPDamageAllowedNow())
            {
                return;
            }

            SwordEnchantType enchant = (SwordEnchantType)enchantValue;
            if (enchant == SwordEnchantType.None)
            {
                return;
            }

            if (NetworkManager == null || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(victimNetId, out NetworkObject victimNetObj))
            {
                return;
            }

            if (Vector3.Distance(transform.position, victimNetObj.transform.position) > maxSkillHitRange)
            {
                return;
            }

            if (enchant == SwordEnchantType.Lifesteal)
            {
                if (TryGetComponent(out HealthComponent attackerHp))
                {
                    attackerHp.Heal(4f);
                }
                return;
            }

            if (victimNetObj.TryGetComponent(out NetworkSkillSync victimSync))
            {
                victimSync.ApplyIncomingEnchantRpc(enchantValue, hitPoint);
            }
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ApplyIncomingEnchantRpc(int enchantValue, Vector3 hitPoint)
        {
            // Run authoritative DOT/Lightning health loss on Server; Slow runs on victim Owner!
            SwordEnchantType enchant = (SwordEnchantType)enchantValue;
            if (enchantSystem == null)
            {
                return;
            }

            bool shouldRun = (enchant == SwordEnchantType.Slow && IsOwner) ||
                             (enchant != SwordEnchantType.Slow && IsServer);
            if (shouldRun)
            {
                enchantSystem.ApplyIncomingEnchant(enchant, hitPoint);
            }
        }

        private bool IsPvPDamageAllowedNow()
        {
            if (matchManager == null)
            {
                matchManager = FindFirstObjectByType<NetworkMatchManager>();
            }

            if (matchManager == null)
            {
                return true; // Isolated Arena_Combat testing fallback
            }

            // Strictly block ALL PvP damage inside Safe Shop Hub, Waiting Room, Countdown, Lobby & MatchOver!
            return matchManager.CurrentPhase.Value == MatchPhase.PvP;
        }

        private void ResolveReferences()
        {
            if (swordSkills == null) swordSkills = GetComponent<PlayerSwordSkills>();
            if (enchantSystem == null) enchantSystem = GetComponent<SwordEnchantSystem>();
            if (proceduralAnimator == null) proceduralAnimator = GetComponent<KnightProceduralAnimator>();
            if (pvpCombat == null) pvpCombat = GetComponent<NetworkPvPCombat>();
            if (matchManager == null) matchManager = FindFirstObjectByType<NetworkMatchManager>();
        }
    }
}
