using UnityEngine;

[CreateAssetMenu(menuName = "Game/Class Data", fileName = "NewClassData")]
public class ClassData : ScriptableObject
{
    [Header("Save Key (write to JSON)")]
    public string classId;        // 存档写这个，必须唯一

    [Header("UI")]
    public string displayName;    // UI显示名
    public Sprite icon;           // UI图标（可以先空）
    [TextArea(3, 8)]
    public string description;    // UI描述

    [Header("Starting Equipment")]
    [Tooltip("List of item IDs that the player starts with when selecting this class")]
    public string[] startingItemIDs;

    [Header("Starting Stats")]
    public int maxHealth = 100;
    public int speed = 10;
    public int strength = 5;
    public int intelligence = 5;
    public int focus = 5;
    public int dexterity = 5;
    public int bulk = 5;
}
