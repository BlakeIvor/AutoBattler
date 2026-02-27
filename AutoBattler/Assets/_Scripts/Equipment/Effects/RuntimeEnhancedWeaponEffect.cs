using UnityEngine;
using System.Collections;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Runtime implementation of EnhancedWeaponEffect
    /// </summary>
    public class RuntimeEnhancedWeaponEffect : IWeaponEffect, ICastEffect
    {
        private readonly EnhancedWeaponEffect data;
        private readonly EquipmentInstance equipment;
        
        public string EffectName => data.effectName;
        public string Description => data.description;
        
        public RuntimeEnhancedWeaponEffect(EnhancedWeaponEffect data, EquipmentInstance equipment)
        {
            this.data = data;
            this.equipment = equipment;
        }
        
        public void OnEquipped(EquipmentInstance equipment)
        {
            Debug.Log($"[RuntimeEnhancedWeaponEffect] {EffectName} equipped");
        }
        
        public void OnUnequipped(EquipmentInstance equipment)
        {
            Debug.Log($"[RuntimeEnhancedWeaponEffect] {EffectName} unequipped");
        }
        
        public int ModifyDamage(WeaponInstance weapon, CombatActor target, int baseDamage)
        {
            int modifiedDamage = Mathf.RoundToInt(baseDamage * data.damageMultiplier) + data.bonusDamage;
            return Mathf.Max(1, modifiedDamage);
        }
        
        public void OnCast(WeaponInstance weapon, CombatActor target)
        {
            CombatActor attacker = equipment.Owner;
            
            Debug.Log($"?? {EffectName} activated! {attacker.actorName} ? {target.actorName}");
            
            // Play attack sound immediately
            PlaySound(attacker, data.attackSound);
            
            // Start the enhanced effect coroutine
            attacker.StartCoroutine(ExecuteEnhancedEffect(attacker, target, weapon));
        }
        
        private IEnumerator ExecuteEnhancedEffect(CombatActor attacker, CombatActor target, WeaponInstance weapon)
        {
            // Notify combat events that we're starting
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Attacking);
            
            if (data.isProjectileWeapon && data.projectilePrefab != null)
            {
                // Handle projectile weapon
                yield return attacker.StartCoroutine(HandleProjectileAttack(attacker, target, weapon));
            }
            else
            {
                // Handle melee weapon
                yield return attacker.StartCoroutine(HandleMeleeAttack(attacker, target, weapon));
            }
            
            // Notify that the action is complete
            CombatEvents.TriggerCombatActionAnimationsComplete(attacker, EffectName);
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Idle);
        }
        
        private IEnumerator HandleMeleeAttack(CombatActor attacker, CombatActor target, WeaponInstance weapon)
        {
            // Wait for the apex of the animation (when damage should be applied)
            yield return new WaitForSeconds(data.effectDelay);
            
            // Apply damage at the right moment
            if (data.handlesDamage && target.IsAlive)
            {
                int baseDamage = weapon.AttackPower;
                int finalDamage = ModifyDamage(weapon, target, baseDamage);
                int actualDamage = target.TakeDamage(finalDamage);
                
                // Trigger events for UI updates
                CombatEvents.TriggerWeaponEffectTrigger(attacker, target, "DamageApex");
                CombatEvents.TriggerDamageDisplay(target.transform.position + Vector3.up, actualDamage, DamageType.Physical);
                
                Debug.Log($"?? {EffectName}: {target.actorName} takes {actualDamage} damage at animation apex!");
            }
            
            // Spawn hit effect
            SpawnEffect(target.transform.position, data.hitEffect);
            PlaySound(attacker, data.impactSound);
            
            // Wait for effect to complete
            float remainingTime = data.effectDuration - data.effectDelay;
            if (remainingTime > 0)
            {
                yield return new WaitForSeconds(remainingTime);
            }
        }
        
        private IEnumerator HandleProjectileAttack(CombatActor attacker, CombatActor target, WeaponInstance weapon)
        {
            // Wait a moment for draw animation
            yield return new WaitForSeconds(data.effectDelay * 0.5f);
            
            // Spawn projectile
            Vector3 spawnPoint = attacker.transform.position + Vector3.up + attacker.transform.forward * 0.5f;
            Vector3 direction = (target.transform.position - spawnPoint).normalized;
            
            GameObject projectile = Object.Instantiate(data.projectilePrefab, spawnPoint, Quaternion.LookRotation(direction));
            
            // Trigger projectile spawn event
            CombatEvents.TriggerProjectileSpawn(attacker, EffectName, spawnPoint, direction);
            
            // Setup simple projectile movement
            attacker.StartCoroutine(MoveProjectile(projectile, target, weapon, attacker));
            
            Debug.Log($"?? {EffectName}: Projectile launched from {attacker.actorName} toward {target.actorName}");
            
            // Wait for remaining effect duration
            yield return new WaitForSeconds(data.effectDuration - (data.effectDelay * 0.5f));
        }
        
        private IEnumerator MoveProjectile(GameObject projectile, CombatActor target, WeaponInstance weapon, CombatActor attacker)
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
                    OnProjectileHit(projectile, target, weapon, attacker);
                    yield break;
                }
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Cleanup if projectile didn't hit
            if (projectile != null)
            {
                Object.Destroy(projectile);
            }
        }
        
        private void OnProjectileHit(GameObject projectile, CombatActor target, WeaponInstance weapon, CombatActor attacker)
        {
            Vector3 hitPos = projectile.transform.position;
            
            // Apply damage
            if (data.handlesDamage && target.IsAlive)
            {
                int baseDamage = weapon.AttackPower;
                int finalDamage = ModifyDamage(weapon, target, baseDamage);
                int actualDamage = target.TakeDamage(finalDamage);
                
                // Trigger events
                CombatEvents.TriggerProjectileHit(attacker, target, EffectName, hitPos);
                CombatEvents.TriggerDamageDisplay(hitPos, actualDamage, DamageType.Physical);
                
                Debug.Log($"?? {EffectName}: Projectile hits {target.actorName} for {actualDamage} damage!");
            }
            
            // Spawn hit effect and play sound
            SpawnEffect(hitPos, data.hitEffect);
            PlaySound(attacker, data.impactSound);
            
            // Destroy projectile
            Object.Destroy(projectile);
        }
        
        private void SpawnEffect(Vector3 position, GameObject effectPrefab)
        {
            if (effectPrefab != null)
            {
                GameObject effect = Object.Instantiate(effectPrefab, position, Quaternion.identity);
                Object.Destroy(effect, 3f);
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
    }
}