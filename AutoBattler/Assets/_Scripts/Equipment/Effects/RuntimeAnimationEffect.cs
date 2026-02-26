using UnityEngine;
using AutoBattlerCombat;

/// <summary>
/// Runtime implementation of AnimationEffect
/// </summary>
public class RuntimeAnimationEffect : ICastEffect
{
    private readonly AnimationEffect data;
    private readonly EquipmentInstance equipment;
    
    public string EffectName => data?.effectName ?? "Animation Effect";
    public string Description => data?.description ?? "Plays an animation";
    
    public RuntimeAnimationEffect(AnimationEffect data, EquipmentInstance equipment)
    {
        this.data = data;
        this.equipment = equipment;
    }
    
    public void OnEquipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeAnimationEffect] {EffectName} equipped");
    }
    
    public void OnUnequipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeAnimationEffect] {EffectName} unequipped");
    }
    
    public void OnCast(WeaponInstance weapon, CombatActor target)
    {
        Debug.Log($"[RuntimeAnimationEffect] Playing animation for {weapon.DisplayName}");
        // TODO: Implement animation playing logic
    }
}