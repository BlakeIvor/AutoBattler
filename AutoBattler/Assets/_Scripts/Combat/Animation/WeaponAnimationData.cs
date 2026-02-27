using UnityEngine;
using UnityEngine.Timeline;
using System.Collections.Generic;
using System;

namespace AutoBattlerCombat
{
    /// <summary>
    /// ScriptableObject that defines animation data for weapons and items.
    /// Allows designers to easily configure animations with precise timing.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponAnimationData", menuName = "Combat/Animation/Weapon Animation Data")]
    public class WeaponAnimationData : ScriptableObject
    {
        [Header("Basic Info")]
        [Tooltip("Name of this animation set")]
        public string animationSetName;
        
        [Tooltip("Type of weapon this animation is for")]
        public WeaponType weaponType = WeaponType.Sword;
        
        [Header("Character Animation")]
        [Tooltip("Animation clip for the character's body/rig")]
        public AnimationClip characterAnimation;
        
        [Tooltip("Animator trigger name for character animation")]
        public string characterAnimationTrigger = "Attack";
        
        [Header("Item Animation")]
        [Tooltip("Animation clip for the weapon item itself")]
        public AnimationClip itemAnimation;
        
        [Tooltip("Sprites for frame-by-frame weapon animation (alternative to clip)")]
        public Sprite[] itemAnimationSprites;
        
        [Tooltip("Frame rate for sprite animation")]
        public float spriteFrameRate = 12f;
        
        [Header("Animation Timing")]
        [Tooltip("Total duration of the animation in seconds")]
        public float totalDuration = 1f;
        
        [Tooltip("Animation events that trigger at specific times")]
        public List<AnimationTiming> animationEvents;
        
        [Header("Effects")]
        [Tooltip("Particle effects to spawn during animation")]
        public List<EffectTiming> visualEffects;
        
        [Tooltip("Sound effects to play during animation")]
        public List<SoundTiming> soundEffects;
        
        [Header("Optional Timeline")]
        [Tooltip("Timeline asset for complex multi-track animations")]
        public TimelineAsset timelineAsset;
        
        #region Validation
        
        private void OnValidate()
        {
            // Ensure timing events are sorted by time
            if (animationEvents != null)
            {
                animationEvents.Sort((a, b) => a.triggerTime.CompareTo(b.triggerTime));
            }
            
            // Auto-set animation set name from asset name
            if (string.IsNullOrEmpty(animationSetName))
            {
                animationSetName = name;
            }
        }
        
        #endregion
        
        #region Helper Methods
        
        /// <summary>
        /// Get all events that should trigger at or before the given time
        /// </summary>
        public List<AnimationTiming> GetEventsUpToTime(float currentTime)
        {
            var events = new List<AnimationTiming>();
            foreach (var evt in animationEvents)
            {
                if (evt.triggerTime <= currentTime)
                    events.Add(evt);
            }
            return events;
        }
        
        /// <summary>
        /// Get the damage application timing (when damage should actually be dealt)
        /// </summary>
        public float GetDamageApplicationTime()
        {
            var damageEvent = animationEvents.Find(e => e.eventType == AnimationEventType.DamageApplication);
            return damageEvent?.triggerTime ?? (totalDuration * 0.6f); // Default to 60% through animation
        }
        
        /// <summary>
        /// Get the projectile spawn timing (when projectiles should be launched)
        /// </summary>
        public float GetProjectileSpawnTime()
        {
            var projectileEvent = animationEvents.Find(e => e.eventType == AnimationEventType.ProjectileSpawn);
            return projectileEvent?.triggerTime ?? (totalDuration * 0.5f); // Default to 50% through animation
        }
        
        #endregion
    }
    
    [System.Serializable]
    public class AnimationTiming
    {
        [Tooltip("When this event should trigger (in seconds from start)")]
        public float triggerTime;
        
        [Tooltip("Type of animation event")]
        public AnimationEventType eventType;
        
        [Tooltip("Custom event name for special behaviors")]
        public string customEventName;
        
        [Tooltip("Normalized time (0-1) for events that need it")]
        [Range(0f, 1f)]
        public float normalizedTime;
        
        [Tooltip("Additional parameters for the event")]
        public string parameters;
    }
    
    [System.Serializable]
    public class EffectTiming
    {
        [Tooltip("When to spawn this effect")]
        public float triggerTime;
        
        [Tooltip("Effect prefab to spawn")]
        public GameObject effectPrefab;
        
        [Tooltip("Where to spawn relative to the character")]
        public EffectSpawnLocation spawnLocation = EffectSpawnLocation.WeaponTip;
        
        [Tooltip("Custom offset for effect position")]
        public Vector3 positionOffset = Vector3.zero;
        
        [Tooltip("Duration before auto-destroying effect")]
        public float duration = 3f;
    }
    
    [System.Serializable]
    public class SoundTiming
    {
        [Tooltip("When to play this sound")]
        public float triggerTime;
        
        [Tooltip("Sound clip to play")]
        public AudioClip audioClip;
        
        [Tooltip("Volume for this sound")]
        [Range(0f, 1f)]
        public float volume = 1f;
        
        [Tooltip("Should this sound play even if other sounds are playing?")]
        public bool allowOverlap = true;
    }
    
    public enum WeaponType
    {
        Sword,
        Bow,
        Staff,
        Axe,
        Dagger,
        Mace,
        Spear,
        Crossbow,
        Wand
    }
    
    public enum AnimationEventType
    {
        DamageApplication,    // When damage should be applied to target
        ProjectileSpawn,      // When projectiles should be created
        EffectTrigger,        // Generic effect trigger
        SoundCue,            // Audio cue
        ItemAction,          // Item-specific action
        AnimationApex,       // Peak/climax of animation
        Custom               // Custom event with name
    }
    
    public enum EffectSpawnLocation
    {
        Character,           // At character center
        WeaponTip,          // At weapon tip/end
        Target,             // At target location
        Ground,             // On ground below character
        Custom              // Use custom offset
    }
}