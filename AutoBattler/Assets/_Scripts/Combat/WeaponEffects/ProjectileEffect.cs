using UnityEngine;
using System.Collections;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Weapon effect that spawns and moves projectiles towards targets.
    /// This is a visual effect that doesn't handle damage by default.
    /// </summary>
    [CreateAssetMenu(fileName = "ProjectileEffect", menuName = "Combat/Weapon Effects/Projectile Effect")]
    public class ProjectileEffect : CustomWeaponEffect
    {
        [Header("Projectile Settings")]
        [Tooltip("Projectile prefab to spawn")]
        public GameObject projectilePrefab;
        
        [Tooltip("Number of projectiles to spawn")]
        public int projectileCount = 1;
        
        [Tooltip("Speed of projectile movement (units per second)")]
        public float projectileSpeed = 10f;
        
        [Tooltip("Lifetime of projectiles before auto-destruction")]
        public float projectileLifetime = 5f;
        
        [Header("Spawn Settings")]
        [Tooltip("Offset from attacker position for projectile spawn")]
        public Vector3 spawnOffset = Vector3.forward;
        
        [Tooltip("Random spread for multiple projectiles (degrees)")]
        public float spreadAngle = 15f;
        
        [Tooltip("Delay between projectile spawns (for multiple projectiles)")]
        public float spawnDelay = 0.1f;
        
        [Header("Target Settings")]
        [Tooltip("Whether projectiles should home in on target")]
        public bool homingProjectiles = true;
        
        [Tooltip("How closely projectiles follow the target (higher = more accurate)")]
        public float homingStrength = 1f;
        
        [Header("Impact Effects")]
        [Tooltip("Particle effect to spawn on projectile impact")]
        public GameObject impactEffect;
        
        [Tooltip("Sound effect to play on projectile impact")]
        public AudioClip impactSound;
        
        [Tooltip("Whether this projectile effect also handles damage")]
        public bool projectilesDealDamage = false;
        
        [Tooltip("Damage multiplier per projectile (if projectilesDealDamage is true)")]
        public float damagePerProjectile = 1f;
        
        public override bool HandlesDamage()
        {
            return projectilesDealDamage;
        }
        
        public override void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            // Cast to proper types
            CombatActor attackerActor = attacker as CombatActor;
            CombatActor targetActor = target as CombatActor;
            
            if (attackerActor == null || targetActor == null || projectilePrefab == null) return;
            
            // Start the projectile spawning sequence
            attackerActor.StartCoroutine(SpawnProjectileSequence(attackerActor, targetActor, finalDamage));
        }
        
        private IEnumerator SpawnProjectileSequence(CombatActor attacker, CombatActor target, int damage)
        {
            for (int i = 0; i < projectileCount; i++)
            {
                SpawnProjectile(attacker, target, damage, i);
                
                // Wait before spawning next projectile (except for the last one)
                if (i < projectileCount - 1 && spawnDelay > 0)
                {
                    yield return new WaitForSeconds(spawnDelay);
                }
            }
        }
        
        private void SpawnProjectile(CombatActor attacker, CombatActor target, int damage, int projectileIndex)
        {
            // Calculate spawn position
            Vector3 spawnPosition = attacker.transform.position + spawnOffset;
            
            // Calculate direction to target
            Vector3 directionToTarget = (target.transform.position - spawnPosition).normalized;
            
            // Apply spread for multiple projectiles
            if (projectileCount > 1 && spreadAngle > 0)
            {
                float angleOffset = ((float)projectileIndex / (projectileCount - 1) - 0.5f) * spreadAngle;
                Quaternion spread = Quaternion.AngleAxis(angleOffset, Vector3.up);
                directionToTarget = spread * directionToTarget;
            }
            
            // Spawn the projectile
            Quaternion rotation = Quaternion.LookRotation(directionToTarget);
            GameObject projectile = Instantiate(projectilePrefab, spawnPosition, rotation);
            
            // Add ProjectileBehavior component if it doesn't exist
            ProjectileBehavior behavior = projectile.GetComponent<ProjectileBehavior>();
            if (behavior == null)
            {
                behavior = projectile.AddComponent<ProjectileBehavior>();
            }
            
            // Configure the projectile
            behavior.Initialize(
                target,
                projectileSpeed,
                projectileLifetime,
                homingProjectiles,
                homingStrength,
                impactEffect,
                impactSound,
                projectilesDealDamage ? Mathf.RoundToInt(damage * damagePerProjectile) : 0
            );
            
            Debug.Log($"[{effectName}] Spawned projectile {projectileIndex + 1}/{projectileCount} towards {target.actorName}");
        }
    }
    
    /// <summary>
    /// Component that controls projectile movement and impact behavior
    /// </summary>
    public class ProjectileBehavior : MonoBehaviour
    {
        private CombatActor target;
        private float speed;
        private float lifetime;
        private bool homing;
        private float homingStrength;
        private GameObject impactEffect;
        private AudioClip impactSound;
        private int damage;
        private bool hasHit = false;
        
        public void Initialize(CombatActor target, float speed, float lifetime, bool homing, float homingStrength, 
                              GameObject impactEffect, AudioClip impactSound, int damage)
        {
            this.target = target;
            this.speed = speed;
            this.lifetime = lifetime;
            this.homing = homing;
            this.homingStrength = homingStrength;
            this.impactEffect = impactEffect;
            this.impactSound = impactSound;
            this.damage = damage;
            
            // Auto-destroy after lifetime
            Destroy(gameObject, lifetime);
        }
        
        private void Update()
        {
            if (hasHit || target == null) return;
            
            Vector3 targetPosition = target.transform.position;
            Vector3 currentPosition = transform.position;
            
            // Calculate movement direction
            Vector3 direction;
            if (homing && target.IsAlive)
            {
                // Home in on target
                direction = (targetPosition - currentPosition).normalized;
                
                // Blend with current forward direction for smooth homing
                direction = Vector3.Slerp(transform.forward, direction, homingStrength * Time.deltaTime).normalized;
            }
            else
            {
                // Continue in current direction
                direction = transform.forward;
            }
            
            // Move projectile
            Vector3 movement = direction * speed * Time.deltaTime;
            transform.position += movement;
            transform.rotation = Quaternion.LookRotation(direction);
            
            // Check for collision with target
            float distanceToTarget = Vector3.Distance(currentPosition, targetPosition);
            if (distanceToTarget < 0.5f) // Hit threshold
            {
                HitTarget();
            }
        }
        
        private void OnTriggerEnter(Collider other)
        {
            // Alternative collision detection
            CombatActor hitActor = other.GetComponent<CombatActor>();
            if (hitActor == target && !hasHit)
            {
                HitTarget();
            }
        }
        
        private void HitTarget()
        {
            if (hasHit) return;
            hasHit = true;
            
            // Spawn impact effect
            if (impactEffect != null)
            {
                Instantiate(impactEffect, transform.position, Quaternion.identity);
            }
            
            // Play impact sound
            if (impactSound != null)
            {
                AudioSource.PlayClipAtPoint(impactSound, transform.position);
            }
            
            // Apply damage if this projectile deals damage
            if (damage > 0 && target != null && target.IsAlive)
            {
                int actualDamage = target.TakeDamage(damage);
                Debug.Log($"[ProjectileBehavior] Projectile hit {target.actorName} for {actualDamage} damage!");
            }
            
            // Destroy projectile
            Destroy(gameObject);
        }
    }
}