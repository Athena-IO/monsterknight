using System;
using MonsterKnight.Match;
using MonsterKnight.Network;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// End-of-duel screen showing VICTORY (green), DEFEAT (red), or DRAW (gold),
    /// along with instant REMATCH (including Waiting... vote state) and MAIN MENU actions.
    /// </summary>
    public class WinnerScreenUI : MonoBehaviour
    {
        public enum ResultType
        {
            Victory,
            Defeat,
            Draw
        }

        [Header("Panel & Optional Network Bindings")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private NetworkDuelEndHandler duelEndHandler;
        [SerializeField] private NetworkRematchController rematchController;
        [SerializeField] private BestOfThreeMatchTracker bestOfThree;

        [Header("UI References")]
        [SerializeField] private Image accentStripeImage;
        [SerializeField] private Outline cardOutline;
        [SerializeField] private Text resultTitleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text rematchVoteText;
        [SerializeField] private Button rematchButton;
        [SerializeField] private Text rematchButtonLabel;
        [SerializeField] private Button mainMenuButton;

        [Header("Result Colors")]
        [SerializeField] private Color victoryColor = new Color(0.2667f, 1f, 0.102f, 1f);
        [SerializeField] private Color defeatColor = new Color(1f, 0.2314f, 0.3059f, 1f);
        [SerializeField] private Color drawColor = new Color(1f, 0.7216f, 0f, 1f);

        [Header("Sandbox Testing")]
        [SerializeField] private bool showOnStart = false;
        [SerializeField] private ResultType previewResult = ResultType.Victory;

        [Header("UX Shortcuts")]
        [SerializeField] private bool enableKeyboardRematchShortcut = true;

        public bool IsVisible => panelRoot != null ? panelRoot.activeSelf : gameObject.activeSelf;
        public ResultType CurrentResult { get; private set; }
        public bool HasVotedRematch => _hasVotedRematch;

        public event Action OnRematchClicked;
        public event Action OnMainMenuClicked;

        private bool _hasVotedRematch;
        private bool _rematchAllowed = true;
        private bool _hasBeenToggledExternally;
        private float _shownAtUnscaledTime;

        private void Awake()
        {
            if (rematchButton != null)
            {
                rematchButton.onClick.AddListener(HandleRematchClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
            }
        }

        private void OnEnable()
        {
            SubscribeNetwork();
        }

        private void Start()
        {
            if (_hasBeenToggledExternally)
            {
                return;
            }

            if (showOnStart)
            {
                ShowResult(previewResult);
            }
            else
            {
                Hide();
            }
        }

        private void Update()
        {
            if (!enableKeyboardRematchShortcut || !IsVisible || _hasVotedRematch || !_rematchAllowed)
            {
                return;
            }

            if (Time.unscaledTime - _shownAtUnscaledTime < 0.2f)
            {
                return;
            }

            if (rematchButton != null && !rematchButton.interactable)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                HandleRematchClicked();
            }
        }

        private void OnDisable()
        {
            UnsubscribeNetwork();
        }

        private void OnDestroy()
        {
            if (rematchButton != null)
            {
                rematchButton.onClick.RemoveListener(HandleRematchClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveListener(HandleMainMenuClicked);
            }
        }

        public void BindNetworkControllers(NetworkDuelEndHandler endHandler, NetworkRematchController rematch)
        {
            UnsubscribeNetwork();
            duelEndHandler = endHandler;
            rematchController = rematch;
            if (isActiveAndEnabled)
            {
                SubscribeNetwork();
            }
        }

        /// <summary>
        /// Controls whether the Rematch button and [R]/[Enter] shortcut are available
        /// (disabled/hidden during Best-of-3 round transitions before a player reaches 2 wins).
        /// </summary>
        public void SetRematchAllowed(bool allowed)
        {
            _rematchAllowed = allowed;
            if (rematchButton != null)
            {
                rematchButton.gameObject.SetActive(allowed);
                rematchButton.interactable = allowed && !_hasVotedRematch;
            }

            if (rematchVoteText != null && !allowed)
            {
                rematchVoteText.text = "Next round starting shortly...";
            }
            else if (rematchVoteText != null && allowed && !_hasVotedRematch && rematchVoteText.text == "Next round starting shortly...")
            {
                rematchVoteText.text = string.Empty;
            }
        }

        /// <summary>
        /// Opens the winner screen with the given outcome and enables/disables Rematch based on Best-of-3 state.
        /// </summary>
        public void ShowResult(ResultType result, string customSubtitle = null)
        {
            _hasBeenToggledExternally = true;
            _hasVotedRematch = false;
            _shownAtUnscaledTime = Time.unscaledTime;
            CurrentResult = result;

            GameObject target = panelRoot != null ? panelRoot : gameObject;
            target.SetActive(true);

            ApplyResultVisuals(result, customSubtitle);
            ResetButtonsForFreshOutcome();

            bool isRoundTransition = (!string.IsNullOrEmpty(customSubtitle) &&
                                      customSubtitle.StartsWith("ROUND OVER", StringComparison.OrdinalIgnoreCase))
                                     || IsBestOfThreeRoundInProgress();
            SetRematchAllowed(!isRoundTransition);

            switch (result)
            {
                case ResultType.Victory:
                    UiSfxPlayer.Instance?.PlayVictory();
                    break;
                case ResultType.Defeat:
                    UiSfxPlayer.Instance?.PlayDefeat();
                    break;
                default:
                    UiSfxPlayer.Instance?.PlayDraw();
                    break;
            }
        }

        private bool IsBestOfThreeRoundInProgress()
        {
            if (bestOfThree == null)
            {
                bestOfThree = FindFirstObjectByType<BestOfThreeMatchTracker>();
            }

            if (bestOfThree == null || !bestOfThree.IsSpawned)
            {
                return false;
            }

            return bestOfThree.Player1Score.Value < BestOfThreeMatchTracker.PointsToWinMatch &&
                   bestOfThree.Player2Score.Value < BestOfThreeMatchTracker.PointsToWinMatch;
        }

        public void Hide()
        {
            _hasBeenToggledExternally = true;
            _hasVotedRematch = false;
            GameObject target = panelRoot != null ? panelRoot : gameObject;
            target.SetActive(false);
        }

        /// <summary>
        /// Updates rematch vote progress (e.g., 1/2 -> "Waiting for opponent... (1/2)").
        /// </summary>
        public void SetRematchVoteState(int currentVotes, int requiredVotes = 2)
        {
            int safeRequired = Mathf.Max(1, requiredVotes);
            int safeVotes = Mathf.Clamp(currentVotes, 0, safeRequired);

            if (rematchVoteText != null)
            {
                if (safeVotes == 0 && !_hasVotedRematch)
                {
                    rematchVoteText.text = string.Empty;
                }
                else if (safeVotes >= safeRequired)
                {
                    rematchVoteText.text = $"Both knights ready ({safeVotes}/{safeRequired}) - Starting rematch...";
                }
                else if (_hasVotedRematch)
                {
                    rematchVoteText.text = $"Waiting for opponent... ({safeVotes}/{safeRequired})";
                }
                else
                {
                    rematchVoteText.text = $"Opponent wants a rematch ({safeVotes}/{safeRequired})";
                }
            }

            if (rematchButton != null && rematchButtonLabel != null && _hasVotedRematch)
            {
                rematchButton.interactable = false;
                rematchButtonLabel.text = "WAITING...";
            }
        }

        private void ApplyResultVisuals(ResultType result, string customSubtitle)
        {
            Color themeColor;
            string title;
            string defaultSubtitle;

            switch (result)
            {
                case ResultType.Victory:
                    themeColor = victoryColor;
                    title = "VICTORY";
                    defaultSubtitle = "You defeated the rival knight in the PvP duel!";
                    break;
                case ResultType.Defeat:
                    themeColor = defeatColor;
                    title = "DEFEAT";
                    defaultSubtitle = "The rival knight claimed the arena. Ready for a rematch?";
                    break;
                default:
                    themeColor = drawColor;
                    title = "DRAW";
                    defaultSubtitle = "Double knockout! Both knights fell at the exact same moment.";
                    break;
            }

            if (resultTitleText != null)
            {
                resultTitleText.text = title;
                resultTitleText.color = themeColor;
            }

            if (accentStripeImage != null)
            {
                accentStripeImage.color = themeColor;
            }

            if (cardOutline == null)
            {
                Transform cardTf = transform.Find("WinnerCard");
                if (cardTf != null)
                    cardOutline = cardTf.GetComponent<Outline>();
            }

            if (cardOutline != null)
            {
                cardOutline.effectColor = new Color(themeColor.r, themeColor.g, themeColor.b, 0.85f);
            }

            if (subtitleText != null)
            {
                subtitleText.text = string.IsNullOrEmpty(customSubtitle) ? defaultSubtitle : customSubtitle;
            }
        }

        private void ResetButtonsForFreshOutcome()
        {
            if (rematchButton != null)
            {
                rematchButton.interactable = true;
            }

            if (rematchButtonLabel != null)
            {
                rematchButtonLabel.text = enableKeyboardRematchShortcut ? "REMATCH [R]" : "REMATCH";
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.interactable = true;
            }

            if (rematchVoteText != null)
            {
                rematchVoteText.text = string.Empty;
            }
        }

        private void HandleRematchClicked()
        {
            if (_hasVotedRematch || !_rematchAllowed)
            {
                return;
            }

            _hasVotedRematch = true;
            UiSfxPlayer.Instance?.PlayClick();
            if (rematchButton != null)
            {
                rematchButton.interactable = false;
            }

            if (rematchButtonLabel != null)
            {
                rematchButtonLabel.text = "WAITING...";
            }

            if (rematchVoteText != null)
            {
                rematchVoteText.text = "Waiting for opponent... (1/2)";
            }

            Debug.Log("[WinnerScreenUI] REMATCH clicked -> Waiting for opponent.", this);
            OnRematchClicked?.Invoke();

            if (rematchController != null && rematchController.IsSpawned)
            {
                rematchController.RequestRematch();
            }
        }

        private void HandleMainMenuClicked()
        {
            UiSfxPlayer.Instance?.PlayClick();
            Debug.Log("[WinnerScreenUI] MAIN MENU clicked.", this);
            OnMainMenuClicked?.Invoke();
        }

        private void HandleDuelEnded(ulong winnerClientId, bool isDraw)
        {
            string scoreSubtitle = null;
            if (bestOfThree == null)
            {
                bestOfThree = FindFirstObjectByType<BestOfThreeMatchTracker>();
            }

            if (bestOfThree != null && bestOfThree.IsSpawned)
            {
                string score = $"SCORE  P1 {bestOfThree.Player1Score.Value} : {bestOfThree.Player2Score.Value} P2";
                bool matchOver = bestOfThree.Player1Score.Value >= BestOfThreeMatchTracker.PointsToWinMatch ||
                                 bestOfThree.Player2Score.Value >= BestOfThreeMatchTracker.PointsToWinMatch;
                scoreSubtitle = matchOver ? $"FINAL MATCH • {score}" : $"ROUND OVER • {score}  (Next Waves Coming...)";
            }

            if (isDraw || winnerClientId == NetworkMatchManager.NoWinnerClientId)
            {
                ShowResult(ResultType.Draw, scoreSubtitle);
                return;
            }

            bool localWon = NetworkManager.Singleton != null && winnerClientId == NetworkManager.Singleton.LocalClientId;
            ShowResult(localWon ? ResultType.Victory : ResultType.Defeat, scoreSubtitle);
        }

        private void HandleBestOfThreeUpdated(int p1Score, int p2Score, int round)
        {
            if (!IsVisible)
            {
                return;
            }

            bool matchOver = p1Score >= BestOfThreeMatchTracker.PointsToWinMatch ||
                             p2Score >= BestOfThreeMatchTracker.PointsToWinMatch;
            string score = $"SCORE  P1 {p1Score} : {p2Score} P2";
            if (subtitleText != null)
            {
                subtitleText.text = matchOver
                    ? $"FINAL MATCH • {score}"
                    : $"ROUND OVER • {score}  (Next Waves Coming...)";
            }

            SetRematchAllowed(matchOver);
        }

        private void HandleRematchVotesChanged(int currentVotes, int connectedPlayerCount)
        {
            SetRematchVoteState(currentVotes, Mathf.Max(1, connectedPlayerCount));
        }

        private void HandleMatchReset()
        {
            Hide();
        }

        private void SubscribeNetwork()
        {
            if (duelEndHandler != null)
            {
                duelEndHandler.OnDuelEnded += HandleDuelEnded;
            }

            if (rematchController != null)
            {
                rematchController.OnRematchVotesChanged += HandleRematchVotesChanged;
                rematchController.OnMatchReset += HandleMatchReset;
            }

            if (bestOfThree == null)
            {
                bestOfThree = FindFirstObjectByType<BestOfThreeMatchTracker>();
            }

            if (bestOfThree != null)
            {
                bestOfThree.OnScoreOrRoundChanged -= HandleBestOfThreeUpdated;
                bestOfThree.OnScoreOrRoundChanged += HandleBestOfThreeUpdated;
            }
        }

        private void UnsubscribeNetwork()
        {
            if (duelEndHandler != null)
            {
                duelEndHandler.OnDuelEnded -= HandleDuelEnded;
            }

            if (rematchController != null)
            {
                rematchController.OnRematchVotesChanged -= HandleRematchVotesChanged;
                rematchController.OnMatchReset -= HandleMatchReset;
            }

            if (bestOfThree != null)
            {
                bestOfThree.OnScoreOrRoundChanged -= HandleBestOfThreeUpdated;
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/AC: Show Victory")]
        private void DebugShowVictory()
        {
            ShowResult(ResultType.Victory);
        }

        [ContextMenu("Test/Show Defeat")]
        private void DebugShowDefeat()
        {
            ShowResult(ResultType.Defeat);
        }

        [ContextMenu("Test/Show Draw")]
        private void DebugShowDraw()
        {
            ShowResult(ResultType.Draw);
        }

        [ContextMenu("Test/Simulate Opponent Ready (2 of 2)")]
        private void DebugSimulateBothReady()
        {
            SetRematchVoteState(2, 2);
        }
#endif
    }
}
