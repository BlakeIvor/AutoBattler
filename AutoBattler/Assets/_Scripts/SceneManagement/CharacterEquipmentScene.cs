using UnityEngine;

/// <summary>
/// Manages the Character Equipment scene.
/// Handles UI instantiation while PlayerEquipmentManager handles data.
/// Clear separation of concerns: this handles scene setup, PEM handles data.
/// </summary>
public class CharacterEquipmentScene : MonoBehaviour
{
    [Header("UI References")]
    public InventoryHolder inventoryHolder;
    
    [Header("Settings")]
    public bool autoLoadPlayerData = true;

    private void Start()
    {
        Debug.Log("[CharacterEquipmentScene] Start called");
        
        // Check if GameManager is ready
        if (GameManager.Instance != null && GameManager.Instance.IsReady)
        {
            Debug.Log("[CharacterEquipmentScene] GameManager ready, initializing scene");
            OnGameReady();
        }
        else
        {
            Debug.Log("[CharacterEquipmentScene] Waiting for GameManager");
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
        Debug.Log("[CharacterEquipmentScene] Game systems ready, setting up scene");
        
        // Unsubscribe to prevent double-calling
        GameManager.OnGameReady -= OnGameReady;
        
        // Find UI references if not assigned
        FindUIReferences();
        
        // Setup the equipment scene
        SetupEquipmentScene();
        
        // Load player data if configured
        if (autoLoadPlayerData)
        {
            LoadPlayerData();
        }
    }
    
    /// <summary>
    /// Find UI references if not assigned in inspector
    /// </summary>
    private void FindUIReferences()
    {
        if (inventoryHolder == null)
        {
            inventoryHolder = FindFirstObjectByType<InventoryHolder>();
            Debug.Log($"[CharacterEquipmentScene] InventoryHolder {(inventoryHolder != null ? "found" : "NOT FOUND")}");
        }
    }
    
    /// <summary>
    /// Setup the equipment scene UI
    /// </summary>
    private void SetupEquipmentScene()
    {
        Debug.Log("[CharacterEquipmentScene] Setting up equipment scene UI");
        
        // Ensure PlayerEquipmentManager has UI references for this scene
        if (PlayerEquipmentManager.Instance != null)
        {
            // The PlayerEquipmentManager should already have UI references assigned in the scene
            // If not, you may need to assign them in the inspector or find them programmatically
            Debug.Log("[CharacterEquipmentScene] PlayerEquipmentManager available for UI operations");
        }
        else
        {
            Debug.LogError("[CharacterEquipmentScene] PlayerEquipmentManager not available!");
        }
    }
    
    /// <summary>
    /// Load player data into the equipment scene
    /// </summary>
    private void LoadPlayerData()
    {
        Debug.Log("[CharacterEquipmentScene] Loading player data for equipment scene with UI");
        
        if (PlayerAccount.instance?.playerData == null)
        {
            Debug.LogWarning("[CharacterEquipmentScene] Cannot load - PlayerAccount data not available");
            return;
        }
        
        if (PlayerEquipmentManager.Instance == null)
        {
            Debug.LogError("[CharacterEquipmentScene] Cannot load - PlayerEquipmentManager not available");
            return;
        }
        
        // Load data with UI instantiation for the equipment scene only
        // The data should already be loaded by GameManager, but we need UI instances
        if (inventoryHolder != null)
        {
            // Load inventory items into UI
            if (PlayerAccount.instance.playerData.ownedItems != null)
            {
                inventoryHolder.LoadOwnedItems(PlayerAccount.instance.playerData.ownedItems);
                Debug.Log($"[CharacterEquipmentScene] Loaded {PlayerAccount.instance.playerData.ownedItems.Length} owned items into inventory UI");
            }
            
            // Load equipped items with UI instantiation
            PlayerEquipmentManager.Instance.LoadEquipmentWithUI(PlayerAccount.instance.playerData.equippedItems);
            Debug.Log("[CharacterEquipmentScene] Equipment UI instances created");
        }
        else
        {
            Debug.LogWarning("[CharacterEquipmentScene] No InventoryHolder found - loading data only");
            PlayerEquipmentManager.Instance.LoadEquipmentData(PlayerAccount.instance.playerData.equippedItems);
        }
        
        Debug.Log("[CharacterEquipmentScene] Player data loaded with UI instantiation complete");
    }
    
    /// <summary>
    /// Save current equipment state (called by UI buttons)
    /// </summary>
    public void SavePlayerData()
    {
        if (GameManager.Instance?.playerAccount == null)
        {
            Debug.LogWarning("[CharacterEquipmentScene] Cannot save - PlayerAccount not available");
            return;
        }
        
        // Save current state
        GameManager.Instance.playerAccount.SaveInventoryAndEquipment(inventoryHolder);
        Debug.Log("[CharacterEquipmentScene] Player data saved");
    }
    
    /// <summary>
    /// Called when an item is equipped in the UI (connect this to your equipment UI)
    /// </summary>
    public void OnItemEquipped(ItemInstance item)
    {
        if (PlayerEquipmentManager.Instance != null)
        {
            PlayerEquipmentManager.Instance.EquipItemWithUI(item);
        }
    }
    
    /// <summary>
    /// Called when an item is unequipped in the UI (connect this to your equipment UI)
    /// </summary>
    public void OnItemUnequipped(ItemTypes itemType)
    {
        if (PlayerEquipmentManager.Instance != null)
        {
            PlayerEquipmentManager.Instance.UnequipItemWithUI(itemType);
        }
    }
}
