using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.SceneManagement;
using System;
using AutoBattlerCombat; // for LootTable, ExpRewardTable, ItemData

/// <summary>
/// Manages the reward selection system. Shows 3 random items for the player to choose from.
/// Players must flip all cards to reveal rewards, then click Continue.
/// </summary>
public class RewardManager : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Parent canvas/panel that contains the reward UI")]
    public GameObject rewardPanel;
    
    [Tooltip("The 3 reward cards (assign in inspector)")]
    public RewardCard[] rewardCards = new RewardCard[3];
    
    [Tooltip("Continue button that appears after all cards are flipped")]
    public Button continueButton;
    
    [Tooltip("Optional text component for the continue button")]
    public TMPro.TMP_Text continueButtonText;
    
    [Header("Settings")]
    [Tooltip("Should the reward panel be shown on Start?")]
    public bool showOnStart = false;
    
    [Tooltip("Should unique items only be offered? (no duplicates in the 3 cards)")]
    public bool uniqueItemsOnly = true;
    
    [Tooltip("Scene to load when continue is clicked")]
    public string menuSceneName = "Menus";
    
    [Header("Defaults")]
    [Range(0f, 1f)]
    [Tooltip("Global default chance to award EXP instead of item if encounter doesn't override.")]
    public float globalExpChance = 0.3f; // 30% exp, 70% item

    [Header("Card Back Sprites")]
    [Tooltip("Sprites mapped by rarity index (0-based).")]
    public List<Sprite> rarityBackSprites = new List<Sprite>();

    [Tooltip("Sprite used for EXP reward cards.")]
    public Sprite expBackSprite;
    
    /// <summary>
    /// Encounter that was just completed. Set by CombatManager before loading the Rewards scene.
    /// </summary>
    public static Encounter LastCompletedEncounter;

    /// <summary>
    /// Leaderboard for last boss fight damage. Populated by BossFightManager at the end of a boss fight.
    /// </summary>
    public static List<BossDamageEntry> LastBossDamageRanking;

    /// <summary>
    /// Simple DTO representing per-player boss damage for the rewards scene and leaderboard.
    /// </summary>
    [System.Serializable]
    public class BossDamageEntry
    {
        public string playerId;
        public string username;
        public int damage;
    }
    
    private List<ItemData> currentRewardOptions;
    private HashSet<int> flippedCardIndices = new HashSet<int>();
    private Encounter currentEncounter;
    private int flippedCount = 0; // number of cards that have been flipped/selected
    
    void Start()
    {
        // Hide the reward panel initially
        if (rewardPanel != null)
        {
            rewardPanel.SetActive(false);
        }
        
        // Hide continue button initially
        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(false);
            continueButton.interactable = false;
            continueButton.onClick.AddListener(OnContinueClicked);
        }
        
        if (showOnStart)
        {
            ShowRewards();
        }
        
        LoadEncounterFromCombatManager();
        GenerateRewards();
    }
    
    /// <summary>
    /// Show the reward selection UI with 3 random items
    /// </summary>
    public void ShowRewards()
    {
        if (GameManager.Instance?.itemDatabase == null)
        {
            Debug.LogError("[RewardManager] Cannot show rewards - ItemDatabase not available");
            return;
        }
        
        if (rewardCards == null || rewardCards.Length < 3)
        {
            Debug.LogError("[RewardManager] Cannot show rewards - need 3 RewardCards assigned");
            return;
        }
        
        // Reset state
        flippedCardIndices.Clear();
        flippedCount = 0;
        
        // Generate 3 random items
        currentRewardOptions = GenerateRandomItems(3);
        
        if (currentRewardOptions.Count < 3)
        {
            Debug.LogError("[RewardManager] Not enough items in database to generate 3 rewards");
            return;
        }
        
        // Initialize each card with an item
        for (int i = 0; i < 3; i++)
        {
            if (rewardCards[i] != null)
            {
                int cardIndex = i; // Capture for lambda
                rewardCards[i].Initialize(currentRewardOptions[i], (item) => OnCardFlipped(cardIndex, item));
                rewardCards[i].SetInteractable(true);
            }
        }
        
        // Hide continue button until all cards are flipped
        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(false);
            continueButton.interactable = false;
        }
        
        // Show the reward panel
        if (rewardPanel != null)
        {
            rewardPanel.SetActive(true);
        }
    }
    
    /// <summary>
    /// Generate a list of random items from the database
    /// </summary>
    private List<ItemData> GenerateRandomItems(int count)
    {
        List<ItemData> randomItems = new List<ItemData>();
        ItemDatabase database = GameManager.Instance.itemDatabase;
        
        if (database.Count < count)
        {
            Debug.LogWarning($"[RewardManager] Database only has {database.Count} items, requested {count}");
            count = database.Count;
        }
        
        if (uniqueItemsOnly && database.Count >= count)
        {
            // Generate unique items (no duplicates)
            List<ItemData> availableItems = new List<ItemData>(database.items);
            
            for (int i = 0; i < count && availableItems.Count > 0; i++)
            {
                int randomIndex = UnityEngine.Random.Range(0, availableItems.Count);
                ItemData selectedItem = availableItems[randomIndex];
                
                if (selectedItem != null)
                {
                    randomItems.Add(selectedItem);
                    availableItems.RemoveAt(randomIndex); // Remove to prevent duplicates
                }
            }
        }
        else
        {
            // Allow duplicates
            for (int i = 0; i < count; i++)
            {
                ItemData randomItem = database.GetRandomItem();
                if (randomItem != null)
                {
                    randomItems.Add(randomItem);
                }
            }
        }
        return randomItems;
    }
    
    /// <summary>
    /// Called when a player flips a card to reveal an item
    /// </summary>
    private void OnCardFlipped(int cardIndex, ItemData flippedItem)
    {
        // Legacy OnCardFlipped is no longer used for gating the continue button
        // Kept for backward compatibility; no-op for new EXP/item system
    }
    
    /// <summary>
    /// Show the continue button after all cards are flipped
    /// </summary>
    private void ShowContinueButton()
    {
        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(true);
            continueButton.interactable = true;
            
            if (continueButtonText != null)
            {
                continueButtonText.text = "Tap Anywhere to Continue";
            }
        }
    }
    
    private void RegisterCardFlipped()
    {
        flippedCount++;
        if (flippedCount >= rewardCards.Length)
        {
            ShowContinueButton();
        }
    }
    
    /// <summary>
    /// Called when the continue button is clicked - gives all items to player
    /// </summary>
    private void OnContinueClicked()
    {
        // Give all revealed items to the player
        foreach (var item in currentRewardOptions)
        {
            if (item != null)
            {
                GiveItemToPlayer(item);
            }
        }
        
        // Save all changes to database
        if (PlayerAccount.Instance != null)
        {
            PlayerAccount.Instance.SavePlayerData();
        }
        
        // Load the Menus scene
        SceneManager.LoadScene(menuSceneName);
    }
    
    /// <summary>
    /// Add an item to the player's inventory
    /// </summary>
    private void GiveItemToPlayer(ItemData item)
    {
        if (PlayerAccount.Instance?.playerData == null)
        {
            Debug.LogError("[RewardManager] Cannot give item - PlayerAccount not available");
            return;
        }
        
        List<string> ownedItems = new List<string>();
        if (PlayerAccount.Instance.playerData.ownedItems != null)
        {
            ownedItems.AddRange(PlayerAccount.Instance.playerData.ownedItems);
        }
        
        ownedItems.Add(item.itemID);
        PlayerAccount.Instance.playerData.ownedItems = ownedItems.ToArray();
    }
    
    /// <summary>
    /// Hide the reward selection UI
    /// </summary>
    public void HideRewards()
    {
        if (rewardPanel != null)
        {
            rewardPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// Public method to trigger rewards (can be called from buttons, combat end, etc.)
    /// </summary>
    [ContextMenu("Show Rewards (Debug)")]
    public void TriggerRewards()
    {
        ShowRewards();
    }
    
    private void LoadEncounterFromCombatManager()
    {
        currentEncounter = LastCompletedEncounter;
        if (currentEncounter == null)
        {
            Debug.LogWarning("[RewardManager] No LastCompletedEncounter set. Using global defaults only.");
        }
    }
    
    private void GenerateRewards()
    {
        if (rewardCards == null || rewardCards.Length == 0)
        {
            Debug.LogWarning("[RewardManager] No reward cards assigned.");
            return;
        }
        
        foreach (var card in rewardCards)
        {
            GenerateRewardForCard(card);
        }
    }
    
    private void GenerateRewardForCard(RewardCard card)
    {
        if (card == null) return;
        
        var pd = PlayerAccount.Instance?.playerData;
        if (pd == null)
        {
            Debug.LogWarning("[RewardManager] Cannot generate reward - missing PlayerData.");
            return;
        }
        
        float expChance = globalExpChance;
        LootTable lootTable = null;
        ExpRewardTable expTable = null;
        
        if (currentEncounter != null)
        {
            if (currentEncounter.itemRewardChanceOverride >= 0f)
            {
                expChance = 1f - Mathf.Clamp01(currentEncounter.itemRewardChanceOverride);
            }
            lootTable = currentEncounter.lootTable;
            expTable = currentEncounter.expRewardTable;
        }
        
        bool giveExp = UnityEngine.Random.value < expChance;
        
        if (giveExp)
        {
            int rarity = lootTable != null ? lootTable.RollRarity() : 1;
            float percent = expTable != null ? expTable.GetPercentForRarity(rarity) : 0.3f;
            
            int currentLevel = Mathf.Max(1, pd.level);
            int currentExp = Mathf.Max(0, pd.experience);
            int expToNext = CalculateExpToNext(currentLevel);
            int gainedExp = Mathf.FloorToInt(expToNext * percent);
            if (gainedExp <= 0) gainedExp = 1;
            
            int newExp = currentExp + gainedExp;
            int newLevel = currentLevel;
            
            while (true)
            {
                int needed = CalculateExpToNext(newLevel);
                if (newExp >= needed)
                {
                    newExp -= needed;
                    newLevel++;
                }
                else break;
            }
            
            card.InitializeExp(gainedExp, currentLevel, newLevel, currentExp, newExp, OnExpCardSelected);
            card.SetCardBackSprite(expBackSprite);
        }
        else
        {
            if (lootTable == null)
            {
                Debug.LogWarning("[RewardManager] No LootTable configured; falling back to EXP reward.");
                GenerateRewardForCard(card);
                return;
            }
            
            int rarity = lootTable.RollRarity();
            ItemData rewardItem = lootTable.GetRandomItemForRarity(rarity);
            if (rewardItem == null)
            {
                Debug.LogWarning("[RewardManager] LootTable returned null item; falling back to EXP reward.");
                GenerateRewardForCard(card);
                return;
            }
            
            card.Initialize(rewardItem, OnItemCardSelected);
            card.SetCardBackSprite(GetRarityBackSprite(rarity));
        }
    }

    private Sprite GetRarityBackSprite(int rarity)
    {
        if (rarityBackSprites == null || rarityBackSprites.Count == 0)
        {
            return null;
        }

        int index = Mathf.Clamp(rarity - 1, 0, rarityBackSprites.Count - 1);
        return rarityBackSprites[index];
    }
    
    private int CalculateExpToNext(int currentLevel)
    {
        float l = currentLevel;
        float value = l * (l - 1f) / 30f * 100f;
        return Mathf.FloorToInt(value) + 100;
    }
    
    private void OnItemCardSelected(ItemData item)
    {
        RegisterCardFlipped();
        
        var pd = PlayerAccount.Instance?.playerData;
        if (pd != null)
        {
            var owned = new List<string>(pd.ownedItems ?? new string[0]);
            owned.Add(item.itemID);
            pd.ownedItems = owned.ToArray();
            pd.itemsCollected++;
            
            PlayerAccount.Instance.SavePlayerData();
        }
    }
    
    private void OnExpCardSelected(int gainedExp, int levelBefore, int levelAfter, int newExp)
    {
        RegisterCardFlipped();
        
        var pd = PlayerAccount.Instance?.playerData;
        if (pd != null)
        {
            int levelGained = Mathf.Max(0, levelAfter - levelBefore);
            pd.level = levelAfter;
            pd.experience = newExp;

            if (levelGained > 0)
            {
                pd.maxHealth += levelGained;
                pd.speed += levelGained;
                pd.strength += levelGained;
                pd.intelligence += levelGained;
                pd.focus += levelGained;
                pd.dexterity += levelGained;
                pd.bulk += levelGained;
            }
            
            PlayerAccount.Instance.SavePlayerData();
        }
    }
}
