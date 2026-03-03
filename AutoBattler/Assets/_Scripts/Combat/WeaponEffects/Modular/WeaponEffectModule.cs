using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Base class for modular weapon effect components.
    /// Weapons are built by combining multiple modules.
    /// Perfect integration with existing CombatActor and CharacterVisual systems.
    /// </summary>
    public abstract class ModularWeaponModule : ScriptableObject
    {
        [Header("Module Info")]
        [Tooltip("Display name for this module")]
        public string moduleName = "Weapon Module";
        
        [Tooltip("Description of what this module does")]
        [TextArea(2, 3)]
        public string description = "A weapon effect module";
        
        [Header("Timing")]
        [Tooltip("When this module activates during the weapon's timeline (0 = start, 1 = end)")]
        [Range(0f, 1f)]
        public float activationTime = 0.6f;
        
        [Tooltip("Priority for execution order (higher = later)")]
        public int priority = 0;
        
        [Header("Conditions")]
        [Tooltip("Only execute if this condition is met")]
        public ModuleExecutionCondition condition = ModuleExecutionCondition.Always;
        
        [Tooltip("Custom parameter for condition checking")]
        public float conditionValue = 0f;
        
        /// <summary>
        /// Called when this module should execute its effect
        /// </summary>
        public abstract void Execute(ModularWeaponContext context);
        
        /// <summary>
        /// Called to modify damage before application
        /// </summary>
        public virtual int ModifyDamage(ModularWeaponContext context, int baseDamage)
        {
            return baseDamage;
        }
        
        /// <summary>
        /// Check if this module can execute with the given context
        /// </summary>
        public virtual bool CanExecute(ModularWeaponContext context)
        {
            return CheckCondition(context);
        }
        
        /// <summary>
        /// Check if the module's condition is satisfied
        /// </summary>
        protected bool CheckCondition(ModularWeaponContext context)
        {
            switch (condition)
            {
                case ModuleExecutionCondition.Always:
                    return true;
                    
                case ModuleExecutionCondition.TargetHealthBelow:
                    return context.target.IsAlive && 
                           (context.target.currentHealth / (float)context.target.maxHealth) <= conditionValue;
                    
                case ModuleExecutionCondition.AttackerHealthBelow:
                    return context.attacker.IsAlive && 
                           (context.attacker.currentHealth / (float)context.attacker.maxHealth) <= conditionValue;
                    
                case ModuleExecutionCondition.FirstExecution:
                    return context.isFirstExecution;
                    
                case ModuleExecutionCondition.ComboCount:
                    // For future combo system
                    return true;
                    
                default:
                    return true;
            }
        }
        
        /// <summary>
        /// Helper method to get all targets for AOE effects
        /// </summary>
        protected CombatActor[] GetAOETargets(ModularWeaponContext context, float radius = 5f)
        {
            CombatManager encounter = Object.FindFirstObjectByType<CombatManager>();
            if (encounter == null) return new CombatActor[0];
            
            // Simple AOE: hit all enemies if attacker is player, hit player if attacker is enemy
            if (context.attacker.isPlayer)
            {
                return encounter.enemies.ToArray();
            }
            else
            {
                return encounter.player != null ? new CombatActor[] { encounter.player } : new CombatActor[0];
            }
        }
        
        /// <summary>
        /// Helper method to play audio safely
        /// </summary>
        protected void PlayAudio(ModularWeaponContext context, AudioClip clip, float volume = 0.8f)
        {
            if (clip == null || !context.canPlaySounds) return;
            
            AudioSource audioSource = context.attacker.GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.PlayOneShot(clip, volume);
            }
            else
            {
                AudioSource.PlayClipAtPoint(clip, context.attacker.transform.position, volume);
            }
        }
        
        /// <summary>
        /// Helper method to spawn visual effects
        /// </summary>
        protected void SpawnEffect(Vector3 position, GameObject effectPrefab, float duration = 3f)
        {
            if (effectPrefab != null)
            {
                GameObject effect = Object.Instantiate(effectPrefab, position, Quaternion.identity);
                if (duration > 0)
                {
                    Object.Destroy(effect, duration);
                }
            }
        }
    }
    
    /// <summary>
    /// Conditions for module execution
    /// </summary>
    public enum ModuleExecutionCondition
    {
        Always,                 // Always execute
        TargetHealthBelow,      // Target health below threshold
        AttackerHealthBelow,    // Attacker health below threshold  
        FirstExecution,         // First time this module executes
        ComboCount             // Hit count threshold reached
    }
}