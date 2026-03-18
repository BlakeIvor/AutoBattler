using UnityEngine;
using UnityEngine.EventSystems;

public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [TextArea]
    public string tooltipText; // Optional manual text fallback

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (TooltipManager.Instance == null)
        {
            return;
        }

        // Prefer to build tooltip from the InventoryFrame / ItemInstance on this object
        var frame = GetComponent<InventoryFrame>();
        if (frame != null)
        {
            TooltipManager.Instance.ShowForInventoryFrame(frame);
            return;
        }

        // Fallback: use static text if provided
        if (!string.IsNullOrEmpty(tooltipText))
        {
            TooltipManager.Instance.Show(tooltipText);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.Hide();
        }
    }
}
