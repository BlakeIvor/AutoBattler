using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System;

/// <summary>
/// Equipment management component using event-driven architecture.
/// Now subscribes to GameEvents for automatic UI updates when equipment changes.
/// Handles equipment UI, drag/drop functionality, and visual updates.
/// Designed to work as a tab within MenusManager.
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
    
    // Drag/drop state management
    private static bool isDragOperationActive = false;
    private static bool suppressEventRefresh = false;

    #region Unity Lifecycle & Event Subscription

    private void OnEnable()
    {
        // Subscribe to equipment events for automatic UI updates
        GameEvents.OnEquipmentChanged += OnEquipmentChanged;
        
        Debug.Log("[CharacterEquipmentScene] Subscribed to equipment change events");
    }
    
    private void OnDisable()
    {
        // Always unsubscribe to prevent memory leaks
        GameEvents.OnEquipmentChanged -= OnEquipmentChanged;
        
        Debug.Log("[CharacterEquipmentScene] Unsubscribed from equipment change events");
    }
    
    /// <summary>
    /// Handle equipment change events with drag/drop awareness
    /// </summary>
    private void OnEquipmentChanged()
    {
        // Don't auto-refresh UI during drag operations to prevent destroying ItemInstances
        if (suppressEventRefresh || isDragOperationActive)
        {
            Debug.Log("[CharacterEquipmentScene] Skipping event-driven UI refresh during drag operation");
            return;
        }
        
        RefreshEquipmentUI();
    }

    #endregion

    #region Drag/Drop State Management (Static for Global Access)
    
    /// <summary>
    /// Call this when a drag operation starts
    /// </summary>
    public static void SetDragOperationActive(bool active)
    {
        isDragOperationActive = active;
        Debug.Log($"[CharacterEquipmentScene] Drag operation {(active ? "started" : "ended")}");
    }
    
    /// <summary>
    /// Call this to temporarily suppress event-driven refreshes
    /// </summary>
    public static void SetSuppressEventRefresh(bool suppress)
    {
        suppressEventRefresh = suppress;
        Debug.Log($"[CharacterEquipmentScene] Event refresh suppression {(suppress ? "enabled" : "disabled")}");
    }
    
    #endregion

    #region Initialization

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
        
        SetupEquipmentTab();
        isInitialized = true;
    }
    
    private void SetupEquipmentTab()
    {
        Debug.Log("[CharacterEquipmentScene] Setting up equipment tab");
        FindUIReferences();
        ValidateUISetup();
        LoadPlayerData();
        Debug.Log("[CharacterEquipmentScene] Equipment tab setup complete!");
    }
    
    private void FindUIReferences()
    {
        if (inventoryHolder == null)
        {
            inventoryHolder = FindFirstObjectByType<InventoryHolder>();
        }
        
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
        }
    }
    
    private void ValidateUISetup()
    {
        bool hasRequiredComponents = true;
        if (helmetSlot == null) { Debug.LogError("[CharacterEquipmentScene] helmetSlot not assigned!"); hasRequiredComponents = false; }
        if (primarySlot == null) { Debug.LogError("[CharacterEquipmentScene] primarySlot not assigned!"); hasRequiredComponents = false; }
        if (itemInstancePrefab == null) { Debug.LogError("[CharacterEquipmentScene] itemInstancePrefab not assigned!"); hasRequiredComponents = false; }
        if (!hasRequiredComponents)
        {
            Debug.LogError("[CharacterEquipmentScene] Missing required UI components - please assign in inspector!");
        }
    }
    
    private void LoadPlayerData()
    {
        if (PlayerAccount.Instance?.playerData == null || PlayerEquipmentManager.Instance == null)
            return;
            
        if (inventoryHolder != null && PlayerAccount.Instance.playerData.ownedItems != null)
        {
            inventoryHolder.LoadOwnedItems(PlayerAccount.Instance.playerData.ownedItems);
        }
        
        LoadEquipmentWithUI(PlayerAccount.Instance.playerData.equippedItems);
    }

    #endregion
    
    #region Equipment Loading & UI Management
    
    public void LoadEquipmentWithUI(string[] equippedItemIDs)
    {
        SetSuppressEventRefresh(true);
        
        try
        {
            PlayerEquipmentManager.Instance.LoadEquipmentData(equippedItemIDs);
            ClearEquipmentUI();
            CreateUIInstancesFromData();
        }
        finally
        {
            SetSuppressEventRefresh(false);
        }
    }
    
    public void RefreshEquipmentUI()
    {
        if (PlayerEquipmentManager.Instance == null) return;
        ClearEquipmentUI();
        CreateUIInstancesFromData();
    }
    
    private void ClearEquipmentUI()
    {
        var equipmentSlots = new[] { helmetSlot, primarySlot, secondarySlot, armorSlot, bootsSlot };
        var equipmentImages = new[] { helmetImage, primaryImage, secondaryImage, armorImage, bootsImage };
        
        for (int i = 0; i < equipmentSlots.Length; i++)
        {
            var slot = equipmentSlots[i];
            if (slot?.GetStoredItem() != null)
            {
                var storedItem = slot.GetStoredItem();
                slot.ClearStoredItemReference();
                Destroy(storedItem.gameObject);
            }
            
            var image = equipmentImages[i];
            if (image != null)
            {
                image.sprite = null;
                image.enabled = false;
            }
        }
        
        helmetInstance = primaryInstance = secondaryInstance = armorInstance = bootsInstance = null;
    }
    
    private void CreateUIInstancesFromData()
    {
        var items = new[]
        {
            (ItemTypes.Helmet, PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Helmet)),
            (ItemTypes.Primary, PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Primary)),
            (ItemTypes.Secondary, PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Secondary)),
            (ItemTypes.Armor, PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Armor)),
            (ItemTypes.Boots, PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Boots))
        };
        
        foreach (var (itemType, itemData) in items)
        {
            if (itemData != null)
                CreateUIInstanceForItem(itemType, itemData);
        }
    }
    
    private void CreateUIInstanceForItem(ItemTypes itemType, ItemData itemData)
    {
        if (itemInstancePrefab == null) return;
        
        var targetSlot = GetEquipmentSlot(itemType);
        if (targetSlot == null) return;
        
        var itemInstance = Instantiate(itemInstancePrefab, targetSlot.transform);
        itemInstance.Initialize(itemData.itemID);
        targetSlot.SetStoredItem(itemInstance, true, true);
        SetEquippedItemInstance(itemType, itemInstance);
        
        var targetImage = GetEquipmentImage(itemType);
        if (targetImage != null)
        {
            targetImage.sprite = itemData.icon;
            targetImage.enabled = true;
        }
    }

    #endregion
    
    #region Equipment Actions - Drag/Drop Safe
    
    public void EquipItemWithUI(ItemInstance item)
    {
        if (item?.gameObject == null) return;
        
        bool wasAlreadySuppressed = suppressEventRefresh;
        if (!wasAlreadySuppressed) SetSuppressEventRefresh(true);
        
        try
        {
            // Get the currently tracked UI instance for this slot
            var currentEquipped = GetEquippedItemInstance(item.itemType);
            
            // If it's a different instance, clean up the old one
            if (currentEquipped != null && currentEquipped != item)
            {
                Destroy(currentEquipped.gameObject);
            }
            
            // Update data and track THIS instance as the equipped item
            PlayerEquipmentManager.Instance.SetEquippedItem(item.itemType, item.ItemData);
            SetEquippedItemInstance(item.itemType, item);
            
            // Update the equipment image from the item's icon
            var targetImage = GetEquipmentImage(item.itemType);
            if (targetImage != null)
            {
                targetImage.sprite = item.GetIcon();
                targetImage.enabled = targetImage.sprite != null;
            }
        }
        finally
        {
            if (!wasAlreadySuppressed)
            {
                SetSuppressEventRefresh(false);
                GameEvents.TriggerEquipmentChanged();
            }
        }
    }
    
    public void UnequipItemWithUI(ItemTypes itemType)
    {
        bool wasAlreadySuppressed = suppressEventRefresh;
        if (!wasAlreadySuppressed) SetSuppressEventRefresh(true);
        
        try
        {
            var currentEquipped = GetEquippedItemInstance(itemType);
            if (currentEquipped != null)
            {
                Destroy(currentEquipped.gameObject);
                SetEquippedItemInstance(itemType, null);
            }
            
            PlayerEquipmentManager.Instance.SetEquippedItem(itemType, null);
            
            var targetImage = GetEquipmentImage(itemType);
            if (targetImage != null)
            {
                targetImage.sprite = null;
                targetImage.enabled = false;
            }
        }
        finally
        {
            if (!wasAlreadySuppressed)
            {
                SetSuppressEventRefresh(false);
                GameEvents.TriggerEquipmentChanged();
            }
        }
    }
    
    public void UnequipItemWithoutDestroy(ItemTypes itemType)
    {
        bool wasAlreadySuppressed = suppressEventRefresh;
        if (!wasAlreadySuppressed) SetSuppressEventRefresh(true);
        
        try
        {
            SetEquippedItemInstance(itemType, null);
            PlayerEquipmentManager.Instance.SetEquippedItem(itemType, null);
            
            var targetImage = GetEquipmentImage(itemType);
            if (targetImage != null)
            {
                targetImage.sprite = null;
                targetImage.enabled = false;
            }
        }
        finally
        {
            if (!wasAlreadySuppressed)
            {
                SetSuppressEventRefresh(false);
                GameEvents.TriggerEquipmentChanged();
            }
        }
    }

    #endregion
    
    #region UI Helper Methods
    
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
    
    #region Legacy Compatibility
    
    public void OnItemEquipped(ItemInstance item) => EquipItemWithUI(item);
    public void OnItemUnequipped(ItemTypes itemType) => UnequipItemWithUI(itemType);
    
    #endregion
}
