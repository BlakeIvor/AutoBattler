using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using AutoBattlerCombat;

namespace AutoBattlerEditor
{
    /// <summary>
    /// Shared utilities for editor tools and asset creation wizards
    /// </summary>
    public static class EditorUtilities
    {
        /// <summary>
        /// Create directory structure recursively using Unity's AssetDatabase
        /// </summary>
        public static bool CreateDirectoryIfNeeded(string path)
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
                            Debug.LogError($"[EditorUtilities] Failed to create directory: {nextPath}");
                            return false;
                        }
                        Debug.Log($"[EditorUtilities] Created directory: {nextPath}");
                    }
                    
                    currentPath = nextPath;
                }
                
                AssetDatabase.Refresh();
            }
            
            return true;
        }
        
        /// <summary>
        /// Create asset with automatic directory creation
        /// </summary>
        public static T CreateAssetWithPath<T>(T asset, string assetPath) where T : ScriptableObject
        {
            string directoryPath = System.IO.Path.GetDirectoryName(assetPath);
            
            if (!CreateDirectoryIfNeeded(directoryPath))
            {
                Debug.LogError($"[EditorUtilities] Failed to create directory for asset: {assetPath}");
                return null;
            }
            
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();
            
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
            
            return asset;
        }
    }

    /// <summary>
    /// Production-ready modular weapon creation wizard.
    /// Creates weapons using the new modular system for maximum flexibility and performance.
    /// </summary>
    public class ModularWeaponCreator : EditorWindow
    {
        [Header("Basic Weapon Info")]
        public string weaponName = "New Weapon";
        public ItemTypes weaponSlot = ItemTypes.Primary;
        public int attackPower = 10;
        public int cooldown = 1;
        public Sprite weaponIcon;
        public string description = "";
        public float totalDuration = 1f;
        
        [Header("Damage Settings")]
        public float damageMultiplier = 1f;
        public int bonusDamage = 0;
        public bool isAOE = false;
        public float aoeDamagePercent = 0.8f;
        
        [Header("Character Animation")]
        public string animationVariation = "Swing1"; // Swing1, Swing2, Thrust, Cast, Draw, etc.
        public string customAnimationTrigger = ""; // New: explicit custom trigger string
        public float animationTime = 0f; // When to trigger character animation (0 = start)
        
        [Header("Weapon Sprite Animation")]
        public bool useWeaponSprites = false;
        public Sprite[] weaponAnimationSprites = new Sprite[0];
        public float spriteFrameRate = 0.1f;
        public float spriteAnimationTime = 0.1f;
        
        [Header("Damage Application")]
        public float damageTime = 0.6f; // When damage hits (0.6 = 60% through animation)
        
        [Header("Audio")]
        public bool useAudio = true;
        public AudioClip swingSound;
        public float swingTime = 0.05f;
        public AudioClip hitSound;
        
        [Header("Projectile (for Ranged Weapons)")]
        public bool isProjectileWeapon = false;
        public GameObject projectilePrefab;
        public float projectileSpeed = 15f;
        public float projectileSpawnTime = 0.3f;
        public int projectileCount = 1;
        public float spreadAngle = 0f;
        
        [Header("Visual Effects")]
        public GameObject hitEffect;
        public GameObject aoeEffect;
        
        [Header("Advanced Conditions")]
        public bool useConditionalExecution = false;
        public ModuleExecutionCondition executionCondition = ModuleExecutionCondition.Always;
        public float conditionValue = 0.5f;
        
        private Vector2 scrollPosition;
        
        [MenuItem("Tools/Production/Modular Weapon Creator")]
        public static void ShowWindow()
        {
            var window = GetWindow<ModularWeaponCreator>("Modular Weapon Creator");
            window.minSize = new Vector2(500, 800);
            window.Show();
        }
        
        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            
            EditorGUILayout.LabelField("Modular Weapon Creator", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Create production-ready weapons using the modular system", MessageType.Info);
            EditorGUILayout.Space();
            
            DrawBasicSettings();
            DrawCharacterAnimation();
            DrawWeaponSprites();
            DrawDamageSettings();
            DrawAudioSettings();
            DrawProjectileSettings();
            DrawVisualEffects();
            DrawAdvancedSettings();
            
            EditorGUILayout.Space(20);
            DrawCreationButtons();
            DrawTimingPreview();
            
            EditorGUILayout.EndScrollView();
        }
        
        private void DrawBasicSettings()
        {
            EditorGUILayout.LabelField("Basic Settings", EditorStyles.boldLabel);
            weaponName = EditorGUILayout.TextField("Weapon Name", weaponName);
            weaponSlot = (ItemTypes)EditorGUILayout.EnumPopup("Equipment Slot", weaponSlot);
            attackPower = EditorGUILayout.IntField("Attack Power", attackPower);
            cooldown = EditorGUILayout.IntField("Cooldown (turns)", cooldown);
            weaponIcon = EditorGUILayout.ObjectField("Weapon Icon", weaponIcon, typeof(Sprite), false) as Sprite;
            
            EditorGUILayout.LabelField("Description:");
            description = EditorGUILayout.TextArea(description, GUILayout.Height(40));
            
            totalDuration = EditorGUILayout.FloatField("Total Duration (seconds)", totalDuration);
            EditorGUILayout.Space();
        }
        
        private void DrawCharacterAnimation()
        {
            EditorGUILayout.LabelField("Character Animation", EditorStyles.boldLabel);
            animationVariation = EditorGUILayout.TextField("Animation Variation", animationVariation);
            customAnimationTrigger = EditorGUILayout.TextField("Custom Animation Trigger", customAnimationTrigger);
            animationTime = EditorGUILayout.Slider("Trigger Time", animationTime, 0f, 1f);
            
            string expectedTrigger = !string.IsNullOrEmpty(customAnimationTrigger) ? customAnimationTrigger : $"Attack_{animationVariation}";
            EditorGUILayout.HelpBox($"Will trigger: {expectedTrigger}", MessageType.Info);
            EditorGUILayout.Space();
        }
        
        private void DrawWeaponSprites()
        {
            EditorGUILayout.LabelField("Weapon Sprite Animation", EditorStyles.boldLabel);
            useWeaponSprites = EditorGUILayout.Toggle("Use Weapon Sprites", useWeaponSprites);
            
            if (useWeaponSprites)
            {
                SerializedObject so = new SerializedObject(this);
                EditorGUILayout.PropertyField(so.FindProperty("weaponAnimationSprites"), true);
                so.ApplyModifiedProperties();
                
                spriteFrameRate = EditorGUILayout.FloatField("Frame Rate (seconds)", spriteFrameRate);
                spriteAnimationTime = EditorGUILayout.Slider("Start Time", spriteAnimationTime, 0f, 1f);
            }
            EditorGUILayout.Space();
        }
        
        private void DrawDamageSettings()
        {
            EditorGUILayout.LabelField("Damage Settings", EditorStyles.boldLabel);
            damageMultiplier = EditorGUILayout.FloatField("Damage Multiplier", damageMultiplier);
            bonusDamage = EditorGUILayout.IntField("Bonus Damage", bonusDamage);
            damageTime = EditorGUILayout.Slider("Damage Time", damageTime, 0f, 1f);
            
            isAOE = EditorGUILayout.Toggle("AOE Damage", isAOE);
            if (isAOE)
            {
                aoeDamagePercent = EditorGUILayout.Slider("AOE Damage %", aoeDamagePercent, 0f, 1f);
                EditorGUILayout.HelpBox("AOE weapons hit all enemies if attacker is player", MessageType.Info);
            }
            EditorGUILayout.Space();
        }
        
        private void DrawAudioSettings()
        {
            EditorGUILayout.LabelField("Audio Settings", EditorStyles.boldLabel);
            useAudio = EditorGUILayout.Toggle("Use Audio", useAudio);
            
            if (useAudio)
            {
                swingSound = EditorGUILayout.ObjectField("Swing Sound", swingSound, typeof(AudioClip), false) as AudioClip;
                swingTime = EditorGUILayout.Slider("Swing Time", swingTime, 0f, 1f);
                hitSound = EditorGUILayout.ObjectField("Hit Sound", hitSound, typeof(AudioClip), false) as AudioClip;
                EditorGUILayout.HelpBox("Hit sound plays when damage is applied", MessageType.Info);
            }
            EditorGUILayout.Space();
        }
        
        private void DrawProjectileSettings()
        {
            EditorGUILayout.LabelField("Projectile Settings", EditorStyles.boldLabel);
            isProjectileWeapon = EditorGUILayout.Toggle("Is Projectile Weapon", isProjectileWeapon);
            
            if (isProjectileWeapon)
            {
                projectilePrefab = EditorGUILayout.ObjectField("Projectile Prefab", projectilePrefab, typeof(GameObject), false) as GameObject;
                projectileSpeed = EditorGUILayout.FloatField("Projectile Speed", projectileSpeed);
                projectileSpawnTime = EditorGUILayout.Slider("Spawn Time", projectileSpawnTime, 0f, 1f);
                projectileCount = EditorGUILayout.IntField("Projectile Count", projectileCount);
                if (projectileCount > 1)
                {
                    spreadAngle = EditorGUILayout.FloatField("Spread Angle (degrees)", spreadAngle);
                }
            }
            EditorGUILayout.Space();
        }
        
        private void DrawVisualEffects()
        {
            EditorGUILayout.LabelField("Visual Effects", EditorStyles.boldLabel);
            hitEffect = EditorGUILayout.ObjectField("Hit Effect", hitEffect, typeof(GameObject), false) as GameObject;
            if (isAOE)
            {
                aoeEffect = EditorGUILayout.ObjectField("AOE Effect", aoeEffect, typeof(GameObject), false) as GameObject;
            }
            EditorGUILayout.Space();
        }
        
        private void DrawAdvancedSettings()
        {
            EditorGUILayout.LabelField("Advanced Settings", EditorStyles.boldLabel);
            useConditionalExecution = EditorGUILayout.Toggle("Use Conditional Execution", useConditionalExecution);
            
            if (useConditionalExecution)
            {
                executionCondition = (ModuleExecutionCondition)EditorGUILayout.EnumPopup("Execution Condition", executionCondition);
                if (executionCondition == ModuleExecutionCondition.TargetHealthBelow || 
                    executionCondition == ModuleExecutionCondition.AttackerHealthBelow)
                {
                    conditionValue = EditorGUILayout.Slider("Health Threshold", conditionValue, 0f, 1f);
                }
            }
            EditorGUILayout.Space();
        }
        
        private void DrawCreationButtons()
        {
            if (GUILayout.Button("Create Complete Modular Weapon", GUILayout.Height(40)))
            {
                CreateModularWeapon();
            }
            
            EditorGUILayout.Space();
            
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Create Quick Melee"))
            {
                CreateQuickMelee();
            }
            if (GUILayout.Button("Create Quick Ranged"))
            {
                CreateQuickRanged();
            }
            if (GUILayout.Button("Create Quick AOE"))
            {
                CreateQuickAOE();
            }
            GUILayout.EndHorizontal();
            
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Creates a ModularWeaponEffect with optimized modules:\n" +
                "• CharacterAnimationModule - Character rig animation\n" +
                "• WeaponDamageModule or ProjectileModule - Damage application\n" +
                "• SpriteAnimationModule - Weapon sprite frames (optional)\n" +
                "• AudioModule - Swing/hit sounds (optional)",
                MessageType.Info
            );
        }
        
        private void DrawTimingPreview()
        {
            if (totalDuration <= 0) return;
            
            EditorGUILayout.LabelField("Timing Preview", EditorStyles.boldLabel);
            
            Rect rect = EditorGUILayout.GetControlRect(GUILayout.Height(40));
            
            // Draw timeline
            EditorGUI.DrawRect(new Rect(rect.x, rect.y + 15, rect.width, 10), Color.gray);
            
            // Draw markers
            DrawTimelineMarker(rect, animationTime, Color.blue, "Anim");
            if (useAudio) DrawTimelineMarker(rect, swingTime, Color.green, "Swing");
            if (useWeaponSprites) DrawTimelineMarker(rect, spriteAnimationTime, Color.yellow, "Sprite");
            if (isProjectileWeapon) DrawTimelineMarker(rect, projectileSpawnTime, Color.cyan, "Proj");
            DrawTimelineMarker(rect, damageTime, Color.red, "DMG");
            
            // Labels
            GUILayout.BeginHorizontal();
            GUILayout.Label("0s", GUILayout.Width(30));
            GUILayout.FlexibleSpace();
            GUILayout.Label($"Total: {totalDuration:F1}s", GUILayout.Width(80));
            GUILayout.EndHorizontal();
        }
        
        private void DrawTimelineMarker(Rect rect, float time, Color color, string label)
        {
            float pos = (time * totalDuration / totalDuration) * rect.width;
            Color oldColor = GUI.color;
            GUI.color = color;
            EditorGUI.DrawRect(new Rect(rect.x + pos - 1, rect.y + 10, 2, 20), color);
            GUI.Label(new Rect(rect.x + pos - 10, rect.y - 5, 20, 15), label, EditorStyles.miniLabel);
            GUI.color = oldColor;
        }
        
        private void CreateModularWeapon()
        {
            ModularWeaponEffect weaponEffect = CreateModularWeaponEffect();
            SaveWeaponEffect(weaponEffect);
            CreateItemData(weaponEffect);
        }
        
        private void CreateQuickMelee()
        {
            isProjectileWeapon = false;
            isAOE = false;
            damageTime = 0.6f;
            CreateModularWeapon();
        }
        
        private void CreateQuickRanged()
        {
            isProjectileWeapon = true;
            isAOE = false;
            projectileSpawnTime = 0.4f;
            damageTime = 0.8f;
            CreateModularWeapon();
        }
        
        private void CreateQuickAOE()
        {
            isProjectileWeapon = false;
            isAOE = true;
            aoeDamagePercent = 0.8f;
            damageTime = 0.7f;
            CreateModularWeapon();
        }
        
        private ModularWeaponEffect CreateModularWeaponEffect()
        {
            ModularWeaponEffect weaponEffect = ScriptableObject.CreateInstance<ModularWeaponEffect>();
            weaponEffect.effectName = weaponName;
            weaponEffect.description = string.IsNullOrEmpty(description) ? $"A modular weapon" : description;
            weaponEffect.totalDuration = totalDuration;
            weaponEffect.useModuleTiming = true;
            
            List<ModularWeaponModule> modules = new List<ModularWeaponModule>();
            
            // 1. Character Animation Module (always first)
            modules.Add(CreateCharacterAnimationModule());
            
            // 2. Audio Module for swing sound
            if (useAudio && swingSound != null)
            {
                modules.Add(CreateSwingAudioModule());
            }
            
            // 3. Sprite Animation Module (if using weapon sprites)
            if (useWeaponSprites && weaponAnimationSprites != null && weaponAnimationSprites.Length > 0)
            {
                modules.Add(CreateSpriteAnimationModule());
            }
            
            // 4. Projectile Module (for ranged weapons)
            if (isProjectileWeapon && projectilePrefab != null)
            {
                modules.Add(CreateProjectileModule());
            }
            // 5. Damage Module (for melee or if no projectile)
            else
            {
                modules.Add(CreateDamageModule());
            }
            
            // 6. Hit Audio Module
            if (useAudio && hitSound != null)
            {
                modules.Add(CreateHitAudioModule());
            }
            
            weaponEffect.modules = modules.ToArray();
            return weaponEffect;
        }
        
        private CharacterAnimationModule CreateCharacterAnimationModule()
        {
            CharacterAnimationModule module = ScriptableObject.CreateInstance<CharacterAnimationModule>();
            module.moduleName = $"{weaponName} Character Animation";
            module.description = $"Triggers character animation";
            module.activationTime = animationTime;
            module.priority = 0;
            module.animationVariation = animationVariation;
            module.interruptOtherAnimations = true;
            
            // Use explicit custom trigger if provided, otherwise default to Attack_<variation>
            module.customAnimationTrigger = !string.IsNullOrEmpty(customAnimationTrigger) ? customAnimationTrigger : $"Attack_{animationVariation}";
            
            // Apply conditions if specified
            if (useConditionalExecution)
            {
                module.condition = executionCondition;
                module.conditionValue = conditionValue;
            }
            
            return module;
        }
        
        private AudioModule CreateSwingAudioModule()
        {
            AudioModule module = ScriptableObject.CreateInstance<AudioModule>();
            module.moduleName = $"{weaponName} Swing Audio";
            module.description = "Weapon swing sound effect";
            module.activationTime = swingTime;
            module.priority = 5;
            module.audioClip = swingSound;
            module.volume = 0.8f;
            module.use3D = true;
            return module;
        }
        
        private SpriteAnimationModule CreateSpriteAnimationModule()
        {
            SpriteAnimationModule module = ScriptableObject.CreateInstance<SpriteAnimationModule>();
            module.moduleName = $"{weaponName} Sprite Animation";
            module.description = "Weapon sprite animation frames";
            module.activationTime = spriteAnimationTime;
            module.priority = 10;
            module.animationSprites = weaponAnimationSprites;
            module.frameRate = spriteFrameRate;
            module.restoreOriginal = true;
            return module;
        }
        
        private ProjectileModule CreateProjectileModule()
        {
            ProjectileModule module = ScriptableObject.CreateInstance<ProjectileModule>();
            module.moduleName = $"{weaponName} Projectile";
            module.description = "Spawns projectile";
            module.activationTime = projectileSpawnTime;
            module.priority = 15;
            module.projectilePrefab = projectilePrefab;
            module.speed = projectileSpeed;
            module.projectileCount = projectileCount;
            module.spreadAngle = spreadAngle;
            module.impactEffect = hitEffect;
            module.fireSound = swingSound;
            return module;
        }
        
        private WeaponDamageModule CreateDamageModule()
        {
            WeaponDamageModule module = ScriptableObject.CreateInstance<WeaponDamageModule>();
            module.moduleName = $"{weaponName} Damage";
            module.description = isAOE ? "AOE damage application" : "Single target damage";
            module.activationTime = damageTime;
            module.priority = 20;
            module.damageMultiplier = damageMultiplier;
            module.bonusDamage = bonusDamage;
            module.isAOE = isAOE;
            module.aoeDamagePercent = aoeDamagePercent;
            module.hitEffect = hitEffect;
            module.aoeEffect = aoeEffect;
            module.hitSound = hitSound;
            return module;
        }
        
        private AudioModule CreateHitAudioModule()
        {
            AudioModule module = ScriptableObject.CreateInstance<AudioModule>();
            module.moduleName = $"{weaponName} Hit Audio";
            module.description = "Impact/hit sound effect";
            module.activationTime = damageTime;
            module.priority = 25;
            module.audioClip = hitSound;
            module.volume = 0.8f;
            module.use3D = true;
            return module;
        }
        
        private void SaveWeaponEffect(ModularWeaponEffect weaponEffect)
        {
            string basePath = "Assets/Items/Weapons/";
            
            // Create directory if it doesn't exist
            EditorUtilities.CreateDirectoryIfNeeded("Assets/Items");
            EditorUtilities.CreateDirectoryIfNeeded("Assets/Items/Weapons");
            EditorUtilities.CreateDirectoryIfNeeded(basePath);

            // Save the main weapon effect'
            EditorUtilities.CreateDirectoryIfNeeded($"Assets/Items/Weapons/{weaponName}");
            string weaponPath = $"{basePath}/{weaponName}/{weaponName}_Effect.asset";
            AssetDatabase.CreateAsset(weaponEffect, weaponPath);
            
            // Save all modules as sub-assets
            foreach (var module in weaponEffect.modules)
            {
                AssetDatabase.AddObjectToAsset(module, weaponEffect);
            }
            
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            
            Selection.activeObject = weaponEffect;
            EditorGUIUtility.PingObject(weaponEffect);
            
            Debug.Log($"? Created modular weapon effect: {weaponName} with {weaponEffect.modules.Length} modules!");
        }
        
        private void CreateItemData(ModularWeaponEffect weaponEffect)
        {
            ItemData itemData = ScriptableObject.CreateInstance<ItemData>();
            itemData.itemID = weaponName.Replace(" ", "").ToLower();
            itemData.displayName = weaponName;
            itemData.itemType = weaponSlot;
            itemData.icon = weaponIcon;
            itemData.description = string.IsNullOrEmpty(description) ? 
                $"A modular weapon" : description;
            itemData.effectValue = attackPower;
            itemData.cooldown = cooldown;
            itemData.weaponEffects = new CustomWeaponEffect[] { weaponEffect };
            
            string itemPath = $"Assets/Items/Weapons/{weaponName}/{weaponName}_Item.asset";
            AssetDatabase.CreateAsset(itemData, itemPath);
            AssetDatabase.SaveAssets();
            
            Debug.Log($"? Created ItemData: {weaponName}");
        }
    }
}