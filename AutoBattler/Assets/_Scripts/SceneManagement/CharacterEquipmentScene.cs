using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System;

/// <summary>
/// Equipment management component designed to work as a tab within MenusManager.
/// Handles equipment UI, drag/drop functionality, and visual updates.
/// No longer supports standalone operation - always used as part of tab system.
/// </summary>
public class CharacterEquipmentScene : MonoBehaviour
{
    [Header("UI References")]
    public InventoryHolder inventoryHolder;
    
    [Header("Equipment Visual Images")]
    [Tooltip("UI images that show equipped items on character")]
    public Image helmetImage;
    public Image primaryImage;
    public Image secondaryImage;
    public Image armorImage;
    public Image bootsImage;
    
    [Header("Equipment Slot Frames")]
    [Tooltip("InventoryFrame slots where equipment can be placed")]
    public InventoryFrame helmetSlot;
    public InventoryFrame primarySlot;
    public InventoryFrame secondarySlot;
    public InventoryFrame armorSlot;
    public InventoryFrame bootsSlot;
    
    [Header("Item Spawning")]
    [Tooltip("Prefab used to create item UI instances")]
    public ItemInstance itemInstancePrefab;
    
    // UI-specific ItemInstances (only used in this scene)
    private ItemInstance helmetInstance;
    private ItemInstance primaryInstance;
    private ItemInstance secondaryInstance;
    private ItemInstance armorInstance;
    private ItemInstance bootsInstance;
    
    // Initialization state
    private bool isInitialized = false;

    /// <summary>
    /// Initialize as a tab within MenusManager
    /// </summary>
    public void InitializeAsTab()
    {
        if (isInitialized)
        {
            Debug.Log("[CharacterEquipmentScene] Already initialized, skipping");
            return;
        }
        
        Debug.Log("[CharacterEquipmentScene] Initializing as tab");
        
        if (GameManager.Instance == null || !GameManager.Instance.IsReady)
        {
            Debug.LogWarning("[CharacterEquipmentScene] GameManager not ready - cannot initialize yet");
            return;
        }
        
        if (PlayerEquipmentManager.Instance == null)
        {
            Debug.LogWarning("[CharacterEquipmentScene] PlayerEquipmentManager not ready - cannot initialize yet");
            return;
        }
        
        // Initialize immediately since systems should already be ready when called by MenusManager
        SetupEquipmentTab();
        isInitialized = true;
    }
    
    /// <summary>
    /// Setup the equipment tab
    /// </summary>
    private void SetupEquipmentTab()
    {
        Debug.Log("[CharacterEquipmentScene] Setting up equipment tab");
        
        // Find UI references if not assigned
        FindUIReferences();
        
        // Validate UI setup
        ValidateUISetup();
        
        // Load player data
        LoadPlayerData();
        
        Debug.Log("[CharacterEquipmentScene] Equipment tab setup complete!");
    }
    
    /// <summary>
    /// Find UI references if not assigned in inspector
    /// </summary>
    private void FindUIReferences()
    {
        if (inventoryHolder == null)
        {
            inventoryHolder = FindFirstObjectByType<InventoryHolder>();
            Debug.Log($"[CharacterEquipmentScene] InventoryHolder {(inventoryHolder != null ? "found" : "NOT FOUND")}");
        }
        
        // Auto-find UI elements if not assigned
        if (helmetSlot == null || primarySlot == null)
        {
            var allFrames = FindObjectsByType<InventoryFrame>(FindObjectsSortMode.None);
            foreach (var frame in allFrames)
            {
                switch (frame.acceptedItemType)
                {
                    case ItemTypes.Helmet: if (helmetSlot == null) helmetSlot = frame; break;
                    case ItemTypes.Primary: if (primarySlot == null) primarySlot = frame; break;
                    case ItemTypes.Secondary: if (secondarySlot == null) secondarySlot = frame; break;
                    case ItemTypes.Armor: if (armorSlot == null) armorSlot = frame; break;
                    case ItemTypes.Boots: if (bootsSlot == null) bootsSlot = frame; break;
                }
            }
            Debug.Log("[CharacterEquipmentScene] Auto-found equipment slots");
        }
    }
    
    /// <summary>
    /// Validate that all required UI components are assigned
    /// </summary>
    private void ValidateUISetup()
    {
        bool hasRequiredComponents = true;
        
        if (helmetSlot == null) { Debug.LogError("[CharacterEquipmentScene] helmetSlot not assigned!"); hasRequiredComponents = false; }
        if (primarySlot == null) { Debug.LogError("[CharacterEquipmentScene] primarySlot not assigned!"); hasRequiredComponents = false; }
        if (itemInstancePrefab == null) { Debug.LogError("[CharacterEquipmentScene] itemInstancePrefab not assigned!"); hasRequiredComponents = false; }
        
        if (hasRequiredComponents)
        {
            Debug.Log("[CharacterEquipmentScene] All required UI components are assigned");
        }
        else
        {
            Debug.LogError("[CharacterEquipmentScene] Missing required UI components! Equipment UI may not work correctly.");
        }
    }
    
    /// <summary>
    /// Load player data into the equipment tab
    /// </summary>
    private void LoadPlayerData()
    {
        Debug.Log("[CharacterEquipmentScene] Loading player data for equipment tab");
        
        if (PlayerAccount.Instance?.playerData == null)
        {
            Debug.LogWarning("[CharacterEquipmentScene] Cannot load - PlayerAccount data not available");
            return;
        }
        
        if (PlayerEquipmentManager.Instance == null)
        {
            Debug.LogError("[CharacterEquipmentScene] Cannot load - PlayerEquipmentManager not available");
            return;
        }
        
        // Load inventory items into UI
        if (inventoryHolder != null && PlayerAccount.Instance.playerData.ownedItems != null)
        {
            inventoryHolder.LoadOwnedItems(PlayerAccount.Instance.playerData.ownedItems);
            Debug.Log($"[CharacterEquipmentScene] Loaded {PlayerAccount.Instance.playerData.ownedItems.Length} owned items into inventory UI");
        }
        
        // Load equipped items with UI instantiation
        LoadEquipmentWithUI(PlayerAccount.Instance.playerData.equippedItems);
        
        Debug.Log("[CharacterEquipmentScene] Player data loaded with UI instantiation complete");
    }
    
    /// <summary>
    /// Load equipment with full UI instantiation
    /// </summary>
    public void LoadEquipmentWithUI(string[] equippedItemIDs)
    {
        Debug.Log($"[CharacterEquipmentScene] LoadEquipmentWithUI called with {(equippedItemIDs?.Length ?? 0)} items");
        
        // First ensure data is loaded in PlayerEquipmentManager
        PlayerEquipmentManager.Instance.LoadEquipmentData(equippedItemIDs);
        
        // Then create UI instances for the equipment scene
        CreateUIInstancesFromData();
    }
    
    /// <summary>
    /// Refresh equipment UI from current PlayerEquipmentManager data
    /// </summary>
    public void RefreshEquipmentUI()
    {
        Debug.Log("[CharacterEquipmentScene] RefreshEquipmentUI called - recreating UI from current equipment data");
        
        if (PlayerEquipmentManager.Instance == null)
        {
            Debug.LogError("[CharacterEquipmentScene] PlayerEquipmentManager not available for UI refresh");
            return;
        }
        
        // Clear existing equipment UI instances first
        ClearEquipmentUI();
        
        // Create fresh UI instances from current data
        CreateUIInstancesFromData();
        
        Debug.Log("[CharacterEquipmentScene] Equipment UI refresh complete");
    }
    
    /// <summary>
    /// Clear existing equipment UI instances
    /// </summary>
    private void ClearEquipmentUI()
    {
        Debug.Log("[CharacterEquipmentScene] Clearing existing equipment UI instances");
        
        var equipmentSlots = new[] { helmetSlot, primarySlot, secondarySlot, armorSlot, bootsSlot };
        var equipmentImages = new[] { helmetImage, primaryImage, secondaryImage, armorImage, bootsImage };
        
        // Clear equipment slot instances WITHOUT calling UnequipItemWithUI (which clears PlayerEquipmentManager)
        for (int i = 0; i < equipmentSlots.Length; i++)
        {
            var slot = equipmentSlots[i];
            if (slot != null)
            {
                var storedItem = slot.GetStoredItem();
                if (storedItem != null)
                {
                    Debug.Log($"[CharacterEquipmentScene] Destroying existing item UI in slot: {storedItem.itemID}");
                    // Clear the slot reference WITHOUT triggering unequip logic
                    slot.ClearStoredItemReference();
                    // Destroy only the UI GameObject
                    Destroy(storedItem.gameObject);
                }
            }
        }
        
        // Clear equipment visual images
        for (int i = 0; i < equipmentImages.Length; i++)
        {
            var image = equipmentImages[i];
            if (image != null)
            {
                image.sprite = null;
                image.enabled = false;
            }
        }
        
        // Clear internal references
        helmetInstance = null;
        primaryInstance = null;
        secondaryInstance = null;
        armorInstance = null;
        bootsInstance = null;
        
        Debug.Log("[CharacterEquipmentScene] Equipment UI cleared (data preserved in PlayerEquipmentManager)");
    }
    
    /// <summary>
    /// Create UI instances from loaded data (equipment scene only)
    /// </summary>
    private void CreateUIInstancesFromData()
    {
        Debug.Log("[CharacterEquipmentScene] Creating UI instances from PlayerEquipmentManager data");
        
        var helmet = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Helmet);
        var primary = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Primary);
        var secondary = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Secondary);
        var armor = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Armor);
        var boots = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Boots);
        
        int itemsCreated = 0;
        
        if (helmet != null) 
        { 
            CreateUIInstanceForItem(ItemTypes.Helmet, helmet); 
            itemsCreated++; 
        }
        if (primary != null) 
        { 
            CreateUIInstanceForItem(ItemTypes.Primary, primary); 
            itemsCreated++; 
        }
        if (secondary != null) 
        { 
            CreateUIInstanceForItem(ItemTypes.Secondary, secondary); 
            itemsCreated++; 
        }
        if (armor != null) 
        { 
            CreateUIInstanceForItem(ItemTypes.Armor, armor); 
            itemsCreated++; 
        }
        if (boots != null) 
        { 
            CreateUIInstanceForItem(ItemTypes.Boots, boots); 
            itemsCreated++; 
        }
        
        Debug.Log($"[CharacterEquipmentScene] Created {itemsCreated} equipment UI instances");
    }
    
    /// <summary>
    /// Create UI instance for a specific item (equipment scene only)
    /// </summary>
    private void CreateUIInstanceForItem(ItemTypes itemType, ItemData itemData)
    {
        if (itemInstancePrefab == null) 
        {
            Debug.LogError("[CharacterEquipmentScene] ItemInstance prefab not assigned!");
            return;
        }
        
        InventoryFrame targetSlot = GetEquipmentSlot(itemType);
        if (targetSlot == null)
        {
            Debug.LogWarning($"[CharacterEquipmentScene] No slot found for {itemType}");
            return;
        }
        
        Debug.Log($"[CharacterEquipmentScene] Creating ItemInstance for {itemType}: {itemData.itemID} in slot on {targetSlot.gameObject.name}");
        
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
        
        Debug.Log($"[CharacterEquipmentScene] Created UI instance for {itemType}: {itemData.itemID}");
    }
    
    /// <summary>
    /// Equip item with UI instantiation (called by UI drag/drop system)
    /// </summary>
    public void EquipItemWithUI(ItemInstance item)
    {
        if (item == null || item.gameObject == null) return;
        
        Debug.Log($"[CharacterEquipmentScene] Equipping item with UI: {item.itemType} - {item.itemID}");
        
        // Unequip current item if exists
        UnequipItemWithUI(item.itemType);
        
        // Set the equipped item data in PlayerEquipmentManager
        // This will trigger auto-save via PlayerEquipmentManager.TriggerAutoSave()
        PlayerEquipmentManager.Instance.SetEquippedItem(item.itemType, item.ItemData);
        
        // Verify it was set
        ItemData verifyData = PlayerEquipmentManager.Instance.GetEquippedItem(item.itemType);
        Debug.Log($"[CharacterEquipmentScene] Verification - {item.itemType} now equipped: {(verifyData != null ? verifyData.itemID : "NULL")}");
        
        // Set UI instance
        SetEquippedItemInstance(item.itemType, item);
        
        // Update character visual image
        Image targetImage = GetEquipmentImage(item.itemType);
        if (targetImage != null)
        {
            targetImage.sprite = item.GetIcon();
            targetImage.enabled = true;
        }

        // Note: Auto-save is handled by PlayerEquipmentManager.SetEquippedItem() to avoid duplicate saves
        Debug.Log($"[CharacterEquipmentScene] Equipped {item.itemType} with UI complete (auto-saved via PlayerEquipmentManager)");
    }
    
    /// <summary>
    /// Unequip item with UI cleanup (called by UI drag/drop system)
    /// </summary>
    public void UnequipItemWithUI(ItemTypes itemType)
    {
        Debug.Log($"[CharacterEquipmentScene] Unequipping {itemType} with UI cleanup");
        
        ItemInstance currentEquipped = GetEquippedItemInstance(itemType);
        string unequippedItemName = currentEquipped?.itemID ?? "unknown";
        
        if (currentEquipped != null)
        {
            Debug.Log($"[CharacterEquipmentScene] Destroying UI instance for {itemType}: {currentEquipped.itemID}");
            // Destroy the UI instance
            Destroy(currentEquipped.gameObject);
            SetEquippedItemInstance(itemType, null);
        }
        else
        {
            Debug.Log($"[CharacterEquipmentScene] No UI instance to destroy for {itemType}");
        }
        
        // Clear the equipment data in PlayerEquipmentManager
        // This will trigger auto-save via PlayerEquipmentManager.TriggerAutoSave()
        PlayerEquipmentManager.Instance.SetEquippedItem(itemType, null);
        
        // Verify it was cleared
        ItemData verifyData = PlayerEquipmentManager.Instance.GetEquippedItem(itemType);
        Debug.Log($"[CharacterEquipmentScene] Verification - {itemType} now equipped: {(verifyData != null ? verifyData.itemID : "NULL")}");
        
        // Clear character visual image
        Image targetImage = GetEquipmentImage(itemType);
        if (targetImage != null)
        {
            targetImage.sprite = null;
            targetImage.enabled = false;
        }

        // Note: Auto-save is handled by PlayerEquipmentManager.SetEquippedItem() to avoid duplicate saves
        Debug.Log($"[CharacterEquipmentScene] Unequipped {itemType} with UI cleanup complete (auto-saved via PlayerEquipmentManager)");
    }
    
    /// <summary>
    /// Unequip item without destroying the ItemInstance (used when moving to inventory)
    /// </summary>
    public void UnequipItemWithoutDestroy(ItemTypes itemType)
    {
        Debug.Log($"[CharacterEquipmentScene] Unequipping {itemType} without destroying UI instance");
        
        ItemInstance currentEquipped = GetEquippedItemInstance(itemType);
        string unequippedItemName = currentEquipped?.itemID ?? "unknown";
        
        // Just clear the internal reference, don't destroy the ItemInstance
        SetEquippedItemInstance(itemType, null);
        
        // Clear the equipment data in PlayerEquipmentManager
        // This will trigger auto-save via PlayerEquipmentManager.TriggerAutoSave()
        PlayerEquipmentManager.Instance.SetEquippedItem(itemType, null);
        
        // Clear character visual image
        Image targetImage = GetEquipmentImage(itemType);
        if (targetImage != null)
        {
            targetImage.sprite = null;
            targetImage.enabled = false;
        }

        // Note: Auto-save is handled by PlayerEquipmentManager.SetEquippedItem() to avoid duplicate saves
        Debug.Log($"[CharacterEquipmentScene] Unequipped {itemType} without destroying instance - item moved to inventory (auto-saved via PlayerEquipmentManager)");
    }
    
    /// <summary>
    /// Auto-save player data with optional reason logging
    /// </summary>
    private void AutoSavePlayerData(string reason = "equipment change")
    {
        // Check if auto-save is enabled
        
        if (PlayerAccount.Instance == null)
        {
            Debug.LogWarning("[CharacterEquipmentScene] Cannot auto-save - PlayerAccount not available");
            return;
        }
        
        if (PlayerEquipmentManager.Instance == null)
        {
            Debug.LogWarning("[CharacterEquipmentScene] Cannot auto-save - PlayerEquipmentManager not available");
            return;
        }
        
        try
        {
            // Update player data with current equipment state
            PlayerAccount.Instance.SaveInventoryAndEquipment(inventoryHolder);
            Debug.Log($"[CharacterEquipmentScene] Auto-saved player data: {reason}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CharacterEquipmentScene] Failed to auto-save player data: {ex.Message}");
        }
    }
    
    #region UI Helper Methods
    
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
    public InventoryFrame GetEquipmentSlot(ItemTypes itemType)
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
    
    #endregion
    
    #region Legacy Compatibility (for InventoryFrame callbacks)
    
    /// <summary>
    /// Called when an item is equipped in the UI (connect this to your equipment UI)
    /// Legacy method for compatibility with existing InventoryFrame system
    /// </summary>
    public void OnItemEquipped(ItemInstance item)
    {
        EquipItemWithUI(item);
    }
    
    /// <summary>
    /// Called when an item is unequipped in the UI (connect this to your equipment UI)
    /// Legacy method for compatibility with existing InventoryFrame system
    /// </summary>
    public void OnItemUnequipped(ItemTypes itemType)
    {
        UnequipItemWithUI(itemType);
    }
    
    #endregion
}
