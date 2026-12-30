using System;
using MonsterKnight.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Handles directional first-person dash using CharacterController and RuntimePlayerStats.
    /// Includes a small input buffer and cooldown events for HUD/VFX hooks.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerDash : MonoBehaviour
    {
        [Header("Input & Data")]
        [Tooltip("Reference to Player/Dash action (Left Shift) in PlayerInputActions.")]
        [SerializeField] private InputActionReference dashAction;
        [Tooltip("Reference to Player/Move action (WASD) to determine dash direction.")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private PlayerStats stats;
        [Tooltip("Optional runtime stats copy. Falls back to base Stats if unset.")]
        [SerializeField] private RuntimePlayerStats runtimeStats;

        [Header("References")]
        [SerializeField] private CursorController cursorController;

        [Header("Game Feel")]
        [Tooltip("Seconds before cooldown ends where a dash press is buffered and fired automatically.")]
        [Min(0f)]
        [SerializeField] private float inputBufferDuration = 0.1f;

        private CharacterController _controller;
        private PlayerSwordSkills _swordSkills;
        private HealthComponent _healthComponent;
        private Vector3 _dashDirection;
        private float _dashTimer;
        private float _cooldownTimer;
        private float _bufferTimer;

        public bool IsDashing => _dashTimer > 0f;
        public float DashCooldownRemaining => Mathf.Max(0f, _cooldownTimer);

        public event Action OnDashStarted;
        public event Action<float, float> OnDashCooldownChanged;

        private bool HasStats => runtimeStats != null || stats != null;
        private float DashSpeed => runtimeStats != null ? runtimeStats.DashSpeed : stats.dashSpeed;
        private float DashDuration => runtimeStats != null ? runtimeStats.DashDuration : stats.dashDuration;
        private float DashCooldown => runtimeStats != null ? runtimeStats.DashCooldown : stats.dashCooldown;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _swordSkills = GetComponent<PlayerSwordSkills>();
            _healthComponent = GetComponent<HealthComponent>();
            if (runtimeStats == null)
            {
                runtimeStats = GetComponent<RuntimePlayerStats>();
            }
        }

        private void OnEnable()
        {
            if (dashAction != null && dashAction.action != null)
            {
                dashAction.action.performed += HandleDashPerformed;
                dashAction.action.Enable();
            }

            if (moveAction != null && moveAction.action != null)
            {
                moveAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (dashAction != null && dashAction.action != null)
            {
                dashAction.action.performed -= HandleDashPerformed;
                // Do NOT disable shared InputActionReferences (dashAction / moveAction):
                // remote spawned knights share the same asset and would kill local player input.
            }

            _dashTimer = 0f;
            _bufferTimer = 0f;
        }

        private void Update()
        {
            if (!HasStats)
            {
                return;
            }

            if (_cooldownTimer > 0f)
            {
                _cooldownTimer = Mathf.Max(0f, _cooldownTimer - Time.deltaTime);
                OnDashCooldownChanged?.Invoke(_cooldownTimer, DashCooldown);
            }

            if (_bufferTimer > 0f)
            {
                _bufferTimer -= Time.deltaTime;
                if (_cooldownTimer <= 0f && !IsDashing && CanDash())
                {
                    _bufferTimer = 0f;
                    StartDash();
                }
            }

            if (_dashTimer > 0f)
            {
                _dashTimer = Mathf.Max(0f, _dashTimer - Time.deltaTime);
                _controller.Move(_dashDirection * (DashSpeed * Time.deltaTime));
            }
        }

        private void HandleDashPerformed(InputAction.CallbackContext context)
        {
            if (!CanDash())
            {
                return;
            }

            if (_cooldownTimer <= 0f && !IsDashing)
            {
                StartDash();
            }
            else
            {
                _bufferTimer = inputBufferDuration;
            }
        }

        private bool CanDash()
        {
            bool isCastingSkill = _swordSkills != null && _swordSkills.IsSkillActive;
            bool isDead = _healthComponent != null && !_healthComponent.IsAlive;
            return HasStats && !isCastingSkill && !isDead && (cursorController == null || cursorController.IsGameplayInputActive);
        }

        private void StartDash()
        {
            Vector2 moveInput = (moveAction != null && moveAction.action != null)
                ? moveAction.action.ReadValue<Vector2>()
                : Vector2.zero;

            Vector3 dir = transform.right * moveInput.x + transform.forward * moveInput.y;
            if (dir.sqrMagnitude < 0.01f)
            {
                dir = transform.forward;
            }

            dir.y = 0f;
            _dashDirection = dir.normalized;
            _dashTimer = DashDuration;
            _cooldownTimer = DashCooldown;

            OnDashStarted?.Invoke();
            OnDashCooldownChanged?.Invoke(_cooldownTimer, DashCooldown);
        }
    }
}
