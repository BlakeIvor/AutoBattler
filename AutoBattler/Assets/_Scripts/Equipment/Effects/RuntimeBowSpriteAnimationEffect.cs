using UnityEngine;
using System.Collections;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Runtime implementation of BowSpriteAnimationEffect
    /// Properly integrates with CharacterVisual sprite resolver system
    /// </summary>
    public class RuntimeBowSpriteAnimationEffect : IWeaponEffect, ICastEffect
    {
        private readonly BowSpriteAnimationEffect data;
        private readonly EquipmentInstance equipment;
        
        public string EffectName => data.effectName;
        public string Description => data.description;
        
        public RuntimeBowSpriteAnimationEffect(BowSpriteAnimationEffect data, EquipmentInstance equipment)
        {
            this.data = data;
            this.equipment = equipment;
        }
        
        public void OnEquipped(EquipmentInstance equipment)
        {
            Debug.Log($"[RuntimeBowSpriteAnimationEffect] {EffectName} equipped");
        }
        
        public void OnUnequipped(EquipmentInstance equipment)
        {
            Debug.Log($"[RuntimeBowSpriteAnimationEffect] {EffectName} unequipped");
        }
        
        public int ModifyDamage(WeaponInstance weapon, CombatActor target, int baseDamage)
        {
            // Bow doesn't modify damage directly - projectile handles it
            return baseDamage;
        }
        
        public void OnCast(WeaponInstance weapon, CombatActor target)
        {
            CombatActor attacker = equipment.Owner;
            
            Debug.Log($"🏹 Bow Animation Attack! {attacker.actorName} draws bow with {data.bowAnimationSprites?.Length ?? 0} frames");
            
            // Validate we have sprites to animate
            if (data.bowAnimationSprites == null || data.bowAnimationSprites.Length == 0)
            {
                Debug.LogWarning($"[{EffectName}] No bow animation sprites assigned! Skipping animation.");
                return;
            }
            
            // Get the weapon sprite renderer through CharacterVisual system
            SpriteRenderer weaponRenderer = GetWeaponRenderer(attacker, weapon);
            if (weaponRenderer == null)
            {
                Debug.LogWarning($"[{EffectName}] Cannot find weapon sprite renderer for animation!");
                return;
            }
            
            // Start the bow animation
            attacker.StartCoroutine(PlayBowSpriteAnimation(attacker, target, weaponRenderer, weapon));
        }
        
        private SpriteRenderer GetWeaponRenderer(CombatActor attacker, WeaponInstance weapon)
        {
            // Get CharacterVisual component
            CharacterVisual characterVisual = attacker.characterVisual;
            if (characterVisual == null)
            {
                Debug.LogWarning($"[{EffectName}] No CharacterVisual found on {attacker.name}!");
                return null;
            }
            
            // Determine if this is primary or secondary weapon based on the weapon data
            ItemData weaponData = weapon.ItemData;
            bool isPrimary = (weaponData.itemType == ItemTypes.Primary);
            
            // Get the appropriate weapon resolver
            var weaponResolver = isPrimary ? characterVisual.primaryWeaponResolver : characterVisual.secondaryWeaponResolver;
            if (weaponResolver == null)
            {
                Debug.LogWarning($"[{EffectName}] No {(isPrimary ? "primary" : "secondary")} weapon resolver found!");
                return null;
            }
            
            // Get the sprite renderer from the weapon resolver
            SpriteRenderer weaponRenderer = weaponResolver.GetComponent<SpriteRenderer>();
            if (weaponRenderer == null)
            {
                Debug.LogWarning($"[{EffectName}] No SpriteRenderer found on weapon resolver!");
                return null;
            }
            
            return weaponRenderer;
        }
        
        private IEnumerator PlayBowSpriteAnimation(CombatActor attacker, CombatActor target, SpriteRenderer weaponRenderer, WeaponInstance weapon)
        {
            // Notify combat system
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Attacking);
            
            // Store original sprite to restore later
            Sprite originalSprite = weaponRenderer.sprite;
            
            // Start delay
            if (data.startDelay > 0)
            {
                yield return new WaitForSeconds(data.startDelay);
            }
            
            // Play draw sound
            PlayBowSound(attacker, data.drawSound);
            
            // Calculate timing for projectile spawn (usually at the end of draw animation)
            float projectileSpawnFrame = Mathf.Max(0, data.bowAnimationSprites.Length - 2);
            
            // Get damage to apply when projectile hits
            int weaponDamage = weapon.AttackPower;
            
            // Animate through all sprites
            for (int i = 0; i < data.bowAnimationSprites.Length; i++)
            {
                if (data.bowAnimationSprites[i] != null)
                {
                    weaponRenderer.sprite = data.bowAnimationSprites[i];
                    Debug.Log($"[{EffectName}] Frame {i + 1}/{data.bowAnimationSprites.Length}: {data.bowAnimationSprites[i].name}");
                }
                
                // Check if we should spawn projectile at this frame
                if (i == projectileSpawnFrame)
                {
                    SpawnBowProjectile(attacker, target, weaponDamage, weaponRenderer.transform);
                    PlayBowSound(attacker, data.releaseSound);
                    
                    // Trigger projectile spawn event
                    Vector3 spawnPoint = weaponRenderer.transform.position + weaponRenderer.transform.right * 0.5f; // Use right since weapons face right
                    Vector3 direction = (target.transform.position - spawnPoint).normalized;
                    CombatEvents.TriggerProjectileSpawn(attacker, "Arrow", spawnPoint, direction);
                }
                
                // Wait for frame duration
                yield return new WaitForSeconds(data.frameRate);
            }
            
            // Restore sprite state
            if (data.loopOnce && originalSprite != null)
            {
                weaponRenderer.sprite = originalSprite;
                Debug.Log($"[{EffectName}] Animation complete, restored to: {originalSprite.name}");
            }
            else if (!data.loopOnce && data.bowAnimationSprites.Length > 0)
            {
                // Stay on the last frame if not looping
                weaponRenderer.sprite = data.bowAnimationSprites[data.bowAnimationSprites.Length - 1];
                Debug.Log($"[{EffectName}] Animation complete, staying on: {data.bowAnimationSprites[data.bowAnimationSprites.Length - 1].name}");
            }
            
            // Spawn completion effect
            SpawnCompletionEffect(weaponRenderer.transform);
            
            // End delay
            if (data.endDelay > 0)
            {
                yield return new WaitForSeconds(data.endDelay);
            }
            
            // Notify animation completion
            CombatEvents.TriggerCombatActionAnimationsComplete(attacker, "BowAttack");
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Idle);
        }
        
        private void SpawnBowProjectile(CombatActor attacker, CombatActor target, int damage, Transform weaponTransform)
        {
            if (data.arrowPrefab == null) return;
            
            // Calculate spawn position (bow tip)
            Vector3 spawnPos = weaponTransform.position + weaponTransform.right * 0.8f; // Arrows spawn from bow tip
            Vector3 direction = (target.transform.position - spawnPos).normalized;
            
            // Spawn arrow
            GameObject arrow = Object.Instantiate(data.arrowPrefab, spawnPos, Quaternion.LookRotation(direction));
            
            // Start simple arrow movement
            attacker.StartCoroutine(MoveArrow(arrow, target, damage, attacker));
            
            Debug.Log($"🏹 Arrow fired from {attacker.actorName} toward {target.actorName} with {damage} damage");
        }
        
        private IEnumerator MoveArrow(GameObject arrow, CombatActor target, int damage, CombatActor attacker)
        {
            float speed = 10f;
            float lifetime = 5f;
            float elapsed = 0f;
            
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
                Object.Destroy(arrow);
            }
        }
        
        private void OnArrowHit(GameObject arrow, CombatActor target, int damage, CombatActor attacker)
        {
            Vector3 hitPos = arrow.transform.position;
            
            // Apply damage
            if (target != null && target.IsAlive)
            {
                int actualDamage = target.TakeDamage(damage);
                
                // Trigger events
                CombatEvents.TriggerProjectileHit(attacker, target, "Arrow", hitPos);
                CombatEvents.TriggerDamageDisplay(hitPos, actualDamage, DamageType.Physical);
                
                Debug.Log($"🎯 Arrow hits {target.actorName} for {actualDamage} damage!");
            }
            
            // Spawn hit effect
            SpawnCompletionEffect(arrow.transform);
            
            // Destroy arrow
            Object.Destroy(arrow);
        }
        
        private void PlayBowSound(CombatActor attacker, AudioClip clip)
        {
            if (clip == null) return;
            
            AudioSource audioSource = attacker.GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.PlayOneShot(clip, data.soundVolume);
                Debug.Log($"[{EffectName}] Playing bow sound: {clip.name}");
            }
            else
            {
                // Create temporary audio source
                GameObject tempAudio = new GameObject("TempBowAudio");
                tempAudio.transform.position = attacker.transform.position;
                AudioSource tempSource = tempAudio.AddComponent<AudioSource>();
                tempSource.clip = clip;
                tempSource.volume = data.soundVolume;
                tempSource.Play();
                
                // Destroy after sound finishes
                Object.Destroy(tempAudio, clip.length + 0.1f);
                Debug.Log($"[{EffectName}] Playing bow sound: {clip.name} (temp audio source)");
            }
        }
        
        private void SpawnCompletionEffect(Transform weaponTransform)
        {
            if (data.completionEffect != null)
            {
                Vector3 effectPosition = weaponTransform.position + data.effectOffset;
                GameObject effect = Object.Instantiate(data.completionEffect, effectPosition, weaponTransform.rotation);
                
                // Auto-destroy effect after 3 seconds
                Object.Destroy(effect, 3f);
                
                Debug.Log($"[{EffectName}] Spawned completion effect at {effectPosition}");
            }
        }
    }
}