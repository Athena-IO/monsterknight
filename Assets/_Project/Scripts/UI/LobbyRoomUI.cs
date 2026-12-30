using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Pre-match lobby room displaying the Relay Join Code with clipboard Copy,
    /// Player 1 (Host) and Player 2 (Client) connection status, and Host-only Start Match control.
    /// </summary>
    public class LobbyRoomUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text joinCodeText;
        [SerializeField] private Button copyButton;
        [SerializeField] private Text copyButtonLabel;
        [SerializeField] private Text player1StatusText;
        [SerializeField] private Text player2StatusText;
        [SerializeField] private Button startMatchButton;
        [SerializeField] private Text startButtonLabel;
        [SerializeField] private Text footerHintText;
        [SerializeField] private Button leaveButton;

        [Header("Colors")]
        [SerializeField] private Color connectedColor = new Color(0.2667f, 1f, 0.102f, 1f);
        [SerializeField] private Color waitingColor = new Color(1f, 0.7216f, 0f, 1f);
        [SerializeField] private Color hintColor = new Color(0.8627f, 0.8902f, 0.9255f, 1f);

        [Header("Sandbox Testing")]
        [SerializeField] private bool showOnStart = false;
        [SerializeField] private bool allowSoloStart;
        [SerializeField] private string previewJoinCode = "MK7X92";
        [SerializeField] private bool previewIsHost = true;
        [SerializeField, Range(1, 2)] private int previewConnectedPlayers = 1;

        public bool IsVisible => panelRoot != null ? panelRoot.activeSelf : gameObject.activeSelf;
        public string CurrentJoinCode => _currentJoinCode;

        public event Action OnStartMatchClicked;
        public event Action OnLeaveClicked;
        public event Action<string> OnJoinCodeCopied;

        private string _currentJoinCode = string.Empty;
        private bool _isHost;
        private int _connectedPlayers;
        private bool _startClicked;
        private bool _hasBeenToggledExternally;
        private Coroutine _copyFeedbackRoutine;

        private void Awake()
        {
            if (copyButton != null)
            {
                copyButton.onClick.AddListener(HandleCopyClicked);
            }

            if (startMatchButton != null)
            {
                startMatchButton.onClick.AddListener(HandleStartMatchClicked);
            }

            if (leaveButton != null)
            {
                leaveButton.onClick.AddListener(HandleLeaveClicked);
            }
        }

        private void Start()
        {
            if (_hasBeenToggledExternally)
            {
                return;
            }

            if (showOnStart)
            {
                Show(previewJoinCode, previewIsHost, previewConnectedPlayers);
            }
            else
            {
                Hide();
            }
        }

        private void OnDisable()
        {
            if (_copyFeedbackRoutine != null)
            {
                StopCoroutine(_copyFeedbackRoutine);
                _copyFeedbackRoutine = null;
            }

            if (copyButtonLabel != null)
            {
                copyButtonLabel.text = "COPY";
            }
        }

        private void OnDestroy()
        {
            if (copyButton != null)
            {
                copyButton.onClick.RemoveListener(HandleCopyClicked);
            }

            if (startMatchButton != null)
            {
                startMatchButton.onClick.RemoveListener(HandleStartMatchClicked);
            }

            if (leaveButton != null)
            {
                leaveButton.onClick.RemoveListener(HandleLeaveClicked);
            }
        }

        /// <summary>
        /// Opens the lobby room panel with current Join Code, host role, and connected player count.
        /// </summary>
        public void Show(string joinCode, bool isHost, int connectedPlayers)
        {
            _hasBeenToggledExternally = true;
            _startClicked = false;

            GameObject target = panelRoot != null ? panelRoot : gameObject;
            target.SetActive(true);

            SetJoinCode(joinCode);
            UpdatePlayers(connectedPlayers, isHost);
        }

        /// <summary>
        /// Hides the lobby room panel.
        /// </summary>
        public void Hide()
        {
            _hasBeenToggledExternally = true;
            GameObject target = panelRoot != null ? panelRoot : gameObject;
            target.SetActive(false);
        }

        /// <summary>
        /// Updates the displayed Join Code and enables/disables the Copy button.
        /// </summary>
        public void SetJoinCode(string joinCode)
        {
            _currentJoinCode = string.IsNullOrWhiteSpace(joinCode) ? string.Empty : joinCode.Trim().ToUpperInvariant();

            if (joinCodeText != null)
            {
                joinCodeText.text = string.IsNullOrEmpty(_currentJoinCode) ? "------" : _currentJoinCode;
            }

            if (copyButton != null)
            {
                copyButton.interactable = !string.IsNullOrEmpty(_currentJoinCode);
            }
        }

        public void SetAllowSoloStart(bool allow)
        {
#if UNITY_EDITOR
            allowSoloStart = allow;
#else
            allowSoloStart = false;
#endif
            UpdatePlayers(_connectedPlayers, _isHost);
        }

        private bool EffectiveAllowSoloStart
        {
            get
            {
#if UNITY_EDITOR
                return allowSoloStart;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// Refreshes Player 1 / Player 2 connection labels and Host Start Match availability.
        /// </summary>
        public void UpdatePlayers(int connectedCount, bool isHost)
        {
            _isHost = isHost;
            _connectedPlayers = Mathf.Clamp(connectedCount, 0, 2);
            bool soloAllowed = EffectiveAllowSoloStart;
            int required = soloAllowed ? 1 : 2;

            if (player1StatusText != null)
            {
                bool p1Connected = _connectedPlayers >= 1;
                player1StatusText.text = p1Connected ? "Player 1 (Host): Connected" : "Player 1 (Host): Connecting...";
                player1StatusText.color = p1Connected ? connectedColor : waitingColor;
            }

            if (player2StatusText != null)
            {
                bool p2Connected = _connectedPlayers >= 2;
                player2StatusText.text = p2Connected ? "Player 2 (Client): Connected" : "Player 2 (Client): Waiting...";
                player2StatusText.color = p2Connected ? connectedColor : waitingColor;
            }

            bool canStart = _isHost && _connectedPlayers >= required && !_startClicked;

            if (startMatchButton != null)
            {
                startMatchButton.gameObject.SetActive(_isHost);
                startMatchButton.interactable = canStart;
            }

            if (startButtonLabel != null)
            {
                startButtonLabel.text = _connectedPlayers >= 2
                    ? "START MATCH"
                    : (soloAllowed ? "START SOLO TEST" : "WAITING FOR PLAYER 2");
            }

            if (footerHintText != null)
            {
                footerHintText.color = hintColor;
                if (_isHost)
                {
                    footerHintText.text = _connectedPlayers >= 2
                        ? "Both knights are connected! Click START MATCH to begin."
                        : (soloAllowed
                            ? "Share the Join Code for 2P, or click START SOLO TEST (Editor only)."
                            : "Share the Join Code above so Player 2 can join.");
                }
                else
                {
                    footerHintText.text = "Connected! Waiting for the Host to start the match...";
                }
            }
        }

        private void HandleCopyClicked()
        {
            if (string.IsNullOrEmpty(_currentJoinCode))
            {
                return;
            }

            UiSfxPlayer.Instance?.PlayClick();
            GUIUtility.systemCopyBuffer = _currentJoinCode;
            Debug.Log($"[LobbyRoomUI] Copied Join Code '{_currentJoinCode}' to clipboard.", this);
            OnJoinCodeCopied?.Invoke(_currentJoinCode);

            if (gameObject.activeInHierarchy)
            {
                if (_copyFeedbackRoutine != null)
                {
                    StopCoroutine(_copyFeedbackRoutine);
                }
                _copyFeedbackRoutine = StartCoroutine(CopyFeedbackRoutine());
            }
        }

        private IEnumerator CopyFeedbackRoutine()
        {
            if (copyButtonLabel != null)
            {
                copyButtonLabel.text = "COPIED!";
            }

            yield return new WaitForSeconds(1.5f);

            if (copyButtonLabel != null)
            {
                copyButtonLabel.text = "COPY";
            }

            _copyFeedbackRoutine = null;
        }

        private void HandleStartMatchClicked()
        {
            int required = EffectiveAllowSoloStart ? 1 : 2;
            if (!_isHost || _connectedPlayers < required || _startClicked)
            {
                return;
            }

            _startClicked = true;
            if (startMatchButton != null)
            {
                startMatchButton.interactable = false;
            }

            UiSfxPlayer.Instance?.PlayCardPick();
            Debug.Log("[LobbyRoomUI] START MATCH clicked by Host.", this);
            OnStartMatchClicked?.Invoke();
        }

        private void HandleLeaveClicked()
        {
            UiSfxPlayer.Instance?.PlayClick();
            Debug.Log("[LobbyRoomUI] LEAVE clicked.", this);
            OnLeaveClicked?.Invoke();
        }

#if UNITY_EDITOR
        [ContextMenu("Test/1 Player Connected (Host)")]
        private void DebugOnePlayerHost()
        {
            Show(previewJoinCode, true, 1);
        }

        [ContextMenu("Test/2 Players Connected (Host)")]
        private void DebugTwoPlayersHost()
        {
            Show(previewJoinCode, true, 2);
        }

        [ContextMenu("Test/2 Players Connected (Client View)")]
        private void DebugTwoPlayersClient()
        {
            Show(previewJoinCode, false, 2);
        }
#endif
    }
}
