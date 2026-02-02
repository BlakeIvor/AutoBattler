using UnityEngine;

/// <summary>
/// Manages the Character Equipment scene.
/// Waits for GameManager to initialize before setting up the scene.
/// No more FindObjectOfType or complex initialization - just wait for GameManager.
/// </summary>
public class CharacterEquipmentScene : MonoBehaviour
{
    [Header("UI References")]
    public InventoryHolder inventoryHolder;
    
    [Header("Settings")]
    public bool autoLoadPlayerData = true;

    private void Start()
    {
        // Use Start instead of Awake to ensure GameManager has fully initialized
        GlobalDebugger.Log("CharacterEquipmentScene: Start called");
        
        // Check if GameManager is ready
        if (GameManager.Instance != null && GameManager.Instance.IsReady)
        {
            GlobalDebugger.Log("CharacterEquipmentScene: GameManager already ready, calling OnGameReady directly");
            OnGameReady();
        }
        else
        {
            GlobalDebugger.Log("CharacterEquipmentScene: GameManager not ready, subscribing to event");
            // Subscribe to the ready event
            GameManager.OnGameReady += OnGameReady;
        }
    }
    
    private void OnDestroy()
    {
        // Unsubscribe from events
        GameManager.OnGameReady -= OnGameReady;
    }
    
    /// <summary>
    /// Called when GameManager and all systems are ready
    /// </summary>
    private void OnGameReady()
    {
        GlobalDebugger.Log("CharacterEquipmentScene: Game systems ready!");
        
        // Unsubscribe to prevent double-calling
        GameManager.OnGameReady -= OnGameReady;
        
        // Find references if not assigned
        if (inventoryHolder == null)
        {
            inventoryHolder = FindFirstObjectByType<InventoryHolder>();
            GlobalDebugger.Log($"CharacterEquipmentScene: InventoryHolder {(inventoryHolder != null ? "found" : "NOT FOUND")}");
        }
        
        // Setup the scene
        SetupScene();
        
        // Load player data if configured
        if (autoLoadPlayerData)
        {
            LoadPlayerData();
        }
    }
    
    private void SetupScene()
    {
        GlobalDebugger.Log("CharacterEquipmentScene: Setting up scene...");
        
        // Any additional scene setup can go here
        // For example, spawning UI elements, setting up cameras, etc.
    }
    
    private void LoadPlayerData()
    {
        GlobalDebugger.Log("CharacterEquipmentScene: Loading player data...");
        
        if (GameManager.Instance == null || GameManager.Instance.playerAccount == null)
        {
            GlobalDebugger.Log("CharacterEquipmentScene: Cannot load player data - PlayerAccount not available");
            return;
        }
        
        if (inventoryHolder == null)
        {
            GlobalDebugger.Log("CharacterEquipmentScene: Cannot load player data - InventoryHolder not available");
            return;
        }
        
        // Load saved inventory and equipment
        GameManager.Instance.playerAccount.LoadInventoryAndEquipment(inventoryHolder);
        GlobalDebugger.Log("CharacterEquipmentScene: Player data loaded");
    }
    
    /// <summary>
    /// Call this to save current changes (e.g., from a Save button)
    /// </summary>
    public void SavePlayerData()
    {
        if (GameManager.Instance == null || GameManager.Instance.playerAccount == null)
        {
            GlobalDebugger.Log("CharacterEquipmentScene: Cannot save - PlayerAccount not available");
            return;
        }
        
        GameManager.Instance.playerAccount.SaveInventoryAndEquipment(inventoryHolder);
        GlobalDebugger.Log("CharacterEquipmentScene: Player data saved");
    }
}
