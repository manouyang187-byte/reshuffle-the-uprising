using UnityEngine;
using System.Linq;

public class ItemEffectManager : MonoBehaviour
{
    public static ItemEffectManager Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// 在游戏流程的特定阶段，检查并应用效果。
    /// </summary>
    public void ApplyEffects(GameManager manager, EffectTiming timing)
    {
        foreach (var player in new[] { manager.PlayerA, manager.PlayerB })
        {
            if (timing == EffectTiming.NextRoundStart)
            {
                ApplyPunishments(player);
            }

            foreach (var item in player.ItemSlots.Where(i => i.Timing == timing))
            {
                ExecuteEffect(player, item, manager);
            }
        }
    }

    /// <summary>
    /// 应用玩家身上所有待处理的惩罚。
    /// </summary>
    private void ApplyPunishments(PlayerProfile targetPlayer)
    {
        // 注意：这里 targetPlayer 是受到惩罚的人
        foreach (var punishment in targetPlayer.ActivePunishments)
        {
            // **修正**：使用 CurrentHand 替代 MainHand
            if (targetPlayer.Hand.CurrentHand.Count == 0) continue;

            switch (punishment.Type)
            {
                case ItemType.Plastic:
                    // 塑料：下一回合手牌任意一张牌变成塑料牌
                    // **修正**：
                    var randomCard = targetPlayer.Hand.CurrentHand.FirstOrDefault();
                    if (randomCard != null)
                    {
                        randomCard.Type = CardType.Plastic;
                        Debug.Log($"玩家 {targetPlayer.PlayerID} 的一张牌变成了塑料牌！");
                    }
                    break;

                case ItemType.Glass:
                    // 玻璃：下一回合手牌任意一张牌变成玻璃牌
                    // **修正**：
                    var randomCardB = targetPlayer.Hand.CurrentHand.FirstOrDefault();
                    if (randomCardB != null)
                    {
                        randomCardB.Type = CardType.Glass;
                    }
                    break;

                case ItemType.Tyrant:
                    // 暴君：手牌中所有牌变成随机人头牌
                    // **修正**：
                    foreach (var card in targetPlayer.Hand.CurrentHand)
                    {
                        int newRank = Random.Range(11, 14); // 随机 J, Q, K
                        // TODO: 需要在 CardData 中添加一个 MutateRank(int newRank) 方法
                        // 临时方案：
                        // card.Rank = newRank; // (如果 Rank 是 private set, 则此方案无效)
                        Debug.LogWarning("暴君效果需要 CardData 支持修改 Rank。");
                    }
                    break;

                    // ... 其他惩罚 ...
            }
        }
        targetPlayer.ActivePunishments.Clear();
    }

    /// <summary>
    /// 执行单个道具的效果。
    /// </summary>
    private void ExecuteEffect(PlayerProfile owner, ItemData item, GameManager manager)
    {
        switch (item.Type)
        {
            case ItemType.Destiny:
                // 命运：查看对手 4 张手牌
                PlayerProfile opponent = (owner == manager.PlayerA) ? manager.PlayerB : manager.PlayerA;
                // **修正**：使用 CurrentHand
                var top4Cards = opponent.Hand.CurrentHand.Take(4).ToList();
                // TODO: 触发一个 UI 事件，显示 top4Cards
                Debug.Log($"玩家 {owner.PlayerID} 使用了命运！");
                break;

            case ItemType.ExpandMCL:
                // 拓界：选择一个赛项格 MCL+1
                // TODO: 需要一个 UI 让玩家选择赛项格
                Debug.Log($"玩家 {owner.PlayerID} 使用了拓界！");
                break;

                // ... 其他奖励 ...
        }
    }
}