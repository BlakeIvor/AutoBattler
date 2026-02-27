/*
 * DELETED - LEGACY WOODEN SWORD EFFECT
 * 
 * This file has been removed as part of the modular weapon system migration.
 * 
 * OLD FUNCTIONALITY:
 * - Basic melee sword effect
 * - Simple character animation trigger
 * - Fixed damage application timing
 * 
 * NEW REPLACEMENT:
 * Use ModularWeaponEffect with these modules:
 * 1. CharacterAnimationModule (0.0s) - "Attack_Sword_Swing1"
 * 2. AudioModule (0.05s) - Swing sound
 * 3. WeaponDamageModule (0.6s) - Damage at animation apex
 * 4. AudioModule (0.6s) - Hit sound
 * 
 * CREATION:
 * Tools -> Production -> Modular Weapon Creator
 * Set Weapon Category = "Sword"
 * Configure damage and timing as needed
 * 
 * BENEFITS OF NEW SYSTEM:
 * ? AOE sword attacks possible
 * ? Multiple swing variations
 * ? Conditional effects (low health finishers)
 * ? Better audio/visual integration
 * ? Performance optimized
 */

// This file should be deleted - functionality moved to modular modules