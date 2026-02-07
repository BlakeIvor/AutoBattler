using UnityEngine;

/// <summary>
/// Handles visual setup for scenes that display player characters but don't need UI.
/// Focuses on loading equipment data and updating visual representation.
/// Works with PlayerEquipmentManager for data, CharacterVisual for display.
/// </summary>
public class VisualSetup : MonoBehaviour
{
    [Header("Character Setup")]
    public GameObject characterPrefab;
    public Transform spawnPoint;

    [Header("Settings")]
    public bool autoSpawnCharacter = true;
    public bool autoLoadEquipment = true;

    private GameObject spawnedCharacter;

    private void Start()
    {
        Debug.Log("[VisualSetup] Start called");

        // Check if GameManager is ready
        if (GameManager.Instance != null && GameManager.Instance.IsReady)
        {
            Debug.Log("[VisualSetup] GameManager ready, setting up visuals");
            OnGameReady();
        }
        else
        {
            Debug.Log("[VisualSetup] Waiting for GameManager");
            GameManager.OnGameReady += OnGameReady;
        }
    }

    private void OnDestroy()
    {
        GameManager.OnGameReady -= OnGameReady;
    }

    /// <summary>
    /// Called when GameManager and all systems are ready
    /// </summary>
    private void OnGameReady()
    {
        Debug.Log("[VisualSetup] Game systems ready, setting up scene");

        // Unsubscribe to prevent double-calling
        GameManager.OnGameReady -= OnGameReady;

        // Setup the visual scene
        SetupScene();
    }

    /// <summary>
    /// Setup the visual scene
    /// </summary>
    private void SetupScene()
    {
        Debug.Log("[VisualSetup] Setting up visual scene");

        // Load equipment data from PlayerAccount first
        LoadEquipmentData();

        // Spawn character if configured
        if (autoSpawnCharacter)
        {
            SpawnCharacter();
        }

        // Apply equipment visuals if configured
        if (autoLoadEquipment)
        {
            ApplyEquipmentVisuals();
        }
    }

    /// <summary>
    /// Load equipment data from PlayerAccount into PlayerEquipmentManager
    /// </summary>
    private void LoadEquipmentData()
    {
        Debug.Log("[VisualSetup] Verifying equipment data is loaded");

        if (PlayerEquipmentManager.Instance == null)
        {
            Debug.LogError("[VisualSetup] PlayerEquipmentManager not available!");
            return;
        }

        // Equipment data should already be loaded by GameManager
        // Just verify it's there and log the status
        var helmet = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Helmet);
        var primary = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Primary);
        
        Debug.Log($"[VisualSetup] Equipment verification - Helmet: {(helmet != null ? helmet.itemID : "NONE")}, Primary: {(primary != null ? primary.itemID : "NONE")}");
        
        if (helmet == null && primary == null)
        {
            Debug.LogWarning("[VisualSetup] No equipment data found - player may appear with base visuals only");
        }
        else
        {
            Debug.Log("[VisualSetup] Equipment data confirmed loaded");
        }
    }

    /// <summary>
    /// Spawn character if needed
    /// </summary>
    private void SpawnCharacter()
    {
        if (characterPrefab == null)
        {
            Debug.LogWarning("[VisualSetup] No character prefab assigned");
            return;
        }

        Vector3 position = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        spawnedCharacter = Instantiate(characterPrefab, position, Quaternion.identity);

        Debug.Log("[VisualSetup] Character spawned");
    }

    /// <summary>
    /// Apply equipment visuals to CharacterVisual components
    /// </summary>
    private void ApplyEquipmentVisuals()
    {
        Debug.Log("[VisualSetup] Applying equipment visuals");

        // Find all CharacterVisual components in the scene
        var characterVisuals = FindObjectsByType<CharacterVisual>(FindObjectsSortMode.None);

        if (characterVisuals.Length == 0)
        {
            Debug.LogWarning("[VisualSetup] No CharacterVisual components found in scene");
            return;
        }

        // Update all CharacterVisual components
        foreach (var visual in characterVisuals)
        {
            visual.UpdateAllVisuals();
        }

        Debug.Log($"[VisualSetup] Updated {characterVisuals.Length} CharacterVisual components");
    }
}
