using System.Collections;
using UnityEngine;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Lightweight unscaled-time UI micro-tween helper (card pop-in, insufficient-cans shake, countdown pulse).
    /// Safe in online multiplayer since it never touches Time.timeScale.
    /// </summary>
    public static class UiTweenJuice
    {
        public static void PlayPopIn(
            MonoBehaviour host,
            ref Coroutine activeRoutine,
            Transform target,
            float startScale = 0.86f,
            float overshootScale = 1.05f,
            float duration = 0.2f,
            float delay = 0f)
        {
            if (host == null || target == null || !host.gameObject.activeInHierarchy)
            {
                return;
            }

            StopTracked(host, ref activeRoutine);
            activeRoutine = host.StartCoroutine(PopInRoutine(target, startScale, overshootScale, duration, delay));
        }

        public static void PlayPulse(
            MonoBehaviour host,
            ref Coroutine activeRoutine,
            Transform target,
            float peakScale = 1.34f,
            float duration = 0.24f)
        {
            if (host == null || target == null || !host.gameObject.activeInHierarchy)
            {
                return;
            }

            StopTracked(host, ref activeRoutine);
            activeRoutine = host.StartCoroutine(PulseRoutine(target, peakScale, duration));
        }

        public static void PlayShakeX(
            MonoBehaviour host,
            ref Coroutine activeRoutine,
            RectTransform target,
            ref Vector2 restAnchoredPos,
            ref bool hasRestPos,
            float amplitude = 10f,
            float duration = 0.24f)
        {
            if (host == null || target == null || !host.gameObject.activeInHierarchy)
            {
                return;
            }

            if (!hasRestPos)
            {
                restAnchoredPos = target.anchoredPosition;
                hasRestPos = true;
            }
            else
            {
                target.anchoredPosition = restAnchoredPos;
            }

            StopTracked(host, ref activeRoutine);
            activeRoutine = host.StartCoroutine(ShakeXRoutine(target, restAnchoredPos, amplitude, duration));
        }

        public static void StopTracked(MonoBehaviour host, ref Coroutine activeRoutine)
        {
            if (host != null && activeRoutine != null)
            {
                host.StopCoroutine(activeRoutine);
                activeRoutine = null;
            }
        }

        private static IEnumerator PopInRoutine(Transform target, float startScale, float overshootScale, float duration, float delay)
        {
            target.localScale = Vector3.one * startScale;

            if (delay > 0f)
            {
                yield return new WaitForSecondsRealtime(delay);
            }

            float safeDuration = Mathf.Max(0.05f, duration);
            float split = safeDuration * 0.65f;
            float elapsed = 0f;

            while (elapsed < split)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / split);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                target.localScale = Vector3.one * Mathf.Lerp(startScale, overshootScale, eased);
                yield return null;
            }

            float settleDuration = Mathf.Max(0.03f, safeDuration - split);
            elapsed = 0f;
            while (elapsed < settleDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / settleDuration);
                target.localScale = Vector3.one * Mathf.Lerp(overshootScale, 1f, t);
                yield return null;
            }

            target.localScale = Vector3.one;
        }

        private static IEnumerator PulseRoutine(Transform target, float peakScale, float duration)
        {
            target.localScale = Vector3.one * peakScale;
            float safeDuration = Mathf.Max(0.05f, duration);
            float elapsed = 0f;

            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                target.localScale = Vector3.one * Mathf.Lerp(peakScale, 1f, eased);
                yield return null;
            }

            target.localScale = Vector3.one;
        }

        private static IEnumerator ShakeXRoutine(RectTransform target, Vector2 restPos, float amplitude, float duration)
        {
            float safeDuration = Mathf.Max(0.05f, duration);
            float elapsed = 0f;

            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                float damper = 1f - t;
                float offsetX = Mathf.Sin(t * Mathf.PI * 6f) * amplitude * damper;
                target.anchoredPosition = new Vector2(restPos.x + offsetX, restPos.y);
                yield return null;
            }

            target.anchoredPosition = restPos;
        }
    }
}
