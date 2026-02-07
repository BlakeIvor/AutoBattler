using UnityEngine;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Represents a combatant (player or enemy) in the combat system.
/// Now uses EquipmentConfiguration for simpler equipment management.
/// Implements IEquipmentProvider for unified equipment access.
/// Can be configured using ActorConfiguration ScriptableObjects for easy level design.
/// </summary>
public class CombatActor : MonoBehaviour, IEquipmentProvider
{
    [Header("Actor Configuration")]
    [Tooltip("Actor configuration template (optional - for level designers)")]
    public ActorConfiguration actorConfig;
    
    [Header("Actor Identity")]
    public string actorName = "Actor";
    public bool isPlayer = false;
    public bool isEnemy = false;
    
    [Header("Equipment Configuration")]
    [Tooltip("Equipment setup for this combat actor. For players, this may be overridden by EquipmentManager.")]
    public EquipmentConfiguration equipment = new EquipmentConfiguration();
    
    [Header("Visual System")]
    [Tooltip("CharacterVisual component for Sprite Library integration")]
    public CharacterVisual characterVisual;
    [Tooltip("Main character sprite for hover effects")]
    public SpriteRenderer characterSprite;
    
    [Header("Combat Stats")]
    public int currentHealth = 100;
    public int maxHealth = 100;
    
    [Header("UI References")]
    public SpriteRenderer healthBarFill;
    public SpriteRenderer healthBarBackground;
    public GameObject selectionIndicator;
    
    [Header("Click Detection")]
    [Tooltip("Enable hover visual feedback when mouse is over this actor")]
    public bool enableHoverFeedback = true;
    [Tooltip("Color tint when hovering over this actor")]
    public Color hoverTint = new Color(1f, 1f, 1f, 1.2f);
    
    // Health bar configuration
    private Vector3 healthBarMaxScale;
    
    // State
    private bool isSelected = false;
    private bool isAlive = true;
    private bool isHovered = false;
    private Color originalCharacterColor;
    
    // Reference to encounter manager
    private BaseEncounter encounterManager;
    
    public bool IsAlive => isAlive && currentHealth > 0;
    public bool IsSelected => isSelected;
    public bool IsHovered => isHovered;
    
    private void Awake()
    {
        // Apply actor configuration if provided
        if (actorConfig != null)
        {
            actorConfig.ApplyToActor(this);
        }
    }
    
    #region IEquipmentProvider Implementation
    
    /// <summary>
    /// Get equipped item data for a specific slot.
    /// For player actors, delegates to EquipmentManager.
    /// For enemy actors, uses local EquipmentConfiguration.
    /// </summary>
    public ItemData GetEquippedItem(ItemTypes itemType)
    {
        // For player actors, always use EquipmentManager if available
        if (isPlayer && PlayerEquipmentManager.Instance != null)
        {
            return PlayerEquipmentManager.Instance.GetEquippedItem(itemType);
        }
        
        // For enemy actors, use local equipment configuration
        return equipment.GetEquippedItem(itemType);
    }
    
    /// <summary>
    /// Get attack power for weapons
    /// </summary>
    public int GetAttackPower(bool usePrimary)
    {
        ItemData weaponData = usePrimary ? GetEquippedItem(ItemTypes.Primary) : GetEquippedItem(ItemTypes.Secondary);
        return weaponData?.effectValue ?? 1; // Default attack if no weapon
    }
    
    /// <summary>
    /// Get total defense value from armor pieces
    /// </summary>
    public int GetDefense()
    {
        int defense = 0;
        
        var helmetData = GetEquippedItem(ItemTypes.Helmet);
        var armorData = GetEquippedItem(ItemTypes.Armor);
        var bootsData = GetEquippedItem(ItemTypes.Boots);
        
        if (helmetData != null) defense += helmetData.effectValue;
        if (armorData != null) defense += armorData.effectValue;
        if (bootsData != null) defense += bootsData.effectValue;
        
        return defense;
    }
    
    /// <summary>
    /// Get weapon cooldown
    /// </summary>
    public float GetWeaponCooldown(bool usePrimary)
    {
        ItemData weaponData = usePrimary ? GetEquippedItem(ItemTypes.Primary) : GetEquippedItem(ItemTypes.Secondary);
        return weaponData?.cooldown ?? 1.0f; // Default cooldown
    }
    
    /// <summary>
    /// Get weapon icon for UI display
    /// </summary>
    public Sprite GetWeaponIcon(bool usePrimary)
    {
        ItemData weaponData = usePrimary ? GetEquippedItem(ItemTypes.Primary) : GetEquippedItem(ItemTypes.Secondary);
        return weaponData?.icon;
    }
    
    #endregion
    
    /// <summary>
    /// Initialize actor with equipment from ItemDatabase
    /// </summary>
    public void Initialize()
    {
        Debug.Log($"[CombatActor] Initializing {actorName}... (Player: {isPlayer})");
        
        if (GameManager.Instance == null || GameManager.Instance.itemDatabase == null)
        {
            Debug.LogError("[CombatActor] GameManager or ItemDatabase not available!");
            return;
        }
        
        // Store original character color for hover effects
        if (characterSprite != null)
        {
            originalCharacterColor = characterSprite.color;
        }
        
        // Find encounter manager
        encounterManager = FindFirstObjectByType<BaseEncounter>();
        
        // Store initial health bar scale
        if (healthBarFill != null)
        {
            healthBarMaxScale = healthBarFill.transform.localScale;
        }
        
        // Auto-find CharacterVisual if not assigned
        if (characterVisual == null)
        {
            characterVisual = GetComponent<CharacterVisual>();
            if (characterVisual == null)
            {
                Debug.LogWarning($"[CombatActor] No CharacterVisual component found on {actorName}!");
            }
        }
        
        // For player actors, verify equipment is loaded
        if (isPlayer && PlayerEquipmentManager.Instance != null)
        {
            Debug.Log($"[CombatActor] Player equipment verification:");
            var helmet = GetEquippedItem(ItemTypes.Helmet);
            var primary = GetEquippedItem(ItemTypes.Primary);
            Debug.Log($"  Has helmet: {helmet != null} ({helmet?.itemID ?? "null"})");
            Debug.Log($"  Has primary weapon: {primary != null} ({primary?.itemID ?? "null"})");
        }
        
        // Update visuals through CharacterVisual system
        if (characterVisual != null)
        {
            Debug.Log($"[CombatActor] Updating visuals for {actorName}");
            characterVisual.UpdateAllVisuals();
        }
        
        // Update UI
        UpdateHealthUI();
        
        // Hide selection indicator
        if (selectionIndicator != null)
            selectionIndicator.SetActive(false);
            
        Debug.Log($"[CombatActor] Initialization complete for {actorName}");
    }
 
    
    /// <summary>
    /// Called when mouse clicks on this actor
    /// </summary>
    private void OnMouseDown()
    {
        // Only enemies can be clicked for targeting
        if (!isEnemy || !IsAlive)
        {
            return;
        }
        
        
        // Notify encounter manager
        if (encounterManager != null)
        {
            encounterManager.OnEnemyClicked(this);
        }
        else
        {
            Debug.LogWarning("[CombatActor] No encounter manager found!");
        }
    }
    
    /// <summary>
    /// Called when mouse enters this actor's collider
    /// </summary>
    private void OnMouseEnter()
    {
        if (!isEnemy || !IsAlive || !enableHoverFeedback)
            return;
        
        isHovered = true;
        
        // Apply hover tint to character sprite
        if (characterSprite != null)
        {
            characterSprite.color = originalCharacterColor * hoverTint;
        }
    }

    /// <summary>
    /// Called when mouse exits this actor's collider
    /// </summary>
    private void OnMouseExit()
    {
        if (!isEnemy || !IsAlive || !enableHoverFeedback)
            return;
        
        isHovered = false;
        
        // Restore original character color
        if (characterSprite != null)
        {
            characterSprite.color = originalCharacterColor;
        }
    }
    
    /// <summary>
    /// Take damage with defense calculation
    /// </summary>
    public int TakeDamage(int incomingDamage)
    {
        int defense = GetDefense();
        int actualDamage = Mathf.Max(10, incomingDamage - defense); // Minimum 10 damage
        
        currentHealth = Mathf.Max(0, currentHealth - actualDamage);
        
        UpdateHealthUI();
        
        if (currentHealth <= 0)
        {
            Die();
        }
        
        return actualDamage;
    }
    
    /// <summary>
    /// Handle actor death
    /// </summary>
    private void Die()
    {
        isAlive = false;
        Debug.Log($"[CombatActor] {actorName} has been defeated!");
        
        // Visual feedback
        if (characterSprite != null)
        {
            var color = characterSprite.color;
            color.a = 0.5f;
            characterSprite.color = color;
            originalCharacterColor = color; // Update stored color
        }
        
        // Remove hover effect
        isHovered = false;
    }
    
    /// <summary>
    /// Update health UI display using SpriteRenderer scale
    /// </summary>
    private void UpdateHealthUI()
    {  
        // Update health bar using scale
        if (healthBarFill != null)
        {
            float healthPercentage = (float)currentHealth / maxHealth;
            Vector3 newScale = healthBarMaxScale;
            newScale.x = healthBarMaxScale.x * healthPercentage;
            healthBarFill.transform.localScale = newScale;
            
            // Optional: Change color based on health
            UpdateHealthBarColor(healthPercentage);
        }
    }
    
    /// <summary>
    /// Update health bar color based on health percentage
    /// </summary>
    private void UpdateHealthBarColor(float healthPercentage)
    {
        if (healthBarFill == null) return;
        
        // Green to yellow to red gradient
        Color healthColor;
        if (healthPercentage > 0.5f)
        {
            // Green to yellow (100% to 50%)
            healthColor = Color.Lerp(Color.yellow, Color.green, (healthPercentage - 0.5f) * 2f);
        }
        else
        {
            // Yellow to red (50% to 0%)
            healthColor = Color.Lerp(Color.red, Color.yellow, healthPercentage * 2f);
        }
        
        healthBarFill.color = healthColor;
    }
    
    /// <summary>
    /// Set selection state
    /// </summary>
    public void SetSelected(bool selected)
    {
        isSelected = selected;
        if (selectionIndicator != null)
        {
            selectionIndicator.SetActive(selected);
        }
    }
    
    /// <summary>
    /// Get all equipment item IDs for initialization
    /// </summary>
    public List<string> GetAllEquipmentIDs()
    {
        return new List<string>(equipment.GetAllEquippedItemIDs());
    }
}
