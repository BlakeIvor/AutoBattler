using System.Collections.Generic;
using UnityEngine;

public class TabManager : MonoBehaviour
{
    public List<TabMapping> tabs = new List<TabMapping>();
    private void Start()
    {
        SwitchTab(0); // Start with the first tab active
    }

    public void SwitchTab(int tabIndex)
    {
        if (tabIndex < 0 || tabIndex >= tabs.Count)
        {
            Debug.LogWarning("Invalid tab index: " + tabIndex);
            return;
        }
        // Deactivate all tabs and activate the selected one
        for (int i = 0; i < tabs.Count; i++)
        {
            tabs[i].tabContent.SetActive(i == tabIndex);
        }

        // Disable button for currently active tab and enable others
        for (int i = 0; i < tabs.Count; i++)
        {
            if (i < tabs.Count)
            {
                tabs[i].tabButton.GetComponent<UnityEngine.UI.Button>().interactable = (i != tabIndex);
            }
        }
    }

    public void SwitchTab(string tabName)
    {
        int index = tabs.FindIndex(tab => tab.name == tabName);
        if (index != -1)
        {
            SwitchTab(index);
        }
        else
        {
            Debug.LogWarning("Tab not found: " + tabName);
        }
    }

    [System.Serializable]
    public class TabMapping
    {
        public string name;
        public GameObject tabContent;
        public GameObject tabButton;
    }
}
