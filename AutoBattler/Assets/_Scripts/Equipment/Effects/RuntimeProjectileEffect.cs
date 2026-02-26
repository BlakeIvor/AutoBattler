using UnityEngine;
using AutoBattlerCombat;

/// <summary>
/// Runtime implementation of ProjectileEffect
/// </summary>
public class RuntimeProjectileEffect : ICastEffect
{
    private readonly ProjectileEffect data;
    private readonly EquipmentInstance equipment;
    
    public string EffectName => data?.effectName ?? "Projectile Effect";
    public string Description => data?.description ?? "Launches a projectile";
    
    public RuntimeProjectileEffect(ProjectileEffect data, EquipmentInstance equipment)
    {
        this.data = data;
        this.equipment = equipment;
    }
    
    public void OnEquipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeProjectileEffect] {EffectName} equipped");
    }
    
    public void OnUnequipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeProjectileEffect] {EffectName} unequipped");
    }
    
    public void OnCast(WeaponInstance weapon, CombatActor target)
    {
        Debug.Log($"[RuntimeProjectileEffect] Firing projectile from {weapon.DisplayName}");
        // TODO: Implement projectile firing logic
    }
}