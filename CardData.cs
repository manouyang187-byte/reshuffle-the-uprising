using UnityEngine;

// 扑克牌的花色枚举
public enum Suit
{
    Spade,    // 黑桃
    Heart,    // 红桃
    Diamond,  // 方块
    Club      // 梅花
}

// 扑克牌的特殊状态
public enum CardType
{
    Normal,   // 正常牌
    Plastic,  // 塑料牌 (不参与点数计算)
    Glass,    // 玻璃牌 (后备阶段可能爆掉)
    Duplicated // 复制品 (回响道具)
}

[System.Serializable]
public class CardData
{
    // A=1, J=11, Q=12, K=13
    public int Rank { get; private set; }
    public Suit CardSuit { get; private set; }
    public CardType Type { get; set; } = CardType.Normal;
    public bool IsLocked { get; set; } = false;
    public CardData(int rank, Suit suit)
    {
        Rank = rank;
        CardSuit = suit;
        IsLocked = false;
    }
    // **[新增]** 用于 皇家(变K) 或 暴君(变随机人头)
    public void MutateRank(int newRank)
    {
        Rank = newRank;
   
    }

    public string GetResourcePath()
    {
        string suitPrefix = "";
        switch (CardSuit)
        {
            case Suit.Spade: suitPrefix = "S"; break;
            case Suit.Heart: suitPrefix = "H"; break;
            case Suit.Diamond: suitPrefix = "D"; break;
            case Suit.Club: suitPrefix = "C"; break;
        }
        return $"CardSprites/Cards/{suitPrefix}_{Rank}";
    }
}