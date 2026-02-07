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
        
        // Calculate final damage (minimum 1)
        damage = Mathf.Max(1, attackPower - defense);
        
        GlobalDebugger.Log($"[CombatAction] {attacker.actorName} attacking {target.actorName}");
        GlobalDebugger.Log($"[CombatAction] Attack: {attackPower}, Defense: {defense}, Final Damage: {damage}");
    }
    
    /// <summary>
    /// Execute the combat action
    /// </summary>
    public void Execute()
    {
        GlobalDebugger.Log($"[CombatAction] Executing: {attacker.actorName} -> {target.actorName}");
        
        if (!target.IsAlive)
        {
            GlobalDebugger.Log($"[CombatAction] Target {target.actorName} is already dead!");
            return;
        }
        
        // Apply damage
        int finalDamage = damage;

        // 如果目标是玩家，就不掉血（调试用）
        if (target.isPlayer) finalDamage = 0;

        int actualDamage = target.TakeDamage(finalDamage);
        if (finalDamage <= 0)
            {
                GlobalDebugger.Log("[CombatAction] Damage blocked (debug): target is player");
                return;
            }
        
        int actualdamage = target.TakeDamage(finalDamage);
                
        GlobalDebugger.Log($"[CombatAction] {target.actorName} took {actualDamage} damage!");
        GlobalDebugger.Log($"[DEBUG] target={target.actorName} isPlayer={target.isPlayer} isEnemy={target.isEnemy} dmg={damage}");

    }
}

/// <summary>
/// Manages cooldowns for an actor's abilities
/// </summary>
public class CooldownManager
{
    private float primaryCooldown = 0f;
    private float secondaryCooldown = 0f;
    
    public float PrimaryCooldown => primaryCooldown;
    public float SecondaryCooldown => secondaryCooldown;
    
    public bool IsPrimaryReady => primaryCooldown <= 0f;
    public bool IsSecondaryReady => secondaryCooldown <= 0f;
    
    /// <summary>
    /// Check if any weapon is ready
    /// </summary>
    public bool IsAnyWeaponReady => IsPrimaryReady || IsSecondaryReady;
    
    /// <summary>
    /// Update cooldowns based on delta time (for independent timer system)
    /// </summary>
    public void Update(float deltaTime)
    {
        if (primaryCooldown > 0)
        {
            primaryCooldown -= deltaTime;
            if (primaryCooldown < 0) primaryCooldown = 0;
        }
        
        if (secondaryCooldown > 0)
        {
            secondaryCooldown -= deltaTime;
            if (secondaryCooldown < 0) secondaryCooldown = 0;
        }
    }
    
    /// <summary>
    /// Set primary weapon on cooldown
    /// </summary>
    public void SetPrimaryCooldown(float duration)
    {
        primaryCooldown = duration;
        GlobalDebugger.Log($"[CooldownManager] Primary weapon on cooldown: {duration}s");
    }
    
    /// <summary>
    /// Set secondary weapon on cooldown
    /// </summary>
    public void SetSecondaryCooldown(float duration)
    {
        secondaryCooldown = duration;
        GlobalDebugger.Log($"[CooldownManager] Secondary weapon on cooldown: {duration}s");
    }
    
    /// <summary>
    /// Reset all cooldowns
    /// </summary>
    public void Reset()
    {
        primaryCooldown = 0f;
        secondaryCooldown = 0f;
    }
}
