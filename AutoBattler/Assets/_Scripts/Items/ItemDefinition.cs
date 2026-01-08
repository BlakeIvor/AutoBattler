using UnityEngine;

/// <summary>
/// ScriptableObject that defines an item's properties. This is the data template.
/// Items are now data assets instead of prefabs.
/// </summary>
[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Item Identity")]
    [Tooltip("Unique identifier for this item (must be unique!)")]
    public string itemID;
    
    [Header("Item Properties")]
    public string displayName;
    public ItemTypes itemType;
    public Sprite icon;
    
    [TextArea(3, 5)]
    public string description;
    
    private void OnValidate()
    {
        // Auto-generate itemID from asset name if empty
        if (string.IsNullOrEmpty(itemID))
        {
            itemID = name;
        }
    }
}
