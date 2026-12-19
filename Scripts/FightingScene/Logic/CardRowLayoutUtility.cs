using PokerKing.FightingSceneNS.Views;
using UnityEngine;

namespace PokerKing.FightingSceneNS.Logic
{
    /// <summary>
    /// Increase horizontal overlap as space in a hand or slot becomes scarce.
    /// </summary>
    public static class CardRowLayoutUtility
    {
        public static void Apply(CardView view, int stackIndex, int totalInArea, RectTransform areaRect)
        {
            var rt = view != null ? view.GetComponent<RectTransform>() : null;
            if (rt == null) return;

            float cardW = Mathf.Max(48f, rt.rect.width > 1f ? rt.rect.width : 68f);
            const float pad = 8f;
            float avail = 220f;
            if (areaRect != null)
                avail = Mathf.Max(40f, areaRect.rect.width - pad * 2f);

            int n = Mathf.Max(1, totalInArea);
            const float idealOverlap = 0.35f;
            float idealStep = cardW * (1f - idealOverlap);
            float minStep = cardW * 0.14f;

            float step;
            if (n <= 1) step = 0f;
            else
            {
                float needWidth = cardW + (n - 1) * idealStep;
                step = needWidth <= avail ? idealStep : Mathf.Max(minStep, (avail - cardW) / (n - 1));
            }

            float span = cardW + (n - 1) * step;
            float startX = -span * 0.5f + cardW * 0.5f;
            float x = startX + stackIndex * step;
            float lift = stackIndex * 2f;

            rt.anchoredPosition = new Vector2(x, lift);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
        }
    }
}
