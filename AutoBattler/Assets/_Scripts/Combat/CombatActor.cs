using UnityEngine;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Equipment data holder for CombatActor
/// Mimics PlayerEquipped structure but for combat-specific actors
/// </summary>
public class CombatEquipment
{
    public ItemData helmet;
    public ItemData primary;
    public ItemData secondary;
    public ItemData armor;
    public ItemData boots;
}

/// <summary>
/// Represents a combatant (player or enemy) in the combat system.
/// Holds equipment, stats, and visual representation.
/// </summary>
public class CombatActor : MonoBehaviour
{
    [Header("Actor Identity")]
    public string actorName = "Actor";
    public bool isPlayer = false;
    public bool isEnemy = false;
    
    [Header("Equipment - Item IDs")]
    public string helmetID;
    public string primaryID;
    public string secondaryID;
    public string armorID;
    public string bootsID;
    
    [Header("Visual System")]
    [Tooltip("CharacterVisual component for Sprite Library integration")]
    public CharacterVisual characterVisual;
    [Tooltip("Main character sprite for hover effects")]
    public SpriteRenderer characterSprite;
    
    [Header("Combat Stats")]
    public int currentHealth = 100;
    public int maxHealth = 100;
    
    [Header("UI References")]
    public TextMeshPro healthText;
    public SpriteRenderer healthBarFill;
    public SpriteRenderer healthBarBackground;
    public GameObject selectionIndicator;
    
    [Header("Click Detection")]
    [Tooltip("Enable hover visual feedback when mouse is over this actor")]
    public bool enableHoverFeedback = true;
    [Tooltip("Color tint when hovering over this actor")]
    public Color hoverTint = new Color(1f, 1f, 1f, 1.2f);
    
    // Equipment data holder (mimics PlayerEquipped for combat actors)
    private CombatEquipment equipmentData;
    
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
    
    /// <summary>
    /// Initialize actor with equipment from ItemDatabase
    /// </summary>
    public void Initialize()
    {
        GlobalDebugger.Log($"[CombatActor] Initializing {actorName}...");
        
        if (GameManager.Instance == null || GameManager.Instance.itemDatabase == null)
        {
            GlobalDebugger.Log("[CombatActor] ERROR: GameManager or ItemDatabase not available!");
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
                GlobalDebugger.Log($"[CombatActor] WARNING: No CharacterVisual component found on {actorName}!");
            }
        }
        
        // Load equipment and setup visuals through CharacterVisual system
        LoadEquipment();
        
        // Update UI
        UpdateHealthUI();
        
        // Hide selection indicator
        if (selectionIndicator != null)
            selectionIndicator.SetActive(false);
        
        // Ensure we have a collider for click detection
        EnsureCollider();
        
        GlobalDebugger.Log($"[CombatActor] {actorName} initialized successfully");
    }
    
    /// <summary>
    /// Ensure actor has a collider for mouse click detection
    /// </summary>
    private void EnsureCollider()
    {
        // Check if we already have a collider
        var existingCollider = GetComponent<Collider2D>();
        if (existingCollider != null)
        {
            GlobalDebugger.Log($"[CombatActor] {actorName} already has a collider");
            return;
        }
        
        // Add BoxCollider2D based on character sprite bounds
        if (characterSprite != null)
        {
            var boxCollider = gameObject.AddComponent<BoxCollider2D>();
            
            // Set collider size based on sprite bounds
            var bounds = characterSprite.bounds;
            boxCollider.size = bounds.size;
            boxCollider.offset = characterSprite.transform.localPosition;
            
            GlobalDebugger.Log($"[CombatActor] Added BoxCollider2D to {actorName} with size {bounds.size}");
        }
        else
        {
            // Fallback: add default collider
            var boxCollider = gameObject.AddComponent<BoxCollider2D>();
            boxCollider.size = new Vector2(1f, 1f);
            GlobalDebugger.Log($"[CombatActor] Added default BoxCollider2D to {actorName}");
        }
    }
    
    /// <summary>
    /// Called when mouse clicks on this actor
    /// </summary>
    private void OnMouseDown()
    {
        // Only enemies can be clicked for targeting
        if (!isEnemy || !IsAlive)
        {
            GlobalDebugger.Log($"[CombatActor] {actorName} click ignored (isEnemy: {isEnemy}, IsAlive: {IsAlive})");
            return;
        }
        
        GlobalDebugger.Log($"[CombatActor] {actorName} clicked!");
        
        // Notify encounter manager
        if (encounterManager != null)
        {
            encounterManager.OnEnemyClicked(this);
        }
        else
        {
            GlobalDebugger.Log($"[CombatActor] ERROR: No BaseEncounter found!");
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
        
        GlobalDebugger.Log($"[CombatActor] Mouse entered {actorName}");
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
        
        GlobalDebugger.Log($"[CombatActor] Mouse exited {actorName}");
    }
    
    /// <summary>
    /// Load equipment item data from database and setup visuals through CharacterVisual
    /// </summary>
    private void LoadEquipment()
    {
        // Create equipment data holder
        equipmentData = new CombatEquipment();
        
        var db = GameManager.Instance.itemDatabase;
        
        if (!string.IsNullOrEmpty(helmetID))
            equipmentData.helmet = db.GetItem(helmetID);
        if (!string.IsNullOrEmpty(primaryID))
            equipmentData.primary = db.GetItem(primaryID);
        if (!string.IsNullOrEmpty(secondaryID))
            equipmentData.secondary = db.GetItem(secondaryID);
        if (!string.IsNullOrEmpty(armorID))
            equipmentData.armor = db.GetItem(armorID);
        if (!string.IsNullOrEmpty(bootsID))
            equipmentData.boots = db.GetItem(bootsID);
        
        // Update visuals through CharacterVisual component if available
        if (characterVisual != null)
        {
            // CharacterVisual will handle all sprite updates through Sprite Library
            characterVisual.UpdateAllVisuals();
            GlobalDebugger.Log($"[CombatActor] {actorName} visuals updated through CharacterVisual");
        }
        else
        {
            GlobalDebugger.Log($"[CombatActor] {actorName} has no CharacterVisual - visuals not updated");
        }
    }
    
    /// <summary>
    /// Calculate total attack power from weapon
    /// </summary>
    public int GetAttackPower(bool usePrimary)
    {
        if (equipmentData == null) return 5;
        
        ItemData weaponData = usePrimary ? equipmentData.primary : equipmentData.secondary;
        
        if (weaponData == null)
            return 1; // Base attack if no weapon
        
        return weaponData.effectValue;
    }
    
    /// <summary>
    /// Calculate total defense from armor
    /// </summary>
    public int GetDefense()
    {
        if (equipmentData == null) return 0;
        
        int defense = 0;
        
        if (equipmentData.helmet != null)
            defense += equipmentData.helmet.effectValue;
        if (equipmentData.armor != null)
            defense += equipmentData.armor.effectValue;
        if (equipmentData.boots != null)
            defense += equipmentData.boots.effectValue;
        
        return defense;
    }
    
    /// <summary>
    /// Get weapon cooldown
    /// </summary>
    public float GetWeaponCooldown(bool usePrimary)
    {
        if (equipmentData == null) return 1.0f;
        
        ItemData weaponData = usePrimary ? equipmentData.primary : equipmentData.secondary;
        
        if (weaponData == null)
            return 1.0f; // Default cooldown
        
        return weaponData.cooldown;
    }
    
    /// <summary>
    /// Get weapon icon
    /// </summary>
    public Sprite GetWeaponIcon(bool usePrimary)
    {
        if (equipmentData == null) return null;
        
        ItemData weaponData = usePrimary ? equipmentData.primary : equipmentData.secondary;
        return weaponData != null ? weaponData.icon : null;
    }

    /// <summary>
    /// Get equipped item by type (for CharacterVisual integration)
    /// </summary>
    public ItemData GetEquippedItem(ItemTypes itemType)
    {
        if (equipmentData == null) return null;
        
        return itemType switch
        {
            ItemTypes.Helmet => equipmentData.helmet,
            ItemTypes.Primary => equipmentData.primary,
            ItemTypes.Secondary => equipmentData.secondary,
            ItemTypes.Armor => equipmentData.armor,
            ItemTypes.Boots => equipmentData.boots,
            _ => null,
        };
    }
    
    /// <summary>
    /// Take damage with defense calculation
    /// </summary>
    public int TakeDamage(int incomingDamage)
    {
        int defense = GetDefense();
        int actualDamage = Mathf.Max(10, incomingDamage - defense); // Minimum 10 damage
        
        currentHealth = Mathf.Max(0, currentHealth - actualDamage);
        
        GlobalDebugger.Log($"[CombatActor] {actorName} took {actualDamage} damage (Defense: {defense}, Remaining HP: {currentHealth})");
        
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
        GlobalDebugger.Log($"[CombatActor] {actorName} has been defeated!");
        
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
        // Update health text
        if (healthText != null)
        {
            healthText.text = $"{currentHealth}/{maxHealth}";
        }
        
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
        var list = new List<string>();
        if (!string.IsNullOrEmpty(helmetID)) list.Add(helmetID);
        if (!string.IsNullOrEmpty(primaryID)) list.Add(primaryID);
        if (!string.IsNullOrEmpty(secondaryID)) list.Add(secondaryID);
        if (!string.IsNullOrEmpty(armorID)) list.Add(armorID);
        if (!string.IsNullOrEmpty(bootsID)) list.Add(bootsID);
        return list;
    }

}
