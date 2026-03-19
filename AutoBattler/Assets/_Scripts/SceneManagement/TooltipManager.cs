using TMPro;
using UnityEngine;
using System.Text;

public class TooltipManager : MonoBehaviour
{
    public static TooltipManager Instance { get; private set; }

    [Header("Tooltip Text Target")]
    [SerializeField] private TMP_Text tooltipText; // Assign the right-panel text area here

    [Header("Behavior")]
    [Tooltip("If true, tooltip text is cleared when hover ends. If false, the last tooltip stays visible until replaced.")]
    [SerializeField] private bool clearOnHoverExit = true;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Start with an empty tooltip so the panel can be always-visible if desired.
        if (tooltipText != null)
        {
            tooltipText.text = string.Empty;
        }
    }

    /// <summary>
    /// Show a tooltip with the given text in the shared text area.
    /// </summary>
    public void Show(string text)
    {
        if (tooltipText == null)
        {
            return;
        }

        tooltipText.text = text;

        // Ensure the text object is visible if it was disabled.
        if (!tooltipText.gameObject.activeSelf)
        {
            tooltipText.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// Show a tooltip for a specific slot. The slot position is ignored now;
    /// we always use the shared right-panel text area.
    /// </summary>
    public void Show(string text, RectTransform slotRect)
    {
        Show(text);
    }

    /// <summary>
    /// Build and show tooltip text based on the item stored in the given InventoryFrame.
    /// If there is no item in the frame, the tooltip is cleared or left as-is depending on behavior.
    /// </summary>
    public void ShowForInventoryFrame(InventoryFrame frame)
    {
        if (frame == null)
        {
            Hide();
            return;
        }

        var instance = frame.GetStoredItem();
        if (instance == null || instance.ItemData == null)
        {
            Hide();
            return;
        }

        string text = BuildItemTooltip(instance.ItemData);
        Show(text);
    }

    /// <summary>
    /// Clear the tooltip text when hover ends, if configured to do so.
    /// The panel itself can remain visible.
    /// </summary>
    public void Hide()
    {
        if (!clearOnHoverExit)
        {
            return; // Keep the last tooltip visible
        }

        if (tooltipText != null)
        {
            tooltipText.text = string.Empty;
        }
    }

    /// <summary>
    /// Format an item's stats and description into a human-readable tooltip string.
    /// </summary>
    private string BuildItemTooltip(ItemData item)
    {
        if (item == null)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();

        // Name and type
        sb.AppendLine(item.displayName);
        sb.AppendLine($"Slot:{item.itemType.ToString()}");
        sb.AppendLine();

        // Description
        if (!string.IsNullOrEmpty(item.description))
        {
            sb.AppendLine(item.description);
            sb.AppendLine();
        }

        // Combat / effect values
        bool hasAnyStat = false;

        if (item.effectValue != 0)
        {
            hasAnyStat = true;
            sb.AppendLine($"Effect: {item.effectValue}");
        }

        if (item.strengthMultiplier != 0f)
        {
            hasAnyStat = true;
            sb.AppendLine($"Strength mult: {item.strengthMultiplier:+0.##;-0.##;0}");
        }
        if (item.intelligenceMultiplier != 0f)
        {
            hasAnyStat = true;
            sb.AppendLine($"Intelligence mult: {item.intelligenceMultiplier:+0.##;-0.##;0}");
        }
        if (item.focusMultiplier != 0f)
        {
            hasAnyStat = true;
            sb.AppendLine($"Focus mult: {item.focusMultiplier:+0.##;-0.##;0}");
        }
        if (item.dexterityMultiplier != 0f)
        {
            hasAnyStat = true;
            sb.AppendLine($"Dexterity mult: {item.dexterityMultiplier:+0.##;-0.##;0}");
        }

        // Flat stat bonuses
        if (item.healthBonus != 0)
        {
            hasAnyStat = true;
            sb.AppendLine($"Health: {item.healthBonus:+#;-#;0}");
        }
        if (item.speedBonus != 0)
        {
            hasAnyStat = true;
            sb.AppendLine($"Speed: {item.speedBonus:+#;-#;0}");
        }
        if (item.strengthBonus != 0)
        {
            hasAnyStat = true;
            sb.AppendLine($"Strength: {item.strengthBonus:+#;-#;0}");
        }
        if (item.intelligenceBonus != 0)
        {
            hasAnyStat = true;
            sb.AppendLine($"Intelligence: {item.intelligenceBonus:+#;-#;0}");
        }
        if (item.focusBonus != 0)
        {
            hasAnyStat = true;
            sb.AppendLine($"Focus: {item.focusBonus:+#;-#;0}");
        }
        if (item.dexterityBonus != 0)
        {
            hasAnyStat = true;
            sb.AppendLine($"Dexterity: {item.dexterityBonus:+#;-#;0}");
        }
        if (item.bulkBonus != 0)
        {
            hasAnyStat = true;
            sb.AppendLine($"Bulk: {item.bulkBonus:+#;-#;0}");
        }

        if (item.mitigationPercent > 0f)
        {
            hasAnyStat = true;
            int pct = Mathf.RoundToInt(item.mitigationPercent * 100f);
            sb.AppendLine($"Mitigation: {pct}%");
        }

        if (item.cooldown > 1)
        {
            hasAnyStat = true;
            sb.AppendLine($"Cooldown: {item.cooldown} turns");
        }

        if (!hasAnyStat)
        {
            sb.AppendLine("No stat bonuses.");
        }

        return sb.ToString();
    }
}
