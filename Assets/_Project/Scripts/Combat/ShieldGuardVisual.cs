using System.Collections;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Drives a first-person off-hand shield (child of PlayerCamera) listening to PlayerBlockParry.
    /// Raises the shield smoothly on Right-Click Block without obstructing the center crosshair,
    /// and plays a crisp recoil kick + golden #FFB800 flash on Perfect Parry.
    /// </summary>
    public class ShieldGuardVisual : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("References")]
        [SerializeField] private PlayerBlockParry blockParry;
        [Tooltip("ShieldPivot transform placed under PlayerCamera (bottom-left rest pose).")]
        [SerializeField] private Transform shieldPivot;
        [Tooltip("Optional explicit shield renderers. Auto-resolved under ShieldPivot if empty.")]
        [SerializeField] private Renderer[] shieldRenderers;

        [Header("Guard Pose Offsets (Relative to Rest Pose)")]
        [SerializeField] private Vector3 guardPositionOffset = new Vector3(0.20f, 0.22f, 0.08f);
        [SerializeField] private Vector3 guardRotationOffset = new Vector3(-8f, 18f, -6f);
        [Min(1f)]
        [SerializeField] private float guardBlendSpeed = 14f;

        [Header("Parry Feedback (Local Game View Juice)")]
        [SerializeField] private Vector3 parryKickPositionOffset = new Vector3(0f, 0.04f, -0.10f);
        [SerializeField] private Color parryFlashColor = new Color(1f, 0.722f, 0f, 1f); // #FFB800 Gold
        [Min(0.02f)]
        [SerializeField] private float parryFlashDuration = 0.18f;
        [Min(1f)]
        [SerializeField] private float recoilRecoverySpeed = 16f;

        private Vector3 _restLocalPosition;
        private Quaternion _restLocalRotation;
        private Vector3 _currentKickOffset;
        private bool _capturedRestPose;
        private bool _isBlocking;
        private MaterialPropertyBlock _propertyBlock;
        private Coroutine _flashRoutine;
        private MonsterKnight.Player.KnightProceduralAnimator _proceduralAnimator;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            ResolveReferences();
            CaptureRestPose();
        }

        private void OnEnable()
        {
            ResolveReferences();
            CaptureRestPose();

            if (blockParry != null)
            {
                blockParry.OnBlockStateChanged += HandleBlockStateChanged;
                blockParry.OnParrySucceeded += HandleParrySucceeded;
                _isBlocking = blockParry.IsBlocking;
            }
        }

        private void OnDisable()
        {
            if (blockParry != null)
            {
                blockParry.OnBlockStateChanged -= HandleBlockStateChanged;
                blockParry.OnParrySucceeded -= HandleParrySucceeded;
            }

            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }

            _isBlocking = false;
            _currentKickOffset = Vector3.zero;
            ClearFlash();

            if (_proceduralAnimator == null)
            {
                _proceduralAnimator = GetComponent<MonsterKnight.Player.KnightProceduralAnimator>();
            }

            if (_proceduralAnimator == null && shieldPivot != null && _capturedRestPose)
            {
                shieldPivot.localPosition = _restLocalPosition;
                shieldPivot.localRotation = _restLocalRotation;
            }
        }

        private void Update()
        {
            if (_proceduralAnimator == null)
            {
                _proceduralAnimator = GetComponent<MonsterKnight.Player.KnightProceduralAnimator>();
            }

            // Yield ShieldPivot transform to KnightProceduralAnimator so Block never stacks offsets into the camera!
            if (_proceduralAnimator != null)
            {
                return;
            }

            if (shieldPivot == null || !_capturedRestPose)
            {
                return;
            }

            float recoilLerp = 1f - Mathf.Exp(-recoilRecoverySpeed * Time.deltaTime);
            _currentKickOffset = Vector3.Lerp(_currentKickOffset, Vector3.zero, recoilLerp);

            Vector3 targetPos = (_isBlocking ? _restLocalPosition + guardPositionOffset : _restLocalPosition) + _currentKickOffset;
            Quaternion targetRot = _isBlocking ? _restLocalRotation * Quaternion.Euler(guardRotationOffset) : _restLocalRotation;
            float blend = 1f - Mathf.Exp(-guardBlendSpeed * Time.deltaTime);

            shieldPivot.localPosition = Vector3.Lerp(shieldPivot.localPosition, targetPos, blend);
            shieldPivot.localRotation = Quaternion.Slerp(shieldPivot.localRotation, targetRot, blend);
        }

        private void HandleBlockStateChanged(bool isBlocking)
        {
            _isBlocking = isBlocking;
        }

        private void HandleParrySucceeded()
        {
            _currentKickOffset = parryKickPositionOffset;
            TriggerParryFlash();
        }

        private void TriggerParryFlash()
        {
            if (shieldRenderers == null || shieldRenderers.Length == 0)
            {
                return;
            }

            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
            }

            _flashRoutine = StartCoroutine(ParryFlashRoutine());
        }

        private IEnumerator ParryFlashRoutine()
        {
            ApplyColor(parryFlashColor);
            yield return new WaitForSeconds(parryFlashDuration);
            ClearFlash();
            _flashRoutine = null;
        }

        private void ApplyColor(Color color)
        {
            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            for (int i = 0; i < shieldRenderers.Length; i++)
            {
                Renderer r = shieldRenderers[i];
                if (r == null)
                {
                    continue;
                }

                r.GetPropertyBlock(_propertyBlock);
                Material mat = r.sharedMaterial;

                if (mat != null && mat.HasProperty(BaseColorId))
                {
                    _propertyBlock.SetColor(BaseColorId, color);
                }
                else
                {
                    _propertyBlock.SetColor(ColorId, color);
                }

                r.SetPropertyBlock(_propertyBlock);
            }
        }

        private void ClearFlash()
        {
            if (shieldRenderers == null)
            {
                return;
            }

            for (int i = 0; i < shieldRenderers.Length; i++)
            {
                if (shieldRenderers[i] != null)
                {
                    shieldRenderers[i].SetPropertyBlock(null);
                }
            }
        }

        private void CaptureRestPose()
        {
            if (shieldPivot != null && !_capturedRestPose)
            {
                _restLocalPosition = shieldPivot.localPosition;
                _restLocalRotation = shieldPivot.localRotation;
                _capturedRestPose = true;
            }
        }

        private void ResolveReferences()
        {
            if (blockParry == null)
            {
                blockParry = GetComponent<PlayerBlockParry>();
            }

            if ((shieldRenderers == null || shieldRenderers.Length == 0) && shieldPivot != null)
            {
                shieldRenderers = shieldPivot.GetComponentsInChildren<Renderer>(true);
            }
        }

        [ContextMenu("Debug: Test Shield Parry Flash")]
        private void DebugTestShieldParryFlash()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            ResolveReferences();
            HandleParrySucceeded();
        }
    }
}
