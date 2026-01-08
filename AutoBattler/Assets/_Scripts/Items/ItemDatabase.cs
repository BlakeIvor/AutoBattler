using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// ScriptableObject that holds all item definitions. Single source of truth for items.
/// Replaces ItemTable MonoBehaviour.
/// </summary>
[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Inventory/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [Header("All Items")]
    public List<ItemData> items = new List<ItemData>();
    
    private Dictionary<string, ItemData> itemLookup;
    
    /// <summary>
    /// Initialize the lookup dictionary. Call this once at game start.
    /// </summary>
    public void Initialize()
    {
        itemLookup = new Dictionary<string, ItemData>();
        
        foreach (var item in items)
        {
            if (item == null) continue;
            
            if (string.IsNullOrEmpty(item.itemID))
            {
                Debug.LogError($"Item '{item.name}' has no itemID set!");
                continue;
            }
            
            if (itemLookup.ContainsKey(item.itemID))
            {
                Debug.LogError($"Duplicate itemID found: {item.itemID}");
                continue;
            }
            
            itemLookup.Add(item.itemID, item);
        }
        
        Debug.Log($"[ItemDatabase] Initialized with {itemLookup.Count} items.");
    }
    
    /// <summary>
    /// Get item definition by ID
    /// </summary>
    public ItemData GetItem(string itemID)
    {
        if (itemLookup == null)
        {
            Debug.LogError("[ItemDatabase] Not initialized! Call Initialize() first.");
            return null;
        }
        
        if (itemLookup.TryGetValue(itemID, out ItemData item))
        {
            return item;
        }
        
        Debug.LogWarning($"[ItemDatabase] Item not found: {itemID}");
        return null;
    }
    
    /// <summary>
    /// Get a random item from the database
    /// </summary>
    public ItemData GetRandomItem()
    {
        if (items.Count == 0) return null;
        return items[Random.Range(0, items.Count)];
    }
    
    /// <summary>
    /// Check if an item exists
    /// </summary>
    public bool HasItem(string itemID)
    {
        return itemLookup != null && itemLookup.ContainsKey(itemID);
    }
    
    public int Count => items.Count;
}
