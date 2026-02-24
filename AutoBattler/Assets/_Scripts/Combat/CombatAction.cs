using UnityEngine;
using System;
using AutoBattlerCombat;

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
        if (weaponData?.weaponEffects != null)
        {
            foreach (CustomWeaponEffect effect in weaponData.weaponEffects)
            {
                baseDamage = effect.ModifyDamage(attacker, target, weaponData, usePrimaryWeapon, baseDamage);
            }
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

        bool hasDamageEffect = false;
        
        // Call weapon effect OnAttack for all effects
        if (weaponData?.weaponEffects != null)
        {
            foreach (CustomWeaponEffect effect in weaponData.weaponEffects)
            {
                effect.OnAttack(attacker, target, weaponData, usePrimaryWeapon, finalDamage);
                
                // Check if this effect handles damage (by checking if it has DoesDamage property or is a damage-dealing effect)
                if (effect.HandlesDamage())
                {
                    hasDamageEffect = true;
                }
            }
        }
        
        // If no weapon effects handle damage, apply standard damage
        if (!hasDamageEffect && finalDamage > 0)
        {
            int actualDamage = target.TakeDamage(finalDamage);
            Debug.Log($"[CombatAction] {target.actorName} took {actualDamage} damage (standard attack)!");
        }
        
        if (finalDamage <= 0)
        {
            Debug.Log("[CombatAction] Damage blocked (debug): target is player");
        }
        
        // Call weapon effect OnAttackComplete for all effects
        if (weaponData?.weaponEffects != null)
        {
            foreach(CustomWeaponEffect effect in weaponData.weaponEffects)
            {
                effect.OnAttackComplete(attacker, target, weaponData, usePrimaryWeapon, finalDamage);
            }
        }
        
        Debug.Log($"[DEBUG] target={target.actorName} isPlayer={target.isPlayer} isEnemy={target.isEnemy} dmg={damage}");
    }
}
