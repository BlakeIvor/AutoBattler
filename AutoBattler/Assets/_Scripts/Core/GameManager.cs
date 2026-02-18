using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// Central manager that handles initialization order and holds references.
/// Replaces multiple singleton systems with a single, clear entry point.
/// Ensures proper initialization order: ItemDatabase -> PlayerEquipmentManager -> OnGameReady
/// Note: PlayerAccount is now a singleton and handles its own initialization.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    
    [Header("Core Systems")]
    public ItemDatabase itemDatabase;
    
    // Initialization state
    private bool isInitialized = false;
    
    /// <summary>
    /// Event fired when all systems are initialized and ready
    /// </summary>
    public static event Action OnGameReady;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        // Start initialization process
        StartCoroutine(InitializeGameSystems());
    }
    
    /// <summary>
    /// Initialize all game systems in the correct order
    /// </summary>
    private IEnumerator InitializeGameSystems()
    {
        Debug.Log("[GameManager] Starting game initialization sequence");
        
        // Step 1: Initialize ItemDatabase
        if (!InitializeItemDatabase())
        {
            Debug.LogError("[GameManager] Failed to initialize ItemDatabase!");
            yield break;
        }
        
        // Step 2: Wait for PlayerEquipmentManager to be ready
        yield return StartCoroutine(WaitForPlayerEquipmentManager());
        
        // Step 3: Load player equipment data into PlayerEquipmentManager if user is logged in
        LoadPlayerEquipmentData();
        
        // Step 4: Mark as ready and notify all systems
        isInitialized = true;
        Debug.Log("[GameManager] All systems initialized - firing OnGameReady event");
        OnGameReady?.Invoke();
    }
    
    /// <summary>
    /// Initialize the ItemDatabase
    /// </summary>
    private bool InitializeItemDatabase()
    {
        if (itemDatabase == null)
        {
            Debug.LogError("[GameManager] ItemDatabase not assigned!");
            return false;
        }
        
        Debug.Log("[GameManager] Initializing ItemDatabase");
        itemDatabase.Initialize();
        Debug.Log($"[GameManager] ItemDatabase initialized with {itemDatabase.Count} items");
        return true;
    }
    
    /// <summary>
    /// Wait for PlayerEquipmentManager to be ready
    /// </summary>
    private IEnumerator WaitForPlayerEquipmentManager()
    {
        Debug.Log("[GameManager] Waiting for PlayerEquipmentManager...");
        
        while (PlayerEquipmentManager.Instance == null)
        {
            yield return null;
        }
        
        Debug.Log("[GameManager] PlayerEquipmentManager ready");
    }
    
    /// <summary>
    /// Load player equipment data into PlayerEquipmentManager
    /// </summary>
    private void LoadPlayerEquipmentData()
    {
        Debug.Log($"[GameManager] LoadPlayerEquipmentData called");
        
        // Check if user is logged in
        if (!Login.IsLoggedIn)
        {
            Debug.Log("[GameManager] No user logged in - skipping equipment data loading");
            return;
        }
        
        // Check if PlayerAccount is available
        if (PlayerAccount.Instance == null)
        {
            Debug.LogWarning("[GameManager] PlayerAccount.Instance not available - skipping equipment data loading");
            return;
        }
        
        var playerData = PlayerAccount.Instance.playerData;
        Debug.Log($"[GameManager] PlayerAccount.Instance: {(PlayerAccount.Instance != null ? "exists" : "null")}");
        Debug.Log($"[GameManager] playerData: {(playerData != null ? "exists" : "null")}");
        Debug.Log($"[GameManager] equippedItems: {(playerData?.equippedItems != null ? $"array with {playerData.equippedItems.Length} items" : "null")}");
        
        if (playerData?.equippedItems == null || playerData.equippedItems.Length == 0)
        {
            Debug.Log("[GameManager] No equipment data to load from PlayerAccount (null or empty array)");
            // Still call with empty array to clear any existing equipment
            PlayerEquipmentManager.Instance?.LoadEquipmentData(new string[0]);
            return;
        }
        
        if (PlayerEquipmentManager.Instance == null)
        {
            Debug.LogError("[GameManager] PlayerEquipmentManager not available during equipment loading!");
            return;
        }
        
        Debug.Log($"[GameManager] Loading {playerData.equippedItems.Length} equipment items into PlayerEquipmentManager for user: {Login.CurrentUsername}");
        PlayerEquipmentManager.Instance.LoadEquipmentData(playerData.equippedItems);
        Debug.Log("[GameManager] Player equipment data loaded successfully");
    }
    
    /// <summary>
    /// Public method to reload equipment data from PlayerAccount
    /// Call this when equipment data has been updated (e.g., after class selection)
    /// </summary>
    public void ReloadPlayerEquipment()
    {
        Debug.Log("[GameManager] ReloadPlayerEquipment requested");
        LoadPlayerEquipmentData();
    }
    
    /// <summary>
    /// Check if all systems are ready
    /// </summary>
    public bool IsReady => isInitialized;
    
    /// <summary>
    /// Debug method to check initialization state
    /// </summary>
    [ContextMenu("Debug Initialization State")]
    public void DebugInitializationState()
    {
        Debug.Log("=== GameManager Debug State ===");
        Debug.Log($"Instance: {(Instance != null ? "? Ready" : "? Null")}");
        Debug.Log($"ItemDatabase: {(itemDatabase != null ? "? Assigned" : "? Null")}");
        Debug.Log($"Login.IsLoggedIn: {(Login.IsLoggedIn ? $"? Yes ({Login.CurrentUsername})" : "? No")}");
        Debug.Log($"PlayerAccount.Instance: {(PlayerAccount.Instance != null ? "? Ready" : "? Null")}");
        Debug.Log($"PlayerEquipmentManager: {(PlayerEquipmentManager.Instance != null ? "? Ready" : "? Null")}");
        Debug.Log($"Is Initialized: {(isInitialized ? "? Yes" : "? No")}");
        
        if (Login.IsLoggedIn && PlayerAccount.Instance?.playerData?.equippedItems != null)
        {
            Debug.Log($"Equipment items to load: {PlayerAccount.Instance.playerData.equippedItems.Length}");
            foreach (string item in PlayerAccount.Instance.playerData.equippedItems)
            {
                Debug.Log($"  - {item}");
            }
        }
        else
        {
            Debug.Log("No equipment data available (user not logged in or no data)");
        }
    }
}
