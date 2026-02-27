using UnityEngine;

/// <summary>
/// Basic animation event helper for timing coordination.
/// Provides simple event forwarding without complex dependencies.
/// Attach this to character GameObjects for basic animation event support.
/// </summary>
public class SimpleAnimationEventHelper : MonoBehaviour
{
    [Header("Debug")]
    [SerializeField] private bool debugEvents = true;
    
    #region Animation Event Receivers
    
    /// <summary>
    /// Called by Animation Events when damage should be applied (at animation apex)
    /// </summary>
    public void OnDamageApex()
    {
        if (debugEvents) Debug.Log($"[{name}] Animation Event: Damage Apex");
        
        // Send message to other components that may be interested
        SendMessage("HandleDamageApex", SendMessageOptions.DontRequireReceiver);
    }
    
    /// <summary>
    /// Called by Animation Events when projectiles should spawn
    /// </summary>
    public void OnProjectileSpawn()
    {
        if (debugEvents) Debug.Log($"[{name}] Animation Event: Projectile Spawn");
        
        // Send message to other components that may be interested  
        SendMessage("HandleProjectileSpawn", SendMessageOptions.DontRequireReceiver);
    }
    
    /// <summary>
    /// Called by Animation Events for general effect triggers
    /// </summary>
    public void OnEffectTrigger()
    {
        if (debugEvents) Debug.Log($"[{name}] Animation Event: Effect Trigger");
        
        // Send message to other components that may be interested
        SendMessage("HandleEffectTrigger", SendMessageOptions.DontRequireReceiver);
    }
    
    /// <summary>
    /// Called when attack animation starts
    /// </summary>
    public void OnAttackStart()
    {
        if (debugEvents) Debug.Log($"[{name}] Animation Event: Attack Start");
        
        // Send message to other components that may be interested
        SendMessage("HandleAttackStart", SendMessageOptions.DontRequireReceiver);
    }
    
    /// <summary>
    /// Called when attack animation ends
    /// </summary>
    public void OnAttackEnd()
    {
        if (debugEvents) Debug.Log($"[{name}] Animation Event: Attack End");
        
        // Send message to other components that may be interested
        SendMessage("HandleAttackEnd", SendMessageOptions.DontRequireReceiver);
    }
    
    /// <summary>
    /// Called for custom animation events with string parameter
    /// </summary>
    public void OnCustomEvent(string eventName)
    {
        if (debugEvents) Debug.Log($"[{name}] Animation Event: {eventName}");
        
        // Send message to other components that may be interested
        SendMessage("HandleCustomEvent", eventName, SendMessageOptions.DontRequireReceiver);
    }
    
    #endregion
    
    #region Helper Methods
    
    /// <summary>
    /// Get the current normalized time of the animation (0-1)
    /// </summary>
    public float GetCurrentAnimationTime()
    {
        Animator animator = GetComponent<Animator>();
        if (animator != null)
        {
            var stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            return stateInfo.normalizedTime;
        }
        return 0f;
    }
    
    #endregion
}