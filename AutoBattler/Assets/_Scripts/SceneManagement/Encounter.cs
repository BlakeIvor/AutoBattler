using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using AutoBattlerCombat; // For LootTable, ExpRewardTable, ItemData, etc.

[System.Serializable]
public class EnemySpawnData
{
    public GameObject enemyPrefab;

    [Tooltip("Offset from the CombatManager spawnPoint on the XZ plane. X = left/right, Y = forward/back")]
    public Vector2 offset;
}

[System.Serializable]
public class EnemyWave
{
    public List<EnemySpawnData> enemies;
}

[CreateAssetMenu(fileName = "New Encounter", menuName = "ScriptableObjects/Encounter")]
public class Encounter : ScriptableObject
{
    [Header("Waves")]
    public List<EnemyWave> wavesList;
    
    [Header("Rewards - Item vs Experience")]
    [Range(-1f, 1f)]
    [Tooltip("Chance to award an item instead of experience (0 = always EXP, 1 = always Item). Set to -1 to use global default (30% EXP / 70% Item).")]
    public float itemRewardChanceOverride = -1f; // -1 = use global default from RewardManager
    
    [Header("Rewards - Loot Table & EXP Table")]
    [Tooltip("Loot table used to roll item rewards for this encounter")] 
    public LootTable lootTable;
    
    [Tooltip("Experience reward table used to roll EXP rewards for this encounter")] 
    public ExpRewardTable expRewardTable;
}