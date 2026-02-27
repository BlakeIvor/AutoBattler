using UnityEngine;
using System.Collections;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Enhanced bow sprite animation effect with precise timing.
    /// Perfect for sprite mode multiple textures with bow firing frames.
    /// Now integrates with the combat event system.
    /// </summary>
    [CreateAssetMenu(fileName = "BowSpriteAnimationEffect", menuName = "Combat/Weapon Effects/Bow Sprite Animation")]
    public class BowSpriteAnimationEffect : CustomWeaponEffect
    {
        [Header("Bow Sprite Animation")]
        [Tooltip("Array of sprites to cycle through for bow animation (from sprite mode multiple)")]
        public Sprite[] bowAnimationSprites;
        
        [Tooltip("Name of the bow GameObject to animate (searches in weapon hierarchy)")]
        public string bowObjectName = "Bow";
        
        [Header("Animation Timing")]
        [Tooltip("Time to spend on each frame")]
        public float frameRate = 0.1f;
        
        [Tooltip("Should the animation loop once or play through completely?")]
        public bool loopOnce = true;
        
        [Tooltip("Delay before starting animation")]
        public float startDelay = 0f;
        
        [Tooltip("Delay after animation completes")]
        public float endDelay = 0.2f;
        
        [Header("Bow Specific")]
        [Tooltip("Sound to play when animation starts")]
        public AudioClip drawSound;
        
        [Tooltip("Sound to play when arrow is released")]
        public AudioClip releaseSound;
        
        [Tooltip("Volume for bow sounds")]
        [Range(0f, 1f)]
        public float soundVolume = 0.8f;
        
        [Tooltip("Particle effect to spawn when animation completes")]
        public GameObject completionEffect;
        
        [Tooltip("Offset for the completion effect")]
        public Vector3 effectOffset = Vector3.zero;
        
        [Header("Arrow/Projectile")]
        [Tooltip("Arrow projectile prefab")]
        public GameObject arrowPrefab;
        
        public override bool HandlesDamage()
        {
            return false; // Projectile handles damage
        }
        
        public override void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            CombatActor attackerActor = attacker as CombatActor;
            CombatActor targetActor = target as CombatActor;
            
            if (attackerActor == null) return;
            
            Debug.Log($"?? Bow Animation Attack! {attackerActor.actorName} draws bow with {bowAnimationSprites?.Length ?? 0} frames");
            
            // Validate we have sprites to animate
            if (bowAnimationSprites == null || bowAnimationSprites.Length == 0)
            {
                Debug.LogWarning($"[{effectName}] No bow animation sprites assigned! Skipping animation.");
                return;
            }
            
            // Find the bow object
            Transform bowTransform = FindBowObject(attackerActor.transform);
            if (bowTransform == null)
            {
                Debug.LogWarning($"[{effectName}] Could not find bow object '{bowObjectName}' in {attackerActor.name}");
                return;
            }
            
            SpriteRenderer bowRenderer = bowTransform.GetComponent<SpriteRenderer>();
            if (bowRenderer == null)
            {
                Debug.LogWarning($"[{effectName}] Bow object '{bowObjectName}' has no SpriteRenderer component!");
                return;
            }
            
            // Start the bow animation
            attackerActor.StartCoroutine(PlayBowSpriteAnimation(attackerActor, targetActor, bowRenderer, finalDamage));
        }
        
        private IEnumerator PlayBowSpriteAnimation(CombatActor attacker, CombatActor target, SpriteRenderer bowRenderer, int damage)
        {
            // Notify combat system
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Attacking);
            
            // Store original sprite to restore later
            Sprite originalSprite = bowRenderer.sprite;
            
            // Start delay
            if (startDelay > 0)
            {
                yield return new WaitForSeconds(startDelay);
            }
            
            // Play draw sound
            PlayBowSound(attacker, drawSound);
            
            // Calculate timing for projectile spawn (usually at the end of draw animation)
            float projectileSpawnFrame = Mathf.Max(0, bowAnimationSprites.Length - 2);
            
            // Animate through all sprites
            for (int i = 0; i < bowAnimationSprites.Length; i++)
            {
                if (bowAnimationSprites[i] != null)
                {
                    bowRenderer.sprite = bowAnimationSprites[i];
                    Debug.Log($"[{effectName}] Frame {i + 1}/{bowAnimationSprites.Length}: {bowAnimationSprites[i].name}");
                }
                
                // Check if we should spawn projectile at this frame
                if (i == projectileSpawnFrame)
                {
                    SpawnBowProjectile(attacker, target, damage);
                    PlayBowSound(attacker, releaseSound);
                    
                    // Trigger projectile spawn event
                    Vector3 spawnPoint = bowRenderer.transform.position + bowRenderer.transform.forward;
                    Vector3 direction = (target.transform.position - spawnPoint).normalized;
                    CombatEvents.TriggerProjectileSpawn(attacker, "Arrow", spawnPoint, direction);
                }
                
                // Wait for frame duration
                yield return new WaitForSeconds(frameRate);
            }
            
            // Restore sprite state
            if (loopOnce && originalSprite != null)
            {
                bowRenderer.sprite = originalSprite;
                Debug.Log($"[{effectName}] Animation complete, restored to: {originalSprite.name}");
            }
            else if (!loopOnce && bowAnimationSprites.Length > 0)
            {
                // Stay on the last frame if not looping
                bowRenderer.sprite = bowAnimationSprites[bowAnimationSprites.Length - 1];
                Debug.Log($"[{effectName}] Animation complete, staying on: {bowAnimationSprites[bowAnimationSprites.Length - 1].name}");
            }
            
            // Spawn completion effect
            SpawnCompletionEffect(bowRenderer.transform);
            
            // End delay
            if (endDelay > 0)
            {
                yield return new WaitForSeconds(endDelay);
            }
            
            // Notify animation completion
            CombatEvents.TriggerCombatActionAnimationsComplete(attacker, "BowAttack");
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Idle);
        }
        
        private void SpawnBowProjectile(CombatActor attacker, CombatActor target, int damage)
        {
            if (arrowPrefab == null) return;
            
            // Calculate spawn position (bow tip)
            Transform bowTransform = FindBowObject(attacker.transform);
            Vector3 spawnPos = bowTransform != null ? bowTransform.position + bowTransform.forward * 0.3f : attacker.transform.position;
            Vector3 direction = (target.transform.position - spawnPos).normalized;
            
            // Spawn arrow
            GameObject arrow = Instantiate(arrowPrefab, spawnPos, Quaternion.LookRotation(direction));
            
            // Start simple arrow movement
            attacker.StartCoroutine(MoveArrow(arrow, target, damage, attacker));
            
            Debug.Log($"?? Arrow fired from {attacker.actorName} toward {target.actorName} with {damage} damage");
        }
        
        private IEnumerator MoveArrow(GameObject arrow, CombatActor target, int damage, CombatActor attacker)
        {
            float speed = 10f;
            float lifetime = 5f;
            float elapsed = 0f;
            Vector3 startPos = arrow.transform.position;
            
            while (elapsed < lifetime && arrow != null && target != null && target.IsAlive)
            {
                Vector3 targetPos = target.transform.position + Vector3.up * 0.5f;
                Vector3 direction = (targetPos - arrow.transform.position).normalized;
                
                // Move arrow
                arrow.transform.position += direction * speed * Time.deltaTime;
                arrow.transform.LookAt(targetPos);
                
                // Check for hit
                float distance = Vector3.Distance(arrow.transform.position, targetPos);
                if (distance < 0.3f)
                {
                    OnArrowHit(arrow, target, damage, attacker);
                    yield break;
                }
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Cleanup if arrow didn't hit
            if (arrow != null)
            {
                Destroy(arrow);
            }
        }
        
        private void OnArrowHit(GameObject arrow, CombatActor target, int damage, CombatActor attacker)
        {
            Vector3 hitPos = arrow.transform.position;
            
            // Apply damage (since this effect doesn't handle damage directly, we need to apply it here for arrows)
            if (target != null && target.IsAlive)
            {
                int actualDamage = target.TakeDamage(damage);
                
                // Trigger events
                CombatEvents.TriggerProjectileHit(attacker, target, "Arrow", hitPos);
                CombatEvents.TriggerDamageDisplay(hitPos, actualDamage, DamageType.Physical);
                
                Debug.Log($"?? Arrow hits {target.actorName} for {actualDamage} damage!");
            }
            
            // Spawn hit effect
            SpawnCompletionEffect(arrow.transform);
            
            // Destroy arrow
            Destroy(arrow);
        }
        
        private Transform FindBowObject(Transform parent)
        {
            // First try direct child search
            Transform directChild = parent.Find(bowObjectName);
            if (directChild != null) return directChild;
            
            // Then try recursive search in all children
            return FindInChildren(parent, bowObjectName);
        }
        
        private Transform FindInChildren(Transform parent, string objectName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == objectName) return child;
                
                Transform result = FindInChildren(child, objectName);
                if (result != null) return result;
            }
            return null;
        }
        
        private void PlayBowSound(CombatActor attacker, AudioClip clip)
        {
            if (clip == null) return;
            
            AudioSource audioSource = attacker.GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.PlayOneShot(clip, soundVolume);
                Debug.Log($"[{effectName}] Playing bow sound: {clip.name}");
            }
            else
            {
                // Create temporary audio source
                GameObject tempAudio = new GameObject("TempBowAudio");
                tempAudio.transform.position = attacker.transform.position;
                AudioSource tempSource = tempAudio.AddComponent<AudioSource>();
                tempSource.clip = clip;
                tempSource.volume = soundVolume;
                tempSource.Play();
                
                // Destroy after sound finishes
                Destroy(tempAudio, clip.length + 0.1f);
                Debug.Log($"[{effectName}] Playing bow sound: {clip.name} (temp audio source)");
            }
        }
        
        private void SpawnCompletionEffect(Transform bowTransform)
        {
            if (completionEffect != null)
            {
                Vector3 effectPosition = bowTransform.position + effectOffset;
                GameObject effect = Instantiate(completionEffect, effectPosition, bowTransform.rotation);
                
                // Auto-destroy effect after 3 seconds
                Destroy(effect, 3f);
                
                Debug.Log($"[{effectName}] Spawned completion effect at {effectPosition}");
            }
        }
        
        #if UNITY_EDITOR
        [Header("Debug")]
        [Tooltip("Test the animation in the editor (click to preview)")]
        public bool testAnimation = false;
        
        private void OnValidate()
        {
            if (testAnimation)
            {
                testAnimation = false;
                float totalTime = startDelay + (bowAnimationSprites?.Length ?? 0) * frameRate + endDelay;
                Debug.Log($"?? Bow Animation Preview:\n" +
                         $"Total Duration: {totalTime}s\n" +
                         $"Frames: {bowAnimationSprites?.Length ?? 0}\n" +
                         $"Frame Rate: {frameRate}s per frame\n" +
                         $"Projectile Spawn: ~{totalTime * 0.8f}s\n" +
                         $"Has Arrow Prefab: {(arrowPrefab != null ? "Yes" : "No")}");
            }
        }
        #endif
    }
}