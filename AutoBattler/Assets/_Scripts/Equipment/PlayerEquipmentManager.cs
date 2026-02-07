using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Global data manager for player equipment. 
/// Handles data persistence and provides equipment information to all scenes.
/// Separates data management from UI instantiation.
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
    
    [Header("UI Elements - Only for Equipment Scene")]
    public Image helmetImage;
    public Image primaryImage;
    public Image secondaryImage;
    public Image armorImage;
    public Image bootsImage;
    
    [Header("Equipment Slot Frames - Only for Equipment Scene")]
    public InventoryFrame helmetSlot;
    public InventoryFrame primarySlot;
    public InventoryFrame secondarySlot;
    public InventoryFrame armorSlot;
    public InventoryFrame bootsSlot;
    
    [Header("Item Spawning - Only for Equipment Scene")]
    public ItemInstance itemInstancePrefab;
    
    // UI-specific ItemInstances (only used in equipment scene)
    private ItemInstance helmetInstance;
    private ItemInstance primaryInstance;
    private ItemInstance secondaryInstance;
    private ItemInstance armorInstance;
    private ItemInstance bootsInstance;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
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
        Debug.Log($"[PlayerEquipmentManager] Loading equipment data for {(equippedItemIDs?.Length ?? 0)} items");
        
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
    /// Set equipment data directly (used by equipment scene when items are equipped)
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
    
    #region UI Scene Management (Equipment Scene Only)
    
    /// <summary>
    /// Equip item with UI instantiation (only for equipment scene)
    /// </summary>
    public bool EquipItemWithUI(ItemInstance item)
    {
        if (item == null || item.gameObject == null) return false;
        
        Debug.Log($"[PlayerEquipmentManager] Equipping item with UI: {item.itemType}");
        
        // Unequip current item if exists
        UnequipItemWithUI(item.itemType);
        
        // Set the equipped item data
        SetEquippedItem(item.itemType, item.ItemData);
        
        // Set UI instance
        SetEquippedItemInstance(item.itemType, item);
        
        // Update character visual image
        Image targetImage = GetEquipmentImage(item.itemType);
        if (targetImage != null)
        {
            targetImage.sprite = item.GetIcon();
            targetImage.enabled = true;
        }

        Debug.Log($"[PlayerEquipmentManager] Equipped {item.itemType} with UI");
        return true;
    }

    /// <summary>
    /// Unequip item with UI cleanup (only for equipment scene)
    /// </summary>
    public bool UnequipItemWithUI(ItemTypes itemType)
    {
        ItemInstance currentEquipped = GetEquippedItemInstance(itemType);
        
        if (currentEquipped != null)
        {
            // Destroy the UI instance
            Destroy(currentEquipped.gameObject);
            SetEquippedItemInstance(itemType, null);
        }
        
        // Clear the equipment data
        SetEquippedItem(itemType, null);
        
        // Clear character visual image
        Image targetImage = GetEquipmentImage(itemType);
        if (targetImage != null)
        {
            targetImage.sprite = null;
            targetImage.enabled = false;
        }

        Debug.Log($"[PlayerEquipmentManager] Unequipped {itemType} with UI cleanup");
        return true;
    }
    
    /// <summary>
    /// Load equipment with full UI instantiation (only for equipment scene)
    /// </summary>
    public void LoadEquipmentWithUI(string[] equippedItemIDs)
    {
        Debug.Log("[PlayerEquipmentManager] Loading equipment with UI instantiation");
        
        // First load the data
        LoadEquipmentData(equippedItemIDs);
        
        // Then create UI instances for the equipment scene
        if (HasUIComponents())
        {
            CreateUIInstancesFromData();
        }
    }
    
    /// <summary>
    /// Create UI instances from loaded data (equipment scene only)
    /// </summary>
    private void CreateUIInstancesFromData()
    {
        Debug.Log("[PlayerEquipmentManager] Creating UI instances from data");
        
        if (helmetData != null) CreateUIInstanceForItem(ItemTypes.Helmet, helmetData);
        if (primaryData != null) CreateUIInstanceForItem(ItemTypes.Primary, primaryData);
        if (secondaryData != null) CreateUIInstanceForItem(ItemTypes.Secondary, secondaryData);
        if (armorData != null) CreateUIInstanceForItem(ItemTypes.Armor, armorData);
        if (bootsData != null) CreateUIInstanceForItem(ItemTypes.Boots, bootsData);
    }
    
    /// <summary>
    /// Create UI instance for a specific item (equipment scene only)
    /// </summary>
    private void CreateUIInstanceForItem(ItemTypes itemType, ItemData itemData)
    {
        if (itemInstancePrefab == null) return;
        
        InventoryFrame targetSlot = GetEquipmentSlot(itemType);
        if (targetSlot == null) return;
        
        // Create ItemInstance
        ItemInstance itemInstance = Instantiate(itemInstancePrefab, targetSlot.transform);
        itemInstance.Initialize(itemData.itemID);
        
        // Set in slot frame
        targetSlot.SetStoredItem(itemInstance);
        
        // Store reference
        SetEquippedItemInstance(itemType, itemInstance);
        
        // Update UI image
        Image targetImage = GetEquipmentImage(itemType);
        if (targetImage != null)
        {
            targetImage.sprite = itemData.icon;
            targetImage.enabled = true;
        }
        
        Debug.Log($"[PlayerEquipmentManager] Created UI instance for {itemType}: {itemData.itemID}");
    }
    
    /// <summary>
    /// Check if this instance has UI components (equipment scene)
    /// </summary>
    private bool HasUIComponents()
    {
        return helmetSlot != null && primarySlot != null && itemInstancePrefab != null;
    }
    
    #endregion
    
    #region Helper Methods
    
    /// <summary>
    /// Get the equipped item instance (UI only)
    /// </summary>
    public ItemInstance GetEquippedItemInstance(ItemTypes itemType)
    {
        return itemType switch
        {
            ItemTypes.Helmet => helmetInstance,
            ItemTypes.Primary => primaryInstance,
            ItemTypes.Secondary => secondaryInstance,
            ItemTypes.Armor => armorInstance,
            ItemTypes.Boots => bootsInstance,
            _ => null,
        };
    }
    
    /// <summary>
    /// Set the equipped item instance (UI only)
    /// </summary>
    private void SetEquippedItemInstance(ItemTypes itemType, ItemInstance item)
    {
        switch (itemType)
        {
            case ItemTypes.Helmet: helmetInstance = item; break;
            case ItemTypes.Primary: primaryInstance = item; break;
            case ItemTypes.Secondary: secondaryInstance = item; break;
            case ItemTypes.Armor: armorInstance = item; break;
            case ItemTypes.Boots: bootsInstance = item; break;
        }
    }
    
    /// <summary>
    /// Get the equipment slot frame for a given item type
    /// </summary>
    private InventoryFrame GetEquipmentSlot(ItemTypes itemType)
    {
        return itemType switch
        {
            ItemTypes.Helmet => helmetSlot,
            ItemTypes.Primary => primarySlot,
            ItemTypes.Secondary => secondarySlot,
            ItemTypes.Armor => armorSlot,
            ItemTypes.Boots => bootsSlot,
            _ => null
        };
    }
    
    /// <summary>
    /// Get the character visual image for a specific equipment slot
    /// </summary>
    private Image GetEquipmentImage(ItemTypes itemType)
    {
        return itemType switch
        {
            ItemTypes.Helmet => helmetImage,
            ItemTypes.Primary => primaryImage,
            ItemTypes.Secondary => secondaryImage,
            ItemTypes.Armor => armorImage,
            ItemTypes.Boots => bootsImage,
            _ => null,
        };
    }
    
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
            Debug.Log($"[PlayerEquipmentManager] Updated {characterVisuals.Length} CharacterVisual components");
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
            string status = data != null ? $" {data.itemID} ({data.displayName})" : " EMPTY";
            Debug.Log($"  {name}: {status}");
        }
        
        Debug.Log($"Total equipped items: {GetEquippedItemNames().Length}");
    }
    
    #endregion
}