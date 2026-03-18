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
/// </summary>
public class UserDatabaseManager : IDisposable
{
    [Header("Online Settings")]
    [Tooltip("Base URL of the backend API, e.g. https://myserver.com or http://localhost:4000")]
    public string onlineServerUrl = "http://localhost:4000";

    [Tooltip("Use online server (true) or local JSON files (false)")]
    public bool isOnlineMode = false;

    private string localDataPath;
    private const string USER_DATA_FILE = "userdata.json";
    private const string PLAYER_DATA_FILE = "playerdata.json";

    private HttpClient httpClient;

    // JWT token for current authenticated user (online mode)
    private static string authToken;
    private static int onlineUserId;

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
    }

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
            // Do not fall back to local JSON when online mode is requested.
            // We keep isOnlineMode = true so that all subsequent calls use the online code paths
            // and simply fail with explicit warnings if the backend is unreachable.
            Debug.LogWarning($"[UserDatabaseManager] Failed to initialize online connection: {ex.Message}");
        }
    }

    private void InitializeLocalStorage()
    {
        try
        {
            Directory.CreateDirectory(localDataPath);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[UserDatabaseManager] Failed to initialize local storage: {ex.Message}");
            throw;
        }
    }

    #region User Account Management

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
            Debug.LogWarning($"[UserDatabaseManager] Error checking if user exists: {ex.Message}");
            return false;
        }
    }

    public int CreateUser(string username, string password)
    {
        try
        {
            if (!isOnlineMode && UserExists(username))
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
            Debug.LogWarning($"[UserDatabaseManager] Failed to create user {username}: {ex.Message}");
            return -1;
        }
    }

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
            Debug.LogWarning($"[UserDatabaseManager] Failed to validate user {username}: {ex.Message}");
            return -1;
        }
    }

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
            Debug.LogWarning($"[UserDatabaseManager] Failed to get user data for {username}: {ex.Message}");
            return null;
        }
    }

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
            Debug.LogWarning($"[UserDatabaseManager] Failed to delete user {username}: {ex.Message}");
            return false;
        }
    }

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
            Debug.LogWarning($"[UserDatabaseManager] Failed to get usernames: {ex.Message}");
            return new string[0];
        }
    }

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
            Debug.LogWarning($"[UserDatabaseManager] Failed to get user count: {ex.Message}");
            return 0;
        }
    }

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
            Debug.LogWarning($"[UserDatabaseManager] Failed to get leaderboard: {ex.Message}");
            return new List<LeaderboardEntry>();
        }
    }

    #endregion

    #region Player Data Management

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
            Debug.LogWarning($"[UserDatabaseManager] Failed to get player data for userId {userId}: {ex.Message}");
            return null;
        }
    }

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
            Debug.LogWarning($"[UserDatabaseManager] Failed to save player data for userId {userId}: {ex.Message}");
            return false;
        }
    }

    public bool CreatePlayerDataWithItems(int userId, string playerName, string selectedClass, string[] ownedItems, string[] equippedItems)
    {
        try
        {
            var playerData = new PlayerData
            {
                playerName = playerName,
                selectedClassId = selectedClass ?? string.Empty,
                ownedItems = ownedItems ?? new string[0],
                equippedItems = equippedItems ?? new string[0]
            };

            return SavePlayerData(userId, playerData);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[UserDatabaseManager] Failed to create player data with items for userId {userId}: {ex.Message}");
            return false;
        }
    }

    #endregion

    #region Online Database Methods

    [Serializable]
    private class RegisterRequestDto
    {
        public string username;
        public string password;
    }

    [Serializable]
    private class RegisterResponseDto
    {
        public int id;
        public string username;
        public string error;
    }

    [Serializable]
    private class LoginRequestDto
    {
        public string username;
        public string password;
    }

    [Serializable]
    private class LoginResponseDto
    {
        public string token;
        public int userId;
        public string username;
        public string error;
    }

    [Serializable]
    private class LeaderboardWrapper
    {
        public LeaderboardEntry[] entries;
    }

    private bool UserExistsOnline(string username)
    {
        // Optional for demo: rely on server to reject duplicates during register
        return false;
    }

    private int CreateUserOnline(string username, string password)
    {
        try
        {
            var url = onlineServerUrl.TrimEnd('/') + "/auth/register";

            var reqDto = new RegisterRequestDto
            {
                username = username,
                password = password
            };

            string json = JsonUtility.ToJson(reqDto);

            var request = new UnityWebRequest(url, "POST");
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            var operation = request.SendWebRequest();
            while (!operation.isDone)
                System.Threading.Thread.Sleep(1);

            if (request.result == UnityWebRequest.Result.Success)
            {
                var responseJson = request.downloadHandler.text;
                var response = JsonUtility.FromJson<RegisterResponseDto>(responseJson);
                if (response != null && response.id > 0)
                {
                    Debug.Log($"[UserDatabaseManager] Online user created: {response.username} ({response.id})");
                    onlineUserId = response.id;
                    return response.id;
                }

                Debug.LogWarning($"[UserDatabaseManager] Online CreateUser failed: invalid response {responseJson}");
                return -1;
            }
            else
            {
                long statusCode = request.responseCode;
                string body = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
                Debug.LogWarning($"[UserDatabaseManager] Online CreateUser HTTP error {statusCode}: {request.error} Body: {body}");
                return -1;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[UserDatabaseManager] Online CreateUser exception: {ex.Message}");
            return -1;
        }
    }

    private int ValidateUserOnline(string username, string password)
    {
        try
        {
            var url = onlineServerUrl.TrimEnd('/') + "/auth/login";

            var reqDto = new LoginRequestDto
            {
                username = username,
                password = password
            };

            string json = JsonUtility.ToJson(reqDto);

            var request = new UnityWebRequest(url, "POST");
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            var operation = request.SendWebRequest();
            while (!operation.isDone)
                System.Threading.Thread.Sleep(1);

            if (request.result == UnityWebRequest.Result.Success)
            {
                var responseJson = request.downloadHandler.text;
                var response = JsonUtility.FromJson<LoginResponseDto>(responseJson);

                if (response != null && !string.IsNullOrEmpty(response.token) && response.userId > 0)
                {
                    authToken = response.token;
                    onlineUserId = response.userId;
                    Debug.Log($"[UserDatabaseManager] Online user validated: {response.username} ({response.userId})");
                    return response.userId;
                }

                Debug.LogWarning($"[UserDatabaseManager] Online ValidateUser failed: {response?.error}");
                return -1;
            }
            else
            {
                long statusCode = request.responseCode;
                string body = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
                Debug.LogWarning($"[UserDatabaseManager] Online ValidateUser HTTP error {statusCode}: {request.error} Body: {body}");
                return -1;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[UserDatabaseManager] Online ValidateUser exception: {ex.Message}");
            return -1;
        }
    }

    private UserAccountData GetUserDataOnline(string username)
    {
        Debug.LogWarning("[UserDatabaseManager] Online GetUserData not implemented; use player data endpoints instead.");
        return null;
    }

    private bool DeleteUserOnline(string username)
    {
        Debug.LogWarning("[UserDatabaseManager] Online DeleteUser not implemented.");
        return false;
    }

    private string[] GetAllUsernamesOnline()
    {
        Debug.LogWarning("[UserDatabaseManager] Online GetAllUsernames not implemented.");
        return new string[0];
    }

    private int GetUserCountOnline()
    {
        Debug.LogWarning("[UserDatabaseManager] Online GetUserCount not implemented.");
        return 0;
    }

    private List<LeaderboardEntry> GetLeaderboardOnline(int maxEntries)
    {
        try
        {
            var url = onlineServerUrl.TrimEnd('/') + $"/leaderboard?limit={maxEntries}";
            var request = new UnityWebRequest(url, "GET");
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            var operation = request.SendWebRequest();
            while (!operation.isDone)
                System.Threading.Thread.Sleep(1);

            if (request.result == UnityWebRequest.Result.Success)
            {
                var json = request.downloadHandler.text;
                string wrapped = "{\"entries\":" + json + "}";
                var wrapper = JsonUtility.FromJson<LeaderboardWrapper>(wrapped);
                if (wrapper != null && wrapper.entries != null)
                {
                    return wrapper.entries.ToList();
                }
                return new List<LeaderboardEntry>();
            }
            else
            {
                Debug.LogWarning($"[UserDatabaseManager] Online GetLeaderboard failed: {request.error}");
                return new List<LeaderboardEntry>();
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[UserDatabaseManager] Online GetLeaderboard exception: {ex.Message}");
            return new List<LeaderboardEntry>();
        }
    }

    private PlayerData GetPlayerDataOnline(int userId)
    {
        if (string.IsNullOrEmpty(authToken))
        {
            Debug.LogWarning("[UserDatabaseManager] Cannot get player data online - no auth token");
            return null;
        }

        try
        {
            var url = onlineServerUrl.TrimEnd('/') + "/me/playerdata";
            var request = new UnityWebRequest(url, "GET");
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {authToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone)
                System.Threading.Thread.Sleep(1);

            if (request.result == UnityWebRequest.Result.Success)
            {
                var json = request.downloadHandler.text;
                var playerData = PlayerData.FromJson(json);
                Debug.Log($"[UserDatabaseManager] Loaded online PlayerData for userId {userId}");
                return playerData;
            }
            else
            {
                long statusCode = request.responseCode;
                string body = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
                Debug.LogWarning($"[UserDatabaseManager] Online GetPlayerData HTTP error {statusCode}: {request.error} Body: {body}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[UserDatabaseManager] Online GetPlayerData exception: {ex.Message}");
            return null;
        }
    }

    private bool SavePlayerDataOnline(int userId, PlayerData playerData)
    {
        if (string.IsNullOrEmpty(authToken))
        {
            Debug.LogWarning("[UserDatabaseManager] Cannot save player data online - no auth token");
            return false;
        }

        try
        {
            var url = onlineServerUrl.TrimEnd('/') + "/me/playerdata";
            string json = playerData.ToJson();

            var request = new UnityWebRequest(url, "PUT");
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {authToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone)
                System.Threading.Thread.Sleep(1);

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[UserDatabaseManager] Successfully saved PlayerData online for userId {userId}");
                return true;
            }
            else
            {
                long statusCode = request.responseCode;
                string body = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
                Debug.LogWarning($"[UserDatabaseManager] Online SavePlayerData HTTP error {statusCode}: {request.error} Body: {body}");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[UserDatabaseManager] Online SavePlayerData exception: {ex.Message}");
            return false;
        }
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

        var initialPlayerData = new PlayerData
        {
            playerName = username,
            selectedClassId = string.Empty,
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

        userData.Remove(username);
        SaveLocalUserData(userData);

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
            PlayerData playerData = playerDataDict.ContainsKey(userAccount.userId)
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

        leaderboardEntries = leaderboardEntries
            .OrderByDescending(e => e.level)
            .ThenByDescending(e => e.experience)
            .Take(maxEntries)
            .ToList();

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
            Debug.LogWarning($"[UserDatabaseManager] Failed to load local user data: {ex.Message}");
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
            Debug.LogWarning($"[UserDatabaseManager] Failed to save local user data: {ex.Message}");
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
            Debug.LogWarning($"[UserDatabaseManager] Failed to load local player data: {ex.Message}");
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
            Debug.LogWarning($"[UserDatabaseManager] Failed to save local player data: {ex.Message}");
        }
    }

    #endregion

    #region Helper Methods

    private int GenerateUserId()
    {
        var now = DateTime.UtcNow;
        var timeString = now.ToString("yyyyMMddHHmmssfff");
        var random = UnityEngine.Random.Range(1000, 9999);
        var combinedString = timeString + random.ToString();
        var hash = combinedString.GetHashCode();

        var userId = Math.Abs(hash);
        if (userId == 0) userId = 1;

        var userData = LoadLocalUserData();
        while (userData.Values.Any(u => u.userId == userId))
        {
            userId = Math.Abs((timeString + UnityEngine.Random.Range(1000, 9999)).GetHashCode());
            if (userId == 0) userId = 1;
        }

        return userId;
    }

    private string HashPassword(string password)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password + "AutoBattlerSalt2024"));
            return Convert.ToBase64String(hashedBytes);
        }
    }

    private bool VerifyPassword(string password, string hash)
    {
        string computedHash = HashPassword(password);
        return computedHash == hash;
    }

    #endregion

    #region IDisposable Implementation

    public void Dispose()
    {
        if (httpClient != null)
        {
            httpClient.Dispose();
            httpClient = null;
        }
    }

    #endregion
}

#region JSON Data Structures

[Serializable]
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

[Serializable]
public class UserDataWrapper
{
    public UserAccountData[] users;
}

[Serializable]
public class PlayerDataWrapper
{
    public PlayerDataEntry[] players;
}

[Serializable]
public class PlayerDataEntry
{
    public int userId;
    public PlayerData playerData;
}

#endregion

#region Online API Request/Response Classes

[Serializable]
public class UserExistsResponse
{
    public bool exists;
}

[Serializable]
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
