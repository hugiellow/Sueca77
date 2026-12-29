using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Cria a interface toda por código: basta estar num GameObject da cena.
public class GameUI : MonoBehaviour
{
    private static readonly string[] Ranks = { "2", "3", "4", "5", "6", "Q", "J", "K", "7", "A" };
    private static readonly string[] Symbols = { "♥", "♠", "♦", "♣" };

    private class CardView
    {
        public GameObject root;
        public Button button;
        public Text label;
    }

    private Font font;
    private Text info, score, turn, result;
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

        var canvasObject = new GameObject("SuecaCanvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Transform root = canvasObject.transform;

        var background = CreateRect("Mesa", root, Vector2.zero, Vector2.zero);
        background.anchorMin = Vector2.zero;
        background.anchorMax = Vector2.one;
        var felt = background.gameObject.AddComponent<Image>();
        felt.color = new Color(0.05f, 0.35f, 0.18f);
        felt.raycastTarget = false;

        info = CreateText(root, new Vector2(0, 490), new Vector2(800, 50), 34);
        score = CreateText(root, new Vector2(700, 470), new Vector2(460, 90), 32);
        turn = CreateText(root, new Vector2(0, -190), new Vector2(800, 50), 34);
        result = CreateText(root, new Vector2(0, 40), new Vector2(500, 100), 42);

        // Posições relativas a ti: baixo, direita, cima, esquerda
        Vector2[] spots =
        {
            new Vector2(0, -60), new Vector2(360, 100),
            new Vector2(0, 260), new Vector2(-360, 100)
        };

        for (int i = 0; i < 4; i++)
        {
            table[i] = CreateCard(root, spots[i]);
            names[i] = CreateText(root, spots[i] + new Vector2(0, 125), new Vector2(260, 40), 26);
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
    }

    public void ShowTrump(int suit)
    {
        trump = suit;
        teamOne = teamTwo = 0;
        winnerText = "";
        ClearTable();
    }

    public void ShowPlayedCard(int seat, CardData card)
    {
        // A vaza anterior fica visível até sair a primeira carta da seguinte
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

        score.text = playing ? $"Equipa 1: {teamOne}\nEquipa 2: {teamTwo}" : "";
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
                    Show(table[spot], played[seat].Value);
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

            Show(hand[i], cards[i]);
            ((RectTransform)hand[i].root.transform).anchoredPosition =
                new Vector2((i - (count - 1) / 2f) * 150, -370);

            hand[i].button.interactable =
                myTurn && SuecaRules.CanPlayCard(cards[i], cards, lead);
        }
    }

    private void Show(CardView view, CardData card)
    {
        view.root.SetActive(true);
        view.label.text = $"{Ranks[card.value]}\n{Symbols[card.suit]}";
        view.label.color = card.suit == 0 || card.suit == 2
            ? new Color(0.8f, 0.05f, 0.05f)
            : Color.black;
    }

    private CardView CreateCard(Transform parent, Vector2 position)
    {
        RectTransform rect = CreateRect("Carta", parent, position, new Vector2(135, 200));
        var image = rect.gameObject.AddComponent<Image>();
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        Text label = CreateText(rect, Vector2.zero, rect.sizeDelta, 64);
        rect.gameObject.SetActive(false);

        return new CardView { root = rect.gameObject, button = button, label = label };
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