using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class PlayerInfoText : MonoBehaviour
{
    // TextMeshProUGUI component reference
    TextMeshProUGUI textComponent;
    private string templateText;
    private Coroutine updateCoroutine;
    // Stat to set text to (comes from PlayerAccount)
    public enum PlayerInfo
    {
        Name,
        Level,
        Experience,
        MaxHealth,
        Speed,
        Strength,
        Intelligence,
        Focus,
        Dexterity,
        Bulk,
        None
    }

    public enum StatDisplayMode
    {
        BaseOnly,
        BasePlusBonus
    }

    public PlayerInfo playerInfo;
    public StatDisplayMode statDisplayMode = StatDisplayMode.BaseOnly;

    private void Awake()
    {
        textComponent = GetComponent<TextMeshProUGUI>();
        templateText = textComponent != null ? textComponent.text : "";
    }

    private void OnEnable()
    {
        if (textComponent == null)
        {
            textComponent = GetComponent<TextMeshProUGUI>();
        }

        templateText = textComponent != null ? textComponent.text : "";

        if (updateCoroutine != null)
        {
            StopCoroutine(updateCoroutine);
        }

        // Ensure we have up-to-date data when this UI element becomes visible.
        updateCoroutine = StartCoroutine(GetPlayerInfo());

        GameEvents.OnEquipmentChanged += OnEquipmentChanged;
        GameEvents.OnPlayerDataChanged += OnPlayerDataChanged;
    }

    private void OnDisable()
    {
        if (updateCoroutine != null)
        {
            StopCoroutine(updateCoroutine);
            updateCoroutine = null;
        }

        GameEvents.OnEquipmentChanged -= OnEquipmentChanged;
        GameEvents.OnPlayerDataChanged -= OnPlayerDataChanged;
    }

    private void OnEquipmentChanged()
    {
        UpdatePlayerInfoText();
    }

    private void OnPlayerDataChanged(string changeDescription)
    {
        UpdatePlayerInfoText();
    }

    private IEnumerator GetPlayerInfo()
    {
        yield return new WaitUntil(() => PlayerAccount.Instance?.playerData != null);

        UpdatePlayerInfoText();
    }

    private void UpdatePlayerInfoText()
    {
        if (textComponent == null || PlayerAccount.Instance?.playerData == null)
        {
            return;
        }

        string formattedValue = null;
        var data = PlayerAccount.Instance.playerData;

        switch (playerInfo)
        {
            case PlayerInfo.Name:
                formattedValue = data.playerName;
                break;
            case PlayerInfo.Level:
                formattedValue = data.level.ToString();
                break;
            case PlayerInfo.Experience:
                formattedValue = data.experience.ToString();
                break;
            case PlayerInfo.MaxHealth:
                formattedValue = FormatStatValue(data.maxHealth, GetEquipmentBonus(item => item.healthBonus));
                break;
            case PlayerInfo.Speed:
                formattedValue = FormatStatValue(data.speed, GetEquipmentBonus(item => item.speedBonus));
                break;
            case PlayerInfo.Strength:
                formattedValue = FormatStatValue(data.strength, GetEquipmentBonus(item => item.strengthBonus));
                break;
            case PlayerInfo.Intelligence:
                formattedValue = FormatStatValue(data.intelligence, GetEquipmentBonus(item => item.intelligenceBonus));
                break;
            case PlayerInfo.Focus:
                formattedValue = FormatStatValue(data.focus, GetEquipmentBonus(item => item.focusBonus));
                break;
            case PlayerInfo.Dexterity:
                formattedValue = FormatStatValue(data.dexterity, GetEquipmentBonus(item => item.dexterityBonus));
                break;
            case PlayerInfo.Bulk:
                formattedValue = FormatStatValue(data.bulk, GetEquipmentBonus(item => item.bulkBonus));
                break;
            default:
                textComponent.text = "Error: No player info found.";
                break;
        }

        if (formattedValue != null)
        {
            string template = string.IsNullOrEmpty(templateText) ? textComponent.text : templateText;
            if (string.IsNullOrEmpty(template))
            {
                textComponent.text = formattedValue;
            }
            else
            {
                textComponent.text = template.Replace("{value}", formattedValue);
            }
            textComponent.ForceMeshUpdate();
        }
    }

    private string FormatStatValue(int baseValue, int bonus)
    {
        return statDisplayMode == StatDisplayMode.BasePlusBonus
            ? $"{baseValue}+{bonus}"
            : baseValue.ToString();
    }

    private int GetEquipmentBonus(Func<ItemData, int> selector)
    {
        int total = 0;
        if (PlayerEquipmentManager.Instance == null)
        {
            return total;
        }

        AddBonusFromItem(PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Primary), selector, ref total);
        AddBonusFromItem(PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Secondary), selector, ref total);
        AddBonusFromItem(PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Helmet), selector, ref total);
        AddBonusFromItem(PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Armor), selector, ref total);
        AddBonusFromItem(PlayerEquipmentManager.Instance.GetEquippedItem(ItemTypes.Boots), selector, ref total);

        return total;
    }

    private void AddBonusFromItem(ItemData item, Func<ItemData, int> selector, ref int total)
    {
        if (item != null)
        {
            total += selector(item);
        }
    }
}
