using System;
using System.Collections;
using UnityEngine;

namespace Ghost
{
    public static class UIAnimator
    {
        public static IEnumerator FadeAndSlide(
            CanvasGroup group,
            RectTransform rect,
            bool show,
            float duration = 0.22f,
            Vector2 hiddenOffset = default,
            Action onComplete = null)
        {
            if (group == null) yield break;

            if (show)
            {
                group.gameObject.SetActive(true);
                group.interactable = true;
                group.blocksRaycasts = true;
            }
            else
            {
                group.interactable = false;
                group.blocksRaycasts = false;
            }

            Vector2 targetPos = rect != null ? rect.anchoredPosition : Vector2.zero;
            Vector2 startPos = show ? targetPos + hiddenOffset : targetPos;
            Vector2 endPos = show ? targetPos : targetPos + hiddenOffset;

            float startAlpha = show ? 0f : group.alpha;
            float endAlpha = show ? 1f : 0f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - progress, 3f);
                group.alpha = Mathf.Lerp(startAlpha, endAlpha, eased);
                if (rect != null && hiddenOffset != Vector2.zero)
                    rect.anchoredPosition = Vector2.Lerp(startPos, endPos, eased);
                yield return null;
            }

            group.alpha = endAlpha;
            if (rect != null) rect.anchoredPosition = targetPos;

            if (show)
            {
                group.interactable = true;
                group.blocksRaycasts = true;
            }
            else
            {
                group.gameObject.SetActive(false);
            }

            onComplete?.Invoke();
        }

        public static IEnumerator PunchScale(RectTransform rect, float peakScale = 1.07f, float duration = 0.16f)
        {
            if (rect == null) yield break;
            Vector3 baseScale = Vector3.one;
            Vector3 peak = new Vector3(peakScale, peakScale, 1f);
            float half = duration * 0.45f;
            float elapsed = 0f;

            while (elapsed < half)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / half);
                rect.localScale = Vector3.Lerp(baseScale, peak, progress);
                yield return null;
            }

            elapsed = 0f;
            float rest = Mathf.Max(0.01f, duration - half);
            while (elapsed < rest)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / rest);
                rect.localScale = Vector3.Lerp(peak, baseScale, progress);
                yield return null;
            }

            rect.localScale = baseScale;
        }
    }
}
