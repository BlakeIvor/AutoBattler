using UnityEngine;

public class UIFlowManager : MonoBehaviour
{
    public GameObject loginPanel;
    public GameObject customizePanel;
    public GameObject classPickerPanel;

    public void GoToCustomize()
    {
        if (loginPanel) loginPanel.SetActive(false);
        if (customizePanel) customizePanel.SetActive(true);
        if (classPickerPanel) classPickerPanel.SetActive(false);
    }

    public void GoToClassPicker()
    {
        if (customizePanel) customizePanel.SetActive(false);
        if (classPickerPanel) classPickerPanel.SetActive(true);
    }
}
