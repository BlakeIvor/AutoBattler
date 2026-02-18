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
}
