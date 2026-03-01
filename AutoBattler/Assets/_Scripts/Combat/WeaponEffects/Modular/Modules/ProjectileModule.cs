using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Module that spawns projectiles with linear movement and hit detection.
    /// Perfect for arrows, bullets, magic missiles, etc.
    /// </summary>
    [CreateAssetMenu(fileName = "ProjectileModule", menuName = "Combat/Weapon Modules/Projectile Module")]
    public class ProjectileModule : ModularWeaponModule
    {
        [Header("Projectile Settings")]
        [Tooltip("Projectile prefab to spawn")]
        public GameObject projectilePrefab;
        
        [Tooltip("How many projectiles to spawn")]
        public int projectileCount = 1;
        
        [Tooltip("Spread angle between projectiles (degrees)")]
        public float spreadAngle = 0f;
        
        [Tooltip("Delay between firing each projectile (seconds)")]
        public float projectileDelay = 0.05f;
        
        [Tooltip("Spawn offset from weapon position")]
        public Vector3 spawnOffset = Vector3.forward * 0.3f;
        
        [Header("Movement")]
        [Tooltip("Projectile travel speed")]
        public float speed = 10f;
        
        [Tooltip("Projectile lifetime in seconds")]
        public float lifetime = 5f;
        
        [Tooltip("Hit detection distance")]
        public float hitDistance = 0.3f;
        
        [Header("Audio")]
        [Tooltip("Sound to play when projectile is fired")]
        public AudioClip fireSound;
        
        [Tooltip("Volume for fire sound")]
        [Range(0f, 1f)]
        public float soundVolume = 0.8f;
        
        [Header("Effects")]
        [Tooltip("Impact effect when projectile hits")]
        public GameObject impactEffect;
        
        public override void Execute(ModularWeaponContext context)
        {
            if (!context.canSpawnProjectiles || projectilePrefab == null)
                return;
                
            // Start firing projectiles with optional delay
            context.attacker.StartCoroutine(FireProjectiles(context));
        }
        
        private System.Collections.IEnumerator FireProjectiles(ModularWeaponContext context)
        {
            // Play fire sound
            if (fireSound != null && context.canPlaySounds)
            {
                PlayAudio(context, fireSound, soundVolume);
            }
            
            // Spawn projectiles with delay
            for (int i = 0; i < projectileCount; i++)
            {
                SpawnProjectile(context, i);
                
                // Wait between projectiles if delay is set and not the last projectile
                if (projectileDelay > 0f && i < projectileCount - 1)
                {
                    yield return new WaitForSeconds(projectileDelay);
                }
            }
            
            Debug.Log($"[{moduleName}] Spawned {projectileCount} projectile(s) from {context.attacker.actorName}");
        }
        
        private void SpawnProjectile(ModularWeaponContext context, int index)
        {
            // Calculate spawn position
            Vector3 spawnPos = context.GetProjectileSpawnPosition();
            if (context.weaponTransform != null)
            {
                spawnPos += context.weaponTransform.TransformDirection(spawnOffset);
            }
            
            // Calculate direction with spread
            Vector3 baseDirection = context.GetProjectileDirection();
            Vector3 direction = ApplySpread(baseDirection, index);
            
            // Force projectile to face right (positive X in world space)
            Quaternion rotation = Quaternion.LookRotation(Vector3.right);
            
            // Spawn projectile
            GameObject projectile = Object.Instantiate(projectilePrefab, spawnPos, rotation);
            
            // Start projectile movement
            context.attacker.StartCoroutine(MoveProjectile(projectile, context, direction));
        }
        
        private Vector3 ApplySpread(Vector3 baseDirection, int index)
        {
            if (projectileCount == 1 || spreadAngle <= 0f)
                return baseDirection;
                
            // Calculate angle for this projectile
            float angleStep = spreadAngle / (projectileCount - 1);
            float angle = -spreadAngle * 0.5f + (angleStep * index);
            
            // Rotate around up axis (for 2D side-view)
            return Quaternion.AngleAxis(angle, Vector3.up) * baseDirection;
        }
        
        private System.Collections.IEnumerator MoveProjectile(GameObject projectile, 
                                                             ModularWeaponContext context, 
                                                             Vector3 initialDirection)
        {
            float elapsed = 0f;
            Vector3 direction = initialDirection;
            Vector3 targetPos = context.target.transform.position + Vector3.up * 0.5f;
            
            while (elapsed < lifetime && projectile != null && context.target.IsAlive)
            {
                targetPos = context.target.transform.position + Vector3.up * 0.5f;
                
                // Move projectile
                projectile.transform.position += direction * speed * Time.deltaTime;
                
                // Check for hit
                float distance = Vector3.Distance(projectile.transform.position, targetPos);
                if (distance <= hitDistance)
                {
                    OnProjectileHit(projectile, context);
                    yield break;
                }
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Cleanup if projectile didn't hit
            if (projectile != null)
            {
                Object.Destroy(projectile);
            }
        }
        
        private void OnProjectileHit(GameObject projectile, ModularWeaponContext context)
        {
            Vector3 hitPos = projectile.transform.position;
            
            // Apply damage if not already applied by another module
            if (!context.damageWasApplied)
            {
                context.ApplyDamage(context.finalDamage);
            }
            
            // Spawn impact effect
            if (impactEffect != null)
            {
                SpawnEffect(hitPos, impactEffect);
            }
            
            // Destroy projectile
            Object.Destroy(projectile);
            
            Debug.Log($"?? {moduleName} projectile hits {context.target.actorName}!");
        }
        
        public override bool CanExecute(ModularWeaponContext context)
        {
            return base.CanExecute(context) && 
                   projectilePrefab != null && 
                   context.target != null && 
                   context.target.IsAlive;
        }
    }
}