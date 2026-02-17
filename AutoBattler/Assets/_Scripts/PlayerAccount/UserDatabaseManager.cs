using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Unity.VisualScripting.Dependencies.Sqlite;

/// <summary>
/// Comprehensive SQLite database manager for all user and game data.
/// Handles user authentication, player progression, inventory, and equipment.
/// This replaces both JSON files and simulates future remote database architecture.
/// </summary>
public class UserDatabaseManager : IDisposable
{
    private SQLiteConnection database;
    private string databasePath;
    private const string DATABASE_NAME = "autobattler.db";
    
    /// <summary>
    /// Initialize the database and create all tables
    /// </summary>
    public void Initialize()
    {
        databasePath = Path.Combine(Application.persistentDataPath, DATABASE_NAME);
        Debug.Log($"[UserDatabaseManager] Database path: {databasePath}");
        
        try
        {
            // Create the SQLite database connection
            database = new SQLiteConnection(databasePath);
            CreateAllTables();
            
            Debug.Log("[UserDatabaseManager] SQLite database initialized successfully with all tables");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to initialize SQLite database: {ex.Message}");
            throw;
        }
    }
    
    /// <summary>
    /// Create all database tables
    /// </summary>
    private void CreateAllTables()
    {
        try
        {
            // User accounts table
            database.CreateTable<UserAccountRow>();
            
            // Player data table
            database.CreateTable<PlayerDataRow>();
            
            // Inventory items table
            database.CreateTable<PlayerInventoryRow>();
            
            // Equipped items table
            database.CreateTable<PlayerEquipmentRow>();
            
            Debug.Log("[UserDatabaseManager] All database tables created/verified");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to create tables: {ex.Message}");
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
            EnsureInitialized();
            
            var query = "SELECT COUNT(*) FROM UserAccountRow WHERE username = ?";
            var result = database.ExecuteScalar<int>(query, username);
            
            return result > 0;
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
            EnsureInitialized();
            
            if (UserExists(username))
            {
                Debug.LogWarning($"[UserDatabaseManager] User already exists: {username}");
                return -1;
            }
            
            // Begin transaction for creating user and initial player data
            database.BeginTransaction();
            try
            {
                // Generate user ID
                int userId = GenerateUserId();
                
                // Hash the password
                string passwordHash = HashPassword(password);
                
                // Create user record
                var userRow = new UserAccountRow
                {
                    userId = userId,
                    username = username,
                    passwordHash = passwordHash,
                    createdDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    lastLoginDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
                };
                
                // Insert user account
                database.Insert(userRow);
                
                // Create initial player data
                var playerDataRow = new PlayerDataRow
                {
                    userId = userId,
                    playerName = username,
                    selectedClassId = "",
                    createdDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    lastUpdated = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
                };
                
                // Insert initial player data
                database.Insert(playerDataRow);
                
                database.Commit();
                
                Debug.Log($"[UserDatabaseManager] Created user: {username} with ID: {userId}");
                return userId;
            }
            catch
            {
                database.Rollback();
                throw;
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
            EnsureInitialized();
            
            var query = "SELECT * FROM UserAccountRow WHERE username = ?";
            var userRow = database.Query<UserAccountRow>(query, username).FirstOrDefault();
            
            if (userRow == null)
            {
                Debug.Log($"[UserDatabaseManager] User not found: {username}");
                return -1;
            }
            
            Debug.Log($"[UserDatabaseManager] Loaded user data - ID: {userRow.userId}, Username: {userRow.username}");
            
            // Verify password
            if (VerifyPassword(password, userRow.passwordHash))
            {
                // Update last login date
                userRow.lastLoginDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
                database.Update(userRow);
                
                Debug.Log($"[UserDatabaseManager] User validated: {username} with ID: {userRow.userId}");
                return userRow.userId;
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
            EnsureInitialized();
            
            var query = "SELECT * FROM UserAccountRow WHERE username = ?";
            var userRow = database.Query<UserAccountRow>(query, username).FirstOrDefault();
            
            if (userRow == null)
                return null;
                
            return userRow.ToUserAccountData();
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
            EnsureInitialized();
            
            var userQuery = "SELECT userId FROM UserAccountRow WHERE username = ?";
            var userId = database.ExecuteScalar<int>(userQuery, username);
            
            if (userId <= 0)
                return false;
            
            // Delete all user data in transaction
            database.BeginTransaction();
            try
            {
                // Delete inventory items
                database.Execute("DELETE FROM PlayerInventoryRow WHERE userId = ?", userId);
                
                // Delete equipment
                database.Execute("DELETE FROM PlayerEquipmentRow WHERE userId = ?", userId);
                
                // Delete player data
                database.Execute("DELETE FROM PlayerDataRow WHERE userId = ?", userId);
                
                // Delete user account
                database.Execute("DELETE FROM UserAccountRow WHERE userId = ?", userId);
                
                database.Commit();
                
                Debug.Log($"[UserDatabaseManager] Deleted user and all data: {username}");
                return true;
            }
            catch
            {
                database.Rollback();
                throw;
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
            EnsureInitialized();
            
            var query = "SELECT username FROM UserAccountRow ORDER BY username";
            var userRows = database.Query<UserAccountRow>(query);
            var usernames = userRows.Select(row => row.username).ToArray();
            
            return usernames;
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
            EnsureInitialized();
            
            var query = "SELECT COUNT(*) FROM UserAccountRow";
            return database.ExecuteScalar<int>(query);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to get user count: {ex.Message}");
            return 0;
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
            EnsureInitialized();
            
            // Get basic player data
            var playerQuery = "SELECT * FROM PlayerDataRow WHERE userId = ?";
            var playerRow = database.Query<PlayerDataRow>(playerQuery, userId).FirstOrDefault();
            
            if (playerRow == null)
            {
                Debug.LogWarning($"[UserDatabaseManager] No player data found for userId: {userId}");
                return null;
            }
            
            // Get inventory items
            var inventoryQuery = "SELECT itemId FROM PlayerInventoryRow WHERE userId = ?";
            var inventoryRows = database.Query<PlayerInventoryRow>(inventoryQuery, userId);
            var inventoryItems = inventoryRows.Select(row => row.itemId).ToArray();
            
            // Get equipped items
            var equipmentQuery = "SELECT slotType, itemId FROM PlayerEquipmentRow WHERE userId = ?";
            var equipmentRows = database.Query<PlayerEquipmentRow>(equipmentQuery, userId);
            var equippedItems = equipmentRows.Select(row => $"{row.slotType}:{row.itemId}").ToArray();
            
            // Create PlayerData object
            var playerData = new PlayerData
            {
                playerName = playerRow.playerName,
                selectedClassId = playerRow.selectedClassId,
                ownedItems = inventoryItems,
                equippedItems = equippedItems
            };
            
            Debug.Log($"[UserDatabaseManager] Loaded player data for userId {userId}: {playerData.ToString()}");
            return playerData;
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
            EnsureInitialized();
            
            if (playerData == null)
            {
                Debug.LogWarning("[UserDatabaseManager] Cannot save null player data");
                return false;
            }
            
            database.BeginTransaction();
            try
            {
                // Update player data
                var updatePlayerQuery = @"
                    UPDATE PlayerDataRow 
                    SET playerName = ?, selectedClassId = ?, lastUpdated = ? 
                    WHERE userId = ?";
                
                database.Execute(updatePlayerQuery, 
                    playerData.playerName, 
                    playerData.selectedClassId ?? "", 
                    DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"), 
                    userId);
                
                // Clear existing inventory
                database.Execute("DELETE FROM PlayerInventoryRow WHERE userId = ?", userId);
                
                // Insert new inventory items
                if (playerData.ownedItems != null && playerData.ownedItems.Length > 0)
                {
                    foreach (string itemId in playerData.ownedItems)
                    {
                        var inventoryRow = new PlayerInventoryRow
                        {
                            userId = userId,
                            itemId = itemId
                        };
                        database.Insert(inventoryRow);
                    }
                }
                
                // Clear existing equipment
                database.Execute("DELETE FROM PlayerEquipmentRow WHERE userId = ?", userId);
                
                // Insert new equipment
                if (playerData.equippedItems != null && playerData.equippedItems.Length > 0)
                {
                    foreach (string equipmentEntry in playerData.equippedItems)
                    {
                        if (string.IsNullOrEmpty(equipmentEntry)) continue;
                        
                        string[] parts = equipmentEntry.Split(':');
                        if (parts.Length == 2)
                        {
                            var equipmentRow = new PlayerEquipmentRow
                            {
                                userId = userId,
                                slotType = parts[0],
                                itemId = parts[1]
                            };
                            database.Insert(equipmentRow);
                        }
                    }
                }
                
                database.Commit();
                
                Debug.Log($"[UserDatabaseManager] Successfully saved player data for userId {userId}");
                return true;
            }
            catch
            {
                database.Rollback();
                throw;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to save player data for userId {userId}: {ex.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// Create player data with initial equipment and inventory (for Player Creation Tool)
    /// </summary>
    public bool CreatePlayerDataWithItems(int userId, string playerName, string selectedClass, string[] ownedItems, string[] equippedItems)
    {
        try
        {
            EnsureInitialized();
            
            var playerData = new PlayerData
            {
                playerName = playerName,
                selectedClassId = selectedClass ?? "",
                ownedItems = ownedItems ?? new string[0],
                equippedItems = equippedItems ?? new string[0]
            };
            
            // First update the player data table
            var updatePlayerQuery = @"
                UPDATE PlayerDataRow 
                SET playerName = ?, selectedClassId = ?, lastUpdated = ? 
                WHERE userId = ?";
            
            database.Execute(updatePlayerQuery, 
                playerData.playerName, 
                playerData.selectedClassId, 
                DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"), 
                userId);
            
            // Then save the complete data
            return SavePlayerData(userId, playerData);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserDatabaseManager] Failed to create player data with items for userId {userId}: {ex.Message}");
            return false;
        }
    }
    
    #endregion
    
    #region Helper Methods
    
    /// <summary>
    /// Ensure the database is initialized
    /// </summary>
    private void EnsureInitialized()
    {
        if (database == null)
        {
            Initialize();
        }
    }
    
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
        
        // Check for uniqueness in database
        while (IsUserIdExists(userId))
        {
            userId = Math.Abs((timeString + UnityEngine.Random.Range(1000, 9999)).GetHashCode());
            if (userId == 0) userId = 1;
        }
        
        Debug.Log($"[UserDatabaseManager] Generated unique user ID: {userId}");
        return userId;
    }
    
    /// <summary>
    /// Check if a user ID already exists
    /// </summary>
    private bool IsUserIdExists(int userId)
    {
        try
        {
            var query = "SELECT COUNT(*) FROM UserAccountRow WHERE userId = ?";
            var result = database.ExecuteScalar<int>(query, userId);
            return result > 0;
        }
        catch
        {
            return false;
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
    
    #endregion
    
    #region IDisposable Implementation
    
    /// <summary>
    /// Dispose of database resources
    /// </summary>
    public void Dispose()
    {
        if (database != null)
        {
            database.Close();
            database = null;
            Debug.Log("[UserDatabaseManager] Database connection closed");
        }
    }
    
    #endregion
}

#region Database Table Structures

/// <summary>
/// User accounts table
/// </summary>
public class UserAccountRow
{
    [PrimaryKey, AutoIncrement]
    public int id { get; set; }
    
    [Unique]
    public int userId { get; set; }
    
    [Unique]
    public string username { get; set; }
    
    public string passwordHash { get; set; }
    
    public string createdDate { get; set; }
    
    public string lastLoginDate { get; set; }
    
    public UserAccountData ToUserAccountData()
    {
        return new UserAccountData
        {
            userId = this.userId,
            username = this.username,
            passwordHash = this.passwordHash,
            createdDate = this.createdDate,
            lastLoginDate = this.lastLoginDate
        };
    }
}

/// <summary>
/// Player data table
/// </summary>
public class PlayerDataRow
{
    [PrimaryKey, AutoIncrement]
    public int id { get; set; }
    
    public int userId { get; set; }
    
    public string playerName { get; set; }
    
    public string selectedClassId { get; set; }
    
    public string createdDate { get; set; }
    
    public string lastUpdated { get; set; }
}

/// <summary>
/// Player inventory table
/// </summary>
public class PlayerInventoryRow
{
    [PrimaryKey, AutoIncrement]
    public int id { get; set; }
    
    public int userId { get; set; }
    
    public string itemId { get; set; }
}

/// <summary>
/// Player equipment table
/// </summary>
public class PlayerEquipmentRow
{
    [PrimaryKey, AutoIncrement]
    public int id { get; set; }
    
    public int userId { get; set; }
    
    public string slotType { get; set; }
    
    public string itemId { get; set; }
}

#endregion

/// <summary>
/// Backward compatibility data structure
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