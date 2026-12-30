using MonsterKnight.Economy;
using MonsterKnight.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Compact top-center banner displayed after the player finishes the Shop and clicks Ready,
    /// showing both live opponent status and the player's own Waves & remaining Classic Cans.
    /// </summary>
    public class WaitingForOpponentUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text opponentStatusText;
        [SerializeField] private Text warmupHintText;

        [Header("Optional Local Progress Sources")]
        [SerializeField] private CurrencyWallet currencyWallet;
        [SerializeField] private WaveSpawner waveSpawner;

        [Header("Sandbox Testing")]
        [SerializeField] private bool showOnStart = false;

        public bool IsVisible => panelRoot != null ? panelRoot.activeSelf : gameObject.activeSelf;

        private bool _hasBeenToggledExternally;
        private int _lastCans = -1;
        private int _lastWave = -1;
        private int _lastTotalWaves = -1;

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

        private void Update()
        {
            if (!IsVisible)
            {
                return;
            }

            RefreshLocalSummaryIfChanged();
        }

        /// <summary>
        /// Optionally binds runtime wallet and spawner sources for the Waiting summary line.
        /// </summary>
        public void BindPlayerSources(CurrencyWallet wallet, WaveSpawner spawner)
        {
            currencyWallet = wallet;
            waveSpawner = spawner;
            if (IsVisible)
            {
                ForceRefreshLocalSummary();
            }
        }

        /// <summary>
        /// Displays the compact waiting banner and updates both opponent status and player summary.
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

            ForceRefreshLocalSummary();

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
        /// Updates the compact summary line showing the player's cleared waves, remaining Classic Cans, and warm-up prompt.
        /// </summary>
        public void SetPlayerSummary(int remainingCans, int currentWave, int totalWaves)
        {
            _lastCans = Mathf.Max(0, remainingCans);
            _lastTotalWaves = Mathf.Max(1, totalWaves);
            _lastWave = Mathf.Clamp(currentWave, 0, _lastTotalWaves);

            if (warmupHintText != null)
            {
                warmupHintText.text = $"Waves: {_lastWave}/{_lastTotalWaves}  •  Monster Blood: {_lastCans}  |  Hit Dummy to warm up!";
            }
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

        private void ForceRefreshLocalSummary()
        {
            _lastCans = -1;
            _lastWave = -1;
            _lastTotalWaves = -1;
            RefreshLocalSummaryIfChanged();
        }

        private void RefreshLocalSummaryIfChanged()
        {
            if (currencyWallet == null)
            {
                currencyWallet = FindAnyObjectByType<CurrencyWallet>(FindObjectsInactive.Include);
            }

            if (waveSpawner == null)
            {
                waveSpawner = FindAnyObjectByType<WaveSpawner>(FindObjectsInactive.Include);
            }

            if (currencyWallet == null && waveSpawner == null)
            {
                if (warmupHintText != null && _lastCans < 0)
                {
                    warmupHintText.text = "Warm up on the Training Dummy while waiting!";
                }

                return;
            }

            int cans = currencyWallet != null ? currencyWallet.ClassicCans : 0;
            int total = waveSpawner != null ? Mathf.Max(1, waveSpawner.TotalWaves) : 3;
            int wave = waveSpawner != null ? Mathf.Clamp(waveSpawner.CurrentWaveNumber, 0, total) : 0;

            if (cans != _lastCans || wave != _lastWave || total != _lastTotalWaves)
            {
                SetPlayerSummary(cans, wave, total);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Show (Wave 2 of 3)")]
        private void DebugShowWaveTwo()
        {
            Show();
            SetOpponentWave(2, 3);
        }

        [ContextMenu("Test/Set Summary (Wave 3/3, 8 Cans)")]
        private void DebugSetSummarySample()
        {
            Show();
            SetPlayerSummary(8, 3, 3);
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
