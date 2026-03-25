using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Booth Selection tab component that displays available booths (levels).
/// Redesigned with a list on the right and detailed info panel on the left.
/// </summary>
public class BoothSelectionTab : MonoBehaviour
{
    [Header("UI Layout")]
    [Tooltip("Container for booth list entries on the right")]
    public Transform boothListContainer;
    
    [Tooltip("Prefab for individual booth list entry (small horizontal row)")]
    public GameObject boothListEntryPrefab;
    
    [Header("Detail Panel - Left Side")]
    [Tooltip("Panel that shows detailed booth information")]
    public GameObject detailPanel;
    
    [Tooltip("Text to show when no booth is selected")]
    public TextMeshProUGUI emptyDetailText;
    
    [Tooltip("Booth name in detail panel")]
    public TextMeshProUGUI detailBoothName;
    
    [Tooltip("Booth description in detail panel")]
    public TextMeshProUGUI detailDescription;
    
    [Tooltip("Recommended level text")]
    public TextMeshProUGUI detailRecommendedLevel;
    
    [Tooltip("Video player for booth trailer")]
    public VideoPlayer detailVideoPlayer;

    [Tooltip("Gameplay image placeholder in detail panel // use if no video available")]
    public Image detailGameplayImage;

    [Tooltip("Enemy icons container")]
    public Transform detailEnemyIconsContainer;
    
    [Tooltip("Gear icons container")]
    public Transform detailGearIconsContainer;
    
    [Tooltip("Play button in detail panel")]
    public Button detailPlayButton;

    [Tooltip("Scan QR button shown when booth locked")]
    public Button detailScanButton;

    [Tooltip("Override play button - allows playing any booth without permanently unlocking it")]
    public Button detailOverridePlayButton;
    
    [Header("Booth Selection Reference")]
    [Tooltip("Reference to the BoothSelection manager")]
    public BoothSelection boothSelection;
    
    [Header("Display Settings")]
    [Tooltip("Color for locked booth entries")]
    public Color lockedBoothColor = new Color(0.5f, 0.5f, 0.5f, 0.8f);
    
    [Tooltip("Highlight color for selected booth")]
    public Color selectedHighlightColor = new Color(1f, 0.8f, 0.2f, 1f);
    
    [Tooltip("Highlight glow intensity")]
    public float glowIntensity = 2f;
    
    // State
    private bool isInitialized = false;
    private List<GameObject> spawnedListEntries = new List<GameObject>();
    private BoothData currentlySelectedBooth = null;
    private GameObject currentlySelectedEntry = null;

    #region Unity Lifecycle

    private void OnEnable()
    {
        // Ensure first booth unlocked before refreshing list so UI reflects it
        TryEnsureFirstBoothUnlocked();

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

    public void InitializeAsTab()
    {
        if (isInitialized)
        {
            return;
        }
        
        SetupBoothSelectionTab();
        isInitialized = true;
    }
    
    private void SetupBoothSelectionTab()
    {
        ValidateUISetup();
        RefreshBoothList();
        ShowEmptyDetail();
    }
    
    private void ValidateUISetup()
    {
        bool hasRequiredComponents = true;
        
        if (boothListContainer == null)
        {
            Debug.LogError("[BoothSelectionTab] boothListContainer not assigned!");
            hasRequiredComponents = false;
        }
        
        if (boothListEntryPrefab == null)
        {
            Debug.LogError("[BoothSelectionTab] boothListEntryPrefab not assigned!");
            hasRequiredComponents = false;
        }
        
        if (detailPanel == null)
        {
            Debug.LogError("[BoothSelectionTab] detailPanel not assigned!");
            hasRequiredComponents = false;
        }
        
        if (boothSelection == null)
        {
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

    #endregion

    #region Booth List Display

    public void RefreshBoothList()
    {
        ClearBoothList();
        LoadBoothData();
    }
    
    private void ClearBoothList()
    {
        foreach (var entry in spawnedListEntries)
        {
            if (entry != null)
            {
                Destroy(entry);
            }
        }
        spawnedListEntries.Clear();
        currentlySelectedBooth = null;
        currentlySelectedEntry = null;
    }
    
    private void LoadBoothData()
    {
        try
        {
            if (boothSelection == null || boothSelection.GetBoothsDatabase() == null)
            {
                Debug.LogError("[BoothSelectionTab] BoothSelection or BoothsDatabase is null!");
                return;
            }
            
            var boothsDatabase = boothSelection.GetBoothsDatabase();
            var allBooths = boothsDatabase.GetAllBooths();
            
            if (allBooths == null || allBooths.Length == 0)
            {
                Debug.LogWarning("[BoothSelectionTab] No booths in database!");
                return;
            }
            
            List<string> unlockedBooths = GetPlayerUnlockedBooths();
            
            // Create list entries for all booths
            foreach (var booth in allBooths)
            {
                bool isUnlocked = IsBoothUnlocked(booth.boothName, unlockedBooths);
                CreateBoothListEntry(booth, isUnlocked);
            }
            
            // Auto-select first booth
            if (spawnedListEntries.Count > 0)
            {
                SelectBoothEntry(allBooths[0], spawnedListEntries[0]);
            }
            
            // Force layout rebuild
            Canvas.ForceUpdateCanvases();
            if (boothListContainer != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(boothListContainer.GetComponent<RectTransform>());
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[BoothSelectionTab] Error loading booth data: {ex.Message}");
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
    
    private void CreateBoothListEntry(BoothData boothData, bool isUnlocked)
    {
        if (boothListEntryPrefab == null || boothListContainer == null)
        {
            Debug.LogError("[BoothSelectionTab] Cannot create entry - prefab or container is null!");
            return;
        }
        
        GameObject entryObj = Instantiate(boothListEntryPrefab, boothListContainer, false);
        entryObj.name = $"BoothListEntry_{boothData.boothName}";
        spawnedListEntries.Add(entryObj);
        
        // Ensure proper RectTransform setup
        RectTransform rectTransform = entryObj.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.localScale = Vector3.one;
            rectTransform.localPosition = Vector3.zero;
            rectTransform.anchoredPosition = Vector2.zero;
        }
        
        // Get UI components from prefab
        var nameText = entryObj.transform.Find("BoothNameText")?.GetComponent<UnityEngine.UI.Text>();
        var thumbnailImage = entryObj.transform.Find("ThumbnailImage")?.GetComponent<Image>();
        var backgroundImage = entryObj.GetComponent<Image>();
        var button = entryObj.GetComponent<Button>();
        var outline = entryObj.GetComponent<Outline>();
        
        // Set booth data
        if (nameText != null)
            nameText.text = boothData.boothName;
        
        if (thumbnailImage != null && boothData.boothImage != null)
        {
            thumbnailImage.sprite = boothData.boothImage;
            thumbnailImage.enabled = true;
        }
        
        // Apply locked visual if not unlocked
        if (!isUnlocked && backgroundImage != null)
        {
            backgroundImage.color = lockedBoothColor;
        }
        
        // Setup click handler
        if (button != null)
        {
            button.onClick.AddListener(() => SelectBoothEntry(boothData, entryObj));
        }
    }

    #endregion

    #region Booth Selection

    private void SelectBoothEntry(BoothData boothData, GameObject entryObj)
    {
        
        // Deselect previous entry
        if (currentlySelectedEntry != null)
        {
            var prevOutline = currentlySelectedEntry.GetComponent<Outline>();
            if (prevOutline != null)
            {
                prevOutline.enabled = false;
            }
        }
        
        // Highlight new selection
        currentlySelectedEntry = entryObj;
        currentlySelectedBooth = boothData;
        
        var outline = entryObj.GetComponent<Outline>();
        if (outline != null)
        {
            outline.enabled = true;
            outline.effectColor = selectedHighlightColor;
            outline.effectDistance = new Vector2(2, 2);
        }
        else
        {
            // Add outline if it doesn't exist
            outline = entryObj.AddComponent<Outline>();
            outline.effectColor = selectedHighlightColor;
            outline.effectDistance = new Vector2(2, 2);
        }
        
        // Update detail panel
        ShowBoothDetails(boothData);
    }

    #endregion

    #region Detail Panel

    private void ShowEmptyDetail()
    {
        if (detailPanel != null)
            detailPanel.SetActive(false);
        
        if (emptyDetailText != null)
        {
            emptyDetailText.gameObject.SetActive(true);
            emptyDetailText.text = "Select a booth!";
        }
    }
    
    private void ShowBoothDetails(BoothData booth)
    {
        if (emptyDetailText != null)
            emptyDetailText.gameObject.SetActive(false);
        
        if (detailPanel != null)
            detailPanel.SetActive(true);
        
        // Set booth name
        if (detailBoothName != null)
            detailBoothName.text = booth.boothName;
        
        // Set description
        if (detailDescription != null)
            detailDescription.text = booth.description;
        
        // Set recommended level
        if (detailRecommendedLevel != null)
            detailRecommendedLevel.text = $"Recommended Level: {booth.recommendedLevel}";

        // Uses image if no video available or no video player available
        if (detailVideoPlayer != null && booth.previewVideo != null)
        {
            detailVideoPlayer.clip = booth.previewVideo;
            detailVideoPlayer.gameObject.SetActive(true);
            if (detailGameplayImage != null)
                detailGameplayImage.gameObject.SetActive(false);
        }
        else
        {
            if (detailVideoPlayer != null)
                detailVideoPlayer.gameObject.SetActive(false);
            
            if (detailGameplayImage != null && booth.gameplayImage != null)
            {
                detailGameplayImage.sprite = booth.gameplayImage;
                detailGameplayImage.gameObject.SetActive(true);
            }
        }

        // Setup enemy icons
        SetupIconContainer(detailEnemyIconsContainer, booth.enemyIcons);
        
        // Setup gear icons
        SetupIconContainer(detailGearIconsContainer, booth.rareGearIcons);
        
        // Determine unlocked state: consider booth always-unlocked flag as unlocked
        bool isUnlocked = (booth != null && booth.isAlwaysUnlocked) || (PlayerAccount.Instance != null && PlayerAccount.Instance.IsBoothUnlocked(booth.boothName));

        // Setup play button (show only when unlocked)
        if (detailPlayButton != null)
        {
            detailPlayButton.onClick.RemoveAllListeners();
            detailPlayButton.onClick.AddListener(() => OnPlayBoothClicked(booth.boothName));
            detailPlayButton.gameObject.SetActive(isUnlocked);
            detailPlayButton.interactable = isUnlocked;
        }

        // Setup override play button: only show when locked (allows one-off play without unlocking)
        if (detailOverridePlayButton != null)
        {
            detailOverridePlayButton.onClick.RemoveAllListeners();
            detailOverridePlayButton.onClick.AddListener(() => OnPlayBoothClicked(booth.boothName, true));
            detailOverridePlayButton.gameObject.SetActive(!isUnlocked);
        }

        // Setup scan button visibility and handler when locked
        if (detailScanButton != null)
        {
            detailScanButton.onClick.RemoveAllListeners();
            if (!isUnlocked)
            {
                detailScanButton.gameObject.SetActive(true);
                detailScanButton.onClick.AddListener(() => {
                    var cam = FindFirstObjectByType<MobileCameraUI>();
                    if (cam != null)
                    {
                        cam.OpenCamera();
                        cam.StartQRScanning();
                    }
                    else
                    {
                        Debug.LogWarning("No MobileCameraUI found in scene to start QR scanning.");
                    }
                });
            }
            else
            {
                detailScanButton.gameObject.SetActive(false);
            }
        }
    }
    
    private void SetupIconContainer(Transform container, Sprite[] icons)
    {
        if (container == null) return;
        
        // Assume container has child Image objects named Icon1, Icon2, Icon3
        for (int i = 0; i < 3; i++)
        {
            var iconObj = container.Find($"Icon{i + 1}");
            if (iconObj != null)
            {
                var image = iconObj.GetComponent<Image>();
                if (image != null)
                {
                    if (icons != null && i < icons.Length && icons[i] != null)
                    {
                        image.sprite = icons[i];
                        image.enabled = true;
                    }
                    else
                    {
                        image.enabled = false;
                    }
                }
            }
        }
    }

    #endregion

    #region Button Callbacks

    // force=true will bypass the unlock check but will NOT persist an unlock
    private void OnPlayBoothClicked(string boothName, bool force = false)
    {
        if (!force)
        {
            bool isUnlocked = PlayerAccount.Instance != null && PlayerAccount.Instance.IsBoothUnlocked(boothName);
            if (!isUnlocked)
            {
                Debug.LogWarning($"[BoothSelectionTab] Booth '{boothName}' is locked. Use scan or override to play.");
                return;
            }
        }

        if (boothSelection != null)
        {
            boothSelection.SelectBooth(boothName);
        }
        else
        {
            Debug.LogError("[BoothSelectionTab] BoothSelection is null, cannot play booth!");
        }
    }

    #endregion

    // --- Added helpers ---
    private void TryEnsureFirstBoothUnlocked()
    {
        if (boothSelection == null)
            boothSelection = FindFirstObjectByType<BoothSelection>();

        if (boothSelection == null) return;

        var db = boothSelection.GetBoothsDatabase();
        if (db == null) return;

        var all = db.GetAllBooths();
        if (all == null || all.Length == 0) return;

        // Auto-unlock any booth that is marked as always unlocked for all players
        foreach (var booth in all)
        {
            if (booth != null && booth.isAlwaysUnlocked)
            {
                if (PlayerAccount.Instance != null && !PlayerAccount.Instance.IsBoothUnlocked(booth.boothName))
                {
                    PlayerAccount.Instance.UnlockBoothByName(booth.boothName);
                    Debug.Log($"Auto-unlocked (always) booth for all players: {booth.boothName}");
                }
            }
        }
    }

    /// <summary>
    /// Refresh the booth list UI and select the booth with the given name if present.
    /// Safe to call after unlocking to ensure the UI reflects the new state.
    /// </summary>
    public void RefreshAndSelectBooth(string boothName)
    {
        if (string.IsNullOrEmpty(boothName)) return;

        RefreshBoothList();

        // Find spawned entry by name
        string entryName = $"BoothListEntry_{boothName}";
        foreach (var entry in spawnedListEntries)
        {
            if (entry == null) continue;
            if (entry.name == entryName)
            {
                // Find BoothData from database
                var db = boothSelection != null ? boothSelection.GetBoothsDatabase() : null;
                BoothData booth = null;
                if (db != null)
                {
                    var all = db.GetAllBooths();
                    if (all != null)
                    {
                        foreach (var b in all)
                        {
                            if (b != null && b.boothName == boothName)
                            {
                                booth = b;
                                break;
                            }
                        }
                    }
                }

                if (booth != null)
                {
                    SelectBoothEntry(booth, entry);
                }
                else
                {
                    Debug.LogWarning($"RefreshAndSelectBooth: Booth data not found for {boothName}");
                }

                return;
            }
        }

        Debug.LogWarning($"RefreshAndSelectBooth: UI entry not found for {boothName}");
    }
}
