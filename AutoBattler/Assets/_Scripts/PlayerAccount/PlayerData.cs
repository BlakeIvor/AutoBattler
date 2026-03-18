using UnityEngine;

[System.Serializable]
public class PlayerData
{
    [Header("Player Information")]
    public string playerName;

    [Header("Class Selection")]
    public string selectedClassId;

    [Header("Inventory")]
    public string[] ownedItems;
    public string[] equippedItems;

    [Header("Progression")]
    public int level = 1;
    public int experience = 0;

    [Header("Base Stats")]
    public int maxHealth = 100;
    public int speed = 10;
    public int strength = 5;
    public int intelligence = 5;
    public int focus = 5;
    public int dexterity = 5;
    public int bulk = 5;

    [Header("Statistics")]
    public int itemsCollected = 0;
    public int enemiesDefeated = 0;
    public int boothsVisited = 0;

    [Header("Booth Unlocks")]
    public string[] unlockedBooths;

    public PlayerData()
    {
        playerName = "NewPlayer";
        ownedItems = new string[0];
        equippedItems = new string[0];
        selectedClassId = "";
        level = 1;
        experience = 0;
        maxHealth = 100;
        speed = 10;
        strength = 0;
        intelligence = 0;
        focus = 0;
        dexterity = 0;
        bulk = 0;
        itemsCollected = 0;
        enemiesDefeated = 0;
        boothsVisited = 0;
        unlockedBooths = new string[0];
    }

    public PlayerData(string name, string classId, string[] items, string[] equipped, int lvl, int exp, int hp, int spd, int str, int intel, int foc, int dex, int blk, int collected, int defeated, int booths, string[] unlocked)
    {
        playerName = name;
        selectedClassId = classId;
        ownedItems = items ?? new string[0];
        equippedItems = equipped ?? new string[0];
        level = lvl;
        experience = exp;
        maxHealth = hp;
        speed = spd;
        strength = str;
        intelligence = intel;
        focus = foc;
        dexterity = dex;
        bulk = blk;
        itemsCollected = collected;
        enemiesDefeated = defeated;
        boothsVisited = booths;
        unlockedBooths = unlocked ?? new string[0];
    }

    public override string ToString()
    {
        string ownedItemsStr = ownedItems != null ? string.Join(", ", ownedItems) : "";
        string equippedItemsStr = equippedItems != null ? string.Join(", ", equippedItems) : "";
        return $"PlayerData(Name: {playerName}, Inventory: [{ownedItemsStr}], Equipped Items: [{equippedItemsStr}])";
    }

    public bool OverwriteData(PlayerData other)
    {
        playerName = other.playerName;
        selectedClassId = other.selectedClassId;
        ownedItems = other.ownedItems;
        equippedItems = other.equippedItems;
        level = other.level;
        experience = other.experience;
        maxHealth = other.maxHealth;
        speed = other.speed;
        strength = other.strength;
        intelligence = other.intelligence;
        focus = other.focus;
        dexterity = other.dexterity;
        bulk = other.bulk;
        itemsCollected = other.itemsCollected;
        enemiesDefeated = other.enemiesDefeated;
        boothsVisited = other.boothsVisited;
        unlockedBooths = other.unlockedBooths;
        return true;
    }

    /// <summary>
    /// Convert to JSON (for compatibility with existing systems)
    /// </summary>
    public string ToJson()
    {
        return JsonUtility.ToJson(this, true);
    }

    /// <summary>
    /// Create from JSON (for compatibility with existing systems)
    /// </summary>
    public static PlayerData FromJson(string json)
    {
        return JsonUtility.FromJson<PlayerData>(json);
    }

    public bool NeedsClassSelection()
    {
        if (string.IsNullOrEmpty(selectedClassId))
        {
            return true;
        }

        return maxHealth == 0
            || speed == 0
            || strength == 0
            || intelligence == 0
            || focus == 0
            || dexterity == 0
            || bulk == 0;
    }
}
