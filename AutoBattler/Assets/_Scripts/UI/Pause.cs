using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Pause : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Root panel for the pause menu UI")] 
    public GameObject pausePanel;

    [Tooltip("Master volume slider (0-1), like in SettingsTab")] 
    public Slider masterVolumeSlider;

    [Tooltip("Optional text showing the current volume percentage")] 
    public TextMeshProUGUI volumeValueText;

    [Tooltip("Button to resume combat")] 
    public Button continueButton;

    [Tooltip("Button to flee combat and return to Menus with no rewards")] 
    public Button fleeButton;

    [Header("Navigation")] 
    [Tooltip("Scene name for the Menus screen")] 
    public string menusSceneName = "Menus";

    /// <summary>
    /// Global pause state so gameplay systems can gate their logic.
    /// </summary>
    public static bool IsPaused { get; private set; }

    private bool isPaused;

    private void Start()
    {
        // Ensure time scale is normal when entering the combat scene
        Time.timeScale = 1f;
        isPaused = false;
        IsPaused = false;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        SetupVolumeSlider();
        SetupButtons();
    }

    private void SetupVolumeSlider()
    {
        if (masterVolumeSlider == null)
        {
            return;
        }

        masterVolumeSlider.minValue = 0f;
        masterVolumeSlider.maxValue = 1f;
        masterVolumeSlider.onValueChanged.AddListener(OnVolumeChanged);

        // Initialize from saved preference if available, otherwise current AudioListener volume
        float initialVolume = PlayerPrefs.HasKey("Settings.MasterVolume")
            ? PlayerPrefs.GetFloat("Settings.MasterVolume", AudioListener.volume)
            : AudioListener.volume;

        initialVolume = Mathf.Clamp01(initialVolume);
        AudioListener.volume = initialVolume;
        masterVolumeSlider.value = initialVolume;
        UpdateVolumeText(initialVolume);
    }

    private void SetupButtons()
    {
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(Resume);
        }

        if (fleeButton != null)
        {
            fleeButton.onClick.RemoveAllListeners();
            fleeButton.onClick.AddListener(OnFleeClicked);
        }
    }

    /// <summary>
    /// Public method for UI button to toggle the pause menu on/off.
    /// </summary>
    public void TogglePause()
    {
        if (isPaused)
        {
            Resume();
        }
        else
        {
            PauseGame();
        }
    }

    private void PauseGame()
    {
        isPaused = true;
        IsPaused = true;
        Time.timeScale = 0f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }
    }

    private void Resume()
    {
        isPaused = false;
        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    private void OnFleeClicked()
    {
        // Unpause before leaving combat
        Time.timeScale = 1f;
        isPaused = false;
        IsPaused = false;

        // Do not set any victory flags or rewards; simply return to Menus
        if (!string.IsNullOrEmpty(menusSceneName))
        {
            SceneManager.LoadScene(menusSceneName);
        }
        else
        {
            Debug.LogWarning("[Pause] No menusSceneName configured for flee.");
        }
    }

    private void OnVolumeChanged(float value)
    {
        value = Mathf.Clamp01(value);
        AudioListener.volume = value;
        UpdateVolumeText(value);
        PlayerPrefs.SetFloat("Settings.MasterVolume", value);
    }

    private void UpdateVolumeText(float value)
    {
        if (volumeValueText == null)
        {
            return;
        }

        int percent = Mathf.RoundToInt(value * 100f);
        volumeValueText.text = percent + "%";
    }

    private void OnDisable()
    {
        // Make sure we never leave the game stuck in a paused state if this object is disabled
        if (isPaused)
        {
            Time.timeScale = 1f;
            isPaused = false;
            IsPaused = false;
        }
    }
}
