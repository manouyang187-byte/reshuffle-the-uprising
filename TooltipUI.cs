using UnityEngine;
using TMPro;

public class TooltipUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descText;
    [SerializeField] private RectTransform rectTransform;

    private void Awake()
    {
        // 注册到 Trigger 的静态变量中
        TooltipTrigger.MainTooltip = this;
        Hide();
    }

    public void Show(string title, string desc, Vector3 position)
    {
        panel.SetActive(true);
        titleText.text = title;
        descText.text = desc;

        // 简单的位置偏移，避免手指挡住
        transform.position = position + new Vector3(0, 150, 0);
    }

    public void Hide()
    {
        panel.SetActive(false);
    }
}