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