using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Standard attack effect that applies normal damage to a target.
    /// Now uses the new equipment instance system.
    /// </summary>
    [CreateAssetMenu(fileName = "NormalAttackEffect", menuName = "Combat/Weapon Effects/Normal Attack")]
    public class NormalAttackEffect : CustomWeaponEffect
    {
        [Header("Normal Attack Settings")]
        [Tooltip("Damage multiplier (1.0 = 100% of weapon damage)")]
        public float damageMultiplier = 1.0f;
        
        [Tooltip("Additional flat damage bonus")]
        public int bonusDamage = 0;
        
        [Tooltip("Combat message prefix (optional)")]
        public string attackMessage = "";
        
        public override bool HandlesDamage()
        {
            return true; // This effect handles damage application
        }
        
        public override int ModifyDamage(object attacker, object target, object weaponData, bool usePrimaryWeapon, int baseDamage)
        {
            // Apply multiplier and bonus damage
            int modifiedDamage = Mathf.RoundToInt(baseDamage * damageMultiplier) + bonusDamage;
            return Mathf.Max(1, modifiedDamage); // Minimum 1 damage
        }
        
        public override void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            // Cast to proper types
            CombatActor targetActor = target as CombatActor;
            CombatActor attackerActor = attacker as CombatActor;
            
            if (targetActor == null || attackerActor == null) return;
            
            // Apply the damage
            int actualDamage = targetActor.TakeDamage(finalDamage);
            
            if (actualDamage > 0)
            {
                Debug.Log($"[{effectName}] {targetActor.actorName} takes {actualDamage} damage from {attackerActor.actorName}!");
            }
            else
            {
                Debug.Log($"[{effectName}] Attack was blocked or target immune!");
            }
        }
    }
}