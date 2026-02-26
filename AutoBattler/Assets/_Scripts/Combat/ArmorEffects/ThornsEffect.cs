using UnityEngine;

namespace AutoBattlerCombat
{
    /// <summary>
    /// Armor effect that reflects damage back to attackers
    /// </summary>
    [CreateAssetMenu(fileName = "ThornsEffect", menuName = "Combat/Armor Effects/Thorns Effect")]
    public class ThornsEffect : CustomWeaponEffect
    {
        [Header("Thorns Settings")]
        [Tooltip("Percentage of incoming damage to reflect")]
        [Range(0f, 1f)]
        public float reflectPercentage = 0.3f;
        
        [Tooltip("Minimum damage to reflect")]
        public int minimumReflectDamage = 1;
        
        [Tooltip("Maximum damage to reflect")]
        public int maximumReflectDamage = 50;
        
        [Header("Visual Effects")]
        [Tooltip("Effect to spawn when thorns activate")]
        public GameObject thornsEffect;
        
        [Tooltip("Sound to play when thorns activate")]
        public AudioClip thornsSound;
    }
}