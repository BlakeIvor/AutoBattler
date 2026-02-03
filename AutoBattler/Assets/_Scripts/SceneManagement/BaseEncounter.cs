using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;

/// <summary>
/// Main scene manager for REAL-TIME combat encounters.
/// Handles initialization, auto-targeting, and real-time combat logic.
/// </summary>
public class BaseEncounter : MonoBehaviour
{
    [Header("Combat Actors")]
    public CombatActor player;
    public List<CombatActor> enemies = new List<CombatActor>();
    
    [Header("UI - Action Buttons")]
    public Button primaryAttackButton;
    public Button secondaryAttackButton;
    public Image primaryWeaponIcon;
    public Image secondaryWeaponIcon;
    public TextMeshProUGUI primaryCooldownText;
    public TextMeshProUGUI secondaryCooldownText;
    
    [Header("UI - Combat Info")]
    public TextMeshProUGUI combatStatusText;
    public TextMeshProUGUI combatLogText;
    
    [Header("Combat Systems")]
    public UniversalActionTimer actionTimer; // Reference to the universal timer
    
    [Header("Settings")]
    public bool autoInitialize = true;
    
    // Systems
    public CooldownManager playerCooldownManager { get; private set; }
    public Dictionary<CombatActor, CooldownManager> enemyCooldownManagers { get; private set; } = new Dictionary<CombatActor, CooldownManager>();
    private CombatActor selectedTarget;
    
    // Turn management
    private Queue<CombatActor> turnQueue = new Queue<CombatActor>();
    private CombatActor currentActor;
    
    // State
    private bool isInitialized = false;
    private bool combatActive = false;
    private bool isVictory = false;
    private bool isDefeat = false;
    
    private void Start()
    {
        GlobalDebugger.Log("[BaseEncounter] Starting combat scene...");
        
        // Find action timer if not assigned
        if (actionTimer == null)
            actionTimer = FindFirstObjectByType<UniversalActionTimer>();
        
        // Check if GameManager is ready
        if (GameManager.Instance != null && GameManager.Instance.IsReady)
        {
            GlobalDebugger.Log("[BaseEncounter] GameManager ready, initializing combat");
            OnGameReady();
        }
        else
        {
            GlobalDebugger.Log("[BaseEncounter] Waiting for GameManager...");
            GameManager.OnGameReady += OnGameReady;
        }
    }
    
    private void OnDestroy()
    {
        GameManager.OnGameReady -= OnGameReady;
    }
    
    /// <summary>
    /// Called when GameManager is ready
    /// </summary>
    private void OnGameReady()
    {
        GlobalDebugger.Log("[BaseEncounter] Game systems ready!");
        GameManager.OnGameReady -= OnGameReady;
        
        if (autoInitialize)
        {
            InitializeCombat();
        }
    }
    
    /// <summary>
    /// Initialize combat encounter
    /// </summary>
    public void InitializeCombat()
    {
        if (isInitialized)
        {
            GlobalDebugger.Log("[BaseEncounter] Already initialized!");
            return;
        }
        
        GlobalDebugger.Log("[BaseEncounter] === INITIALIZING REAL-TIME COMBAT ===");
        
        // Initialize cooldown managers
        playerCooldownManager = new CooldownManager();
        
        foreach (var enemy in enemies)
        {
            if (enemy != null)
            {
                enemyCooldownManagers[enemy] = new CooldownManager();
            }
        }
        
        // Setup player from PlayerEquipped data
        SetupPlayer();
        
        // Initialize all actors
        if (player != null)
        {
            player.Initialize();
        }
        
        foreach (var enemy in enemies)
        {
            if (enemy != null)
            {
                enemy.Initialize();
            }
        }
        
        // Setup UI
        SetupUI();
        
        // Start combat
        StartCombat();
        
        isInitialized = true;
        GlobalDebugger.Log("[BaseEncounter] Combat initialized successfully");
    }
    
    /// <summary>
    /// Setup player actor with equipment from PlayerEquipped
    /// </summary>
    private void SetupPlayer()
    {
        if (player == null)
        {
            GlobalDebugger.Log("[BaseEncounter] ERROR: Player actor not assigned!");
            return;
        }
        
        player.isPlayer = true;
        player.actorName = "Player";
        
        // First try to get equipment from PlayerAccount saved data
        if (PlayerAccount.instance != null && PlayerAccount.instance.playerData != null)
        {
            GlobalDebugger.Log("[BaseEncounter] Loading player equipment from saved data...");
            
            string[] equippedItems = PlayerAccount.instance.playerData.equippedItems;
            if (equippedItems != null && equippedItems.Length > 0)
            {
                GlobalDebugger.Log($"[BaseEncounter] Found {equippedItems.Length} equipped items in PlayerData");
                
                // Parse equipped items directly into player actor
                foreach (string itemEntry in equippedItems)
                {
                    if (string.IsNullOrEmpty(itemEntry)) continue;
                    
                    string[] parts = itemEntry.Split(':');
                    if (parts.Length != 2) continue;
                    
                    string slotType = parts[0];
                    string itemID = parts[1];
                    
                    GlobalDebugger.Log($"[BaseEncounter] Loading {slotType}: {itemID}");
                    
                    switch (slotType)
                    {
                        case "Helmet":
                            player.helmetID = itemID;
                            break;
                        case "Primary":
                            player.primaryID = itemID;
                            break;
                        case "Secondary":
                            player.secondaryID = itemID;
                            break;
                        case "Armor":
                            player.armorID = itemID;
                            break;
                        case "Boots":
                            player.bootsID = itemID;
                            break;
                    }
                }
            }
            else
            {
                GlobalDebugger.Log("[BaseEncounter] No saved equipped items found in PlayerData");
            }
        }
        else
        {
            GlobalDebugger.Log("[BaseEncounter] PlayerAccount not available");
        }
        
        // Fallback: Try to get from PlayerEquipped if it exists
        if (PlayerEquipped.Instance != null)
        {
            GlobalDebugger.Log("[BaseEncounter] PlayerEquipped Instance found, loading from it as well");
            
            if (PlayerEquipped.Instance.helmet != null && string.IsNullOrEmpty(player.helmetID))
            {
                player.helmetID = PlayerEquipped.Instance.helmet.itemID;
                GlobalDebugger.Log($"[BaseEncounter] Loaded helmet from PlayerEquipped: {player.helmetID}");
            }
            if (PlayerEquipped.Instance.primary != null && string.IsNullOrEmpty(player.primaryID))
            {
                player.primaryID = PlayerEquipped.Instance.primary.itemID;
                GlobalDebugger.Log($"[BaseEncounter] Loaded primary from PlayerEquipped: {player.primaryID}");
            }
            if (PlayerEquipped.Instance.secondary != null && string.IsNullOrEmpty(player.secondaryID))
            {
                player.secondaryID = PlayerEquipped.Instance.secondary.itemID;
                GlobalDebugger.Log($"[BaseEncounter] Loaded secondary from PlayerEquipped: {player.secondaryID}");
            }
            if (PlayerEquipped.Instance.armor != null && string.IsNullOrEmpty(player.armorID))
            {
                player.armorID = PlayerEquipped.Instance.armor.itemID;
                GlobalDebugger.Log($"[BaseEncounter] Loaded armor from PlayerEquipped: {player.armorID}");
            }
            if (PlayerEquipped.Instance.boots != null && string.IsNullOrEmpty(player.bootsID))
            {
                player.bootsID = PlayerEquipped.Instance.boots.itemID;
                GlobalDebugger.Log($"[BaseEncounter] Loaded boots from PlayerEquipped: {player.bootsID}");
            }
        }
        else
        {
            GlobalDebugger.Log("[BaseEncounter] PlayerEquipped Instance not available");
        }
        
        GlobalDebugger.Log($"[BaseEncounter] Player equipment loaded");
    }
    
    private void SetupUI()
    {
        if (primaryAttackButton != null)
        {
            primaryAttackButton.onClick.AddListener(() => OnPrimaryAttackClicked());
            
            if (primaryWeaponIcon != null && player != null)
            {
                Sprite icon = player.GetWeaponIcon(true);
                if (icon != null)
                {
                    primaryWeaponIcon.sprite = icon;
                    primaryWeaponIcon.enabled = true;
                }
            }
        }
        
        if (secondaryAttackButton != null)
        {
            secondaryAttackButton.onClick.AddListener(() => OnSecondaryAttackClicked());
            
            if (secondaryWeaponIcon != null && player != null)
            {
                Sprite icon = player.GetWeaponIcon(false);
                if (icon != null)
                {
                    secondaryWeaponIcon.sprite = icon;
                    secondaryWeaponIcon.enabled = true;
                }
            }
        }
        
        UpdateCombatStatusUI();
    }
    
    private void StartCombat()
    {
        GlobalDebugger.Log("[BaseEncounter] === TURN-BASED COMBAT START ===");
        AddToCombatLog("Combat begins!");
        
        AutoSelectFirstEnemy();
        
        // Build turn queue with all alive actors
        BuildTurnQueue();
        
        combatActive = true;
        UpdateCombatStatusUI();
        
        // Start first turn
        ProcessNextTurn();
    }
    
    private void BuildTurnQueue()
    {
        turnQueue.Clear();
        
        // Add player first
        if (player != null && player.IsAlive)
        {
            turnQueue.Enqueue(player);
        }
        
        // Add all alive enemies
        foreach (var enemy in enemies)
        {
            if (enemy != null && enemy.IsAlive)
            {
                turnQueue.Enqueue(enemy);
            }
        }
        
        GlobalDebugger.Log($"[BaseEncounter] Built turn queue with {turnQueue.Count} actors");
    }
    
    private void ProcessNextTurn()
    {
        if (!combatActive || isVictory || isDefeat) return;
        
        // Rebuild turn queue if empty (new round)
        if (turnQueue.Count == 0)
        {
            BuildTurnQueue();
            
            // If still no actors, something is wrong
            if (turnQueue.Count == 0)
            {
                GlobalDebugger.Log("[BaseEncounter] No actors available for turns!");
                return;
            }
        }
        
        // Get next actor
        currentActor = turnQueue.Dequeue();
        
        // Skip if actor died during combat
        if (currentActor == null || !currentActor.IsAlive)
        {
            ProcessNextTurn();
            return;
        }
        
        // Update target selection if needed
        if (selectedTarget != null && !selectedTarget.IsAlive)
        {
            AutoSelectFirstEnemy();
        }
        
        // Start timer for current actor
        if (actionTimer != null)
        {
            actionTimer.StartTurn(currentActor);
        }
        
        GlobalDebugger.Log($"[BaseEncounter] Starting turn for {currentActor.actorName}");
        AddToCombatLog($"{currentActor.actorName}'s turn begins!");
        
        // Update UI to reflect current turn
        UpdateCombatStatusUI();
        UpdateButtonStates();
    }
    
    private void AutoSelectFirstEnemy()
    {
        CombatActor firstAlive = enemies.FirstOrDefault(e => e != null && e.IsAlive);
        if (firstAlive != null)
        {
            SetSelectedTarget(firstAlive);
            GlobalDebugger.Log($"[BaseEncounter] Auto-selected first enemy: {firstAlive.actorName}");
        }
    }
    
    private void SetSelectedTarget(CombatActor newTarget)
    {
        if (selectedTarget != null)
        {
            selectedTarget.SetSelected(false);
        }
        
        selectedTarget = newTarget;
        if (selectedTarget != null)
        {
            selectedTarget.SetSelected(true);
            AddToCombatLog($"Targeting: {selectedTarget.actorName}");
        }
    }
    
    private void Update()
    {
        if (!isInitialized || !combatActive) return;
        
        // Only update UI in turn-based mode, no real-time cooldowns or AI
        UpdateCooldownUI();
        
        if (selectedTarget != null && !selectedTarget.IsAlive)
        {
            AutoSelectFirstEnemy();
        }
    }
    
    private void OnPrimaryAttackClicked()
    {
        if (!combatActive || isVictory || isDefeat)
        {
            GlobalDebugger.Log("[BaseEncounter] Combat not active!");
            return;
        }
        
        if (currentActor == null || !currentActor.isPlayer)
        {
            GlobalDebugger.Log("[BaseEncounter] Not player's turn!");
            return;
        }
        
        if (!playerCooldownManager.IsPrimaryReady)
        {
            GlobalDebugger.Log("[BaseEncounter] Primary weapon on cooldown!");
            return;
        }
        
        if (selectedTarget == null || !selectedTarget.IsAlive)
        {
            GlobalDebugger.Log("[BaseEncounter] No valid target!");
            AutoSelectFirstEnemy();
            return;
        }
        
        // Create action and send to timer
        var action = new CombatAction(player, selectedTarget, true);
        if (actionTimer != null)
        {
            actionTimer.SetPendingAction(action);
        }
    }
    
    private void OnSecondaryAttackClicked()
    {
        if (!combatActive || isVictory || isDefeat)
        {
            GlobalDebugger.Log("[BaseEncounter] Combat not active!");
            return;
        }
        
        if (currentActor == null || !currentActor.isPlayer)
        {
            GlobalDebugger.Log("[BaseEncounter] Not player's turn!");
            return;
        }
        
        if (!playerCooldownManager.IsSecondaryReady)
        {
            GlobalDebugger.Log("[BaseEncounter] Secondary weapon on cooldown!");
            return;
        }
        
        if (selectedTarget == null || !selectedTarget.IsAlive)
        {
            GlobalDebugger.Log("[BaseEncounter] No valid target!");
            AutoSelectFirstEnemy();
            return;
        }
        
        // Create action and send to timer
        var action = new CombatAction(player, selectedTarget, false);
        if (actionTimer != null)
        {
            actionTimer.SetPendingAction(action);
        }
    }
    
    public void OnEnemyClicked(CombatActor enemy)
    {
        if (!combatActive || isVictory || isDefeat)
        {
            return;
        }
        
        if (!enemy.IsAlive)
        {
            GlobalDebugger.Log($"[BaseEncounter] Cannot target dead enemy: {enemy.actorName}");
            AddToCombatLog($"{enemy.actorName} is already defeated!");
            return;
        }
        
        GlobalDebugger.Log($"[BaseEncounter] Player manually selected target: {enemy.actorName}");
        SetSelectedTarget(enemy);
    }
    
    // Remove old ExecutePlayerAttack method - actions now go through UniversalActionTimer
    
    private bool CheckVictory()
    {
        return enemies.All(e => e == null || !e.IsAlive);
    }
    
    private bool CheckDefeat()
    {
        return !player.IsAlive;
    }
    
    private void OnVictory()
    {
        if (isVictory) return;
        
        isVictory = true;
        combatActive = false;
        
        GlobalDebugger.Log("[BaseEncounter] === VICTORY ===");
        AddToCombatLog("VICTORY! All enemies defeated!");
        UpdateCombatStatusUI();
        
        // Stop the timer
        if (actionTimer != null)
        {
            actionTimer.StopTimer();
        }
        
        if (primaryAttackButton != null)
            primaryAttackButton.interactable = false;
        if (secondaryAttackButton != null)
            secondaryAttackButton.interactable = false;
    }
    
    private void OnDefeat()
    {
        if (isDefeat) return;
        
        isDefeat = true;
        combatActive = false;
        
        GlobalDebugger.Log("[BaseEncounter] === DEFEAT ===");
        AddToCombatLog("DEFEAT! You have been defeated!");
        UpdateCombatStatusUI();
        
        // Stop the timer
        if (actionTimer != null)
        {
            actionTimer.StopTimer();
        }
        
        if (primaryAttackButton != null)
            primaryAttackButton.interactable = false;
        if (secondaryAttackButton != null)
            secondaryAttackButton.interactable = false;
    }
    
    private void UpdateCombatStatusUI()
    {
        if (combatStatusText == null) return;
        
        if (isVictory)
        {
            combatStatusText.text = "VICTORY!";
            combatStatusText.color = Color.yellow;
        }
        else if (isDefeat)
        {
            combatStatusText.text = "DEFEAT";
            combatStatusText.color = Color.gray;
        }
        else if (combatActive)
        {
            string statusText = "COMBAT ACTIVE";
            if (currentActor != null)
            {
                statusText += $" - {currentActor.actorName}'s Turn";
            }
            combatStatusText.text = statusText;
            combatStatusText.color = Color.green;
        }
        else
        {
            combatStatusText.text = "INITIALIZING...";
            combatStatusText.color = Color.white;
        }
    }
    
    private void UpdateCooldownUI()
    {
        if (primaryCooldownText != null)
        {
            if (playerCooldownManager.IsPrimaryReady)
            {
                primaryCooldownText.text = "READY";
                primaryCooldownText.color = Color.green;
            }
            else
            {
                primaryCooldownText.text = $"{playerCooldownManager.PrimaryCooldown:F1}s";
                primaryCooldownText.color = Color.yellow;
            }
        }
        
        if (secondaryCooldownText != null)
        {
            if (playerCooldownManager.IsSecondaryReady)
            {
                secondaryCooldownText.text = "READY";
                secondaryCooldownText.color = Color.green;
            }
            else
            {
                secondaryCooldownText.text = $"{playerCooldownManager.SecondaryCooldown:F1}s";
                secondaryCooldownText.color = Color.yellow;
            }
        }
    }
    
    private void UpdateButtonStates()
    {
        bool canAttack = combatActive && !isVictory && !isDefeat && 
                        currentActor != null && currentActor.isPlayer && currentActor.IsAlive;
        
        if (primaryAttackButton != null)
        {
            primaryAttackButton.interactable = canAttack && playerCooldownManager.IsPrimaryReady;
        }
        
        if (secondaryAttackButton != null)
        {
            secondaryAttackButton.interactable = canAttack && playerCooldownManager.IsSecondaryReady;
        }
    }
    
    public void AddToCombatLog(string message)
    {
        GlobalDebugger.Log($"[Combat Log] {message}");
        
        if (combatLogText != null)
        {
            combatLogText.text = message + "\n" + combatLogText.text;
            
            string[] lines = combatLogText.text.Split('\n');
            if (lines.Length > 10)
            {
                combatLogText.text = string.Join("\n", lines, 0, 10);
            }
        }
    }
    
    public CooldownManager GetCooldownManager(CombatActor actor)
    {
        if (actor == null) return null;
        
        if (actor.isPlayer)
        {
            return playerCooldownManager;
        }
        else if (enemyCooldownManagers.ContainsKey(actor))
        {
            return enemyCooldownManagers[actor];
        }
        
        return null;
    }
    
    public void OnTurnComplete()
    {
        GlobalDebugger.Log("[BaseEncounter] Turn completed");
        
        // Check victory/defeat conditions
        if (CheckVictory())
        {
            OnVictory();
            return;
        }
        
        if (CheckDefeat())
        {
            OnDefeat();
            return;
        }
        
        // Update UI
        UpdateCooldownUI();
        UpdateButtonStates();
        
        // Move to next turn
        ProcessNextTurn();
    }
}
