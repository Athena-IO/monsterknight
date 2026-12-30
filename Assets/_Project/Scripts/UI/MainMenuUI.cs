using System;
using MonsterKnight.Network;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Canvas-based main menu replacing NetworkTestUI.
    /// Provides Host Match, Join Code + Join Match, Status/Error banner, Mute toggle, and Quit,
    /// with built-in empty-code validation and anti-double-click busy locking.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Panel & Network")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private RelayHostJoin relayHostJoin;

        [Header("Menu Controls")]
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private InputField joinCodeInput;
        [SerializeField] private Text statusText;
        [SerializeField] private Button muteButton;
        [SerializeField] private Text muteButtonLabel;
        [SerializeField] private Button quitButton;

        [Header("Status Colors")]
        [SerializeField] private Color infoStatusColor = new Color(0.8627f, 0.8902f, 0.9255f, 1f);
        [SerializeField] private Color successStatusColor = new Color(0.2667f, 1f, 0.102f, 1f);
        [SerializeField] private Color errorStatusColor = new Color(0.95f, 0.32f, 0.36f, 1f);

        [Header("Startup")]
        [SerializeField] private bool showOnStart = true;

        public bool IsBusy => _isConnecting || (relayHostJoin != null && relayHostJoin.IsBusy);
        public bool IsMuted => _isMuted;
        public bool IsVisible => panelRoot != null ? panelRoot.activeSelf : gameObject.activeSelf;

        public event Action OnHostRequested;
        public event Action<string> OnJoinRequested;
        public event Action<string> OnSessionConnected;
        public event Action<bool> OnMuteToggled;
        public event Action OnQuitRequested;

        private bool _isConnecting;
        private bool _isMuted;
        private bool _hasBeenToggledExternally;

        private void Awake()
        {
            if (hostButton != null)
            {
                hostButton.onClick.AddListener(HandleHostClicked);
            }

            if (joinButton != null)
            {
                joinButton.onClick.AddListener(HandleJoinClicked);
            }

            if (muteButton != null)
            {
                muteButton.onClick.AddListener(HandleMuteClicked);
            }

            if (quitButton != null)
            {
                quitButton.onClick.AddListener(HandleQuitClicked);
            }

            UpdateMuteVisuals();
            RefreshButtonInteractivity();
        }

        private void OnEnable()
        {
            if (relayHostJoin != null)
            {
                relayHostJoin.OnSessionStarted += HandleRelaySessionStarted;
                relayHostJoin.OnError += HandleRelayError;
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
                Show();
            }
            else
            {
                Hide();
            }
        }

        private void OnDisable()
        {
            if (relayHostJoin != null)
            {
                relayHostJoin.OnSessionStarted -= HandleRelaySessionStarted;
                relayHostJoin.OnError -= HandleRelayError;
            }
        }

        private void OnDestroy()
        {
            if (hostButton != null)
            {
                hostButton.onClick.RemoveListener(HandleHostClicked);
            }

            if (joinButton != null)
            {
                joinButton.onClick.RemoveListener(HandleJoinClicked);
            }

            if (muteButton != null)
            {
                muteButton.onClick.RemoveListener(HandleMuteClicked);
            }

            if (quitButton != null)
            {
                quitButton.onClick.RemoveListener(HandleQuitClicked);
            }
        }

        public void BindRelay(RelayHostJoin relay)
        {
            if (isActiveAndEnabled && relayHostJoin != null)
            {
                relayHostJoin.OnSessionStarted -= HandleRelaySessionStarted;
                relayHostJoin.OnError -= HandleRelayError;
            }

            relayHostJoin = relay;

            if (isActiveAndEnabled && relayHostJoin != null)
            {
                relayHostJoin.OnSessionStarted += HandleRelaySessionStarted;
                relayHostJoin.OnError += HandleRelayError;
            }
        }

        public void Show()
        {
            _hasBeenToggledExternally = true;
            GameObject target = panelRoot != null ? panelRoot : gameObject;
            target.SetActive(true);

            SetBusy(false);
            SetStatus("Ready to Host or Join an online 2P match.");
        }

        public void Hide()
        {
            _hasBeenToggledExternally = true;
            GameObject target = panelRoot != null ? panelRoot : gameObject;
            target.SetActive(false);
        }

        public void SetMuteState(bool muted)
        {
            _isMuted = muted;
            UpdateMuteVisuals();
        }

        public void SetStatus(string message, bool isError = false, bool isSuccess = false)
        {
            if (statusText == null)
            {
                return;
            }

            statusText.text = message ?? string.Empty;
            if (isError)
            {
                statusText.color = errorStatusColor;
            }
            else if (isSuccess)
            {
                statusText.color = successStatusColor;
            }
            else
            {
                statusText.color = infoStatusColor;
            }
        }

        public void SetBusy(bool busy, string statusMessage = null)
        {
            _isConnecting = busy;
            RefreshButtonInteractivity();

            if (!string.IsNullOrEmpty(statusMessage))
            {
                SetStatus(statusMessage);
            }
        }

        private async void HandleHostClicked()
        {
            if (IsBusy)
            {
                return;
            }

            UiSfxPlayer.Instance?.PlayClick();
            OnHostRequested?.Invoke();

            if (relayHostJoin == null)
            {
                SetStatus("Host Match clicked (Sandbox mode - RelayHostJoin not assigned).", isSuccess: true);
                Debug.Log("[MainMenuUI] Host Match clicked in Sandbox mode.", this);
                return;
            }

            SetBusy(true, "Creating match via Unity Relay...");
            try
            {
                string joinCode = await relayHostJoin.HostMatchAsync();
                if (this == null) return;
                if (!string.IsNullOrEmpty(joinCode))
                {
                    SetStatus($"Match created! Join Code: {joinCode}", isSuccess: true);
                    OnSessionConnected?.Invoke(joinCode);
                }
            }
            finally
            {
                if (this != null) SetBusy(false);
            }
        }

        private async void HandleJoinClicked()
        {
            if (IsBusy)
            {
                return;
            }

            string code = joinCodeInput != null ? joinCodeInput.text.Trim().ToUpperInvariant() : string.Empty;
            if (string.IsNullOrEmpty(code))
            {
                UiSfxPlayer.Instance?.PlayErrorBuzz();
                SetBusy(false);
                SetStatus("Please enter a Join Code before clicking Join Match.", isError: true);
                Debug.LogWarning("[MainMenuUI] Join Match blocked: Join Code is empty.", this);
                return;
            }

            UiSfxPlayer.Instance?.PlayClick();
            OnJoinRequested?.Invoke(code);

            if (relayHostJoin == null)
            {
                SetStatus($"Join Match clicked with code '{code}' (Sandbox mode).", isSuccess: true);
                Debug.Log($"[MainMenuUI] Join Match clicked in Sandbox mode with code: {code}", this);
                return;
            }

            SetBusy(true, $"Joining match '{code}'...");
            try
            {
                bool joined = await relayHostJoin.JoinMatchAsync(code);
                if (this == null) return;
                if (joined)
                {
                    SetStatus($"Joined match: {code}", isSuccess: true);
                    OnSessionConnected?.Invoke(code);
                }
            }
            finally
            {
                if (this != null) SetBusy(false);
            }
        }

        private void HandleMuteClicked()
        {
            UiSfxPlayer.Instance?.PlayClick();
            _isMuted = !_isMuted;
            AudioListener.pause = false;
            AudioListener.volume = _isMuted ? 0f : Mathf.Max(0.05f, PlayerPrefs.GetFloat("MonsterKnight_MasterVolume", 0.8f));
            UpdateMuteVisuals();
            OnMuteToggled?.Invoke(_isMuted);
            Debug.Log($"[MainMenuUI] Sound Mute toggled -> {_isMuted}", this);
        }

        private void HandleQuitClicked()
        {
            UiSfxPlayer.Instance?.PlayClick();
            Debug.Log("[MainMenuUI] Quit Match requested.", this);
            OnQuitRequested?.Invoke();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void HandleRelaySessionStarted(string code)
        {
            SetBusy(false);
            SetStatus($"Connected! Join Code: {code}", isSuccess: true);
        }

        private void HandleRelayError(string errorMessage)
        {
            SetBusy(false);
            SetStatus(string.IsNullOrEmpty(errorMessage) ? "Connection failed." : errorMessage, isError: true);
        }

        private void RefreshButtonInteractivity()
        {
            bool interactable = !IsBusy;
            if (hostButton != null)
            {
                hostButton.interactable = interactable;
            }

            if (joinButton != null)
            {
                joinButton.interactable = interactable;
            }

            if (joinCodeInput != null)
            {
                joinCodeInput.interactable = interactable;
            }
        }

        private void UpdateMuteVisuals()
        {
            if (muteButtonLabel != null)
            {
                muteButtonLabel.text = _isMuted ? "SOUND: OFF" : "SOUND: ON";
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Simulate Busy (Disable Buttons)")]
        private void DebugSimulateBusy()
        {
            SetBusy(true, "Connecting to Unity Relay...");
        }

        [ContextMenu("Test/Clear Busy (Enable Buttons)")]
        private void DebugClearBusy()
        {
            SetBusy(false, "Ready to Host or Join an online 2P match.");
        }
#endif
    }
}
