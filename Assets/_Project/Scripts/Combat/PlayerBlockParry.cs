using System;
using MonsterKnight.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Handles Right-Click Block (-75% incoming damage) and timed Perfect Parry (first 0.22s = 0% damage + stagger event).
    /// Exposes OnParryActiveChanged so ranged projectiles (e.g. FireballProjectile.Deflect) can hook in cleanly.
    /// </summary>
    public class PlayerBlockParry : MonoBehaviour
    {
        [Header("Input & References")]
        [Tooltip("Reference to Player/Block action (Right Click) in PlayerInputActions.")]
        [SerializeField] private InputActionReference blockAction;
        [SerializeField] private CursorController cursorController;

        [Header("Block & Parry Tuning")]
        [Tooltip("Multiplier applied to incoming damage while holding Block (0.25 = -75% damage).")]
        [Range(0f, 1f)]
        [SerializeField] private float blockDamageMultiplier = 0.25f;
        [Tooltip("Opening window (seconds) after pressing Block that counts as a Perfect Parry.")]
        [Min(0.05f)]
        [SerializeField] private float parryWindow = 0.22f;
        [Tooltip("Minimum cooldown (seconds) between parry windows to prevent spam-parry exploits.")]
        [Min(0f)]
        [SerializeField] private float parryCooldown = 0.35f;
        [Tooltip("Duration (seconds) an attacker is staggered when parried (used by AM-P3-T14).")]
        [Min(0.1f)]
        [SerializeField] private float staggerDuration = 0.6f;
        [Tooltip("Movement speed multiplier while holding Block (0.6 = 60% speed).")]
        [Range(0.1f, 1f)]
        [SerializeField] private float blockMoveSpeedMultiplier = 0.6f;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private bool isBlockingView;
        [SerializeField] private bool isParryActiveView;
        [SerializeField] private float lastEvaluatedDamageView;
        [SerializeField] private string lastResultView = "None";

        public bool IsBlocking { get; private set; }
        public bool IsParryWindowActive { get; private set; }
        public float BlockStartTime { get; private set; } = -999f;
        public float BlockDamageMultiplier => blockDamageMultiplier;
        public float ParryWindow => parryWindow;
        public float StaggerDuration => staggerDuration;
        public float CurrentMoveSpeedMultiplier => IsBlocking ? blockMoveSpeedMultiplier : 1f;

        public event Action<bool> OnBlockStateChanged;
        public event Action<bool> OnParryActiveChanged;
        public event Action OnParrySucceeded;

        private float _parryTimer;
        private float _nextParryAllowedTime;
        private PlayerSwordSkills _swordSkills;
        private MeleeAttack _meleeAttack;
        private HealthComponent _healthComponent;

        private void Awake()
        {
            if (cursorController == null)
            {
                cursorController = GetComponent<CursorController>();
            }

            _swordSkills = GetComponent<PlayerSwordSkills>();
            _meleeAttack = GetComponent<MeleeAttack>();
            _healthComponent = GetComponent<HealthComponent>();
        }

        private void OnEnable()
        {
            if (blockAction != null && blockAction.action != null)
            {
                blockAction.action.started += HandleBlockStarted;
                blockAction.action.canceled += HandleBlockCanceled;
                blockAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (blockAction != null && blockAction.action != null)
            {
                blockAction.action.started -= HandleBlockStarted;
                blockAction.action.canceled -= HandleBlockCanceled;
                // Do NOT disable shared blockAction: remote spawned knights share the same asset.
            }

            CancelBlock();
        }

        private void Update()
        {
            // Drop guard automatically if cursor unlocks, player dies, gets staggered, or casts an active skill.
            if (IsBlocking && !CanBlockNow())
            {
                CancelBlock();
                return;
            }

            if (IsParryWindowActive)
            {
                _parryTimer -= Time.deltaTime;
                if (_parryTimer <= 0f)
                {
                    SetParryWindowActive(false);
                }
            }

            SyncDebugViews();
        }

        /// <summary>
        /// Evaluates raw incoming damage against the current Block/Parry state.
        /// Works for both NPC attacks and PvP combat hooks.
        /// </summary>
        public float EvaluateIncomingDamage(float rawDamage, out bool wasParried, out bool wasBlocked)
        {
            wasParried = false;
            wasBlocked = false;

            if (rawDamage <= 0f)
            {
                RecordEvaluation(0f, "NoDamage");
                return 0f;
            }

            if (IsParryWindowActive)
            {
                wasParried = true;
                RecordEvaluation(0f, "Parried");
                OnParrySucceeded?.Invoke();
                return 0f;
            }

            if (IsBlocking)
            {
                wasBlocked = true;
                float reduced = rawDamage * blockDamageMultiplier;
                RecordEvaluation(reduced, "Blocked");
                return reduced;
            }

            RecordEvaluation(rawDamage, "Hit");
            return rawDamage;
        }

        /// <summary>
        /// Cancels active Block and Parry states cleanly (used on UI open, Stagger, or Rematch).
        /// </summary>
        public void CancelBlock()
        {
            SetParryWindowActive(false);

            if (IsBlocking)
            {
                IsBlocking = false;
                OnBlockStateChanged?.Invoke(false);
            }

            SyncDebugViews();
        }

        private void HandleBlockStarted(InputAction.CallbackContext context)
        {
            if (!CanBlockNow())
            {
                return;
            }

            StartBlockAndTryParry();
        }

        private bool CanBlockNow()
        {
            if (cursorController != null && !cursorController.IsGameplayInputActive)
            {
                return false;
            }

            if (_healthComponent != null && !_healthComponent.IsAlive)
            {
                return false;
            }

            if (_swordSkills != null && _swordSkills.IsSkillActive)
            {
                return false;
            }

            if (_meleeAttack != null && _meleeAttack.IsStaggered)
            {
                return false;
            }

            return true;
        }

        private void HandleBlockCanceled(InputAction.CallbackContext context)
        {
            CancelBlock();
        }

        private void StartBlockAndTryParry()
        {
            if (!IsBlocking)
            {
                IsBlocking = true;
                BlockStartTime = Time.time;
                OnBlockStateChanged?.Invoke(true);
            }

            if (Time.time >= _nextParryAllowedTime)
            {
                _nextParryAllowedTime = Time.time + parryCooldown;
                _parryTimer = parryWindow;
                SetParryWindowActive(true);
            }

            SyncDebugViews();
        }

        private void SetParryWindowActive(bool active)
        {
            if (IsParryWindowActive == active)
            {
                return;
            }

            IsParryWindowActive = active;
            if (!active)
            {
                _parryTimer = 0f;
            }

            OnParryActiveChanged?.Invoke(active);
            SyncDebugViews();
        }

        private void RecordEvaluation(float finalDamage, string resultLabel)
        {
            lastEvaluatedDamageView = finalDamage;
            lastResultView = resultLabel;
        }

        private void SyncDebugViews()
        {
            isBlockingView = IsBlocking;
            isParryActiveView = IsParryWindowActive;
        }

        [ContextMenu("Debug: Evaluate 20 Incoming Damage")]
        private void DebugEvaluateDamage()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            float finalDmg = EvaluateIncomingDamage(20f, out bool parried, out bool blocked);
            Debug.Log($"[PlayerBlockParry] 20 -> {finalDmg} (Parried={parried}, Blocked={blocked})");
        }

        [ContextMenu("Debug: Fresh Parry + Eval 20")]
        private void DebugFreshParryTest()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            _nextParryAllowedTime = 0f;
            StartBlockAndTryParry();
            float finalDmg = EvaluateIncomingDamage(20f, out bool parried, out bool blocked);
            Debug.Log($"[PlayerBlockParry] Fresh Parry Test: 20 -> {finalDmg} (Parried={parried}, Blocked={blocked})");
            CancelBlock();
        }
    }
}
