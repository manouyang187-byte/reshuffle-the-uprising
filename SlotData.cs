using System.Collections.Generic;

[System.Serializable]
public class SlotData
{
    public GameRuleData Rule;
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
    public int BonusWinPoints { get; set; } = 0; // 王权效果

    public SlotData(GameRuleData rule)
    {
        Rule = rule;
        CurrentMaxCardLimit = rule.BaseMaxCardLimit;
    }
    public void ResetRoundStatus()
    {
        MCLModifier = 0;
        BonusWinPoints = 0;
        PlayerA_Cards.Clear();
        PlayerB_Cards.Clear();
    }
}