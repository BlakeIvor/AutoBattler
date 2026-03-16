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

    public PlayerInfo playerInfo;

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

        updateCoroutine = StartCoroutine(GetPlayerInfo());
    }

    private void OnDisable()
    {
        if (updateCoroutine != null)
        {
            StopCoroutine(updateCoroutine);
            updateCoroutine = null;
        }
    }

    private IEnumerator GetPlayerInfo()
    {
        yield return new WaitUntil(() => PlayerAccount.Instance?.playerData != null);

        string formattedValue = null;

        switch (playerInfo)
        {
            case PlayerInfo.Name:
                formattedValue = PlayerAccount.Instance.playerData.playerName;
                break;
            case PlayerInfo.Level:
                formattedValue = PlayerAccount.Instance.playerData.level.ToString();
                break;
            case PlayerInfo.Experience:
                formattedValue = PlayerAccount.Instance.playerData.experience.ToString();
                break;
            case PlayerInfo.MaxHealth:
                formattedValue = PlayerAccount.Instance.playerData.maxHealth.ToString();
                break;
            case PlayerInfo.Speed:
                formattedValue = PlayerAccount.Instance.playerData.speed.ToString();
                break;
            case PlayerInfo.Strength:
                formattedValue = PlayerAccount.Instance.playerData.strength.ToString();
                break;
            case PlayerInfo.Intelligence:
                formattedValue = PlayerAccount.Instance.playerData.intelligence.ToString();
                break;
            case PlayerInfo.Focus:
                formattedValue = PlayerAccount.Instance.playerData.focus.ToString();
                break;
            case PlayerInfo.Dexterity:
                formattedValue = PlayerAccount.Instance.playerData.dexterity.ToString();
                break;
            case PlayerInfo.Bulk:
                formattedValue = PlayerAccount.Instance.playerData.bulk.ToString();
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
                textComponent.text = template.Contains("{value}")
                    ? template.Replace("{value}", formattedValue)
                    : $"{template} {formattedValue}";
            }
            textComponent.ForceMeshUpdate();
            Debug.Log($"Set player info text: {textComponent.text}");
        }
    }
}
