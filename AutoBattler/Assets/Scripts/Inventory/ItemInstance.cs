using UnityEngine;
using UnityEngine.EventSystems;
public class ItemInstance : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
{
    public static ItemInstance selected;
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Canvas canvas;
    public InventoryFrame parentItem;
    public InventoryFrame oldParentItem;
    public ItemTypes itemType;
    
    [Header("Item Identity")]
    [Tooltip("Unique identifier for this item type (not affected by Unity's GameObject name changes)")]
    public string itemID;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        
        // If itemID is not set, use the prefab name (without "(Clone)")
        if (string.IsNullOrEmpty(itemID))
        {
            itemID = gameObject.name.Replace("(Clone)", "").Trim();
        }
    }
    
    public void OnBeginDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = false;
        selected = this;
        oldParentItem = parentItem;
    }

    public void OnDrag(PointerEventData eventData)
    {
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
        canvasGroup.blocksRaycasts = true;
        if(parentItem == oldParentItem)
        {
            oldParentItem.OnItemDropFail();
        }
        selected = null;
    }
}

public enum ItemTypes
{
    Any,
    Helmet,
    Armor,
    Boots,
    Primary,
    Secondary,
}