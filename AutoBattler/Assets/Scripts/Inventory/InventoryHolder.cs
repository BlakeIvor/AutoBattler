using UnityEngine;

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

    public InventoryFrame GetSlot(int slot) {
        if (slot < 0 || slot >= slotCount)
        {
            Debug.LogError("Slot index out of range");
            return null;
        }
        return inventorySlots[slot];
    }

    public int GetSlotCount() {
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
}
