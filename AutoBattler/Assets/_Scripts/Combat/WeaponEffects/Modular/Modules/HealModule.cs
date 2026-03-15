using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Module that applies healing instead of (or in addition to) damage.
    /// Perfect for healing potions, vampiric attacks, or team support abilities.
    /// </summary>
    [CreateAssetMenu(fileName = "HealModule", menuName = "Combat/Weapon Modules/Heal Module")]
    public class HealModule : ModularWeaponModule
    {
        [Header("Heal Settings")]
        [Tooltip("True = Base heal off the weapon's effectValue/AttackPower. False = Use Flat Heal Amount")]
        public bool scaleWithWeaponPower = true;
        
        [Tooltip("Multiplier if scaling with weapon power (1.0 = heal equals attack power)")]
        public float healMultiplier = 1f;
        
        [Tooltip("Flat heal amount (used as base if not scaling, or bonus if scaling)")]
        public int flatHealAmount = 10;
        
        [Header("Targeting")]
        [Tooltip("Who should receive the heal?")]
        public HealTarget healTarget = HealTarget.Self;
        
        [Header("Effects")]
        [Tooltip("Particle effect on heal")]
        public GameObject healEffect;
        
        [Tooltip("Sound to play on heal")]
        public AudioClip healSound;
        
        [Tooltip("Volume for heal sound")]
        [Range(0f, 1f)]
        public float soundVolume = 0.8f;
        
        public enum HealTarget
        {
            Self,          // Just the attacker
            AllAllies,     // All actors on the attacker's team
            CurrentTarget  // The targeted actor (e.g. throwing a heal potion at an ally)
        }
        
        public override void Execute(ModularWeaponContext context)
        {
            // Calculate heal amount
            int healAmount = CalculateHealAmount(context);
            
            // Determine who gets healed
            List<CombatActor> targetsToHeal = new List<CombatActor>();
            
            switch (healTarget)
            {
                case HealTarget.Self:
                    if (context.attacker != null && context.attacker.IsAlive)
                        targetsToHeal.Add(context.attacker);
                    break;
                    
                case HealTarget.CurrentTarget:
                    if (context.target != null && context.target.IsAlive)
                        targetsToHeal.Add(context.target);
                    break;
                    
                case HealTarget.AllAllies:
                    CombatManager encounter = Object.FindFirstObjectByType<CombatManager>();
                    if (encounter != null)
                    {
                        if (context.attacker.isPlayer)
                        {
                            if (encounter.player != null && encounter.player.IsAlive)
                                targetsToHeal.Add(encounter.player);
                            // Add logic here later if player gets allies
                        }
                        else
                        {
                            var aliveEnemies = encounter.enemies.Where(e => e != null && e.IsAlive).ToList();
                            targetsToHeal.AddRange(aliveEnemies);
                        }
                    }
                    break;
            }
            
            // Apply the heal and effects
            foreach (var target in targetsToHeal)
            {
                target.Heal(healAmount);
                
                if (context.canShowEffects)
                {
                    SpawnHealEffects(target);
                }
            }
            
            // Play sound once per execution
            if (targetsToHeal.Count > 0 && context.canShowEffects)
            {
                PlayHealSound(context);
                Debug.Log($"[{moduleName}] Applied {healAmount} healing to {targetsToHeal.Count} target(s)");
            }
        }
        
        /// <summary>
        /// Calculate the final heal amount
        /// </summary>
        private int CalculateHealAmount(ModularWeaponContext context)
        {
            int healAmount = flatHealAmount;
            
            if (scaleWithWeaponPower)
            {
                healAmount += Mathf.RoundToInt(context.baseDamage * healMultiplier);
            }
            
            return Mathf.Max(1, healAmount); // Minimum 1 heal if executed
        }
        
        /// <summary>
        /// Spawn visual healing effects
        /// </summary>
        private void SpawnHealEffects(CombatActor target)
        {
            if (healEffect != null)
            {
                Vector3 effectPos = target.transform.position + Vector3.up * 0.5f;
                SpawnEffect(effectPos, healEffect);
            }
        }
        
        /// <summary>
        /// Play heal sound effect
        /// </summary>
        private void PlayHealSound(ModularWeaponContext context)
        {
            if (healSound != null && context.canPlaySounds)
            {
                PlayAudio(context, healSound, soundVolume);
            }
        }
    }
}