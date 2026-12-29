using System.Collections.Generic;
using Mirror;
using Mirror.Discovery;
using UnityEngine;
using UnityEngine.UI;

// Lobby criado por código: junta este componente ao objeto UI, ao lado do GameUI.
public class LobbyUI : MonoBehaviour
{
    public static string PlayerName = "";

    private Font font;
    private GameObject browser;
    private Text searching;
    private NetworkDiscovery discovery;
    private readonly Dictionary<long, GameObject> found = new Dictionary<long, GameObject>();
    private GameObject menu, connecting, room, back;
    private InputField nameField, addressField;
    private readonly Text[] teamList = new Text[2];
    private readonly Button[] join = new Button[2];
    private Button start;
    private Text status;

    private void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvas = new GameObject("LobbyCanvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.transform.SetParent(transform, false);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 10;

        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Menu inicial
        menu = Panel(canvas.transform);
        Label(menu.transform, "SUECA", 0, 330, 90);
        Label(menu.transform, "O teu nome", 0, 190, 30);
        nameField = Field(menu.transform, "", 130);
        nameField.characterLimit = 16;
        Btn(menu.transform, "Criar sala", 0, 20, () =>
        {
            PlayerName = nameField.text;
            NetworkManager.singleton.StartHost();

            NetworkDiscovery d = Discovery();
            if (d != null)
                d.AdvertiseServer();
        });
        Btn(menu.transform, "Entrar numa sala", 0, -90, Search);

        // Lista de salas
        browser = Panel(canvas.transform);
        Label(browser.transform, "Salas na tua rede", 0, 390, 60);
        searching = Label(browser.transform, "", 0, 280, 30);
        Label(browser.transform, "Ou escreve o IP", 0, -230, 30);
        addressField = Field(browser.transform, "localhost", -290);
        Btn(browser.transform, "Ligar por IP", -200, -390, () =>
        {
            StopSearch();
            NetworkManager.singleton.networkAddress = addressField.text.Trim();
            NetworkManager.singleton.StartClient();
        });
        Btn(browser.transform, "Voltar", 200, -390, StopSearch);
        browser.SetActive(false);

        // A ligar
        connecting = Panel(canvas.transform);
        Label(connecting.transform, "A ligar...", 0, 60, 48);
        Btn(connecting.transform, "Cancelar", 0, -60, Leave);

        // Sala
        room = Panel(canvas.transform);
        Label(room.transform, "Sala", 0, 390, 70);
        for (int t = 0; t < 2; t++)
        {
            int team = t;
            float x = t == 0 ? -350 : 350;
            Label(room.transform, $"Equipa {t + 1}", x, 240, 48);
            teamList[t] = Label(room.transform, "", x, 100, 36);
            join[t] = Btn(room.transform, "Entrar na equipa", x, -50,
                () => SuecaNetworkPlayer.Local.CmdChooseTeam(team));
        }
        status = Label(room.transform, "", 0, -170, 30);
        start = Btn(room.transform, "Começar jogo", 0, -270,
            () => SuecaNetworkPlayer.Local.CmdStartGame());
        Btn(room.transform, "Sair", 0, -390, Leave);

        // Fim da partida (só o anfitrião)
        back = Btn(canvas.transform, "Voltar à sala", 0, -90,
            () => SuecaNetworkPlayer.Local.CmdReturnToLobby()).gameObject;
    }

    private void Update()
    {
        SuecaGameManager game = SuecaGameManager.Instance;
        SuecaNetworkPlayer me = SuecaNetworkPlayer.Local;
        bool connected = NetworkClient.isConnected && me != null && game != null;
        bool inRoom = connected && game.inLobby;

        menu.SetActive(!NetworkClient.active && !browser.activeSelf);
        if (NetworkClient.active)
            browser.SetActive(false);
        connecting.SetActive(NetworkClient.active && !connected);
        room.SetActive(inRoom);
        back.SetActive(connected && !game.inLobby && game.gameFinished && NetworkServer.active);

        if (!inRoom)
            return;

        string[] lists = { "", "" };
        int[] count = new int[2];
        int waiting = 0;

        foreach (SuecaNetworkPlayer p in SuecaNetworkPlayer.All)
        {
            if (p.team < 0)
            {
                waiting++;
                continue;
            }

            lists[p.team] += p.playerName + (p == me ? " (tu)" : "") + "\n";
            count[p.team]++;
        }

        for (int t = 0; t < 2; t++)
        {
            teamList[t].text = lists[t];
            join[t].interactable = me.team != t && count[t] < 2;
        }
        if (count[0]== 2)
        {
            teamList[0].text += "Equipa completa";
        }
        if (count[1] == 2)
        {
            teamList[1].text += "Equipa completa";
        }
        bool ready = count[0] == 2 && count[1] == 2;
        start.gameObject.SetActive(NetworkServer.active);
        start.interactable = ready;
        status.text = waiting > 0 ? $"Sem equipa: {waiting}"
                    : !ready ? "São precisos 2 jogadores em cada equipa"
                    : NetworkServer.active ? "" : "À espera do anfitrião...";
    }

    private NetworkDiscovery Discovery()
    {
        if (discovery == null && NetworkManager.singleton != null)
        {
            discovery = NetworkManager.singleton.GetComponent<NetworkDiscovery>();

            if (discovery != null)
                discovery.OnServerFound.AddListener(AddRoom);
            else
                Debug.LogError("Falta o componente NetworkDiscovery no NetworkManager");
        }

        return discovery;
    }

    private void Search()
    {
        PlayerName = nameField.text;

        foreach (GameObject button in found.Values)
            Destroy(button);
        found.Clear();

        browser.SetActive(true);
        searching.text = "A procurar...";

        NetworkDiscovery d = Discovery();
        if (d != null)
            d.StartDiscovery();
    }

    private void StopSearch()
    {
        if (discovery != null)
            discovery.StopDiscovery();

        browser.SetActive(false);
    }

    private void AddRoom(ServerResponse response)
    {
        // A mesma sala responde várias vezes
        if (this == null || !browser.activeSelf || found.ContainsKey(response.serverId) || found.Count >= 4)
            return;

        searching.text = "";
        Button button = Btn(browser.transform, "Sala em " + response.EndPoint.Address,
            0, 180 - found.Count * 95, () =>
            {
                StopSearch();
                NetworkManager.singleton.StartClient(response.uri);
            });
        ((RectTransform)button.transform).sizeDelta = new Vector2(700, 80);
        found.Add(response.serverId, button.gameObject);
    }

    private void OnDestroy()
    {
        if (discovery != null)
            discovery.OnServerFound.RemoveListener(AddRoom);
    }

    private void Leave()
    {
        if (discovery != null)
            discovery.StopDiscovery();

        if (NetworkServer.active)
            NetworkManager.singleton.StopHost();
        else
            NetworkManager.singleton.StopClient();
    }

    private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    private GameObject Panel(Transform parent)
    {
        RectTransform rect = Rect("Painel", parent, 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.25f, 0.14f);
        return rect.gameObject;
    }

    private Text Label(Transform parent, string content, float x, float y, int size)
    {
        var text = Rect("Texto", parent, x, y, 600, 160).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = content;
        text.supportRichText = false;
        text.raycastTarget = false;
        return text;
    }

    private Button Btn(Transform parent, string content, float x, float y,
        UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = Rect("Botao", parent, x, y, 360, 80);
        var image = rect.gameObject.AddComponent<Image>();
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Label(rect, content, 0, 0, 34).color = Color.black;
        return button;
    }

    private InputField Field(Transform parent, string value, float y)
    {
        RectTransform rect = Rect("Campo", parent, 0, y, 500, 70);
        var image = rect.gameObject.AddComponent<Image>();
        Text text = Label(rect, "", 0, 0, 34);
        text.rectTransform.sizeDelta = new Vector2(480, 60);
        text.color = Color.black;

        var field = rect.gameObject.AddComponent<InputField>();
        field.targetGraphic = image;
        field.textComponent = text;
        field.text = value;
        return field;
    }
}