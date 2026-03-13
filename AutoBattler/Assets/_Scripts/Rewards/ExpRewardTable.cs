using UnityEngine;

/// <summary>
/// Experience reward configuration by rarity tier (1–5).
/// Each entry is a fraction (0–1) of EXP needed for the next level.
/// Used by RewardManager when giving EXP rewards.
/// </summary>
[CreateAssetMenu(fileName = "ExpRewardTable", menuName = "Rewards/EXP Reward Table")]
public class ExpRewardTable : ScriptableObject
{
    [Header("EXP Percent of Next Level by Rarity (1-5)")]
    [Tooltip("Rarity 1: percent (0-1) of EXP needed for next level")]
    public float r1Percent = 0.10f;

    [Tooltip("Rarity 2: percent (0-1) of EXP needed for next level")]
    public float r2Percent = 0.20f;

    [Tooltip("Rarity 3: percent (0-1) of EXP needed for next level")]
    public float r3Percent = 0.35f;

    [Tooltip("Rarity 4: percent (0-1) of EXP needed for next level")]
    public float r4Percent = 0.50f;

    [Tooltip("Rarity 5: percent (0-1) of EXP needed for next level")]
    public float r5Percent = 0.75f;

    /// <summary>
    /// Get the EXP percentage for the given rarity (1..5).
    /// </summary>
    public float GetPercentForRarity(int rarity)
    {
        switch (rarity)
        {
            case 1: return r1Percent;
            case 2: return r2Percent;
            case 3: return r3Percent;
            case 4: return r4Percent;
            case 5: return r5Percent;
            default: return r1Percent;
        }
    }
}