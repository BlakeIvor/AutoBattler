using UnityEngine;
using System.Collections;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Simple enhanced weapon effect that adds basic animation timing support.
    /// Integrates with existing CustomWeaponEffect system while providing better timing control.
    /// </summary>
    [CreateAssetMenu(fileName = "EnhancedWeaponEffect", menuName = "Combat/Weapon Effects/Enhanced Weapon Effect")]
    public class EnhancedWeaponEffect : CustomWeaponEffect
    {
        [Header("Enhanced Animation Timing")]
        [Tooltip("Delay before effect triggers")]
        public float effectDelay = 0.6f;
        
        [Tooltip("Duration of the entire effect")]
        public float effectDuration = 1f;
        
        [Header("Effect Settings")]
        [Tooltip("Damage multiplier applied to base damage")]
        public float damageMultiplier = 1f;
        
        [Tooltip("Additional flat damage bonus")]
        public int bonusDamage = 0;
        
        [Header("Visual and Audio")]
        [Tooltip("Particle effect to spawn on hit")]
        public GameObject hitEffect;
        
        [Tooltip("Sound to play on attack start")]
        public AudioClip attackSound;
        
        [Tooltip("Sound to play when damage is applied")]
        public AudioClip impactSound;
        
        [Header("Projectile Support")]
        [Tooltip("Is this a projectile weapon?")]
        public bool isProjectileWeapon = false;
        
        [Tooltip("Projectile prefab for ranged weapons")]
        public GameObject projectilePrefab;
        
        [Tooltip("Projectile speed")]
        public float projectileSpeed = 15f;
        
        public override bool HandlesDamage()
        {
            return handlesDamage;
        }
        
        public override int ModifyDamage(object attacker, object target, object weaponData, bool usePrimaryWeapon, int baseDamage)
        {
            int modifiedDamage = Mathf.RoundToInt(baseDamage * damageMultiplier) + bonusDamage;
            return Mathf.Max(1, modifiedDamage);
        }
        
        public override void OnAttack(object attacker, object target, object weaponData, bool usePrimaryWeapon, int finalDamage)
        {
            CombatActor attackerActor = attacker as CombatActor;
            CombatActor targetActor = target as CombatActor;
            
            if (attackerActor == null || targetActor == null) return;
            
            Debug.Log($"?? {effectName} activated! {attackerActor.actorName} ? {targetActor.actorName} ({finalDamage} damage)");
            
            // Play attack sound immediately
            PlaySound(attackerActor, attackSound);
            
            // Start the enhanced effect coroutine using the actor's MonoBehaviour
            attackerActor.StartCoroutine(ExecuteEnhancedEffect(attackerActor, targetActor, finalDamage));
        }
        
        private IEnumerator ExecuteEnhancedEffect(CombatActor attacker, CombatActor target, int damage)
        {
            // Notify combat events that we're starting
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Attacking);
            
            if (isProjectileWeapon && projectilePrefab != null)
            {
                // Handle projectile weapon
                yield return attacker.StartCoroutine(HandleProjectileAttack(attacker, target, damage));
            }
            else
            {
                // Handle melee weapon
                yield return attacker.StartCoroutine(HandleMeleeAttack(attacker, target, damage));
            }
            
            // Notify that the action is complete
            CombatEvents.TriggerCombatActionAnimationsComplete(attacker, effectName);
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Idle);
        }
        
        private IEnumerator HandleMeleeAttack(CombatActor attacker, CombatActor target, int damage)
        {
            // Wait for the apex of the animation (when damage should be applied)
            yield return new WaitForSeconds(effectDelay);
            
            // Apply damage at the right moment
            if (handlesDamage && target.IsAlive)
            {
                int actualDamage = target.TakeDamage(damage);
                
                // Trigger events for UI updates
                CombatEvents.TriggerWeaponEffectTrigger(attacker, target, "DamageApex");
                CombatEvents.TriggerDamageDisplay(target.transform.position + Vector3.up, actualDamage, DamageType.Physical);
                
                Debug.Log($"?? {effectName}: {target.actorName} takes {actualDamage} damage at animation apex!");
            }
            
            // Spawn hit effect
            SpawnEffect(target.transform.position, hitEffect);
            PlaySound(attacker, impactSound);
            
            // Wait for effect to complete
            float remainingTime = effectDuration - effectDelay;
            if (remainingTime > 0)
            {
                yield return new WaitForSeconds(remainingTime);
            }
        }
        
        private IEnumerator HandleProjectileAttack(CombatActor attacker, CombatActor target, int damage)
        {
            // Wait a moment for draw animation
            yield return new WaitForSeconds(effectDelay * 0.5f);
            
            // Spawn projectile
            Vector3 spawnPoint = attacker.transform.position + Vector3.up + attacker.transform.forward * 0.5f;
            Vector3 direction = (target.transform.position - spawnPoint).normalized;
            
            GameObject projectile = Instantiate(projectilePrefab, spawnPoint, Quaternion.LookRotation(direction));
            
            // Trigger projectile spawn event
            CombatEvents.TriggerProjectileSpawn(attacker, effectName, spawnPoint, direction);
            
            // Setup simple projectile movement
            attacker.StartCoroutine(MoveProjectile(projectile, target, damage, attacker));
            
            Debug.Log($"?? {effectName}: Projectile launched from {attacker.actorName} toward {target.actorName}");
            
            // Wait for remaining effect duration
            yield return new WaitForSeconds(effectDuration - (effectDelay * 0.5f));
        }
        
        private IEnumerator MoveProjectile(GameObject projectile, CombatActor target, int damage, CombatActor attacker)
        {
            float lifetime = 5f;
            float elapsed = 0f;
            Vector3 startPos = projectile.transform.position;
            
            while (elapsed < lifetime && projectile != null && target != null && target.IsAlive)
            {
                float progress = elapsed / 2f; // 2 seconds to reach target
                Vector3 targetPos = target.transform.position + Vector3.up * 0.5f;
                
                // Simple linear interpolation toward target
                projectile.transform.position = Vector3.Lerp(startPos, targetPos, progress);
                projectile.transform.LookAt(targetPos);
                
                // Check if close enough to hit
                float distance = Vector3.Distance(projectile.transform.position, targetPos);
                if (distance < 0.3f)
                {
                    // Hit!
                    OnProjectileHit(projectile, target, damage, attacker);
                    yield break;
                }
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Cleanup if projectile didn't hit
            if (projectile != null)
            {
                Destroy(projectile);
            }
        }
        
        private void OnProjectileHit(GameObject projectile, CombatActor target, int damage, CombatActor attacker)
        {
            Vector3 hitPos = projectile.transform.position;
            
            // Apply damage
            if (handlesDamage && target.IsAlive)
            {
                int actualDamage = target.TakeDamage(damage);
                
                // Trigger events
                CombatEvents.TriggerProjectileHit(attacker, target, effectName, hitPos);
                CombatEvents.TriggerDamageDisplay(hitPos, actualDamage, DamageType.Physical);
                
                Debug.Log($"?? {effectName}: Projectile hits {target.actorName} for {actualDamage} damage!");
            }
            
            // Spawn hit effect and play sound
            SpawnEffect(hitPos, hitEffect);
            PlaySound(attacker, impactSound);
            
            // Destroy projectile
            Destroy(projectile);
        }
        
        private void SpawnEffect(Vector3 position, GameObject effectPrefab)
        {
            if (effectPrefab != null)
            {
                GameObject effect = Instantiate(effectPrefab, position, Quaternion.identity);
                Destroy(effect, 3f);
            }
        }
        
        private void PlaySound(CombatActor actor, AudioClip clip)
        {
            if (clip == null) return;
            
            AudioSource audioSource = actor.GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.PlayOneShot(clip, 0.8f);
            }
            else
            {
                // Fallback: play at position
                AudioSource.PlayClipAtPoint(clip, actor.transform.position, 0.8f);
            }
        }
        
        #if UNITY_EDITOR
        [Header("Editor Preview")]
        [Tooltip("Preview timing in editor")]
        public bool previewTiming = false;
        
        private void OnValidate()
        {
            if (previewTiming)
            {
                previewTiming = false;
                string weaponType = isProjectileWeapon ? "Projectile" : "Melee";
                Debug.Log($"?? {effectName} Preview:\n" +
                         $"Type: {weaponType}\n" +
                         $"Effect Delay: {effectDelay}s\n" +
                         $"Total Duration: {effectDuration}s\n" +
                         $"Damage Multiplier: {damageMultiplier}x + {bonusDamage}\n" +
                         $"Handles Damage: {handlesDamage}");
            }
        }
        #endif
    }
}