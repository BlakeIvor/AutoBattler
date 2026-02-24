using UnityEngine;
using System.Collections;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Weapon effect that fires a rocket projectile with AOE damage on impact
    /// </summary>
    [CreateAssetMenu(fileName = "RocketEffect", menuName = "Combat/Weapon Effects/Rocket Effect")]
    public class RocketEffect : CustomWeaponEffect
    {
        [Header("Rocket Settings")]
        [Tooltip("Rocket projectile prefab to spawn")]
        public GameObject rocketPrefab;
        
        [Tooltip("Speed of rocket movement (units per second)")]
        public float rocketSpeed = 8f;
        
        [Tooltip("Lifetime of rocket before auto-destruction")]
        public float rocketLifetime = 5f;

        [Tooltip("Hit detection distance in XY plane (ignores Z axis)")]
        public float hitDistance = 3;
        
        [Header("Delayed Ready Settings")]
        [Tooltip("Initial cooldown turns when combat starts")]
        public int initialCooldown = 2;

        [Tooltip("% of base damage to apply as AOE splash")]
        [Range(0f, 1f)]
        public float AOEDamagePercent = 0.6f;

        [Tooltip("Message to show when weapon becomes ready")]
        public string readyMessage = "Rocket launcher charged and ready!";
        
        [Header("Impact Effects")]
        [Tooltip("Explosion effect to spawn on impact")]
        public GameObject explosionEffect;
        
        [Tooltip("Sound effect to play on explosion")]
        public AudioClip explosionSound;
        
        [Tooltip("Rocket trail effect (optional)")]
        public GameObject trailEffect;

        public override bool HandlesDamage()
        {
            return true; // This effect handles damage when the rocket hits
        }

        public override void OnEquipped(object cooldownManager, bool usePrimaryWeapon)
        {
            CooldownManager manager = cooldownManager as CooldownManager;
            if (manager == null) return;

            if (usePrimaryWeapon)
            {
                manager.SetPrimaryCooldown(initialCooldown);
            }
            else
            {
                manager.SetSecondaryCooldown(initialCooldown);
            }

            Debug.Log($"{effectName}: Rocket launcher starts with {initialCooldown} turn cooldown");
        }

        public override int ModifyDamage(object attacker, object target, object weaponData, bool usePrimaryWeapon, int baseDamage)
        {
            return baseDamage;
        }

        public override void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            CombatActor attackerActor = attacker as CombatActor;
            CombatActor targetActor = target as CombatActor;
            
            if (attackerActor == null || targetActor == null) return;
            
            BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
            if (encounter != null && !string.IsNullOrEmpty(readyMessage))
            {
                encounter.AddToCombatLog($"{readyMessage}");
            }

            // Fire the rocket
            FireRocket(attackerActor, targetActor, finalDamage);
        }
        
        private void FireRocket(CombatActor attacker, CombatActor target, int damage)
        {
            if (rocketPrefab == null)
            {
                Debug.LogWarning($"[{effectName}] No rocket prefab assigned, using instant damage");
                ExecuteRocketAOE(attacker, target, damage, target.transform.position);
                return;
            }
            
            // Calculate spawn position (slightly in front of attacker)
            Vector3 spawnPosition = attacker.transform.position + (attacker.transform.forward * 0.5f) + Vector3.up * 0.5f;

            // Fire to the right - use identity rotation and adjust in Initialize
            Vector3 directionToTarget = Vector3.right;

            // Spawn the rocket with identity rotation (no rotation issues)
            Quaternion rotation = Quaternion.identity;
            GameObject rocket = Instantiate(rocketPrefab, spawnPosition, rotation);
            
            // Add our custom rocket behavior
            RocketProjectile rocketBehavior = rocket.GetComponent<RocketProjectile>();
            if (rocketBehavior == null)
            {
                rocketBehavior = rocket.AddComponent<RocketProjectile>();
            }
            
            // Configure the rocket
            rocketBehavior.Initialize(
                this,
                attacker,
                target,
                rocketSpeed,
                rocketLifetime,
                hitDistance, // Pass hit distance instead of unused homing strength
                damage,
                AOEDamagePercent,
                explosionEffect,
                explosionSound,
                trailEffect
            );
            
            Debug.Log($"[{effectName}] Rocket fired to the right!");
            
            BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
            if (encounter != null)
            {
                encounter.AddToCombatLog($"Rocket launched to the right!");
            }
        }

        /// <summary>
        /// Execute AOE explosion damage at the impact location
        /// </summary>
        public void ExecuteRocketAOE(CombatActor attacker, CombatActor mainTarget, int finalDamage, Vector3 impactPosition)
        {
            Debug.Log($"{effectName}: Executing Rocket AOE explosion!");
            
            if (attacker == null)
            {
                Debug.LogWarning($"[{effectName}] Invalid attacker!");
                return;
            }

            BaseEncounter encounter = Object.FindFirstObjectByType<BaseEncounter>();
            if (encounter == null)
            {
                Debug.LogWarning($"[{effectName}] No BaseEncounter found!");
                return;
            }

            // Apply direct hit damage to main target
            if (mainTarget != null && mainTarget.IsAlive)
            {
                int actualMainDamage = mainTarget.TakeDamage(finalDamage);
                if (finalDamage > 0)
                {
                    encounter.AddToCombatLog($"Direct rocket hit! {mainTarget.actorName} takes {actualMainDamage} damage!");
                }
            }

            // Calculate splash damage
            int splashDamage = Mathf.RoundToInt(finalDamage * AOEDamagePercent);

            if (splashDamage > 0)
            {
                encounter.AddToCombatLog($"Rocket explodes, damaging nearby enemies!");

                // Apply splash damage to other targets
                int splashedTargets = 0;
                
                // Determine which targets to hit based on attacker type
                if (attacker.isPlayer)
                {
                    // Player rocket - hits all enemies except main target
                    foreach (CombatActor enemy in encounter.enemies)
                    {
                        if (enemy == null || !enemy.IsAlive || enemy == mainTarget) continue;

                        int actualSplashDamage = enemy.TakeDamage(splashDamage);
                        encounter.AddToCombatLog($"{enemy.actorName} takes {actualSplashDamage} splash damage!");
                        splashedTargets++;
                    }
                }
                else
                {
                    // Enemy rocket - could hit player if they're not the main target
                    if (encounter.player != null && encounter.player != mainTarget && encounter.player.IsAlive)
                    {
                        int actualSplashDamage = encounter.player.TakeDamage(splashDamage);
                        encounter.AddToCombatLog($"  {encounter.player.actorName} takes {actualSplashDamage} splash damage!");
                        splashedTargets++;
                    }
                }

                if (splashedTargets > 0)
                {
                    Debug.Log($"{effectName}: Explosion hit {splashedTargets} additional targets!");
                }
                else
                {
                    Debug.Log($"{effectName}: No additional targets in blast radius");
                }
            }
        }
    }
    
    /// <summary>
    /// Component that controls rocket movement and explosion behavior
    /// </summary>
    public class RocketProjectile : MonoBehaviour
    {
        private RocketEffect rocketEffect;
        private CombatActor attacker;
        private CombatActor target;
        private float speed;
        private float lifetime;
        private float hitDistance;
        private int damage;
        private float aoeDamagePercent;
        private GameObject explosionEffect;
        private AudioClip explosionSound;
        private GameObject trailEffect;
        
        private bool hasExploded = false;
        private Vector3 velocity;
        private GameObject activeTrail;
        
        public void Initialize(RocketEffect effect, CombatActor attacker, CombatActor target, float speed, float lifetime, 
                              float hitDistance, int damage, float aoeDamagePercent, GameObject explosionEffect, 
                              AudioClip explosionSound, GameObject trailEffect)
        {
            this.rocketEffect = effect;
            this.attacker = attacker;
            this.target = target;
            this.speed = speed;
            this.lifetime = lifetime;
            this.hitDistance = hitDistance;
            this.damage = damage;
            this.aoeDamagePercent = aoeDamagePercent;
            this.explosionEffect = explosionEffect;
            this.explosionSound = explosionSound;
            this.trailEffect = trailEffect;
            
            Debug.Log($"[RocketProjectile] Initialized: hitDistance={hitDistance}, target={target?.actorName}, attacker={attacker?.actorName}");
            
            // Initialize velocity to move straight to the right
            velocity = Vector3.right * speed;
            
            // Freeze rotation to prevent any spinning
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.freezeRotation = true;
                rb.useGravity = false; // Also disable gravity
                Debug.Log($"[RocketProjectile] Rigidbody configured: freezeRotation=true, useGravity=false");
            }
            else
            {
                Debug.Log($"[RocketProjectile] No Rigidbody found on rocket prefab");
            }
            
            // Spawn trail effect
            if (trailEffect != null)
            {
                activeTrail = Instantiate(trailEffect, transform.position, transform.rotation);
                activeTrail.transform.SetParent(transform);
            }
            
            // Auto-destroy after lifetime
            Invoke(nameof(Explode), lifetime);
        }
        
        private void Update()
        {
            if (hasExploded) return;
            
            // Move the rocket straight to the right (no rotation changes at all)
            transform.position += velocity * Time.deltaTime;
            
            // Simple XY distance check to original target (no physics collision detection)
            if (target != null && target.IsAlive)
            {
                Vector2 rocketPos2D = new Vector2(transform.position.x, transform.position.y);
                Vector2 targetPos2D = new Vector2(target.transform.position.x, target.transform.position.y);
                float distance2D = Vector2.Distance(rocketPos2D, targetPos2D);
                
                Debug.Log($"[RocketProjectile] XY distance to {target.actorName}: {distance2D:F2} (hitDistance: {hitDistance})");
                
                if (distance2D <= hitDistance)
                {
                    Debug.Log($"[RocketProjectile] HIT! Target reached at XY distance: {distance2D:F2}");
                    Explode();
                    return;
                }
            }
        }
        
        private void OnTriggerEnter(Collider other)
        {
            // Remove trigger detection entirely since we're only using XY distance to target
            // This method is kept empty but could be removed if you want
        }
        
        private void Explode()
        {
            if (hasExploded) return;
            hasExploded = true;
            
            Vector3 explosionPosition = transform.position;
            
            // Spawn explosion effect
            if (explosionEffect != null)
            {
                GameObject explosion = Instantiate(explosionEffect, explosionPosition, Quaternion.identity);
                Destroy(explosion, 5f); // Clean up explosion effect
            }
            
            // Play explosion sound
            if (explosionSound != null)
            {
                AudioSource.PlayClipAtPoint(explosionSound, explosionPosition);
            }
            
            // Execute AOE damage through the rocket effect
            if (rocketEffect != null && attacker != null)
            {
                rocketEffect.ExecuteRocketAOE(attacker, target, damage, explosionPosition);
            }
            
            // Destroy trail effect
            if (activeTrail != null)
            {
                Destroy(activeTrail);
            }
            
            // Destroy the rocket
            Destroy(gameObject);
        }
        
        private void OnDestroy()
        {
            // Cancel the invoke if the rocket is destroyed early
            CancelInvoke();
            
            // Ensure explosion happens even if rocket is destroyed unexpectedly
            if (!hasExploded)
            {
                Explode();
            }
        }
    }
}