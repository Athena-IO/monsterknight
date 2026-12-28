using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Lightweight billboard 3D floating combat text (damage numbers and golden PARRY! popups).
    /// Auto-fades and destroys itself after lifetime without leaving scene clutter.
    /// </summary>
    public class FloatingTextPopup : MonoBehaviour
    {
        private TextMesh _textMesh;
        private Color _baseColor = Color.white;
        private float _lifetime = 0.65f;
        private float _age;
        private float _riseSpeed = 1.45f;
        private Vector3 _baseScale = Vector3.one;

        /// <summary>
        /// Spawns a self-destroying floating text popup at <paramref name="worldPosition"/>.
        /// </summary>
        public static FloatingTextPopup Spawn(
            string message,
            Vector3 worldPosition,
            Color color,
            float scaleMultiplier = 1f,
            float duration = 0.65f)
        {
            if (string.IsNullOrEmpty(message))
            {
                return null;
            }

            Vector3 jitter = new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(0f, 0.12f), Random.Range(-0.18f, 0.18f));
            GameObject go = new GameObject("FloatingTextPopup");
            go.transform.position = worldPosition + jitter;

            FloatingTextPopup popup = go.AddComponent<FloatingTextPopup>();
            popup.Initialize(message, color, scaleMultiplier, duration);
            return popup;
        }

        private void Initialize(string message, Color color, float scaleMultiplier, float duration)
        {
            _baseColor = color;
            _lifetime = Mathf.Max(0.2f, duration);
            _age = 0f;

            _textMesh = gameObject.AddComponent<TextMesh>();
            _textMesh.text = message;
            _textMesh.alignment = TextAlignment.Center;
            _textMesh.anchor = TextAnchor.MiddleCenter;
            _textMesh.characterSize = 0.12f;
            _textMesh.fontSize = 36;
            _textMesh.fontStyle = FontStyle.Bold;
            _textMesh.color = color;

            MeshRenderer mr = GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            float s = Mathf.Clamp(scaleMultiplier, 0.5f, 2.5f);
            _baseScale = Vector3.one * s;
            transform.localScale = _baseScale * 0.7f;
            FaceMainCamera();
        }

        private void LateUpdate()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _lifetime);

            transform.position += Vector3.up * (_riseSpeed * (1f - t * 0.6f) * Time.deltaTime);

            float popScale = t < 0.2f
                ? Mathf.Lerp(0.75f, 1.15f, t / 0.2f)
                : Mathf.Lerp(1.15f, 0.92f, (t - 0.2f) / 0.8f);
            transform.localScale = _baseScale * popScale;

            if (_textMesh != null)
            {
                Color c = _baseColor;
                c.a = t < 0.45f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.45f) / 0.55f);
                _textMesh.color = c;
            }

            FaceMainCamera();

            if (_age >= _lifetime)
            {
                Destroy(gameObject);
            }
        }

        private void FaceMainCamera()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                transform.rotation = cam.transform.rotation;
            }
        }
    }
}
