using MonsterKnight.Combat;
using MonsterKnight.Network;
using UnityEngine;

namespace MonsterKnight.Player
{
    public enum KnightAnimPose
    {
        None = 0,
        DashThrust = 1,
        WhirlwindWindup = 2,
        WhirlwindSpin = 3,
        LeapWindup = 4,
        LeapSlam = 5,
        ParryDeflect = 6,
        Stagger = 7
    }

    /// <summary>
    /// Code-driven procedural animator for KnightCapsuleRigBuilder's two-arm Capsule Knight.
    /// Drives Idle breathing, Walk arm swing, 3-step Combo swings, Block/Guard, Parry, Stagger,
    /// and all 3 active sword skill poses (DashThrust, WhirlwindWindup/Spin, LeapWindup/Slam).
    /// Also exposes PlayOneShotSwing / SetSkillPose hooks for NetworkSkillSync in PvP.
    /// </summary>
    public class KnightProceduralAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private KnightCapsuleRigBuilder rigBuilder;
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private PlayerBlockParry blockParry;
        [SerializeField] private NetworkPvPCombat pvpCombat;

        [Header("Motion Tuning")]
        [SerializeField] private float blendSpeed = 14f;
        [SerializeField] private float walkSwingAmplitude = 26f;
        [SerializeField] private float walkCycleSpeed = 9.5f;
        [SerializeField] private float idleBreathAmplitude = 0.03f;
        [SerializeField] private float idleBreathSpeed = 2.2f;
        [SerializeField] private float spinDegreesPerSecond = 960f;

        [Header("Swing Durations")]
        [SerializeField] private float lightSwingDuration = 0.28f;
        [SerializeField] private float heavySwingDuration = 0.42f;
        [SerializeField] private float parryDeflectDuration = 0.24f;

        [Header("Debug Snapshot (Read-Only)")]
        [SerializeField] private KnightAnimPose activePoseView = KnightAnimPose.None;
        [SerializeField] private bool isBlockingView;
        [SerializeField] private float moveSpeedView;

        private KnightAnimPose _overridePose = KnightAnimPose.None;
        private float _overrideTimer = -1f;
        private float _swingTimer;
        private float _swingDuration = 0.28f;
        private int _swingStep;
        private float _walkPhase;
        private float _spinAngle;
        private Vector3 _lastWorldPos;
        private bool _hasLastPos;
        private Vector3 _leftArmRestPos;
        private Vector3 _rightArmRestPos;
        private Transform _swordPivot;
        private Quaternion _swordPivotRestRot = Quaternion.identity;
        private Quaternion _invSwordVisualRestRot = Quaternion.identity;
        private bool _capturedArmRestPositions;

        public KnightAnimPose CurrentOverridePose => _overridePose;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            _lastWorldPos = transform.position;
            _hasLastPos = true;

            if (meleeAttack != null)
            {
                meleeAttack.OnAttackStarted += HandleAttackStarted;
            }

            if (blockParry != null)
            {
                blockParry.OnParrySucceeded += HandleParrySucceeded;
            }
        }

        private void OnDisable()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnAttackStarted -= HandleAttackStarted;
            }

            if (blockParry != null)
            {
                blockParry.OnParrySucceeded -= HandleParrySucceeded;
            }
        }

        /// <summary>
        /// Sets an active skill pose (DashThrust, WhirlwindWindup, WhirlwindSpin, LeapWindup, LeapSlam).
        /// Pass duration &lt;= 0f to hold the pose until ClearSkillPose() is called.
        /// </summary>
        public void SetSkillPose(KnightAnimPose pose, float duration = -1f)
        {
            _overridePose = pose;
            _overrideTimer = duration;
            if (pose != KnightAnimPose.WhirlwindSpin)
            {
                _spinAngle = 0f;
            }
        }

        /// <summary>
        /// Clears any active skill override pose and smoothly blends back to Idle/Walk/Block.
        /// </summary>
        public void ClearSkillPose()
        {
            _overridePose = KnightAnimPose.None;
            _overrideTimer = -1f;
        }

        /// <summary>
        /// Plays a procedural 1/2/3 combo swing (usable both locally and from network RPCs).
        /// </summary>
        public void PlaySwing(int stepIndex, bool isHeavy)
        {
            _swingStep = Mathf.Clamp(stepIndex, 0, 2);
            _swingDuration = isHeavy ? heavySwingDuration : lightSwingDuration;
            _swingTimer = _swingDuration;
        }

        private void HandleAttackStarted()
        {
            if (meleeAttack == null)
            {
                return;
            }

            PlaySwing(meleeAttack.LastSwingStep, meleeAttack.LastSwingWasHeavy);
        }

        private void HandleParrySucceeded()
        {
            SetSkillPose(KnightAnimPose.ParryDeflect, parryDeflectDuration);
        }

        private void Update()
        {
            if (rigBuilder == null || !rigBuilder.IsBuilt)
            {
                return;
            }

            if (!_capturedArmRestPositions)
            {
                _leftArmRestPos = rigBuilder.LeftArmPivot.localPosition;
                _rightArmRestPos = rigBuilder.RightArmPivot.localPosition;

                if (rigBuilder.RightHandSocket != null)
                {
                    _swordPivot = rigBuilder.RightHandSocket.Find("SwordPivot");
                    if (_swordPivot != null)
                    {
                        _swordPivotRestRot = _swordPivot.localRotation;
                        Transform swordVisual = _swordPivot.Find("SwordVisual");
                        _invSwordVisualRestRot = swordVisual != null
                            ? Quaternion.Inverse(swordVisual.localRotation)
                            : Quaternion.identity;
                    }
                }

                _capturedArmRestPositions = true;
            }

            float dt = Time.deltaTime;
            float horizSpeed = MeasureHorizontalSpeed(dt);
            moveSpeedView = horizSpeed;

            if (_overrideTimer > 0f)
            {
                _overrideTimer -= dt;
                if (_overrideTimer <= 0f)
                {
                    ClearSkillPose();
                }
            }

            if (_swingTimer > 0f)
            {
                _swingTimer = Mathf.Max(0f, _swingTimer - dt);
            }

            bool isBlocking = GetIsBlocking();
            bool isStaggered = meleeAttack != null && meleeAttack.IsStaggered;
            isBlockingView = isBlocking;

            // Default calm chest-level neutral poses (uses user's saved SwordPivot pose — NEVER enters camera!)
            Vector3 bodyPos = Vector3.zero;
            Quaternion bodyRot = Quaternion.identity;
            Vector3 leftArmPos = _leftArmRestPos;
            Vector3 rightArmPos = _rightArmRestPos;
            Quaternion leftArmRot = Quaternion.Euler(-16f, 10f, -8f);
            Quaternion rightArmRot = Quaternion.Euler(-4f, -4f, 2f);
            Quaternion swordPivotRot = _swordPivotRestRot;
            bool snapSwordPivotDirect = false;
            float targetSpinDelta = 0f;
            float targetBlendSpeed = blendSpeed;

            // 1. Base idle breathing / walk swing
            if (horizSpeed > 0.25f)
            {
                _walkPhase += dt * walkCycleSpeed * Mathf.Clamp(horizSpeed / 6f, 0.5f, 1.8f);
                float swing = Mathf.Sin(_walkPhase) * (walkSwingAmplitude * 0.65f);
                leftArmRot = Quaternion.Euler(-16f + swing, 10f, -8f);
                rightArmRot = Quaternion.Euler(-4f - swing * 0.35f, -4f, 2f);
                bodyPos.y = Mathf.Abs(Mathf.Sin(_walkPhase * 2f)) * 0.03f;
                bodyRot = Quaternion.Euler(3f, 0f, 0f);
            }
            else
            {
                float breath = Mathf.Sin(Time.time * idleBreathSpeed) * idleBreathAmplitude;
                bodyPos.y = breath;
                leftArmRot = Quaternion.Euler(-16f + breath * 60f, 10f, -8f);
                rightArmRot = Quaternion.Euler(-4f - breath * 25f, -4f, 2f);
            }

            // 2. Clean Block / Guard pose: Shield squarely in front, Sword held cleanly in front of the shield — ZERO camera clipping!
            if (isBlocking)
            {
                leftArmPos = _leftArmRestPos + new Vector3(0.08f, 0.02f, 0.24f);
                leftArmRot = Quaternion.Euler(-40f, 22f, -6f);

                rightArmPos = _rightArmRestPos + new Vector3(-0.14f, 0.00f, 0.34f);
                rightArmRot = Quaternion.Euler(-44f, -26f, 10f);
                swordPivotRot = _swordPivotRestRot;

                bodyRot = Quaternion.Euler(2f, -4f, 0f);
            }

            // 3. Classic chest-level top-down combo arcs (Top->Left, Top->Right, Top->Center Forward),
            //    matching SwordSwingFeedback's exact snappy Anticipation -> EaseOutCubic Slash -> Recovery curve!
            if (_swingTimer > 0f && _overridePose == KnightAnimPose.None)
            {
                float t = 1f - (_swingTimer / Mathf.Max(0.01f, _swingDuration));
                EvaluateComboPose(_swingStep, t, ref bodyRot, ref rightArmRot, ref leftArmRot, ref rightArmPos, ref swordPivotRot);
                snapSwordPivotDirect = _swordPivot != null;
                targetBlendSpeed = Mathf.Max(blendSpeed, 22f);
            }

            // 4. Stagger overrides idle/block/combo
            KnightAnimPose activePose = _overridePose;
            if (activePose == KnightAnimPose.None && isStaggered)
            {
                activePose = KnightAnimPose.Stagger;
            }

            activePoseView = activePose;

            switch (activePose)
            {
                case KnightAnimPose.DashThrust:
                    bodyPos = new Vector3(0f, -0.06f, 0.14f);
                    bodyRot = Quaternion.Euler(14f, 0f, 0f);
                    rightArmPos = _rightArmRestPos + new Vector3(-0.34f, 0.34f, 0.42f);
                    rightArmRot = Quaternion.Euler(0f, -4f, 0f);
                    swordPivotRot = _swordPivot != null
                        ? Quaternion.Euler(86f, -2f, 0f) * _invSwordVisualRestRot
                        : _swordPivotRestRot;
                    leftArmPos = _leftArmRestPos + new Vector3(0.02f, 0f, 0.16f);
                    leftArmRot = Quaternion.Euler(-42f, 18f, -10f);
                    break;

                case KnightAnimPose.WhirlwindWindup:
                    bodyPos = new Vector3(0f, 0.05f, 0f);
                    bodyRot = Quaternion.Euler(-8f, 0f, 0f);
                    rightArmPos = _rightArmRestPos + new Vector3(0.06f, 0.18f, 0.12f);
                    rightArmRot = Quaternion.Euler(-118f, 0f, 20f);  // Clearly raised overhead without clipping camera!
                    swordPivotRot = _swordPivotRestRot;
                    leftArmPos = _leftArmRestPos + new Vector3(-0.06f, 0.18f, 0.12f);
                    leftArmRot = Quaternion.Euler(-114f, 0f, -20f);
                    break;

                case KnightAnimPose.WhirlwindSpin:
                    bodyPos = new Vector3(0f, -0.03f, 0f);
                    bodyRot = Quaternion.Euler(5f, 0f, 0f);
                    rightArmPos = _rightArmRestPos + new Vector3(0.14f, 0.0f, 0.24f);
                    rightArmRot = Quaternion.Euler(-74f, 0f, 68f);   // Extended sideways 360° blade spin!
                    swordPivotRot = _swordPivotRestRot;
                    leftArmPos = _leftArmRestPos + new Vector3(-0.14f, 0.0f, 0.24f);
                    leftArmRot = Quaternion.Euler(-74f, 0f, -68f);
                    targetSpinDelta = spinDegreesPerSecond * dt;
                    break;

                case KnightAnimPose.LeapWindup:
                    bodyPos = new Vector3(0f, 0.10f, -0.04f);
                    bodyRot = Quaternion.Euler(-12f, 0f, 0f);
                    rightArmPos = _rightArmRestPos + new Vector3(0f, 0.22f, 0.16f);
                    rightArmRot = Quaternion.Euler(-115f, 0f, 10f);
                    swordPivotRot = _swordPivotRestRot;
                    leftArmPos = _leftArmRestPos + new Vector3(0f, 0.18f, 0.14f);
                    leftArmRot = Quaternion.Euler(-105f, 0f, -14f);
                    break;

                case KnightAnimPose.LeapSlam:
                    bodyPos = new Vector3(0f, -0.18f, 0.20f);
                    bodyRot = Quaternion.Euler(22f, 0f, 0f);
                    rightArmPos = _rightArmRestPos + new Vector3(-0.08f, -0.10f, 0.42f);
                    rightArmRot = Quaternion.Euler(-14f, -8f, 4f);
                    swordPivotRot = _swordPivotRestRot;
                    leftArmPos = _leftArmRestPos + new Vector3(0.02f, -0.06f, 0.22f);
                    leftArmRot = Quaternion.Euler(-28f, 16f, -16f);
                    break;

                case KnightAnimPose.ParryDeflect:
                    bodyRot = Quaternion.Euler(-4f, -14f, 0f);
                    leftArmPos = _leftArmRestPos + new Vector3(0.06f, 0.04f, 0.28f);
                    leftArmRot = Quaternion.Euler(-52f, -22f, -24f);
                    rightArmPos = _rightArmRestPos + new Vector3(-0.08f, 0.04f, 0.34f);
                    rightArmRot = Quaternion.Euler(-50f, 20f, 22f);
                    swordPivotRot = _swordPivotRestRot;
                    break;

                case KnightAnimPose.Stagger:
                    bodyPos = new Vector3(0f, -0.05f, -0.10f);
                    bodyRot = Quaternion.Euler(-16f, 0f, 0f);
                    leftArmRot = Quaternion.Euler(-22f, -24f, -28f);
                    rightArmRot = Quaternion.Euler(-18f, 24f, 28f);
                    swordPivotRot = _swordPivotRestRot;
                    break;
            }

            float alpha = 1f - Mathf.Exp(-targetBlendSpeed * dt);
            rigBuilder.BodyPivot.localPosition = Vector3.Lerp(rigBuilder.BodyPivot.localPosition, bodyPos, alpha);
            rigBuilder.BodyPivot.localRotation = Quaternion.Slerp(rigBuilder.BodyPivot.localRotation, bodyRot, alpha);
            rigBuilder.LeftArmPivot.localPosition = Vector3.Lerp(rigBuilder.LeftArmPivot.localPosition, leftArmPos, alpha);
            rigBuilder.LeftArmPivot.localRotation = Quaternion.Slerp(rigBuilder.LeftArmPivot.localRotation, leftArmRot, alpha);
            rigBuilder.RightArmPivot.localPosition = Vector3.Lerp(rigBuilder.RightArmPivot.localPosition, rightArmPos, alpha);
            rigBuilder.RightArmPivot.localRotation = Quaternion.Slerp(rigBuilder.RightArmPivot.localRotation, rightArmRot, alpha);
            if (_swordPivot != null)
            {
                _swordPivot.localRotation = snapSwordPivotDirect
                    ? swordPivotRot
                    : Quaternion.Slerp(_swordPivot.localRotation, swordPivotRot, alpha);
            }

            if (activePose == KnightAnimPose.WhirlwindSpin)
            {
                _spinAngle = Mathf.Repeat(_spinAngle + targetSpinDelta, 360f);
                rigBuilder.SpinPivot.localRotation = Quaternion.Euler(0f, _spinAngle, 0f);
            }
            else
            {
                _spinAngle = Mathf.LerpAngle(_spinAngle, 0f, alpha);
                rigBuilder.SpinPivot.localRotation = Quaternion.Slerp(rigBuilder.SpinPivot.localRotation, Quaternion.identity, alpha);
            }
        }

        private void EvaluateComboPose(
            int step,
            float t,
            ref Quaternion bodyRot,
            ref Quaternion rightArmRot,
            ref Quaternion leftArmRot,
            ref Vector3 rightArmPos,
            ref Quaternion swordPivotRot)
        {
            Vector3 anticipationOffset;
            Vector3 slashOffset;
            float anticipationEnd;
            float slashEnd;
            float bodyYawEnd;
            float bodyPitchSlash;

            switch (step)
            {
                case 0: // Step 1: Chest-level Top-Right -> Down-Left (matches original SwordSwingFeedback arc!)
                    anticipationOffset = new Vector3(-20f, 22f, -14f);
                    slashOffset = new Vector3(58f, -48f, 28f);
                    anticipationEnd = 0.06f / 0.36f;
                    slashEnd = 0.14f / 0.36f;
                    bodyYawEnd = -8f;
                    bodyPitchSlash = 4f;
                    break;

                case 1: // Step 2: Lift up -> Top-Left -> Down-Right (matches original feel, cleanly from above!)
                    anticipationOffset = new Vector3(-20f, -28f, 16f);
                    slashOffset = new Vector3(52f, 34f, -24f);
                    anticipationEnd = 0.06f / 0.36f;
                    slashEnd = 0.14f / 0.36f;
                    bodyYawEnd = 8f;
                    bodyPitchSlash = 4f;
                    break;

                default: // Step 3 (Heavy): Lift up -> straight down center-forward (hits right in front, not too far!)
                    anticipationOffset = new Vector3(-48f, -10f, 0f);
                    slashOffset = new Vector3(76f, -12f, 2f);
                    anticipationEnd = 0.11f / 0.475f;
                    slashEnd = 0.175f / 0.475f;
                    bodyYawEnd = 0f;
                    bodyPitchSlash = 8f;
                    break;
            }

            Quaternion anticipationRot = _swordPivotRestRot * Quaternion.Euler(anticipationOffset);
            Quaternion slashRot = _swordPivotRestRot * Quaternion.Euler(slashOffset);

            float clampedT = Mathf.Clamp01(t);
            if (clampedT < anticipationEnd)
            {
                float u = Mathf.SmoothStep(0f, 1f, clampedT / Mathf.Max(0.001f, anticipationEnd));
                swordPivotRot = Quaternion.Slerp(_swordPivotRestRot, anticipationRot, u);
                bodyRot = Quaternion.Euler(-2f * u, -bodyYawEnd * 0.4f * u, 0f);
                rightArmPos = _rightArmRestPos + new Vector3(0f, 0.05f * u, 0.04f * u);
            }
            else if (clampedT < slashEnd)
            {
                float rawU = Mathf.Clamp01((clampedT - anticipationEnd) / Mathf.Max(0.001f, slashEnd - anticipationEnd));
                float inv = 1f - rawU;
                float burst = 1f - (inv * inv * inv); // Exact snappy ease-out cubic burst from SwordSwingFeedback!
                swordPivotRot = Quaternion.Slerp(anticipationRot, slashRot, burst);
                bodyRot = Quaternion.Euler(Mathf.Lerp(-2f, bodyPitchSlash, burst), Mathf.Lerp(-bodyYawEnd * 0.4f, bodyYawEnd, burst), 0f);
                rightArmPos = _rightArmRestPos + new Vector3(0f, Mathf.Lerp(0.05f, -0.02f, burst), Mathf.Lerp(0.04f, 0.12f, burst));
            }
            else
            {
                float u = Mathf.SmoothStep(0f, 1f, (clampedT - slashEnd) / Mathf.Max(0.001f, 1f - slashEnd));
                swordPivotRot = Quaternion.Slerp(slashRot, _swordPivotRestRot, u);
                bodyRot = Quaternion.Euler(Mathf.Lerp(bodyPitchSlash, 0f, u), Mathf.Lerp(bodyYawEnd, 0f, u), 0f);
                rightArmPos = _rightArmRestPos + new Vector3(0f, Mathf.Lerp(-0.02f, 0f, u), Mathf.Lerp(0.12f, 0f, u));
            }

            rightArmRot = Quaternion.Euler(-4f, -4f, 2f);
            leftArmRot = Quaternion.Euler(-16f, 10f, -8f);
        }

        private bool GetIsBlocking()
        {
            if (blockParry != null && blockParry.IsBlocking)
            {
                return true;
            }

            if (pvpCombat != null && pvpCombat.IsSpawned)
            {
                return pvpCombat.SyncedIsBlocking.Value;
            }

            return false;
        }

        private float MeasureHorizontalSpeed(float dt)
        {
            Vector3 current = transform.position;
            if (!_hasLastPos || dt <= 0.0001f)
            {
                _lastWorldPos = current;
                _hasLastPos = true;
                return 0f;
            }

            Vector3 delta = current - _lastWorldPos;
            _lastWorldPos = current;
            delta.y = 0f;
            float speed = delta.magnitude / dt;
            // Filter out teleports
            return speed > 30f ? 0f : speed;
        }

        private void ResolveReferences()
        {
            if (rigBuilder == null) rigBuilder = GetComponent<KnightCapsuleRigBuilder>();
            if (meleeAttack == null) meleeAttack = GetComponent<MeleeAttack>();
            if (blockParry == null) blockParry = GetComponent<PlayerBlockParry>();
            if (pvpCombat == null) pvpCombat = GetComponent<NetworkPvPCombat>();
        }

        [ContextMenu("Debug: Test Dash Thrust Pose (1.2s)")]
        private void DebugTestDashThrust()
        {
            if (Application.isPlaying) SetSkillPose(KnightAnimPose.DashThrust, 1.2f);
        }

        [ContextMenu("Debug: Test Whirlwind Windup + Spin")]
        private void DebugTestWhirlwind()
        {
            if (Application.isPlaying)
            {
                StartCoroutine(DebugWhirlwindRoutine());
            }
        }

        private System.Collections.IEnumerator DebugWhirlwindRoutine()
        {
            SetSkillPose(KnightAnimPose.WhirlwindWindup, 0.55f);
            yield return new WaitForSeconds(0.55f);
            SetSkillPose(KnightAnimPose.WhirlwindSpin, 2.6f);
        }

        [ContextMenu("Debug: Test Leap Windup + Slam")]
        private void DebugTestLeapSlam()
        {
            if (Application.isPlaying)
            {
                StartCoroutine(DebugLeapSlamRoutine());
            }
        }

        private System.Collections.IEnumerator DebugLeapSlamRoutine()
        {
            SetSkillPose(KnightAnimPose.LeapWindup, 0.5f);
            yield return new WaitForSeconds(0.5f);
            SetSkillPose(KnightAnimPose.LeapSlam, 0.45f);
        }
    }
}
