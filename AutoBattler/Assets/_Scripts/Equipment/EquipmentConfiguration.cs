using UnityEngine;

/// <summary>
/// Enhanced equipment configuration for non-player actors (enemies, NPCs).
/// Supports both drag-and-drop ItemData references AND string ID references.
/// Level designers can choose their preferred method - drag assets or type IDs.
/// </summary>
[System.Serializable]
public class EquipmentConfiguration
{
    [Header("?? Equipment Assignment Method")]
    [Tooltip("Use direct ItemData references instead of string IDs - perfect for enemies!")]
    public bool useDirectReferences = false;
    
    [Header("?? Equipment Item IDs (for ItemDatabase lookup)")]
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
    
    [Header("?? Direct Equipment References (Drag & Drop Assets)")]
    [Tooltip("Drag ItemData assets directly from your project - no database needed!")]
    public ItemData helmetData;
    
    [Tooltip("Drag ItemData assets directly from your project")]
    public ItemData primaryWeaponData;
    
    [Tooltip("Drag ItemData assets directly from your project")]
    public ItemData secondaryWeaponData;
    
    [Tooltip("Drag ItemData assets directly from your project")]
    public ItemData armorData;
    
    [Tooltip("Drag ItemData assets directly from your project")]
    public ItemData bootsData;

    /// <summary>
    /// Get item data for a specific equipment slot.
    /// Uses direct references if enabled, falls back to ItemDatabase lookup.
    /// </summary>
    public ItemData GetEquippedItem(ItemTypes itemType)
    {
        // Use direct references if enabled and available
        if (useDirectReferences)
        {
            ItemData directItem = itemType switch
            {
                ItemTypes.Helmet => helmetData,
                ItemTypes.Primary => primaryWeaponData,
                ItemTypes.Secondary => secondaryWeaponData,
                ItemTypes.Armor => armorData,
                ItemTypes.Boots => bootsData,
                _ => null
            };
            
            if (directItem != null) 
            {
                return directItem;
            }
        }
        
        // Fall back to ItemDatabase lookup for backwards compatibility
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
    /// Get all equipped item IDs as a list.
    /// Extracts IDs from direct references or uses string IDs.
    /// </summary>
    public string[] GetAllEquippedItemIDs()
    {
        var ids = new System.Collections.Generic.List<string>();

        if (useDirectReferences)
        {
            // Extract IDs from direct references
            if (helmetData != null) ids.Add(helmetData.itemID);
            if (primaryWeaponData != null) ids.Add(primaryWeaponData.itemID);
            if (secondaryWeaponData != null) ids.Add(secondaryWeaponData.itemID);
            if (armorData != null) ids.Add(armorData.itemID);
            if (bootsData != null) ids.Add(bootsData.itemID);
        }
        else
        {
            // Use string IDs directly
            if (!string.IsNullOrEmpty(helmetID)) ids.Add(helmetID);
            if (!string.IsNullOrEmpty(primaryWeaponID)) ids.Add(primaryWeaponID);
            if (!string.IsNullOrEmpty(secondaryWeaponID)) ids.Add(secondaryWeaponID);
            if (!string.IsNullOrEmpty(armorID)) ids.Add(armorID);
            if (!string.IsNullOrEmpty(bootsID)) ids.Add(bootsID);
        }

        return ids.ToArray();
    }
    
    /// <summary>
    /// ?? Quick setup method for enemy configuration with drag & drop.
    /// Perfect for setting up enemies in the inspector!
    /// </summary>
    public void SetDirectEquipment(ItemData helmet = null, ItemData primary = null, ItemData secondary = null, ItemData armor = null, ItemData boots = null)
    {
        useDirectReferences = true;
        helmetData = helmet;
        primaryWeaponData = primary;
        secondaryWeaponData = secondary;
        armorData = armor;
        bootsData = boots;
    }
    
    /// <summary>
    /// ?? Convert from ID-based to direct reference mode.
    /// Useful for migrating existing enemies to the new system.
    /// </summary>
    [ContextMenu("Convert to Direct References")]
    public void ConvertToDirectReferences()
    {
        if (GameManager.Instance?.itemDatabase == null)
        {
            Debug.LogWarning("[EquipmentConfiguration] Cannot convert to direct references: ItemDatabase not available");
            return;
        }
        
        var db = GameManager.Instance.itemDatabase;
        
        // Convert string IDs to direct references
        if (!string.IsNullOrEmpty(helmetID))
            helmetData = db.GetItem(helmetID);
        if (!string.IsNullOrEmpty(primaryWeaponID))
            primaryWeaponData = db.GetItem(primaryWeaponID);
        if (!string.IsNullOrEmpty(secondaryWeaponID))
            secondaryWeaponData = db.GetItem(secondaryWeaponID);
        if (!string.IsNullOrEmpty(armorID))
            armorData = db.GetItem(armorID);
        if (!string.IsNullOrEmpty(bootsID))
            bootsData = db.GetItem(bootsID);
        
        useDirectReferences = true;
        
        // Clear old string IDs to avoid confusion
        helmetID = primaryWeaponID = secondaryWeaponID = armorID = bootsID = string.Empty;
        
        Debug.Log("[EquipmentConfiguration] ? Converted to direct references successfully!");
    }
    
    /// <summary>
    /// ?? Convert from direct references back to ID-based mode.
    /// </summary>
    [ContextMenu("Convert to String IDs")]
    public void ConvertToStringIDs()
    {
        // Extract IDs from direct references
        if (helmetData != null) helmetID = helmetData.itemID;
        if (primaryWeaponData != null) primaryWeaponID = primaryWeaponData.itemID;
        if (secondaryWeaponData != null) secondaryWeaponID = secondaryWeaponData.itemID;
        if (armorData != null) armorID = armorData.itemID;
        if (bootsData != null) bootsID = bootsData.itemID;
        
        useDirectReferences = false;
        
        // Clear direct references to avoid confusion
        helmetData = primaryWeaponData = secondaryWeaponData = armorData = bootsData = null;
        
        Debug.Log("[EquipmentConfiguration] ? Converted to string IDs successfully!");
    }
    
    /// <summary>
    /// ??? Check if this configuration has any equipment assigned.
    /// </summary>
    public bool HasAnyEquipment()
    {
        if (useDirectReferences)
        {
            return helmetData != null || primaryWeaponData != null || secondaryWeaponData != null || 
                   armorData != null || bootsData != null;
        }
        else
        {
            return !string.IsNullOrEmpty(helmetID) || !string.IsNullOrEmpty(primaryWeaponID) || 
                   !string.IsNullOrEmpty(secondaryWeaponID) || !string.IsNullOrEmpty(armorID) || 
                   !string.IsNullOrEmpty(bootsID);
        }
    }
    
    /// <summary>
    /// ?? Get count of equipped items for validation.
    /// </summary>
    public int GetEquippedItemCount()
    {
        return GetAllEquippedItemIDs().Length;
    }
}