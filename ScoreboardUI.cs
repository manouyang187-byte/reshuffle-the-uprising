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

        // 清理旧图标
        foreach (Transform child in itemContainer) Destroy(child.gameObject);

        // 实例化新图标
        foreach (var item in profile.ItemSlots)
        {
            GameObject iconGO = Instantiate(itemIconPrefab, itemContainer);

            // 获取刚才升级的脚本
            ItemUIElement uiElement = iconGO.GetComponent<ItemUIElement>();

            if (uiElement != null)
            {
                // 奖励图标：传入玩家，isPunishment = false
                uiElement.Setup(item, profile, false);

                // 如果你的 Prefab 里有高亮框对象，确保它赋给了 uiElement.Highlighter
                // 或者在 Prefab Inspector 里手动拖拽赋值
            }
        }
    }
    public void HighlightItem(ItemData item)
    {
        // 遍历所有道具图标找到对应那个并打开高亮
        var icons = GetComponentsInChildren<ItemUIElement>(); // 假设 ItemUIElement 是个简单辅助脚本
        foreach (var icon in icons)
        {
            if (icon.Item == item && icon.GoldBorder != null)
                icon.GoldBorder.SetActive(true);
            else if (icon.GoldBorder != null)
                icon.GoldBorder.SetActive(false);
        }
    }

    public void ClearHighlights()
    {
        var icons = GetComponentsInChildren<ItemUIElement>();
        foreach (var icon in icons)
        {
            if (icon.GoldBorder != null) icon.GoldBorder.SetActive(false);
        }
    }
}

