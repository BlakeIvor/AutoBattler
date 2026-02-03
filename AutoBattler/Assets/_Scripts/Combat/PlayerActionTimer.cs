using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Universal Action Timer for both player and AI actors.
/// Gives each actor a limited time to choose their action, then processes turn-based cooldown reduction.
/// </summary>
public class UniversalActionTimer : MonoBehaviour
{
    [Header("Timer Settings")]
    public float playerTimer = 3f; // Player gets 3 seconds to act
    public float enemyTimer = 5f; // Enemies get 5 seconds to act
    
    [Header("Visual Indicators")]
    public GameObject[] timeIndicators = new GameObject[3]; // Visual indicators for the timer
    
    [Header("References")]
    public BaseEncounter baseEncounter; // Reference to combat manager
    
    // Current turn state
    private CombatActor currentActor;
    private float currentTime;
    private float maxTime;
    private bool isTimerActive = false;
    
    // Action state
    private CombatAction pendingAction = null;
    
    // Turn queue for managing actor turns
    private Queue<CombatActor> turnQueue = new Queue<CombatActor>();
    
    private void Start()
    {
        // Find BaseEncounter if not assigned
        if (baseEncounter == null)
            baseEncounter = FindFirstObjectByType<BaseEncounter>();
            
        currentTime = playerTimer;
        maxTime = playerTimer;
    }
    
    private void FixedUpdate()
    {
        if (!isTimerActive) return;
        
        currentTime -= Time.fixedDeltaTime;
        UpdateIndicators();
        
        if (IsTimeUp() && pendingAction == null)
        {
            // Timer expired with no action
            OnTimerExpired();
        }
        else if (pendingAction != null)
        {
            // Action has been selected, process it
            ProcessAction(pendingAction);
            pendingAction = null;
            OnTurnComplete();
        }
    }

    private void UpdateIndicators()
    {
        // Calculate how many indicators should be active based on remaining time
        float timeRatio = currentTime / maxTime;
        int activeIndicators = Mathf.CeilToInt(timeRatio * timeIndicators.Length);
        
        for (int i = 0; i < timeIndicators.Length; i++)
        {
            timeIndicators[i].SetActive(i < activeIndicators);
        }
    }

    public bool IsTimeUp()
    {
        return currentTime <= 0;
    }

    /// <summary>
    /// Start a turn for the specified actor
    /// </summary>
    public void StartTurn(CombatActor actor)
    {
        currentActor = actor;
        
        // Set timer duration based on actor type
        if (actor.isPlayer)
        {
            maxTime = playerTimer;
            GlobalDebugger.Log($"[UniversalActionTimer] Player turn started - {playerTimer} seconds to act");
        }
        else
        {
            maxTime = enemyTimer;
            GlobalDebugger.Log($"[UniversalActionTimer] {actor.actorName} turn started - {enemyTimer} seconds to act");
            
            // Start enemy AI decision process
            StartEnemyDecision();
        }
        
        currentTime = maxTime;
        isTimerActive = true;
        UpdateIndicators();
    }
    
    /// <summary>
    /// Stop the timer (used when combat ends)
    /// </summary>
    public void StopTimer()
    {
        isTimerActive = false;
        currentActor = null;
        pendingAction = null;
        
        // Hide all indicators
        foreach (var indicator in timeIndicators)
        {
            indicator.SetActive(false);
        }
        
        GlobalDebugger.Log("[UniversalActionTimer] Timer stopped");
    }

    /// <summary>
    /// Set pending action for current actor
    /// </summary>
    public void SetPendingAction(CombatAction action)
    {
        if (!isTimerActive)
        {
            GlobalDebugger.Log("[UniversalActionTimer] Cannot set action - timer not active!");
            return;
        }
        
        if (action.attacker != currentActor)
        {
            GlobalDebugger.Log("[UniversalActionTimer] Cannot set action - not current actor's turn!");
            return;
        }
        
        pendingAction = action;
        GlobalDebugger.Log($"[UniversalActionTimer] Pending action set: {action.attacker.actorName} -> {action.target.actorName}");
    }

    private void ProcessAction(CombatAction action)
    {
        GlobalDebugger.Log($"[UniversalActionTimer] Processing action: {action.attacker.actorName} -> {action.target.actorName}");
        action.Execute();
        
        // Set cooldown for the actor who performed the action
        if (baseEncounter != null)
        {
            var cooldownManager = baseEncounter.GetCooldownManager(action.attacker);
            if (cooldownManager != null)
            {
                if (action.usePrimaryWeapon)
                {
                    cooldownManager.SetPrimaryCooldown(action.cooldown);
                }
                else
                {
                    cooldownManager.SetSecondaryCooldown(action.cooldown);
                }
            }
        }
    }

    private void OnTimerExpired()
    {
        GlobalDebugger.Log($"[UniversalActionTimer] Timer expired for {currentActor?.actorName ?? "Unknown Actor"}");
        
        // For enemies, they might still choose a default action
        if (currentActor != null && !currentActor.isPlayer)
        {
            // Try to perform a default action if weapons are available
            if (baseEncounter != null)
            {
                var cooldownManager = baseEncounter.GetCooldownManager(currentActor);
                if (cooldownManager != null && cooldownManager.IsAnyWeaponReady)
                {
                    // Find a target and attack with available weapon
                    var target = baseEncounter.player;
                    if (target != null && target.IsAlive)
                    {
                        bool usePrimary = cooldownManager.IsPrimaryReady;
                        var defaultAction = new CombatAction(currentActor, target, usePrimary);
                        ProcessAction(defaultAction);
                        baseEncounter.AddToCombatLog($"{currentActor.actorName} attacks by default (timer expired)!");
                    }
                }
            }
        }
        
        OnTurnComplete();
    }

    private void OnTurnComplete()
    {
        GlobalDebugger.Log($"[UniversalActionTimer] Turn completed for {currentActor?.actorName ?? "Unknown Actor"}");
        
        // Reduce cooldowns for all actors by 1 turn
        ReduceAllCooldowns();
        
        // Stop the timer for current turn
        isTimerActive = false;
        
        // Notify BaseEncounter that turn is complete
        if (baseEncounter != null)
        {
            baseEncounter.OnTurnComplete();
        }
    }

    private void ReduceAllCooldowns()
    {
        if (baseEncounter == null) return;
        
        float turnReduction = maxTime; // Each turn reduces cooldowns by the timer duration
        
        // Reduce player cooldowns
        var playerCooldown = baseEncounter.GetCooldownManager(baseEncounter.player);
        if (playerCooldown != null)
        {
            playerCooldown.ReduceCooldownsByTurn(turnReduction);
        }
        
        // Reduce enemy cooldowns
        foreach (var enemy in baseEncounter.enemies)
        {
            if (enemy != null && enemy.IsAlive)
            {
                var enemyCooldown = baseEncounter.GetCooldownManager(enemy);
                if (enemyCooldown != null)
                {
                    enemyCooldown.ReduceCooldownsByTurn(turnReduction);
                }
            }
        }
        
        GlobalDebugger.Log($"[UniversalActionTimer] All cooldowns reduced by {turnReduction} seconds");
    }

    private void StartEnemyDecision()
    {
        if (currentActor == null || currentActor.isPlayer) return;
        
        // Start coroutine for enemy decision making
        StartCoroutine(EnemyDecisionCoroutine());
    }
    
    private System.Collections.IEnumerator EnemyDecisionCoroutine()
    {
        // Wait a random time before enemy makes decision (1-4 seconds)
        float decisionTime = Random.Range(1f, Mathf.Min(4f, maxTime - 0.5f));
        yield return new WaitForSeconds(decisionTime);
        
        // Only proceed if timer is still active and no action is pending
        if (!isTimerActive || pendingAction != null || currentActor == null) yield break;
        
        // Make enemy decision
        MakeEnemyDecision();
    }
    
    private void MakeEnemyDecision()
    {
        if (currentActor == null || currentActor.isPlayer || baseEncounter == null) return;
        
        var cooldownManager = baseEncounter.GetCooldownManager(currentActor);
        if (cooldownManager == null) return;
        
        var target = baseEncounter.player;
        if (target == null || !target.IsAlive) return;
        
        // Choose weapon based on availability (prefer secondary if both available)
        bool useSecondary = cooldownManager.IsSecondaryReady;
        bool usePrimary = !useSecondary && cooldownManager.IsPrimaryReady;
        
        if (useSecondary || usePrimary)
        {
            var action = new CombatAction(currentActor, target, !useSecondary);
            SetPendingAction(action);
            
            string weaponType = useSecondary ? "Secondary" : "Primary";
            baseEncounter.AddToCombatLog($"{currentActor.actorName} chooses to attack with {weaponType}!");
        }
        else
        {
            // No weapons available, skip turn
            GlobalDebugger.Log($"[UniversalActionTimer] {currentActor.actorName} has no available weapons, skipping turn");
            baseEncounter.AddToCombatLog($"{currentActor.actorName} cannot attack (weapons on cooldown)");
        }
    }
}
