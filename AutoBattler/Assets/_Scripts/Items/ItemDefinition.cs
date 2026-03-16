using AutoBattlerCombat;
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

    [Header("Stat Multipliers (Weapons)")]
    [Tooltip("Multiplier for strength when calculating weapon power")]
    public float strengthMultiplier = 0f;

    [Tooltip("Multiplier for intelligence when calculating weapon power")]
    public float intelligenceMultiplier = 0f;

    [Tooltip("Multiplier for focus when calculating weapon power")]
    public float focusMultiplier = 0f;

    [Tooltip("Multiplier for dexterity when calculating weapon power")]
    public float dexterityMultiplier = 0f;

    [Header("Stat Bonuses (Equipment)")]
    [Tooltip("Bonus max health granted by this item")]
    public int healthBonus = 0;

    [Tooltip("Bonus speed granted by this item")]
    public int speedBonus = 0;

    [Tooltip("Bonus strength granted by this item")]
    public int strengthBonus = 0;

    [Tooltip("Bonus intelligence granted by this item")]
    public int intelligenceBonus = 0;

    [Tooltip("Bonus focus granted by this item")]
    public int focusBonus = 0;

    [Tooltip("Bonus dexterity granted by this item")]
    public int dexterityBonus = 0;

    [Tooltip("Bonus bulk granted by this item")]
    public int bulkBonus = 0;

    [Header("Mitigation")]
    [Tooltip("Percent-based mitigation applied before bulk (0.1 = 10%)")]
    [Range(0f, 1f)]
    public float mitigationPercent = 0f;
    
    [Tooltip("Cooldown in turns for weapon attacks")]
    public int cooldown = 1;
    
    [Header("Special Effects")]
    [Tooltip("Optional weapon effect for special behaviors")]
    public CustomWeaponEffect[] weaponEffects;
    
    private void OnValidate()
    {
        // Auto-generate itemID from asset name if empty
        if (string.IsNullOrEmpty(itemID))
        {
            itemID = name;
        }
    }
}
