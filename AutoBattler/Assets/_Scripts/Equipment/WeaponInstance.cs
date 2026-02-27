using UnityEngine;
using System.Collections.Generic;
using AutoBattlerCombat;

/// <summary>
/// Weapon instance with combat capabilities. Handles cooldowns, effects, and combat phases.
/// </summary>
public class WeaponInstance : EquipmentInstance
{
    private CooldownHandler cooldownHandler;
    private List<IWeaponEffect> weaponEffects = new List<IWeaponEffect>();
    private List<ICastEffect> castEffects = new List<ICastEffect>();
    private List<IHitEffect> hitEffects = new List<IHitEffect>();
    private List<ICompletionEffect> completionEffects = new List<ICompletionEffect>();
    private int hitCount = 0;
    
    public int AttackPower => itemData?.effectValue ?? 1;
    public int BaseCooldown => itemData?.cooldown ?? 1;
    public bool IsReady => cooldownHandler?.IsReady ?? true;
    public int RemainingCooldown => cooldownHandler?.RemainingCooldown ?? 0;
    public int HitCount => hitCount;
    
    public WeaponInstance(ItemData data, CombatActor owner) : base(data, owner)
    {
        cooldownHandler = new CooldownHandler(BaseCooldown);
    }
    
    protected override void InitializeEffects()
    {
        base.InitializeEffects();
        
        if (itemData?.weaponEffects != null)
        {
            foreach (var effectData in itemData.weaponEffects)
            {
                if (effectData != null)
                {
                    // Convert ScriptableObject effects to runtime effects
                    var runtimeEffect = EffectFactory.CreateRuntimeEffect(effectData, this);
                    if (runtimeEffect != null)
                    {
                        effects.Add(runtimeEffect);
                        
                        // Sort into specific effect types for performance
                        if (runtimeEffect is IWeaponEffect weaponEffect)
                            weaponEffects.Add(weaponEffect);
                        if (runtimeEffect is ICastEffect castEffect)
                            castEffects.Add(castEffect);
                        if (runtimeEffect is IHitEffect hitEffect)
                            hitEffects.Add(hitEffect);
                        if (runtimeEffect is ICompletionEffect completionEffect)
                            completionEffects.Add(completionEffect);
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// Begin weapon usage - returns a CombatAction that can be queued
    /// </summary>
    public CombatAction CreateCombatAction(CombatActor target)
    {
        if (!IsReady)
        {
            Debug.LogWarning($"[WeaponInstance] {ItemID} is not ready (cooldown: {RemainingCooldown})");
            return null;
        }
        
        return new CombatAction(this, target);
    }
    
    /// <summary>
    /// Execute cast phase - called when action begins
    /// </summary>
    public void OnCast(CombatActor target)
    {
        Debug.Log($"[WeaponInstance] {DisplayName} casting on {target.actorName}");
        foreach (var effect in castEffects)
            effect.OnCast(this, target);
    }
    
    /// <summary>
    /// Execute hit phase - called when damage is calculated and applied
    /// </summary>
    public int OnHit(CombatActor target, int baseDamage)
    {
        int modifiedDamage = baseDamage;
        
        // Apply weapon effect damage modifications
        foreach (var effect in weaponEffects)
            modifiedDamage = effect.ModifyDamage(this, target, modifiedDamage);
            
        // Apply hit effects
        foreach (var effect in hitEffects)
            modifiedDamage = effect.OnHit(this, target, modifiedDamage);
            
        return modifiedDamage;
    }
    
    /// <summary>
    /// Execute completion phase - called after all damage is applied
    /// </summary>
    public void OnComplete(CombatActor target, int damageDealt)
    {
        // Increment hit count
        hitCount++;
        
        // Execute completion effects
        foreach (var effect in completionEffects)
            effect.OnComplete(this, target, damageDealt);
            
        // Start cooldown
        cooldownHandler.StartCooldown();
    }
    
    /// <summary>
    /// Called each turn to decrement cooldown
    /// </summary>
    public void ProcessTurn()
    {
        cooldownHandler?.ProcessTurn();
    }
    
    /// <summary>
    /// Reset hit count for combo tracking
    /// </summary>
    public void ResetHitCount()
    {
        hitCount = 0;
    }
    
    /// <summary>
    /// Check if this weapon handles damage application
    /// </summary>
    public bool HandlesDamage()
    {
        return effects.Exists(e => e is IWeaponEffect || e is IHitEffect);
    }
    
    public override void OnEquipped()
    {
        base.OnEquipped();
        cooldownHandler?.Reset();
    }
}