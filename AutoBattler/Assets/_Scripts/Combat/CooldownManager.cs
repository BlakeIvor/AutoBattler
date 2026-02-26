using UnityEngine;
using System;

/// <summary>
/// Modern cooldown management system that provides access to WeaponInstance cooldowns.
/// Removed all legacy compatibility code for cleaner architecture.
/// </summary>
public class CooldownManager
{
    private WeaponInstance primaryWeapon;
    private WeaponInstance secondaryWeapon;
    private CombatActor owner;
    
    public int PrimaryCooldown => primaryWeapon?.RemainingCooldown ?? 0;
    public int SecondaryCooldown => secondaryWeapon?.RemainingCooldown ?? 0;
    
    public bool IsPrimaryReady => primaryWeapon?.IsReady ?? false;
    public bool IsSecondaryReady => secondaryWeapon?.IsReady ?? false;
    
    public bool IsAnyWeaponReady => IsPrimaryReady || IsSecondaryReady;
    
    public CooldownManager(CombatActor owner)
    {
        this.owner = owner;
        RefreshWeaponReferences();
    }
    
    /// <summary>
    /// Refresh weapon references from the owner
    /// </summary>
    public void RefreshWeaponReferences()
    {
        if (owner != null)
        {
            primaryWeapon = owner.GetWeaponInstance(true);
            secondaryWeapon = owner.GetWeaponInstance(false);
        }
    }
    
    /// <summary>
    /// Get hit count for combo tracking
    /// </summary>
    public int GetHitCount(bool usePrimary)
    {
        var weapon = usePrimary ? primaryWeapon : secondaryWeapon;
        return weapon?.HitCount ?? 0;
    }
    
    /// <summary>
    /// Reset hit count for combo tracking
    /// </summary>
    public void ResetHitCount(bool usePrimary)
    {
        var weapon = usePrimary ? primaryWeapon : secondaryWeapon;
        weapon?.ResetHitCount();
    }
    
    /// <summary>
    /// Process turn for all weapons (decrement cooldowns)
    /// </summary>
    public void DecrementCooldowns()
    {
        primaryWeapon?.ProcessTurn();
        secondaryWeapon?.ProcessTurn();
    }
}