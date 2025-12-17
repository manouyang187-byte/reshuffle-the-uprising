using UnityEngine;

public static class UIResourceManager
{
    // Â·¾¶³£Á¿
    private const string RP_PATH = "RPimages/";
    private const string PG_PATH = "PGameItem/";

    /// <summary>
    /// »ñÈ¡½±Àø/³Í·£Í¼±ê (R_1~R_9, P_1~P_6)
    /// </summary>
    public static Sprite GetItemIcon(ItemData item)
    {
        string fileName = "";
        if (item.IsReward)
        {
            // ½±ÀøÓ³Éä R_1 µ½ R_9
            switch (item.Type)
            {
                case ItemType.Royal: fileName = "R_1"; break;
                case ItemType.Destiny: fileName = "R_2"; break;
                case ItemType.GhostHand: fileName = "R_3"; break;
                case ItemType.Exile: fileName = "R_4"; break;
                case ItemType.Amulet: fileName = "R_5"; break;
                case ItemType.ExpandMCL: fileName = "R_6"; break;
                case ItemType.Monarchy: fileName = "R_7"; break;
                case ItemType.ChangeDestiny: fileName = "R_8"; break;
                case ItemType.Echo: fileName = "R_9"; break;
            }
        }
        else
        {
            // ³Í·£Ó³Éä P_1 µ½ P_6
            switch (item.Type)
            {
                case ItemType.Plastic: fileName = "P_1"; break;
                case ItemType.Glass: fileName = "P_2"; break;
                case ItemType.Gunpowder: fileName = "P_3"; break;
                case ItemType.Ice: fileName = "P_4"; break;
                case ItemType.Tyrant: fileName = "P_5"; break;
                case ItemType.Ruin: fileName = "P_6"; break;
            }
        }

        if (string.IsNullOrEmpty(fileName)) return null;
        return Resources.Load<Sprite>(RP_PATH + fileName);
    }

    /// <summary>
    /// »ñÈ¡¿¨ÅÆ×´Ì¬µþ¼ÓÍ¼ (PG_1 ËÜÁÏ, PG_2 ²£Á§)
    /// </summary>
    public static Sprite GetCardOverlay(CardType type)
    {
        string fileName = "";
        switch (type)
        {
            case CardType.Plastic: fileName = "PG_1"; break;
            case CardType.Glass: fileName = "PG_2"; break;
        }
        if (string.IsNullOrEmpty(fileName)) return null;
        return Resources.Load<Sprite>(PG_PATH + fileName);
    }

    /// <summary>
    /// »ñÈ¡ÈüÏî×´Ì¬µþ¼ÓÍ¼ (PG_3 »ðÒ©, PG_4 ±ù¿é, PG_6 ²Ðº¡)
    /// </summary>
    public static Sprite GetSlotOverlay(string effectType)
    {
        string fileName = "";
        switch (effectType)
        {
            case "Gunpowder": fileName = "PG_3"; break;
            case "Ice": fileName = "PG_4"; break;
            case "Ruin": fileName = "PG_6"; break;
        }
        if (string.IsNullOrEmpty(fileName)) return null;
        return Resources.Load<Sprite>(PG_PATH + fileName);
    }
}