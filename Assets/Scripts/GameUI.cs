using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Cria a interface toda por código: basta estar num GameObject da cena.
public class GameUI : MonoBehaviour
{
    private static readonly string[] Ranks = { "2", "3", "4", "5", "6", "Q", "J", "K", "7", "A" };
    private static readonly string[] Symbols = { "♥", "♠", "♦", "♣" };

    [Header("Fonte Caligráfica (Opcional)")]
    [Tooltip("Arrasta a mesma fonte cursiva que usaste no LobbyUI para os nomes e papiro de pontuação")]
    public Font calligraphyFont;

    private class CardView
    {
        public GameObject root;
        public Image image;
        public Button button;
        public Text label;
    }

    // Posições relativas a ti: baixo, direita, cima, esquerda (dentro do quadro)
    private readonly Vector2[] spots =
    {
        new Vector2(0, -50), new Vector2(360, 100),
        new Vector2(0, 235), new Vector2(-360, 100)
    };

    private Font font;
    private Sprite woodFrameSprite;
    private Sprite parchmentSprite;
    private Sprite[] wornCardSprites = new Sprite[6];
    private Sprite bowlEmptySprite, bowlHalfSprite, bowlFullSprite;
    private Sprite jugSprite;
    private Sprite tremocosPlateSprite;
    private Sprite chouricaPlateSprite;

    private Text info, score, turn, result;
    private Image bowlImage;
    private readonly CardView[] hand = new CardView[10];
    private readonly CardView[] table = new CardView[4];
    private readonly Text[] names = new Text[4];
    private readonly CardData?[] played = new CardData?[4];

    private int trump = -1;
    private int teamOne, teamTwo;
    private int leadSuit = -1;
    private int cardsOnTable;
    private string winnerText = "";

    private void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        CreateEventSystem();

        // Gerar texturas/sprites procedurais
        woodFrameSprite = CreateRectWoodBoardSprite(1180, 560);
        parchmentSprite = CreateParchmentSprite(380, 140);
        for (int i = 0; i < wornCardSprites.Length; i++)
            wornCardSprites[i] = CreateWornCardSprite(135, 200, i);

        bowlEmptySprite = CreatePortugueseBowlSprite(185, 185, 0);
        bowlHalfSprite = CreatePortugueseBowlSprite(185, 185, 1);
        bowlFullSprite = CreatePortugueseBowlSprite(185, 185, 2);
        jugSprite = CreatePortugueseJugSprite(175, 235);
        tremocosPlateSprite = CreateTremocosPlateSprite(165, 165);
        chouricaPlateSprite = CreateChouricaPlateSprite(165, 165);

        var canvasObject = new GameObject("SuecaCanvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Transform root = canvasObject.transform;

        // Fundo de pano verde escuro de tasca
        var background = CreateRect("Mesa", root, Vector2.zero, Vector2.zero);
        background.anchorMin = Vector2.zero;
        background.anchorMax = Vector2.one;
        var felt = background.gameObject.AddComponent<Image>();
        felt.color = new Color(0.05f, 0.28f, 0.15f);
        felt.raycastTarget = false;

        // Quadro de madeira (estilo equipas mas sem o topo recortado) em volta da zona das cartas
        RectTransform board = CreateRect("QuadroMesa", root, new Vector2(0, 100), new Vector2(1180, 560));
        Image boardImg = board.gameObject.AddComponent<Image>();
        boardImg.sprite = woodFrameSprite;
        boardImg.raycastTarget = false;
        Shadow boardShadow = board.gameObject.AddComponent<Shadow>();
        boardShadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
        boardShadow.effectDistance = new Vector2(8f, -10f);

        // Decoração de tasca à volta da mesa
        // Lado direito: malga de vinho e caneca portuguesa maiores
        RectTransform bowlRt = CreateRect("MalgaVinho", root, new Vector2(735, 35), new Vector2(185, 185));
        bowlImage = bowlRt.gameObject.AddComponent<Image>();
        bowlImage.sprite = bowlHalfSprite;
        bowlImage.raycastTarget = false;
        Shadow bowlSh = bowlRt.gameObject.AddComponent<Shadow>();
        bowlSh.effectColor = new Color(0f, 0f, 0f, 0.45f);
        bowlSh.effectDistance = new Vector2(6f, -8f);

        RectTransform jugRt = CreateRect("CanecaPortuguesa", root, new Vector2(835, 225), new Vector2(175, 235));
        Image jugImg = jugRt.gameObject.AddComponent<Image>();
        jugImg.sprite = jugSprite;
        jugImg.raycastTarget = false;
        Shadow jugSh = jugRt.gameObject.AddComponent<Shadow>();
        jugSh.effectColor = new Color(0f, 0f, 0f, 0.45f);
        jugSh.effectDistance = new Vector2(7f, -9f);

        // Lado esquerdo: dois pires separados (um de tremoços e outro de chouriça)
        RectTransform tremocosRt = CreateRect("PiresTremocos", root, new Vector2(-760, 200), new Vector2(165, 165));
        Image tremocosImg = tremocosRt.gameObject.AddComponent<Image>();
        tremocosImg.sprite = tremocosPlateSprite;
        tremocosImg.raycastTarget = false;
        Shadow tremocosSh = tremocosRt.gameObject.AddComponent<Shadow>();
        tremocosSh.effectColor = new Color(0f, 0f, 0f, 0.45f);
        tremocosSh.effectDistance = new Vector2(6f, -8f);

        RectTransform chouricaRt = CreateRect("PiresChourica", root, new Vector2(-760, 15), new Vector2(165, 165));
        Image chouricaImg = chouricaRt.gameObject.AddComponent<Image>();
        chouricaImg.sprite = chouricaPlateSprite;
        chouricaImg.raycastTarget = false;
        Shadow chouricaSh = chouricaRt.gameObject.AddComponent<Shadow>();
        chouricaSh.effectColor = new Color(0f, 0f, 0f, 0.45f);
        chouricaSh.effectDistance = new Vector2(6f, -8f);

        // Título principal estático com as cores e contornos exatos do menu de lobby
        CreateStaticTitle(root, "SUECA", new Vector2(-740, 465), 68, 50f);

        // Info do Trunfo no topo central
        info = CreateStyledText(root, new Vector2(0, 470), new Vector2(800, 60), 38, new Color(1f, 0.90f, 0.65f), false);

        // Classificação dentro de um papiro com pregos no canto superior direito
        RectTransform scorePaper = CreateRect("PapiroPontuacao", root, new Vector2(730, 455), new Vector2(360, 130));
        Image paperImg = scorePaper.gameObject.AddComponent<Image>();
        paperImg.sprite = parchmentSprite;
        paperImg.raycastTarget = false;
        Shadow paperShadow = scorePaper.gameObject.AddComponent<Shadow>();
        paperShadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        paperShadow.effectDistance = new Vector2(4f, -5f);

        score = CreateStyledText(scorePaper, new Vector2(0, -4), new Vector2(320, 100),
            calligraphyFont != null ? 32 : 28, new Color(0.24f, 0.14f, 0.05f), true);

        // Texto de vez do jogador e resultado final
        turn = CreateStyledText(root, new Vector2(0, -215), new Vector2(800, 50),
            calligraphyFont != null ? 40 : 34, new Color(0.95f, 0.93f, 0.88f), true);
        result = CreateStyledText(root, new Vector2(0, 100), new Vector2(700, 110), 54,
            new Color(1f, 0.84f, 0.2f), false);

        for (int i = 0; i < 4; i++)
        {
            table[i] = CreateCard(root, spots[i]);
            names[i] = CreateStyledText(root, spots[i] + new Vector2(0, 125), new Vector2(320, 45),
                calligraphyFont != null ? 34 : 26, new Color(1f, 0.92f, 0.72f), true);
        }

        for (int i = 0; i < 10; i++)
        {
            int index = i;
            hand[i] = CreateCard(root, Vector2.zero);
            hand[i].button.onClick.AddListener(() =>
            {
                if (SuecaNetworkPlayer.Local != null)
                    SuecaNetworkPlayer.Local.CmdPlayCard(index);
            });
        }

        // Define estado aleatório inicial da malga (vazia com manchas, a meio ou cheia)
        RandomizeBowlState();
    }

    private void RandomizeBowlState()
    {
        if (bowlImage == null) return;
        int state = Random.Range(0, 3); // 0 = vazia com manchas, 1 = a meio, 2 = cheia
        bowlImage.sprite = state == 0 ? bowlEmptySprite
                         : state == 1 ? bowlHalfSprite
                         : bowlFullSprite;
    }

    public void ShowTrump(int suit)
    {
        trump = suit;
        teamOne = teamTwo = 0;
        winnerText = "";
        ClearTable();
        RandomizeBowlState();
    }

    public void ShowPlayedCard(int seat, CardData card)
    {
        if (cardsOnTable == 4)
            ClearTable();

        if (cardsOnTable == 0)
            leadSuit = card.suit;

        played[seat] = card;
        cardsOnTable++;
    }

    public void UpdateScore(int one, int two)
    {
        teamOne = one;
        teamTwo = two;
    }

    public void ShowWinner(int one, int two)
    {
        UpdateScore(one, two);
        winnerText = one > two ? "Ganhou a equipa 1!"
                   : two > one ? "Ganhou a equipa 2!"
                   : "Empate!";
    }

    private void ClearTable()
    {
        System.Array.Clear(played, 0, 4);
        cardsOnTable = 0;
        leadSuit = -1;
    }

    private void Update()
    {
        SuecaNetworkPlayer me = SuecaNetworkPlayer.Local;
        SuecaGameManager game = SuecaGameManager.Instance;
        bool connected = me != null && me.seat >= 0 && game != null;
        bool playing = connected && trump >= 0;

        info.text = !connected ? "Liga-te para jogar"
                  : !playing ? "À espera de 4 jogadores..."
                  : $"Trunfo: {Symbols[trump]} {CardData.SuitName(trump)}";

        score.text = playing ? $"Equipa 1: {teamOne}\nEquipa 2: {teamTwo}" : "—";
        result.text = winnerText;

        bool myTurn = playing && winnerText == "" && me.seat == game.currentTurn;
        turn.text = !playing || winnerText != "" ? ""
                  : myTurn ? "É a tua vez"
                  : $"Vez de {SuecaNetworkPlayer.NameAt(game.currentTurn)}";

        for (int i = 0; i < 4; i++)
        {
            names[i].text = "";
            table[i].root.SetActive(false);
        }

        if (playing)
        {
            for (int seat = 0; seat < 4; seat++)
            {
                int spot = (seat - me.seat + 4) % 4;
                names[spot].text = seat == me.seat ? "" : SuecaNetworkPlayer.NameAt(seat);

                if (played[seat].HasValue)
                {
                    CardData card = played[seat].Value;
                    Show(table[spot], card);

                    // Rotação e pequeno desvio natural de quem pousa a carta na mesa
                    int seed = Mathf.Abs(card.suit * 17 + card.value * 31 + seat * 13);
                    float angle = (seed % 19) - 9f; // Entre -9° e +9°
                    float offsetX = ((seed / 3) % 13) - 6f;
                    float offsetY = ((seed / 7) % 13) - 6f;

                    RectTransform rt = (RectTransform)table[spot].root.transform;
                    rt.anchoredPosition = spots[spot] + new Vector2(offsetX, offsetY);
                    rt.localRotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
        }

        List<CardData> cards = playing ? me.localHand : null;
        int count = cards == null ? 0 : cards.Count;
        int lead = cardsOnTable == 4 ? -1 : leadSuit;

        for (int i = 0; i < 10; i++)
        {
            if (i >= count)
            {
                hand[i].root.SetActive(false);
                continue;
            }

            CardData card = cards[i];
            Show(hand[i], card);

            // Efeito de leque natural na mão
            float centerOffset = i - (count - 1) / 2f;
            float fanX = centerOffset * 135f;
            float fanY = -365f - (centerOffset * centerOffset) * 3.8f; // Leve curva para baixo nas pontas
            float baseAngle = -centerOffset * 3.2f; // Inclinação em leque

            // Micro-variação para não parecer 100% simétrico/robótico
            int jitterSeed = Mathf.Abs(card.suit * 13 + card.value * 29);
            float jitterAngle = ((jitterSeed % 5) - 2f) * 0.8f;
            float jitterY = (jitterSeed % 7) - 3f;

            RectTransform rt = (RectTransform)hand[i].root.transform;
            rt.anchoredPosition = new Vector2(fanX, fanY + jitterY);
            rt.localRotation = Quaternion.Euler(0f, 0f, baseAngle + jitterAngle);

            hand[i].button.interactable =
                myTurn && SuecaRules.CanPlayCard(card, cards, lead);
        }
    }

    private void Show(CardView view, CardData card)
    {
        view.root.SetActive(true);

        // Escolhe de forma determinística qual o "desgaste" desta carta (vinho, gordura, dobra, etc.)
        int variant = Mathf.Abs(card.suit * 11 + card.value * 7) % wornCardSprites.Length;
        view.image.sprite = wornCardSprites[variant];
        view.image.color = Color.white;

        view.label.text = $"{Ranks[card.value]}\n{Symbols[card.suit]}";

        // Símbolos ligeiramente gastos mas bem percetíveis (alpha ~0.82)
        Color c = card.suit == 0 || card.suit == 2
            ? new Color(0.72f, 0.08f, 0.08f, 0.84f)
            : new Color(0.12f, 0.12f, 0.12f, 0.82f);
        view.label.color = c;
    }

    private CardView CreateCard(Transform parent, Vector2 position)
    {
        RectTransform rect = CreateRect("Carta", parent, position, new Vector2(135, 200));
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = wornCardSprites[0];

        var shadow = rect.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(4f, -5f);

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        Text label = CreateText(rect, Vector2.zero, rect.sizeDelta, 60);
        label.fontStyle = FontStyle.Bold;
        rect.gameObject.SetActive(false);

        return new CardView { root = rect.gameObject, image = image, button = button, label = label };
    }

    // Título estático com as mesmas cores e contornos do LobbyUI (sem animação de onda)
    private void CreateStaticTitle(Transform parent, string title, Vector2 pos, int fontSize, float spacing)
    {
        RectTransform container = CreateRect($"Titulo_{title}", parent, pos, new Vector2(420, 110));
        for (int i = 0; i < title.Length; i++)
        {
            float posX = (i - (title.Length - 1) / 2f) * spacing;
            RectTransform rt = CreateRect($"Letra_{title[i]}", container, new Vector2(posX, 0), new Vector2(95, 110));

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
            outline1.effectDistance = new Vector2(3f, -3f);

            Outline outline2 = rt.gameObject.AddComponent<Outline>();
            outline2.effectColor = new Color(0.02f, 0.14f, 0.45f);
            outline2.effectDistance = new Vector2(6f, -6f);

            Shadow sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
            sh.effectDistance = new Vector2(7f, -8f);
        }
    }

    private Text CreateStyledText(Transform parent, Vector2 position, Vector2 size, int fontSize, Color color, bool useCalligraphy)
    {
        Text t = CreateText(parent, position, size, fontSize);
        t.font = (useCalligraphy && calligraphyFont != null) ? calligraphyFont : font;
        t.fontStyle = useCalligraphy ? FontStyle.BoldAndItalic : FontStyle.Bold;
        t.color = color;

        Shadow sh = t.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0.1f, 0.05f, 0.02f, 0.7f);
        sh.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    // Quadro de madeira retangular sem o topo recortado
    private Sprite CreateRectWoodBoardSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        Color woodLight = new Color(0.54f, 0.32f, 0.14f);
        Color woodDark = new Color(0.30f, 0.15f, 0.05f);
        Color carveColor = new Color(0.18f, 0.08f, 0.02f);
        Color feltInside = new Color(0.06f, 0.30f, 0.16f);

        int border = 30;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int dEdge = Mathf.Min(Mathf.Min(x, width - 1 - x), Mathf.Min(y, height - 1 - y));
                if (dEdge > border)
                {
                    float fNoise = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                    Color fCol = feltInside * Mathf.Lerp(0.92f, 1.06f, fNoise);
                    fCol.a = 0.85f;
                    tex.SetPixel(x, y, fCol);
                    continue;
                }

                float wave = Mathf.PerlinNoise(x * 0.015f, y * 0.08f);
                float grain = Mathf.PerlinNoise(x * 0.03f, y * 0.22f + wave * 1.4f);
                Color col = Color.Lerp(woodDark, woodLight, grain);

                if (dEdge < 6 || dEdge > border - 5)
                    col = carveColor;

                col.a = 1f;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    // Carta gasta com marcas de vinho tinto, manchas de gordura amareladas ou dobras
    private Sprite CreateWornCardSprite(int width, int height, int variant)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        Color basePaper = new Color(0.95f, 0.93f, 0.87f, 1f);
        Color edgeWear = new Color(0.82f, 0.77f, 0.65f, 1f);
        Color wineStain = new Color(0.45f, 0.09f, 0.24f, 0.42f);
        Color greaseStain = new Color(0.86f, 0.76f, 0.42f, 0.36f);
        Color creaseDark = new Color(0.60f, 0.55f, 0.46f, 0.45f);

        int rad = 10;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int cx = Mathf.Clamp(x, rad, width - 1 - rad);
                int cy = Mathf.Clamp(y, rad, height - 1 - rad);
                if (Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) > rad)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                float noise = Mathf.PerlinNoise((x + variant * 40) * 0.06f, (y + variant * 40) * 0.06f);
                Color col = Color.Lerp(basePaper * 0.96f, basePaper, noise);

                int dEdge = Mathf.Min(Mathf.Min(x, width - 1 - x), Mathf.Min(y, height - 1 - y));
                if (dEdge < 10)
                    col = Color.Lerp(edgeWear, col, dEdge / 10f);

                if (variant == 1 || variant == 4) // Marca de vinho tinto
                {
                    float dWine = Vector2.Distance(new Vector2(x, y), new Vector2(width * 0.72f, height * 0.25f));
                    if (dWine < 22f && dWine > 13f)
                        col = Color.Lerp(col, wineStain, 0.55f);
                    else if (dWine <= 13f)
                        col = Color.Lerp(col, wineStain, 0.18f);
                }
                if (variant == 2 || variant == 5) // Manchas amareladas de gordura
                {
                    float dGrease = Vector2.Distance(new Vector2(x, y), new Vector2(width * 0.28f, height * 0.76f));
                    if (dGrease < 26f)
                        col = Color.Lerp(col, greaseStain, (1f - dGrease / 26f) * 0.65f);
                }
                if (variant == 3 || variant == 4) // Dobra a meio
                {
                    float dCrease = Mathf.Abs(y - height * 0.5f);
                    if (dCrease < 2.2f)
                        col = Color.Lerp(col, creaseDark, 0.45f);
                }
                if (variant == 5) // Dobra na ponta superior direita
                {
                    float dCorner = Mathf.Abs((x - width * 0.7f) + (y - height * 0.75f));
                    if (x > width * 0.65f && y > height * 0.70f && dCorner < 2.5f)
                        col = Color.Lerp(col, creaseDark, 0.5f);
                }

                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    // Malga de barro tradicional portuguesa branca com riscas/arcos azuis (0=vazia+manchas, 1=meio, 2=cheia)
    private Sprite CreatePortugueseBowlSprite(int width, int height, int wineLevel)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] clear = new Color[width * height];
        tex.SetPixels(clear);

        Vector2 center = new Vector2(width * 0.5f, height * 0.5f);
        float outerR = width * 0.45f;
        float innerR = width * 0.36f;

        Color cream = new Color(0.96f, 0.94f, 0.88f, 1f);
        Color blue = new Color(0.08f, 0.24f, 0.68f, 1f);
        Color wine = new Color(0.38f, 0.04f, 0.14f, 1f);
        Color wineStain = new Color(0.45f, 0.08f, 0.20f, 0.5f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float r = p.magnitude;
                if (r > outerR) continue;

                float angle = Mathf.Atan2(p.y, p.x);

                if (r >= innerR)
                {
                    Color col = cream;
                    if (Mathf.Abs(r - (outerR - 4f)) < 3.5f) col = blue;
                    else if (Mathf.Sin(angle * 12f) > 0.35f && r < outerR - 7f) col = blue;
                    tex.SetPixel(x, y, col);
                }
                else
                {
                    if (wineLevel == 2) // Cheia
                        tex.SetPixel(x, y, Color.Lerp(wine * 0.8f, wine * 1.15f, r / innerR));
                    else if (wineLevel == 1) // A meio
                        tex.SetPixel(x, y, r < innerR * 0.72f ? wine : cream);
                    else // Vazia com manchas roxas no fundo
                    {
                        float stainNoise = Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                        Color col = r < innerR * 0.65f && stainNoise > 0.45f
                            ? Color.Lerp(cream, wineStain, 0.55f)
                            : cream * 0.94f;
                        tex.SetPixel(x, y, col);
                    }
                }
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    // Caneca/jarro de cerâmica no mesmo estilo branco e azul
    private Sprite CreatePortugueseJugSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] clear = new Color[width * height];
        tex.SetPixels(clear);

        Color cream = new Color(0.96f, 0.94f, 0.88f, 1f);
        Color blue = new Color(0.08f, 0.24f, 0.68f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float ny = (float)y / height;
                float nx = (x - width * 0.45f) / (width * 0.35f);

                // Asa da caneca
                float handleDist = Vector2.Distance(new Vector2(x, y), new Vector2(width * 0.80f, height * 0.50f));
                if (x > width * 0.70f && handleDist < 42f && handleDist > 26f)
                {
                    tex.SetPixel(x, y, cream);
                    continue;
                }

                if (ny < 0.08f || ny > 0.92f || Mathf.Abs(nx) > 0.92f) continue;

                Color col = cream;
                if (ny > 0.84f || (ny > 0.22f && ny < 0.26f)) col = blue;
                else if (ny >= 0.26f && Mathf.Abs(Mathf.Sin(nx * 10f)) > 0.62f) col = blue;
                else if (ny < 0.22f && Mathf.Sin(nx * 12f) > 0.2f) col = blue;

                col *= Mathf.Lerp(1.02f, 0.78f, Mathf.Abs(nx));
                col.a = 1f;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    // Pires só com tremoços
    private Sprite CreateTremocosPlateSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] clear = new Color[width * height];
        tex.SetPixels(clear);

        Vector2 center = new Vector2(width * 0.5f, height * 0.5f);
        float plateR = width * 0.46f;

        Color plate = new Color(0.94f, 0.92f, 0.86f, 1f);
        Color plateRim = new Color(0.08f, 0.24f, 0.68f, 1f);
        Color tremoco = new Color(0.95f, 0.82f, 0.22f, 1f);

        Vector2[] tremocos = {
            new Vector2(-24, -18), new Vector2(-8, -28), new Vector2(-32, -2),
            new Vector2(-12, -4), new Vector2(-20, 18), new Vector2(6, -16),
            new Vector2(4, 8), new Vector2(18, -24), new Vector2(24, 2),
            new Vector2(18, 22), new Vector2(-2, 26), new Vector2(-28, 12)
        };

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float r = p.magnitude;
                if (r > plateR) continue;

                Color col = r > plateR - 6f ? plateRim : plate * Mathf.Lerp(0.92f, 1f, r / plateR);

                foreach (var t in tremocos)
                {
                    if (Vector2.Distance(p, t) < 10.5f)
                        col = tremoco;
                }

                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    // Pires só com rodelas de chouriça
    private Sprite CreateChouricaPlateSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] clear = new Color[width * height];
        tex.SetPixels(clear);

        Vector2 center = new Vector2(width * 0.5f, height * 0.5f);
        float plateR = width * 0.46f;

        Color plate = new Color(0.94f, 0.92f, 0.86f, 1f);
        Color plateRim = new Color(0.08f, 0.24f, 0.68f, 1f);
        Color chourica = new Color(0.58f, 0.14f, 0.08f, 1f);
        Color gordura = new Color(0.92f, 0.78f, 0.68f, 1f);

        Vector2[] chouricas = {
            new Vector2(-20, 14), new Vector2(18, 18), new Vector2(-14, -18),
            new Vector2(20, -14), new Vector2(2, 0)
        };

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float r = p.magnitude;
                if (r > plateR) continue;

                Color col = r > plateR - 6f ? plateRim : plate * Mathf.Lerp(0.92f, 1f, r / plateR);

                foreach (var c in chouricas)
                {
                    float d = Vector2.Distance(p, c);
                    if (d < 19f)
                    {
                        col = chourica;
                        if (d < 15f && Mathf.PerlinNoise(x * 0.25f, y * 0.25f) > 0.68f)
                            col = gordura;
                    }
                }

                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    private Sprite CreateParchmentSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        Color paperLight = new Color(0.95f, 0.88f, 0.70f, 1f);
        Color paperDark = new Color(0.80f, 0.68f, 0.44f, 1f);
        Color edgeColor = new Color(0.55f, 0.42f, 0.22f, 1f);

        Vector2 nailLeft = new Vector2(26f, height - 24f);
        Vector2 nailRight = new Vector2(width - 26f, height - 24f);
        float nailRadius = 10f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float edgeWave = (Mathf.PerlinNoise(x * 0.08f, y * 0.08f) - 0.5f) * 5f;
                if (x < 5 + edgeWave || x > width - 5 + edgeWave || y < 5 + edgeWave || y > height - 5 + edgeWave)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                float pNoise = Mathf.PerlinNoise(x * 0.04f, y * 0.05f);
                Color col = Color.Lerp(paperDark, paperLight, pNoise);

                float dEdge = Mathf.Min(Mathf.Min(x - 5, width - 5 - x), Mathf.Min(y - 5, height - 5 - y));
                if (dEdge < 12f)
                    col = Color.Lerp(edgeColor, col, dEdge / 12f);

                float dNail = Mathf.Min(Vector2.Distance(new Vector2(x, y), nailLeft), Vector2.Distance(new Vector2(x, y), nailRight));
                if (dNail <= nailRadius)
                    col = new Color(0.28f, 0.28f, 0.32f, 1f);

                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    private Text CreateText(Transform parent, Vector2 position, Vector2 size, int fontSize)
    {
        var text = CreateRect("Texto", parent, position, size).gameObject.AddComponent<Text>();
        text.font = font;
        text.supportRichText = false;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void CreateEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
            return;

        var system = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        system.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
        system.AddComponent<StandaloneInputModule>();
#endif
    }
}