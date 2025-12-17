using UnityEngine;

public class PlacementManager : MonoBehaviour
{
    public static PlacementManager Instance { get; private set; }

    // 跟踪当前被选中的卡牌数据
    public CardData SelectedCard { get; private set; }
    // 跟踪当前是哪个玩家选中了卡牌
    public PlayerProfile CurrentPlayer { get; private set; }

    // 引用游戏管理器的公共引用
    [SerializeField] private GameManager gameManager;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // 确保 PlacementManager 可用
    private void Start()
    {
        if (gameManager == null)
        {
            gameManager = GameManager.Instance;
            if (gameManager == null) Debug.LogError("PlacementManager 无法找到 GameManager 实例!");
        }
    }

    /// <summary>
    /// 当玩家在手牌 UI 中点击一张卡牌时调用。
    /// </summary>
    /// <param name="player">当前正在操作的玩家</param>
    /// <param name="card">被选中的卡牌</param>
    public void SelectCard(PlayerProfile player, CardData card)
    {
        if (gameManager == null ||
           (gameManager.CurrentPhase != GamePhase.MainPlacement &&
            gameManager.CurrentPhase != GamePhase.ReservePhase))
        {
            Debug.LogWarning("当前阶段无法放置卡牌");
            return;
        }

        if (SelectedCard == card)
        {
            // 如果再次点击同一张牌，则取消选择
            DeselectCard();
        }
        else
        {
            // 选择新卡牌
            SelectedCard = card;
            CurrentPlayer = player;
            Debug.Log($"玩家 {player.PlayerID} 选中了卡牌: {card.Rank}{card.CardSuit}");
            // TODO: 触发 UI 事件，高亮显示被选中的 SelectedCard
        }
    }

    /// <summary>
    /// 取消卡牌的选择状态。
    /// </summary>
    public void DeselectCard()
    {
        SelectedCard = null;
        CurrentPlayer = null;
        Debug.Log("取消选择卡牌。");
        // TODO: 触发 UI 事件，取消高亮显示
    }

    /// <summary>
    /// 当玩家选择一张卡牌后，点击要放置的 Slot UI 时调用。
    /// </summary>
    /// <param name="slot">目标赛项的数据结构</param>
    public bool PlaceCard(SlotData slot)
    {
        if (SelectedCard == null || CurrentPlayer == null)
        {
            Debug.LogWarning("请先选择一张卡牌。");
            return false;
        }

        //// 在本地缓存当前玩家引用，避免后面 DeselectCard() 把 CurrentPlayer 置空后再访问
        PlayerProfile player = CurrentPlayer;
        // **[新增]** 检查冰块效果
        // 如果是后备阶段，且赛项被冻结
        if (gameManager.CurrentPhase == GamePhase.ReservePhase && slot.IsFrozen)
        {
            Debug.LogWarning($"赛项 {slot.Rule.RuleName} 已被冰冻，后备阶段无法放置！");
            DeselectCard();
            return false;
        }

        //// 1. 检查 MCL 限制
        //int currentCount = (player == gameManager.PlayerA) ? slot.PlayerA_Cards.Count : slot.PlayerB_Cards.Count;

        //if (currentCount >= slot.CurrentMaxCardLimit && !slot.Rule.HasInfiniteLimit)
        //{
        //    Debug.LogWarning($"放置失败，赛项 [{slot.Rule.RuleName}] 已达到最大放牌数 ({slot.CurrentMaxCardLimit} 张)。");
        //    DeselectCard();
        //    return false;
        //}

        //// 2. 将卡牌从玩家手牌中移除
        player.Hand.RemoveCard(SelectedCard);

        // 3. 将卡牌添加到 SlotData 中
        if (player == gameManager.PlayerA)
        {
            slot.PlayerA_Cards.Add(SelectedCard);
        }
        else
        {
            slot.PlayerB_Cards.Add(SelectedCard);
        }

        //Debug.Log($"玩家 {player.PlayerID} 成功放置 {SelectedCard.Rank}{SelectedCard.CardSuit} 到 [{slot.Rule.RuleName}]。");

        //// 4. 通知 GameManager 检查阶段是否需要转换 (主布置 -> 后备)
        //gameManager.CheckPhaseTransition();

        //// 5. 通知 UI 刷新 (手牌和 Slot 都有变化)
        player.Hand.NotifyHandUpdated();

        //// 6. 清除选择状态
        DeselectCard();

        //// 通知 SlotUI 更新显示
        UpdateSlotUI(slot);

        return true;
    }

    /// <summary>
    /// 通知所有 SlotUI 更新显示（找到对应的 SlotUI 并更新）
    /// </summary>
    private void UpdateSlotUI(SlotData slot)
    {
        // 使用新的 FindObjectsByType 方法，不排序以获得更好的性能
        SlotUI[] allSlots = FindObjectsByType<SlotUI>(FindObjectsSortMode.None);
        foreach (var slotUI in allSlots)
        {
            if (slotUI.Data == slot)
            {
                slotUI.UpdateUI();
                break;
            }
        }
    }
}
