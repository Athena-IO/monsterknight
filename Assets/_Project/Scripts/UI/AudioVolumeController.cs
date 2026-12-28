using System;
using UnityEngine;
using UnityEngine.Audio;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Persists MasterVolume, SfxVolume, MusicVolume, and IsMuted in PlayerPrefs,
    /// routes logarithmic dB values to MainAudioMixer (when assigned) with safe AudioListener fallback,
    /// and keeps MainMenuUI and PauseMenuUI synchronized across runs.
    /// </summary>
    public class AudioVolumeController : MonoBehaviour
    {
        public const string MasterVolumePrefKey = "MonsterKnight_MasterVolume";
        public const string SfxVolumePrefKey = "MonsterKnight_SfxVolume";
        public const string MusicVolumePrefKey = "MonsterKnight_MusicVolume";
        public const string IsMutedPrefKey = "MonsterKnight_IsMuted";

        public const float MinLinearVolume = 0.0001f;

        [Header("Targets")]
        [SerializeField] private MainMenuUI mainMenuUI;
        [SerializeField] private PauseMenuUI pauseMenuUI;

        [Header("AudioMixer (Optional until AM-P4-T13)")]
        [SerializeField] private AudioMixer mainAudioMixer;
        [SerializeField] private string masterVolumeParam = "MasterVolume";
        [SerializeField] private string sfxVolumeParam = "SfxVolume";
        [SerializeField] private string musicVolumeParam = "MusicVolume";
        [SerializeField] private bool autoRoutePlayersWhenMixerAssigned = true;

        [Header("Defaults")]
        [SerializeField, Range(0.05f, 1f)] private float defaultVolume = 0.8f;
        [SerializeField, Range(0.05f, 1f)] private float defaultSfxVolume = 1f;
        [SerializeField, Range(0.05f, 1f)] private float defaultMusicVolume = 1f;

        public float MasterVolume => _masterVolume;
        public float SfxVolume => _sfxVolume;
        public float MusicVolume => _musicVolume;
        public bool IsMuted => _isMuted;
        public float EffectiveVolume => _isMuted ? 0f : _masterVolume;
        public float EffectiveSfxVolume => _isMuted ? 0f : _sfxVolume;
        public float EffectiveMusicVolume => _isMuted ? 0f : _musicVolume;
        public bool HasMixerBound => mainAudioMixer != null;
        public AudioMixer MainAudioMixer => mainAudioMixer;

        public event Action<float, bool> OnAudioSettingsChanged;
        public event Action<float, float, float, bool> OnChannelVolumesChanged;

        private float _masterVolume = 0.8f;
        private float _sfxVolume = 1f;
        private float _musicVolume = 1f;
        private bool _isMuted;
        private bool _isSyncing;

        /// <summary>
        /// Converts linear [0..1] volume to logarithmic decibels: 20 * log10(max(0.0001, v)).
        /// </summary>
        public static float LinearToDecibels(float linearVolume)
        {
            return 20f * Mathf.Log10(Mathf.Max(MinLinearVolume, Mathf.Clamp01(linearVolume)));
        }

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

        public void SetMainAudioMixer(AudioMixer mixer)
        {
            mainAudioMixer = mixer;
            ApplyAudioOutput();
        }

        public void SetMasterVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (clamped > MinLinearVolume)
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
            NotifyChanged();
        }

        public void SetSfxVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (clamped > MinLinearVolume)
            {
                _sfxVolume = clamped;
            }

            SaveToPrefs();
            ApplyAudioOutput();
            NotifyChanged();
        }

        public void SetMusicVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (clamped > MinLinearVolume)
            {
                _musicVolume = clamped;
            }

            SaveToPrefs();
            ApplyAudioOutput();
            NotifyChanged();
        }

        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            if (!_isMuted && _masterVolume <= MinLinearVolume)
            {
                _masterVolume = defaultVolume;
            }

            SaveToPrefs();
            ApplyToEngineAndTargets();
            NotifyChanged();
        }

        public void ResetToDefaults()
        {
            _masterVolume = Mathf.Clamp01(defaultVolume);
            _sfxVolume = Mathf.Clamp01(defaultSfxVolume);
            _musicVolume = Mathf.Clamp01(defaultMusicVolume);
            _isMuted = false;
            SaveToPrefs();
            ApplyToEngineAndTargets();
            NotifyChanged();
        }

        private void LoadFromPrefs()
        {
            float loadedMaster = PlayerPrefs.GetFloat(MasterVolumePrefKey, defaultVolume);
            _masterVolume = loadedMaster > MinLinearVolume ? Mathf.Clamp01(loadedMaster) : Mathf.Clamp01(defaultVolume);

            float loadedSfx = PlayerPrefs.GetFloat(SfxVolumePrefKey, defaultSfxVolume);
            _sfxVolume = loadedSfx > MinLinearVolume ? Mathf.Clamp01(loadedSfx) : Mathf.Clamp01(defaultSfxVolume);

            float loadedMusic = PlayerPrefs.GetFloat(MusicVolumePrefKey, defaultMusicVolume);
            _musicVolume = loadedMusic > MinLinearVolume ? Mathf.Clamp01(loadedMusic) : Mathf.Clamp01(defaultMusicVolume);

            _isMuted = PlayerPrefs.GetInt(IsMutedPrefKey, 0) == 1;
        }

        private void SaveToPrefs()
        {
            PlayerPrefs.SetFloat(MasterVolumePrefKey, _masterVolume);
            PlayerPrefs.SetFloat(SfxVolumePrefKey, _sfxVolume);
            PlayerPrefs.SetFloat(MusicVolumePrefKey, _musicVolume);
            PlayerPrefs.SetInt(IsMutedPrefKey, _isMuted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ApplyToEngineAndTargets()
        {
            _isSyncing = true;
            try
            {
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

                // Enforce after UI target updates so PauseMenuUI's AudioListener side-effect never overrides mixer routing.
                ApplyAudioOutput();
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private void ApplyAudioOutput()
        {
            AudioListener.pause = false;

            if (mainAudioMixer != null)
            {
                if (autoRoutePlayersWhenMixerAssigned)
                {
                    TryRoutePlayersToMixer();
                }

                bool masterRouted = TrySetMixerDecibels(masterVolumeParam, EffectiveVolume);
                TrySetMixerDecibels(sfxVolumeParam, EffectiveSfxVolume);
                TrySetMixerDecibels(musicVolumeParam, EffectiveMusicVolume);

                // When MasterVolume is controlled by MainAudioMixer, keep AudioListener at 1 to avoid double attenuation.
                AudioListener.volume = masterRouted ? 1f : EffectiveVolume;
                MusicManager.Instance?.SetVolumeScale(1f);
                UiSfxPlayer.Instance?.SetVolumeScale(1f);
                return;
            }

            AudioListener.volume = EffectiveVolume;
            MusicManager.Instance?.SetVolumeScale(_isMuted ? 0f : _musicVolume);
            UiSfxPlayer.Instance?.SetVolumeScale(_isMuted ? 0f : _sfxVolume);
        }

        private bool TrySetMixerDecibels(string parameterName, float linearValue)
        {
            if (mainAudioMixer == null || string.IsNullOrEmpty(parameterName))
            {
                return false;
            }

            return mainAudioMixer.SetFloat(parameterName, LinearToDecibels(linearValue));
        }

        private void TryRoutePlayersToMixer()
        {
            if (mainAudioMixer == null)
            {
                return;
            }

            if (MusicManager.Instance != null)
            {
                AudioMixerGroup[] musicGroups = mainAudioMixer.FindMatchingGroups("Music");
                if (musicGroups != null && musicGroups.Length > 0)
                {
                    MusicManager.Instance.SetMixerGroup(musicGroups[0]);
                }
            }

            if (UiSfxPlayer.Instance != null)
            {
                AudioMixerGroup[] sfxGroups = mainAudioMixer.FindMatchingGroups("SFX");
                if (sfxGroups != null && sfxGroups.Length > 0)
                {
                    UiSfxPlayer.Instance.SetMixerGroup(sfxGroups[0]);
                }
            }
        }

        private void HandlePauseVolumeChanged(float volume)
        {
            if (_isSyncing)
            {
                return;
            }

            float clamped = Mathf.Clamp01(volume);
            if (_isMuted && clamped <= MinLinearVolume)
            {
                // Ignore the 0f notification emitted while Mute toggled on; keep saved _masterVolume intact.
                ApplyAudioOutput();
                return;
            }

            if (clamped > MinLinearVolume)
            {
                _masterVolume = clamped;
                _isMuted = false;
            }
            else
            {
                _isMuted = true;
            }

            SaveToPrefs();
            ApplyAudioOutput();
            SyncMainMenuOnly();
            NotifyChanged();
        }

        private void HandlePauseMuteChanged(bool muted)
        {
            if (_isSyncing)
            {
                return;
            }

            _isMuted = muted;
            SaveToPrefs();
            ApplyAudioOutput();
            SyncMainMenuOnly();
            NotifyChanged();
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

        private void NotifyChanged()
        {
            OnAudioSettingsChanged?.Invoke(_masterVolume, _isMuted);
            OnChannelVolumesChanged?.Invoke(_masterVolume, _sfxVolume, _musicVolume, _isMuted);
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
            Debug.Log($"[AudioVolumeController] Saved Master={_masterVolume:0.00} ({LinearToDecibels(_masterVolume):0.0} dB) | Muted={_isMuted}", this);
        }

        [ContextMenu("Test/AC: Mute & Unmute Roundtrip")]
        private void DebugMuteRoundtrip()
        {
            float before = _masterVolume;
            SetMuted(true);
            float duringMuteDb = LinearToDecibels(EffectiveVolume);
            SetMuted(false);
            Debug.Log($"[AudioVolumeController] MuteRoundtrip: before={before:0.00}, mutedDb={duringMuteDb:0.0}dB, after={_masterVolume:0.00} ({LinearToDecibels(EffectiveVolume):0.0}dB)", this);
        }

        [ContextMenu("Test/Set SFX 0.5 & Music 0.3")]
        private void DebugSetChannelMix()
        {
            SetSfxVolume(0.5f);
            SetMusicVolume(0.3f);
            Debug.Log($"[AudioVolumeController] Channels: Master={_masterVolume:0.00}, SFX={_sfxVolume:0.00} ({LinearToDecibels(EffectiveSfxVolume):0.0}dB), Music={_musicVolume:0.00} ({LinearToDecibels(EffectiveMusicVolume):0.0}dB)", this);
        }

        [ContextMenu("Test/Reset Default (0.8)")]
        private void DebugResetDefault()
        {
            ResetToDefaults();
            Debug.Log($"[AudioVolumeController] Reset Master={_masterVolume:0.00}, SFX={_sfxVolume:0.00}, Music={_musicVolume:0.00}, Muted={_isMuted}", this);
        }

        [ContextMenu("Test/Log Mixer Decibels (dB)")]
        private void DebugLogPrefs()
        {
            float savedMaster = PlayerPrefs.GetFloat(MasterVolumePrefKey, defaultVolume);
            float savedSfx = PlayerPrefs.GetFloat(SfxVolumePrefKey, defaultSfxVolume);
            float savedMusic = PlayerPrefs.GetFloat(MusicVolumePrefKey, defaultMusicVolume);
            int savedMute = PlayerPrefs.GetInt(IsMutedPrefKey, 0);
            Debug.Log(
                $"[AudioVolumeController] MixerBound={HasMixerBound} | Muted={savedMute} | " +
                $"Master={savedMaster:0.00} ({LinearToDecibels(savedMute == 1 ? 0f : savedMaster):0.0} dB) | " +
                $"SFX={savedSfx:0.00} ({LinearToDecibels(savedMute == 1 ? 0f : savedSfx):0.0} dB) | " +
                $"Music={savedMusic:0.00} ({LinearToDecibels(savedMute == 1 ? 0f : savedMusic):0.0} dB) | " +
                $"AudioListener={AudioListener.volume:0.00}",
                this);
        }
#endif
    }
}
