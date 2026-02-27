using UnityEngine;
using System;
using System.Collections;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Handles individual item animations separately from character animations.
    /// Allows items to have their own animation timing while coordinating with character actions.
    /// </summary>
    public class ItemAnimationController
    {
        private ItemTypes itemType;
        private Transform mountPoint;
        private CombatAnimationController parentController;
        private ItemData currentItem;
        private Animator itemAnimator;
        private SpriteRenderer itemSpriteRenderer;
        private Action currentCallback;
        
        public ItemAnimationController(ItemTypes itemType, Transform mountPoint, CombatAnimationController parent)
        {
            this.itemType = itemType;
            this.mountPoint = mountPoint;
            this.parentController = parent;
            RefreshEquippedItem(parent.GetComponent<CombatActor>());
        }
        
        public void RefreshEquippedItem(CombatActor actor)
        {
            currentItem = actor.GetEquippedItem(itemType);
            SetupItemComponents();
        }
        
        public void PlayAnimationClip(AnimationClip clip, Action onComplete = null)
        {
            currentCallback = onComplete;
            
            if (itemAnimator != null && clip != null)
            {
                // Play the animation clip on the item's animator
                itemAnimator.Play(clip.name);
                parentController.StartCoroutine(WaitForAnimationClipComplete(clip, onComplete));
            }
            else
            {
                // Fallback to simple transform animation
                PlaySimpleTransformAnimation("Attack", onComplete);
            }
        }
        
        public void PlaySpriteAnimation(Sprite[] sprites, float frameRate, Action onComplete = null)
        {
            currentCallback = onComplete;
            
            if (itemSpriteRenderer != null && sprites != null && sprites.Length > 0)
            {
                parentController.StartCoroutine(PlaySpriteSequence(sprites, frameRate, onComplete));
            }
            else
            {
                onComplete?.Invoke();
            }
        }
        
        public void TriggerSpecialAction(string actionName)
        {
            if (itemAnimator != null)
            {
                itemAnimator.SetTrigger(actionName);
            }
            else
            {
                // Fallback to special transform animation
                PlaySimpleTransformAnimation(actionName);
            }
        }
        
        public void StopAnimation()
        {
            if (itemAnimator != null)
            {
                itemAnimator.SetTrigger("Stop");
            }
        }
        
        private void SetupItemComponents()
        {
            if (mountPoint == null || currentItem == null) return;
            
            // Find item components in the mounted item
            var itemVisual = mountPoint.GetComponentInChildren<ItemVisualBehavior>();
            if (itemVisual != null)
            {
                itemAnimator = itemVisual.GetComponent<Animator>();
                itemSpriteRenderer = itemVisual.GetComponent<SpriteRenderer>();
            }
            else
            {
                // Look for components directly on mount point children
                itemAnimator = mountPoint.GetComponentInChildren<Animator>();
                itemSpriteRenderer = mountPoint.GetComponentInChildren<SpriteRenderer>();
            }
        }
        
        private IEnumerator PlaySpriteSequence(Sprite[] sprites, float frameRate, Action onComplete)
        {
            if (itemSpriteRenderer == null)
            {
                onComplete?.Invoke();
                yield break;
            }
            
            Sprite originalSprite = itemSpriteRenderer.sprite;
            float frameTime = 1f / frameRate;
            
            // Play through all sprites
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != null)
                {
                    itemSpriteRenderer.sprite = sprites[i];
                }
                yield return new WaitForSeconds(frameTime);
            }
            
            // Restore original sprite
            if (originalSprite != null)
            {
                itemSpriteRenderer.sprite = originalSprite;
            }
            
            onComplete?.Invoke();
            CombatEvents.TriggerItemAnimationComplete(
                parentController.GetComponent<CombatActor>(), 
                itemType, 
                "SpriteAnimation"
            );
        }
        
        private void PlaySimpleTransformAnimation(string animationType, Action onComplete = null)
        {
            if (mountPoint == null)
            {
                onComplete?.Invoke();
                return;
            }
            
            switch (animationType.ToLower())
            {
                case "attack":
                    parentController.StartCoroutine(SimpleSwingAnimation(onComplete));
                    break;
                case "block":
                case "defend":
                    parentController.StartCoroutine(SimpleRaiseAnimation(onComplete));
                    break;
                case "thrust":
                    parentController.StartCoroutine(SimpleThrustAnimation(onComplete));
                    break;
                case "spin":
                    parentController.StartCoroutine(SimpleSpinAnimation(onComplete));
                    break;
                default:
                    parentController.StartCoroutine(SimpleSwingAnimation(onComplete));
                    break;
            }
        }
        
        private IEnumerator SimpleSwingAnimation(Action onComplete = null)
        {
            var originalRotation = mountPoint.localRotation;
            var swingRotation = originalRotation * Quaternion.Euler(0, 0, -45);
            
            float duration = 0.3f;
            float elapsed = 0;
            
            // Swing forward
            while (elapsed < duration * 0.6f)
            {
                float progress = elapsed / (duration * 0.6f);
                float curve = Mathf.Sin(progress * Mathf.PI * 0.5f); // Ease out
                
                mountPoint.localRotation = Quaternion.Slerp(originalRotation, swingRotation, curve);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Hold at apex briefly
            yield return new WaitForSeconds(0.05f);
            
            // Return to original position
            elapsed = 0;
            while (elapsed < duration * 0.4f)
            {
                float progress = elapsed / (duration * 0.4f);
                float curve = 1f - Mathf.Cos(progress * Mathf.PI * 0.5f); // Ease in
                
                mountPoint.localRotation = Quaternion.Slerp(swingRotation, originalRotation, curve);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            mountPoint.localRotation = originalRotation;
            
            onComplete?.Invoke();
            CombatEvents.TriggerItemAnimationComplete(
                parentController.GetComponent<CombatActor>(), 
                itemType, 
                "SwingAttack"
            );
        }
        
        private IEnumerator SimpleRaiseAnimation(Action onComplete = null)
        {
            var originalPosition = mountPoint.localPosition;
            var raisedPosition = originalPosition + Vector3.up * 0.2f;
            
            float duration = 0.2f;
            float elapsed = 0;
            
            // Raise up
            while (elapsed < duration)
            {
                float progress = elapsed / duration;
                mountPoint.localPosition = Vector3.Lerp(originalPosition, raisedPosition, progress);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Hold position
            yield return new WaitForSeconds(0.3f);
            
            // Lower back down
            elapsed = 0;
            while (elapsed < duration)
            {
                float progress = elapsed / duration;
                mountPoint.localPosition = Vector3.Lerp(raisedPosition, originalPosition, progress);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            mountPoint.localPosition = originalPosition;
            
            onComplete?.Invoke();
            CombatEvents.TriggerItemAnimationComplete(
                parentController.GetComponent<CombatActor>(), 
                itemType, 
                "DefenseRaise"
            );
        }
        
        private IEnumerator SimpleThrustAnimation(Action onComplete = null)
        {
            var originalPosition = mountPoint.localPosition;
            var thrustPosition = originalPosition + mountPoint.forward * 0.3f;
            
            float duration = 0.25f;
            float elapsed = 0;
            
            // Thrust forward quickly
            while (elapsed < duration * 0.3f)
            {
                float progress = elapsed / (duration * 0.3f);
                float curve = progress * progress; // Accelerate
                
                mountPoint.localPosition = Vector3.Lerp(originalPosition, thrustPosition, curve);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Hold at full extension briefly
            yield return new WaitForSeconds(0.05f);
            
            // Pull back
            elapsed = 0;
            while (elapsed < duration * 0.7f)
            {
                float progress = elapsed / (duration * 0.7f);
                float curve = 1f - ((1f - progress) * (1f - progress)); // Decelerate
                
                mountPoint.localPosition = Vector3.Lerp(thrustPosition, originalPosition, curve);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            mountPoint.localPosition = originalPosition;
            
            onComplete?.Invoke();
            CombatEvents.TriggerItemAnimationComplete(
                parentController.GetComponent<CombatActor>(), 
                itemType, 
                "ThrustAttack"
            );
        }
        
        private IEnumerator SimpleSpinAnimation(Action onComplete = null)
        {
            var originalRotation = mountPoint.localRotation;
            
            float duration = 0.6f;
            float elapsed = 0;
            
            while (elapsed < duration)
            {
                float progress = elapsed / duration;
                float angle = progress * 360f;
                
                mountPoint.localRotation = originalRotation * Quaternion.Euler(0, 0, angle);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            mountPoint.localRotation = originalRotation;
            
            onComplete?.Invoke();
            CombatEvents.TriggerItemAnimationComplete(
                parentController.GetComponent<CombatActor>(), 
                itemType, 
                "SpinAttack"
            );
        }
        
        private IEnumerator WaitForAnimationClipComplete(AnimationClip clip, Action onComplete)
        {
            if (itemAnimator == null || clip == null)
            {
                onComplete?.Invoke();
                yield break;
            }
            
            yield return new WaitForSeconds(clip.length);
            
            onComplete?.Invoke();
            CombatEvents.TriggerItemAnimationComplete(
                parentController.GetComponent<CombatActor>(), 
                itemType, 
                clip.name
            );
        }
    }
    
    /// <summary>
    /// Component that should be attached to item visual GameObjects to help identify them
    /// </summary>
    public class ItemVisualBehavior : MonoBehaviour
    {
        public ItemTypes itemType;
        public string itemID;
        
        private void Start()
        {
            // This component helps the animation system find and identify item visuals
        }
    }
}