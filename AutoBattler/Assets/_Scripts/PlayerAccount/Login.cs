using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Security.Cryptography;

/// <summary>
/// Handles user authentication, account creation, and login management.
/// Supports both offline and online modes.
/// </summary>
public class Login : MonoBehaviour
{
    [Header("Online/Offline Mode")]
    [Tooltip("Set to true for online server authentication (not implemented yet). False for local JSON authentication.")]
    public bool isOnlineMode = false;

    [Tooltip("Override for the backend server URL when in online mode. Leave empty to use UserDatabaseManager default.")]
    public string serverUrlOverride;
    
    // Store url override for when login component is no longer available in other scenes.
    public static string StaticServerUrlOverride { get; private set; }

    [Header("UI References - Initial Choice")]
    [Tooltip("Button to show login panel")]
    public Button showLoginButton;
    
    [Tooltip("Button to show create account panel")]
    public Button showCreateAccountButton;

    [Tooltip("Button to play as guest immediately (no additional input required)")]
    public Button playAsGuestButton;
    
    [Header("UI References - Login Panel")]
    [Tooltip("Panel for logging into existing account")]
    public GameObject loginPanel;
    
    [Tooltip("Input field for username on login panel")]
    public TMP_InputField usernameInputLogin;
    
    [Tooltip("Input field for password on login panel")]
    public TMP_InputField passwordInputLogin;
    
    [Tooltip("Button to submit login")]
    public Button submitLoginButton;
    
    [Tooltip("Button to go back to initial choice")]
    public Button backButtonLogin;

    [Header("UI References - Create Account Panel")]
    [Tooltip("Panel for creating a new account")]
    public GameObject createAccountPanel;
    
    [Tooltip("Input field for username on create account panel")]
    public TMP_InputField usernameInputCreate;

    [Tooltip("Input field for password on create account panel")]
    public TMP_InputField passwordInputCreate;
    
    [Tooltip("Input field for password confirmation on create account panel")]
    public TMP_InputField passwordConfirmInputCreate;
    
    [Tooltip("Button to submit account creation")]
    public Button submitCreateAccountButton;
    
    [Tooltip("Button to go back to initial choice")]
    public Button backButtonCreate;
    
    [Header("UI References - Shared")]
    [Tooltip("Text to display login status/errors")]
    public TextMeshProUGUI statusText;
    
    [Tooltip("Text to display database connection errors gracefully without crashing")]
    public TextMeshProUGUI connectionErrorsText;

    [Tooltip("Popup UI used for login/create account errors")]
    public PopUI popUI;
    
    [Header("Navigation")]
    [Tooltip("Scene to load after successful login (existing account)")]
    public string loginSceneName = "Menus";
    
    [Tooltip("Scene to load after account creation (new account)")]
    public string createAccountSceneName = "ClassPicker";
    
    // Current user information
    public static string CurrentUsername { get; private set; }
    public static int CurrentUserId { get; private set; }
    public static bool IsLoggedIn { get; private set; }
    // Tracks whether the current authenticated session is using the online backend.
    public static bool IsOnlineSession { get; private set; }

    private void Start()
    {
        // Note: Database manager is now created as needed with proper disposal
        // No longer keeping a persistent reference
        
        // Setup UI
        SetupUI();
        
        // Clear any previous login state
        ClearLoginState();
        
        Debug.Log($"[Login] Authentication system initialized - Mode: {(isOnlineMode ? "Online" : "Offline")}");
    }

    private void Update()
    {
        // Handle Tab key for field navigation
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            HandleTabNavigation();
        }
    }

    private void SetupUI()
    {
        // Setup initial choice buttons
        if (showLoginButton != null)
        {
            showLoginButton.onClick.RemoveAllListeners();
            showLoginButton.onClick.AddListener(OnShowLoginPanel);
        }
        
        if (showCreateAccountButton != null)
        {
            showCreateAccountButton.onClick.RemoveAllListeners();
            showCreateAccountButton.onClick.AddListener(OnShowCreateAccountPanel);
        }

        if (playAsGuestButton != null)
        {
            playAsGuestButton.onClick.RemoveAllListeners();
            playAsGuestButton.onClick.AddListener(OnPlayAsGuest);
        }
        
        // Setup submit buttons
        if (submitLoginButton != null)
        {
            submitLoginButton.onClick.RemoveAllListeners();
            submitLoginButton.onClick.AddListener(OnSubmitLogin);
        }
        
        if (submitCreateAccountButton != null)
        {
            submitCreateAccountButton.onClick.RemoveAllListeners();
            submitCreateAccountButton.onClick.AddListener(OnSubmitCreateAccount);
        }
        
        // Setup back buttons
        if (backButtonLogin != null)
        {
            backButtonLogin.onClick.RemoveAllListeners();
            backButtonLogin.onClick.AddListener(OnBackToInitialChoice);
        }
        
        if (backButtonCreate != null)
        {
            backButtonCreate.onClick.RemoveAllListeners();
            backButtonCreate.onClick.AddListener(OnBackToInitialChoice);
        }
        
        // Setup password fields as password type
        if (passwordInputLogin != null)
        {
            passwordInputLogin.contentType = TMP_InputField.ContentType.Password;
        }
        
        if (passwordInputCreate != null)
        {
            passwordInputCreate.contentType = TMP_InputField.ContentType.Password;
        }
        
        if (passwordConfirmInputCreate != null)
        {
            passwordConfirmInputCreate.contentType = TMP_InputField.ContentType.Password;
        }
        
        // Initialize panels - hide both initially
        HideAllPanels();

        // Hide popup initially
        HidePopup();
        
        // Clear status text
        UpdateStatusText("Please login or create an account", false);
        
        // Setup Enter key submission for input fields
        SetupInputFieldSubmission();
    }
    
    /// <summary>
    /// Show the login panel and hide initial buttons
    /// </summary>
    private void OnShowLoginPanel()
    {
        HideInitialButtons();
        HidePopup();
        ShowPanel(loginPanel);
        UpdateStatusText("", false);
        
        if (usernameInputLogin != null)
        {
            usernameInputLogin.text = "";
            usernameInputLogin.Select();
            usernameInputLogin.ActivateInputField();
        }
        
        if (passwordInputLogin != null)
        {
            passwordInputLogin.text = "";
        }
    }
    
    /// <summary>
    /// Show the create account panel and hide initial buttons
    /// </summary>
    private void OnShowCreateAccountPanel()
    {
        HideInitialButtons();
        HidePopup();
        ShowPanel(createAccountPanel);
        UpdateStatusText("", false);
        
        if (usernameInputCreate != null)
        {
            usernameInputCreate.text = "";
            usernameInputCreate.Select();
            usernameInputCreate.ActivateInputField();
        }
        
        if (passwordInputCreate != null)
        {
            passwordInputCreate.text = "";
        }
        
        if (passwordConfirmInputCreate != null)
        {
            passwordConfirmInputCreate.text = "";
        }
    }

    /// <summary>
    /// Play as guest - create a temporary guest account with random credentials
    /// Saved the same way as a normal created account by reusing CreateAccountOffline
    /// </summary>
    private void OnPlayAsGuest()
    {
        HidePopup();

        // Generate random credentials
        string guestName = $"Guest_{GenerateRandomDigits(8)}";
        string guestPassword = GenerateRandomString(16);

        if (isOnlineMode)
        {
            CreateAccountOnline(guestName, guestPassword);
        }
        else
        {
            // Reuse existing offline account creation to ensure the guest is saved identically
            CreateAccountOffline(guestName, guestPassword);
        }
    }

    /// <summary>
    /// Handle submit login button click
    /// </summary>
    private void OnSubmitLogin()
    {
        HidePopup();

        if (!ValidateLoginInputs())
            return;
            
        string username = usernameInputLogin.text.Trim();
        string password = passwordInputLogin.text;
        
        if (isOnlineMode)
        {
            LoginOnline(username, password);
        }
        else
        {
            LoginOffline(username, password);
        }
    }
    
    /// <summary>
    /// Handle submit create account button click
    /// </summary>
    private void OnSubmitCreateAccount()
    {
        HidePopup();

        if (!ValidateCreateAccountInputs())
            return;
            
        string username = usernameInputCreate.text.Trim();
        string password = passwordInputCreate.text;

        if (isOnlineMode)
        {
            CreateAccountOnline(username, password);
        }
        else
        {
            CreateAccountOffline(username, password);
        }
    }
    
    /// <summary>
    /// Validate login inputs
    /// </summary>
    private bool ValidateLoginInputs()
    {
        if (usernameInputLogin == null || passwordInputLogin == null)
        {
            UpdateStatusText("UI components not properly assigned", true);
            return false;
        }

        string username = usernameInputLogin.text?.Trim() ?? "";
        string password = passwordInputLogin.text ?? "";

        if (string.IsNullOrEmpty(username))
        {
            UpdateStatusText("Username cannot be empty", true);
            return false;
        }

        if (string.IsNullOrEmpty(password))
        {
            UpdateStatusText("Password cannot be empty", true);
            return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// Validate create account inputs including password confirmation
    /// </summary>
    private bool ValidateCreateAccountInputs()
    {
        if (usernameInputCreate == null || passwordInputCreate == null || passwordConfirmInputCreate == null)
        {
            UpdateStatusText("UI components not properly assigned", true);
            return false;
        }
        
        string username = usernameInputCreate.text?.Trim() ?? "";
        string password = passwordInputCreate.text ?? "";
        string passwordConfirm = passwordConfirmInputCreate.text ?? "";
        
        if (!ValidateCreateAccountCredentials(username, password))
        {
            return false;
        }
        
        if (password != passwordConfirm)
        {
            UpdateStatusText("Passwords do not match", true);
            return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// Validate username and password for account creation
    /// Requirement: show popup when inputs are fewer than 4 characters
    /// </summary>
    private bool ValidateCreateAccountCredentials(string username, string password)
    {
        username = username?.Trim() ?? "";
        
        if (string.IsNullOrEmpty(username))
        {
            UpdateStatusText("Username cannot be empty", true);
            return false;
        }
        
        if (username.Length < 4)
        {
            string message = "Username must be at least 4 characters long";
            UpdateStatusText(message, true);
            ShowPopup(message);
            return false;
        }
        
        if (string.IsNullOrEmpty(password))
        {
            UpdateStatusText("Password cannot be empty", true);
            return false;
        }
        
        if (password.Length < 4)
        {
            string message = "Password must be at least 4 characters long";
            UpdateStatusText(message, true);
            ShowPopup(message);
            return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// Create account using offline/local database
    /// </summary>
    private void CreateAccountOffline(string username, string password)
    {
        try
        {
            using (var databaseManager = new UserDatabaseManager())
            {
                if (!string.IsNullOrWhiteSpace(serverUrlOverride))
                    databaseManager.onlineServerUrl = serverUrlOverride;

                databaseManager.Initialize(isOnlineMode);

                if (databaseManager.UserExists(username))
                {
                    UpdateStatusText($"Username '{username}' already exists", true);
                    return;
                }
                
                int userId = databaseManager.CreateUser(username, password);
                
                if (userId > 0)
                {
                    HidePopup();
                    UpdateStatusText($"Account created successfully for '{username}'", false);
                    
                    // Automatically log in the new user
                    SetLoginState(userId, username);
                    OnLoginSuccess(true); // Pass true to indicate this is a new account
                }
                else
                {
                    UpdateStatusText("Failed to create account", true);
                }
            }
        }
        catch (Exception ex)
        {
            ShowConnectionError($"Database error: {ex.Message}");
            UpdateStatusText("Error creating account", true);
        }
    }
    
    /// <summary>
    /// Login using offline/local database
    /// </summary>
    private void LoginOffline(string username, string password)
    {
        try
        {
            using (var databaseManager = new UserDatabaseManager())
            {
                if (!string.IsNullOrWhiteSpace(serverUrlOverride))
                    databaseManager.onlineServerUrl = serverUrlOverride;

                databaseManager.Initialize(isOnlineMode);

                int userId = databaseManager.ValidateUser(username, password);
                
                if (userId > 0)
                {
                    HidePopup();
                    SetLoginState(userId, username);
                    UpdateStatusText($"Login successful! Welcome {username}", false);
                    OnLoginSuccess(false); // Pass false to indicate this is an existing account
                }
                else
                {
                    string message = "Invalid username or password";
                    UpdateStatusText(message, true);
                    ShowPopup(message);
                }
            }
        }
        catch (Exception ex)
        {
            ShowConnectionError($"Database error: {ex.Message}");
            UpdateStatusText("Error during login", true);
        }
    }

    /// <summary>
    /// Create account using online server
    /// </summary>
    private void CreateAccountOnline(string username, string password)
    {
        try
        {
            using (var databaseManager = new UserDatabaseManager())
            {
                // Force online mode for this operation
                if (!string.IsNullOrWhiteSpace(serverUrlOverride))
                    databaseManager.onlineServerUrl = serverUrlOverride;

                databaseManager.Initialize(isOnlineMode);

                // Let the server enforce username uniqueness
                int userId = databaseManager.CreateUser(username, password);

                if (userId > 0)
                {
                    HidePopup();
                    UpdateStatusText($"Account created successfully for '{username}'", false);

                    // Immediately validate/login to obtain JWT and confirm credentials
                    int validatedId = databaseManager.ValidateUser(username, password);
                    if (validatedId > 0)
                    {
                        SetLoginState(validatedId, username);
                        OnLoginSuccess(true); // New account
                    }
                    else
                    {
                        UpdateStatusText("Account created but login failed", true);
                    }
                }
                else
                {
                    UpdateStatusText("Failed to create online account (username may already exist)", true);
                }
            }
        }
        catch (Exception ex)
        {
            ShowConnectionError($"Connection error: {ex.Message}");
            UpdateStatusText("Error creating online account", true);
        }
    }

    /// <summary>
    /// Login using online server
    /// </summary>
    private void LoginOnline(string username, string password)
    {
        try
        {
            using (var databaseManager = new UserDatabaseManager())
            {
                // Force online mode for this operation
                if (!string.IsNullOrWhiteSpace(serverUrlOverride))
                    databaseManager.onlineServerUrl = serverUrlOverride;

                databaseManager.Initialize(isOnlineMode);

                int userId = databaseManager.ValidateUser(username, password);

                if (userId > 0)
                {
                    HidePopup();
                    SetLoginState(userId, username);
                    UpdateStatusText($"Login successful! Welcome {username}", false);
                    OnLoginSuccess(false); // Existing account
                }
                else
                {
                    string message = "Invalid username or password";
                    UpdateStatusText(message, true);
                    ShowPopup(message);
                }
            }
        }
        catch (Exception ex)
        {
            ShowConnectionError($"Connection error: {ex.Message}");
            UpdateStatusText("Error during online login", true);
        }
    }

    /// <summary>
    /// Set the current login state
    /// </summary>
    private void SetLoginState(int userId, string username)
    {
        CurrentUserId = userId;
        CurrentUsername = username;
        IsLoggedIn = true;
        // Remember whether this session is using the online backend so saves are consistent across scenes.
        IsOnlineSession = isOnlineMode;
        if (PlayerAccount.Instance != null)
        {
            PlayerAccount.Instance.isOnline = isOnlineMode;
        }
    }
    
    /// <summary>
    /// Clear the current login state
    /// </summary>
    public static void ClearLoginState()
    {
        CurrentUserId = 0;
        CurrentUsername = null;
        IsLoggedIn = false;
        IsOnlineSession = false;
    }
    
    /// <summary>
    /// Called when login is successful
    /// </summary>
    /// <param name="isNewAccount">True if this is a newly created account, false for existing account login</param>
    private void OnLoginSuccess(bool isNewAccount)
    {
        if (PlayerAccount.Instance != null)
        {
            PlayerAccount.Instance.isOnline = isOnlineMode;
        }
        
        StaticServerUrlOverride = serverUrlOverride;
        
        // Load player data from database
        LoadPlayerDataFromDatabase();
        
        // Determine which scene to load based on account status
        string targetScene = isNewAccount ? createAccountSceneName : loginSceneName;
        if (PlayerAccount.Instance?.playerData != null && PlayerAccount.Instance.playerData.NeedsClassSelection())
        {
            Debug.Log("[Login] Player stats missing; redirecting to class selection.");
            PlayerAccount.Instance.playerData.selectedClassId = "";
            targetScene = createAccountSceneName;
        }
        
        // Navigate to appropriate scene or panel
        if (!string.IsNullOrEmpty(targetScene))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(targetScene);
        }
        else
        {
            Debug.LogWarning("[Login] No navigation target configured");
        }
    }
    
    /// <summary>
    /// Load player data from database and update PlayerAccount
    /// </summary>
    private void LoadPlayerDataFromDatabase()
    {
        if (PlayerAccount.Instance != null)
        {
            try
            {
                using (var databaseManager = new UserDatabaseManager())
                {
                    if (!string.IsNullOrWhiteSpace(serverUrlOverride))
                        databaseManager.onlineServerUrl = serverUrlOverride;

                    databaseManager.Initialize(isOnlineMode);

                    // Load player data from database
                    var playerData = databaseManager.GetPlayerData(CurrentUserId);
                    
                    if (playerData != null)
                    {
                        PlayerAccount.Instance.playerData = playerData;
                    }
                    else
                    {
                        Debug.Log($"[Login] No player data found in database for user: {CurrentUsername}, creating new");
                        PlayerAccount.Instance.playerData = new PlayerData();
                        PlayerAccount.Instance.playerData.playerName = CurrentUsername;
                        SavePlayerDataToDatabase();
                    }
                }
            }
            catch (Exception ex)
            {
                ShowConnectionError($"Database error: {ex.Message}");
                // Fallback to empty data
                PlayerAccount.Instance.playerData = new PlayerData();
                PlayerAccount.Instance.playerData.playerName = CurrentUsername;
            }
        }
    }
    
    /// <summary>
    /// Save current player data to database
    /// </summary>
    public static void SavePlayerDataToDatabase()
    {
        if (IsLoggedIn && PlayerAccount.Instance?.playerData != null)
        {
            var loginComponent = FindFirstObjectByType<Login>();
            try
            {
                // Use the session flag rather than trying to infer mode from the current scene.
                bool useOnlineMode = IsOnlineSession;
                
                using (var databaseManager = new UserDatabaseManager())
                {
                    string effectiveServerUrl = loginComponent != null ? loginComponent.serverUrlOverride : StaticServerUrlOverride;
                    if (!string.IsNullOrWhiteSpace(effectiveServerUrl))
                    {
                        databaseManager.onlineServerUrl = effectiveServerUrl;
                    }

                    databaseManager.Initialize(useOnlineMode);

                    bool success = databaseManager.SavePlayerData(CurrentUserId, PlayerAccount.Instance.playerData);
                    
                    if (success)
                    {
                        Debug.Log($"[Login] Successfully saved player data to database for user: {CurrentUsername}");
                    }
                    else
                    {
                        Debug.LogError($"[Login] Failed to save player data to database for user: {CurrentUsername}");
                    }
                }
            }
            catch (Exception ex)
            {
                if (loginComponent != null)
                {
                    loginComponent.ShowConnectionError($"Database error on save: {ex.Message}");
                }
                else
                {
                    Debug.LogWarning($"[Login/Database Error] Database error on save: {ex.Message}");
                }
            }
        }
    }
    
    /// <summary>
    /// Update status text with message and color
    /// </summary>
    private void UpdateStatusText(string message, bool isError)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusText.color = isError ? Color.red : Color.green;
        }
    }

    private void ShowPopup(string message)
    {
        if (popUI != null)
        {
            popUI.Show(message);
        }
    }

    private void HidePopup()
    {
        if (popUI != null)
        {
            popUI.Hide();
        }
    }
    
    /// <summary>
    /// Update connection errors text gracefully
    /// </summary>
    private void ShowConnectionError(string message)
    {
        Debug.LogWarning($"[Login/Database Error] {message}");
        if (connectionErrorsText != null)
        {
            if (!connectionErrorsText.gameObject.activeSelf)
                connectionErrorsText.gameObject.SetActive(true);
                
            connectionErrorsText.text = message;
            connectionErrorsText.color = Color.red;
            
            // Optionally fade or hide after some seconds
            StartCoroutine(HideConnectionErrorAfterDelay(5f));
        }
    }
    
    private System.Collections.IEnumerator HideConnectionErrorAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (connectionErrorsText != null)
        {
            connectionErrorsText.text = "";
            connectionErrorsText.gameObject.SetActive(false);
        }
    }
    
    /// <summary>
    /// Public method to check if current mode is online
    /// </summary>
    public static bool IsOnlineMode()
    {
        // When logged in, prefer the session flag so mode is consistent across scenes.
        if (IsLoggedIn)
        {
            return IsOnlineSession;
        }
        var loginComponent = FindFirstObjectByType<Login>();
        return loginComponent != null ? loginComponent.isOnlineMode : false;
    }
    
    /// <summary>
    /// Public method to logout current user
    /// </summary>
    public static void Logout()
    {
        if (IsLoggedIn)
        {
            Debug.Log($"[Login] Logging out user: {CurrentUsername}");
            SavePlayerDataToDatabase(); // Save before logout
            ClearLoginState();
        }
    }
    
    private void OnDestroy()
    {
        // Save data when component is destroyed
        if (IsLoggedIn)
        {
            SavePlayerDataToDatabase();
        }
    }

    /// <summary>
    /// Hide all panels
    /// </summary>
    private void HideAllPanels()
    {
        if (loginPanel != null)
        {
            loginPanel.SetActive(false);
        }
        
        if (createAccountPanel != null)
        {
            createAccountPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// Hide initial choice buttons
    /// </summary>
    private void HideInitialButtons()
    {
        if (showLoginButton != null)
        {
            showLoginButton.gameObject.SetActive(false);
        }
        
        if (showCreateAccountButton != null)
        {
            showCreateAccountButton.gameObject.SetActive(false);
        }

        if (playAsGuestButton != null)
        {
            playAsGuestButton.gameObject.SetActive(false);
        }
    }
    
    /// <summary>
    /// Show a specific panel
    /// </summary>
    private void ShowPanel(GameObject panel)
    {
        HideAllPanels();
        
        if (panel != null)
        {
            panel.SetActive(true);
        }
    }
    
    /// <summary>
    /// Show initial choice buttons
    /// </summary>
    private void ShowInitialButtons()
    {
        if (showLoginButton != null)
        {
            showLoginButton.gameObject.SetActive(true);
        }
        
        if (showCreateAccountButton != null)
        {
            showCreateAccountButton.gameObject.SetActive(true);
        }

        if (playAsGuestButton != null)
        {
            playAsGuestButton.gameObject.SetActive(true);
        }
    }
    
    /// <summary>
    /// Handle back button click - return to initial choice screen
    /// </summary>
    private void OnBackToInitialChoice()
    {
        HidePopup();
        HideAllPanels();
        ShowInitialButtons();
        UpdateStatusText("Please login or create an account", false);
    }
    
    /// <summary>
    /// Handle Tab key press to navigate between username and password fields
    /// Should be removed when mobile only, but useful for testing on PC with keyboard input
    /// </summary>
    private void HandleTabNavigation()
    {
        // Handle login panel navigation
        if (loginPanel != null && loginPanel.activeSelf)
        {
            HandleTabNavigationForPanel(usernameInputLogin, passwordInputLogin);
        }
        // Handle create account panel navigation
        else if (createAccountPanel != null && createAccountPanel.activeSelf)
        {
            HandleTabNavigationForCreatePanel();
        }
    }
    
    /// <summary>
    /// Handle Tab navigation for a two-field panel (username and password)
    /// </summary>
    private void HandleTabNavigationForPanel(TMP_InputField usernameField, TMP_InputField passwordField)
    {
        if (usernameField == null || passwordField == null)
            return;
    
        if (usernameField.isFocused)
        {
            passwordField.Select();
            passwordField.ActivateInputField();
        }
        else if (passwordField.isFocused)
        {
            usernameField.Select();
            usernameField.ActivateInputField();
        }
        else
        {
            usernameField.Select();
            usernameField.ActivateInputField();
        }
    }
    
    /// <summary>
    /// Handle Tab navigation for create account panel (username, password, confirm)
    /// </summary>
    private void HandleTabNavigationForCreatePanel()
    {
        if (usernameInputCreate == null || passwordInputCreate == null || passwordConfirmInputCreate == null)
            return;
    
        if (usernameInputCreate.isFocused)
        {
            passwordInputCreate.Select();
            passwordInputCreate.ActivateInputField();
        }
        else if (passwordInputCreate.isFocused)
        {
            passwordConfirmInputCreate.Select();
            passwordConfirmInputCreate.ActivateInputField();
        }
        else if (passwordConfirmInputCreate.isFocused)
        {
            usernameInputCreate.Select();
            usernameInputCreate.ActivateInputField();
        }
        else
        {
            usernameInputCreate.Select();
            usernameInputCreate.ActivateInputField();
        }
    }

    /// <summary>
    /// Setup Enter key submission for input fields
    /// </summary>
    private void SetupInputFieldSubmission()
    {
        // Login panel - username to password
        if (usernameInputLogin != null)
        {
            usernameInputLogin.onSubmit.RemoveAllListeners();
            usernameInputLogin.onSubmit.AddListener((text) =>
            {
                if (passwordInputLogin != null)
                {
                    passwordInputLogin.Select();
                    passwordInputLogin.ActivateInputField();
                }
            });
        }
        
        // Login panel - password submits login
        if (passwordInputLogin != null)
        {
            passwordInputLogin.onSubmit.RemoveAllListeners();
            passwordInputLogin.onSubmit.AddListener((text) =>
            {
                OnSubmitLogin();
            });
        }
        
        // Create account panel - username to password
        if (usernameInputCreate != null)
        {
            usernameInputCreate.onSubmit.RemoveAllListeners();
            usernameInputCreate.onSubmit.AddListener((text) =>
            {
                if (passwordInputCreate != null)
                {
                    passwordInputCreate.Select();
                    passwordInputCreate.ActivateInputField();
                }
            });
        }
        
        // Create account panel - password to confirm
        if (passwordInputCreate != null)
        {
            passwordInputCreate.onSubmit.RemoveAllListeners();
            passwordInputCreate.onSubmit.AddListener((text) =>
            {
                if (passwordConfirmInputCreate != null)
                {
                    passwordConfirmInputCreate.Select();
                    passwordConfirmInputCreate.ActivateInputField();
                }
            });
        }
        
        // Create account panel - confirm submits account creation
        if (passwordConfirmInputCreate != null)
        {
            passwordConfirmInputCreate.onSubmit.RemoveAllListeners();
            passwordConfirmInputCreate.onSubmit.AddListener((text) =>
            {
                OnSubmitCreateAccount();
            });
        }
    }

    /// <summary>
    /// Generate a random numeric string of given length using a cryptographically secure RNG
    /// </summary>
    private string GenerateRandomDigits(int length)
    {
        const string digits = "0123456789";
        return GenerateRandomFromCharset(digits, length);
    }

    /// <summary>
    /// Generate a random alphanumeric string of given length using a cryptographically secure RNG
    /// </summary>
    private string GenerateRandomString(int length)
    {
        const string charset = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        return GenerateRandomFromCharset(charset, length);
    }

    private string GenerateRandomFromCharset(string charset, int length)
    {
        if (length <= 0) return "";
        var result = new char[length];
        var buffer = new byte[length * 4];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(buffer);
        }

        for (int i = 0; i < length; i++)
        {
            uint value = BitConverter.ToUInt32(buffer, i * 4);
            result[i] = charset[(int)(value % (uint)charset.Length)];
        }

        return new string(result);
    }
}