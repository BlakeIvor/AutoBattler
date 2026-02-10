using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Weapon effect that starts on cooldown but becomes powerful after a delay
    /// </summary>
    [CreateAssetMenu(fileName = "DelayedReadyEffect", menuName = "Combat/Weapon Effects/Delayed Ready")]
    public class DelayedReadyEffect : CustomWeaponEffect
    {
        [Header("Delayed Ready Settings")]
        [Tooltip("Initial cooldown turns when combat starts")]
        public int initialCooldown = 2;
        
        [Tooltip("Damage bonus when weapon is finally ready (1.2 = 120% damage)")]
        public float readyDamageBonus = 1.2f;
        
        [Tooltip("Message to show when weapon becomes ready")]
        public string readyMessage = "Weapon is now fully charged!";
        
        public override void OnEquipped(object cooldownManager, bool usePrimaryWeapon)
        {
            // Cast to proper type
            CooldownManager manager = cooldownManager as CooldownManager;
            if (manager == null) return;
            
            // Set initial cooldown when weapon is equipped
            if (usePrimaryWeapon)
            {
                manager.SetPrimaryCooldown(initialCooldown);
            }
            else
            {
                manager.SetSecondaryCooldown(initialCooldown);
            }
            
            Debug.Log($"? {effectName}: Weapon starts with {initialCooldown} turn cooldown");
        }
        
        public override int ModifyDamage(object attacker, object target, object weaponData, bool usePrimaryWeapon, int baseDamage)
        {
            // Apply damage bonus (this weapon is powerful once it's ready)
            int bonusDamage = Mathf.RoundToInt(baseDamage * readyDamageBonus);
            
            if (bonusDamage > baseDamage)
            {
                Debug.Log($"? {effectName}: Charged weapon deals bonus damage! (+{bonusDamage - baseDamage})");
            }
            
            return bonusDamage;
        }
        
        public override void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            // Show ready message when weapon is used (you could track if this is first use)
            BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
            if (encounter != null && !string.IsNullOrEmpty(readyMessage))
            {
                encounter.AddToCombatLog($"?? {readyMessage}");
            }
        }
    }
}