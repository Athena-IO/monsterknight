using MonsterKnight.Core;
using MonsterKnight.Network;
using MonsterKnight.Player;
using UnityEngine;
using UnityEngine.Audio;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Plays combat SFX with realistic logic separation:
    /// - Raising the shield plays a VERY soft cloth/leather rustle (guardRaiseClips) — never a loud bang.
    /// - Steel shield clang (blockClips) plays ONLY when an attack actually strikes the blocking shield.
    /// - Sword swings play air-cutting bandpass whooshes (lightSwingClips / heavySwingClips).
    /// Route audioSource.outputAudioMixerGroup to MainAudioMixer/SFX in AM-P4-T13.
    /// </summary>
    public class CombatSfxPlayer : MonoBehaviour
    {
        [Header("Audio Output")]
        [Tooltip("Dedicated AudioSource for combat SFX (auto-created if unset).")]
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Assign MainAudioMixer/SFX so combat audio respects SfxVolume and MasterVolume.")]
        [SerializeField] private AudioMixerGroup outputMixerGroup;
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 0.9f;
        [Range(0f, 0.2f)] [SerializeField] private float pitchVariation = 0.07f;

        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private PlayerBlockParry blockParry;
        [SerializeField] private PlayerDash playerDash;
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private NetworkPvPCombat pvpCombat;
        [Tooltip("Used to suppress local 2D SFX on disabled remote opponent instances.")]
        [SerializeField] private Camera localPlayerCamera;

        [Header("SFX Clip Variants (Assets/_Project/Audio/Generated_SFX/)")]
        [SerializeField] private AudioClip[] lightSwingClips;
        [SerializeField] private AudioClip[] heavySwingClips;
        [SerializeField] private AudioClip[] hitClips;
        [Tooltip("Very soft leather/cloth shift played when raising the shield.")]
        [SerializeField] private AudioClip[] guardRaiseClips;
        [Tooltip("Metallic shield clang played ONLY when an incoming hit strikes the shield.")]
        [SerializeField] private AudioClip[] blockClips;
        [SerializeField] private AudioClip[] parryClips;
        [SerializeField] private AudioClip[] dashClips;
        [SerializeField] private AudioClip[] hurtClips;

        [Header("Per-Event Volume Scales")]
        [Range(0f, 1.5f)] [SerializeField] private float swingVolume = 0.78f;
        [Range(0f, 1.5f)] [SerializeField] private float heavySwingVolume = 1.0f;
        [Range(0f, 1.5f)] [SerializeField] private float hitVolume = 0.95f;
        [Range(0f, 1.5f)] [SerializeField] private float guardRaiseVolume = 0.40f;
        [Range(0f, 1.5f)] [SerializeField] private float blockVolume = 0.95f;
        [Range(0f, 1.5f)] [SerializeField] private float parryVolume = 1.0f;
        [Range(0f, 1.5f)] [SerializeField] private float dashVolume = 0.85f;
        [Range(0f, 1.5f)] [SerializeField] private float hurtVolume = 0.85f;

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
            ResolveReferences();
            EnsureAudioSource();
            ApplyMixerGroup();
        }

        private void OnEnable()
        {
            ResolveReferences();

            if (meleeAttack != null)
            {
                meleeAttack.OnAttackStarted += HandleAttackStarted;
                meleeAttack.OnHitTarget += HandleHitTarget;
            }

            if (blockParry != null)
            {
                blockParry.OnBlockStateChanged += HandleBlockStateChanged;
                blockParry.OnParrySucceeded += HandleParrySucceeded;
            }

            if (playerDash != null)
            {
                playerDash.OnDashStarted += HandleDashStarted;
            }

            if (healthComponent != null)
            {
                healthComponent.OnDamaged += HandleHurt;
            }

            if (pvpCombat != null)
            {
                pvpCombat.OnPvPBlockConfirmed += HandlePvPBlockConfirmed;
                pvpCombat.OnPvPParryConfirmed += HandlePvPParryConfirmed;
            }
        }

        private void OnDisable()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnAttackStarted -= HandleAttackStarted;
                meleeAttack.OnHitTarget -= HandleHitTarget;
            }

            if (blockParry != null)
            {
                blockParry.OnBlockStateChanged -= HandleBlockStateChanged;
                blockParry.OnParrySucceeded -= HandleParrySucceeded;
            }

            if (playerDash != null)
            {
                playerDash.OnDashStarted -= HandleDashStarted;
            }

            if (healthComponent != null)
            {
                healthComponent.OnDamaged -= HandleHurt;
            }

            if (pvpCombat != null)
            {
                pvpCombat.OnPvPBlockConfirmed -= HandlePvPBlockConfirmed;
                pvpCombat.OnPvPParryConfirmed -= HandlePvPParryConfirmed;
            }
        }

        /// <summary>
        /// Call when an enemy or projectile actually hits the blocking shield.
        /// </summary>
        public void PlayBlockImpact()
        {
            PlayRandomClip(blockClips, blockVolume, basePitch: 1f);
        }

        /// <summary>
        /// Call when a Perfect Parry succeeds.
        /// </summary>
        public void PlayParryRing()
        {
            PlayRandomClip(parryClips, parryVolume, basePitch: 1f);
        }

        private void HandleAttackStarted()
        {
            bool isHeavy = meleeAttack != null && meleeAttack.LastSwingWasHeavy;
            if (isHeavy)
            {
                AudioClip[] pool = (heavySwingClips != null && heavySwingClips.Length > 0) ? heavySwingClips : lightSwingClips;
                PlayRandomClip(pool, heavySwingVolume, basePitch: 0.96f);
            }
            else
            {
                PlayRandomClip(lightSwingClips, swingVolume, basePitch: 1.0f);
            }
        }

        private void HandleHitTarget(IDamageable target, Vector3 hitPoint)
        {
            bool isHeavy = meleeAttack != null && meleeAttack.LastSwingWasHeavy;
            PlayRandomClip(hitClips, hitVolume, basePitch: isHeavy ? 0.93f : 1.0f);
        }

        private void HandleBlockStateChanged(bool isBlocking)
        {
            // Raising the shield plays ONLY a subtle soft rustle — steel clang is reserved for actual impacts.
            if (isBlocking)
            {
                PlayRandomClip(guardRaiseClips, guardRaiseVolume, basePitch: 1.0f);
            }
        }

        private void HandleParrySucceeded()
        {
            PlayParryRing();
        }

        private void HandlePvPBlockConfirmed(ulong attackerId, ulong victimId, float reducedDamage, Vector3 hitPoint)
        {
            PlayBlockImpact();
        }

        private void HandlePvPParryConfirmed(ulong attackerId, ulong victimId, Vector3 hitPoint)
        {
            PlayParryRing();
        }

        private void HandleDashStarted()
        {
            PlayRandomClip(dashClips, dashVolume, basePitch: 1.0f);
        }

        private void HandleHurt(float amount, Vector3 hitPoint)
        {
            // If hurt damage happened while blocking, play the metallic shield impact instead of a raw flesh hurt thud.
            if (blockParry != null && blockParry.IsBlocking)
            {
                PlayBlockImpact();
                return;
            }

            PlayRandomClip(hurtClips, hurtVolume, basePitch: 1.0f);
        }

        private void PlayRandomClip(AudioClip[] pool, float volumeScale, float basePitch)
        {
            if (pool == null || pool.Length == 0)
            {
                return;
            }

            if (localPlayerCamera != null && !localPlayerCamera.gameObject.activeInHierarchy)
            {
                return;
            }

            EnsureAudioSource();
            if (audioSource == null)
            {
                return;
            }

            AudioClip clip = pool[Random.Range(0, pool.Length)];
            if (clip == null)
            {
                return;
            }

            float randomPitch = basePitch + Random.Range(-pitchVariation, pitchVariation);
            audioSource.pitch = Mathf.Clamp(randomPitch, 0.5f, 2f);
            audioSource.PlayOneShot(clip, Mathf.Clamp01(masterVolume * volumeScale));
        }

        private void EnsureAudioSource()
        {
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
            if (meleeAttack == null)
            {
                meleeAttack = GetComponent<MeleeAttack>();
            }

            if (blockParry == null)
            {
                blockParry = GetComponent<PlayerBlockParry>();
            }

            if (playerDash == null)
            {
                playerDash = GetComponent<PlayerDash>();
            }

            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }

            if (pvpCombat == null)
            {
                pvpCombat = GetComponent<NetworkPvPCombat>();
            }

            if (localPlayerCamera == null)
            {
                localPlayerCamera = GetComponentInChildren<Camera>(true);
            }
        }

        [ContextMenu("Debug: Test Light Swing Whoosh")]
        private void DebugTestLightSwing()
        {
            if (Application.isPlaying) PlayRandomClip(lightSwingClips, swingVolume, 1.0f);
        }

        [ContextMenu("Debug: Test Heavy Swing Whoosh")]
        private void DebugTestHeavySwing()
        {
            if (Application.isPlaying) PlayRandomClip(heavySwingClips, heavySwingVolume, 0.96f);
        }

        [ContextMenu("Debug: Test Shield Raise (Soft)")]
        private void DebugTestShieldRaise()
        {
            if (Application.isPlaying) PlayRandomClip(guardRaiseClips, guardRaiseVolume, 1.0f);
        }

        [ContextMenu("Debug: Test Shield Block Impact (Clang)")]
        private void DebugTestBlockImpact()
        {
            if (Application.isPlaying) PlayBlockImpact();
        }

        [ContextMenu("Debug: Test Parry Ring SFX")]
        private void DebugTestParryRing()
        {
            if (Application.isPlaying) PlayParryRing();
        }
    }
}
