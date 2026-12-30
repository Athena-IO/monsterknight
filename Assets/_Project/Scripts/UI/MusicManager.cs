using System.Collections;
using MonsterKnight.Match;
using MonsterKnight.Network;
using UnityEngine;
using UnityEngine.Audio;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Manages looping background music across MatchPhase transitions with smooth crossfading (~0.8s),
    /// optional AudioMixer routing, and duplicate-safe persistence across Rematch/scene reloads.
    /// </summary>
    public class MusicManager : MonoBehaviour
    {
        public static MusicManager Instance { get; private set; }

        [Header("Audio Clips (CC0 Loopable)")]
        [SerializeField] private AudioClip lobbyClip;
        [SerializeField] private AudioClip wavesClip;
        [SerializeField] private AudioClip pvpBossClip;
        [SerializeField] private AudioClip matchOverClip;

        [Header("Mixer Routing (Optional until AM-P4-T13)")]
        [SerializeField] private AudioMixerGroup musicMixerGroup;

        [Header("Crossfade & Volume")]
        [Tooltip("When TRUE (recommended), immediately stops the old track before starting the new track so Menu and Game music NEVER overlap!")]
        [SerializeField] private bool hardCutOnTrackChange = true;
        [SerializeField, Min(0.05f)] private float crossfadeDuration = 0.8f;
        [SerializeField, Range(0f, 1f)] private float lobbyVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] private float shopVolume = 0.28f;
        [SerializeField, Range(0f, 1f)] private float wavesVolume = 0.52f;
        [SerializeField, Range(0f, 1f)] private float countdownVolume = 0.36f;
        [SerializeField, Range(0f, 1f)] private float pvpVolume = 0.62f;
        [SerializeField, Range(0f, 1f)] private float matchOverVolume = 0.32f;

        [Header("Lifecycle & Auto-Bind")]
        [SerializeField] private bool persistAcrossScenes = true;
        [SerializeField] private bool autoBindNetworkMatchManager = true;
        [SerializeField] private bool playOnStartWhenUnbound = true;
        [SerializeField] private MatchPhase defaultUnboundPhase = MatchPhase.Waves;

        public MatchPhase CurrentMusicPhase { get; private set; } = MatchPhase.Lobby;

        private AudioSource _sourceA;
        private AudioSource _sourceB;
        private AudioSource _activeSource;
        private Coroutine _fadeRoutine;
        private NetworkMatchManager _boundMatchManager;
        private float _volumeScale = 1f;
        private float _lastBaseVolume = 0.5f;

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

            InitializeAudioSources();
        }

        private void OnEnable()
        {
            TryAutoBindNetworkMatchManager();
        }

        private void Start()
        {
            TryAutoBindNetworkMatchManager();

            if (_boundMatchManager == null && playOnStartWhenUnbound &&
                (_activeSource == null || !_activeSource.isPlaying))
            {
                ApplyMatchPhase(defaultUnboundPhase);
            }
        }

        private void Update()
        {
            if (autoBindNetworkMatchManager && _boundMatchManager == null && NetworkMatchManager.Instance != null)
            {
                BindNetworkMatchManager(NetworkMatchManager.Instance);
            }
        }

        private void OnDisable()
        {
            UnbindNetworkMatchManager();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            StopFadeRoutine();
            UnbindNetworkMatchManager();
        }

        /// <summary>
        /// Subscribes to <see cref="NetworkMatchManager.OnPhaseChanged"/> and immediately syncs to its current phase.
        /// </summary>
        public void BindNetworkMatchManager(NetworkMatchManager matchManager)
        {
            if (_boundMatchManager == matchManager)
            {
                return;
            }

            UnbindNetworkMatchManager();
            _boundMatchManager = matchManager;

            if (_boundMatchManager != null)
            {
                _boundMatchManager.OnPhaseChanged += ApplyMatchPhase;
                ApplyMatchPhase(_boundMatchManager.CurrentPhase.Value);
            }
        }

        /// <summary>
        /// Assigns the AudioMixer Music group at runtime (e.g. from MainAudioMixer in KM-P4-T15 / SYNC-P4).
        /// </summary>
        public void SetMixerGroup(AudioMixerGroup group)
        {
            musicMixerGroup = group;
            if (_sourceA != null) _sourceA.outputAudioMixerGroup = group;
            if (_sourceB != null) _sourceB.outputAudioMixerGroup = group;
        }

        /// <summary>
        /// Applies an external linear multiplier (used as fallback by AudioVolumeController when no AudioMixer is bound).
        /// </summary>
        public void SetVolumeScale(float scale)
        {
            _volumeScale = Mathf.Clamp01(scale);
            if (_fadeRoutine == null && _activeSource != null && _activeSource.isPlaying)
            {
                _activeSource.volume = Mathf.Clamp01(_lastBaseVolume * _volumeScale);
            }
        }

        /// <summary>
        /// Crossfades smoothly to the music track and volume associated with <paramref name="phase"/>.
        /// </summary>
        public void ApplyMatchPhase(MatchPhase phase)
        {
            CurrentMusicPhase = phase;
            ResolveTrackForPhase(phase, out AudioClip targetClip, out float targetVolume);

            if (targetClip == null)
            {
                return;
            }

            PlayClipWithCrossfade(targetClip, targetVolume);
        }

        /// <summary>
        /// Smoothly crossfades to <paramref name="clip"/> (or adjusts volume if already playing).
        /// </summary>
        public void PlayClipWithCrossfade(AudioClip clip, float targetVolume)
        {
            if (clip == null)
            {
                return;
            }

            EnsureAudioSources();
            _lastBaseVolume = Mathf.Clamp01(targetVolume);
            float scaledTarget = Mathf.Clamp01(_lastBaseVolume * _volumeScale);

            if (_activeSource != null && _activeSource.isPlaying && _activeSource.clip == clip)
            {
                StopAllOtherSources(_activeSource);
                if (hardCutOnTrackChange)
                {
                    StopFadeRoutine();
                    _activeSource.volume = scaledTarget;
                }
                else
                {
                    StartFadeRoutine(AdjustActiveVolumeRoutine(_activeSource, scaledTarget));
                }
                return;
            }

            if (hardCutOnTrackChange)
            {
                // Hard separation: stop EVERY music source cleanly before playing the new phase's track!
                StopFadeRoutine();
                AudioSource[] all = GetComponents<AudioSource>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null)
                    {
                        all[i].Stop();
                        all[i].volume = 0f;
                    }
                }

                _sourceA.clip = clip;
                _sourceA.loop = true;
                _sourceA.volume = scaledTarget;
                _sourceA.outputAudioMixerGroup = musicMixerGroup;
                _sourceA.Play();
                _activeSource = _sourceA;
                return;
            }

            AudioSource incoming = _activeSource == _sourceA ? _sourceB : _sourceA;
            AudioSource outgoing = _activeSource;
            StopAllOtherSources(incoming, outgoing);

            incoming.clip = clip;
            incoming.loop = true;
            incoming.volume = 0f;
            incoming.outputAudioMixerGroup = musicMixerGroup;
            incoming.Play();

            _activeSource = incoming;
            StartFadeRoutine(CrossfadeRoutine(outgoing, incoming));
        }

        private void ResolveTrackForPhase(MatchPhase phase, out AudioClip clip, out float volume)
        {
            switch (phase)
            {
                case MatchPhase.Lobby:
                    clip = lobbyClip != null ? lobbyClip : wavesClip;
                    volume = lobbyVolume;
                    break;

                case MatchPhase.Shop:
                case MatchPhase.WaitingForOpponent:
                    clip = lobbyClip != null ? lobbyClip : wavesClip;
                    volume = shopVolume;
                    break;

                case MatchPhase.Waves:
                    clip = wavesClip != null ? wavesClip : lobbyClip;
                    volume = wavesVolume;
                    break;

                case MatchPhase.DuelCountdown:
                    clip = pvpBossClip != null ? pvpBossClip : wavesClip;
                    volume = countdownVolume;
                    break;

                case MatchPhase.PvP:
                    clip = pvpBossClip != null ? pvpBossClip : wavesClip;
                    volume = pvpVolume;
                    break;

                case MatchPhase.MatchOver:
                    clip = matchOverClip != null ? matchOverClip : (lobbyClip != null ? lobbyClip : wavesClip);
                    volume = matchOverVolume;
                    break;

                default:
                    clip = lobbyClip;
                    volume = lobbyVolume;
                    break;
            }
        }

        private IEnumerator CrossfadeRoutine(AudioSource outgoing, AudioSource incoming)
        {
            float duration = Mathf.Max(0.05f, crossfadeDuration);
            float startOutgoingVol = outgoing != null && outgoing.isPlaying ? outgoing.volume : 0f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scaledTarget = Mathf.Clamp01(_lastBaseVolume * _volumeScale);

                if (incoming != null)
                {
                    incoming.volume = Mathf.Lerp(0f, scaledTarget, t);
                }

                if (outgoing != null && outgoing.isPlaying)
                {
                    outgoing.volume = Mathf.Lerp(startOutgoingVol, 0f, t);
                }

                yield return null;
            }

            if (incoming != null)
            {
                incoming.volume = Mathf.Clamp01(_lastBaseVolume * _volumeScale);
            }

            if (outgoing != null)
            {
                outgoing.volume = 0f;
                outgoing.Stop();
            }

            _fadeRoutine = null;
        }

        private IEnumerator AdjustActiveVolumeRoutine(AudioSource source, float targetVolume)
        {
            if (source == null)
            {
                yield break;
            }

            float duration = Mathf.Max(0.05f, crossfadeDuration * 0.6f);
            float startVol = source.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                source.volume = Mathf.Lerp(startVol, targetVolume, t);
                yield return null;
            }

            source.volume = targetVolume;
            _fadeRoutine = null;
        }

        private void StopAllOtherSources(AudioSource keepA, AudioSource keepB = null)
        {
            AudioSource[] all = GetComponents<AudioSource>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i] != keepA && all[i] != keepB)
                {
                    all[i].Stop();
                    all[i].volume = 0f;
                }
            }
        }

        private void StartFadeRoutine(IEnumerator routine)
        {
            StopFadeRoutine();
            _fadeRoutine = StartCoroutine(routine);
        }

        private void StopFadeRoutine()
        {
            if (_fadeRoutine != null)
            {
                StopCoroutine(_fadeRoutine);
                _fadeRoutine = null;
            }
        }

        private void InitializeAudioSources()
        {
            AudioSource[] existing = GetComponents<AudioSource>();
            _sourceA = existing.Length >= 1 ? existing[0] : gameObject.AddComponent<AudioSource>();
            _sourceB = existing.Length >= 2 ? existing[1] : gameObject.AddComponent<AudioSource>();

            ConfigureSource(_sourceA);
            ConfigureSource(_sourceB);
            _activeSource = _sourceA;
        }

        private void EnsureAudioSources()
        {
            if (_sourceA == null || _sourceB == null)
            {
                InitializeAudioSources();
            }
        }

        private void ConfigureSource(AudioSource src)
        {
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.outputAudioMixerGroup = musicMixerGroup;
        }

        private void TryAutoBindNetworkMatchManager()
        {
            if (autoBindNetworkMatchManager && _boundMatchManager == null && NetworkMatchManager.Instance != null)
            {
                BindNetworkMatchManager(NetworkMatchManager.Instance);
            }
        }

        private void UnbindNetworkMatchManager()
        {
            if (_boundMatchManager != null)
            {
                _boundMatchManager.OnPhaseChanged -= ApplyMatchPhase;
                _boundMatchManager = null;
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/AC: Phase -> Lobby")]
        private void DebugLobbyPhase() => ApplyMatchPhase(MatchPhase.Lobby);

        [ContextMenu("Test/AC: Phase -> Waves")]
        private void DebugWavesPhase() => ApplyMatchPhase(MatchPhase.Waves);

        [ContextMenu("Test/AC: Phase -> Shop")]
        private void DebugShopPhase() => ApplyMatchPhase(MatchPhase.Shop);

        [ContextMenu("Test/AC: Phase -> PvP Boss")]
        private void DebugPvPPhase() => ApplyMatchPhase(MatchPhase.PvP);

        [ContextMenu("Test/AC: Phase -> MatchOver")]
        private void DebugMatchOverPhase() => ApplyMatchPhase(MatchPhase.MatchOver);
#endif
    }
}
