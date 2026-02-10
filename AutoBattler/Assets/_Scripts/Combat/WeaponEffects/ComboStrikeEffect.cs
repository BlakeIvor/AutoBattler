using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Weapon effect that increases damage every 3rd attack
    /// </summary>
    [CreateAssetMenu(fileName = "ComboStrikeEffect", menuName = "Combat/Weapon Effects/Combo Strike")]
    public class ComboStrikeEffect : CustomWeaponEffect
    {
        [Header("Combo Settings")]
        [Tooltip("Number of hits required to trigger combo")]
        public int hitsRequired = 3;
        
        [Tooltip("Damage multiplier for combo hit (1.5 = 150% damage)")]
        public float comboMultiplier = 1.5f;
        
        [Tooltip("Reset combo after triggering")]
        public bool resetAfterCombo = true;
        
        public override int ModifyDamage(object attacker, object target, object weaponData, bool usePrimaryWeapon, int baseDamage)
        {
            // Cast to proper types
            CombatActor attackerActor = attacker as CombatActor;
            ItemData weapon = weaponData as ItemData;
            
            if (attackerActor == null || weapon == null) return baseDamage;
            
            // Get the cooldown manager to track hit count
            BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
            CooldownManager cooldownManager = encounter?.GetCooldownManager(attackerActor);
            
            if (cooldownManager != null)
            {
                int currentHits = cooldownManager.GetHitCount(usePrimaryWeapon);
                
                // Check if this will be the combo hit
                if ((currentHits + 1) % hitsRequired == 0)
                {
                    Debug.Log($"?? COMBO STRIKE! {weapon.displayName} deals extra damage!");
                    return Mathf.RoundToInt(baseDamage * comboMultiplier);
                }
            }
            
            return baseDamage;
        }
        
        public override void OnAttackComplete(object attacker, object target, object weaponData, bool usePrimaryWeapon, int damageDealt)
        {
            // Cast to proper types
            CombatActor attackerActor = attacker as CombatActor;
            
            if (attackerActor == null) return;
            
            // Increment hit count after attack
            BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
            CooldownManager cooldownManager = encounter?.GetCooldownManager(attackerActor);
            
            if (cooldownManager != null)
            {
                cooldownManager.IncrementHitCount(usePrimaryWeapon);
                
                int currentHits = cooldownManager.GetHitCount(usePrimaryWeapon);
                
                // Reset combo if we just triggered one and resetAfterCombo is true
                if (resetAfterCombo && currentHits % hitsRequired == 0)
                {
                    cooldownManager.ResetHitCount(usePrimaryWeapon);
                }
            }
        }
    }
}