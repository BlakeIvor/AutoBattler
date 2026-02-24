using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Weapon effect that starts on cooldown but becomes powerful after a delay
    /// </summary>
    [CreateAssetMenu(fileName = "RocketEffect", menuName = "Combat/Weapon Effects/RocketEffect")]
    public class RocketEffect : CustomWeaponEffect
    {
        [Header("Delayed Ready Settings")]
        [Tooltip("Initial cooldown turns when combat starts")]
        public int initialCooldown = 2;

        [Tooltip("% of base damage to apply AOE")]
        public float AOEDamagePercent = 0.6f;

        [Tooltip("Message to show when weapon becomes ready")]
        public string readyMessage = "Weapon is now fully charged!";

        public override bool HandlesDamage()
        {
            return true; // This effect handles both main and splash damage
        }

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

            Debug.Log($"?? {effectName}: Weapon starts with {initialCooldown} turn cooldown");
        }

        public override int ModifyDamage(object attacker, object target, object weaponData, bool usePrimaryWeapon, int baseDamage)
        {
            return baseDamage;
        }

        public override void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            // Show ready message when weapon is used (you could track if this is first use)
            BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
            if (encounter != null && !string.IsNullOrEmpty(readyMessage))
            {
                encounter.AddToCombatLog($"???? {readyMessage}");
            }

            // Execute rocket AOE effect
            ExecuteRocketAOE(attacker, target, finalDamage);
        }

        /// <summary>
        /// Execute AOE splash damage to all enemies other than the main target
        /// </summary>
        private void ExecuteRocketAOE(object attacker, object target, int finalDamage)
        {
            Debug.Log($"?? {effectName}: Executing Rocket AOE with main damage {finalDamage} and splash damage {Mathf.RoundToInt(finalDamage * AOEDamagePercent)}");
            // Cast objects to proper types
            CombatActor attackerActor = attacker as CombatActor;
            CombatActor mainTarget = target as CombatActor;

            if (attackerActor == null || mainTarget == null)
            {
                Debug.LogWarning($"[{effectName}] Invalid attacker or target!");
                return;
            }

            // Find the encounter to get all enemies
            BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
            if (encounter == null)
            {
                Debug.LogWarning($"[{effectName}] No BaseEncounter found!");
                return;
            }

            // Apply main target damage (normal attack)
            int actualMainDamage = mainTarget.TakeDamage(finalDamage);
            if (finalDamage > 0)
            {
                encounter.AddToCombatLog($"?? {attackerActor.actorName} hits {mainTarget.actorName} for {actualMainDamage} damage!");
            }

            // Calculate splash damage
            int splashDamage = Mathf.RoundToInt(finalDamage * AOEDamagePercent);

            if (splashDamage > 0)
            {
                // Show splash message
                encounter.AddToCombatLog($"???? Explosion hits nearby enemies!");

                // Apply splash damage to all other alive enemies
                int splashedEnemies = 0;
                foreach (CombatActor enemy in encounter.enemies)
                {
                    // Skip main target and dead enemies
                    if (enemy == null || !enemy.IsAlive || enemy == mainTarget)
                    {
                        continue;
                    }

                    // Apply splash damage
                    int actualSplashDamage = enemy.TakeDamage(splashDamage);
                    encounter.AddToCombatLog($"  ?? {enemy.actorName} takes {actualSplashDamage} splash damage!");
                    splashedEnemies++;
                }

                if (splashedEnemies > 0)
                {
                    Debug.Log($"?? {effectName}: Splash damage hit {splashedEnemies} additional enemies!");
                }
            }
        }
    }
}