using UnityEngine;
using UnityEngine.UI;
using TMPro; // 推荐使用 TextMeshPro

public class ScoreboardUI : MonoBehaviour
{
    [Header("Player A UI")]
    [SerializeField] private TMP_Text playerAScoreText;
    [SerializeField] private Transform playerAItemContainer; // 道具图标的容器

    [Header("Player B UI")]
    [SerializeField] private TMP_Text playerBScoreText;
    [SerializeField] private Transform playerBItemContainer;

    [Header("Prefabs")]
    [SerializeField] private GameObject itemIconPrefab; // 道具图标的预制件

    /// <summary>
    /// 供 GameManager 调用的主更新方法。
    /// </summary>
    public void UpdateScoreboard(PlayerProfile playerA, PlayerProfile playerB)
    {
        UpdatePlayerUI(playerA, playerAScoreText, playerAItemContainer);
        UpdatePlayerUI(playerB, playerBScoreText, playerBItemContainer);
    }

    /// <summary>
    /// 更新单个玩家的 UI 显示 (分数和道具)。
    /// </summary>
    private void UpdatePlayerUI(PlayerProfile profile, TMP_Text scoreText, Transform itemContainer)
    {
        // 1. 更新分数
        scoreText.text = $"Score: {profile.Score}";

        // 2. 更新道具图标
        // 清理旧图标
        foreach (Transform child in itemContainer)
        {
            Destroy(child.gameObject);
        }

        // 实例化新图标
        foreach (var item in profile.ItemSlots)
        {
            GameObject iconGO = Instantiate(itemIconPrefab, itemContainer);
            // TODO: 设置图标的 Sprite
            // iconGO.GetComponent<Image>().sprite = item.Icon;
            // 也可以添加一个 Tooltip 脚本来显示 item.Description
        }
    }
}