using UnityEngine;
using System.Collections.Generic;
using AutoBattlerCombat;

/// <summary>
/// Armor instance with defensive capabilities and reactive effects like thorns
/// </summary>
public class ArmorInstance : EquipmentInstance
{
    private List<IDefensiveEffect> defensiveEffects = new List<IDefensiveEffect>();
    private List<IReactiveEffect> reactiveEffects = new List<IReactiveEffect>();
    
    public int DefenseValue => itemData?.effectValue ?? 0;
    
    public ArmorInstance(ItemData data, CombatActor owner) : base(data, owner)
    {
    }
    
    protected override void InitializeEffects()
    {
        base.InitializeEffects();
        
        // Initialize armor-specific effects
        if (itemData?.weaponEffects != null) // Reuse effect system for armor
        {
            foreach (var effectData in itemData.weaponEffects)
            {
                if (effectData != null)
                {
                    var runtimeEffect = EffectFactory.CreateRuntimeEffect(effectData, this);
                    if (runtimeEffect != null)
                    {
                        effects.Add(runtimeEffect);
                        
                        if (runtimeEffect is IDefensiveEffect defensiveEffect)
                            defensiveEffects.Add(defensiveEffect);
                        if (runtimeEffect is IReactiveEffect reactiveEffect)
                            reactiveEffects.Add(reactiveEffect);
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// Process incoming damage and apply defensive modifications
    /// </summary>
    public int ProcessIncomingDamage(CombatActor attacker, int incomingDamage)
    {
        int modifiedDamage = incomingDamage;
        
        // Apply defensive effects
        foreach (var effect in defensiveEffects)
            modifiedDamage = effect.ModifyIncomingDamage(this, attacker, modifiedDamage);
            
        return modifiedDamage;
    }
    
    /// <summary>
    /// Handle reactive effects when taking damage (like thorns)
    /// </summary>
    public void OnDamageReceived(CombatActor attacker, int damageReceived)
    {
        foreach (var effect in reactiveEffects)
            effect.OnDamageReceived(this, attacker, damageReceived);
    }
}