using System.Collections;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Simple procedural 3-phase sword swing feedback listening to MeleeAttack.OnAttackStarted.
    /// Easily removable/replaceable once final viewmodel animations or slash VFX are imported.
    /// </summary>
    public class SwordSwingFeedback : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private Transform swordPivot;

        [Header("Swing Rotation Offsets (Degrees)")]
        [SerializeField] private Vector3 anticipationOffset = new Vector3(-20f, 18f, -10f);
        [SerializeField] private Vector3 slashOffset = new Vector3(68f, -42f, 22f);

        [Header("Swing Timing (Seconds)")]
        [Min(0.01f)]
        [SerializeField] private float anticipationDuration = 0.06f;
        [Min(0.01f)]
        [SerializeField] private float slashDuration = 0.08f;
        [Min(0.01f)]
        [SerializeField] private float recoveryDuration = 0.22f;

        private Quaternion _restLocalRotation;
        private Coroutine _swingRoutine;

        private void Awake()
        {
            if (swordPivot != null)
            {
                _restLocalRotation = swordPivot.localRotation;
            }
        }

        private void OnEnable()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnAttackStarted += HandleAttackStarted;
            }
        }

        private void OnDisable()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnAttackStarted -= HandleAttackStarted;
            }

            if (_swingRoutine != null)
            {
                StopCoroutine(_swingRoutine);
                _swingRoutine = null;
            }

            if (swordPivot != null)
            {
                swordPivot.localRotation = _restLocalRotation;
            }
        }

        private void HandleAttackStarted()
        {
            if (swordPivot == null)
            {
                return;
            }

            if (_swingRoutine != null)
            {
                StopCoroutine(_swingRoutine);
            }

            _swingRoutine = StartCoroutine(SwingRoutine());
        }

        private IEnumerator SwingRoutine()
        {
            Quaternion startRot = swordPivot.localRotation;
            Quaternion anticipationRot = _restLocalRotation * Quaternion.Euler(anticipationOffset);
            Quaternion slashRot = _restLocalRotation * Quaternion.Euler(slashOffset);

            yield return RotateOverTime(startRot, anticipationRot, anticipationDuration);
            yield return RotateOverTime(anticipationRot, slashRot, slashDuration);
            yield return RotateOverTime(slashRot, _restLocalRotation, recoveryDuration);

            swordPivot.localRotation = _restLocalRotation;
            _swingRoutine = null;
        }

        private IEnumerator RotateOverTime(Quaternion from, Quaternion to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                swordPivot.localRotation = Quaternion.Slerp(from, to, t);
                yield return null;
            }
        }
    }
}
