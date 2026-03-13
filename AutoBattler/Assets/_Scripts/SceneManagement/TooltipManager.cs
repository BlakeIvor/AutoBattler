using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TooltipManager : MonoBehaviour
{
    public static TooltipManager Instance { get; private set; }

    [Header("UI Refs")]
    [SerializeField] private GameObject tooltipPanel;
    [SerializeField] private TMP_Text tooltipText;

    [Header("Follow Mouse")]
    [SerializeField] private bool followMouse = true;
    [SerializeField] private Vector2 offset = new Vector2(16f, -16f);

    private RectTransform panelRect;
    private RectTransform canvasRect;
    private Canvas canvas;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        panelRect = tooltipPanel.GetComponent<RectTransform>();
        canvas = tooltipPanel.GetComponentInParent<Canvas>();
        canvasRect = canvas.GetComponent<RectTransform>();

        tooltipPanel.SetActive(false);
    }

    private void Update()
    {
        if (!followMouse || !tooltipPanel.activeSelf) return;
        SetPositionToMouse();
    }

    public void Show(string text)
    {
        tooltipText.text = text;
        tooltipPanel.SetActive(true);

        if (followMouse) SetPositionToMouse();
    }

    public void Hide()
    {
        tooltipPanel.SetActive(false);
    }

    private void SetPositionToMouse()
    {
        // 把屏幕坐标转为Canvas本地坐标
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            Input.mousePosition,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
            out Vector2 localPoint
        );

        panelRect.anchoredPosition = localPoint + offset;

        ClampToCanvas();
    }

    private void ClampToCanvas()
    {
        // 防止 tooltip 出界（简单版）
        Vector2 pos = panelRect.anchoredPosition;
        Vector2 size = panelRect.sizeDelta;

        float minX = -canvasRect.rect.width * 0.5f;
        float maxX = canvasRect.rect.width * 0.5f;
        float minY = -canvasRect.rect.height * 0.5f;
        float maxY = canvasRect.rect.height * 0.5f;

        // pivot(0,1) 时：右边界用 +size.x，下面界用 -size.y
        if (pos.x + size.x > maxX) pos.x = maxX - size.x;
        if (pos.x < minX) pos.x = minX;
        if (pos.y > maxY) pos.y = maxY;
        if (pos.y - size.y < minY) pos.y = minY + size.y;

        panelRect.anchoredPosition = pos;
    }
}
