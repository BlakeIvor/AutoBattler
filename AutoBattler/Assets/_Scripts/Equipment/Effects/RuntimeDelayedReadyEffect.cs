using UnityEngine;
using AutoBattlerCombat;

/// <summary>
/// Runtime implementation of DelayedReadyEffect
/// </summary>
public class RuntimeDelayedReadyEffect : IEquipmentEffect
{
    private readonly DelayedReadyEffect data;
    private readonly EquipmentInstance equipment;
    
    public string EffectName => data?.effectName ?? "Delayed Ready Effect";
    public string Description => data?.description ?? "Weapon starts with cooldown";
    
    public RuntimeDelayedReadyEffect(DelayedReadyEffect data, EquipmentInstance equipment)
    {
        this.data = data;
        this.equipment = equipment;
    }
    
    public void OnEquipped(EquipmentInstance equipment)
    {
        if (equipment is WeaponInstance weapon && data != null)
        {
            // Apply initial cooldown by modifying the weapon's cooldown handler
            for (int i = 0; i < data.initialCooldown; i++)
            {
                weapon.ProcessTurn(); // Process turns to apply initial cooldown
            }
            
            Debug.Log($"[RuntimeDelayedReadyEffect] {EffectName} applied {data.initialCooldown} turn initial cooldown");
        }
    }
    
    public void OnUnequipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeDelayedReadyEffect] {EffectName} unequipped");
    }
}