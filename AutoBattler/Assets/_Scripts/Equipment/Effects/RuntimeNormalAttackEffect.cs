using UnityEngine;
using AutoBattlerCombat;

/// <summary>
/// Runtime implementation of NormalAttackEffect
/// </summary>
public class RuntimeNormalAttackEffect : IWeaponEffect, IHitEffect
{
    private readonly NormalAttackEffect data;
    private readonly EquipmentInstance equipment;
    
    public string EffectName => data.effectName;
    public string Description => data.description;
    
    public RuntimeNormalAttackEffect(NormalAttackEffect data, EquipmentInstance equipment)
    {
        this.data = data;
        this.equipment = equipment;
    }
    
    public void OnEquipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeNormalAttackEffect] {EffectName} equipped");
    }
    
    public void OnUnequipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeNormalAttackEffect] {EffectName} unequipped");
    }
    
    public int ModifyDamage(WeaponInstance weapon, CombatActor target, int baseDamage)
    {
        // Apply multiplier and bonus damage
        int modifiedDamage = Mathf.RoundToInt(baseDamage * data.damageMultiplier) + data.bonusDamage;
        return Mathf.Max(1, modifiedDamage); // Minimum 1 damage
    }
    
    public int OnHit(WeaponInstance weapon, CombatActor target, int damage)
    {
        // Apply the damage
        int actualDamage = target.TakeDamage(damage);
        
        if (actualDamage > 0)
        {
            Debug.Log($"[{EffectName}] {target.actorName} takes {actualDamage} damage from {weapon.DisplayName}!");
        }
        else
        {
            Debug.Log($"[{EffectName}] Attack was blocked or target immune!");
        }
        
        return damage; // Return original damage for other effects
    }
}