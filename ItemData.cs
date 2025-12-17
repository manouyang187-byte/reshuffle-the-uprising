using UnityEngine;
public enum ItemTargetType
{
    None,       // 立即生效 (如护符, 命运)
    Card,       // 需要选择一张卡牌 (如皇家, 改命)
    Slot        // 需要选择一个赛项格 (如拓界, 王权)
}
// 道具效果触发的时机
public enum EffectTiming
{
    Immediate,      // 立即生效 (如护符)
    MainPhaseStart, // 主布置阶段开始时 (如命运, 暴君)
    MainPhaseAction,  // 主布置阶段中 (如皇家, 改命)
    ReservePhaseStart, // 后备阶段开始时 (如玻璃, 冰块)
    Resolution,     // 结算阶段 (如王权)
    NextRoundStart  // 下回合开始时 (如塑料)
}

// 所有奖励和惩罚的枚举
public enum ItemType
{
    // 奖励 (Rewards)
    Royal,
    Destiny,
    GhostHand,
    Exile,
    Amulet,
    ExpandMCL,  // 拓界
    Monarchy,   // 王权
    ChangeDestiny, // 改命
    Echo,       // 回响

    // 惩罚 (Punishments)
    Plastic,
    Glass,
    Gunpowder,
    Ice,
    Tyrant,
    Ruin        // 残骸
}

[System.Serializable]
public class ItemData
{
    public ItemType Type;
    public string Name;
    public string Description;
    public bool IsReward;
    public EffectTiming Timing;
    public ItemTargetType TargetType; // **[新增]** 目标类型

    public ItemData(ItemType type, string name, string desc, bool isReward, EffectTiming timing, ItemTargetType targetType = ItemTargetType.None)
    {
        Type = type;
        Name = name;
        Description = desc;
        IsReward = isReward;
        Timing = timing;
        TargetType = targetType;
    }

    // 静态工厂方法，方便 ItemEffectManager 获取配置
    public static ItemData GetItem(ItemType type)
    {
        switch (type)
        {
            // --- 奖励 (Rewards) ---
            case ItemType.Royal: return new ItemData(type, "皇家", "将一张数字牌升级为 K (点击手牌使用)", true, EffectTiming.MainPhaseAction, ItemTargetType.Card);
            case ItemType.Destiny: return new ItemData(type, "命运", "查看对手 4 张手牌 (点击使用)", true, EffectTiming.MainPhaseAction, ItemTargetType.None);
            case ItemType.GhostHand: return new ItemData(type, "鬼手", "召唤一张随机牌 (点击使用)", true, EffectTiming.MainPhaseAction, ItemTargetType.None);
            case ItemType.Exile: return new ItemData(type, "放逐", "销毁对手一张随机手牌 (点击使用)", true, EffectTiming.MainPhaseAction, ItemTargetType.None);
            case ItemType.Amulet: return new ItemData(type, "护符", "抵消下一次受到的惩罚 (自动生效)", true, EffectTiming.Immediate, ItemTargetType.None);
            case ItemType.ExpandMCL: return new ItemData(type, "拓界", "选择一个赛项格 MCL+1 (点击赛项使用)", true, EffectTiming.MainPhaseAction, ItemTargetType.Slot);
            case ItemType.Monarchy: return new ItemData(type, "王权", "指定赛项获胜积分+1 (点击赛项使用)", true, EffectTiming.MainPhaseStart, ItemTargetType.Slot);
            case ItemType.ChangeDestiny: return new ItemData(type, "改命", "弃掉一张牌并重抽 (点击卡牌使用)", true, EffectTiming.MainPhaseStart, ItemTargetType.Card);
            case ItemType.Echo: return new ItemData(type, "回响", "复制场上一张牌回手牌 (点击场上牌使用)", true, EffectTiming.ReservePhaseStart, ItemTargetType.None); // 特殊处理

            // --- 惩罚 (Punishments) ---
            // 注意：惩罚通常是自动生效 (TargetType.None)，时机通常是 NextRoundStart
            case ItemType.Plastic: return new ItemData(type, "塑料", "下回合一张手牌变为塑料牌", false, EffectTiming.NextRoundStart, ItemTargetType.None);
            case ItemType.Glass: return new ItemData(type, "玻璃", "下回合一张手牌变为玻璃牌", false, EffectTiming.NextRoundStart, ItemTargetType.None);
            case ItemType.Gunpowder: return new ItemData(type, "火药", "下回合随机赛项爆炸 (该赛项及右侧判负)", false, EffectTiming.NextRoundStart, ItemTargetType.None);
            case ItemType.Ice: return new ItemData(type, "冰块", "下回合随机赛项被冻结 (无法补牌)", false, EffectTiming.NextRoundStart, ItemTargetType.None);
            case ItemType.Tyrant: return new ItemData(type, "暴君", "下回合所有手牌变为随机人头牌", false, EffectTiming.NextRoundStart, ItemTargetType.None);
            case ItemType.Ruin: return new ItemData(type, "残骸", "下回合随机赛项最大放牌数 -1", false, EffectTiming.NextRoundStart, ItemTargetType.None);

            // 默认防错
            default: return new ItemData(type, "未知物品", "数据缺失", false, EffectTiming.Immediate, ItemTargetType.None);
        }
    }
}
