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
                    Debug.Log($"⚡ Triple Shot {i + 1}/3: {target.actorName} takes {actualDamage} damage!");
                    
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
            
            GameObject projectile = Instantiate(projectilePrefab, startPos + offset, Quaternion.identity);
            
            // Simple projectile movement (you can make this more sophisticated)
            ProjectileMovement movement = projectile.AddComponent<ProjectileMovement>();
            movement.Initialize(targetPos, 5f); // Speed of 5 units/sec
        }
    }

    /// <summary>
    /// Simple projectile movement component for visual effects
    /// </summary>
    public class ProjectileMovement : MonoBehaviour
    {
        private Vector3 targetPosition;
        private float speed;
        private float startTime;
        
        public void Initialize(Vector3 target, float moveSpeed)
        {
            targetPosition = target;
            speed = moveSpeed;
            startTime = Time.time;
        }
        
        private void Update()
        {
            if (Vector3.Distance(transform.position, targetPosition) < 0.1f)
            {
                // Reached target - destroy projectile
                Destroy(gameObject);
                return;
            }
            
            // Move towards target
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);
            
            // Safety: destroy after 3 seconds if it hasn't reached target
            if (Time.time - startTime > 3f)
            {
                Destroy(gameObject);
            }
        }
    }
}