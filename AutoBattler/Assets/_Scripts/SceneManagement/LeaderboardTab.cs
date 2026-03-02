using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Leaderboard tab component that displays player rankings.
/// Designed to work as a tab within the MenusManager.
/// Integrates with UserDatabaseManager to fetch and display leaderboard data.
/// </summary>
public class LeaderboardTab : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Container where leaderboard entries will be spawned")]
    public Transform leaderboardContainer;
    
    [Tooltip("Prefab for individual leaderboard entry")]
    public GameObject leaderboardEntryPrefab;
    
    [Tooltip("Text to show when leaderboard is empty")]
    public UnityEngine.UI.Text emptyLeaderboardText;
    
    [Tooltip("Button to refresh leaderboard data")]
    public Button refreshButton;
    
    [Header("Display Settings")]
    [Tooltip("Maximum number of entries to display")]
    public int maxEntriesToDisplay = 10;
    
    [Tooltip("Highlight the current player's entry")]
    public bool highlightCurrentPlayer = true;
    
    [Tooltip("Color for current player highlight")]
    public Color currentPlayerColor = new Color(1f, 0.8f, 0.2f, 0.3f);
    
    // Initialization state
    private bool isInitialized = false;
    private List<GameObject> spawnedEntries = new List<GameObject>();

    #region Unity Lifecycle

    private void OnEnable()
    {
        // Refresh leaderboard when tab becomes active
        if (isInitialized)
        {
            RefreshLeaderboard();
        }else
        {
            InitializeAsTab();
        }
    }

    #endregion

    #region Initialization

    /// <summary>
    /// Initialize as a tab within MenusManager
    /// </summary>
    public void InitializeAsTab()
    {
        if (isInitialized)
        {
            Debug.Log("[LeaderboardTab] Already initialized, skipping");
            return;
        }
        
        Debug.Log("[LeaderboardTab] Initializing as tab");
        
        SetupLeaderboardTab();
        isInitialized = true;
    }
    
    private void SetupLeaderboardTab()
    {
        Debug.Log("[LeaderboardTab] Setting up leaderboard tab");
        
        ValidateUISetup();
        SetupRefreshButton();
        RefreshLeaderboard();
        
        Debug.Log("[LeaderboardTab] Leaderboard tab setup complete!");
    }
    
    private void ValidateUISetup()
    {
        bool hasRequiredComponents = true;
        
        if (leaderboardContainer == null)
        {
            Debug.LogError("[LeaderboardTab] leaderboardContainer not assigned!");
            hasRequiredComponents = false;
        }
        
        if (leaderboardEntryPrefab == null)
        {
            Debug.LogError("[LeaderboardTab] leaderboardEntryPrefab not assigned!");
            hasRequiredComponents = false;
        }
        
        if (!hasRequiredComponents)
        {
            Debug.LogError("[LeaderboardTab] Missing required UI components - please assign in inspector!");
        }
    }
    
    private void SetupRefreshButton()
    {
        if (refreshButton != null)
        {
            refreshButton.onClick.AddListener(RefreshLeaderboard);
        }
    }

    #endregion

    #region Leaderboard Data & Display

    /// <summary>
    /// Refresh the leaderboard display with latest data from database
    /// </summary>
    public void RefreshLeaderboard()
    {
        Debug.Log("[LeaderboardTab] Refreshing leaderboard");
        
        ClearLeaderboard();
        LoadLeaderboardData();
    }
    
    private void ClearLeaderboard()
    {
        // Destroy all spawned entries
        foreach (var entry in spawnedEntries)
        {
            if (entry != null)
            {
                Destroy(entry);
            }
        }
        spawnedEntries.Clear();
    }
    
    private void LoadLeaderboardData()
    {
        try
        {
            bool isOnlineMode = Login.IsOnlineMode();
            
            using (var databaseManager = new UserDatabaseManager())
            {
                databaseManager.Initialize(isOnlineMode);
                
                // Get leaderboard data sorted by level and experience
                var leaderboardData = databaseManager.GetLeaderboard(maxEntriesToDisplay);
                
                if (leaderboardData == null || leaderboardData.Count == 0)
                {
                    ShowEmptyLeaderboard();
                    return;
                }
                
                DisplayLeaderboardEntries(leaderboardData);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[LeaderboardTab] Error loading leaderboard: {ex.Message}");
            ShowEmptyLeaderboard();
        }
    }
    
    private void ShowEmptyLeaderboard()
    {
        if (emptyLeaderboardText != null)
        {
            emptyLeaderboardText.gameObject.SetActive(true);
            emptyLeaderboardText.text = "No players found on the leaderboard";
        }
    }
    
    private void DisplayLeaderboardEntries(List<LeaderboardEntry> entries)
    {
        if (emptyLeaderboardText != null)
        {
            emptyLeaderboardText.gameObject.SetActive(false);
        }
        
        Debug.Log($"[LeaderboardTab] Displaying {entries.Count} leaderboard entries");
        
        for (int i = 0; i < entries.Count; i++)
        {
            CreateLeaderboardEntry(i + 1, entries[i]);
        }
        
        Debug.Log($"[LeaderboardTab] Successfully spawned {spawnedEntries.Count} entry GameObjects");
    }
    
    private void CreateLeaderboardEntry(int rank, LeaderboardEntry data)
    {
        if (leaderboardEntryPrefab == null || leaderboardContainer == null)
        {
            Debug.LogError("[LeaderboardTab] Cannot create entry - prefab or container is null!");
            return;
        }
        
        GameObject entryObj = Instantiate(leaderboardEntryPrefab, leaderboardContainer);
        entryObj.name = $"LeaderboardEntry_{rank}_{data.username}";
        spawnedEntries.Add(entryObj);
        
        Debug.Log($"[LeaderboardTab] Created entry #{rank} for {data.username}");
        
        // Get UI components from entry prefab
        var rankText = entryObj.transform.Find("RankText")?.GetComponent<UnityEngine.UI.Text>();
        var nameText = entryObj.transform.Find("NameText")?.GetComponent<UnityEngine.UI.Text>();
        var levelText = entryObj.transform.Find("LevelText")?.GetComponent<UnityEngine.UI.Text>();
        var itemsText = entryObj.transform.Find("ItemsText")?.GetComponent<UnityEngine.UI.Text>();
        var enemiesText = entryObj.transform.Find("EnemiesText")?.GetComponent<UnityEngine.UI.Text>();
        var boothsText = entryObj.transform.Find("BoothsText")?.GetComponent<UnityEngine.UI.Text>();
        var backgroundImage = entryObj.GetComponent<Image>();
        
        // Debug which components were found
        if (rankText == null) Debug.LogWarning($"[LeaderboardTab] Entry #{rank}: RankText not found!");
        if (nameText == null) Debug.LogWarning($"[LeaderboardTab] Entry #{rank}: NameText not found!");
        if (levelText == null) Debug.LogWarning($"[LeaderboardTab] Entry #{rank}: LevelText not found!");
        if (itemsText == null) Debug.LogWarning($"[LeaderboardTab] Entry #{rank}: ItemsText not found!");
        if (enemiesText == null) Debug.LogWarning($"[LeaderboardTab] Entry #{rank}: EnemiesText not found!");
        if (boothsText == null) Debug.LogWarning($"[LeaderboardTab] Entry #{rank}: BoothsText not found!");
        
        // Set entry data
        if (rankText != null)
            rankText.text = $"#{rank}";
        
        if (nameText != null)
            nameText.text = data.username;
        
        if (levelText != null)
            levelText.text = $"Lv. {data.level}";
        
        if (itemsText != null)
            itemsText.text = $"{data.itemsCollected} Items";
        
        if (enemiesText != null)
            enemiesText.text = $"{data.enemiesDefeated} Enemies";
        
        if (boothsText != null)
            boothsText.text = $"{data.boothsVisited} Booths";
        
        // Highlight current player
        if (highlightCurrentPlayer && Login.IsLoggedIn && data.username == Login.CurrentUsername)
        {
            if (backgroundImage != null)
            {
                backgroundImage.color = currentPlayerColor;
            }
            
            if (nameText != null)
            {
                nameText.fontStyle = FontStyle.Bold;
            }
        }
        
        Debug.Log($"[LeaderboardTab] Entry #{rank} complete: {data.username}, Lv.{data.level}, Active={entryObj.activeSelf}, Position={entryObj.transform.position}");
    }

    #endregion
}
