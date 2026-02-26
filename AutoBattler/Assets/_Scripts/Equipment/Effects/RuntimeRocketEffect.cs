using UnityEngine;
using AutoBattlerCombat;

/// <summary>
/// Runtime implementation of RocketEffect using modern phase-based execution
/// </summary>
public class RuntimeRocketEffect : ICastEffect, IHitEffect
{
    private readonly RocketEffect data;
    private readonly EquipmentInstance equipment;
    
    public string EffectName => data.effectName;
    public string Description => data.description;
    
    public RuntimeRocketEffect(RocketEffect data, EquipmentInstance equipment)
    {
        this.data = data;
        this.equipment = equipment;
    }
    
    public void OnEquipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeRocketEffect] {EffectName} equipped");
    }
    
    public void OnUnequipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeRocketEffect] {EffectName} unequipped");
    }
    
    public void OnCast(WeaponInstance weapon, CombatActor target)
    {
        Debug.Log($"[RuntimeRocketEffect] Rocket launcher preparing to fire...");
    }
    
    public int OnHit(WeaponInstance weapon, CombatActor target, int damage)
    {
        // Fire the rocket projectile
        FireRocket(weapon.Owner, target, damage);
        
        // Return 0 since rocket handles its own damage
        return 0; // Rocket effect handles damage itself through projectile
    }
    
    private void FireRocket(CombatActor attacker, CombatActor target, int damage)
    {
        if (data.rocketPrefab == null)
        {
            Debug.LogWarning($"[{EffectName}] No rocket prefab assigned, using instant damage");
            ExecuteRocketAOE(attacker, target, damage, target.transform.position);
            return;
        }
        
        // Calculate spawn position (slightly in front of attacker)
        Vector3 spawnPosition = attacker.transform.position + (attacker.transform.forward * 0.5f) + Vector3.up * 0.5f;
        
        // Spawn the rocket with identity rotation
        Quaternion rotation = Quaternion.identity;
        GameObject rocket = Object.Instantiate(data.rocketPrefab, spawnPosition, rotation);
        
        // Add rocket behavior
        var rocketBehavior = rocket.GetComponent<RocketProjectile>();
        if (rocketBehavior == null)
        {
            rocketBehavior = rocket.AddComponent<RocketProjectile>();
        }
        
        // Configure the rocket
        rocketBehavior.Initialize(
            data, // Pass the ScriptableObject data
            attacker,
            target,
            data.rocketSpeed,
            data.rocketLifetime,
            data.hitDistance,
            damage,
            data.AOEDamagePercent,
            data.explosionEffect,
            data.explosionSound,
            data.trailEffect
        );
        
        Debug.Log($"[{EffectName}] Rocket fired at {target.actorName}!");
    }
    
    /// <summary>
    /// Execute AOE explosion damage at the impact location
    /// </summary>
    private void ExecuteRocketAOE(CombatActor attacker, CombatActor mainTarget, int finalDamage, Vector3 impactPosition)
    {
        Debug.Log($"{EffectName}: Executing Rocket AOE explosion!");
        
        if (attacker == null) return;

        BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
        if (encounter == null) return;

        // Apply direct hit damage to main target
        if (mainTarget != null && mainTarget.IsAlive)
        {
            int actualMainDamage = mainTarget.TakeDamage(finalDamage);
            if (actualMainDamage > 0)
            {
                Debug.Log($"Direct rocket hit! {mainTarget.actorName} takes {actualMainDamage} damage!");
            }
        }

        // Calculate splash damage
        int splashDamage = Mathf.RoundToInt(finalDamage * data.AOEDamagePercent);

        if (splashDamage > 0)
        {
            Debug.Log($"Rocket explodes, damaging nearby enemies!");

            // Apply splash damage to other targets
            if (attacker.isPlayer)
            {
                // Player rocket - hits all enemies except main target
                foreach (CombatActor enemy in encounter.enemies)
                {
                    if (enemy == null || !enemy.IsAlive || enemy == mainTarget) continue;
                    int actualSplashDamage = enemy.TakeDamage(splashDamage);
                    Debug.Log($"{enemy.actorName} takes {actualSplashDamage} splash damage!");
                }
            }
            else
            {
                // Enemy rocket - hits player if they're not the main target
                if (encounter.player != null && encounter.player != mainTarget && encounter.player.IsAlive)
                {
                    int actualSplashDamage = encounter.player.TakeDamage(splashDamage);
                    Debug.Log($"{encounter.player.actorName} takes {actualSplashDamage} splash damage!");
                }
            }
        }
    }
}