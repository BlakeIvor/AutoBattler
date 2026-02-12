using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Global data manager for player equipment. 
/// Handles ONLY data persistence and provides equipment information to all scenes.
/// UI management is handled by CharacterEquipmentScene for better separation of concerns.
/// </summary>
public class PlayerEquipmentManager : MonoBehaviour, IEquipmentProvider
{
    public static PlayerEquipmentManager Instance;
    
    [Header("Equipment Data Storage (Serializable)")]
    [SerializeField] private ItemData helmetData;
    [SerializeField] private ItemData primaryData;
    [SerializeField] private ItemData secondaryData;
    [SerializeField] private ItemData armorData;
    [SerializeField] private ItemData bootsData;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            this.gameObject.transform.parent = null;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    #region IEquipmentProvider Implementation
    
    /// <summary>
    /// Get equipped item data for a specific slot
    /// </summary>
    public ItemData GetEquippedItem(ItemTypes itemType)
    {
        ItemData result = itemType switch
        {
            ItemTypes.Helmet => helmetData,
            ItemTypes.Primary => primaryData,
            ItemTypes.Secondary => secondaryData,
            ItemTypes.Armor => armorData,
            ItemTypes.Boots => bootsData,
            _ => null
        };
        
        return result;
    }
    
    /// <summary>
    /// Get attack power for weapons
    /// </summary>
    public int GetAttackPower(bool usePrimary)
    {
        ItemData weaponData = usePrimary ? GetEquippedItem(ItemTypes.Primary) : GetEquippedItem(ItemTypes.Secondary);
        return weaponData?.effectValue ?? 1;
    }
    
    /// <summary>
    /// Get total defense value from armor pieces
    /// </summary>
    public int GetDefense()
    {
        int defense = 0;
        
        var helmetItem = GetEquippedItem(ItemTypes.Helmet);
        var armorItem = GetEquippedItem(ItemTypes.Armor);
        var bootsItem = GetEquippedItem(ItemTypes.Boots);
        
        if (helmetItem != null) defense += helmetItem.effectValue;
        if (armorItem != null) defense += armorItem.effectValue;
        if (bootsItem != null) defense += bootsItem.effectValue;
        
        return defense;
    }
    
    /// <summary>
    /// Get weapon cooldown
    /// </summary>
    public float GetWeaponCooldown(bool usePrimary)
    {
        ItemData weaponData = usePrimary ? GetEquippedItem(ItemTypes.Primary) : GetEquippedItem(ItemTypes.Secondary);
        return weaponData?.cooldown ?? 1.0f;
    }
    
    /// <summary>
    /// Get weapon icon for UI display
    /// </summary>
    public Sprite GetWeaponIcon(bool usePrimary)
    {
        ItemData weaponData = usePrimary ? GetEquippedItem(ItemTypes.Primary) : GetEquippedItem(ItemTypes.Secondary);
        return weaponData?.icon;
    }
    
    #endregion

    #region Data Management (Core Functions)
    
    /// <summary>
    /// Load equipment data from save file (used by all scenes)
    /// </summary>
    public void LoadEquipmentData(string[] equippedItemIDs)
    {
        Debug.Log($"[PlayerEquipmentManager] 🔄 Loading equipment data for {(equippedItemIDs?.Length ?? 0)} items");
        
        if (equippedItemIDs == null || equippedItemIDs.Length == 0)
        {
            Debug.Log("[PlayerEquipmentManager] No equipment data to load - clearing all equipment");
            ClearEquipmentDataInternal();
            NotifyCharacterVisualsUpdated();
            return;
        }
        
        if (GameManager.Instance?.itemDatabase == null)
        {
            Debug.LogError("[PlayerEquipmentManager] ItemDatabase not available");
            return;
        }

        // Clear current data without triggering updates yet
        ClearEquipmentDataInternal();
        
        foreach (string itemEntry in equippedItemIDs)
        {
            if (string.IsNullOrEmpty(itemEntry)) continue;

            string[] parts = itemEntry.Split(':');
            if (parts.Length != 2) continue;

            string slotType = parts[0];
            string itemID = parts[1];

            // Get ItemData from database
            ItemData itemData = GameManager.Instance.itemDatabase.GetItem(itemID);
            if (itemData == null)
            {
                Debug.LogWarning($"[PlayerEquipmentManager] Item not found: {itemID}");
                continue;
            }

            // Parse slot type and store data
            ItemTypes itemType = slotType switch
            {
                "Helmet" => ItemTypes.Helmet,
                "Primary" => ItemTypes.Primary,
                "Secondary" => ItemTypes.Secondary,
                "Armor" => ItemTypes.Armor,
                "Boots" => ItemTypes.Boots,
                _ => ItemTypes.Any
            };

            if (itemType != ItemTypes.Any)
            {
                SetEquippedItemInternal(itemType, itemData);
                Debug.Log($"[PlayerEquipmentManager] Loaded {itemType}: {itemData.itemID} ({itemData.displayName})");
            }
        }
        
        // Now notify CharacterVisual components to update with the loaded data
        NotifyCharacterVisualsUpdated();
        
        Debug.Log("[PlayerEquipmentManager] Equipment data loading completed");
    }
    
    /// <summary>
    /// Set equipment data directly (used when items are equipped/unequipped)
    /// </summary>
    public void SetEquippedItem(ItemTypes itemType, ItemData itemData)
    {
        SetEquippedItemInternal(itemType, itemData);
        Debug.Log($"[PlayerEquipmentManager] Equipment data set: {itemType} = {itemData?.itemID ?? "null"}");
        
        // Notify CharacterVisual components to update
        NotifyCharacterVisualsUpdated();
    }
    
    /// <summary>
    /// Internal method to set equipment data without triggering notifications
    /// </summary>
    private void SetEquippedItemInternal(ItemTypes itemType, ItemData itemData)
    {
        switch (itemType)
        {
            case ItemTypes.Helmet: helmetData = itemData; break;
            case ItemTypes.Primary: primaryData = itemData; break;
            case ItemTypes.Secondary: secondaryData = itemData; break;
            case ItemTypes.Armor: armorData = itemData; break;
            case ItemTypes.Boots: bootsData = itemData; break;
        }
    }
    
    /// <summary>
    /// Get array of equipped item names for saving to PlayerData
    /// </summary>
    public string[] GetEquippedItemNames()
    {
        List<string> equippedIDs = new List<string>();
        
        if (helmetData != null) equippedIDs.Add($"Helmet:{helmetData.itemID}");
        if (primaryData != null) equippedIDs.Add($"Primary:{primaryData.itemID}");
        if (secondaryData != null) equippedIDs.Add($"Secondary:{secondaryData.itemID}");
        if (armorData != null) equippedIDs.Add($"Armor:{armorData.itemID}");
        if (bootsData != null) equippedIDs.Add($"Boots:{bootsData.itemID}");
        
        return equippedIDs.ToArray();
    }
    
    /// <summary>
    /// Clear all equipment data (public method with notifications)
    /// </summary>
    public void ClearEquipmentData()
    {
        ClearEquipmentDataInternal();
        NotifyCharacterVisualsUpdated();
        Debug.Log("[PlayerEquipmentManager] Equipment data cleared - characters will show base appearance");
    }
    
    /// <summary>
    /// Internal method to clear equipment data without triggering notifications
    /// </summary>
    private void ClearEquipmentDataInternal()
    {
        helmetData = null;
        primaryData = null;
        secondaryData = null;
        armorData = null;
        bootsData = null;
    }
    
    #endregion
    
    #region Helper Methods
    
    /// <summary>
    /// Notify all CharacterVisual components in the scene to update
    /// </summary>
    private void NotifyCharacterVisualsUpdated()
    {
        var characterVisuals = FindObjectsByType<CharacterVisual>(FindObjectsSortMode.None);
        foreach (var visual in characterVisuals)
        {
            visual.UpdateAllVisuals();
        }
        
        if (characterVisuals.Length > 0)
        {
            Debug.Log($"[PlayerEquipmentManager] 📡 Updated {characterVisuals.Length} CharacterVisual components");
        }
    }
    
    /// <summary>
    /// Debug method to check current equipment state
    /// </summary>
    [ContextMenu("Debug Equipment State")]
    public void DebugEquipmentState()
    {
        Debug.Log("=== PlayerEquipmentManager Debug State ===");
        
        var items = new[] {
            ("Helmet", helmetData),
            ("Primary", primaryData),
            ("Secondary", secondaryData),
            ("Armor", armorData),
            ("Boots", bootsData)
        };
        
        foreach (var (name, data) in items)
        {
            string status = data != null ? $"✅ {data.itemID} ({data.displayName})" : "❌ EMPTY";
            Debug.Log($"  {name}: {status}");
        }
        
        Debug.Log($"Total equipped items: {GetEquippedItemNames().Length}");
    }
    
    #endregion
}