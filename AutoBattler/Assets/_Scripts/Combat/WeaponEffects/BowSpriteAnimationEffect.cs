/*
 * DELETED - LEGACY BOW SPRITE ANIMATION EFFECT
 * 
 * This file has been removed as part of the modular weapon system migration.
 * 
 * OLD FUNCTIONALITY:
 * - Basic bow sprite animation with projectile spawning
 * - Limited to single projectile
 * - Fixed timing and animation system
 * 
 * NEW REPLACEMENT:
 * Use ModularWeaponEffect with these modules:
 * 1. CharacterAnimationModule (0.0s) - "Attack_Bow_Draw"
 * 2. SpriteAnimationModule (0.2s) - Bow sprite frames
 * 3. ProjectileModule (0.4s) - Arrow with customizable speed/count
 * 4. AudioModule - Bow string sounds
 * 
 * CREATION:
 * Tools -> Production -> Modular Weapon Creator
 * Set "Is Projectile Weapon" = true
 * Add bow sprites to "Weapon Animation Sprites"
 * 
 * BENEFITS OF NEW SYSTEM:
 * ? Multiple projectiles with spread patterns
 * ? Precise timing control
 * ? Better audio integration
 * ? Conditional execution (health-based triggers)
 * ? Performance optimized with caching
 */

// This file should be deleted - functionality moved to modular modules