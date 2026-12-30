using Fusion;
using MonsterKnight.Combat;
using MonsterKnight.Core;
using MonsterKnight.Match;
using MonsterKnight.Player;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Syncs KnightProceduralAnimator skill poses, Sword Enchant visuals, skill hits, and enchant procs
    /// under Photon Fusion 2 (Shared Mode). Strictly blocks PvP damage outside MatchPhase.PvP.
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
        [SerializeField] private float maxSkillHitRange = 5.5f;

        [Networked, OnChangedRender(nameof(HandleEnchantRender))]
        private int NetEnchantType { get; set; }

        public FusionNetValue<int> SyncedEnchantType { get; private set; }

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsOwner => IsSpawned && (Object.HasStateAuthority || Object.HasInputAuthority);

        private void Awake()
        {
            ResolveReferences();
            EnsureWrapper();
        }

        public override void Spawned()
        {
            ResolveReferences();
            EnsureWrapper();
            SyncedEnchantType.SyncBaseline();

            if (!IsOwner && enchantSystem != null)
            {
                enchantSystem.SetActiveEnchant((SwordEnchantType)NetEnchantType);
            }

            if (IsOwner)
            {
                if (swordSkills != null)
                {
                    swordSkills.OnSkillPoseChanged -= HandleLocalSkillPoseChanged;
                    swordSkills.OnSkillPoseChanged += HandleLocalSkillPoseChanged;
                    swordSkills.OnSkillHitTarget -= HandleLocalSkillHitTarget;
                    swordSkills.OnSkillHitTarget += HandleLocalSkillHitTarget;
                }

                if (enchantSystem != null)
                {
                    enchantSystem.OnEnchantChanged -= HandleLocalEnchantChanged;
                    enchantSystem.OnEnchantChanged += HandleLocalEnchantChanged;
                    enchantSystem.OnEnchantTriggeredOnTarget -= HandleLocalEnchantTriggered;
                    enchantSystem.OnEnchantTriggeredOnTarget += HandleLocalEnchantTriggered;
                    NetEnchantType = Mathf.Clamp((int)enchantSystem.ActiveEnchant, 0, 6);
                }
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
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

        private void EnsureWrapper()
        {
            if (SyncedEnchantType == null)
            {
                SyncedEnchantType = new FusionNetValue<int>(() => IsSpawned ? NetEnchantType : 0, 0);
            }
        }

        public void ResetForRematch()
        {
            if (IsOwner)
            {
                swordSkills?.ResetAllSkills(lockSkills: true);
                enchantSystem?.ResetAll(clearEnchant: true);
                if (IsSpawned)
                {
                    NetEnchantType = 0;
                    HandleEnchantRender();
                }
            }
        }

        private void HandleEnchantRender()
        {
            SyncedEnchantType?.NotifyIfChanged();
            if (!IsOwner && enchantSystem != null)
            {
                enchantSystem.SetActiveEnchant((SwordEnchantType)NetEnchantType);
            }
        }

        private void HandleLocalEnchantChanged(SwordEnchantType enchant)
        {
            if (IsSpawned && IsOwner)
            {
                NetEnchantType = Mathf.Clamp((int)enchant, 0, 6);
                HandleEnchantRender();
            }
        }

        private void HandleLocalSkillPoseChanged(KnightAnimPose pose, float duration)
        {
            if (IsSpawned && IsOwner)
            {
                RPC_ApplyPose((int)pose, duration);
            }
        }

        private void HandleLocalSkillHitTarget(IDamageable target, Vector3 hitPoint, float damage, float knockback, SwordSkillId skillId)
        {
            if (!IsSpawned || !(target is Component comp))
            {
                return;
            }

            NetworkObject victimNetObj = comp.GetComponentInParent<NetworkObject>();
            if (victimNetObj == null || victimNetObj == Object)
            {
                return;
            }

            if (victimNetObj.TryGetComponent(out NetworkSkillSync victimSkillSync))
            {
                bool hasBreaker = enchantSystem != null && enchantSystem.TryConsumeGuardBreaker(out _);
                victimSkillSync.RPC_ReceiveSkillHit(Object.Id, hitPoint, damage, (int)skillId, hasBreaker);
            }
        }

        private void HandleLocalEnchantTriggered(IDamageable target, Vector3 hitPoint, SwordEnchantType enchantType)
        {
            if (!IsSpawned || !(target is Component comp))
            {
                return;
            }

            NetworkObject victimNetObj = comp.GetComponentInParent<NetworkObject>();
            if (victimNetObj == null || victimNetObj == Object)
            {
                return;
            }

            if (enchantType == SwordEnchantType.Lifesteal)
            {
                if (IsPvPDamageAllowedNow() && TryGetComponent(out HealthComponent attackerHp))
                {
                    attackerHp.Heal(4f);
                }
                return;
            }

            if (victimNetObj.TryGetComponent(out NetworkSkillSync victimSkillSync))
            {
                victimSkillSync.RPC_ReceiveEnchantProc(Object.Id, hitPoint, (int)enchantType);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ApplyPose(int poseValue, float duration)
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

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReceiveSkillHit(NetworkId attackerId, Vector3 hitPoint, float requestedDamage, int skillId, bool hasGuardBreaker)
        {
            if (!Object.HasStateAuthority || Runner == null || !IsPvPDamageAllowedNow())
            {
                return;
            }

            if (!Runner.TryFindObject(attackerId, out NetworkObject attackerObj) || attackerObj == null || attackerObj == Object)
            {
                return;
            }

            if (Vector3.Distance(transform.position, attackerObj.transform.position) > maxSkillHitRange)
            {
                return;
            }

            float clampedDamage = Mathf.Clamp(requestedDamage, 1f, 80f);
            bool victimBlocking = pvpCombat != null && pvpCombat.SyncedIsBlocking.Value;
            if (victimBlocking)
            {
                float blockMult = hasGuardBreaker ? 0.60f : 0.25f;
                clampedDamage *= blockMult;
            }

            if (TryGetComponent(out HealthComponent victimHealth))
            {
                victimHealth.TakeDamage(clampedDamage, hitPoint);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReceiveEnchantProc(NetworkId attackerId, Vector3 hitPoint, int enchantValue)
        {
            if (!Object.HasStateAuthority || Runner == null || !IsPvPDamageAllowedNow())
            {
                return;
            }

            SwordEnchantType enchant = (SwordEnchantType)enchantValue;
            if (enchant == SwordEnchantType.None || enchantSystem == null)
            {
                return;
            }

            if (!Runner.TryFindObject(attackerId, out NetworkObject attackerObj) || attackerObj == null || attackerObj == Object)
            {
                return;
            }

            if (Vector3.Distance(transform.position, attackerObj.transform.position) > maxSkillHitRange)
            {
                return;
            }

            enchantSystem.ApplyIncomingEnchant(enchant, hitPoint);
        }

        private bool IsPvPDamageAllowedNow()
        {
            if (matchManager == null)
            {
                matchManager = FindFirstObjectByType<NetworkMatchManager>();
            }

            if (matchManager == null)
            {
                return true;
            }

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
