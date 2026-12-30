using System.Collections;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Controls a lightweight TrailRenderer on the blade tip during swings (gold & wider on Heavy Finisher)
    /// and applies URP-safe MaterialPropertyBlock guard/parry glows directly onto SwordVisual
    /// so Block and Perfect Parry feedback read clearly in first-person Game View.
    /// </summary>
    public class SwordTrailAndGlow : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private PlayerBlockParry blockParry;
        [Tooltip("TrailRenderer placed on a BladeTip child near the tip of the sword mesh.")]
        [SerializeField] private TrailRenderer bladeTrail;
        [Tooltip("If empty, auto-resolves renderers under child named 'SwordVisual'.")]
        [SerializeField] private Renderer[] swordRenderers;

        [Header("Trail Settings")]
        [Min(0.05f)] [SerializeField] private float normalTrailDuration = 0.20f;
        [Min(0.05f)] [SerializeField] private float heavyTrailDuration = 0.26f;
        [Min(1f)] [SerializeField] private float heavyWidthMultiplier = 1.5f;
        [SerializeField] private Color normalTrailColor = new Color(0.85f, 0.94f, 1f, 0.85f);
        [SerializeField] private Color heavyTrailColor = new Color(1f, 0.722f, 0f, 0.95f); // #FFB800 Gold

        [Header("Blade Guard & Parry Glow")]
        [SerializeField] private Color guardTintColor = new Color(0.65f, 0.82f, 1f, 1f);
        [SerializeField] private Color parryFlashColor = new Color(1f, 0.722f, 0f, 1f); // #FFB800 Gold
        [Min(0.02f)] [SerializeField] private float parryFlashDuration = 0.18f;

        private MaterialPropertyBlock _propertyBlock;
        private Coroutine _trailRoutine;
        private Coroutine _flashRoutine;
        private float _baseTrailWidth = 0.08f;
        private bool _capturedTrailWidth;
        private bool _isBlocking;
        private SwordEnchantSystem _enchantSystem;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            ResolveReferences();
            CaptureBaseTrailWidth();
            SetTrailEmitting(false);
        }

        private void OnEnable()
        {
            ResolveReferences();
            CaptureBaseTrailWidth();

            if (meleeAttack != null)
            {
                meleeAttack.OnAttackStarted += HandleAttackStarted;
            }

            if (blockParry != null)
            {
                blockParry.OnBlockStateChanged += HandleBlockStateChanged;
                blockParry.OnParrySucceeded += HandleParrySucceeded;
                _isBlocking = blockParry.IsBlocking;
                ApplyIdleOrGuardGlow();
            }
        }

        private void OnDisable()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnAttackStarted -= HandleAttackStarted;
            }

            if (blockParry != null)
            {
                blockParry.OnBlockStateChanged -= HandleBlockStateChanged;
                blockParry.OnParrySucceeded -= HandleParrySucceeded;
            }

            if (_trailRoutine != null)
            {
                StopCoroutine(_trailRoutine);
                _trailRoutine = null;
            }

            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }

            _isBlocking = false;
            SetTrailEmitting(false);
            ClearPropertyBlocks();
        }

        private void HandleAttackStarted()
        {
            bool isHeavy = meleeAttack != null && meleeAttack.LastSwingWasHeavy;
            TriggerTrail(isHeavy);
        }

        private void HandleBlockStateChanged(bool isBlocking)
        {
            _isBlocking = isBlocking;
            if (isBlocking)
            {
                SetTrailEmitting(false);
            }

            if (_flashRoutine == null)
            {
                ApplyIdleOrGuardGlow();
            }
        }

        private void HandleParrySucceeded()
        {
            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
            }

            _flashRoutine = StartCoroutine(ParryFlashRoutine());
        }

        private void TriggerTrail(bool isHeavy)
        {
            if (bladeTrail == null)
            {
                return;
            }

            if (_trailRoutine != null)
            {
                StopCoroutine(_trailRoutine);
            }

            Color color = isHeavy ? heavyTrailColor : normalTrailColor;
            float width = isHeavy ? _baseTrailWidth * heavyWidthMultiplier : _baseTrailWidth;
            float duration = isHeavy ? heavyTrailDuration : normalTrailDuration;

            bladeTrail.widthMultiplier = width;
            bladeTrail.startColor = color;
            bladeTrail.endColor = new Color(color.r, color.g, color.b, 0f);
            bladeTrail.Clear();

            _trailRoutine = StartCoroutine(TrailEmitRoutine(duration));
        }

        private IEnumerator TrailEmitRoutine(float duration)
        {
            SetTrailEmitting(true);
            yield return new WaitForSeconds(duration);
            SetTrailEmitting(false);
            _trailRoutine = null;
        }

        private IEnumerator ParryFlashRoutine()
        {
            ApplyColor(parryFlashColor);
            yield return new WaitForSeconds(parryFlashDuration);
            _flashRoutine = null;
            ApplyIdleOrGuardGlow();
        }

        private void ApplyIdleOrGuardGlow()
        {
            if (_isBlocking)
            {
                ApplyColor(guardTintColor);
            }
            else
            {
                ClearPropertyBlocks();
            }
        }

        private void SetTrailEmitting(bool emitting)
        {
            if (bladeTrail != null)
            {
                bladeTrail.emitting = emitting;
            }
        }

        private void ApplyColor(Color color)
        {
            if (swordRenderers == null)
            {
                return;
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            for (int i = 0; i < swordRenderers.Length; i++)
            {
                Renderer r = swordRenderers[i];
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

        private void ClearPropertyBlocks()
        {
            if (swordRenderers == null)
            {
                return;
            }

            for (int i = 0; i < swordRenderers.Length; i++)
            {
                if (swordRenderers[i] != null)
                {
                    swordRenderers[i].SetPropertyBlock(null);
                }
            }

            if (_enchantSystem == null)
            {
                _enchantSystem = GetComponent<SwordEnchantSystem>();
            }

            if (_enchantSystem != null && _enchantSystem.ActiveEnchant != SwordEnchantType.None)
            {
                _enchantSystem.ReapplyBladeTint();
            }
        }

        private void CaptureBaseTrailWidth()
        {
            if (bladeTrail != null && !_capturedTrailWidth)
            {
                _baseTrailWidth = bladeTrail.widthMultiplier;
                _capturedTrailWidth = true;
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

            if (swordRenderers == null || swordRenderers.Length == 0)
            {
                Transform swordVisual = FindDeepChild(transform, "SwordVisual");
                if (swordVisual != null)
                {
                    swordRenderers = swordVisual.GetComponentsInChildren<Renderer>(true);
                }
            }
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == targetName)
                {
                    return child;
                }

                Transform nested = FindDeepChild(child, targetName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        [ContextMenu("Debug: Test Heavy Trail")]
        private void DebugTestHeavyTrail()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            ResolveReferences();
            CaptureBaseTrailWidth();
            TriggerTrail(isHeavy: true);
        }

        [ContextMenu("Debug: Test Parry Blade Flash")]
        private void DebugTestParryFlash()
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
