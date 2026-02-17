using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// Central manager that handles initialization order and holds references.
/// Replaces multiple singleton systems with a single, clear entry point.
/// Ensures proper initialization order: ItemDatabase -> PlayerAccount -> PlayerEquipmentManager -> OnGameReady
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    
    [Header("Core Systems")]
    public ItemDatabase itemDatabase;
    public PlayerAccount playerAccount;
    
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
        
        // Step 2: Find and initialize PlayerAccount
        if (!InitializePlayerAccount())
        {
            Debug.LogError("[GameManager] Failed to initialize PlayerAccount!");
            yield break;
        }
        
        // Step 3: Wait for PlayerEquipmentManager to be ready
        yield return StartCoroutine(WaitForPlayerEquipmentManager());
        
        // Step 4: Load player equipment data into PlayerEquipmentManager
        LoadPlayerEquipmentData();
        
        // Step 5: Mark as ready and notify all systems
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
    /// Find and initialize PlayerAccount
    /// </summary>
    private bool InitializePlayerAccount()
    {
        if (playerAccount == null)
        {
            playerAccount = FindFirstObjectByType<PlayerAccount>();
        }
        
        if (playerAccount == null)
        {
            Debug.LogError("[GameManager] PlayerAccount not found!");
            return false;
        }
        
        // Force reload player data from file to ensure we have the latest data
        Debug.Log("[GameManager] Reloading player data to ensure latest data is available");
        playerAccount.ReloadPlayerData();
        
        Debug.Log("[GameManager] PlayerAccount found and ready");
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
        // Add more detailed debugging
        Debug.Log($"[GameManager] LoadPlayerEquipmentData called");
        Debug.Log($"[GameManager] playerAccount: {(playerAccount != null ? "exists" : "null")}");
        Debug.Log($"[GameManager] playerData: {(playerAccount?.playerData != null ? "exists" : "null")}");
        Debug.Log($"[GameManager] equippedItems: {(playerAccount?.playerData?.equippedItems != null ? $"array with {playerAccount.playerData.equippedItems.Length} items" : "null")}");
        
        if (playerAccount?.playerData?.equippedItems == null || playerAccount.playerData.equippedItems.Length == 0)
        {
            Debug.LogWarning("[GameManager] No equipment data to load from PlayerAccount (null or empty array)");
            // Still call with empty array to clear any existing equipment
            PlayerEquipmentManager.Instance?.LoadEquipmentData(new string[0]);
            return;
        }
        
        if (PlayerEquipmentManager.Instance == null)
        {
            Debug.LogError("[GameManager] PlayerEquipmentManager not available during equipment loading!");
            return;
        }
        
        Debug.Log($"[GameManager] Loading {playerAccount.playerData.equippedItems.Length} equipment items into PlayerEquipmentManager");
        PlayerEquipmentManager.Instance.LoadEquipmentData(playerAccount.playerData.equippedItems);
        Debug.Log("[GameManager] Player equipment data loaded successfully");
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
        Debug.Log($"PlayerAccount: {(playerAccount != null ? "? Found" : "? Null")}");
        Debug.Log($"PlayerEquipmentManager: {(PlayerEquipmentManager.Instance != null ? "? Ready" : "? Null")}");
        Debug.Log($"Is Initialized: {(isInitialized ? "? Yes" : "? No")}");
        
        if (playerAccount?.playerData?.equippedItems != null)
        {
            Debug.Log($"Equipment items to load: {playerAccount.playerData.equippedItems.Length}");
            foreach (string item in playerAccount.playerData.equippedItems)
            {
                Debug.Log($"  - {item}");
            }
        }
        else
        {
            Debug.Log("No equipment data in PlayerAccount");
        }
    }
}
