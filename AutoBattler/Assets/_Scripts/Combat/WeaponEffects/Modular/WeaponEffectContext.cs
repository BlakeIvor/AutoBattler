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
        
        // Weapon type information for animations
        public string weaponType;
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
            
            // Determine weapon and action types for animations
            DetermineAnimationTypes();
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
            // Get character visual system
            characterVisual = attacker.characterVisual;
            characterAnimator = attacker.GetComponent<Animator>();
            
            Debug.Log($"[ModularWeaponContext] Setting up visuals for {attacker.actorName}:");
            Debug.Log($"  CharacterVisual: {(characterVisual != null ? "Found" : "NULL")}");
            Debug.Log($"  CharacterAnimator: {(characterAnimator != null ? "Found" : "NULL")}");
            Debug.Log($"  IsPrimaryWeapon: {isPrimaryWeapon}");
            
            if (characterVisual != null)
            {
                // Get weapon resolver based on weapon slot
                var weaponResolver = isPrimaryWeapon ? characterVisual.primaryWeaponResolver : characterVisual.secondaryWeaponResolver;
                Debug.Log($"  WeaponResolver: {(weaponResolver != null ? "Found" : "NULL")}");
                
                if (weaponResolver != null)
                {
                    weaponRenderer = weaponResolver.GetComponent<SpriteRenderer>();
                    weaponTransform = weaponResolver.transform;
                    
                    Debug.Log($"  WeaponRenderer: {(weaponRenderer != null ? "Found" : "NULL")}");
                    Debug.Log($"  WeaponTransform: {(weaponTransform != null ? "Found" : "NULL")}");
                    
                    if (weaponRenderer != null)
                    {
                        Debug.Log($"  Current Sprite: {(weaponRenderer.sprite != null ? weaponRenderer.sprite.name : "NULL")}");
                        Debug.Log($"  Renderer enabled: {weaponRenderer.enabled}");
                        Debug.Log($"  GameObject active: {weaponRenderer.gameObject.activeInHierarchy}");
                    }
                }
                else
                {
                    Debug.LogWarning($"[ModularWeaponContext] No weapon resolver found for {(isPrimaryWeapon ? "primary" : "secondary")} weapon!");
                    Debug.Log($"  Primary resolver exists: {(characterVisual.primaryWeaponResolver != null)}");
                    Debug.Log($"  Secondary resolver exists: {(characterVisual.secondaryWeaponResolver != null)}");
                }
            }
            else
            {
                Debug.Log($"[ModularWeaponContext] No CharacterVisual component found on {attacker.actorName}!");
            }
        }
        
        /// <summary>
        /// Determine weapon type and action type for animation triggers
        /// </summary>
        private void DetermineAnimationTypes()
        {
            string weaponName = "";
            
            if (weaponData is WeaponInstance weapon && weapon.ItemData != null)
            {
                weaponName = weapon.ItemData.displayName.ToLower();
            }
            
            // Determine weapon type
            if (weaponName.Contains("sword"))
                weaponType = "Sword";
            else if (weaponName.Contains("bow"))
                weaponType = "Bow";
            else if (weaponName.Contains("axe"))
                weaponType = "Axe";
            else if (weaponName.Contains("staff") || weaponName.Contains("wand"))
                weaponType = "Staff";
            else if (weaponName.Contains("dagger"))
                weaponType = "Dagger";
            else if (weaponName.Contains("mace"))
                weaponType = "Mace";
            else if (weaponName.Contains("spear"))
                weaponType = "Spear";
            else if (weaponName.Contains("hammer"))
                weaponType = "Hammer";
            else if (weaponName.Contains("crossbow"))
                weaponType = "Crossbow";
            else if (weaponName.Contains("lurch") || weaponName.Contains("ram") || weaponName.Contains("physical"))
                weaponType = "Physical";
            else
                weaponType = "Generic";
                
            // Default action type (can be varied later)
            actionType = "Swing1";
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
                int actualDamage = target.TakeDamage(damage);
                finalDamage = actualDamage;
                damageWasApplied = true;
                
                Debug.Log($"[ModularWeaponContext] Applied {actualDamage} damage to {target.actorName}");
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
                    int actualDamage = aoeTarget.TakeDamage(damage);
                    Debug.Log($"[ModularWeaponContext] AOE: {aoeTarget.actorName} takes {actualDamage} damage");
                }
            }
        }
        
        /// <summary>
        /// Get the standard character animation trigger name
        /// </summary>
        public string GetCharacterAnimationTrigger(string variation = null)
        {
            string variationSuffix = !string.IsNullOrEmpty(variation) ? variation : actionType;
            return $"Attack_{weaponType}_{variationSuffix}";
        }
        
        /// <summary>
        /// Get projectile spawn position from weapon
        /// </summary>
        public Vector3 GetProjectileSpawnPosition()
        {
            if (weaponTransform != null)
            {
                return weaponTransform.position + weaponTransform.right * 0.5f;
            }
            return attacker.transform.position + Vector3.up + attacker.transform.forward * 0.5f;
        }
        
        /// <summary>
        /// Get direction to target for projectiles
        /// </summary>
        public Vector3 GetProjectileDirection()
        {
            Vector3 spawnPos = GetProjectileSpawnPosition();
            Vector3 targetPos = target.transform.position + Vector3.up * 0.5f;
            return (targetPos - spawnPos).normalized;
        }
    }
}