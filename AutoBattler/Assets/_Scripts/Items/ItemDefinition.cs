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
    
    [Header("Combat Stats")]
    [Tooltip("Attack power for weapons, defense for armor")]
    public int effectValue = 10;
    
    [Tooltip("Cooldown in seconds for weapon attacks")]
    public float cooldown = 1.0f;
    
    private void OnValidate()
    {
        // Auto-generate itemID from asset name if empty
        if (string.IsNullOrEmpty(itemID))
        {
            itemID = name;
        }
        
        // Set default cooldowns based on item type
        if (itemType == ItemTypes.Primary && cooldown == 0)
        {
            cooldown = 1.5f;
        }
        else if (itemType == ItemTypes.Secondary && cooldown == 0)
        {
            cooldown = 2.5f;
        }
    }
}
