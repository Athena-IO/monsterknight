using System;
using UnityEngine;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Persists MasterVolume (default 0.8f) and IsMuted in PlayerPrefs and keeps
    /// MainMenuUI, PauseMenuUI, and AudioListener synchronized across runs.
    /// </summary>
    public class AudioVolumeController : MonoBehaviour
    {
        public const string MasterVolumePrefKey = "MonsterKnight_MasterVolume";
        public const string IsMutedPrefKey = "MonsterKnight_IsMuted";

        [Header("Targets")]
        [SerializeField] private MainMenuUI mainMenuUI;
        [SerializeField] private PauseMenuUI pauseMenuUI;

        [Header("Defaults")]
        [SerializeField, Range(0.05f, 1f)] private float defaultVolume = 0.8f;

        public float MasterVolume => _masterVolume;
        public bool IsMuted => _isMuted;
        public float EffectiveVolume => _isMuted ? 0f : _masterVolume;

        public event Action<float, bool> OnAudioSettingsChanged;

        private float _masterVolume = 0.8f;
        private bool _isMuted;
        private bool _isSyncing;

        private void Awake()
        {
            ResolveTargetsIfMissing();
            LoadFromPrefs();
            ApplyToEngineAndTargets();
        }

        private void OnEnable()
        {
            SubscribeTargets();
        }

        private void Start()
        {
            ApplyToEngineAndTargets();
        }

        private void OnDisable()
        {
            UnsubscribeTargets();
        }

        public void BindTargets(MainMenuUI mainMenu, PauseMenuUI pauseMenu)
        {
            UnsubscribeTargets();
            mainMenuUI = mainMenu;
            pauseMenuUI = pauseMenu;
            if (isActiveAndEnabled)
            {
                SubscribeTargets();
            }

            ApplyToEngineAndTargets();
        }

        public void SetMasterVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (clamped > 0.0001f)
            {
                _masterVolume = clamped;
                _isMuted = false;
            }
            else
            {
                _isMuted = true;
            }

            SaveToPrefs();
            ApplyToEngineAndTargets();
            OnAudioSettingsChanged?.Invoke(_masterVolume, _isMuted);
        }

        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            if (!_isMuted && _masterVolume <= 0.0001f)
            {
                _masterVolume = defaultVolume;
            }

            SaveToPrefs();
            ApplyToEngineAndTargets();
            OnAudioSettingsChanged?.Invoke(_masterVolume, _isMuted);
        }

        public void ResetToDefaults()
        {
            _masterVolume = Mathf.Clamp01(defaultVolume);
            _isMuted = false;
            SaveToPrefs();
            ApplyToEngineAndTargets();
            OnAudioSettingsChanged?.Invoke(_masterVolume, _isMuted);
        }

        private void LoadFromPrefs()
        {
            float loaded = PlayerPrefs.GetFloat(MasterVolumePrefKey, defaultVolume);
            _masterVolume = loaded > 0.0001f ? Mathf.Clamp01(loaded) : Mathf.Clamp01(defaultVolume);
            _isMuted = PlayerPrefs.GetInt(IsMutedPrefKey, 0) == 1;
        }

        private void SaveToPrefs()
        {
            PlayerPrefs.SetFloat(MasterVolumePrefKey, _masterVolume);
            PlayerPrefs.SetInt(IsMutedPrefKey, _isMuted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ApplyToEngineAndTargets()
        {
            _isSyncing = true;
            try
            {
                AudioListener.pause = false;
                AudioListener.volume = _isMuted ? 0f : _masterVolume;

                if (pauseMenuUI != null)
                {
                    pauseMenuUI.SetVolume(_masterVolume);
                    if (_isMuted)
                    {
                        pauseMenuUI.SetMuted(true);
                    }
                }

                if (mainMenuUI != null)
                {
                    mainMenuUI.SetMuteState(_isMuted);
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private void HandlePauseVolumeChanged(float volume)
        {
            if (_isSyncing)
            {
                return;
            }

            float clamped = Mathf.Clamp01(volume);
            if (_isMuted && clamped <= 0.0001f)
            {
                // Ignore the 0f notification emitted while Mute toggled on; keep saved _masterVolume intact.
                return;
            }

            if (clamped > 0.0001f)
            {
                _masterVolume = clamped;
                _isMuted = false;
            }
            else
            {
                _isMuted = true;
            }

            SaveToPrefs();
            SyncMainMenuOnly();
            OnAudioSettingsChanged?.Invoke(_masterVolume, _isMuted);
        }

        private void HandlePauseMuteChanged(bool muted)
        {
            if (_isSyncing)
            {
                return;
            }

            _isMuted = muted;
            SaveToPrefs();
            SyncMainMenuOnly();
            OnAudioSettingsChanged?.Invoke(_masterVolume, _isMuted);
        }

        private void HandleMainMenuMuteToggled(bool muted)
        {
            if (_isSyncing)
            {
                return;
            }

            SetMuted(muted);
        }

        private void SyncMainMenuOnly()
        {
            _isSyncing = true;
            try
            {
                if (mainMenuUI != null)
                {
                    mainMenuUI.SetMuteState(_isMuted);
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private void ResolveTargetsIfMissing()
        {
            if (mainMenuUI == null)
            {
                mainMenuUI = GetComponent<MainMenuUI>();
            }

            if (pauseMenuUI == null)
            {
                pauseMenuUI = GetComponent<PauseMenuUI>();
            }
        }

        private void SubscribeTargets()
        {
            if (pauseMenuUI != null)
            {
                pauseMenuUI.OnVolumeChanged += HandlePauseVolumeChanged;
                pauseMenuUI.OnMuteChanged += HandlePauseMuteChanged;
            }

            if (mainMenuUI != null)
            {
                mainMenuUI.OnMuteToggled += HandleMainMenuMuteToggled;
            }
        }

        private void UnsubscribeTargets()
        {
            if (pauseMenuUI != null)
            {
                pauseMenuUI.OnVolumeChanged -= HandlePauseVolumeChanged;
                pauseMenuUI.OnMuteChanged -= HandlePauseMuteChanged;
            }

            if (mainMenuUI != null)
            {
                mainMenuUI.OnMuteToggled -= HandleMainMenuMuteToggled;
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/AC: Set Volume 0.4")]
        private void DebugSetVolume04()
        {
            SetMasterVolume(0.4f);
            Debug.Log($"[AudioVolumeController] Saved MasterVolume={_masterVolume:0.00} Muted={_isMuted}", this);
        }

        [ContextMenu("Test/Reset Default (0.8)")]
        private void DebugResetDefault()
        {
            ResetToDefaults();
            Debug.Log($"[AudioVolumeController] Reset MasterVolume={_masterVolume:0.00} Muted={_isMuted}", this);
        }

        [ContextMenu("Test/Log Current Audio Prefs")]
        private void DebugLogPrefs()
        {
            float savedVol = PlayerPrefs.GetFloat(MasterVolumePrefKey, defaultVolume);
            int savedMute = PlayerPrefs.GetInt(IsMutedPrefKey, 0);
            Debug.Log($"[AudioVolumeController] PlayerPrefs Volume={savedVol:0.00}, Muted={savedMute}, AudioListener.volume={AudioListener.volume:0.00}", this);
        }
#endif
    }
}
