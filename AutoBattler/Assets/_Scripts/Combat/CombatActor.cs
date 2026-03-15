using UnityEngine;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Production-ready combat actor optimized for the modular weapon system.
/// Enhanced with better equipment integration, event-driven updates, and performance optimizations.
/// </summary>
public class CombatActor : MonoBehaviour, IEquipmentProvider, ICombatActor
{
    [Header("Actor Configuration")]
    [Tooltip("Actor configuration template (optional - for level designers)")]
    public ActorConfiguration actorConfig;
    
    [Header("Actor Identity")]
    public string actorName = "Actor";
    public bool isPlayer = false;
    public bool isEnemy = false;
    
    [Tooltip("Icon sprite for turn queue UI display")]
    public Sprite icon;
    
    // ICombatActor interface implementation  
    string ICombatActor.actorName => actorName;
    int ICombatActor.currentHealth => currentHealth;
    int ICombatActor.maxHealth => maxHealth;
    Sprite ICombatActor.icon => icon;

    [Header("Equipment Configuration")]
    [Tooltip("Equipment setup for this combat actor. For players, this may be overridden by EquipmentManager.")]
    public EquipmentConfiguration equipment = new EquipmentConfiguration();
    
    [Header("Visual System")]
    [Tooltip("CharacterVisual component for Sprite Library integration")]
    public CharacterVisual characterVisual;
    [Tooltip("Main character sprite for hover effects")]
    public SpriteRenderer characterSprite;

    [Header("Animation")]
    [Tooltip("Animator used for character rig animations. Assign an Animator to route animation triggers directly.")]
    public Animator characterAnimator;
    
    [Header("Combat Stats")]
    public int currentHealth = 100;
    public int maxHealth = 100;
    
    [Tooltip("Speed determines turn order (higher = acts sooner). Player always goes first.")]
    public int speed = 10;
    
    [Header("UI References")]
    public SpriteRenderer healthBarFill;
    public SpriteRenderer healthBarBackground;
    public GameObject selectionIndicator;
    
    [Header("Click Detection")]
    [Tooltip("Enable hover visual feedback when mouse is over this actor")]
    public bool enableHoverFeedback = true;
    [Tooltip("Color tint when hovering over this actor")]
    public Color hoverTint = new Color(1f, 1f, 1f, 1.2f);

    [Header("Death Shader Settings")]

    [SerializeField] public Material deathShaderMaterial;
    [SerializeField] private string fadeParameterName = "_BurnProgress";
    [SerializeField] private string edgeWidthParameterName = "_BurnEdgeWidth";
    [SerializeField] private float maxEdgeWidth = 0.12f;
    [SerializeField] private float fadeSpeed = 0.1f;
    public float fadeProgress = 0f;
    public bool isFading = false;

    
    
    // Health bar configuration
    private Vector3 healthBarMaxScale;
    
    // State
    private bool isSelected = false;
    private bool isAlive = true;
    private bool isHovered = false;
    private Color originalCharacterColor;
    
    // Reference to encounter manager
    private CombatManager encounterManager;
    
    // Equipment instance management
    private Dictionary<ItemTypes, EquipmentInstance> equipmentInstances = new Dictionary<ItemTypes, EquipmentInstance>();
    
    // Cooldown management system
    private CooldownManager cooldownManager;
    
    public bool IsAlive => isAlive && currentHealth > 0;
    public bool IsSelected => isSelected;
    public bool IsHovered => isHovered;
    
    /// <summary>
    /// Get the cooldown manager for this actor
    /// </summary>
    public CooldownManager CooldownManager => cooldownManager;

    private void Awake()
    {
        // Apply actor configuration if provided
        if (actorConfig != null)
        {
            actorConfig.ApplyToActor(this);
        }

        // Ensure animator fallback: if no animator was assigned in inspector, try to find one on the same GameObject
        if (characterAnimator == null)
        {
            characterAnimator = GetComponent<Animator>();
        }

        // Initialize cooldown manager
        cooldownManager = new CooldownManager(this);

        // For player actors, verify equipment is loaded
        if (isPlayer && PlayerEquipmentManager.Instance != null)
        {
            Debug.Log($"[CombatActor] Player equipment verification:");
            var helmet = GetEquippedItem(ItemTypes.Helmet);
            var primary = GetEquippedItem(ItemTypes.Primary);
            Debug.Log($"  Has helmet: {helmet != null} ({helmet?.itemID ?? "null"})");
            Debug.Log($"  Has primary weapon: {primary != null} ({primary?.itemID ?? "null"})");
        }
        if (deathShaderMaterial != null) { 
            deathShaderMaterial.SetFloat(fadeParameterName, 0f);
            deathShaderMaterial.SetFloat(edgeWidthParameterName, 0f);
        }
        
        // Initialize equipment instances
        InitializeEquipmentInstances();
    }
    
    private void OnEnable()
    {
        // Subscribe to health change events for automatic UI updates
        GameEvents.OnHealthChanged += OnHealthChangedEvent;
    }
    
    private void OnDisable()
    {
        // Always unsubscribe to prevent memory leaks
        GameEvents.OnHealthChanged -= OnHealthChangedEvent;
    }
    
    /// <summary>
    /// Handle health change events (only update UI for this actor)
    /// </summary>
    private void OnHealthChangedEvent(ICombatActor actor)
    {
        // Only update UI if this is the actor that changed
        if ((Object) actor == this)
        {
            UpdateHealthUI();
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
    
    #region Equipment Instance Management
    
    /// <summary>
    /// Initialize equipment instances from ItemData
    /// </summary>
    private void InitializeEquipmentInstances()
    {
        // Clear existing instances
        foreach (var instance in equipmentInstances.Values)
        {
            instance?.OnUnequipped();
        }
        equipmentInstances.Clear();
        
        // Create weapon instances
        var primaryData = GetEquippedItem(ItemTypes.Primary);
        if (primaryData != null)
        {
            equipmentInstances[ItemTypes.Primary] = new WeaponInstance(primaryData, this);
            equipmentInstances[ItemTypes.Primary].OnEquipped();
        }
        
        var secondaryData = GetEquippedItem(ItemTypes.Secondary);
        if (secondaryData != null)
        {
            equipmentInstances[ItemTypes.Secondary] = new WeaponInstance(secondaryData, this);
            equipmentInstances[ItemTypes.Secondary].OnEquipped();
        }
        
        // Create armor instances
        var helmetData = GetEquippedItem(ItemTypes.Helmet);
        if (helmetData != null)
        {
            equipmentInstances[ItemTypes.Helmet] = new ArmorInstance(helmetData, this);
            equipmentInstances[ItemTypes.Helmet].OnEquipped();
        }
        
        var armorData = GetEquippedItem(ItemTypes.Armor);
        if (armorData != null)
        {
            equipmentInstances[ItemTypes.Armor] = new ArmorInstance(armorData, this);
            equipmentInstances[ItemTypes.Armor].OnEquipped();
        }
        
        var bootsData = GetEquippedItem(ItemTypes.Boots);
        if (bootsData != null)
        {
            equipmentInstances[ItemTypes.Boots] = new ArmorInstance(bootsData, this);
            equipmentInstances[ItemTypes.Boots].OnEquipped();
        }
        
        // Refresh cooldown manager with new weapon references
        cooldownManager?.RefreshWeaponReferences();
        
        Debug.Log($"[CombatActor] Equipment instances initialized for {actorName}");
    }
    
    public WeaponInstance GetWeaponInstance(bool primary)
    {
        var type = primary ? ItemTypes.Primary : ItemTypes.Secondary;
        return equipmentInstances.TryGetValue(type, out var instance) ? instance as WeaponInstance : null;
    }
    
    public ArmorInstance GetArmorInstance(ItemTypes armorType)
    {
        return equipmentInstances.TryGetValue(armorType, out var instance) ? instance as ArmorInstance : null;
    }
    
    /// <summary>
    /// Process incoming damage with all armor effects
    /// </summary>
    public int ProcessIncomingDamage(CombatActor attacker, int incomingDamage)
    {
        int modifiedDamage = incomingDamage;
        
        // Apply all armor defensive effects
        foreach (var kvp in equipmentInstances)
        {
            if (kvp.Value is ArmorInstance armor)
            {
                modifiedDamage = armor.ProcessIncomingDamage(attacker, modifiedDamage);
            }
        }
        
        return modifiedDamage;
    }
    
    /// <summary>
    /// Handle reactive armor effects when damage is received
    /// </summary>
    public void OnDamageReceived(CombatActor attacker, int damageReceived)
    {
        foreach (var kvp in equipmentInstances)
        {
            if (kvp.Value is ArmorInstance armor)
            {
                armor.OnDamageReceived(attacker, damageReceived);
            }
        }
    }
    
    /// <summary>
    /// Process turn for all equipment (cooldowns, etc.)
    /// </summary>
    public void ProcessTurn()
    {
        // Use the cooldown manager to handle weapon cooldowns
        cooldownManager?.DecrementCooldowns();
        
        Debug.Log($"[CombatActor] {actorName} processed turn - cooldown manager status: {cooldownManager?.GetDebugInfo() ?? "No cooldown manager"}");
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
        encounterManager = FindFirstObjectByType<CombatManager>();
        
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
        
        // Refresh equipment instances in case equipment changed
        InitializeEquipmentInstances();
        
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
            
        Debug.Log($"[CombatActor] Initialization complete for {actorName}. Cooldown status: {cooldownManager?.GetDebugInfo() ?? "No cooldown manager"}");
    }
    
    /// <summary>
    /// Called when mouse enters this actor's collider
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
    /// Take damage with defense calculation and event notification
    /// </summary>
    public int TakeDamage(int incomingDamage)
    {
        int defense = GetDefense();
        int actualDamage = Mathf.Max(10, incomingDamage - defense); // Minimum 10 damage
        
        currentHealth = Mathf.Max(0, currentHealth - actualDamage);
        
        // Trigger health change event for automatic UI updates
        GameEvents.TriggerHealthChanged(this);
        
        if (currentHealth <= 0)
        {
            Die();
        }
        
        return actualDamage;
    }
    
    /// <summary>
    /// Heal the actor and trigger event notification
    /// </summary>
    public int Heal(int healAmount)
    {
        if (!IsAlive) return 0; // Can't heal dead actors
        
        int actualHeal = Mathf.Min(healAmount, maxHealth - currentHealth);
        currentHealth += actualHeal;
        
        // Trigger health change event for automatic UI updates
        GameEvents.TriggerHealthChanged(this);
        
        Debug.Log($"[CombatActor] {actorName} healed for {actualHeal} (Current HP: {currentHealth}/{maxHealth})");
        
        return actualHeal;
    }
    
    /// <summary>
    /// Handle actor death with event notification
    /// </summary>
    public void Die()
    {
        isAlive = false;
        Debug.Log($"[CombatActor] {actorName} has been defeated!");
        
        // Trigger actor death event
        GameEvents.TriggerActorDied(this);

        deathShaderMaterial.SetFloat(fadeParameterName, 0f);
        deathShaderMaterial.SetFloat(edgeWidthParameterName, 0f);
        StartFading();
        
        
        // Optionally do a brief visual change here if needed, then destroy
        // For now, immediately destroy the GameObject so the visual is removed
    }
  private void StartFading()
    {
        if (!isFading && fadeProgress < 1f)
        {
            isFading = true;
            Debug.Log("startedburning");
        }
    }
    private void Update()
    {
        if(isFading){
            Debug.Log("UpdateBurning");
            UpdateFadeout();
        }
    }
    private void UpdateFadeout()
{
    if (isFading && fadeProgress < 1f)
    {
        fadeProgress += fadeSpeed * Time.deltaTime;
        fadeProgress = Mathf.Clamp01(fadeProgress);

        if (deathShaderMaterial != null)
        {
            // Update the main dissolve/burn progress
            deathShaderMaterial.SetFloat(fadeParameterName, fadeProgress);
            
            // Increment the edge width based on progress
            // This makes the glow/edge thicker as the character disappears
            float currentEdgeWidth = fadeProgress * maxEdgeWidth; 
            deathShaderMaterial.SetFloat(edgeWidthParameterName, currentEdgeWidth);
        }

        if (fadeProgress >= 1f)
        {
            isFading = false;
            Destroy(gameObject);
        }
    }
}
    
    /// <summary>
    /// Update health UI display using SpriteRenderer scale
    /// This method is automatically called via GameEvents when health changes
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
