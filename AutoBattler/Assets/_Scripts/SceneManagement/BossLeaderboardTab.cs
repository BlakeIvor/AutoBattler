using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using TMPro;

/// <summary>
/// Boss-specific leaderboard showing top damage dealers for the last boss fight.
/// Reads data from RewardManager.LastBossDamageRanking and displays top entries.
/// </summary>
public class BossLeaderboardTab : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Container where leaderboard entries will be spawned")]
    public Transform leaderboardContainer;

    [Tooltip("Prefab for individual leaderboard entry (reuse existing leaderboard entry prefab)")]
    public GameObject leaderboardEntryPrefab;

    [Tooltip("Text to show when no boss leaderboard data is available")]
    public TextMeshProUGUI emptyLeaderboardText;

    [Header("Display Settings")]
    [Tooltip("Maximum number of entries to display")]
    public int maxEntriesToDisplay = 10;

    private List<GameObject> spawnedEntries = new List<GameObject>();

    private void OnEnable()
    {
        // For overlay, refresh every time enabled and periodically
        RefreshBossLeaderboard();
        StartCoroutine(PeriodicRefresh());
    }

    private System.Collections.IEnumerator PeriodicRefresh()
    {
        while (gameObject.activeInHierarchy)
        {
            yield return new WaitForSeconds(2f);
            RefreshBossLeaderboard();
        }
    }

    public void RefreshBossLeaderboard()
    {
        ClearLeaderboard();

        // Prefer live ranking from BossFightManager if available, otherwise fall back to saved LastBossDamageRanking
        var ranking = global::BossFightManager.GetLiveDamageRanking();
        if (ranking == null || ranking.Count == 0)
        {
            ranking = global::RewardManager.LastBossDamageRanking;
        }
        if (ranking == null || ranking.Count == 0)
        {
            ShowEmptyLeaderboard();
            return;
        }

        // Sort by damage descending and take top N
        var top = ranking.OrderByDescending(x => x.damage).Take(maxEntriesToDisplay).ToList();

        for (int i = 0; i < top.Count; i++)
        {
            CreateEntry(i + 1, top[i]);
        }
    }

    private void ClearLeaderboard()
    {
        foreach (var go in spawnedEntries)
        {
            if (go != null) Destroy(go);
        }
        spawnedEntries.Clear();
        if (emptyLeaderboardText != null) emptyLeaderboardText.gameObject.SetActive(false);
    }

    private void ShowEmptyLeaderboard()
    {
        if (emptyLeaderboardText != null)
        {
            emptyLeaderboardText.gameObject.SetActive(true);
            emptyLeaderboardText.text = "No boss damage data available.";
        }
    }

    private void CreateEntry(int rank, global::RewardManager.BossDamageEntry data)
    {
        if (leaderboardEntryPrefab == null || leaderboardContainer == null)
        {
            Debug.LogError("[BossLeaderboardTab] Missing prefab or container");
            return;
        }

        GameObject entryObj = Instantiate(leaderboardEntryPrefab, leaderboardContainer);
        entryObj.name = $"BossLeaderboard_{rank}_{data.username}";
        spawnedEntries.Add(entryObj);

        var rankText = entryObj.transform.Find("RankText")?.GetComponent<UnityEngine.UI.Text>();
        var nameText = entryObj.transform.Find("NameText")?.GetComponent<UnityEngine.UI.Text>();
        var levelText = entryObj.transform.Find("LevelText")?.GetComponent<UnityEngine.UI.Text>();
        var bossDamageText = entryObj.transform.Find("BossDamageText")?.GetComponent<UnityEngine.UI.Text>();
        var backgroundImage = entryObj.GetComponent<Image>();

        if (rankText != null) rankText.text = $"#{rank}";
        if (nameText != null) nameText.text = data.username ?? "Player";

        // Attempt to resolve level from local database (by playerId if numeric) or leave blank
        int level = GetLevelForPlayer(data);
        if (level > 0)
        {
            if (levelText != null) levelText.text = $"Lv. {level}";
        }
        else
        {
            if (levelText != null) levelText.text = "";
        }

        if (bossDamageText != null) bossDamageText.text = data.damage.ToString();

        // Optionally highlight the current player
        if (global::Login.IsLoggedIn && data.username == global::Login.CurrentUsername && backgroundImage != null)
        {
            backgroundImage.color = new Color(1f, 0.9f, 0.5f, 0.4f);
        }
    }

    private int GetLevelForPlayer(global::RewardManager.BossDamageEntry entry)
    {
        if (entry == null) return 0;

        // Try parse playerId as int and lookup player data
        if (int.TryParse(entry.playerId, out int userId))
        {
            try
            {
                bool online = global::Login.IsOnlineMode();
                using (var db = new global::UserDatabaseManager())
                {
                    db.Initialize(online);
                    var pd = db.GetPlayerData(userId);
                    if (pd != null) return pd.level;
                }
            }
            catch { }
        }

        // Fallback: if username matches current user, get level from PlayerAccount
        if (global::Login.IsLoggedIn && entry.username == global::Login.CurrentUsername && global::PlayerAccount.Instance?.playerData != null)
        {
            return global::PlayerAccount.Instance.playerData.level;
        }

        return 0;
    }
}
