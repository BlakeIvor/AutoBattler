using UnityEngine;
using System.Collections;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Runtime implementation of WoodenSwordEffect
    /// Properly integrates with CharacterVisual sprite resolver system
    /// </summary>
    public class RuntimeWoodenSwordEffect : IWeaponEffect, ICastEffect
    {
        private readonly WoodenSwordEffect data;
        private readonly EquipmentInstance equipment;
        
        public string EffectName => data.effectName;
        public string Description => data.description;
        
        public RuntimeWoodenSwordEffect(WoodenSwordEffect data, EquipmentInstance equipment)
        {
            this.data = data;
            this.equipment = equipment;
        }
        
        public void OnEquipped(EquipmentInstance equipment)
        {
            Debug.Log($"[RuntimeWoodenSwordEffect] {EffectName} equipped");
        }
        
        public void OnUnequipped(EquipmentInstance equipment)
        {
            Debug.Log($"[RuntimeWoodenSwordEffect] {EffectName} unequipped");
        }
        
        public int ModifyDamage(WeaponInstance weapon, CombatActor target, int baseDamage)
        {
            int modifiedDamage = Mathf.RoundToInt(baseDamage * data.damageMultiplier) + data.bonusDamage;
            return Mathf.Max(1, modifiedDamage);
        }
        
        public void OnCast(WeaponInstance weapon, CombatActor target)
        {
            CombatActor attacker = equipment.Owner;
            
            Debug.Log($"🗡️ Wooden Sword Attack! {attacker.actorName} attacks {target.actorName}");
            
            // Play swing sound immediately
            PlaySound(attacker, data.swingSound);
            
            // Start the wooden sword animation sequence
            attacker.StartCoroutine(WoodenSwordAttackSequence(attacker, target, weapon));
        }
        
        private IEnumerator WoodenSwordAttackSequence(CombatActor attacker, CombatActor target, WeaponInstance weapon)
        {
            // Notify combat system
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Attacking);
            
            // Wait for the damage apex (when the sword hits)
            yield return new WaitForSeconds(data.damageApexTime);
            
            // Apply damage at the apex
            if (target.IsAlive)
            {
                int baseDamage = weapon.AttackPower;
                int finalDamage = ModifyDamage(weapon, target, baseDamage);
                int actualDamage = target.TakeDamage(finalDamage);
                
                // Trigger combat events
                CombatEvents.TriggerWeaponEffectTrigger(attacker, target, "SwordApex");
                CombatEvents.TriggerDamageDisplay(target.transform.position + Vector3.up, actualDamage, DamageType.Physical);
                
                Debug.Log($"⚔️ Wooden Sword: {target.actorName} takes {actualDamage} damage at animation apex!");
                
                // Spawn wood chip particles
                if (data.woodChipEffect != null)
                {
                    Vector3 hitPosition = target.transform.position + Vector3.up;
                    GameObject chips = Object.Instantiate(data.woodChipEffect, hitPosition, Random.rotation);
                    Object.Destroy(chips, 2f);
                }
                
                // Play wooden impact sound
                PlaySound(attacker, data.woodHitSound);
                
                // Apply glow effect to the sword
                if (data.glowOnHit)
                {
                    ApplyWeaponGlowEffect(attacker, weapon);
                }
            }
            
            // Wait for remaining animation time
            float remainingTime = data.animationDuration - data.damageApexTime;
            if (remainingTime > 0)
            {
                yield return new WaitForSeconds(remainingTime);
            }
            
            // Notify completion
            CombatEvents.TriggerCombatActionAnimationsComplete(attacker, "WoodenSwordAttack");
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Idle);
        }
        
        private void ApplyWeaponGlowEffect(CombatActor attacker, WeaponInstance weapon)
        {
            // Get the weapon sprite renderer through CharacterVisual system
            SpriteRenderer weaponRenderer = GetWeaponRenderer(attacker, weapon);
            if (weaponRenderer != null)
            {
                attacker.StartCoroutine(GlowEffect(weaponRenderer));
            }
            else
            {
                Debug.LogWarning($"[{EffectName}] Cannot find weapon sprite renderer for glow effect!");
            }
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
            
            // Determine if this is primary or secondary weapon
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
            return weaponResolver.GetComponent<SpriteRenderer>();
        }
        
        private IEnumerator GlowEffect(SpriteRenderer sprite)
        {
            Color originalColor = sprite.color;
            float glowDuration = 0.3f;
            float elapsed = 0f;
            
            // Glow up
            while (elapsed < glowDuration * 0.5f)
            {
                float progress = elapsed / (glowDuration * 0.5f);
                sprite.color = Color.Lerp(originalColor, data.glowColor, progress * 0.5f);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Glow down
            elapsed = 0f;
            while (elapsed < glowDuration * 0.5f)
            {
                float progress = elapsed / (glowDuration * 0.5f);
                sprite.color = Color.Lerp(data.glowColor, originalColor, progress);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            sprite.color = originalColor;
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
                AudioSource.PlayClipAtPoint(clip, actor.transform.position, 0.8f);
            }
        }
    }
}