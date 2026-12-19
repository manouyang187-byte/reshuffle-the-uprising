using System;
using System.Collections;
using UnityEngine;

namespace PokerKing.UI
{
    /// <summary>Interpolate UI positions with an optional easing curve.</summary>
    public static class UiMotion
    {
        public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
        public static float EaseInOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        }

        public static IEnumerator CoAnchoredMove(RectTransform rt, Vector2 from, Vector2 to, float duration,
            Func<float, float> ease, Action onComplete)
        {
            if (rt == null)
            {
                onComplete?.Invoke();
                yield break;
            }

            if (duration <= 0.01f)
            {
                rt.anchoredPosition = to;
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = ease != null ? ease(elapsed / duration) : elapsed / duration;
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, u);
                yield return null;
            }

            rt.anchoredPosition = to;
            onComplete?.Invoke();
        }

        public static IEnumerator CoScale(RectTransform rt, Vector3 from, Vector3 to, float duration,
            Func<float, float> ease, Action onComplete)
        {
            if (rt == null)
            {
                onComplete?.Invoke();
                yield break;
            }

            if (duration <= 0.01f)
            {
                rt.localScale = to;
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = ease != null ? ease(elapsed / duration) : elapsed / duration;
                rt.localScale = Vector3.LerpUnclamped(from, to, u);
                yield return null;
            }

            rt.localScale = to;
            onComplete?.Invoke();
        }

        /// <summary>Convert a world point into an anchored position within the same canvas hierarchy.</summary>
        public static Vector2 WorldToRectLocal(RectTransform root, Vector3 worldPosition)
        {
            var canvas = root.GetComponentInParent<Canvas>();
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, worldPosition);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, cam, out Vector2 local);
            return local;
        }
    }
}
