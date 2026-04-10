using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Context data passed to weapon effect modules.
    /// Contains all the information modules need to execute.
    /// Integrates with existing CombatActor and CharacterVisual systems.
    /// </summary>
    public class ModularWeaponContext
    {
        // Core combat data
        public CombatActor attacker;
        public CombatActor target;
        public object weaponData;
        public int baseDamage;
        
        // Visual integration
        public CharacterVisual characterVisual;
        public SpriteRenderer weaponRenderer;
        public Transform weaponTransform;
        public Animator characterAnimator;
        
        // Animation data
        public float animationProgress; // 0-1
        public int currentFrame;
        public int totalFrames;
        
        // Timing data
        public float elapsedTime;
        public float totalDuration;
        
        // State flags
        public bool isFirstExecution;
        public bool canSpawnProjectiles;
        public bool canPlaySounds;
        public bool canShowEffects;
        public bool isPrimaryWeapon;
        
        // Results (modules can modify these)
        public int finalDamage;
        public bool damageWasApplied;
        
        // Animation action type (variation)
        public string actionType;
        
        // Movement tracking for multiple movement modules
        public Vector3 originalAttackerPosition { get; private set; }
        
        public ModularWeaponContext(CombatActor attacker, CombatActor target, object weaponData, bool isPrimaryWeapon)
        {
            this.attacker = attacker;
            this.target = target;
            this.weaponData = weaponData;
            this.isPrimaryWeapon = isPrimaryWeapon;
            this.baseDamage = GetBaseDamageFromWeapon(weaponData);
            this.finalDamage = baseDamage;
            this.isFirstExecution = true;
            this.canSpawnProjectiles = true;
            this.canPlaySounds = true;
            this.canShowEffects = true;
            
            // Store original position for movement modules
            this.originalAttackerPosition = attacker.transform.position;
            
            // Setup visual components
            SetupVisualComponents();
            
            // Default action type
            actionType = "Swing1";
        }
        
        /// <summary>
        /// Get base damage from weapon data
        /// </summary>
        private int GetBaseDamageFromWeapon(object weaponData)
        {
            if (weaponData is WeaponInstance weapon)
            {
                return weapon.AttackPower;
            }
            return 10; // Default fallback
        }
        
        /// <summary>
        /// Initialize visual system references
        /// </summary>
        private void SetupVisualComponents()
        {
            // Prefer explicit CharacterVisual assigned on CombatActor, otherwise try to find in children
            characterVisual = attacker.characterVisual != null ? attacker.characterVisual : attacker.GetComponentInChildren<CharacterVisual>();

            // Prefer explicit animator assigned on CombatActor, otherwise try children then root
            if (attacker.characterAnimator != null)
            {
                characterAnimator = attacker.characterAnimator;
            }
            else
            {
                characterAnimator = attacker.GetComponentInChildren<Animator>() ?? attacker.GetComponent<Animator>();
            }
            if (characterVisual != null)
            {
                // Get weapon resolver based on weapon slot
                var weaponResolver = isPrimaryWeapon ? characterVisual.primaryWeaponResolver : characterVisual.secondaryWeaponResolver;
                
                if (weaponResolver != null)
                {
                    // SpriteResolver may sit on a child; try to get SpriteRenderer safely
                    var resolverGO = weaponResolver.gameObject;
                    weaponRenderer = resolverGO.GetComponent<SpriteRenderer>();
                    weaponTransform = weaponResolver.transform;
                }
                else
                {
                    Debug.LogWarning($"[ModularWeaponContext] No weapon resolver found for {(isPrimaryWeapon ? "primary" : "secondary")} weapon!");
                }
            }
        }
        
        /// <summary>
        /// Update timing information during animation
        /// </summary>
        public void UpdateTiming(float elapsed, float total, int frame, int frameCount)
        {
            elapsedTime = elapsed;
            totalDuration = total;
            currentFrame = frame;
            totalFrames = frameCount;
            animationProgress = total > 0 ? elapsed / total : 0;
            isFirstExecution = false; // No longer first execution after timing updates
        }
        
        /// <summary>
        /// Apply damage through the proper combat system
        /// </summary>
        public void ApplyDamage(int damage)
        {
            if (!damageWasApplied && target.IsAlive)
            {
                // Use CombatActor.ReceiveAttack so dodge checks and popups are handled by the actor
                int actualDamage = target.ReceiveAttack(attacker, damage);
                finalDamage = actualDamage;
                damageWasApplied = true;
            }
        }
        
        /// <summary>
        /// Apply AOE damage to multiple targets
        /// </summary>
        public void ApplyAOEDamage(int damage, CombatActor[] targets)
        {
            foreach (var aoeTarget in targets)
            {
                if (aoeTarget != null && aoeTarget.IsAlive)
                {
                    // Route through ReceiveAttack to ensure dodge and popups
                    int actualDamage = aoeTarget.ReceiveAttack(attacker, damage);
                    // Optionally track or aggregate AOE damage
                }
            }
        }
        
        /// <summary>
        /// Get the standard character animation trigger name
        /// </summary>
        public string GetCharacterAnimationTrigger(string variation = null)
        {
            string variationSuffix = !string.IsNullOrEmpty(variation) ? variation : actionType;
            return $"Attack_{variationSuffix}";
        }
        
        /// <summary>
        /// Get projectile spawn position from weapon
        /// </summary>
        public Vector3 GetProjectileSpawnPosition()
        {
            // Prefer weapon transform (attached to character visual)
            if (weaponTransform != null)
            {
                return weaponTransform.position;
            }

            // Fallback to attacker's pivot if available
            if (attacker != null && attacker.pivotTransform != null)
            {
                return attacker.pivotTransform.position;
            }

            // Final fallback
            return attacker.transform.position + Vector3.up + attacker.transform.forward * 0.5f;
        }
        
        /// <summary>
        /// Get direction to target for projectiles
        /// </summary>
        public Vector3 GetProjectileDirection()
        {
            Vector3 spawnPos = GetProjectileSpawnPosition();
            // Prefer the target's hit transform if available
            Vector3 targetPos = (target != null && target.hitTransform != null) ? target.hitTransform.position : target.transform.position + Vector3.up * 0.5f;
            return (targetPos - spawnPos).normalized;
        }
    }
}