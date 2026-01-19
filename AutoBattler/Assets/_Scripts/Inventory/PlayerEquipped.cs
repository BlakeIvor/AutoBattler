using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class PlayerEquipped : MonoBehaviour
{
    public static PlayerEquipped Instance;
    
    [Header("Equipped Items")]
    public ItemInstance helmet;
    public ItemInstance primary;
    public ItemInstance secondary;
    public ItemInstance armor;
    public ItemInstance boots;

    [Header("UI Elements - Character Visual")]
    public Image helmetImage;
    public Image primaryImage;
    public Image secondaryImage;
    public Image armorImage;
    public Image bootsImage;
    
    [Header("Equipment Slot Frames")]
    public InventoryFrame helmetSlot;
    public InventoryFrame primarySlot;
    public InventoryFrame secondarySlot;
    public InventoryFrame armorSlot;
    public InventoryFrame bootsSlot;
    
    [Header("Item Spawning")]
    public ItemInstance itemInstancePrefab; // Generic prefab for spawning equipped items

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

    public static bool EquipItem(ItemInstance item)
    {
        if (item == null || item.gameObject == null) return false;
        
        if(item.itemType == ItemTypes.Helmet)
        {
            Instance.helmet = item;
            if (Instance.helmetImage != null)
            {
                Instance.helmetImage.sprite = item.GetIcon();
                Instance.helmetImage.enabled = true;
            }
        }
        else if(item.itemType == ItemTypes.Primary)
        {
            Instance.primary = item;
            if (Instance.primaryImage != null)
            {
                Instance.primaryImage.sprite = item.GetIcon();
                Instance.primaryImage.enabled = true;
            }
        }
        else if(item.itemType == ItemTypes.Secondary)
        {
            Instance.secondary = item;
            if (Instance.secondaryImage != null)
            {
                Instance.secondaryImage.sprite = item.GetIcon();
                Instance.secondaryImage.enabled = true;
            }
        }
        else if(item.itemType == ItemTypes.Armor)
        {
            Instance.armor = item;
            if (Instance.armorImage != null)
            {
                Instance.armorImage.sprite = item.GetIcon();
                Instance.armorImage.enabled = true;
            }
        }
        else if(item.itemType == ItemTypes.Boots)
        {
            Instance.boots = item;
            if (Instance.bootsImage != null)
            {
                Instance.bootsImage.sprite = item.GetIcon();
                Instance.bootsImage.enabled = true;
            }
        }
        else
        {
            GlobalDebugger.Log("Cannot equip item of type: " + item.itemType.ToString());
            return false;
        }

        GlobalDebugger.Log("Equipped " + item.itemType.ToString());
        
        // Notify CharacterVisual components to update
        NotifyCharacterVisualsUpdated();
        
        return true;
    }

    public static bool UnequipItem(ItemInstance item)
    {
        if (item == null) return false;
        
        if(item.itemType == ItemTypes.Helmet)
        {
            if(Instance.helmet == item)
            {
                Instance.helmet = null;
                if (Instance.helmetImage != null)
                {
                    Instance.helmetImage.sprite = null;
                    Instance.helmetImage.enabled = false;
                }
            }
        }
        else if(item.itemType == ItemTypes.Primary)
        {
            if(Instance.primary == item)
            {
                Instance.primary = null;
                if (Instance.primaryImage != null)
                {
                    Instance.primaryImage.sprite = null;
                    Instance.primaryImage.enabled = false;
                }
            }
        }
        else if(item.itemType == ItemTypes.Secondary)
        {
            if(Instance.secondary == item)
            {
                Instance.secondary = null;
                if (Instance.secondaryImage != null)
                {
                    Instance.secondaryImage.sprite = null;
                    Instance.secondaryImage.enabled = false;
                }
            }
        }
        else if(item.itemType == ItemTypes.Armor)
        {
            if(Instance.armor == item)
            {
                Instance.armor = null;
                if (Instance.armorImage != null)
                {
                    Instance.armorImage.sprite = null;
                    Instance.armorImage.enabled = false;
                }
            }
        }
        else if(item.itemType == ItemTypes.Boots)
        {
            if(Instance.boots == item)
            {
                Instance.boots = null;
                if (Instance.bootsImage != null)
                {
                    Instance.bootsImage.sprite = null;
                    Instance.bootsImage.enabled = false;
                }
            }
        }
        else
        {
            GlobalDebugger.Log("Cannot unequip item of type: " + item.itemType.ToString());
            return false;
        }

        GlobalDebugger.Log("Unequipped " + item.itemType.ToString());
        
        // Notify CharacterVisual components to update
        NotifyCharacterVisualsUpdated();
        
        return true;
    }

    /// <summary>
    /// Get array of equipped item names for saving to PlayerData
    /// </summary>
    public static string[] GetEquippedItemNames()
    {
        List<string> equippedIDs = new List<string>();
        
        if (Instance.helmet != null)
        {
            string id = !string.IsNullOrEmpty(Instance.helmet.itemID) ? Instance.helmet.itemID : Instance.helmet.name;
            equippedIDs.Add($"Helmet:{id}");
        }
        if (Instance.primary != null)
        {
            string id = !string.IsNullOrEmpty(Instance.primary.itemID) ? Instance.primary.itemID : Instance.primary.name;
            equippedIDs.Add($"Primary:{id}");
        }
        if (Instance.secondary != null)
        {
            string id = !string.IsNullOrEmpty(Instance.secondary.itemID) ? Instance.secondary.itemID : Instance.secondary.name;
            equippedIDs.Add($"Secondary:{id}");
        }
        if (Instance.armor != null)
        {
            string id = !string.IsNullOrEmpty(Instance.armor.itemID) ? Instance.armor.itemID : Instance.armor.name;
            equippedIDs.Add($"Armor:{id}");
        }
        if (Instance.boots != null)
        {
            string id = !string.IsNullOrEmpty(Instance.boots.itemID) ? Instance.boots.itemID : Instance.boots.name;
            equippedIDs.Add($"Boots:{id}");
        }
            
        return equippedIDs.ToArray();
    }

    /// <summary>
    /// Load equipped items from PlayerData (item IDs)
    /// </summary>
    public static void LoadEquippedItems(string[] equippedItemIDs)
    {
        GlobalDebugger.Log($"[PlayerEquipped] LoadEquippedItems called with {(equippedItemIDs != null ? equippedItemIDs.Length.ToString() : "null")} items");
        
        if (equippedItemIDs == null)
        {
            GlobalDebugger.Log("[PlayerEquipped] No equipped items to load (null array)");
            return;
        }
        
        if (equippedItemIDs.Length == 0)
        {
            GlobalDebugger.Log("[PlayerEquipped] No equipped items to load (empty array)");
            return;
        }
        
        if (GameManager.Instance == null || GameManager.Instance.itemDatabase == null)
        {
            GlobalDebugger.Log("[PlayerEquipped] Cannot load equipped items - GameManager or ItemDatabase not available");
            return;
        }
        
        if (Instance == null)
        {
            GlobalDebugger.Log("[PlayerEquipped] ERROR: Instance is null!");
            return;
        }

        GlobalDebugger.Log($"[PlayerEquipped] Starting to load {equippedItemIDs.Length} equipped items...");

        // Clear current equipment
        ClearAllEquipment();

        foreach (string itemEntry in equippedItemIDs)
        {
            GlobalDebugger.Log($"[PlayerEquipped] Processing equipped item entry: '{itemEntry}'");
            
            if (string.IsNullOrEmpty(itemEntry))
            {
                GlobalDebugger.Log("[PlayerEquipped] Skipping empty entry");
                continue;
            }

            string[] parts = itemEntry.Split(':');
            if (parts.Length != 2)
            {
                GlobalDebugger.Log($"[PlayerEquipped] Invalid entry format: '{itemEntry}' (expected 'SlotType:ItemID')");
                continue;
            }

            string slotType = parts[0];
            string itemID = parts[1];
            
            GlobalDebugger.Log($"[PlayerEquipped] Slot: {slotType}, ItemID: {itemID}");

            // Check if item exists in database
            if (!GameManager.Instance.itemDatabase.HasItem(itemID))
            {
                GlobalDebugger.Log($"[PlayerEquipped] Could not find item with ID: {itemID}");
                continue;
            }

            GlobalDebugger.Log($"[PlayerEquipped] Item '{itemID}' found in database, spawning...");

            // Get the appropriate slot frame
            InventoryFrame targetSlot = GetEquipmentSlot(slotType);
            if (targetSlot == null)
            {
                GlobalDebugger.Log($"[PlayerEquipped] WARNING: {slotType} slot frame not assigned!");
                continue;
            }

            // Spawn item instance into the slot
            ItemInstance itemInstance = SpawnEquippedItemInSlot(itemID, targetSlot);
            if (itemInstance == null)
            {
                GlobalDebugger.Log($"[PlayerEquipped] Failed to spawn item: {itemID}");
                continue;
            }
            
            GlobalDebugger.Log($"[PlayerEquipped] Item spawned successfully in slot frame, updating character visual: {slotType}");
            
            // Assign to the appropriate slot and update character visual
            if (slotType == "Helmet")
            {
                Instance.helmet = itemInstance;
                if (Instance.helmetImage != null)
                {
                    Instance.helmetImage.sprite = itemInstance.GetIcon();
                    Instance.helmetImage.enabled = true;
                    GlobalDebugger.Log("[PlayerEquipped] Helmet character visual updated");
                }
            }
            else if (slotType == "Primary")
            {
                Instance.primary = itemInstance;
                if (Instance.primaryImage != null)
                {
                    Instance.primaryImage.sprite = itemInstance.GetIcon();
                    Instance.primaryImage.enabled = true;
                    GlobalDebugger.Log("[PlayerEquipped] Primary character visual updated");
                }
            }
            else if (slotType == "Secondary")
            {
                Instance.secondary = itemInstance;
                if (Instance.secondaryImage != null)
                {
                    Instance.secondaryImage.sprite = itemInstance.GetIcon();
                    Instance.secondaryImage.enabled = true;
                    GlobalDebugger.Log("[PlayerEquipped] Secondary character visual updated");
                }
            }
            else if (slotType == "Armor")
            {
                Instance.armor = itemInstance;
                if (Instance.armorImage != null)
                {
                    Instance.armorImage.sprite = itemInstance.GetIcon();
                    Instance.armorImage.enabled = true;
                    GlobalDebugger.Log("[PlayerEquipped] Armor character visual updated");
                }
            }
            else if (slotType == "Boots")
            {
                Instance.boots = itemInstance;
                if (Instance.bootsImage != null)
                {
                    Instance.bootsImage.sprite = itemInstance.GetIcon();
                    Instance.bootsImage.enabled = true;
                    GlobalDebugger.Log("[PlayerEquipped] Boots character visual updated");
                }
            }

            GlobalDebugger.Log($"[PlayerEquipped] Successfully loaded and equipped item: {slotType} - {itemID}");
        }
        
        GlobalDebugger.Log("[PlayerEquipped] Finished loading equipped items");
    }
    
    /// <summary>
    /// Get the equipment slot frame for a given slot type
    /// </summary>
    private static InventoryFrame GetEquipmentSlot(string slotType)
    {
        switch (slotType)
        {
            case "Helmet": return Instance.helmetSlot;
            case "Primary": return Instance.primarySlot;
            case "Secondary": return Instance.secondarySlot;
            case "Armor": return Instance.armorSlot;
            case "Boots": return Instance.bootsSlot;
            default: return null;
        }
    }
    
    /// <summary>
    /// Spawn an item instance into an equipment slot frame (visible in UI)
    /// </summary>
    private static ItemInstance SpawnEquippedItemInSlot(string itemID, InventoryFrame slot)
    {
        GlobalDebugger.Log($"[PlayerEquipped] SpawnEquippedItemInSlot called for itemID: '{itemID}' in slot: {slot.name}");
        
        if (Instance.itemInstancePrefab == null)
        {
            GlobalDebugger.Log("[PlayerEquipped] ERROR: ItemInstance prefab not assigned to PlayerEquipped!");
            return null;
        }
        
        GlobalDebugger.Log("[PlayerEquipped] Instantiating item prefab in equipment slot...");
        ItemInstance itemInstance = Instantiate(Instance.itemInstancePrefab, slot.transform);
        
        if (itemInstance == null)
        {
            GlobalDebugger.Log("[PlayerEquipped] ERROR: Failed to instantiate item!");
            return null;
        }
        
        GlobalDebugger.Log($"[PlayerEquipped] Initializing item with ID: '{itemID}'");
        itemInstance.Initialize(itemID);
        
        GlobalDebugger.Log("[PlayerEquipped] Setting item in slot frame");
        slot.SetStoredItem(itemInstance);
        
        GlobalDebugger.Log("[PlayerEquipped] Item spawned successfully in equipment slot frame");
        return itemInstance;
    }
    
    /// <summary>
    /// Spawn an item instance for equipment (hidden, just for data) - OLD METHOD, kept for compatibility
    /// </summary>
    private static ItemInstance SpawnEquippedItem(string itemID)
    {
        GlobalDebugger.Log($"[PlayerEquipped] SpawnEquippedItem (hidden) called for itemID: '{itemID}'");
        
        if (Instance.itemInstancePrefab == null)
        {
            GlobalDebugger.Log("[PlayerEquipped] ERROR: ItemInstance prefab not assigned to PlayerEquipped!");
            return null;
        }
        
        GlobalDebugger.Log("[PlayerEquipped] Instantiating item prefab...");
        ItemInstance itemInstance = Instantiate(Instance.itemInstancePrefab, Instance.transform);
        
        if (itemInstance == null)
        {
            GlobalDebugger.Log("[PlayerEquipped] ERROR: Failed to instantiate item!");
            return null;
        }
        
        GlobalDebugger.Log($"[PlayerEquipped] Initializing item with ID: '{itemID}'");
        itemInstance.Initialize(itemID);
        
        GlobalDebugger.Log("[PlayerEquipped] Setting item inactive (hidden)");
        itemInstance.gameObject.SetActive(false); // Hide it since we only show the image
        
        GlobalDebugger.Log("[PlayerEquipped] Item spawned successfully");
        return itemInstance;
    }

    /// <summary>
    /// Clear all equipped items
    /// </summary>
    public static void ClearAllEquipment()
    {
        GlobalDebugger.Log("[PlayerEquipped] Clearing all equipment...");
        
        // Clear equipment slot frames
        if (Instance.helmetSlot != null) Instance.helmetSlot.ClearStoredItem();
        if (Instance.primarySlot != null) Instance.primarySlot.ClearStoredItem();
        if (Instance.secondarySlot != null) Instance.secondarySlot.ClearStoredItem();
        if (Instance.armorSlot != null) Instance.armorSlot.ClearStoredItem();
        if (Instance.bootsSlot != null) Instance.bootsSlot.ClearStoredItem();
        
        // Destroy existing item instances
        if (Instance.helmet != null) Destroy(Instance.helmet.gameObject);
        if (Instance.primary != null) Destroy(Instance.primary.gameObject);
        if (Instance.secondary != null) Destroy(Instance.secondary.gameObject);
        if (Instance.armor != null) Destroy(Instance.armor.gameObject);
        if (Instance.boots != null) Destroy(Instance.boots.gameObject);
        
        Instance.helmet = null;
        Instance.primary = null;
        Instance.secondary = null;
        Instance.armor = null;
        Instance.boots = null;

        // Clear character visual images
        if (Instance.helmetImage != null)
        {
            Instance.helmetImage.sprite = null;
            Instance.helmetImage.enabled = false;
        }
        if (Instance.primaryImage != null)
        {
            Instance.primaryImage.sprite = null;
            Instance.primaryImage.enabled = false;
        }
        if (Instance.secondaryImage != null)
        {
            Instance.secondaryImage.sprite = null;
            Instance.secondaryImage.enabled = false;
        }
        if (Instance.armorImage != null)
        {
            Instance.armorImage.sprite = null;
            Instance.armorImage.enabled = false;
        }
        if (Instance.bootsImage != null)
        {
            Instance.bootsImage.sprite = null;
            Instance.bootsImage.enabled = false;
        }
        
        GlobalDebugger.Log("[PlayerEquipped] All equipment cleared");
    }

    /// <summary>
    /// Get the equipped item instance for a specific slot type
    /// </summary>
    public ItemInstance GetEquippedItem(ItemTypes itemType)
    {
        return itemType switch
        {
            ItemTypes.Helmet => helmet,
            ItemTypes.Primary => primary,
            ItemTypes.Secondary => secondary,
            ItemTypes.Armor => armor,
            ItemTypes.Boots => boots,
            _ => null,
        };
    }
    
    /// <summary>
    /// Notify all CharacterVisual components in the scene to update
    /// </summary>
    private static void NotifyCharacterVisualsUpdated()
    {
        var characterVisuals = FindObjectsOfType<CharacterVisual>();
        foreach (var visual in characterVisuals)
        {
            visual.UpdateAllVisuals();
        }
    }
}
