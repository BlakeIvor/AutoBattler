using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerAccount : MonoBehaviour
{
    static public PlayerAccount Instance;
    public bool isOnline = false;
    public PlayerData playerData;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        DontDestroyOnLoad(this.gameObject);
        Instance = this;

        // Authentication is now mandatory - no player data without login
        if (Login.IsLoggedIn)
        {
            Debug.Log($"[PlayerAccount] User {Login.CurrentUsername} is logged in, loading user-specific data");
            LoadLoggedInUserData();
        }
        else
        {
            //Debug.Log("[PlayerAccount] No user logged in - waiting for authentication");
            // PlayerData will be loaded after login in Login.cs
        }
    }
    
    private void OnEnable()
    {
        // Subscribe to player data change events for automatic saving
        GameEvents.OnPlayerDataChanged += OnPlayerDataChanged;
    }
    
    private void OnDisable()
    {
        // Always unsubscribe to prevent memory leaks
        GameEvents.OnPlayerDataChanged -= OnPlayerDataChanged;
    }
    
    /// <summary>
    /// Handle player data change events for automatic saving
    /// </summary>
    private void OnPlayerDataChanged(string changeDescription)
    {
        Debug.Log($"[PlayerAccount] Received data change event: {changeDescription}. Saving data...");
        SavePlayerData();
    }
    
    /// <summary>
    /// Load data for the currently logged-in user from database
    /// </summary>
    private void LoadLoggedInUserData()
    {
        if (!Login.IsLoggedIn)
        {
            Debug.LogError("[PlayerAccount] Cannot load user data - no user logged in!");
            return;
        }
        
        try
        {
            var loginComponent = FindFirstObjectByType<Login>();
            // Always use the session flag so we consistently hit the same backend the user logged in with.
            bool useOnlineMode = Login.IsOnlineMode();
            
            using (var databaseManager = new UserDatabaseManager())
            {
                string effectiveServerUrl = loginComponent != null ? loginComponent.serverUrlOverride : Login.StaticServerUrlOverride;
                if (!string.IsNullOrWhiteSpace(effectiveServerUrl))
                {
                    databaseManager.onlineServerUrl = effectiveServerUrl;
                }
                
                databaseManager.Initialize(useOnlineMode);
                
                playerData = databaseManager.GetPlayerData(Login.CurrentUserId);
                
                if (playerData != null)
                {
                    if (isOnline) { 
                        Debug.Log($"[PlayerAccount] Successfully loaded player data for {Login.CurrentUsername} from database: {playerData}");
                    } else {
                        Debug.Log($"[PlayerAccount] Loaded player data for {Login.CurrentUsername} from local database: {playerData}");
                    }
                }
                else
                {
                    // Create new data for this user
                    Debug.Log($"[PlayerAccount] Creating new player data for logged-in user: {Login.CurrentUsername}");
                    playerData = new PlayerData();
                    playerData.playerName = Login.CurrentUsername;
                    SavePlayerData();
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[PlayerAccount] Failed to load user data from database for {Login.CurrentUsername}: {e.Message}");
            // Create fallback data
            playerData = new PlayerData();
            playerData.playerName = Login.CurrentUsername;
        }

        if (playerData != null && playerData.NeedsClassSelection())
        {
            if (SceneManager.GetActiveScene().name != "ClassSelection")
            {
                Debug.Log("[PlayerAccount] Player stats missing; redirecting to ClassPicker.");
                SceneManager.LoadScene("ClassSelection");
            }
        }
    }

    public void SavePlayerData()
    {
        if (playerData == null)
        {
            Debug.LogWarning("[PlayerAccount] PlayerData is null, cannot save.");
            return;
        }
        
        if (!Login.IsLoggedIn)
        {
            Debug.LogError("[PlayerAccount] Cannot save - no user logged in!");
            return;
        }
        
        Login.SavePlayerDataToDatabase();
    }

    /// <summary>
    /// Force reload player data from database (used when transitioning between scenes)
    /// </summary>
    public void ReloadPlayerData()
    {
        if (!Login.IsLoggedIn)
        {
            Debug.LogError("[PlayerAccount] Cannot reload data - no user logged in!");
            return;
        }
        
        try
        {
            var loginComponent = FindFirstObjectByType<Login>();
            // Use the same session-based mode here as well.
            bool useOnlineMode = Login.IsOnlineMode();
            
            using (var databaseManager = new UserDatabaseManager())
            {
                string effectiveServerUrl = loginComponent != null ? loginComponent.serverUrlOverride : Login.StaticServerUrlOverride;
                if (!string.IsNullOrWhiteSpace(effectiveServerUrl))
                {
                    databaseManager.onlineServerUrl = effectiveServerUrl;
                }
                
                databaseManager.Initialize(useOnlineMode);
                
                var reloadedData = databaseManager.GetPlayerData(Login.CurrentUserId);
                
                if (reloadedData != null)
                {
                    playerData = reloadedData;
                }
                else
                {
                    // Create new player data for logged-in user
                    playerData = new PlayerData();
                    playerData.playerName = Login.CurrentUsername;
                    Debug.Log($"[PlayerAccount] Created new player data for: {Login.CurrentUsername}");
                }
            }
        }
        catch(Exception e)
        {
            Debug.LogError($"[PlayerAccount] Failed to reload player data from database for {Login.CurrentUsername}: {e.Message}");
        }
    }

    /// <summary>
    /// Update PlayerData with current inventory and equipped items, then save to database
    /// </summary>
    public void SaveInventoryAndEquipment(InventoryHolder inventoryHolder)
    {
        if (playerData == null)
        {
            Debug.LogWarning("PlayerData is null, cannot save.");
            return;
        }

        // Get current inventory items
        if (inventoryHolder != null)
        {
            playerData.ownedItems = inventoryHolder.GetOwnedItemNames();
            Debug.Log($"Saved {playerData.ownedItems.Length} owned items.");
        }
        else
        {
            Debug.LogWarning("InventoryHolder is null, owned items not saved.");
        }

        // Save equipped items from PlayerEquipmentManager
        if (PlayerEquipmentManager.Instance != null)
        {
            playerData.equippedItems = PlayerEquipmentManager.Instance.GetEquippedItemNames();
            Debug.Log($"Saved {playerData.equippedItems.Length} equipped items.");
        }
        else
        {
            Debug.LogWarning("PlayerEquipmentManager.Instance is null, equipped items not saved.");
        }

        // Save to database
        SavePlayerData();
    }

    /// <summary>
    /// Load inventory and equipped items from PlayerData
    /// </summary>
    public void LoadInventoryAndEquipment(InventoryHolder inventoryHolder)
    {
        if (playerData == null)
        {
            Debug.LogWarning("PlayerData is null, cannot load.");
            return;
        }

        // Load owned items into inventory (UI scene only)
        if (inventoryHolder != null && playerData.ownedItems != null)
        {
            inventoryHolder.LoadOwnedItems(playerData.ownedItems);
            Debug.Log($"Loaded {playerData.ownedItems.Length} owned items into inventory.");
        }
        else
        {
            Debug.Log("Skipping inventory loading (no InventoryHolder).");
        }

        // Always load equipment data into PlayerEquipmentManager (data only)
        if (PlayerEquipmentManager.Instance != null && playerData.equippedItems != null)
        {
            // PlayerEquipmentManager only handles data now
            PlayerEquipmentManager.Instance.LoadEquipmentData(playerData.equippedItems);
            Debug.Log($"Loaded {playerData.equippedItems.Length} equipped items (data only).");
            
            // If there's an InventoryHolder, we're in the equipment scene
            // The CharacterEquipmentScene will handle UI loading separately
            if (inventoryHolder != null)
            {
                var equipmentScene = FindFirstObjectByType<CharacterEquipmentScene>();
                if (equipmentScene != null)
                {
                    equipmentScene.LoadEquipmentWithUI(playerData.equippedItems);
                    Debug.Log("UI loading delegated to CharacterEquipmentScene.");
                }
                else
                {
                    Debug.LogWarning("InventoryHolder present but no CharacterEquipmentScene found for UI loading.");
                }
            }
            
            // Update CharacterVisual components
            UpdateCharacterVisuals();
        }
        else
        {
            Debug.LogWarning("Could not load equipped items - PlayerEquipmentManager not available.");
        }
    }
    
    /// <summary>
    /// Update all CharacterVisual components in the scene
    /// Now uses event system instead of FindObjectsByType
    /// </summary>
    private void UpdateCharacterVisuals()
    {
        // Trigger equipment change event for automatic visual updates
        // This replaces the expensive FindObjectsByType call
        GameEvents.TriggerEquipmentChanged();
        
        Debug.Log($"[PlayerAccount] Triggered equipment change event for automatic visual updates");
    }

    private void OnApplicationQuit()
    {
        SavePlayerData();
    }

    // --- Added: booth unlock helpers ---
    /// <summary>
    /// Returns true if the player has the booth unlocked.
    /// </summary>
    public bool IsBoothUnlocked(string boothName)
    {
        if (playerData == null || playerData.unlockedBooths == null) return false;
        foreach (var b in playerData.unlockedBooths)
        {
            if (b == boothName) return true;
        }
        return false;
    }

    /// <summary>
    /// Unlock a booth by its name and persist the change.
    /// Returns true if a new unlock was applied.
    /// </summary>
    public bool UnlockBoothByName(string boothName)
    {
        if (playerData == null)
        {
            Debug.LogWarning("[PlayerAccount] Cannot unlock booth - playerData is null.");
            return false;
        }

        if (string.IsNullOrEmpty(boothName)) return false;

        if (playerData.unlockedBooths == null)
        {
            playerData.unlockedBooths = new string[0];
        }

        if (IsBoothUnlocked(boothName))
        {
            return false; // already unlocked
        }

        var list = new System.Collections.Generic.List<string>(playerData.unlockedBooths);
        list.Add(boothName);
        playerData.unlockedBooths = list.ToArray();

        Debug.Log($"[PlayerAccount] Unlocked booth: {boothName}");
        SavePlayerData();
        return true;
    }

    /// <summary>
    /// Unlock by index using BoothSelection database mapping (index is zero-based).
    /// </summary>
    public bool UnlockBoothByIndex(int index)
    {
        if (BoothSelection.Instance == null)
        {
            Debug.LogWarning("[PlayerAccount] Cannot unlock booth by index - BoothSelection.Instance is null.");
            return false;
        }

        var db = BoothSelection.Instance.GetBoothsDatabase();
        if (db == null)
        {
            Debug.LogWarning("[PlayerAccount] Cannot unlock booth by index - booths database is null.");
            return false;
        }

        var booths = db.GetAllBooths();
        if (booths == null || index < 0 || index >= booths.Length)
        {
            Debug.LogWarning($"[PlayerAccount] UnlockBoothByIndex: index {index} out of range.");
            return false;
        }

        return UnlockBoothByName(booths[index].boothName);
    }
}