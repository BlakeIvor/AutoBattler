using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Module that cycles through sprite animations on weapons.
    /// Perfect for your sprite resolver system and weapon visual effects.
    /// </summary>
    [CreateAssetMenu(fileName = "SpriteAnimationModule", menuName = "Combat/Weapon Modules/Sprite Animation Module")]
    public class SpriteAnimationModule : ModularWeaponModule
    {
        [Header("Sprite Animation")]
        [Tooltip("Array of sprites to animate through")]
        public Sprite[] animationSprites;
        
        [Tooltip("Time per frame (seconds)")]
        public float frameRate = 0.1f;
        
        [Tooltip("Loop the animation")]
        public bool loop = false;
        
        [Tooltip("Restore original sprite when done")]
        public bool restoreOriginal = true;
        
        [Tooltip("Start from random frame (for variation)")]
        public bool randomStart = false;
        
        private Sprite originalSprite;
        private bool animationStarted = false;
        
        public override void Execute(ModularWeaponContext context)
        {
            if (animationSprites == null || animationSprites.Length == 0 || animationStarted)
                return;
                
            if (context.weaponRenderer == null)
            {
                Debug.LogWarning($"[{moduleName}] No weapon renderer found on {context.attacker.name}!");
                return;
            }
            
            animationStarted = true;
            originalSprite = context.weaponRenderer.sprite;
            
            // Start animation coroutine
            context.attacker.StartCoroutine(PlaySpriteAnimation(context));
            
            Debug.Log($"[{moduleName}] Started sprite animation with {animationSprites.Length} frames");
        }
        
        private System.Collections.IEnumerator PlaySpriteAnimation(ModularWeaponContext context)
        {
            int frameCount = animationSprites.Length;
            int startFrame = randomStart ? Random.Range(0, frameCount) : 0;
            
            do
            {
                for (int i = 0; i < frameCount; i++)
                {
                    int actualFrame = (startFrame + i) % frameCount;
                    
                    if (animationSprites[actualFrame] != null && context.weaponRenderer != null)
                    {
                        context.weaponRenderer.sprite = animationSprites[actualFrame];
                        
                        // Update context with current frame info
                        context.UpdateTiming(context.elapsedTime, context.totalDuration, actualFrame, frameCount);
                        
                        Debug.Log($"[{moduleName}] Frame {actualFrame + 1}/{frameCount}: {animationSprites[actualFrame].name}");
                    }
                    
                    // Wait for frame duration
                    yield return new WaitForSeconds(frameRate);
                }
            } 
            while (loop && context.attacker != null && context.attacker.IsAlive);
            
            // Restore original sprite if requested
            if (restoreOriginal && originalSprite != null && context.weaponRenderer != null)
            {
                context.weaponRenderer.sprite = originalSprite;
                Debug.Log($"[{moduleName}] Animation complete, restored original sprite");
            }
            else if (!restoreOriginal && animationSprites.Length > 0 && context.weaponRenderer != null)
            {
                // Stay on last frame
                context.weaponRenderer.sprite = animationSprites[animationSprites.Length - 1];
                Debug.Log($"[{moduleName}] Animation complete, staying on final frame");
            }
            
            animationStarted = false;
        }
        
        /// <summary>
        /// Get the total animation duration
        /// </summary>
        public float GetAnimationDuration()
        {
            return (animationSprites?.Length ?? 0) * frameRate;
        }
        
        public override bool CanExecute(ModularWeaponContext context)
        {
            return base.CanExecute(context) && 
                   context.weaponRenderer != null && 
                   animationSprites != null && 
                   animationSprites.Length > 0;
        }
    }
}