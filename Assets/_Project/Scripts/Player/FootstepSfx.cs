using UnityEngine;
using UnityEngine.Audio;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Distance-based grounded stone footstep SFX for first-person movement.
    /// Mutes automatically while airborne, in UI mode, dashing, teleporting, or on remote opponents.
    /// Route audioSource.outputAudioMixerGroup to MainAudioMixer/SFX in AM-P4-T13.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FootstepSfx : MonoBehaviour
    {
        [Header("Audio Output")]
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Assign MainAudioMixer/SFX so footsteps respect SfxVolume and MasterVolume.")]
        [SerializeField] private AudioMixerGroup outputMixerGroup;
        [SerializeField] private AudioClip[] footstepClips;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.35f;
        [Range(0f, 0.2f)] [SerializeField] private float pitchVariation = 0.07f;

        [Header("Timing & Safety")]
        [Tooltip("Horizontal meters walked between each footstep (~2.0m => ~3 steps/sec at 6 m/s).")]
        [Min(0.4f)] [SerializeField] private float stepDistance = 2.0f;
        [Tooltip("Single-frame displacements above this distance are treated as teleports and do not play a step.")]
        [Min(1f)] [SerializeField] private float teleportThreshold = 2.5f;

        [Header("References")]
        [SerializeField] private CursorController cursorController;
        [SerializeField] private PlayerDash playerDash;
        [SerializeField] private Camera localPlayerCamera;

        private CharacterController _controller;
        private Vector3 _lastPosition;
        private float _accumulatedDistance;
        private bool _hasLastPosition;

        public AudioSource OutputSource => audioSource;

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
            _controller = GetComponent<CharacterController>();

            if (cursorController == null)
            {
                cursorController = GetComponent<CursorController>();
            }

            if (playerDash == null)
            {
                playerDash = GetComponent<PlayerDash>();
            }

            if (localPlayerCamera == null)
            {
                localPlayerCamera = GetComponentInChildren<Camera>(true);
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            ApplyMixerGroup();
        }

        private void OnEnable()
        {
            _lastPosition = transform.position;
            _accumulatedDistance = 0f;
            _hasLastPosition = true;
        }

        private void Update()
        {
            Vector3 currentPos = transform.position;
            if (!_hasLastPosition)
            {
                _lastPosition = currentPos;
                _hasLastPosition = true;
                return;
            }

            Vector3 delta = currentPos - _lastPosition;
            _lastPosition = currentPos;
            delta.y = 0f;
            float frameDist = delta.magnitude;

            // Ignore teleports (Arena spawn / PvP teleport / Rematch).
            if (frameDist > teleportThreshold)
            {
                _accumulatedDistance = 0f;
                return;
            }

            bool isLocalActive = localPlayerCamera == null || localPlayerCamera.gameObject.activeInHierarchy;
            bool inUi = cursorController != null && !cursorController.IsGameplayInputActive;
            bool isDashing = playerDash != null && playerDash.IsDashing;

            if (!isLocalActive || inUi || isDashing || _controller == null || !_controller.isGrounded)
            {
                _accumulatedDistance = 0f;
                return;
            }

            if (frameDist < 0.002f)
            {
                return;
            }

            _accumulatedDistance += frameDist;
            if (_accumulatedDistance >= stepDistance)
            {
                _accumulatedDistance -= stepDistance;
                PlayRandomStep();
            }
        }

        private void PlayRandomStep()
        {
            if (footstepClips == null || footstepClips.Length == 0)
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

            AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
            if (clip == null)
            {
                return;
            }

            audioSource.pitch = Mathf.Clamp(1f + Random.Range(-pitchVariation, pitchVariation), 0.5f, 2f);
            audioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private void ApplyMixerGroup()
        {
            if (audioSource != null && outputMixerGroup != null)
            {
                audioSource.outputAudioMixerGroup = outputMixerGroup;
            }
        }
    }
}
