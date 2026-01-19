using UnityEngine;

/// <summary>
/// Manages the CharacterVisualSetup scene.
/// Instantiates and configures the player character with proper equipment visuals.
/// This is for the actual game character, not the UI inventory menu.
/// </summary>
public class VisualSetup : MonoBehaviour
{
    [Header("Character Setup")]
    [Tooltip("The character prefab to instantiate (should have CharacterVisual component)")]
    public GameObject characterPrefab;
    
    [Tooltip("Where to spawn the character")]
    public Transform spawnPoint;
    
    [Header("References")]
    [Tooltip("Reference to the instantiated character (set automatically)")]
    public GameObject instantiatedCharacter;
    
    [Tooltip("Reference to the CharacterVisual component (set automatically)")]
    public CharacterVisual characterVisual;
    
    [Header("Settings")]
    [Tooltip("Automatically load and apply player equipment on scene start")]
    public bool autoLoadEquipment = true;
    
    [Tooltip("Spawn character automatically on scene start")]
    public bool autoSpawnCharacter = true;

    private void Start()
    {
        GlobalDebugger.Log("[VisualSetup] Start called");
        
        // Check if GameManager is ready
        if (GameManager.Instance != null && GameManager.Instance.IsReady)
        {
            GlobalDebugger.Log("[VisualSetup] GameManager already ready, calling OnGameReady");
            OnGameReady();
        }
        else
        {
            GlobalDebugger.Log("[VisualSetup] Waiting for GameManager...");
            GameManager.OnGameReady += OnGameReady;
        }
    }
    
    private void OnDestroy()
    {
        GameManager.OnGameReady -= OnGameReady;
    }
    
    /// <summary>
    /// Called when GameManager and all systems are ready
    /// </summary>
    private void OnGameReady()
    {
        GlobalDebugger.Log("[VisualSetup] Game systems ready!");
        
        // Unsubscribe to prevent double-calling
        GameManager.OnGameReady -= OnGameReady;
        
        // Setup the scene
        SetupScene();
    }
    
    private void SetupScene()
    {
        GlobalDebugger.Log("[VisualSetup] Setting up scene...");
        
        // Load equipment data from PlayerAccount first
        LoadEquipmentFromPlayerAccount();
        
        // Spawn character if configured
        if (autoSpawnCharacter)
        {
            SpawnCharacter();
        }
        
        // Load and apply equipment if configured
        if (autoLoadEquipment)
        {
            LoadAndApplyEquipment();
        }
    }
    
    /// <summary>
    /// Load equipment data from PlayerAccount into PlayerEquipped
    /// This is necessary because PlayerEquipped may not have data in this scene
    /// </summary>
    private void LoadEquipmentFromPlayerAccount()
    {
        if (PlayerAccount.instance == null || PlayerAccount.instance.playerData == null)
        {
            GlobalDebugger.Log("[VisualSetup] ERROR: PlayerAccount not available!");
            return;
        }
        
        if (PlayerEquipped.Instance == null)
        {
            GlobalDebugger.Log("[VisualSetup] ERROR: PlayerEquipped.Instance not available!");
            return;
        }
        
        GlobalDebugger.Log("[VisualSetup] Loading equipment from PlayerAccount...");
        
        string[] equippedItems = PlayerAccount.instance.playerData.equippedItems;
        if (equippedItems == null || equippedItems.Length == 0)
        {
            GlobalDebugger.Log("[VisualSetup] No equipped items found in PlayerAccount");
            return;
        }
        
        GlobalDebugger.Log($"[VisualSetup] Found {equippedItems.Length} equipped items in PlayerAccount");
        
        // Load the equipment into PlayerEquipped (without UI slot frames)
        LoadEquippedItemsForVisual(equippedItems);
    }
    
    /// <summary>
    /// Load equipped items from PlayerAccount data without requiring UI slot frames
    /// This is a simplified version for visual-only scenes
    /// </summary>
    private void LoadEquippedItemsForVisual(string[] equippedItemIDs)
    {
        foreach (string itemEntry in equippedItemIDs)
        {
            if (string.IsNullOrEmpty(itemEntry))
                continue;

            string[] parts = itemEntry.Split(':');
            if (parts.Length != 2)
                continue;

            string slotType = parts[0];
            string itemID = parts[1];
            
            GlobalDebugger.Log($"[VisualSetup] Loading {slotType}: {itemID}");

            // Check if item exists in database
            if (!GameManager.Instance.itemDatabase.HasItem(itemID))
            {
                GlobalDebugger.Log($"[VisualSetup] Item not found in database: {itemID}");
                continue;
            }

            // Create a simple item instance (without UI)
            ItemInstance itemInstance = CreateItemInstanceForVisual(itemID);
            if (itemInstance == null)
                continue;

            // Assign to appropriate slot in PlayerEquipped
            switch (slotType)
            {
                case "Helmet":
                    PlayerEquipped.Instance.helmet = itemInstance;
                    GlobalDebugger.Log($"[VisualSetup] Helmet set: {itemID}");
                    break;
                case "Primary":
                    PlayerEquipped.Instance.primary = itemInstance;
                    GlobalDebugger.Log($"[VisualSetup] Primary set: {itemID}");
                    break;
                case "Secondary":
                    PlayerEquipped.Instance.secondary = itemInstance;
                    GlobalDebugger.Log($"[VisualSetup] Secondary set: {itemID}");
                    break;
                case "Armor":
                    PlayerEquipped.Instance.armor = itemInstance;
                    GlobalDebugger.Log($"[VisualSetup] Armor set: {itemID}");
                    break;
                case "Boots":
                    PlayerEquipped.Instance.boots = itemInstance;
                    GlobalDebugger.Log($"[VisualSetup] Boots set: {itemID}");
                    break;
            }
        }
        
        GlobalDebugger.Log("[VisualSetup] Finished loading equipment for visual");
    }
    
    /// <summary>
    /// Create an ItemInstance for visual purposes only (no UI)
    /// </summary>
    private ItemInstance CreateItemInstanceForVisual(string itemID)
    {
        if (PlayerEquipped.Instance.itemInstancePrefab == null)
        {
            GlobalDebugger.Log("[VisualSetup] ERROR: ItemInstance prefab not assigned!");
            return null;
        }
        
        // Create item instance as child of PlayerEquipped (hidden)
        ItemInstance itemInstance = Instantiate(PlayerEquipped.Instance.itemInstancePrefab, PlayerEquipped.Instance.transform);
        itemInstance.Initialize(itemID);
        itemInstance.gameObject.SetActive(false); // Hide it since we only need the data
        
        return itemInstance;
    }
    
    /// <summary>
    /// Spawn the character in the scene
    /// </summary>
    public void SpawnCharacter()
    {
        if (characterPrefab == null)
        {
            GlobalDebugger.Log("[VisualSetup] ERROR: Character prefab not assigned!");
            return;
        }
        
        // Destroy existing character if any
        if (instantiatedCharacter != null)
        {
            GlobalDebugger.Log("[VisualSetup] Destroying existing character");
            Destroy(instantiatedCharacter);
        }
        
        // Determine spawn position
        Vector3 position = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        Quaternion rotation = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;
        
        GlobalDebugger.Log($"[VisualSetup] Spawning character at {position}");
        instantiatedCharacter = Instantiate(characterPrefab, position, rotation);
        
        // Get CharacterVisual component
        characterVisual = instantiatedCharacter.GetComponent<CharacterVisual>();
        if (characterVisual == null)
        {
            GlobalDebugger.Log("[VisualSetup] WARNING: Spawned character does not have CharacterVisual component!");
        }
        else
        {
            GlobalDebugger.Log("[VisualSetup] Character spawned successfully with CharacterVisual component");
        }
    }
    
    /// <summary>
    /// Load equipment from PlayerEquipped and apply to character visual
    /// </summary>
    public void LoadAndApplyEquipment()
    {
        if (PlayerEquipped.Instance == null)
        {
            GlobalDebugger.Log("[VisualSetup] ERROR: PlayerEquipped.Instance not available!");
            return;
        }
        
        // Make sure we have a character visual to work with
        if (characterVisual == null)
        {
            if (instantiatedCharacter != null)
            {
                characterVisual = instantiatedCharacter.GetComponent<CharacterVisual>();
            }
            
            if (characterVisual == null)
            {
                GlobalDebugger.Log("[VisualSetup] ERROR: No CharacterVisual component found!");
                return;
            }
        }
        
        GlobalDebugger.Log("[VisualSetup] Loading equipment from PlayerEquipped...");
        
        // Log current equipped items
        if (PlayerEquipped.Instance.helmet != null)
            GlobalDebugger.Log($"[VisualSetup] Helmet equipped: {PlayerEquipped.Instance.helmet.itemID}");
        if (PlayerEquipped.Instance.armor != null)
            GlobalDebugger.Log($"[VisualSetup] Armor equipped: {PlayerEquipped.Instance.armor.itemID}");
        if (PlayerEquipped.Instance.boots != null)
            GlobalDebugger.Log($"[VisualSetup] Boots equipped: {PlayerEquipped.Instance.boots.itemID}");
        if (PlayerEquipped.Instance.primary != null)
            GlobalDebugger.Log($"[VisualSetup] Primary equipped: {PlayerEquipped.Instance.primary.itemID}");
        if (PlayerEquipped.Instance.secondary != null)
            GlobalDebugger.Log($"[VisualSetup] Secondary equipped: {PlayerEquipped.Instance.secondary.itemID}");
        
        // Update character visuals
        characterVisual.UpdateAllVisuals();
        GlobalDebugger.Log("[VisualSetup] Equipment applied to character visual");
    }
    
    /// <summary>
    /// Refresh character visuals (useful for testing or when equipment changes)
    /// </summary>
    public void RefreshCharacterVisual()
    {
        if (characterVisual != null)
        {
            characterVisual.UpdateAllVisuals();
            GlobalDebugger.Log("[VisualSetup] Character visual refreshed");
        }
        else
        {
            GlobalDebugger.Log("[VisualSetup] Cannot refresh - no CharacterVisual component");
        }
    }
    
    /// <summary>
    /// Get the instantiated character GameObject
    /// </summary>
    public GameObject GetCharacter()
    {
        return instantiatedCharacter;
    }
    
    /// <summary>
    /// Get the CharacterVisual component
    /// </summary>
    public CharacterVisual GetCharacterVisual()
    {
        return characterVisual;
    }
}
