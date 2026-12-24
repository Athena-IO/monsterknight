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

        [Header("References")]
        [SerializeField] private CursorController cursorController;

        private const float GroundedStickVelocity = -2f;

        private CharacterController _controller;
        private float _verticalVelocity;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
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
            if (moveAction != null && moveAction.action != null)
            {
                moveAction.action.Disable();
            }
        }

        private void Update()
        {
            if (stats == null)
            {
                return;
            }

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

                horizontalVelocity = moveDirection * stats.moveSpeed;
            }

            if (_controller.isGrounded && _verticalVelocity < 0f)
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
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _verticalVelocity = 0f;
            _controller.enabled = wasEnabled;
        }
    }
}
