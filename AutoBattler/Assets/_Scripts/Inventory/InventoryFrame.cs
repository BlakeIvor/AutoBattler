using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class InventoryFrame : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IDropHandler
{
    public GameObject highlight;
    private ItemInstance storedItem;
    public ItemTypes acceptedItemType;
    [SerializeField] private TextMeshProUGUI textUI;

    private void Awake()
    {
        if(textUI != null)
        {
            if(acceptedItemType == ItemTypes.Any)
            {
                textUI.text = "";
            }
            else
            {
                textUI.text = acceptedItemType.ToString();
            }
        }
    }

    // Public getter for storedItem
    public ItemInstance GetStoredItem()
    {
        return storedItem;
    }
    
    public void OnPointerEnter(PointerEventData pointerEventData)
    {
        Debug.Log("Cursor Entering " + name + " GameObject");
        highlight.SetActive(true);
    }

    public void OnPointerExit(PointerEventData pointerEventData)
    {
        highlight.SetActive(false);
    }

    public void OnDrop(PointerEventData eventData)
    {
        if(checkItemValid())
        {
            ItemInstance selectedItem = ItemInstance.selected;
            SetStoredItem(selectedItem, false);
            selectedItem.parentItem = this;
            selectedItem.MarkDropHandled();
        }
        else if(canSwapItems())
        {
            // Swap items - put the stored item in the old parent's slot
            ItemInstance selectedItem = ItemInstance.selected;
            ItemInstance itemToSwap = storedItem;
            InventoryFrame oldParent = selectedItem.oldParentItem;
            
            Debug.Log("Performing swap between " + selectedItem.itemType.ToString() + " and " + itemToSwap.itemType.ToString());
            
            // Use CharacterEquipmentScene's event suppression for smooth swapping
            CharacterEquipmentScene.SetSuppressEventRefresh(true);
            
            try
            {
                // Temporarily store old parent reference before any operations
                InventoryFrame tempOldParent = oldParent;
                
                // Handle unequipping for equipment slots without destroying ItemInstances
                var equipmentScene = FindFirstObjectByType<CharacterEquipmentScene>();
                
                // Unequip the dragged item if it's from equipment slot
                if (selectedItem.oldParentItem != null && selectedItem.oldParentItem.acceptedItemType != ItemTypes.Any && equipmentScene != null)
                {
                    equipmentScene.UnequipItemWithoutDestroy(selectedItem.itemType);
                }
                
                // Unequip the target item if it's in equipment slot
                if (this.acceptedItemType != ItemTypes.Any && equipmentScene != null)
                {
                    equipmentScene.UnequipItemWithoutDestroy(itemToSwap.itemType);
                }
                
                // Clear slot references without calling unequip logic
                this.ClearStoredItemReference();
                if(tempOldParent != null)
                {
                    tempOldParent.ClearStoredItemReference();
                }
                
                // Now place items in their new locations
                // Set the dragged item in this slot
                storedItem = selectedItem;
                selectedItem.transform.SetParent(this.transform);
                selectedItem.parentItem = this;
                selectedItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                
                // Set the target item in the old parent slot
                if(tempOldParent != null)
                {
                    tempOldParent.storedItem = itemToSwap;
                    itemToSwap.transform.SetParent(tempOldParent.transform);
                    itemToSwap.parentItem = tempOldParent;
                    itemToSwap.oldParentItem = tempOldParent;
                    itemToSwap.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                }
                
                // Now handle equipping for items that moved to equipment slots
                if(acceptedItemType != ItemTypes.Any && equipmentScene != null)
                {
                    equipmentScene.EquipItemWithUI(selectedItem);
                }
                
                if(tempOldParent != null && tempOldParent.acceptedItemType != ItemTypes.Any && equipmentScene != null)
                {
                    equipmentScene.EquipItemWithUI(itemToSwap);
                }
                
                selectedItem.MarkDropHandled();
                
                Debug.Log($"[InventoryFrame] Successfully swapped {selectedItem.itemType} with {itemToSwap.itemType}");
            }
            finally
            {
                // Re-enable event refresh and trigger a single update
                CharacterEquipmentScene.SetSuppressEventRefresh(false);
                
                // Trigger final event to update visuals after swap is complete
                GameEvents.TriggerEquipmentChanged();
            }
        }
        else
        {
            OnItemDropFail();
        }
    }

    public void OnItemDropFail()
    {
        Debug.Log("OnItemDropFail");
        
        // Return the dragged item to its original position
        if (ItemInstance.selected != null && ItemInstance.selected.oldParentItem != null)
        {
            ItemInstance draggedItem = ItemInstance.selected;
            InventoryFrame originalSlot = draggedItem.oldParentItem;
            
            // Return the item to its original slot
            originalSlot.storedItem = draggedItem;
            draggedItem.transform.SetParent(originalSlot.transform);
            draggedItem.parentItem = originalSlot;
            draggedItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            
            // Special handling for equipment slots - restore equipment tracking
            if (originalSlot.acceptedItemType != ItemTypes.Any)
            {
                Debug.Log($"OnItemDropFail: Restoring equipment slot for {draggedItem.itemType}");
                
                var equipmentScene = FindFirstObjectByType<CharacterEquipmentScene>();
                if (equipmentScene != null)
                {
                    // Re-equip the item to restore all tracking and visuals
                    equipmentScene.EquipItemWithUI(draggedItem);
                }
            }
        }
        
        ItemInstance.selected = null;
    }

    public void SetStoredItem(ItemInstance item, bool skipClearOldParent = false)
    {
        // Clear the item from its old parent if it exists (unless we're doing a swap)
        if (!skipClearOldParent && item.oldParentItem != null && item.oldParentItem != this)
        {
            // Check if we're moving FROM an equipment slot TO an inventory slot
            bool movingFromEquipmentToInventory = (item.oldParentItem.acceptedItemType != ItemTypes.Any) && (this.acceptedItemType == ItemTypes.Any);
            
            if (movingFromEquipmentToInventory)
            {
                Debug.Log($"Moving equipped {item.itemType} to inventory - unequipping without destroying");
                
                // Clear the old parent's stored item reference
                item.oldParentItem.ClearStoredItemReference();
                
                // Unequip from data and visuals but don't destroy the ItemInstance
                var equipmentScene = FindFirstObjectByType<CharacterEquipmentScene>();
                if (equipmentScene != null)
                {
                    equipmentScene.UnequipItemWithoutDestroy(item.itemType);
                    
                    // Also clear the equipment slot's internal UI reference to prevent duplicates
                    var oldEquipmentSlot = equipmentScene.GetEquipmentSlot(item.itemType);
                    if (oldEquipmentSlot != null && oldEquipmentSlot == item.oldParentItem)
                    {
                        // Make sure the slot doesn't retain any reference to this item
                        oldEquipmentSlot.ClearStoredItemReference();
                    }
                }
            }
            else
            {
                // Normal flow for inventory-to-inventory or equipment-to-equipment moves
                // Just clear the reference without any special unequipping logic
                item.oldParentItem.ClearStoredItemReference();
                
                // Only do full unequip logic if moving FROM an equipment slot TO a different equipment slot
                if (item.oldParentItem.acceptedItemType != ItemTypes.Any && this.acceptedItemType != ItemTypes.Any)
                {
                    item.oldParentItem.UnequipItem(item);
                }
            }
        }
        
        storedItem = item;
        item.transform.SetParent(this.transform);
        item.parentItem = this;
        item.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        TryEquip(item);
    }

    public void ClearStoredItem()
    {
        // Unequip if this is an equipment slot
        if(storedItem != null && acceptedItemType != ItemTypes.Any)
        {
            UnequipItem(storedItem);
        }
        
        storedItem = null;
    }
    
    /// <summary>
    /// Clear the stored item reference without triggering unequip logic (used when moving items)
    /// </summary>
    public void ClearStoredItemReference()
    {
        storedItem = null;
    }

    private bool checkItemValid()
    {
        if(storedItem != null)
        {
            Debug.Log("Slot already occupied.");
            return false;
        }
        if (!ItemInstance.selected) {
            Debug.Log("No item selected.");
            return false; 
        }
        if (acceptedItemType == ItemTypes.Any) return true;
        if(ItemInstance.selected.itemType == acceptedItemType)
        {
            return true;
        }
        Debug.LogWarning("Invalid item " + ItemInstance.selected.itemType.ToString() + ". Required: " + acceptedItemType.ToString());
        return false;
    }

    private bool canSwapItems()
    {
        // Can swap if:
        // 1. This slot has an item
        // 2. An item is being dragged
        // 3. The dragged item matches this slot's accepted type (or slot accepts any)
        // 4. The old parent can accept the stored item (or old parent accepts any)
        
        if (storedItem == null) 
        {
            Debug.Log("Cannot swap: no stored item");
            return false;
        }
        if (!ItemInstance.selected) 
        {
            Debug.Log("Cannot swap: no selected item");
            return false;
        }
        
        ItemInstance selectedItem = ItemInstance.selected;
        
        // Check if the selected item can go in this slot
        bool selectedItemFitsHere = (acceptedItemType == ItemTypes.Any || selectedItem.itemType == acceptedItemType);
        if(!selectedItemFitsHere)
        {
            Debug.LogWarning("Cannot swap: selected item doesn't fit here. Selected: " + selectedItem.itemType.ToString() + ", Required: " + acceptedItemType.ToString());
        }
        
        // Check if the stored item can go in the old parent slot
        bool storedItemFitsInOldParent = false;
        if (selectedItem.oldParentItem != null)
        {
            ItemTypes oldParentType = selectedItem.oldParentItem.acceptedItemType;
            storedItemFitsInOldParent = (oldParentType == ItemTypes.Any || storedItem.itemType == oldParentType);
            if(!storedItemFitsInOldParent)
            {
                Debug.LogWarning("Cannot swap: stored item doesn't fit in old parent. Stored: " + storedItem.itemType.ToString() + ", Old Parent Accepts: " + oldParentType.ToString());
            }
        }
        else
        {
            Debug.Log("Cannot swap: no old parent");
        }
        
        bool canSwap = selectedItemFitsHere && storedItemFitsInOldParent;
        
        if(canSwap)
        {
            Debug.Log("Can swap items: " + selectedItem.itemType.ToString() + " with " + storedItem.itemType.ToString());
        }
        
        return canSwap;
    }

    private void TryEquip(ItemInstance item)
    {
        Debug.Log("Trying to equip " + item.itemType.ToString() + " (oldParent: " + (item.oldParentItem != null ? item.oldParentItem.name : "null") + ")");
        // Only equip if this is an equipment slot (not Any type) AND the item was dragged from somewhere else
        if(acceptedItemType != ItemTypes.Any && item.oldParentItem != null) 
        {
            EquipItem(item);
        }
    }

    /// <summary>
    /// Equip an item using the CharacterEquipmentScene system
    /// </summary>
    private void EquipItem(ItemInstance item)
    {
        var equipmentScene = FindFirstObjectByType<CharacterEquipmentScene>();
        if (equipmentScene != null)
        {
            equipmentScene.EquipItemWithUI(item);
        }
        else
        {
            Debug.LogError("InventoryFrame: CharacterEquipmentScene not found! Make sure there's a CharacterEquipmentScene in the scene.");
        }
    }
    
    /// <summary>
    /// Unequip an item using the CharacterEquipmentScene system
    /// </summary>
    private void UnequipItem(ItemInstance item)
    {
        var equipmentScene = FindFirstObjectByType<CharacterEquipmentScene>();
        if (equipmentScene != null)
        {
            equipmentScene.UnequipItemWithUI(item.itemType);
        }
        else
        {
            Debug.LogError("InventoryFrame: CharacterEquipmentScene not found! Make sure there's a CharacterEquipmentScene in the scene.");
        }
    }
}