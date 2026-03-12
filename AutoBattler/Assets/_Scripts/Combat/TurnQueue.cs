using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Manages the turn order queue for turn-based combat.
/// Tracks all combat actors and determines who acts next based on speed.
/// </summary>
public class TurnQueue
{
    private List<CombatActor> allActors = new List<CombatActor>();
        private int currentTurnIndex = 0;
        private int roundNumber = 1;
        
        public CombatActor CurrentActor => allActors.Count > 0 && currentTurnIndex < allActors.Count 
            ? allActors[currentTurnIndex] 
            : null;
        
        public int CurrentTurnIndex => currentTurnIndex;
        public int RoundNumber => roundNumber;
        public int QueueSize => allActors.Count;
        
        /// <summary>
        /// Event fired when turn changes
        /// </summary>
        public event System.Action<CombatActor> OnTurnChanged;
        
        /// <summary>
        /// Event fired when a round ends
        /// </summary>
        public event System.Action<int> OnRoundEnd;
        
        /// <summary>
        /// Initialize the queue with player and enemies
        /// Player always goes first, then sorted by speed (highest first)
        /// </summary>
        public void Initialize(CombatActor player, List<CombatActor> enemies)
        {
            allActors.Clear();
            currentTurnIndex = 0;
            roundNumber = 1;
            
            if (player == null)
            {
                Debug.LogError("[TurnQueue] Cannot initialize - player is null!");
                return;
            }
            
            // Player always goes first
            allActors.Add(player);
            
            // Add all alive enemies, sorted by speed (highest first)
            var aliveEnemies = enemies
                .Where(e => e != null && e.IsAlive)
                .OrderByDescending(e => e.speed)
                .ToList();
            
            allActors.AddRange(aliveEnemies);
            
            Debug.Log($"[TurnQueue] Initialized with {allActors.Count} actors (Player + {aliveEnemies.Count} enemies)");
            LogTurnOrder();
            
            // Notify listeners of first turn
            OnTurnChanged?.Invoke(CurrentActor);
        }
        
        /// <summary>
        /// Rebuild queue when enemies die or new wave spawns
        /// Maintains current position in queue if possible
        /// </summary>
        public void RebuildQueue(CombatActor player, List<CombatActor> enemies)
        {
            var previousActor = CurrentActor;
            var previousActors = new List<CombatActor>(allActors);
            
            allActors.Clear();
            
            // Player always first
            if (player != null && player.IsAlive)
            {
                allActors.Add(player);
            }
            
            // Add alive enemies sorted by speed
            var aliveEnemies = enemies
                .Where(e => e != null && e.IsAlive)
                .OrderByDescending(e => e.speed)
                .ToList();
            
            allActors.AddRange(aliveEnemies);
            
            // Try to maintain position - find where current actor is in new queue
            if (previousActor != null && allActors.Contains(previousActor))
            {
                currentTurnIndex = allActors.IndexOf(previousActor);
            }
            else
            {
                // Current actor died, move to next available actor
                currentTurnIndex = Mathf.Min(currentTurnIndex, allActors.Count - 1);
            }
            
            Debug.Log($"[TurnQueue] Rebuilt queue - {allActors.Count} actors remaining");
        }
        
        /// <summary>
        /// Move to next actor in turn order
        /// Returns true if there are more turns in this round
        /// </summary>
        public bool NextTurn()
        {
            // Skip dead actors
            do
            {
                currentTurnIndex++;
                
                // Check if round ended
                if (currentTurnIndex >= allActors.Count)
                {
                    EndRound();
                    return true; // New round started
                }
                
            } while (!CurrentActor.IsAlive);
            
            Debug.Log($"[TurnQueue] Turn {currentTurnIndex + 1}/{allActors.Count} - {CurrentActor.actorName}'s turn");
            OnTurnChanged?.Invoke(CurrentActor);
            
            return true;
        }
        
        /// <summary>
        /// End the current round and start a new one
        /// </summary>
        private void EndRound()
        {
            roundNumber++;
            currentTurnIndex = 0;
            
            Debug.Log($"[TurnQueue] ===== Round {roundNumber} Started =====");
            OnRoundEnd?.Invoke(roundNumber);
            
            // Remove dead actors from queue
            allActors.RemoveAll(a => a == null || !a.IsAlive);
            
            if (allActors.Count > 0)
            {
                OnTurnChanged?.Invoke(CurrentActor);
            }
        }
        
        /// <summary>
        /// Get all actors in turn order (for UI display)
        /// </summary>
        public List<CombatActor> GetTurnOrder()
        {
            return new List<CombatActor>(allActors);
        }
        
        /// <summary>
        /// Get upcoming actors (next N actors in queue)
        /// </summary>
        public List<CombatActor> GetUpcomingActors(int count)
        {
            var upcoming = new List<CombatActor>();
            
            for (int i = 1; i <= count && (currentTurnIndex + i) < allActors.Count; i++)
            {
                var actor = allActors[currentTurnIndex + i];
                if (actor != null && actor.IsAlive)
                {
                    upcoming.Add(actor);
                }
            }
            
            return upcoming;
        }
        
        /// <summary>
        /// Get projected turn order including current and future turns across multiple rounds.
        /// This will wrap around the queue to show at least 'count' turns even if there are fewer actors.
        /// </summary>
        public List<CombatActor> GetProjectedTurns(int count)
        {
            var projected = new List<CombatActor>();
            
            if (allActors.Count == 0)
            {
                return projected;
            }
            
            // Start from current turn and project forward
            for (int i = 0; i < count; i++)
            {
                int actorIndex = (currentTurnIndex + i) % allActors.Count;
                var actor = allActors[actorIndex];
                
                if (actor != null && actor.IsAlive)
                {
                    projected.Add(actor);
                }
            }
            
            return projected;
        }
        
        /// <summary>
        /// Check if it's the player's turn
        /// </summary>
        public bool IsPlayerTurn()
        {
            return CurrentActor != null && CurrentActor.isPlayer;
        }
        
        /// <summary>
        /// Check if current actor is an enemy
        /// </summary>
        public bool IsEnemyTurn()
        {
            return CurrentActor != null && CurrentActor.isEnemy;
        }
        
        /// <summary>
        /// Reset queue (for new waves)
        /// </summary>
        public void Reset()
        {
            allActors.Clear();
            currentTurnIndex = 0;
            roundNumber = 1;
        }
        
        /// <summary>
        /// Debug log of turn order
        /// </summary>
        private void LogTurnOrder()
        {
            Debug.Log("[TurnQueue] Turn Order:");
            for (int i = 0; i < allActors.Count; i++)
            {
                var actor = allActors[i];
                string marker = i == currentTurnIndex ? "? " : "  ";
                Debug.Log($"{marker}{i + 1}. {actor.actorName} (Speed: {actor.speed})");
            }
        }
        
        /// <summary>
        /// Get debug information
        /// </summary>
        public string GetDebugInfo()
        {
            var info = $"Round {roundNumber}, Turn {currentTurnIndex + 1}/{allActors.Count}\n";
            info += $"Current: {CurrentActor?.actorName ?? "None"}\n";
            info += "Queue: ";
            foreach (var actor in allActors)
            {
                info += $"{actor.actorName}({actor.speed}) ";
            }
            return info;
        }
}
