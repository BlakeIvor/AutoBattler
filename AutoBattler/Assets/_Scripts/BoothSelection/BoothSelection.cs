using UnityEngine;
using UnityEngine.SceneManagement;

public class BoothSelection : MonoBehaviour
{
    public static BoothSelection Instance;
    
    [SerializeField] BoothsDatabase boothsDatabase;
    public string selectedBoothName;
    private Encounter selectedEncounter;
    public BoothSelectionTab boothUIVisual;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(this.gameObject);
        
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Keep selection until explicitly cleared by consumer (e.g., CombatManager)
        Debug.Log($"[BoothSelection] Scene loaded: {scene.name} - keeping current selection: {selectedBoothName}");
    }

    /// <summary>
    /// Clear the currently selected booth/encounter so the manager can reuse selection later.
    /// Call this after the selected encounter has been consumed (e.g., by CombatManager).
    /// </summary>
    public void ClearSelection()
    {
        if (!string.IsNullOrEmpty(selectedBoothName) || selectedEncounter != null)
        {
            Debug.Log($"[BoothSelection] Clearing selection: {selectedBoothName}");
        }
        selectedBoothName = null;
        selectedEncounter = null;
    }

    public bool SelectBooth(string boothName)
    {
        BoothData booth = boothsDatabase.GetBoothData(boothName);
        if (booth != null)
        {
            selectedBoothName = booth.boothName;
            
            // Select random encounter
            selectedEncounter = GetRandomEncounterFromBooth(booth);
            
            Debug.Log($"[BoothSelection] Selected booth: {selectedBoothName}");
            SceneManager.LoadScene(booth.sceneToLoad);
            return true;
        }
        else
        {
            Debug.LogWarning($"[BoothSelection] Booth '{boothName}' not found in database.");
            return false;
        }
    }
    
    private Encounter GetRandomEncounterFromBooth(BoothData booth)
    {
        if (booth.encounters == null || booth.encounters.Length == 0)
        {
            Debug.LogWarning($"[BoothSelection] Booth '{booth.boothName}' has no encounters.");
            return null;
        }
        
        int randomIndex = Random.Range(0, booth.encounters.Length);
        return booth.encounters[randomIndex];
    }

    public Encounter GetEncounterFromSelectedBooth()
    {
        if (selectedEncounter == null)
        {
            Debug.LogWarning("[BoothSelection] No encounter selected.");
            return null;
        }
        
        return selectedEncounter;
    }
    
    public BoothsDatabase GetBoothsDatabase()
    {
        return boothsDatabase;
    }
}
