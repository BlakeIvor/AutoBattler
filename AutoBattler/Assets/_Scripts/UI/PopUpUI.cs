using UnityEngine;
using TMPro;

public class PopUI : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text messageText;

    private void Awake()
    {
        Debug.Log("[PopUI] Awake");
        Hide();
    }

   

    public void Show(string message)
    {
        Debug.Log("[PopUI] Show called");

        if (messageText != null)
        {
            messageText.text = message;
        }
        else
        {
            Debug.LogError("[PopUI] messageText is null");
        }

        if (root != null)
        {
            root.SetActive(true);
        }
        else
        {
            Debug.LogWarning("[PopUI] root is null, using gameObject instead");
            gameObject.SetActive(true);
        }
    }

    public void Hide()
    {
        if (root != null)
        {
            root.SetActive(false);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}