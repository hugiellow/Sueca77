
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Mirror;

public class MenuButtons : MonoBehaviour
{
    [Header("Painel de entrada")]
    public GameObject joinPanel;
    public TMP_InputField addressInput;
    public TMP_Text statusText;

    [Header("Botões")]
    public Button createRoomButton;
    public Button joinRoomButton;
    public Button connectButton;
    public Button backButton;
    public Button quitButton;

    private void Start()
    {
        createRoomButton.onClick.AddListener(CreateRoom);
        joinRoomButton.onClick.AddListener(ShowJoinPanel);
        connectButton.onClick.AddListener(ConnectToRoom);
        backButton.onClick.AddListener(BackToMenu);
        quitButton.onClick.AddListener(QuitGame);

        joinPanel.SetActive(false);
    }

    public void CreateRoom()
    {
        if (NetworkManager.singleton == null)
        {
            SetStatus("NetworkManager não encontrado!");
            return;
        }

        SetStatus("A criar sala...");
        NetworkManager.singleton.StartHost();
    }

    public void ShowJoinPanel()
    {
        joinPanel.SetActive(true);
    }

    public void ConnectToRoom()
    {
        if (NetworkManager.singleton == null)
        {
            SetStatus("NetworkManager não encontrado!");
            return;
        }

        if (addressInput == null ||
            string.IsNullOrWhiteSpace(addressInput.text))
        {
            SetStatus("Introduz um endereço!");
            return;
        }

        NetworkManager.singleton.networkAddress = addressInput.text.Trim();
        SetStatus("A ligar ao servidor...");
        NetworkManager.singleton.StartClient();
    }

    public void BackToMenu()
    {
        joinPanel.SetActive(false);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;

        Debug.Log(message);
    }
}
