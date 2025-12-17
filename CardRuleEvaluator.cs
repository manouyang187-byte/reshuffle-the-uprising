using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// 游戏中的所有赛项类型 (17个)
public enum GameRuleType
{
    TenHalf = 1,
    ThreeCardSequence = 2,
    SingleBid = 3,
    BlackRedWager = 4,
    BlackKing = 5,
    RedKing = 6,
    OddEvenBattle = 7,
    OddKing = 8,
    EvenKing = 9,
    FlushLeader = 10,
    PointChasm = 11,
    SmallCardBid = 12,
    SequenceKing = 13,
    MidnightTwelve = 14,
    SuitRoulette = 15,
    TenPointMine = 16,
    MirrorDuel = 17
}

/// <summary>
/// 结算结果的数据结构
/// </summary>
public class RuleResult
{
    // 爆牌状态 (MCL 数量爆牌或十点半点数爆牌)
    public bool IsPlayerABusted;
    public bool IsPlayerBBusted;

    // 原始得分 (用于比较)
    public float PlayerA_Score;
    public float PlayerB_Score;

    // --- 标准胜负 (用于大多数规则) ---
    // 1=A wins, 2=B wins, 0=Draw
    public int WinningPlayerID;

    // --- 自定义积分变动 (用于黑红博弈/奇偶之争) ---
    public int ScoreChangeA { get; set; } = 0;
    public int ScoreChangeB { get; set; } = 0;
    // GameManager 会检查此标志
    public bool UseCustomScoreChange { get; set; } = false;
}

/// <summary>
/// 静态类，包含所有赛项的配置和计算逻辑
/// </summary>
public static class CardRuleEvaluator
{
    #region 规则配置 (GameRuleConfig)

    /// <summary>
    /// 获取所有 17 个赛项的静态配置数据
    /// </summary>
    public static List<GameRuleData> GetAllRules()
    {
        var rules = new List<GameRuleData>();

        // 序号，赛项，最大放牌数 (MCL)，积分 (根据您提供的最终表格)
        rules.Add(new GameRuleData(GameRuleType.TenHalf, "十点半", 3, 3)); // 1.
        rules.Add(new GameRuleData(GameRuleType.ThreeCardSequence, "三牌定序", 3, 3)); // 2.
        rules.Add(new GameRuleData(GameRuleType.SingleBid, "单牌竞标", 1, 1)); // 3.
        rules.Add(new GameRuleData(GameRuleType.BlackRedWager, "黑红博弈", 999, 4) { HasInfiniteLimit = true }); // 4.
        rules.Add(new GameRuleData(GameRuleType.BlackKing, "黑王", 2, 2)); // 5.
        rules.Add(new GameRuleData(GameRuleType.RedKing, "红王", 2, 2)); // 6.
        rules.Add(new GameRuleData(GameRuleType.OddEvenBattle, "奇偶之争", 999, 4) { HasInfiniteLimit = true }); // 7.
        rules.Add(new GameRuleData(GameRuleType.OddKing, "奇王", 2, 2)); // 8.
        rules.Add(new GameRuleData(GameRuleType.EvenKing, "偶王", 2, 2)); // 9.
        rules.Add(new GameRuleData(GameRuleType.FlushLeader, "同花统领", 3, 2)); // 10.
        rules.Add(new GameRuleData(GameRuleType.PointChasm, "点数鸿沟", 2, 2)); // 11.
        rules.Add(new GameRuleData(GameRuleType.SmallCardBid, "小牌竞标", 3, 3)); // 12.
        rules.Add(new GameRuleData(GameRuleType.SequenceKing, "顺王", 999, 4) { HasInfiniteLimit = true }); // 13.
        rules.Add(new GameRuleData(GameRuleType.MidnightTwelve, "午夜十二", 3, 3)); // 14.
        rules.Add(new GameRuleData(GameRuleType.SuitRoulette, "花色轮盘", 2, 2)); // 15.
        rules.Add(new GameRuleData(GameRuleType.TenPointMine, "十点雷区", 999, 3) { HasInfiniteLimit = true }); // 16.
        rules.Add(new GameRuleData(GameRuleType.MirrorDuel, "镜像对决", 3, 3)); // 17.

        return rules;
    }

    #endregion

    #region 核心评估逻辑

    // --- 核心入口方法 ---
    public static RuleResult EvaluateSlot(SlotData slot)
    {
        RuleResult result = new RuleResult();

        // 1. 检查数量爆牌 (原逻辑)
        CheckCountBust(slot, out result.IsPlayerABusted, out result.IsPlayerBBusted);

        // **[新增]** 叠加火药效果 (强制爆牌)
        if (slot.ForceBustA) result.IsPlayerABusted = true;
        if (slot.ForceBustB) result.IsPlayerBBusted = true;

        // 2. 爆牌判定胜负 (原逻辑)
        if (result.IsPlayerABusted || result.IsPlayerBBusted)
        {
            // ... (原逻辑: 双爆平局, 单爆对方赢)
            // 注意：如果是火药导致的双爆，依然算平局
            if (result.IsPlayerABusted && result.IsPlayerBBusted) result.WinningPlayerID = 0;
            else if (result.IsPlayerABusted) result.WinningPlayerID = 2;
            else result.WinningPlayerID = 1;

            return ApplyBonusPoints(result, slot); // 应用王权加分
        }

        // 3. 正常规则判定
        result = EvaluateSpecificRule(slot);
        return ApplyBonusPoints(result, slot);
    }

    // **[新增]** 应用王权加分
    private static RuleResult ApplyBonusPoints(RuleResult result, SlotData slot)
    {
        if (slot.BonusWinPoints > 0)
        {
            // 只有赢家加分 (WinningPlayerID: 1=A, 2=B)
            // 注意：这里我们修改 ScoreChange，或者直接修改 WinPoints
            // 但 WinPoints 是 Rule 里的静态数据，不能改。
            // 我们可以在 RuleResult 里加个 ExtraScore 字段，或者直接在这里“作弊”改 RuleWinPoints? 
            // 不行，Rule 是共享的。
            // 最好的办法：Result 返回基础分，GM 那里去加 Bonus。
            // 但为了封装，我们假设 GameManager 会读取 slot.BonusWinPoints
        }
        return result;
    }

    /// <summary>
    /// 检查玩家是否超过了最大卡牌限制 (MCL)。
    /// </summary>
    private static void CheckCountBust(SlotData slot, out bool aBusted, out bool bBusted)
    {
        if (slot.Rule.HasInfiniteLimit)
        {
            aBusted = bBusted = false;
            return;
        }

        aBusted = slot.PlayerA_Cards.Count > slot.CurrentMaxCardLimit;
        bBusted = slot.PlayerB_Cards.Count > slot.CurrentMaxCardLimit;

        // TODO: 在 GameManager 中，如果 "火药" 惩罚激活，应在调用 EvaluateSlot 之前强行设置一方爆牌
    }

    /// <summary>
    /// 当没有数量爆牌时，执行特定规则的判定。
    /// </summary>
    private static RuleResult EvaluateSpecificRule(SlotData slot)
    {
        // 过滤掉所有规则中都不算分的“塑料牌”
        var cardsA = FilterPlastic(slot.PlayerA_Cards);
        var cardsB = FilterPlastic(slot.PlayerB_Cards);

        switch (slot.Rule.Type)
        {
            case GameRuleType.TenHalf:
                return Evaluate_TenHalf(cardsA, cardsB);
            case GameRuleType.ThreeCardSequence:
                return Evaluate_ThreeCardSequence(cardsA, cardsB);
            case GameRuleType.SingleBid:
                return Evaluate_SingleBid(cardsA, cardsB);
            case GameRuleType.BlackRedWager:
                return Evaluate_BlackRedWager(cardsA, cardsB);
            case GameRuleType.BlackKing:
                return Evaluate_CompareSum(cardsA, cardsB, c => IsBlack(c) ? GetStandardRankValue(c) : 0);
            case GameRuleType.RedKing:
                return Evaluate_CompareSum(cardsA, cardsB, c => IsRed(c) ? GetStandardRankValue(c) : 0);
            case GameRuleType.OddEvenBattle:
                return Evaluate_OddEvenBattle(cardsA, cardsB);
            case GameRuleType.OddKing:
                return Evaluate_CompareSum(cardsA, cardsB, c => IsOdd(c) ? GetStandardRankValue(c) : 0);
            case GameRuleType.EvenKing:
                return Evaluate_CompareSum(cardsA, cardsB, c => IsEven(c) ? GetStandardRankValue(c) : 0);
            case GameRuleType.FlushLeader:
                return Evaluate_FlushLeader(cardsA, cardsB);
            case GameRuleType.PointChasm:
                return Evaluate_PointChasm(cardsA, cardsB);
            case GameRuleType.SmallCardBid:
                return Evaluate_CompareSum(cardsA, cardsB, c => GetStandardRankValue(c) <= 7 ? GetStandardRankValue(c) : 0);
            case GameRuleType.SequenceKing:
                return Evaluate_SequenceKing(cardsA, cardsB);
            case GameRuleType.MidnightTwelve:
                return Evaluate_MidnightTwelve(cardsA, cardsB);
            case GameRuleType.SuitRoulette:
                // 需要从 SlotData 获取本回合的随机花色
                return Evaluate_SuitRoulette(cardsA, cardsB, slot.RandomSuit ?? Suit.Spade);
            case GameRuleType.TenPointMine:
                return Evaluate_TenPointMine(cardsA, cardsB);
            case GameRuleType.MirrorDuel:
                return Evaluate_MirrorDuel(cardsA, cardsB);

            default:
                return new RuleResult() { WinningPlayerID = 0 };
        }
    }

    #endregion

    #region 辅助工具方法

    // 过滤塑料牌
    private static List<CardData> FilterPlastic(List<CardData> cards) =>
        cards.Where(c => c.Type != CardType.Plastic).ToList();

    // 标准点数 (A=1...K=13)
    public static int GetStandardRankValue(CardData card) => card.Rank;

    // 颜色判断
    private static bool IsBlack(CardData card) => card.CardSuit == Suit.Spade || card.CardSuit == Suit.Club;
    private static bool IsRed(CardData card) => card.CardSuit == Suit.Heart || card.CardSuit == Suit.Diamond;

    // 奇偶判断
    private static bool IsOdd(CardData card) => GetStandardRankValue(card) % 2 != 0;
    private static bool IsEven(CardData card) => GetStandardRankValue(card) % 2 == 0;

    /// <summary>
    /// 通用比较方法：比较两组牌基于特定规则计算的总和。
    /// </summary>
    private static RuleResult Evaluate_CompareSum(List<CardData> playerA, List<CardData> playerB, System.Func<CardData, int> getValue)
    {
        var result = new RuleResult();
        result.PlayerA_Score = playerA.Sum(getValue);
        result.PlayerB_Score = playerB.Sum(getValue);
        return Evaluate_CompareSum(result); // 使用下方重载
    }

    /// <summary>
    /// 最终比较辅助方法：比较 result 中已计算好的 A_Score 和 B_Score
    /// </summary>
    private static RuleResult Evaluate_CompareSum(RuleResult result)
    {
        if (result.PlayerA_Score > result.PlayerB_Score) result.WinningPlayerID = 1;
        else if (result.PlayerB_Score > result.PlayerA_Score) result.WinningPlayerID = 2;
        else result.WinningPlayerID = 0;
        return result;
    }

    #endregion

    #region 17 规则实现

    // Rule 1: 十点半 (JQK=0.5, >10.5 爆)
    private static RuleResult Evaluate_TenHalf(List<CardData> playerA, List<CardData> playerB)
    {
        var result = new RuleResult();

        float scoreA = CalculateTenHalfScore(playerA, out result.IsPlayerABusted);
        float scoreB = CalculateTenHalfScore(playerB, out result.IsPlayerBBusted);

        result.PlayerA_Score = scoreA;
        result.PlayerB_Score = scoreB;

        if (result.IsPlayerABusted && result.IsPlayerBBusted) result.WinningPlayerID = 0;
        else if (result.IsPlayerABusted) result.WinningPlayerID = 2;
        else if (result.IsPlayerBBusted) result.WinningPlayerID = 1;
        else
        {
            float diffA = Mathf.Abs(10.5f - scoreA);
            float diffB = Mathf.Abs(10.5f - scoreB);

            if (diffA < diffB) result.WinningPlayerID = 1;
            else if (diffB < diffA) result.WinningPlayerID = 2;
            else result.WinningPlayerID = 0;
        }
        return result;
    }
    private static float CalculateTenHalfScore(List<CardData> cards, out bool isBusted)
    {
        float total = 0f;
        foreach (var card in cards)
        {
            if (card.Rank >= 11) total += 0.5f; // J, Q, K
            else total += card.Rank; // A-10
        }
        isBusted = total > 10.5f;
        return total;
    }

    // Rule 2: 三牌定序 (顺子 > 对子 > 单牌 > 不放)
    private enum HandType { None = 0, HighCard = 1, Pair = 2, Straight = 3 }
    private static RuleResult Evaluate_ThreeCardSequence(List<CardData> playerA, List<CardData> playerB)
    {
        var result = new RuleResult();
        var (typeA, scoreA) = GetSequenceHandType(playerA);
        var (typeB, scoreB) = GetSequenceHandType(playerB);

        result.PlayerA_Score = (int)typeA * 100 + scoreA; // 综合比较
        result.PlayerB_Score = (int)typeB * 100 + scoreB;

        return Evaluate_CompareSum(result);
    }
    private static (HandType, int) GetSequenceHandType(List<CardData> cards)
    {
        if (cards.Count == 0) return (HandType.None, 0);
        var sortedRanks = cards.Select(GetStandardRankValue).OrderBy(r => r).ToList();
        int score = sortedRanks.Max(); // 默认分数是最大单牌

        bool isPair = false;
        if (cards.Count >= 2)
        {
            var groups = sortedRanks.GroupBy(r => r).Where(g => g.Count() >= 2);
            if (groups.Any())
            {
                isPair = true;
                score = groups.Max(g => g.Key); // 最大对子的点数
            }
        }

        bool isStraight = false;
        if (cards.Count == 3 && sortedRanks[0] + 1 == sortedRanks[1] && sortedRanks[1] + 1 == sortedRanks[2])
        {
            isStraight = true;
            score = sortedRanks[2]; // 顺子分 (最大牌)
        }

        if (isStraight) return (HandType.Straight, score);
        if (isPair) return (HandType.Pair, score);
        return (HandType.HighCard, score);
    }

    // Rule 3: 单牌竞标 (不放(0) < 单牌(1-13))
    private static RuleResult Evaluate_SingleBid(List<CardData> playerA, List<CardData> playerB)
    {
        int scoreA = playerA.Count == 0 ? 0 : GetStandardRankValue(playerA[0]);
        int scoreB = playerB.Count == 0 ? 0 : GetStandardRankValue(playerB[0]);
        var result = new RuleResult { PlayerA_Score = scoreA, PlayerB_Score = scoreB };
        return Evaluate_CompareSum(result);
    }

    // Rule 4: 黑红博弈 (分别比较黑红，赢一项+2分)
    private static RuleResult Evaluate_BlackRedWager(List<CardData> playerA, List<CardData> playerB)
    {
        var result = new RuleResult { UseCustomScoreChange = true }; // 标记使用自定义积分

        int sumBlackA = playerA.Where(IsBlack).Sum(GetStandardRankValue);
        int sumBlackB = playerB.Where(IsBlack).Sum(GetStandardRankValue);
        int sumRedA = playerA.Where(IsRed).Sum(GetStandardRankValue);
        int sumRedB = playerB.Where(IsRed).Sum(GetStandardRankValue);

        // 比较黑色 (规则：黑红高于对手的一个加2积分，平不加，输扣)
        // 假设“输扣”=0分，赢+2分
        if (sumBlackA > sumBlackB) result.ScoreChangeA += 2;
        else if (sumBlackB > sumBlackA) result.ScoreChangeB += 2;

        if (sumRedA > sumRedB) result.ScoreChangeA += 2;
        else if (sumRedB > sumRedA) result.ScoreChangeB += 2;

        return result;
    }

    // Rule 5: 黑王 (已在 EvaluateSpecificRule 中通过 Evaluate_CompareSum 实现)
    // Rule 6: 红王 (已在 EvaluateSpecificRule 中通过 Evaluate_CompareSum 实现)

    // Rule 7: 奇偶之争 (类似黑红)
    private static RuleResult Evaluate_OddEvenBattle(List<CardData> playerA, List<CardData> playerB)
    {
        var result = new RuleResult { UseCustomScoreChange = true };

        int sumOddA = playerA.Where(IsOdd).Sum(GetStandardRankValue);
        int sumOddB = playerB.Where(IsOdd).Sum(GetStandardRankValue);
        int sumEvenA = playerA.Where(IsEven).Sum(GetStandardRankValue);
        int sumEvenB = playerB.Where(IsEven).Sum(GetStandardRankValue);

        if (sumOddA > sumOddB) result.ScoreChangeA += 2;
        else if (sumOddB > sumOddA) result.ScoreChangeB += 2;

        if (sumEvenA > sumEvenB) result.ScoreChangeA += 2;
        else if (sumEvenB > sumEvenA) result.ScoreChangeB += 2;

        return result;
    }

    // Rule 8: 奇王 (已在 EvaluateSpecificRule 中通过 Evaluate_CompareSum 实现)
    // Rule 9: 偶王 (已在 EvaluateSpecificRule 中通过 Evaluate_CompareSum 实现)

    // Rule 10: 同花统领
    private static RuleResult Evaluate_FlushLeader(List<CardData> playerA, List<CardData> playerB)
    {
        var flushDataA = GetFlushData(playerA);
        var flushDataB = GetFlushData(playerB);

        // 比较：花色数量 -> 花色优先级 -> 点数总和
        // 我们将此编码为单个分数
        float scoreA = flushDataA.Count * 1000 + flushDataA.Priority * 100 + flushDataA.Sum;
        float scoreB = flushDataB.Count * 1000 + flushDataB.Priority * 100 + flushDataB.Sum;

        var result = new RuleResult { PlayerA_Score = scoreA, PlayerB_Score = scoreB };
        return Evaluate_CompareSum(result);
    }

    private static (int Count, int Priority, int Sum) GetFlushData(List<CardData> cards)
    {
        if (cards.Count == 0) return (0, 0, 0);

        var groupedBySuit = cards.GroupBy(c => c.CardSuit)
            .Select(g => new {
                Suit = g.Key,
                Count = g.Count(),
                Sum = g.Sum(GetStandardRankValue),
                Priority = GetSuitPriority(g.Key)
            })
            // 规则：数量最多 -> 花色优先 (红黑方梅)
            .OrderByDescending(g => g.Count)
            .ThenByDescending(g => g.Priority)
            .First();

        return (groupedBySuit.Count, groupedBySuit.Priority, groupedBySuit.Sum);
    }

    // 花色优先级：红桃(4) > 黑桃(3) > 方片(2) > 梅花(1)
    private static int GetSuitPriority(Suit suit)
    {
        switch (suit)
        {
            case Suit.Heart: return 4;
            case Suit.Spade: return 3;
            case Suit.Diamond: return 2;
            case Suit.Club: return 1;
            default: return 0;
        }
    }

    // Rule 11: 点数鸿沟 (两张牌点数之差最大)
    private static RuleResult Evaluate_PointChasm(List<CardData> playerA, List<CardData> playerB)
    {
        var result = new RuleResult();
        result.PlayerA_Score = GetChasmScore(playerA);
        result.PlayerB_Score = GetChasmScore(playerB);
        return Evaluate_CompareSum(result);
    }
    private static int GetChasmScore(List<CardData> cards)
    {
        // 规则：必须是"两张牌"点数之差。如果牌不够 2 张，差值为 0。
        if (cards.Count < 2) return 0;

        int min = cards.Min(GetStandardRankValue);
        int max = cards.Max(GetStandardRankValue);
        return max - min;
    }

    // Rule 12: 小牌竞标 (已在 EvaluateSpecificRule 中通过 Evaluate_CompareSum 实现)

    // Rule 13: 顺王 (点数相连更多的赢)
    private static RuleResult Evaluate_SequenceKing(List<CardData> playerA, List<CardData> playerB)
    {
        var result = new RuleResult();
        result.PlayerA_Score = GetLongestSequence(playerA);
        result.PlayerB_Score = GetLongestSequence(playerB);
        return Evaluate_CompareSum(result);
    }
    private static int GetLongestSequence(List<CardData> cards)
    {
        if (cards.Count == 0) return 0;
        var ranks = cards.Select(GetStandardRankValue).Distinct().OrderBy(r => r).ToList();
        if (ranks.Count == 0) return 0;

        int maxStreak = 1;
        int currentStreak = 1;

        for (int i = 1; i < ranks.Count; i++)
        {
            if (ranks[i] == ranks[i - 1] + 1)
            {
                currentStreak++;
            }
            else
            {
                maxStreak = Mathf.Max(maxStreak, currentStreak);
                currentStreak = 1;
            }
        }
        return Mathf.Max(maxStreak, currentStreak);
    }

    // Rule 14: 午夜十二 (点数总和接近 12 的赢)
    private static RuleResult Evaluate_MidnightTwelve(List<CardData> playerA, List<CardData> playerB)
    {
        var result = new RuleResult();
        float sumA = playerA.Sum(GetStandardRankValue);
        float sumB = playerB.Sum(GetStandardRankValue);

        // 比较与 12 的距离 (分数越小越好)
        result.PlayerA_Score = Mathf.Abs(12 - sumA);
        result.PlayerB_Score = Mathf.Abs(12 - sumB);

        if (result.PlayerA_Score < result.PlayerB_Score) result.WinningPlayerID = 1;
        else if (result.PlayerB_Score < result.PlayerA_Score) result.WinningPlayerID = 2;
        else result.WinningPlayerID = 0;

        return result;
    }

    // Rule 15: 花色轮盘 (随机花色的牌总和大)
    private static RuleResult Evaluate_SuitRoulette(List<CardData> playerA, List<CardData> playerB, Suit randomSuit)
    {
        return Evaluate_CompareSum(playerA, playerB, c => c.CardSuit == randomSuit ? GetStandardRankValue(c) : 0);
    }

    // Rule 16: 十点雷区 (每超 10 得 +1 炸弹，炸弹数量相同点总小赢)
    private static RuleResult Evaluate_TenPointMine(List<CardData> playerA, List<CardData> playerB)
    {
        var result = new RuleResult();
        int sumA = playerA.Sum(GetStandardRankValue);
        int sumB = playerB.Sum(GetStandardRankValue);

        int bombsA = sumA / 10;
        int bombsB = sumB / 10;

        result.PlayerA_Score = bombsA; // 记录炸弹数
        result.PlayerB_Score = bombsB;

        if (bombsA > bombsB) result.WinningPlayerID = 1;
        else if (bombsB > bombsA) result.WinningPlayerID = 2;
        else // 炸弹数量相同
        {
            // 点总小赢
            if (sumA < sumB) result.WinningPlayerID = 1;
            else if (sumB < sumA) result.WinningPlayerID = 2;
            else result.WinningPlayerID = 0; // 炸弹和点数都相同
        }
        return result;
    }

    // Rule 17: 镜像对决 (A=13, K=1, 7=7)
    private static RuleResult Evaluate_MirrorDuel(List<CardData> playerA, List<CardData> playerB)
    {
        // 镜像点数 = 14 - 标准点数
        return Evaluate_CompareSum(playerA, playerB, c => 14 - GetStandardRankValue(c));
    }

    #endregion
}