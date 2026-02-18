# Starting Items for Classes - Implementation Guide

## Overview
The class selection system has been updated to support starting items. When a player selects a class, they will automatically receive that class's starting items in their inventory.

## Changes Made

### 1. ClassData.cs
Added a new field to store starting item IDs:
```csharp
[Header("Starting Equipment")]
[Tooltip("List of item IDs that the player starts with when selecting this class")]
public string[] startingItemIDs;
```

### 2. ClassPickerUI.cs
Modified the `ConfirmSelection()` method to:
- Apply starting items when a class is selected
- Avoid adding duplicate items if the player already owns them
- Preserve any existing items the player may have
- Log all starting item operations for debugging

Added a new helper method `ApplyStartingItems()` that:
- Takes an array of item IDs
- Adds them to the player's owned items
- Prevents duplicates
- Updates the PlayerData

## How to Configure Starting Items

### Step 1: Find Your Class Data Assets
1. In Unity, navigate to your ClassData ScriptableObject assets
2. These are likely in a folder like `Assets/Data/Classes/` or similar

### Step 2: Configure Starting Items
1. Select a ClassData asset in the Unity Inspector
2. You'll now see a new section: **"Starting Equipment"**
3. Expand the `Starting Item IDs` array
4. Set the **Size** to the number of starting items you want
5. For each element, enter the **itemID** (not the display name) of the item

### Example Configuration

For a **Warrior** class:
```
Size: 3
Element 0: "Sword_Basic"
Element 1: "Shield_Wooden"
Element 2: "Helmet_Iron"
```

For a **Mage** class:
```
Size: 3
Element 0: "Staff_Novice"
Element 1: "Robe_Apprentice"
Element 2: "Hat_Wizard"
```

For a **Ranger** class:
```
Size: 3
Element 0: "Bow_Short"
Element 1: "Armor_Leather"
Element 2: "Boots_Leather"
```

### Step 3: Verify Item IDs
Make sure the item IDs you enter match exactly with the `itemID` field in your ItemData ScriptableObjects. The system will log warnings if it can't find an item.

## Testing

### How to Test:
1. Start the game
2. Go to the class selection screen
3. Select a class
4. Confirm the selection
5. Check the Console for logs like:
   - "Applying X starting items for class: [ClassName]"
   - "Added starting item: [itemID]"
6. Navigate to the inventory/equipment screen
7. Verify the starting items appear in the inventory

### Debug Logs:
The system provides detailed logging:
- Number of starting items being applied
- Each item ID as it's added
- Total owned items after applying starting items
- Warnings if items already exist (won't add duplicates)

## Important Notes

1. **Item IDs Must Be Exact**: The item IDs in the startingItemIDs array must exactly match the itemID field in your ItemData assets (case-sensitive).

2. **No Duplicates**: If a player already owns an item, it won't be added again. This prevents duplicate items if the system is called multiple times.

3. **Preserves Existing Items**: Any items the player already has will be preserved when starting items are added.

4. **Automatic Equipment**: Starting items are added to the player's **inventory (ownedItems)**, not automatically equipped. Players will need to equip them manually from their inventory.

5. **Persistence**: The starting items are saved to the player's data immediately and will persist across game sessions.

## Optional Enhancement: Auto-Equip Starting Items

If you want starting items to be automatically equipped (not just added to inventory), you can extend the `ApplyStartingItems()` method to also populate the `equippedItems` array in PlayerData. However, you'd need to specify which slot each item should go into.

Example enhancement:
```csharp
// In ClassData.cs, you could add:
[System.Serializable]
public class StartingItem
{
    public string itemID;
    public bool autoEquip;
    public ItemTypes slotType; // If autoEquip is true
}

public StartingItem[] startingItems;
```

This would allow more granular control over whether items are just added to inventory or automatically equipped.
