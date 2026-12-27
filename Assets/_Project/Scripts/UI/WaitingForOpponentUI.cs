using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Compact top-center banner displayed after the player finishes the Shop and clicks Ready,
    /// keeping the center FPS view clear for warming up on the Training Dummy.
    /// </summary>
    public class WaitingForOpponentUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text opponentStatusText;
        [SerializeField] private Text warmupHintText;

        [Header("Sandbox Testing")]
        [SerializeField] private bool showOnStart = false;

        public bool IsVisible => panelRoot != null ? panelRoot.activeSelf : gameObject.activeSelf;

        private bool _hasBeenToggledExternally;

        private void Start()
        {
            if (_hasBeenToggledExternally)
            {
                return;
            }

            if (showOnStart)
            {
                Show("Opponent: Wave 2/3");
            }
            else
            {
                Hide();
            }
        }

        /// <summary>
        /// Displays the compact waiting banner and optionally updates opponent status immediately.
        /// </summary>
        public void Show(string initialStatus = null)
        {
            _hasBeenToggledExternally = true;

            GameObject target = panelRoot != null ? panelRoot : gameObject;
            target.SetActive(true);

            if (titleText != null)
            {
                titleText.text = "Waiting for Opponent...";
            }

            if (warmupHintText != null)
            {
                warmupHintText.text = "Warm up on the Training Dummy while waiting!";
            }

            if (!string.IsNullOrEmpty(initialStatus))
            {
                SetOpponentStatus(initialStatus);
            }
        }

        /// <summary>
        /// Hides the waiting banner.
        /// </summary>
        public void Hide()
        {
            _hasBeenToggledExternally = true;

            GameObject target = panelRoot != null ? panelRoot : gameObject;
            target.SetActive(false);
        }

        /// <summary>
        /// Updates the live opponent status label immediately.
        /// </summary>
        public void SetOpponentStatus(string statusText)
        {
            if (opponentStatusText != null)
            {
                opponentStatusText.text = string.IsNullOrEmpty(statusText) ? "Opponent: ..." : statusText;
            }
        }

        public void SetOpponentWave(int current, int total)
        {
            int safeTotal = Mathf.Max(1, total);
            int safeCurrent = Mathf.Clamp(current, 0, safeTotal);
            SetOpponentStatus($"Opponent: Wave {safeCurrent}/{safeTotal}");
        }

        public void SetOpponentInShop()
        {
            SetOpponentStatus("Opponent: In Shop");
        }

        public void SetOpponentReady()
        {
            SetOpponentStatus("Opponent: READY!");
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Show (Wave 2 of 3)")]
        private void DebugShowWaveTwo()
        {
            Show();
            SetOpponentWave(2, 3);
        }

        [ContextMenu("Test/Update -> In Shop")]
        private void DebugSetInShop()
        {
            SetOpponentInShop();
        }

        [ContextMenu("Test/Update -> READY!")]
        private void DebugSetReady()
        {
            SetOpponentReady();
        }

        [ContextMenu("Test/Hide")]
        private void DebugHide()
        {
            Hide();
        }
#endif
    }
}
