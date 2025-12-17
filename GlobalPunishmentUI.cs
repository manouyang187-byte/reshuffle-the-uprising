using UnityEngine;

using System.Collections.Generic;

public class GlobalPunishmentUI : MonoBehaviour
{
    [SerializeField] private Transform PlayerAItemContainer;
    [SerializeField] private Transform PlayerBItemContainer;
    [SerializeField] private GameObject ItemPrefab;

    public void UpdateItemDisplay(PlayerProfile playerA, PlayerProfile playerB)
    {
        UpdateItemContainer(playerA.ActivePunishments, PlayerAItemContainer);
        UpdateItemContainer(playerB.ActivePunishments, PlayerBItemContainer);
    }

    public void ClearItemContainer()
    {
        foreach (Transform child in PlayerAItemContainer) Destroy(child.gameObject);
        foreach (Transform child in PlayerBItemContainer) Destroy(child.gameObject);
    }

    private void UpdateItemContainer(List<ItemData> Itemslist, Transform container)
    {
        foreach (Transform child in container) Destroy(child.gameObject);

        foreach (var item in Itemslist)
        {
            // 注意：这里用的是同一个 itemIconPrefab (或者 punishmentIconPrefab，确保它挂了 ItemUIElement)
            GameObject icon = Instantiate(ItemPrefab, container);

            ItemUIElement uiElement = icon.GetComponent<ItemUIElement>();

            if (uiElement != null)
            {
                // 惩罚图标：Owner 传 null (因为不可点)，isPunishment = true
                uiElement.Setup(item, null, true);
            }
        }
    }
}