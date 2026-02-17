using System;
using UnityEngine;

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

        // Initialize player data
        if (isOnline)
        {
            // Load from online source (not implemented)
        }
        else
        {
            try
            {
                playerData = PlayerData.LoadFromFile();
                Debug.Log("Loaded Player Data: " + playerData.ToString());
                // Note: Equipment loading is now handled by GameManager for proper initialization order
            }
            catch(Exception e)
            {
                Debug.LogWarning("Failed to load player data: " + e.Message);
                Debug.Log("Creating new player data.");
                playerData = new PlayerData();
                playerData.SaveToFile();
            }
        }
    }

    public void SavePlayerData()
    {
        if (playerData != null)
        {
            playerData.SaveToFile();
            Debug.Log("Player data saved.");
        }
    }

    /// <summary>
    /// Force reload player data from file (used when transitioning between scenes)
    /// </summary>
    public void ReloadPlayerData()
    {
        Debug.Log("[PlayerAccount] Reloading player data from file");
        
        try
        {
            playerData = PlayerData.LoadFromFile();
            Debug.Log($"[PlayerAccount] Player data reloaded: {playerData.ToString()}");
        }
        catch(Exception e)
        {
            Debug.LogWarning($"[PlayerAccount] Failed to reload player data: {e.Message}");
        }
    }

    /// <summary>
    /// Update PlayerData with current inventory and equipped items, then save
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

        // Save to file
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
    /// </summary>
    private void UpdateCharacterVisuals()
    {
        var characterVisuals = FindObjectsByType<CharacterVisual>(FindObjectsSortMode.None);
        foreach (var visual in characterVisuals)
        {
            visual.UpdateAllVisuals();
        }
        Debug.Log($"Updated {characterVisuals.Length} CharacterVisual components.");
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

    public PlayerData()
    {
        playerName = "NewPlayer";
        ownedItems = new string[0];
        equippedItems = new string[0];
        selectedClassId = "";

    }

    public PlayerData(string name, string[] items, string[] equipped)
    {
        playerName = name;
        ownedItems = items ?? new string[0];
        equippedItems = equipped ?? new string[0];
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
    
    public string ToJson()
    {
        return JsonUtility.ToJson(this, true);
    }

    public static PlayerData FromJson(string json)
    {
        return JsonUtility.FromJson<PlayerData>(json);
    }

    public void SaveToFile()
    {
        string json = ToJson();
        string path = Application.persistentDataPath + "/playerdata.json";
        System.IO.File.WriteAllText(path, json);
        Debug.Log($"Player data saved to: {path}");
    }

    public static PlayerData LoadFromFile()
    {
        string path = Application.persistentDataPath + "/playerdata.json";
        if (System.IO.File.Exists(path))
        {
            string json = System.IO.File.ReadAllText(path);
            PlayerData data = FromJson(json);
            
            // Ensure arrays are not null
            if (data.ownedItems == null)
                data.ownedItems = new string[0];
            if (data.equippedItems == null)
                data.equippedItems = new string[0];
                
            return data;
        }
        return new PlayerData();
    }
}
