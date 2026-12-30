using System;
using MonsterKnight.Match;
using MonsterKnight.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Online-safe pause menu (Resume, Volume Slider, Mute/Unmute restoring prior volume, Leave Match).
    /// Intentionally never modifies Time.timeScale because PvP matches run over multiplayer networking.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [Header("Panel & Cursor")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CursorController cursorController;
        [SerializeField] private bool syncWithCursorController = false;

        [Header("Controls")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Text volumeValueText;
        [SerializeField] private Button muteButton;
        [SerializeField] private Text muteButtonLabel;
        [SerializeField] private Button leaveMatchButton;
        [SerializeField] private Text statusText;

        [Header("Audio Defaults")]
        [SerializeField, Range(0.05f, 1f)] private float fallbackUnmuteVolume = 0.75f;

        [Header("Colors")]
        [SerializeField] private Color normalValueColor = new Color(0.8627f, 0.8902f, 0.9255f, 1f);
        [SerializeField] private Color mutedValueColor = new Color(1f, 0.7216f, 0f, 1f);
        [SerializeField] private Color activeMuteBtnColor = new Color(1f, 0.7216f, 0f, 1f);
        [SerializeField] private Color idleMuteBtnColor = new Color(0.149f, 0.1765f, 0.251f, 1f);

        [Header("Sandbox Testing")]
        [SerializeField] private bool showOnStart = false;
        [SerializeField] private bool allowEscapeKeyToggle = true;

        public bool IsVisible => panelRoot != null ? panelRoot.activeSelf : gameObject.activeSelf;
        public bool IsMuted => _isMuted;
        public float SavedVolume => _savedVolume;

        public event Action OnResumed;
        public event Action OnLeaveMatchRequested;
        public event Action<float> OnVolumeChanged;
        public event Action<bool> OnMuteChanged;

        private float _savedVolume = 1f;
        private bool _isMuted;
        private bool _hasBeenToggledExternally;
        private Func<bool> _canOpenCheck;
        private readonly UiModalGuard _modalGuard = new UiModalGuard();

        /// <summary>Optional guard so Esc doesn't open PauseMenu while on MainMenu or Lobby.</summary>
        public void SetCanOpenCheck(Func<bool> check)
        {
            _canOpenCheck = check;
        }

        private void Awake()
        {
            float initialVolume = AudioListener.volume > 0.0001f ? Mathf.Clamp01(AudioListener.volume) : 1f;
            _savedVolume = initialVolume;
            _isMuted = AudioListener.volume <= 0.0001f || AudioListener.pause;

            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(HandleResumeClicked);
            }

            if (volumeSlider != null)
            {
                volumeSlider.minValue = 0f;
                volumeSlider.maxValue = 1f;
                volumeSlider.wholeNumbers = false;
                volumeSlider.SetValueWithoutNotify(_isMuted ? 0f : _savedVolume);
                volumeSlider.onValueChanged.AddListener(HandleVolumeSliderChanged);
            }

            if (muteButton != null)
            {
                muteButton.onClick.AddListener(HandleMuteClicked);
            }

            if (leaveMatchButton != null)
            {
                leaveMatchButton.onClick.AddListener(HandleLeaveMatchClicked);
            }

            RefreshAudioVisuals();
        }

        private void OnEnable()
        {
            if (cursorController != null && syncWithCursorController)
            {
                cursorController.OnGameplayInputChanged += HandleGameplayInputChanged;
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

        private void Update()
        {
            if (!allowEscapeKeyToggle || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Toggle();
            }
        }

        private void OnDisable()
        {
            if (cursorController != null)
            {
                cursorController.OnGameplayInputChanged -= HandleGameplayInputChanged;
            }
        }

        private void OnDestroy()
        {
            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(HandleResumeClicked);
            }

            if (volumeSlider != null)
            {
                volumeSlider.onValueChanged.RemoveListener(HandleVolumeSliderChanged);
            }

            if (muteButton != null)
            {
                muteButton.onClick.RemoveListener(HandleMuteClicked);
            }

            if (leaveMatchButton != null)
            {
                leaveMatchButton.onClick.RemoveListener(HandleLeaveMatchClicked);
            }
        }

        /// <summary>
        /// Binds CursorController so PauseMenuUI can coordinate cursor locking and optionally react to Pause input.
        /// </summary>
        public void BindCursorController(CursorController controller, bool syncInputEvents = false)
        {
            if (cursorController != null)
            {
                cursorController.OnGameplayInputChanged -= HandleGameplayInputChanged;
            }

            cursorController = controller;
            syncWithCursorController = syncInputEvents;

            if (isActiveAndEnabled && cursorController != null && syncWithCursorController)
            {
                cursorController.OnGameplayInputChanged += HandleGameplayInputChanged;
            }
        }

        public void Show()
        {
            _hasBeenToggledExternally = true;
            ResolveLocalCursorIfMissing();
            SetPanelActive(true);
            RefreshAudioVisuals();

            if (cursorController != null)
            {
                cursorController.SetGameplayInputActive(false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            SetStatus("Match remains live in online 2P (press Resume or Esc).");
        }

        public void Hide()
        {
            _hasBeenToggledExternally = true;
            SetPanelActive(false);
        }

        public void Toggle()
        {
            if (IsVisible)
            {
                Resume();
            }
            else if (!ShopkeeperNpc.WasClosedThisFrame && !_modalGuard.IsAnyModalVisible() && (_canOpenCheck == null || _canOpenCheck()))
            {
                Show();
            }
        }

        public void Resume()
        {
            Hide();
            ResolveLocalCursorIfMissing();

            if (_modalGuard.IsAnyModalVisible())
            {
                Debug.Log("[PauseMenuUI] Resume clicked (another modal still open, keeping cursor free).", this);
                OnResumed?.Invoke();
                return;
            }

            if (cursorController != null)
            {
                cursorController.SetGameplayInputActive(true);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            Debug.Log("[PauseMenuUI] Resume clicked.", this);
            OnResumed?.Invoke();
        }

        private void ResolveLocalCursorIfMissing()
        {
            if (cursorController != null)
            {
                return;
            }

            CursorController[] all = FindObjectsByType<CursorController>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Unity.Netcode.NetworkObject net = all[i].GetComponent<Unity.Netcode.NetworkObject>();
                if (net == null || !net.IsSpawned || net.IsOwner)
                {
                    cursorController = all[i];
                    break;
                }
            }
        }

        public void SetVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (clamped > 0.0001f)
            {
                _savedVolume = clamped;
                _isMuted = false;
            }
            else
            {
                _isMuted = true;
            }

            ApplyAudioOutput();
            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(_isMuted ? 0f : _savedVolume);
            }

            RefreshAudioVisuals();
            OnVolumeChanged?.Invoke(AudioListener.volume);
        }

        public void SetMuted(bool muted)
        {
            if (_isMuted == muted)
            {
                return;
            }

            if (muted)
            {
                if (volumeSlider != null && volumeSlider.value > 0.0001f)
                {
                    _savedVolume = volumeSlider.value;
                }
                else if (AudioListener.volume > 0.0001f)
                {
                    _savedVolume = AudioListener.volume;
                }

                _isMuted = true;
            }
            else
            {
                if (_savedVolume <= 0.0001f)
                {
                    _savedVolume = fallbackUnmuteVolume;
                }

                _isMuted = false;
            }

            ApplyAudioOutput();
            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(_isMuted ? 0f : _savedVolume);
            }

            RefreshAudioVisuals();
            OnMuteChanged?.Invoke(_isMuted);
            OnVolumeChanged?.Invoke(AudioListener.volume);
            Debug.Log($"[PauseMenuUI] Mute={( _isMuted ? "ON" : "OFF" )} | AudioListener.volume={AudioListener.volume:0.00} | SavedVolume={_savedVolume:0.00}", this);
        }

        private void ApplyAudioOutput()
        {
            AudioListener.pause = false;
            AudioListener.volume = _isMuted ? 0f : _savedVolume;
        }

        private void RefreshAudioVisuals()
        {
            if (volumeValueText != null)
            {
                int percent = Mathf.RoundToInt((_isMuted ? 0f : _savedVolume) * 100f);
                volumeValueText.text = _isMuted ? "MUTED (0%)" : $"{percent}%";
                volumeValueText.color = _isMuted ? mutedValueColor : normalValueColor;
            }

            if (muteButtonLabel != null)
            {
                muteButtonLabel.text = _isMuted ? "UNMUTE" : "MUTE";
            }

            if (muteButton != null && muteButton.targetGraphic != null)
            {
                muteButton.targetGraphic.color = _isMuted ? activeMuteBtnColor : idleMuteBtnColor;
            }
        }

        private void SetPanelActive(bool active)
        {
            GameObject target = panelRoot != null ? panelRoot : gameObject;
            target.SetActive(active);
        }

        private void SetStatus(string message)
        {
            if (statusText != null)
            {
                statusText.text = message ?? string.Empty;
            }
        }

        private void HandleResumeClicked()
        {
            UiSfxPlayer.Instance?.PlayClick();
            Resume();
        }

        private void HandleVolumeSliderChanged(float value)
        {
            bool wasMuted = _isMuted;
            float clamped = Mathf.Clamp01(value);

            if (clamped > 0.0001f)
            {
                _savedVolume = clamped;
                _isMuted = false;
            }
            else
            {
                _isMuted = true;
            }

            ApplyAudioOutput();
            RefreshAudioVisuals();

            if (wasMuted != _isMuted)
            {
                OnMuteChanged?.Invoke(_isMuted);
            }

            OnVolumeChanged?.Invoke(AudioListener.volume);
        }

        private void HandleMuteClicked()
        {
            UiSfxPlayer.Instance?.PlayClick();
            SetMuted(!_isMuted);
        }

        private void HandleLeaveMatchClicked()
        {
            UiSfxPlayer.Instance?.PlayClick();
            SetStatus("Leaving match requested...");
            Debug.Log("[PauseMenuUI] LEAVE MATCH clicked.", this);
            OnLeaveMatchRequested?.Invoke();
        }

        private void HandleGameplayInputChanged(bool gameplayActive)
        {
            if (gameplayActive && IsVisible)
            {
                Hide();
            }
            else if (!gameplayActive && !IsVisible)
            {
                Show();
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Toggle Mute")]
        private void DebugToggleMute()
        {
            SetMuted(!_isMuted);
        }

        [ContextMenu("Test/Set Volume 50%")]
        private void DebugSetHalfVolume()
        {
            SetVolume(0.5f);
        }

        [ContextMenu("Test/Show Pause Menu")]
        private void DebugShowPause()
        {
            Show();
        }

        [ContextMenu("Test/Hide Pause Menu")]
        private void DebugHidePause()
        {
            Hide();
        }
#endif
    }
}
