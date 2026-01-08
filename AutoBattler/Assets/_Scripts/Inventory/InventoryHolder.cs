using UnityEngine;
using System.Collections.Generic;

public class InventoryHolder : MonoBehaviour
{
    public InventoryFrame[] inventorySlots;
    public int slotCount = 20;
    public InventoryFrame inventoryFramePrefab;
    public bool AutoPopulateOnAwake = false;
    
    [Header("Item Spawning")]
    public ItemInstance itemInstancePrefab; // Generic prefab for all items
    
    private void Awake()
    {
        GenerateInventoryFrames(slotCount);
    }

    private void Start()
    {
        if (AutoPopulateOnAwake)
        {
            GenerateRandomItemsInSlots();
        }
    }

    public void GenerateInventoryFrames(int slotCount)
    {
        inventorySlots = new InventoryFrame[slotCount];
        for (int i = 0; i < slotCount; i++)
        {
            InventoryFrame inventoryFrame = Instantiate(inventoryFramePrefab, this.transform);
            inventoryFrame.gameObject.name = $"InventorySlot_{i}";
            inventorySlots[i] = inventoryFrame;
        }
    }

    public int SetSlotCount(int newSlotCount)
    {
        slotCount = newSlotCount;
        GenerateInventoryFrames(slotCount);
        return slotCount;
    }

    public InventoryFrame GetSlot(int slot)
    {
        if (slot < 0 || slot >= slotCount)
        {
            Debug.LogError("Slot index out of range");
            return null;
        }
        return inventorySlots[slot];
    }

    public int GetSlotCount()
    {
        return slotCount;
    }

    [ContextMenu("Generate Items In Slots")]
    public void GenerateRandomItemsInSlots()
    {
        if (GameManager.Instance == null || GameManager.Instance.itemDatabase == null)
        {
            GlobalDebugger.Log("Cannot generate items - GameManager or ItemDatabase not available");
            return;
        }
        
        foreach (var slot in inventorySlots)
        {
            var itemDef = GameManager.Instance.itemDatabase.GetRandomItem();
            if (itemDef != null)
            {
                SpawnItemInSlot(itemDef.itemID, slot);
            }
        }
    }
    
    /// <summary>
    /// Spawn an item instance in a specific slot
    /// </summary>
    private ItemInstance SpawnItemInSlot(string itemID, InventoryFrame slot)
    {
        GlobalDebugger.Log($"[InventoryHolder] SpawnItemInSlot called for itemID: '{itemID}'");
        
        if (itemInstancePrefab == null)
        {
            GlobalDebugger.Log("[InventoryHolder] ERROR: ItemInstance prefab not assigned to InventoryHolder!");
            return null;
        }
        
        if (slot == null)
        {
            GlobalDebugger.Log("[InventoryHolder] ERROR: Slot is null!");
            return null;
        }
        
        GlobalDebugger.Log($"[InventoryHolder] Instantiating item prefab...");
        ItemInstance itemInstance = Instantiate(itemInstancePrefab, slot.transform);
        
        if (itemInstance == null)
        {
            GlobalDebugger.Log("[InventoryHolder] ERROR: Failed to instantiate item!");
            return null;
        }
        
        GlobalDebugger.Log($"[InventoryHolder] Initializing item with ID: '{itemID}'");
        itemInstance.Initialize(itemID);
        
        GlobalDebugger.Log($"[InventoryHolder] Setting stored item in slot");
        slot.SetStoredItem(itemInstance);
        
        GlobalDebugger.Log($"[InventoryHolder] Item spawned successfully!");
        return itemInstance;
    }

    /// <summary>
    /// Get array of owned item IDs for saving to PlayerData
    /// </summary>
    public string[] GetOwnedItemNames()
    {
        List<string> ownedIDs = new List<string>();
        
        foreach (var slot in inventorySlots)
        {
            ItemInstance item = slot.GetStoredItem();
            if (item != null && !string.IsNullOrEmpty(item.itemID))
            {
                ownedIDs.Add(item.itemID);
            }
        }
        
        return ownedIDs.ToArray();
    }

    /// <summary>
    /// Load owned items from PlayerData (item IDs)
    /// </summary>
    public void LoadOwnedItems(string[] ownedItemIDs)
    {
        GlobalDebugger.Log($"[InventoryHolder] LoadOwnedItems called with {(ownedItemIDs != null ? ownedItemIDs.Length.ToString() : "null")} items");
        
        if (ownedItemIDs == null)
        {
            GlobalDebugger.Log("No items to load (null array)");
            return;
        }
        
        if (ownedItemIDs.Length == 0)
        {
            GlobalDebugger.Log("No items to load (empty array)");
            return;
        }
        
        if (GameManager.Instance == null || GameManager.Instance.itemDatabase == null)
        {
            GlobalDebugger.Log("Cannot load items - GameManager or ItemDatabase not available");
            return;
        }

        GlobalDebugger.Log($"[InventoryHolder] Starting to load {ownedItemIDs.Length} items...");

        // Clear current inventory
        ClearInventory();

        int slotIndex = 0;
        foreach (string itemID in ownedItemIDs)
        {
            GlobalDebugger.Log($"[InventoryHolder] Processing item {slotIndex}: '{itemID}'");
            
            if (string.IsNullOrEmpty(itemID))
            {
                GlobalDebugger.Log($"[InventoryHolder] Skipping empty itemID at slot {slotIndex}");
                continue;
            }
            
            if (slotIndex >= inventorySlots.Length)
            {
                GlobalDebugger.Log($"[InventoryHolder] Reached slot limit ({inventorySlots.Length})");
                continue;
            }

            // Check if item exists in database
            if (GameManager.Instance.itemDatabase.HasItem(itemID))
            {
                GlobalDebugger.Log($"[InventoryHolder] Item '{itemID}' found in database, spawning...");
                ItemInstance spawned = SpawnItemInSlot(itemID, inventorySlots[slotIndex]);
                if (spawned != null)
                {
                    GlobalDebugger.Log($"[InventoryHolder] Successfully loaded item to slot {slotIndex}: {itemID}");
                }
                else
                {
                    GlobalDebugger.Log($"[InventoryHolder] Failed to spawn item in slot {slotIndex}: {itemID}");
                }
            }
            else
            {
                GlobalDebugger.Log($"[InventoryHolder] Could not find item with ID: {itemID}");
            }
            
            slotIndex++;
        }
        
        GlobalDebugger.Log($"[InventoryHolder] Finished loading items. Loaded {slotIndex} items.");
    }

    /// <summary>
    /// Clear all items from inventory
    /// </summary>
    public void ClearInventory()
    {
        foreach (var slot in inventorySlots)
        {
            slot.ClearStoredItem();
            // Also destroy any child ItemInstance objects
            foreach (Transform child in slot.transform)
            {
                if (child.GetComponent<ItemInstance>() != null)
                {
                    Destroy(child.gameObject);
                }
            }
        }
    }
}
