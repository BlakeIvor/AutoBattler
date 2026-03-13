using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Manager for the main Menus scene with tabbed interface.
/// Handles initialization, data loading, and tab management for:
/// - Player Info tab
/// - Equipment tab (CharacterEquipmentScene)
/// - Leaderboard tab
/// - Codex tab
/// - Booth Select tab
/// - Settings tab
/// </summary>
public class MenusManager : MonoBehaviour
{
    [Header("Tab System")]
    [Tooltip("Buttons for each tab")]
    public Button playerInfoTabButton;
    public Button equipmentTabButton;
    public Button leaderboardTabButton;
    public Button codexTabButton;
    public Button boothSelectButton;
    public Button settingsTabButton; // New Settings tab button
    
    [Header("Tab Content Panels")]
    [Tooltip("Content panels that show/hide based on active tab")]
    public GameObject playerInfoPanel;
    public GameObject equipmentPanel;
    public GameObject leaderboardPanel;
    public GameObject codexPanel;
    public GameObject boothSelectPanel;
    public GameObject settingsPanel; // New Settings panel
    
    [Header("References")]
    [Tooltip("Equipment scene handler (should be on equipmentPanel)")]
    public CharacterEquipmentScene characterEquipmentScene;
    
    [Header("Settings")]
    public int defaultTab = 1; // 0=PlayerInfo, 1=Equipment, 2=Leaderboard, 3=Codex, 4=BoothSelect, 5=Settings
    
    // Current state
    private int currentActiveTab = -1;
    private bool isInitialized = false;
    
    private void Start()
    {
        Debug.Log("[MenusManager] Start called - initializing Menus scene");
        
        // Start initialization process
        StartCoroutine(InitializeMenusScene());
    }
    
    /// <summary>
    /// Initialize the menus scene with proper timing and data loading
    /// </summary>
    private IEnumerator InitializeMenusScene()
    {
        Debug.Log("[MenusManager] Starting menus scene initialization");
        
        // Step 1: Ensure user is logged in
        Debug.Log("[MenusManager] Checking authentication...");
        if (!Login.IsLoggedIn)
        {
            Debug.Log("[MenusManager] No user logged in! MenusManager requires authentication. Returning to login scene.");
            UnityEngine.SceneManagement.SceneManager.LoadScene("Login"); // or your login scene name
            yield break;
        }
        Debug.Log($"[MenusManager] User {Login.CurrentUsername} is authenticated!");
        
        // Step 2: Wait for GameManager to be ready
        Debug.Log("[MenusManager] Waiting for GameManager...");
        while (GameManager.Instance == null || !GameManager.Instance.IsReady)
        {
            yield return null;
        }
        Debug.Log("[MenusManager] GameManager ready!");
        
        // Step 3: Wait for PlayerAccount to be available
        Debug.Log("[MenusManager] Waiting for PlayerAccount...");
        while (PlayerAccount.Instance == null || PlayerAccount.Instance.playerData == null)
        {
            yield return null;
        }
        Debug.Log("[MenusManager] PlayerAccount ready!");
        
        // Step 4: Force reload player data to ensure latest data from file
        yield return StartCoroutine(ReloadPlayerData());
        
        // Step 5: Setup UI and tabs
        SetupTabs();
        
        // Step 6: Mark as ready BEFORE setting default tab
        isInitialized = true;
        
        // Step 7: Set default active tab (now that we're initialized)
        SwitchToTab(defaultTab);
        
        Debug.Log("[MenusManager] Menus scene initialization complete!");
    }
    
    /// <summary>
    /// Force reload player data from file to ensure we have latest data
    /// </summary>
    private IEnumerator ReloadPlayerData()
    {
        Debug.Log("[MenusManager] Reloading player data to ensure latest data is available");
        
        if (!Login.IsLoggedIn)
        {
            Debug.LogError("[MenusManager] Cannot reload data - no user logged in!");
            yield break;
        }
        
        if (PlayerAccount.Instance == null)
        {
            Debug.LogError("[MenusManager] PlayerAccount not available for data reload!");
            yield break;
        }
        
        // Force reload from file
        PlayerAccount.Instance.ReloadPlayerData();
        
        // Wait a frame for the data to be processed
        yield return null;
        
        // Reload equipment data into PlayerEquipmentManager with fresh data
        if (PlayerEquipmentManager.Instance != null)
        {
            var playerData = PlayerAccount.Instance.playerData;
            if (playerData?.equippedItems != null)
            {
                Debug.Log($"[MenusManager] Reloading {playerData.equippedItems.Length} equipment items with fresh data");
                PlayerEquipmentManager.Instance.LoadEquipmentData(playerData.equippedItems);
            }
            else
            {
                Debug.Log("[MenusManager] No equipment data to reload - clearing equipment");
                PlayerEquipmentManager.Instance.LoadEquipmentData(new string[0]);
            }
        }
        
        Debug.Log("[MenusManager] Player data reload complete");
    }
    
    /// <summary>
    /// Setup tab buttons and initial state
    /// </summary>
    private void SetupTabs()
    {
        Debug.Log("[MenusManager] Setting up tab system");
        
        // Setup button listeners
        if (playerInfoTabButton != null)
            playerInfoTabButton.onClick.AddListener(() => SwitchToTab(0));
        
        if (equipmentTabButton != null)
            equipmentTabButton.onClick.AddListener(() => SwitchToTab(1));
        
        if (leaderboardTabButton != null)
            leaderboardTabButton.onClick.AddListener(() => SwitchToTab(2));
        
        if (codexTabButton != null)
            codexTabButton.onClick.AddListener(() => SwitchToTab(3));

        if (boothSelectButton != null)
            boothSelectButton.onClick.AddListener(() => SwitchToTab(4));

        if (settingsTabButton != null)
            settingsTabButton.onClick.AddListener(() => SwitchToTab(5));

        // Auto-find CharacterEquipmentScene if not assigned
        if (characterEquipmentScene == null && equipmentPanel != null)
        {
            characterEquipmentScene = equipmentPanel.GetComponentInChildren<CharacterEquipmentScene>();
            Debug.Log($"[MenusManager] CharacterEquipmentScene {(characterEquipmentScene != null ? "found" : "NOT FOUND")} in equipment panel");
        }
        
        // Initially hide all panels
        HideAllPanels();
        
        Debug.Log("[MenusManager] Tab system setup complete");
    }
    
    /// <summary>
    /// Switch to a specific tab
    /// </summary>
    public void SwitchToTab(int tabIndex)
    {
        if (!isInitialized)
        {
            Debug.LogWarning("[MenusManager] Cannot switch tabs - not yet initialized");
            return;
        }
        
        if (currentActiveTab == tabIndex)
        {
            Debug.Log($"[MenusManager] Tab {tabIndex} already active");
            return;
        }
        
        Debug.Log($"[MenusManager] Switching to tab {tabIndex}");
        
        // Hide all panels first
        HideAllPanels();
        
        // Update button states
        UpdateTabButtonStates(tabIndex);
        
        // Show the selected panel and handle its initialization
        switch (tabIndex)
        {
            case 0: // Player Info
                ShowPlayerInfoTab();
                break;
            case 1: // Equipment
                ShowEquipmentTab();
                break;
            case 2: // Leaderboard
                ShowLeaderboardTab();
                break;
            case 3: // Codex
                ShowCodexTab();
                break;
            case 4: // Booth Select
                ShowBoothSelectTab();
                break;
            case 5: // Settings
                ShowSettingsTab();
                break;
            default:
                Debug.LogWarning($"[MenusManager] Unknown tab index: {tabIndex}");
                return;
        }
        
        currentActiveTab = tabIndex;
        Debug.Log($"[MenusManager] Successfully switched to tab {tabIndex}");
    }
    
    /// <summary>
    /// Hide all tab panels
    /// </summary>
    private void HideAllPanels()
    {
        if (playerInfoPanel != null) playerInfoPanel.SetActive(false);
        if (equipmentPanel != null) equipmentPanel.SetActive(false);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        if (codexPanel != null) codexPanel.SetActive(false);
        if (boothSelectPanel != null) boothSelectPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }
    
    /// <summary>
    /// Update visual state of tab buttons
    /// </summary>
    private void UpdateTabButtonStates(int activeTabIndex)
    {
        // You can implement visual feedback here (colors, sprites, etc.)
        // For now, just update interactability
        if (playerInfoTabButton != null) 
            playerInfoTabButton.interactable = (activeTabIndex != 0);
        if (equipmentTabButton != null) 
            equipmentTabButton.interactable = (activeTabIndex != 1);
        if (leaderboardTabButton != null) 
            leaderboardTabButton.interactable = (activeTabIndex != 2);
        if (codexTabButton != null) 
            codexTabButton.interactable = (activeTabIndex != 3);
        if (boothSelectButton != null)
            boothSelectButton.interactable = (activeTabIndex != 4);
        if (settingsTabButton != null)
            settingsTabButton.interactable = (activeTabIndex != 5);
    }
    
    /// <summary>
    /// Show and initialize Player Info tab
    /// </summary>
    private void ShowPlayerInfoTab()
    {
        Debug.Log("[MenusManager] Showing Player Info tab");
        
        if (playerInfoPanel != null)
        {
            playerInfoPanel.SetActive(true);
            
            // TODO: Initialize player info display
            // - Show player name
            // - Show selected class
            // - Show stats/progression
            // - Show achievement summary
        }
    }
    
    /// <summary>
    /// Show and initialize Equipment tab
    /// </summary>
    private void ShowEquipmentTab()
    {
        Debug.Log("[MenusManager] Showing Equipment tab");
        
        if (equipmentPanel != null)
        {
            equipmentPanel.SetActive(true);
            
            // Initialize the equipment scene if it hasn't been initialized yet
            if (characterEquipmentScene != null)
            {
                Debug.Log("[MenusManager] Initializing CharacterEquipmentScene for tab usage");
                characterEquipmentScene.InitializeAsTab();
            }
            else
            {
                Debug.LogWarning("[MenusManager] CharacterEquipmentScene not found on equipment panel!");
            }
        }
    }
    
    /// <summary>
    /// Show and initialize Leaderboard tab
    /// </summary>
    private void ShowLeaderboardTab()
    {
        Debug.Log("[MenusManager] Showing Leaderboard tab");
        
        if (leaderboardPanel != null)
        {
            leaderboardPanel.SetActive(true);
            
            // TODO: Initialize leaderboard display
            // - Load leaderboard data
            // - Show top players
            // - Show player's ranking
            // - Show filtering options
        }
    }
    
    /// <summary>
    /// Show and initialize Codex tab
    /// </summary>
    private void ShowCodexTab()
    {
        Debug.Log("[MenusManager] Showing Codex tab");
        
        if (codexPanel != null)
        {
            codexPanel.SetActive(true);
            
            // TODO: Initialize codex display
            // - Show item database
            // - Show enemy information
            // - Show lore/story content
            // - Show discovery progress
        }
    }

    private void ShowBoothSelectTab()
    {
        Debug.Log("[MenusManager] Showing Booth Select tab");

        if (boothSelectPanel != null)
        {
            boothSelectPanel.SetActive(true);
            
            // Initialize the booth selection tab if it hasn't been initialized yet
            var boothSelectionTab = boothSelectPanel.GetComponent<BoothSelectionTab>();
            if (boothSelectionTab != null)
            {
                Debug.Log("[MenusManager] Initializing BoothSelectionTab for tab usage");
                boothSelectionTab.InitializeAsTab();
            }
            else
            {
                Debug.LogWarning("[MenusManager] BoothSelectionTab component not found on booth select panel!");
            }
        }
    }

    /// <summary>
    /// Show and initialize Settings tab
    /// </summary>
    private void ShowSettingsTab()
    {
        Debug.Log("[MenusManager] Showing Settings tab");
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
            var settingsTab = settingsPanel.GetComponent<SettingsTab>();
            if (settingsTab != null)
            {
                settingsTab.InitializeAsTab();
            }
            else
            {
                Debug.LogWarning("[MenusManager] SettingsTab component not found on settings panel!");
            }
        }
    }

    /// <summary>
    /// Public method to refresh data (can be called when returning from other scenes)
    /// </summary>
    public void RefreshData()
    {
        if (!isInitialized)
        {
            Debug.LogWarning("[MenusManager] Cannot refresh data - not yet initialized");
            return;
        }
        
        Debug.Log("[MenusManager] Refreshing data...");
        StartCoroutine(ReloadPlayerData());
    }
    
    /// <summary>
    /// Save current state (equipment/inventory changes)
    /// </summary>
    public void SaveData()
    {
        if (!Login.IsLoggedIn)
        {
            Debug.LogError("[MenusManager] Cannot save - no user logged in!");
            return;
        }
        
        if (PlayerAccount.Instance == null)
        {
            Debug.LogError("[MenusManager] Cannot save - PlayerAccount not available");
            return;
        }
        
        // Save via PlayerAccount (equipment is now auto-saved, but we can force a manual save)
        var inventoryHolder = FindFirstObjectByType<InventoryHolder>();
        PlayerAccount.Instance.SaveInventoryAndEquipment(inventoryHolder);
        
        Debug.Log("[MenusManager] Data saved manually");
    }
    
    /// <summary>
    /// Get current active tab index
    /// </summary>
    public int GetCurrentTab()
    {
        return currentActiveTab;
    }
    
    /// <summary>
    /// Check if menus are fully initialized
    /// </summary>
    public bool IsReady => isInitialized;
}
