using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Runtime instance of an item in the UI.
/// Now references ItemData (ScriptableObject) instead of being the data itself.
/// This is spawned and configured dynamically based on ItemData.
/// </summary>
public class ItemInstance : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
{
    public static ItemInstance selected;
    
    [Header("Item Reference")]
    [Tooltip("ID that links to ItemData in the database")]
    public string itemID;
    
    [Header("UI Components")]
    public Image iconImage;
    
    // Drag & drop
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    public InventoryFrame parentItem;
    public InventoryFrame oldParentItem;
    private bool wasDropHandled = false;
    private Transform originalParent;
    private int originalSiblingIndex;
    
    // Cached item data
    private ItemData itemData;
    
    // Public accessor for item data
    public ItemData ItemData
    {
        get
        {
            if (itemData == null)
                LoadItemData();
            return itemData;
        }
    }
    
    // For backwards compatibility with old system
    public ItemTypes itemType
    {
        get
        {
            if (itemData == null)
                LoadItemData();
            return itemData != null ? itemData.itemType : ItemTypes.Any;
        }
    }

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();
        
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        
        // Auto-initialize from itemID if not set via Initialize()
        if (!string.IsNullOrEmpty(itemID) && itemData == null)
        {
            LoadItemData();
        }
    }
    
    /// <summary>
    /// Initialize this instance with an item ID from the database
    /// </summary>
    public void Initialize(string id)
    {
        itemID = id;
        LoadItemData();
    }
    
    /// <summary>
    /// Load the ItemData from the database
    /// </summary>
    private void LoadItemData()
    {
        if (GameManager.Instance == null || GameManager.Instance.itemDatabase == null)
        {
            Debug.LogError("[ItemInstance] GameManager or ItemDatabase not available!");
            return;
        }
        
        itemData = GameManager.Instance.itemDatabase.GetItem(itemID);
        
        if (itemData != null)
        {
            // Update UI
            if (iconImage != null)
            {
                iconImage.sprite = itemData.icon;
            }
        }
        else
        {
            Debug.LogWarning($"[ItemInstance] Could not load item data for ID: {itemID}");
        }
    }
    
    public string GetDisplayName()
    {
        if (itemData == null)
            LoadItemData();
        
        return itemData != null ? itemData.displayName : "Unknown Item";
    }
    
    public Sprite GetIcon()
    {
        if (itemData == null)
            LoadItemData();
        
        return itemData != null ? itemData.icon : null;
    }
    
    // Drag & Drop implementation
    public void OnBeginDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = false;
        selected = this;
        oldParentItem = parentItem;
        wasDropHandled = false;
        originalParent = transform.parent;
        originalSiblingIndex = transform.GetSiblingIndex();

        var rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
        if (rootCanvas != null)
        {
            transform.SetParent(rootCanvas.transform, true);
            transform.SetAsLastSibling();
        }
        
        // Notify CharacterEquipmentScene that a drag operation has started
        CharacterEquipmentScene.SetDragOperationActive(true);
        
        Debug.Log($"[ItemInstance] Started dragging {itemType} - {itemID}");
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
        
        // If the drop wasn't handled by any InventoryFrame, return to original position
        if (!wasDropHandled && oldParentItem != null)
        {
            oldParentItem.OnItemDropFail();
        }
        else if (!wasDropHandled && oldParentItem == null && originalParent != null)
        {
            transform.SetParent(originalParent, true);
            transform.SetSiblingIndex(originalSiblingIndex);
        }
        
        selected = null;
        wasDropHandled = false;
        
        // Notify CharacterEquipmentScene that the drag operation has ended
        CharacterEquipmentScene.SetDragOperationActive(false);
        
        Debug.Log($"[ItemInstance] Ended dragging {itemType} - {itemID}");
    }
    
    /// <summary>
    /// Mark that this item's drop was successfully handled
    /// </summary>
    public void MarkDropHandled()
    {
        wasDropHandled = true;
    }
}