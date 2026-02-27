using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using System.Collections;
using System.Collections.Generic;
using System;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Advanced animation controller that manages both character and item animations.
    /// Provides precise timing control and event coordination for production-quality combat.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CombatAnimationController : MonoBehaviour
    {
        [Header("Animation Setup")]
        [SerializeField] private Animator characterAnimator;
        [SerializeField] private PlayableDirector timelineDirector;
        
        [Header("Item Mount Points")]
        [SerializeField] private Transform weaponMount;
        [SerializeField] private Transform shieldMount;
        [SerializeField] private Transform projectileSpawnPoint;
        
        [Header("Default Animations")]
        [SerializeField] private WeaponAnimationData defaultMeleeAnimation;
        [SerializeField] private WeaponAnimationData defaultRangedAnimation;
        
        private CombatActor combatActor;
        private Dictionary<ItemTypes, ItemAnimationController> itemAnimators = new Dictionary<ItemTypes, ItemAnimationController>();
        private Coroutine currentAnimationCoroutine;
        private WeaponAnimationData currentAnimationData;
        private CombatActor currentTarget;
        private Action<string> onAnimationComplete;
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            combatActor = GetComponent<CombatActor>();
            
            if (characterAnimator == null)
                characterAnimator = GetComponent<Animator>();
                
            if (timelineDirector == null)
                timelineDirector = GetComponent<PlayableDirector>();
                
            SetupItemAnimators();
        }
        
        private void OnEnable()
        {
            CombatEvents.OnAnimationMarker += OnAnimationMarkerReceived;
            GameEvents.OnEquipmentChanged += OnEquipmentChanged;
        }
        
        private void OnDisable()
        {
            CombatEvents.OnAnimationMarker -= OnAnimationMarkerReceived;
            GameEvents.OnEquipmentChanged -= OnEquipmentChanged;
            
            if (currentAnimationCoroutine != null)
            {
                StopCoroutine(currentAnimationCoroutine);
            }
        }
        
        #endregion
        
        #region Setup
        
        private void SetupItemAnimators()
        {
            // Create item animation controllers for each equipment slot
            CreateItemAnimator(ItemTypes.Primary, weaponMount);
            CreateItemAnimator(ItemTypes.Secondary, shieldMount);
        }
        
        private void CreateItemAnimator(ItemTypes itemType, Transform mountPoint)
        {
            var itemAnimController = new ItemAnimationController(itemType, mountPoint, this);
            itemAnimators[itemType] = itemAnimController;
        }
        
        #endregion
        
        #region Public Animation API
        
        /// <summary>
        /// Play a weapon attack animation with full timing coordination
        /// </summary>
        public void PlayWeaponAttack(CombatActor target, bool isPrimary, Action<string> onComplete = null)
        {
            // Get weapon data to determine animation
            ItemData weaponData = combatActor.GetEquippedItem(isPrimary ? ItemTypes.Primary : ItemTypes.Secondary);
            WeaponAnimationData animData = GetAnimationDataForWeapon(weaponData);
            
            PlayAnimation(animData, target, weaponData?.displayName ?? "Attack", onComplete);
        }
        
        /// <summary>
        /// Play a custom animation with specific animation data
        /// </summary>
        public void PlayAnimation(WeaponAnimationData animationData, CombatActor target, string actionName, Action<string> onComplete = null)
        {
            if (animationData == null)
            {
                Debug.LogWarning($"[{name}] No animation data provided for action: {actionName}");
                onComplete?.Invoke(actionName);
                return;
            }
            
            // Stop any current animation
            if (currentAnimationCoroutine != null)
            {
                StopCoroutine(currentAnimationCoroutine);
            }
            
            currentAnimationData = animationData;
            currentTarget = target;
            onAnimationComplete = onComplete;
            
            // Start the comprehensive animation sequence
            currentAnimationCoroutine = StartCoroutine(ExecuteFullAnimation(animationData, target, actionName));
        }
        
        /// <summary>
        /// Stop all current animations
        /// </summary>
        public void StopAllAnimations()
        {
            if (currentAnimationCoroutine != null)
            {
                StopCoroutine(currentAnimationCoroutine);
                currentAnimationCoroutine = null;
            }
            
            if (timelineDirector != null)
                timelineDirector.Stop();
                
            if (characterAnimator != null)
                characterAnimator.SetTrigger("Stop");
            
            foreach (var itemAnimator in itemAnimators.Values)
            {
                itemAnimator.StopAnimation();
            }
        }
        
        #endregion
        
        #region Animation Execution
        
        private IEnumerator ExecuteFullAnimation(WeaponAnimationData animData, CombatActor target, string actionName)
        {
            Debug.Log($"[{name}] Starting animation: {actionName} with {animData.animationSetName}");
            
            // Phase 1: Start animations
            StartCharacterAnimation(animData);
            StartItemAnimations(animData);
            
            // Phase 2: Execute timed events
            yield return StartCoroutine(ExecuteTimedEvents(animData, target, actionName));
            
            // Phase 3: Cleanup and completion
            CompleteAnimation(actionName);
        }
        
        private void StartCharacterAnimation(WeaponAnimationData animData)
        {
            if (animData.timelineAsset != null && timelineDirector != null)
            {
                // Use Timeline for complex animations
                timelineDirector.playableAsset = animData.timelineAsset;
                timelineDirector.Play();
            }
            else if (animData.characterAnimation != null && characterAnimator != null)
            {
                // Use AnimationClip override
                characterAnimator.Play(animData.characterAnimation.name);
            }
            else if (!string.IsNullOrEmpty(animData.characterAnimationTrigger) && characterAnimator != null)
            {
                // Use Animator trigger
                characterAnimator.SetTrigger(animData.characterAnimationTrigger);
            }
            
            // Trigger combat phase change
            CombatEvents.TriggerCombatPhaseChanged(combatActor, CombatPhase.Attacking);
        }
        
        private void StartItemAnimations(WeaponAnimationData animData)
        {
            // Start weapon animation
            if (itemAnimators.TryGetValue(ItemTypes.Primary, out var weaponAnimator))
            {
                if (animData.itemAnimation != null)
                {
                    weaponAnimator.PlayAnimationClip(animData.itemAnimation);
                }
                else if (animData.itemAnimationSprites != null && animData.itemAnimationSprites.Length > 0)
                {
                    weaponAnimator.PlaySpriteAnimation(animData.itemAnimationSprites, animData.spriteFrameRate);
                }
            }
        }
        
        private IEnumerator ExecuteTimedEvents(WeaponAnimationData animData, CombatActor target, string actionName)
        {
            float elapsedTime = 0f;
            var processedEvents = new HashSet<AnimationTiming>();
            
            while (elapsedTime < animData.totalDuration)
            {
                // Check for animation events that should trigger
                foreach (var animEvent in animData.animationEvents)
                {
                    if (!processedEvents.Contains(animEvent) && elapsedTime >= animEvent.triggerTime)
                    {
                        ProcessAnimationEvent(animEvent, target, actionName);
                        processedEvents.Add(animEvent);
                    }
                }
                
                // Check for visual effects
                foreach (var effect in animData.visualEffects)
                {
                    if (elapsedTime >= effect.triggerTime && elapsedTime - Time.deltaTime < effect.triggerTime)
                    {
                        SpawnVisualEffect(effect);
                    }
                }
                
                // Check for sound effects
                foreach (var sound in animData.soundEffects)
                {
                    if (elapsedTime >= sound.triggerTime && elapsedTime - Time.deltaTime < sound.triggerTime)
                    {
                        PlaySoundEffect(sound);
                    }
                }
                
                elapsedTime += Time.deltaTime;
                yield return null;
            }
        }
        
        private void CompleteAnimation(string actionName)
        {
            Debug.Log($"[{name}] Animation complete: {actionName}");
            
            CombatEvents.TriggerCombatActionAnimationsComplete(combatActor, actionName);
            CombatEvents.TriggerCombatPhaseChanged(combatActor, CombatPhase.Idle);
            
            onAnimationComplete?.Invoke(actionName);
            
            currentAnimationCoroutine = null;
            currentAnimationData = null;
            currentTarget = null;
        }
        
        #endregion
        
        #region Event Processing
        
        private void ProcessAnimationEvent(AnimationTiming animEvent, CombatActor target, string actionName)
        {
            Debug.Log($"[{name}] Processing animation event: {animEvent.eventType} at {animEvent.triggerTime}s");
            
            switch (animEvent.eventType)
            {
                case AnimationEventType.DamageApplication:
                    CombatEvents.TriggerWeaponEffectTrigger(combatActor, target, "DamageApex");
                    break;
                    
                case AnimationEventType.ProjectileSpawn:
                    SpawnProjectile(target, actionName);
                    break;
                    
                case AnimationEventType.AnimationApex:
                    CombatEvents.TriggerAnimationMarker(combatActor, "AnimationApex", animEvent.normalizedTime);
                    CombatEvents.TriggerWeaponEffectTrigger(combatActor, target, "ApexEffect");
                    break;
                    
                case AnimationEventType.ItemAction:
                    TriggerItemAction(actionName);
                    break;
                    
                case AnimationEventType.Custom:
                    CombatEvents.TriggerAnimationMarker(combatActor, animEvent.customEventName, animEvent.normalizedTime);
                    break;
            }
        }
        
        private void SpawnProjectile(CombatActor target, string actionName)
        {
            Vector3 spawnPoint = projectileSpawnPoint != null ? projectileSpawnPoint.position : weaponMount.position;
            Vector3 targetPos = target.transform.position;
            Vector3 direction = (targetPos - spawnPoint).normalized;
            
            CombatEvents.TriggerProjectileSpawn(combatActor, actionName + "_Projectile", spawnPoint, direction);
        }
        
        private void TriggerItemAction(string actionName)
        {
            // Trigger special item animation or effect
            if (itemAnimators.TryGetValue(ItemTypes.Primary, out var weaponAnimator))
            {
                weaponAnimator.TriggerSpecialAction(actionName);
            }
        }
        
        private void SpawnVisualEffect(EffectTiming effectTiming)
        {
            if (effectTiming.effectPrefab == null) return;
            
            Vector3 spawnPosition = GetEffectSpawnPosition(effectTiming.spawnLocation, effectTiming.positionOffset);
            GameObject effect = Instantiate(effectTiming.effectPrefab, spawnPosition, transform.rotation);
            
            if (effectTiming.duration > 0)
            {
                Destroy(effect, effectTiming.duration);
            }
            
            Debug.Log($"[{name}] Spawned visual effect: {effectTiming.effectPrefab.name} at {spawnPosition}");
        }
        
        private void PlaySoundEffect(SoundTiming soundTiming)
        {
            if (soundTiming.audioClip == null) return;
            
            AudioSource audioSource = GetComponent<AudioSource>();
            if (audioSource != null)
            {
                if (soundTiming.allowOverlap)
                {
                    audioSource.PlayOneShot(soundTiming.audioClip, soundTiming.volume);
                }
                else if (!audioSource.isPlaying)
                {
                    audioSource.clip = soundTiming.audioClip;
                    audioSource.volume = soundTiming.volume;
                    audioSource.Play();
                }
            }
            
            Debug.Log($"[{name}] Playing sound effect: {soundTiming.audioClip.name}");
        }
        
        #endregion
        
        #region Utility Methods
        
        private WeaponAnimationData GetAnimationDataForWeapon(ItemData weaponData)
        {
            if (weaponData?.weaponEffects != null)
            {
                foreach (var effect in weaponData.weaponEffects)
                {
                    // Check if this is an EnhancedWeaponEffect that might have animation data
                    if (effect is EnhancedWeaponEffect enhancedEffect)
                    {
                        // For now, we'll use default animations
                        // Later you could add animationData property to EnhancedWeaponEffect
                        continue;
                    }
                }
            }
            
            // Fallback to default animations based on weapon type
            if (weaponData?.itemType == ItemTypes.Primary)
            {
                // Determine if it's melee or ranged based on name or other properties
                bool isRanged = weaponData.displayName.ToLower().Contains("bow") || 
                               weaponData.displayName.ToLower().Contains("crossbow");
                return isRanged ? defaultRangedAnimation : defaultMeleeAnimation;
            }
            
            return defaultMeleeAnimation;
        }
        
        private Vector3 GetEffectSpawnPosition(EffectSpawnLocation location, Vector3 offset)
        {
            Vector3 basePosition = transform.position;
            
            switch (location)
            {
                case EffectSpawnLocation.Character:
                    return basePosition + offset;
                case EffectSpawnLocation.WeaponTip:
                    return (weaponMount != null ? weaponMount.position : basePosition) + offset;
                case EffectSpawnLocation.Target:
                    return currentTarget != null ? currentTarget.transform.position + offset : basePosition + offset;
                case EffectSpawnLocation.Ground:
                    return new Vector3(basePosition.x, 0, basePosition.z) + offset;
                default:
                    return basePosition + offset;
            }
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnAnimationMarkerReceived(CombatActor actor, string markerName, float normalizedTime)
        {
            if (actor != combatActor) return;
            
            Debug.Log($"[{name}] Received animation marker: {markerName} at {normalizedTime:F2}");
        }
        
        private void OnEquipmentChanged()
        {
            // Update item animations when equipment changes
            foreach (var itemAnimator in itemAnimators.Values)
            {
                itemAnimator.RefreshEquippedItem(combatActor);
            }
        }
        
        #endregion
    }
}