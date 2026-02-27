using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Animation Event Helper that receives Unity Animation Events and converts them to our combat event system.
    /// Attach this to character GameObjects with Animators to enable animation-driven combat timing.
    /// </summary>
    public class AnimationEventHelper : MonoBehaviour
    {
        [Header("Debug")]
        [SerializeField] private bool debugEvents = true;
        
        private CombatActor combatActor;
        private CombatAnimationController animationController;
        
        private void Awake()
        {
            combatActor = GetComponent<CombatActor>();
            animationController = GetComponent<CombatAnimationController>();
        }
        
        #region Animation Event Receivers
        
        /// <summary>
        /// Called by Animation Events when damage should be applied (at animation apex)
        /// </summary>
        public void OnDamageApex()
        {
            if (debugEvents) Debug.Log($"[{name}] Animation Event: Damage Apex");
            
            if (combatActor != null)
            {
                CombatEvents.TriggerAnimationMarker(combatActor, "DamageApex", GetCurrentAnimationTime());
                CombatEvents.TriggerWeaponEffectTrigger(combatActor, GetCurrentTarget(), "DamageApex");
            }
        }
        
        /// <summary>
        /// Called by Animation Events when projectiles should spawn
        /// </summary>
        public void OnProjectileSpawn()
        {
            if (debugEvents) Debug.Log($"[{name}] Animation Event: Projectile Spawn");
            
            if (combatActor != null)
            {
                CombatEvents.TriggerAnimationMarker(combatActor, "ProjectileSpawn", GetCurrentAnimationTime());
                
                // Calculate spawn position and direction
                Vector3 spawnPoint = GetProjectileSpawnPoint();
                Vector3 direction = GetProjectileDirection();
                
                CombatEvents.TriggerProjectileSpawn(combatActor, "Projectile", spawnPoint, direction);
            }
        }
        
        /// <summary>
        /// Called by Animation Events for general effect triggers
        /// </summary>
        public void OnEffectTrigger()
        {
            if (debugEvents) Debug.Log($"[{name}] Animation Event: Effect Trigger");
            
            if (combatActor != null)
            {
                CombatEvents.TriggerAnimationMarker(combatActor, "EffectTrigger", GetCurrentAnimationTime());
            }
        }
        
        /// <summary>
        /// Called by Animation Events for item-specific actions
        /// </summary>
        public void OnItemAction()
        {
            if (debugEvents) Debug.Log($"[{name}] Animation Event: Item Action");
            
            if (combatActor != null)
            {
                CombatEvents.TriggerAnimationMarker(combatActor, "ItemAction", GetCurrentAnimationTime());
            }
        }
        
        /// <summary>
        /// Called by Animation Events for sound cues
        /// </summary>
        public void OnSoundCue()
        {
            if (debugEvents) Debug.Log($"[{name}] Animation Event: Sound Cue");
            
            if (combatActor != null)
            {
                CombatEvents.TriggerAnimationMarker(combatActor, "SoundCue", GetCurrentAnimationTime());
            }
        }
        
        /// <summary>
        /// Called by Animation Events with custom string parameter
        /// </summary>
        public void OnCustomEvent(string eventName)
        {
            if (debugEvents) Debug.Log($"[{name}] Animation Event: Custom - {eventName}");
            
            if (combatActor != null)
            {
                CombatEvents.TriggerAnimationMarker(combatActor, eventName, GetCurrentAnimationTime());
            }
        }
        
        /// <summary>
        /// Called by Animation Events when attack animation reaches its peak/climax
        /// </summary>
        public void OnAnimationApex()
        {
            if (debugEvents) Debug.Log($"[{name}] Animation Event: Animation Apex");
            
            if (combatActor != null)
            {
                CombatEvents.TriggerAnimationMarker(combatActor, "AnimationApex", GetCurrentAnimationTime());
                CombatEvents.TriggerWeaponEffectTrigger(combatActor, GetCurrentTarget(), "ApexEffect");
            }
        }
        
        /// <summary>
        /// Called when attack animation starts (for early effects like sounds)
        /// </summary>
        public void OnAttackStart()
        {
            if (debugEvents) Debug.Log($"[{name}] Animation Event: Attack Start");
            
            if (combatActor != null)
            {
                CombatEvents.TriggerAnimationMarker(combatActor, "AttackStart", 0f);
            }
        }
        
        /// <summary>
        /// Called when attack animation ends
        /// </summary>
        public void OnAttackEnd()
        {
            if (debugEvents) Debug.Log($"[{name}] Animation Event: Attack End");
            
            if (combatActor != null)
            {
                CombatEvents.TriggerAnimationMarker(combatActor, "AttackEnd", 1f);
            }
        }
        
        #endregion
        
        #region Utility Methods
        
        private float GetCurrentAnimationTime()
        {
            Animator animator = GetComponent<Animator>();
            if (animator != null)
            {
                var stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                return stateInfo.normalizedTime;
            }
            return 0f;
        }
        
        private CombatActor GetCurrentTarget()
        {
            // In a real implementation, you'd get this from the current combat action
            // For now, we'll return null and let the weapon effect handle target resolution
            return null;
        }
        
        private Vector3 GetProjectileSpawnPoint()
        {
            // Try to get spawn point from animation controller
            if (animationController != null)
            {
                // Animation controller should have a projectile spawn point reference
                Transform spawnTransform = transform.Find("ProjectileSpawnPoint");
                if (spawnTransform != null)
                    return spawnTransform.position;
            }
            
            // Fallback to weapon mount or character position
            Transform weaponMount = transform.Find("WeaponMount");
            if (weaponMount != null)
                return weaponMount.position + weaponMount.forward * 0.5f;
                
            return transform.position + Vector3.up + transform.forward;
        }
        
        private Vector3 GetProjectileDirection()
        {
            // This would typically be calculated based on the current target
            // For now, return forward direction
            return transform.forward;
        }
        
        #endregion
        
        #region Editor Support
        
        #if UNITY_EDITOR
        [Header("Editor Tools")]
        [SerializeField] private bool showEventGizmos = true;
        
        private void OnDrawGizmosSelected()
        {
            if (!showEventGizmos) return;
            
            // Draw projectile spawn point
            Vector3 spawnPoint = GetProjectileSpawnPoint();
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(spawnPoint, 0.1f);
            Gizmos.DrawRay(spawnPoint, GetProjectileDirection() * 0.5f);
            
            // Draw effect markers
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position + Vector3.up, Vector3.one * 0.1f);
        }
        #endif
        
        #endregion
    }
}