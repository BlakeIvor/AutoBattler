using UnityEngine;
using System;

/// <summary>
/// Central manager that handles initialization order and holds references.
/// Replaces multiple singleton systems with a single, clear entry point.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    
    [Header("Data Assets")]
    [Tooltip("ScriptableObject containing all item definitions")]
    public ItemDatabase itemDatabase;
    
    [Header("System References")]
    [Tooltip("Assigned in inspector or found at runtime")]
    public PlayerAccount playerAccount;
    
    [Header("Settings")]
    public bool enableLogging = true;
    
    // Initialization state
    private bool isInitialized = false;
    
    /// <summary>
    /// Event fired when all systems are initialized and ready
    /// </summary>
    public static event Action OnGameReady;
    
    private void Awake()
    {
        // Singleton pattern - only one GameManager
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        Log("=== Game Manager Starting ===");
        
        // Initialize in specific order
        InitializeGame();
    }
    
    private void InitializeGame()
    {
        // Step 1: Initialize data (no dependencies)
        InitializeData();
        
        // Step 2: Initialize systems (depends on data)
        InitializeSystems();
        
        // Mark as ready
        isInitialized = true;
        OnGameReady?.Invoke();
        
        Log("=== Game Manager Ready ===");
    }
    
    private void InitializeData()
    {
        if (itemDatabase != null)
        {
            itemDatabase.Initialize();
            Log($"? Item Database initialized ({itemDatabase.Count} items)");
        }
        else
        {
            Debug.LogError("[GameManager] ItemDatabase not assigned!");
        }
    }
    
    private void InitializeSystems()
    {
        // Find PlayerAccount if not assigned
        if (playerAccount == null)
        {
            playerAccount = FindFirstObjectByType<PlayerAccount>();
        }
        
        if (playerAccount != null)
        {
            // PlayerAccount will initialize itself in its Awake, but we can verify
            Log("? Player Account found");
        }
        else
        {
            Debug.LogWarning("[GameManager] PlayerAccount not found in scene");
        }
    }
    
    public void Log(string message)
    {
        if (enableLogging)
        {
            Debug.Log($"[GameManager] {message}");
        }
    }
    
    public bool IsReady => isInitialized;
}
