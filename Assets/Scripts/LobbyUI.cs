using System.Collections.Generic;
using Mirror;
using Mirror.Discovery;
using UnityEngine;
using UnityEngine.UI;

// Lobby criado por código: junta este componente ao objeto UI, ao lado do GameUI.
public class LobbyUI : MonoBehaviour
{
    public static string PlayerName = "";

    private static readonly string[] Ranks = { "2", "3", "4", "5", "6", "Q", "J", "K", "7", "A" };
    private static readonly string[] Symbols = { "♥", "♠", "♦", "♣" };

    [Header("Decoração do Fundo")]
    public int backgroundCardCount = 14;
    [Range(0.1f, 1f)]
    public float backgroundCardAlpha = 1f;

    [Header("Fonte Caligráfica (Opcional)")]
    [Tooltip("Arrasta uma fonte cursiva (ex: Great Vibes, Alex Brush) para o texto 'Nome de exibição:', 'Sem equipa' e nomes no papiro")]
    public Font calligraphyFont;

    private struct WaveLetter
    {
        public RectTransform rect;
        public float baseY;
        public float baseAngle;
        public float phase;
    }

    private readonly List<WaveLetter> waveLetters = new List<WaveLetter>();

    private Font font;
    private Sprite woodButtonSprite;
    private Sprite bottleInputSprite;
    private Sprite flourishSprite;
    private Sprite penSprite;
    private Sprite woodBoardSprite;
    private Sprite parchmentSprite;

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
        woodButtonSprite = CreateWoodButtonSprite(360, 80);
        bottleInputSprite = CreateBottleInputSprite(540, 100);
        flourishSprite = CreateFlourishSprite(420, 60);
        penSprite = CreatePenSprite(120, 120);
        woodBoardSprite = CreateWoodBoardSprite(460, 420);
        parchmentSprite = CreateParchmentSprite(360, 180);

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
        ScatterCards(menu.transform);
        CreateStylizedTitle(menu.transform, "SUECA", 0, 330);
        CreateCalligraphyNameLabel(menu.transform, "Nome de exibição:", -15, 210);
        nameField = BottleField(menu.transform, "", 120);
        nameField.characterLimit = 16;
        Btn(menu.transform, "Criar sala", 0, 5, () =>
        {
            PlayerName = nameField.text;
            NetworkManager.singleton.StartHost();

            NetworkDiscovery d = Discovery();
            if (d != null)
                d.AdvertiseServer();
        });
        Btn(menu.transform, "Entrar numa sala", 0, -105, Search);

        // Lista de salas
        browser = Panel(canvas.transform);
        ScatterCards(browser.transform);
        CreateStylizedTitle(browser.transform, "SALAS DISPONÍVEIS", 0, 385, 76, 56f);

        searching = Label(browser.transform, "", 0, 275, calligraphyFont != null ? 40 : 32);
        searching.font = calligraphyFont != null ? calligraphyFont : font;
        searching.fontStyle = FontStyle.BoldAndItalic;
        searching.color = new Color(0.95f, 0.93f, 0.88f);
        Shadow searchingShadow = searching.gameObject.AddComponent<Shadow>();
        searchingShadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        searchingShadow.effectDistance = new Vector2(2f, -2f);

        Text ipLabel = Label(browser.transform, "Ou escreve o IP:", 0, -210, calligraphyFont != null ? 42 : 34);
        ipLabel.font = calligraphyFont != null ? calligraphyFont : font;
        ipLabel.fontStyle = FontStyle.BoldAndItalic;
        ipLabel.color = new Color(0.95f, 0.93f, 0.88f);
        Shadow ipLabelShadow = ipLabel.gameObject.AddComponent<Shadow>();
        ipLabelShadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        ipLabelShadow.effectDistance = new Vector2(2f, -2f);

        addressField = Field(browser.transform, "localhost", -285);
        Image addrImg = addressField.GetComponent<Image>();
        addrImg.sprite = parchmentSprite;
        addrImg.color = Color.white;
        addressField.textComponent.font = calligraphyFont != null ? calligraphyFont : font;
        addressField.textComponent.fontStyle = FontStyle.BoldAndItalic;
        addressField.textComponent.color = new Color(0.24f, 0.14f, 0.05f);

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
        ScatterCards(connecting.transform);
        Label(connecting.transform, "A ligar...", 0, 60, 48);
        Btn(connecting.transform, "Cancelar", 0, -60, Leave);

        // Sala
        room = Panel(canvas.transform);
        ScatterCards(room.transform);
        CreateStylizedTitle(room.transform, "SALA", 0, 355, 110, 90f);

        for (int t = 0; t < 2; t++)
        {
            int team = t;
            float x = t == 0 ? -360 : 360;

            // Quadro de madeira com topo recortado clássico
            RectTransform board = Rect($"QuadroEquipa{t + 1}", room.transform, x, 95, 460, 420);
            Image boardImg = board.gameObject.AddComponent<Image>();
            boardImg.sprite = woodBoardSprite;
            boardImg.raycastTarget = false;
            Shadow boardShadow = board.gameObject.AddComponent<Shadow>();
            boardShadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            boardShadow.effectDistance = new Vector2(8f, -10f);

            // Título da equipa no topo do quadro
            Text title = Label(board, $"Equipa {t + 1}", 0, 105, 42);
            title.fontStyle = FontStyle.Bold;
            title.color = new Color(1f, 0.90f, 0.65f);
            Shadow titleShadow = title.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.18f, 0.08f, 0.02f, 0.9f);
            titleShadow.effectDistance = new Vector2(2f, -2f);

            // Papiro com pregos nas pontas para os nomes dos jogadores
            RectTransform paper = Rect("PapiroEquipa", board, 0, -45, 360, 180);
            Image paperImg = paper.gameObject.AddComponent<Image>();
            paperImg.sprite = parchmentSprite;
            paperImg.raycastTarget = false;
            Shadow paperShadow = paper.gameObject.AddComponent<Shadow>();
            paperShadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
            paperShadow.effectDistance = new Vector2(3f, -4f);

            // Nomes escritos com a fonte caligráfica
            Text names = Label(paper, "", 0, -4, calligraphyFont != null ? 38 : 30);
            names.font = calligraphyFont != null ? calligraphyFont : font;
            names.fontStyle = FontStyle.BoldAndItalic;
            names.color = new Color(0.24f, 0.14f, 0.05f); // Tinta castanha escura
            names.rectTransform.sizeDelta = new Vector2(300, 140);
            teamList[t] = names;

            join[t] = Btn(room.transform, "Entrar na equipa", x, -145,
                () => SuecaNetworkPlayer.Local.CmdChooseTeam(team));
        }

        // Texto de estado ("Sem equipa" / "São precisos 2 jogadores em cada equipa") abaixo dos botões
        status = Label(room.transform, "", 0, -225, calligraphyFont != null ? 36 : 28);
        status.rectTransform.sizeDelta = new Vector2(900, 60);
        status.font = calligraphyFont != null ? calligraphyFont : font;
        status.fontStyle = FontStyle.BoldAndItalic;
        status.color = new Color(0.95f, 0.93f, 0.88f);
        Shadow statusShadow = status.gameObject.AddComponent<Shadow>();
        statusShadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        statusShadow.effectDistance = new Vector2(2f, -2f);

        start = Btn(room.transform, "Começar jogo", 0, -305,
            () => SuecaNetworkPlayer.Local.CmdStartGame());
        Btn(room.transform, "Sair", 0, -400, Leave);

        // Fim da partida (só o anfitrião)
        back = Btn(canvas.transform, "Voltar à sala", 0, -90,
            () => SuecaNetworkPlayer.Local.CmdReturnToLobby()).gameObject;
    }

    private void Update()
    {
        // Efeito de onda suave nos títulos SUECA, SALA e SALAS DISPONÍVEIS
        float time = Time.time * 3f;
        foreach (WaveLetter letter in waveLetters)
        {
            if (letter.rect == null || !letter.rect.gameObject.activeInHierarchy)
                continue;

            float wave = Mathf.Sin(time - letter.phase);
            Vector2 p = letter.rect.anchoredPosition;
            p.y = letter.baseY + wave * 10f;
            letter.rect.anchoredPosition = p;
            letter.rect.localRotation = Quaternion.Euler(0f, 0f, letter.baseAngle + wave * 3f);
        }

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
        if (count[0] == 2)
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

    private void ScatterCards(Transform parent)
    {
        for (int i = 0; i < backgroundCardCount; i++)
        {
            RectTransform rt = Rect("CartaFundo", parent, 0, 0, 135, 200);

            Vector2 pos;
            int tries = 0;
            do
            {
                float x = Random.Range(-860f, 860f);
                float y = Random.Range(-460f, 460f);
                pos = new Vector2(x, y);
                tries++;
            }
            while (tries < 25 && Mathf.Abs(pos.x) < 380f && Mathf.Abs(pos.y) < 320f);

            rt.anchoredPosition = pos;
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            float scale = Random.Range(0.85f, 1.15f);
            rt.localScale = new Vector3(scale, scale, 1f);

            Image img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0.96f, 0.96f, 0.94f, backgroundCardAlpha);
            img.raycastTarget = false;

            Shadow sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.4f);
            sh.effectDistance = new Vector2(6f, -6f);

            int suit = Random.Range(0, Symbols.Length);
            int rank = Random.Range(0, Ranks.Length);

            Text label = Label(rt, $"{Ranks[rank]}\n{Symbols[suit]}", 0, 0, 62);
            label.rectTransform.sizeDelta = rt.sizeDelta;
            Color textColor = suit == 0 || suit == 2
                ? new Color(0.8f, 0.05f, 0.05f, backgroundCardAlpha)
                : new Color(0.1f, 0.1f, 0.1f, backgroundCardAlpha);
            label.color = textColor;
        }
    }

    private void CreateStylizedTitle(Transform parent, string title, float x, float y, int fontSize = 135, float spacing = 105f)
    {
        RectTransform container = Rect($"Titulo_{title}", parent, x, y, 700, 180);

        float[] angles = { 8f, 3f, -2f, 4f, -6f };
        float[] offsetsY = { -10f, 5f, 12f, 6f, -8f };

        for (int i = 0; i < title.Length; i++)
        {
            float posX = (i - (title.Length - 1) / 2f) * spacing;
            float posY = offsetsY[i % offsetsY.Length];
            float angle = angles[i % angles.Length];

            RectTransform rt = Rect($"Letra_{title[i]}", container, posX, posY, 160, 180);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);

            Text t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontStyle = FontStyle.Bold;
            t.fontSize = fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.text = title[i].ToString();
            t.color = new Color(1f, 0.84f, 0.2f);
            t.raycastTarget = false;

            Outline outline1 = rt.gameObject.AddComponent<Outline>();
            outline1.effectColor = new Color(0.65f, 0.28f, 0f);
            outline1.effectDistance = new Vector2(4f, -4f);

            Outline outline2 = rt.gameObject.AddComponent<Outline>();
            outline2.effectColor = new Color(0.02f, 0.14f, 0.45f);
            outline2.effectDistance = new Vector2(8f, -8f);

            Shadow sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
            sh.effectDistance = new Vector2(10f, -12f);

            waveLetters.Add(new WaveLetter
            {
                rect = rt,
                baseY = posY,
                baseAngle = angle,
                phase = i * 0.7f
            });
        }
    }

    private void CreateCalligraphyNameLabel(Transform parent, string content, float x, float y)
    {
        RectTransform group = Rect("NomeExibicaoCaligrafia", parent, x, y, 600, 100);

        RectTransform flourishRt = Rect("RiscoCaligrafico", group, 20, -20, 420, 60);
        Image flourishImg = flourishRt.gameObject.AddComponent<Image>();
        flourishImg.sprite = flourishSprite;
        flourishImg.raycastTarget = false;
        Shadow flourishShadow = flourishRt.gameObject.AddComponent<Shadow>();
        flourishShadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        flourishShadow.effectDistance = new Vector2(2f, -2f);

        RectTransform textRt = Rect("TextoCaligrafia", group, -10, 4, 480, 80);
        Text t = textRt.gameObject.AddComponent<Text>();
        t.font = calligraphyFont != null ? calligraphyFont : font;
        t.fontStyle = FontStyle.BoldAndItalic;
        t.fontSize = calligraphyFont != null ? 54 : 38;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.95f, 0.93f, 0.88f);
        t.text = content;
        t.raycastTarget = false;

        Shadow textShadow = textRt.gameObject.AddComponent<Shadow>();
        textShadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        textShadow.effectDistance = new Vector2(2f, -2f);

        RectTransform penRt = Rect("Caneta", group, 260, 12, 95, 95);
        Image penImg = penRt.gameObject.AddComponent<Image>();
        penImg.sprite = penSprite;
        penImg.raycastTarget = false;
        Shadow penShadow = penRt.gameObject.AddComponent<Shadow>();
        penShadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
        penShadow.effectDistance = new Vector2(4f, -4f);
    }

    // Gera o quadro de madeira com topo recortado em arco clássico (tipo cabeceira entalhada)
    private Sprite CreateWoodBoardSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        Color woodLight = new Color(0.56f, 0.34f, 0.16f);
        Color woodDark = new Color(0.32f, 0.17f, 0.06f);
        Color carveColor = new Color(0.20f, 0.09f, 0.03f);
        Color carveHighlight = new Color(0.68f, 0.44f, 0.22f);

        float marginX = 20f;
        float bottomY = 16f;
        float baseTopY = height - 125f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float nx = (x - width * 0.5f) / (width * 0.5f - marginX);
                float absX = Mathf.Abs(nx);

                if (absX > 1f || y < bottomY)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                float crest = Mathf.Exp(-absX * absX * 7.5f) * 105f;
                float shoulder = Mathf.Exp(-Mathf.Pow(absX - 0.55f, 2f) * 14f) * 48f;
                float sideDrop = Mathf.Pow(absX, 4f) * 18f;
                float topY = baseTopY + crest + shoulder - sideDrop;

                if (y > topY)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                float distLeftRight = (1f - absX) * (width * 0.5f - marginX);
                float distBottom = y - bottomY;
                float distTop = topY - y;
                float edgeDist = Mathf.Min(Mathf.Min(distLeftRight, distBottom), distTop);

                float alpha = Mathf.Clamp01(edgeDist * 0.7f);

                float wave = Mathf.PerlinNoise(x * 0.015f, y * 0.08f);
                float grain = Mathf.PerlinNoise(x * 0.03f, y * 0.22f + wave * 1.4f);
                Color col = Color.Lerp(woodDark, woodLight, grain);

                if (edgeDist < 18f)
                {
                    col = edgeDist < 12f ? carveColor : Color.Lerp(carveHighlight, carveColor, (edgeDist - 12f) / 6f);
                }
                else if (edgeDist < 24f)
                {
                    col = Color.Lerp(col, carveHighlight, 0.45f);
                }

                float ny = (float)y / height;
                col *= Mathf.Lerp(0.82f, 1.08f, ny);

                col.a = alpha;
                tex.SetPixel(x, y, col);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    // Gera um papiro igual ao da garrafa com dois pregos metálicos nas pontas superiores
    private Sprite CreateParchmentSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        Color paperLight = new Color(0.95f, 0.88f, 0.70f, 1f);
        Color paperDark = new Color(0.80f, 0.68f, 0.44f, 1f);
        Color edgeColor = new Color(0.55f, 0.42f, 0.22f, 1f);

        Vector2 nailLeft = new Vector2(28f, height - 26f);
        Vector2 nailRight = new Vector2(width - 28f, height - 26f);
        float nailRadius = 11f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float edgeWave = (Mathf.PerlinNoise(x * 0.08f, y * 0.08f) - 0.5f) * 6f;
                if (x < 6 + edgeWave || x > width - 6 + edgeWave || y < 6 + edgeWave || y > height - 6 + edgeWave)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                float pNoise = Mathf.PerlinNoise(x * 0.04f, y * 0.05f);
                Color col = Color.Lerp(paperDark, paperLight, pNoise);

                float dEdge = Mathf.Min(Mathf.Min(x - 6, width - 6 - x), Mathf.Min(y - 6, height - 6 - y));
                if (dEdge < 14f)
                    col = Color.Lerp(edgeColor, col, dEdge / 14f);

                float dLeft = Vector2.Distance(new Vector2(x, y), nailLeft);
                float dRight = Vector2.Distance(new Vector2(x, y), nailRight);
                float dNail = Mathf.Min(dLeft, dRight);

                if (dNail <= nailRadius + 4f)
                {
                    Vector2 center = dLeft < dRight ? nailLeft : nailRight;
                    Vector2 offset = new Vector2(x, y) - center;

                    float dShadow = Vector2.Distance(new Vector2(x, y), center + new Vector2(2f, -3f));
                    if (dNail > nailRadius && dShadow <= nailRadius + 1f)
                    {
                        col *= 0.55f;
                    }
                    else if (dNail <= nailRadius)
                    {
                        float light = Mathf.Clamp01(0.35f + (-offset.x + offset.y) / (nailRadius * 1.8f));
                        Color ironDark = new Color(0.16f, 0.16f, 0.19f, 1f);
                        Color ironLight = new Color(0.72f, 0.72f, 0.76f, 1f);
                        col = Color.Lerp(ironDark, ironLight, light);
                        if (dNail > nailRadius - 1.5f)
                            col = new Color(0.08f, 0.08f, 0.1f, 1f);
                    }
                }

                tex.SetPixel(x, y, col);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    private Sprite CreateFlourishSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] clear = new Color[width * height];
        tex.SetPixels(clear);

        Color inkColor = new Color(0.95f, 0.93f, 0.88f, 1f);

        for (int x = 10; x < width - 6; x++)
        {
            float t = (float)(x - 10) / (width - 16);
            float y = height * 0.45f + Mathf.Sin(t * Mathf.PI * 2.1f) * (height * 0.22f * (1f - t * 0.4f));
            float thickness = Mathf.Lerp(1.2f, 3.2f, Mathf.Sin(t * Mathf.PI));
            if (t > 0.85f) thickness = Mathf.Lerp(thickness, 1.0f, (t - 0.85f) / 0.15f);

            int iy = Mathf.RoundToInt(y);
            int rad = Mathf.CeilToInt(thickness + 1f);
            for (int dy = -rad; dy <= rad; dy++)
            {
                int py = iy + dy;
                if (py < 0 || py >= height) continue;
                float dist = Mathf.Abs(py - y);
                float alpha = Mathf.Clamp01(thickness - dist + 0.5f);
                if (alpha > 0f)
                {
                    Color c = inkColor;
                    c.a = Mathf.Max(tex.GetPixel(x, py).a, alpha);
                    tex.SetPixel(x, py, c);
                }
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    private Sprite CreatePenSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] clear = new Color[width * height];
        tex.SetPixels(clear);

        Color gold = new Color(0.92f, 0.76f, 0.30f, 1f);
        Color goldDark = new Color(0.60f, 0.44f, 0.12f, 1f);
        Color body = new Color(0.14f, 0.14f, 0.18f, 1f);
        Color bodyShine = new Color(0.35f, 0.35f, 0.42f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float s = (x + y) * 0.7071f;
                float d = (y - x) * 0.7071f;
                float absD = Mathf.Abs(d);

                if (s < 12f || s > 152f)
                    continue;

                if (s < 44f)
                {
                    float halfW = Mathf.Lerp(1.5f, 9f, (s - 12f) / 32f);
                    if (absD <= halfW)
                    {
                        Color c = d > 0 ? gold : goldDark;
                        if (absD < 1.1f && s < 34f)
                            c = new Color(0.1f, 0.1f, 0.1f, 1f);
                        tex.SetPixel(x, y, c);
                    }
                }
                else if (s < 52f)
                {
                    if (absD <= 10.5f)
                        tex.SetPixel(x, y, d > 0 ? gold : goldDark);
                }
                else
                {
                    float halfW = 10f;
                    if (s > 138f)
                        halfW = Mathf.Lerp(10f, 3f, (s - 138f) / 14f);

                    if (absD <= halfW)
                    {
                        Color c = (d > 2f && d < 6f) ? bodyShine : body;
                        tex.SetPixel(x, y, c);
                    }
                }
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    private Sprite CreateWoodButtonSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float radius = height * 0.5f;
        float border = 5f;

        Color woodLight = new Color(0.62f, 0.38f, 0.18f);
        Color woodDark = new Color(0.38f, 0.21f, 0.08f);
        Color barkColor = new Color(0.22f, 0.11f, 0.04f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float cx = Mathf.Clamp(x, radius, width - radius);
                float cy = height * 0.5f;
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));

                if (dist > radius)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                if (dist > radius - border)
                {
                    float aa = Mathf.Clamp01(radius - dist);
                    Color c = barkColor;
                    c.a = aa;
                    tex.SetPixel(x, y, c);
                    continue;
                }

                float ny = (float)y / height;
                float wave = Mathf.PerlinNoise(x * 0.015f, y * 0.12f);
                float grain = Mathf.PerlinNoise(x * 0.04f, y * 0.35f + wave * 1.2f);
                Color col = Color.Lerp(woodDark, woodLight, grain);

                float shade = Mathf.Sin(ny * Mathf.PI);
                col *= Mathf.Lerp(0.75f, 1.15f, shade);

                if (ny > 0.72f && ny < 0.85f)
                    col = Color.Lerp(col, new Color(1f, 0.9f, 0.7f), 0.15f);

                col.a = 1f;
                tex.SetPixel(x, y, col);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    private Sprite CreateBottleInputSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float midY = height * 0.5f;

        Color glassTint = new Color(0.72f, 0.92f, 0.90f, 0.42f);
        Color glassEdge = new Color(0.25f, 0.52f, 0.50f, 0.92f);
        Color glassShine = new Color(1f, 1f, 1f, 0.55f);

        Color corkLight = new Color(0.76f, 0.58f, 0.36f, 1f);
        Color corkDark = new Color(0.55f, 0.38f, 0.20f, 1f);

        Color paperLight = new Color(0.95f, 0.88f, 0.70f, 1f);
        Color paperDark = new Color(0.82f, 0.71f, 0.48f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dy = Mathf.Abs(y - midY);

                if (x < 46 && dy < 20f)
                {
                    float noise = Mathf.PerlinNoise(x * 0.25f, y * 0.25f);
                    Color c = Color.Lerp(corkDark, corkLight, noise);
                    if (dy > 17f || x < 3)
                        c = new Color(0.35f, 0.22f, 0.10f, 1f);
                    tex.SetPixel(x, y, c);
                    continue;
                }

                float halfH = 0f;
                if (x >= 36 && x < 92)
                    halfH = 24f;
                else if (x >= 92 && x < 142)
                    halfH = Mathf.Lerp(24f, 44f, Mathf.SmoothStep(0f, 1f, (x - 92f) / 50f));
                else if (x >= 142 && x <= width - 18)
                    halfH = 44f;
                else if (x > width - 18 && x <= width - 4)
                {
                    float t = (x - (width - 18f)) / 14f;
                    halfH = 44f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t * 0.65f));
                }

                if (dy > halfH || halfH <= 0f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                if (dy > halfH - 4f || x == 36 || x == 37 || x >= width - 7)
                {
                    tex.SetPixel(x, y, glassEdge);
                    continue;
                }

                bool inPaper = x >= 148 && x <= width - 30 && dy < 32f;
                if (inPaper)
                {
                    float pNoise = Mathf.PerlinNoise(x * 0.06f, y * 0.09f);
                    Color pCol = Color.Lerp(paperDark, paperLight, pNoise);

                    if (dy > 28f || x < 154 || x > width - 36)
                        pCol *= 0.85f;

                    if (y > midY + 20f && y < midY + 27f)
                        pCol = Color.Lerp(pCol, glassShine, 0.28f);

                    tex.SetPixel(x, y, pCol);
                    continue;
                }

                Color gCol = glassTint;
                if (y > midY + halfH * 0.50f && y < midY + halfH * 0.72f)
                    gCol = Color.Lerp(gCol, glassShine, 0.65f);
                else if (y < midY - halfH * 0.55f)
                    gCol = Color.Lerp(gCol, glassEdge, 0.25f);

                tex.SetPixel(x, y, gCol);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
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
        image.sprite = woodButtonSprite;
        image.color = Color.white;

        var shadow = rect.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(0f, -6f);

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        Text label = Label(rect, content, 0, 0, 34);
        label.fontStyle = FontStyle.Bold;
        label.color = new Color(1f, 0.96f, 0.85f);

        Shadow textShadow = label.gameObject.AddComponent<Shadow>();
        textShadow.effectColor = new Color(0.15f, 0.06f, 0.01f, 0.9f);
        textShadow.effectDistance = new Vector2(2f, -2f);

        return button;
    }

    private InputField BottleField(Transform parent, string value, float y)
    {
        RectTransform rect = Rect("CampoGarrafa", parent, 0, y, 540, 100);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = bottleInputSprite;
        image.color = Color.white;

        var shadow = rect.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(0f, -6f);

        Text text = Label(rect, "", 60, 0, 34);
        text.rectTransform.sizeDelta = new Vector2(340, 60);
        text.fontStyle = FontStyle.BoldAndItalic;
        text.color = new Color(0.24f, 0.14f, 0.05f);

        var field = rect.gameObject.AddComponent<InputField>();
        field.targetGraphic = image;
        field.textComponent = text;
        field.text = value;
        return field;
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