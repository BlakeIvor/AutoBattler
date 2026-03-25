using UnityEngine;
using UnityEngine.U2D.Animation;
using System.Collections.Generic;

/// <summary>
/// Manages character visual representation using event-driven architecture.
/// Now subscribes to GameEvents for automatic updates when equipment changes.
/// No more manual FindObjectsByType calls - updates happen automatically via events.
/// Uses Unity's Sprite Library system for runtime sprite swapping.
/// Gets equipment data from PlayerEquipmentManager (global data) or CombatActor (local data).
/// </summary>
public class CharacterVisual : MonoBehaviour
{
    [Header("Equipment Provider")]
    [Tooltip("Equipment provider component (auto-detected if null)")]
    public MonoBehaviour equipmentProvider;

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
    // New simplified leg resolvers
    [Tooltip("Resolver used for waist/hip sprite when boots are equipped")]
    public SpriteResolver waistResolver;
    [Tooltip("Resolver used for boots sprite")]
    public SpriteResolver bootsResolver;
    
    [Header("Weapon Sprite Resolvers")]
    [Tooltip("Assign SpriteResolver components for equipped weapons")]
    public SpriteResolver primaryWeaponResolver;
    public SpriteResolver secondaryWeaponResolver;

    [Header("Settings")]
    [Tooltip("Update visuals every frame (disable if only updating on equipment change)")]
    public bool updateEveryFrame = false;
    
    [Header("Debug")]
    private bool enableDebugLogging = false;
    
    private Dictionary<BodyPartType, SpriteResolver> bodyPartResolvers;
    private IEquipmentProvider equipmentProviderInterface;

    #region Unity Lifecycle & Event Subscription
    
    private void Awake()
    {
        // Initialize body part renderer dictionary first
        InitializeBodyPartRenderers();
        
        // Auto-find equipment provider if not assigned
        FindEquipmentProvider();
    }

    private void OnEnable()
    {
        // Subscribe to equipment events for automatic updates
        GameEvents.OnEquipmentChanged += UpdateAllVisuals;
    }
    
    private void OnDisable()
    {
        // Always unsubscribe to prevent memory leaks
        GameEvents.OnEquipmentChanged -= UpdateAllVisuals;
    }

    private void Start()
    {
        // Delay initial update to ensure all systems are ready
        StartCoroutine(DelayedInitialUpdate());
    }
    
    private System.Collections.IEnumerator DelayedInitialUpdate()
    {
        yield return new WaitForEndOfFrame();
        
        // Re-find equipment provider in case it wasn't ready during Awake
        FindEquipmentProvider();
        
        // Initial visual update
        UpdateAllVisuals();
    }

    private void Update()
    {
        if (updateEveryFrame)
        {
            UpdateAllVisuals();
        }
    }
    
    #endregion
    
    #region Equipment Provider Management
    
    /// <summary>
    /// Find and cache the equipment provider component
    /// </summary>
    private void FindEquipmentProvider()
    {
        if (equipmentProvider != null)
        {
            equipmentProviderInterface = equipmentProvider as IEquipmentProvider;
        }
        else
        {
            // Try to find CombatActor on this GameObject first (local data)
            var combatActor = GetComponent<CombatActor>();
            if (combatActor != null)
            {
                equipmentProvider = combatActor;
                equipmentProviderInterface = combatActor;
                if (enableDebugLogging)
                    Debug.Log("[CharacterVisual] Using CombatActor (local data)");
            }
            else if (PlayerEquipmentManager.Instance != null)
            {
                // Fallback to PlayerEquipmentManager (global data)
                equipmentProvider = PlayerEquipmentManager.Instance;
                equipmentProviderInterface = PlayerEquipmentManager.Instance;
                if (enableDebugLogging)
                    Debug.Log("[CharacterVisual] Found PlayerEquipmentManager (global data)");
            }
        }
        
        if (equipmentProviderInterface == null)
        {
            Debug.LogError($"[CharacterVisual] No equipment provider found for {gameObject.name}!");
        }
        else if (enableDebugLogging)
        {
            Debug.Log($"[CharacterVisual] Equipment provider ready: {equipmentProviderInterface.GetType().Name}");
        }
    }
    
    #endregion
    
    #region Sprite Resolver Management
    
    /// <summary>
    /// Initialize the dictionary mapping body parts to their sprite resolvers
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
        
        if (enableDebugLogging)
        {
            int assignedResolvers = 0;
            foreach (var kvp in bodyPartResolvers)
            {
                if (kvp.Value != null) assignedResolvers++;
            }
        }
    }
    
    #endregion
    
    #region Visual Update System (Event-Driven)
    
    /// <summary>
    /// Update all character visuals based on currently equipped items.
    /// This method is automatically called via GameEvents when equipment changes.
    /// </summary>
    public void UpdateAllVisuals()
    {
        
        if (equipmentProviderInterface == null)
        {
            if (enableDebugLogging)
                Debug.LogWarning("[CharacterVisual] No equipment provider - setting all to base appearance");
            SetAllToBaseAppearance();
            return;
        }
        
        // Set all body parts to base appearance first
        SetAllToBaseAppearance();
        
        // Apply visuals from each equipped item (this will override base where equipment exists)
        ApplyItemVisuals(ItemTypes.Helmet);
        ApplyItemVisuals(ItemTypes.Armor);
        ApplyItemVisuals(ItemTypes.Boots);
        ApplyItemVisuals(ItemTypes.Primary);
        ApplyItemVisuals(ItemTypes.Secondary);
        
        if (enableDebugLogging)
            Debug.Log($"[CharacterVisual] Visual update completed for {gameObject.name}");
    }
    
    /// <summary>
    /// Apply visuals from a specific equipped item type using Sprite Library
    /// </summary>
    private void ApplyItemVisuals(ItemTypes itemType)
    {
        if (equipmentProviderInterface == null) return;
        
        // Get equipped item data
        ItemData itemData = equipmentProviderInterface.GetEquippedItem(itemType);
        
        if (itemData == null)
        {
            if (enableDebugLogging)
                Debug.Log($"[CharacterVisual] No {itemType} equipped - body parts will use base appearance");
            return;
        }
        
        string itemLabel = itemData.itemID;
        int appliedCount = 0;
        int attemptedCount = 0;
        
        // Special-case boots: set simplified leg resolvers (waist + boots) to the boots label
        if (itemType == ItemTypes.Boots)
        {
            attemptedCount = 0;
            appliedCount = 0;
            // Always set boots visual and waist visual to the boots' label.
            if (waistResolver != null)
            {
                attemptedCount++;
                if (SetSpriteResolverLabelKeepCategory(waistResolver, itemLabel))
                    appliedCount++;
                else
                    SetSpriteResolverToBaseKeepCategory(waistResolver);
            }

            if (bootsResolver != null)
            {
                attemptedCount++;
                if (SetSpriteResolverLabelKeepCategory(bootsResolver, itemLabel))
                    appliedCount++;
                else
                    SetSpriteResolverToBaseKeepCategory(bootsResolver);
            }
        }
        else
        {
            // Apply sprite to each relevant body part using Sprite Library
            foreach (var kvp in bodyPartResolvers)
            {
                BodyPartType bodyPart = kvp.Key;
                SpriteResolver resolver = kvp.Value;
                
                if (resolver != null && ShouldApplyToBodyPart(itemType, bodyPart))
                {
                    attemptedCount++;
                    string category = bodyPart.ToString();
                    
                    if (SetSpriteResolverLabel(resolver, category, itemLabel))
                    {
                        appliedCount++;
                    }
                    else
                    {
                        Debug.LogWarning($"[CharacterVisual] ? Failed to apply {category}:{itemLabel} - sprite not found in Sprite Library, falling back to base");
                        // Fall back to base if equipment sprite doesn't exist
                        SetSpriteResolverToBase(resolver, category);
                    }
                }
            }
        }
        
        if (appliedCount > 0)
        {
            //Debug.Log($"[CharacterVisual] ? Applied {itemType} to {appliedCount}/{attemptedCount} body parts successfully");
        }
        else if (attemptedCount > 0)
        {
            Debug.LogWarning($"[CharacterVisual] ? Failed to apply {itemType} to any body parts - check Sprite Library setup");
        }
    }
    
    /// <summary>
    /// Set all sprite resolvers to use "Base" appearance
    /// </summary>
    private void SetAllToBaseAppearance()
    {
        foreach (var kvp in bodyPartResolvers)
        {
            BodyPartType bodyPart = kvp.Key;
            SpriteResolver resolver = kvp.Value;
            
            if (resolver != null)
            {
                string category = bodyPart.ToString();
                SetSpriteResolverToBase(resolver, category);
            }
        }
    }
    
    #endregion
    
    #region Sprite Resolver Helper Methods
    
    /// <summary>
    /// Set a specific sprite resolver to use "Base" appearance
    /// </summary>
    private bool SetSpriteResolverToBase(SpriteResolver resolver, string category)
    {
        try
        {
            resolver.SetCategoryAndLabel(category, "Base");
            resolver.ResolveSpriteToSpriteRenderer();
            
            var spriteRenderer = resolver.GetComponent<SpriteRenderer>();
            bool success = spriteRenderer != null && spriteRenderer.sprite != null;
            
            return success;
        }
        catch (System.Exception ex)
        {
            if (enableDebugLogging)
                Debug.LogWarning($"[CharacterVisual] Failed to set {category} to Base: {ex.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// Determine if an item type should apply to a specific body part
    /// </summary>
    private bool ShouldApplyToBodyPart(ItemTypes itemType, BodyPartType bodyPart)
    {
        switch (itemType)
        {
            case ItemTypes.Helmet:
                return bodyPart == BodyPartType.Helmet || bodyPart == BodyPartType.Head;
                       
            case ItemTypes.Armor:
                return bodyPart == BodyPartType.Torso ||
                       bodyPart == BodyPartType.FrontShoulder ||
                       bodyPart == BodyPartType.RearShoulder ||
                       bodyPart == BodyPartType.FrontHand ||
                       bodyPart == BodyPartType.RearHand ||
                       bodyPart == BodyPartType.FrontForearm ||
                       bodyPart == BodyPartType.RearForearm;
                       
            case ItemTypes.Boots:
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
            
            // Verify the sprite was actually set
            var spriteRenderer = resolver.GetComponent<SpriteRenderer>();
            return spriteRenderer != null && spriteRenderer.sprite != null;
        }
        catch (System.Exception ex)
        {
            if (enableDebugLogging)
                Debug.LogWarning($"[CharacterVisual] Sprite resolver error: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Set the resolver's label while keeping its currently configured category.
    /// Useful for resolvers that are pre-configured in the inspector.
    /// </summary>
    private bool SetSpriteResolverLabelKeepCategory(SpriteResolver resolver, string label)
    {
        if (resolver == null) return false;
        try
        {
            // Keep currently assigned category and only set the label
            var currentCategory = resolver.GetCategory();
            resolver.SetCategoryAndLabel(currentCategory, label);
            resolver.ResolveSpriteToSpriteRenderer();
            var spriteRenderer = resolver.GetComponent<SpriteRenderer>();
            return spriteRenderer != null && spriteRenderer.sprite != null;
        }
        catch (System.Exception ex)
        {
            if (enableDebugLogging) Debug.LogWarning($"[CharacterVisual] Sprite resolver (keep category) error: {ex.Message}");
            return false;
        }
    }

    private bool SetSpriteResolverToBaseKeepCategory(SpriteResolver resolver)
    {
        if (resolver == null) return false;
        try
        {
            var currentCategory = resolver.GetCategory();
            resolver.SetCategoryAndLabel(currentCategory, "Base");
            resolver.ResolveSpriteToSpriteRenderer();
            var spriteRenderer = resolver.GetComponent<SpriteRenderer>();
            return spriteRenderer != null && spriteRenderer.sprite != null;
        }
        catch (System.Exception ex)
        {
            if (enableDebugLogging) Debug.LogWarning($"[CharacterVisual] Sprite resolver (to base) error: {ex.Message}");
            return false;
        }
    }
    
    #endregion
    
    #region Public API
    
    /// <summary>
    /// Clear sprites for a specific item type by setting affected body parts back to base
    /// </summary>
    public void ClearItemVisuals(ItemTypes itemType)
    {
        foreach (var kvp in bodyPartResolvers)
        {
            BodyPartType bodyPart = kvp.Key;
            SpriteResolver resolver = kvp.Value;
            
            if (resolver != null && ShouldApplyToBodyPart(itemType, bodyPart))
            {
                string category = bodyPart.ToString();
                SetSpriteResolverToBase(resolver, category);
            }
        }
    }
    
    /// <summary>
    /// Update visuals for a specific body part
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
    
    #endregion
    
    #region Debug Methods
    
    /// <summary>
    /// Debug method to check current equipment and visual state
    /// </summary>
    [ContextMenu("Debug Visual State")]
    public void DebugVisualState()
    {
        Debug.Log("=== CharacterVisual Debug State ===");
        
        if (equipmentProviderInterface == null)
        {
            Debug.LogWarning("? No equipment provider");
            return;
        }
        
        Debug.Log($"? Equipment provider: {equipmentProviderInterface.GetType().Name}");
        
        // Check equipment data
        foreach (ItemTypes itemType in System.Enum.GetValues(typeof(ItemTypes)))
        {
            if (itemType == ItemTypes.Any) continue;
            
            var itemData = equipmentProviderInterface.GetEquippedItem(itemType);
            string status = itemData != null ? $"? {itemData.itemID}" : "? EMPTY";
            Debug.Log($"  {itemType}: {status}");
        }
        
        // Check sprite resolvers
        Debug.Log("Sprite Resolvers:");
        foreach (var kvp in bodyPartResolvers)
        {
            var resolver = kvp.Value;
            if (resolver != null)
            {
                var spriteRenderer = resolver.GetComponent<SpriteRenderer>();
                string spriteStatus = spriteRenderer?.sprite != null ? $"? {spriteRenderer.sprite.name}" : "? null";
                Debug.Log($"  {kvp.Key}: {spriteStatus}");
            }
            else
            {
                Debug.Log($"  {kvp.Key}: ? NO RESOLVER");
            }
        }
        
        #if UNITY_EDITOR
        Debug.Log(GameEvents.GetDebugInfo());
        #endif
    }
    
    #endregion
}
