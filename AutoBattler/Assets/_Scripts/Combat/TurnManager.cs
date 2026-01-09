using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Manages turn-based combat flow between player and enemies
/// </summary>
public class TurnManager : MonoBehaviour
{
    public enum TurnState
    {
        PlayerTurn,
        EnemyTurn,
        Processing,
        Victory,
        Defeat
    }
    
    private TurnState currentState = TurnState.PlayerTurn;
    private CombatActor currentActor;
    private int currentEnemyIndex = 0;
    
    public TurnState CurrentState => currentState;
    public CombatActor CurrentActor => currentActor;
    
    /// <summary>
    /// Start player's turn
    /// </summary>
    public void StartPlayerTurn(CombatActor player)
    {
        GlobalDebugger.Log("[TurnManager] === PLAYER TURN ===");
        currentState = TurnState.PlayerTurn;
        currentActor = player;
    }
    
    /// <summary>
    /// Start enemy turn sequence
    /// </summary>
    public void StartEnemyTurn(List<CombatActor> enemies)
    {
        GlobalDebugger.Log("[TurnManager] === ENEMY TURN ===");
        currentState = TurnState.EnemyTurn;
        currentEnemyIndex = 0;
        
        // Find first alive enemy
        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i].IsAlive)
            {
                currentActor = enemies[i];
                currentEnemyIndex = i;
                return;
            }
        }
        
        // No alive enemies found
        SetVictory();
    }
    
    /// <summary>
    /// Move to next enemy in turn order
    /// </summary>
    public bool NextEnemy(List<CombatActor> enemies)
    {
        currentEnemyIndex++;
        
        // Find next alive enemy
        for (int i = currentEnemyIndex; i < enemies.Count; i++)
        {
            if (enemies[i].IsAlive)
            {
                currentActor = enemies[i];
                currentEnemyIndex = i;
                GlobalDebugger.Log($"[TurnManager] Next enemy turn: {currentActor.actorName}");
                return true;
            }
        }
        
        // No more enemies, return to player turn
        GlobalDebugger.Log("[TurnManager] All enemies have acted, returning to player turn");
        return false;
    }
    
    /// <summary>
    /// Set state to processing (during actions)
    /// </summary>
    public void SetProcessing()
    {
        currentState = TurnState.Processing;
    }
    
    /// <summary>
    /// Check if all enemies are defeated
    /// </summary>
    public bool CheckVictory(List<CombatActor> enemies)
    {
        bool allDead = enemies.All(e => !e.IsAlive);
        if (allDead)
        {
            SetVictory();
        }
        return allDead;
    }
    
    /// <summary>
    /// Check if player is defeated
    /// </summary>
    public bool CheckDefeat(CombatActor player)
    {
        if (!player.IsAlive)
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
        GlobalDebugger.Log("[TurnManager] === VICTORY ===");
        currentState = TurnState.Victory;
    }
    
    /// <summary>
    /// Set defeat state
    /// </summary>
    private void SetDefeat()
    {
        GlobalDebugger.Log("[TurnManager] === DEFEAT ===");
        currentState = TurnState.Defeat;
    }
    
    /// <summary>
    /// Check if it's player's turn and player can act
    /// </summary>
    public bool CanPlayerAct()
    {
        return currentState == TurnState.PlayerTurn;
    }
    
    /// <summary>
    /// Check if it's enemy turn
    /// </summary>
    public bool IsEnemyTurn()
    {
        return currentState == TurnState.EnemyTurn;
    }
}
