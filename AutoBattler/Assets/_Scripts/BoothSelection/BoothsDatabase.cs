using UnityEngine;
using UnityEngine.Serialization;
using System.Collections.Generic;
using UnityEngine.Video;

[CreateAssetMenu(fileName = "BoothsDatabase", menuName = "ScriptableObjects/BoothsDatabase", order = 1)]
public class BoothsDatabase : ScriptableObject
{
    [SerializeField] private BoothData[] booths;
    
    public BoothData[] GetAllBooths()
    {
        return booths;
    }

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

[System.Serializable]
public class BoothData
{
    public string boothName;
    public string description;
    public Sprite boothImage;
    public Sprite gameplayImage;
    public VideoClip previewVideo;
    public Encounter[] encounters;
    public string sceneToLoad;
    public int recommendedLevel;
    [Header("Auto Unlock")]
    [UnityEngine.Serialization.FormerlySerializedAs("autoUnlockIfPlayerHasBoots")]
    [Tooltip("If true, this booth is always unlocked for all players (set in the inspector)")]
    public bool isAlwaysUnlocked = false;
    
    [Header("Display Icons")]
    public Sprite[] enemyIcons = new Sprite[3];
    public Sprite[] rareGearIcons = new Sprite[3];
    
    public BoothData(string name, string desc, Sprite image, string sceneToLoad, VideoClip previewVideo)
    {
        boothName = name;
        description = desc;
        boothImage = image;
        this.sceneToLoad = sceneToLoad;
        recommendedLevel = 1;
        enemyIcons = new Sprite[3];
        rareGearIcons = new Sprite[3];
        this.previewVideo = previewVideo;
    }
}