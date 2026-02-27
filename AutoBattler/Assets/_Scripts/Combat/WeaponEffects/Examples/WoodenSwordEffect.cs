using UnityEngine;
using System.Collections;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Example implementation of a complete weapon: Wooden Sword.
    /// Demonstrates how to create a weapon with character animation, item animation,
    /// precise timing, and integration with the combat system.
    /// 
    /// This shows what a designer would get when creating a "wooden_sword" 
    /// with swing animation and damage at the apex.
    /// </summary>
    [CreateAssetMenu(fileName = "WoodenSwordEffect", menuName = "Combat/Weapon Effects/Examples/Wooden Sword")]
    public class WoodenSwordEffect : CustomWeaponEffect
    {
        [Header("Wooden Sword Timing")]
        [Tooltip("When during the animation damage should be applied (seconds)")]
        public float damageApexTime = 0.6f;
        
        [Tooltip("Total duration of the sword animation")]
        public float animationDuration = 1f;
        
        [Header("Wooden Sword Specific")]
        [Tooltip("Extra effects that make this feel like a wooden weapon")]
        public GameObject woodChipEffect;
        
        [Tooltip("Sound when wood hits target")]
        public AudioClip woodHitSound;
        
        [Tooltip("Sound when swinging the sword")]
        public AudioClip swingSound;
        
        [Tooltip("Should the sword glow slightly on hit?")]
        public bool glowOnHit = true;
        
        [Tooltip("Color for the hit glow effect")]
        public Color glowColor = Color.yellow;
        
        [Header("Damage Settings")]
        [Tooltip("Damage multiplier")]
        public float damageMultiplier = 1f;
        
        [Tooltip("Bonus damage")]
        public int bonusDamage = 0;
        
        private void Awake()
        {
            // Set up the wooden sword's default configuration
            handlesDamage = true; // This effect handles damage application
        }
        
        public override bool HandlesDamage()
        {
            return true;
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
            
            Debug.Log($"??? Wooden Sword Attack! {attackerActor.actorName} attacks {targetActor.actorName} for {finalDamage} potential damage");
            
            // Play swing sound immediately
            PlaySound(attackerActor, swingSound);
            
            // Start the wooden sword animation sequence
            attackerActor.StartCoroutine(WoodenSwordAttackSequence(attackerActor, targetActor, finalDamage));
        }
        
        private IEnumerator WoodenSwordAttackSequence(CombatActor attacker, CombatActor target, int damage)
        {
            // Notify combat system
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Attacking);
            
            // Wait for the damage apex (when the sword hits)
            yield return new WaitForSeconds(damageApexTime);
            
            // Apply damage at the apex
            if (target.IsAlive)
            {
                int actualDamage = target.TakeDamage(damage);
                
                // Trigger combat events
                CombatEvents.TriggerWeaponEffectTrigger(attacker, target, "SwordApex");
                CombatEvents.TriggerDamageDisplay(target.transform.position + Vector3.up, actualDamage, DamageType.Physical);
                
                Debug.Log($"?? Wooden Sword: {target.actorName} takes {actualDamage} damage at animation apex!");
                
                // Spawn wood chip particles
                if (woodChipEffect != null)
                {
                    Vector3 hitPosition = target.transform.position + Vector3.up;
                    GameObject chips = Instantiate(woodChipEffect, hitPosition, Random.rotation);
                    Destroy(chips, 2f);
                }
                
                // Play wooden impact sound
                PlaySound(attacker, woodHitSound);
                
                // Apply glow effect to the sword
                if (glowOnHit)
                {
                    ApplyWeaponGlowEffect(attacker);
                }
            }
            
            // Wait for remaining animation time
            float remainingTime = animationDuration - damageApexTime;
            if (remainingTime > 0)
            {
                yield return new WaitForSeconds(remainingTime);
            }
            
            // Notify completion
            CombatEvents.TriggerCombatActionAnimationsComplete(attacker, "WoodenSwordAttack");
            CombatEvents.TriggerCombatPhaseChanged(attacker, CombatPhase.Idle);
        }
        
        private void ApplyWeaponGlowEffect(CombatActor attacker)
        {
            // Find the weapon visual
            Transform weaponMount = attacker.transform.Find("WeaponMount");
            if (weaponMount != null)
            {
                SpriteRenderer weaponSprite = weaponMount.GetComponentInChildren<SpriteRenderer>();
                if (weaponSprite != null)
                {
                    attacker.StartCoroutine(GlowEffect(weaponSprite));
                }
            }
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
                sprite.color = Color.Lerp(originalColor, glowColor, progress * 0.5f);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Glow down
            elapsed = 0f;
            while (elapsed < glowDuration * 0.5f)
            {
                float progress = elapsed / (glowDuration * 0.5f);
                sprite.color = Color.Lerp(glowColor, originalColor, progress);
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
        
        #if UNITY_EDITOR
        /// <summary>
        /// Editor helper to quickly test the wooden sword
        /// </summary>
        [ContextMenu("Test Wooden Sword")]
        private void TestWoodenSword()
        {
            Debug.Log("??? Wooden Sword Test:\n" +
                     $"Animation Duration: {animationDuration}s\n" +
                     $"Damage Timing: {damageApexTime}s\n" +
                     $"Has Wood Chips: {(woodChipEffect != null ? "Yes" : "No")}\n" +
                     $"Has Hit Sound: {(woodHitSound != null ? "Yes" : "No")}\n" +
                     $"Glow Effect: {(glowOnHit ? "Enabled" : "Disabled")}\n" +
                     $"Damage Multiplier: {damageMultiplier}x + {bonusDamage}");
        }
        #endif
    }
}