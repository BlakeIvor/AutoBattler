using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Module that triggers character rig animations using the standard naming convention.
    /// Integrates perfectly with your existing character rig system.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterAnimationModule", menuName = "Combat/Weapon Modules/Character Animation Module")]
    public class CharacterAnimationModule : ModularWeaponModule
    {
        [Header("Character Animation")]
        [Tooltip("Animation variation (Swing1, Swing2, Thrust, etc.)")]
        public string animationVariation = "Swing1";
        
        [Tooltip("Force specific animation trigger instead of auto-generated")]
        public string customAnimationTrigger = "";
        
        [Tooltip("Animation duration for timing purposes")]
        public float animationDuration = 1f;
        
        [Tooltip("Should this reset other ongoing animations")]
        public bool interruptOtherAnimations = true;

        [Header("Editor Preview")]
        [Tooltip("Preview of the animation trigger that will be used. If Custom Trigger is set, that value is shown. Otherwise shows the pattern: Attack_<Variation> (e.g. Attack_Swing1).")]
        [SerializeField]
        private string previewTrigger = "";
        
        private void OnValidate()
        {
            // Update preview trigger shown in inspector
            if (!string.IsNullOrEmpty(customAnimationTrigger))
            {
                previewTrigger = customAnimationTrigger;
            }
            else
            {
                // Show the actual trigger pattern used by the system: Attack_<Variation>
                previewTrigger = $"Attack_{animationVariation}";
            }
        }
        
        public override void Execute(ModularWeaponContext context)
        {
            if (context.characterAnimator == null)
            {
                Debug.LogWarning($"[{moduleName}] No character animator found on {context.attacker.name}!");
                return;
            }
            
            string triggerName = GetAnimationTrigger(context);
            
            // Log the trigger to console for debugging (explicit message)
            Debug.Log($"[CharacterAnimation] {moduleName} -> Attacker: {context.attacker.actorName} | Trigger: {triggerName} | UsingCustom: {!string.IsNullOrEmpty(customAnimationTrigger)}");
            
            // Stop other animations if requested
            if (interruptOtherAnimations)
            {
                context.characterAnimator.SetTrigger("Stop");
            }
            
            // Trigger the character rig animation
            context.characterAnimator.SetTrigger(triggerName);
            
            Debug.Log($"[{moduleName}] Triggered character animation: {triggerName}");
        }
        
        /// <summary>
        /// Get the animation trigger name using the standard naming convention
        /// </summary>
        private string GetAnimationTrigger(ModularWeaponContext context)
        {
            if (!string.IsNullOrEmpty(customAnimationTrigger))
            {
                return customAnimationTrigger;
            }
            
            // Use the context's standard naming: Attack_<Variation>
            return context.GetCharacterAnimationTrigger(animationVariation);
        }
        
        public override bool CanExecute(ModularWeaponContext context)
        {
            return base.CanExecute(context) && context.characterAnimator != null;
        }
    }
}