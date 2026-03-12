using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages turn-based combat flow with proper turn queue system.
/// Handles turn progression, action execution, and combat state.
/// </summary>
public class TurnManager : MonoBehaviour
{
    public enum TurnState
    {
        WaitingForPlayerAction,  // Player's turn, waiting for action selection
        ExecutingAction,          // Action is being executed (animations/projectiles)
        ProcessingTurn,           // Turn cleanup (cooldowns, effects)
        EnemyThinking,            // Enemy is "deciding" what to do
        Victory,
        Defeat,
        WaveTransition            // Between waves
    }

    [Header("Turn Settings")]
    [Tooltip("Delay before enemy acts (simulates thinking)")]
    public float enemyThinkingDelay = 1.5f;
    
    [Tooltip("Delay before moving to next turn after action completes")]
    public float turnTransitionDelay = 0.5f;
    
    [Tooltip("Delay after turn ends to allow animations to complete")]
    public float postTurnDelay = 2.0f;
    
    [Header("Wave Settings")]
    [Tooltip("Duration to show wave announcement")]
    public float waveAnnouncementDuration = 1.5f;

    private TurnState currentState = TurnState.WaitingForPlayerAction;
    private TurnQueue turnQueue;
    private CombatAction pendingAction;
    private bool isActionExecuting = false;
    private bool isWaitingForAnimations = false;
    private float animationWaitTimer = 0f;
    private const float MAX_ANIMATION_WAIT = 5f; // Failsafe timeout
    
    public TurnState CurrentState => currentState;
    public CombatActor CurrentActor => turnQueue?.CurrentActor;
    public TurnQueue Queue => turnQueue;
    
    /// <summary>
    /// Event fired when turn state changes
    /// </summary>
    public event System.Action<TurnState> OnStateChanged;
    
    /// <summary>
    /// Event fired when waiting for player action
    /// </summary>
    public event System.Action OnWaitingForPlayerAction;
    
    /// <summary>
    /// Event fired when action execution starts
    /// </summary>
    public event System.Action<CombatAction> OnActionExecutionStarted;
    
    /// <summary>
    /// Event fired when action execution completes
    /// </summary>
    public event System.Action<CombatAction> OnActionExecutionCompleted;
    
    private void Awake()
    {
        turnQueue = new TurnQueue();
        
        // Subscribe to queue events
        turnQueue.OnTurnChanged += OnTurnChanged;
        turnQueue.OnRoundEnd += OnRoundEnd;
        
        // Subscribe to combat animation events
        CombatEvents.OnCombatActionAnimationsComplete += OnCombatAnimationsComplete;
    }
    
    private void OnDestroy()
    {
        if (turnQueue != null)
        {
            turnQueue.OnTurnChanged -= OnTurnChanged;
            turnQueue.OnRoundEnd -= OnRoundEnd;
        }
        
        // Unsubscribe from combat events
        CombatEvents.OnCombatActionAnimationsComplete -= OnCombatAnimationsComplete;
    }
    
    /// <summary>
    /// Initialize turn-based combat
    /// </summary>
    public void Initialize(CombatActor player, List<CombatActor> enemies)
    {
        Debug.Log("[TurnManager] Initializing turn-based combat");
        
        turnQueue.Initialize(player, enemies);
        StartCurrentActorTurn();
    }
    
    /// <summary>
    /// Rebuild queue when actors die or new wave spawns
    /// </summary>
    public void RebuildQueue(CombatActor player, List<CombatActor> enemies)
    {
        turnQueue.RebuildQueue(player, enemies);
    }
    
    /// <summary>
    /// Reset for new wave
    /// </summary>
    public void ResetForNewWave(CombatActor player, List<CombatActor> enemies, int waveNumber)
    {
        Debug.Log($"[TurnManager] Resetting for wave {waveNumber}");
        StartCoroutine(WaveTransitionSequence(player, enemies, waveNumber));
    }
    
    /// <summary>
    /// Wave transition with announcement
    /// </summary>
    private IEnumerator WaveTransitionSequence(CombatActor player, List<CombatActor> enemies, int waveNumber)
    {
        SetState(TurnState.WaveTransition);
        
        // TODO: Trigger wave announcement UI here
        Debug.Log($"[TurnManager] ===== WAVE {waveNumber} =====");
        
        // Wait for announcement duration
        yield return new WaitForSeconds(waveAnnouncementDuration);
        
        // Initialize new queue
        turnQueue.Reset();
        turnQueue.Initialize(player, enemies);
        
        // Start first turn
        StartCurrentActorTurn();
    }
    
    /// <summary>
    /// Queue a combat action for execution
    /// </summary>
    public bool QueueAction(CombatAction action)
    {
        if (currentState != TurnState.WaitingForPlayerAction)
        {
            Debug.LogWarning("[TurnManager] Cannot queue action - not waiting for player action");
            return false;
        }
        
        if (!turnQueue.IsPlayerTurn())
        {
            Debug.LogWarning("[TurnManager] Cannot queue action - not player's turn");
            return false;
        }
        
        pendingAction = action;
        Debug.Log("[TurnManager] Player action queued");
        
        // Execute immediately
        ExecuteQueuedAction();
        return true;
    }
    
    /// <summary>
    /// Execute the queued action
    /// </summary>
    private void ExecuteQueuedAction()
    {
        if (pendingAction == null)
        {
            Debug.LogError("[TurnManager] No action to execute!");
            return;
        }
        
        StartCoroutine(ExecuteActionSequence(pendingAction));
    }
    
    /// <summary>
    /// Execute action with proper sequencing
    /// </summary>
    private IEnumerator ExecuteActionSequence(CombatAction action)
    {
        SetState(TurnState.ExecutingAction);
        isActionExecuting = true;
        isWaitingForAnimations = true;
        animationWaitTimer = 0f;
        
        OnActionExecutionStarted?.Invoke(action);
        
        Debug.Log($"[TurnManager] Executing action: {action.attacker.actorName} -> {action.target.actorName}");
        
        // Execute the action (this handles cast, hit, complete phases)
        action.Execute();
        
        // For ranged weapons, add extra time for projectile travel
        if (action.weapon != null && action.weapon.IsRanged)
        {
            Debug.Log("[TurnManager] Ranged weapon - adding projectile travel time");
            yield return new WaitForSeconds(1.0f);
        }
        
        // Wait for combat animations to complete
        // The action execution will trigger CombatEvents.OnCombatActionAnimationsComplete
        Debug.Log("[TurnManager] Waiting for animations to complete...");
        
        while (isWaitingForAnimations && animationWaitTimer < MAX_ANIMATION_WAIT)
        {
            animationWaitTimer += Time.deltaTime;
            yield return null;
        }
        
        if (animationWaitTimer >= MAX_ANIMATION_WAIT)
        {
            Debug.LogWarning("[TurnManager] Animation wait timeout - forcing completion");
        }
        else
        {
            Debug.Log($"[TurnManager] Animations completed after {animationWaitTimer:F2}s");
        }
        
        // Additional post-turn delay to ensure everything is settled
        Debug.Log($"[TurnManager] Applying post-turn delay: {postTurnDelay}s");
        yield return new WaitForSeconds(postTurnDelay);
        
        OnActionExecutionCompleted?.Invoke(action);
        
        isActionExecuting = false;
        pendingAction = null;
        
        // Process turn completion
        CompleteTurn();
    }
    
    /// <summary>
    /// Called when combat animations complete (from CombatEvents)
    /// </summary>
    private void OnCombatAnimationsComplete(CombatActor actor, string actionName)
    {
        // Only respond if we're currently executing an action and the actor matches
        if (isActionExecuting && CurrentActor == actor)
        {
            Debug.Log($"[TurnManager] Combat animations complete for {actor.actorName} - {actionName}");
            isWaitingForAnimations = false;
        }
    }
    
    /// <summary>
    /// Complete current turn and move to next
    /// </summary>
    private void CompleteTurn()
    {
        SetState(TurnState.ProcessingTurn);
        
        // Process turn for current actor (cooldowns, etc.)
        if (CurrentActor != null && CurrentActor.IsAlive)
        {
            CurrentActor.ProcessTurn();
        }
        
        // Small delay before next turn
        StartCoroutine(TransitionToNextTurn());
    }
    
    /// <summary>
    /// Transition to next turn with delay
    /// </summary>
    private IEnumerator TransitionToNextTurn()
    {
        Debug.Log($"[TurnManager] Waiting {turnTransitionDelay}s before next turn...");
        yield return new WaitForSeconds(turnTransitionDelay);
        
        // Move to next turn
        turnQueue.NextTurn();
        
        // Start next actor's turn
        StartCurrentActorTurn();
    }
    
    /// <summary>
    /// Start the current actor's turn
    /// </summary>
    private void StartCurrentActorTurn()
    {
        if (CurrentActor == null)
        {
            Debug.LogError("[TurnManager] No current actor!");
            return;
        }
        
        Debug.Log($"[TurnManager] Starting turn for: {CurrentActor.actorName}");
        
        if (turnQueue.IsPlayerTurn())
        {
            StartPlayerTurn();
        }
        else if (turnQueue.IsEnemyTurn())
        {
            StartEnemyTurn();
        }
    }
    
    /// <summary>
    /// Start player's turn
    /// </summary>
    private void StartPlayerTurn()
    {
        SetState(TurnState.WaitingForPlayerAction);
        OnWaitingForPlayerAction?.Invoke();
        
        Debug.Log("[TurnManager] Player's turn - waiting for action selection");
    }
    
    /// <summary>
    /// Start enemy's turn with thinking delay
    /// </summary>
    private void StartEnemyTurn()
    {
        StartCoroutine(EnemyTurnSequence());
    }
    
    /// <summary>
    /// Enemy turn with thinking delay and action execution
    /// </summary>
    private IEnumerator EnemyTurnSequence()
    {
        SetState(TurnState.EnemyThinking);
        
        Debug.Log($"[TurnManager] {CurrentActor.actorName} is thinking...");
        
        // Thinking delay
        yield return new WaitForSeconds(enemyThinkingDelay);
        
        // Make decision
        var action = MakeEnemyDecision(CurrentActor);
        
        if (action != null)
        {
            // Execute action
            yield return StartCoroutine(ExecuteActionSequence(action));
        }
        else
        {
            // No valid action, skip turn
            Debug.Log($"[TurnManager] {CurrentActor.actorName} has no valid actions, skipping turn");
            CompleteTurn();
        }
    }
    
    /// <summary>
    /// Make AI decision for enemy
    /// </summary>
    private CombatAction MakeEnemyDecision(CombatActor enemy)
    {
        // Find player target
        var player = turnQueue.GetTurnOrder().FirstOrDefault(a => a.isPlayer && a.IsAlive);
        if (player == null)
        {
            Debug.LogWarning("[TurnManager] No player found for enemy target!");
            return null;
        }
        
        // Get weapon instances
        var primaryWeapon = enemy.GetWeaponInstance(true);
        var secondaryWeapon = enemy.GetWeaponInstance(false);
        
        // Prioritize secondary (usually higher cooldown/damage), then primary
        if (secondaryWeapon != null && secondaryWeapon.IsReady)
        {
            return secondaryWeapon.CreateCombatAction(player);
        }
        else if (primaryWeapon != null && primaryWeapon.IsReady)
        {
            return primaryWeapon.CreateCombatAction(player);
        }
        
        Debug.Log($"[TurnManager] {enemy.actorName} has no ready weapons");
        return null;
    }
    
    /// <summary>
    /// Called when turn changes
    /// </summary>
    private void OnTurnChanged(CombatActor newActor)
    {
        Debug.Log($"[TurnManager] Turn changed to: {newActor?.actorName ?? "null"}");
    }
    
    /// <summary>
    /// Called when round ends
    /// </summary>
    private void OnRoundEnd(int roundNumber)
    {
        Debug.Log($"[TurnManager] Round {roundNumber} ended");
    }
    
    /// <summary>
    /// Check victory condition
    /// </summary>
    public bool CheckVictory(List<CombatActor> enemies)
    {
        bool allDead = enemies.All(e => e == null || !e.IsAlive);
        if (allDead && currentState != TurnState.Victory)
        {
            SetVictory();
        }
        return allDead;
    }
    
    /// <summary>
    /// Check defeat condition
    /// </summary>
    public bool CheckDefeat(CombatActor player)
    {
        if (player != null && !player.IsAlive && currentState != TurnState.Defeat)
        {
            SetDefeat();
            return true;
        }
        return false;
    }
    
    /// <summary>
    /// Set victory state
    /// </summary>
    private void SetVictory()
    {
        SetState(TurnState.Victory);
        Debug.Log("[TurnManager] === VICTORY ===");
    }
    
    /// <summary>
    /// Set defeat state
    /// </summary>
    private void SetDefeat()
    {
        SetState(TurnState.Defeat);
        Debug.Log("[TurnManager] === DEFEAT ===");
    }
    
    /// <summary>
    /// Set current state and notify listeners
    /// </summary>
    private void SetState(TurnState newState)
    {
        if (currentState != newState)
        {
            currentState = newState;
            OnStateChanged?.Invoke(newState);
            Debug.Log($"[TurnManager] State changed: {newState}");
        }
    }
    
    /// <summary>
    /// Check if player can act
    /// </summary>
    public bool CanPlayerAct()
    {
        return currentState == TurnState.WaitingForPlayerAction && turnQueue.IsPlayerTurn();
    }
    
    /// <summary>
    /// Check if it's enemy turn
    /// </summary>
    public bool IsEnemyTurn()
    {
        return turnQueue.IsEnemyTurn();
    }
    
    /// <summary>
    /// Get debug information
    /// </summary>
    public string GetDebugInfo()
    {
        var info = $"State: {currentState}\n";
        info += turnQueue?.GetDebugInfo() ?? "No queue";
        return info;
    }
}
