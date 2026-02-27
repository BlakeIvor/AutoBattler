using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Factory for creating runtime effects from ScriptableObject effect data
    /// </summary>
    public static class EffectFactory
    {
        public static IEquipmentEffect CreateRuntimeEffect(CustomWeaponEffect effectData, EquipmentInstance equipment)
        {
            if (effectData == null) return null;
            
            // Create runtime effect based on the type of ScriptableObject effect
            switch (effectData)
            {
                case RocketEffect rocketEffect:
                    return new RuntimeRocketEffect(rocketEffect, equipment);
                    
                case NormalAttackEffect normalAttack:
                    return new RuntimeNormalAttackEffect(normalAttack, equipment);
                    
                case ComboStrikeEffect comboStrike:
                    return new RuntimeComboStrikeEffect(comboStrike, equipment);
                    
                case ProjectileEffect projectileEffect:
                    return new RuntimeProjectileEffect(projectileEffect, equipment);
                    
                case AnimationEffect animationEffect:
                    return new RuntimeAnimationEffect(animationEffect, equipment);
                    
                case DelayedReadyEffect delayedReady:
                    return new RuntimeDelayedReadyEffect(delayedReady, equipment);
                    
                case TripleShotEffect tripleShot:
                    return new RuntimeTripleShotEffect(tripleShot, equipment);
                    
                case BowSpriteAnimationEffect bowSpriteAnimation:
                    return new RuntimeBowSpriteAnimationEffect(bowSpriteAnimation, equipment);
                    
                case EnhancedWeaponEffect enhancedWeapon:
                    return new RuntimeEnhancedWeaponEffect(enhancedWeapon, equipment);
                    
                case WoodenSwordEffect woodenSword:
                    return new RuntimeWoodenSwordEffect(woodenSword, equipment);
                    
                default:
                    Debug.LogWarning($"[EffectFactory] Unknown effect type: {effectData.GetType().Name}");
                    return null;
            }
        }
    }
}