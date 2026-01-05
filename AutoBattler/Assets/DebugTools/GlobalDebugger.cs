using UnityEngine;

public class GlobalDebugger : MonoBehaviour
{
    public static GlobalDebugger Instance;
    public bool enableLogging = true;

    private void Awake()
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

    public static void Log(string text)
    {
        if(Instance.enableLogging)
            Debug.Log(text);
    }
}
