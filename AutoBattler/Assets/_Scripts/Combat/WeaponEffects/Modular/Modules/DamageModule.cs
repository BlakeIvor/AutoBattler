using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Module that applies direct damage with AOE support.
    /// Perfect for melee weapons, explosions, and area attacks.
    /// </summary>
    [CreateAssetMenu(fileName = "DamageModule", menuName = "Combat/Weapon Modules/Damage Module")]
    public class WeaponDamageModule : ModularWeaponModule
    {
        [Header("Damage Settings")]
        [Tooltip("Damage multiplier")]
        public float damageMultiplier = 1f;
        
        [Tooltip("Flat bonus damage")]
        public int bonusDamage = 0;
        
        [Header("AOE Settings")]
        [Tooltip("Apply damage to multiple targets")]
        public bool isAOE = false;
        
        [Tooltip("AOE damage percentage (1.0 = full damage, 0.5 = half damage)")]
        [Range(0f, 1f)]
        public float aoeDamagePercent = 0.8f;
        
        [Tooltip("Include primary target in AOE damage")]
        public bool includeMainTargetInAOE = false;
        
        [Header("Effects")]
        [Tooltip("Particle effect on hit")]
        public GameObject hitEffect;
        
        [Tooltip("AOE visual effect")]
        public GameObject aoeEffect;
        
        [Tooltip("Sound to play on hit")]
        public AudioClip hitSound;
        
        [Tooltip("Volume for hit sound")]
        [Range(0f, 1f)]
        public float soundVolume = 0.8f;
        
        public override void Execute(ModularWeaponContext context)
        {
            // Calculate final damage
            int damage = CalculateFinalDamage(context);
            
            if (isAOE)
            {
                ExecuteAOEDamage(context, damage);
            }
            else
            {
                ExecuteSingleTargetDamage(context, damage);
            }
            
            // Play effects
            if (context.canShowEffects)
            {
                SpawnHitEffects(context);
                PlayHitSound(context);
            }
            
            Debug.Log($"[{moduleName}] Applied {damage} damage");
        }
        
        /// <summary>
        /// Calculate the final damage amount
        /// </summary>
        private int CalculateFinalDamage(ModularWeaponContext context)
        {
            int damage = Mathf.RoundToInt(context.finalDamage * damageMultiplier) + bonusDamage;
            return Mathf.Max(1, damage);
        }
        
        /// <summary>
        /// Execute single-target damage
        /// </summary>
        private void ExecuteSingleTargetDamage(ModularWeaponContext context, int damage)
        {
            if (context.damageWasApplied)
                return; // Damage already applied by another module
                
            context.ApplyDamage(damage);
            
            Debug.Log($"[{moduleName}] Single target: {context.target.actorName} takes {damage} damage");
        }
        
        /// <summary>
        /// Execute AOE damage to all valid targets
        /// </summary>
        private void ExecuteAOEDamage(ModularWeaponContext context, int baseDamage)
        {
            // Apply damage to main target first (full damage)
            if (!context.damageWasApplied && !includeMainTargetInAOE)
            {
                context.ApplyDamage(baseDamage);
            }
            
            // Get all AOE targets
            CombatActor[] aoeTargets = GetAOETargets(context);
            
            if (aoeTargets.Length > 0)
            {
                int aoeDamage = Mathf.RoundToInt(baseDamage * aoeDamagePercent);
                
                // Filter out main target if not including it in AOE
                var finalTargets = includeMainTargetInAOE ? aoeTargets : 
                                  System.Array.FindAll(aoeTargets, t => t != context.target);
                
                // Apply AOE damage
                context.ApplyAOEDamage(aoeDamage, finalTargets);
                
                // Spawn AOE effect
                if (aoeEffect != null)
                {
                    Vector3 aoeCenter = context.target.transform.position;
                    SpawnEffect(aoeCenter, aoeEffect);
                }
                
                Debug.Log($"[{moduleName}] AOE: {finalTargets.Length} targets take {aoeDamage} damage each");
            }
        }
        
        /// <summary>
        /// Spawn visual hit effects
        /// </summary>
        private void SpawnHitEffects(ModularWeaponContext context)
        {
            if (hitEffect != null)
            {
                Vector3 effectPos = context.target.transform.position + Vector3.up * 0.5f;
                SpawnEffect(effectPos, hitEffect);
            }
        }
        
        /// <summary>
        /// Play hit sound effect
        /// </summary>
        private void PlayHitSound(ModularWeaponContext context)
        {
            if (hitSound != null && context.canPlaySounds)
            {
                PlayAudio(context, hitSound, soundVolume);
            }
        }
        
        public override int ModifyDamage(ModularWeaponContext context, int baseDamage)
        {
            return Mathf.RoundToInt(baseDamage * damageMultiplier) + bonusDamage;
        }
        
        public override bool CanExecute(ModularWeaponContext context)
        {
            return base.CanExecute(context) && 
                   context.target != null && 
                   context.target.IsAlive;
        }
    }
}