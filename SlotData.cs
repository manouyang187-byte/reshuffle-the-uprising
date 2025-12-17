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
    // 基础 MCL (来自规则)
    private int baseMCL;
    // **[新增]** MCL 修正值 (拓界+1, 残骸-1)
    public int MCLModifier { get; set; } = 0;
    public int CurrentMaxCardLimit
    {
        get { return Rule.HasInfiniteLimit ? 999 : (baseMCL + MCLModifier); }
        // 为了兼容旧代码的 setting，保留 setter，但主要通过 Modifier 控制
        set { baseMCL = value; }
    }
    // 玩家 A 和 B 在此格子放置的牌
    public List<CardData> PlayerA_Cards { get; private set; } = new List<CardData>();
    public List<CardData> PlayerB_Cards { get; private set; } = new List<CardData>();

    // **新增修正**：用于“花色轮盘”规则
    public Suit? RandomSuit { get; set; } = null;
    // **[新增]** 状态标记
    public bool IsFrozen { get; set; } = false; // 冰块效果
    public int BonusWinPoints { get; set; } = 0; // 王权效果
    public bool ForceBustA { get; set; } = false; // 火药效果 A
    public bool ForceBustB { get; set; } = false; // 火药效果 B
    public SlotData(GameRuleData rule)
    {
        Rule = rule;
        CurrentMaxCardLimit = rule.BaseMaxCardLimit;
    }
    public void ResetRoundStatus()
    {
        MCLModifier = 0;
        IsFrozen = false;
        BonusWinPoints = 0;
        ForceBustA = false;
        ForceBustB = false;
        PlayerA_Cards.Clear();
        PlayerB_Cards.Clear();
        State = SlotState.Normal; // 重置奖励格状态，GameManager 会重新随机
    }
}