using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Booth Selection tab component that displays available booths (levels).
/// Designed to work as a tab within the MenusManager.
/// Shows unlocked booths and locked booths separately.
/// </summary>
public class BoothSelectionTab : MonoBehaviour
{
    [Header("Sub-Tab Buttons")]
    [Tooltip("Button to show unlocked booths")]
    public Button unlockedTabButton;
    
    [Tooltip("Button to show locked booths")]
    public Button lockedTabButton;
    
    [Header("Sub-Tab Panels")]
    [Tooltip("Panel containing unlocked booths content")]
    public GameObject unlockedPanel;
    
    [Tooltip("Panel containing locked booths content")]
    public GameObject lockedPanel;
    
    [Header("UI References")]
    [Tooltip("Container for unlocked booth entries (should be inside unlockedPanel)")]
    public Transform unlockedBoothsContainer;
    
    [Tooltip("Container for locked booth entries (should be inside lockedPanel)")]
    public Transform lockedBoothsContainer;
    
    [Tooltip("Prefab for individual booth entry")]
    public GameObject boothEntryPrefab;
    
    [Tooltip("Text to show when no booths are available")]
    public UnityEngine.UI.Text emptyBoothsText;
    
    [Tooltip("Button to refresh booth list")]
    public Button refreshButton;
    
    [Header("Booth Selection Reference")]
    [Tooltip("Reference to the BoothSelection manager")]
    public BoothSelection boothSelection;
    
    [Header("Display Settings")]
    [Tooltip("Color for locked booth entries")]
    public Color lockedBoothColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
    
    [Tooltip("Color for recommended booth highlight")]
    public Color recommendedBoothColor = new Color(0.2f, 0.8f, 1f, 0.4f);
    
    // Initialization state
    private bool isInitialized = false;
    private List<GameObject> spawnedEntries = new List<GameObject>();
    private string recommendedBoothName = null;
    private int currentSubTab = 0; // 0 = unlocked, 1 = locked

    #region Unity Lifecycle

    private void OnEnable()
    {
        // Refresh booth list when tab becomes active
        if (isInitialized)
        {
            RefreshBoothList();
        }
        else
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
            Debug.Log("[BoothSelectionTab] Already initialized, skipping");
            return;
        }
        
        Debug.Log("[BoothSelectionTab] Initializing as tab");
        
        SetupBoothSelectionTab();
        isInitialized = true;
    }
    
    private void SetupBoothSelectionTab()
    {
        Debug.Log("[BoothSelectionTab] Setting up booth selection tab");
        
        ValidateUISetup();
        SetupSubTabButtons();
        SetupRefreshButton();
        
        // Show unlocked tab by default BEFORE loading data
        SwitchSubTab(0);
        
        RefreshBoothList();
        
        Debug.Log("[BoothSelectionTab] Booth selection tab setup complete!");
    }
    
    private void ValidateUISetup()
    {
        bool hasRequiredComponents = true;
        
        if (unlockedPanel == null)
        {
            Debug.LogError("[BoothSelectionTab] unlockedPanel not assigned!");
            hasRequiredComponents = false;
        }
        
        if (lockedPanel == null)
        {
            Debug.LogError("[BoothSelectionTab] lockedPanel not assigned!");
            hasRequiredComponents = false;
        }
        
        if (unlockedBoothsContainer == null)
        {
            Debug.LogError("[BoothSelectionTab] unlockedBoothsContainer not assigned!");
            hasRequiredComponents = false;
        }
        else
        {
            // Validate that the container is the Content object of a scroll view
            ValidateScrollViewContainer(unlockedBoothsContainer, "unlockedBoothsContainer");
        }
        
        if (lockedBoothsContainer == null)
        {
            Debug.LogError("[BoothSelectionTab] lockedBoothsContainer not assigned!");
            hasRequiredComponents = false;
        }
        else
        {
            // Validate that the container is the Content object of a scroll view
            ValidateScrollViewContainer(lockedBoothsContainer, "lockedBoothsContainer");
        }
        
        if (boothEntryPrefab == null)
        {
            Debug.LogError("[BoothSelectionTab] boothEntryPrefab not assigned!");
            hasRequiredComponents = false;
        }
        else
        {
            // Validate that the prefab has a RectTransform
            if (boothEntryPrefab.GetComponent<RectTransform>() == null)
            {
                Debug.LogError("[BoothSelectionTab] boothEntryPrefab must have a RectTransform component (UI element)!");
                hasRequiredComponents = false;
            }
        }
        
        if (unlockedTabButton == null)
        {
            Debug.LogWarning("[BoothSelectionTab] unlockedTabButton not assigned - sub-tab switching disabled!");
        }
        
        if (lockedTabButton == null)
        {
            Debug.LogWarning("[BoothSelectionTab] lockedTabButton not assigned - sub-tab switching disabled!");
        }
        
        if (boothSelection == null)
        {
            // Try to find it
            boothSelection = FindFirstObjectByType<BoothSelection>();
            if (boothSelection == null)
            {
                Debug.LogError("[BoothSelectionTab] BoothSelection not found!");
                hasRequiredComponents = false;
            }
        }
        
        if (!hasRequiredComponents)
        {
            Debug.LogError("[BoothSelectionTab] Missing required UI components - please assign in inspector!");
        }
    }
    
    private void ValidateScrollViewContainer(Transform container, string containerName)
    {
        // Check if this is actually a Content object (should have RectTransform and likely a layout component)
        RectTransform rectTransform = container.GetComponent<RectTransform>();
        if (rectTransform == null)
        {
            Debug.LogError($"[BoothSelectionTab] {containerName} must be a UI element with RectTransform! Assign the 'Content' object from your ScrollView.");
            return;
        }
        
        // Check for layout components
        var verticalLayout = container.GetComponent<VerticalLayoutGroup>();
        var horizontalLayout = container.GetComponent<HorizontalLayoutGroup>();
        var gridLayout = container.GetComponent<GridLayoutGroup>();
        
        if (verticalLayout == null && horizontalLayout == null && gridLayout == null)
        {
            Debug.LogWarning($"[BoothSelectionTab] {containerName} ({container.name}) doesn't have a Layout Group component! " +
                           "For proper scrolling, add a Vertical Layout Group to the Content object.");
        }
        else
        {
            Debug.Log($"[BoothSelectionTab] {containerName} validation passed - using {container.name}");
        }
        
        // Check if parent has ScrollRect (typical hierarchy)
        var scrollRect = container.GetComponentInParent<ScrollRect>();
        if (scrollRect == null)
        {
            Debug.LogWarning($"[BoothSelectionTab] {containerName} ({container.name}) is not inside a ScrollRect! " +
                           "Make sure you've assigned the 'Content' object from your ScrollView.");
        }
        else
        {
            Debug.Log($"[BoothSelectionTab] {containerName} is correctly inside a ScrollRect ({scrollRect.name})");
        }
    }
    
    private void SetupSubTabButtons()
    {
        if (unlockedTabButton != null)
        {
            unlockedTabButton.onClick.AddListener(() => SwitchSubTab(0));
        }
        
        if (lockedTabButton != null)
        {
            lockedTabButton.onClick.AddListener(() => SwitchSubTab(1));
        }
    }
    
    private void SetupRefreshButton()
    {
        if (refreshButton != null)
        {
            refreshButton.onClick.AddListener(RefreshBoothList);
        }
    }

    #endregion

    #region Sub-Tab Management

    /// <summary>
    /// Switch between unlocked and locked booth sub-tabs
    /// </summary>
    public void SwitchSubTab(int subTabIndex)
    {
        Debug.Log($"[BoothSelectionTab] Switching to sub-tab {subTabIndex}");
        currentSubTab = subTabIndex;
        
        // Show/hide panels
        if (unlockedPanel != null)
            unlockedPanel.SetActive(subTabIndex == 0);
        
        if (lockedPanel != null)
            lockedPanel.SetActive(subTabIndex == 1);
        
        // Update button states
        UpdateSubTabButtonStates();
        
        Debug.Log($"[BoothSelectionTab] Sub-tab switched to {(subTabIndex == 0 ? "Unlocked" : "Locked")}");
    }
    
    /// <summary>
    /// Update visual state of sub-tab buttons
    /// </summary>
    private void UpdateSubTabButtonStates()
    {
        if (unlockedTabButton != null)
            unlockedTabButton.interactable = (currentSubTab != 0);
        
        if (lockedTabButton != null)
            lockedTabButton.interactable = (currentSubTab != 1);
    }

    #endregion

    #region Booth List Display

    /// <summary>
    /// Refresh the booth list display with latest data
    /// </summary>
    public void RefreshBoothList()
    {
        Debug.Log("[BoothSelectionTab] Refreshing booth list");
        
        ClearBoothList();
        LoadBoothData();
    }
    
    private void ClearBoothList()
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
    
    private void LoadBoothData()
    {
        try
        {
            if (boothSelection == null || boothSelection.GetBoothsDatabase() == null)
            {
                Debug.LogError("[BoothSelectionTab] BoothSelection or BoothsDatabase is null!");
                ShowEmptyBooths();
                return;
            }
            
            var boothsDatabase = boothSelection.GetBoothsDatabase();
            var allBooths = boothsDatabase.GetAllBooths();
            
            if (allBooths == null || allBooths.Length == 0)
            {
                ShowEmptyBooths();
                return;
            }
            
            // Get player's unlocked booths
            List<string> unlockedBooths = GetPlayerUnlockedBooths();
            
            // Separate booths into unlocked and locked
            List<BoothData> unlocked = new List<BoothData>();
            List<BoothData> locked = new List<BoothData>();
            
            foreach (var booth in allBooths)
            {
                if (IsBoothUnlocked(booth.boothName, unlockedBooths))
                {
                    unlocked.Add(booth);
                }
                else
                {
                    locked.Add(booth);
                }
            }
            
            // Sort unlocked by recommended level descending (highest first)
            unlocked = unlocked.OrderByDescending(b => b.recommendedLevel).ToList();
            
            // Select a random locked booth as recommended
            SelectRandomRecommendedBooth(locked);
            
            DisplayBoothEntries(unlocked, locked);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[BoothSelectionTab] Error loading booth data: {ex.Message}");
            ShowEmptyBooths();
        }
    }
    
    private List<string> GetPlayerUnlockedBooths()
    {
        if (PlayerAccount.Instance?.playerData?.unlockedBooths != null)
        {
            return new List<string>(PlayerAccount.Instance.playerData.unlockedBooths);
        }
        return new List<string>();
    }
    
    private bool IsBoothUnlocked(string boothName, List<string> unlockedBooths)
    {
        return unlockedBooths.Contains(boothName);
    }
    
    private void SelectRandomRecommendedBooth(List<BoothData> lockedBooths)
    {
        if (lockedBooths.Count > 0)
        {
            int randomIndex = Random.Range(0, lockedBooths.Count);
            recommendedBoothName = lockedBooths[randomIndex].boothName;
            Debug.Log($"[BoothSelectionTab] Recommended booth: {recommendedBoothName}");
        }
        else
        {
            recommendedBoothName = null;
        }
    }
    
    private void ShowEmptyBooths()
    {
        if (emptyBoothsText != null)
        {
            emptyBoothsText.gameObject.SetActive(true);
            emptyBoothsText.text = "No booths available";
        }
    }
    
    private void DisplayBoothEntries(List<BoothData> unlockedBooths, List<BoothData> lockedBooths)
    {
        if (emptyBoothsText != null)
        {
            emptyBoothsText.gameObject.SetActive(false);
        }
        
        Debug.Log($"[BoothSelectionTab] Displaying {unlockedBooths.Count} unlocked and {lockedBooths.Count} locked booths");
        
        // Display unlocked booths
        foreach (var booth in unlockedBooths)
        {
            CreateBoothEntry(booth, true, false);
        }
        
        // Display locked booths
        foreach (var booth in lockedBooths)
        {
            bool isRecommended = booth.boothName == recommendedBoothName;
            CreateBoothEntry(booth, false, isRecommended);
        }
        
        Debug.Log($"[BoothSelectionTab] Successfully spawned {spawnedEntries.Count} booth entry GameObjects");
        
        // Force canvas and layout update to ensure proper positioning
        Canvas.ForceUpdateCanvases();
        if (unlockedBoothsContainer != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(unlockedBoothsContainer.GetComponent<RectTransform>());
        }
        if (lockedBoothsContainer != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(lockedBoothsContainer.GetComponent<RectTransform>());
        }
    }
    
    private void CreateBoothEntry(BoothData boothData, bool isUnlocked, bool isRecommended)
    {
        if (boothEntryPrefab == null)
        {
            Debug.LogError("[BoothSelectionTab] Cannot create entry - prefab is null!");
            return;
        }
        
        Transform container = isUnlocked ? unlockedBoothsContainer : lockedBoothsContainer;
        if (container == null)
        {
            Debug.LogError($"[BoothSelectionTab] Container is null for {(isUnlocked ? "unlocked" : "locked")} booth!");
            return;
        }
        
        // Instantiate with false for worldPositionStays to ensure proper UI positioning
        GameObject entryObj = Instantiate(boothEntryPrefab, container, false);
        entryObj.name = $"BoothEntry_{boothData.boothName}";
        spawnedEntries.Add(entryObj);
        
        // Ensure proper RectTransform setup
        RectTransform rectTransform = entryObj.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.localScale = Vector3.one;
            rectTransform.localPosition = Vector3.zero;
            rectTransform.anchoredPosition = Vector2.zero;
        }
        
        Debug.Log($"[BoothSelectionTab] Created entry for {boothData.boothName} (Unlocked: {isUnlocked}, Recommended: {isRecommended}) in container {container.name}");
        
        // Get UI components from entry prefab
        var backgroundImage = entryObj.GetComponent<Image>();
        var boothNameText = entryObj.transform.Find("BoothNameText")?.GetComponent<UnityEngine.UI.Text>();
        var thumbnailImage = entryObj.transform.Find("ThumbnailImage")?.GetComponent<Image>();
        var gameplayImage = entryObj.transform.Find("GameplayImage")?.GetComponent<Image>();
        var descriptionText = entryObj.transform.Find("DescriptionText")?.GetComponent<UnityEngine.UI.Text>();
        var recommendedLevelText = entryObj.transform.Find("RecommendedLevelText")?.GetComponent<UnityEngine.UI.Text>();
        var actionButton = entryObj.transform.Find("ActionButton")?.GetComponent<Button>();
        var buttonText = actionButton?.transform.Find("ButtonText")?.GetComponent<UnityEngine.UI.Text>();
        
        // Enemy icons
        var enemyIconsContainer = entryObj.transform.Find("EnemyIconsContainer");
        Image[] enemyIcons = new Image[3];
        if (enemyIconsContainer != null)
        {
            for (int i = 0; i < 3; i++)
            {
                enemyIcons[i] = enemyIconsContainer.transform.Find($"EnemyIcon{i + 1}")?.GetComponent<Image>();
            }
        }
        
        // Gear icons
        var gearIconsContainer = entryObj.transform.Find("GearIconsContainer");
        Image[] gearIcons = new Image[3];
        if (gearIconsContainer != null)
        {
            for (int i = 0; i < 3; i++)
            {
                gearIcons[i] = gearIconsContainer.transform.Find($"GearIcon{i + 1}")?.GetComponent<Image>();
            }
        }
        
        // Set booth data
        if (boothNameText != null)
            boothNameText.text = boothData.boothName;
        
        if (thumbnailImage != null && boothData.boothImage != null)
        {
            thumbnailImage.sprite = boothData.boothImage;
            thumbnailImage.enabled = true;
        }
        
        if (gameplayImage != null && boothData.gameplayImage != null)
        {
            gameplayImage.sprite = boothData.gameplayImage;
            gameplayImage.enabled = true;
        }
        
        if (descriptionText != null)
            descriptionText.text = boothData.description;
        
        if (recommendedLevelText != null)
            recommendedLevelText.text = $"Lv. {boothData.recommendedLevel}";
        
        // Set enemy icons
        for (int i = 0; i < 3; i++)
        {
            if (enemyIcons[i] != null && boothData.enemyIcons != null && i < boothData.enemyIcons.Length && boothData.enemyIcons[i] != null)
            {
                enemyIcons[i].sprite = boothData.enemyIcons[i];
                enemyIcons[i].enabled = true;
            }
            else if (enemyIcons[i] != null)
            {
                enemyIcons[i].enabled = false;
            }
        }
        
        // Set gear icons
        for (int i = 0; i < 3; i++)
        {
            if (gearIcons[i] != null && boothData.rareGearIcons != null && i < boothData.rareGearIcons.Length && boothData.rareGearIcons[i] != null)
            {
                gearIcons[i].sprite = boothData.rareGearIcons[i];
                gearIcons[i].enabled = true;
            }
            else if (gearIcons[i] != null)
            {
                gearIcons[i].enabled = false;
            }
        }
        
        // Setup action button
        if (actionButton != null)
        {
            if (isUnlocked)
            {
                // Unlocked booth - Play button
                if (buttonText != null)
                    buttonText.text = "PLAY";
                
                actionButton.onClick.AddListener(() => OnPlayBoothClicked(boothData.boothName));
                actionButton.interactable = true;
            }
            else
            {
                // Locked booth - Unlock button (for now, also plays the booth)
                if (buttonText != null)
                    buttonText.text = "UNLOCK";
                
                actionButton.onClick.AddListener(() => OnPlayBoothClicked(boothData.boothName));
                actionButton.interactable = true; // Enabled to allow playing locked booths for testing
            }
        }
        
        // Apply visual styles
        if (!isUnlocked)
        {
            // Grey out locked booths
            if (backgroundImage != null)
            {
                if (isRecommended)
                {
                    // Highlight recommended booth
                    backgroundImage.color = recommendedBoothColor;
                }
                else
                {
                    backgroundImage.color = lockedBoothColor;
                }
            }
            
            // Dim all text for locked booths
            if (boothNameText != null)
                boothNameText.color = new Color(0.7f, 0.7f, 0.7f);
            if (descriptionText != null)
                descriptionText.color = new Color(0.7f, 0.7f, 0.7f);
            if (recommendedLevelText != null)
                recommendedLevelText.color = new Color(0.7f, 0.7f, 0.7f);
        }
        
        Debug.Log($"[BoothSelectionTab] Entry setup complete for {boothData.boothName}");
    }

    #endregion

    #region Button Callbacks

    private void OnPlayBoothClicked(string boothName)
    {
        Debug.Log($"[BoothSelectionTab] Play button clicked for booth: {boothName}");
        
        if (boothSelection != null)
        {
            boothSelection.SelectBooth(boothName);
        }
        else
        {
            Debug.LogError("[BoothSelectionTab] BoothSelection is null, cannot play booth!");
        }
    }
    
    private void OnUnlockBoothClicked(string boothName)
    {
        Debug.Log($"[BoothSelectionTab] Unlock button clicked for booth: {boothName} (does nothing for now)");
        // TODO: Implement unlock logic
    }

    #endregion
}
