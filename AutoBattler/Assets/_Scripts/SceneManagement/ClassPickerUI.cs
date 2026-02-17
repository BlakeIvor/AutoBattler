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
        if (PlayerAccount.instance == null || PlayerAccount.instance.playerData == null)
        {
            Debug.LogWarning("PlayerAccount/playerData not ready, cannot save class selection.");
            return;
        }

        PlayerAccount.instance.playerData.selectedClassId =  classes[currentIndex].classId;
        PlayerAccount.instance.SavePlayerData();

        Debug.Log("Class saved. Loading next scene...");

        SceneManager.LoadScene("CharacterEquipment");  // scene name
    }



    



}
