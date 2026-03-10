using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Modern combat encounter system using the new equipment instance architecture.
/// Removed all legacy compatibility code and combat log system for cleaner implementation.
/// Renamed from BaseEncounter to CombatManager.
/// </summary>
public class CombatManager : MonoBehaviour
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
    
    [Header("Independent Timer Settings")]
    public float playerActionInterval = 3f;
    public float enemyActionInterval = 5f;
    public GameObject[] playerTimeIndicators = new GameObject[3];
    
    [Header("Wave System")]
    public Transform spawnPoint;
    
    [Tooltip("Fallback encounter to use if no encounter is provided by BoothSelection")]
    public Encounter fallbackEncounter;
    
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
        
        // Unsubscribe from cooldown manager events to prevent memory leaks
        if (player?.CooldownManager != null)
        {
            player.CooldownManager.OnCooldownsChanged -= UpdateCooldownUI;
            player.CooldownManager.OnCooldownsChanged -= UpdateButtonStates;
        }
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
    /// Initialize combat encounter with modern equipment system
    /// </summary>
    public void InitializeCombat()
    {
        if (isInitialized)
        {
            Debug.LogWarning("[CombatManager] Already initialized!");
            return;
        }
        
        // Initialize wave pool and spawn first wave
        InitializeWavePool();
        enemies.Clear();
        SpawnRandomWave();
        
        // Setup player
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
    }
    
    /// <summary>
    /// Initialize the wave pool from BoothSelection or fallback encounter
    /// </summary>
    private void InitializeWavePool()   
    {
        // First, check if BoothSelection has a selected encounter
        if (BoothSelection.Instance != null)
        {
            Encounter selectedEncounter = BoothSelection.Instance.GetEncounterFromSelectedBooth();
            if (selectedEncounter != null && selectedEncounter.wavesList != null && selectedEncounter.wavesList.Count > 0)
            {
                remainingWaves = new List<EnemyWave>(selectedEncounter.wavesList);
                Debug.Log($"[CombatManager] Loaded {remainingWaves.Count} waves from BoothSelection");
                // Consume and clear the booth selection so menus can be reused
                BoothSelection.Instance.ClearSelection();
                Debug.Log("[CombatManager] BoothSelection consumed and cleared");
                return;
            }
            else
            {
                Debug.Log("[CombatManager] BoothSelection encounter is null or has no waves, trying fallback...");
            }
        }
        
        // Fallback to assigned encounter ScriptableObject
        if (fallbackEncounter != null && fallbackEncounter.wavesList != null && fallbackEncounter.wavesList.Count > 0)
        {
            remainingWaves = new List<EnemyWave>(fallbackEncounter.wavesList);
            Debug.Log($"[CombatManager] Loaded {remainingWaves.Count} waves from fallback encounter");
        }
        else
        {
            Debug.LogWarning("[CombatManager] No waves available! Assign a fallback encounter in the inspector or select a booth.");
        }
    }

    /// <summary>
    /// Spawn a random wave of enemies from the wave pool
    /// </summary>
    private void SpawnRandomWave()
    {
        if (remainingWaves.Count == 0)
        {
            Debug.LogWarning("[CombatManager] No waves left!");
            return;
        }
        
        int randomIndex = Random.Range(0, remainingWaves.Count);
        EnemyWave wave = remainingWaves[randomIndex];
        
        Debug.Log($"[CombatManager] Spawning wave with {wave.enemies.Count} enemies");
        
        foreach (GameObject enemyPrefab in wave.enemies)
        {
            if (enemyPrefab == null) continue;
            
            // Create random spawn offset around spawn point
            Vector2 offset2D = Random.insideUnitCircle * 1.5f;
            Vector3 offset = new Vector3(offset2D.x, 0f, Mathf.Clamp(offset2D.y, -1f, 1f));
            
            Vector3 basePos = spawnPoint != null ? spawnPoint.position : Vector3.zero;
            Vector3 pos = basePos + offset;
            
            GameObject obj = Instantiate(enemyPrefab, pos, Quaternion.identity);
            
            CombatActor actor = obj.GetComponent<CombatActor>();
            if (actor != null)
            {
                enemies.Add(actor);
            }
        }
        
        // Remove this wave from the pool (no repeat for now)
        remainingWaves.RemoveAt(randomIndex);
    }
    
    /// <summary>
    /// Setup player with equipment validation
    /// </summary>
    private void SetupPlayer()
    {
        if (player == null)
        {
            Debug.LogError("[CombatManager] Player actor not assigned!");
            return;
        }
        
        player.isPlayer = true;
        player.actorName = "Player";
        
        // Validate player equipment
        if (PlayerEquipmentManager.Instance != null)
        {
            var primary = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Primary);
            var secondary = PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Secondary);
            
            Debug.Log($"[CombatManager] Player equipment - Primary: {primary?.itemID ?? "NONE"}, Secondary: {secondary?.itemID ?? "NONE"}");
            
            // Try to reload equipment if nothing is equipped
            if (primary == null && secondary == null && GameManager.Instance != null)
            {
                Debug.LogWarning("[CombatManager] No weapons equipped, attempting reload...");
                GameManager.Instance.ReloadPlayerEquipment();
            }
        }
        else
        {
            Debug.LogError("[CombatManager] PlayerEquipmentManager not available!");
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
        
        // Subscribe to cooldown manager events for automatic UI updates
        if (player?.CooldownManager != null)
        {
            player.CooldownManager.OnCooldownsChanged += UpdateCooldownUI;
            player.CooldownManager.OnCooldownsChanged += UpdateButtonStates;
        }
        
        UpdateCombatStatusUI();
    }
    
    private void StartCombat()
    {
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
            // Player turn completion - process weapon cooldowns
            player.ProcessTurn();
            
            if (playerPendingAction == null)
            {
                // No action queued - timer expires with no action
                OnPlayerActionComplete();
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
                    // Enemy turn completion - process weapon cooldowns
                    enemy.ProcessTurn();
                    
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
        
        // Flash effect for queued action
        if (playerPendingAction != null)
        {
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
    
    private void ProcessPlayerAction(CombatAction action)
    {
        Debug.Log($"[CombatManager] Processing player action: {action.attacker.actorName} -> {action.target.actorName}");
        action.Execute();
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
        
        // Use new weapon instance system
        var primaryWeapon = enemy.GetWeaponInstance(true);
        var secondaryWeapon = enemy.GetWeaponInstance(false);
        
        bool usePrimary = false;
        bool useSecondary = false;

        // Prioritize secondary weapon, then primary, based on readiness
        if (secondaryWeapon != null && secondaryWeapon.IsReady)
        {
            useSecondary = true;
        }
        else if (primaryWeapon != null && primaryWeapon.IsReady)
        {
            usePrimary = true;
        }
        
        if (useSecondary || usePrimary)
        {
            // Create action using new weapon instance system
            var weapon = usePrimary ? primaryWeapon : secondaryWeapon;
            var action = weapon.CreateCombatAction(player);
            if (action != null)
            {
                enemyPendingActions[enemy] = action;
                Debug.Log($"[CombatManager] {enemy.actorName} queued {(usePrimary ? "primary" : "secondary")} attack");
            }
        }
        else
        {
            // No weapons available
            Debug.Log($"[CombatManager] {enemy.actorName} has no available weapons");
            OnEnemyActionComplete(enemy);
        }
    }
    
    private void ProcessEnemyAction(CombatActor enemy, CombatAction action)
    {
        Debug.Log($"[CombatManager] Processing {enemy.actorName} action");
        action.Execute();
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
            return;
        }
        
        // Check weapon readiness using new system
        var primaryWeapon = player.GetWeaponInstance(true);
        if (primaryWeapon == null || !primaryWeapon.IsReady)
        {
            Debug.Log("[CombatManager] Primary weapon not ready");
            return;
        }
        
        if (selectedTarget == null || !selectedTarget.IsAlive)
        {
            AutoSelectFirstEnemy();
            if (selectedTarget == null) return;
        }
        
        // Queue action for next player timer cycle
        if (playerPendingAction == null)
        {
            var action = primaryWeapon.CreateCombatAction(selectedTarget);
            if (action != null)
            {
                playerPendingAction = action;
                Debug.Log($"[CombatManager] Primary attack queued against {selectedTarget.actorName}");
            }
        }
    }
    
    private void OnSecondaryAttackClicked()
    {
        if (!combatActive || isVictory || isDefeat || player == null || !player.IsAlive)
        {
            return;
        }
        
        // Check weapon readiness using new system
        var secondaryWeapon = player.GetWeaponInstance(false);
        if (secondaryWeapon == null || !secondaryWeapon.IsReady)
        {
            Debug.Log("[CombatManager] Secondary weapon not ready");
            return;
        }
        
        if (selectedTarget == null || !selectedTarget.IsAlive)
        {
            AutoSelectFirstEnemy();
            if (selectedTarget == null) return;
        }
        
        // Queue action for next player timer cycle
        if (playerPendingAction == null)
        {
            var action = secondaryWeapon.CreateCombatAction(selectedTarget);
            if (action != null)
            {
                playerPendingAction = action;
                Debug.Log($"[CombatManager] Secondary attack queued against {selectedTarget.actorName}");
            }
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
            Debug.Log($"[CombatManager] Targeting: {selectedTarget.actorName}");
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
        Debug.Log("[CombatManager] Wave cleared!");

        // Destroy existing enemies
        foreach (var e in enemies)
        {
            if (e != null)
                Destroy(e.gameObject);
        }

        enemies.Clear();
        selectedTarget = null;

        // Spawn next wave if available
        if (remainingWaves.Count > 0)
        {
            Debug.Log($"[CombatManager] Spawning next wave ({remainingWaves.Count} waves remaining)");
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
        }
        else
        {
            // No more waves - true victory
            isVictory = true;
            combatActive = false;
            Debug.Log("[CombatManager] === VICTORY - ALL WAVES CLEARED ===");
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
        
        Debug.Log("[CombatManager] === DEFEAT ===");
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
            combatStatusText.color = Color.red;
        }
        else if (combatActive)
        {
            string timerInfo = "";
            if (playerTimerActive)
            {
                timerInfo = $" | Player: {playerTimer:F1}s";
                if (playerPendingAction != null)
                    timerInfo += " [QUEUED]";
            }
            
            string waveInfo = remainingWaves.Count > 0 ? $" | Waves: {remainingWaves.Count}" : "";
            
            combatStatusText.text = "COMBAT" + timerInfo + waveInfo;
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
        if (player == null) return;
        
        var cooldownManager = player.CooldownManager;
        if (cooldownManager == null)
        {
            Debug.LogWarning("[CombatManager] Player has no CooldownManager!");
            return;
        }
        
        // Update primary weapon cooldown UI
        if (primaryCooldownText != null)
        {
            string cooldownText = cooldownManager.GetCooldownText(true);
            primaryCooldownText.text = cooldownText;
            
            if (cooldownManager.IsPrimaryReady)
            {
                primaryCooldownText.color = Color.green;
            }
            else
            {
                primaryCooldownText.color = Color.yellow;
            }
        }
        
        // Update secondary weapon cooldown UI
        if (secondaryCooldownText != null)
        {
            string cooldownText = cooldownManager.GetCooldownText(false);
            secondaryCooldownText.text = cooldownText;
            
            if (cooldownManager.IsSecondaryReady)
            {
                secondaryCooldownText.color = Color.green;
            }
            else
            {
                secondaryCooldownText.color = Color.yellow;
            }
        }
    }
    
    private void UpdateButtonStates()
    {
        if (player == null) return;
        
        bool combatIsActive = combatActive && !isVictory && !isDefeat && player.IsAlive;
        bool noActionQueued = playerPendingAction == null;
        
        var cooldownManager = player.CooldownManager;
        
        if (primaryAttackButton != null)
        {
            bool weaponReady = cooldownManager?.CanUseWeapon(true) ?? false;
            primaryAttackButton.interactable = combatIsActive && weaponReady && noActionQueued;
        }
        
        if (secondaryAttackButton != null)
        {
            bool weaponReady = cooldownManager?.CanUseWeapon(false) ?? false;
            secondaryAttackButton.interactable = combatIsActive && weaponReady && noActionQueued;
        }
    }

    public void OnEnemyClicked(CombatActor enemy)
    {
        if (!combatActive || isVictory || isDefeat || !enemy.IsAlive)
        {
            return;
        }
        
        SetSelectedTarget(enemy);
    }

    private IEnumerator HandleVictory()
    {
        yield return new WaitForSeconds(2f);
        
        // Save player data before transitioning
        if (PlayerAccount.Instance != null)
        {
            PlayerAccount.Instance.SavePlayerData();
        }
        
        yield return new WaitForSeconds(1f);
        
        if (!string.IsNullOrEmpty(victorySceneName))
        {
            Debug.Log($"[CombatManager] Loading reward scene: {victorySceneName}");
            SceneManager.LoadScene(victorySceneName);
        }
        else
        {
            Debug.LogWarning("[CombatManager] No victory scene configured");
        }
    }
    
    private IEnumerator HandleDefeat()
    {
        yield return new WaitForSeconds(3f);
        SceneManager.LoadScene("Menus");
    }
}
