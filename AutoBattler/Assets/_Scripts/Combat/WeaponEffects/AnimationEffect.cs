using UnityEngine;
using System.Collections;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Weapon effect that plays animations and/or particles when attacking.
    /// This is a utility effect that doesn't handle damage.
    /// </summary>
    [CreateAssetMenu(fileName = "AnimationEffect", menuName = "Combat/Weapon Effects/Animation Effect")]
    public class AnimationEffect : CustomWeaponEffect
    {
        [Header("Animation Settings")]
        [Tooltip("Animator parameter to trigger for attack animation")]
        public string attackAnimationTrigger = "Attack";
        
        [Tooltip("Animation to play on the attacker (optional)")]
        public AnimationClip attackerAnimation;
        
        [Tooltip("Animation to play on the target when hit (optional)")]
        public AnimationClip targetHitAnimation;
        
        [Header("Particle Effects")]
        [Tooltip("Particle effect to spawn at attacker position")]
        public GameObject attackerParticleEffect;
        
        [Tooltip("Particle effect to spawn at target position")]
        public GameObject targetParticleEffect;
        
        [Tooltip("Offset from attacker position for particle effect")]
        public Vector3 attackerEffectOffset = Vector3.zero;
        
        [Tooltip("Offset from target position for particle effect")]
        public Vector3 targetEffectOffset = Vector3.zero;
        
        [Header("Audio")]
        [Tooltip("Sound effect to play on attack")]
        public AudioClip attackSound;
        
        [Tooltip("Volume for the attack sound (0-1)")]
        [Range(0f, 1f)]
        public float soundVolume = 1f;
        
        [Header("Timing")]
        [Tooltip("Delay before playing target effects (in seconds)")]
        public float targetEffectDelay = 0.1f;
        
        public override bool HandlesDamage()
        {
            return false; // This effect doesn't handle damage - it's purely visual/audio
        }
        
        public override void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            // Cast to proper types
            CombatActor attackerActor = attacker as CombatActor;
            CombatActor targetActor = target as CombatActor;
            
            if (attackerActor == null || targetActor == null) return;
            
            // Start the animation sequence
            attackerActor.StartCoroutine(PlayAnimationSequence(attackerActor, targetActor));
        }
        
        private IEnumerator PlayAnimationSequence(CombatActor attacker, CombatActor target)
        {
            // Play attacker animation
            PlayAttackerAnimation(attacker);
            
            // Play attacker particles
            PlayAttackerParticles(attacker);
            
            // Play attack sound
            PlayAttackSound(attacker);
            
            // Wait for target effect delay
            if (targetEffectDelay > 0)
            {
                yield return new WaitForSeconds(targetEffectDelay);
            }
            
            // Play target hit effects
            PlayTargetHitAnimation(target);
            PlayTargetParticles(target);
        }
        
        private void PlayAttackerAnimation(CombatActor attacker)
        {
            // Try to trigger animator parameter
            if (!string.IsNullOrEmpty(attackAnimationTrigger))
            {
                Animator animator = attacker.GetComponent<Animator>();
                if (animator != null)
                {
                    animator.SetTrigger(attackAnimationTrigger);
                    Debug.Log($"[{effectName}] Triggered animation: {attackAnimationTrigger}");
                }
            }
            
            // If we have a specific animation clip, try to play it
            if (attackerAnimation != null)
            {
                Animation animation = attacker.GetComponent<Animation>();
                if (animation != null)
                {
                    animation.clip = attackerAnimation;
                    animation.Play();
                    Debug.Log($"[{effectName}] Playing animation clip: {attackerAnimation.name}");
                }
            }
        }
        
        private void PlayTargetHitAnimation(CombatActor target)
        {
            if (targetHitAnimation != null)
            {
                Animation animation = target.GetComponent<Animation>();
                if (animation != null)
                {
                    animation.clip = targetHitAnimation;
                    animation.Play();
                    Debug.Log($"[{effectName}] Playing target hit animation: {targetHitAnimation.name}");
                }
            }
        }
        
        private void PlayAttackerParticles(CombatActor attacker)
        {
            if (attackerParticleEffect != null)
            {
                Vector3 spawnPosition = attacker.transform.position + attackerEffectOffset;
                GameObject effect = Instantiate(attackerParticleEffect, spawnPosition, attacker.transform.rotation);
                
                // Auto-destroy particle effect after 5 seconds
                Destroy(effect, 5f);
                
                Debug.Log($"[{effectName}] Spawned attacker particle effect at {spawnPosition}");
            }
        }
        
        private void PlayTargetParticles(CombatActor target)
        {
            if (targetParticleEffect != null)
            {
                Vector3 spawnPosition = target.transform.position + targetEffectOffset;
                GameObject effect = Instantiate(targetParticleEffect, spawnPosition, target.transform.rotation);
                
                // Auto-destroy particle effect after 5 seconds
                Destroy(effect, 5f);
                
                Debug.Log($"[{effectName}] Spawned target particle effect at {spawnPosition}");
            }
        }
        
        private void PlayAttackSound(CombatActor attacker)
        {
            if (attackSound != null)
            {
                AudioSource audioSource = attacker.GetComponent<AudioSource>();
                if (audioSource != null)
                {
                    audioSource.PlayOneShot(attackSound, soundVolume);
                }
                else
                {
                    // If no AudioSource, create a temporary one
                    GameObject tempAudio = new GameObject("TempAudioSource");
                    tempAudio.transform.position = attacker.transform.position;
                    AudioSource tempSource = tempAudio.AddComponent<AudioSource>();
                    tempSource.clip = attackSound;
                    tempSource.volume = soundVolume;
                    tempSource.Play();
                    
                    // Destroy after sound finishes
                    Destroy(tempAudio, attackSound.length);
                }
                
                Debug.Log($"[{effectName}] Playing attack sound: {attackSound.name}");
            }
        }
    }
}