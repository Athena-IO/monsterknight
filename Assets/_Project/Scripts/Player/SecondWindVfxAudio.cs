using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Plays synchronized visual shockwave ring + revive audio when Second Wind completes.
    /// Strictly disabled during PvP (only triggers when SecondWindRespawn.IsWavePhaseActive is true).
    /// Zero leaked materials: uses a single shared LineRenderer material and auto-destroys spawned objects.
    /// </summary>
    public class SecondWindVfxAudio : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SecondWindRespawn secondWind;
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Assign MainAudioMixer/SFX so revive audio respects SfxVolume and MasterVolume.")]
        [SerializeField] private AudioMixerGroup outputMixerGroup;
        [Tooltip("Used to suppress local 2D revive audio on disabled remote opponent instances.")]
        [SerializeField] private Camera localPlayerCamera;

        [Header("Audio")]
        [Tooltip("Assign Assets/_Project/Audio/Generated_SFX/sfx_second_wind_revive.wav")]
        [SerializeField] private AudioClip reviveClip;
        [Range(0f, 1.5f)] [SerializeField] private float reviveVolume = 0.9f;

        [Header("Shockwave Ring VFX")]
        [SerializeField] private Color waveStartColor = new Color(0.267f, 1f, 0.102f, 0.95f); // #44FF1A Monster Green
        [SerializeField] private Color waveEndColor = new Color(0.85f, 0.95f, 1f, 0f);       // Silver-white fade
        [Min(0.15f)] [SerializeField] private float waveDuration = 0.45f;
        [Min(0.02f)] [SerializeField] private float waveLineWidth = 0.22f;
        [Range(16, 96)] [SerializeField] private int ringSegments = 48;
        [SerializeField] private float ringHeightOffset = 0.12f;

        [Header("Optional Extra Particle Prefab")]
        [SerializeField] private GameObject optionalVfxPrefab;
        [Min(0.2f)] [SerializeField] private float vfxLifetime = 2f;

        private static Material _sharedRingMaterial;
        private static int _activeInstanceCount;
        private GameObject _activeRingObject;
        private Coroutine _ringCoroutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticResources()
        {
            _activeInstanceCount = 0;
            if (_sharedRingMaterial != null)
            {
                DestroyImmediate(_sharedRingMaterial);
                _sharedRingMaterial = null;
            }
        }

        /// <summary>
        /// Assigns the AudioMixerGroup (MainAudioMixer/SFX) at runtime or from tooling.
        /// </summary>
        public void SetMixerGroup(AudioMixerGroup group)
        {
            outputMixerGroup = group;
            ApplyMixerGroup();
        }

        private void Awake()
        {
            _activeInstanceCount++;
            ResolveReferences();
            ApplyMixerGroup();
        }

        private void OnDestroy()
        {
            CleanupActiveRing();
            _activeInstanceCount = Mathf.Max(0, _activeInstanceCount - 1);
            if (_activeInstanceCount == 0 && _sharedRingMaterial != null)
            {
                Destroy(_sharedRingMaterial);
                _sharedRingMaterial = null;
            }
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (secondWind != null)
            {
                secondWind.OnRespawnCompleted += HandleRespawnCompleted;
            }
        }

        private void OnDisable()
        {
            if (secondWind != null)
            {
                secondWind.OnRespawnCompleted -= HandleRespawnCompleted;
            }

            CleanupActiveRing();
        }

        private void HandleRespawnCompleted()
        {
            // Safety guard: never fire during PvP even if invoked manually.
            if (secondWind == null || !secondWind.IsWavePhaseActive)
            {
                return;
            }

            TriggerFeedback();
        }

        private void TriggerFeedback()
        {
            float targetRadius = secondWind != null ? secondWind.PushbackRadius : 5f;
            PlayReviveAudio();
            SpawnOptionalVfx();
            StartShockwaveRing(targetRadius);
        }

        private void PlayReviveAudio()
        {
            if (reviveClip == null)
            {
                return;
            }

            if (localPlayerCamera != null && !localPlayerCamera.gameObject.activeInHierarchy)
            {
                return;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                    audioSource.playOnAwake = false;
                    audioSource.spatialBlend = 0f;
                }
            }

            ApplyMixerGroup();
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(reviveClip, Mathf.Clamp01(reviveVolume));
        }

        private void SpawnOptionalVfx()
        {
            if (optionalVfxPrefab == null)
            {
                return;
            }

            GameObject instance = Instantiate(optionalVfxPrefab, transform.position, Quaternion.identity);
            Destroy(instance, vfxLifetime);
        }

        private void StartShockwaveRing(float maxRadius)
        {
            CleanupActiveRing();
            _ringCoroutine = StartCoroutine(AnimateRingRoutine(transform.position, maxRadius));
        }

        private IEnumerator AnimateRingRoutine(Vector3 origin, float maxRadius)
        {
            _activeRingObject = new GameObject("SecondWind_ShockwaveRing");
            _activeRingObject.transform.position = origin + Vector3.up * ringHeightOffset;

            LineRenderer line = _activeRingObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = ringSegments;
            line.startWidth = waveLineWidth;
            line.endWidth = waveLineWidth;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            Material sharedMat = GetSharedRingMaterial();
            if (sharedMat != null)
            {
                line.sharedMaterial = sharedMat;
            }

            float elapsed = 0f;
            while (elapsed < waveDuration && _activeRingObject != null)
            {
                float t = Mathf.Clamp01(elapsed / waveDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f); // Ease-out punchy expansion
                float radius = Mathf.Lerp(0.35f, maxRadius, eased);
                float width = Mathf.Lerp(waveLineWidth, 0.02f, t);
                Color color = Color.Lerp(waveStartColor, waveEndColor, t);

                line.startWidth = width;
                line.endWidth = width;
                line.startColor = color;
                line.endColor = color;

                for (int i = 0; i < ringSegments; i++)
                {
                    float angle = (i / (float)ringSegments) * Mathf.PI * 2f;
                    line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            CleanupActiveRing();
        }

        private void CleanupActiveRing()
        {
            if (_ringCoroutine != null)
            {
                StopCoroutine(_ringCoroutine);
                _ringCoroutine = null;
            }

            if (_activeRingObject != null)
            {
                Destroy(_activeRingObject);
                _activeRingObject = null;
            }
        }

        private static Material GetSharedRingMaterial()
        {
            if (_sharedRingMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                }
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                if (shader != null)
                {
                    _sharedRingMaterial = new Material(shader)
                    {
                        name = "Mat_SecondWindRing_Shared",
                        hideFlags = HideFlags.HideAndDontSave
                    };
                }
            }

            return _sharedRingMaterial;
        }

        private void ApplyMixerGroup()
        {
            if (audioSource != null && outputMixerGroup != null)
            {
                audioSource.outputAudioMixerGroup = outputMixerGroup;
            }
        }

        private void ResolveReferences()
        {
            if (secondWind == null)
            {
                secondWind = GetComponent<SecondWindRespawn>();
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (localPlayerCamera == null)
            {
                localPlayerCamera = GetComponentInChildren<Camera>(true);
            }
        }

        [ContextMenu("Debug: Test Second Wind Wave & SFX")]
        private void DebugTestSecondWindWaveAndSfx()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[SecondWindVfxAudio] Enter Play Mode to test the shockwave ring and SFX.");
                return;
            }

            TriggerFeedback();
        }
    }
}
