using UnityEngine;
using AutoBattlerCombat;

/// <summary>
/// Runtime implementation of ComboStrikeEffect
/// </summary>
public class RuntimeComboStrikeEffect : IWeaponEffect, ICompletionEffect
{
    private readonly ComboStrikeEffect data;
    private readonly EquipmentInstance equipment;
    
    public string EffectName => data.effectName;
    public string Description => data.description;
    
    public RuntimeComboStrikeEffect(ComboStrikeEffect data, EquipmentInstance equipment)
    {
        this.data = data;
        this.equipment = equipment;
    }
    
    public void OnEquipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeComboStrikeEffect] {EffectName} equipped");
    }
    
    public void OnUnequipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeComboStrikeEffect] {EffectName} unequipped");
    }
    
    public int ModifyDamage(WeaponInstance weapon, CombatActor target, int baseDamage)
    {
        // Check if this will be the combo hit
        if ((weapon.HitCount + 1) % data.hitsRequired == 0)
        {
            Debug.Log($"? COMBO STRIKE! {weapon.DisplayName} deals extra damage!");
            return Mathf.RoundToInt(baseDamage * data.comboMultiplier);
        }
        
        return baseDamage;
    }
    
    public void OnComplete(WeaponInstance weapon, CombatActor target, int damageDealt)
    {
        // Reset combo if we just triggered one and resetAfterCombo is true
        if (data.resetAfterCombo && weapon.HitCount % data.hitsRequired == 0)
        {
            weapon.ResetHitCount();
            Debug.Log($"{weapon.DisplayName} combo counter reset");
        }
    }
}