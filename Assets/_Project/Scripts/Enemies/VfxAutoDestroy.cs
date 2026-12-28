using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Ensures spawned one-shot VFX instances are automatically destroyed after their particle
    /// duration expires, preventing scene clutter or memory leaks.
    /// </summary>
    public class VfxAutoDestroy : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float lifetime = 1.6f;

        private void OnEnable()
        {
            Destroy(gameObject, lifetime);
        }

        /// <summary>
        /// Spawns <paramref name="prefab"/> at the given pose and guarantees automatic cleanup.
        /// </summary>
        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float fallbackLifetime = 1.8f)
        {
            if (prefab == null)
            {
                return null;
            }

            GameObject instance = Instantiate(prefab, position, rotation);
            if (!instance.TryGetComponent(out VfxAutoDestroy _))
            {
                VfxAutoDestroy cleanup = instance.AddComponent<VfxAutoDestroy>();
                cleanup.lifetime = Mathf.Max(0.2f, fallbackLifetime);
            }

            return instance;
        }
    }
}
