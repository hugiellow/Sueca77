using Mirror;
using UnityEngine;
using UnityEngine.UI;

public class LobbyUI : MonoBehaviour
{
    public Text playersText;
    public Text statusText;

    private void Update()
    {
        if (playersText != null)
        {
            int playerCount = FindObjectsByType<SuecaNetworkPlayer>(
                FindObjectsSortMode.None
            ).Length;

            playersText.text =
                "Jogadores: " + playerCount + " / 4";
        }

        if (statusText != null)
        {
            if (NetworkServer.active)
                statusText.text = "A sala está aberta";
            else if (NetworkClient.isConnected)
                statusText.text = "Ligado ao servidor";
            else
                statusText.text = "Desligado";
        }
    }
}