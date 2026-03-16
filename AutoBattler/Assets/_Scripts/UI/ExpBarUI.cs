using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExpBarUI : MonoBehaviour
{
    [Header("UI References")]
    public Slider expSlider;
    public TMP_Text currentLevelText;
    public TMP_Text nextLevelText;
    public TMP_Text expProgressText;

    private Coroutine updateCoroutine;

    private void OnEnable()
    {
        if (updateCoroutine != null)
        {
            StopCoroutine(updateCoroutine);
        }

        updateCoroutine = StartCoroutine(InitializeAndRefresh());
        GameEvents.OnPlayerDataChanged += OnPlayerDataChanged;
    }

    private void OnDisable()
    {
        if (updateCoroutine != null)
        {
            StopCoroutine(updateCoroutine);
            updateCoroutine = null;
        }

        GameEvents.OnPlayerDataChanged -= OnPlayerDataChanged;
    }

    private IEnumerator InitializeAndRefresh()
    {
        yield return new WaitUntil(() => PlayerAccount.Instance?.playerData != null);
        Refresh();
    }

    private void OnPlayerDataChanged(string changeDescription)
    {
        Refresh();
    }

    private void Refresh()
    {
        var data = PlayerAccount.Instance?.playerData;
        if (data == null)
        {
            return;
        }

        int currentLevel = Mathf.Max(1, data.level);
        int currentExp = Mathf.Max(0, data.experience);
        int expToNext = CalculateExpToNext(currentLevel);

        if (expSlider != null)
        {
            expSlider.minValue = 0;
            expSlider.maxValue = expToNext;
            expSlider.value = Mathf.Clamp(currentExp, 0, expToNext);
        }

        if (currentLevelText != null)
        {
            currentLevelText.text = currentLevel.ToString();
        }

        if (nextLevelText != null)
        {
            nextLevelText.text = (currentLevel + 1).ToString();
        }

        if (expProgressText != null)
        {
            expProgressText.text = $"{Mathf.Clamp(currentExp, 0, expToNext)}/{expToNext}";
        }
    }

    private int CalculateExpToNext(int currentLevel)
    {
        float level = currentLevel;
        float value = level * (level - 1f) / 30f * 100f;
        return Mathf.FloorToInt(value) + 100;
    }
}
