using UnityEngine;
using System;

/// <summary>
/// Represents a combat action (attack) from one actor to another
/// </summary>
public class CombatAction
{
    public CombatActor attacker;
    public CombatActor target;
    public bool usePrimaryWeapon;
    public int damage;
    public float cooldown;
    
    public CombatAction(CombatActor attacker, CombatActor target, bool usePrimaryWeapon)
    {
        this.attacker = attacker;
        this.target = target;
        this.usePrimaryWeapon = usePrimaryWeapon;
        this.cooldown = attacker.GetWeaponCooldown(usePrimaryWeapon);
        
        // Calculate damage
        CalculateDamage();
    }
    
    /// <summary>
    /// Calculate damage based on attacker's weapon and target's defense
    /// </summary>
    private void CalculateDamage()
    {
        // Get base attack power from weapon
        int attackPower = attacker.GetAttackPower(usePrimaryWeapon);
        
        // Get target's defense
        int defense = target.GetDefense();
        
        // Calculate base damage (minimum 1)
        int baseDamage = Mathf.Max(1, attackPower - defense);
        
        // Apply weapon effect damage modifications
        ItemData weaponData = attacker.GetEquippedItem(usePrimaryWeapon ? ItemTypes.Primary : ItemTypes.Secondary);
        if (weaponData?.weaponEffect != null)
        {
            baseDamage = weaponData.weaponEffect.ModifyDamage(attacker, target, weaponData, usePrimaryWeapon, baseDamage);
        }
        
        damage = baseDamage;
    }
    
    /// <summary>
    /// Execute the combat action with weapon effects
    /// </summary>
    public void Execute()
    {
        if (!target.IsAlive)
        {
            Debug.LogWarning($"[CombatAction] Target {target.actorName} is already dead!");
            return;
        }
        
        // Get weapon data for effects
        ItemData weaponData = attacker.GetEquippedItem(usePrimaryWeapon ? ItemTypes.Primary : ItemTypes.Secondary);
        
        // Apply damage
        int finalDamage = damage;
        if (target.isPlayer) finalDamage = 0; // Your existing debug logic
        
        // Call weapon effect OnAttack (for visual effects, multiple hits, etc.)
        if (weaponData?.weaponEffect != null)
        {
            weaponData.weaponEffect.OnAttack(attacker, target, weaponData, usePrimaryWeapon, finalDamage);
        }
        else
        {
            // Standard single attack if no special effect
            int actualDamage = target.TakeDamage(finalDamage);
            if (finalDamage > 0)
            {
                Debug.Log($"[CombatAction] {target.actorName} took {actualDamage} damage!");
            }
        }
        
        if (finalDamage <= 0)
        {
            Debug.Log("[CombatAction] Damage blocked (debug): target is player");
            return;
        }
        
        // Call weapon effect OnAttackComplete (for state updates, hit counting, etc.)
        if (weaponData?.weaponEffect != null)
        {
            weaponData.weaponEffect.OnAttackComplete(attacker, target, weaponData, usePrimaryWeapon, finalDamage);
        }
        
        Debug.Log($"[DEBUG] target={target.actorName} isPlayer={target.isPlayer} isEnemy={target.isEnemy} dmg={damage}");
    }
}
