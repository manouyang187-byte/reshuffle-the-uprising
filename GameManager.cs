using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum GamePhase
{
    Setup,
    DealCards,
    MainPlacement,
    ReservePhase,
    Resolution,
    GameOver
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Core Dependencies")]
    [SerializeField] private DeckManager deckManager;
    [SerializeField] private PlacementManager placementManager;

    [Header("Player Profiles")]
    public PlayerProfile PlayerA;
    public PlayerProfile PlayerB;

    [Header("UI Dependencies")]
    [SerializeField] private ScoreboardUI scoreboardUI;
    [SerializeField] private Transform slotContainer;
    [SerializeField] private GameObject slotPrefab;

    [Header("Game State")]
    public GamePhase CurrentPhase = GamePhase.Setup;
    private List<SlotData> currentSlots = new();
    private System.Random rng = new();

    // 替换旧的 Ready 状态
    private bool playerA_ReadyForNextPhase = false;
    private bool playerB_ReadyForNextPhase = false;

    [Header("Game Rules")]
    private const int MaxScore = 15;
    private const int TotalHandSize = 9;
    private const int MinCardsToPlace = 6;
    private const int ReserveHandThreshold = TotalHandSize - MinCardsToPlace; 

    //创建单一实例
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        PlayerA.HandUI.Owner = PlayerA;
        PlayerB.HandUI.Owner = PlayerB;
        StartNewRound();
    }



    // 记得在 OnDestroy 取消订阅防止内存泄漏
    private void OnDestroy()
    {
    }
    //全局点击检测 (用于取消选中)
    private void Update()
    {
        
    }

    #region Game Flow

    public void StartNewRound()
    {
        CurrentPhase = GamePhase.Setup;
        foreach (var slot in currentSlots) slot.ResetRoundStatus();
        currentSlots.Clear();


        // 2. 在发牌后，应用 "下一回合生效" 的惩罚 (塑料、暴君、残骸、火药标记)
        // 注意：火药和冰块是标记 Slot，残骸改 MCL，这些都在 ApplyPunishments 内部处理好了
     
        InitializeSlots();
        NextPhase(GamePhase.DealCards);
    }

    public void NextPhase(GamePhase nextPhase)
    {
        CurrentPhase = nextPhase;
        Debug.Log($"--- Game Phase: {nextPhase} ---");

        switch (nextPhase)
        {
            case GamePhase.DealCards:
                DealCardsToPlayers();
                NextPhase(GamePhase.MainPlacement);
                break;

            case GamePhase.MainPlacement:
             
                // 重置新的状态
                playerA_ReadyForNextPhase = false;
                playerB_ReadyForNextPhase = false;
                break;

            case GamePhase.ReservePhase:
           
                Debug.Log("主布置阶段结束，进入后备阶段。");

                // **[新增]** 锁定场上已有的所有卡牌，防止在后备阶段被修改
                LockAllPlacedCards();
                playerA_ReadyForNextPhase = false;
                playerB_ReadyForNextPhase = false;
                break;

            case GamePhase.Resolution:
                ResolveAllSlots();
                break;


            case GamePhase.GameOver:
                Debug.Log($"Game Over! {(PlayerA.Score >= MaxScore ? "Player A" : "Player B")} Wins!");
                break;
        }
    }

    #endregion

    #region 初始化赛项格（）玩家抽卡（）

    private void InitializeSlots()
    {
        foreach (Transform child in slotContainer)
        {
            Destroy(child.gameObject);
        }
        currentSlots.Clear();

        var allRules = CardRuleEvaluator.GetAllRules();
        var selectedRules = allRules.OrderBy(x => rng.Next()).Take(3).ToList();

        int rewardIndex = rng.Next(3);

        for (int i = 0; i < 3; i++)
        {
            GameRuleData rule = selectedRules[i];
            SlotData data = new (rule);

       

            data.RandomSuit = (Suit)rng.Next(4);

            currentSlots.Add(data);

            GameObject slotGO = Instantiate(slotPrefab, slotContainer);
            slotGO.GetComponent<SlotUI>().Initialize(data);
        }
    }

    private void DealCardsToPlayers()
    {
        // 确保 deckManager 可用
        if (deckManager == null)
        {
            deckManager = DeckManager.Instance;
        }

        List<CardData> handA = deckManager.DealCards(TotalHandSize);
        List<CardData> handB = deckManager.DealCards(TotalHandSize);

        PlayerA.Hand.SetNewHand(handA);
        PlayerB.Hand.SetNewHand(handB);

        // 3. [新增] 强制刷新 UI
        // 因为 SetNewHand 已经在第1步生成了 UI，那是旧数据的 UI。
        // 第2步修改了数据（Rank变了），我们需要让 HandUI 重新根据新数据画图。
        PlayerA.Hand.NotifyHandUpdated();
        PlayerB.Hand.NotifyHandUpdated();
    }

    // 用于回合结束按钮的公共方法
    /// <summary>
    /// 由玩家的"回合结束"按钮调用。
    /// playerID 1 = 玩家A, 2 = 玩家B (或者你可以直接传递 PlayerProfile)
    /// </summary>
    public void OnPlayerEndTurnClicked(int playerID)
    {
        PlayerProfile player = (playerID == 1) ? PlayerA : PlayerB;
        if (player == null) return;

        bool isPlayerAReady = (player == PlayerA);

        // 检查当前阶段和条件
        if (CurrentPhase == GamePhase.MainPlacement)
        {
            // 条件：手牌 <= 3
            if (player.Hand.GetHandCount() > ReserveHandThreshold)
            {
                Debug.LogWarning($"Player {player.PlayerID} cannot end turn, hand cards > {ReserveHandThreshold}.");
                // TODO: 可以在此触发一个UI提示
                return;
            }

            if (isPlayerAReady) playerA_ReadyForNextPhase = true;
            else playerB_ReadyForNextPhase = true;

            Debug.Log($"Player {player.PlayerID} ready for reserve phase.");
            // TODO: 禁用该玩家的UI交互 (等待状态)
        }
        else if (CurrentPhase == GamePhase.ReservePhase)
        {
            // 条件：手牌 == 0
            if (player.Hand.GetHandCount() > 0)
            {
                Debug.LogWarning($"Player {player.PlayerID} cannot end turn, hand cards > 0.");
                // TODO: 可以在此触发一个UI提示
                return;
            }

            if (isPlayerAReady) playerA_ReadyForNextPhase = true;
            else playerB_ReadyForNextPhase = true;

            Debug.Log($"Player {player.PlayerID} ready for resolution phase.");
            // TODO: 禁用该玩家的UI交互
        }

        // 检查是否双方都准备好了
        CheckForNextPhase();
    }

    /// <summary>
    /// 检查双方是否都点击了结束，如果是，则进入下一阶段
    /// </summary>
    private void CheckForNextPhase()
    {
        if (playerA_ReadyForNextPhase && playerB_ReadyForNextPhase)
        {
            if (CurrentPhase == GamePhase.MainPlacement)
            {
                NextPhase(GamePhase.ReservePhase);
            }
            else if (CurrentPhase == GamePhase.ReservePhase)
            {
                NextPhase(GamePhase.Resolution);
            }
        }
    }

    private void ResolveAllSlots()
    {
        for (int i = 0; i < currentSlots.Count; i++)
        {
            SlotData slot = currentSlots[i];
            Debug.Log($"Resolving slot: {slot.Rule.RuleName}");

            RuleResult result = CardRuleEvaluator.EvaluateSlot(slot);

            PlayerProfile winner = null;

            if (result.UseCustomScoreChange)
            {
                PlayerA.AddScore(result.ScoreChangeA);
                PlayerB.AddScore(result.ScoreChangeB);
            }
            else if (result.WinningPlayerID == 1) // A wins
            {
                int points = slot.Rule.WinPoints + slot.BonusWinPoints;
                PlayerA.AddScore(points);
                winner = PlayerA;
            }
            else if (result.WinningPlayerID == 2) // B wins
            {
                int points = slot.Rule.WinPoints + slot.BonusWinPoints;
                PlayerB.AddScore(points);
                winner = PlayerB;
            }
        }

        UpdateScoreboard(); // 更新分数

        if (PlayerA.Score >= MaxScore || PlayerB.Score >= MaxScore)
        {
            NextPhase(GamePhase.GameOver);
        }
        else
        {
                StartNewRound();
        }
    }

    #endregion

    #region UI Updates

    public void UpdateScoreboard()
    {
        if (scoreboardUI != null)
        {
            scoreboardUI.UpdateScoreboard(PlayerA, PlayerB);
        }
    }
    private void LockAllPlacedCards()
    {
        foreach (var slot in currentSlots)
        {
            foreach (var card in slot.PlayerA_Cards)
            {
                card.IsLocked = true;
            }
            foreach (var card in slot.PlayerB_Cards)
            {
                card.IsLocked = true;
            }
        }
        Debug.Log("主布置阶段卡牌已锁定。");
    }

    #endregion

    // 辅助方法：获取随机 Slot
    public SlotData GetRandomSlot()
    {
        if (currentSlots.Count == 0) return null;
        return currentSlots[rng.Next(currentSlots.Count)];
    }
    /// <summary>
    /// 根据索引获取赛项数据（火药惩罚逻辑需要用到）
    /// </summary>
    public SlotData GetSlotDataByIndex(int index)
    {
        if (index >= 0 && index < currentSlots.Count)
        {
            return currentSlots[index];
        }
        return null;
    }

    public int GetSlotIndex(SlotData slot) { return currentSlots.IndexOf(slot); }

    public void UpdateAllSlotsUI()
    {
        var slots = FindObjectsByType<SlotUI>(FindObjectsSortMode.None);
        foreach (var s in slots) s.UpdateUI();
    }
    
    

    // UI 辅助：显示对手手牌 (命运)
    public void ShowOpponentTopCards(PlayerProfile user, int count)
    {
        var opponent = (user == PlayerA) ? PlayerB : PlayerA;
        var cards = opponent.Hand.CurrentHand.Take(count).ToList();
        // TODO: 实例化一个简单的 UI Panel 展示这些 cards
        Debug.Log($"命运生效：看到了对手前 {count} 张牌: " + string.Join(", ", cards.Select(c => c.Rank)));
    }
}