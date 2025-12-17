using System.Collections.Generic;

// 游戏中的所有赛项类型

[System.Serializable]
public class GameRuleData
{
    public GameRuleType Type;
    public string RuleName;
    public string Description;
    public int BaseMaxCardLimit; // MCL：最大放牌数
    public int WinPoints;        // 获胜基础积分

    // 可添加特殊属性，例如：
    public bool HasSpecialScoring; // 例如十点半 JQK = 0.5
    public bool HasInfiniteLimit;  // 例如黑红博弈 MCL=∞

    // 默认构造函数用于初始化所有规则数据
    public GameRuleData(GameRuleType type, string name, int mcl, int points)
    {
        Type = type;
        RuleName = name;
        BaseMaxCardLimit = mcl;
        WinPoints = points;
        HasInfiniteLimit = (mcl == 999); // 使用 999 代表无限
    }

    // 静态方法（在 CardRuleEvaluator 中更合适）用于获取所有规则配置
}
public static class GameRuleConfig
{
    // 定义所有赛项的配置列表
    public static List<GameRuleData> GetAllRules()
    {
        var rules = new List<GameRuleData>();

        // 序号，赛项，最大放牌数 (MCL)，积分
        rules.Add(new GameRuleData(GameRuleType.TenHalf, "十点半", 3, 3)); // 1.
        rules.Add(new GameRuleData(GameRuleType.ThreeCardSequence, "三牌定序", 3, 3) { HasSpecialScoring = true }); // 2. (规则指定 MCL=3)
        rules.Add(new GameRuleData(GameRuleType.SingleBid, "单牌竞标", 1, 1) { HasSpecialScoring = true }); // 3. (规则指定 MCL=1)
        rules.Add(new GameRuleData(GameRuleType.BlackRedWager, "黑红博弈", 999, 4) { HasInfiniteLimit = true }); // 4. (∞)
        rules.Add(new GameRuleData(GameRuleType.BlackKing, "黑王", 2, 2) { HasSpecialScoring = true }); // 5. (规则指定 MCL=2)
        rules.Add(new GameRuleData(GameRuleType.RedKing, "红王", 2, 2) { HasSpecialScoring = true }); // 6. (规则指定 MCL=2)
        rules.Add(new GameRuleData(GameRuleType.OddEvenBattle, "奇偶之争", 999, 4) { HasInfiniteLimit = true }); // 7. (∞)
        rules.Add(new GameRuleData(GameRuleType.OddKing, "奇王", 2, 2) { HasSpecialScoring = true }); // 8. (规则指定 MCL=2)
        rules.Add(new GameRuleData(GameRuleType.EvenKing, "偶王", 2, 2) { HasSpecialScoring = true }); // 9. (规则指定 MCL=2)
        rules.Add(new GameRuleData(GameRuleType.FlushLeader, "同花统领", 3, 2) { HasSpecialScoring = true }); // 10. (规则指定 MCL=3)
        rules.Add(new GameRuleData(GameRuleType.PointChasm, "点数鸿沟", 2, 2) { HasSpecialScoring = true }); // 11. (规则指定 MCL=2)
        rules.Add(new GameRuleData(GameRuleType.SmallCardBid, "小牌竞标", 3, 3)); // 12. (MCL=3)
        rules.Add(new GameRuleData(GameRuleType.SequenceKing, "顺王", 999, 4) { HasInfiniteLimit = true }); // 13. (∞)
        rules.Add(new GameRuleData(GameRuleType.MidnightTwelve, "午夜十二", 3, 3)); // 14. (MCL=3)
        rules.Add(new GameRuleData(GameRuleType.SuitRoulette, "花色轮盘", 2, 2) { HasSpecialScoring = true }); // 15. (规则指定 MCL=2)
        rules.Add(new GameRuleData(GameRuleType.TenPointMine, "十点雷区", 999, 3) { HasInfiniteLimit = true }); // 16. (∞)
        rules.Add(new GameRuleData(GameRuleType.MirrorDuel, "镜像对决", 3, 3)); // 17. (MCL=3)

        return rules;
    }
}