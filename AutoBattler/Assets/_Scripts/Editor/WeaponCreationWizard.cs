using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using AutoBattlerCombat;

namespace AutoBattlerEditor
{
    /// <summary>
    /// Custom editor window for easily creating weapons with animations.
    /// Provides a streamlined workflow for designers to create items like "wooden_sword".
    /// </summary>
    public class WeaponCreationWizard : EditorWindow
    {
        private string weaponName = "wooden_sword";
        private WeaponType weaponType = WeaponType.Sword;
        private ItemTypes itemSlot = ItemTypes.Primary;
        private int attackPower = 10;
        private int cooldown = 0;
        private Sprite weaponIcon;
        private string description = "";
        
        private AnimationClip characterAnimation;
        private AnimationClip itemAnimation;
        private Sprite[] itemAnimationSprites = new Sprite[0];
        private float animationDuration = 1f;
        private float damageApexTime = 0.6f;
        private float projectileSpawnTime = 0.5f;
        
        private GameObject damageEffect;
        private AudioClip damageSound;
        private AudioClip swingSound;
        
        private bool createProjectileWeapon = false;
        private GameObject projectilePrefab;
        
        private Vector2 scrollPosition;
        
        [MenuItem("Tools/Combat/Weapon Creation Wizard")]
        public static void ShowWindow()
        {
            WeaponCreationWizard window = GetWindow<WeaponCreationWizard>("Weapon Creation Wizard");
            window.minSize = new Vector2(400, 600);
            window.Show();
        }
        
        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            
            GUILayout.Label("Weapon Creation Wizard", EditorStyles.boldLabel);
            GUILayout.Label("Create fully animated weapons with precise timing", EditorStyles.helpBox);
            
            EditorGUILayout.Space();
            
            // Basic Weapon Properties
            DrawBasicProperties();
            
            EditorGUILayout.Space();
            
            // Animation Settings
            DrawAnimationSettings();
            
            EditorGUILayout.Space();
            
            // Effects and Audio
            DrawEffectsAndAudio();
            
            EditorGUILayout.Space();
            
            // Projectile Settings (if applicable)
            DrawProjectileSettings();
            
            EditorGUILayout.Space();
            
            // Creation Buttons
            DrawCreationButtons();
            
            EditorGUILayout.EndScrollView();
        }
        
        private void DrawBasicProperties()
        {
            GUILayout.Label("Basic Weapon Properties", EditorStyles.boldLabel);
            
            weaponName = EditorGUILayout.TextField("Weapon Name", weaponName);
            weaponType = (WeaponType)EditorGUILayout.EnumPopup("Weapon Type", weaponType);
            itemSlot = (ItemTypes)EditorGUILayout.EnumPopup("Equipment Slot", itemSlot);
            attackPower = EditorGUILayout.IntField("Attack Power", attackPower);
            cooldown = EditorGUILayout.IntField("Cooldown (turns)", cooldown);
            weaponIcon = EditorGUILayout.ObjectField("Weapon Icon", weaponIcon, typeof(Sprite), false) as Sprite;
            
            GUILayout.Label("Description:");
            description = EditorGUILayout.TextArea(description, GUILayout.Height(60));
        }
        
        private void DrawAnimationSettings()
        {
            GUILayout.Label("Animation Settings", EditorStyles.boldLabel);
            
            characterAnimation = EditorGUILayout.ObjectField("Character Animation", characterAnimation, typeof(AnimationClip), false) as AnimationClip;
            itemAnimation = EditorGUILayout.ObjectField("Item Animation Clip", itemAnimation, typeof(AnimationClip), false) as AnimationClip;
            
            GUILayout.Label("OR use Sprite Animation:");
            SerializedObject so = new SerializedObject(this);
            SerializedProperty spritesProperty = so.FindProperty("itemAnimationSprites");
            EditorGUILayout.PropertyField(spritesProperty, new GUIContent("Animation Sprites"), true);
            so.ApplyModifiedProperties();
            
            animationDuration = EditorGUILayout.FloatField("Total Duration (seconds)", animationDuration);
            damageApexTime = EditorGUILayout.Slider("Damage Apex Time", damageApexTime, 0f, animationDuration);
            
            if (createProjectileWeapon)
            {
                projectileSpawnTime = EditorGUILayout.Slider("Projectile Spawn Time", projectileSpawnTime, 0f, animationDuration);
            }
            
            // Visual timing preview
            DrawTimingPreview();
        }
        
        private void DrawEffectsAndAudio()
        {
            GUILayout.Label("Effects and Audio", EditorStyles.boldLabel);
            
            damageEffect = EditorGUILayout.ObjectField("Damage Effect", damageEffect, typeof(GameObject), false) as GameObject;
            damageSound = EditorGUILayout.ObjectField("Damage Sound", damageSound, typeof(AudioClip), false) as AudioClip;
            swingSound = EditorGUILayout.ObjectField("Swing Sound", swingSound, typeof(AudioClip), false) as AudioClip;
        }
        
        private void DrawProjectileSettings()
        {
            createProjectileWeapon = EditorGUILayout.Toggle("Create Projectile Weapon", createProjectileWeapon);
            
            if (createProjectileWeapon)
            {
                projectilePrefab = EditorGUILayout.ObjectField("Projectile Prefab", projectilePrefab, typeof(GameObject), false) as GameObject;
                
                if (projectilePrefab == null)
                {
                    EditorGUILayout.HelpBox("Projectile weapons need a projectile prefab!", MessageType.Warning);
                }
            }
        }
        
        private void DrawTimingPreview()
        {
            if (animationDuration <= 0) return;
            
            GUILayout.Label("Timing Preview", EditorStyles.miniBoldLabel);
            
            Rect rect = EditorGUILayout.GetControlRect(GUILayout.Height(30));
            
            // Draw timeline
            EditorGUI.DrawRect(new Rect(rect.x, rect.y + 10, rect.width, 10), Color.gray);
            
            // Draw damage apex marker
            float damagePos = (damageApexTime / animationDuration) * rect.width;
            EditorGUI.DrawRect(new Rect(rect.x + damagePos - 1, rect.y + 5, 2, 20), Color.red);
            
            if (createProjectileWeapon)
            {
                // Draw projectile spawn marker
                float projectilePos = (projectileSpawnTime / animationDuration) * rect.width;
                EditorGUI.DrawRect(new Rect(rect.x + projectilePos - 1, rect.y + 5, 2, 20), Color.blue);
            }
            
            // Labels
            GUILayout.BeginHorizontal();
            GUILayout.Label("0s", GUILayout.Width(30));
            GUILayout.FlexibleSpace();
            if (createProjectileWeapon)
                GUILayout.Label($"Projectile: {projectileSpawnTime:F2}s", GUILayout.Width(100));
            GUILayout.Label($"Damage: {damageApexTime:F2}s", GUILayout.Width(80));
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{animationDuration:F2}s", GUILayout.Width(40));
            GUILayout.EndHorizontal();
        }
        
        private void DrawCreationButtons()
        {
            GUILayout.Label("Creation Options", EditorStyles.boldLabel);
            
            if (GUILayout.Button("Create Complete Weapon", GUILayout.Height(30)))
            {
                CreateCompleteWeapon();
            }
            
            GUILayout.Space(5);
            
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Create Animation Data Only"))
            {
                CreateAnimationData();
            }
            if (GUILayout.Button("Create Item Data Only"))
            {
                CreateItemData();
            }
            GUILayout.EndHorizontal();
            
            EditorGUILayout.HelpBox(
                "Complete Weapon: Creates ItemData + WeaponAnimationData + EnhancedWeaponEffect\n" +
                "Animation Data Only: Creates just the WeaponAnimationData\n" +
                "Item Data Only: Creates just the ItemData",
                MessageType.Info
            );
        }
        
        private void CreateCompleteWeapon()
        {
            // Create animation data
            WeaponAnimationData animData = CreateAnimationData();
            
            // Create weapon effect
            EnhancedWeaponEffect weaponEffect = CreateWeaponEffect(animData);
            
            // Create item data
            ItemData itemData = CreateItemData();
            itemData.weaponEffects = new CustomWeaponEffect[] { weaponEffect };
            
            EditorUtility.SetDirty(itemData);
            AssetDatabase.SaveAssets();
            
            Debug.Log($"Created complete weapon: {weaponName}");
            Selection.activeObject = itemData;
        }
        
        private WeaponAnimationData CreateAnimationData()
        {
            WeaponAnimationData animData = ScriptableObject.CreateInstance<WeaponAnimationData>();
            animData.animationSetName = weaponName + "_Animation";
            animData.weaponType = weaponType;
            animData.characterAnimation = characterAnimation;
            animData.itemAnimation = itemAnimation;
            animData.itemAnimationSprites = itemAnimationSprites;
            animData.totalDuration = animationDuration;
            
            // Setup animation events
            animData.animationEvents = new List<AnimationTiming>();
            
            // Add damage application event
            animData.animationEvents.Add(new AnimationTiming
            {
                triggerTime = damageApexTime,
                eventType = AnimationEventType.DamageApplication,
                normalizedTime = damageApexTime / animationDuration
            });
            
            // Add projectile spawn event if needed
            if (createProjectileWeapon)
            {
                animData.animationEvents.Add(new AnimationTiming
                {
                    triggerTime = projectileSpawnTime,
                    eventType = AnimationEventType.ProjectileSpawn,
                    normalizedTime = projectileSpawnTime / animationDuration
                });
            }
            
            // Setup sound effects
            if (swingSound != null)
            {
                animData.soundEffects = new List<SoundTiming>
                {
                    new SoundTiming
                    {
                        triggerTime = 0.1f,
                        audioClip = swingSound,
                        volume = 0.8f
                    }
                };
            }
            
            string path = $"Assets/Data/Animations/{weaponName}_Animation.asset";
            AssetDatabase.CreateAsset(animData, path);
            
            return animData;
        }
        
        private EnhancedWeaponEffect CreateWeaponEffect(WeaponAnimationData animData)
        {
            EnhancedWeaponEffect effect = ScriptableObject.CreateInstance<EnhancedWeaponEffect>();
            effect.effectName = weaponName + "_Effect";
            effect.effectDelay = damageApexTime;
            effect.effectDuration = animationDuration;
            effect.handlesDamage = true;
            effect.isProjectileWeapon = createProjectileWeapon;
            effect.projectilePrefab = projectilePrefab;
            effect.hitEffect = damageEffect;
            effect.impactSound = damageSound;
            effect.attackSound = swingSound;
            
            string path = $"Assets/Data/WeaponEffects/{weaponName}_Effect.asset";
            AssetDatabase.CreateAsset(effect, path);
            
            return effect;
        }
        
        private ItemData CreateItemData()
        {
            ItemData itemData = ScriptableObject.CreateInstance<ItemData>();
            itemData.itemID = weaponName;
            itemData.displayName = FormatDisplayName(weaponName);
            itemData.itemType = itemSlot;
            itemData.effectValue = attackPower;
            itemData.cooldown = cooldown;
            itemData.icon = weaponIcon;
            itemData.description = string.IsNullOrEmpty(description) ? 
                $"A {weaponType.ToString().ToLower()} weapon with {attackPower} attack power." : description;
            
            string path = $"Assets/Data/Items/{weaponName}.asset";
            AssetDatabase.CreateAsset(itemData, path);
            
            return itemData;
        }
        
        private string FormatDisplayName(string internalName)
        {
            return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(
                internalName.Replace("_", " ").Replace("-", " ")
            );
        }
        
        private void OnEnable()
        {
            // Set reasonable defaults
            if (string.IsNullOrEmpty(weaponName))
                weaponName = "wooden_sword";
            if (animationDuration <= 0)
                animationDuration = 1f;
            if (damageApexTime <= 0)
                damageApexTime = 0.6f;
        }
    }
}