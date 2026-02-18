using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages the reward selection system. Shows 3 random items for the player to choose from.
/// Players must flip all cards to reveal items, then click Continue to receive all items.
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
    
    private List<ItemData> currentRewardOptions;
    private HashSet<int> flippedCardIndices = new HashSet<int>();
    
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
            continueButton.onClick.AddListener(OnContinueClicked);
        }
        
        if (showOnStart)
        {
            ShowRewards();
        }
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
        
        Debug.Log("[RewardManager] Showing reward selection");
        
        // Reset state
        flippedCardIndices.Clear();
        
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
                int randomIndex = Random.Range(0, availableItems.Count);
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
        
        Debug.Log($"[RewardManager] Generated {randomItems.Count} reward options");
        return randomItems;
    }
    
    /// <summary>
    /// Called when a player flips a card to reveal an item
    /// </summary>
    private void OnCardFlipped(int cardIndex, ItemData flippedItem)
    {
        if (flippedItem == null)
        {
            Debug.LogError("[RewardManager] Cannot process null item flip");
            return;
        }
        
        // Mark this card as flipped
        if (!flippedCardIndices.Contains(cardIndex))
        {
            flippedCardIndices.Add(cardIndex);
            Debug.Log($"[RewardManager] Card {cardIndex} flipped: {flippedItem.displayName} ({flippedCardIndices.Count}/3 revealed)");
        }
        
        // Disable this card's back button
        if (rewardCards[cardIndex] != null)
        {
            rewardCards[cardIndex].SetInteractable(false);
        }
        
        // Check if all 3 cards have been flipped
        if (flippedCardIndices.Count >= 3)
        {
            ShowContinueButton();
        }
    }
    
    /// <summary>
    /// Show the continue button after all cards are flipped
    /// </summary>
    private void ShowContinueButton()
    {
        Debug.Log("[RewardManager] All cards flipped - showing continue button");
        
        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(true);
            
            if (continueButtonText != null)
            {
                continueButtonText.text = "Continue";
            }
        }
    }
    
    /// <summary>
    /// Called when the continue button is clicked - gives all items to player
    /// </summary>
    private void OnContinueClicked()
    {
        Debug.Log("[RewardManager] Continue button clicked - giving all items to player");
        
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
            Debug.Log($"[RewardManager] All {currentRewardOptions.Count} items saved to player inventory");
        }
        
        // Load the Menus scene
        Debug.Log($"[RewardManager] Loading scene: {menuSceneName}");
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
        
        // Get current owned items
        List<string> ownedItems = new List<string>();
        if (PlayerAccount.Instance.playerData.ownedItems != null)
        {
            ownedItems.AddRange(PlayerAccount.Instance.playerData.ownedItems);
        }
        
        // Add the new item
        ownedItems.Add(item.itemID);
        
        // Update player data
        PlayerAccount.Instance.playerData.ownedItems = ownedItems.ToArray();
        
        Debug.Log($"[RewardManager] Item '{item.displayName}' added to player inventory");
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
        
        Debug.Log("[RewardManager] Reward panel hidden");
    }
    
    /// <summary>
    /// Public method to trigger rewards (can be called from buttons, combat end, etc.)
    /// </summary>
    [ContextMenu("Show Rewards (Debug)")]
    public void TriggerRewards()
    {
        ShowRewards();
    }
}
