using System;
using MonsterKnight.Match;
using MonsterKnight.Network;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Minimal wave-phase HUD displaying HP bar, current wave, Classic Monster cans,
    /// opponent wave/shop/ready status, and clean phase switching with DuelHudUI.
    /// </summary>
    public class WaveHudUI : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject hudRoot;

        [Header("Phase HUD Switching")]
        [SerializeField] private DuelHudUI pairedDuelHud;
        [SerializeField] private NetworkMatchManager matchManager;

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

        public bool IsVisible => (hudRoot != null ? hudRoot : gameObject).activeSelf;

        private bool _subscribedToMatch;

        private void Awake()
        {
            HideRespawnCountdown();
            SubscribeMatchManager();
        }

        private void OnEnable()
        {
            SubscribeMatchManager();
        }

        private void OnDestroy()
        {
            UnsubscribeMatchManager();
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

        public void SetVisible(bool visible)
        {
            if (visible)
            {
                Show();
            }
            else
            {
                Hide();
            }
        }

        /// <summary>
        /// Binds DuelHudUI (and optional NetworkMatchManager) so Waves/Shop vs DuelCountdown/PvP never overlap.
        /// </summary>
        public void BindPhaseSwitching(DuelHudUI duelHud, NetworkMatchManager manager = null)
        {
            pairedDuelHud = duelHud;
            if (manager != null && manager != matchManager)
            {
                UnsubscribeMatchManager();
                matchManager = manager;
                SubscribeMatchManager();
            }
        }

        /// <summary>
        /// Enforces mutually exclusive HUD visibility for each MatchPhase.
        /// </summary>
        public void ApplyMatchPhase(MatchPhase phase)
        {
            switch (phase)
            {
                case MatchPhase.Waves:
                case MatchPhase.Shop:
                case MatchPhase.WaitingForOpponent:
                    SetVisible(true);
                    if (pairedDuelHud != null)
                    {
                        pairedDuelHud.SetVisible(false);
                    }
                    break;

                case MatchPhase.DuelCountdown:
                case MatchPhase.PvP:
                    SetVisible(false);
                    if (pairedDuelHud != null)
                    {
                        pairedDuelHud.SetVisible(true);
                    }
                    break;

                case MatchPhase.Lobby:
                case MatchPhase.MatchOver:
                default:
                    SetVisible(false);
                    if (pairedDuelHud != null)
                    {
                        pairedDuelHud.SetVisible(false);
                    }
                    break;
            }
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
                cansText.resizeTextForBestFit = true;
                cansText.resizeTextMinSize = 12;
                cansText.resizeTextMaxSize = Mathf.Max(14, cansText.fontSize);
                cansText.text = $"Monster Blood: {safeCount}";
            }
        }

        /// <summary>
        /// Updates the opponent's wave progress label (e.g., "Opponent: Wave 1/3").
        /// </summary>
        public void SetOpponentWave(int current, int total)
        {
            int safeTotal = Mathf.Max(1, total);
            int safeCurrent = Mathf.Clamp(current, 0, safeTotal);

            SetOpponentStatusText($"Wave {safeCurrent}/{safeTotal}");
        }

        /// <summary>
        /// Updates the opponent status label for Shop, Ready, or Wave states (e.g., "In Shop", "Ready!", "Wave 2/3").
        /// </summary>
        public void SetOpponentStatusText(string text)
        {
            if (opponentWaveText == null)
            {
                return;
            }

            string clean = string.IsNullOrWhiteSpace(text) ? "Waiting..." : text.Trim();
            opponentWaveText.text = clean.StartsWith("Opponent:", StringComparison.OrdinalIgnoreCase)
                ? clean
                : $"Opponent: {clean}";
        }

        private void SubscribeMatchManager()
        {
            if (_subscribedToMatch || matchManager == null)
            {
                return;
            }

            matchManager.OnPhaseChanged += ApplyMatchPhase;
            _subscribedToMatch = true;
        }

        private void UnsubscribeMatchManager()
        {
            if (!_subscribedToMatch || matchManager == null)
            {
                return;
            }

            matchManager.OnPhaseChanged -= ApplyMatchPhase;
            _subscribedToMatch = false;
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
                respawnPenaltyText.text = "-25% Monster Blood";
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

        [ContextMenu("Test/Set Opponent Status -> In Shop")]
        private void DebugSetOpponentInShop()
        {
            SetOpponentStatusText("In Shop");
        }

        [ContextMenu("Test/Set Opponent Status -> Ready!")]
        private void DebugSetOpponentReady()
        {
            SetOpponentStatusText("Ready!");
        }

        [ContextMenu("Test/AC: Switch to PvP (Hide WaveHUD, Show DuelHUD)")]
        private void DebugSwitchToPvP()
        {
            ApplyMatchPhase(MatchPhase.PvP);
            Debug.Log($"[WaveHudUI] Switched to PvP -> WaveHudVisible={IsVisible}, DuelHudVisible={(pairedDuelHud != null && pairedDuelHud.IsVisible)}", this);
        }

        [ContextMenu("Test/Switch to Waves (Show WaveHUD, Hide DuelHUD)")]
        private void DebugSwitchToWaves()
        {
            ApplyMatchPhase(MatchPhase.Waves);
            Debug.Log($"[WaveHudUI] Switched to Waves -> WaveHudVisible={IsVisible}, DuelHudVisible={(pairedDuelHud != null && pairedDuelHud.IsVisible)}", this);
        }
#endif
    }
}
