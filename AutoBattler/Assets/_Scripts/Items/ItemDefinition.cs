using UnityEngine;

/// <summary>
/// ScriptableObject that defines an item's properties. This is the data template.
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

    [Header("Sprite Library Integration")]
    [Tooltip("For armor/equipment items: sprites are loaded from Sprite Library Asset at runtime. Category = BodyPartType (e.g., 'RShoulder'), Label = itemID (e.g., 'IronChestplate')")]
    [TextArea(2, 3)]
    public string spriteLibraryNote = "Configure sprites in the Sprite Library Asset.\nCategory: BodyPartType, Label: itemID";
    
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
