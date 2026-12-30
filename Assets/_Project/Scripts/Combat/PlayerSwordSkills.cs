using System;
using System.Collections;
using System.Collections.Generic;
using MonsterKnight.Core;
using MonsterKnight.Network;
using MonsterKnight.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Executes the 3 active sword combat skills bound to Keys 1, 2, 3:
    /// - 1: Dash Thrust (forward lunge + sword snapped straight ahead)
    /// - 2: Whirlwind Spin (arms raised windup -> 360° spin with periodic AoE hits)
    /// - 3: Leap Slam (forward arc jump -> heavy overhead AoE slam + shockwave + knockback)
    /// Drives both KnightProceduralAnimator (3rd-person Capsule 2-arm rig) and optional FP SwordPivot.
    /// Exposes clean events for NetworkSkillSync (PvP) and SkillBarHud (cooldown display).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerSwordSkills : MonoBehaviour
    {
        [Header("Data & Input")]
        [SerializeField] private SwordSkillSpec spec;
        [SerializeField] private InputActionReference skill1Action;
        [SerializeField] private InputActionReference skill2Action;
        [SerializeField] private InputActionReference skill3Action;

        [Header("References")]
        [SerializeField] private CursorController cursorController;
        [SerializeField] private FirstPersonMotor motor;
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private PlayerBlockParry blockParry;
        [SerializeField] private RuntimePlayerStats runtimeStats;
        [SerializeField] private PlayerStats fallbackStats;
        [SerializeField] private KnightProceduralAnimator proceduralAnimator;
        [SerializeField] private Transform cameraTransform;
        [Tooltip("Optional first-person SwordPivot so the local owner also sees the Thrust / Spin / Slam motion.")]
        [SerializeField] private Transform fpSwordPivot;
        [SerializeField] private LayerMask hitLayers = ~0;
        [SerializeField] private LayerMask wallLayers = 1;

        [Header("Slam Shockwave VFX (No Extra Assets Required)")]
        [SerializeField] private Color slamRingColor = new Color(1f, 0.722f, 0f, 0.95f); // #FFB800 Gold
        [SerializeField] private float slamRingDuration = 0.35f;

        [Header("Unlock State (Bought in Pre-Duel Shop or Draft)")]
        [Tooltip("Enable for quick solo testing in Editor; set FALSE in the real match flow so players unlock/buy skills!")]
        [SerializeField] private bool unlockAllForDebug = false;
        [SerializeField] private bool thrustUnlocked;
        [SerializeField] private bool spinUnlocked;
        [SerializeField] private bool leapUnlocked;

        [Header("Debug Snapshot (Read-Only)")]
        [SerializeField] private SwordSkillId activeSkillView = SwordSkillId.None;
        [SerializeField] private float cd1View;
        [SerializeField] private float cd2View;
        [SerializeField] private float cd3View;

        private CharacterController _controller;
        private NetworkObject _networkObject;
        private HealthComponent _healthComponent;
        private Coroutine _activeRoutine;
        private SwordSkillId _activeSkill = SwordSkillId.None;
        private float _cd1;
        private float _cd2;
        private float _cd3;
        private Vector3 _fpSwordRestPos;
        private Quaternion _fpSwordRestRot;
        private bool _hasFpSwordRest;
        private static Material _sharedRingMat;
        private static int _activeInstanceCount;
        private readonly HashSet<Transform> _hitSet = new HashSet<Transform>();
        private readonly List<GameObject> _activeRings = new List<GameObject>();
        private readonly List<Coroutine> _ringRoutines = new List<Coroutine>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticResources()
        {
            _activeInstanceCount = 0;
            if (_sharedRingMat != null)
            {
                DestroyImmediate(_sharedRingMat);
                _sharedRingMat = null;
            }
        }

        public SwordSkillId ActiveSkill => _activeSkill;
        public bool IsSkillActive => _activeSkill != SwordSkillId.None;
        public SwordSkillSpec Spec => spec;

        /// <summary>Fired when a skill is unlocked or locked (used by SkillBarHud).</summary>
        public event Action<SwordSkillId, bool> OnSkillUnlockChanged;
        /// <summary>Called when a skill starts or switches animation pose (used by NetworkSkillSync).</summary>
        public event Action<KnightAnimPose, float> OnSkillPoseChanged;
        /// <summary>Called whenever a skill damages a target (used by NetworkSkillSync / Enchants).</summary>
        public event Action<IDamageable, Vector3, float, float, SwordSkillId> OnSkillHitTarget;
        /// <summary>Fired every frame while a skill is on cooldown or finishes (used by SkillBarHud).</summary>
        public event Action<SwordSkillId, float, float> OnCooldownUpdated;
        /// <summary>Fired when a skill triggers (for SFX/VFX hooks).</summary>
        public event Action<SwordSkillId> OnSkillTriggered;

        private void Awake()
        {
            _activeInstanceCount++;
            _controller = GetComponent<CharacterController>();
            _networkObject = GetComponent<NetworkObject>();
            ResolveReferences();
            CacheFpSwordRest();
        }

        private void OnDestroy()
        {
            CleanupActiveRings();
            _activeInstanceCount = Mathf.Max(0, _activeInstanceCount - 1);
            if (_activeInstanceCount == 0 && _sharedRingMat != null)
            {
                Destroy(_sharedRingMat);
                _sharedRingMat = null;
            }
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (skill1Action != null && skill1Action.action != null)
            {
                skill1Action.action.Enable();
                skill1Action.action.performed += HandleSkill1;
            }
            if (skill2Action != null && skill2Action.action != null)
            {
                skill2Action.action.Enable();
                skill2Action.action.performed += HandleSkill2;
            }
            if (skill3Action != null && skill3Action.action != null)
            {
                skill3Action.action.Enable();
                skill3Action.action.performed += HandleSkill3;
            }
        }

        private void OnDisable()
        {
            // Never call .action.Disable() on shared InputActionReferences!
            if (skill1Action != null && skill1Action.action != null)
            {
                skill1Action.action.performed -= HandleSkill1;
            }
            if (skill2Action != null && skill2Action.action != null)
            {
                skill2Action.action.performed -= HandleSkill2;
            }
            if (skill3Action != null && skill3Action.action != null)
            {
                skill3Action.action.performed -= HandleSkill3;
            }

            CancelActiveSkill();
            CleanupActiveRings();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            TickCooldown(SwordSkillId.DashThrust, ref _cd1, GetCooldown(SwordSkillId.DashThrust), dt);
            TickCooldown(SwordSkillId.WhirlwindSpin, ref _cd2, GetCooldown(SwordSkillId.WhirlwindSpin), dt);
            TickCooldown(SwordSkillId.LeapSlam, ref _cd3, GetCooldown(SwordSkillId.LeapSlam), dt);

            cd1View = _cd1;
            cd2View = _cd2;
            cd3View = _cd3;
            activeSkillView = _activeSkill;
        }

        public float GetCooldownRemaining(SwordSkillId id)
        {
            return id switch
            {
                SwordSkillId.DashThrust => _cd1,
                SwordSkillId.WhirlwindSpin => _cd2,
                SwordSkillId.LeapSlam => _cd3,
                _ => 0f
            };
        }

        public float GetCooldown(SwordSkillId id)
        {
            return id switch
            {
                SwordSkillId.DashThrust => spec != null ? spec.thrustCooldown : 5.0f,
                SwordSkillId.WhirlwindSpin => spec != null ? spec.spinCooldown : 11.0f,
                SwordSkillId.LeapSlam => spec != null ? spec.leapCooldown : 9.0f,
                _ => 0f
            };
        }

        public SwordSkillId EquippedSkill
        {
            get
            {
                if (thrustUnlocked) return SwordSkillId.DashThrust;
                if (spinUnlocked) return SwordSkillId.WhirlwindSpin;
                if (leapUnlocked) return SwordSkillId.LeapSlam;
                return SwordSkillId.None;
            }
        }

        public bool IsSkillUnlocked(SwordSkillId id)
        {
            if (unlockAllForDebug)
            {
                return id != SwordSkillId.None;
            }

            return id switch
            {
                SwordSkillId.DashThrust => thrustUnlocked,
                SwordSkillId.WhirlwindSpin => spinUnlocked,
                SwordSkillId.LeapSlam => leapUnlocked,
                _ => false
            };
        }

        /// <summary>
        /// Single-skill rule: equipping a new skill replaces any previously equipped skill!
        /// </summary>
        public void UnlockSkill(SwordSkillId id)
        {
            if (id == SwordSkillId.None)
            {
                return;
            }

            if (_activeSkill != SwordSkillId.None && _activeSkill != id)
            {
                CancelActiveSkill();
            }

            bool prevThrust = thrustUnlocked;
            bool prevSpin = spinUnlocked;
            bool prevLeap = leapUnlocked;

            thrustUnlocked = id == SwordSkillId.DashThrust;
            spinUnlocked = id == SwordSkillId.WhirlwindSpin;
            leapUnlocked = id == SwordSkillId.LeapSlam;

            // Reset cooldown when newly equipping/swapping to a different skill.
            if (id == SwordSkillId.DashThrust && !prevThrust) { _cd1 = 0f; OnCooldownUpdated?.Invoke(id, 0f, GetCooldown(id)); }
            if (id == SwordSkillId.WhirlwindSpin && !prevSpin) { _cd2 = 0f; OnCooldownUpdated?.Invoke(id, 0f, GetCooldown(id)); }
            if (id == SwordSkillId.LeapSlam && !prevLeap) { _cd3 = 0f; OnCooldownUpdated?.Invoke(id, 0f, GetCooldown(id)); }

            if (prevThrust != thrustUnlocked) OnSkillUnlockChanged?.Invoke(SwordSkillId.DashThrust, thrustUnlocked);
            if (prevSpin != spinUnlocked) OnSkillUnlockChanged?.Invoke(SwordSkillId.WhirlwindSpin, spinUnlocked);
            if (prevLeap != leapUnlocked) OnSkillUnlockChanged?.Invoke(SwordSkillId.LeapSlam, leapUnlocked);
        }

        /// <summary>
        /// Resets active casts, cooldowns, and unlocked skills cleanly for full match Rematch.
        /// </summary>
        public void ResetForRematch()
        {
            ResetAllSkills(lockSkills: true);
        }

        public void ResetAllSkills(bool lockSkills = true)
        {
            CancelActiveSkill();
            CleanupActiveRings();
            _cd1 = 0f;
            _cd2 = 0f;
            _cd3 = 0f;
            cd1View = 0f;
            cd2View = 0f;
            cd3View = 0f;
            activeSkillView = SwordSkillId.None;

            if (lockSkills)
            {
                bool prevThrust = thrustUnlocked;
                bool prevSpin = spinUnlocked;
                bool prevLeap = leapUnlocked;
                thrustUnlocked = false;
                spinUnlocked = false;
                leapUnlocked = false;
                if (prevThrust) OnSkillUnlockChanged?.Invoke(SwordSkillId.DashThrust, false);
                if (prevSpin) OnSkillUnlockChanged?.Invoke(SwordSkillId.WhirlwindSpin, false);
                if (prevLeap) OnSkillUnlockChanged?.Invoke(SwordSkillId.LeapSlam, false);
            }

            OnCooldownUpdated?.Invoke(SwordSkillId.DashThrust, 0f, GetCooldown(SwordSkillId.DashThrust));
            OnCooldownUpdated?.Invoke(SwordSkillId.WhirlwindSpin, 0f, GetCooldown(SwordSkillId.WhirlwindSpin));
            OnCooldownUpdated?.Invoke(SwordSkillId.LeapSlam, 0f, GetCooldown(SwordSkillId.LeapSlam));
        }

        public void CancelActiveSkill()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            _activeSkill = SwordSkillId.None;
            activeSkillView = SwordSkillId.None;
            if (motor != null)
            {
                motor.ClearSpeedMultiplier(this);
                motor.SetGravityEnabled(true);
            }

            SetPose(KnightAnimPose.None, -1f);
            RestoreFpSword();
        }

        public bool TryTriggerSkill(SwordSkillId id)
        {
            if (!CanUseSkill(id))
            {
                return false;
            }

            if (blockParry != null && blockParry.IsBlocking)
            {
                blockParry.CancelBlock();
            }

            switch (id)
            {
                case SwordSkillId.DashThrust:
                    _cd1 = GetCooldown(id);
                    _activeRoutine = StartCoroutine(DashThrustRoutine());
                    break;
                case SwordSkillId.WhirlwindSpin:
                    _cd2 = GetCooldown(id);
                    _activeRoutine = StartCoroutine(WhirlwindSpinRoutine());
                    break;
                case SwordSkillId.LeapSlam:
                    _cd3 = GetCooldown(id);
                    _activeRoutine = StartCoroutine(LeapSlamRoutine());
                    break;
                default:
                    return false;
            }

            OnSkillTriggered?.Invoke(id);
            return true;
        }

        private bool CanUseSkill(SwordSkillId id)
        {
            if (!isActiveAndEnabled || IsSkillActive || id == SwordSkillId.None || !IsSkillUnlocked(id))
            {
                return false;
            }

            if (_networkObject != null && _networkObject.IsSpawned && !_networkObject.IsOwner)
            {
                return false;
            }

            if (_healthComponent != null && !_healthComponent.IsAlive)
            {
                return false;
            }

            if (cursorController != null && !cursorController.IsGameplayInputActive)
            {
                return false;
            }

            if (meleeAttack != null && meleeAttack.IsStaggered)
            {
                return false;
            }

            return GetCooldownRemaining(id) <= 0.001f;
        }

        private IEnumerator DashThrustRoutine()
        {
            _activeSkill = SwordSkillId.DashThrust;
            float windup = spec != null ? spec.thrustWindup : 0.08f;
            float duration = spec != null ? spec.thrustDuration : 0.24f;
            float distance = spec != null ? spec.thrustDistance : 4.5f;
            float hitRadius = spec != null ? spec.thrustHitRadius : 1.6f;
            float dmgMult = spec != null ? spec.thrustDamageMultiplier : 1.45f;
            float knockback = spec != null ? spec.thrustKnockback : 1.2f;

            Vector3 forward = GetFlatForward();
            float speed = distance / Mathf.Max(0.05f, duration);

            SetPose(KnightAnimPose.DashThrust, windup + duration + 0.10f);
            SetFpSwordOffset(new Vector3(-0.22f, -0.02f, 0.22f), Quaternion.Euler(78f, 0f, 0f));

            if (windup > 0f)
            {
                yield return new WaitForSeconds(windup);
            }

            _hitSet.Clear();
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;

                float step = speed * dt;
                if (!HasBlockingWallAhead(transform.position + Vector3.up * 0.9f, forward, step + 0.55f) &&
                    _controller != null && _controller.enabled)
                {
                    _controller.Move(forward * step);
                }

                // Thrust straight forward hitbox
                Vector3 hitCenter = transform.position + Vector3.up * 1.0f + forward * 1.55f;
                ApplySphereDamage(hitCenter, hitRadius, dmgMult, knockback, SwordSkillId.DashThrust, singleHitPerTarget: true);
                SetFpSwordOffset(new Vector3(-0.26f, 0.0f, 0.42f), Quaternion.Euler(84f, 0f, 0f));
                yield return null;
            }

            yield return new WaitForSeconds(0.08f);
            RestoreFpSword();
            SetPose(KnightAnimPose.None, -1f);
            _activeSkill = SwordSkillId.None;
            _activeRoutine = null;
        }

        private IEnumerator WhirlwindSpinRoutine()
        {
            _activeSkill = SwordSkillId.WhirlwindSpin;
            float windup = spec != null ? spec.spinWindup : 0.55f;
            float duration = spec != null ? spec.spinDuration : 2.6f;
            float tickInterval = spec != null ? spec.spinTickInterval : 0.35f;
            float radius = spec != null ? spec.spinRadius : 2.6f;
            float dmgMult = spec != null ? spec.spinDamageMultiplierPerTick : 0.45f;
            float moveMult = spec != null ? spec.spinMoveSpeedMultiplier : 0.7f;

            // Phase 1: Raise both arms clearly overhead (readable telegraph)
            SetPose(KnightAnimPose.WhirlwindWindup, windup);
            SetFpSwordOffset(new Vector3(-0.18f, 0.38f, 0.05f), Quaternion.Euler(-35f, 0f, -15f));
            yield return new WaitForSeconds(windup);

            // Phase 2: Continuous 360° sword spin with periodic AoE ticks
            SetPose(KnightAnimPose.WhirlwindSpin, duration);
            if (motor != null)
            {
                motor.SetSpeedMultiplier(this, moveMult);
            }

            float elapsed = 0f;
            float nextTick = 0f;
            while (elapsed < duration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;

                // Smooth spinning blade sweep visible in first person too (only when KnightProceduralAnimator doesn't own the rig)
                if (proceduralAnimator == null && fpSwordPivot != null && _hasFpSwordRest)
                {
                    float spin = elapsed * 960f;
                    fpSwordPivot.localPosition = _fpSwordRestPos + new Vector3(-0.18f, 0.02f, 0.14f);
                    fpSwordPivot.localRotation = Quaternion.Euler(78f, spin, 0f);
                }

                if (elapsed >= nextTick)
                {
                    nextTick += tickInterval;
                    _hitSet.Clear();
                    ApplySphereDamage(transform.position + Vector3.up * 1.0f, radius, dmgMult, 0.45f, SwordSkillId.WhirlwindSpin, singleHitPerTarget: true);
                    SpawnRadialRing(transform.position + Vector3.up * 0.9f, radius, new Color(0.267f, 1f, 0.102f, 0.45f), 0.18f);
                }

                yield return null;
            }

            if (motor != null)
            {
                motor.ClearSpeedMultiplier(this);
            }

            RestoreFpSword();
            SetPose(KnightAnimPose.None, -1f);
            _activeSkill = SwordSkillId.None;
            _activeRoutine = null;
        }

        private IEnumerator LeapSlamRoutine()
        {
            _activeSkill = SwordSkillId.LeapSlam;
            float airDuration = spec != null ? spec.leapAirDuration : 0.50f;
            float height = spec != null ? spec.leapHeight : 2.2f;
            float forwardDist = spec != null ? spec.leapForwardDistance : 4.0f;
            float recovery = spec != null ? spec.leapRecovery : 0.15f;
            float impactRadius = spec != null ? spec.leapImpactRadius : 3.2f;
            float dmgMult = spec != null ? spec.leapDamageMultiplier : 2.22f;
            float knockback = spec != null ? spec.leapKnockback : 1.8f;

            Vector3 forward = GetFlatForward();
            float forwardSpeed = forwardDist / Mathf.Max(0.15f, airDuration);

            if (motor != null)
            {
                motor.SetGravityEnabled(false);
            }

            SetPose(KnightAnimPose.LeapWindup, airDuration);
            SetFpSwordOffset(new Vector3(-0.15f, 0.42f, 0.0f), Quaternion.Euler(-45f, 0f, 0f));

            float elapsed = 0f;
            float prevArcY = 0f;
            bool hitCeiling = false;
            while (elapsed < airDuration)
            {
                float dt = Time.deltaTime;
                elapsed = Mathf.Min(airDuration, elapsed + dt);
                float u = elapsed / airDuration;

                float arcY = 4f * height * u * (1f - u);
                float deltaY = arcY - prevArcY;
                prevArcY = arcY;
                if (hitCeiling && deltaY > 0f)
                {
                    deltaY = 0f;
                }

                Vector3 move = Vector3.up * deltaY;
                float stepFwd = forwardSpeed * dt;
                if (!HasBlockingWallAhead(transform.position + Vector3.up * 1.0f, forward, stepFwd + 0.55f))
                {
                    move += forward * stepFwd;
                }

                if (_controller != null && _controller.enabled)
                {
                    CollisionFlags flags = _controller.Move(move);
                    if ((flags & CollisionFlags.Above) != 0)
                    {
                        hitCeiling = true;
                    }
                    if (u > 0.5f && (flags & CollisionFlags.Below) != 0)
                    {
                        break;
                    }
                }

                yield return null;
            }

            if (motor != null)
            {
                motor.SetGravityEnabled(true);
            }

            // Slam Impact!
            SetPose(KnightAnimPose.LeapSlam, recovery + 0.20f);
            SetFpSwordOffset(new Vector3(-0.22f, -0.34f, 0.34f), Quaternion.Euler(95f, 0f, 0f));

            Vector3 impactCenter = transform.position + forward * 1.2f;
            _hitSet.Clear();
            ApplySphereDamage(impactCenter + Vector3.up * 0.6f, impactRadius, dmgMult, knockback, SwordSkillId.LeapSlam, singleHitPerTarget: true);
            SpawnRadialRing(impactCenter + Vector3.up * 0.12f, impactRadius, slamRingColor, slamRingDuration);

            if (recovery > 0f)
            {
                yield return new WaitForSeconds(recovery);
            }

            RestoreFpSword();
            SetPose(KnightAnimPose.None, -1f);
            _activeSkill = SwordSkillId.None;
            _activeRoutine = null;
        }

        private void ApplySphereDamage(
            Vector3 center,
            float radius,
            float damageMultiplier,
            float knockbackDistance,
            SwordSkillId skillId,
            bool singleHitPerTarget)
        {
            float baseDamage = runtimeStats != null ? runtimeStats.AttackDamage : (fallbackStats != null ? fallbackStats.attackDamage : 18f);
            float damage = baseDamage * damageMultiplier;

            Collider[] hits = Physics.OverlapSphere(center, radius, hitLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i];
                if (col == null)
                {
                    continue;
                }

                Transform hitRoot = col.transform.root;
                if (hitRoot == transform.root)
                {
                    continue;
                }

                IDamageable damageable = col.GetComponentInParent<IDamageable>();
                if (damageable == null || !damageable.IsAlive)
                {
                    continue;
                }

                Transform targetKey = (damageable as Component)?.transform ?? hitRoot;
                if (singleHitPerTarget && !_hitSet.Add(targetKey))
                {
                    continue;
                }

                Vector3 hitPoint = col.ClosestPoint(center);
                bool isLocalAllowed = meleeAttack == null || meleeAttack.ShouldApplyLocalDamage == null || meleeAttack.ShouldApplyLocalDamage(damageable);
                if (isLocalAllowed)
                {
                    damageable.TakeDamage(damage, hitPoint);
                    ApplySimpleLocalKnockback(targetKey, hitPoint, knockbackDistance);
                }

                OnSkillHitTarget?.Invoke(damageable, hitPoint, damage, knockbackDistance, skillId);
            }
        }

        private void ApplySimpleLocalKnockback(Transform target, Vector3 hitPoint, float distance)
        {
            if (target == null || distance <= 0.01f)
            {
                return;
            }

            Vector3 dir = target.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
            {
                dir = GetFlatForward();
            }
            dir.Normalize();

            const float clearance = 0.55f;
            float castLen = distance + clearance;
            RaycastHit[] hits = Physics.RaycastAll(target.position + Vector3.up * 0.6f, dir, castLen, wallLayers, QueryTriggerInteraction.Ignore);
            float closest = castLen;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform ht = hits[i].transform;
                if (ht == null || ht.root == target.root || ht.root == transform.root)
                {
                    continue;
                }

                if (hits[i].distance < closest)
                {
                    closest = hits[i].distance;
                }
            }

            float safeDist = Mathf.Clamp(closest - clearance, 0f, distance);
            if (safeDist <= 0.01f)
            {
                return;
            }

            CharacterController cc = target.GetComponent<CharacterController>();
            if (cc != null && cc.enabled)
            {
                cc.Move(dir * safeDist);
            }
            else
            {
                target.position += dir * safeDist;
            }
        }

        private bool HasBlockingWallAhead(Vector3 origin, Vector3 direction, float maxDistance)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, direction, maxDistance, wallLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Transform ht = hits[i].transform;
                if (ht == null || ht.root == transform.root)
                {
                    continue;
                }

                // Ignore targets that take damage (so players can lunge right up to enemies without stopping short)
                if (ht.GetComponentInParent<IDamageable>() != null)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private void SpawnRadialRing(Vector3 origin, float maxRadius, Color startColor, float duration)
        {
            Coroutine co = null;
            co = StartCoroutine(ShockwaveRingRoutine(origin, maxRadius, startColor, duration, () =>
            {
                if (co != null) _ringRoutines.Remove(co);
            }));
            _ringRoutines.Add(co);
        }

        private IEnumerator ShockwaveRingRoutine(Vector3 origin, float maxRadius, Color startColor, float duration, Action onComplete)
        {
            GameObject ring = new GameObject("Skill_ShockwaveRing");
            ring.transform.position = origin;
            _activeRings.Add(ring);

            LineRenderer line = ring.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 36;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            Material sharedMat = GetSharedRingMaterial();
            if (sharedMat != null)
            {
                line.sharedMaterial = sharedMat;
            }

            Color endColor = new Color(startColor.r, startColor.g, startColor.b, 0f);
            float elapsed = 0f;
            float safeDuration = Mathf.Max(0.05f, duration);
            while (elapsed < safeDuration && ring != null)
            {
                float t = Mathf.Clamp01(elapsed / safeDuration);
                float r = Mathf.Lerp(0.4f, maxRadius, 1f - Mathf.Pow(1f - t, 3f));
                float w = Mathf.Lerp(0.20f, 0.02f, t);
                line.startWidth = w;
                line.endWidth = w;
                line.startColor = Color.Lerp(startColor, endColor, t);
                line.endColor = Color.Lerp(startColor, endColor, t);

                for (int i = 0; i < 36; i++)
                {
                    float angle = (i / 36f) * Mathf.PI * 2f;
                    line.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r));
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            if (ring != null)
            {
                _activeRings.Remove(ring);
                Destroy(ring);
            }

            onComplete?.Invoke();
        }

        private void CleanupActiveRings()
        {
            for (int i = 0; i < _ringRoutines.Count; i++)
            {
                if (_ringRoutines[i] != null)
                {
                    StopCoroutine(_ringRoutines[i]);
                }
            }
            _ringRoutines.Clear();

            for (int i = 0; i < _activeRings.Count; i++)
            {
                if (_activeRings[i] != null)
                {
                    Destroy(_activeRings[i]);
                }
            }
            _activeRings.Clear();
        }

        private static Material GetSharedRingMaterial()
        {
            if (_sharedRingMat == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader != null)
                {
                    _sharedRingMat = new Material(shader) { name = "Mat_SkillRing_Shared", hideFlags = HideFlags.HideAndDontSave };
                }
            }
            return _sharedRingMat;
        }

        private void SetPose(KnightAnimPose pose, float duration)
        {
            if (proceduralAnimator != null)
            {
                proceduralAnimator.SetSkillPose(pose, duration);
            }

            OnSkillPoseChanged?.Invoke(pose, duration);
        }

        private void SetFpSwordOffset(Vector3 posOffset, Quaternion rot)
        {
            if (proceduralAnimator != null || fpSwordPivot == null || !_hasFpSwordRest)
            {
                return;
            }

            fpSwordPivot.localPosition = _fpSwordRestPos + posOffset;
            fpSwordPivot.localRotation = rot;
        }

        private void RestoreFpSword()
        {
            if (proceduralAnimator != null || fpSwordPivot == null || !_hasFpSwordRest)
            {
                return;
            }

            fpSwordPivot.localPosition = _fpSwordRestPos;
            fpSwordPivot.localRotation = _fpSwordRestRot;
        }

        private void CacheFpSwordRest()
        {
            if (fpSwordPivot != null)
            {
                _fpSwordRestPos = fpSwordPivot.localPosition;
                _fpSwordRestRot = fpSwordPivot.localRotation;
                _hasFpSwordRest = true;
            }
        }

        private Vector3 GetFlatForward()
        {
            Vector3 fwd = cameraTransform != null ? cameraTransform.forward : transform.forward;
            fwd.y = 0f;
            return fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;
        }

        private void TickCooldown(SwordSkillId id, ref float timer, float maxCd, float dt)
        {
            if (timer <= 0f)
            {
                return;
            }

            timer = Mathf.Max(0f, timer - dt);
            OnCooldownUpdated?.Invoke(id, timer, maxCd);
        }

        // Single-skill rule: Key [1] always casts the player's currently equipped skill!
        // Keys [2]/[3] are strictly disabled unless unlockAllForDebug is enabled for Editor testing.
        private void HandleSkill1(InputAction.CallbackContext ctx)
        {
            if (_networkObject != null && _networkObject.IsSpawned && !_networkObject.IsOwner)
            {
                return;
            }

            SwordSkillId equipped = EquippedSkill;
            if (equipped != SwordSkillId.None)
            {
                TryTriggerSkill(equipped);
            }
            else if (unlockAllForDebug)
            {
                TryTriggerSkill(SwordSkillId.DashThrust);
            }
        }
        private void HandleSkill2(InputAction.CallbackContext ctx)
        {
            if (_networkObject != null && _networkObject.IsSpawned && !_networkObject.IsOwner) return;
            if (unlockAllForDebug) TryTriggerSkill(SwordSkillId.WhirlwindSpin);
        }
        private void HandleSkill3(InputAction.CallbackContext ctx)
        {
            if (_networkObject != null && _networkObject.IsSpawned && !_networkObject.IsOwner) return;
            if (unlockAllForDebug) TryTriggerSkill(SwordSkillId.LeapSlam);
        }

        private void ResolveReferences()
        {
            if (_networkObject == null) _networkObject = GetComponent<NetworkObject>();
            if (_healthComponent == null) _healthComponent = GetComponent<HealthComponent>();
            if (cursorController == null) cursorController = GetComponent<CursorController>();
            if (motor == null) motor = GetComponent<FirstPersonMotor>();
            if (meleeAttack == null) meleeAttack = GetComponent<MeleeAttack>();
            if (blockParry == null) blockParry = GetComponent<PlayerBlockParry>();
            if (runtimeStats == null) runtimeStats = GetComponent<RuntimePlayerStats>();
            if (proceduralAnimator == null) proceduralAnimator = GetComponent<KnightProceduralAnimator>();
            if (cameraTransform == null)
            {
                Camera cam = GetComponentInChildren<Camera>(true);
                if (cam != null) cameraTransform = cam.transform;
            }
            if (fpSwordPivot == null && cameraTransform != null)
            {
                fpSwordPivot = cameraTransform.Find("SwordPivot");
            }
        }

        [ContextMenu("Debug: Unlock All 3 Skills")]
        private void DebugUnlockAll() { UnlockSkill(SwordSkillId.DashThrust); UnlockSkill(SwordSkillId.WhirlwindSpin); UnlockSkill(SwordSkillId.LeapSlam); }

        [ContextMenu("Debug: Cast 1 - Dash Thrust")]
        private void DebugThrust() { if (Application.isPlaying) { UnlockSkill(SwordSkillId.DashThrust); _cd1 = 0f; TryTriggerSkill(SwordSkillId.DashThrust); } }

        [ContextMenu("Debug: Cast 2 - Whirlwind Spin")]
        private void DebugSpin() { if (Application.isPlaying) { UnlockSkill(SwordSkillId.WhirlwindSpin); _cd2 = 0f; TryTriggerSkill(SwordSkillId.WhirlwindSpin); } }

        [ContextMenu("Debug: Cast 3 - Leap Slam")]
        private void DebugLeap() { if (Application.isPlaying) { UnlockSkill(SwordSkillId.LeapSlam); _cd3 = 0f; TryTriggerSkill(SwordSkillId.LeapSlam); } }
    }
}
