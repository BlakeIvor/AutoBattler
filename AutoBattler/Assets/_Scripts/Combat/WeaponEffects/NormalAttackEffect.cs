using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Standard attack effect that applies normal damage to a target.
    /// Use this when you have other non-damage effects but still want basic damage.
    /// </summary>
    [CreateAssetMenu(fileName = "NormalAttackEffect", menuName = "Combat/Weapon Effects/Normal Attack")]
    public class NormalAttackEffect : CustomWeaponEffect
    {
        [Header("Normal Attack Settings")]
        [Tooltip("Damage multiplier (1.0 = 100% of weapon damage)")]
        public float damageMultiplier = 1.0f;
        
        [Tooltip("Additional flat damage bonus")]
        public int bonusDamage = 0;
        
        [Tooltip("Combat log message prefix (optional)")]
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
            
            // Log the attack
            string message = "";
            if (!string.IsNullOrEmpty(attackMessage))
            {
                message = $"{attackMessage} - ";
            }
            
            if (actualDamage > 0)
            {
                Debug.Log($"[{effectName}] {message}{targetActor.actorName} takes {actualDamage} damage!");
                
                // Add to combat log if encounter is available
                BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
                if (encounter != null)
                {
                    encounter.AddToCombatLog($"{attackerActor.actorName} attacks {targetActor.actorName} for {actualDamage} damage");
                }
            }
            else
            {
                Debug.Log($"[{effectName}] {message}Attack was blocked or target immune!");
                
                BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
                if (encounter != null)
                {
                    encounter.AddToCombatLog($"{attackerActor.actorName}'s attack was blocked!");
                }
            }
        }
    }
}