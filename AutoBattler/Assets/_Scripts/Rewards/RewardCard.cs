using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using UnityEngine.SceneManagement;

/// <summary>
/// Represents a single reward card in the reward selection UI with flip mechanic
/// </summary>
public class RewardCard : MonoBehaviour
{
    [Header("Card Sides")]
    [Tooltip("GameObject containing the back of the card")]
    public GameObject cardBack;
    
    [Tooltip("GameObject containing the front of the card (item details)")]
    public GameObject cardFront;
    
    [Header("Card Back UI")]
    [Tooltip("Button on the back of the card to flip it")]
    public Button backButton;
    
    [Header("Card Front UI")]
    public Image cardBackground;
    public Image itemIcon;
    public TMP_Text itemNameText;
    public TMP_Text itemDescriptionText;
    
    [Header("Visual Settings")]
    public Color normalColor = Color.white;
    public Color hoverColor = new Color(1f, 1f, 0.8f, 1f);
    
    [Header("Scene Settings")]
    public string menuSceneName = "Menus";
    
    private ItemData itemData;
    private Action<ItemData> onItemSelected;
    private bool isFlipped = false;
    
    private void Awake()
    {
        // Set up button listeners
        if (backButton != null)
        {
            backButton.onClick.AddListener(OnBackClicked);
        }
        
        // Start with back showing, front hidden
        ShowBack();
    }
    
    /// <summary>
    /// Initialize the card with item data
    /// </summary>
    public void Initialize(ItemData item, Action<ItemData> selectionCallback)
    {
        if (item == null)
        {
            Debug.LogError("[RewardCard] Cannot initialize with null ItemData");
            return;
        }
        
        itemData = item;
        onItemSelected = selectionCallback;
        
        // Reset to back side
        ShowBack();
        
        // Update the front UI (but keep it hidden until flipped)
        UpdateFrontUI();
        
        Debug.Log($"[RewardCard] Initialized with item: {itemData.displayName} ({itemData.itemID})");
    }
    
    /// <summary>
    /// Update the front card's UI elements with item data
    /// </summary>
    private void UpdateFrontUI()
    {
        if (itemData == null) return;
        
        // Set item icon
        if (itemIcon != null)
        {
            if (itemData.icon != null)
            {
                itemIcon.sprite = itemData.icon;
                itemIcon.enabled = true;
            }
            else
            {
                // If no icon, disable the image component
                itemIcon.enabled = false;
                Debug.LogWarning($"[RewardCard] Item '{itemData.displayName}' has no icon");
            }
        }
        
        // Set item name
        if (itemNameText != null)
        {
            itemNameText.text = itemData.displayName;
        }
        
        // Set item description
        if (itemDescriptionText != null)
        {
            itemDescriptionText.text = itemData.description;
        }
    }
    
    /// <summary>
    /// Called when the back of the card is clicked
    /// </summary>
    private void OnBackClicked()
    {
        if (isFlipped)
        {
            Debug.Log("[RewardCard] Card already flipped");
            return;
        }
        
        Debug.Log($"[RewardCard] Flipping card to reveal: {itemData?.displayName ?? "Unknown"}");
        
        // Flip to front
        FlipCard();
        
        // Notify that this item was selected
        if (itemData != null)
        {
            onItemSelected?.Invoke(itemData);
        }
    }
    
    /// <summary>
    /// Flip the card from back to front
    /// </summary>
    private void FlipCard()
    {
        isFlipped = true;
        ShowFront();
    }
    
    /// <summary>
    /// Show the back of the card
    /// </summary>
    private void ShowBack()
    {
        if (cardBack != null)
        {
            cardBack.SetActive(true);
        }
        
        if (cardFront != null)
        {
            cardFront.SetActive(false);
        }
        
        isFlipped = false;
    }
    
    /// <summary>
    /// Show the front of the card (item details)
    /// </summary>
    private void ShowFront()
    {
        if (cardBack != null)
        {
            cardBack.SetActive(false);
        }
        
        if (cardFront != null)
        {
            cardFront.SetActive(true);
            itemIcon.gameObject.SetActive(true);
            itemNameText.gameObject.SetActive(true);
        }
        
        isFlipped = true;
    }
    
    /// <summary>
    /// Enable or disable the card's interactivity
    /// </summary>
    public void SetInteractable(bool interactable)
    {
        if (backButton != null)
        {
            backButton.interactable = interactable;
        }
    }
    
    /// <summary>
    /// Reset the card to its initial state (back side showing)
    /// </summary>
    public void ResetCard()
    {
        ShowBack();
        SetInteractable(true);
    }
    
    /// <summary>
    /// Get the item data associated with this card
    /// </summary>
    public ItemData GetItemData()
    {
        return itemData;
    }
    
    /// <summary>
    /// Check if the card is currently flipped
    /// </summary>
    public bool IsFlipped()
    {
        return isFlipped;
    }
}
