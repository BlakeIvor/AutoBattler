using UnityEngine;

/// <summary>
/// Modern combat action system using phase-based execution with WeaponInstance architecture.
/// Removed all legacy compatibility code for cleaner implementation.
/// </summary>
public class CombatAction
{
    public WeaponInstance weapon { get; private set; }
    public CombatActor attacker { get; private set; }
    public CombatActor target { get; private set; }
    public bool isQueued { get; private set; }
    public bool isExecuting { get; private set; }
    public bool isComplete { get; private set; }
    
    // Combat phases
    public bool castPhaseComplete { get; private set; }
    public bool hitPhaseComplete { get; private set; }
    
    private int calculatedDamage;
    
    public CombatAction(WeaponInstance weapon, CombatActor target)
    {
        this.weapon = weapon;
        this.attacker = weapon.Owner;
        this.target = target;
        this.isQueued = true;
    }
    
    /// <summary>
    /// Execute the combat action in phases: Cast ? Hit ? Complete
    /// </summary>
    public void Execute()
    {
        if (isComplete || target == null || !target.IsAlive)
            return;
            
        isExecuting = true;
        
        // Phase 1: Cast - immediate effects, animations, sounds
        ExecuteCastPhase();
        
        // Phase 2: Hit - damage calculation and application
        ExecuteHitPhase();
        
        // Phase 3: Completion - follow-up effects, cooldowns
        ExecuteCompletionPhase();
        
        isComplete = true;
        isExecuting = false;
    }
    
    private void ExecuteCastPhase()
    {
        weapon.OnCast(target);
        castPhaseComplete = true;
    }
    
    private void ExecuteHitPhase()
    {
        // Calculate base damage from weapon
        int baseDamage = weapon.AttackPower;
        
        // Apply weapon hit effects (can modify damage or handle it completely)
        int weaponDamage = weapon.OnHit(target, baseDamage);
        
        // Only apply armor effects if weapon doesn't handle damage completely
        if (weaponDamage > 0 && !weapon.HandlesDamage())
        {
            // Apply target's armor defensive effects
            int finalDamage = target.ProcessIncomingDamage(attacker, weaponDamage, baseDamage);
            
            // Apply damage to target
            calculatedDamage = target.TakeDamage(finalDamage);
            
            // Trigger armor reactive effects (thorns, etc.)
            target.OnDamageReceived(attacker, calculatedDamage);
        }
        else
        {
            calculatedDamage = weaponDamage;
        }
        
        hitPhaseComplete = true;
    }
    
    private void ExecuteCompletionPhase()
    {
        weapon.OnComplete(target, calculatedDamage);
    }
}
