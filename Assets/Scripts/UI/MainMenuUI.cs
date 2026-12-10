using Mirror;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    public InputField addressInput;

    public void HostGame()
    {
        NetworkManager.singleton.StartHost();
    }

    public void JoinGame()
    {
        if (addressInput != null &&
            !string.IsNullOrWhiteSpace(addressInput.text))
        {
            NetworkManager.singleton.networkAddress =
                addressInput.text;
        }

        NetworkManager.singleton.StartClient();
    }

    public void StopGame()
    {
        if (NetworkServer.active && NetworkClient.isConnected)
            NetworkManager.singleton.StopHost();
        else if (NetworkClient.isConnected)
            NetworkManager.singleton.StopClient();
    }
}