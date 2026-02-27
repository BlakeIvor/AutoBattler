using UnityEngine;
using System;

/// <summary>
/// Extended event system specifically for combat animations and timing.
/// Follows production mobile game patterns for precise event coordination.
/// </summary>
public static class CombatEvents
{
    #region Animation Events
    
    /// <summary>
    /// Fired when an animation reaches a specific timing marker
    /// </summary>
    public static event Action<CombatActor, string, float> OnAnimationMarker; // actor, markerName, normalizedTime
    
    /// <summary>
    /// Fired when a projectile should be spawned during animation
    /// </summary>
    public static event Action<CombatActor, string, Vector3, Vector3> OnProjectileSpawn; // attacker, projectileType, origin, direction
    
    /// <summary>
    /// Fired when a projectile hits its target
    /// </summary>
    public static event Action<CombatActor, CombatActor, string, Vector3> OnProjectileHit; // attacker, target, projectileType, hitPosition
    
    /// <summary>
    /// Fired when a cast/channel completes
    /// </summary>
    public static event Action<CombatActor, string, CombatActor> OnCastComplete; // caster, spellName, target
    
    /// <summary>
    /// Fired for damage number display at specific world position
    /// </summary>
    public static event Action<Vector3, int, DamageType> OnDamageDisplay; // worldPosition, damage, type
    
    /// <summary>
    /// Fired when an item animation completes (separate from character animation)
    /// </summary>
    public static event Action<CombatActor, ItemTypes, string> OnItemAnimationComplete; // actor, itemType, animationName
    
    /// <summary>
    /// Fired when weapon effect should trigger (at apex/impact moment)
    /// </summary>
    public static event Action<CombatActor, CombatActor, string> OnWeaponEffectTrigger; // attacker, target, effectName
    
    #endregion
    
    #region Combat Phase Events
    
    /// <summary>
    /// Fired when combat action enters different phases
    /// </summary>
    public static event Action<CombatActor, CombatPhase> OnCombatPhaseChanged; // actor, phase
    
    /// <summary>
    /// Fired when all animations for a combat action are complete
    /// </summary>
    public static event Action<CombatActor, string> OnCombatActionAnimationsComplete; // actor, actionName
    
    #endregion
    
    #region Event Triggers
    
    public static void TriggerAnimationMarker(CombatActor actor, string markerName, float normalizedTime)
    {
        OnAnimationMarker?.Invoke(actor, markerName, normalizedTime);
    }
    
    public static void TriggerProjectileSpawn(CombatActor attacker, string projectileType, Vector3 origin, Vector3 direction)
    {
        OnProjectileSpawn?.Invoke(attacker, projectileType, origin, direction);
    }
    
    public static void TriggerProjectileHit(CombatActor attacker, CombatActor target, string projectileType, Vector3 hitPosition)
    {
        OnProjectileHit?.Invoke(attacker, target, projectileType, hitPosition);
    }
    
    public static void TriggerCastComplete(CombatActor caster, string spellName, CombatActor target)
    {
        OnCastComplete?.Invoke(caster, spellName, target);
    }
    
    public static void TriggerDamageDisplay(Vector3 worldPosition, int damage, DamageType damageType)
    {
        OnDamageDisplay?.Invoke(worldPosition, damage, damageType);
    }
    
    public static void TriggerItemAnimationComplete(CombatActor actor, ItemTypes itemType, string animationName)
    {
        OnItemAnimationComplete?.Invoke(actor, itemType, animationName);
    }
    
    public static void TriggerWeaponEffectTrigger(CombatActor attacker, CombatActor target, string effectName)
    {
        OnWeaponEffectTrigger?.Invoke(attacker, target, effectName);
    }
    
    public static void TriggerCombatPhaseChanged(CombatActor actor, CombatPhase phase)
    {
        OnCombatPhaseChanged?.Invoke(actor, phase);
    }
    
    public static void TriggerCombatActionAnimationsComplete(CombatActor actor, string actionName)
    {
        OnCombatActionAnimationsComplete?.Invoke(actor, actionName);
    }
    
    #endregion
}

public enum CombatPhase
{
    Idle,
    Casting,
    Channeling,
    Attacking,
    Hit,
    Recovery,
    Dead
}

public enum DamageType
{
    Physical,
    Magical,
    Healing,
    Critical
}