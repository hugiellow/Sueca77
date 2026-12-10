using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class SuecaNetworkPlayer : NetworkBehaviour
{
    [SyncVar]
    public int seat = -1;

    [SyncVar]
    public string playerName = "Jogador";

    private List<CardData> hand = new List<CardData>();

    [Server]
    public CardData[] GetHandForServer()
    {
        return hand.ToArray();
    }


    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();
    }

    [Server]
    public void SetHand(List<CardData> newHand)
    {
        hand = new List<CardData>(newHand);

        TargetReceiveHand(
            connectionToClient,
            hand.ToArray()
        );
    }

    [TargetRpc]
    private void TargetReceiveHand(
        NetworkConnectionToClient target,
        CardData[] receivedCards)
    {
        hand = new List<CardData>(receivedCards);

        GameUI gameUI = FindFirstObjectByType<GameUI>();

        if (gameUI != null)
            gameUI.DisplayHand(hand);
    }

    [Command]
    public void CmdPlayCard(int cardIndex)
    {
        SuecaGameManager gameManager =
            FindFirstObjectByType<SuecaGameManager>();

        if (gameManager == null)
            return;

        gameManager.PlayCard(this, cardIndex);
    }

    [Server]
    public bool TryRemoveCard(int cardIndex, out CardData card)
    {
        card = new CardData(-1, -1);

        if (cardIndex < 0 || cardIndex >= hand.Count)
            return false;

        card = hand[cardIndex];
        hand.RemoveAt(cardIndex);

        TargetReceiveHand(connectionToClient, hand.ToArray());

        return true;
    }

    [Server]
    public bool HasSuit(int suit)
    {
        foreach (CardData card in hand)
        {
            if (card.suit == suit)
                return true;
        }

        return false;
    }
}