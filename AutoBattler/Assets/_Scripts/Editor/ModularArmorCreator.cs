using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using AutoBattlerCombat;

namespace AutoBattlerEditor
{
    /// <summary>
    /// Production-ready armor creation wizard.
    /// Creates armor pieces with defensive effects using the modular system.
    /// </summary>
    public class ModularArmorCreator : EditorWindow
    {
        [Header("Basic Armor Info")]
        public string armorName = "New Armor";
        public ArmorCategory armorCategory = ArmorCategory.Leather;
        public ItemTypes armorSlot = ItemTypes.Armor;
        public int defenseValue = 5;
        public Sprite armorIcon;
        public string description = "";
        
        [Header("Defensive Effects")]
        public ArmorEffectType effectType = ArmorEffectType.BasicDefense;
        public float effectStrength = 1f;
        public bool hasReactiveEffect = false;
        
        [Header("Reactive Effects (Thorns, Reflection, etc.)")]
        public ReactiveArmorType reactiveType = ReactiveArmorType.Thorns;
        public float reactiveStrength = 0.2f;
        public GameObject reactiveEffect;
        public AudioClip reactiveSound;
        
        [Header("Visual Effects")]
        public bool hasEquipEffect = false;
        public GameObject equipEffect;
        public AudioClip equipSound;
        
        [Header("Set Bonuses")]
        public bool isPartOfSet = false;
        public string setBonusName = "";
        public int setBonusDefense = 0;
        
        private Vector2 scrollPosition;
        
        [MenuItem("Tools/Production/Modular Armor Creator")]
        public static void ShowWindow()
        {
            var window = GetWindow<ModularArmorCreator>("Modular Armor Creator");
            window.minSize = new Vector2(500, 600);
            window.Show();
        }
        
        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            
            EditorGUILayout.LabelField("Modular Armor Creator", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Create production-ready armor with defensive and reactive effects", MessageType.Info);
            EditorGUILayout.Space();
            
            DrawBasicSettings();
            DrawDefensiveEffects();
            DrawReactiveEffects();
            DrawVisualEffects();
            DrawSetBonuses();
            
            EditorGUILayout.Space(20);
            DrawCreationButtons();
            
            EditorGUILayout.EndScrollView();
        }
        
        private void DrawBasicSettings()
        {
            EditorGUILayout.LabelField("Basic Settings", EditorStyles.boldLabel);
            armorName = EditorGUILayout.TextField("Armor Name", armorName);
            armorCategory = (ArmorCategory)EditorGUILayout.EnumPopup("Armor Category", armorCategory);
            armorSlot = (ItemTypes)EditorGUILayout.EnumPopup("Equipment Slot", armorSlot);
            
            if (armorSlot != ItemTypes.Helmet && armorSlot != ItemTypes.Armor && armorSlot != ItemTypes.Boots)
            {
                EditorGUILayout.HelpBox("Warning: Armor should use Helmet, Armor, or Boots slots", MessageType.Warning);
            }
            
            defenseValue = EditorGUILayout.IntField("Defense Value", defenseValue);
            armorIcon = EditorGUILayout.ObjectField("Armor Icon", armorIcon, typeof(Sprite), false) as Sprite;
            
            EditorGUILayout.LabelField("Description:");
            description = EditorGUILayout.TextArea(description, GUILayout.Height(40));
            EditorGUILayout.Space();
        }
        
        private void DrawDefensiveEffects()
        {
            EditorGUILayout.LabelField("Defensive Effects", EditorStyles.boldLabel);
            effectType = (ArmorEffectType)EditorGUILayout.EnumPopup("Effect Type", effectType);
            effectStrength = EditorGUILayout.FloatField("Effect Strength", effectStrength);
            
            string effectDescription = effectType switch
            {
                ArmorEffectType.BasicDefense => "Standard damage reduction",
                ArmorEffectType.PercentageReduction => $"Reduces damage by {effectStrength * 100}%",
                ArmorEffectType.FlatReduction => $"Reduces damage by {effectStrength} points",
                ArmorEffectType.ElementalResistance => $"Reduces elemental damage by {effectStrength * 100}%",
                _ => "Unknown effect"
            };
            
            EditorGUILayout.HelpBox(effectDescription, MessageType.Info);
            EditorGUILayout.Space();
        }
        
        private void DrawReactiveEffects()
        {
            EditorGUILayout.LabelField("Reactive Effects", EditorStyles.boldLabel);
            hasReactiveEffect = EditorGUILayout.Toggle("Has Reactive Effect", hasReactiveEffect);
            
            if (hasReactiveEffect)
            {
                reactiveType = (ReactiveArmorType)EditorGUILayout.EnumPopup("Reactive Type", reactiveType);
                reactiveStrength = EditorGUILayout.FloatField("Reactive Strength", reactiveStrength);
                
                string reactiveDescription = reactiveType switch
                {
                    ReactiveArmorType.Thorns => $"Deals {reactiveStrength * 100}% of received damage back to attacker",
                    ReactiveArmorType.Reflection => $"Reflects {reactiveStrength * 100}% of damage back",
                    ReactiveArmorType.Healing => $"Heals wearer for {reactiveStrength * 100}% of damage taken",
                    ReactiveArmorType.Stunning => $"{reactiveStrength * 100}% chance to stun attacker",
                    _ => "Unknown reactive effect"
                };
                
                EditorGUILayout.HelpBox(reactiveDescription, MessageType.Info);
                
                reactiveEffect = EditorGUILayout.ObjectField("Reactive Effect", reactiveEffect, typeof(GameObject), false) as GameObject;
                reactiveSound = EditorGUILayout.ObjectField("Reactive Sound", reactiveSound, typeof(AudioClip), false) as AudioClip;
            }
            EditorGUILayout.Space();
        }
        
        private void DrawVisualEffects()
        {
            EditorGUILayout.LabelField("Visual Effects", EditorStyles.boldLabel);
            hasEquipEffect = EditorGUILayout.Toggle("Has Equip Effect", hasEquipEffect);
            
            if (hasEquipEffect)
            {
                equipEffect = EditorGUILayout.ObjectField("Equip Effect", equipEffect, typeof(GameObject), false) as GameObject;
                equipSound = EditorGUILayout.ObjectField("Equip Sound", equipSound, typeof(AudioClip), false) as AudioClip;
            }
            EditorGUILayout.Space();
        }
        
        private void DrawSetBonuses()
        {
            EditorGUILayout.LabelField("Set Bonuses", EditorStyles.boldLabel);
            isPartOfSet = EditorGUILayout.Toggle("Part of Armor Set", isPartOfSet);
            
            if (isPartOfSet)
            {
                setBonusName = EditorGUILayout.TextField("Set Name", setBonusName);
                setBonusDefense = EditorGUILayout.IntField("Set Bonus Defense", setBonusDefense);
                EditorGUILayout.HelpBox($"This armor is part of the '{setBonusName}' set", MessageType.Info);
            }
            EditorGUILayout.Space();
        }
        
        private void DrawCreationButtons()
        {
            if (GUILayout.Button("Create Complete Armor Piece", GUILayout.Height(40)))
            {
                CreateArmorPiece();
            }
            
            EditorGUILayout.Space();
            
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Create Light Armor"))
            {
                CreateQuickArmor(ArmorCategory.Leather, 3, ArmorEffectType.BasicDefense, false);
            }
            if (GUILayout.Button("Create Medium Armor"))
            {
                CreateQuickArmor(ArmorCategory.Chainmail, 6, ArmorEffectType.FlatReduction, false);
            }
            if (GUILayout.Button("Create Heavy Armor"))
            {
                CreateQuickArmor(ArmorCategory.Plate, 10, ArmorEffectType.PercentageReduction, true);
            }
            GUILayout.EndHorizontal();
            
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Creates an ItemData with defensive properties:\n" +
                "• Basic defense value for damage reduction\n" +
                "• Optional reactive effects (thorns, reflection, etc.)\n" +
                "• Set bonus support for equipment collections\n" +
                "• Visual and audio feedback on equip",
                MessageType.Info
            );
        }
        
        private void CreateArmorPiece()
        {
            CreateArmorItemData();
        }
        
        private void CreateQuickArmor(ArmorCategory category, int defense, ArmorEffectType effect, bool hasReactive)
        {
            armorCategory = category;
            defenseValue = defense;
            effectType = effect;
            hasReactiveEffect = hasReactive;
            if (hasReactive)
            {
                reactiveType = ReactiveArmorType.Thorns;
                reactiveStrength = 0.2f;
            }
            CreateArmorPiece();
        }
        
        private void CreateArmorItemData()
        {
            // Create ItemData for armor
            ItemData itemData = ScriptableObject.CreateInstance<ItemData>();
            itemData.itemID = armorName.Replace(" ", "").ToLower();
            itemData.displayName = armorName;
            itemData.itemType = armorSlot;
            itemData.icon = armorIcon;
            itemData.description = GenerateArmorDescription();
            itemData.effectValue = defenseValue;
            itemData.cooldown = 0; // Armor doesn't have cooldown
            
            // Create modular weapon effect for armor (for visual/audio feedback)
            if (hasEquipEffect || hasReactiveEffect)
            {
                ModularWeaponEffect armorEffect = CreateArmorEffect();
                if (armorEffect != null)
                {
                    itemData.weaponEffects = new CustomWeaponEffect[] { armorEffect };
                }
            }
            
            // Save the armor
            SaveArmorData(itemData);
        }
        
        private string GenerateArmorDescription()
        {
            if (!string.IsNullOrEmpty(description))
                return description;
                
            string baseDescription = $"A {armorCategory} {armorSlot.ToString().ToLower()} providing {defenseValue} defense.";
            
            if (hasReactiveEffect)
            {
                string reactiveDesc = reactiveType switch
                {
                    ReactiveArmorType.Thorns => "Deals damage to attackers.",
                    ReactiveArmorType.Reflection => "Reflects damage back to enemies.",
                    ReactiveArmorType.Healing => "Heals the wearer when damaged.",
                    ReactiveArmorType.Stunning => "Can stun attackers.",
                    _ => ""
                };
                baseDescription += $" {reactiveDesc}";
            }
            
            if (isPartOfSet && !string.IsNullOrEmpty(setBonusName))
            {
                baseDescription += $" Part of the {setBonusName} armor set.";
            }
            
            return baseDescription;
        }
        
        private ModularWeaponEffect CreateArmorEffect()
        {
            if (!hasEquipEffect && !hasReactiveEffect)
                return null;
                
            ModularWeaponEffect armorEffect = ScriptableObject.CreateInstance<ModularWeaponEffect>();
            armorEffect.effectName = $"{armorName} Armor Effect";
            armorEffect.description = "Armor feedback effects";
            armorEffect.totalDuration = 1f;
            armorEffect.useModuleTiming = false; // Immediate execution for armor
            
            List<ModularWeaponModule> modules = new List<ModularWeaponModule>();
            
            // Add equip effect module
            if (hasEquipEffect && (equipEffect != null || equipSound != null))
            {
                AudioModule equipModule = ScriptableObject.CreateInstance<AudioModule>();
                equipModule.moduleName = $"{armorName} Equip Effect";
                equipModule.description = "Visual/audio feedback when equipped";
                equipModule.activationTime = 0f;
                equipModule.priority = 0;
                if (equipSound != null)
                {
                    equipModule.audioClip = equipSound;
                    equipModule.volume = 0.6f;
                    equipModule.use3D = false; // UI sound
                }
                modules.Add(equipModule);
            }
            
            armorEffect.modules = modules.ToArray();
            return armorEffect;
        }
        
        private void SaveArmorData(ItemData itemData)
        {
            string basePath = "Assets/Items/Armor/";
            
            // Create directory if it doesn't exist
            CreateDirectoryIfNeeded("Assets/Items");
            CreateDirectoryIfNeeded("Assets/Items/Armor");
            CreateDirectoryIfNeeded($"Assets/Items/Armor/{itemData.itemType}");
            CreateDirectoryIfNeeded(basePath);
            CreateDirectoryIfNeeded($"{basePath}/{armorName}");

            // Save the armor ItemData
            string armorPath = $"{basePath}/{itemData.itemType}/{armorName}/{armorName}_Armor.asset";
            AssetDatabase.CreateAsset(itemData, armorPath);
            
            // Save armor effect if it exists
            if (itemData.weaponEffects != null && itemData.weaponEffects.Length > 0)
            {
                var armorEffect = itemData.weaponEffects[0];
                AssetDatabase.AddObjectToAsset(armorEffect, itemData);
                
                // Save modules as sub-assets
                if (armorEffect is ModularWeaponEffect modularEffect)
                {
                    foreach (var module in modularEffect.modules)
                    {
                        AssetDatabase.AddObjectToAsset(module, itemData);
                    }
                }
            }
            
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            
            Selection.activeObject = itemData;
            EditorGUIUtility.PingObject(itemData);
            
            Debug.Log($"? Created armor piece: {armorName} with {defenseValue} defense!");
        }
        
        private void CreateDirectoryIfNeeded(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                // Split the path and create directories recursively
                string[] pathParts = path.Replace("Assets/", "").Split('/');
                string currentPath = "Assets";
                
                foreach (string part in pathParts)
                {
                    if (string.IsNullOrEmpty(part)) continue;
                    
                    string nextPath = currentPath + "/" + part;
                    
                    if (!AssetDatabase.IsValidFolder(nextPath))
                    {
                        string guid = AssetDatabase.CreateFolder(currentPath, part);
                        if (string.IsNullOrEmpty(guid))
                        {
                            Debug.LogError($"[ModularArmorCreator] Failed to create directory: {nextPath}");
                            return;
                        }
                        Debug.Log($"[ModularArmorCreator] Created directory: {nextPath}");
                    }
                    
                    currentPath = nextPath;
                }
                
                AssetDatabase.Refresh();
            }
        }
    }
    
    /// <summary>
    /// Armor categories for organization and theming
    /// </summary>
    public enum ArmorCategory
    {
        Cloth, Leather, Chainmail, Plate, Magical, Bone, Crystal, Dragon
    }
    
    /// <summary>
    /// Types of armor defensive effects
    /// </summary>
    public enum ArmorEffectType
    {
        BasicDefense,           // Standard defense value
        PercentageReduction,    // Reduces damage by percentage
        FlatReduction,          // Reduces damage by flat amount
        ElementalResistance     // Resists specific damage types
    }
    
    /// <summary>
    /// Types of reactive armor effects
    /// </summary>
    public enum ReactiveArmorType
    {
        Thorns,      // Deals damage back to attacker
        Reflection,  // Reflects damage back
        Healing,     // Heals the wearer
        Stunning     // Chance to stun attacker
    }
}