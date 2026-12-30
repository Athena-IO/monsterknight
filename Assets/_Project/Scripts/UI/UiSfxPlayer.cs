using UnityEngine;
using UnityEngine.Audio;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Centralized 2D UI sound-effect player with optional AudioMixer/SFX routing,
    /// subtle pitch variation for repetitive clicks, and duplicate-safe scene persistence.
    /// </summary>
    public class UiSfxPlayer : MonoBehaviour
    {
        public static UiSfxPlayer Instance { get; private set; }

        [Header("UI Clips (Kenney CC0)")]
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private AudioClip hoverClip;
        [SerializeField] private AudioClip cardPickClip;
        [SerializeField] private AudioClip shopBuyClip;
        [SerializeField] private AudioClip errorBuzzClip;
        [SerializeField] private AudioClip countdownTickClip;
        [SerializeField] private AudioClip fightHornClip;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip defeatClip;
        [SerializeField] private AudioClip drawClip;

        [Header("Mixer & Levels")]
        [SerializeField] private AudioMixerGroup sfxMixerGroup;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
        [SerializeField, Range(0f, 0.2f)] private float clickPitchJitter = 0.05f;
        [SerializeField] private bool persistAcrossScenes = true;

        private AudioSource _jitterSource;
        private AudioSource _cleanSource;
        private float _volumeScale = 1f;

        public float VolumeScale => _volumeScale;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (persistAcrossScenes)
            {
                if (transform.parent != null)
                {
                    transform.SetParent(null, true);
                }
                DontDestroyOnLoad(gameObject);
            }

            EnsureAudioSources();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Routes UI SFX output to the specified AudioMixerGroup (e.g. MainAudioMixer/SFX).
        /// </summary>
        public void SetMixerGroup(AudioMixerGroup group)
        {
            sfxMixerGroup = group;
            if (_jitterSource != null) _jitterSource.outputAudioMixerGroup = group;
            if (_cleanSource != null) _cleanSource.outputAudioMixerGroup = group;
        }

        /// <summary>
        /// Applies an external linear multiplier (used as fallback by AudioVolumeController when no AudioMixer is bound).
        /// </summary>
        public void SetVolumeScale(float scale)
        {
            _volumeScale = Mathf.Clamp01(scale);
        }

        public void PlayClick() => PlayWithJitter(clickClip, 0.75f);
        public void PlayHover() => PlayWithJitter(hoverClip, 0.45f);
        public void PlayCardPick() => PlayClean(cardPickClip, 0.9f);
        public void PlayShopBuy() => PlayClean(shopBuyClip, 0.9f);
        public void PlayErrorBuzz() => PlayClean(errorBuzzClip, 1f, boostPunch: true);
        public void PlayCountdownTick() => PlayClean(countdownTickClip, 1f, boostPunch: true);
        public void PlayFightHorn() => PlayClean(fightHornClip, 1f, boostPunch: true);
        public void PlayVictory() => PlayClean(victoryClip, 0.95f);
        public void PlayDefeat() => PlayClean(defeatClip, 0.9f);
        public void PlayDraw() => PlayClean(drawClip != null ? drawClip : countdownTickClip, 0.9f);

        private void PlayWithJitter(AudioClip clip, float volumeScale)
        {
            if (clip == null)
            {
                return;
            }

            EnsureAudioSources();
            _jitterSource.pitch = 1f + Random.Range(-clickPitchJitter, clickPitchJitter);
            _jitterSource.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * _volumeScale * volumeScale));
        }

        private void PlayClean(AudioClip clip, float volumeScale, bool boostPunch = false)
        {
            if (clip == null)
            {
                return;
            }

            EnsureAudioSources();
            _cleanSource.pitch = 1f;
            float vol = Mathf.Clamp01(sfxVolume * _volumeScale * volumeScale);
            _cleanSource.PlayOneShot(clip, vol);
            if (boostPunch)
            {
                _cleanSource.PlayOneShot(clip, vol * 0.65f);
            }
        }

        private void EnsureAudioSources()
        {
            if (_jitterSource != null && _cleanSource != null)
            {
                return;
            }

            AudioSource[] existing = GetComponents<AudioSource>();
            _jitterSource = existing.Length >= 1 ? existing[0] : gameObject.AddComponent<AudioSource>();
            _cleanSource = existing.Length >= 2 ? existing[1] : gameObject.AddComponent<AudioSource>();

            ConfigureSource(_jitterSource);
            ConfigureSource(_cleanSource);
        }

        private void ConfigureSource(AudioSource src)
        {
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            src.volume = 1f;
            src.outputAudioMixerGroup = sfxMixerGroup;
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Play Click")] private void DebugClick() => PlayClick();
        [ContextMenu("Test/Play Shop Buy")] private void DebugBuy() => PlayShopBuy();
        [ContextMenu("Test/Play Error Buzz")] private void DebugError() => PlayErrorBuzz();
        [ContextMenu("Test/Play Fight Horn")] private void DebugFight() => PlayFightHorn();
        [ContextMenu("Test/Play Victory")] private void DebugVictory() => PlayVictory();
#endif
    }
}
