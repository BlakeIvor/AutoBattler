using UnityEngine;
using System.Collections.Generic;

public class InventoryHolder : MonoBehaviour
{
    public InventoryFrame[] inventorySlots;
    public int slotCount = 20;
    public InventoryFrame inventoryFramePrefab;
    public bool AutoPopulateOnAwake = false;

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
        foreach (var slot in inventorySlots)
        {
            var item = ItemTable.instance.GetRandomItem();
            var itemInstance = Instantiate(item, slot.transform.position, Quaternion.identity);
            slot.SetStoredItem(itemInstance);
        }
    }

    /// <summary>
    /// Get array of owned item names for saving to PlayerData
    /// </summary>
    public string[] GetOwnedItemNames()
    {
        List<string> ownedIDs = new List<string>();
        
        foreach (var slot in inventorySlots)
        {
            ItemInstance item = slot.GetStoredItem();
            if (item != null)
            {
                // Use itemID instead of GameObject name
                string id = !string.IsNullOrEmpty(item.itemID) ? item.itemID : item.name;
                ownedIDs.Add(id);
            }
        }
        
        return ownedIDs.ToArray();
    }

    /// <summary>
    /// Load owned items from PlayerData (item IDs or names)
    /// </summary>
    public void LoadOwnedItems(string[] ownedItemIDs)
    {
        if (ownedItemIDs == null || ItemTable.instance == null)
            return;

        // Clear current inventory
        ClearInventory();

        int slotIndex = 0;
        foreach (string itemID in ownedItemIDs)
        {
            if (string.IsNullOrEmpty(itemID) || slotIndex >= inventorySlots.Length)
                continue;

            // Try to get by ID first, falls back to name lookup
            ItemInstance itemPrefab = ItemTable.instance.GetItemByID(itemID);
            if (itemPrefab == null)
            {
                GlobalDebugger.Log($"Could not find item with ID: {itemID}");
                continue;
            }

            // Instantiate the item and place it in the inventory slot
            ItemInstance itemInstance = Instantiate(itemPrefab, inventorySlots[slotIndex].transform);
            inventorySlots[slotIndex].SetStoredItem(itemInstance);

            GlobalDebugger.Log($"Loaded item to slot {slotIndex}: {itemID}");
            slotIndex++;
        }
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
