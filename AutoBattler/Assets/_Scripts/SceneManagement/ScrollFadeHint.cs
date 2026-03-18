using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ScrollFadeHint : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private CanvasGroup fadeTop;
    [SerializeField] private CanvasGroup fadeBottom;

    [Header("Tuning")]
    [Range(0f, 1f)] public float maxAlpha = 0.85f;
    [Range(0.001f, 0.2f)] public float edgeEpsilon = 0.02f;

    private RectTransform content;
    private RectTransform viewport;

    private void Awake()
    {
        if (!scrollRect) scrollRect = GetComponentInChildren<ScrollRect>(true);

        if (scrollRect)
        {
            content = scrollRect.content;
            viewport = scrollRect.viewport;
            scrollRect.onValueChanged.AddListener(_ => Refresh());
        }
    }

    private void OnEnable()
    {
        // 关键：等一帧让 GridLayoutGroup / ContentSizeFitter 把尺寸算出来
        StartCoroutine(InitNextFrame());
    }

    private IEnumerator InitNextFrame()
    {
        yield return null; // 等一帧
        ForceRebuild();
        Refresh();
    }

    private void ForceRebuild()
    {
        if (!content) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }

    private void LateUpdate()
    {
        // 关键：布局/滚动在这一帧可能变化，LateUpdate 再刷一次最稳
        Refresh();
    }

    private void Refresh()
    {
        if (!scrollRect || !content || !viewport) return;

        float contentH = content.rect.height;
        float viewH = viewport.rect.height;

        bool canScroll = contentH > viewH + 0.5f;
        if (!canScroll)
        {
            SetFade(fadeTop, 0f);
            SetFade(fadeBottom, 0f);
            return;
        }

        float t = scrollRect.verticalNormalizedPosition; // 1=top, 0=bottom
        bool canScrollUp = t < 1f - edgeEpsilon;
        bool canScrollDown = t > 0f + edgeEpsilon;

        SetFade(fadeTop, canScrollUp ? maxAlpha : 0f);
        SetFade(fadeBottom, canScrollDown ? maxAlpha : 0f);
    }

    private void SetFade(CanvasGroup cg, float a)
    {
        if (!cg) return;
        cg.alpha = a;
        cg.blocksRaycasts = false;
        cg.interactable = false;
    }
}