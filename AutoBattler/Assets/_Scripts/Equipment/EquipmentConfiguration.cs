using UnityEngine;

/// <summary>
/// Simple equipment configuration for non-player actors (enemies, NPCs).
/// Level designers can easily assign equipment IDs through the inspector.
/// This replaces the complex CombatEquipment system with a simpler approach.
/// </summary>
[System.Serializable]
public class EquipmentConfiguration
{
    [Header("Equipment Item IDs")]
    [Tooltip("Helmet item ID from the ItemDatabase")]
    public string helmetID;

    [Tooltip("Primary weapon item ID from the ItemDatabase")]
    public string primaryWeaponID;

    [Tooltip("Secondary weapon item ID from the ItemDatabase")]
    public string secondaryWeaponID;

    [Tooltip("Armor item ID from the ItemDatabase")]
    public string armorID;

    [Tooltip("Boots item ID from the ItemDatabase")]
    public string bootsID;

    /// <summary>
    /// Get item data for a specific equipment slot
    /// </summary>
    public ItemData GetEquippedItem(ItemTypes itemType)
    {
        if (GameManager.Instance?.itemDatabase == null) return null;

        string itemID = itemType switch
        {
            ItemTypes.Helmet => helmetID,
            ItemTypes.Primary => primaryWeaponID,
            ItemTypes.Secondary => secondaryWeaponID,
            ItemTypes.Armor => armorID,
            ItemTypes.Boots => bootsID,
            _ => null
        };

        return !string.IsNullOrEmpty(itemID) ? GameManager.Instance.itemDatabase.GetItem(itemID) : null;
    }

    /// <summary>
    /// Get all equipped item IDs as a list
    /// </summary>
    public string[] GetAllEquippedItemIDs()
    {
        var ids = new System.Collections.Generic.List<string>();

        if (!string.IsNullOrEmpty(helmetID)) ids.Add(helmetID);
        if (!string.IsNullOrEmpty(primaryWeaponID)) ids.Add(primaryWeaponID);
        if (!string.IsNullOrEmpty(secondaryWeaponID)) ids.Add(secondaryWeaponID);
        if (!string.IsNullOrEmpty(armorID)) ids.Add(armorID);
        if (!string.IsNullOrEmpty(bootsID)) ids.Add(bootsID);

        return ids.ToArray();
    }
}