using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class PlayerInfoText : MonoBehaviour
{
    // TextMeshProUGUI component reference
    TextMeshProUGUI textComponent;
    // Stat to set text to (comes from PlayerAccount)
    public enum PlayerInfo { Name, None }

    public PlayerInfo playerInfo;

    private void Start()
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
            default:
                textComponent.text = "Error: No player info found.";
                break;
        }
    }
}
