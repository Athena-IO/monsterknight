using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Handles first-person ground movement and gravity using CharacterController and PlayerStats.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonMotor : MonoBehaviour
    {
        [Header("Input & Data")]
        [Tooltip("Reference to Player/Move action in PlayerInputActions.")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private PlayerStats stats;
        [Tooltip("Optional runtime stats copy. Falls back to base Stats if unset.")]
        [SerializeField] private RuntimePlayerStats runtimeStats;

        [Header("References")]
        [SerializeField] private CursorController cursorController;

        private const float GroundedStickVelocity = -2f;

        private CharacterController _controller;
        private float _verticalVelocity;
        private float _speedMultiplier = 1f;
        private readonly Dictionary<object, float> _speedMultiplierSources = new Dictionary<object, float>();
        private bool _gravityEnabled = true;

        /// <summary>
        /// Backward-compatible single multiplier setter (writes to the default slot).
        /// Prefer SetSpeedMultiplier(this, mult) / ClearSpeedMultiplier(this) for overlapping effects.
        /// </summary>
        public void SetSpeedMultiplier(float multiplier)
        {
            SetSpeedMultiplier(this, multiplier);
        }

        /// <summary>
        /// Applies a keyed movement speed multiplier so overlapping effects (e.g., Slow enchant + Whirlwind)
        /// never clobber or prematurely clear each other. Does NOT affect PlayerDash.
        /// </summary>
        public void SetSpeedMultiplier(object source, float multiplier)
        {
            if (source == null)
            {
                source = this;
            }

            float clamped = Mathf.Clamp(multiplier, 0.1f, 2.0f);
            if (Mathf.Approximately(clamped, 1f))
            {
                _speedMultiplierSources.Remove(source);
            }
            else
            {
                _speedMultiplierSources[source] = clamped;
            }

            RecomputeSpeedMultiplier();
        }

        public void ClearSpeedMultiplier(object source)
        {
            if (source == null)
            {
                source = this;
            }

            if (_speedMultiplierSources.Remove(source))
            {
                RecomputeSpeedMultiplier();
            }
        }

        private void RecomputeSpeedMultiplier()
        {
            float result = 1f;
            foreach (KeyValuePair<object, float> pair in _speedMultiplierSources)
            {
                result = Mathf.Min(result, pair.Value);
            }
            _speedMultiplier = Mathf.Clamp(result, 0.1f, 2.0f);
        }

        public void SetGravityEnabled(bool isEnabled)
        {
            _gravityEnabled = isEnabled;
            if (!isEnabled)
            {
                _verticalVelocity = 0f;
            }
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (runtimeStats == null)
            {
                runtimeStats = GetComponent<RuntimePlayerStats>();
            }
        }

        private void OnEnable()
        {
            if (moveAction != null && moveAction.action != null)
            {
                moveAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            // Intentionally do NOT disable moveAction: InputActionReference is shared across all
            // spawned knights, so disabling a remote knight would freeze the local player's movement.
            _gravityEnabled = true;
            _verticalVelocity = 0f;
        }

        private void Update()
        {
            if ((runtimeStats == null && stats == null) || _controller == null || !_controller.enabled)
            {
                return;
            }

            float currentMoveSpeed = (runtimeStats != null ? runtimeStats.MoveSpeed : stats.moveSpeed) * _speedMultiplier;

            Vector3 horizontalVelocity = Vector3.zero;
            bool canMove = moveAction != null &&
                           moveAction.action != null &&
                           (cursorController == null || cursorController.IsGameplayInputActive);

            if (canMove)
            {
                Vector2 input = moveAction.action.ReadValue<Vector2>();
                Vector3 moveDirection = transform.right * input.x + transform.forward * input.y;

                // Clamp magnitude so diagonal movement (W+D) is not faster than straight movement.
                if (moveDirection.sqrMagnitude > 1f)
                {
                    moveDirection.Normalize();
                }

                horizontalVelocity = moveDirection * currentMoveSpeed;
            }

            if (!_gravityEnabled)
            {
                _verticalVelocity = 0f;
            }
            else if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = GroundedStickVelocity;
            }
            else
            {
                _verticalVelocity += Physics.gravity.y * Time.deltaTime;
            }

            Vector3 velocity = horizontalVelocity + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        /// <summary>
        /// Safely teleports the CharacterController without physics overwriting the new position.
        /// </summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (_controller == null)
            {
                _controller = GetComponent<CharacterController>();
            }

            if (_controller == null)
            {
                transform.SetPositionAndRotation(position, rotation);
                _verticalVelocity = 0f;
                return;
            }

            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            try
            {
                transform.SetPositionAndRotation(position, rotation);
                _verticalVelocity = 0f;
            }
            finally
            {
                _controller.enabled = wasEnabled;
            }
        }
    }
}
