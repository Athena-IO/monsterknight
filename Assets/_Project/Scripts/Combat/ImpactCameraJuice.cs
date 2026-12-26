using MonsterKnight.Core;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Adds restrained micro camera shake (on PlayerCamera.localPosition) and local-only weapon hitstop (35ms).
    /// Strictly NEVER touches Time.timeScale so online multiplayer timing and opponents remain unaffected.
    /// </summary>
    public class ImpactCameraJuice : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Assign PlayerCamera (child of CameraPivot) so mouse look on CameraPivot is never disturbed.")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private PlayerBlockParry blockParry;
        [SerializeField] private SwordSwingFeedback swordSwingFeedback;

        [Header("Accessibility")]
        [SerializeField] private bool shakeEnabled = true;
        [Range(0f, 2f)]
        [SerializeField] private float shakeScale = 1f;

        [Header("Shake Profiles (Meters & Seconds)")]
        [Min(0f)] [SerializeField] private float lightHitShake = 0.025f;
        [Min(0.01f)] [SerializeField] private float lightHitDuration = 0.07f;

        [Min(0f)] [SerializeField] private float heavyHitShake = 0.06f;
        [Min(0.01f)] [SerializeField] private float heavyHitDuration = 0.12f;

        [Min(0f)] [SerializeField] private float hurtShake = 0.05f;
        [Min(0.01f)] [SerializeField] private float hurtDuration = 0.10f;

        [Min(0f)] [SerializeField] private float parryShake = 0.085f;
        [Min(0.01f)] [SerializeField] private float parryDuration = 0.14f;

        [Header("Local-Only Weapon Hitstop (Seconds — NO Time.timeScale!)")]
        [Min(0f)] [SerializeField] private float heavyWeaponHitstop = 0.035f;
        [Min(0f)] [SerializeField] private float parryWeaponHitstop = 0.045f;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private string lastJuiceEventView = "None";

        private Vector3 _restCameraLocalPosition;
        private float _shakeRemaining;
        private float _shakeDuration;
        private float _shakeMagnitude;
        private bool _hasCapturedRestPos;

        private void Awake()
        {
            ResolveReferences();
            CaptureRestPosition();
        }

        private void OnEnable()
        {
            ResolveReferences();
            CaptureRestPosition();

            if (meleeAttack != null)
            {
                meleeAttack.OnHitTarget += HandleHitTarget;
            }

            if (healthComponent != null)
            {
                healthComponent.OnDamaged += HandleHurt;
            }

            if (blockParry != null)
            {
                blockParry.OnParrySucceeded += HandleParrySucceeded;
            }
        }

        private void OnDisable()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnHitTarget -= HandleHitTarget;
            }

            if (healthComponent != null)
            {
                healthComponent.OnDamaged -= HandleHurt;
            }

            if (blockParry != null)
            {
                blockParry.OnParrySucceeded -= HandleParrySucceeded;
            }

            ResetCameraOffset();
        }

        private void LateUpdate()
        {
            if (cameraTransform == null || !_hasCapturedRestPos)
            {
                return;
            }

            if (_shakeRemaining <= 0f)
            {
                return;
            }

            if (!shakeEnabled || !cameraTransform.gameObject.activeInHierarchy)
            {
                ResetCameraOffset();
                return;
            }

            _shakeRemaining -= Time.deltaTime;
            if (_shakeRemaining <= 0f)
            {
                ResetCameraOffset();
                return;
            }

            float normalized = Mathf.Clamp01(_shakeRemaining / Mathf.Max(0.01f, _shakeDuration));
            float dampedStrength = _shakeMagnitude * shakeScale * normalized * normalized;
            Vector2 offset2D = Random.insideUnitCircle * dampedStrength;
            cameraTransform.localPosition = _restCameraLocalPosition + new Vector3(offset2D.x, offset2D.y, 0f);
        }

        public void TriggerShake(float magnitude, float duration, string label = "Custom")
        {
            lastJuiceEventView = label;

            if (!shakeEnabled || magnitude <= 0f || duration <= 0f || shakeScale <= 0f)
            {
                return;
            }

            if (cameraTransform == null || !cameraTransform.gameObject.activeInHierarchy)
            {
                return;
            }

            float currentWeighted = _shakeRemaining > 0f
                ? _shakeMagnitude * (_shakeRemaining / Mathf.Max(0.01f, _shakeDuration))
                : 0f;

            if (magnitude >= currentWeighted)
            {
                _shakeMagnitude = magnitude;
                _shakeDuration = duration;
                _shakeRemaining = duration;
            }
        }

        private void HandleHitTarget(IDamageable target, Vector3 hitPoint)
        {
            bool isHeavy = meleeAttack != null && meleeAttack.LastSwingWasHeavy;
            if (isHeavy)
            {
                TriggerShake(heavyHitShake, heavyHitDuration, "HeavyHit");
                swordSwingFeedback?.TriggerWeaponFreeze(heavyWeaponHitstop);
            }
            else
            {
                TriggerShake(lightHitShake, lightHitDuration, "LightHit");
            }
        }

        private void HandleHurt(float damage, Vector3 hitPoint)
        {
            TriggerShake(hurtShake, hurtDuration, "Hurt");
        }

        private void HandleParrySucceeded()
        {
            TriggerShake(parryShake, parryDuration, "PerfectParry");
            swordSwingFeedback?.TriggerWeaponFreeze(parryWeaponHitstop);
        }

        private void ResetCameraOffset()
        {
            _shakeRemaining = 0f;
            _shakeMagnitude = 0f;
            if (cameraTransform != null && _hasCapturedRestPos)
            {
                cameraTransform.localPosition = _restCameraLocalPosition;
            }
        }

        private void CaptureRestPosition()
        {
            if (cameraTransform != null && !_hasCapturedRestPos)
            {
                _restCameraLocalPosition = cameraTransform.localPosition;
                _hasCapturedRestPos = true;
            }
        }

        private void ResolveReferences()
        {
            if (cameraTransform == null)
            {
                Camera childCam = GetComponentInChildren<Camera>(true);
                if (childCam != null)
                {
                    cameraTransform = childCam.transform;
                }
            }

            if (meleeAttack == null)
            {
                meleeAttack = GetComponent<MeleeAttack>();
            }

            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }

            if (blockParry == null)
            {
                blockParry = GetComponent<PlayerBlockParry>();
            }

            if (swordSwingFeedback == null)
            {
                swordSwingFeedback = GetComponent<SwordSwingFeedback>();
            }
        }

        [ContextMenu("Debug: Test Heavy Hit Juice")]
        private void DebugTestHeavyHit()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            TriggerShake(heavyHitShake, heavyHitDuration, "DebugHeavyHit");
            swordSwingFeedback?.TriggerWeaponFreeze(heavyWeaponHitstop);
        }

        [ContextMenu("Debug: Test Parry Juice")]
        private void DebugTestParryJuice()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            HandleParrySucceeded();
        }
    }
}
