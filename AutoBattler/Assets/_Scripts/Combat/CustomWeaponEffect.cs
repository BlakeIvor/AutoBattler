using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Base class for custom weapon special effects. Create custom weapon behaviors by inheriting from this.
    /// </summary>
    public abstract class CustomWeaponEffect : ScriptableObject
    {
        [Header("Effect Info")]
        [Tooltip("Display name for this effect")]
        public string effectName = "Custom Effect";
        
        [TextArea(2, 4)]
        [Tooltip("Description of what this effect does")]
        public string description = "Custom weapon effect";
        
        [Header("Effect Behavior")]
        [Tooltip("Whether this effect handles damage application (prevents default damage if true)")]
        public bool handlesDamage = false;
        
        /// <summary>
        /// Whether this effect handles applying damage to targets.
        /// If true, the normal damage application will be skipped.
        /// </summary>
        /// <returns>True if this effect applies damage itself</returns>
        public virtual bool HandlesDamage()
        {
            return handlesDamage;
        }
        
        /// <summary>
        /// Called when the weapon is first equipped or combat starts.
        /// Use this for effects that modify initial cooldowns.
        /// </summary>
        /// <param name="cooldownManager">The cooldown manager for the actor</param>
        /// <param name="usePrimaryWeapon">Whether this is the primary weapon</param>
        public virtual void OnEquipped(object cooldownManager, bool usePrimaryWeapon)
        {
            // Override in derived classes for initial setup
        }
        
        /// <summary>
        /// Called before damage calculation. Use this to modify attack power.
        /// </summary>
        /// <param name="attacker">The attacking actor</param>
        /// <param name="target">The target being attacked</param>
        /// <param name="weaponData">The weapon data</param>
        /// <param name="usePrimaryWeapon">Whether this is the primary weapon</param>
        /// <param name="baseDamage">The base damage before modifications</param>
        /// <returns>Modified damage value</returns>
        public virtual int ModifyDamage(object attacker, object target, object weaponData, bool usePrimaryWeapon, int baseDamage)
        {
            return baseDamage; // No modification by default
        }
        
        /// <summary>
        /// Called when the weapon is used for an attack.
        /// Use this for visual effects, sounds, additional damage instances, etc.
        /// </summary>
        /// <param name="attacker">The attacking actor</param>
        /// <param name="target">The target being attacked</param>
        /// <param name="weaponData">The weapon data</param>
        /// <param name="usePrimaryWeapon">Whether this is the primary weapon</param>
        /// <param name="finalDamage">The final damage that will be applied</param>
        public virtual void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            // Override in derived classes for attack effects
        }
        
        /// <summary>
        /// Called after the main attack is processed.
        /// Use this for follow-up effects or state updates.
        /// </summary>
        /// <param name="attacker">The attacking actor</param>
        /// <param name="target">The target that was attacked</param>
        /// <param name="weaponData">The weapon data</param>
        /// <param name="usePrimaryWeapon">Whether this is the primary weapon</param>
        /// <param name="damageDealt">The actual damage that was dealt</param>
        public virtual void OnAttackComplete(object attacker, object target, object weaponData, bool usePrimaryWeapon, int damageDealt)
        {
            // Override in derived classes for post-attack effects
        }
    }
}