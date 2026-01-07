using UnityEngine;
using UnityEngine.UI;

public class PlayerEquipped : MonoBehaviour
{
    public static PlayerEquipped Instance;
    
    [Header("Equipped Items")]
    public ItemInstance helmet;
    public ItemInstance primary;
    public ItemInstance secondary;
    public ItemInstance armor;
    public ItemInstance boots;

    [Header("UI Elements")]
    public Image helmetImage;
    public Image primaryImage;
    public Image secondaryImage;
    public Image armorImage;
    public Image bootsImage;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public static bool EquipItem(ItemInstance item)
    {
        if (item == null || item.gameObject == null) return false;
        
        if(item.itemType == ItemTypes.Helmet)
        {
            Instance.helmet = item;
            Instance.helmetImage.sprite = item.GetComponent<Image>().sprite;
            Instance.helmetImage.enabled = true;
        }
        else if(item.itemType == ItemTypes.Primary)
        {
            Instance.primary = item;
            Instance.primaryImage.sprite = item.GetComponent<Image>().sprite;
            Instance.primaryImage.enabled = true;
        }
        else if(item.itemType == ItemTypes.Secondary)
        {
            Instance.secondary = item;
            Instance.secondaryImage.sprite = item.GetComponent<Image>().sprite;
            Instance.secondaryImage.enabled = true;
        }
        else if(item.itemType == ItemTypes.Armor)
        {
            Instance.armor = item;
            Instance.armorImage.sprite = item.GetComponent<Image>().sprite;
            Instance.armorImage.enabled = true;
        }
        else if(item.itemType == ItemTypes.Boots)
        {
            Instance.boots = item;
            Instance.bootsImage.sprite = item.GetComponent<Image>().sprite;
            Instance.bootsImage.enabled = true;
        }
        else
        {
            GlobalDebugger.Log("Cannot equip item of type: " + item.itemType.ToString());
            return false;
        }

        GlobalDebugger.Log("Equipped " + item.itemType.ToString());
        return true;
    }

    public static bool UnequipItem(ItemInstance item)
    {
        if (item == null) return false;
        
        if(item.itemType == ItemTypes.Helmet)
        {
            if(Instance.helmet == item)
            {
                Instance.helmet = null;
                Instance.helmetImage.sprite = null;
                Instance.helmetImage.enabled = false;
            }
        }
        else if(item.itemType == ItemTypes.Primary)
        {
            if(Instance.primary == item)
            {
                Instance.primary = null;
                Instance.primaryImage.sprite = null;
                Instance.primaryImage.enabled = false;
            }
        }
        else if(item.itemType == ItemTypes.Secondary)
        {
            if(Instance.secondary == item)
            {
                Instance.secondary = null;
                Instance.secondaryImage.sprite = null;
                Instance.secondaryImage.enabled = false;
            }
        }
        else if(item.itemType == ItemTypes.Armor)
        {
            if(Instance.armor == item)
            {
                Instance.armor = null;
                Instance.armorImage.sprite = null;
                Instance.armorImage.enabled = false;
            }
        }
        else if(item.itemType == ItemTypes.Boots)
        {
            if(Instance.boots == item)
            {
                Instance.boots = null;
                Instance.bootsImage.sprite = null;
                Instance.bootsImage.enabled = false;
            }
        }
        else
        {
            GlobalDebugger.Log("Cannot unequip item of type: " + item.itemType.ToString());
            return false;
        }

        GlobalDebugger.Log("Unequipped " + item.itemType.ToString());
        return true;
    }
}
