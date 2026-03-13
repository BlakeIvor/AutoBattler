using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loot table grouped by rarity tiers (1–5) with configurable weights per rarity.
/// Used by Encounter/RewardManager to roll item rewards.
/// </summary>
[System.Serializable]
public class RarityWeights
{
    [Tooltip("Chance out of 100 for Common (R1)")] public float r1 = 45f;
    [Tooltip("Chance out of 100 for Uncommon (R2)")] public float r2 = 25f;
    [Tooltip("Chance out of 100 for Rare (R3)")] public float r3 = 15f;
    [Tooltip("Chance out of 100 for Epic (R4)")] public float r4 = 10f;
    [Tooltip("Chance out of 100 for Legendary (R5)")] public float r5 = 5f;
}

[CreateAssetMenu(fileName = "LootTable", menuName = "Rewards/Loot Table")]
public class LootTable : ScriptableObject
{
    [Header("Loot Lists by Rarity (1-5)")]
    public List<ItemData> rarity1Common   = new List<ItemData>();
    public List<ItemData> rarity2Uncommon = new List<ItemData>();
    public List<ItemData> rarity3Rare     = new List<ItemData>();
    public List<ItemData> rarity4Epic     = new List<ItemData>();
    public List<ItemData> rarity5Legendary= new List<ItemData>();

    [Header("Rarity Weights:\n[Sum is normalized, does not need to add to 100]")]
    public RarityWeights rarityWeights = new RarityWeights();

    /// <summary>
    /// Roll a rarity index 1..5 based on configured weights.
    /// </summary>
    public int RollRarity()
    {
        float[] weights = { rarityWeights.r1, rarityWeights.r2, rarityWeights.r3, rarityWeights.r4, rarityWeights.r5 };
        float total = 0f;
        for (int i = 0; i < weights.Length; i++)
            total += weights[i];

        if (total <= 0f)
            return 1;

        float roll = Random.Range(0f, total);
        float cumulative = 0f;

        for (int i = 0; i < weights.Length; i++)
        {
            cumulative += weights[i];
            if (roll <= cumulative)
                return i + 1; // rarity is 1-based
        }

        return 1;
    }

    /// <summary>
    /// Get a random ItemData from the list for the given rarity (1..5).
    /// Returns null if that rarity has no items.
    /// </summary>
    public ItemData GetRandomItemForRarity(int rarity)
    {
        List<ItemData> list = null;
        switch (rarity)
        {
            case 1: list = rarity1Common;    break;
            case 2: list = rarity2Uncommon;  break;
            case 3: list = rarity3Rare;      break;
            case 4: list = rarity4Epic;      break;
            case 5: list = rarity5Legendary; break;
        }

        if (list == null || list.Count == 0)
            return null;

        int index = Random.Range(0, list.Count);
        return list[index];
    }
}