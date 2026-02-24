using UnityEngine;
using UnityEditor;
using UnityEngine.U2D.Animation;
using System.Collections.Generic;
using System.IO;
using AutoBattlerCombat;

public class ItemCreationTool : EditorWindow
{
    #region Fields
    private ItemData selectedItem;
    private ItemDatabase itemDatabase;
    private SpriteLibraryAsset spriteLibrary;
    
    // Item creation/editing fields
    private string itemID = "";
    private string displayName = "";
    private ItemTypes itemType = ItemTypes.Primary;
    private Sprite itemIcon;
    private string description = "";
    private int effectValue = 10;
    private int cooldown = 1;
    private CustomWeaponEffect[] weaponEffects = new CustomWeaponEffect[0];
    
    // Enhanced sprite management for multiple categories
    private Dictionary<string, Sprite> categorySprites = new Dictionary<string, Sprite>();
    private string spriteLabel = "";
    private Vector2 spriteScrollPosition;
    
    // UI state
    private Vector2 scrollPosition;
    private bool showItemList = true;
    private bool showSpriteManagement = false;
    private string searchFilter = "";
    
    // Paths
    private const string DEFAULT_ITEM_PATH = "Assets/ScriptableObjects/Items";
    private const string DEFAULT_DATABASE_PATH = "Assets/ScriptableObjects/ItemDatabase.asset";
    private const string DEFAULT_SPRITE_LIBRARY_PATH = "Assets/SpriteLibraries/ItemSprites.spriteLib";
    
    // Category mappings based on ItemTypes
    private static readonly Dictionary<ItemTypes, List<string>> ItemTypeToCategories = new Dictionary<ItemTypes, List<string>>
    {
        { ItemTypes.Helmet, new List<string> { "Helmet" } },
        { ItemTypes.Armor, new List<string> { "Torso", "Hips", "Front-Forearm", "Rear-Forearm", "Front-Shoulder", "Rear-Shoulder", "Front-Hand", "Rear-Hand" } },
        { ItemTypes.Boots, new List<string> { "Front-Thigh", "Rear-Thigh", "Front-Calve", "Rear-Calve", "Front-Foot", "Rear-Foot" } },
        { ItemTypes.Primary, new List<string> { "PrimaryWeapon" } },
        { ItemTypes.Secondary, new List<string> { "SecondaryWeapon" } }
    };
    #endregion

    #region Window Setup
    [MenuItem("Tools/Item Creation Tool")]
    public static void ShowWindow()
    {
        var window = GetWindow<ItemCreationTool>("Item Creation Tool");
        window.minSize = new Vector2(600, 500);
        window.Show();
    }

    private void OnEnable()
    {
        LoadItemDatabase();
        LoadSpriteLibrary();
    }
    #endregion

    #region GUI
    private void OnGUI()
    {
        EditorGUILayout.BeginHorizontal();
        
        // Left panel - Item list and management
        DrawItemListPanel();
        
        // Vertical separator
        GUILayout.Box("", GUILayout.Width(2), GUILayout.ExpandHeight(true));
        
        // Right panel - Item editor
        DrawItemEditorPanel();
        
        EditorGUILayout.EndHorizontal();
    }

    private void DrawItemListPanel()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(250));
        
        GUILayout.Label("Item Management", EditorStyles.boldLabel);
        
        // Database reference
        EditorGUI.BeginChangeCheck();
        itemDatabase = (ItemDatabase)EditorGUILayout.ObjectField("Item Database", itemDatabase, typeof(ItemDatabase), false);
        if (EditorGUI.EndChangeCheck())
        {
            if (itemDatabase != null)
                EditorUtility.SetDirty(itemDatabase);
        }
        
        // Create database if none exists
        if (itemDatabase == null)
        {
            EditorGUILayout.HelpBox("No Item Database found. Create one first.", MessageType.Warning);
            if (GUILayout.Button("Create Item Database"))
            {
                CreateItemDatabase();
            }
        }
        else
        {
            // Search filter
            searchFilter = EditorGUILayout.TextField("Search", searchFilter);
            
            // Item list
            EditorGUILayout.Space();
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(200));
            
            if (itemDatabase.items != null)
            {
                var filteredItems = GetFilteredItems();
                foreach (var item in filteredItems)
                {
                    if (item == null) continue;
                    
                    EditorGUILayout.BeginHorizontal();
                    
                    bool isSelected = selectedItem == item;
                    if (isSelected)
                        GUI.backgroundColor = Color.cyan;
                    
                    if (GUILayout.Button($"{item.displayName} ({item.itemType})", GUILayout.Height(25)))
                    {
                        SelectItem(item);
                    }
                    
                    GUI.backgroundColor = Color.white;
                    
                    // Delete button
                    if (GUILayout.Button("X", GUILayout.Width(20), GUILayout.Height(20)))
                    {
                        if (EditorUtility.DisplayDialog("Delete Item", 
                            $"Are you sure you want to delete '{item.displayName}'?", 
                            "Delete", "Cancel"))
                        {
                            DeleteItem(item);
                        }
                    }
                    
                    EditorGUILayout.EndHorizontal();
                }
            }
            
            EditorGUILayout.EndScrollView();
            
            // Action buttons
            EditorGUILayout.Space();
            if (GUILayout.Button("Create New Item"))
            {
                CreateNewItem();
            }
            
            if (selectedItem != null)
            {
                if (GUILayout.Button("Duplicate Item"))
                {
                    DuplicateItem(selectedItem);
                }
            }
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawItemEditorPanel()
    {
        EditorGUILayout.BeginVertical();
        
        if (selectedItem == null)
        {
            DrawNewItemCreator();
        }
        else
        {
            DrawItemEditor();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawNewItemCreator()
    {
        GUILayout.Label("Create New Item", EditorStyles.boldLabel);
        
        EditorGUILayout.Space();
        
        // Basic item info
        itemID = EditorGUILayout.TextField("Item ID", itemID);
        displayName = EditorGUILayout.TextField("Display Name", displayName);
        
        EditorGUI.BeginChangeCheck();
        itemType = (ItemTypes)EditorGUILayout.EnumPopup("Item Type", itemType);
        if (EditorGUI.EndChangeCheck())
        {
            // Clear sprite assignments when item type changes
            categorySprites.Clear();
            UpdateSpriteLabel();
        }
        
        EditorGUILayout.Space();
        
        // Icon selection - 64x64 thumbnail
        EditorGUILayout.LabelField("Item Icon");
        itemIcon = (Sprite)EditorGUILayout.ObjectField(itemIcon, typeof(Sprite), false, GUILayout.Height(64), GUILayout.Width(64));
        
        // Auto-generate fields based on display name
        if (!string.IsNullOrEmpty(displayName) && string.IsNullOrEmpty(itemID))
        {
            itemID = displayName.Replace(" ", "").ToLower();
        }
        
        EditorGUILayout.Space();
        description = EditorGUILayout.TextArea(description, GUILayout.Height(60));
        
        EditorGUILayout.Space();
        effectValue = EditorGUILayout.IntField("Effect Value", effectValue);
        cooldown = EditorGUILayout.IntField("Cooldown", cooldown);
        
        // Weapon Effects Array
        SerializedObject serializedObject = new SerializedObject(this);
        SerializedProperty weaponEffectsProperty = serializedObject.FindProperty("weaponEffects");
        if (weaponEffectsProperty == null)
        {
            // Fallback for when SerializedProperty doesn't work in Editor Window
            EditorGUILayout.LabelField("Weapon Effects", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Weapon effects can be assigned after creating the item.", MessageType.Info);
        }
        else
        {
            EditorGUILayout.PropertyField(weaponEffectsProperty, new UnityEngine.GUIContent("Weapon Effects"), true);
            serializedObject.ApplyModifiedProperties();
        }
        
        EditorGUILayout.Space();
        
        // Enhanced sprite management section
        DrawEnhancedSpriteManagementSection();
        
        EditorGUILayout.Space();
        
        // Create button
        EditorGUI.BeginDisabledGroup(string.IsNullOrEmpty(itemID) || string.IsNullOrEmpty(displayName));
        if (GUILayout.Button("Create Item", GUILayout.Height(30)))
        {
            CreateItemFromFields();
        }
        EditorGUI.EndDisabledGroup();
    }

    private void DrawItemEditor()
    {
        GUILayout.Label($"Editing: {selectedItem.displayName}", EditorStyles.boldLabel);
        
        EditorGUILayout.Space();
        
        EditorGUI.BeginChangeCheck();
        
        // Basic item info
        selectedItem.itemID = EditorGUILayout.TextField("Item ID", selectedItem.itemID);
        selectedItem.displayName = EditorGUILayout.TextField("Display Name", selectedItem.displayName);
        
        ItemTypes oldType = selectedItem.itemType;
        selectedItem.itemType = (ItemTypes)EditorGUILayout.EnumPopup("Item Type", selectedItem.itemType);
        if (oldType != selectedItem.itemType)
        {
            // Clear sprite assignments when item type changes
            categorySprites.Clear();
            UpdateSpriteLabel();
        }
        
        EditorGUILayout.Space();
        
        // Icon selection - 64x64 thumbnail
        EditorGUILayout.LabelField("Item Icon");
        selectedItem.icon = (Sprite)EditorGUILayout.ObjectField(selectedItem.icon, typeof(Sprite), false, GUILayout.Height(64), GUILayout.Width(64));
        
        EditorGUILayout.Space();
        selectedItem.description = EditorGUILayout.TextArea(selectedItem.description, GUILayout.Height(60));
        
        EditorGUILayout.Space();
        selectedItem.effectValue = EditorGUILayout.IntField("Effect Value", selectedItem.effectValue);
        selectedItem.cooldown = EditorGUILayout.IntField("Cooldown", selectedItem.cooldown);
        
        // Weapon Effects Array
        SerializedObject serializedItem = new SerializedObject(selectedItem);
        SerializedProperty weaponEffectsProperty = serializedItem.FindProperty("weaponEffects");
        if (weaponEffectsProperty != null)
        {
            EditorGUILayout.PropertyField(weaponEffectsProperty, new UnityEngine.GUIContent("Weapon Effects"), true);
            serializedItem.ApplyModifiedProperties();
        }
        else
        {
            EditorGUILayout.HelpBox("Could not find weapon effects property.", MessageType.Warning);
        }
        
        if (EditorGUI.EndChangeCheck())
        {
            EditorUtility.SetDirty(selectedItem);
        }
        
        EditorGUILayout.Space();
        
        // Enhanced sprite management section
        DrawEnhancedSpriteManagementSection();
        
        EditorGUILayout.Space();
        
        // Action buttons
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Save Changes"))
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        
        if (GUILayout.Button("Revert Changes"))
        {
            AssetDatabase.Refresh();
            SelectItem(selectedItem); // Refresh the selection
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawEnhancedSpriteManagementSection()
    {
        showSpriteManagement = EditorGUILayout.Foldout(showSpriteManagement, "Sprite Library Management");
        
        if (showSpriteManagement)
        {
            EditorGUI.indentLevel++;
            
            // Sprite library reference
            EditorGUI.BeginChangeCheck();
            spriteLibrary = (SpriteLibraryAsset)EditorGUILayout.ObjectField("Sprite Library", spriteLibrary, typeof(SpriteLibraryAsset), false);
            if (EditorGUI.EndChangeCheck())
            {
                SaveSpriteLibraryReference();
            }
            
            if (spriteLibrary == null)
            {
                EditorGUILayout.HelpBox("No Sprite Library found. Create one to manage item sprites.", MessageType.Info);
                if (GUILayout.Button("Create Sprite Library"))
                {
                    CreateSpriteLibrary();
                }
            }
            else
            {
                EditorGUILayout.Space();
                
                // Get categories for current item type
                ItemTypes currentType = selectedItem != null ? selectedItem.itemType : itemType;
                if (ItemTypeToCategories.TryGetValue(currentType, out List<string> categories))
                {
                    // Auto-generate label from item name
                    UpdateSpriteLabel();
                    
                    EditorGUILayout.LabelField($"Sprite Label: {spriteLabel}", EditorStyles.boldLabel);
                    EditorGUILayout.Space();
                    
                    // Show sprite assignment fields for each category with current library sprites
                    spriteScrollPosition = EditorGUILayout.BeginScrollView(spriteScrollPosition, GUILayout.Height(200));
                    
                    foreach (string category in categories)
                    {
                        DrawCategorySpriteRow(category);
                    }
                    
                    EditorGUILayout.EndScrollView();
                    
                    EditorGUILayout.Space();
                    
                    // Action buttons
                    EditorGUILayout.BeginHorizontal();
                    
                    // Add all sprites to sprite library
                    EditorGUI.BeginDisabledGroup(categorySprites.Count == 0 || string.IsNullOrEmpty(spriteLabel));
                    if (GUILayout.Button("Add All to Sprite Library"))
                    {
                        AddAllSpritesToLibrary();
                    }
                    EditorGUI.EndDisabledGroup();
                    
                    // Clear all sprites
                    if (GUILayout.Button("Clear All Sprites"))
                    {
                        categorySprites.Clear();
                    }
                    
                    // Load current sprites from library
                    if (GUILayout.Button("Load from Library"))
                    {
                        LoadSpritesFromLibrary();
                    }
                    
                    EditorGUILayout.EndHorizontal();
                    
                    // Auto-assign first sprite as item icon if none set
                    if (categorySprites.Count > 0)
                    {
                        var firstSprite = categorySprites.Values.GetEnumerator();
                        if (firstSprite.MoveNext() && firstSprite.Current != null)
                        {
                            bool hasIcon = (selectedItem != null && selectedItem.icon != null) || itemIcon != null;
                            if (!hasIcon)
                            {
                                if (GUILayout.Button("Use First Sprite as Item Icon"))
                                {
                                    if (selectedItem != null)
                                    {
                                        selectedItem.icon = firstSprite.Current;
                                        EditorUtility.SetDirty(selectedItem);
                                    }
                                    else
                                    {
                                        itemIcon = firstSprite.Current;
                                    }
                                }
                            }
                        }
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox($"No sprite categories defined for {currentType}. This item type may not need sprite library entries.", MessageType.Info);
                }
            }
            
            EditorGUI.indentLevel--;
        }
    }
    
    private void DrawCategorySpriteRow(string category)
    {
        EditorGUILayout.BeginVertical("box");
        
        // Category header
        EditorGUILayout.LabelField(category, EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        // Left side - Current sprite from library (64x64 thumbnail)
        EditorGUILayout.BeginVertical(GUILayout.Width(120));
        EditorGUILayout.LabelField("Current in Library:", EditorStyles.miniLabel);
        
        Sprite currentLibrarySprite = GetSpriteFromLibrary(category, spriteLabel);
        if (currentLibrarySprite != null)
        {
            EditorGUILayout.ObjectField(currentLibrarySprite, typeof(Sprite), false, GUILayout.Height(64), GUILayout.Width(64));
            EditorGUILayout.LabelField($"✓ {currentLibrarySprite.name}", EditorStyles.miniLabel);
        }
        else
        {
            GUILayout.Box("No sprite found", GUILayout.Height(64), GUILayout.Width(64));
            EditorGUILayout.LabelField("(not in library)", EditorStyles.miniLabel);
        }
        EditorGUILayout.EndVertical();
        
        // Arrow
        GUILayout.Label("->", GUILayout.Width(20));
        
        // Right side - New sprite assignment (64x64 thumbnail)
        EditorGUILayout.BeginVertical();
        EditorGUILayout.LabelField("New Assignment:", EditorStyles.miniLabel);
        
        // Get current sprite for this category from our dictionary
        categorySprites.TryGetValue(category, out Sprite currentSprite);
        
        EditorGUI.BeginChangeCheck();
        Sprite newSprite = (Sprite)EditorGUILayout.ObjectField(currentSprite, typeof(Sprite), false, GUILayout.Height(64), GUILayout.Width(64));
        if (EditorGUI.EndChangeCheck())
        {
            if (newSprite != null)
                categorySprites[category] = newSprite;
            else
                categorySprites.Remove(category);
        }
        
        // Status indicator
        if (newSprite != null)
        {
            if (currentLibrarySprite != newSprite)
            {
                EditorGUILayout.LabelField("Will replace current", EditorStyles.miniLabel);
            }
            else
            {
                EditorGUILayout.LabelField("Same as current", EditorStyles.miniLabel);
            }
        }
        else if (currentLibrarySprite != null)
        {
            EditorGUILayout.LabelField("Will clear current", EditorStyles.miniLabel);
        }
        else
        {
            EditorGUILayout.LabelField("(no change)", EditorStyles.miniLabel);
        }
        
        EditorGUILayout.EndVertical();
        
        EditorGUILayout.EndHorizontal();
        
        // Quick action buttons for this category
        EditorGUILayout.BeginHorizontal();
        
        if (currentLibrarySprite != null)
        {
            if (GUILayout.Button("Use Current", GUILayout.Height(20)))
            {
                categorySprites[category] = currentLibrarySprite;
            }
        }
        
        if (categorySprites.ContainsKey(category))
        {
            if (GUILayout.Button("Clear", GUILayout.Height(20)))
            {
                categorySprites.Remove(category);
            }
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(2);
    }
    
    private Sprite GetSpriteFromLibrary(string category, string label)
    {
        if (spriteLibrary == null || string.IsNullOrEmpty(label))
            return null;
            
        try
        {
            return spriteLibrary.GetSprite(category, label);
        }
        catch
        {
            // Category or label doesn't exist
            return null;
        }
    }
    
    private void LoadSpritesFromLibrary()
    {
        if (spriteLibrary == null || string.IsNullOrEmpty(spriteLabel))
        {
            EditorUtility.DisplayDialog("Cannot Load", "Please ensure sprite library is set and label is not empty!", "OK");
            return;
        }
        
        ItemTypes currentType = selectedItem != null ? selectedItem.itemType : itemType;
        if (!ItemTypeToCategories.TryGetValue(currentType, out List<string> categories))
        {
            EditorUtility.DisplayDialog("Cannot Load", $"No categories defined for {currentType}!", "OK");
            return;
        }
        
        int loadedCount = 0;
        categorySprites.Clear();
        
        foreach (string category in categories)
        {
            Sprite sprite = GetSpriteFromLibrary(category, spriteLabel);
            if (sprite != null)
            {
                categorySprites[category] = sprite;
                loadedCount++;
            }
        }
        
        EditorUtility.DisplayDialog("Load Complete", 
            $"Loaded {loadedCount} sprites from library for label '{spriteLabel}'.\n" +
            $"Categories checked: {categories.Count}", "OK");
    }

    private void UpdateSpriteLabel()
    {
        string baseName = !string.IsNullOrEmpty(displayName) ? displayName : 
                         (selectedItem != null ? selectedItem.displayName : "");
        spriteLabel = baseName.Replace(" ", "");
    }
    
    private void AddAllSpritesToLibrary()
    {
        if (spriteLibrary == null || categorySprites.Count == 0 || string.IsNullOrEmpty(spriteLabel))
        {
            EditorUtility.DisplayDialog("Error", "Please ensure sprite library is set, sprites are assigned, and label is not empty!", "OK");
            return;
        }
        
        // Build the sprite addition message
        string spriteInfo = "The following sprites will be added to the Sprite Library:\n\n";
        foreach (var kvp in categorySprites)
        {
            spriteInfo += $"Category: {kvp.Key}\n";
            spriteInfo += $"Label: {spriteLabel}\n";
            spriteInfo += $"Sprite: {kvp.Value.name}\n\n";
        }
        
        spriteInfo += "Please use Unity's Sprite Library Editor to add these sprites manually.\n";
        spriteInfo += "You can open the Sprite Library Editor by clicking 'Open Sprite Library Editor' in the SpriteLibraryAsset inspector.";
        
        EditorUtility.DisplayDialog("Add Sprites to Library", spriteInfo, "OK");
        
        // Select the sprite library asset in the project window
        Selection.activeObject = spriteLibrary;
        EditorGUIUtility.PingObject(spriteLibrary);
    }
    #endregion

    #region Item Management
    private void SelectItem(ItemData item)
    {
        selectedItem = item;
        
        // Clear new item fields when selecting existing item
        ClearNewItemFields();
    }

    private void ClearNewItemFields()
    {
        itemID = "";
        displayName = "";
        itemType = ItemTypes.Primary;
        itemIcon = null;
        description = "";
        effectValue = 10;
        cooldown = 1;
        weaponEffects = new CustomWeaponEffect[0];
        spriteLabel = "";
        categorySprites.Clear();
    }

    private List<ItemData> GetFilteredItems()
    {
        if (itemDatabase?.items == null) return new List<ItemData>();
        
        if (string.IsNullOrEmpty(searchFilter))
            return itemDatabase.items;
        
        var filtered = new List<ItemData>();
        string filter = searchFilter.ToLower();
        
        foreach (var item in itemDatabase.items)
        {
            if (item == null) continue;
            
            if (item.displayName.ToLower().Contains(filter) || 
                item.itemID.ToLower().Contains(filter) ||
                item.itemType.ToString().ToLower().Contains(filter))
            {
                filtered.Add(item);
            }
        }
        
        return filtered;
    }

    private void CreateNewItem()
    {
        selectedItem = null;
        ClearNewItemFields();
    }

    private void CreateItemFromFields()
    {
        if (string.IsNullOrEmpty(itemID) || string.IsNullOrEmpty(displayName))
        {
            EditorUtility.DisplayDialog("Error", "Item ID and Display Name are required!", "OK");
            return;
        }
        
        // Check for duplicate IDs
        if (itemDatabase != null && itemDatabase.items.Exists(item => item != null && item.itemID == itemID))
        {
            EditorUtility.DisplayDialog("Error", $"An item with ID '{itemID}' already exists!", "OK");
            return;
        }
        
        // Create the item asset
        var newItem = CreateInstance<ItemData>();
        newItem.itemID = itemID;
        newItem.displayName = displayName;
        newItem.itemType = itemType;
        newItem.icon = itemIcon;
        newItem.description = description;
        newItem.effectValue = effectValue;
        newItem.cooldown = cooldown;
        newItem.weaponEffects = weaponEffects;
        
        // Ensure directory exists
        if (!Directory.Exists(DEFAULT_ITEM_PATH))
        {
            Directory.CreateDirectory(DEFAULT_ITEM_PATH);
        }
        
        // Save the asset
        string assetPath = $"{DEFAULT_ITEM_PATH}/{itemID}.asset";
        AssetDatabase.CreateAsset(newItem, assetPath);
        
        // Add to database
        if (itemDatabase != null)
        {
            itemDatabase.items.Add(newItem);
            EditorUtility.SetDirty(itemDatabase);
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        selectedItem = newItem;
        ClearNewItemFields();
        
        Debug.Log($"Created new item: {displayName} at {assetPath}");
    }

    private void DuplicateItem(ItemData originalItem)
    {
        if (originalItem == null) return;
        
        var duplicate = Instantiate(originalItem);
        duplicate.itemID = originalItem.itemID + "_copy";
        duplicate.displayName = originalItem.displayName + " (Copy)";
        
        string assetPath = $"{DEFAULT_ITEM_PATH}/{duplicate.itemID}.asset";
        AssetDatabase.CreateAsset(duplicate, assetPath);
        
        if (itemDatabase != null)
        {
            itemDatabase.items.Add(duplicate);
            EditorUtility.SetDirty(itemDatabase);
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        selectedItem = duplicate;
    }

    private void DeleteItem(ItemData item)
    {
        if (item == null) return;
        
        // Remove from database
        if (itemDatabase != null)
        {
            itemDatabase.items.Remove(item);
            EditorUtility.SetDirty(itemDatabase);
        }
        
        // Delete the asset file
        string assetPath = AssetDatabase.GetAssetPath(item);
        if (!string.IsNullOrEmpty(assetPath))
        {
            AssetDatabase.DeleteAsset(assetPath);
        }
        
        if (selectedItem == item)
            selectedItem = null;
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
    #endregion

    #region Database Management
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
            }
        }
    }

    private void CreateItemDatabase()
    {
        var database = CreateInstance<ItemDatabase>();
        
        // Ensure directory exists
        string directory = Path.GetDirectoryName(DEFAULT_DATABASE_PATH);
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
        
        AssetDatabase.CreateAsset(database, DEFAULT_DATABASE_PATH);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        itemDatabase = database;
        
        Debug.Log($"Created Item Database at {DEFAULT_DATABASE_PATH}");
    }
    #endregion

    #region Sprite Library Management
    private void LoadSpriteLibrary()
    {
        spriteLibrary = AssetDatabase.LoadAssetAtPath<SpriteLibraryAsset>(DEFAULT_SPRITE_LIBRARY_PATH);
        
        if (spriteLibrary == null)
        {
            // Try to find any SpriteLibraryAsset in the project
            string[] guids = AssetDatabase.FindAssets("t:SpriteLibraryAsset");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                spriteLibrary = AssetDatabase.LoadAssetAtPath<SpriteLibraryAsset>(path);
            }
        }
    }

    private void CreateSpriteLibrary()
    {
        // Ensure directory exists
        string directory = Path.GetDirectoryName(DEFAULT_SPRITE_LIBRARY_PATH);
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
            
        // Try to load any existing sprite library
        LoadSpriteLibrary();
        
        Debug.Log($"Please create Sprite Library manually at {DEFAULT_SPRITE_LIBRARY_PATH}");
    }

    private void SaveSpriteLibraryReference()
    {
        // Save the reference in EditorPrefs for persistence
        if (spriteLibrary != null)
        {
            string path = AssetDatabase.GetAssetPath(spriteLibrary);
            EditorPrefs.SetString("ItemCreationTool_SpriteLibrary", path);
        }
    }
    #endregion
}
