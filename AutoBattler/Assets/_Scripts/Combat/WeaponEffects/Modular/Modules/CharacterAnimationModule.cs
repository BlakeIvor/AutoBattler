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
        
        public override void Execute(ModularWeaponContext context)
        {
            if (context.characterAnimator == null)
            {
                Debug.LogWarning($"[{moduleName}] No character animator found on {context.attacker.name}!");
                return;
            }
            
            string triggerName = GetAnimationTrigger(context);
            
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
        /// Get the animation trigger name using the standard convention
        /// </summary>
        private string GetAnimationTrigger(ModularWeaponContext context)
        {
            if (!string.IsNullOrEmpty(customAnimationTrigger))
            {
                return customAnimationTrigger;
            }
            
            // Use the context's standard naming: Attack_WeaponType_Variation
            return context.GetCharacterAnimationTrigger(animationVariation);
        }
        
        public override bool CanExecute(ModularWeaponContext context)
        {
            return base.CanExecute(context) && context.characterAnimator != null;
        }
    }
}