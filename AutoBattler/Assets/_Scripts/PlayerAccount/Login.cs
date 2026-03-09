using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Handles user authentication, account creation, and login management.
/// Supports both offline (local SQLite) and online modes.
/// </summary>
public class Login : MonoBehaviour
{
    [Header("Online/Offline Mode")]
    [Tooltip("Set to true for online server authentication (not implemented yet). False for local SQLite authentication.")]
    public bool isOnlineMode = false;
    
    [Header("UI References")]
    [Tooltip("Input field for username")]
    public TMP_InputField usernameInput;
    
    [Tooltip("Input field for password")]
    public TMP_InputField passwordInput;
    
    [Tooltip("Button to create new account")]
    public Button createAccountButton;
    
    [Tooltip("Button to login to existing account")]
    public Button loginButton;
    
    [Tooltip("Text to display login status/errors")]
    public TextMeshProUGUI statusText;
    
    [Header("Navigation")]
    [Tooltip("Scene to load after successful login (existing account)")]
    public string loginSceneName = "Menus";
    
    [Tooltip("Scene to load after account creation (new account)")]
    public string createAccountSceneName = "ClassPicker";
    
    [Tooltip("GameObject to activate after successful login (if staying in same scene)")]
    public GameObject nextUIPanel;
    
    // Current user information
    public static string CurrentUsername { get; private set; }
    public static int CurrentUserId { get; private set; }
    public static bool IsLoggedIn { get; private set; }
    
    private void Start()
    {
        Debug.Log("[Login] Starting authentication system");
        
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
        // Setup button listeners
        if (createAccountButton != null)
        {
            createAccountButton.onClick.AddListener(OnCreateAccountClicked);
        }
        
        if (loginButton != null)
        {
            loginButton.onClick.AddListener(OnLoginClicked);
        }
        
        // Setup password field
        if (passwordInput != null)
        {
            passwordInput.contentType = TMP_InputField.ContentType.Password;
        }
        
        // Clear status text
        UpdateStatusText("Please login or create an account", false);
        
        // Setup Enter key submission for input fields
        SetupInputFieldSubmission();
    }
    
    /// <summary>
    /// Handle create account button click
    /// </summary>
    private void OnCreateAccountClicked()
    {
        if (!ValidateInputs())
            return;
            
        string username = usernameInput.text.Trim();
        string password = passwordInput.text;
        
        Debug.Log($"[Login] Creating account for user: {username}");
        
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
    /// Handle login button click
    /// </summary>
    private void OnLoginClicked()
    {
        if (!ValidateInputs())
            return;
            
        string username = usernameInput.text.Trim();
        string password = passwordInput.text;
        
        Debug.Log($"[Login] Attempting login for user: {username}");
        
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
    /// Validate username and password inputs
    /// </summary>
    private bool ValidateInputs()
    {
        if (usernameInput == null || passwordInput == null)
        {
            UpdateStatusText("UI components not properly assigned", true);
            return false;
        }
        
        string username = usernameInput.text.Trim();
        string password = passwordInput.text;
        
        if (string.IsNullOrEmpty(username))
        {
            UpdateStatusText("Username cannot be empty", true);
            return false;
        }
        
        if (username.Length < 3)
        {
            UpdateStatusText("Username must be at least 3 characters long", true);
            return false;
        }
        
        if (string.IsNullOrEmpty(password))
        {
            UpdateStatusText("Password cannot be empty", true);
            return false;
        }
        
        if (password.Length < 4)
        {
            UpdateStatusText("Password must be at least 4 characters long", true);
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
                databaseManager.Initialize(isOnlineMode);
                
                if (databaseManager.UserExists(username))
                {
                    UpdateStatusText($"Username '{username}' already exists", true);
                    return;
                }
                
                int userId = databaseManager.CreateUser(username, password);
                
                if (userId > 0)
                {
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
            Debug.LogError($"[Login] Error creating account: {ex.Message}");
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
                databaseManager.Initialize(isOnlineMode);
                
                int userId = databaseManager.ValidateUser(username, password);
                
                Debug.Log($"[Login] ValidateUser returned userId: {userId}");
                
                if (userId > 0)
                {
                    SetLoginState(userId, username);
                    UpdateStatusText($"Login successful! Welcome {username}", false);
                    OnLoginSuccess(false); // Pass false to indicate this is an existing account
                }
                else
                {
                    UpdateStatusText("Invalid username or password", true);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Login] Error during login: {ex.Message}");
            UpdateStatusText("Error during login", true);
        }
    }
    
    /// <summary>
    /// Create account using online server (placeholder for future implementation)
    /// </summary>
    private void CreateAccountOnline(string username, string password)
    {
        UpdateStatusText("Online account creation not implemented yet", true);
        Debug.LogWarning("[Login] Online mode not implemented");
    }
    
    /// <summary>
    /// Login using online server (placeholder for future implementation)
    /// </summary>
    private void LoginOnline(string username, string password)
    {
        UpdateStatusText("Online login not implemented yet", true);
        Debug.LogWarning("[Login] Online mode not implemented");
    }
    
    /// <summary>
    /// Set the current login state
    /// </summary>
    private void SetLoginState(int userId, string username)
    {
        CurrentUserId = userId;
        CurrentUsername = username;
        IsLoggedIn = true;
        
        Debug.Log($"[Login] User logged in - ID: {userId}, Username: {username}");
    }
    
    /// <summary>
    /// Clear the current login state
    /// </summary>
    public static void ClearLoginState()
    {
        CurrentUserId = 0;
        CurrentUsername = null;
        IsLoggedIn = false;
        
        Debug.Log("[Login] Login state cleared");
    }
    
    /// <summary>
    /// Called when login is successful
    /// </summary>
    /// <param name="isNewAccount">True if this is a newly created account, false for existing account login</param>
    private void OnLoginSuccess(bool isNewAccount)
    {
        // Load player data from database
        LoadPlayerDataFromDatabase();
        
        // Determine which scene to load based on account status
        string targetScene = isNewAccount ? createAccountSceneName : loginSceneName;
        
        // Navigate to appropriate scene or panel
        if (!string.IsNullOrEmpty(targetScene))
        {
            Debug.Log($"[Login] Loading scene: {targetScene} (New Account: {isNewAccount})");
            UnityEngine.SceneManagement.SceneManager.LoadScene(targetScene);
        }
        else if (nextUIPanel != null)
        {
            Debug.Log("[Login] Activating next UI panel");
            nextUIPanel.SetActive(true);
            gameObject.SetActive(false);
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
                    databaseManager.Initialize(isOnlineMode);
                    
                    // Load player data from database
                    var playerData = databaseManager.GetPlayerData(CurrentUserId);
                    
                    if (playerData != null)
                    {
                        Debug.Log($"[Login] Loaded player data from database for user: {CurrentUsername}");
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
                Debug.LogError($"[Login] Failed to load player data from database: {ex.Message}");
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
            try
            {
                var loginComponent = FindFirstObjectByType<Login>();
                bool useOnlineMode = loginComponent != null ? loginComponent.isOnlineMode : false;
                
                using (var databaseManager = new UserDatabaseManager())
                {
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
                Debug.LogError($"[Login] Exception while saving player data to database: {ex.Message}");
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
        
        Debug.Log($"[Login] Status: {message}");
    }
    
    /// <summary>
    /// Public method to check if current mode is online
    /// </summary>
    public static bool IsOnlineMode()
    {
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
    /// Handle Tab key press to navigate between username and password fields
    /// Should be removed when mobile only, but useful for testing on PC with keyboard input
    /// </summary>
    private void HandleTabNavigation()
    {
        if (usernameInput == null || passwordInput == null)
            return;
    
        // Check which field is currently focused
        if (usernameInput.isFocused)
        {
            // Tab from username to password
            passwordInput.Select();
            passwordInput.ActivateInputField();
        }
        else if (passwordInput.isFocused)
        {
            // Tab from password back to username
            usernameInput.Select();
            usernameInput.ActivateInputField();
        }
        else
        {
            // Nothing focused, focus username
            usernameInput.Select();
            usernameInput.ActivateInputField();
        }
    }

    /// <summary>
    /// Setup Enter key submission for input fields
    /// </summary>
    private void SetupInputFieldSubmission()
    {
        // When Enter is pressed on username field, move to password
        if (usernameInput != null)
        {
            usernameInput.onSubmit.AddListener((text) =>
            {
                if (passwordInput != null)
                {
                    passwordInput.Select();
                    passwordInput.ActivateInputField();
                }
            });
        }
        
        // When Enter is pressed on password field, attempt login
        if (passwordInput != null)
        {
            passwordInput.onSubmit.AddListener((text) =>
            {
                OnLoginClicked();
            });
        }
    }
}
