using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Main scene manager for combat encounters.
/// Handles initialization, turn flow, and combat logic.
/// Follows GameManager pattern from CharacterEquipmentScene.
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
    
    [Header("UI - Turn Info")]
    public TextMeshProUGUI turnInfoText;
    public TextMeshProUGUI combatLogText;
    
    [Header("Settings")]
    public bool autoInitialize = true;
    public float enemyTurnDelay = 1.5f;
    
    // Systems
    private TurnManager turnManager;
    private CooldownManager cooldownManager;
    private CombatActor selectedTarget;
    
    // State
    private bool isInitialized = false;
    private bool waitingForTarget = false;
    private bool usePrimaryForNextAttack = true;
    
    private void Start()
    {
        GlobalDebugger.Log("[BaseEncounter] Starting combat scene...");
        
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
        
        GlobalDebugger.Log("[BaseEncounter] === INITIALIZING COMBAT ===");
        
        // Initialize systems
        turnManager = gameObject.AddComponent<TurnManager>();
        cooldownManager = new CooldownManager();
        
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
        
        // Fallback: Try to get from PlayerEquipped if it exists (e.g., when coming from equipment scene)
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
            GlobalDebugger.Log("[BaseEncounter] PlayerEquipped Instance not available (this is normal for combat scene)");
        }
        
        // Log final equipment state
        GlobalDebugger.Log($"[BaseEncounter] Player equipment loaded - Helmet: {player.helmetID}, Primary: {player.primaryID}, Secondary: {player.secondaryID}, Armor: {player.armorID}, Boots: {player.bootsID}");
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
        
        UpdateTurnInfoUI();
    }
    
    private void StartCombat()
    {
        GlobalDebugger.Log("[BaseEncounter] === COMBAT START ===");
        AddToCombatLog("Combat begins!");
        
        turnManager.StartPlayerTurn(player);
        UpdateTurnInfoUI();
    }
    
    private void Update()
    {
        if (!isInitialized) return;
        
        cooldownManager.Update(Time.deltaTime);
        UpdateCooldownUI();
        
        UpdateButtonStates();
    }
    
    private void OnPrimaryAttackClicked()
    {
        if (!turnManager.CanPlayerAct())
        {
            GlobalDebugger.Log("[BaseEncounter] Not player's turn!");
            return;
        }
        
        if (!cooldownManager.IsPrimaryReady)
        {
            GlobalDebugger.Log("[BaseEncounter] Primary weapon on cooldown!");
            return;
        }
        
        GlobalDebugger.Log("[BaseEncounter] Primary attack selected, choose target");
        usePrimaryForNextAttack = true;
        waitingForTarget = true;
        AddToCombatLog("Click an enemy to attack...");
    }
    
    private void OnSecondaryAttackClicked()
    {
        if (!turnManager.CanPlayerAct())
        {
            GlobalDebugger.Log("[BaseEncounter] Not player's turn!");
            return;
        }
        
        if (!cooldownManager.IsSecondaryReady)
        {
            GlobalDebugger.Log("[BaseEncounter] Secondary weapon on cooldown!");
            return;
        }
        
        GlobalDebugger.Log("[BaseEncounter] Secondary attack selected, choose target");
        usePrimaryForNextAttack = false;
        waitingForTarget = true;
        AddToCombatLog("Click an enemy to attack...");
    }
    
    public void OnEnemyClicked(CombatActor enemy)
    {
        if (!waitingForTarget)
        {
            GlobalDebugger.Log($"[BaseEncounter] Not waiting for target, ignoring click on {enemy.actorName}");
            return;
        }
        
        if (!enemy.IsAlive)
        {
            GlobalDebugger.Log($"[BaseEncounter] Cannot target dead enemy: {enemy.actorName}");
            AddToCombatLog($"{enemy.actorName} is already defeated!");
            return;
        }
        
        GlobalDebugger.Log($"[BaseEncounter] Target selected: {enemy.actorName}");
        
        if (selectedTarget != null)
        {
            selectedTarget.SetSelected(false);
        }
        
        selectedTarget = enemy;
        selectedTarget.SetSelected(true);
        
        waitingForTarget = false;
        ExecutePlayerAttack();
    }
    
    private void ExecutePlayerAttack()
    {
        if (selectedTarget == null)
        {
            GlobalDebugger.Log("[BaseEncounter] ERROR: No target selected!");
            return;
        }
        
        turnManager.SetProcessing();
        
        var action = new CombatAction(player, selectedTarget, usePrimaryForNextAttack);
        action.Execute();
        
        if (usePrimaryForNextAttack)
        {
            cooldownManager.SetPrimaryCooldown(action.cooldown);
        }
        else
        {
            cooldownManager.SetSecondaryCooldown(action.cooldown);
        }
        
        string weaponType = usePrimaryForNextAttack ? "Primary" : "Secondary";
        AddToCombatLog($"Player attacks {selectedTarget.actorName} with {weaponType} for {action.damage} damage!");
        
        selectedTarget.SetSelected(false);
        selectedTarget = null;
        
        if (turnManager.CheckVictory(enemies))
        {
            OnVictory();
            return;
        }
        
        StartCoroutine(EnemyTurnSequence());
    }
    
    private IEnumerator EnemyTurnSequence()
    {
        yield return new WaitForSeconds(0.5f);
        
        turnManager.StartEnemyTurn(enemies);
        UpdateTurnInfoUI();
        
        foreach (var enemy in enemies)
        {
            if (!enemy.IsAlive) continue;
            
            yield return new WaitForSeconds(enemyTurnDelay);
            
            GlobalDebugger.Log($"[BaseEncounter] {enemy.actorName} attacking!");
            
            var action = new CombatAction(enemy, player, true);
            action.Execute();
            
            AddToCombatLog($"{enemy.actorName} attacks for {action.damage} damage!");
            
            if (turnManager.CheckDefeat(player))
            {
                OnDefeat();
                yield break;
            }
        }
        
        yield return new WaitForSeconds(0.5f);
        turnManager.StartPlayerTurn(player);
        UpdateTurnInfoUI();
        AddToCombatLog("Your turn!");
    }
    
    private void OnVictory()
    {
        GlobalDebugger.Log("[BaseEncounter] === VICTORY ===");
        AddToCombatLog("VICTORY! All enemies defeated!");
        UpdateTurnInfoUI();
        
        if (primaryAttackButton != null)
            primaryAttackButton.interactable = false;
        if (secondaryAttackButton != null)
            secondaryAttackButton.interactable = false;
    }
    
    private void OnDefeat()
    {
        GlobalDebugger.Log("[BaseEncounter] === DEFEAT ===");
        AddToCombatLog("DEFEAT! You have been defeated!");
        UpdateTurnInfoUI();
        
        if (primaryAttackButton != null)
            primaryAttackButton.interactable = false;
        if (secondaryAttackButton != null)
            secondaryAttackButton.interactable = false;
    }
    
    private void UpdateTurnInfoUI()
    {
        if (turnInfoText == null) return;
        
        switch (turnManager.CurrentState)
        {
            case TurnManager.TurnState.PlayerTurn:
                turnInfoText.text = "YOUR TURN";
                turnInfoText.color = Color.green;
                break;
            case TurnManager.TurnState.EnemyTurn:
                turnInfoText.text = "ENEMY TURN";
                turnInfoText.color = Color.red;
                break;
            case TurnManager.TurnState.Victory:
                turnInfoText.text = "VICTORY!";
                turnInfoText.color = Color.yellow;
                break;
            case TurnManager.TurnState.Defeat:
                turnInfoText.text = "DEFEAT";
                turnInfoText.color = Color.gray;
                break;
        }
    }
    
    private void UpdateCooldownUI()
    {
        if (primaryCooldownText != null)
        {
            if (cooldownManager.IsPrimaryReady)
            {
                primaryCooldownText.text = "READY";
            }
            else
            {
                primaryCooldownText.text = $"{cooldownManager.PrimaryCooldown:F1}s";
            }
        }
        
        if (secondaryCooldownText != null)
        {
            if (cooldownManager.IsSecondaryReady)
            {
                secondaryCooldownText.text = "READY";
            }
            else
            {
                secondaryCooldownText.text = $"{cooldownManager.SecondaryCooldown:F1}s";
            }
        }
    }
    
    private void UpdateButtonStates()
    {
        bool canAct = turnManager.CanPlayerAct() && !waitingForTarget;
        
        if (primaryAttackButton != null)
        {
            primaryAttackButton.interactable = canAct && cooldownManager.IsPrimaryReady;
        }
        
        if (secondaryAttackButton != null)
        {
            secondaryAttackButton.interactable = canAct && cooldownManager.IsSecondaryReady;
        }
    }
    
    private void AddToCombatLog(string message)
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
}
