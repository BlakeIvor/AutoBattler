using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

// Simple controller to open/close the device camera.
// - On WebGL builds this calls the JS plugin which overlays an HTML video element.
// - In Editor / non-WebGL builds it falls back to a WebCamTexture shown on a RawImage.

public class MobileCameraUI : MonoBehaviour
{
    [Header("UI")]
    public GameObject cameraPanel; // assign a panel that contains a RawImage (for non-webgl fallback)
    public RawImage cameraRawImage; // optional, used for Editor / standalone fallback
    public Button openButton;
    public Button closeButton;

    private WebCamTexture webcamTexture;

    void Start()
    {
        if (openButton != null) openButton.onClick.AddListener(OpenCamera);
        if (closeButton != null) closeButton.onClick.AddListener(CloseCamera);
    }

    public void OpenCamera()
    {
        if (cameraPanel != null) cameraPanel.SetActive(true);

#if UNITY_WEBGL && !UNITY_EDITOR
        WebGL_OpenCamera();
#else
        if (cameraRawImage != null)
        {
            if (webcamTexture == null)
            {
                webcamTexture = new WebCamTexture();
                cameraRawImage.texture = webcamTexture;
                cameraRawImage.material.mainTexture = webcamTexture;
                webcamTexture.Play();
            }
        }
#endif
    }

    public void CloseCamera()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGL_CloseCamera();
        if (cameraPanel != null) cameraPanel.SetActive(false);
#else
        if (webcamTexture != null)
        {
            webcamTexture.Stop();
            webcamTexture = null;
        }
        if (cameraPanel != null) cameraPanel.SetActive(false);
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void WebGL_OpenCamera();
    [DllImport("__Internal")]
    private static extern void WebGL_CloseCamera();
#else
    // Editor / non-WebGL stubs
    private static void WebGL_OpenCamera() { Debug.Log("WebGL_OpenCamera called - stub in editor"); }
    private static void WebGL_CloseCamera() { Debug.Log("WebGL_CloseCamera called - stub in editor"); }
#endif
}
