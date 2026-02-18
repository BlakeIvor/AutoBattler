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

        List<string> currentOwnedItems = new List<string>();
        
        // Preserve existing items if any
        if (PlayerAccount.Instance.playerData.ownedItems != null)
        {
            currentOwnedItems.AddRange(PlayerAccount.Instance.playerData.ownedItems);
        }

        // Add starting items (avoid duplicates)
        foreach (string itemID in startingItemIDs)
        {
            if (string.IsNullOrEmpty(itemID)) continue;

            if (!currentOwnedItems.Contains(itemID))
            {
                currentOwnedItems.Add(itemID);
                Debug.Log($"Added starting item: {itemID}");
            }
            else
            {
                Debug.Log($"Starting item already owned: {itemID}");
            }
        }

        // Update player data
        PlayerAccount.Instance.playerData.ownedItems = currentOwnedItems.ToArray();
        Debug.Log($"Total owned items after applying starting items: {currentOwnedItems.Count}");
    }



    



}
