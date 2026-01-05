using UnityEngine;
using UnityEngine.EventSystems;
public class ItemInstance : MonoBehaviour, IInventoryItem, IDragHandler, IBeginDragHandler, IEndDragHandler, IDropHandler
{
    public static ItemInstance selected;
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Canvas canvas;
    public InventoryFrame parentItem;
    public InventoryFrame oldParentItem;
    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }
    public void OnBeginDrag(PointerEventData eventData)
    {
        GlobalDebugger.Log("OnBeginDrag ItemInstance");
        canvasGroup.blocksRaycasts = false;
        selected = this;
        oldParentItem = parentItem;
    }

    public void OnDrag(PointerEventData eventData)
    {
        GlobalDebugger.Log("OnDrag ItemInstance");
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform.parent as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out localPoint
        );
        rectTransform.anchoredPosition = localPoint;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        GlobalDebugger.Log("OnEndDrag ItemInstance");
        canvasGroup.blocksRaycasts = true;
        selected = null;
        if(parentItem == oldParentItem)
        {
            oldParentItem.OnItemDropFail();
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        GlobalDebugger.Log("OnDrop ItemInstance");
    }
}
