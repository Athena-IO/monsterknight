using System.Collections;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Flashes target renderers briefly when HealthComponent takes damage.
    /// Uses MaterialPropertyBlock so materials are never duplicated at runtime.
    /// </summary>
    public class HitFlashFeedback : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("References")]
        [SerializeField] private HealthComponent healthComponent;
        [Tooltip("If empty, all MeshRenderers under this object are flashed.")]
        [SerializeField] private Renderer[] targetRenderers;

        [Header("Flash Settings")]
        [SerializeField] private Color flashColor = new Color(1f, 0.25f, 0.25f, 1f);
        [Min(0.01f)]
        [SerializeField] private float flashDuration = 0.08f;

        private MaterialPropertyBlock _propertyBlock;
        private Coroutine _flashRoutine;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();

            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }

            if (targetRenderers == null || targetRenderers.Length == 0)
            {
                targetRenderers = GetComponentsInChildren<Renderer>();
            }
        }

        private void OnEnable()
        {
            if (healthComponent != null)
            {
                healthComponent.OnDamaged += HandleDamaged;
            }
        }

        private void OnDisable()
        {
            if (healthComponent != null)
            {
                healthComponent.OnDamaged -= HandleDamaged;
            }

            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }

            ClearFlash();
        }

        private void HandleDamaged(float amount, Vector3 hitPoint)
        {
            if (targetRenderers == null || targetRenderers.Length == 0)
            {
                return;
            }

            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
            }

            _flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            ApplyFlashColor(flashColor);
            yield return new WaitForSeconds(flashDuration);
            ClearFlash();
            _flashRoutine = null;
        }

        private void ApplyFlashColor(Color color)
        {
            foreach (Renderer target in targetRenderers)
            {
                if (target == null)
                {
                    continue;
                }

                target.GetPropertyBlock(_propertyBlock);
                Material mat = target.sharedMaterial;

                if (mat != null && mat.HasProperty(BaseColorId))
                {
                    _propertyBlock.SetColor(BaseColorId, color);
                }
                else
                {
                    _propertyBlock.SetColor(ColorId, color);
                }

                target.SetPropertyBlock(_propertyBlock);
            }
        }

        private void ClearFlash()
        {
            if (targetRenderers == null)
            {
                return;
            }

            foreach (Renderer target in targetRenderers)
            {
                if (target == null)
                {
                    continue;
                }

                target.SetPropertyBlock(null);
            }
        }
    }
}
