using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;

/// <summary>
/// Visual display of turn order queue.
/// Shows icons of upcoming actors in combat.
/// </summary>
public class TurnQueueUI : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Parent container for turn icons")]
    public Transform iconContainer;
    
    [Tooltip("Maximum number of upcoming turns to display")]
    public int maxIconsToShow = 4;
    
    [Header("Icon Settings")]
    [Tooltip("Size of turn icons")]
    public float iconSize = 50f;
    
    [Tooltip("Spacing between icons")]
    public float iconSpacing = 10f;
    
    [Tooltip("Highlight color for current actor")]
    public Color currentActorColor = Color.yellow;
    
    [Tooltip("Normal color for upcoming actors")]
    public Color normalColor = Color.white;
    
    [Tooltip("Player icon color")]
    public Color playerColor = Color.cyan;
    
    [Tooltip("Enemy icon color")]
    public Color enemyColor = Color.red;
    
    private List<TurnIcon> turnIcons = new List<TurnIcon>();
    private TurnQueue currentQueue;

    private void Awake()
    {
        CacheTurnIcons();
    }
    
    /// <summary>
    /// Initialize with turn queue
    /// </summary>
    public void Initialize(TurnQueue queue)
    {
        currentQueue = queue;
        
        if (currentQueue != null)
        {
            currentQueue.OnTurnChanged += OnTurnChanged;
            currentQueue.OnRoundEnd += OnRoundEnd;
        }
        
        RefreshDisplay();
    }
    
    private void OnDestroy()
    {
        if (currentQueue != null)
        {
            currentQueue.OnTurnChanged -= OnTurnChanged;
            currentQueue.OnRoundEnd -= OnRoundEnd;
        }
    }
    
    /// <summary>
    /// Refresh the entire display
    /// </summary>
    public void RefreshDisplay()
    {
        if (currentQueue == null)
        {
            Debug.LogWarning("[TurnQueueUI] No queue to display");
            return;
        }
        
        if (turnIcons.Count == 0)
        {
            CacheTurnIcons();
        }
        
        // Get projected turns (wraps around to show future rounds)
        var projectedTurns = currentQueue.GetProjectedTurns(maxIconsToShow);
        
        int iconCount = Mathf.Min(maxIconsToShow, turnIcons.Count);
        for (int i = 0; i < iconCount; i++)
        {
            var icon = turnIcons[i];
            var actor = i < projectedTurns.Count ? projectedTurns[i] : null;

            if (icon == null)
            {
                continue;
            }

            if (actor != null && actor.IsAlive)
            {
                icon.gameObject.SetActive(true);
                icon.Setup(actor, i == 0);
                icon.SetColors(
                    i == 0 ? currentActorColor : normalColor,
                    actor.isPlayer ? playerColor : enemyColor
                );
            }
            else
            {
                icon.gameObject.SetActive(false);
            }
        }
    }
    
    private void CacheTurnIcons()
    {
        turnIcons.Clear();

        if (iconContainer == null)
        {
            Debug.LogError("[TurnQueueUI] Missing icon container!");
            return;
        }

        for (int i = 0; i < iconContainer.childCount; i++)
        {
            var icon = iconContainer.GetChild(i).GetComponent<TurnIcon>();
            if (icon != null)
            {
                turnIcons.Add(icon);
            }
        }

        if (turnIcons.Count < maxIconsToShow)
        {
            Debug.LogWarning($"[TurnQueueUI] Expected at least {maxIconsToShow} turn icons under iconContainer, found {turnIcons.Count}.");
        }
    }
    
    /// <summary>
    /// Called when turn changes
    /// </summary>
    private void OnTurnChanged(CombatActor newActor)
    {
        RefreshDisplay();
    }
    
    /// <summary>
    /// Called when round ends
    /// </summary>
    private void OnRoundEnd(int roundNumber)
    {
        RefreshDisplay();
    }
}
