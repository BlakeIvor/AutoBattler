using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages character visual representation by applying sprites from equipped items to body parts
/// </summary>
public class CharacterVisual : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to PlayerEquipped component (leave null to auto-find)")]
    public PlayerEquipped playerEquipped;

    [Header("Body Part Renderers")]
    [Tooltip("Assign SpriteRenderers for each body part")]
    public SpriteRenderer lShoulderRenderer;
    public SpriteRenderer rShoulderRenderer;
    public SpriteRenderer chestRenderer;
    public SpriteRenderer rArmUpperRenderer;
    public SpriteRenderer lArmUpperRenderer;
    public SpriteRenderer rArmLowerRenderer;
    public SpriteRenderer lArmLowerRenderer;
    public SpriteRenderer rLegUpperRenderer;
    public SpriteRenderer lLegUpperRenderer;
    public SpriteRenderer rLegLowerRenderer;
    public SpriteRenderer lLegLowerRenderer;
    public SpriteRenderer headRenderer;

    [Header("Settings")]
    [Tooltip("Update visuals every frame (disable if only updating on equipment change)")]
    public bool updateEveryFrame = false;
    
    private Dictionary<BodyPartType, SpriteRenderer> bodyPartRenderers;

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
    /// Initialize the dictionary mapping body parts to their renderers
    /// </summary>
    private void InitializeBodyPartRenderers()
    {
        bodyPartRenderers = new Dictionary<BodyPartType, SpriteRenderer>
        {
            { BodyPartType.LShoulder, lShoulderRenderer },
            { BodyPartType.RShoulder, rShoulderRenderer },
            { BodyPartType.Chest, chestRenderer },
            { BodyPartType.RArmUpper, rArmUpperRenderer },
            { BodyPartType.LArmUpper, lArmUpperRenderer },
            { BodyPartType.RArmLower, rArmLowerRenderer },
            { BodyPartType.LArmLower, lArmLowerRenderer },
            { BodyPartType.RLegUpper, rLegUpperRenderer },
            { BodyPartType.LLegUpper, lLegUpperRenderer },
            { BodyPartType.RLegLower, rLegLowerRenderer },
            { BodyPartType.LLegLower, lLegLowerRenderer },
            { BodyPartType.Head, headRenderer }
        };
    }
    
    /// <summary>
    /// Update all character visuals based on currently equipped items
    /// </summary>
    public void UpdateAllVisuals()
    {
        if (playerEquipped == null)
        {
            GlobalDebugger.Log("[CharacterVisual] PlayerEquipped reference not found!");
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
    /// Apply visuals from a specific equipped item type
    /// </summary>
    private void ApplyItemVisuals(ItemTypes itemType)
    {
        ItemInstance equippedItem = playerEquipped.GetEquippedItem(itemType);
        
        if (equippedItem == null)
        {
            return;
        }
        
        ItemData itemData = equippedItem.ItemData;
        if (itemData == null || itemData.bodyPartSprites == null)
        {
            return;
        }
        
        // Apply each body part sprite from this item
        foreach (var bodyPartSprite in itemData.bodyPartSprites)
        {
            if (bodyPartSprite.sprite == null)
                continue;
                
            if (bodyPartRenderers.TryGetValue(bodyPartSprite.bodyPart, out SpriteRenderer renderer))
            {
                if (renderer != null)
                {
                    renderer.sprite = bodyPartSprite.sprite;
                    renderer.enabled = true;
                    GlobalDebugger.Log($"[CharacterVisual] Applied {bodyPartSprite.bodyPart} sprite from {itemData.displayName}");
                }
            }
        }
    }
    
    /// <summary>
    /// Clear all body part sprites
    /// </summary>
    public void ClearAllBodyParts()
    {
        foreach (var renderer in bodyPartRenderers.Values)
        {
            if (renderer != null)
            {
                renderer.sprite = null;
                renderer.enabled = false;
            }
        }
    }
    
    /// <summary>
    /// Clear sprites for a specific item type
    /// </summary>
    public void ClearItemVisuals(ItemTypes itemType)
    {
        ItemInstance equippedItem = playerEquipped.GetEquippedItem(itemType);
        
        if (equippedItem == null)
            return;
        
        ItemData itemData = equippedItem.ItemData;
        if (itemData == null || itemData.bodyPartSprites == null)
            return;
        
        // Clear only the body parts used by this item
        foreach (var bodyPartSprite in itemData.bodyPartSprites)
        {
            if (bodyPartRenderers.TryGetValue(bodyPartSprite.bodyPart, out SpriteRenderer renderer))
            {
                if (renderer != null)
                {
                    renderer.sprite = null;
                    renderer.enabled = false;
                }
            }
        }
    }
    
    /// <summary>
    /// Update visuals for a specific body part
    /// </summary>
    public void UpdateBodyPart(BodyPartType bodyPart, Sprite sprite)
    {
        if (bodyPartRenderers.TryGetValue(bodyPart, out SpriteRenderer renderer))
        {
            if (renderer != null)
            {
                renderer.sprite = sprite;
                renderer.enabled = sprite != null;
            }
        }
    }
}
