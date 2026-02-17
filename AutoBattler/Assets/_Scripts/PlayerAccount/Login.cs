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
    [Tooltip("Scene to load after successful login")]
    public string nextSceneAfterLogin = "ClassPicker";
    
    [Tooltip("GameObject to activate after successful login (if staying in same scene)")]
    public GameObject nextUIPanel;
    
    // Current user information
    public static string CurrentUsername { get; private set; }
    public static int CurrentUserId { get; private set; }
    public static bool IsLoggedIn { get; private set; }
    
    // Database manager
    private UserDatabaseManager databaseManager;
    
    private void Start()
    {
        Debug.Log("[Login] Starting authentication system");
        
        // Initialize database manager for offline mode
        if (!isOnlineMode)
        {
            databaseManager = new UserDatabaseManager();
            databaseManager.Initialize();
        }
        
        // Setup UI
        SetupUI();
        
        // Clear any previous login state
        ClearLoginState();
        
        Debug.Log($"[Login] Authentication system initialized - Mode: {(isOnlineMode ? "Online" : "Offline")}");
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
                OnLoginSuccess();
            }
            else
            {
                UpdateStatusText("Failed to create account", true);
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
            int userId = databaseManager.ValidateUser(username, password);
            
            Debug.Log($"[Login] ValidateUser returned userId: {userId}");
            
            if (userId > 0)
            {
                SetLoginState(userId, username);
                UpdateStatusText($"Login successful! Welcome {username}", false);
                OnLoginSuccess();
            }
            else
            {
                UpdateStatusText("Invalid username or password", true);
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
    private void OnLoginSuccess()
    {
        // Update PlayerAccount with the logged-in user
        UpdatePlayerAccountWithLoggedInUser();
        
        // Navigate to next scene or panel
        if (!string.IsNullOrEmpty(nextSceneAfterLogin))
        {
            Debug.Log($"[Login] Loading next scene: {nextSceneAfterLogin}");
            UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneAfterLogin);
        }
        else if (nextUIPanel != null)
        {
            Debug.Log("[Login] Activating next UI panel");
            nextUIPanel.SetActive(true);
            gameObject.SetActive(false);
        }
    }
    
    /// <summary>
    /// Update PlayerAccount system with logged-in user's data
    /// </summary>
    private void UpdatePlayerAccountWithLoggedInUser()
    {
        if (PlayerAccount.Instance != null)
        {
            // Check if we need to create user-specific player data
            string userDataPath = GetUserDataPath(CurrentUsername);
            
            if (System.IO.File.Exists(userDataPath))
            {
                // Load existing user data
                Debug.Log($"[Login] Loading existing data for user: {CurrentUsername}");
                string userJson = System.IO.File.ReadAllText(userDataPath);
                PlayerAccount.Instance.playerData = PlayerData.FromJson(userJson);
            }
            else
            {
                // Create new player data for this user
                Debug.Log($"[Login] Creating new player data for user: {CurrentUsername}");
                PlayerAccount.Instance.playerData = new PlayerData();
                PlayerAccount.Instance.playerData.playerName = CurrentUsername;
                SaveUserPlayerData();
            }
        }
    }
    
    /// <summary>
    /// Save current player data for the logged-in user
    /// </summary>
    public static void SaveUserPlayerData()
    {
        if (IsLoggedIn && PlayerAccount.Instance?.playerData != null)
        {
            string userDataPath = GetUserDataPath(CurrentUsername);
            string json = PlayerAccount.Instance.playerData.ToJson();
            System.IO.File.WriteAllText(userDataPath, json);
            Debug.Log($"[Login] Saved player data for user: {CurrentUsername} to {userDataPath}");
        }
    }
    
    /// <summary>
    /// Get the file path for user-specific player data
    /// </summary>
    private static string GetUserDataPath(string username)
    {
        return Application.persistentDataPath + $"/playerdata_{username}.json";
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
            SaveUserPlayerData(); // Save before logout
            ClearLoginState();
        }
    }
    
    private void OnDestroy()
    {
        // Save data when component is destroyed
        if (IsLoggedIn)
        {
            SaveUserPlayerData();
        }
    }
}
