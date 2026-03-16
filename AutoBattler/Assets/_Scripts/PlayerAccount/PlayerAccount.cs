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
        Debug.Log($"[PlayerAccount] Received data change event: {changeDescription}");
        // The actual saving is already handled by the triggering system
        // This is just for logging/monitoring purposes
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
            bool useOnlineMode = loginComponent != null ? loginComponent.isOnlineMode : false;
            
            using (var databaseManager = new UserDatabaseManager())
            {
                databaseManager.Initialize(useOnlineMode);
                
                playerData = databaseManager.GetPlayerData(Login.CurrentUserId);
                
                if (playerData != null)
                {
                    Debug.Log($"[PlayerAccount] Loaded data from database for logged-in user: {Login.CurrentUsername}");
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
            bool useOnlineMode = loginComponent != null ? loginComponent.isOnlineMode : false;
            
            using (var databaseManager = new UserDatabaseManager())
            {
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
}

[System.Serializable]
public class PlayerData
{
    [Header("Player Information")]
    public string playerName;

    [Header("Class Selection")]
    public string selectedClassId;

    [Header("Inventory")]
    public string[] ownedItems;
    public string[] equippedItems;
    
    [Header("Progression")]
    public int level = 1;
    public int experience = 0;

    [Header("Base Stats")]
    public int maxHealth = 100;
    public int speed = 10;
    public int strength = 5;
    public int intelligence = 5;
    public int focus = 5;
    public int dexterity = 5;
    public int bulk = 5;
    
    [Header("Statistics")]
    public int itemsCollected = 0;
    public int enemiesDefeated = 0;
    public int boothsVisited = 0;

    [Header("Booth Unlocks")]
    public string[] unlockedBooths;

    public PlayerData()
    {
        playerName = "NewPlayer";
        ownedItems = new string[0];
        equippedItems = new string[0];
        selectedClassId = "";
        level = 1;
        experience = 0;
        maxHealth = 100;
        speed = 10;
        strength = 0;
        intelligence = 0;
        focus = 0;
        dexterity = 0;
        bulk = 0;
        itemsCollected = 0;
        enemiesDefeated = 0;
        boothsVisited = 0;
        unlockedBooths = new string[0];
    }

    public PlayerData(string name, string[] items, string[] equipped)
    {
        playerName = name;
        ownedItems = items ?? new string[0];
        equippedItems = equipped ?? new string[0];
        maxHealth = 100;
        speed = 10;
        strength = 5;
        intelligence = 5;
        focus = 5;
        dexterity = 5;
        bulk = 5;
    }

    public override string ToString()
    {
        string ownedItemsStr = ownedItems != null ? string.Join(", ", ownedItems) : "";
        string equippedItemsStr = equippedItems != null ? string.Join(", ", equippedItems) : "";
        return $"PlayerData(Name: {playerName}, Inventory: [{ownedItemsStr}], Equipped Items: [{equippedItemsStr}])";
    }
    
    public bool OverwriteData(string name, string[] items, string[] equippedItemsList)
    {
        playerName = name;
        ownedItems = items ?? new string[0];
        equippedItems = equippedItemsList ?? new string[0];
        return true;
    }
    
    /// <summary>
    /// Convert to JSON (for compatibility with existing systems)
    /// </summary>
    public string ToJson()
    {
        return JsonUtility.ToJson(this, true);
    }
    
    /// <summary>
    /// Create from JSON (for compatibility with existing systems)
    /// </summary>
    public static PlayerData FromJson(string json)
    {
        return JsonUtility.FromJson<PlayerData>(json);
    }

    public bool NeedsClassSelection()
    {
        if (string.IsNullOrEmpty(selectedClassId))
        {
            return true;
        }

        return maxHealth == 0
            || speed == 0
            || strength == 0
            || intelligence == 0
            || focus == 0
            || dexterity == 0
            || bulk == 0
            || (strength == 5 && intelligence == 5 && focus == 5 && dexterity == 5 && bulk == 5); // Default uninitialized stats
    }
}
