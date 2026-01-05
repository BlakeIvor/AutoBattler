using UnityEngine;
using UnityEngine.EventSystems;
public class InventoryFrame : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IDropHandler
{
    public GameObject highlight;
    private ItemInstance storedItem;
    public void OnPointerEnter(PointerEventData pointerEventData)
    {
        //Output to console the GameObject's name and the following message
        GlobalDebugger.Log("Cursor Entering " + name + " GameObject");
        highlight.SetActive(false);
    }

    public void OnPointerExit(PointerEventData pointerEventData)
    {
        //Output to console the GameObject's name and the following message
        GlobalDebugger.Log("Cursor Exiting " + name + " GameObject");
        highlight.SetActive(true);
    }

    public void OnDrop(PointerEventData eventData)
    {
        GlobalDebugger.Log("OnDrop InventoryFrame");
        if(ItemInstance.selected != null)
        {
            ItemInstance selectedItem = ItemInstance.selected;
            selectedItem.transform.SetParent(this.transform);
            selectedItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            storedItem = selectedItem;
            selectedItem.parentItem = this;
        }
    }

    public void OnItemDropFail()
    {
        GlobalDebugger.Log("OnItemDropFail InventoryFrame");
        if (storedItem != null)
        {
            storedItem.transform.SetParent(this.transform);
            storedItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        }
    }
}