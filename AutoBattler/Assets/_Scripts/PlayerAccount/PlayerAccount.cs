using System;
using UnityEngine;

public class PlayerAccount : MonoBehaviour
{
    static public PlayerAccount instance;
    public bool isOnline = false;
    public PlayerData playerData;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        DontDestroyOnLoad(this.gameObject);
        instance = this;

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
                GlobalDebugger.Log("Loaded Player Data: " + playerData.ToString());
            }
            catch(Exception e)
            {
                GlobalDebugger.Log("Failed to load player data: " + e.Message);
                GlobalDebugger.Log("Creating new player data.");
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
            GlobalDebugger.Log("Player data saved.");
        }
    }

    /// <summary>
    /// Update PlayerData with current inventory and equipped items, then save
    /// </summary>
    public void SaveInventoryAndEquipment(InventoryHolder inventoryHolder)
    {
        if (playerData == null)
        {
            GlobalDebugger.Log("PlayerData is null, cannot save.");
            return;
        }

        // Get current inventory items
        if (inventoryHolder != null)
        {
            playerData.ownedItems = inventoryHolder.GetOwnedItemNames();
            GlobalDebugger.Log($"Saved {playerData.ownedItems.Length} owned items.");
        }
        else
        {
            GlobalDebugger.Log("InventoryHolder is null, owned items not saved.");
        }

        // Get current equipped items
        if (PlayerEquipped.Instance != null)
        {
            playerData.equippedItems = PlayerEquipped.GetEquippedItemNames();
            GlobalDebugger.Log($"Saved {playerData.equippedItems.Length} equipped items.");
        }
        else
        {
            GlobalDebugger.Log("PlayerEquipped.Instance is null, equipped items not saved.");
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
            GlobalDebugger.Log("PlayerData is null, cannot load.");
            return;
        }

        // Load owned items into inventory
        if (inventoryHolder != null && playerData.ownedItems != null)
        {
            inventoryHolder.LoadOwnedItems(playerData.ownedItems);
            GlobalDebugger.Log($"Loaded {playerData.ownedItems.Length} owned items.");
        }
        else
        {
            GlobalDebugger.Log("Could not load owned items.");
        }

        // Load equipped items
        if (PlayerEquipped.Instance != null && playerData.equippedItems != null)
        {
            PlayerEquipped.LoadEquippedItems(playerData.equippedItems);
            GlobalDebugger.Log($"Loaded {playerData.equippedItems.Length} equipped items.");
            
            // Update CharacterVisual components
            UpdateCharacterVisuals();
        }
        else
        {
            GlobalDebugger.Log("Could not load equipped items.");
        }
    }
    
    /// <summary>
    /// Update all CharacterVisual components in the scene
    /// </summary>
    private void UpdateCharacterVisuals()
    {
        var characterVisuals = FindObjectsOfType<CharacterVisual>();
        foreach (var visual in characterVisuals)
        {
            visual.UpdateAllVisuals();
        }
        GlobalDebugger.Log($"Updated {characterVisuals.Length} CharacterVisual components.");
    }
}

[System.Serializable]
public class PlayerData
{
    [Header("Player Information")]
    public string playerName;

    [Header("Progression")]
    public int playerLevel;
    public int experiencePoints;

    [Header("Inventory")]
    public string[] ownedItems;
    public string[] equippedItems;

    public PlayerData()
    {
        playerName = "NewPlayer";
        playerLevel = 1;
        experiencePoints = 0;
        ownedItems = new string[0];
        equippedItems = new string[0];
    }

    public PlayerData(string name, int level, int xp, string[] items, string[] equipped)
    {
        playerName = name;
        playerLevel = level;
        experiencePoints = xp;
        ownedItems = items ?? new string[0];
        equippedItems = equipped ?? new string[0];
    }

    public override string ToString()
    {
        string ownedItemsStr = ownedItems != null ? string.Join(", ", ownedItems) : "";
        string equippedItemsStr = equippedItems != null ? string.Join(", ", equippedItems) : "";
        return $"PlayerData(Name: {playerName}, Level: {playerLevel}, XP: {experiencePoints}, Inventory: [{ownedItemsStr}], Equipped Items: [{equippedItemsStr}])";
    }
    
    public bool OverwriteData(string name, int level, int xp, string[] items, string[] equippedItemsList)
    {
        playerName = name;
        playerLevel = level;
        experiencePoints = xp;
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
        GlobalDebugger.Log($"Player data saved to: {path}");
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
