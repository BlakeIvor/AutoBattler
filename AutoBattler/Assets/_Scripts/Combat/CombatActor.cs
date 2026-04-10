using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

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

    [Tooltip("Base max health before equipment bonuses")]
    public int baseMaxHealth = 100;

    [Tooltip("Speed determines turn order (higher = acts sooner). Player always goes first.")]
    public int speed = 10;

    [Tooltip("Base speed before equipment bonuses")]
    public int baseSpeed = 10;

    [Tooltip("Total strength including equipment bonuses")]
    public int strength = 5;

    [Tooltip("Base strength before equipment bonuses")]
    public int baseStrength = 5;

    [Tooltip("Total intelligence including equipment bonuses")]
    public int intelligence = 5;

    [Tooltip("Base intelligence before equipment bonuses")]
    public int baseIntelligence = 5;

    [Tooltip("Total focus including equipment bonuses")]
    public int focus = 5;

    [Tooltip("Base focus before equipment bonuses")]
    public int baseFocus = 5;

    [Tooltip("Total dexterity including equipment bonuses")]
    public int dexterity = 5;

    [Tooltip("Base dexterity before equipment bonuses")]
    public int baseDexterity = 5;

    [Tooltip("Total bulk including equipment bonuses")]
    public int bulk = 5;

    [Tooltip("Base bulk before equipment bonuses")]
    public int baseBulk = 5;
    
    [Header("UI References")]
    public SpriteRenderer healthBarFill;
    public SpriteRenderer healthBarBackground;
    public GameObject selectionIndicator;

    [Header("Spawn Points")]
    [Tooltip("Local child transform representing the actor's pivot (where the actor should be positioned when spawned)")]
    public Transform pivotTransform;

    [Tooltip("Local child transform representing the hit point (where projectiles should target or hit effects should play)")]
    public Transform hitTransform;
    
    [Header("Click Detection")]
    [Tooltip("Enable hover visual feedback when mouse is over this actor")]
    // Hover feedback has been removed; keep the field for compatibility but default to false
    public bool enableHoverFeedback = false;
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

    // Runtime instance of the death material so that fading is per-actor and does not affect shared assets
    private Material runtimeDeathMaterial;
    
    
    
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

    // Per-actor popup controller (optional - assign on prefab)
    [Header("Damage Popup")]
    [Tooltip("Optional per-actor TextMeshProUGUI placed on a world-space Canvas under the actor prefab.")]
    public TextMeshProUGUI damagePopupText;

    [Tooltip("How long the popup text remains visible")] 
    public float damagePopupDuration = 1.2f;

    private Coroutine damagePopupCoroutine;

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

        // Try to auto-assign damage popup text if present on prefab
        if (damagePopupText == null)
        {
            damagePopupText = GetComponentInChildren<TextMeshProUGUI>(true);
            if (damagePopupText != null)
                damagePopupText.gameObject.SetActive(false);
        }

        // For player actors, verify equipment is loaded
        if (isPlayer && PlayerEquipmentManager.Instance != null)
        {
            var helmet = GetEquippedItem(ItemTypes.Helmet);
            var primary = GetEquippedItem(ItemTypes.Primary); 
        }

        
        // Initialize equipment instances
        InitializeEquipmentInstances();
    }
    
    private void OnEnable()
    {
        // Subscribe to health change events for automatic UI updates
        GameEvents.OnHealthChanged += OnHealthChangedEvent;

        if (isPlayer)
        {
            GameEvents.OnEquipmentChanged += OnEquipmentChangedEvent;
        }
    }
    
    private void OnDisable()
    {
        // Always unsubscribe to prevent memory leaks
        GameEvents.OnHealthChanged -= OnHealthChangedEvent;

        if (isPlayer)
        {
            GameEvents.OnEquipmentChanged -= OnEquipmentChangedEvent;
        }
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

    private void OnEquipmentChangedEvent()
    {
        if (!isPlayer)
            return;

        RefreshDerivedStats();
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
        return CalculateWeaponPower(weaponData);
    }
    
    /// <summary>
    /// Get total defense value from armor pieces
    /// </summary>
    public int GetDefense()
    {
        return bulk;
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

    #region Stat Calculation

    private IEnumerable<ItemData> GetEquippedItems()
    {
        yield return GetEquippedItem(ItemTypes.Primary);
        yield return GetEquippedItem(ItemTypes.Secondary);
        yield return GetEquippedItem(ItemTypes.Helmet);
        yield return GetEquippedItem(ItemTypes.Armor);
        yield return GetEquippedItem(ItemTypes.Boots);
    }

    private int GetEquipmentBonus(System.Func<ItemData, int> selector)
    {
        int total = 0;
        foreach (var item in GetEquippedItems())
        {
            if (item != null)
            {
                total += selector(item);
            }
        }
        return total;
    }

    private float GetTotalMitigationPercent()
    {
        float total = 0f;
        foreach (var item in GetEquippedItems())
        {
            if (item != null)
            {
                total += item.mitigationPercent;
            }
        }
        return Mathf.Clamp01(total);
    }

    public void RefreshDerivedStats()
    {
        int bonusHealth = GetEquipmentBonus(item => item.healthBonus);
        int bonusSpeed = GetEquipmentBonus(item => item.speedBonus);
        int bonusStrength = GetEquipmentBonus(item => item.strengthBonus);
        int bonusIntelligence = GetEquipmentBonus(item => item.intelligenceBonus);
        int bonusFocus = GetEquipmentBonus(item => item.focusBonus);
        int bonusDexterity = GetEquipmentBonus(item => item.dexterityBonus);
        int bonusBulk = GetEquipmentBonus(item => item.bulkBonus);

        maxHealth = baseMaxHealth + bonusHealth;
        speed = baseSpeed + bonusSpeed;
        strength = baseStrength + bonusStrength;
        intelligence = baseIntelligence + bonusIntelligence;
        focus = baseFocus + bonusFocus;
        dexterity = baseDexterity + bonusDexterity;
        bulk = baseBulk + bonusBulk;

        if (currentHealth <= 0)
        {
            currentHealth = maxHealth;
        }
        else
        {
            currentHealth = Mathf.Min(currentHealth, maxHealth);
        }
    }

    public void ApplyPlayerDataStats(PlayerData data)
    {
        if (data == null) return;

        baseMaxHealth = data.maxHealth;
        baseSpeed = data.speed;
        baseStrength = data.strength;
        baseIntelligence = data.intelligence;
        baseFocus = data.focus;
        baseDexterity = data.dexterity;
        baseBulk = data.bulk;
    }

    public int CalculateWeaponPower(ItemData weaponData)
    {
        if (weaponData == null) return 1;

        float weightedPower =
            (strength * weaponData.strengthMultiplier) +
            (intelligence * weaponData.intelligenceMultiplier) +
            (focus * weaponData.focusMultiplier) +
            (dexterity * weaponData.dexterityMultiplier);

        int totalPower = weaponData.effectValue + Mathf.RoundToInt(weightedPower);
        return Mathf.Max(1, totalPower);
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
    }

    /// <summary>
    /// Apply an EquipmentConfiguration at runtime and rebuild equipment instances.
    /// This updates the actor's equipment without forcing a full Initialize lifecycle.
    /// </summary>
    public void ApplyEquipmentConfiguration(EquipmentConfiguration config)
    {
        if (config == null) return;

        equipment = config;
        // Rebuild instances and refresh derived stats
        InitializeEquipmentInstances();
        RefreshDerivedStats();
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
    public int ProcessIncomingDamage(CombatActor attacker, int incomingDamage, int baseDamage)
    {
        int percentMitigation = Mathf.RoundToInt(baseDamage * GetTotalMitigationPercent());
        int bulkMitigation = bulk;
        int modifiedDamage = Mathf.Max(0, incomingDamage - bulkMitigation - percentMitigation);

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
    }
    
    #endregion
    
    /// <summary>
    /// Initialize actor with equipment from ItemDatabase
    /// </summary>
    public void Initialize()
    {
        if (GameManager.Instance == null || GameManager.Instance.itemDatabase == null)
        {
            Debug.LogError("[CombatActor] GameManager or ItemDatabase not available!");
            return;
        }

        if (isPlayer && PlayerAccount.Instance?.playerData != null)
        {
            ApplyPlayerDataStats(PlayerAccount.Instance.playerData);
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
            var helmet = GetEquippedItem(ItemTypes.Helmet);
            var primary = GetEquippedItem(ItemTypes.Primary);
        }
        
        // Refresh equipment instances in case equipment changed
        InitializeEquipmentInstances();

        RefreshDerivedStats();

        currentHealth = maxHealth;
        
        // Setup a per-actor instance of the death material so fading does not affect other actors
        if (deathShaderMaterial != null && characterSprite != null)
        {
            runtimeDeathMaterial = new Material(deathShaderMaterial);
            characterSprite.material = runtimeDeathMaterial;

            runtimeDeathMaterial.SetFloat(fadeParameterName, 0f);
            runtimeDeathMaterial.SetFloat(edgeWidthParameterName, 0f);
        }
        
        // Update visuals through CharacterVisual system
        if (characterVisual != null)
        {
            characterVisual.UpdateAllVisuals();
        }
        
        // Update UI
        UpdateHealthUI();
        
        // Hide selection indicator
        if (selectionIndicator != null)
            selectionIndicator.SetActive(false);

        // If no runtime material was created, avoid touching the shared asset
        if (runtimeDeathMaterial == null && deathShaderMaterial != null)
        {
            // Ensure base values on the shared asset in case it was edited in editor
            deathShaderMaterial.SetFloat(fadeParameterName, 0f);
            deathShaderMaterial.SetFloat(edgeWidthParameterName, 0f);
        }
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
        // Hover feedback removed - intentionally left blank.
        return;
    }

    /// <summary>
    /// Called when mouse exits this actor's collider
    /// </summary>
    private void OnMouseExit()
    {
        // Hover feedback removed - intentionally left blank.
        return;
    }
    
    /// <summary>
    /// Take damage with defense calculation and event notification
    /// </summary>
    public int TakeDamage(int incomingDamage)
    {
        int actualDamage = Mathf.Max(10, incomingDamage); // Minimum 10 damage

        currentHealth = Mathf.Max(0, currentHealth - actualDamage);

        // Trigger health change event for automatic UI updates
        GameEvents.TriggerHealthChanged(this);

        // Show damage popup using per-actor TMP
        ShowDamagePopup($"{actualDamage} DMG!", Color.red, -1f);

        if (currentHealth <= 0)
        {
            Die();
        }

        return actualDamage;
    }

    private void ShowDamagePopup(string message, Color color, float fontSize = -1f)
    {
        if (damagePopupText == null) return;

        // If actor or popup text is not available or actor is not active in hierarchy, skip popups
        if (damagePopupText == null || !this.gameObject.activeInHierarchy)
            return;

        // Cancel any existing popup coroutine
        if (damagePopupCoroutine != null)
        {
            StopCoroutine(damagePopupCoroutine);
            damagePopupCoroutine = null;
        }

        damagePopupText.text = message;
        if (fontSize > 0f) damagePopupText.fontSize = fontSize;
        var col = color; col.a = 1f; damagePopupText.color = col;
        damagePopupText.gameObject.SetActive(true);

        damagePopupCoroutine = StartCoroutine(FadeOutDamagePopup(damagePopupDuration));
    }

    private IEnumerator FadeOutDamagePopup(float duration)
    {
        float t = 0f;
        var startColor = damagePopupText.color;

        while (t < duration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            var c = startColor; c.a = Mathf.Lerp(1f, 0f, p);
            damagePopupText.color = c;
            yield return null;
        }

        damagePopupText.gameObject.SetActive(false);
        damagePopupCoroutine = null;
    }

    public int ReceiveAttack(CombatActor attacker, int baseDamage)
    {
        if (!IsAlive) return 0;

        // Calculate dodge chance from speed (1 speed = 1% dodge), clamped
        float dodgeChance = Mathf.Clamp01(speed * 0.01f);

        // Slight cap to avoid full immunity
        dodgeChance = Mathf.Min(dodgeChance, 0.75f);

        float roll = Random.value;
        if (roll < dodgeChance)
        {
            // Missed attack - show miss popup
            ShowDamagePopup($"Miss! {Mathf.RoundToInt(dodgeChance * 100f)}%", Color.cyan, -1f);
            return 0;
        }

        // No dodge - process mitigation
        int incomingDamage = baseDamage;
        int modified = ProcessIncomingDamage(attacker, incomingDamage, baseDamage);

        // Apply damage and notify armor/effects
        int actual = TakeDamage(modified);
        OnDamageReceived(attacker, actual);

        return actual;
    }

    public int Heal(int healAmount)
    {
        if (!IsAlive) return 0; // Can't heal dead actors

        int actualHeal = Mathf.Min(healAmount, maxHealth - currentHealth);
        currentHealth += actualHeal;

        // Trigger health change event for automatic UI updates
        GameEvents.TriggerHealthChanged(this);

        // Show heal popup
        ShowDamagePopup($"+{actualHeal} HP", Color.green, -1f);

        return actualHeal;
    }
    
    /// <summary>
    /// Handle actor death with event notification
    /// </summary>
    public void Die()
    {
        isAlive = false;
        
        // Trigger actor death event
        GameEvents.TriggerActorDied(this);

        // Start fade on the per-actor material instance if available
        if (runtimeDeathMaterial != null)
        {
            runtimeDeathMaterial.SetFloat(fadeParameterName, 0f);
            runtimeDeathMaterial.SetFloat(edgeWidthParameterName, 0f);
        }
        
        StartFading();
    }
  private void StartFading()
  {
    if (!isFading && fadeProgress < 1f)
    {
        characterAnimator.speed = 0f; // Stop any animations
        isFading = true;
        //Debug.Log("startedburning");
    }
  }
  private void Update()
  {
    if(isFading){
        UpdateFadeout();
    }
  }
  private void UpdateFadeout()
{
    if (isFading && fadeProgress < 1f)
    {
        fadeProgress += fadeSpeed * Time.deltaTime;
        fadeProgress = Mathf.Clamp01(fadeProgress);

        var mat = runtimeDeathMaterial != null ? runtimeDeathMaterial : deathShaderMaterial;

        if (mat != null)
        {
            // Update the main dissolve/burn progress
            mat.SetFloat(fadeParameterName, fadeProgress);
            
            // Increment the edge width based on progress
            // This makes the glow/edge thicker as the character disappears
            float currentEdgeWidth = fadeProgress * maxEdgeWidth; 
            mat.SetFloat(edgeWidthParameterName, currentEdgeWidth);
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
