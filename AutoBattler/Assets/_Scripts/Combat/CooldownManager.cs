using UnityEngine;
using System;

/// <summary>
/// Enhanced CooldownManager with hit counting for weapon effects
/// </summary>
public class CooldownManager
{
    private int primaryCooldown = 0;
    private int secondaryCooldown = 0;
    private int primaryHitCount = 0;
    private int secondaryHitCount = 0;
    
    public int PrimaryCooldown => primaryCooldown;
    public int SecondaryCooldown => secondaryCooldown;
    
    public bool IsPrimaryReady => primaryCooldown <= 0;
    public bool IsSecondaryReady => secondaryCooldown <= 0;
    
    /// <summary>
    /// Check if any weapon is ready
    /// </summary>
    public bool IsAnyWeaponReady => IsPrimaryReady || IsSecondaryReady;
    
    /// <summary>
    /// Get hit count for combo tracking
    /// </summary>
    public int GetHitCount(bool usePrimary)
    {
        return usePrimary ? primaryHitCount : secondaryHitCount;
    }
    
    /// <summary>
    /// Increment hit count for combo tracking
    /// </summary>
    public void IncrementHitCount(bool usePrimary)
    {
        if (usePrimary)
            primaryHitCount++;
        else
            secondaryHitCount++;
    }
    
    /// <summary>
    /// Reset hit count for combo tracking
    /// </summary>
    public void ResetHitCount(bool usePrimary)
    {
        if (usePrimary)
            primaryHitCount = 0;
        else
            secondaryHitCount = 0;
    }
    
    /// <summary>
    /// Decrement cooldowns by one turn (called when a turn/interval completes)
    /// </summary>
    public void DecrementCooldowns()
    {
        if (primaryCooldown > 0)
        {
            primaryCooldown--;
            Debug.Log($"[CooldownManager] Primary cooldown reduced to {primaryCooldown} turns");
        }
        
        if (secondaryCooldown > 0)
        {
            secondaryCooldown--;
            Debug.Log($"[CooldownManager] Secondary cooldown reduced to {secondaryCooldown} turns");
        }
    }
    
    /// <summary>
    /// Set primary weapon on cooldown for specified number of turns
    /// </summary>
    public void SetPrimaryCooldown(float itemCooldownValue)
    {
        primaryCooldown = Mathf.RoundToInt(itemCooldownValue);
        Debug.Log($"[CooldownManager] Primary weapon on cooldown: {primaryCooldown} turns");
    }
    
    /// <summary>
    /// Set secondary weapon on cooldown for specified number of turns
    /// </summary>
    public void SetSecondaryCooldown(float itemCooldownValue)
    {
        secondaryCooldown = Mathf.RoundToInt(itemCooldownValue);
        Debug.Log($"[CooldownManager] Secondary weapon on cooldown: {secondaryCooldown} turns");
    }
    
    /// <summary>
    /// Reset all cooldowns and hit counts
    /// </summary>
    public void Reset()
    {
        primaryCooldown = 0;
        secondaryCooldown = 0;
        primaryHitCount = 0;
        secondaryHitCount = 0;
    }
}