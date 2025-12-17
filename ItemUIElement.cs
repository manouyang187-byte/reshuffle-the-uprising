using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 简单的辅助类
public class ItemUIElement : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI nameText; // 显示名字
    [SerializeField] private GameObject redBorder;     // 红色边框 (代表惩罚)
    [SerializeField] public GameObject GoldBorder;     // 金色边框 (代表奖励)
    [SerializeField] private Button clickButton;       // 自身的按钮组件

    // 数据引用
    public ItemData Item { get; private set; }
    private PlayerProfile _owner;


    /// <summary>
    /// 初始化图标显示 (由 ScoreboardUI 或 GlobalPunishmentUI 调用)
    /// </summary>
    public void Setup(ItemData item, PlayerProfile owner, bool isPunishment)
    {
        Item = item;
        _owner = owner;

        // 1. 设置文本
        if (nameText != null) nameText.text = item.Name;

        // 2. 设置红框 (如果是惩罚则显示)
        if (redBorder != null) redBorder.SetActive(isPunishment);

        // 3. 设置高亮框默认隐藏
        if (GoldBorder != null) GoldBorder.SetActive(false);

        // 4. 设置点击交互
        if (clickButton != null)
        {
            clickButton.onClick.RemoveAllListeners();

            if (isPunishment)
            {
                clickButton.interactable = false; // 惩罚不可点
            }
            else
            {
                clickButton.interactable = true;  // 奖励可点
                clickButton.onClick.AddListener(OnClicked);
            }
        }

        // 5. 自动配置长按提示 (Tooltip)
        // 这一步回答了你关于 TooltipTrigger 挂在哪里的问题：
        // 我们在代码里自动检测并添加，或者你手动挂在 Prefab 上，这里负责初始化数据
        TooltipTrigger trigger = GetComponent<TooltipTrigger>();
        if (trigger == null) trigger = gameObject.AddComponent<TooltipTrigger>();
        trigger.Setup(item);
    }

    private void OnClicked()
    {
        if (Item != null && _owner != null)
        {
            // 调用 GM 使用道具
            GameManager.Instance.OnInventoryItemClicked(_owner, Item);
        }
    }
  
 
}
