using UnityEngine;

namespace MonsterKnight.Economy
{
    /// <summary>
    /// Applies smooth vertical bobbing and steady Y-axis rotation to a pickup visual mesh.
    /// Attach to the Visual child so the root trigger collider stays stationary.
    /// </summary>
    public class PickupBobRotate : MonoBehaviour
    {
        [Header("Rotation")]
        [Tooltip("Degrees per second around the local Y axis.")]
        public float rotateSpeed = 90f;

        [Header("Bobbing")]
        [Tooltip("Vertical bob distance in meters above and below the base height.")]
        [Min(0f)]
        public float bobAmplitude = 0.12f;

        [Tooltip("Bobbing oscillation frequency.")]
        [Min(0f)]
        public float bobFrequency = 2.5f;

        [Tooltip("Offset phase randomly so multiple dropped cans do not move in lockstep.")]
        public bool randomizePhase = true;

        private Vector3 _baseLocalPosition;
        private float _phaseOffset;

        private void Awake()
        {
            _baseLocalPosition = transform.localPosition;
            _phaseOffset = randomizePhase ? Random.Range(0f, Mathf.PI * 2f) : 0f;
        }

        private void Update()
        {
            transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.Self);

            if (bobAmplitude > 0f && bobFrequency > 0f)
            {
                float yOffset = Mathf.Sin((Time.time * bobFrequency) + _phaseOffset) * bobAmplitude;
                transform.localPosition = _baseLocalPosition + Vector3.up * yOffset;
            }
        }
    }
}
