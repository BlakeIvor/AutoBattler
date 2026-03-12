using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using System.IO;

/// <summary>
/// Unity Editor tool for developers to create test user accounts with predefined equipment and inventory items.
/// Cannot edit existing accounts - only creates new ones for testing purposes.
/// </summary>
public class PlayerCreationTool : EditorWindow
{
    #region Constants
    private const string WINDOW_TITLE = "Player Creation Tool";
    private const string DEFAULT_DATABASE_PATH = "Assets/Data/ItemDatabase.asset";
    #endregion
    
    #region UI State Variables
    private Vector2 scrollPosition;
    private string newUsername = "";
    private string newPassword = "";
    private string confirmPassword = "";
    private string selectedClass = "";
    
    // Item selection state
    private ItemDatabase itemDatabase;
    private List<ItemData> availableItems = new List<ItemData>();
    private Dictionary<ItemTypes, List<ItemData>> itemsByType = new Dictionary<ItemTypes, List<ItemData>>();
    
    // Equipment selections
    private ItemData selectedHelmet = null;
    private ItemData selectedArmor = null;
    private ItemData selectedBoots = null;
    private ItemData selectedPrimary = null;
    private ItemData selectedSecondary = null;
    
    // Inventory selections
    private List<ItemData> inventoryItems = new List<ItemData>();
    private int selectedInventoryIndex = -1;
    
    // UI State
    private bool showEquipmentSection = true;
    private bool showInventorySection = true;
    private bool showExistingAccounts = false;
    
    // Status
    private string statusMessage = "";
    private MessageType statusType = MessageType.Info;
    #endregion
    
    #region Unity Editor Window Methods
    [MenuItem("Tools/Player Creation Tool")]
    public static void ShowWindow()
    {
        PlayerCreationTool window = GetWindow<PlayerCreationTool>();
        window.titleContent = new GUIContent(WINDOW_TITLE);
        window.minSize = new Vector2(600, 800);
        window.Show();
    }
    
    private void OnEnable()
    {
        LoadItemDatabase();
        RefreshItemLists();
        ClearForm();
    }
    
    private void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        
        DrawHeader();
        DrawDatabaseSection();
        DrawAccountCreationSection();
        DrawEquipmentSection();
        DrawInventorySection();
        DrawActionButtons();
        DrawStatusSection();
        DrawExistingAccountsSection();
        
        EditorGUILayout.EndScrollView();
    }
    #endregion
    
    #region UI Drawing Methods
    private void DrawHeader()
    {
        GUILayout.Space(10);
        EditorGUILayout.LabelField(WINDOW_TITLE, EditorStyles.largeLabel);
        EditorGUILayout.LabelField("Create test accounts with predefined equipment and inventory", EditorStyles.helpBox);
        GUILayout.Space(10);
    }
    
    private void DrawDatabaseSection()
    {
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("Item Database", EditorStyles.boldLabel);
        
        ItemDatabase newDatabase = (ItemDatabase)EditorGUILayout.ObjectField("Item Database", itemDatabase, typeof(ItemDatabase), false);
        if (newDatabase != itemDatabase)
        {
            itemDatabase = newDatabase;
            RefreshItemLists();
        }
        
        if (itemDatabase == null)
        {
            EditorGUILayout.HelpBox("No Item Database assigned! Please assign one to select items.", MessageType.Warning);
            if (GUILayout.Button("Try Auto-Find Database"))
            {
                LoadItemDatabase();
                RefreshItemLists();
            }
        }
        else
        {
            EditorGUILayout.LabelField($"Items Available: {availableItems.Count}");
        }
        
        EditorGUILayout.EndVertical();
        GUILayout.Space(5);
    }
    
    private void DrawAccountCreationSection()
    {
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("Account Information", EditorStyles.boldLabel);
        
        newUsername = EditorGUILayout.TextField("Username", newUsername);
        newPassword = EditorGUILayout.PasswordField("Password", newPassword);
        confirmPassword = EditorGUILayout.PasswordField("Confirm Password", confirmPassword);
        selectedClass = EditorGUILayout.TextField("Starting Class (Optional)", selectedClass);
        
        // Validation feedback
        if (!string.IsNullOrEmpty(newUsername))
        {
            if (newUsername.Length < 3)
            {
                EditorGUILayout.HelpBox("Username must be at least 3 characters long", MessageType.Warning);
            }
            else if (DoesUserExist(newUsername))
            {
                EditorGUILayout.HelpBox("Username already exists! This tool cannot edit existing accounts.", MessageType.Error);
            }
            else
            {
                EditorGUILayout.HelpBox("Username is available", MessageType.Info);
            }
        }
        
        if (!string.IsNullOrEmpty(newPassword) && newPassword.Length < 4)
        {
            EditorGUILayout.HelpBox("Password must be at least 4 characters long", MessageType.Warning);
        }
        
        if (!string.IsNullOrEmpty(confirmPassword) && newPassword != confirmPassword)
        {
            EditorGUILayout.HelpBox("Passwords do not match", MessageType.Error);
        }
        
        EditorGUILayout.EndVertical();
        GUILayout.Space(5);
    }
    
    private void DrawEquipmentSection()
    {
        EditorGUILayout.BeginVertical("box");
        showEquipmentSection = EditorGUILayout.Foldout(showEquipmentSection, "Starting Equipment", true, EditorStyles.foldoutHeader);
        
        if (showEquipmentSection && itemDatabase != null)
        {
            DrawEquipmentSlot("Helmet", ItemTypes.Helmet, ref selectedHelmet);
            DrawEquipmentSlot("Armor", ItemTypes.Armor, ref selectedArmor);
            DrawEquipmentSlot("Boots", ItemTypes.Boots, ref selectedBoots);
            DrawEquipmentSlot("Primary Weapon", ItemTypes.Primary, ref selectedPrimary);
            DrawEquipmentSlot("Secondary Weapon", ItemTypes.Secondary, ref selectedSecondary);
            
            GUILayout.Space(5);
            if (GUILayout.Button("Clear All Equipment"))
            {
                ClearAllEquipment();
            }
        }
        else if (showEquipmentSection && itemDatabase == null)
        {
            EditorGUILayout.HelpBox("Assign an Item Database to select equipment", MessageType.Info);
        }
        
        EditorGUILayout.EndVertical();
        GUILayout.Space(5);
    }
    
    private void DrawEquipmentSlot(string slotName, ItemTypes itemType, ref ItemData selectedItem)
    {
        EditorGUILayout.BeginHorizontal();
        
        EditorGUILayout.LabelField(slotName, GUILayout.Width(120));
        
        // Create dropdown options
        List<ItemData> suitableItems = GetItemsOfType(itemType);
        string[] options = new string[suitableItems.Count + 1];
        options[0] = "None";
        for (int i = 0; i < suitableItems.Count; i++)
        {
            options[i + 1] = $"{suitableItems[i].displayName} ({suitableItems[i].itemID})";
        }
        
        // Get current selection index
        int currentIndex = 0;
        if (selectedItem != null)
        {
            for (int i = 0; i < suitableItems.Count; i++)
            {
                if (suitableItems[i] == selectedItem)
                {
                    currentIndex = i + 1;
                    break;
                }
            }
        }
        
        // Draw dropdown
        int newIndex = EditorGUILayout.Popup(currentIndex, options);
        
        // Update selection
        if (newIndex == 0)
        {
            selectedItem = null;
        }
        else if (newIndex > 0 && newIndex <= suitableItems.Count)
        {
            selectedItem = suitableItems[newIndex - 1];
        }
        
        EditorGUILayout.EndHorizontal();
        
        // Show item details if selected
        if (selectedItem != null)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField($"Effect Value: {selectedItem.effectValue}, Cooldown: {selectedItem.cooldown}");
            EditorGUI.indentLevel--;
        }
    }
    
    private void DrawInventorySection()
    {
        EditorGUILayout.BeginVertical("box");
        showInventorySection = EditorGUILayout.Foldout(showInventorySection, "Starting Inventory", true, EditorStyles.foldoutHeader);
        
        if (showInventorySection && itemDatabase != null)
        {
            EditorGUILayout.LabelField($"Inventory Items: {inventoryItems.Count}");
            
            // Add item to inventory
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Add Item:", GUILayout.Width(80));
            
            // Create dropdown for all items
            string[] allItemOptions = new string[availableItems.Count + 1];
            allItemOptions[0] = "Select Item...";
            for (int i = 0; i < availableItems.Count; i++)
            {
                allItemOptions[i + 1] = $"{availableItems[i].displayName} ({availableItems[i].itemID})";
            }
            
            selectedInventoryIndex = EditorGUILayout.Popup(selectedInventoryIndex, allItemOptions);
            
            if (GUILayout.Button("Add", GUILayout.Width(50)))
            {
                if (selectedInventoryIndex > 0 && selectedInventoryIndex <= availableItems.Count)
                {
                    ItemData itemToAdd = availableItems[selectedInventoryIndex - 1];
                    if (!inventoryItems.Contains(itemToAdd))
                    {
                        inventoryItems.Add(itemToAdd);
                        selectedInventoryIndex = 0; // Reset selection
                    }
                }
            }
            
            EditorGUILayout.EndHorizontal();
            
            // Display current inventory items
            if (inventoryItems.Count > 0)
            {
                EditorGUILayout.LabelField("Current Inventory:", EditorStyles.boldLabel);
                for (int i = 0; i < inventoryItems.Count; i++)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"• {inventoryItems[i].displayName} ({inventoryItems[i].itemType})");
                    if (GUILayout.Button("Remove", GUILayout.Width(60)))
                    {
                        inventoryItems.RemoveAt(i);
                        break; // Exit loop to avoid index issues
                    }
                    EditorGUILayout.EndHorizontal();
                }
                
                GUILayout.Space(5);
                if (GUILayout.Button("Clear All Inventory"))
                {
                    inventoryItems.Clear();
                }
            }
        }
        else if (showInventorySection && itemDatabase == null)
        {
            EditorGUILayout.HelpBox("Assign an Item Database to select inventory items", MessageType.Info);
        }
        
        EditorGUILayout.EndVertical();
        GUILayout.Space(5);
    }
    
    private void DrawActionButtons()
    {
        EditorGUILayout.BeginVertical("box");
        
        GUILayout.Space(5);
        
        // Create Account button
        GUI.enabled = CanCreateAccount();
        if (GUILayout.Button("Create Test Account", GUILayout.Height(30)))
        {
            CreateTestAccount();
        }
        GUI.enabled = true;
        
        GUILayout.Space(5);
        
        // Utility buttons
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Clear Form"))
        {
            ClearForm();
        }
        if (GUILayout.Button("Refresh Database"))
        {
            RefreshItemLists();
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.EndVertical();
        GUILayout.Space(5);
    }
    
    private void DrawStatusSection()
    {
        if (!string.IsNullOrEmpty(statusMessage))
        {
            EditorGUILayout.HelpBox(statusMessage, statusType);
            GUILayout.Space(5);
        }
    }
    
    private void DrawExistingAccountsSection()
    {
        EditorGUILayout.BeginVertical("box");
        showExistingAccounts = EditorGUILayout.Foldout(showExistingAccounts, "Existing Test Accounts", true, EditorStyles.foldoutHeader);
        
        if (showExistingAccounts)
        {
            using (var dbManager = new UserDatabaseManager())
            {
                dbManager.Initialize();
                string[] existingUsers = dbManager.GetAllUsernames();
                int userCount = dbManager.GetUserCount();
                
                if (existingUsers.Length > 0)
                {
                    EditorGUILayout.LabelField($"Found {userCount} existing accounts:");
                    foreach (string username in existingUsers)
                    {
                        EditorGUILayout.LabelField($"• {username}");
                    }
                }
                else
                {
                    EditorGUILayout.LabelField("No existing accounts found.");
                }
            }
            
            GUILayout.Space(5);
            EditorGUILayout.HelpBox("This tool cannot edit existing accounts. Only new accounts can be created.", MessageType.Info);
        }
        
        EditorGUILayout.EndVertical();
    }
    #endregion
    
    #region Helper Methods
    private void LoadItemDatabase()
    {
        itemDatabase = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DEFAULT_DATABASE_PATH);
        
        if (itemDatabase == null)
        {
            // Try to find any ItemDatabase in the project
            string[] guids = AssetDatabase.FindAssets("t:ItemDatabase");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                itemDatabase = AssetDatabase.LoadAssetAtPath<ItemDatabase>(path);
                UpdateStatus($"Found ItemDatabase at {path}", MessageType.Info);
            }
            else
            {
                UpdateStatus("No ItemDatabase found in project", MessageType.Warning);
            }
        }
    }
    
    private void RefreshItemLists()
    {
        availableItems.Clear();
        itemsByType.Clear();
        
        if (itemDatabase == null) return;
        
        // Initialize the database to ensure lookup is ready
        itemDatabase.Initialize();
        
        // Copy items from database
        availableItems.AddRange(itemDatabase.items.Where(item => item != null));
        
        // Group items by type
        foreach (ItemTypes type in System.Enum.GetValues(typeof(ItemTypes)))
        {
            itemsByType[type] = availableItems.Where(item => item.itemType == type).ToList();
        }
        
        UpdateStatus($"Loaded {availableItems.Count} items from database", MessageType.Info);
    }
    
    private List<ItemData> GetItemsOfType(ItemTypes itemType)
    {
        return itemsByType.ContainsKey(itemType) ? itemsByType[itemType] : new List<ItemData>();
    }
    
    private bool DoesUserExist(string username)
    {
        try
        {
            using (var dbManager = new UserDatabaseManager())
            {
                dbManager.Initialize();
                return dbManager.UserExists(username);
            }
        }
        catch
        {
            return false;
        }
    }
    
    private bool CanCreateAccount()
    {
        return !string.IsNullOrEmpty(newUsername) && 
               newUsername.Length >= 3 && 
               !string.IsNullOrEmpty(newPassword) && 
               newPassword.Length >= 4 && 
               newPassword == confirmPassword && 
               !DoesUserExist(newUsername);
    }
    
    private void ClearForm()
    {
        newUsername = "";
        newPassword = "";
        confirmPassword = "";
        selectedClass = "";
        ClearAllEquipment();
        inventoryItems.Clear();
        selectedInventoryIndex = 0;
        statusMessage = "";
    }
    
    private void ClearAllEquipment()
    {
        selectedHelmet = null;
        selectedArmor = null;
        selectedBoots = null;
        selectedPrimary = null;
        selectedSecondary = null;
    }
    
    private void UpdateStatus(string message, MessageType type)
    {
        statusMessage = message;
        statusType = type;
        Repaint();
    }
    
    private int GetEquippedItemsCount()
    {
        int count = 0;
        if (selectedHelmet != null) count++;
        if (selectedArmor != null) count++;
        if (selectedBoots != null) count++;
        if (selectedPrimary != null) count++;
        if (selectedSecondary != null) count++;
        return count;
    }
    #endregion
    
    #region Account Creation
    private void CreateTestAccount()
    {
        try
        {
            UpdateStatus("Creating test account...", MessageType.Info);
            
            // Step 1: Create user account with all data
            using (var dbManager = new UserDatabaseManager())
            {
                dbManager.Initialize();
                
                int userId = dbManager.CreateUser(newUsername, newPassword);
                if (userId <= 0)
                {
                    UpdateStatus("Failed to create user account", MessageType.Error);
                    return;
                }
                
                // Step 2: Create equipped items array
                List<string> equippedItemsList = new List<string>();
                if (selectedHelmet != null) equippedItemsList.Add($"Helmet:{selectedHelmet.itemID}");
                if (selectedArmor != null) equippedItemsList.Add($"Armor:{selectedArmor.itemID}");
                if (selectedBoots != null) equippedItemsList.Add($"Boots:{selectedBoots.itemID}");
                if (selectedPrimary != null) equippedItemsList.Add($"Primary:{selectedPrimary.itemID}");
                if (selectedSecondary != null) equippedItemsList.Add($"Secondary:{selectedSecondary.itemID}");
                
                // Step 3: Create inventory items array
                string[] ownedItemsList = inventoryItems.Select(item => item.itemID).ToArray();
                
                // Step 4: Save complete player data to database
                bool success = dbManager.CreatePlayerDataWithItems(
                    userId, 
                    newUsername, 
                    selectedClass, 
                    ownedItemsList, 
                    equippedItemsList.ToArray()
                );
                
                if (success)
                {
                    UpdateStatus($"Successfully created test account '{newUsername}' with {GetEquippedItemsCount()} equipped items and {inventoryItems.Count} inventory items", MessageType.Info);
                    
                    // Clear form after successful creation
                    ClearForm();
                }
                else
                {
                    UpdateStatus("Failed to save player data to database", MessageType.Error);
                }
            }
        }
        catch (System.Exception ex)
        {
            UpdateStatus($"Error creating account: {ex.Message}", MessageType.Error);
            Debug.LogError($"[PlayerCreationTool] Error creating account: {ex}");
        }
    }
    #endregion
}
