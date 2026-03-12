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
    
    [Tooltip("Prefab for turn icon")]
    public GameObject turnIconPrefab;
    
    [Tooltip("Maximum number of upcoming turns to display")]
    public int maxIconsToShow = 6;
    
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
        
        ClearIcons();
        
        // Get projected turns (wraps around to show future rounds)
        var projectedTurns = currentQueue.GetProjectedTurns(maxIconsToShow);
        
        // Create icons for projected turns
        for (int i = 0; i < projectedTurns.Count; i++)
        {
            var actor = projectedTurns[i];
            
            if (actor != null && actor.IsAlive)
            {
                CreateTurnIcon(actor, i == 0);
            }
        }
    }
    
    /// <summary>
    /// Create a turn icon for an actor
    /// </summary>
    private void CreateTurnIcon(CombatActor actor, bool isCurrent)
    {
        if (turnIconPrefab == null || iconContainer == null)
        {
            Debug.LogError("[TurnQueueUI] Missing turn icon prefab or container!");
            return;
        }
        
        var iconObj = Instantiate(turnIconPrefab, iconContainer);
        var icon = iconObj.GetComponent<TurnIcon>();
        
        if (icon == null)
        {
            icon = iconObj.AddComponent<TurnIcon>();
        }
        
        // Setup icon
        icon.Setup(actor, isCurrent);
        icon.SetColors(
            isCurrent ? currentActorColor : normalColor,
            actor.isPlayer ? playerColor : enemyColor
        );
        
        // Set size
        var rectTransform = iconObj.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
        }
        
        turnIcons.Add(icon);
    }
    
    /// <summary>
    /// Clear all icons
    /// </summary>
    private void ClearIcons()
    {
        foreach (var icon in turnIcons)
        {
            if (icon != null && icon.gameObject != null)
            {
                Destroy(icon.gameObject);
            }
        }
        turnIcons.Clear();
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
