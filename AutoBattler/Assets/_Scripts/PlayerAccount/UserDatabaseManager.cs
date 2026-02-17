using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// Manages user accounts using SQLite database for offline authentication.
/// Handles user creation, validation, password hashing, and database operations.
/// </summary>
public class UserDatabaseManager
{
    private string databasePath;
    private const string DATABASE_NAME = "users.db";
    
    /// <summary>
    /// Initialize the database and create tables if needed
    /// </summary>
    public void Initialize()
    {
        databasePath = Path.Combine(Application.persistentDataPath, DATABASE_NAME);
        Debug.Log($"[UserDatabaseManager] Database path: {databasePath}");
        
        CreateDatabaseIfNeeded();
    }
    
    /// <summary>
    /// Create the database and user table if they don't exist
    /// </summary>
    private void CreateDatabaseIfNeeded()
    {
        try
        {
            if (!File.Exists(databasePath))
            {
                Debug.Log("[UserDatabaseManager] Creating new user database");
            }
            
            // Use Unity's built-in SQLite through System.Data namespace
            // For a more robust implementation, we'll use simple JSON file storage for now
            // as Unity's SQLite access can be platform-dependent
            
            // For now, we'll use a simple approach with JSON files
            // This can be upgraded to actual SQLite when needed
            
            Debug.Log("[UserDatabaseManager] Database initialization complete");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to initialize database: {ex.Message}");
            throw;
        }
    }
    
    /// <summary>
    /// Check if a user exists
    /// </summary>
    public bool UserExists(string username)
    {
        string userFile = GetUserFilePath(username);
        return File.Exists(userFile);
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
            
            // Generate user ID (safer approach to avoid integer overflow)
            int userId = GenerateUserId();
            
            // Hash the password
            string passwordHash = HashPassword(password);
            
            // Create user data
            UserAccountData userData = new UserAccountData
            {
                userId = userId,
                username = username,
                passwordHash = passwordHash,
                createdDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                lastLoginDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
            };
            
            // Save to file
            string userFile = GetUserFilePath(username);
            string json = JsonUtility.ToJson(userData, true);
            File.WriteAllText(userFile, json);
            
            Debug.Log($"[UserDatabaseManager] Created user: {username} with ID: {userId}");
            return userId;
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
            if (!UserExists(username))
            {
                Debug.Log($"[UserDatabaseManager] User not found: {username}");
                return -1;
            }
            
            string userFile = GetUserFilePath(username);
            string json = File.ReadAllText(userFile);
            UserAccountData userData = JsonUtility.FromJson<UserAccountData>(json);
            
            Debug.Log($"[UserDatabaseManager] Loaded user data - ID: {userData.userId}, Username: {userData.username}");
            
            // Fix negative user ID if needed (legacy fix for integer overflow issue)
            if (userData.userId <= 0)
            {
                Debug.Log($"[UserDatabaseManager] Fixing negative user ID: {userData.userId}");
                userData.userId = GenerateUserId();
                File.WriteAllText(userFile, JsonUtility.ToJson(userData, true));
                Debug.Log($"[UserDatabaseManager] Fixed user ID to: {userData.userId}");
            }
            
            // Verify password
            if (VerifyPassword(password, userData.passwordHash))
            {
                // Update last login date
                userData.lastLoginDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
                File.WriteAllText(userFile, JsonUtility.ToJson(userData, true));
                
                Debug.Log($"[UserDatabaseManager] User validated: {username} with ID: {userData.userId} (ID > 0: {userData.userId > 0})");
                return userData.userId;
            }
            else
            {
                Debug.Log($"[UserDatabaseManager] Invalid password for user: {username}");
                return -1;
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
            if (!UserExists(username))
                return null;
                
            string userFile = GetUserFilePath(username);
            string json = File.ReadAllText(userFile);
            return JsonUtility.FromJson<UserAccountData>(json);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to get user data for {username}: {ex.Message}");
            return null;
        }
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
    
    /// <summary>
    /// Get the file path for a user's account data
    /// </summary>
    private string GetUserFilePath(string username)
    {
        string safeUsername = username.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
        return Path.Combine(Application.persistentDataPath, $"user_{safeUsername}.json");
    }
    
    /// <summary>
    /// Fix existing users with negative IDs (caused by integer overflow)
    /// </summary>
    public bool FixUserWithNegativeId(string username)
    {
        try
        {
            if (!UserExists(username))
                return false;
                
            string userFile = GetUserFilePath(username);
            string json = File.ReadAllText(userFile);
            UserAccountData userData = JsonUtility.FromJson<UserAccountData>(json);
            
            if (userData.userId <= 0)
            {
                Debug.Log($"[UserDatabaseManager] Fixing user {username} with negative ID: {userData.userId}");
                
                // Generate new positive user ID
                userData.userId = GenerateUserId();
                
                // Save updated data
                File.WriteAllText(userFile, JsonUtility.ToJson(userData, true));
                
                Debug.Log($"[UserDatabaseManager] Fixed user {username} with new ID: {userData.userId}");
                return true;
            }
            
            return false; // User didn't need fixing
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to fix user {username}: {ex.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// Delete a user account (for administrative purposes)
    /// </summary>
    public bool DeleteUser(string username)
    {
        try
        {
            if (!UserExists(username))
                return false;
                
            string userFile = GetUserFilePath(username);
            File.Delete(userFile);
            
            // Also delete user's player data
            string playerDataFile = Path.Combine(Application.persistentDataPath, $"playerdata_{username}.json");
            if (File.Exists(playerDataFile))
            {
                File.Delete(playerDataFile);
            }
            
            Debug.Log($"[UserDatabaseManager] Deleted user: {username}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to delete user {username}: {ex.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// Get list of all usernames (for administrative purposes)
    /// </summary>
    public string[] GetAllUsernames()
    {
        try
        {
            string[] userFiles = Directory.GetFiles(Application.persistentDataPath, "user_*.json");
            string[] usernames = new string[userFiles.Length];
            
            for (int i = 0; i < userFiles.Length; i++)
            {
                string filename = Path.GetFileNameWithoutExtension(userFiles[i]);
                // Remove "user_" prefix
                usernames[i] = filename.Substring(5).Replace("_", " ");
            }
            
            return usernames;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to get usernames: {ex.Message}");
            return new string[0];
        }
    }
    
    /// <summary>
    /// Generate a unique user ID without integer overflow
    /// </summary>
    private int GenerateUserId()
    {
        // Use a safer approach: hash code of current time + randomness
        var now = DateTime.UtcNow;
        var timeString = now.ToString("yyyyMMddHHmmssfff"); // Year to millisecond
        var random = UnityEngine.Random.Range(1000, 9999); // Add randomness
        var combinedString = timeString + random.ToString();
        var hash = combinedString.GetHashCode();
        
        // Ensure positive number and avoid 0
        var userId = Math.Abs(hash);
        if (userId == 0) userId = 1;
        
        Debug.Log($"[UserDatabaseManager] Generated user ID: {userId} from time {timeString} + random {random}");
        return userId;
    }
}

/// <summary>
/// Data structure for user account information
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