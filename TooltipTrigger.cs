using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class TooltipTrigger : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private ItemData _itemData;
    private float _pressTime = 0.2f; // 长按 0.2 秒触发
    private bool _isPressed = false;
    private Coroutine _timerCoroutine;

    // 静态引用全局 Tooltip UI (后面会创建)
    public static TooltipUI MainTooltip;

    public void Setup(ItemData data)
    {
        _itemData = data;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _isPressed = true;
        _timerCoroutine = StartCoroutine(TimerRoutine());
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ResetTrigger();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ResetTrigger();
    }

    private void ResetTrigger()
    {
        _isPressed = false;
        if (_timerCoroutine != null) StopCoroutine(_timerCoroutine);
        if (MainTooltip != null) MainTooltip.Hide();
    }

    private IEnumerator TimerRoutine()
    {
        yield return new WaitForSeconds(_pressTime);
        if (_isPressed && MainTooltip != null && _itemData != null)
        {
            MainTooltip.Show(_itemData.Name, _itemData.Description, transform.position);
        }
    }
}