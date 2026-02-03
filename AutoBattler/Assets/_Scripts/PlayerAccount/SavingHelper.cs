using UnityEngine;

public class SavingHelper : MonoBehaviour
{
    public InventoryHolder inventoryHolder;

    public void Save()
    {
        if (PlayerAccount.instance != null)
        {
            // Find inventory holder if not assigned
            if (inventoryHolder == null)
            {
                inventoryHolder = FindFirstObjectByType<InventoryHolder>();
            }

            // Save with inventory and equipment
            GameManager.Instance.playerAccount.SaveInventoryAndEquipment(inventoryHolder);
        }
        else
        {
            GlobalDebugger.Log("PlayerAccount instance is null, cannot save.");
        }
    }
}
