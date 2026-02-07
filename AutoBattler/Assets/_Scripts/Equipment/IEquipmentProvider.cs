using UnityEngine;

/// <summary>
/// Interface for providing equipment data to other systems.
/// Allows unified access to equipment regardless of source (PlayerEquipped, CombatActor, etc.)
/// Used by CharacterVisual and combat systems for consistent equipment queries.
/// </summary>
public interface IEquipmentProvider
{
    /// <summary>
    /// Get equipped item data for a specific slot
    /// </summary>
    ItemData GetEquippedItem(ItemTypes itemType);
    
    /// <summary>
    /// Get attack power for weapons
    /// </summary>
    int GetAttackPower(bool usePrimary);
    
    /// <summary>
    /// Get total defense value from armor pieces
    /// </summary>
    int GetDefense();
    
    /// <summary>
    /// Get weapon cooldown
    /// </summary>
    float GetWeaponCooldown(bool usePrimary);
    
    /// <summary>
    /// Get weapon icon for UI display
    /// </summary>
    Sprite GetWeaponIcon(bool usePrimary);
}