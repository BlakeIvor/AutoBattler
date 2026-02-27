using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Modular weapon effect system that combines multiple modules.
    /// Create any weapon by composing different modules together.
    /// Integrates seamlessly with existing CombatActor and CharacterVisual systems.
    /// </summary>
    [CreateAssetMenu(fileName = "ModularWeaponEffect", menuName = "Combat/Weapon Effects/Modular Weapon Effect")]
    public class ModularWeaponEffect : CustomWeaponEffect
    {
        [Header("Weapon Modules")]
        [Tooltip("Modules that make up this weapon effect")]
        public ModularWeaponModule[] modules = new ModularWeaponModule[0];
        
        [Header("Timing")]
        [Tooltip("Total duration of the weapon effect")]
        public float totalDuration = 1f;
        
        [Tooltip("Use module timing or execute all at once")]
        public bool useModuleTiming = true;
        
        [Header("Debug")]
        [Tooltip("Enable detailed logging")]
        public bool debugMode = false;
        
        public override bool HandlesDamage()
        {
            // Check if any module handles damage - for now assume some modules handle damage
            return modules != null && modules.Length > 0;
        }
        
        public override void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            CombatActor attackerActor = attacker as CombatActor;
            CombatActor targetActor = target as CombatActor;
            
            if (attackerActor == null || targetActor == null)
            {
                Debug.LogError($"[{effectName}] Invalid attacker or target!");
                return;
            }
            
            // Create effect context with all necessary data
            ModularWeaponContext context = new ModularWeaponContext(
                attackerActor, 
                targetActor, 
                weaponData,
                usePrimaryWeapon
            );
            context.finalDamage = finalDamage;
            
            if (debugMode)
            {
                Debug.Log($"[{effectName}] Starting modular weapon effect with {modules.Length} modules");
            }
            
            // Execute weapon effect
            if (useModuleTiming)
            {
                attackerActor.StartCoroutine(ExecuteModulesWithTiming(context));
            }
            else
            {
                ExecuteAllModulesNow(context);
            }
        }
        
        /// <summary>
        /// Execute modules over time based on their activation timing
        /// </summary>
        private System.Collections.IEnumerator ExecuteModulesWithTiming(ModularWeaponContext context)
        {
            // Sort modules by activation time and priority
            var sortedModules = modules
                .Where(m => m != null && m.CanExecute(context))
                .OrderBy(m => m.activationTime)
                .ThenBy(m => m.priority)
                .ToList();
            
            float startTime = Time.time;
            int moduleIndex = 0;
            
            while (moduleIndex < sortedModules.Count)
            {
                float elapsed = Time.time - startTime;
                context.UpdateTiming(elapsed, totalDuration, 0, 1);
                
                var module = sortedModules[moduleIndex];
                float activationTime = module.activationTime * totalDuration;
                
                // Check if it's time to execute this module
                if (elapsed >= activationTime)
                {
                    try
                    {
                        module.Execute(context);
                        if (debugMode)
                        {
                            Debug.Log($"[{effectName}] Executed {module.moduleName} at {elapsed:F2}s");
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[{effectName}] Error executing module {module.moduleName}: {ex.Message}");
                    }
                    
                    moduleIndex++;
                }
                
                // Break if we've exceeded total duration
                if (elapsed >= totalDuration)
                    break;
                    
                yield return null;
            }
            
            // Wait for remaining duration
            float remainingTime = totalDuration - (Time.time - startTime);
            if (remainingTime > 0)
            {
                yield return new WaitForSeconds(remainingTime);
            }
        }
        
        /// <summary>
        /// Execute all modules immediately in priority order
        /// </summary>
        private void ExecuteAllModulesNow(ModularWeaponContext context)
        {
            // Sort modules by priority
            var sortedModules = modules
                .Where(m => m != null && m.CanExecute(context))
                .OrderBy(m => m.priority)
                .ToArray();
            
            // Execute all modules immediately
            foreach (var module in sortedModules)
            {
                try
                {
                    module.Execute(context);
                    if (debugMode)
                    {
                        Debug.Log($"[{effectName}] Executed {module.moduleName}");
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[{effectName}] Error executing module {module.moduleName}: {ex.Message}");
                }
            }
        }
        
        public override int ModifyDamage(object attacker, object target, object weaponData, bool usePrimaryWeapon, int baseDamage)
        {
            // Let modules modify damage
            var context = new ModularWeaponContext(
                attacker as CombatActor, 
                target as CombatActor, 
                weaponData,
                usePrimaryWeapon
            );
            
            int modifiedDamage = baseDamage;
            foreach (var module in modules)
            {
                if (module != null)
                {
                    modifiedDamage = module.ModifyDamage(context, modifiedDamage);
                }
            }
            
            if (debugMode && modifiedDamage != baseDamage)
            {
                Debug.Log($"[{effectName}] Damage modified: {baseDamage} ? {modifiedDamage}");
            }
            
            return modifiedDamage;
        }
        
        #if UNITY_EDITOR
        [Header("Editor Tools")]
        [Tooltip("Preview weapon timing")]
        public bool previewTiming = false;
        
        [Tooltip("Validate module setup")]
        public bool validateSetup = false;
        
        private void OnValidate()
        {
            if (previewTiming)
            {
                previewTiming = false;
                PreviewWeaponTiming();
            }
            
            if (validateSetup)
            {
                validateSetup = false;
                ValidateModuleSetup();
            }
        }
        
        private void PreviewWeaponTiming()
        {
            Debug.Log($"=== {effectName} Timing Preview ===");
            Debug.Log($"Total Duration: {totalDuration}s");
            Debug.Log($"Module Count: {modules.Length}");
            Debug.Log($"Timing Mode: {(useModuleTiming ? "Timed" : "Immediate")}");
            
            if (useModuleTiming && modules != null)
            {
                var sortedModules = modules
                    .Where(m => m != null)
                    .OrderBy(m => m.activationTime)
                    .ThenBy(m => m.priority);
                
                Debug.Log("Module Execution Timeline:");
                foreach (var module in sortedModules)
                {
                    float time = module.activationTime * totalDuration;
                    Debug.Log($"  {time:F2}s - {module.moduleName} (Priority: {module.priority})");
                }
            }
        }
        
        private void ValidateModuleSetup()
        {
            Debug.Log($"=== {effectName} Validation ===");
            
            if (modules == null || modules.Length == 0)
            {
                Debug.LogWarning("No modules assigned!");
                return;
            }
            
            int nullModules = modules.Count(m => m == null);
            if (nullModules > 0)
            {
                Debug.LogWarning($"{nullModules} null module references found!");
            }
            
            var moduleTypes = modules.Where(m => m != null).Select(m => m.GetType().Name).ToArray();
            Debug.Log($"Module Types: [{string.Join(", ", moduleTypes)}]");
        }
        #endif
    }
}