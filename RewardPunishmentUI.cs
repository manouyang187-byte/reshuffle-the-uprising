using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class RewardPunishmentUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Button rewardButton;
    [SerializeField] private TextMeshProUGUI rewardText;
    [SerializeField] private Button punishmentButton;
    [SerializeField] private TextMeshProUGUI punishmentText;

    private ItemData currentReward;
    private ItemData currentPunishment;
    private PlayerProfile currentWinner;

    public void Show(PlayerProfile winner)
    {
        currentWinner = winner;

        // 随机生成一个奖励和一个惩罚
        currentReward = GenerateRandomReward();
        currentPunishment = GenerateRandomPunishment();

        // 更新 UI
        rewardText.text = $"{currentReward.Name}\n<size=60%>{currentReward.Description}</size>";
        punishmentText.text = $"{currentPunishment.Name}\n<size=60%>{currentPunishment.Description}</size>";

        panelRoot.SetActive(true);
    }

    private void Start()
    {
        rewardButton.onClick.AddListener(OnRewardClicked);
        punishmentButton.onClick.AddListener(OnPunishmentClicked);
        panelRoot.SetActive(false);
    }

    private void OnRewardClicked()
    {
        // 获胜者获得奖励
        currentWinner.AddItem(currentReward);
        Debug.Log($"玩家 {currentWinner.PlayerID} 选择了奖励: {currentReward.Name}");
        CloseAndNextRound();
    }

    private void OnPunishmentClicked()
    {
        // 获取对手
        PlayerProfile loser = (currentWinner == GameManager.Instance.PlayerA) ? GameManager.Instance.PlayerB : GameManager.Instance.PlayerA;

        // 给对手添加惩罚
        loser.AddItem(currentPunishment);
        Debug.Log($"玩家 {currentWinner.PlayerID} 选择了给对手惩罚: {currentPunishment.Name}");

        CloseAndNextRound();
    }

    private void CloseAndNextRound()
    {
        panelRoot.SetActive(false);
        // 进入下一局
        GameManager.Instance.StartNewRound();
    }

    // 简易随机生成
    public ItemData GenerateRandomReward()
    {
  
        int r = Random.Range(0, 8);
        if (r == 0) return ItemData.GetItem(ItemType.Royal);
        if (r == 1) return ItemData.GetItem(ItemType.Destiny);
        if (r == 2) return ItemData.GetItem(ItemType.GhostHand);
        if (r ==3) return ItemData.GetItem(ItemType.Exile);
        if (r == 4) return ItemData.GetItem(ItemType.Amulet);
        if (r == 5) return ItemData.GetItem(ItemType.ExpandMCL);
        if (r == 6) return ItemData.GetItem(ItemType.Monarchy);
        if (r == 7) return ItemData.GetItem(ItemType.ChangeDestiny);
        if (r == 8) return ItemData.GetItem(ItemType.Echo);
        return null;
    }

    public ItemData GenerateRandomPunishment()
    {
        // 定义所有可能的惩罚类型
        int r = Random.Range(0, 5);
        if (r == 0) return ItemData.GetItem(ItemType.Glass);
        if (r == 1) return ItemData.GetItem(ItemType.Plastic);
        if (r == 2) return ItemData.GetItem(ItemType.Gunpowder);
        if (r == 3) return ItemData.GetItem(ItemType.Ice);
        if (r == 4) return ItemData.GetItem(ItemType.Tyrant);
        if (r == 5) return ItemData.GetItem(ItemType.Ruin);

        return null;
    }
}