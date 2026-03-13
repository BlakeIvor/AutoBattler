using UnityEngine;
using TMPro;

public class TooltipManager : MonoBehaviour
{
    public static TooltipManager Instance;

    [SerializeField] private RectTransform tooltipPanel;
    [SerializeField] private TMP_Text tooltipText;

    [Header("Optional bounds (leave empty to use Canvas/parent)")]
    [SerializeField] private RectTransform boundsRect;

    [Header("Layout")]
    [SerializeField] private float padding = 8f;     // slot 和 tooltip 的距离
    [SerializeField] private float yOffset = 0f;     // 需要上下微调就改这个

    private RectTransform parentRect;

    private void Awake()
    {
        Instance = this;
        parentRect = tooltipPanel.parent as RectTransform;
        tooltipPanel.gameObject.SetActive(false);
    }

    public void Show(string text, RectTransform slotRect)
    {
        tooltipText.text = text;
        tooltipPanel.gameObject.SetActive(true);

        Canvas.ForceUpdateCanvases();
        PositionRightPrefer(slotRect);
    }

    public void Hide()
    {
        tooltipPanel.gameObject.SetActive(false);
    }

    private void PositionRightPrefer(RectTransform slotRect)
    {
        if (slotRect == null) return;

        RectTransform bounds = boundsRect != null ? boundsRect : parentRect;

        // 这些 bounds 坐标都是 “parent pivot(通常中心) 为原点”的本地坐标系
        var slotB = RectTransformUtility.CalculateRelativeRectTransformBounds(parentRect, slotRect);
        var boundB = RectTransformUtility.CalculateRelativeRectTransformBounds(parentRect, bounds);

        float slotLeft  = slotB.min.x;
        float slotRight = slotB.max.x;
        float slotTop   = slotB.max.y;

        float boundLeft  = boundB.min.x;
        float boundRight = boundB.max.x;

        Vector2 tipSize = tooltipPanel.sizeDelta;

        // 候选：放右边（右优先）
        float xRight = slotRight + padding;
        bool rightFits = (xRight + tipSize.x) <= boundRight;

        float x = rightFits
            ? xRight
            : (slotLeft - padding - tipSize.x);

        // clamp，防止极端情况
        x = Mathf.Clamp(x, boundLeft, boundRight - tipSize.x);

        // y：对齐 slot 顶部
        float y = slotTop + yOffset;

        // ★关键：把“以中心为原点”的 local 坐标 -> 转成“左上 anchor 的 anchoredPosition”
        // parent 左上角在 parent local(中心原点) 坐标里是：(rect.xMin, rect.yMax)
        Vector2 parentTopLeftLocal = new Vector2(parentRect.rect.xMin, parentRect.rect.yMax);

        // 如果 tooltipPanel anchor=左上、pivot随便(推荐0,1)，anchoredPosition = local - parentTopLeft
        Vector2 anchored = new Vector2(x, y) - parentTopLeftLocal;

        tooltipPanel.anchoredPosition = anchored;
    }
}
