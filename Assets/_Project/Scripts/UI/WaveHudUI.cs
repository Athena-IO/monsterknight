using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Minimal wave-phase HUD displaying HP bar, current wave, Classic Monster cans,
    /// and opponent wave progress. Decoupled from NGO so it works standalone or networked.
    /// </summary>
    public class WaveHudUI : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject hudRoot;

        [Header("Health Bar")]
        [SerializeField] private Image hpFillImage;
        [SerializeField] private Text hpText;

        [Header("Wave & Currency")]
        [SerializeField] private Text waveText;
        [SerializeField] private Text cansText;
        [SerializeField] private Image canIconImage;

        [Header("Opponent Status")]
        [SerializeField] private Text opponentWaveText;

        [Header("Second Wind Respawn Banner")]
        [SerializeField] private GameObject respawnBannerRoot;
        [SerializeField] private Text respawnCountdownText;
        [SerializeField] private Text respawnPenaltyText;

        private void Awake()
        {
            HideRespawnCountdown();
        }

        public void Show()
        {
            GameObject target = hudRoot != null ? hudRoot : gameObject;
            target.SetActive(true);
        }

        public void Hide()
        {
            GameObject target = hudRoot != null ? hudRoot : gameObject;
            target.SetActive(false);
        }

        /// <summary>
        /// Updates the HP bar fill and numeric label (e.g., "HP 75 / 100").
        /// </summary>
        public void SetHp(float current, float max)
        {
            float safeMax = Mathf.Max(1f, max);
            float safeCurrent = Mathf.Clamp(current, 0f, safeMax);
            float ratio = safeCurrent / safeMax;

            if (hpFillImage != null)
            {
                if (hpFillImage.type == Image.Type.Filled && hpFillImage.sprite != null)
                {
                    hpFillImage.fillAmount = ratio;
                }
                else
                {
                    RectTransform fillRect = hpFillImage.rectTransform;
                    fillRect.anchorMin = Vector2.zero;
                    fillRect.anchorMax = new Vector2(ratio, 1f);
                    fillRect.offsetMin = Vector2.zero;
                    fillRect.offsetMax = Vector2.zero;
                }
            }

            if (hpText != null)
            {
                hpText.text = $"HP {Mathf.CeilToInt(safeCurrent)} / {Mathf.CeilToInt(safeMax)}";
            }
        }

        /// <summary>
        /// Updates the player's current wave counter (e.g., "Wave 2/3").
        /// </summary>
        public void SetWave(int current, int total)
        {
            int safeTotal = Mathf.Max(1, total);
            int safeCurrent = Mathf.Clamp(current, 0, safeTotal);

            if (waveText != null)
            {
                waveText.text = $"Wave {safeCurrent}/{safeTotal}";
            }
        }

        /// <summary>
        /// Updates the Classic Green Monster can counter (e.g., "Cans: 9").
        /// </summary>
        public void SetCans(int count)
        {
            int safeCount = Mathf.Max(0, count);

            if (cansText != null)
            {
                cansText.text = $"Cans: {safeCount}";
            }
        }

        /// <summary>
        /// Updates the opponent's wave progress label (e.g., "Opponent: Wave 1/3").
        /// </summary>
        public void SetOpponentWave(int current, int total)
        {
            int safeTotal = Mathf.Max(1, total);
            int safeCurrent = Mathf.Clamp(current, 0, safeTotal);

            if (opponentWaveText != null)
            {
                opponentWaveText.text = $"Opponent: Wave {safeCurrent}/{safeTotal}";
            }
        }

        /// <summary>
        /// Displays the Second Wind countdown banner with a ceiling integer second value (e.g., "Respawning in 3...").
        /// </summary>
        public void ShowRespawnCountdown(float remainingSeconds)
        {
            if (respawnBannerRoot != null && !respawnBannerRoot.activeSelf)
            {
                respawnBannerRoot.SetActive(true);
            }

            int wholeSeconds = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));
            if (respawnCountdownText != null)
            {
                respawnCountdownText.text = $"Respawning in {wholeSeconds}...";
            }

            if (respawnPenaltyText != null)
            {
                respawnPenaltyText.text = "-25% Cans";
            }
        }

        /// <summary>
        /// Hides the Second Wind respawn countdown banner.
        /// </summary>
        public void HideRespawnCountdown()
        {
            if (respawnBannerRoot != null)
            {
                respawnBannerRoot.SetActive(false);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Apply AC Sample (75 HP, Wave 2/3, 9 Cans, Opp 1/3)")]
        private void DebugApplyAcSample()
        {
            SetHp(75f, 100f);
            SetWave(2, 3);
            SetCans(9);
            SetOpponentWave(1, 3);
        }

        [ContextMenu("Test/Reset Defaults (100 HP, Wave 1/3, 0 Cans, Opp 1/3)")]
        private void DebugResetDefaults()
        {
            SetHp(100f, 100f);
            SetWave(1, 3);
            SetCans(0);
            SetOpponentWave(1, 3);
        }

        [ContextMenu("Test/Show Respawn Countdown (2.4s)")]
        private void DebugShowRespawnCountdown()
        {
            ShowRespawnCountdown(2.4f);
        }

        [ContextMenu("Test/Hide Respawn Countdown")]
        private void DebugHideRespawnCountdown()
        {
            HideRespawnCountdown();
        }
#endif
    }
}
