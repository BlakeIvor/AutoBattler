using NUnit.Framework;
using UnityEngine;

public class GlobalsRegistry : MonoBehaviour
{
    public static GlobalsRegistry instance;
    public GameObject[] globalObjects;
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        DontDestroyOnLoad(this.gameObject);

        CheckInstantiation();
    }
    
    private void CheckInstantiation()
    {
        foreach (GameObject globalObject in globalObjects)
        {
            if (GameObject.Find(globalObject.name) == null)
            {
                Instantiate(globalObject);
            }
        }
    }
}
