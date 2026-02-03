using UnityEngine;
using UnityEngine.U2D.Animation;
using System.Collections.Generic;

/// <summary>
/// Manages character visual representation by applying sprites from equipped items to body parts
/// Uses Unity's Sprite Library system for runtime sprite swapping
/// Updated to support the new body part structure
/// </summary>
public class CharacterVisual : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to PlayerEquipped component (leave null to auto-find)")]
    public PlayerEquipped playerEquipped;
    [Tooltip("Reference to CombatActor component (for combat scenes)")]
    public CombatActor combatActor;

    [Header("Body Part Sprite Resolvers")]
    [Tooltip("Assign SpriteResolver components for each body part")]
    public SpriteResolver torsoResolver;
    public SpriteResolver headResolver;
    public SpriteResolver frontShoulderResolver;
    public SpriteResolver frontThighResolver;
    public SpriteResolver frontCalveResolver;
    public SpriteResolver frontHandResolver;
    public SpriteResolver frontForearmResolver;
    public SpriteResolver frontFootResolver;
    public SpriteResolver rearShoulderResolver;
    public SpriteResolver rearThighResolver;
    public SpriteResolver rearCalveResolver;
    public SpriteResolver rearHandResolver;
    public SpriteResolver rearForearmResolver;
    public SpriteResolver rearFootResolver;
    public SpriteResolver helmetResolver;
    
    [Header("Weapon Sprite Resolvers")]
    [Tooltip("Assign SpriteResolver components for equipped weapons")]
    public SpriteResolver primaryWeaponResolver;
    public SpriteResolver secondaryWeaponResolver;

    [Header("Settings")]
    [Tooltip("Update visuals every frame (disable if only updating on equipment change)")]
    public bool updateEveryFrame = false;
    
    private Dictionary<BodyPartType, SpriteResolver> bodyPartResolvers;

    private void Awake()
    {
        // Auto-find PlayerEquipped if not assigned
        if (playerEquipped == null)
        {
            playerEquipped = GetComponent<PlayerEquipped>();
            if (playerEquipped == null)
            {
                playerEquipped = PlayerEquipped.Instance;
            }
        }
        
        // Auto-find CombatActor if not assigned
        if (combatActor == null)
        {
            combatActor = GetComponent<CombatActor>();
        }
        
        // Initialize body part renderer dictionary
        InitializeBodyPartRenderers();
    }

    private void Start()
    {
        // Initial update
        UpdateAllVisuals();
    }

    private void Update()
    {
        if (updateEveryFrame)
        {
            UpdateAllVisuals();
        }
    }
    
    /// <summary>
    /// Initialize the dictionary mapping body parts to their sprite resolvers
    /// Updated to support the new body part structure with fallbacks for legacy resolvers
    /// </summary>
    private void InitializeBodyPartRenderers()
    {
        bodyPartResolvers = new Dictionary<BodyPartType, SpriteResolver>
        {
            // Core body parts
            { BodyPartType.Torso, torsoResolver  },
            { BodyPartType.Head, headResolver },
            
            // Front layer body parts
            { BodyPartType.FrontShoulder, frontShoulderResolver },
            { BodyPartType.FrontThigh, frontThighResolver },
            { BodyPartType.FrontCalve, frontCalveResolver }, 
            { BodyPartType.FrontHand, frontHandResolver },
            { BodyPartType.FrontForearm, frontForearmResolver },
            { BodyPartType.FrontFoot, frontFootResolver },
            
            // Rear layer body parts
            { BodyPartType.RearShoulder, rearShoulderResolver },
            { BodyPartType.RearThigh, rearThighResolver },
            { BodyPartType.RearCalve, rearCalveResolver },
            { BodyPartType.RearHand, rearHandResolver },
            { BodyPartType.RearForearm, rearForearmResolver },
            { BodyPartType.RearFoot, rearFootResolver },
            
            // Equipment
            { BodyPartType.Helmet, helmetResolver },
            { BodyPartType.PrimaryWeapon, primaryWeaponResolver },
            { BodyPartType.SecondaryWeapon, secondaryWeaponResolver }
        };
    }
    
    /// <summary>
    /// Update all character visuals based on currently equipped items
    /// </summary>
    public void UpdateAllVisuals()
    {
        // Determine which equipment source to use
        bool hasPlayerEquipped = playerEquipped != null;
        bool hasCombatActor = combatActor != null;
        
        if (!hasPlayerEquipped && !hasCombatActor)
        {
            GlobalDebugger.Log("[CharacterVisual] No equipment source found (PlayerEquipped or CombatActor)!");
            return;
        }
        
        // Clear all body parts first
        ClearAllBodyParts();
        
        // Apply visuals from each equipped item
        ApplyItemVisuals(ItemTypes.Helmet);
        ApplyItemVisuals(ItemTypes.Armor);
        ApplyItemVisuals(ItemTypes.Boots);
        ApplyItemVisuals(ItemTypes.Primary);
        ApplyItemVisuals(ItemTypes.Secondary);
    }
    
    /// <summary>
    /// Apply visuals from a specific equipped item type using Sprite Library
    /// Category = BodyPartType (e.g., "RShoulder"), Label = ItemID (e.g., "IronChestplate")
    /// </summary>
    private void ApplyItemVisuals(ItemTypes itemType)
    {
        // Get equipped item from either PlayerEquipped or CombatActor
        ItemData itemData = GetEquippedItemData(itemType);
        
        if (itemData == null)
        {
            return;
        }
        
        string itemLabel = itemData.itemID;
        
        // Apply sprite to each relevant body part using Sprite Library
        // The category is the body part type, the label is the item ID
        foreach (var kvp in bodyPartResolvers)
        {
            BodyPartType bodyPart = kvp.Key;
            SpriteResolver resolver = kvp.Value;
            
            if (resolver != null && ShouldApplyToBodyPart(itemType, bodyPart))
            {
                // Set category to body part name, label to item ID
                string category = bodyPart.ToString();
                
                if (SetSpriteResolverLabel(resolver, category, itemLabel))
                {
                    GlobalDebugger.Log($"[CharacterVisual] Applied {category}:{itemLabel} from {itemData.displayName}");
                }
            }
        }
    }
    
    /// <summary>
    /// Get equipped item data from either PlayerEquipped or CombatActor
    /// </summary>
    private ItemData GetEquippedItemData(ItemTypes itemType)
    {
        // Try PlayerEquipped first
        if (playerEquipped != null)
        {
            ItemInstance equippedItem = playerEquipped.GetEquippedItem(itemType);
            if (equippedItem != null)
            {
                return equippedItem.ItemData;
            }
        }
        
        // Try CombatActor
        if (combatActor != null)
        {
            return combatActor.GetEquippedItem(itemType);
        }
        
        return null;
    }
    
    /// <summary>
    /// Determine if an item type should apply to a specific body part
    /// Updated to support: boots affect legs and feet, helmet affects helmet and head, 
    /// primary affects primary weapon, secondary affects secondary weapon, 
    /// armor affects arms, hands, and torso
    /// </summary>
    private bool ShouldApplyToBodyPart(ItemTypes itemType, BodyPartType bodyPart)
    {
        switch (itemType)
        {
            case ItemTypes.Helmet:
                // Helmet affects helmet and head
                return bodyPart == BodyPartType.Helmet || 
                       bodyPart == BodyPartType.Head;
                       
            case ItemTypes.Armor:
                // Armor affects torso, arms, hands, and shoulders
                return bodyPart == BodyPartType.Torso ||
                       bodyPart == BodyPartType.FrontShoulder ||
                       bodyPart == BodyPartType.RearShoulder ||
                       bodyPart == BodyPartType.FrontHand ||
                       bodyPart == BodyPartType.RearHand ||
                       bodyPart == BodyPartType.FrontForearm ||
                       bodyPart == BodyPartType.RearForearm;
                       
            case ItemTypes.Boots:
                // Boots affect legs and feet
                return bodyPart == BodyPartType.FrontThigh ||
                       bodyPart == BodyPartType.RearThigh ||
                       bodyPart == BodyPartType.FrontCalve ||
                       bodyPart == BodyPartType.RearCalve ||
                       bodyPart == BodyPartType.FrontFoot ||
                       bodyPart == BodyPartType.RearFoot;
                       
            case ItemTypes.Primary:
                return bodyPart == BodyPartType.PrimaryWeapon;
                
            case ItemTypes.Secondary:
                return bodyPart == BodyPartType.SecondaryWeapon;
                
            default:
                return false;
        }
    }
    
    /// <summary>
    /// Safely set sprite resolver category and label
    /// </summary>
    private bool SetSpriteResolverLabel(SpriteResolver resolver, string category, string label)
    {
        try
        {
            resolver.SetCategoryAndLabel(category, label);
            resolver.ResolveSpriteToSpriteRenderer();
            return true;
        }
        catch (System.Exception)
        {
            // Label doesn't exist in this category - this is normal for body parts not used by this item
            return false;
        }
    }
    
    /// <summary>
    /// Clear all body part sprites by setting them to empty/default
    /// </summary>
    public void ClearAllBodyParts()
    {
        foreach (var resolver in bodyPartResolvers.Values)
        {
            if (resolver != null)
            {
                // Set to a default "Empty" label if it exists, or just clear the sprite
                var spriteRenderer = resolver.GetComponent<SpriteRenderer>();
                if (spriteRenderer != null)
                {
                    spriteRenderer.sprite = null;
                }
            }
        }
    }
    
    /// <summary>
    /// Clear sprites for a specific item type
    /// </summary>
    public void ClearItemVisuals(ItemTypes itemType)
    {
        // Clear only the body parts used by this item type
        foreach (var kvp in bodyPartResolvers)
        {
            BodyPartType bodyPart = kvp.Key;
            SpriteResolver resolver = kvp.Value;
            
            if (resolver != null && ShouldApplyToBodyPart(itemType, bodyPart))
            {
                var spriteRenderer = resolver.GetComponent<SpriteRenderer>();
                if (spriteRenderer != null)
                {
                    spriteRenderer.sprite = null;
                }
            }
        }
    }
    
    /// <summary>
    /// Update visuals for a specific body part using Sprite Library
    /// </summary>
    public void UpdateBodyPart(BodyPartType bodyPart, string category, string label)
    {
        if (bodyPartResolvers.TryGetValue(bodyPart, out SpriteResolver resolver))
        {
            if (resolver != null)
            {
                SetSpriteResolverLabel(resolver, category, label);
            }
        }
    }
}
