using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class SuecaGameManager : NetworkBehaviour
{
    public static SuecaGameManager Instance;

    public Deck deck;
    public ScoreManager scoreManager;

    [SyncVar]
    public int trumpSuit = -1;

    [SyncVar]
    public int currentTurn = 0;

    [SyncVar]
    public bool inLobby = true;

    [SyncVar]
    public bool gameFinished = false;

    private List<SuecaNetworkPlayer> players =
        new List<SuecaNetworkPlayer>();

    private List<CardData> playedCards =
        new List<CardData>();

    private List<int> playedSeats =
        new List<int>();

    private int leadSuit = -1;
    private int tricksPlayed = 0;
    private int trickPoints = 0;

    private bool gameStarted = false;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        players.Clear();
        gameStarted = false;
        inLobby = true;
        trumpSuit = -1;

        if (deck == null)
            deck = GetComponent<Deck>();

        if (scoreManager == null)
            scoreManager = GetComponent<ScoreManager>();
    }

    [Server]
    public void RegisterPlayer(SuecaNetworkPlayer player)
    {
        if (player == null || players.Contains(player))
            return;

        players.Add(player);
        player.playerName = "Jogador " + players.Count;
    }

    [Server]
    public void UnregisterPlayer(SuecaNetworkPlayer player)
    {
        bool wasPlaying = player.seat >= 0;

        // Se sair um dos 4, voltam todos à sala
        if (players.Remove(player) && wasPlaying && !inLobby)
            ReturnToLobby();
    }

    [Server]
    public void ChooseTeam(SuecaNetworkPlayer player, int team)
    {
        if (!inLobby || team < 0 || team > 1 || player.team == team)
            return;

        if (players.FindAll(p => p.team == team).Count >= 2)
            return;

        player.team = team;
    }

    [Server]
    public void ReturnToLobby()
    {
        gameStarted = false;
        inLobby = true;
        trumpSuit = -1;

        foreach (SuecaNetworkPlayer p in players)
            p.seat = -1;
    }

    [Server]
    public void StartGame()
    {
        List<SuecaNetworkPlayer> one = players.FindAll(p => p.team == 0);
        List<SuecaNetworkPlayer> two = players.FindAll(p => p.team == 1);

        if (!inLobby || one.Count != 2 || two.Count != 2)
            return;

        // Parceiros frente a frente: lugares 0 e 2 contra 1 e 3
        one[0].seat = 0;
        two[0].seat = 1;
        one[1].seat = 2;
        two[1].seat = 3;

        SuecaNetworkPlayer[] seated = { one[0], two[0], one[1], two[1] };
        inLobby = false;
        gameFinished = false;

        gameStarted = true;

        playedCards.Clear();
        playedSeats.Clear();

        tricksPlayed = 0;
        trickPoints = 0;
        leadSuit = -1;

        scoreManager.ResetScore();

        deck.CreateDeck();
        deck.Shuffle();

        trumpSuit = Random.Range(0, 4);

        List<CardData>[] hands = new List<CardData>[4];

        for (int i = 0; i < 4; i++)
            hands[i] = new List<CardData>();

        for (int i = 0; i < 40; i++)
        {
            hands[i % 4].Add(deck.DrawCard());
        }

        for (int i = 0; i < 4; i++)
            seated[i].SetHand(hands[i]);

        currentTurn = 0;

        RpcGameStarted(trumpSuit);
    }

    [Server]
    public void PlayCard(SuecaNetworkPlayer player, int cardIndex)
    {
        if (!gameStarted)
            return;

        if (player == null || player.seat != currentTurn)
            return;

        if (playedCards.Count >= 4)
            return;

        // Verifica se o índice corresponde a uma carta existente.
        CardData[] handBefore = GetPlayerHandSnapshot(player);

        if (cardIndex < 0 || cardIndex >= handBefore.Length)
            return;

        CardData selectedCard = handBefore[cardIndex];

        // Verifica a obrigação de assistir ao naipe.
        if (!SuecaRules.CanPlayCard(
            selectedCard,
            new List<CardData>(handBefore),
            leadSuit))
        {
            return;
        }

        if (!player.TryRemoveCard(cardIndex, out CardData card))
            return;

        if (playedCards.Count == 0)
            leadSuit = card.suit;

        playedCards.Add(card);
        playedSeats.Add(player.seat);

        trickPoints += card.Points;

        RpcCardPlayed(player.seat, card.suit, card.value);

        if (playedCards.Count == 4)
        {
            ResolveTrick();
        }
        else
        {
            currentTurn = (currentTurn + 1) % 4;
        }
    }

    // Cria uma cópia da mão para validação no servidor.
    // O método é implementado abaixo através do acesso controlado à mão.
    [Server]
    private CardData[] GetPlayerHandSnapshot(SuecaNetworkPlayer player)
    {
        return player.GetHandForServer();
    }

    [Server]
    private void ResolveTrick()
    {
        int winnerSeat = SuecaRules.GetTrickWinner(
            playedCards,
            playedSeats,
            trumpSuit
        );

        scoreManager.AddPoints(winnerSeat, trickPoints);

        RpcTrickFinished(
            winnerSeat,
            scoreManager.teamOneScore,
            scoreManager.teamTwoScore
        );

        tricksPlayed++;

        playedCards.Clear();
        playedSeats.Clear();

        trickPoints = 0;
        leadSuit = -1;

        currentTurn = winnerSeat;

        if (tricksPlayed >= 10)
        {
            gameStarted = false;
            gameFinished = true;

            RpcGameFinished(
                scoreManager.teamOneScore,
                scoreManager.teamTwoScore
            );
        }
    }

    [ClientRpc]
    private void RpcGameStarted(int newTrumpSuit)
    {
        GameUI ui = FindFirstObjectByType<GameUI>();

        if (ui != null)
            ui.ShowTrump(newTrumpSuit);
    }

    [ClientRpc]
    private void RpcCardPlayed(int seat, int suit, int value)
    {
        GameUI ui = FindFirstObjectByType<GameUI>();

        if (ui != null)
            ui.ShowPlayedCard(seat, new CardData(suit, value));
    }

    [ClientRpc]
    private void RpcTrickFinished(
        int winnerSeat,
        int teamOne,
        int teamTwo)
    {
        GameUI ui = FindFirstObjectByType<GameUI>();

        if (ui != null)
            ui.UpdateScore(teamOne, teamTwo);
    }

    [ClientRpc]
    private void RpcGameFinished(int teamOne, int teamTwo)
    {
        GameUI ui = FindFirstObjectByType<GameUI>();

        if (ui != null)
            ui.ShowWinner(teamOne, teamTwo);
    }
}