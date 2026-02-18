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

        // Apply starting items for the selected class
        if (selectedClass.startingItemIDs != null && selectedClass.startingItemIDs.Length > 0)
        {
            Debug.Log($"Applying {selectedClass.startingItemIDs.Length} starting items for class: {selectedClass.displayName}");
            ApplyStartingItems(selectedClass.startingItemIDs);
        }
        else
        {
            Debug.Log($"No starting items configured for class: {selectedClass.displayName}");
        }

        PlayerAccount.Instance.SavePlayerData();

        Debug.Log("Class saved. Loading next scene...");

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
                Debug.Log($"Added starting item to inventory: {itemID}");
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
                Debug.Log($"Auto-equipped starting item: {itemData.displayName} in slot {equipSlot}");
            }
        }

        // Update player data
        PlayerAccount.Instance.playerData.ownedItems = currentOwnedItems.ToArray();
        PlayerAccount.Instance.playerData.equippedItems = currentEquippedItems.ToArray();
        
        Debug.Log($"Total owned items: {currentOwnedItems.Count}");
        Debug.Log($"Total equipped items: {currentEquippedItems.Count}");
        
        // Update PlayerEquipmentManager with the equipped items
        if (PlayerEquipmentManager.Instance != null)
        {
            PlayerEquipmentManager.Instance.LoadEquipmentData(currentEquippedItems.ToArray());
            Debug.Log("Starting items loaded into PlayerEquipmentManager");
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
