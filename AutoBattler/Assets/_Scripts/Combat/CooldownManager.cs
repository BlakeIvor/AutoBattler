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
    
    // Events for cooldown state changes
    public event Action OnCooldownsChanged;
    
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
    /// This should be called whenever equipment changes
    /// </summary>
    public void RefreshWeaponReferences()
    {
        if (owner != null)
        {
            var previousPrimaryReady = IsPrimaryReady;
            var previousSecondaryReady = IsSecondaryReady;
            
            primaryWeapon = owner.GetWeaponInstance(true);
            secondaryWeapon = owner.GetWeaponInstance(false);
            
            // Notify if readiness states changed
            if (previousPrimaryReady != IsPrimaryReady || previousSecondaryReady != IsSecondaryReady)
            {
                OnCooldownsChanged?.Invoke();
            }
            
            Debug.Log($"[CooldownManager] Refreshed weapon references for {owner.actorName} - Primary: {primaryWeapon?.DisplayName ?? "None"}, Secondary: {secondaryWeapon?.DisplayName ?? "None"}");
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
    /// This is called by CombatActor.ProcessTurn() during combat turns
    /// </summary>
    public void DecrementCooldowns()
    {
        var previousPrimaryReady = IsPrimaryReady;
        var previousSecondaryReady = IsSecondaryReady;
        
        primaryWeapon?.ProcessTurn();
        secondaryWeapon?.ProcessTurn();
        
        // Notify if any weapon became ready
        if (!previousPrimaryReady && IsPrimaryReady || !previousSecondaryReady && IsSecondaryReady)
        {
            OnCooldownsChanged?.Invoke();
            Debug.Log($"[CooldownManager] Weapon became ready for {owner?.actorName}");
        }
    }
    
    /// <summary>
    /// Get weapon instance directly (useful for advanced operations)
    /// </summary>
    public WeaponInstance GetWeaponInstance(bool usePrimary)
    {
        return usePrimary ? primaryWeapon : secondaryWeapon;
    }
    
    /// <summary>
    /// Check if a specific weapon can be used
    /// </summary>
    public bool CanUseWeapon(bool usePrimary)
    {
        var weapon = usePrimary ? primaryWeapon : secondaryWeapon;
        return weapon != null && weapon.IsReady;
    }
    
    /// <summary>
    /// Get cooldown information for UI display
    /// </summary>
    public string GetCooldownText(bool usePrimary)
    {
        var weapon = usePrimary ? primaryWeapon : secondaryWeapon;
        
        if (weapon == null)
            return "NO WEAPON";
        
        if (weapon.IsReady)
            return "READY";
        
        int remaining = weapon.RemainingCooldown;
        string turnText = remaining == 1 ? "turn" : "turns";
        return $"{remaining} {turnText}";
    }
    
    /// <summary>
    /// Get all cooldown information for debugging
    /// </summary>
    public string GetDebugInfo()
    {
        var info = $"[CooldownManager] {owner?.actorName ?? "Unknown"}:\n";
        
        if (primaryWeapon != null)
        {
            info += $"  Primary: {primaryWeapon.DisplayName} - {GetCooldownText(true)}\n";
        }
        else
        {
            info += "  Primary: None\n";
        }
        
        if (secondaryWeapon != null)
        {
            info += $"  Secondary: {secondaryWeapon.DisplayName} - {GetCooldownText(false)}\n";
        }
        else
        {
            info += "  Secondary: None\n";
        }
        
        return info;
    }
}