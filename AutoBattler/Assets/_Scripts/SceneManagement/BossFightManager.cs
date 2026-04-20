using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// BossFightManager
/// - Polls a configurable server endpoint every `pollIntervalSeconds` for the list of players
/// - Spawns players into a shared boss fight and keeps them updated (equipment refresh every poll)
/// - Uses CombatActor auto-attack coroutines (damage over time based on `speed`)
/// - Boss attacks randomly
/// - Tracks cumulative damage per player and exports it at the end of the fight
/// - Loads `bossRewardsScene` with ranking available via RewardManager.LastBossDamageRanking
/// 
/// Notes:
/// - Server endpoints are configurable strings. The server JSON shape expected for player list is:
///   { "players": [ { "id":"123", "username":"Name", "level":1 } ] }
///   (Adjust on server to match this shape) 
/// - Equipment update endpoint should be a format string containing {0} for player id if needed
///   e.g. "https://api.example.com/players/{0}/equipment"
/// </summary>
public class BossFightManager : MonoBehaviour
{
    public static BossFightManager Instance;
    [Header("Server")]
    [Tooltip("Endpoint that returns JSON list of players. Expected shape: { \"players\": [ ... ] }")]
    public string playersListEndpoint = "";

    [Tooltip("Format string for fetching a single player's equipment. Use {0} to insert player id.")]
    public string equipmentEndpointFormat = "";

    [Tooltip("Optional auth token to attach as Bearer token for requests")]
    public string authToken = "";

    [Header("Polling")]
    [Tooltip("How often to poll the server for all players (seconds)")]
    public float pollIntervalSeconds = 300f; // 5 minutes

    [Header("Scene Prefabs / Spawn Points")]
    [Tooltip("Prefab GameObject that contains a CombatActor component to represent remote players")]
    public GameObject playerPrefab;

    [Tooltip("Optional CombatActor placed in scene to represent the boss (preferred). If null, bossPrefab will be instantiated")]
    public CombatActor bossActor; // can be assigned in scene

    [Tooltip("Prefab to instantiate for boss if `bossActor` is not assigned")]
    public GameObject bossPrefab;

    [Tooltip("Optional SpawnPointManager to drive player/enemy spawn locations")]
    public SpawnPointManager spawnPointManager;

    [Tooltip("Spawn point for the boss")]
    public Transform bossSpawnPoint;

    [Header("Scaling")]
    [Tooltip("Scale applied to spawned player instances")]
    public Vector3 playerScale = Vector3.one;

    [Tooltip("Scale applied to the boss instance")]
    public Vector3 bossScale = Vector3.one;

    [Header("Fight Settings")]
    [Tooltip("Scene to load after boss fight ends (rewards)" )]
    public string bossRewardsScene = "BossRewards";

    [Tooltip("Maximum fight duration in seconds (0 = unlimited)")]
    public float maxFightDurationSeconds = 0f; // 0 = no time limit

    [Tooltip("How long a player remains absent after dying (seconds)")]
    public float playerRespawnDelay = 60f;

    [Header("UI References")]
    [Tooltip("Text showing the boss name (TextMeshPro)")]
    public TextMeshProUGUI bossNameText;

    [Tooltip("Text showing boss current/max health (TextMeshPro)")]
    public TextMeshProUGUI bossHealthText;

    [Tooltip("RectTransform representing the health fill bar (width will be adjusted)")]
    public RectTransform bossHealthFill;

    [Tooltip("Text showing players currently fighting (names or count)")]
    public TextMeshProUGUI playersFightingText;

    [Header("UI Settings")]
    [Tooltip("Interval in seconds between periodic boss UI refreshes")]
    public float bossUIUpdateInterval = 3f;

    // runtime state
    private Dictionary<string, GameObject> activePlayerObjects = new Dictionary<string, GameObject>(); // playerId -> instance
    private Dictionary<string, Coroutine> playerAttackCoroutines = new Dictionary<string, Coroutine>();
    private Dictionary<string, int> damageByPlayer = new Dictionary<string, int>();

    private CombatActor bossInstance;
    private Coroutine bossAttackCoroutine;
    private Coroutine bossUIUpdateCoroutine;
    private bool fightActive = false;
    private float fightStartTime = 0f;
    // Last known total players count reported by server
    private int lastKnownTotalPlayers = 0;

    // simple DTOs for JSON parsing
    [System.Serializable]
    private class RemotePlayerList { public RemotePlayer[] players; }

    [System.Serializable]
    private class RemotePlayer { public string id; public string username; public int level; }

    // Track basic player info (username, level) for quick lookup without DB calls
    private class PlayerInfo { public string username; public int level; }
    private Dictionary<string, PlayerInfo> playerInfos = new Dictionary<string, PlayerInfo>();

    private void Start()
    {
        // Start boss fight immediately; scene is assumed to be dedicated to boss fights
        StartCoroutine(StartupRoutine());
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(this.gameObject);
    }

    private IEnumerator StartupRoutine()
    {
        // Ensure boss exists
        if (bossActor == null && bossPrefab != null)
        {
            // Instantiate as a child of bossSpawnPoint so it is attached, then zero local transform
            GameObject obj;
            if (bossSpawnPoint != null)
            {
                obj = Instantiate(bossPrefab, bossSpawnPoint);
                obj.transform.localPosition = Vector3.zero;
                obj.transform.localRotation = Quaternion.identity;
            }
            else
            {
                obj = Instantiate(bossPrefab, Vector3.zero, Quaternion.identity);
            }

            // Attempt to find CombatActor on root, then in children for flexible prefab layouts
            bossInstance = obj.GetComponent<CombatActor>();
            if (bossInstance == null)
            {
                bossInstance = obj.GetComponentInChildren<CombatActor>(true);
            }

            // If we found the actor (root or child), make sure it's positioned at the spawn point and zero local transform
            if (bossInstance != null && bossSpawnPoint != null)
            {
                bossInstance.transform.position = bossSpawnPoint.position;
                bossInstance.transform.rotation = bossSpawnPoint.rotation;
                bossInstance.transform.localPosition = Vector3.zero; // reset local offsets relative to its parent
            }

            // Apply configured boss scale to the instantiated object or its actor
            if (bossInstance != null)
            {
                bossInstance.transform.localScale = bossScale;
            }
            else
            {
                // If CombatActor not found on child, apply scale to root prefab instance
                obj.transform.localScale = bossScale;
            }
        }
        else if (bossActor != null)
        {
            // If assigned bossActor is a prefab asset (not in scene), instantiate a copy instead
            if (!bossActor.gameObject.scene.IsValid())
            {
                GameObject obj;
                if (bossSpawnPoint != null)
                {
                    obj = Instantiate(bossActor.gameObject, bossSpawnPoint);
                    obj.transform.localPosition = Vector3.zero;
                    obj.transform.localRotation = Quaternion.identity;
                }
                else
                {
                    obj = Instantiate(bossActor.gameObject, Vector3.zero, Quaternion.identity);
                }

                bossInstance = obj.GetComponent<CombatActor>() ?? obj.GetComponentInChildren<CombatActor>(true);
                if (bossInstance != null && bossSpawnPoint != null)
                {
                    bossInstance.transform.position = bossSpawnPoint.position;
                    bossInstance.transform.rotation = bossSpawnPoint.rotation;
                    bossInstance.transform.localPosition = Vector3.zero;
                }
            }
            else
            {
                bossInstance = bossActor;
                if (bossSpawnPoint != null && bossInstance != null)
                {
                    // Position existing scene actor at spawn point
                    bossInstance.transform.position = bossSpawnPoint.position;
                    bossInstance.transform.rotation = bossSpawnPoint.rotation;
                }
            }

            // Apply configured boss scale to the assigned actor
            if (bossInstance != null)
            {
                bossInstance.transform.localScale = bossScale;
            }
        }

        if (bossInstance == null)
        {
            Debug.LogError("[BossFightManager] No boss assigned or bossPrefab missing!");
            yield break;
        }

        // Ensure boss GameObject is active (it may be disabled in scene) and then initialize
        if (!bossInstance.gameObject.activeSelf)
        {
            bossInstance.gameObject.SetActive(true);
        }
        // Initialize boss if needed
        bossInstance.Initialize();

        // Update UI to reflect boss info
        RefreshBossUI();

        // Subscribe to death events to detect when boss or players die
        GameEvents.OnActorDied += OnActorDied;
        // Subscribe to health change events for immediate boss UI updates
        GameEvents.OnHealthChanged += OnHealthChanged;

        // Start polling loop and the boss fight
        fightActive = true;
        fightStartTime = Time.time;

        // Start with an immediate sync then periodic
        yield return StartCoroutine(SyncPlayersAndStartCoroutines());

        // Polling loop
        StartCoroutine(PollingLoop());
        // Start boss attack
        bossAttackCoroutine = StartCoroutine(BossAutoAttackLoop());
        // Start periodic boss UI refresh
        bossUIUpdateCoroutine = StartCoroutine(BossUIUpdateLoop());
    }

    private IEnumerator BossUIUpdateLoop()
    {
        while (fightActive)
        {
            RefreshBossUI();
            yield return new WaitForSeconds(Mathf.Max(0.1f, bossUIUpdateInterval));
        }
    }

    private IEnumerator PollingLoop()
    {
        while (fightActive)
        {
            yield return new WaitForSeconds(pollIntervalSeconds);

            // At each poll, update equipment for active players and spawn any new players
            yield return StartCoroutine(SyncPlayersAndStartCoroutines());

            // Update UI for players list
            RefreshPlayersFightingUI();

            // Check max fight duration
            if (maxFightDurationSeconds > 0f && Time.time - fightStartTime >= maxFightDurationSeconds)
            {
                Debug.Log("[BossFightManager] Max fight duration reached, ending fight.");
                EndFight();
                yield break;
            }
        }
    }

    private IEnumerator SyncPlayersAndStartCoroutines()
    {
        var remotePlayers = new List<RemotePlayer>();
        var fetched = false;

        yield return StartCoroutine(FetchPlayerList((list) => { if (list != null) { remotePlayers = list.ToList(); fetched = true; } }));

        if (!fetched)
        {
            Debug.LogWarning("[BossFightManager] Failed to fetch player list from server");
            yield break;
        }

        // Update last known total players from server
        lastKnownTotalPlayers = remotePlayers.Count;

        // Update equipment for players already in fight
        foreach (var kv in activePlayerObjects.ToArray())
        {
            string pid = kv.Key;
            // Update equipment from server for each active player (fire-and-forget)
            StartCoroutine(UpdatePlayerEquipment(pid));
        }

        foreach (var rp in remotePlayers)
        {
            if (string.IsNullOrEmpty(rp.id)) continue;
            if (activePlayerObjects.ContainsKey(rp.id)) continue; // already present

            // Spawn using SpawnPointManager if available; otherwise spawn at origin
            Vector3 spawnPos = Vector3.zero;
            Transform spawnTransform = null;
            if (spawnPointManager != null)
            {
                spawnTransform = spawnPointManager.GetNextPlayerSpawn();
            }

            if (spawnTransform != null)
            {
                spawnPos = spawnTransform.position;
            }

            if (playerPrefab == null)
            {
                Debug.LogError("[BossFightManager] playerPrefab not set!");
                continue;
            }

            var obj = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
            // Apply configured player scale
            obj.transform.localScale = playerScale;
            var actor = obj.GetComponent<CombatActor>();
            if (actor == null)
            {
                Debug.LogError("[BossFightManager] playerPrefab does not contain CombatActor component");
                Destroy(obj);
                continue;
            }
            // Align actor pivot to spawn position if pivotTransform exists
            if (actor.pivotTransform != null)
            {
                // Move root so that pivot matches spawnPos
                Vector3 pivotWorldPos = actor.pivotTransform.position;
                Vector3 delta = spawnPos - pivotWorldPos;
                obj.transform.position += delta;
            }


            // Configure actor as non-local player to use its own EquipmentConfiguration
            actor.isPlayer = false;
            if (!actor.gameObject.activeSelf)
            {
                actor.gameObject.SetActive(true);
            }
            actor.actorName = string.IsNullOrEmpty(rp.username) ? rp.id : rp.username;
            actor.Initialize();

            activePlayerObjects[rp.id] = obj;
            damageByPlayer[rp.id] = damageByPlayer.ContainsKey(rp.id) ? damageByPlayer[rp.id] : 0;

            // Start auto-attack coroutine for this player
            var c = StartCoroutine(PlayerAutoAttackLoop(actor, rp.id));
            playerAttackCoroutines[rp.id] = c;

            // Fetch and apply equipment immediately (do not block spawn)
            StartCoroutine(UpdatePlayerEquipment(rp.id));
        }
    }

    private IEnumerator FetchPlayerList(System.Action<RemotePlayer[]> result)
    {
        result?.Invoke(null);

        if (string.IsNullOrEmpty(playersListEndpoint))
        {
            Debug.LogWarning("[BossFightManager] playersListEndpoint not configured");
            yield break;
        }

        using (UnityWebRequest www = UnityWebRequest.Get(playersListEndpoint))
        {
            if (!string.IsNullOrEmpty(authToken))
            {
                www.SetRequestHeader("Authorization", "Bearer " + authToken);
            }

            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[BossFightManager] FetchPlayerList failed: {www.error}");
                yield break;
            }

            var json = www.downloadHandler.text;
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogWarning("[BossFightManager] Empty response when fetching players list");
                yield break;
            }

            try
            {
                var wrapper = JsonUtility.FromJson<RemotePlayerList>(json);
                if (wrapper != null && wrapper.players != null)
                {
                    result?.Invoke(wrapper.players);
                    yield break;
                }
                else
                {
                    Debug.LogWarning("[BossFightManager] Could not parse players list JSON into expected shape");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[BossFightManager] Exception parsing players list JSON: {ex.Message}");
            }
        }

        result?.Invoke(null);
    }

    private IEnumerator UpdatePlayerEquipment(string playerId)
    {
        if (string.IsNullOrEmpty(equipmentEndpointFormat) || string.IsNullOrEmpty(playerId))
            yield break;

        string url = string.Format(equipmentEndpointFormat, playerId);
        using (UnityWebRequest www = UnityWebRequest.Get(url))
        {
            if (!string.IsNullOrEmpty(authToken))
            {
                www.SetRequestHeader("Authorization", "Bearer " + authToken);
            }

            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[BossFightManager] UpdatePlayerEquipment failed for {playerId}: {www.error}");
                yield break;
            }

            var json = www.downloadHandler.text;
            if (string.IsNullOrEmpty(json))
            {
                yield break;
            }

            // Expecting: { playerId: "123", equippedItems: [ "Primary:ITEM_ID", ... ] }
            try
            {
                var parsed = JsonUtility.FromJson<EquipmentResponse>(json);
                if (parsed != null && parsed.equippedItems != null)
                {
                    // Apply to local actor instance if present
                    if (activePlayerObjects.TryGetValue(playerId, out var obj) && obj != null)
                    {
                        var actor = obj.GetComponent<CombatActor>();
                        if (actor != null)
                        {
                            ApplyEquipmentToActor(actor, parsed.equippedItems);
                        }
                    }
                }
                else
                {
                    // Fallback trigger
                    GameEvents.TriggerEquipmentChanged();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[BossFightManager] Failed parsing equipment JSON for {playerId}: {ex.Message}");
                GameEvents.TriggerEquipmentChanged();
            }
        }
    }

    [System.Serializable]
    private class EquipmentResponse
    {
        public string playerId;
        public string[] equippedItems;
    }

    private void ApplyEquipmentToActor(CombatActor actor, string[] equippedItems)
    {
        if (actor == null || equippedItems == null) return;

        var cfg = actor.equipment ?? new EquipmentConfiguration();
        cfg.useDirectReferences = false;

        // Reset ids
        cfg.helmetID = cfg.primaryWeaponID = cfg.secondaryWeaponID = cfg.armorID = cfg.bootsID = string.Empty;

        foreach (var entry in equippedItems)
        {
            if (string.IsNullOrEmpty(entry)) continue;
            var parts = entry.Split(':');
            if (parts.Length != 2) continue;
            var slot = parts[0];
            var id = parts[1];

            switch (slot)
            {
                case "Helmet": cfg.helmetID = id; break;
                case "Primary": cfg.primaryWeaponID = id; break;
                case "Secondary": cfg.secondaryWeaponID = id; break;
                case "Armor": cfg.armorID = id; break;
                case "Boots": cfg.bootsID = id; break;
            }
        }

        actor.equipment = cfg;

        // Apply equipment to actor without resetting health: use public method if available otherwise call Initialize()
        try
        {
            // Try to call a public refresh method if CombatActor exposes it
            var method = actor.GetType().GetMethod("ApplyEquipmentConfiguration");
            if (method != null)
            {
                method.Invoke(actor, new object[] { cfg });
                return;
            }
        }
        catch { }

        // Fallback: re-initialize (may reset health)
        actor.Initialize();
    }

    private IEnumerator PlayerAutoAttackLoop(CombatActor actor, string playerId)
    {
        if (actor == null) yield break;

        while (fightActive && bossInstance != null && bossInstance.IsAlive)
        {
            if (actor == null) break;

            if (!actor.IsAlive)
            {
                // actor currently dead - wait until respawn handled elsewhere
                yield return null;
                continue;
            }

            // Attack frequency based on speed (higher speed -> shorter delay)
            float interval = Mathf.Clamp(5f / Mathf.Max(1, actor.speed), 0.2f, 10f);
            yield return new WaitForSeconds(interval);

            if (!fightActive || bossInstance == null || !bossInstance.IsAlive) break;
            // Use the weapon instance flow so modular effects and animation events fire
            var weaponInstance = actor.GetWeaponInstance(true);

            if (weaponInstance == null || !weaponInstance.IsReady)
            {
                // Fallback: do a simple hit using raw calculation if no weapon instance
                var primaryItem = actor.GetEquippedItem(ItemTypes.Primary);
                int baseDamage = actor.CalculateWeaponPower(primaryItem);
                int actual = bossInstance.ReceiveAttack(actor, baseDamage);

                if (!string.IsNullOrEmpty(playerId))
                {
                    if (!damageByPlayer.ContainsKey(playerId)) damageByPlayer[playerId] = 0;
                    damageByPlayer[playerId] += actual;
                }
            }
            else
            {
                // Follow the CombatAction execution steps to ensure events fire
                // Cast
                try { weaponInstance.OnCast(bossInstance); } catch { }

                // Hit / damage calculation
                int baseDamage = weaponInstance.AttackPower;
                int weaponDamage = weaponInstance.OnHit(bossInstance, baseDamage);

                int actualDamage = 0;
                if (weaponInstance.HandlesDamage())
                {
                    actualDamage = weaponDamage;
                }
                else
                {
                    if (weaponDamage > 0)
                        actualDamage = bossInstance.ReceiveAttack(actor, weaponDamage);
                }

                // Completion (start cooldowns, trigger completion events)
                try { weaponInstance.OnComplete(bossInstance, actualDamage); } catch { }

                // Track damage
                if (!string.IsNullOrEmpty(playerId))
                {
                    if (!damageByPlayer.ContainsKey(playerId)) damageByPlayer[playerId] = 0;
                    damageByPlayer[playerId] += actualDamage;
                }
            }
        }
    }

    private IEnumerator BossAutoAttackLoop()
    {
        if (bossInstance == null) yield break;

        while (fightActive && bossInstance.IsAlive)
        {
            // Frequency from boss speed
            float interval = Mathf.Clamp(5f / Mathf.Max(1, bossInstance.speed), 0.2f, 10f);
            yield return new WaitForSeconds(interval);

            if (!fightActive || !bossInstance.IsAlive) break;

            // Pick a random alive player target
            var alivePlayers = activePlayerObjects.Values
                .Select(o => o.GetComponent<CombatActor>())
                .Where(a => a != null && a.IsAlive).ToList();

            if (alivePlayers.Count == 0)
            {
                // No alive players; nothing to do until someone respawns / joins
                continue;
            }

            var target = alivePlayers[Random.Range(0, alivePlayers.Count)];
            var primaryItem = bossInstance.GetEquippedItem(ItemTypes.Primary);
            int baseDamage = bossInstance.CalculateWeaponPower(primaryItem);

            int actual = target.ReceiveAttack(bossInstance, baseDamage);

            // When boss attacks, do not credit damage to players (boss deals damage)
        }
    }

    private void OnActorDied(ICombatActor actor)
    {
        // Check if actor corresponds to a tracked player or the boss
        if (actor == null) return;

        // If boss died -> end fight
        if (bossInstance != null && (object)actor == bossInstance)
        {
            Debug.Log("[BossFightManager] Boss died, ending fight");
            EndFight();
            return;
        }

        // Try to find matching player id
        var match = activePlayerObjects.FirstOrDefault(kv => kv.Value != null && kv.Value.GetComponent<CombatActor>() == (object)actor);
        if (!string.IsNullOrEmpty(match.Key))
        {
            string pid = match.Key;
            // Stop attack coroutine for that player
            if (playerAttackCoroutines.TryGetValue(pid, out var c))
            {
                if (c != null) StopCoroutine(c);
                playerAttackCoroutines.Remove(pid);
            }

            // Remove and schedule respawn
            if (activePlayerObjects.TryGetValue(pid, out var obj))
            {
                // Destroy dead object (CombatActor might already destroy it after fading)
                if (obj != null)
                {
                    Destroy(obj);
                }
                activePlayerObjects.Remove(pid);
            }

            StartCoroutine(RespawnPlayerAfterDelay(pid, playerRespawnDelay));
        }

        // Update UI whenever actors die
        RefreshPlayersFightingUI();
        RefreshBossUI();
    }

    private void OnHealthChanged(ICombatActor actor)
    {
        // If the boss health changed, refresh UI immediately
        if (bossInstance != null && actor != null && (object)actor == bossInstance)
        {
            RefreshBossUI();
        }
    }

    private IEnumerator RespawnPlayerAfterDelay(string playerId, float delay)
    {
        yield return new WaitForSeconds(delay);

        // Ask server for this player's data and then spawn them back in (we rely on next polling cycle as well)
        // If player is still in server's list, they'll be included on next poll and spawned then. To be responsive, we try a single fetch of full list now.
        var remotePlayers = new List<RemotePlayer>();
        bool fetched = false;
        yield return StartCoroutine(FetchPlayerList((list) => { if (list != null) { remotePlayers = list.ToList(); fetched = true; } }));

        if (!fetched)
        {
            // If fetch failed, we'll rely on the next scheduled poll. Skip immediate respawn.
            yield break;
        }

        var rp = remotePlayers.FirstOrDefault(p => p.id == playerId);
        if (rp == null)
        {
            // Player not present on server list
            yield break;
        }

        // Spawn as in SyncPlayersAndStartCoroutines (reuse method by doing a mini-spawn)
        Vector3 spawnPos = Vector3.zero;
        if (spawnPointManager != null && spawnPointManager.enemySpawnPoints != null && spawnPointManager.enemySpawnPoints.Length > 0)
        {
            var t = spawnPointManager.GetNextEnemySpawn();
            spawnPos = t != null ? t.position : Vector3.zero;
        }

        if (playerPrefab == null)
        {
            Debug.LogError("[BossFightManager] playerPrefab not set for respawn!");
            yield break;
        }

        var obj = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
        // Ensure spawned object uses configured scale (respawn/initial spawn)
        obj.transform.localScale = playerScale;
        var actor = obj.GetComponent<CombatActor>();
        if (actor == null)
        {
            Destroy(obj);
            yield break;
        }

        // Spawned remote players should be treated as non-local actors
        actor.isPlayer = false;
        if (!actor.gameObject.activeSelf)
        {
            actor.gameObject.SetActive(true);
        }
        actor.actorName = string.IsNullOrEmpty(rp.username) ? rp.id : rp.username;
        actor.Initialize();

        activePlayerObjects[playerId] = obj;
        damageByPlayer[playerId] = damageByPlayer.ContainsKey(playerId) ? damageByPlayer[playerId] : 0;

        var c = StartCoroutine(PlayerAutoAttackLoop(actor, playerId));
        playerAttackCoroutines[playerId] = c;

        // Refresh equipment
        StartCoroutine(UpdatePlayerEquipment(playerId));
    }

    private void EndFight()
    {
        if (!fightActive) return;
        fightActive = false;

        // Stop coroutines
        if (bossAttackCoroutine != null) StopCoroutine(bossAttackCoroutine);
        foreach (var c in playerAttackCoroutines.Values) if (c != null) StopCoroutine(c);
        playerAttackCoroutines.Clear();

        // Build ranking
        var ranking = damageByPlayer.Select(kv => new RewardManager.BossDamageEntry { playerId = kv.Key, username = activePlayerObjects.TryGetValue(kv.Key, out var o) && o != null ? o.GetComponent<CombatActor>()?.actorName ?? kv.Key : kv.Key, damage = kv.Value })
            .OrderByDescending(x => x.damage)
            .ToList();

        // Save into RewardManager for use in rewards/leaderboard UI
        RewardManager.LastBossDamageRanking = ranking;

        // Export to server if necessary (left as a future integration point)

        // Load rewards scene that will display the ranking
        SceneManager.LoadScene(bossRewardsScene);
    }

    #region UI Helpers

    private void RefreshBossUI()
    {
        if (bossInstance == null) return;

        if (bossNameText != null)
        {
            bossNameText.text = bossInstance.actorName ?? "Boss";
        }

        if (bossHealthText != null)
        {
            bossHealthText.text = $"{bossInstance.currentHealth}/{bossInstance.maxHealth}";
        }

        if (bossHealthFill != null)
        {
            float pct = 0f;
            if (bossInstance.maxHealth > 0)
                pct = Mathf.Clamp01((float)bossInstance.currentHealth / (float)bossInstance.maxHealth);

            // Adjust width by setting localScale.x or sizeDelta.x.
            // We'll use sizeDelta to set width relative to original width.
            var parent = bossHealthFill.parent as RectTransform;
            if (parent != null)
            {
                float fullWidth = parent.rect.width;
                bossHealthFill.sizeDelta = new Vector2(fullWidth * pct, bossHealthFill.sizeDelta.y);
            }
        }
    }

    private void RefreshPlayersFightingUI()
    {
        if (playersFightingText == null) return;
        // Show number of active (alive) players / total players reported by server
        int activeCount = activePlayerObjects.Values
            .Count(o => o != null && o.GetComponent<CombatActor>() != null && o.GetComponent<CombatActor>().IsAlive);

        int total = Mathf.Max(0, lastKnownTotalPlayers);
        playersFightingText.text = $"Players: {activeCount}/{total}";
    }

    #endregion

    private void OnDestroy()
    {
        GameEvents.OnActorDied -= OnActorDied;
        GameEvents.OnHealthChanged -= OnHealthChanged;
    }

    /// <summary>
    /// Provide a live snapshot of the current damage ranking for UI/leaderboards.
    /// Returns null if no instance exists or no data available.
    /// </summary>
    public static System.Collections.Generic.List<global::RewardManager.BossDamageEntry> GetLiveDamageRanking()
    {
        if (Instance == null) return null;
        if (Instance.damageByPlayer == null || Instance.damageByPlayer.Count == 0) return null;

        var list = new System.Collections.Generic.List<global::RewardManager.BossDamageEntry>();
        foreach (var kv in Instance.damageByPlayer)
        {
            string pid = kv.Key;
            int dmg = kv.Value;
            string uname = pid;
            if (Instance.activePlayerObjects != null && Instance.activePlayerObjects.TryGetValue(pid, out var obj) && obj != null)
            {
                var actor = obj.GetComponent<CombatActor>();
                if (actor != null && !string.IsNullOrEmpty(actor.actorName)) uname = actor.actorName;
            }

            list.Add(new global::RewardManager.BossDamageEntry { playerId = pid, username = uname, damage = dmg });
        }

        return list.OrderByDescending(x => x.damage).ToList();
    }
}
