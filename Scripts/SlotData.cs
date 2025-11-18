using System.Collections.Generic;

// 赛项格子的特殊状态
public enum SlotState
{
    Normal,
    RewardPunishment // 奖励/惩罚格
}

[System.Serializable]
public class SlotData
{
    public GameRuleData Rule;
    public SlotState State { get; set; } = SlotState.Normal;
    public int CurrentMaxCardLimit { get; set; }

    // 玩家 A 和 B 在此格子放置的牌
    public List<CardData> PlayerA_Cards { get; private set; } = new List<CardData>();
    public List<CardData> PlayerB_Cards { get; private set; } = new List<CardData>();

    // **新增修正**：用于“花色轮盘”规则
    public Suit? RandomSuit { get; set; } = null;

    public SlotData(GameRuleData rule)
    {
        Rule = rule;
        CurrentMaxCardLimit = rule.BaseMaxCardLimit;
    }
}