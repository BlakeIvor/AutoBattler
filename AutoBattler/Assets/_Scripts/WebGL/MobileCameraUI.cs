using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

// Simple controller to open/close the device camera and perform QR scanning.
// - On WebGL builds this calls the JS plugin which overlays an HTML video element and performs scanning (BarcodeDetector or jsQR fallback).
// - In Editor / non-WebGL builds it falls back to a WebCamTexture shown on a RawImage and uses a manual capture for QR (not implemented here).

public class MobileCameraUI : MonoBehaviour
{
    [Header("UI")]
    public GameObject cameraPanel; // assign a panel that contains a RawImage (for non-webgl fallback)
    public RawImage cameraRawImage; // optional, used for Editor / standalone fallback
    public Button openButton;
    public Button closeButton;
    public Button scanButton; // optional: start QR scanning

    [Header("QR")]
    public string qrCallbackMethod = "OnQRScanned"; // method on this gameobject that receives scanned string
    public bool autoStopOnScan = true;

    private WebCamTexture webcamTexture;

    void Start()
    {
        if (openButton != null) openButton.onClick.AddListener(OpenCamera);
        // Also start QR scanning when openButton is clicked so no Inspector change is required.
        if (openButton != null) openButton.onClick.AddListener(StartQRScanning);
        if (closeButton != null) closeButton.onClick.AddListener(CloseCamera);
        if (scanButton != null) scanButton.onClick.AddListener(StartQRScanning);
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

    // Start QR scanning (WebGL) - will call back to this object's method named in qrCallbackMethod
    public void StartQRScanning()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // Pass the name of this gameObject and the method to be called
        WebGL_StartQRScanner(gameObject.name, qrCallbackMethod);
#else
        Debug.Log("StartQRScanning: QR scanning only implemented for WebGL in this build.");
#endif
    }

    public void StopQRScanning()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGL_StopQRScanner();
#else
        Debug.Log("StopQRScanning: QR scanning only implemented for WebGL in this build.");
#endif
    }

    // This method is called from JS when a QR is found. The payload is the scanned string.
    // Example: if the QR contains an integer like "3" we'll interpret it as a level id to unlock (1..10)
    public void OnQRScanned(string data)
    {
        Debug.Log($"QR Scanned: {data}");
        // try parse as integer
        if (int.TryParse(data, out int level))
        {
            if (level >= 1)
            {
                // Map 1-based scanned value to zero-based booth index
                int boothIndex = level - 1;
                if (PlayerAccount.Instance != null)
                {
                    bool unlocked = PlayerAccount.Instance.UnlockBoothByIndex(boothIndex);
                    if (unlocked)
                    {
                        Debug.Log($"Unlocked booth at index {boothIndex} via QR (scanned {level}).");

                        // Refresh BoothSelection UI if present
                        var boothUI = FindFirstObjectByType<BoothSelectionTab>();
                        if (boothUI != null)
                        {
                            // Attempt to get booth name from BoothSelection database
                            var bs = FindFirstObjectByType<BoothSelection>();
                            if (bs != null && bs.GetBoothsDatabase() != null)
                            {
                                var db = bs.GetBoothsDatabase();
                                var booths = db.GetAllBooths();
                                if (booths != null && boothIndex >= 0 && boothIndex < booths.Length)
                                {
                                    boothUI.RefreshAndSelectBooth(booths[boothIndex].boothName);
                                }
                                else
                                {
                                    // fallback: just refresh list
                                    boothUI.RefreshBoothList();
                                }
                            }
                            else
                            {
                                boothUI.RefreshBoothList();
                            }
                        }
                    }
                    else
                        Debug.LogWarning($"QR scan indicated booth index {boothIndex} but unlock did not apply (maybe already unlocked or invalid).");
                }
                else
                {
                    Debug.LogWarning("PlayerAccount.Instance is null - cannot unlock booth via QR.");
                }
            }
            else
            {
                Debug.LogWarning($"Scanned QR integer {level} out of expected range (>=1). Value ignored.");
            }
        }
        else
        {
            Debug.LogWarning("Scanned QR did not contain a parseable integer. Value: " + data);
        }

        // Always stop scanning and close camera after any scan (valid or invalid)
        StopQRScanning();
        CloseCamera();
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void WebGL_OpenCamera();
    [DllImport("__Internal")]
    private static extern void WebGL_CloseCamera();
    [DllImport("__Internal")]
    private static extern void WebGL_StartQRScanner(string gameObjectName, string methodName);
    [DllImport("__Internal")]
    private static extern void WebGL_StopQRScanner();
#else
    // Editor / non-WebGL stubs
    private static void WebGL_OpenCamera() { Debug.Log("WebGL_OpenCamera called - stub in editor"); }
    private static void WebGL_CloseCamera() { Debug.Log("WebGL_CloseCamera called - stub in editor"); }
    private static void WebGL_StartQRScanner(string gameObjectName, string methodName) { Debug.Log("WebGL_StartQRScanner called - stub in editor"); }
    private static void WebGL_StopQRScanner() { Debug.Log("WebGL_StopQRScanner called - stub in editor"); }
#endif
}
