using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Weapon effect that starts on cooldown but becomes powerful after a delay.
    /// Now uses the new equipment instance system.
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
            // If a CooldownHandler was passed in, initialize its remaining cooldown
            var ch = cooldownManager as CooldownHandler;
            if (ch != null)
            {
                if (initialCooldown > 0)
                {
                    ch.StartWith(initialCooldown);
                    Debug.Log($"{effectName}: Initialized with {initialCooldown} turn(s) initial cooldown");
                }
                else
                {
                    Debug.Log($"{effectName}: No initial cooldown required");
                }
            }
            else
            {
                Debug.Log($"{effectName}: OnEquipped received non-CooldownHandler object - cannot initialize initial cooldown");
            }
        }
        
        public override int ModifyDamage(object attacker, object target, object weaponData, bool usePrimaryWeapon, int baseDamage)
        {
            // Only apply bonus damage if the weapon is ready
            var weaponInstance = weaponData as WeaponInstance;
            if (weaponInstance != null)
            {
                if (weaponInstance.IsReady)
                {
                    int bonusDamage = Mathf.RoundToInt(baseDamage * readyDamageBonus);
                    if (bonusDamage > baseDamage)
                    {
                        Debug.Log($"{effectName}: Charged weapon deals bonus damage! (+{bonusDamage - baseDamage})");
                    }
                    return bonusDamage;
                }
                else
                {
                    // Not ready yet
                    return baseDamage;
                }
            }

            // Fallback: if we don't have WeaponInstance, don't modify damage
            return baseDamage;
        }
        
        public override void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            // Show ready message only if weapon is ready
            var weaponInstance = weaponData as WeaponInstance;
            if (weaponInstance != null && weaponInstance.IsReady)
            {
                Debug.Log($"{effectName}: {readyMessage}");
            }
        }
    }
}