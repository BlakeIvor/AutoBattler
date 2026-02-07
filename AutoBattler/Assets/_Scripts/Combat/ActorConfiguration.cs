using UnityEngine;

/// <summary>
/// ScriptableObject configuration for combat actors (enemies, NPCs).
/// Level designers can create different actor types with this template.
/// Provides a clean separation between data and runtime behavior.
/// </summary>
[CreateAssetMenu(fileName = "NewActorConfig", menuName = "Combat/Actor Configuration")]
public class ActorConfiguration : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Display name for this actor type")]
    public string actorName = "Actor";
    
    [Tooltip("Whether this actor type is an enemy")]
    public bool isEnemy = true;
    
    [Header("Combat Stats")]
    [Tooltip("Starting health for this actor type")]
    public int maxHealth = 100;
    
    [Header("Equipment Setup")]
    [Tooltip("Default equipment configuration for this actor type")]
    public EquipmentConfiguration equipment = new EquipmentConfiguration();
    
    [Header("Visual Settings")]
    [Tooltip("Enable hover effects when mouse is over this actor")]
    public bool enableHoverFeedback = true;
    
    [Tooltip("Color tint when hovering over this actor")]
    public Color hoverTint = new Color(1f, 1f, 1f, 1.2f);
    
    /// <summary>
    /// Apply this configuration to a CombatActor instance
    /// </summary>
    public void ApplyToActor(CombatActor actor)
    {
        if (actor == null) return;
        
        actor.actorName = actorName;
        actor.isEnemy = isEnemy;
        actor.isPlayer = !isEnemy; // Players are not enemies
        actor.maxHealth = maxHealth;
        actor.currentHealth = maxHealth; // Start with full health
        actor.equipment = equipment; // Copy equipment configuration
        actor.enableHoverFeedback = enableHoverFeedback;
        actor.hoverTint = hoverTint;
    }
}