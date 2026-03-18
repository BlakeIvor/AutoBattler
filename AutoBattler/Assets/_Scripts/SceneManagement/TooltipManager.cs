using UnityEngine;
using TMPro;

public class TooltipManager : MonoBehaviour
{
    public static TooltipManager Instance { get; private set; }

    [Header("UI Refs")]
    [SerializeField] private RectTransform tooltipPanel;
    [SerializeField] private TMP_Text tooltipText;

    [Header("Follow Mouse")]
    [SerializeField] private bool followMouse = true;
    [SerializeField] private Vector2 offset = new Vector2(16f, -16f);

    [Header("Optional bounds (leave empty to use Canvas/parent)")]
    [SerializeField] private RectTransform boundsRect;

    [Header("Layout")]
    [SerializeField] private float padding = 8f;
    [SerializeField] private float yOffset = 0f;

    private RectTransform panelRect;
    private RectTransform canvasRect;
    private RectTransform parentRect;
    private Canvas canvas;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        panelRect = tooltipPanel;
        parentRect = tooltipPanel != null ? tooltipPanel.parent as RectTransform : null;
        canvas = tooltipPanel != null ? tooltipPanel.GetComponentInParent<Canvas>() : null;
        canvasRect = canvas != null ? canvas.GetComponent<RectTransform>() : null;

        if (tooltipPanel != null)
        {
            tooltipPanel.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (!followMouse || tooltipPanel == null || !tooltipPanel.gameObject.activeSelf) return;
        SetPositionToMouse();
    }

    public void Show(string text)
    {
        if (tooltipPanel == null || tooltipText == null) return;

        tooltipText.text = text;
        tooltipPanel.gameObject.SetActive(true);

        if (followMouse)
        {
            SetPositionToMouse();
        }
    }

    public void Show(string text, RectTransform slotRect)
    {
        if (tooltipPanel == null || tooltipText == null) return;

        tooltipText.text = text;
        tooltipPanel.gameObject.SetActive(true);

        Canvas.ForceUpdateCanvases();
        PositionRightPrefer(slotRect);
    }

    public void Hide()
    {
        if (tooltipPanel != null)
        {
            tooltipPanel.gameObject.SetActive(false);
        }

    }

    private void SetPositionToMouse()
    {
        if (canvasRect == null || panelRect == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            Input.mousePosition,
            canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas?.worldCamera,
            out Vector2 localPoint
        );

        panelRect.anchoredPosition = localPoint + offset;
        ClampToCanvas();
    }

    private void ClampToCanvas()
    {
        if (canvasRect == null || panelRect == null) return;

        Vector2 pos = panelRect.anchoredPosition;
        Vector2 size = panelRect.sizeDelta;

        float minX = -canvasRect.rect.width * 0.5f;
        float maxX = canvasRect.rect.width * 0.5f;
        float minY = -canvasRect.rect.height * 0.5f;
        float maxY = canvasRect.rect.height * 0.5f;

        if (pos.x + size.x > maxX) pos.x = maxX - size.x;
        if (pos.x < minX) pos.x = minX;
        if (pos.y > maxY) pos.y = maxY;
        if (pos.y - size.y < minY) pos.y = minY + size.y;

        panelRect.anchoredPosition = pos;
    }

    private void PositionRightPrefer(RectTransform slotRect)
    {
        if (slotRect == null || tooltipPanel == null || parentRect == null) return;

        RectTransform bounds = boundsRect != null ? boundsRect : parentRect;

        var slotB = RectTransformUtility.CalculateRelativeRectTransformBounds(parentRect, slotRect);
        var boundB = RectTransformUtility.CalculateRelativeRectTransformBounds(parentRect, bounds);

        float slotLeft = slotB.min.x;
        float slotRight = slotB.max.x;
        float slotTop = slotB.max.y;

        float boundLeft = boundB.min.x;
        float boundRight = boundB.max.x;

        Vector2 tipSize = tooltipPanel.sizeDelta;

        float xRight = slotRight + padding;
        bool rightFits = (xRight + tipSize.x) <= boundRight;

        float x = rightFits ? xRight : (slotLeft - padding - tipSize.x);
        x = Mathf.Clamp(x, boundLeft, boundRight - tipSize.x);

        float y = slotTop + yOffset;

        Vector2 parentTopLeftLocal = new Vector2(parentRect.rect.xMin, parentRect.rect.yMax);
        Vector2 anchored = new Vector2(x, y) - parentTopLeftLocal;

        tooltipPanel.anchoredPosition = anchored;
    }
}
