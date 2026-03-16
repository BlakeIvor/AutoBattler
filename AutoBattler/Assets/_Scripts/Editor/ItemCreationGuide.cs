using UnityEngine;
using UnityEditor;

namespace AutoBattlerEditor
{
    /// <summary>
    /// Comprehensive item creation guide for the production-ready modular system.
    /// Provides documentation, examples, and quick access to creation tools.
    /// </summary>
    public class ItemCreationGuide : EditorWindow
    {
        private Vector2 scrollPosition;
        private int selectedTab = 0;
        private readonly string[] tabs = { "Overview", "Weapons", "Armor", "Examples", "Best Practices" };
        
        [MenuItem("Tools/Production/Item Creation Guide")]
        public static void ShowWindow()
        {
            var window = GetWindow<ItemCreationGuide>("Item Creation Guide");
            window.minSize = new Vector2(700, 600);
            window.Show();
        }
        
        private void OnGUI()
        {
            // Tab buttons
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < tabs.Length; i++)
            {
                if (GUILayout.Toggle(selectedTab == i, tabs[i], EditorStyles.toolbarButton))
                {
                    selectedTab = i;
                }
            }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.Space();
            
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            
            switch (selectedTab)
            {
                case 0: DrawOverview(); break;
                case 1: DrawWeaponsGuide(); break;
                case 2: DrawArmorGuide(); break;
                case 3: DrawExamples(); break;
                case 4: DrawBestPractices(); break;
            }
            
            EditorGUILayout.EndScrollView();
        }
        
        private void DrawOverview()
        {
            EditorGUILayout.LabelField("Item Creation System Overview", EditorStyles.boldLabel);
            
            EditorGUILayout.HelpBox(
                "Welcome to the Production-Ready Modular Item Creation System!\n\n" +
                "This system allows you to create any type of weapon or armor using a modular approach. " +
                "Each item is built by combining different modules that handle specific functionality like " +
                "animations, damage, effects, and sounds.",
                MessageType.Info
            );
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("System Components", EditorStyles.boldLabel);
            
            DrawSystemComponent("ModularWeaponEffect", 
                "Main orchestrator that combines multiple modules", 
                "Handles timing, execution order, and module communication");
            
            DrawSystemComponent("ModularWeaponModule", 
                "Base class for all weapon/armor effect modules", 
                "Provides timing, conditions, and execution framework");
            
            DrawSystemComponent("ItemData", 
                "ScriptableObject that defines item properties", 
                "Contains stats, icons, descriptions, and effect references");
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Available Modules", EditorStyles.boldLabel);
            
            DrawModuleInfo("CharacterAnimationModule", "Triggers character rig animations", Color.blue);
            DrawModuleInfo("WeaponDamageModule", "Applies damage with AOE support", Color.red);
            DrawModuleInfo("ProjectileModule", "Spawns and manages projectiles", Color.cyan);
            DrawModuleInfo("SpriteAnimationModule", "Cycles through weapon sprites", Color.yellow);
            DrawModuleInfo("AudioModule", "Plays timed audio effects", Color.green);
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Quick Start", EditorStyles.boldLabel);
            
            if (GUILayout.Button("Open Weapon Creator", GUILayout.Height(30)))
            {
                ModularWeaponCreator.ShowWindow();
            }
            
            //if (GUILayout.Button("Open Armor Creator", GUILayout.Height(30)))
            //{
                //ModularArmorCreator.ShowWindow();
            //}
        }
        
        private void DrawWeaponsGuide()
        {
            EditorGUILayout.LabelField("Weapon Creation Guide", EditorStyles.boldLabel);
            
            EditorGUILayout.HelpBox(
                "Weapons are created using the ModularWeaponCreator tool. Each weapon combines multiple " +
                "modules to create complex behaviors with precise timing control.",
                MessageType.Info
            );
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Weapon Types", EditorStyles.boldLabel);
            
            DrawWeaponType("Melee Weapons (Swords, Axes, Hammers)",
                "• CharacterAnimationModule (0.0s) - Character attack animation\n" +
                "• AudioModule (0.05s) - Swing sound\n" +
                "• WeaponDamageModule (0.6s) - Damage at animation apex\n" +
                "• AudioModule (0.6s) - Hit sound");
            
            DrawWeaponType("Ranged Weapons (Bows, Crossbows)",
                "• CharacterAnimationModule (0.0s) - Draw/aim animation\n" +
                "• SpriteAnimationModule (0.1s) - Bow string pull animation\n" +
                "• ProjectileModule (0.4s) - Arrow/bolt spawn\n" +
                "• AudioModule (0.05s) - String release sound");
            
            DrawWeaponType("Magic Weapons (Staffs, Wands)",
                "• CharacterAnimationModule (0.0s) - Casting animation\n" +
                "• AudioModule (0.2s) - Magic charge sound\n" +
                "• ProjectileModule (0.6s) - Magic missile\n" +
                "• WeaponDamageModule (0.8s) - Explosion damage (AOE)");
            
            DrawWeaponType("AOE Weapons (Bombs, Lightning)",
                "• CharacterAnimationModule (0.0s) - Throw/cast animation\n" +
                "• AudioModule (0.1s) - Activation sound\n" +
                "• WeaponDamageModule (0.7s) - AOE damage to all enemies\n" +
                "• AudioModule (0.7s) - Explosion sound");
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Module Timing", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Timing is crucial for weapon feel:\n" +
                "• 0.0s - 0.2s: Setup (animations, charge sounds)\n" +
                "• 0.3s - 0.7s: Action (projectiles, damage application)\n" +
                "• 0.7s - 1.0s: Feedback (hit sounds, effects)\n\n" +
                "Use the timing preview in the creator to visualize your weapon's timeline.",
                MessageType.Info
            );
            
            if (GUILayout.Button("Open Weapon Creator", GUILayout.Height(30)))
            {
                ModularWeaponCreator.ShowWindow();
            }
        }
        
        private void DrawArmorGuide()
        {
            EditorGUILayout.LabelField("Armor Creation Guide", EditorStyles.boldLabel);
            
            EditorGUILayout.HelpBox(
                "Armor provides defensive bonuses and can have reactive effects that trigger when the wearer " +
                "takes damage. Unlike weapons, armor effects are usually immediate rather than timed.",
                MessageType.Info
            );
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Armor Types", EditorStyles.boldLabel);
            
            DrawArmorType("Light Armor (Leather, Cloth)",
                "• Low defense (1-5)\n" +
                "• Basic damage reduction\n" +
                "• Optional: Movement speed bonus\n" +
                "• Example: Leather boots, cloth robes");
            
            DrawArmorType("Medium Armor (Chainmail, Scale)",
                "• Medium defense (5-10)\n" +
                "• Flat damage reduction\n" +
                "• Optional: Elemental resistance\n" +
                "• Example: Chainmail shirt, scale helmet");
            
            DrawArmorType("Heavy Armor (Plate, Dragon Scale)",
                "• High defense (10-20)\n" +
                "• Percentage damage reduction\n" +
                "• Reactive effects (thorns, reflection)\n" +
                "• Example: Plate armor, dragon scale boots");
            
            DrawArmorType("Magical Armor (Enchanted, Crystal)",
                "• Variable defense\n" +
                "• Special reactive effects\n" +
                "• Healing, stunning, or other unique abilities\n" +
                "• Example: Crystal helmet, enchanted robes");
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Reactive Effects", EditorStyles.boldLabel);
            
            DrawReactiveEffect("Thorns", "Deals damage back to attackers", "Good for tank builds");
            DrawReactiveEffect("Reflection", "Reflects damage back", "Powerful against high-damage enemies");
            DrawReactiveEffect("Healing", "Heals wearer when damaged", "Provides sustain in combat");
            DrawReactiveEffect("Stunning", "Chance to stun attackers", "Provides crowd control");
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Set Bonuses", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Armor pieces can be part of sets that provide bonuses when multiple pieces are equipped:\n" +
                "• Dragon Scale Set: +5 defense per piece\n" +
                "• Shadow Set: Stealth bonuses\n" +
                "• Crystal Set: Mana regeneration\n\n" +
                "Use consistent naming for set pieces to enable bonus detection.",
                MessageType.Info
            );
            
            //if (GUILayout.Button("Open Armor Creator", GUILayout.Height(30)))
            //{
            //    ModularArmorCreator.ShowWindow();
            //}
        }
        
        private void DrawExamples()
        {
            EditorGUILayout.LabelField("Item Examples", EditorStyles.boldLabel);
            
            EditorGUILayout.HelpBox(
                "Here are complete examples of items created with the modular system. " +
                "Use these as templates for your own creations.",
                MessageType.Info
            );
            
            EditorGUILayout.Space();
            
            DrawExample("Flaming Sword",
                "A melee weapon with fire effects",
                "• CharacterAnimationModule (0.0s): 'Attack_Sword_Swing1'\n" +
                "• AudioModule (0.05s): Metal whoosh sound\n" +
                "• SpriteAnimationModule (0.1s): Fire glow animation\n" +
                "• WeaponDamageModule (0.6s): 120% damage + fire particle\n" +
                "• AudioModule (0.6s): Sizzle sound",
                Color.red);
            
            DrawExample("Lightning Bow",
                "A ranged weapon with electric projectiles",
                "• CharacterAnimationModule (0.0s): 'Attack_Bow_Draw'\n" +
                "• SpriteAnimationModule (0.2s): Bow charge animation\n" +
                "• ProjectileModule (0.4s): Lightning arrow\n" +
                "• WeaponDamageModule (0.8s): AOE explosion\n" +
                "• AudioModule (0.8s): Thunder boom",
                Color.cyan);
            
            DrawExample("Healing Staff",
                "A support weapon that heals allies",
                "• CharacterAnimationModule (0.0s): 'Attack_Staff_Cast'\n" +
                "• AudioModule (0.2s): Magic chime\n" +
                "• WeaponDamageModule (0.6s): Negative damage (healing)\n" +
                "• Target: Ally instead of enemy",
                Color.green);
            
            DrawExample("Dragon Scale Armor",
                "Heavy armor with thorns effect",
                "• Defense: 15\n" +
                "• Effect: 25% damage reduction\n" +
                "• Reactive: 30% thorns damage\n" +
                "• Set Bonus: Dragon Scale Set (+5 defense per piece)",
                Color.magenta);
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Quick Creation Templates", EditorStyles.boldLabel);
            
            if (GUILayout.Button("Create Example Fire Sword"))
            {
                CreateExampleFireSword();
            }
            
            if (GUILayout.Button("Create Example Lightning Bow"))
            {
                CreateExampleLightningBow();
            }
            
            if (GUILayout.Button("Create Example Dragon Armor"))
            {
                CreateExampleDragonArmor();
            }
        }
        
        private void DrawBestPractices()
        {
            EditorGUILayout.LabelField("Best Practices", EditorStyles.boldLabel);
            
            EditorGUILayout.HelpBox(
                "Follow these guidelines to create high-quality, consistent items that work well " +
                "with the game's systems and provide good player experience.",
                MessageType.Info
            );
            
            EditorGUILayout.Space();
            
            DrawBestPractice("Timing Guidelines",
                "• Keep total duration between 0.8s - 1.2s for most weapons\n" +
                "• Character animation should start at 0.0s\n" +
                "• Damage application between 0.5s - 0.7s feels natural\n" +
                "• Audio feedback should be immediate (swing) and on impact (hit)\n" +
                "• Use the timing preview to verify your weapon feels good");
            
            DrawBestPractice("Performance Optimization",
                "• Limit particle effects to 2-3 seconds duration\n" +
                "• Use object pooling for frequently spawned projectiles\n" +
                "• Keep module count under 6 per weapon for best performance\n" +
                "• Prefer fewer, more complex modules over many simple ones\n" +
                "• Test weapons in combat scenarios, not just in isolation");
            
            DrawBestPractice("Balance Considerations",
                "• Higher damage should come with longer cooldowns\n" +
                "• AOE weapons should deal reduced damage per target\n" +
                "• Projectile weapons can have travel time as a balance factor\n" +
                "• Armor should provide meaningful but not overwhelming defense\n" +
                "• Reactive effects should be noticeable but not game-breaking");
            
            DrawBestPractice("Naming Conventions",
                "• Use descriptive, consistent names: 'FlameSlashEffect', not 'Effect1'\n" +
                "• Include weapon type in animation variations: 'Swing1', 'Thrust1'\n" +
                "• Module names should describe their function clearly\n" +
                "• Item IDs should be lowercase, no spaces: 'flamingsword'\n" +
                "• Set names should be consistent across all pieces");
            
            DrawBestPractice("Testing Checklist",
                "• Does the weapon timing feel responsive?\n" +
                "• Are all audio cues playing at the right moments?\n" +
                "• Do visual effects enhance rather than obscure gameplay?\n" +
                "• Is the damage output balanced for the weapon's cooldown?\n" +
                "• Does the weapon work correctly against multiple targets?\n" +
                "• Are there any performance issues or memory leaks?");
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Common Issues & Solutions", EditorStyles.boldLabel);
            
            DrawIssueSolution("Animation not playing",
                "• Check that the character has the required animation triggers\n" +
                "• Verify the animation variation name matches your character rig\n" +
                "• Ensure CharacterAnimationModule is first (priority 0)");
            
            DrawIssueSolution("Damage applying at wrong time",
                "• Adjust the damage module's activationTime\n" +
                "• Use the timing preview to visualize the timeline\n" +
                "• Consider the character animation's actual timing");
            
            DrawIssueSolution("Effects not spawning",
                "• Check that effect prefabs are assigned in the modules\n" +
                "• Verify the spawn positions are correct\n" +
                "• Ensure effects have appropriate lifetime/destruction");
        }
        
        // Helper methods for drawing formatted content
        private void DrawSystemComponent(string name, string description, string details)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(description);
            EditorGUILayout.LabelField(details, EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }
        
        private void DrawModuleInfo(string name, string description, Color color)
        {
            Color oldColor = GUI.color;
            GUI.color = color;
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUI.color = oldColor;
            
            EditorGUILayout.LabelField("?", GUILayout.Width(15));
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(description, EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
            
            EditorGUILayout.EndHorizontal();
        }
        
        private void DrawWeaponType(string name, string modules)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Typical Module Setup:");
            EditorGUILayout.SelectableLabel(modules, EditorStyles.miniLabel, GUILayout.Height(60));
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }
        
        private void DrawArmorType(string name, string details)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(name, EditorStyles.boldLabel);
            EditorGUILayout.SelectableLabel(details, EditorStyles.miniLabel, GUILayout.Height(60));
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }
        
        private void DrawReactiveEffect(string name, string effect, string usage)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(effect);
            EditorGUILayout.LabelField(usage, EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }
        
        private void DrawExample(string name, string description, string setup, Color color)
        {
            Color oldColor = GUI.backgroundColor;
            GUI.backgroundColor = color * 0.3f;
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUI.backgroundColor = oldColor;
            
            EditorGUILayout.LabelField(name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(description);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Module Setup:");
            EditorGUILayout.SelectableLabel(setup, EditorStyles.miniLabel, GUILayout.Height(80));
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }
        
        private void DrawBestPractice(string title, string content)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.SelectableLabel(content, EditorStyles.miniLabel, GUILayout.Height(80));
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }
        
        private void DrawIssueSolution(string issue, string solution)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Issue: " + issue, EditorStyles.boldLabel);
            EditorGUILayout.SelectableLabel(solution, EditorStyles.miniLabel, GUILayout.Height(60));
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }
        
        // Quick creation methods for examples
        private void CreateExampleFireSword()
        {
            var window = GetWindow<ModularWeaponCreator>();
            // Set up fire sword parameters and create
            Debug.Log("Opening Weapon Creator with Fire Sword template...");
        }
        
        private void CreateExampleLightningBow()
        {
            var window = GetWindow<ModularWeaponCreator>();
            // Set up lightning bow parameters and create
            Debug.Log("Opening Weapon Creator with Lightning Bow template...");
        }
        
        private void CreateExampleDragonArmor()
        {
            //var window = GetWindow<ModularArmorCreator>();
            // Set up dragon armor parameters and create
            Debug.Log("Opening Armor Creator with Dragon Armor template...");
        }
    }
}