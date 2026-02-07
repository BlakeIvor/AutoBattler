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
        
        if (itemInstancePrefab == null)
        {
            Debug.LogError("[InventoryHolder] ItemInstance prefab not assigned to InventoryHolder!");
            return null;
        }
        
        if (slot == null)
        {
            Debug.LogError("[InventoryHolder] Slot is null!");
            return null;
        }
        
        ItemInstance itemInstance = Instantiate(itemInstancePrefab, slot.transform);
        
        if (itemInstance == null)
        {
            Debug.LogError("[InventoryHolder] Failed to instantiate item!");
            return null;
        }
        itemInstance.Initialize(itemID);
        slot.SetStoredItem(itemInstance);
        return itemInstance;
    }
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

    public void LoadOwnedItems(string[] ownedItemIDs)
    {
        Debug.Log($"[InventoryHolder] LoadOwnedItems called with {(ownedItemIDs != null ? ownedItemIDs.Length.ToString() : "null")} items");

        ClearInventory();
        int slotIndex = 0;
        foreach (string itemID in ownedItemIDs)
        {
            
            if (slotIndex >= inventorySlots.Length)
            {
                Debug.LogWarning($"[InventoryHolder] Not enough inventory slots for item {itemID}");
                continue;
            }

            if (GameManager.Instance.itemDatabase.HasItem(itemID))
            {
                ItemInstance spawned = SpawnItemInSlot(itemID, inventorySlots[slotIndex]);
                if (spawned != null)
                {
                    Debug.Log($"[InventoryHolder] Spawned item in slot {slotIndex}: {itemID}");
                }
                else
                {
                    Debug.LogWarning($"[InventoryHolder] Failed to spawn item in slot {slotIndex}: {itemID}");
                }
            }
            else
            {
               Debug.LogWarning($"[InventoryHolder] Could not find item with ID: {itemID}");
            }
            
            slotIndex++;
        }
    }

    public void ClearInventory()
    {
        foreach (var slot in inventorySlots)
        {
            slot.ClearStoredItem();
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
