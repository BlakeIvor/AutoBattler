using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class PlayerEquipped : MonoBehaviour
{
    public static PlayerEquipped Instance;
    
    [Header("Equipped Items")]
    public ItemInstance helmet;
    public ItemInstance primary;
    public ItemInstance secondary;
    public ItemInstance armor;
    public ItemInstance boots;

    [Header("UI Elements")]
    public Image helmetImage;
    public Image primaryImage;
    public Image secondaryImage;
    public Image armorImage;
    public Image bootsImage;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public static bool EquipItem(ItemInstance item)
    {
        if (item == null || item.gameObject == null) return false;
        
        if(item.itemType == ItemTypes.Helmet)
        {
            Instance.helmet = item;
            Instance.helmetImage.sprite = item.GetComponent<Image>().sprite;
            Instance.helmetImage.enabled = true;
        }
        else if(item.itemType == ItemTypes.Primary)
        {
            Instance.primary = item;
            Instance.primaryImage.sprite = item.GetComponent<Image>().sprite;
            Instance.primaryImage.enabled = true;
        }
        else if(item.itemType == ItemTypes.Secondary)
        {
            Instance.secondary = item;
            Instance.secondaryImage.sprite = item.GetComponent<Image>().sprite;
            Instance.secondaryImage.enabled = true;
        }
        else if(item.itemType == ItemTypes.Armor)
        {
            Instance.armor = item;
            Instance.armorImage.sprite = item.GetComponent<Image>().sprite;
            Instance.armorImage.enabled = true;
        }
        else if(item.itemType == ItemTypes.Boots)
        {
            Instance.boots = item;
            Instance.bootsImage.sprite = item.GetComponent<Image>().sprite;
            Instance.bootsImage.enabled = true;
        }
        else
        {
            GlobalDebugger.Log("Cannot equip item of type: " + item.itemType.ToString());
            return false;
        }

        GlobalDebugger.Log("Equipped " + item.itemType.ToString());
        return true;
    }

    public static bool UnequipItem(ItemInstance item)
    {
        if (item == null) return false;
        
        if(item.itemType == ItemTypes.Helmet)
        {
            if(Instance.helmet == item)
            {
                Instance.helmet = null;
                Instance.helmetImage.sprite = null;
                Instance.helmetImage.enabled = false;
            }
        }
        else if(item.itemType == ItemTypes.Primary)
        {
            if(Instance.primary == item)
            {
                Instance.primary = null;
                Instance.primaryImage.sprite = null;
                Instance.primaryImage.enabled = false;
            }
        }
        else if(item.itemType == ItemTypes.Secondary)
        {
            if(Instance.secondary == item)
            {
                Instance.secondary = null;
                Instance.secondaryImage.sprite = null;
                Instance.secondaryImage.enabled = false;
            }
        }
        else if(item.itemType == ItemTypes.Armor)
        {
            if(Instance.armor == item)
            {
                Instance.armor = null;
                Instance.armorImage.sprite = null;
                Instance.armorImage.enabled = false;
            }
        }
        else if(item.itemType == ItemTypes.Boots)
        {
            if(Instance.boots == item)
            {
                Instance.boots = null;
                Instance.bootsImage.sprite = null;
                Instance.bootsImage.enabled = false;
            }
        }
        else
        {
            GlobalDebugger.Log("Cannot unequip item of type: " + item.itemType.ToString());
            return false;
        }

        GlobalDebugger.Log("Unequipped " + item.itemType.ToString());
        return true;
    }

    /// <summary>
    /// Get array of equipped item names for saving to PlayerData
    /// </summary>
    public static string[] GetEquippedItemNames()
    {
        List<string> equippedIDs = new List<string>();
        
        if (Instance.helmet != null)
        {
            string id = !string.IsNullOrEmpty(Instance.helmet.itemID) ? Instance.helmet.itemID : Instance.helmet.name;
            equippedIDs.Add($"Helmet:{id}");
        }
        if (Instance.primary != null)
        {
            string id = !string.IsNullOrEmpty(Instance.primary.itemID) ? Instance.primary.itemID : Instance.primary.name;
            equippedIDs.Add($"Primary:{id}");
        }
        if (Instance.secondary != null)
        {
            string id = !string.IsNullOrEmpty(Instance.secondary.itemID) ? Instance.secondary.itemID : Instance.secondary.name;
            equippedIDs.Add($"Secondary:{id}");
        }
        if (Instance.armor != null)
        {
            string id = !string.IsNullOrEmpty(Instance.armor.itemID) ? Instance.armor.itemID : Instance.armor.name;
            equippedIDs.Add($"Armor:{id}");
        }
        if (Instance.boots != null)
        {
            string id = !string.IsNullOrEmpty(Instance.boots.itemID) ? Instance.boots.itemID : Instance.boots.name;
            equippedIDs.Add($"Boots:{id}");
        }
            
        return equippedIDs.ToArray();
    }

    /// <summary>
    /// Load equipped items from PlayerData (item IDs or names)
    /// </summary>
    public static void LoadEquippedItems(string[] equippedItemIDs)
    {
        if (equippedItemIDs == null || ItemTable.instance == null)
            return;

        // Clear current equipment
        ClearAllEquipment();

        foreach (string itemEntry in equippedItemIDs)
        {
            if (string.IsNullOrEmpty(itemEntry))
                continue;

            string[] parts = itemEntry.Split(':');
            if (parts.Length != 2)
                continue;

            string slotType = parts[0];
            string itemID = parts[1];

            // Try to get by ID first
            ItemInstance itemPrefab = ItemTable.instance.GetItemByID(itemID);
            if (itemPrefab == null)
            {
                GlobalDebugger.Log($"Could not find item with ID: {itemID}");
                continue;
            }

            // Instantiate the item
            ItemInstance itemInstance = Object.Instantiate(itemPrefab);
            
            // Assign to the appropriate slot based on slot type
            if (slotType == "Helmet")
            {
                Instance.helmet = itemInstance;
                Instance.helmetImage.sprite = itemInstance.GetComponent<Image>().sprite;
                Instance.helmetImage.enabled = true;
            }
            else if (slotType == "Primary")
            {
                Instance.primary = itemInstance;
                Instance.primaryImage.sprite = itemInstance.GetComponent<Image>().sprite;
                Instance.primaryImage.enabled = true;
            }
            else if (slotType == "Secondary")
            {
                Instance.secondary = itemInstance;
                Instance.secondaryImage.sprite = itemInstance.GetComponent<Image>().sprite;
                Instance.secondaryImage.enabled = true;
            }
            else if (slotType == "Armor")
            {
                Instance.armor = itemInstance;
                Instance.armorImage.sprite = itemInstance.GetComponent<Image>().sprite;
                Instance.armorImage.enabled = true;
            }
            else if (slotType == "Boots")
            {
                Instance.boots = itemInstance;
                Instance.bootsImage.sprite = itemInstance.GetComponent<Image>().sprite;
                Instance.bootsImage.enabled = true;
            }

            GlobalDebugger.Log($"Loaded and equipped item: {slotType} - {itemID}");
        }
    }

    /// <summary>
    /// Clear all equipped items
    /// </summary>
    public static void ClearAllEquipment()
    {
        Instance.helmet = null;
        Instance.primary = null;
        Instance.secondary = null;
        Instance.armor = null;
        Instance.boots = null;

        Instance.helmetImage.sprite = null;
        Instance.helmetImage.enabled = false;
        Instance.primaryImage.sprite = null;
        Instance.primaryImage.enabled = false;
        Instance.secondaryImage.sprite = null;
        Instance.secondaryImage.enabled = false;
        Instance.armorImage.sprite = null;
        Instance.armorImage.enabled = false;
        Instance.bootsImage.sprite = null;
        Instance.bootsImage.enabled = false;
    }
}
