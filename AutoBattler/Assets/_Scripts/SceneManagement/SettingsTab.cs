using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Settings tab component for the Menus scene.
/// Provides volume control, logout, and general settings.
/// Designed to work as a tab within MenusManager.
/// </summary>
public class SettingsTab : MonoBehaviour
{
    [Header("Audio Settings")]
    [Tooltip("Master volume slider (0-1)")]
    public Slider masterVolumeSlider;
    [Tooltip("Music volume slider (0-1)")]
    public Slider musicSlider;
    [Tooltip("SFX volume slider (0-1)")]
    public Slider SFXVolumeSlider;

    public AudioMixer mixer;

    public AudioMixerGroup mixer;
    

    [Tooltip("Optional text showing the current volume percentage")]
    public TextMeshProUGUI volumeValueText;

    [Header("Account & Navigation")]
    [Tooltip("Button to log out and return to Login scene")]
    public Button logoutButton;

    [Tooltip("Optional confirm text label")]
    public TextMeshProUGUI logoutWarningText;

    [Tooltip("Scene name for the Login screen")]
    public string loginSceneName = "Login";

    [Header("Other Settings (Suggestions)")]
    [Tooltip("Toggle for enabling/disabling combat animations")]
    public Toggle animationsToggle;

    [Tooltip("Toggle for showing damage numbers in combat")]
    public Toggle damageNumbersToggle;

    private bool isInitialized = false;

    #region Unity Lifecycle

    private void OnEnable()
    {
        if (isInitialized)
        {
            RefreshUI();
        }
        else
        {
            InitializeAsTab();
        }
    }

    #endregion

    #region Initialization

    /// <summary>
    /// Initialize as a tab within MenusManager.
    /// </summary>
    public void InitializeAsTab()
    {
        if (isInitialized)
        {
            return;
        }

        ValidateUI();
        SetupVolumeSlider();
        SetupSFXSlider();
        SetupmusicSlider();
        SetupLogoutButton();
        SetupToggles();
        RefreshUI();

        isInitialized = true;
    }

    private void ValidateUI()
    {
        if (masterVolumeSlider == null)
        {
            Debug.LogWarning("[SettingsTab] masterVolumeSlider not assigned.");
        }
        if (logoutButton == null)
        {
            Debug.LogWarning("[SettingsTab] logoutButton not assigned.");
        }
    }

    private void SetupVolumeSlider()
    {
        if (masterVolumeSlider == null)
            return;

        masterVolumeSlider.minValue = 0f;
        masterVolumeSlider.maxValue = 1f;
        masterVolumeSlider.onValueChanged.AddListener(OnVolumeChanged);

        // Initialize from current AudioListener volume
        masterVolumeSlider.value = AudioListener.volume;
        UpdateVolumeText(masterVolumeSlider.value);
    }
    private void SetupSFXSlider()
    {
        if ( SFXVolumeSlider== null)
            return;

        SFXVolumeSlider.minValue = 0f;
        SFXVolumeSlider.maxValue = 1f;
        SFXVolumeSlider.onValueChanged.AddListener(OnVolumeChanged);

        // Initialize from current AudioListener volume
        SFXVolumeSlider.value = AudioListener.volume;
        UpdateVolumeText(SFXVolumeSlider.value);
    }
    private void SetupmusicSlider()
    {
        if ( musicSlider == null)
            return;

        musicSlider.minValue = 0f;
        musicSlider.maxValue = 1f;
        musicSlider.onValueChanged.AddListener(OnVolumeChanged);

        // Initialize from current AudioListener volume
        musicSlider.value = AudioListener.volume;
        UpdateVolumeText(musicSlider.value);
    }

    private void SetupLogoutButton()
    {
        if (logoutButton == null)
            return;

        logoutButton.onClick.RemoveAllListeners();
        logoutButton.onClick.AddListener(OnLogoutClicked);

        if (logoutWarningText != null)
        {
            logoutWarningText.text = "Logging out will return you to the Login screen.";
        }
    }

    private void SetupToggles()
    {
        if (animationsToggle != null)
        {
            bool enabled = PlayerPrefs.GetInt("Settings.AnimationsEnabled", 1) == 1;
            animationsToggle.isOn = enabled;
            animationsToggle.onValueChanged.AddListener(OnAnimationsToggleChanged);
        }

        if (damageNumbersToggle != null)
        {
            bool enabled = PlayerPrefs.GetInt("Settings.DamageNumbersEnabled", 1) == 1;
            damageNumbersToggle.isOn = enabled;
            damageNumbersToggle.onValueChanged.AddListener(OnDamageNumbersToggleChanged);
        }
    }

    #endregion

    #region UI and Handlers

    private void RefreshUI()
    {
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.value = AudioListener.volume;
            UpdateVolumeText(masterVolumeSlider.value);
        }

        if (animationsToggle != null)
        {
            animationsToggle.isOn = PlayerPrefs.GetInt("Settings.AnimationsEnabled", 1) == 1;
        }

        if (damageNumbersToggle != null)
        {
            damageNumbersToggle.isOn = PlayerPrefs.GetInt("Settings.DamageNumbersEnabled", 1) == 1;
        }
    }

    private void OnVolumeChanged(float value)
    {
        AudioListener.volume = value;
        UpdateVolumeText(value);
        PlayerPrefs.SetFloat("Settings.MasterVolume", value);
    }

    private void UpdateVolumeText(float value)
    {
        if (volumeValueText != null)
        {
            int percent = Mathf.RoundToInt(value * 100f);
            volumeValueText.text = percent + "%";
        }
    }

    private void OnLogoutClicked()
    {
        Debug.Log("[SettingsTab] Logout clicked - clearing session and loading Login scene");

        // Clear login state
        Login.Logout();

        // Optionally clear other session-related caches here

        SceneManager.LoadScene(loginSceneName);
    }

    private void OnAnimationsToggleChanged(bool isOn)
    {
        PlayerPrefs.SetInt("Settings.AnimationsEnabled", isOn ? 1 : 0);
        Debug.Log($"[SettingsTab] Animations enabled: {isOn}");
        // Hook into your combat/animation systems to respect this flag if desired
    }

    private void OnDamageNumbersToggleChanged(bool isOn)
    {
        PlayerPrefs.SetInt("Settings.DamageNumbersEnabled", isOn ? 1 : 0);
        Debug.Log($"[SettingsTab] Damage numbers enabled: {isOn}");
        // Hook into your damage UI system to respect this flag if desired
    }

    #endregion
}
