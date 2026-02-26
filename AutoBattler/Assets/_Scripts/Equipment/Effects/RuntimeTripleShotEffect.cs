using UnityEngine;
using System.Collections;
using AutoBattlerCombat;

/// <summary>
/// Runtime implementation of TripleShotEffect with proper projectile spawning and damage
/// </summary>
public class RuntimeTripleShotEffect : ICastEffect, IHitEffect
{
    private readonly TripleShotEffect data;
    private readonly EquipmentInstance equipment;
    
    public string EffectName => data?.effectName ?? "Triple Shot Effect";
    public string Description => data?.description ?? "Fires three shots rapidly";
    
    public RuntimeTripleShotEffect(TripleShotEffect data, EquipmentInstance equipment)
    {
        this.data = data;
        this.equipment = equipment;
    }
    
    public void OnEquipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeTripleShotEffect] {EffectName} equipped");
    }
    
    public void OnUnequipped(EquipmentInstance equipment)
    {
        Debug.Log($"[RuntimeTripleShotEffect] {EffectName} unequipped");
    }
    
    public void OnCast(WeaponInstance weapon, CombatActor target)
    {
        Debug.Log($"[RuntimeTripleShotEffect] CAST: Starting triple shot at {target.actorName}");
        
        if (data == null)
        {
            Debug.LogError("[RuntimeTripleShotEffect] TripleShotEffect data is null!");
            return;
        }
        
        // Use the BaseEncounter to run the coroutine
        BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
        if (encounter != null)
        {
            encounter.StartCoroutine(TripleShotSequence(weapon.Owner, target));
        }
        else
        {
            Debug.LogError("[RuntimeTripleShotEffect] No BaseEncounter found!");
        }
    }
    
    public int OnHit(WeaponInstance weapon, CombatActor target, int damage)
    {
        Debug.Log($"[RuntimeTripleShotEffect] HIT: Returning 0 damage (handled in cast phase)");
        // Return 0 because we handle damage in the triple shot sequence
        return 0;
    }
    
    private IEnumerator TripleShotSequence(CombatActor attacker, CombatActor target)
    {
        Debug.Log($"[RuntimeTripleShotEffect] Triple shot sequence started!");
        
        if (data == null)
        {
            Debug.LogError("[RuntimeTripleShotEffect] Data is null in coroutine!");
            yield break;
        }
        
        int shotDamage = Mathf.RoundToInt(attacker.GetAttackPower(true) * data.damagePerShot);
        
        Debug.Log($"[RuntimeTripleShotEffect] Shot damage: {shotDamage} per shot");
        
        for (int i = 0; i < 3; i++)
        {
            Debug.Log($"[RuntimeTripleShotEffect] Firing shot {i + 1}/3");
            
            if (target != null && target.IsAlive)
            {
                // Spawn projectile visual effect
                SpawnProjectileEffect(attacker.transform.position, target.transform.position, i);
                
                // Apply damage for this shot
                int actualDamage = target.TakeDamage(shotDamage);
                Debug.Log($"[RuntimeTripleShotEffect] Shot {i + 1}/3: {target.actorName} takes {actualDamage} damage!");
                
                // Wait before next shot (except for the last one)
                if (i < 2)
                {
                    yield return new WaitForSeconds(data.shotDelay);
                }
            }
            else
            {
                Debug.LogWarning($"[RuntimeTripleShotEffect] Target is null or dead on shot {i + 1}");
                break;
            }
        }
        
        Debug.Log($"[RuntimeTripleShotEffect] Triple shot sequence complete!");
    }
    
    private void SpawnProjectileEffect(Vector3 startPos, Vector3 targetPos, int shotIndex)
    {
        if (data.projectilePrefab == null) 
        {
            Debug.LogWarning($"[RuntimeTripleShotEffect] No projectile prefab assigned! Shot {shotIndex + 1} has no visual");
            return;
        }
        
        // Create projectile with slight random offset for each shot
        Vector3 offset = new Vector3(
            Random.Range(-0.3f, 0.3f),
            Random.Range(-0.2f, 0.2f),
            0f
        );
        
        Vector3 spawnPos = startPos + offset;
        GameObject projectile = Object.Instantiate(data.projectilePrefab, spawnPos, Quaternion.identity);
        
        Debug.Log($"[RuntimeTripleShotEffect] Spawned projectile {shotIndex + 1} at {spawnPos}");
        
        // Get a MonoBehaviour to run the movement coroutine
        BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
        if (encounter != null)
        {
            encounter.StartCoroutine(MoveProjectileToTarget(projectile, spawnPos, targetPos, shotIndex));
        }
        else
        {
            // Fallback: instant hit
            projectile.transform.position = targetPos;
            Object.Destroy(projectile, 0.5f);
        }
    }
    
    private IEnumerator MoveProjectileToTarget(GameObject projectile, Vector3 start, Vector3 target, int shotIndex)
    {
        if (projectile == null) yield break;
        
        float duration = 0.3f; // Fast projectile movement
        float elapsedTime = 0f;
        
        while (elapsedTime < duration && projectile != null)
        {
            float progress = elapsedTime / duration;
            projectile.transform.position = Vector3.Lerp(start, target, progress);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        
        // Destroy projectile when it reaches target
        if (projectile != null)
        {
            Debug.Log($"[RuntimeTripleShotEffect] Projectile {shotIndex + 1} reached target");
            Object.Destroy(projectile);
        }
    }
}