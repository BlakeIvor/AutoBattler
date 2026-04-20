using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Turn-based combat encounter system.
/// Manages combat flow using TurnManager and TurnQueue.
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
    public TurnQueueUI turnQueueUI;

    [Header("UI - Defeat Screen")]
    [Tooltip("Panel shown when the player is defeated")] 
    public GameObject defeatPanel;
    [Tooltip("Continue button on the defeat screen")] 
    public Button defeatContinueButton;
    [Tooltip("Scene to load when the defeat continue button is pressed")] 
    public string defeatSceneName = "Menus";
    [Tooltip("Delay in seconds before showing the defeat panel after defeat")]
    public float delayBeforeDefeatPanel = 2f;

    [Header("Wave System")]
    public SpawnPointManager spawnPointManager;
    public float delayBetweenWaves = 3f;


    [Tooltip("Fallback encounter to use if no encounter is provided by BoothSelection")]
    public Encounter fallbackEncounter;
    
    private List<EnemyWave> remainingWaves = new List<EnemyWave>();
    private int currentWaveNumber = 1;
    
    [Header("Settings")]
    public bool autoInitialize = true;
    
    [Tooltip("Scene to load after victory (all waves defeated)")]
    public string victorySceneName = "Rewards";
    
    // Systems
    private TurnManager turnManager;
    private CombatActor selectedTarget;
    
    // State
    private bool isInitialized = false;
    private bool combatActive = false;
    private bool isVictory = false;
    private bool isDefeat = false;
    private bool isWaveTransitioning = false;
    
    
    private void Awake()
    {
        // Ensure a SpawnPointManager is assigned. Try to auto-find one in the scene.
        if (spawnPointManager == null)
        {
            spawnPointManager = FindObjectOfType<SpawnPointManager>();
            if (spawnPointManager == null)
            {
                Debug.LogError("[CombatManager] SpawnPointManager is required but not assigned or found in the scene.");
                // Disable this component to avoid further errors during initialization
                enabled = false;
                return;
            }
        }
    }

    private void Start()
    {
        // Create turn manager
        turnManager = gameObject.AddComponent<TurnManager>();
        
        // Subscribe to turn manager events
        turnManager.OnWaitingForPlayerAction += OnPlayerTurnStarted;
        turnManager.OnActionExecutionStarted += OnActionStarted;
        turnManager.OnActionExecutionCompleted += OnActionCompleted;
        turnManager.OnStateChanged += OnTurnStateChanged;
        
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
        
        // Unsubscribe from turn manager events
        if (turnManager != null)
        {
            turnManager.OnWaitingForPlayerAction -= OnPlayerTurnStarted;
            turnManager.OnActionExecutionStarted -= OnActionStarted;
            turnManager.OnActionExecutionCompleted -= OnActionCompleted;
            turnManager.OnStateChanged -= OnTurnStateChanged;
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
        SpawnNextWave();
        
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
                // Consume and clear the booth selection so menus can be reused
                BoothSelection.Instance.ClearSelection();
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
        }
        else
        {
            Debug.LogWarning("[CombatManager] No waves available! Assign a fallback encounter in the inspector or select a booth.");
        }
    }

    /// <summary>
    /// Spawn a random wave of enemies from the wave pool
    /// </summary>
    private void SpawnNextWave()
    {
        if (remainingWaves.Count == 0)
        {
            return;
        }
        
        int waveIndex = 0;
        EnemyWave wave = remainingWaves[waveIndex];
        
        for (int enemyIndex = 0; enemyIndex < wave.enemies.Count; enemyIndex++)
        {
            GameObject enemyPrefab = wave.enemies[enemyIndex];
            if (enemyPrefab == null) continue;
            
            // Create random spawn offset around spawn point manager (required)
            Vector3 basePos = Vector3.zero;
            Transform spawnTransform = spawnPointManager != null ? spawnPointManager.GetEnemySpawnAtIndex(enemyIndex) : null;

            if (spawnTransform == null)
            {
                Debug.LogError("[CombatManager] SpawnPointManager has no valid enemy spawn transforms. Skipping this enemy.");
                continue;
            }

            basePos = spawnTransform.position;

            // Spawn exactly at the spawn transform position (no randomness)
            Vector3 pos = basePos;
            
            GameObject obj = Instantiate(enemyPrefab, pos, Quaternion.identity);

            CombatActor actor = obj.GetComponent<CombatActor>();
            if (actor != null)
            {
                // Align pivot if present
                if (actor.pivotTransform != null)
                {
                    Vector3 pivotWorldPos = actor.pivotTransform.position;
                    Vector3 delta = pos - pivotWorldPos;
                    obj.transform.position += delta;
                }

                // Preserve final world position then parent to the spawn transform
                Vector3 finalWorldPos = obj.transform.position;
                obj.transform.SetParent(spawnTransform);
                obj.transform.position = finalWorldPos;

                enemies.Add(actor);
            }
        }
        
        // Remove this wave from the pool (no repeat for now)
        remainingWaves.RemoveAt(waveIndex);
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
        
        // Initialize defeat screen UI
        if (defeatPanel != null)
        {
            defeatPanel.SetActive(false);
        }
        if (defeatContinueButton != null)
        {
            defeatContinueButton.onClick.RemoveAllListeners();
            defeatContinueButton.onClick.AddListener(OnDefeatContinueClicked);
        }
        
        UpdateCombatStatusUI();
    }
    
    
    private void StartCombat()
    {
        AutoSelectFirstEnemy();
        combatActive = true;
        
        // Initialize turn-based combat
        turnManager.Initialize(player, enemies);
        
        // Initialize turn queue UI
        if (turnQueueUI != null)
        {
            turnQueueUI.Initialize(turnManager.Queue);
        }
        
        UpdateCombatStatusUI();
    }
    
    private void Update()
    {
        // Do not process combat logic while paused
        if (!isInitialized || !combatActive || Pause.IsPaused)
            return;
        
        // Update UI
        UpdateCooldownUI();
        UpdateButtonStates();
        UpdateCombatStatusUI();
        
        // Check combat end conditions
        if (!isWaveTransitioning)
        {
            CheckCombatEndConditions();
        }
        
        // Update target if necessary
        if (selectedTarget != null && !selectedTarget.IsAlive)
        {
            AutoSelectFirstEnemy();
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
        // Ignore input while paused
        if (Pause.IsPaused)
        {
            return;
        }

        if (!turnManager.CanPlayerAct() || player == null || !player.IsAlive)
        {
            Debug.Log("[CombatManager] Cannot act - not player's turn or player is dead");
            return;
        }
        
        // Check weapon readiness
        var primaryWeapon = player.GetWeaponInstance(true);
        if (primaryWeapon == null || !primaryWeapon.IsReady)
        {
            return;
        }
        
        if (selectedTarget == null || !selectedTarget.IsAlive)
        {
            AutoSelectFirstEnemy();
            if (selectedTarget == null) return;
        }
        
        // Create and queue action
        var action = primaryWeapon.CreateCombatAction(selectedTarget);
        if (action != null)
        {
            turnManager.QueueAction(action);
        }
    }
    
    private void OnSecondaryAttackClicked()
    {
        // Ignore input while paused
        if (Pause.IsPaused)
        {
            return;
        }

        if (!turnManager.CanPlayerAct() || player == null || !player.IsAlive)
        {
            return;
        }
        
        // Check weapon readiness
        var secondaryWeapon = player.GetWeaponInstance(false);
        if (secondaryWeapon == null || !secondaryWeapon.IsReady)
        {
            return;
        }
        
        if (selectedTarget == null || !selectedTarget.IsAlive)
        {
            AutoSelectFirstEnemy();
            if (selectedTarget == null) return;
        }
        
        // Create and queue action
        var action = secondaryWeapon.CreateCombatAction(selectedTarget);
        if (action != null)
        {
            turnManager.QueueAction(action);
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
        }
    }
    
    private bool CheckVictory()
    {
        return enemies.All(e => e == null || !e.IsAlive);
    }
    
    private bool CheckDefeat()
    {
        return player == null || !player.IsAlive || player.currentHealth <= 0;
    }
    
    
    private void OnVictory()
    {
        if (isWaveTransitioning) return;

        // Destroy existing enemies
        foreach (var e in enemies)
        {
            if (e != null)
                e.Die();
        }

        enemies.Clear();
        selectedTarget = null;

        // Spawn next wave if available
        if (remainingWaves.Count > 0)
        {
            currentWaveNumber++;
            isWaveTransitioning = true;
            combatActive = false;
            StartCoroutine(SpawnNextWaveAfterDelay(delayBetweenWaves));
        }
        else
        {
            // No more waves - true victory
            isVictory = true;
            combatActive = false;
            UpdateCombatStatusUI();
            
            // Navigate to reward scene
            StartCoroutine(HandleVictory());
        }
    }
    
    private void OnDefeat()
    {
        //if (isDefeat) return;
        
        isDefeat = true;
        combatActive = false;

        UpdateCombatStatusUI();

        // Show defeat UI instead of immediately loading Menus
        if (defeatPanel != null)
        {
            Debug.Log("Set defeat panel active");
            StartCoroutine(EnableDefeatPanel());
        }
    }

    public IEnumerator EnableDefeatPanel()
    {
        yield return new WaitForSeconds(delayBeforeDefeatPanel);
        defeatPanel.SetActive(true);
    }

    private void OnDefeatContinueClicked()
    {
        // From defeat screen, go back to Menus (or configured defeatSceneName)
        string targetScene = string.IsNullOrEmpty(defeatSceneName) ? "Menus" : defeatSceneName;
        SceneManager.LoadScene(targetScene);
    }

    private IEnumerator SpawnNextWaveAfterDelay(float delaySeconds)
    {
        yield return new WaitForSeconds(delaySeconds);

        SpawnNextWave();
        
        // Initialize new enemies
        foreach (var enemy in enemies)
        {
            if (enemy != null)
            {
                enemy.Initialize();
            }
        }
        
        AutoSelectFirstEnemy();

        // Reset combat state for next wave with turn-based reset
        combatActive = true;
        isWaveTransitioning = false;
        isVictory = false;
        isDefeat = false;
        
        // Reset turn queue with wave announcement
        turnManager.ResetForNewWave(player, enemies, currentWaveNumber);
        
        // Refresh turn queue UI
        if (turnQueueUI != null)
        {
            turnQueueUI.RefreshDisplay();
        }
        
        UpdateCombatStatusUI();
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
        else if (combatActive && turnManager != null)
        {
            var currentActor = turnManager.CurrentActor;
            string actorInfo = currentActor != null ? currentActor.actorName : "Unknown";
            string stateInfo = "";
            
            switch (turnManager.CurrentState)
            {
                case TurnManager.TurnState.WaitingForPlayerAction:
                    stateInfo = "YOUR TURN - Choose Action";
                    combatStatusText.color = Color.cyan;
                    break;
                case TurnManager.TurnState.EnemyThinking:
                    stateInfo = $"{actorInfo} is thinking...";
                    combatStatusText.color = Color.yellow;
                    break;
                case TurnManager.TurnState.ExecutingAction:
                    stateInfo = $"{actorInfo} attacking!";
                    combatStatusText.color = Color.red;
                    break;
                case TurnManager.TurnState.ProcessingTurn:
                    stateInfo = "Processing...";
                    combatStatusText.color = Color.white;
                    break;
                case TurnManager.TurnState.WaveTransition:
                    stateInfo = $"WAVE {currentWaveNumber}!";
                    combatStatusText.color = Color.magenta;
                    break;
            }
            
            string waveInfo = remainingWaves.Count > 0 ? $" | Waves Left: {remainingWaves.Count}" : "";
            combatStatusText.text = stateInfo + waveInfo;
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
        if (player == null || turnManager == null)
            return;
        
        // While paused, explicitly disable action buttons
        if (Pause.IsPaused)
        {
            if (primaryAttackButton != null) primaryAttackButton.interactable = false;
            if (secondaryAttackButton != null) secondaryAttackButton.interactable = false;
            return;
        }
        
        bool canAct = turnManager.CanPlayerAct() && combatActive && !isVictory && !isDefeat && player.IsAlive;
        
        var cooldownManager = player.CooldownManager;
        
        if (primaryAttackButton != null)
        {
            bool weaponReady = cooldownManager?.CanUseWeapon(true) ?? false;
            primaryAttackButton.interactable = canAct && weaponReady;
        }
        
        if (secondaryAttackButton != null)
        {
            bool weaponReady = cooldownManager?.CanUseWeapon(false) ?? false;
            secondaryAttackButton.interactable = canAct && weaponReady;
        }
    }
    
    /// <summary>
    /// Called when player's turn starts
    /// </summary>
    private void OnPlayerTurnStarted()
    {
        UpdateButtonStates();
        UpdateCombatStatusUI();
    }
    
    /// <summary>
    /// Called when action execution starts
    /// </summary>
    private void OnActionStarted(CombatAction action)
    {
        UpdateCombatStatusUI();
    }
    
    /// <summary>
    /// Called when action execution completes
    /// </summary>
    private void OnActionCompleted(CombatAction action)
    {
        // Rebuild queue if any actors died
        if (turnManager != null)
        {
            turnManager.RebuildQueue(player, enemies);
        }
        
        UpdateCombatStatusUI();
    }
    
    /// <summary>
    /// Called when turn state changes
    /// </summary>
    private void OnTurnStateChanged(TurnManager.TurnState newState)
    {
        UpdateButtonStates();
        UpdateCombatStatusUI();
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
        
        // Pass the completed encounter context to the reward scene via RewardManager
        Encounter encounterForRewards = null;
        
        // Prefer the encounter actually used by BoothSelection if available
        if (BoothSelection.Instance != null)
        {
            encounterForRewards = BoothSelection.Instance.GetEncounterFromSelectedBooth();
        }
        
        // Fallback to CombatManager's fallbackEncounter if no booth encounter
        if (encounterForRewards == null && fallbackEncounter != null)
        {
            encounterForRewards = fallbackEncounter;
        }
        
        RewardManager.LastCompletedEncounter = encounterForRewards;
        
        yield return new WaitForSeconds(1f);
        
        if (!string.IsNullOrEmpty(victorySceneName))
        {
            SceneManager.LoadScene(victorySceneName);
        }
        else
        {
            Debug.LogWarning("[CombatManager] No victory scene configured");
        }
    }
    
}
