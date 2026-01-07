using UnityEngine;
using UnityEngine.EventSystems;
public class InventoryFrame : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IDropHandler
{
    public GameObject highlight;
    private ItemInstance storedItem;
    public ItemTypes acceptedItemType;
    
    // Public getter for storedItem
    public ItemInstance GetStoredItem()
    {
        return storedItem;
    }
    
    public void OnPointerEnter(PointerEventData pointerEventData)
    {
        //Output to console the GameObject's name and the following message
        GlobalDebugger.Log("Cursor Entering " + name + " GameObject");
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
        }
        else if(canSwapItems())
        {
            // Swap items - put the stored item in the old parent's slot
            ItemInstance selectedItem = ItemInstance.selected;
            ItemInstance itemToSwap = storedItem;
            InventoryFrame oldParent = selectedItem.oldParentItem;
            
            GlobalDebugger.Log("Performing swap between " + selectedItem.itemType.ToString() + " and " + itemToSwap.itemType.ToString());
            
            // Temporarily store old parent reference before any operations
            InventoryFrame tempOldParent = oldParent;
            
            // Clear both slots first (this will unequip both items if they're in equipment slots)
            ClearStoredItem();
            if(tempOldParent != null)
            {
                tempOldParent.ClearStoredItem();
            }
            
            // Now place items in their new locations without clearing old parents
            // Set the new item in this slot
            storedItem = selectedItem;
            selectedItem.transform.SetParent(this.transform);
            selectedItem.parentItem = this;
            selectedItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            // Equip the new item
            if(acceptedItemType != ItemTypes.Any)
            {
                PlayerEquipped.EquipItem(selectedItem);
            }
            
            // Set the old item in the previous slot
            if(tempOldParent != null)
            {
                tempOldParent.storedItem = itemToSwap;
                itemToSwap.transform.SetParent(tempOldParent.transform);
                itemToSwap.parentItem = tempOldParent;
                itemToSwap.oldParentItem = tempOldParent;
                itemToSwap.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                // Equip the swapped item if its new location is an equipment slot
                if(tempOldParent.acceptedItemType != ItemTypes.Any)
                {
                    PlayerEquipped.EquipItem(itemToSwap);
                }
            }
        }
        else
        {
            OnItemDropFail();
        }
    }

    public void OnItemDropFail()
    {
        GlobalDebugger.Log("OnItemDropFail");
        if (storedItem != null)
        {
            // Just reposition the stored item, don't re-equip it (it's already equipped)
            storedItem.transform.SetParent(this.transform);
            storedItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        }
        ItemInstance.selected = null;
    }

    public void SetStoredItem(ItemInstance item, bool skipClearOldParent = false)
    {
        // Clear the item from its old parent if it exists (unless we're doing a swap)
        if (!skipClearOldParent && item.oldParentItem != null && item.oldParentItem != this)
        {
            item.oldParentItem.ClearStoredItem();
            
            // Unequip from old slot if it was an equipment slot
            if(item.oldParentItem.acceptedItemType != ItemTypes.Any)
            {
                PlayerEquipped.UnequipItem(item);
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
            PlayerEquipped.UnequipItem(storedItem);
        }
        
        storedItem = null;
    }

    private bool checkItemValid()
    {
        if(storedItem != null)
        {
            GlobalDebugger.Log("Slot already occupied.");
            return false;
        }
        if (!ItemInstance.selected) {
            GlobalDebugger.Log("No item selected.");
            return false; 
        }
        if (acceptedItemType == ItemTypes.Any) return true;
        if(ItemInstance.selected.itemType == acceptedItemType)
        {
            return true;
        }
        GlobalDebugger.Log("Invalid item " + ItemInstance.selected.itemType.ToString() + ". Required: " + acceptedItemType.ToString());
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
            GlobalDebugger.Log("Cannot swap: no stored item");
            return false;
        }
        if (!ItemInstance.selected) 
        {
            GlobalDebugger.Log("Cannot swap: no selected item");
            return false;
        }
        
        ItemInstance selectedItem = ItemInstance.selected;
        
        // Check if the selected item can go in this slot
        bool selectedItemFitsHere = (acceptedItemType == ItemTypes.Any || selectedItem.itemType == acceptedItemType);
        if(!selectedItemFitsHere)
        {
            GlobalDebugger.Log("Cannot swap: selected item doesn't fit here. Selected: " + selectedItem.itemType.ToString() + ", Required: " + acceptedItemType.ToString());
        }
        
        // Check if the stored item can go in the old parent slot
        bool storedItemFitsInOldParent = false;
        if (selectedItem.oldParentItem != null)
        {
            ItemTypes oldParentType = selectedItem.oldParentItem.acceptedItemType;
            storedItemFitsInOldParent = (oldParentType == ItemTypes.Any || storedItem.itemType == oldParentType);
            if(!storedItemFitsInOldParent)
            {
                GlobalDebugger.Log("Cannot swap: stored item doesn't fit in old parent. Stored: " + storedItem.itemType.ToString() + ", Old Parent Accepts: " + oldParentType.ToString());
            }
        }
        else
        {
            GlobalDebugger.Log("Cannot swap: no old parent");
        }
        
        bool canSwap = selectedItemFitsHere && storedItemFitsInOldParent;
        
        if(canSwap)
        {
            GlobalDebugger.Log("Can swap items: " + selectedItem.itemType.ToString() + " with " + storedItem.itemType.ToString());
        }
        
        return canSwap;
    }

    private void TryEquip(ItemInstance item)
    {
        GlobalDebugger.Log("Trying to equip " + item.itemType.ToString() + " (oldParent: " + (item.oldParentItem != null ? item.oldParentItem.name : "null") + ")");
        // Only equip if this is an equipment slot (not Any type) AND the item was dragged from somewhere else
        if(acceptedItemType != ItemTypes.Any && item.oldParentItem != null) 
        {
            EquipItem(item);
        }
    }

    private void EquipItem(ItemInstance item)
    {
        PlayerEquipped.EquipItem(item);
    }
}