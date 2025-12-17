// ItemEffectManager.cs
using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public class ItemEffectManager : MonoBehaviour
{
    public static ItemEffectManager Instance { get; private set; }

    private void Awake() { Instance = this; }

    // --- 惩罚应用逻辑 (在回合开始或特定阶段调用) ---
    public void ApplyPunishments(GameManager manager)
    {
        ApplyPlayerPunishments(manager.PlayerA, manager);
        ApplyPlayerPunishments(manager.PlayerB, manager);
    }

    private void ApplyPlayerPunishments(PlayerProfile player, GameManager manager)
    {
        if (player.ActivePunishments.Count == 0) return;

        // 复制列表以避免遍历时修改集合
        var punishments = new List<ItemData>(player.ActivePunishments);

        foreach (var p in punishments)
        {
            switch (p.Type)
            {
                case ItemType.Plastic: // 塑料：一张牌变塑料
                    MutateRandomCard(player, CardType.Plastic);
                    break;
                case ItemType.Glass: // 玻璃：一张牌变玻璃
                    MutateRandomCard(player, CardType.Glass);
                    break;
                case ItemType.Tyrant: // 暴君：全手牌变随机 JQK
                    foreach (var card in player.Hand.CurrentHand)
                    {
                        card.MutateRank(Random.Range(11, 14));
                    }
                    player.Hand.NotifyHandUpdated();
                    Debug.Log($"玩家 {player.PlayerID} 遭受暴君惩罚，手牌全变人头牌！");
                    break;
                case ItemType.Ruin: // 残骸：随机赛项 MCL -1
                    var randomSlot = manager.GetRandomSlot();
                    if (randomSlot != null)
                    {
                        randomSlot.MCLModifier -= 1;
                        Debug.Log($"玩家 {player.PlayerID} 遭受残骸惩罚，赛项 {randomSlot.Rule.RuleName} MCL-1");
                        manager.UpdateAllSlotsUI(); // 需在GM中实现或通过事件
                    }
                    break;
                case ItemType.Gunpowder: // 火药：随机赛项爆牌
                    // 逻辑较复杂，我们标记 SlotData，在结算时处理
                    var boomSlot = manager.GetRandomSlot();
                    if (boomSlot != null)
                    {
                        if (player == manager.PlayerA) boomSlot.ForceBustA = true;
                        else boomSlot.ForceBustB = true;

                        // 规则：该赛项与右侧赛项同时判负
                        // 获取索引
                        int index = manager.GetSlotIndex(boomSlot);
                        if (index != -1 && index + 1 < 3) // 如果有右侧赛项
                        {
                            var rightSlot = manager.GetSlotDataByIndex(index + 1);
                            if (rightSlot != null)
                            {
                                if (player == manager.PlayerA) rightSlot.ForceBustA = true;
                                else rightSlot.ForceBustB = true;
                            }
                        }
                        Debug.Log($"玩家 {player.PlayerID} 遭受火药惩罚！");
                    }
                    break;
                case ItemType.Ice: // 冰块：后备阶段随机赛项不能补牌
                    var iceSlot = manager.GetRandomSlot();
                    if (iceSlot != null)
                    {
                        iceSlot.IsFrozen = true;
                        Debug.Log($"玩家 {player.PlayerID} 遭受冰块惩罚，赛项 {iceSlot.Rule.RuleName} 被冻结！");
                        // 需刷新UI显示冻结状态
                    }
                    break;
            }
        }
        // 惩罚是一次性的，应用后在 GameManager 结算后清除，这里保留列表直到结算完成显示UI
    }

    private void MutateRandomCard(PlayerProfile player, CardType type)
    {
        if (player.Hand.GetHandCount() > 0)
        {
            int idx = Random.Range(0, player.Hand.GetHandCount());
            var card = player.Hand.CurrentHand[idx];
            card.Type = type;
            player.Hand.NotifyHandUpdated();
            Debug.Log($"玩家 {player.PlayerID} 的一张牌变成了 {type}");
        }
    }

    // --- 奖励效果执行 ---

    // 1. 立即生效类 (TargetType.None)
    public void ExecuteImmediateEffect(PlayerProfile user, ItemData item)
    {
        switch (item.Type)
        {
            case ItemType.Destiny: // 命运：看对手4张牌
                // 这里需要调用 UI 显示。为了解耦，我们触发一个事件或调用 GM
                GameManager.Instance.ShowOpponentTopCards(user, 4);
                break;
            case ItemType.GhostHand: // 鬼手：召唤一张随机牌
                var newCard = DeckManager.Instance.DrawSingleCard();
                user.Hand.AddCard(newCard);
                Debug.Log($"玩家 {user.PlayerID} 使用鬼手获得一张 {newCard.CardSuit}{newCard.Rank}");
                break;
            case ItemType.ChangeDestiny: // 改命：弃1抽1 (逻辑上需要选牌，如果做成随机弃牌则在此处)
                // 如果是选牌弃掉，应该归类为 TargetType.Card。这里假设是随机弃一张
                if (user.Hand.GetHandCount() > 0)
                {
                    var removeCard = user.Hand.CurrentHand[Random.Range(0, user.Hand.GetHandCount())];
                    user.Hand.RemoveCard(removeCard);
                    user.Hand.AddCard(DeckManager.Instance.DrawSingleCard());
                }
                break;
            case ItemType.Exile: // 放逐：销毁一张随机牌(假设销毁对手)
                var opponent = (user == GameManager.Instance.PlayerA) ? GameManager.Instance.PlayerB : GameManager.Instance.PlayerA;
                if (opponent.Hand.GetHandCount() > 0)
                {
                    var target = opponent.Hand.CurrentHand[Random.Range(0, opponent.Hand.GetHandCount())];
                    opponent.Hand.RemoveCard(target);
                    Debug.Log($"玩家 {user.PlayerID} 使用放逐销毁了对手一张牌");
                }
                break;
        }
    }

    // 2. 目标为卡牌类 (TargetType.Card)
    public bool ExecuteCardEffect(PlayerProfile user, ItemData item, CardData targetCard)
    {
        switch (item.Type)
        {
            case ItemType.Royal: // 皇家：升级为 K
                if (!user.Hand.CurrentHand.Contains(targetCard)) return false; // 只能点自己的
                targetCard.MutateRank(13);
                targetCard.Type = CardType.Normal; // 修复状态
                user.Hand.NotifyHandUpdated();
                return true;

            case ItemType.ChangeDestiny: // 改命 (如果是选牌版本)
                if (!user.Hand.CurrentHand.Contains(targetCard)) return false;
                user.Hand.RemoveCard(targetCard);
                user.Hand.AddCard(DeckManager.Instance.DrawSingleCard());
                return true;
        }
        return false;
    }

    // 3. 目标为赛项类 (TargetType.Slot)
    public bool ExecuteSlotEffect(PlayerProfile user, ItemData item, SlotData targetSlot)
    {
        switch (item.Type)
        {
            case ItemType.ExpandMCL: // 拓界：MCL + 1
                targetSlot.MCLModifier += 1;
                // 刷新UI
                GameManager.Instance.UpdateAllSlotsUI();
                return true;

            case ItemType.Monarchy: // 王权：获胜额外+1分
                targetSlot.BonusWinPoints += 1;
                Debug.Log($"赛项 {targetSlot.Rule.RuleName} 被王权标记，获胜积分+1");
                // 可以在 SlotUI 上加个特效
                return true;
        }
        return false;
    }

    // 4. 特殊类：回响 (TargetType.PlacedCard - 需要选场上的牌)
    // 你可以在 ItemData 中加一个 ItemTargetType.PlacedCard
    public bool ExecuteEchoEffect(PlayerProfile user, CardData targetCard)
    {
        // 复制目标卡牌
        CardData clone = new CardData(targetCard.Rank, targetCard.CardSuit);
        clone.Type = CardType.Duplicated; // 标记为复制品

        // 加入手牌 (作为后备牌)
        user.Hand.AddCard(clone);
        return true;
    }
}