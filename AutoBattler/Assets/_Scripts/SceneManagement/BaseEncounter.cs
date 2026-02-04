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
    
    [Header("Settings")]
    public bool autoInitialize = true;

    [Header("Wave System")]
    public Transform spawnPoint;
    private List<EnemyWave> remainingWaves = new List<EnemyWave>();
    
    // Systems
    private CooldownManager playerCooldownManager;
    private Dictionary<CombatActor, CooldownManager> enemyCooldownManagers = new Dictionary<CombatActor, CooldownManager>();
    private CombatActor selectedTarget;
    
    // State
    private bool isInitialized = false;
    private bool combatActive = false;
    private bool isVictory = false;
    private bool isDefeat = false;
    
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

        lists wavesList = GetComponent<lists>();

        InitializeWavePool();
        enemies.Clear();
        enemyCooldownManagers.Clear();
        SpawnRandomWave();
        


        GlobalDebugger.Log("[BaseEncounter] === INITIALIZING REAL-TIME COMBAT ===");
        
        // Initialize cooldown managers
        playerCooldownManager = new CooldownManager();
        
        
        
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
        GlobalDebugger.Log("[BaseEncounter] === REAL-TIME COMBAT START ===");
        AddToCombatLog("Combat begins!");
        
        AutoSelectFirstEnemy();
        
        combatActive = true;
        UpdateCombatStatusUI();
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
        if (Input.GetKeyDown(KeyCode.N))
        {
            GlobalDebugger.Log("[DEBUG] Force spawn next wave");
            foreach (var e in enemies)
                {
                    if (e != null)
                        Destroy(e.gameObject);
                }
            enemies.Clear();
            enemyCooldownManagers.Clear();
            SpawnRandomWave();
            AutoSelectFirstEnemy();
            combatActive = true;
            isVictory = false;
            isDefeat = false;
            UpdateCombatStatusUI();
        }

        if (!isInitialized || !combatActive) return;
        
        playerCooldownManager.Update(Time.deltaTime);
        
        foreach (var enemy in enemies)
        {
            if (enemy == null || !enemy.IsAlive) continue;
            
            if (enemyCooldownManagers.TryGetValue(enemy, out var cooldownManager))
            {
                cooldownManager.Update(Time.deltaTime);
                ProcessEnemyAI(enemy, cooldownManager);
            }
        }
        
        UpdateCooldownUI();
        UpdateButtonStates();
        
        if (selectedTarget != null && !selectedTarget.IsAlive)
        {
            AutoSelectFirstEnemy();
        }
    }
    
    private void ProcessEnemyAI(CombatActor enemy, CooldownManager cooldownManager)
    {
        if (!player.IsAlive || isVictory || isDefeat) return;
        
        bool useSecondary = cooldownManager.IsSecondaryReady;
        bool usePrimary = !useSecondary && cooldownManager.IsPrimaryReady;
        
        if (useSecondary || usePrimary)
        {
            ExecuteEnemyAttack(enemy, cooldownManager, useSecondary);
        }
    }
    
    private void ExecuteEnemyAttack(CombatActor enemy, CooldownManager cooldownManager, bool useSecondary)
    {
        var action = new CombatAction(enemy, player, !useSecondary);
        action.Execute();
        
        if (useSecondary)
        {
            cooldownManager.SetSecondaryCooldown(action.cooldown);
            AddToCombatLog($"{enemy.actorName} attacks with Secondary for {action.damage} damage!");
        }
        else
        {
            cooldownManager.SetPrimaryCooldown(action.cooldown);
            AddToCombatLog($"{enemy.actorName} attacks with Primary for {action.damage} damage!");
        }
        
        if (!player.IsAlive)
        {
            OnDefeat();
        }
    }
    
    private void OnPrimaryAttackClicked()
    {
        if (!combatActive || isVictory || isDefeat)
        {
            GlobalDebugger.Log("[BaseEncounter] Combat not active!");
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
        
        ExecutePlayerAttack(true);
    }
    
    private void OnSecondaryAttackClicked()
    {
        if (!combatActive || isVictory || isDefeat)
        {
            GlobalDebugger.Log("[BaseEncounter] Combat not active!");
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
        
        ExecutePlayerAttack(false);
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
    
    private void ExecutePlayerAttack(bool usePrimary)
    {
        if (selectedTarget == null)
        {
            GlobalDebugger.Log("[BaseEncounter] ERROR: No target selected!");
            return;
        }
        
        var action = new CombatAction(player, selectedTarget, usePrimary);
        action.Execute();
        
        if (usePrimary)
        {
            playerCooldownManager.SetPrimaryCooldown(action.cooldown);
        }
        else
        {
            playerCooldownManager.SetSecondaryCooldown(action.cooldown);
        }
        
        string weaponType = usePrimary ? "Primary" : "Secondary";
        AddToCombatLog($"Player attacks {selectedTarget.actorName} with {weaponType} for {action.damage} damage!");
        
        if (CheckVictory())
        {
            OnVictory();
        }
    }
    
    private bool CheckVictory()
    {
        return enemies.All(e => e == null || !e.IsAlive);
    }
    
    private void OnVictory()
    {
         GlobalDebugger.Log("[DEBUG] Victory triggered — but NOT ending combat");

        // destroy exisitng enemies
        foreach (var e in enemies)
            if (e != null)
                Destroy(e.gameObject);

        enemies.Clear();
        enemyCooldownManagers.Clear();
        selectedTarget = null;

        // spawn next wave
        SpawnRandomWave();

        AutoSelectFirstEnemy();

        // reset combat state
        combatActive = true;
        isVictory = false;
        isDefeat = false;

        UpdateCombatStatusUI();
    }
    
    private void OnDefeat()
    {
        if (isDefeat) return;
        
        isDefeat = true;
        combatActive = false;
        
        GlobalDebugger.Log("[BaseEncounter] === DEFEAT ===");
        AddToCombatLog("DEFEAT! You have been defeated!");
        UpdateCombatStatusUI();
        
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
            combatStatusText.text = "COMBAT ACTIVE";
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
        bool canAttack = combatActive && !isVictory && !isDefeat && player.IsAlive;
        
        if (primaryAttackButton != null)
        {
            primaryAttackButton.interactable = canAttack && playerCooldownManager.IsPrimaryReady;
        }
        
        if (secondaryAttackButton != null)
        {
            secondaryAttackButton.interactable = canAttack && playerCooldownManager.IsSecondaryReady;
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

    private void InitializeWavePool()   
    {
    lists wavesList = GetComponent<lists>();
    if (wavesList != null && wavesList.allWaves != null)
        {
         remainingWaves = new List<EnemyWave>(wavesList.allWaves);
         GlobalDebugger.Log($"[BaseEncounter] Wave pool initialized: {remainingWaves.Count} waves");
        }
    }

    private void SpawnRandomWave()
    {
        if (remainingWaves.Count == 0)
        {
            GlobalDebugger.Log("[BaseEncounter] No waves left!");
            return;
        }
        
        int randomIndex = Random.Range(0, remainingWaves.Count);
        EnemyWave wave = remainingWaves[randomIndex];
        
        GlobalDebugger.Log($"[BaseEncounter] Spawning wave with {wave.enemies.Count} enemies");
        
        foreach (GameObject enemyPrefab in wave.enemies)
        {
            if (enemyPrefab == null) continue;
            
            Vector2 offset2D = Random.insideUnitCircle * 1.5f;   // radius
            Vector3 offset = new Vector3(offset2D.x, 0f, offset2D.y);

            Vector3 basePos = spawnPoint != null ? spawnPoint.position : Vector3.zero;
            Vector3 pos = basePos + offset;

            GameObject obj = Instantiate(enemyPrefab, pos, Quaternion.identity);
            
            CombatActor actor = obj.GetComponent<CombatActor>();
            if (actor != null)
            {
                enemies.Add(actor);
                
                enemyCooldownManagers[actor] = new CooldownManager();
            }
        }
        
        
        remainingWaves.RemoveAt(randomIndex);
    }

}
