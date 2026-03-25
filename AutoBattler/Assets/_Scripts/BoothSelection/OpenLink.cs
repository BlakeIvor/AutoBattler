using UnityEngine;

public class OpenLink : MonoBehaviour
{
    [SerializeField]
    private string link;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    // Assign this method to a UI Button's OnClick to open the serialized link.
    public void Open()
    {
        if (string.IsNullOrWhiteSpace(link))
        {
            Debug.LogWarning($"OpenLink: no link set on GameObject '{gameObject.name}'.");
            return;
        }

        Application.OpenURL(link);
    }

    // Optional: set the link at runtime
    public void SetLink(string newLink)
    {
        link = newLink;
    }
}
