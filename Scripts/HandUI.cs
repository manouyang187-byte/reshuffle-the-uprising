using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI; // 确保引入 UI 命名空间

[RequireComponent(typeof(HorizontalLayoutGroup))] // 确保组件存在
public class HandUI : MonoBehaviour
{
    [SerializeField] private GameObject cardPrefab;
    private List<CardUI> handCards = new List<CardUI>();

    [Header("Layout Settings")]
    [Tooltip("在 Unity 编辑器中设置的卡牌预制件的宽度")]
    [SerializeField] private float cardWidth = 160f; // 替换为你卡牌的实际宽度

    private HorizontalLayoutGroup layoutGroup;
    private RectTransform containerRect;

    public PlayerProfile Owner { get; set; }

    private void Awake()
    {
        // 自动获取必要的组件
        layoutGroup = GetComponent<HorizontalLayoutGroup>();
        containerRect = GetComponent<RectTransform>();
    }

    /// <summary>
    /// DealNewHand 会在 HandManager.OnHandUpdated 时被调用
    /// </summary>
    public void DealNewHand(List<CardData> newCards)
    {
        ClearHand();
        // newCards 列表已经由 HandManager.cs 排序
        foreach (var data in newCards)
        {
            AddCardToHand(data);
        }

        // 在所有卡牌都添加完毕后，更新布局
        UpdateHandLayout();
    }

    public CardUI AddCardToHand(CardData data)
    {
        if (cardPrefab == null) return null;

        GameObject go = Instantiate(cardPrefab, transform);
        CardUI cardUI = go.GetComponent<CardUI>();

        if (cardUI == null)
        {
            Destroy(go);
            return null;
        }

        cardUI.Initialize(data);
        cardUI.CurrentHand = this;
        cardUI.CurrentSlot = null;
        handCards.Add(cardUI);

        return cardUI;
    }

    public void RemoveCard(CardUI card)
    {
        if (handCards.Contains(card))
        {
            handCards.Remove(card);
            // 注意：HandManager 会触发 DealNewHand，所以我们只在那里更新
        }
    }

    private void ClearHand()
    {
        foreach (var card in handCards)
        {
            if (card != null && card.gameObject != null)
            {
                Destroy(card.gameObject);
            }
        }
        handCards.Clear();
    }

    /// <summary>
    /// 计算并应用手牌布局（间距或重叠）
    /// </summary>
    private void UpdateHandLayout()
    {
        if (layoutGroup == null || containerRect == null || handCards.Count == 0 || cardWidth <= 0)
        {
            if (layoutGroup != null) layoutGroup.spacing = 0; // 默认
            return;
        }

        // 确保渲染顺序正确 (HandManager 已经排好序，这里按顺序设置 index)
        for (int i = 0; i < handCards.Count; i++)
        {
            handCards[i].transform.SetSiblingIndex(i);
        }

        float containerWidth = containerRect.rect.width;
        float totalCardWidth = cardWidth * handCards.Count;

        if (totalCardWidth <= containerWidth)
        {
            // --- 情况 1: 卡牌总宽度 < 容器宽度 (均匀分布) ---
            layoutGroup.childAlignment = TextAnchor.MiddleCenter;
            float freeSpace = containerWidth - totalCardWidth;
            float spacing;
            if (handCards.Count > 1)
            {
                spacing = freeSpace / (handCards.Count - 1);
            }
            else
            {
                spacing = 0; // 只有一张牌，居中即可
            }
            layoutGroup.spacing = spacing;
        }
        else
        {
            // --- 情况 2: 卡牌总宽度 > 容器宽度 (重叠) ---
            layoutGroup.childAlignment = TextAnchor.MiddleLeft;
            float overlapNeeded = totalCardWidth - containerWidth;
            float overlapPerCard = overlapNeeded / (handCards.Count - 1);
            layoutGroup.spacing = -overlapPerCard;
        }
    }
}