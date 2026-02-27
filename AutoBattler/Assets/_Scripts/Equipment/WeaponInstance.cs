using UnityEngine;
using System.Collections.Generic;
using AutoBattlerCombat;

/// <summary>
/// Runtime weapon instance that integrates perfectly with the modular weapon effect system.
/// Handles cooldowns, hit tracking, and delegates special effects to ModularWeaponEffects.
/// </summary>
public class WeaponInstance : EquipmentInstance
{
    private CooldownHandler cooldownHandler;
    private int hitCount = 0;
    
    // Cache for modular weapon effects
    private ModularWeaponEffect[] modularEffects;
    
    public int AttackPower => itemData?.effectValue ?? 1;
    public new string DisplayName => itemData?.displayName ?? "Unknown Weapon";
    public int Cooldown => itemData?.cooldown ?? 1;
    public bool IsReady => cooldownHandler?.IsReady ?? true;
    public int RemainingCooldown => cooldownHandler?.RemainingCooldown ?? 0;
    public int HitCount => hitCount;
    public bool IsRanged => HasModularEffect(typeof(ProjectileModule));
    public bool IsAOE => HasModularEffect(typeof(WeaponDamageModule), module => 
        ((WeaponDamageModule)module).isAOE);
    
    public WeaponInstance(ItemData data, CombatActor owner) : base(data, owner)
    {
        cooldownHandler = new CooldownHandler(Cooldown);
        CacheModularEffects();
    }
    
    /// <summary>
    /// Cache modular weapon effects for performance
    /// </summary>
    private void CacheModularEffects()
    {
        if (itemData?.weaponEffects == null)
        {
            modularEffects = new ModularWeaponEffect[0];
            return;
        }
        
        var modularList = new List<ModularWeaponEffect>();
        foreach (var effect in itemData.weaponEffects)
        {
            if (effect is ModularWeaponEffect modular)
            {
                modularList.Add(modular);
            }
        }
        modularEffects = modularList.ToArray();
        
        Debug.Log($"[WeaponInstance] Cached {modularEffects.Length} modular effects for {DisplayName}");
    }
    
    /// <summary>
    /// Check if weapon has a specific type of modular effect
    /// </summary>
    private bool HasModularEffect(System.Type moduleType, System.Func<ModularWeaponModule, bool> condition = null)
    {
        foreach (var effect in modularEffects)
        {
            if (effect?.modules == null) continue;
            
            foreach (var module in effect.modules)
            {
                if (module != null && moduleType.IsAssignableFrom(module.GetType()))
                {
                    if (condition == null || condition(module))
                        return true;
                }
            }
        }
        return false;
    }
    
    /// <summary>
    /// Create a combat action for this weapon
    /// </summary>
    public CombatAction CreateCombatAction(CombatActor target)
    {
        if (!IsReady)
        {
            Debug.LogWarning($"[WeaponInstance] {ItemID} is not ready (cooldown: {RemainingCooldown:F1}s)");
            return null;
        }
        
        return new CombatAction(this, target);
    }
    
    #region CombatAction Integration Methods
    
    /// <summary>
    /// Called during the cast phase of combat action
    /// </summary>
    public void OnCast(CombatActor target)
    {
        Debug.Log($"[WeaponInstance] {DisplayName} casting on {target.actorName}");
        
        // Trigger cast-related events
        CombatEvents.TriggerCombatPhaseChanged(owner, CombatPhase.Casting);
        
        // Execute any immediate cast effects from modular system
        // Most effects will be handled in the main attack, but some may need immediate execution
        foreach (var effect in modularEffects)
        {
            if (effect != null)
            {
                // Check if this effect has any immediate cast modules (activationTime = 0)
                var immediateModules = System.Array.FindAll(effect.modules, 
                    m => m != null && m.activationTime <= 0.1f);
                
                if (immediateModules.Length > 0)
                {
                    Debug.Log($"[WeaponInstance] Executing {immediateModules.Length} immediate cast modules");
                }
            }
        }
    }
    
    /// <summary>
    /// Called during the hit phase of combat action - returns modified damage
    /// </summary>
    public int OnHit(CombatActor target, int baseDamage)
    {
        Debug.Log($"[WeaponInstance] {DisplayName} hitting {target.actorName} for {baseDamage} base damage");
        
        // Apply damage modifications from modular effects
        int modifiedDamage = ModifyDamage(target, baseDamage);
        
        // Execute modular weapon effects (this handles all the timing, animations, etc.)
        foreach (var effect in modularEffects)
        {
            if (effect != null)
            {
                effect.OnAttack(owner, target, this, true, modifiedDamage);
            }
        }
        
        return modifiedDamage;
    }
    
    /// <summary>
    /// Called during the completion phase of combat action
    /// </summary>
    public void OnComplete(CombatActor target, int damageDealt)
    {
        Debug.Log($"[WeaponInstance] {DisplayName} completing attack - {damageDealt} damage dealt");
        
        // Increment hit count for combo tracking
        hitCount++;
        
        // Start cooldown
        cooldownHandler.StartCooldown();
        
        // Trigger completion events
        CombatEvents.TriggerCombatPhaseChanged(owner, CombatPhase.Recovery);
        CombatEvents.TriggerCombatActionAnimationsComplete(owner, DisplayName);
        
        // Process any completion effects from modular system
        foreach (var effect in modularEffects)
        {
            if (effect != null)
            {
                effect.OnAttackComplete(owner, target, this, true, damageDealt);
            }
        }
        
        Debug.Log($"[WeaponInstance] {DisplayName} attack sequence complete. Hit count: {hitCount}");
    }
    
    #endregion
    
    /// <summary>
    /// Execute weapon attack with modular effects (alternative direct method)
    /// </summary>
    public void ExecuteAttack(CombatActor target)
    {
        if (!IsReady || target == null)
        {
            Debug.LogWarning($"[WeaponInstance] Cannot execute attack - weapon not ready or invalid target");
            return;
        }
        
        // Calculate base damage
        int baseDamage = AttackPower;
        
        // Apply damage modifications from modular effects
        int modifiedDamage = ModifyDamage(target, baseDamage);
        
        // Execute modular weapon effects
        foreach (var effect in modularEffects)
        {
            if (effect != null)
            {
                effect.OnAttack(owner, target, this, true, modifiedDamage);
            }
        }
        
        // Start cooldown
        cooldownHandler.StartCooldown();
        hitCount++;
        
        Debug.Log($"[WeaponInstance] {DisplayName} executed attack on {target.actorName} for {modifiedDamage} damage");
    }
    
    /// <summary>
    /// Modify damage using all modular effects
    /// </summary>
    public int ModifyDamage(CombatActor target, int baseDamage)
    {
        int modifiedDamage = baseDamage;
        
        foreach (var effect in modularEffects)
        {
            if (effect != null)
            {
                modifiedDamage = effect.ModifyDamage(owner, target, this, true, modifiedDamage);
            }
        }
        
        return modifiedDamage;
    }
    
    /// <summary>
    /// Check if this weapon handles damage application itself
    /// </summary>
    public bool HandlesDamage()
    {
        foreach (var effect in modularEffects)
        {
            if (effect != null && effect.HandlesDamage())
                return true;
        }
        return false;
    }
    
    /// <summary>
    /// Process turn for cooldown management
    /// </summary>
    public void ProcessTurn()
    {
        cooldownHandler?.ProcessTurn();
    }
    
    /// <summary>
    /// Reset hit count (for combo systems)
    /// </summary>
    public void ResetHitCount()
    {
        hitCount = 0;
    }
    
    /// <summary>
    /// Called when weapon is equipped
    /// </summary>
    public override void OnEquipped()
    {
        base.OnEquipped();
        cooldownHandler?.Reset();
        
        // Notify modular effects of equipment
        foreach (var effect in modularEffects)
        {
            if (effect != null)
            {
                effect.OnEquipped(cooldownHandler, true);
            }
        }
        
        Debug.Log($"[WeaponInstance] {DisplayName} equipped with {modularEffects.Length} modular effects");
    }
    
    /// <summary>
    /// Called when weapon is unequipped
    /// </summary>
    public override void OnUnequipped()
    {
        base.OnUnequipped();
        hitCount = 0;
        
        Debug.Log($"[WeaponInstance] {DisplayName} unequipped");
    }
    
    /// <summary>
    /// Get weapon statistics for UI display
    /// </summary>
    public WeaponStats GetWeaponStats()
    {
        return new WeaponStats
        {
            attackPower = AttackPower,
            cooldown = Cooldown,
            isRanged = IsRanged,
            isAOE = IsAOE,
            effectCount = modularEffects.Length,
            hitCount = HitCount
        };
    }
    
    /// <summary>
    /// Get detailed weapon information for tooltips
    /// </summary>
    public string GetDetailedInfo()
    {
        var info = $"{DisplayName}\n";
        info += $"Attack Power: {AttackPower}\n";
        info += $"Cooldown: {Cooldown}s\n";
        
        if (IsRanged) info += "Type: Ranged\n";
        if (IsAOE) info += "AOE: Yes\n";
        
        info += $"Effects: {modularEffects.Length} modules\n";
        
        if (modularEffects.Length > 0)
        {
            info += "\nModules:\n";
            foreach (var effect in modularEffects)
            {
                if (effect?.modules != null)
                {
                    foreach (var module in effect.modules)
                    {
                        if (module != null)
                        {
                            info += $"• {module.moduleName}\n";
                        }
                    }
                }
            }
        }
        
        return info;
    }
}

/// <summary>
/// Weapon statistics for UI display
/// </summary>
public struct WeaponStats
{
    public int attackPower;
    public int cooldown;
    public bool isRanged;
    public bool isAOE;
    public int effectCount;
    public int hitCount;
}