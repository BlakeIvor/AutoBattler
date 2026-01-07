using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class ItemTable : MonoBehaviour
{
    public static ItemTable instance;
    public ItemInstance[] items;
    private Dictionary<string, ItemInstance> itemDictionary;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeItemDictionary();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeItemDictionary()
    {
        itemDictionary = new Dictionary<string, ItemInstance>();
        foreach (var item in items)
        {
            if (item != null)
            {
                // Use itemID if available, otherwise fall back to GameObject name
                string key = !string.IsNullOrEmpty(item.itemID) ? item.itemID : item.name;
                
                if (!itemDictionary.ContainsKey(key))
                {
                    itemDictionary.Add(key, item);
                }
                else
                {
                    Debug.LogWarning($"Duplicate item ID found: {key}. Skipping duplicate.");
                }
            }
        }
        
        GlobalDebugger.Log($"ItemTable initialized with {itemDictionary.Count} items.");
    }
    
    public int GetItemCount()
    {
        return itemDictionary.Count;
    }

    public int GetItemIndex(ItemInstance item)
    {
        string itemKey = !string.IsNullOrEmpty(item.itemID) ? item.itemID : item.name;
        
        for (int i = 0; i < GetItemCount(); i++)
        {
            var entry = itemDictionary.ElementAt(i);
            if (entry.Key == itemKey)
            {
                return i;
            }
        }
        return -1; // Item not found
    }

    public ItemInstance GetItemByIndex(int index)
    {
        if (index < 0 || index >= GetItemCount())
        {
            return null; // Index out of range
        }
        return itemDictionary.ElementAt(index).Value;
    }

    /// <summary>
    /// Get item by name or ID (searches both for backwards compatibility)
    /// </summary>
    public ItemInstance GetItemByName(string itemName)
    {
        if (itemDictionary.TryGetValue(itemName, out ItemInstance item))
        {
            return item;
        }
        return null; // Item not found
    }

    /// <summary>
    /// Get item by its unique ID
    /// </summary>
    public ItemInstance GetItemByID(string itemID)
    {
        if (string.IsNullOrEmpty(itemID))
            return null;
            
        if (itemDictionary.TryGetValue(itemID, out ItemInstance item))
        {
            return item;
        }
        
        GlobalDebugger.Log($"Could not find item with ID: {itemID}");
        return null;
    }

    public ItemInstance GetRandomItem()
    {
        if (GetItemCount() == 0)
        {
            return null; // No items available
        }
        int randomIndex = Random.Range(0, GetItemCount());
        return GetItemByIndex(randomIndex);
    }
}
