using UnityEngine;
using UnityEngine.SceneManagement;

public class BoothSelection : MonoBehaviour
{
    [SerializeField] BoothsDatabase boothsDatabase;
    public string selectedBoothName;
    public BoothSelectionTab boothUIVisual;

    

    public bool SelectBooth(string boothName)
    {
        BoothData booth = boothsDatabase.GetBoothData(boothName);
        if (booth != null)
        {
            selectedBoothName = booth.boothName;
            Debug.Log($"Selected booth: {selectedBoothName}");
            SceneManager.LoadScene(booth.sceneToLoad);
            return true;
        }
        else
        {
            Debug.LogWarning($"Booth '{boothName}' not found in database.");
            return false;
        }
    }

    public Encounter GetEncounterFromSelectedBooth()
    {
        if ( selectedBoothName == null )
        {
            Debug.LogWarning("No booth selected. Cannot retrieve encounter.");
            return null;
        }
        int possibleEncounters = boothsDatabase.GetBoothData(selectedBoothName).encounters.Length;
        if (possibleEncounters == 0)
        {
            Debug.LogWarning($"Selected booth '{selectedBoothName}' has no encounters defined.");
            return null;
        }
        int randomIndex = Random.Range(0, possibleEncounters);
        Encounter encounter = boothsDatabase.GetBoothData(selectedBoothName).encounters[randomIndex];
        return encounter;
    }
}
