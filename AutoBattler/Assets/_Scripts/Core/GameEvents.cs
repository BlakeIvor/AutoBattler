using UnityEngine;

// Forward declarations and interfaces to avoid circular dependencies
public interface ICombatActor
{
    string actorName { get; }
    int currentHealth { get; }
    int maxHealth { get; }
    Sprite icon { get; }
}

/// <summary>
/// Centralized event system optimized for mobile performance.
/// Uses static events with proper type safety and zero allocations.
/// Follows the same pattern as GameManager.OnGameReady for consistency.
/// Uses interfaces to avoid circular dependencies.
/// </summary>
public static class GameEvents
{
    #region Equipment Events
    
    /// <summary>
    /// Fired when any equipment changes (general visual updates)
    /// Subscribe to this for simple "update when anything changes" behavior
    /// </summary>
    public static event System.Action OnEquipmentChanged;
    
    /// <summary>
    /// Fired when a specific item is equipped (detailed listeners)
    /// Subscribe to this for specific item tracking or effects
    /// Uses object instead of ItemData to avoid circular dependency
    /// </summary>
    public static event System.Action<ItemTypes, object> OnItemEquipped; // itemType, itemData
    
    /// <summary>
    /// Fired when a specific item is unequipped
    /// Subscribe to this for cleanup or removal effects
    /// </summary>
    public static event System.Action<ItemTypes> OnItemUnequipped; // itemType
    
    #endregion
    
    #region Combat Events (for future expansion)
    
    /// <summary>
    /// Fired when actor health changes (real-time UI updates)
    /// Uses interface to avoid circular dependency with CombatActor
    /// </summary>
    public static event System.Action<ICombatActor> OnHealthChanged;
    
    /// <summary>
    /// Fired when a combat action is executed (effects/audio)
    /// </summary>
    public static event System.Action<ICombatActor, string> OnCombatActionExecuted; // actor, actionName
    
    /// <summary>
    /// Fired when an actor dies (death effects)
    /// </summary>
    public static event System.Action<ICombatActor> OnActorDied;
    
    #endregion
    
    #region Game State Events
    
    /// <summary>
    /// Fired when player data should be saved (auto-save system)
    /// </summary>
    public static event System.Action<string> OnPlayerDataChanged; // changeDescription
    
    #endregion
    
    #region Event Triggers (Public API)
    
    /// <summary>
    /// Trigger general equipment change notification
    /// </summary>
    public static void TriggerEquipmentChanged()
    {
        OnEquipmentChanged?.Invoke();
    }
    
    /// <summary>
    /// Trigger item equipped notification (also triggers general equipment change)
    /// </summary>
    public static void TriggerItemEquipped(ItemTypes itemType, object itemData)
    {
        OnItemEquipped?.Invoke(itemType, itemData);
        OnEquipmentChanged?.Invoke(); // Also trigger general event
    }
    
    /// <summary>
    /// Trigger item unequipped notification (also triggers general equipment change)
    /// </summary>
    public static void TriggerItemUnequipped(ItemTypes itemType)
    {
        OnItemUnequipped?.Invoke(itemType);
        OnEquipmentChanged?.Invoke(); // Also trigger general event
    }
    
    /// <summary>
    /// Trigger health change notification
    /// </summary>
    public static void TriggerHealthChanged(ICombatActor actor)
    {
        OnHealthChanged?.Invoke(actor);
    }
    
    /// <summary>
    /// Trigger combat action notification
    /// </summary>
    public static void TriggerCombatAction(ICombatActor actor, string actionName)
    {
        OnCombatActionExecuted?.Invoke(actor, actionName);
    }
    
    /// <summary>
    /// Trigger actor death notification
    /// </summary>
    public static void TriggerActorDied(ICombatActor actor)
    {
        OnActorDied?.Invoke(actor);
    }
    
    /// <summary>
    /// Trigger player data change notification (for auto-save)
    /// </summary>
    public static void TriggerPlayerDataChanged(string changeDescription)
    {
        OnPlayerDataChanged?.Invoke(changeDescription);
    }
    
    #endregion
    
    #region Debug Support (Editor Only)
    
#if UNITY_EDITOR
    
    /// <summary>
    /// Get listener counts for debugging (Editor only)
    /// </summary>
    public static string GetDebugInfo()
    {
        var info = new System.Text.StringBuilder();
        info.AppendLine("=== GameEvents Debug Info ===");
        info.AppendLine($"Equipment listeners: {OnEquipmentChanged?.GetInvocationList().Length ?? 0}");
        info.AppendLine($"Item equipped listeners: {OnItemEquipped?.GetInvocationList().Length ?? 0}");
        info.AppendLine($"Item unequipped listeners: {OnItemUnequipped?.GetInvocationList().Length ?? 0}");
        info.AppendLine($"Health change listeners: {OnHealthChanged?.GetInvocationList().Length ?? 0}");
        info.AppendLine($"Combat action listeners: {OnCombatActionExecuted?.GetInvocationList().Length ?? 0}");
        info.AppendLine($"Actor died listeners: {OnActorDied?.GetInvocationList().Length ?? 0}");
        info.AppendLine($"Data change listeners: {OnPlayerDataChanged?.GetInvocationList().Length ?? 0}");
        return info.ToString();
    }
    
    /// <summary>
    /// Clear all event listeners (for editor testing)
    /// </summary>
    [UnityEditor.MenuItem("Debug/Clear All Game Events")]
    public static void ClearAllListeners()
    {
        OnEquipmentChanged = null;
        OnItemEquipped = null;
        OnItemUnequipped = null;
        OnHealthChanged = null;
        OnCombatActionExecuted = null;
        OnActorDied = null;
        OnPlayerDataChanged = null;
        Debug.Log("All GameEvents listeners cleared");
    }
    
    /// <summary>
    /// Debug current event listener state
    /// </summary>
    [UnityEditor.MenuItem("Debug/Show Game Events Info")]
    public static void ShowDebugInfo()
    {
        Debug.Log(GetDebugInfo());
    }
    
#endif
    
    #endregion
}