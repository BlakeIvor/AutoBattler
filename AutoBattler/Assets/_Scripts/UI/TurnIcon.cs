using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Individual turn icon component
/// </summary>
public class TurnIcon : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Main icon image component")]
    public Image iconImage;
    
    [Tooltip("Background image component")]
    public Image backgroundImage;
    
    [Tooltip("Name text component")]
    public TextMeshProUGUI nameText;
    
    private CombatActor actor;
    private bool isCurrent;
    
    public void Setup(CombatActor actor, bool isCurrent)
    {
        this.actor = actor;
        this.isCurrent = isCurrent;
       // nameText.enabled = false;
        
        // Get or create icon image component if not assigned
        if (iconImage == null)
        {
            iconImage = GetComponent<Image>();
            if (iconImage == null)
            {
                iconImage = gameObject.AddComponent<Image>();
            }
        }
        
        UpdateDisplay();
    }
    
    public void SetColors(Color mainColor, Color roleColor)
    {
        
        if (backgroundImage != null)
        {
            backgroundImage.color = roleColor;
        }
    }
    
    private void UpdateDisplay()
    {
        // Set sprite from actor's character sprite
        if (actor != null && actor.icon != null && iconImage != null)
        {
            iconImage.sprite = actor.icon;
        }
        
        // Set name text
        if (nameText != null && actor != null)
        {
            nameText.text = actor.actorName;
            nameText.fontSize = isCurrent ? 14 : 10;
        }
    }
}
