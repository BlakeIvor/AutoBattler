using UnityEngine;
using System.Collections;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Weapon effect that spawns 3 projectiles and deals damage 3 times rapidly
    /// </summary>
    [CreateAssetMenu(fileName = "TripleShotEffect", menuName = "Combat/Weapon Effects/Triple Shot")]
    public class TripleShotEffect : CustomWeaponEffect
    {
        [Header("Triple Shot Settings")]
        [Tooltip("Damage per projectile (as fraction of base damage)")]
        public float damagePerShot = 0.33f; // Each shot does 33% of base damage, total = ~100%
        
        [Tooltip("Delay between shots in seconds")]
        public float shotDelay = 0.2f;
        
        [Tooltip("Projectile prefab for visual effect (optional)")]
        public GameObject projectilePrefab;
        
        public override bool HandlesDamage()
        {
            return true; // This effect handles damage itself
        }
        
        public override void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            // Cast to proper types
            CombatActor attackerActor = attacker as CombatActor;
            CombatActor targetActor = target as CombatActor;
            ItemData weapon = weaponData as ItemData;
            
            if (attackerActor == null || targetActor == null || weapon == null) return;
            
            // Start the triple shot coroutine
            attackerActor.StartCoroutine(TripleShotCoroutine(attackerActor, targetActor, weapon, finalDamage));
        }
        
        private IEnumerator TripleShotCoroutine(CombatActor attacker, CombatActor target, ItemData weaponData, int baseDamage)
        {
            int shotDamage = Mathf.RoundToInt(baseDamage * damagePerShot);
            
            for (int i = 0; i < 3; i++)
            {
                if (target != null && target.IsAlive)
                {
                    // Spawn projectile effect (visual only)
                    if (projectilePrefab != null && attacker != null)
                    {
                        SpawnProjectileEffect(attacker.transform.position, target.transform.position);
                    }
                    
                    // Apply damage
                    int actualDamage = target.TakeDamage(shotDamage);
                    Debug.Log($"🔹 Triple Shot {i + 1}/3: {target.actorName} takes {actualDamage} damage!");
                    
                    // Add to combat log
                    BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
                    if (encounter != null)
                    {
                        encounter.AddToCombatLog($"Triple shot {i + 1}/3 hits {target.actorName} for {actualDamage} damage");
                    }
                    
                    // Wait before next shot (except for the last one)
                    if (i < 2)
                    {
                        yield return new WaitForSeconds(shotDelay);
                    }
                }
            }
        }
        
        private void SpawnProjectileEffect(Vector3 startPos, Vector3 targetPos)
        {
            if (projectilePrefab == null) return;
            
            // Create projectile with slight random offset
            Vector3 offset = new Vector3(
                Random.Range(-0.3f, 0.3f),
                Random.Range(-0.2f, 0.2f),
                0f
            );
            
            Vector3 spawnPos = startPos + offset;
            GameObject projectile = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
            
            // Get a MonoBehaviour to run the coroutine (use the encounter or create a temporary one)
            BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
            if (encounter != null)
            {
                encounter.StartCoroutine(MoveProjectileToTarget(projectile, spawnPos, targetPos));
            }
            else
            {
                // Fallback: simple direct movement without animation
                projectile.transform.position = targetPos;
                Destroy(projectile, 0.5f); // Auto-destroy after short delay
            }
        }
        
        private IEnumerator MoveProjectileToTarget(GameObject projectile, Vector3 start, Vector3 target)
        {
            if (projectile == null) yield break;
            
            float duration = 0.3f; // Time for projectile to reach target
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
                Destroy(projectile);
            }
        }
    }
}