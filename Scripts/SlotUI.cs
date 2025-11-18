using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using TMPro;
using System.Linq; // 引入 Linq 用于排序

public class SlotUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private TextMeshProUGUI ruleNameText;
    [SerializeField] private TextMeshProUGUI mclText;
    [SerializeField] private Image specialStatusIndicator;
    [SerializeField] private Transform playerA_CardContainer;
    [SerializeField] private Transform playerB_CardContainer;
    [SerializeField] private GameObject cardDisplayPrefab;

    // 自动获取或在 Inspector 中拖拽
    private VerticalLayoutGroup playerA_VLG;
    private VerticalLayoutGroup playerB_VLG;

    public SlotData Data { get; private set; }

    private void Awake()
    {
        // 自动获取布局组件
        if (playerA_CardContainer != null)
        {
            playerA_VLG = playerA_CardContainer.GetComponent<VerticalLayoutGroup>();
            // 设置 P1 (A) 的固定布局
            playerA_VLG.spacing = -160f;
            playerA_VLG.childAlignment = TextAnchor.UpperCenter; // 上到下
        }
        if (playerB_CardContainer != null)
        {
            playerB_VLG = playerB_CardContainer.GetComponent<VerticalLayoutGroup>();
            // 设置 P2 (B) 的固定布局
            playerB_VLG.spacing = -160f;
            playerB_VLG.childAlignment = TextAnchor.LowerCenter; // 下到上
        }
    }

    public void Initialize(SlotData data)
    {
        if (data == null)
        {
            Debug.LogError("SlotUI: 尝试用null数据初始化！");
            return;
        }
        Data = data;
        UpdateUI();
    }

    public void UpdateUI()
    {
        if (Data == null) return;

        if (ruleNameText != null && Data.Rule != null)
        {
            ruleNameText.text = Data.Rule.RuleName;
        }

        if (mclText != null && Data.Rule != null)
        {
            mclText.text = Data.Rule.HasInfiniteLimit ? "MCL: ∞" : $"MCL: {Data.CurrentMaxCardLimit}";
        }

        if (specialStatusIndicator != null)
        {
            specialStatusIndicator.gameObject.SetActive(Data.State == SlotState.RewardPunishment);
        }

        RefreshCardDisplay();
    }

    /// <summary>
    /// 负责清理、排序和实例化卡牌
    /// </summary>
    private void RefreshCardDisplay()
    {
        if (Data == null) return;

        // --- 刷新玩家 A ---
        if (playerA_CardContainer != null)
        {
            // 1. 清理旧卡牌
            foreach (Transform child in playerA_CardContainer)
            {
                Destroy(child.gameObject);
            }

            // 2. 排序 (P1: 从大到小)
            var sortedA = Data.PlayerA_Cards.OrderByDescending(c => c.Rank);

            // 3. 实例化
            foreach (var card in sortedA)
            {
                CreateCardDisplay(card, playerA_CardContainer);
            }
        }

        // --- 刷新玩家 B ---
        if (playerB_CardContainer != null)
        {
            // 1. 清理旧卡牌
            foreach (Transform child in playerB_CardContainer)
            {
                Destroy(child.gameObject);
            }

            // 2. 排序 (P2: 从大到小)
            // (VLG 的 LowerCenter 对齐方式会自动将第一个 (最大的) 放在最下面)
            var sortedB = Data.PlayerB_Cards.OrderByDescending(c => c.Rank);

            // 3. 实例化
            foreach (var card in sortedB)
            {
                CreateCardDisplay(card, playerB_CardContainer);
            }
        }
    }

    private GameObject CreateCardDisplay(CardData card, Transform parent)
    {
        if (card == null) return null;

        if (cardDisplayPrefab != null)
        {
            GameObject cardObj = Instantiate(cardDisplayPrefab, parent);
            CardUI cardUI = cardObj.GetComponent<CardUI>();
            if (cardUI != null)
            {
                cardUI.Initialize(card);
                cardUI.CurrentSlot = this;
                cardUI.CurrentHand = null;
            }
            // 确保卡牌有 LayoutElement (VLG 需要这个)
            if (cardObj.GetComponent<LayoutElement>() == null)
            {
                cardObj.AddComponent<LayoutElement>();
            }
            return cardObj;
        }
        else
        {
            GameObject cardObj = new GameObject($"Card_{card.CardSuit}_{card.Rank}");
            cardObj.transform.SetParent(parent);
            Text text = cardObj.AddComponent<Text>();
            text.text = $"{card.CardSuit}{card.Rank}";
            text.fontSize = 20;
            return cardObj;
        }
    }

    /// <summary>
    /// 点击赛项格，尝试放置卡牌
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (Data == null || Data.Rule == null) return;
        if (PlacementManager.Instance == null) return;

        bool success = PlacementManager.Instance.PlaceCard(Data);

        // 注意: PlacementManager.PlaceCard 成功后会自动调用 UpdateSlotUI
        // 但 PlaceCard 方法中必须调用 slotUI.UpdateUI() 来刷新
        // (在你的 PlacementManager.cs 中，你调用了 UpdateSlotUI(slot)，这是正确的)
        if (!success)
        {
            Debug.LogWarning("卡牌放置失败");
        }
    }

    private PlayerProfile GetPlayerFromCard(CardUI cardUI)
    {
        if (GameManager.Instance == null || cardUI == null || cardUI.Data == null) return null;

        if (GameManager.Instance.PlayerA != null &&
            GameManager.Instance.PlayerA.Hand != null &&
            GameManager.Instance.PlayerA.Hand.CurrentHand.Contains(cardUI.Data))
        {
            return GameManager.Instance.PlayerA;
        }

        if (GameManager.Instance.PlayerB != null &&
            GameManager.Instance.PlayerB.Hand != null &&
            GameManager.Instance.PlayerB.Hand.CurrentHand.Contains(cardUI.Data))
        {
            return GameManager.Instance.PlayerB;
        }

        return null;
    }
}