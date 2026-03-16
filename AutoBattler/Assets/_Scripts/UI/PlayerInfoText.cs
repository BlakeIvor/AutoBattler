using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class PlayerInfoText : MonoBehaviour
{
    // TextMeshProUGUI component reference
    TextMeshProUGUI textComponent;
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
        StartCoroutine(GetPlayerInfo());
    }

    private IEnumerator GetPlayerInfo()
    {
        yield return new WaitUntil(() => PlayerAccount.Instance != null);

        switch (playerInfo)
        {
            case PlayerInfo.Name:
                textComponent.text = textComponent.text.Replace("{value}",  PlayerAccount.Instance.playerData.playerName);
                break;
            case PlayerInfo.Level:
                textComponent.text = textComponent.text.Replace("{value}", PlayerAccount.Instance.playerData.level.ToString());
                break;
            case PlayerInfo.Experience:
                textComponent.text = textComponent.text.Replace("{value}", PlayerAccount.Instance.playerData.experience.ToString());
                break;
            case PlayerInfo.MaxHealth:
                textComponent.text = textComponent.text.Replace("{value}", PlayerAccount.Instance.playerData.maxHealth.ToString());
                break;
            case PlayerInfo.Speed:
                textComponent.text = textComponent.text.Replace("{value}", PlayerAccount.Instance.playerData.speed.ToString());
                break;
            case PlayerInfo.Strength:
                textComponent.text = textComponent.text.Replace("{value}", PlayerAccount.Instance.playerData.strength.ToString());
                break;
            case PlayerInfo.Intelligence:
                textComponent.text = textComponent.text.Replace("{value}", PlayerAccount.Instance.playerData.intelligence.ToString());
                break;
            case PlayerInfo.Focus:
                textComponent.text = textComponent.text.Replace("{value}", PlayerAccount.Instance.playerData.focus.ToString());
                break;
            case PlayerInfo.Dexterity:
                textComponent.text = textComponent.text.Replace("{value}", PlayerAccount.Instance.playerData.dexterity.ToString());
                break;
            case PlayerInfo.Bulk:
                textComponent.text = textComponent.text.Replace("{value}", PlayerAccount.Instance.playerData.bulk.ToString());
                break;
            default:
                textComponent.text = "Error: No player info found.";
                break;
        }
    }
}
