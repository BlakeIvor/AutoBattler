using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using UnityEngine.SceneManagement;

/// <summary>
/// Represents a single reward card in the reward selection UI with flip mechanic.
/// Can show either an item reward or an experience reward.
/// </summary>
public class RewardCard : MonoBehaviour
{
    [Header("Card Sides")]
    [Tooltip("GameObject containing the back of the card")]
    public GameObject cardBack;
    
    [Tooltip("GameObject containing the front of the card (item or exp details)")]
    public GameObject cardFront;
    
    [Header("Card Back UI")]
    [Tooltip("Button on the back of the card to flip it")]
    public Button backButton;
    public Image cardBackImage;
    
    [Header("Card Front UI")]
    public Image cardBackground;
    public Image itemIcon;
    public TMP_Text itemNameText;
    public TMP_Text itemDescriptionText;
    public TMP_Text expAmountText;

    [Header("EXP Display")]
    public Sprite expIcon;
    
    [Header("Visual Settings")]
    public Color normalColor = Color.white;
    public Color hoverColor = new Color(1f, 1f, 0.8f, 1f);
    
    [Header("Scene Settings")]
    public string menuSceneName = "Menus";
    
    private ItemData itemData;
    private bool isExpReward;
    private int expAmount;
    private int expBefore;
    private int expAfter;
    private int levelBefore;
    private int levelAfter;
    private Action<ItemData> onItemSelected;
    private Action<int,int,int,int> onExpSelected;
    private bool isFlipped = false;
    
    private void Awake()
    {
        if (backButton != null)
        {
            backButton.onClick.AddListener(OnBackClicked);
        }
        
        ShowBack();
    }
    
    /// <summary>
    /// Initialize the card with item data (item reward mode).
    /// </summary>
    public void Initialize(ItemData item, Action<ItemData> selectionCallback)
    {
        if (item == null)
        {
            Debug.LogError("[RewardCard] Cannot initialize with null ItemData");
            return;
        }
        
        isExpReward = false;
        itemData = item;
        onItemSelected = selectionCallback;
        onExpSelected = null;
        
        ShowBack();
        UpdateFrontUI();
        
        Debug.Log($"[RewardCard] Initialized with item: {itemData.displayName} ({itemData.itemID})");
    }
    
    /// <summary>
    /// Initialize the card as an EXP reward card.
    /// </summary>
    public void InitializeExp(int expGain, int levelBeforeValue, int levelAfterValue, int expBeforeValue, int expAfterValue, Action<int,int,int,int> selectionCallback)
    {
        isExpReward = true;
        itemData = null;
        onItemSelected = null;
        onExpSelected = selectionCallback;
        
        expAmount = expGain;
        levelBefore = levelBeforeValue;
        levelAfter = levelAfterValue;
        expBefore = expBeforeValue;
        expAfter = expAfterValue;
        
        ShowBack();
        UpdateFrontUI();
        
        Debug.Log($"[RewardCard] Initialized with EXP reward: +{expGain} EXP (Level {levelBefore}->{levelAfter})");
    }
    
    /// <summary>
    /// Update the front card's UI elements with reward data.
    /// </summary>
    private void UpdateFrontUI()
    {
        if (!isExpReward)
        {
            if (itemData == null) return;
            
            if (itemIcon != null)
            {
                if (itemData.icon != null)
                {
                    itemIcon.sprite = itemData.icon;
                    itemIcon.enabled = true;
                }
                else
                {
                    itemIcon.enabled = false;
                    Debug.LogWarning($"[RewardCard] Item '{itemData.displayName}' has no icon");
                }
            }
            
            if (itemNameText != null)
            {
                itemNameText.text = itemData.displayName;
            }
            
            if (itemDescriptionText != null)
            {
                itemDescriptionText.text = itemData.description;
            }

            if (expAmountText != null)
            {
                expAmountText.gameObject.SetActive(false);
            }
        }
        else
        {
            // EXP reward display
            if (itemIcon != null)
            {
                itemIcon.sprite = expIcon;
                itemIcon.enabled = expIcon != null;
            }
            
            if (itemNameText != null)
            {
                itemNameText.text = "EXP Reward";
            }
            
            if (itemDescriptionText != null)
            {
                itemDescriptionText.text = $"+{expAmount} EXP\nLevel {levelBefore} -> {levelAfter}";
            }

            if (expAmountText != null)
            {
                expAmountText.gameObject.SetActive(true);
                expAmountText.text = expAmount.ToString();
            }
        }
    }
    
    /// <summary>
    /// Called when the back of the card is clicked.
    /// </summary>
    private void OnBackClicked()
    {
        if (isFlipped)
        {
            Debug.Log("[RewardCard] Card already flipped");
            return;
        }
        
        FlipCard();
        
        if (!isExpReward && itemData != null)
        {
            onItemSelected?.Invoke(itemData);
        }
        else if (isExpReward)
        {
            onExpSelected?.Invoke(expAmount, levelBefore, levelAfter, expAfter);
        }
    }
    
    /// <summary>
    /// Flip the card from back to front.
    /// </summary>
    private void FlipCard()
    {
        isFlipped = true;
        ShowFront();
    }
    
    /// <summary>
    /// Show the back of the card.
    /// </summary>
    private void ShowBack()
    {
        if (cardBack != null) cardBack.SetActive(true);
        if (cardFront != null) cardFront.SetActive(false);
        isFlipped = false;
    }

    public void SetCardBackSprite(Sprite sprite)
    {
        if (cardBackImage != null)
        {
            cardBackImage.sprite = sprite;
            cardBackImage.enabled = sprite != null;
        }
    }
    
    /// <summary>
    /// Show the front of the card (reward details).
    /// </summary>
    private void ShowFront()
    {
        if (cardBack != null) cardBack.SetActive(false);
        if (cardFront != null)
        {
            cardFront.SetActive(true);
            if (itemIcon != null) itemIcon.gameObject.SetActive(true);
            if (itemNameText != null) itemNameText.gameObject.SetActive(true);
        }
        isFlipped = true;
    }
    
    /// <summary>
    /// Enable or disable the card's interactivity.
    /// </summary>
    public void SetInteractable(bool interactable)
    {
        if (backButton != null)
        {
            backButton.interactable = interactable;
        }
    }
    
    /// <summary>
    /// Reset the card to its initial state (back side showing).
    /// </summary>
    public void ResetCard()
    {
        ShowBack();
        SetInteractable(true);
    }
    
    /// <summary>
    /// Get the item data associated with this card.
    /// </summary>
    public ItemData GetItemData()
    {
        return itemData;
    }
    
    /// <summary>
    /// Check if the card is currently flipped.
    /// </summary>
    public bool IsFlipped()
    {
        return isFlipped;
    }
}
