using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

[RequireComponent(typeof(RectTransform))]
public class CardUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image cardImage;

    [Header("Status Overlays")]
    [Tooltip("预制体中的玻璃状态图像对象")]
    [SerializeField] private GameObject glassOverlay;
    [Tooltip("预制体中的塑料状态图像对象")]
    [SerializeField] private GameObject plasticOverlay;

    public CardData Data { get; private set; }
    public HandUI CurrentHand { get; set; }
    public SlotUI CurrentSlot { get; set; }

    private float lastClickTime = 0f;
    private const float DoubleClickThreshold = 0.25f;

    private static Dictionary<string, Sprite> cardSpriteCache;
    private static bool spritesLoaded = false;

    private void Awake()
    {
        if (cardImage == null)
        {
            cardImage = GetComponent<Image>();
        }

        if (cardImage != null)
        {
            cardImage.raycastTarget = true;
        }

        if (!spritesLoaded)
        {
            LoadAllCardSprites();
        }
    }

    private static void LoadAllCardSprites()
    {
        cardSpriteCache = new Dictionary<string, Sprite>();
        Sprite[] cardSprites = Resources.LoadAll<Sprite>("CardSprites/Cards");

        foreach (var sprite in cardSprites)
        {
            if (sprite != null && !cardSpriteCache.ContainsKey(sprite.name))
            {
                cardSpriteCache.Add(sprite.name, sprite);
            }
        }
        spritesLoaded = true;
    }

    public void Initialize(CardData data)
    {
        this.Data = data;
        LoadCardImage();
        UpdateStatusOverlays(); // [新增] 更新状态
    }

    private void LoadCardImage()
    {
        if (Data == null || cardImage == null) return;

        Sprite sprite = GetSpriteForCard(Data);

        if (sprite != null)
        {
            cardImage.sprite = sprite;
        }
        else
        {
            Debug.LogWarning($"CardUI: 无法找到卡牌sprite: {Data.CardSuit}{Data.Rank}");
        }
    }

    private Sprite GetSpriteForCard(CardData card)
    {
        if (cardSpriteCache == null) return null;

        string suitPrefix = GetSuitPrefix(card.CardSuit);
        string expectedName = $"{suitPrefix}_{card.Rank}";

        Sprite sprite;
        if (cardSpriteCache.TryGetValue(expectedName, out sprite))
        {
            return sprite;
        }
        return null;
    }

    private string GetSuitPrefix(Suit suit)
    {
        switch (suit)
        {
            case Suit.Spade: return "S";
            case Suit.Heart: return "H";
            case Suit.Diamond: return "D";
            case Suit.Club: return "C";
            default: return "";
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        // **[新增]** 优先处理道具目标选择
        if (GameManager.Instance != null && GameManager.Instance.IsTargetingMode)
        {
            // 调用 GameManager 尝试作为目标
            GameManager.Instance.HandleTargetSelection(this);
            // 如果成功了 GameManager 会取消状态，如果类型不匹配则无反应
            // 无论如何，道具模式下不应该触发选牌/收牌
            return;
        }
        // --- 点击手牌 (CurrentHand) ---
        if (CurrentHand != null)
        {
            // **[修改]** 允许在 后备阶段 选中手牌
            if (GameManager.Instance == null ||
               (GameManager.Instance.CurrentPhase != GamePhase.MainPlacement &&
                GameManager.Instance.CurrentPhase != GamePhase.ReservePhase))
                return;

            PlayerProfile player = GetCurrentPlayer();
            if (player != null && PlacementManager.Instance != null)
            {
                PlacementManager.Instance.SelectCard(player, Data);
            }
            return;
        }

        // --- 点击场上的牌 (CurrentSlot) ---
        if (CurrentSlot != null)
        {
            // **[修改]** 1. 检查阶段 (允许后备阶段)
            if (GameManager.Instance == null ||
               (GameManager.Instance.CurrentPhase != GamePhase.MainPlacement &&
                GameManager.Instance.CurrentPhase != GamePhase.ReservePhase))
            {
                lastClickTime = 0f;
                return;
            }

            // **[新增]** 2. 检查卡牌是否被锁定
            // 如果在后备阶段，且卡牌被锁定 (说明是主阶段放的)，则不允许收回
            if (Data.IsLocked)
            {
                Debug.Log("这张牌已被锁定，无法移动。");
                lastClickTime = 0f;
                return;
            }

            float now = Time.time;
            if (now - lastClickTime <= DoubleClickThreshold)
            {
                lastClickTime = 0f;
                ReturnCardToHandFromSlot();
            }
            else
            {
                lastClickTime = now;
            }
        }
    }

    private PlayerProfile GetCurrentPlayer()
    {
        if (CurrentHand == null) return null;
        return CurrentHand.Owner;
    }

    private void ReturnCardToHandFromSlot()
    {
        if (CurrentSlot == null || Data == null) return;
        if (GameManager.Instance == null) return;

        SlotData slotData = CurrentSlot.Data;
        if (slotData == null) return;

        // ... (查找 owner 的代码保持不变)
        // PlayerProfile owner = ...

        // 省略查找 owner 的代码，请保留原有的逻辑
        PlayerProfile owner = null;
        if (slotData.PlayerA_Cards.Contains(Data)) { slotData.PlayerA_Cards.Remove(Data); owner = GameManager.Instance.PlayerA; }
        else if (slotData.PlayerB_Cards.Contains(Data)) { slotData.PlayerB_Cards.Remove(Data); owner = GameManager.Instance.PlayerB; }

        if (owner == null || owner.Hand == null) return;

        // **[新增]** 收回手牌后，重置锁定状态 (变成新牌)
        Data.IsLocked = false;

        owner.Hand.AddCard(Data);
        CurrentSlot.UpdateUI();
        Destroy(gameObject);
    }
    private void UpdateStatusOverlays()
    {
        if (Data == null) return;

        // 重置所有状态
        if (glassOverlay != null) glassOverlay.SetActive(false);
        if (plasticOverlay != null) plasticOverlay.SetActive(false);

        // 根据类型启用对应图像
        if (Data.Type == CardType.Glass && glassOverlay != null)
        {
            glassOverlay.SetActive(true);
        }
        else if (Data.Type == CardType.Plastic && plasticOverlay != null)
        {
            plasticOverlay.SetActive(true);
        }
    }
}