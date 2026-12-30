using System.Collections.Generic;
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
    /// ALL active Sword Enchants (up to 3 simultaneous packed into a single NetworkVariable<int>),
    /// server-authoritative skill hits (routed through NetworkPvPCombat for Parry/Block/GuardBreaker),
    /// and server-validated enchant procs (real 20% unblocked Lifesteal, per-enchant cooldowns).
    /// Automatically blocks PvP damage during Safe Shop Hub, Countdown, Lobby & MatchOver phases!
    /// </summary>
    public class NetworkSkillSync : NetworkBehaviour
    {
        private struct PendingEnchantProc
        {
            public ulong victimNetId;
            public Vector3 hitPoint;
            public int enchantValue;
        }

        [Header("References")]
        [SerializeField] private PlayerSwordSkills swordSkills;
        [SerializeField] private SwordEnchantSystem enchantSystem;
        [SerializeField] private KnightProceduralAnimator proceduralAnimator;
        [SerializeField] private NetworkPvPCombat pvpCombat;
        [SerializeField] private NetworkPlayerStatsSync statsSync;
        [SerializeField] private NetworkMatchManager matchManager;
        [SerializeField] private SwordSkillSpec skillSpec;

        [Header("Safety")]
        [Tooltip("Maximum valid server distance (meters) for skill hit validation.")]
        [SerializeField] private float maxSkillHitRange = 5.5f;

        /// <summary>
        /// Backward-compatible latest active enchant (0 when empty). Authoritative full list lives in SyncedEnchantsPacked.
        /// </summary>
        public readonly NetworkVariable<int> SyncedEnchantType = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>
        /// Packed 3-slot enchant list: slot0 (bits 0..3) | slot1 (bits 4..7) | slot2 (bits 8..11).
        /// Preserves order so blade tint and server-side GuardBreaker/Lifesteal checks match the owner 1:1.
        /// </summary>
        public readonly NetworkVariable<int> SyncedEnchantsPacked = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly List<SwordEnchantType> _unpackedBuffer = new List<SwordEnchantType>(SwordEnchantSystem.MaxActiveEnchants);
        private readonly List<PendingEnchantProc> _pendingLocalEnchants = new List<PendingEnchantProc>(6);
        private readonly Dictionary<SwordEnchantType, double> _serverEnchantCooldownUntil = new Dictionary<SwordEnchantType, double>();
        private int _lastLifestealHitSequence = -1;

        private void Awake()
        {
            ResolveReferences();
        }

        public override void OnNetworkSpawn()
        {
            ResolveReferences();
            SyncedEnchantsPacked.OnValueChanged -= HandleSyncedEnchantsPackedChanged;
            SyncedEnchantsPacked.OnValueChanged += HandleSyncedEnchantsPackedChanged;

            if (!IsOwner && enchantSystem != null)
            {
                ApplyPackedEnchantsToLocalSystem(SyncedEnchantsPacked.Value);
            }

            if (IsOwner)
            {
                if (swordSkills != null)
                {
                    swordSkills.OnSkillPoseChanged -= HandleLocalSkillPoseChanged;
                    swordSkills.OnSkillHitTarget -= HandleLocalSkillHitTarget;
                    swordSkills.OnSkillPoseChanged += HandleLocalSkillPoseChanged;
                    swordSkills.OnSkillHitTarget += HandleLocalSkillHitTarget;
                }

                if (enchantSystem != null)
                {
                    enchantSystem.OnEquippedEnchantsChanged -= HandleLocalEnchantsChanged;
                    enchantSystem.OnEnchantTriggeredOnTarget -= HandleLocalEnchantTriggered;
                    enchantSystem.OnEquippedEnchantsChanged += HandleLocalEnchantsChanged;
                    enchantSystem.OnEnchantTriggeredOnTarget += HandleLocalEnchantTriggered;
                    PushLocalEnchantsToServer(enchantSystem.EquippedEnchants);
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            SyncedEnchantsPacked.OnValueChanged -= HandleSyncedEnchantsPackedChanged;

            if (swordSkills != null)
            {
                swordSkills.OnSkillPoseChanged -= HandleLocalSkillPoseChanged;
                swordSkills.OnSkillHitTarget -= HandleLocalSkillHitTarget;
            }

            if (enchantSystem != null)
            {
                enchantSystem.OnEquippedEnchantsChanged -= HandleLocalEnchantsChanged;
                enchantSystem.OnEnchantTriggeredOnTarget -= HandleLocalEnchantTriggered;
            }

            _pendingLocalEnchants.Clear();
            _serverEnchantCooldownUntil.Clear();
            _lastLifestealHitSequence = -1;
        }

        private void LateUpdate()
        {
            if (!IsOwner || !IsSpawned || _pendingLocalEnchants.Count == 0)
            {
                return;
            }

            // Flush AFTER Update and coroutines so ReportPvPHitServerRpc / ReportSkillHitServerRpc
            // ALWAYS reach the server ahead of ReportEnchantProcServerRpc (fixes OnEnable vs OnNetworkSpawn order).
            for (int i = 0; i < _pendingLocalEnchants.Count; i++)
            {
                PendingEnchantProc proc = _pendingLocalEnchants[i];
                ReportEnchantProcServerRpc(proc.victimNetId, proc.hitPoint, proc.enchantValue);
            }
            _pendingLocalEnchants.Clear();
        }

        /// <summary>
        /// Clears transient combat debuffs/queues/cooldowns for a new round while KEEPING equipped skills & enchants.
        /// </summary>
        public void ClearCombatStateForNewRound()
        {
            _pendingLocalEnchants.Clear();
            _serverEnchantCooldownUntil.Clear();
            _lastLifestealHitSequence = -1;
            enchantSystem?.ClearIncomingDebuffs();
        }

        /// <summary>
        /// Clears all networked skill & enchant states (used on full Match Rematch).
        /// </summary>
        public void ResetForRematch()
        {
            ClearCombatStateForNewRound();

            if (IsOwner)
            {
                swordSkills?.ResetForRematch();
                enchantSystem?.ResetForRematch();
                if (IsSpawned) SetEnchantsServerRpc(0);
            }
            else if (IsServer)
            {
                SyncedEnchantsPacked.Value = 0;
                SyncedEnchantType.Value = 0;
                enchantSystem?.ResetForRematch();
            }
        }

        /// <summary>
        /// Server-only: checks if GuardBreaker is equipped on this attacker and off cooldown.
        /// Consumes its 8s cooldown only when actually piercing an enemy Block (never called on Parry).
        /// </summary>
        public bool TryConsumeServerGuardBreaker(out float overrideBlockMultiplier)
        {
            overrideBlockMultiplier = skillSpec != null ? skillSpec.guardBreakerBlockDamageMultiplier : 0.55f;
            if (!IsServer || NetworkManager == null)
            {
                return false;
            }

            if (!HasServerEnchant(SwordEnchantType.GuardBreaker))
            {
                return false;
            }

            double now = NetworkManager.ServerTime.Time;
            if (_serverEnchantCooldownUntil.TryGetValue(SwordEnchantType.GuardBreaker, out double readyAt) && now < readyAt)
            {
                return false;
            }

            float cd = GetEnchantCooldownSeconds(SwordEnchantType.GuardBreaker);
            _serverEnchantCooldownUntil[SwordEnchantType.GuardBreaker] = now + cd;

            if (IsOwner && enchantSystem != null)
            {
                enchantSystem.TryConsumeGuardBreaker(out _);
            }
            else
            {
                NotifyEnchantCooldownStartedRpc((int)SwordEnchantType.GuardBreaker);
            }

            return true;
        }

        public bool HasServerEnchant(SwordEnchantType type)
        {
            if (type == SwordEnchantType.None)
            {
                return false;
            }

            int packed = SyncedEnchantsPacked.Value;
            for (int slot = 0; slot < SwordEnchantSystem.MaxActiveEnchants; slot++)
            {
                int value = (packed >> (slot * 4)) & 0xF;
                if (value == (int)type)
                {
                    return true;
                }
            }

            return false;
        }

        private void HandleSyncedEnchantsPackedChanged(int previous, int next)
        {
            if (!IsOwner && enchantSystem != null)
            {
                ApplyPackedEnchantsToLocalSystem(next);
            }
        }

        private void ApplyPackedEnchantsToLocalSystem(int packed)
        {
            UnpackEnchants(packed, _unpackedBuffer);
            enchantSystem.SetEquippedEnchants(_unpackedBuffer);
        }

        private void HandleLocalEnchantsChanged(IReadOnlyList<SwordEnchantType> enchants)
        {
            if (IsSpawned)
            {
                PushLocalEnchantsToServer(enchants);
            }
        }

        private void PushLocalEnchantsToServer(IReadOnlyList<SwordEnchantType> enchants)
        {
            SetEnchantsServerRpc(PackEnchants(enchants));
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
            if (!IsSpawned || enchantType == SwordEnchantType.None || enchantType == SwordEnchantType.GuardBreaker || !(target is Component comp))
            {
                return;
            }

            NetworkObject victimNetObj = comp.GetComponentInParent<NetworkObject>();
            if (victimNetObj == null || victimNetObj == NetworkObject)
            {
                return;
            }

            // Defer until LateUpdate so the hit RPC is strictly sent first!
            _pendingLocalEnchants.Add(new PendingEnchantProc
            {
                victimNetId = victimNetObj.NetworkObjectId,
                hitPoint = hitPoint,
                enchantValue = (int)enchantType
            });
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SetEnchantsServerRpc(int packedEnchants)
        {
            UnpackEnchants(packedEnchants, _unpackedBuffer);
            int sanitized = PackEnchants(_unpackedBuffer);
            SyncedEnchantsPacked.Value = sanitized;
            SyncedEnchantType.Value = _unpackedBuffer.Count > 0 ? (int)_unpackedBuffer[_unpackedBuffer.Count - 1] : 0;

            if (!IsOwner && enchantSystem != null)
            {
                enchantSystem.SetEquippedEnchants(_unpackedBuffer);
            }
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

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void NotifyEnchantCooldownStartedRpc(int enchantValue)
        {
            if (!IsOwner || enchantSystem == null)
            {
                return;
            }

            if ((SwordEnchantType)enchantValue == SwordEnchantType.GuardBreaker)
            {
                enchantSystem.TryConsumeGuardBreaker(out _);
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

            if (victimNetObj == null || Vector3.Distance(transform.position, victimNetObj.transform.position) > maxSkillHitRange)
            {
                return;
            }

            ResolveReferences();
            // Scale defensive cap with authoritative upgraded damage so valid late-game Gold Leap Slams are not nerfed.
            float maxAllowedDamage = statsSync != null ? Mathf.Max(80f, statsSync.AuthoritativeDamage.Value * 2.6f) : 80f;
            float clampedDamage = Mathf.Clamp(requestedDamage, 1f, maxAllowedDamage);

            if (pvpCombat != null)
            {
                pvpCombat.ApplyServerValidatedPvPHit(victimNetObj, clampedDamage, hitPoint, isHeavy: false, out _, out _, out _);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ReportEnchantProcServerRpc(ulong victimNetId, Vector3 hitPoint, int enchantValue)
        {
            if (!IsPvPDamageAllowedNow() || NetworkManager == null)
            {
                return;
            }

            SwordEnchantType enchant = (SwordEnchantType)enchantValue;
            if (enchant == SwordEnchantType.None || enchant == SwordEnchantType.GuardBreaker)
            {
                return;
            }

            if (!HasServerEnchant(enchant))
            {
                return;
            }

            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(victimNetId, out NetworkObject victimNetObj) || victimNetObj == null)
            {
                return;
            }

            if (!victimNetObj.TryGetComponent(out NetworkKnightOwner _))
            {
                return;
            }

            if (Vector3.Distance(transform.position, victimNetObj.transform.position) > maxSkillHitRange)
            {
                return;
            }

            ResolveReferences();
            if (pvpCombat == null || !pvpCombat.TryGetRecentServerHit(
                    victimNetObj.OwnerClientId,
                    0.85,
                    out int hitSequence,
                    out float actualDamage,
                    out bool wasBlocked,
                    out bool wasParried))
            {
                return;
            }

            // Never apply ANY enchant effect or Lifesteal when the hit was Parried!
            if (wasParried)
            {
                return;
            }

            double now = NetworkManager.ServerTime.Time;
            if (_serverEnchantCooldownUntil.TryGetValue(enchant, out double readyAt) && now < readyAt)
            {
                return;
            }

            if (enchant == SwordEnchantType.Lifesteal)
            {
                // Lifesteal heals 20% of ACTUAL unblocked damage only (never on blocked/parried hits, never double-heal same hit).
                if (wasBlocked || actualDamage <= 0f || hitSequence == _lastLifestealHitSequence)
                {
                    return;
                }

                _lastLifestealHitSequence = hitSequence;
                _serverEnchantCooldownUntil[enchant] = now + GetEnchantCooldownSeconds(enchant);

                float fraction = skillSpec != null ? skillSpec.lifestealFraction : 0.20f;
                if (TryGetComponent(out HealthComponent attackerHp))
                {
                    attackerHp.Heal(actualDamage * fraction);
                }
                return;
            }

            _serverEnchantCooldownUntil[enchant] = now + GetEnchantCooldownSeconds(enchant);

            if (victimNetObj.TryGetComponent(out NetworkSkillSync victimSync))
            {
                victimSync.ApplyIncomingEnchantRpc(enchantValue, hitPoint);
            }
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ApplyIncomingEnchantRpc(int enchantValue, Vector3 hitPoint)
        {
            if (!IsPvPDamageAllowedNow())
            {
                return;
            }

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

        private float GetEnchantCooldownSeconds(SwordEnchantType type)
        {
            if (enchantSystem != null)
            {
                return enchantSystem.GetCooldownForEnchant(type);
            }

            return type switch
            {
                SwordEnchantType.Fire => skillSpec != null ? skillSpec.fireCooldown : 6.0f,
                SwordEnchantType.Slow => skillSpec != null ? skillSpec.slowCooldown : 5.0f,
                SwordEnchantType.Lightning => skillSpec != null ? skillSpec.lightningCooldown : 10.0f,
                SwordEnchantType.Lifesteal => skillSpec != null ? skillSpec.lifestealCooldown : 4.0f,
                SwordEnchantType.Bleed => skillSpec != null ? skillSpec.bleedCooldown : 7.0f,
                SwordEnchantType.GuardBreaker => skillSpec != null ? skillSpec.guardBreakerCooldown : 8.0f,
                _ => 0f
            };
        }

        private static int PackEnchants(IReadOnlyList<SwordEnchantType> enchants)
        {
            if (enchants == null || enchants.Count == 0)
            {
                return 0;
            }

            int packed = 0;
            int slot = 0;
            for (int i = 0; i < enchants.Count && slot < SwordEnchantSystem.MaxActiveEnchants; i++)
            {
                int val = (int)enchants[i];
                if (val < 1 || val > 6)
                {
                    continue;
                }

                // Deduplicate
                bool duplicate = false;
                for (int s = 0; s < slot; s++)
                {
                    if (((packed >> (s * 4)) & 0xF) == val)
                    {
                        duplicate = true;
                        break;
                    }
                }
                if (duplicate) continue;

                packed |= (val & 0xF) << (slot * 4);
                slot++;
            }

            return packed;
        }

        private static void UnpackEnchants(int packed, List<SwordEnchantType> output)
        {
            output.Clear();
            for (int slot = 0; slot < SwordEnchantSystem.MaxActiveEnchants; slot++)
            {
                int val = (packed >> (slot * 4)) & 0xF;
                if (val < 1 || val > 6)
                {
                    continue;
                }

                SwordEnchantType e = (SwordEnchantType)val;
                if (!output.Contains(e))
                {
                    output.Add(e);
                }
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
            if (statsSync == null) statsSync = GetComponent<NetworkPlayerStatsSync>();
            if (matchManager == null) matchManager = FindFirstObjectByType<NetworkMatchManager>();
        }
    }
}
