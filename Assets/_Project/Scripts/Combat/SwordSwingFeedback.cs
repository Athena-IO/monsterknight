using System;
using System.Collections;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Procedural 3-phase sword swing feedback supporting 3 distinct combo arcs:
    /// Step 0 (Diagonal Right->Left), Step 1 (Back-Slash Left->Right), Step 2 (Heavy Overhead Slam).
    /// Driven by MeleeAttack.OnAttackStarted and MeleeComboState step index.
    /// </summary>
    public class SwordSwingFeedback : MonoBehaviour
    {
        [Serializable]
        public struct SwingArcProfile
        {
            public string label;
            public Vector3 anticipationOffset;
            public Vector3 slashOffset;
            [Min(0.01f)] public float anticipationDuration;
            [Min(0.01f)] public float slashDuration;
            [Min(0.01f)] public float recoveryDuration;
        }

        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private MeleeComboState comboState;
        [SerializeField] private PlayerBlockParry blockParry;
        [SerializeField] private Transform swordPivot;

        [Header("Guard Pose (Right Click Block)")]
        [SerializeField] private Vector3 guardPositionOffset = new Vector3(-0.22f, 0.08f, -0.05f);
        [SerializeField] private Vector3 guardRotationOffset = new Vector3(-25f, -58f, 68f);
        [Min(1f)]
        [SerializeField] private float guardBlendSpeed = 14f;

        [Header("Combo Swing Arcs (Degrees & Seconds)")]
        [SerializeField] private SwingArcProfile[] comboArcs =
        {
            new SwingArcProfile
            {
                label = "Slash 1 (Right -> Left)",
                anticipationOffset = new Vector3(-20f, 22f, -14f),
                slashOffset = new Vector3(58f, -48f, 28f),
                anticipationDuration = 0.06f,
                slashDuration = 0.08f,
                recoveryDuration = 0.22f
            },
            new SwingArcProfile
            {
                label = "Slash 2 (Left -> Right Back-Slash)",
                anticipationOffset = new Vector3(-10f, -52f, 26f),
                slashOffset = new Vector3(45f, 28f, -22f),
                anticipationDuration = 0.06f,
                slashDuration = 0.08f,
                recoveryDuration = 0.22f
            },
            new SwingArcProfile
            {
                label = "Heavy Finisher (Top -> Bottom)",
                anticipationOffset = new Vector3(-62f, -10f, 0f),
                slashOffset = new Vector3(82f, -16f, 4f),
                anticipationDuration = 0.11f,
                slashDuration = 0.065f,
                recoveryDuration = 0.30f
            }
        };

        private Vector3 _restLocalPosition;
        private Quaternion _restLocalRotation;
        private Coroutine _swingRoutine;
        private bool _isBlocking;
        private float _weaponFreezeTimer;
        private PlayerSwordSkills _swordSkills;
        private MonsterKnight.Player.KnightProceduralAnimator _proceduralAnimator;

        /// <summary>
        /// Pauses only the local sword swing animation briefly (local-only hitstop).
        /// Never modifies Time.timeScale so online multiplayer remains unaffected.
        /// </summary>
        public void TriggerWeaponFreeze(float duration)
        {
            if (duration <= 0f)
            {
                return;
            }

            _weaponFreezeTimer = Mathf.Max(_weaponFreezeTimer, duration);
        }

        private void Awake()
        {
            if (meleeAttack == null)
            {
                meleeAttack = GetComponent<MeleeAttack>();
            }

            if (comboState == null)
            {
                comboState = GetComponent<MeleeComboState>();
            }

            if (blockParry == null)
            {
                blockParry = GetComponent<PlayerBlockParry>();
            }

            if (swordPivot != null)
            {
                _restLocalPosition = swordPivot.localPosition;
                _restLocalRotation = swordPivot.localRotation;
            }
        }

        private void OnEnable()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnAttackStarted += HandleAttackStarted;
            }

            if (blockParry != null)
            {
                blockParry.OnBlockStateChanged += HandleBlockStateChanged;
                _isBlocking = blockParry.IsBlocking;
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
                blockParry.OnBlockStateChanged -= HandleBlockStateChanged;
            }

            if (_swingRoutine != null)
            {
                StopCoroutine(_swingRoutine);
                _swingRoutine = null;
            }

            _isBlocking = false;
            _weaponFreezeTimer = 0f;

            if (_proceduralAnimator == null)
            {
                _proceduralAnimator = GetComponent<MonsterKnight.Player.KnightProceduralAnimator>();
            }

            if (_proceduralAnimator == null && swordPivot != null)
            {
                swordPivot.localPosition = _restLocalPosition;
                swordPivot.localRotation = _restLocalRotation;
            }
        }

        private void Update()
        {
            if (_proceduralAnimator == null)
            {
                _proceduralAnimator = GetComponent<MonsterKnight.Player.KnightProceduralAnimator>();
            }

            // When KnightProceduralAnimator owns the 2-arm rig, yield SwordPivot transforms to prevent double-rotation into the camera!
            if (_proceduralAnimator != null)
            {
                return;
            }

            if (_swordSkills == null)
            {
                _swordSkills = GetComponent<PlayerSwordSkills>();
            }

            if (swordPivot == null || _swingRoutine != null || (_swordSkills != null && _swordSkills.IsSkillActive))
            {
                return;
            }

            Vector3 targetPos = _isBlocking ? _restLocalPosition + guardPositionOffset : _restLocalPosition;
            Quaternion targetRot = _isBlocking ? _restLocalRotation * Quaternion.Euler(guardRotationOffset) : _restLocalRotation;
            float t = 1f - Mathf.Exp(-guardBlendSpeed * Time.deltaTime);

            swordPivot.localPosition = Vector3.Lerp(swordPivot.localPosition, targetPos, t);
            swordPivot.localRotation = Quaternion.Slerp(swordPivot.localRotation, targetRot, t);
        }

        private void HandleBlockStateChanged(bool isBlocking)
        {
            _isBlocking = isBlocking;

            if (isBlocking && _swingRoutine != null)
            {
                StopCoroutine(_swingRoutine);
                _swingRoutine = null;
            }
        }

        private void HandleAttackStarted()
        {
            if (_proceduralAnimator == null)
            {
                _proceduralAnimator = GetComponent<MonsterKnight.Player.KnightProceduralAnimator>();
            }

            // Avoid double-swinging SwordPivot on top of RightArmPivot!
            if (_proceduralAnimator != null)
            {
                return;
            }
            if (swordPivot == null)
            {
                return;
            }

            if (_swingRoutine != null)
            {
                StopCoroutine(_swingRoutine);
            }

            swordPivot.localPosition = _restLocalPosition;

            int stepIndex = comboState != null
                ? comboState.LastStep
                : (meleeAttack != null ? meleeAttack.LastSwingStep : 0);

            SwingArcProfile arc = GetArcForStep(stepIndex);
            _swingRoutine = StartCoroutine(SwingRoutine(arc));
        }

        private SwingArcProfile GetArcForStep(int stepIndex)
        {
            if (comboArcs == null || comboArcs.Length == 0)
            {
                return new SwingArcProfile
                {
                    label = "Default Slash",
                    anticipationOffset = new Vector3(-20f, 22f, -14f),
                    slashOffset = new Vector3(58f, -48f, 28f),
                    anticipationDuration = 0.06f,
                    slashDuration = 0.08f,
                    recoveryDuration = 0.22f
                };
            }

            int safeIndex = Mathf.Abs(stepIndex) % comboArcs.Length;
            return comboArcs[safeIndex];
        }

        private IEnumerator SwingRoutine(SwingArcProfile arc)
        {
            Quaternion startRot = swordPivot.localRotation;
            Quaternion anticipationRot = _restLocalRotation * Quaternion.Euler(arc.anticipationOffset);
            Quaternion slashRot = _restLocalRotation * Quaternion.Euler(arc.slashOffset);

            yield return RotateOverTime(startRot, anticipationRot, arc.anticipationDuration, easeOutBurst: false);
            yield return RotateOverTime(anticipationRot, slashRot, arc.slashDuration, easeOutBurst: true);
            yield return RotateOverTime(slashRot, _restLocalRotation, arc.recoveryDuration, easeOutBurst: false);

            swordPivot.localRotation = _restLocalRotation;
            _swingRoutine = null;
        }

        private IEnumerator RotateOverTime(Quaternion from, Quaternion to, float duration, bool easeOutBurst)
        {
            float safeDuration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;

            while (elapsed < safeDuration)
            {
                if (_weaponFreezeTimer > 0f)
                {
                    _weaponFreezeTimer = Mathf.Max(0f, _weaponFreezeTimer - Time.unscaledDeltaTime);
                    yield return null;
                    continue;
                }

                elapsed += Time.deltaTime;
                float rawT = Mathf.Clamp01(elapsed / safeDuration);
                float easedT;

                if (easeOutBurst)
                {
                    // Snappy ease-out cubic burst for the strike phase.
                    float inv = 1f - rawT;
                    easedT = 1f - (inv * inv * inv);
                }
                else
                {
                    easedT = Mathf.SmoothStep(0f, 1f, rawT);
                }

                swordPivot.localRotation = Quaternion.Slerp(from, to, easedT);
                yield return null;
            }
        }
    }
}
