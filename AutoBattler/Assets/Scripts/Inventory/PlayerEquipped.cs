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
        if (item == null) return false;
        if(item.itemType == ItemTypes.Helmet)
        {
            Instance.helmet = item;
            Instance.helmetImage.sprite = item.GetComponent<Image>().sprite;
        }
        else if(item.itemType == ItemTypes.Primary)
        {
            Instance.primary = item;
            Instance.primaryImage.sprite = item.GetComponent<Image>().sprite;
        }
        else if(item.itemType == ItemTypes.Secondary)
        {
            Instance.secondary = item;
            Instance.secondaryImage.sprite = item.GetComponent<Image>().sprite;
        }
        else if(item.itemType == ItemTypes.Armor)
        {
            Instance.armor = item;
            Instance.armorImage.sprite = item.GetComponent<Image>().sprite;
        }
        else if(item.itemType == ItemTypes.Boots)
        {
            Instance.boots = item;
            Instance.bootsImage.sprite = item.GetComponent<Image>().sprite;
        }
        else
        {
            GlobalDebugger.Log("Cannot equip item of type: " + item.itemType.ToString());
            return false;
        }


        return true;
    }

}
