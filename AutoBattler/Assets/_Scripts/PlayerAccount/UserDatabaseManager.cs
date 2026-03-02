using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using System.Net.Http;
using System.Threading.Tasks;

/// <summary>
/// Comprehensive database manager for all user and game data.
/// Handles user authentication, player progression, inventory, and equipment.
/// Supports both online database and offline JSON fallback.
/// 
/// CONFIGURATION:
/// - For OFFLINE mode: Set isOnlineMode = false in Login.cs component
///   Data will be stored locally in JSON files in persistent data path
///   
/// - For ONLINE mode: Set isOnlineMode = true in Login.cs component
///   Update the 'onlineServerUrl' field below to point to your API server
///   Uncomment and implement the online methods as needed
///   
/// OFFLINE FEATURES (IMPLEMENTED):
/// User registration with password hashing (SHA256 + salt)
/// User authentication
/// Player data persistence (inventory, equipment, class selection)
/// JSON file storage in persistent data path
/// Automatic fallback if online mode fails
/// 
/// ONLINE FEATURES (STUBS READY):
/// User registration API calls
/// User authentication API calls  
/// Player data synchronization
/// Server-side data validation
/// 
/// JSON FILES CREATED (in persistent data path):
/// - userdata.json: User account information
/// - playerdata.json: Player game data (inventory, equipment, etc.)
/// </summary>
public class UserDatabaseManager : IDisposable
{
    private bool isOnlineMode = false;
    private string localDataPath;
    private const string USER_DATA_FILE = "userdata.json";
    private const string PLAYER_DATA_FILE = "playerdata.json";
    
    // Online database connection details (configure these for your server)
    private string onlineServerUrl = "https://your-api-server.com/api"; // Change later when implementing online server
    private HttpClient httpClient;
    
    /// <summary>
    /// Initialize the database system
    /// </summary>
    public void Initialize(bool useOnlineMode = false)
    {
        isOnlineMode = useOnlineMode;
        localDataPath = Application.persistentDataPath;
        
        if (isOnlineMode)
        {
            InitializeOnlineConnection();
        }
        else
        {
            InitializeLocalStorage();
        }
        
        Debug.Log($"[UserDatabaseManager] Initialized in {(isOnlineMode ? "Online" : "Offline")} mode");
    }
    
    /// <summary>
    /// Initialize online connection
    /// </summary>
    private void InitializeOnlineConnection()
    {
        try
        {
            httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(30);
            Debug.Log("[UserDatabaseManager] Online connection initialized");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to initialize online connection: {ex.Message}");
            // Fallback to offline mode
            isOnlineMode = false;
            InitializeLocalStorage();
        }
    }
    
    /// <summary>
    /// Initialize local JSON storage
    /// </summary>
    private void InitializeLocalStorage()
    {
        try
        {
            // Ensure local storage directory exists
            Directory.CreateDirectory(localDataPath);
            Debug.Log($"[UserDatabaseManager] Local storage initialized at: {localDataPath}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to initialize local storage: {ex.Message}");
            throw;
        }
    }
    
    #region User Account Management
    
    /// <summary>
    /// Check if a user exists
    /// </summary>
    public bool UserExists(string username)
    {
        try
        {
            if (isOnlineMode)
            {
                return UserExistsOnline(username);
            }
            else
            {
                return UserExistsLocal(username);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Error checking if user exists: {ex.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// Create a new user account
    /// </summary>
    public int CreateUser(string username, string password)
    {
        try
        {
            if (UserExists(username))
            {
                Debug.LogWarning($"[UserDatabaseManager] User already exists: {username}");
                return -1;
            }
            
            if (isOnlineMode)
            {
                return CreateUserOnline(username, password);
            }
            else
            {
                return CreateUserLocal(username, password);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to create user {username}: {ex.Message}");
            return -1;
        }
    }
    
    /// <summary>
    /// Validate user credentials and return user ID if valid
    /// </summary>
    public int ValidateUser(string username, string password)
    {
        try
        {
            if (isOnlineMode)
            {
                return ValidateUserOnline(username, password);
            }
            else
            {
                return ValidateUserLocal(username, password);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to validate user {username}: {ex.Message}");
            return -1;
        }
    }
    
    /// <summary>
    /// Get user data by username
    /// </summary>
    public UserAccountData GetUserData(string username)
    {
        try
        {
            if (isOnlineMode)
            {
                return GetUserDataOnline(username);
            }
            else
            {
                return GetUserDataLocal(username);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to get user data for {username}: {ex.Message}");
            return null;
        }
    }
    
    /// <summary>
    /// Delete a user account and all associated data
    /// </summary>
    public bool DeleteUser(string username)
    {
        try
        {
            if (isOnlineMode)
            {
                return DeleteUserOnline(username);
            }
            else
            {
                return DeleteUserLocal(username);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to delete user {username}: {ex.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// Get list of all usernames
    /// </summary>
    public string[] GetAllUsernames()
    {
        try
        {
            if (isOnlineMode)
            {
                return GetAllUsernamesOnline();
            }
            else
            {
                return GetAllUsernamesLocal();
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to get usernames: {ex.Message}");
            return new string[0];
        }
    }
    
    /// <summary>
    /// Get total user count
    /// </summary>
    public int GetUserCount()
    {
        try
        {
            if (isOnlineMode)
            {
                return GetUserCountOnline();
            }
            else
            {
                return GetUserCountLocal();
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to get user count: {ex.Message}");
            return 0;
        }
    }
    
    /// <summary>
    /// Get leaderboard data sorted by level and experience
    /// </summary>
    public List<LeaderboardEntry> GetLeaderboard(int maxEntries = 10)
    {
        try
        {
            if (isOnlineMode)
            {
                return GetLeaderboardOnline(maxEntries);
            }
            else
            {
                return GetLeaderboardLocal(maxEntries);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to get leaderboard: {ex.Message}");
            return new List<LeaderboardEntry>();
        }
    }
    
    #endregion
    
    #region Player Data Management
    
    /// <summary>
    /// Get complete player data for a user
    /// </summary>
    public PlayerData GetPlayerData(int userId)
    {
        try
        {
            if (isOnlineMode)
            {
                return GetPlayerDataOnline(userId);
            }
            else
            {
                return GetPlayerDataLocal(userId);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to get player data for userId {userId}: {ex.Message}");
            return null;
        }
    }
    
    /// <summary>
    /// Save complete player data
    /// </summary>
    public bool SavePlayerData(int userId, PlayerData playerData)
    {
        try
        {
            if (playerData == null)
            {
                Debug.LogWarning("[UserDatabaseManager] Cannot save null player data");
                return false;
            }
            
            if (isOnlineMode)
            {
                return SavePlayerDataOnline(userId, playerData);
            }
            else
            {
                return SavePlayerDataLocal(userId, playerData);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to save player data for userId {userId}: {ex.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// Create player data with initial equipment and inventory
    /// </summary>
    public bool CreatePlayerDataWithItems(int userId, string playerName, string selectedClass, string[] ownedItems, string[] equippedItems)
    {
        try
        {
            var playerData = new PlayerData
            {
                playerName = playerName,
                selectedClassId = selectedClass ?? "",
                ownedItems = ownedItems ?? new string[0],
                equippedItems = equippedItems ?? new string[0]
            };
            
            return SavePlayerData(userId, playerData);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to create player data with items for userId {userId}: {ex.Message}");
            return false;
        }
    }
    
    #endregion
    
    #region Online Database Methods
    
    private bool UserExistsOnline(string username)
    {
        // Example implementation for online user existence check
        // Uncomment and modify when implementing online server
        /*
        try
        {
            var request = new UnityWebRequest($"{onlineServerUrl}/users/exists?username={username}", "GET");
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            var operation = request.SendWebRequest();
            while (!operation.isDone)
                System.Threading.Thread.Sleep(10);
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var response = JsonUtility.FromJson<UserExistsResponse>(request.downloadHandler.text);
                return response.exists;
            }
            else
            {
                Debug.LogError($"[UserDatabaseManager] Online UserExists failed: {request.error}");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Online UserExists exception: {ex.Message}");
            return false;
        }
        */
        
        Debug.LogWarning("[UserDatabaseManager] Online UserExists not implemented yet");
        return false;
    }
    
    private int CreateUserOnline(string username, string password)
    {
        // Example implementation for online user creation
        // Uncomment and modify when implementing online server
        /*
        try
        {
            var createRequest = new CreateUserRequest
            {
                username = username,
                passwordHash = HashPassword(password)
            };
            
            var json = JsonUtility.ToJson(createRequest);
            var request = new UnityWebRequest($"{onlineServerUrl}/users/create", "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            var operation = request.SendWebRequest();
            while (!operation.isDone)
                System.Threading.Thread.Sleep(10);
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var response = JsonUtility.FromJson<CreateUserResponse>(request.downloadHandler.text);
                return response.success ? response.userId : -1;
            }
            else
            {
                Debug.LogError($"[UserDatabaseManager] Online CreateUser failed: {request.error}");
                return -1;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Online CreateUser exception: {ex.Message}");
            return -1;
        }
        */
        
        Debug.LogWarning("[UserDatabaseManager] Online CreateUser not implemented yet");
        return -1;
    }
    
    private int ValidateUserOnline(string username, string password)
    {
        // Example implementation for online user validation
        // Uncomment and modify when implementing online server
        /*
        try
        {
            var loginRequest = new LoginRequest
            {
                username = username,
                passwordHash = HashPassword(password)
            };
            
            var json = JsonUtility.ToJson(loginRequest);
            var request = new UnityWebRequest($"{onlineServerUrl}/users/login", "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            var operation = request.SendWebRequest();
            while (!operation.isDone)
                System.Threading.Thread.Sleep(10);
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var response = JsonUtility.FromJson<LoginResponse>(request.downloadHandler.text);
                return response.success ? response.userId : -1;
            }
            else
            {
                Debug.LogError($"[UserDatabaseManager] Online ValidateUser failed: {request.error}");
                return -1;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Online ValidateUser exception: {ex.Message}");
            return -1;
        }
        */
        
        Debug.LogWarning("[UserDatabaseManager] Online ValidateUser not implemented yet");
        return -1;
    }
    
    private UserAccountData GetUserDataOnline(string username)
    {
        // TODO: Implement online user data retrieval
        // Example: GET /api/users/{username}
        Debug.LogWarning("[UserDatabaseManager] Online GetUserData not implemented yet");
        return null;
    }
    
    private bool DeleteUserOnline(string username)
    {
        // TODO: Implement online user deletion
        // Example: DELETE /api/users/{username}
        Debug.LogWarning("[UserDatabaseManager] Online DeleteUser not implemented yet");
        return false;
    }
    
    private string[] GetAllUsernamesOnline()
    {
        // TODO: Implement online username retrieval
        // Example: GET /api/users/list
        Debug.LogWarning("[UserDatabaseManager] Online GetAllUsernames not implemented yet");
        return new string[0];
    }
    
    private int GetUserCountOnline()
    {
        // TODO: Implement online user count
        // Example: GET /api/users/count
        Debug.LogWarning("[UserDatabaseManager] Online GetUserCount not implemented yet");
        return 0;
    }
    
    private List<LeaderboardEntry> GetLeaderboardOnline(int maxEntries)
    {
        // TODO: Implement online leaderboard retrieval
        // Example: GET /api/leaderboard?limit={maxEntries}
        Debug.LogWarning("[UserDatabaseManager] Online GetLeaderboard not implemented yet");
        return new List<LeaderboardEntry>();
    }
    
    private PlayerData GetPlayerDataOnline(int userId)
    {
        // Example implementation for online player data retrieval
        // Uncomment and modify when implementing online server
        /*
        try
        {
            var request = new UnityWebRequest($"{onlineServerUrl}/players/{userId}", "GET");
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            var operation = request.SendWebRequest();
            while (!operation.isDone)
                System.Threading.Thread.Sleep(10);
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var playerData = JsonUtility.FromJson<PlayerData>(request.downloadHandler.text);
                return playerData;
            }
            else
            {
                Debug.LogError($"[UserDatabaseManager] Online GetPlayerData failed: {request.error}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Online GetPlayerData exception: {ex.Message}");
            return null;
        }
        */
        
        Debug.LogWarning("[UserDatabaseManager] Online GetPlayerData not implemented yet");
        return null;
    }
    
    private bool SavePlayerDataOnline(int userId, PlayerData playerData)
    {
        // Example implementation for online player data saving
        // Uncomment and modify when implementing online server
        /*
        try
        {
            var json = JsonUtility.ToJson(playerData);
            var request = new UnityWebRequest($"{onlineServerUrl}/players/{userId}", "PUT");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            var operation = request.SendWebRequest();
            while (!operation.isDone)
                System.Threading.Thread.Sleep(10);
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[UserDatabaseManager] Successfully saved player data online for userId: {userId}");
                return true;
            }
            else
            {
                Debug.LogError($"[UserDatabaseManager] Online SavePlayerData failed: {request.error}");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Online SavePlayerData exception: {ex.Message}");
            return false;
        }
        */
        
        Debug.LogWarning("[UserDatabaseManager] Online SavePlayerData not implemented yet");
        return false;
    }
    
    #endregion
    
    #region Local JSON Methods
    
    private bool UserExistsLocal(string username)
    {
        var userData = LoadLocalUserData();
        return userData.ContainsKey(username);
    }
    
    private int CreateUserLocal(string username, string password)
    {
        var userData = LoadLocalUserData();
        
        if (userData.ContainsKey(username))
        {
            return -1;
        }
        
        // Generate unique user ID
        int userId = GenerateUserId();
        string passwordHash = HashPassword(password);
        
        var userAccount = new UserAccountData
        {
            userId = userId,
            username = username,
            passwordHash = passwordHash,
            createdDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
            lastLoginDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
        };
        
        userData[username] = userAccount;
        SaveLocalUserData(userData);
        
        // Create initial player data
        var initialPlayerData = new PlayerData
        {
            playerName = username,
            selectedClassId = "",
            ownedItems = new string[0],
            equippedItems = new string[0]
        };
        
        SavePlayerDataLocal(userId, initialPlayerData);
        
        Debug.Log($"[UserDatabaseManager] Created local user: {username} with ID: {userId}");
        return userId;
    }
    
    private int ValidateUserLocal(string username, string password)
    {
        var userData = LoadLocalUserData();
        
        if (!userData.ContainsKey(username))
        {
            Debug.Log($"[UserDatabaseManager] User not found: {username}");
            return -1;
        }
        
        var userAccount = userData[username];
        
        if (VerifyPassword(password, userAccount.passwordHash))
        {
            // Update last login
            userAccount.lastLoginDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            userData[username] = userAccount;
            SaveLocalUserData(userData);
            
            Debug.Log($"[UserDatabaseManager] User validated: {username} with ID: {userAccount.userId}");
            return userAccount.userId;
        }
        else
        {
            Debug.Log($"[UserDatabaseManager] Invalid password for user: {username}");
            return -1;
        }
    }
    
    private UserAccountData GetUserDataLocal(string username)
    {
        var userData = LoadLocalUserData();
        return userData.ContainsKey(username) ? userData[username] : null;
    }
    
    private bool DeleteUserLocal(string username)
    {
        var userData = LoadLocalUserData();
        
        if (!userData.ContainsKey(username))
        {
            return false;
        }
        
        var userAccount = userData[username];
        int userId = userAccount.userId;
        
        // Remove user account
        userData.Remove(username);
        SaveLocalUserData(userData);
        
        // Remove player data
        var playerDataDict = LoadLocalPlayerData();
        if (playerDataDict.ContainsKey(userId))
        {
            playerDataDict.Remove(userId);
            SaveLocalPlayerData(playerDataDict);
        }
        
        Debug.Log($"[UserDatabaseManager] Deleted local user: {username}");
        return true;
    }
    
    private string[] GetAllUsernamesLocal()
    {
        var userData = LoadLocalUserData();
        return userData.Keys.OrderBy(x => x).ToArray();
    }
    
    private int GetUserCountLocal()
    {
        var userData = LoadLocalUserData();
        return userData.Count;
    }
    
    private List<LeaderboardEntry> GetLeaderboardLocal(int maxEntries)
    {
        var userData = LoadLocalUserData();
        var playerDataDict = LoadLocalPlayerData();
        var leaderboardEntries = new List<LeaderboardEntry>();
        
        foreach (var userAccount in userData.Values)
        {
            var playerData = playerDataDict.ContainsKey(userAccount.userId) 
                ? playerDataDict[userAccount.userId] 
                : null;
            
            if (playerData != null)
            {
                leaderboardEntries.Add(new LeaderboardEntry
                {
                    userId = userAccount.userId,
                    username = userAccount.username,
                    level = playerData.level,
                    experience = playerData.experience,
                    className = playerData.selectedClassId,
                    itemsCollected = playerData.itemsCollected,
                    enemiesDefeated = playerData.enemiesDefeated,
                    boothsVisited = playerData.boothsVisited
                });
            }
            else
            {
                // Add entry with default values if player data doesn't exist
                leaderboardEntries.Add(new LeaderboardEntry
                {
                    userId = userAccount.userId,
                    username = userAccount.username,
                    level = 1,
                    experience = 0,
                    className = "None",
                    itemsCollected = 0,
                    enemiesDefeated = 0,
                    boothsVisited = 0
                });
            }
        }
        
        // Sort by level descending, then by experience descending
        leaderboardEntries = leaderboardEntries
            .OrderByDescending(e => e.level)
            .ThenByDescending(e => e.experience)
            .Take(maxEntries)
            .ToList();
        
        Debug.Log($"[UserDatabaseManager] Retrieved {leaderboardEntries.Count} leaderboard entries");
        return leaderboardEntries;
    }
    
    private PlayerData GetPlayerDataLocal(int userId)
    {
        var playerDataDict = LoadLocalPlayerData();
        return playerDataDict.ContainsKey(userId) ? playerDataDict[userId] : null;
    }
    
    private bool SavePlayerDataLocal(int userId, PlayerData playerData)
    {
        var playerDataDict = LoadLocalPlayerData();
        playerDataDict[userId] = playerData;
        SaveLocalPlayerData(playerDataDict);
        
        Debug.Log($"[UserDatabaseManager] Saved local player data for userId {userId}");
        return true;
    }
    
    #endregion
    
    #region Local Storage Helper Methods
    
    private Dictionary<string, UserAccountData> LoadLocalUserData()
    {
        var filePath = Path.Combine(localDataPath, USER_DATA_FILE);
        
        if (!File.Exists(filePath))
        {
            return new Dictionary<string, UserAccountData>();
        }
        
        try
        {
            var json = File.ReadAllText(filePath);
            var wrapper = JsonUtility.FromJson<UserDataWrapper>(json);
            
            var result = new Dictionary<string, UserAccountData>();
            if (wrapper?.users != null)
            {
                foreach (var user in wrapper.users)
                {
                    result[user.username] = user;
                }
            }
            
            return result;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to load local user data: {ex.Message}");
            return new Dictionary<string, UserAccountData>();
        }
    }
    
    private void SaveLocalUserData(Dictionary<string, UserAccountData> userData)
    {
        var filePath = Path.Combine(localDataPath, USER_DATA_FILE);
        
        try
        {
            var wrapper = new UserDataWrapper
            {
                users = userData.Values.ToArray()
            };
            
            var json = JsonUtility.ToJson(wrapper, true);
            File.WriteAllText(filePath, json);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to save local user data: {ex.Message}");
        }
    }
    
    private Dictionary<int, PlayerData> LoadLocalPlayerData()
    {
        var filePath = Path.Combine(localDataPath, PLAYER_DATA_FILE);
        
        if (!File.Exists(filePath))
        {
            return new Dictionary<int, PlayerData>();
        }
        
        try
        {
            var json = File.ReadAllText(filePath);
            var wrapper = JsonUtility.FromJson<PlayerDataWrapper>(json);
            
            var result = new Dictionary<int, PlayerData>();
            if (wrapper?.players != null)
            {
                foreach (var entry in wrapper.players)
                {
                    result[entry.userId] = entry.playerData;
                }
            }
            
            return result;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to load local player data: {ex.Message}");
            return new Dictionary<int, PlayerData>();
        }
    }
    
    private void SaveLocalPlayerData(Dictionary<int, PlayerData> playerDataDict)
    {
        var filePath = Path.Combine(localDataPath, PLAYER_DATA_FILE);
        
        try
        {
            var entries = new List<PlayerDataEntry>();
            foreach (var kvp in playerDataDict)
            {
                entries.Add(new PlayerDataEntry
                {
                    userId = kvp.Key,
                    playerData = kvp.Value
                });
            }
            
            var wrapper = new PlayerDataWrapper
            {
                players = entries.ToArray()
            };
            
            var json = JsonUtility.ToJson(wrapper, true);
            File.WriteAllText(filePath, json);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to save local player data: {ex.Message}");
        }
    }
    
    #endregion
    
    #region Helper Methods
    
    /// <summary>
    /// Generate a unique user ID
    /// </summary>
    private int GenerateUserId()
    {
        var now = DateTime.UtcNow;
        var timeString = now.ToString("yyyyMMddHHmmssfff");
        var random = UnityEngine.Random.Range(1000, 9999);
        var combinedString = timeString + random.ToString();
        var hash = combinedString.GetHashCode();
        
        var userId = Math.Abs(hash);
        if (userId == 0) userId = 1;
        
        // Check for uniqueness
        var userData = LoadLocalUserData();
        while (userData.Values.Any(u => u.userId == userId))
        {
            userId = Math.Abs((timeString + UnityEngine.Random.Range(1000, 9999)).GetHashCode());
            if (userId == 0) userId = 1;
        }
        
        Debug.Log($"[UserDatabaseManager] Generated unique user ID: {userId}");
        return userId;
    }
    
    /// <summary>
    /// Hash a password using SHA256
    /// </summary>
    private string HashPassword(string password)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password + "AutoBattlerSalt2024"));
            return Convert.ToBase64String(hashedBytes);
        }
    }
    
    /// <summary>
    /// Verify a password against its hash
    /// </summary>
    private bool VerifyPassword(string password, string hash)
    {
        string computedHash = HashPassword(password);
        return computedHash == hash;
    }
    
    #endregion
    
    #region IDisposable Implementation
    
    /// <summary>
    /// Dispose of resources
    /// </summary>
    public void Dispose()
    {
        if (httpClient != null)
        {
            httpClient.Dispose();
            httpClient = null;
        }
        Debug.Log("[UserDatabaseManager] Resources disposed");
    }
    
    #endregion
}

#region JSON Data Structures

/// <summary>
/// User account data structure
/// </summary>
[System.Serializable]
public class UserAccountData
{
    public int userId;
    public string username;
    public string passwordHash;
    public string createdDate;
    public string lastLoginDate;
    
    public override string ToString()
    {
        return $"User(ID: {userId}, Username: {username}, Created: {createdDate}, LastLogin: {lastLoginDate})";
    }
}

/// <summary>
/// JSON wrapper for user data
/// </summary>
[System.Serializable]
public class UserDataWrapper
{
    public UserAccountData[] users;
}

/// <summary>
/// JSON wrapper for player data
/// </summary>
[System.Serializable]
public class PlayerDataWrapper
{
    public PlayerDataEntry[] players;
}

/// <summary>
/// Player data entry for JSON storage
/// </summary>
[System.Serializable]
public class PlayerDataEntry
{
    public int userId;
    public PlayerData playerData;
}

#endregion

#region Online API Request/Response Classes

/// <summary>
/// Request structure for user creation API
/// </summary>
[System.Serializable]
public class CreateUserRequest
{
    public string username;
    public string passwordHash;
}

/// <summary>
/// Response structure for user creation API
/// </summary>
[System.Serializable]
public class CreateUserResponse
{
    public bool success;
    public int userId;
    public string message;
}

/// <summary>
/// Request structure for login API
/// </summary>
[System.Serializable]
public class LoginRequest
{
    public string username;
    public string passwordHash;
}

/// <summary>
/// Response structure for login API
/// </summary>
[System.Serializable]
public class LoginResponse
{
    public bool success;
    public int userId;
    public string message;
}

/// <summary>
/// Response structure for user existence check API
/// </summary>
[System.Serializable]
public class UserExistsResponse
{
    public bool exists;
}

/// <summary>
/// Data structure for leaderboard entries
/// </summary>
[System.Serializable]
public class LeaderboardEntry
{
    public int userId;
    public string username;
    public int level;
    public int experience;
    public string className;
    public int itemsCollected;
    public int enemiesDefeated;
    public int boothsVisited;
}

#endregion