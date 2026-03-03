using UnityEngine;

[CreateAssetMenu(fileName = "BoothsDatabase", menuName = "ScriptableObjects/BoothsDatabase", order = 1)]
public class BoothsDatabase : ScriptableObject
{
    [SerializeField] private BoothData[] booths;

       public BoothData GetBoothData(string boothName)
        {
            foreach (BoothData booth in booths)
            {
                if (booth.boothName == boothName)
                {
                    return booth;
                }
            }
            Debug.LogWarning($"Booth with name {boothName} not found in database.");
            return null;
    }
}

public class BoothData
{
    public string boothName;
    public string description;
    public Sprite boothImage;
    public Encounter[] encounters;
    public string sceneToLoad;
    public BoothData(string name, string desc, Sprite image, string sceneToLoad)
    {
        boothName = name;
        description = desc;
        boothImage = image;
        this.sceneToLoad = sceneToLoad;
    }
}