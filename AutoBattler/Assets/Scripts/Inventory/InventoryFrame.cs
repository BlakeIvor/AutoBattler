using UnityEngine;
using UnityEngine.EventSystems;
public class InventoryFrame : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IDropHandler
{
    public GameObject highlight;
    private ItemInstance storedItem;
    public ItemTypes acceptedItemType;
    public void OnPointerEnter(PointerEventData pointerEventData)
    {
        //Output to console the GameObject's name and the following message
        GlobalDebugger.Log("Cursor Entering " + name + " GameObject");
        highlight.SetActive(false);
    }

    public void OnPointerExit(PointerEventData pointerEventData)
    {
        highlight.SetActive(true);
    }

    public void OnDrop(PointerEventData eventData)
    {
        if(checkItemValid())
        {
            ItemInstance selectedItem = ItemInstance.selected;
            SetStoredItem(selectedItem);
            selectedItem.parentItem = this;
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
            SetStoredItem(storedItem);
        }
        ItemInstance.selected = null;
    }

    public void SetStoredItem(ItemInstance item)
    {
        storedItem = item;
        item.transform.SetParent(this.transform);
        item.parentItem = this;
        item.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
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
}