using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine.SceneManagement;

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
    
    [Header("Independent Timer Settings")]
    public float playerActionInterval = 3f;
    public float enemyActionInterval = 5f;
    public GameObject[] playerTimeIndicators = new GameObject[3];
    
    [Header("Wave System")]
    public Transform spawnPoint;
    private List<EnemyWave> remainingWaves = new List<EnemyWave>();
    
    [Header("Settings")]
    public bool autoInitialize = true;
    
    [Tooltip("Scene to load after victory (all waves defeated)")]
    public string victorySceneName = "Rewards";
    
    // Independent timer state
    private float playerTimer;
    private bool playerTimerActive = false;
    private CombatAction playerPendingAction = null;
    private Dictionary<CombatActor, float> enemyTimers = new Dictionary<CombatActor, float>();
    private Dictionary<CombatActor, bool> enemyTimersActive = new Dictionary<CombatActor, bool>();
    private Dictionary<CombatActor, CombatAction> enemyPendingActions = new Dictionary<CombatActor, CombatAction>();
    
    // Systems
    public CooldownManager playerCooldownManager { get; private set; }
    public Dictionary<CombatActor, CooldownManager> enemyCooldownManagers { get; private set; } = new Dictionary<CombatActor, CooldownManager>();
    private CombatActor selectedTarget;
    
    // State
    private bool isInitialized = false;
    private bool combatActive = false;
    private bool isVictory = false;
    private bool isDefeat = false;
    
    private void Start()
    {
        // Check if GameManager is ready
        if (GameManager.Instance != null && GameManager.Instance.IsReady)
        {
            OnGameReady();
        }
        else
        {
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
        GameManager.OnGameReady -= OnGameReady;
        
        if (autoInitialize)
        {
            InitializeCombat();
        }
    }
    
    /// <summary>
    /// Initialize combat encounter with independent timers and wave system
    /// </summary>
    public void InitializeCombat()
    {
        if (isInitialized)
        {
            Debug.LogWarning("[BaseEncounter] Already initialized!");
            return;
        }
        
        
        // Initialize wave pool and spawn first wave
        InitializeWavePool();
        enemies.Clear();
        enemyCooldownManagers.Clear();
        SpawnRandomWave();
        
        // Initialize cooldown managers for all actors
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
        
        // Start independent timer combat
        StartIndependentCombat();
        
        isInitialized = true;
    }
    
    /// <summary>
    /// Initialize the wave pool from the lists component
    /// </summary>
    private void InitializeWavePool()   
    {
        lists wavesList = GetComponent<lists>();
        if (wavesList != null && wavesList.allWaves != null)
        {
            remainingWaves = new List<EnemyWave>(wavesList.allWaves);
        }
        else
        {
            Debug.LogWarning("[BaseEncounter] No waves list found or waves are empty!");
        }
    }

    /// <summary>
    /// Spawn a random wave of enemies from the wave pool
    /// </summary>
    private void SpawnRandomWave()
    {
        if (remainingWaves.Count == 0)
        {
            Debug.LogWarning("[BaseEncounter] No waves left!");
            return;
        }
        
        int randomIndex = Random.Range(0, remainingWaves.Count);
        EnemyWave wave = remainingWaves[randomIndex];
        
        Debug.Log($"[BaseEncounter] Spawning wave with {wave.enemies.Count} enemies");
        AddToCombatLog($"New wave incoming! {wave.enemies.Count} enemies!");
        
        foreach (GameObject enemyPrefab in wave.enemies)
        {
            if (enemyPrefab == null) continue;
            
            // Create random spawn offset around spawn point
            Vector2 offset2D = Random.insideUnitCircle * 1.5f;
            Vector3 offset = new Vector3(offset2D.x, 0f, offset2D.y);
            
            Vector3 basePos = spawnPoint != null ? spawnPoint.position : Vector3.zero;
            Vector3 pos = basePos + offset;
            
            GameObject obj = Instantiate(enemyPrefab, pos, Quaternion.identity);
            
            CombatActor actor = obj.GetComponent<CombatActor>();
            if (actor != null)
            {
                enemies.Add(actor);
                enemyCooldownManagers[actor] = new CooldownManager();
                
                // Initialize weapon effects for this enemy
                InitializeWeaponEffects(actor, enemyCooldownManagers[actor]);
            }
        }
        
        // Remove this wave from the pool (no repeat for now)
        remainingWaves.RemoveAt(randomIndex);
    }
    
    /// <summary>
    /// Setup player from PlayerEquipped data
    /// </summary>
    private void SetupPlayer()
    {
        if (player == null)
        {
            Debug.LogError("[BaseEncounter] Player actor not assigned!");
            return;
        }
        
        player.isPlayer = true;
        player.actorName = "Player";
        
        // Check if player equipment was loaded properly
        if (PlayerEquipmentManager.Instance != null)
        {
            Debug.Log("[BaseEncounter] Player equipment status:");
            var helmet = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Helmet);
            var primary = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Primary);
            var secondary = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Secondary);
            var armor = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Armor);
            var boots = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Boots);
            
            Debug.Log($"  Helmet: {(helmet != null ? helmet.itemID : "NONE")}");
            Debug.Log($"  Primary: {(primary != null ? primary.itemID : "NONE")}");
            Debug.Log($"  Secondary: {(secondary != null ? secondary.itemID : "NONE")}");
            Debug.Log($"  Armor: {(armor != null ? armor.itemID : "NONE")}");
            Debug.Log($"  Boots: {(boots != null ? boots.itemID : "NONE")}");
            
            // Initialize weapon effects for player
            InitializeWeaponEffects(player, playerCooldownManager);
            
            // Calculate total stats for verification
            int totalAttack = player.GetAttackPower(true) + player.GetAttackPower(false);
            int totalDefense = player.GetDefense();
            
            Debug.Log($"[BaseEncounter] Player combat stats - Attack: {totalAttack}, Defense: {totalDefense}");
            AddToCombatLog($"Player ready - ATK: {totalAttack}, DEF: {totalDefense}");
            
            if (helmet == null && primary == null)
            {
                Debug.LogWarning("[BaseEncounter] Player has no equipment loaded! Attempting to reload...");
                AddToCombatLog("Warning: No equipment detected, reloading...");
                
                // Reload equipment data from PlayerAccount
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ReloadPlayerEquipment();
                    
                    // Check again after reload
                    helmet = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Helmet);
                    primary = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Primary);
                    
                    if (helmet != null || primary != null)
                    {
                        Debug.Log("[BaseEncounter] Equipment successfully reloaded!");
                        AddToCombatLog("Equipment reloaded successfully!");
                        
                        // Recalculate stats after reload
                        totalAttack = player.GetAttackPower(true) + player.GetAttackPower(false);
                        totalDefense = player.GetDefense();
                        
                        Debug.Log($"[BaseEncounter] Updated combat stats - Attack: {totalAttack}, Defense: {totalDefense}");
                        AddToCombatLog($"Updated stats - ATK: {totalAttack}, DEF: {totalDefense}");
                    }
                    else
                    {
                        Debug.LogError("[BaseEncounter] Equipment still not loaded after reload attempt!");
                        AddToCombatLog("Error: Equipment could not be loaded!");
                    }
                }
                else
                {
                    Debug.LogError("[BaseEncounter] GameManager not available for equipment reload!");
                }
            }
        }
        else
        {
            Debug.LogError("[BaseEncounter] PlayerEquipmentManager not available during player setup!");
            AddToCombatLog("? Error: Equipment system not available!");
        }
    }
    
    /// <summary>
    /// Initialize weapon effects for an actor
    /// </summary>
    private void InitializeWeaponEffects(CombatActor actor, CooldownManager cooldownManager)
    {
        // Initialize primary weapon effects
        ItemData primaryWeapon = actor.GetEquippedItem(ItemTypes.Primary);
        if (primaryWeapon?.weaponEffects != null && primaryWeapon.weaponEffects.Length > 0)
        {
            foreach (var effect in primaryWeapon.weaponEffects)
            {
                if (effect != null)
                {
                    effect.OnEquipped(cooldownManager, true);
                    AddToCombatLog($"???? Primary weapon effect: {effect.effectName}");
                }
            }
        }
        else
        {
            AddToCombatLog($"Primary weapon has no special effects");
        }
        
        // Initialize secondary weapon effects
        ItemData secondaryWeapon = actor.GetEquippedItem(ItemTypes.Secondary);
        if (secondaryWeapon?.weaponEffects != null && secondaryWeapon.weaponEffects.Length > 0)
        {
            foreach (var effect in secondaryWeapon.weaponEffects)
            {
                if (effect != null)
                {
                    effect.OnEquipped(cooldownManager, false);
                    AddToCombatLog($"???? Secondary weapon effect: {effect.effectName}");
                }
            }
        }
        else
        {
            AddToCombatLog($"Secondary weapon has no special effects");
        }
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
    
    private void StartIndependentCombat()
    {
        AddToCombatLog("Combat begins!");
        AddToCombatLog("Player actions: 3-second intervals (cooldowns are turn-based)");
        AddToCombatLog("Enemy actions: 5-second intervals (cooldowns are turn-based)");
        AddToCombatLog("Weapon cooldowns decrement each turn/interval!");
        
        AutoSelectFirstEnemy();
        combatActive = true;
        UpdateCombatStatusUI();
        
        // Start player timer
        StartPlayerTimer();
        
        // Start enemy timers for all alive enemies
        InitializeEnemyTimers();
    }
    
    private void StartPlayerTimer()
    {
        if (player != null && player.IsAlive)
        {
            playerTimer = playerActionInterval;
            playerTimerActive = true;
            playerPendingAction = null;
        }
    }
    
    private void InitializeEnemyTimers()
    {
        foreach (var enemy in enemies)
        {
            if (enemy != null && enemy.IsAlive)
            {
                enemyTimers[enemy] = enemyActionInterval;
                enemyTimersActive[enemy] = true;
            }
        }
    }
    
    private void Update()
    {
        
        if (!isInitialized || !combatActive) return;
        
        // Note: No longer updating cooldowns with deltaTime - they are now turn-based
        
        // Process player timer
        ProcessPlayerTimer();
        
        // Process enemy timers
        ProcessEnemyTimers();
        
        // Update UI
        UpdateCooldownUI();
        UpdateButtonStates();
        
        // Check combat end conditions
        CheckCombatEndConditions();
        
        // Update target if necessary
        if (selectedTarget != null && !selectedTarget.IsAlive)
        {
            AutoSelectFirstEnemy();
        }
    }
    
    private void ProcessPlayerTimer()
    {
        if (!playerTimerActive || player == null || !player.IsAlive) return;
        
        playerTimer -= Time.deltaTime;
        UpdatePlayerIndicators();
        
        if (playerTimer <= 0f)
        {
            // Player timer expired - this represents a "turn" completion
            // Decrement player cooldowns by one turn
            if (playerCooldownManager != null)
            {
                playerCooldownManager.DecrementCooldowns();
            }
            
            if (playerPendingAction == null)
            {
                // No action queued - timer expires with no action
                OnPlayerTimerExpired();
            }
            else
            {
                // Action was queued - execute it now
                ProcessPlayerAction(playerPendingAction);
                playerPendingAction = null;
                OnPlayerActionComplete();
            }
        }
    }
    
    private void ProcessEnemyTimers()
    {
        foreach (var enemy in enemies.ToList())
        {
            if (enemy == null || !enemy.IsAlive) continue;
            if (!enemyTimersActive.ContainsKey(enemy) || !enemyTimersActive[enemy]) continue;
            
            if (enemyTimers.ContainsKey(enemy))
            {
                enemyTimers[enemy] -= Time.deltaTime;
                
                if (enemyTimers[enemy] <= 0f)
                {
                    // Enemy timer expired - this represents a "turn" completion for this enemy
                    // Decrement enemy cooldowns by one turn
                    if (enemyCooldownManagers.ContainsKey(enemy))
                    {
                        enemyCooldownManagers[enemy].DecrementCooldowns();
                    }
                    
                    if (!enemyPendingActions.ContainsKey(enemy))
                    {
                        // Enemy timer expired - make decision
                        MakeEnemyDecision(enemy);
                    }
                    else
                    {
                        // Enemy has action ready - execute it
                        ProcessEnemyAction(enemy, enemyPendingActions[enemy]);
                        enemyPendingActions.Remove(enemy);
                        OnEnemyActionComplete(enemy);
                    }
                }
            }
        }
    }
    
    private void UpdatePlayerIndicators()
    {
        if (playerTimeIndicators == null || playerTimeIndicators.Length == 0) return;
        
        float timeRatio = Mathf.Clamp01(playerTimer / playerActionInterval);
        int activeIndicators = Mathf.CeilToInt(timeRatio * playerTimeIndicators.Length);
        
        // Show indicators based on remaining time
        for (int i = 0; i < playerTimeIndicators.Length; i++)
        {
            if (playerTimeIndicators[i] != null)
            {
                bool shouldBeActive = i < activeIndicators;
                playerTimeIndicators[i].SetActive(shouldBeActive);
            }
        }
        
        // If action is queued, make indicators flash or change color to show action ready
        if (playerPendingAction != null)
        {
            // Flash effect for queued action - alternate visibility every 0.2 seconds
            bool flashOn = (Time.time % 0.4f) < 0.2f;
            foreach (var indicator in playerTimeIndicators)
            {
                if (indicator != null && indicator.activeInHierarchy)
                {
                    var renderer = indicator.GetComponent<SpriteRenderer>();
                    if (renderer != null)
                    {
                        var color = renderer.color;
                        color.a = flashOn ? 1f : 0.5f;
                        renderer.color = color;
                    }
                }
            }
        }
    }
    
    private void OnPlayerTimerExpired()
    {
        Debug.Log("[BaseEncounter] Player timer expired - no action taken");
        AddToCombatLog("Player action timer expired - no action taken");
        OnPlayerActionComplete();
    }
    
    private void ProcessPlayerAction(CombatAction action)
    {
        Debug.Log($"[BaseEncounter] Processing player action: {action.attacker.actorName} -> {action.target.actorName}");
        action.Execute();
        
        // Set cooldown for player
        if (action.usePrimaryWeapon)
        {
            playerCooldownManager.SetPrimaryCooldown(action.cooldown);
        }
        else
        {
            playerCooldownManager.SetSecondaryCooldown(action.cooldown);
        }
    }
    
    private void OnPlayerActionComplete()
    {   
        // Reset visual indicators to normal state
        foreach (var indicator in playerTimeIndicators)
        {
            if (indicator != null)
            {
                var renderer = indicator.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    var color = renderer.color;
                    color.a = 1f; // Reset alpha to normal
                    renderer.color = color;
                }
            }
        }
        
        // Restart the player timer for next action
        StartPlayerTimer();
    }
    
    private void MakeEnemyDecision(CombatActor enemy)
    {
        if (enemy == null || player == null || !player.IsAlive) return;
        
        var cooldownManager = enemyCooldownManagers[enemy];
        if (cooldownManager == null) return;
        
        // Choose weapon based on availability (now using turn-based cooldowns)
        bool useSecondary = (cooldownManager.SecondaryCooldown <= 0);
        bool usePrimary = !useSecondary && (cooldownManager.PrimaryCooldown <= 0);
        
        if (useSecondary || usePrimary)
        {
            var action = new CombatAction(enemy, player, !useSecondary);
            enemyPendingActions[enemy] = action;
            
            string weaponType = useSecondary ? "Secondary" : "Primary";
            AddToCombatLog($"{enemy.actorName} chooses to attack with {weaponType}!");
        }
        else
        {
            // No weapons available
            Debug.Log($"[BaseEncounter] {enemy.actorName} has no available weapons");
            AddToCombatLog($"{enemy.actorName} cannot attack (weapons on cooldown)");
            OnEnemyActionComplete(enemy);
        }
    }
    
    private void ProcessEnemyAction(CombatActor enemy, CombatAction action)
    {
        Debug.Log($"[BaseEncounter] Processing {enemy.actorName} action");
        action.Execute();
        
        // Set cooldown for enemy
        var cooldownManager = enemyCooldownManagers[enemy];
        if (cooldownManager != null)
        {
            if (action.usePrimaryWeapon)
            {
                cooldownManager.SetPrimaryCooldown(action.cooldown);
            }
            else
            {
                cooldownManager.SetSecondaryCooldown(action.cooldown);
            }
        }
    }
    
    private void OnEnemyActionComplete(CombatActor enemy)
    {
        if (enemy != null && enemy.IsAlive)
        {
            // Restart the enemy timer for next action
            enemyTimers[enemy] = enemyActionInterval;
            enemyTimersActive[enemy] = true;
        }
    }
    
    private void CheckCombatEndConditions()
    {
        if (CheckVictory())
        {
            OnVictory();
        }
        else if (CheckDefeat())
        {
            OnDefeat();
        }
    }
    
    private void OnPrimaryAttackClicked()
    {
        if (!combatActive || isVictory || isDefeat || player == null || !player.IsAlive)
        {
            Debug.Log("[BaseEncounter] Combat not active or player dead!");
            return;
        }
        
        if (playerCooldownManager.PrimaryCooldown > 0)
        {
            AddToCombatLog($"Primary weapon still on cooldown! ({playerCooldownManager.PrimaryCooldown} turns remaining)");
            return;
        }
        
        if (selectedTarget == null || !selectedTarget.IsAlive)
        {
            AutoSelectFirstEnemy();
            if (selectedTarget == null) return;
        }
        
        // Queue action for next player timer cycle (only if no action is already queued)
        if (playerPendingAction == null)
        {
            var action = new CombatAction(player, selectedTarget, true);
            playerPendingAction = action;
            AddToCombatLog($"Primary attack queued against {selectedTarget.actorName}!");
        }
        else
        {
            AddToCombatLog("Action already queued! Wait for current interval to complete.");
        }
    }
    
    private void OnSecondaryAttackClicked()
    {
        if (!combatActive || isVictory || isDefeat || player == null || !player.IsAlive)
        {
            Debug.Log("[BaseEncounter] Combat not active or player dead!");
            return;
        }
        
        if (playerCooldownManager.SecondaryCooldown > 0)
        {
            AddToCombatLog($"Secondary weapon still on cooldown! ({playerCooldownManager.SecondaryCooldown} turns remaining)");
            return;
        }
        
        if (selectedTarget == null || !selectedTarget.IsAlive)
        {
            AutoSelectFirstEnemy();
            if (selectedTarget == null) return;
        }
        
        // Queue action for next player timer cycle (only if no action is already queued)
        if (playerPendingAction == null)
        {
            var action = new CombatAction(player, selectedTarget, false);
            playerPendingAction = action;
            AddToCombatLog($"Secondary attack queued against {selectedTarget.actorName}!");
        }
        else
        {
            AddToCombatLog("Action already queued! Wait for current interval to complete.");
        }
    }
    
    private void AutoSelectFirstEnemy()
    {
        CombatActor firstAlive = enemies.FirstOrDefault(e => e != null && e.IsAlive);
        if (firstAlive != null)
        {
            SetSelectedTarget(firstAlive);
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
    
    private bool CheckVictory()
    {
        return enemies.All(e => e == null || !e.IsAlive);
    }
    
    private bool CheckDefeat()
    {
        return player == null || !player.IsAlive;
    }
    
    private void OnVictory()
    {
        AddToCombatLog("Wave cleared!");

        // Destroy existing enemies
        foreach (var e in enemies)
        {
            if (e != null)
                Destroy(e.gameObject);
        }

        enemies.Clear();
        enemyCooldownManagers.Clear();
        selectedTarget = null;

        // Spawn next wave if available
        if (remainingWaves.Count > 0)
        {
            AddToCombatLog($"Preparing next wave... {remainingWaves.Count} waves remaining");
            SpawnRandomWave();
            
            // Initialize new enemies
            foreach (var enemy in enemies)
            {
                if (enemy != null)
                {
                    enemy.Initialize();
                }
            }
            
            AutoSelectFirstEnemy();
            InitializeEnemyTimers();

            // Reset combat state for next wave
            combatActive = true;
            isVictory = false;
            isDefeat = false;
            
            UpdateCombatStatusUI();
            AddToCombatLog("Next wave spawned! Fight continues!");
        }
        else
        {
            // No more waves - true victory
            isVictory = true;
            combatActive = false;
            Debug.Log("[BaseEncounter] === TRUE VICTORY - ALL WAVES CLEARED ===");
            AddToCombatLog("VICTORY! All waves defeated!");
            UpdateCombatStatusUI();
            StopAllTimers();
            
            // Navigate to reward scene
            StartCoroutine(HandleVictory());
        }
    }
    
    private void OnDefeat()
    {
        if (isDefeat) return;
        
        isDefeat = true;
        combatActive = false;
        
        Debug.Log("[BaseEncounter] === DEFEAT ===");
        AddToCombatLog("DEFEAT! You have been defeated!");
        UpdateCombatStatusUI();
        
        // Stop all timers
        StopAllTimers();
        StartCoroutine(HandleDefeat());
    }
    
    private void StopAllTimers()
    {
        playerTimerActive = false;
        playerPendingAction = null;
        enemyTimersActive.Clear();
        enemyPendingActions.Clear();
        
        // Hide player indicators
        foreach (var indicator in playerTimeIndicators)
        {
            if (indicator != null)
                indicator.SetActive(false);
        }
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
            string timerInfo = "";
            if (playerTimerActive)
            {
                timerInfo = $" | Player: {playerTimer:F1}s";
                if (playerPendingAction != null)
                    timerInfo += " [ACTION QUEUED]";
            }
            
            string waveInfo = "";
            if (remainingWaves.Count > 0)
            {
                waveInfo = $" | Waves: {remainingWaves.Count}";
            }
            
            combatStatusText.text = "INDEPENDENT TIMER COMBAT" + timerInfo + waveInfo;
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
        if (playerCooldownManager == null) return;
        
        if (primaryCooldownText != null)
        {
            if (playerCooldownManager.PrimaryCooldown <= 0)
            {
                primaryCooldownText.text = "READY";
                primaryCooldownText.color = Color.green;
            }
            else
            {
                string turnText = playerCooldownManager.PrimaryCooldown == 1 ? "turn" : "turns";
                primaryCooldownText.text = $"{playerCooldownManager.PrimaryCooldown} {turnText}";
                primaryCooldownText.color = Color.yellow;
            }
        }
        
        if (secondaryCooldownText != null)
        {
            if (playerCooldownManager.SecondaryCooldown <= 0)
            {
                secondaryCooldownText.text = "READY";
                secondaryCooldownText.color = Color.green;
            }
            else
            {
                string turnText = playerCooldownManager.SecondaryCooldown == 1 ? "turn" : "turns";
                secondaryCooldownText.text = $"{playerCooldownManager.SecondaryCooldown} {turnText}";
                secondaryCooldownText.color = Color.yellow;
            }
        }
    }
    
    private void UpdateButtonStates()
    {
        if (playerCooldownManager == null) return;
        
        bool combatIsActive = combatActive && !isVictory && !isDefeat && player != null && player.IsAlive;
        bool noActionQueued = playerPendingAction == null;
        
        if (primaryAttackButton != null)
        {
            primaryAttackButton.interactable = combatIsActive && 
                                             (playerCooldownManager.PrimaryCooldown <= 0) && 
                                             noActionQueued;
        }
        
        if (secondaryAttackButton != null)
        {
            secondaryAttackButton.interactable = combatIsActive && 
                                               (playerCooldownManager.SecondaryCooldown <= 0) && 
                                               noActionQueued;
        }
    }
    
    public void AddToCombatLog(string message)
    {
        string timestampedMessage = $"[{Time.time:F1}s] {message}";
        
        if (combatLogText != null)
        {
            combatLogText.text = timestampedMessage + "\n" + combatLogText.text;
            
            string[] lines = combatLogText.text.Split('\n');
            if (lines.Length > 12) // Keep a few more lines for better context
            {
                combatLogText.text = string.Join("\n", lines, 0, 12);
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

    public void OnEnemyClicked(CombatActor enemy)
    {
        if (!combatActive || isVictory || isDefeat)
        {
            return;
        }
        
        if (!enemy.IsAlive)
        {
            AddToCombatLog($"{enemy.actorName} is already defeated!");
            return;
        }
        
        SetSelectedTarget(enemy);
    }

    private IEnumerator HandleVictory()
    {
        yield return new WaitForSeconds(2f);
        AddToCombatLog("Proceeding to rewards...");
        
        // Save player data before transitioning
        if (PlayerAccount.Instance != null)
        {
            PlayerAccount.Instance.SavePlayerData();
        }
        
        yield return new WaitForSeconds(1f);
        
        if (!string.IsNullOrEmpty(victorySceneName))
        {
            Debug.Log($"[BaseEncounter] Loading reward scene: {victorySceneName}");
            SceneManager.LoadScene(victorySceneName);
        }
        else
        {
            Debug.LogWarning("[BaseEncounter] No victory scene configured, staying in combat");
        }
    }
    
    private IEnumerator HandleDefeat()
    {
        yield return new WaitForSeconds(3f);
        AddToCombatLog("Returning to main menu...");
        SceneManager.LoadScene("Menus");
    }
}
