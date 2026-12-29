using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Single source of truth for cursor locking and gameplay input gating.
    /// UI panels (Draft, Shop, Pause) should call SetGameplayInputActive(false) while open.
    /// </summary>
    public class CursorController : MonoBehaviour
    {
        [Header("Input")]
        [Tooltip("Reference to Player/Pause action in PlayerInputActions.")]
        [SerializeField] private InputActionReference pauseAction;

        [Header("Startup")]
        [SerializeField] private bool lockOnStart = true;

        /// <summary>When true, PauseMenuUI owns the Escape key so the two never fight each other.</summary>
        public bool IgnoreInternalPauseKey { get; set; }

        /// <summary>
        /// True when the cursor is locked and FPS gameplay controls should process input.
        /// </summary>
        public bool IsGameplayInputActive { get; private set; }

        /// <summary>
        /// Raised whenever gameplay input active state changes (true = locked/playing, false = cursor free/UI).
        /// </summary>
        public event Action<bool> OnGameplayInputChanged;

        private void Start()
        {
            SetGameplayInputActive(lockOnStart);
        }

        private void OnEnable()
        {
            if (pauseAction != null && pauseAction.action != null)
            {
                pauseAction.action.performed += HandlePausePerformed;
                pauseAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (pauseAction != null && pauseAction.action != null)
            {
                pauseAction.action.performed -= HandlePausePerformed;
                // Do NOT call pauseAction.action.Disable() here: InputActionReference is shared across
                // all spawned knights, so disabling a remote player's component would kill local input.
            }
        }

        private void OnDestroy()
        {
            // Never leave the OS cursor trapped if this object is destroyed mid-match.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>
        /// Locks/hides the cursor when active is true; unlocks/shows it when false.
        /// </summary>
        public void SetGameplayInputActive(bool active)
        {
            IsGameplayInputActive = active;
            Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !active;
            OnGameplayInputChanged?.Invoke(active);
        }

        private void HandlePausePerformed(InputAction.CallbackContext context)
        {
            if (IgnoreInternalPauseKey)
            {
                return;
            }

            SetGameplayInputActive(!IsGameplayInputActive);
        }
    }
}
