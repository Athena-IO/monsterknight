using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Handles first-person mouse look using PlayerStats and CursorController.
    /// Yaw rotates the player root; pitch rotates only the camera pivot.
    /// </summary>
    public class FirstPersonLook : MonoBehaviour
    {
        [Header("Input & Data")]
        [Tooltip("Reference to Player/Look action in PlayerInputActions.")]
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private PlayerStats stats;

        [Header("References")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private CursorController cursorController;

        private float _pitch;

        private void OnEnable()
        {
            if (lookAction != null && lookAction.action != null)
            {
                lookAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            // Intentionally do NOT disable lookAction: InputActionReference is shared across all
            // spawned knights, so disabling a remote knight would freeze the local player's camera.
        }

        private void Update()
        {
            if (lookAction == null || lookAction.action == null || stats == null || cameraPivot == null)
            {
                return;
            }

            if (cursorController != null && !cursorController.IsGameplayInputActive)
            {
                return;
            }

            // Mouse delta is already frame displacement in pixels — do NOT multiply by Time.deltaTime.
            Vector2 delta = lookAction.action.ReadValue<Vector2>() * stats.mouseSensitivity;

            transform.Rotate(Vector3.up * delta.x);

            _pitch = Mathf.Clamp(_pitch - delta.y, -stats.maxLookPitch, stats.maxLookPitch);
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        /// <summary>
        /// Resets vertical pitch cleanly (useful when teleporting to Center_PvP_Arena or rematching).
        /// </summary>
        public void ResetPitch()
        {
            _pitch = 0f;
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.identity;
            }
        }
    }
}
