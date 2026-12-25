using System;
using UnityEngine;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Coordinates cursor locking and Second Wind wave state when UI panels
    /// (3-Card Draft, Pre-Duel Shop, Winner Screen) open or close.
    /// </summary>
    public class PlayerUiFocusBridge : MonoBehaviour
    {
        [SerializeField] private CursorController cursorController;
        [SerializeField] private SecondWindRespawn secondWindRespawn;

        public bool IsUiModeActive { get; private set; }

        public event Action<bool> OnUiModeChanged;

        private void Awake()
        {
            if (cursorController == null)
            {
                cursorController = GetComponent<CursorController>();
            }

            if (secondWindRespawn == null)
            {
                secondWindRespawn = GetComponent<SecondWindRespawn>();
            }
        }

        /// <summary>
        /// Unlocks the cursor and suspends gameplay input while Draft/Shop/Menu UI is open.
        /// </summary>
        public void EnterUiMode(bool disableSecondWind = true)
        {
            IsUiModeActive = true;

            if (cursorController != null)
            {
                cursorController.SetGameplayInputActive(false);
            }

            if (disableSecondWind && secondWindRespawn != null)
            {
                secondWindRespawn.SetWavePhaseActive(false);
            }

            OnUiModeChanged?.Invoke(true);
        }

        /// <summary>
        /// Re-locks the cursor and resumes FPS gameplay input.
        /// Pass wavePhaseActive = false when entering the 1v1 PvP duel.
        /// </summary>
        public void ExitUiMode(bool wavePhaseActive = true)
        {
            IsUiModeActive = false;

            if (secondWindRespawn != null)
            {
                secondWindRespawn.SetWavePhaseActive(wavePhaseActive);
            }

            if (cursorController != null)
            {
                cursorController.SetGameplayInputActive(true);
            }

            OnUiModeChanged?.Invoke(false);
        }

        [ContextMenu("Test Enter UI Mode")]
        private void TestEnterUiMode()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            EnterUiMode();
        }

        [ContextMenu("Test Exit UI Mode")]
        private void TestExitUiMode()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            ExitUiMode(true);
        }
    }
}
