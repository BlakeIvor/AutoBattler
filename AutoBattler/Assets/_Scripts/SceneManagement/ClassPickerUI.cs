using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;


public class ClassPickerUI : MonoBehaviour
{
    [Header("Class Data")]
    public List<ClassData> classes;

    [Header("UI")]
    public Image classIcon;
    public TMP_Text classNameText;
    public TMP_Text classDescriptionText;
    public TMP_Text classStatsText;

    private int currentIndex = 0;

    void Start()
    {
        ShowCurrentClass();
    }

    void ShowCurrentClass()
    {
        if (classes == null || classes.Count == 0) return;

        ClassData data = classes[currentIndex];

        classNameText.text = data.displayName;
        classDescriptionText.text = data.description;
        if (classStatsText != null)
        {
            classStatsText.text =
                $"Health: {data.maxHealth}\n" +
                $"Speed: {data.speed}\n" +
                $"Strength: {data.strength}\n" +
                $"Intelligence: {data.intelligence}\n" +
                $"Focus: {data.focus}\n" +
                $"Dexterity: {data.dexterity}\n" +
                $"Bulk: {data.bulk}";
        }

        if (classIcon != null)
            classIcon.sprite = data.icon;
    }

    public void NextClass()
    {
        currentIndex = (currentIndex + 1) % classes.Count;
        ShowCurrentClass();
    }

    public void PrevClass()
    {
        currentIndex = (currentIndex - 1 + classes.Count) % classes.Count;
        ShowCurrentClass();
    }
    public ClassData GetCurrentClass()
    {
        if (classes == null || classes.Count == 0) return null;
        return classes[currentIndex];
    }

    public void ConfirmSelection()
    {
        if (PlayerAccount.Instance == null || PlayerAccount.Instance.playerData == null)
        {
            Debug.LogWarning("PlayerAccount/playerData not ready, cannot save class selection.");
            return;
        }

        ClassData selectedClass = classes[currentIndex];
        PlayerAccount.Instance.playerData.selectedClassId = selectedClass.classId;
        PlayerAccount.Instance.playerData.maxHealth = selectedClass.maxHealth;
        PlayerAccount.Instance.playerData.speed = selectedClass.speed;
        PlayerAccount.Instance.playerData.strength = selectedClass.strength;
        PlayerAccount.Instance.playerData.intelligence = selectedClass.intelligence;
        PlayerAccount.Instance.playerData.focus = selectedClass.focus;
        PlayerAccount.Instance.playerData.dexterity = selectedClass.dexterity;
        PlayerAccount.Instance.playerData.bulk = selectedClass.bulk;

        // Apply starting items for the selected class
        if (selectedClass.startingItemIDs != null && selectedClass.startingItemIDs.Length > 0)
        {
            ApplyStartingItems(selectedClass.startingItemIDs);
        }
        else
        {
            Debug.Log($"No starting items configured for class: {selectedClass.displayName}");
        }

        PlayerAccount.Instance.SavePlayerData();
        SceneManager.LoadScene("Menus");  // scene name
    }

    private void ApplyStartingItems(string[] startingItemIDs)
    {
        if (PlayerAccount.Instance?.playerData == null)
        {
            Debug.LogWarning("Cannot apply starting items - PlayerData not available");
            return;
        }

        if (GameManager.Instance?.itemDatabase == null)
        {
            Debug.LogWarning("Cannot apply starting items - ItemDatabase not available");
            return;
        }

        List<string> currentOwnedItems = new List<string>();
        List<string> currentEquippedItems = new List<string>();
        
        // Preserve existing items if any
        if (PlayerAccount.Instance.playerData.ownedItems != null)
        {
            currentOwnedItems.AddRange(PlayerAccount.Instance.playerData.ownedItems);
        }
        
        if (PlayerAccount.Instance.playerData.equippedItems != null)
        {
            currentEquippedItems.AddRange(PlayerAccount.Instance.playerData.equippedItems);
        }

        // Process each starting item
        foreach (string itemID in startingItemIDs)
        {
            if (string.IsNullOrEmpty(itemID)) continue;

            // Get the item data from database
            ItemData itemData = GameManager.Instance.itemDatabase.GetItem(itemID);
            if (itemData == null)
            {
                Debug.LogWarning($"Starting item not found in database: {itemID}");
                continue;
            }

            // Add to owned items if not already owned
            if (!currentOwnedItems.Contains(itemID))
            {
                //currentOwnedItems.Add(itemID);
            }
            else
            {
                Debug.Log($"Starting item already owned: {itemID}");
            }

            // Equip the item based on its type
            string equipSlot = GetEquipSlotForItemType(itemData.itemType);
            if (!string.IsNullOrEmpty(equipSlot))
            {
                // Remove any existing item in this slot
                currentEquippedItems.RemoveAll(e => e.StartsWith(equipSlot + ":"));
                
                // Add the new item to equipped items
                string equippedEntry = $"{equipSlot}:{itemID}";
                currentEquippedItems.Add(equippedEntry);
            }
        }

        // Update player data
        PlayerAccount.Instance.playerData.ownedItems = currentOwnedItems.ToArray();
        PlayerAccount.Instance.playerData.equippedItems = currentEquippedItems.ToArray();
        
        // Update PlayerEquipmentManager with the equipped items
        if (PlayerEquipmentManager.Instance != null)
        {
            PlayerEquipmentManager.Instance.LoadEquipmentData(currentEquippedItems.ToArray());
        }
        else
        {
            Debug.LogWarning("PlayerEquipmentManager.Instance not available - equipment will be loaded on next scene");
        }
    }

    /// <summary>
    /// Get the equipment slot name for an item type
    /// </summary>
    private string GetEquipSlotForItemType(ItemTypes itemType)
    {
        switch (itemType)
        {
            case ItemTypes.Helmet:
                return "Helmet";
            case ItemTypes.Primary:
                return "Primary";
            case ItemTypes.Secondary:
                return "Secondary";
            case ItemTypes.Armor:
                return "Armor";
            case ItemTypes.Boots:
                return "Boots";
            default:
                Debug.Log("Could not equip item.");
                return null; // Item can't be equipped
        }
    }
}
