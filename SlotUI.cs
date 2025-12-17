using System.Collections.Generic;
using System.Linq; // 引入 Linq 用于排序
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SlotUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private TextMeshProUGUI ruleNameText;
    [SerializeField] private TextMeshProUGUI mclText;
    [SerializeField] private Image specialStatusIndicator;
    [SerializeField] private Transform playerA_CardContainer;
    [SerializeField] private Transform playerB_CardContainer;
    [SerializeField] private GameObject cardDisplayPrefab;
    [Header("Overlays")]
    // [新增] 拖拽放在 PlayerA 放牌区域上方的 Image
    [SerializeField] private Image playerA_DebuffOverlay;
    // [新增] 拖拽放在 PlayerB 放牌区域上方的 Image
    [SerializeField] private Image playerB_DebuffOverlay;
    // 自动获取或在 Inspector 中拖拽
    private VerticalLayoutGroup playerA_VLG;
    private VerticalLayoutGroup playerB_VLG;
    [Header("Score Display")]
    [Tooltip("玩家A放牌区的竖排积分文本")]
    [SerializeField] private TextMeshProUGUI playerA_ScoreText;
    [Tooltip("玩家B放牌区的竖排积分文本")]
    [SerializeField] private TextMeshProUGUI playerB_ScoreText;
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
            mclText.text = Data.Rule.HasInfiniteLimit ? "∞" : $"{Data.CurrentMaxCardLimit}";
        }

        if (specialStatusIndicator != null)
        {
            specialStatusIndicator.gameObject.SetActive(Data.State == SlotState.RewardPunishment);
        }

        RefreshCardDisplay();
        UpdateDebuffOverlays();
        UpdateRealtimeScore();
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
        // **[新增]** 优先处理道具目标选择
        if (GameManager.Instance != null && GameManager.Instance.IsTargetingMode)
        {
            GameManager.Instance.HandleTargetSelection(this);
            return;
        }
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
    private void UpdateDebuffOverlays()
    {
        // 假设惩罚逻辑：
        // PG_3 (火药): ForceBustA / ForceBustB 为 true
        // PG_4 (冰块): IsFrozen 为 true (通常是全场冻结或者指定方，这里假设 SlotData.IsFrozen 是针对该格子的通用状态，或者你可以根据逻辑区分)
        // PG_6 (残骸): MCLModifier < 0

        // 更新 Player A 这一侧的视觉 (这里简化处理，假设有些惩罚是针对 Slot 整体的)
        UpdateSingleOverlay(playerA_DebuffOverlay, true);
        UpdateSingleOverlay(playerB_DebuffOverlay, false);
    }

    private void UpdateSingleOverlay(Image overlay, bool isPlayerA)
    {
        if (overlay == null) return;

        Sprite spriteToSet = null;

        // 优先级判定：火药 > 冰块 > 残骸 (你可以根据需求调整显示优先级)

        // 检查火药
        bool isBust = isPlayerA ? Data.ForceBustA : Data.ForceBustB;
        if (isBust)
        {
            spriteToSet = UIResourceManager.GetSlotOverlay("Gunpowder"); // PG_3
        }
        // 检查冰块 (假设 IsFrozen 影响双方，或者你需要区分)
        else if (Data.IsFrozen)
        {
            spriteToSet = UIResourceManager.GetSlotOverlay("Ice"); // PG_4
        }
        // 检查残骸 (MCL 减少)
        else if (Data.MCLModifier < 0)
        {
            spriteToSet = UIResourceManager.GetSlotOverlay("Ruin"); // PG_6
        }

        if (spriteToSet != null)
        {
            overlay.sprite = spriteToSet;
            overlay.gameObject.SetActive(true);
            // 设置透明度
            Color c = overlay.color;
            c.a = 0.5f;
            overlay.color = c;
        }
        else
        {
            overlay.gameObject.SetActive(false);
        }
    }
    private void UpdateRealtimeScore()
    {
        if (Data == null || Data.Rule == null) return;
        // 格式化数字，去掉多余的0 (例如 10.5 或 8)
        string scoreStr = Data.Rule.WinPoints.ToString("0.##");
        if (playerA_ScoreText != null)
        {
            playerA_ScoreText.text = ConvertToVerticalString("获胜奖励"+scoreStr);
        }

        if (playerB_ScoreText != null)
        {
            playerB_ScoreText.text =  ConvertToVerticalString("获胜奖励" + scoreStr);
        }
    }

    // 辅助方法：将数字或文本转换为竖排格式
    private string ConvertToVerticalString(string info)
    {
    
        // 在每个字符中间插入换行符
        return string.Join("\n", info.ToCharArray());
    }

}