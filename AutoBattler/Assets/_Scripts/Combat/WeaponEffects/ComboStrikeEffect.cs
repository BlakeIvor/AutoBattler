using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Weapon effect that increases damage every 3rd attack.
    /// Now uses the new equipment instance system.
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
            // This logic is now handled by RuntimeComboStrikeEffect
            // This ScriptableObject is just for configuration data
            return baseDamage;
        }
        
        public override void OnAttackComplete(object attacker, object target, object weaponData, bool usePrimaryWeapon, int damageDealt)
        {
            // Combo tracking is now handled by RuntimeComboStrikeEffect
            // This method is kept for compatibility
        }
    }
}