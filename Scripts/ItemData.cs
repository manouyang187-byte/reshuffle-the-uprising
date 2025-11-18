using UnityEngine;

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
    // public Sprite Icon; // 用于 UI 显示

    public ItemData(ItemType type, string name, string desc, bool isReward, EffectTiming timing)
    {
        Type = type;
        Name = name;
        Description = desc;
        IsReward = isReward;
        Timing = timing;
        // Icon = Resources.Load<Sprite>($"Items/{type.ToString()}"); // 自动加载图标
    }

    // 静态工厂方法，方便 ItemEffectManager 获取配置
    public static ItemData GetItem(ItemType type)
    {
        switch (type)
        {
            // 奖励
            case ItemType.Royal: return new ItemData(type, "皇家", "将一张数字牌升级为 JQK", true, EffectTiming.MainPhaseAction);
            case ItemType.Destiny: return new ItemData(type, "命运", "查看对手 4 张手牌", true, EffectTiming.MainPhaseStart);
            // ... 其他奖励 ...

            // 惩罚
            case ItemType.Plastic: return new ItemData(type, "塑料", "一张牌变为塑料牌", false, EffectTiming.NextRoundStart);
            case ItemType.Glass: return new ItemData(type, "玻璃", "一张牌变为玻璃牌", false, EffectTiming.NextRoundStart);
            // ... 其他惩罚 ...

            default: return null;
        }
    }
}