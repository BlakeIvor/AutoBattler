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
            if (item != null && !itemDictionary.ContainsKey(item.name))
            {
                itemDictionary.Add(item.name, item);
            }
        }
    }
    public int GetItemCount()
    {
        return itemDictionary.Count;
    }

    public int GetItemIndex(ItemInstance item)
    {
        for (int i = 0; i < GetItemCount(); i++)
        {
            if (itemDictionary.ElementAt(i).Value == item)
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

    public ItemInstance GetItemByName(string itemName)
    {
        if (itemDictionary.TryGetValue(itemName, out ItemInstance item))
        {
            return item;
        }
        return null; // Item not found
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
