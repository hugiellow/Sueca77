using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [Header("Cartas do jogador")]
    public Transform handPanel;
    public Card cardPrefab;

    [Header("Informação da partida")]
    public Text trumpText;
    public Text scoreText;
    public Text messageText;

    private List<CardData> currentHand =
        new List<CardData>();

    public void DisplayHand(List<CardData> hand)
    {
        currentHand = new List<CardData>(hand);

        foreach (Transform child in handPanel)
            Destroy(child.gameObject);

        for (int i = 0; i < currentHand.Count; i++)
        {
            Card card = Instantiate(cardPrefab, handPanel);

            int cardIndex = i;

            card.Setup(
                currentHand[i],
                clickedCard => PlayCard(cardIndex)
            );
        }
    }

    private void PlayCard(int cardIndex)
    {
        SuecaNetworkPlayer localPlayer =
            FindFirstObjectByType<SuecaNetworkPlayer>();

        if (localPlayer == null || !localPlayer.isLocalPlayer)
        {
            foreach (SuecaNetworkPlayer player in
                     FindObjectsByType<SuecaNetworkPlayer>(
                         FindObjectsSortMode.None))
            {
                if (player.isLocalPlayer)
                {
                    localPlayer = player;
                    break;
                }
            }
        }

        if (localPlayer != null && localPlayer.isLocalPlayer)
            localPlayer.CmdPlayCard(cardIndex);
    }

    public void ShowTrump(int suit)
    {
        string[] suits =
        {
            "Paus", "Ouros", "Copas", "Espadas"
        };

        if (trumpText != null && suit >= 0 && suit < 4)
            trumpText.text = "Trunfo: " + suits[suit];
    }

    public void ShowPlayedCard(int seat, CardData card)
    {
        if (messageText != null)
        {
            messageText.text =
                "Jogador " + (seat + 1) +
                " jogou " + card.GetCardName();
        }
    }

    public void UpdateScore(int teamOne, int teamTwo)
    {
        if (scoreText != null)
        {
            scoreText.text =
                "Equipa 1: " + teamOne +
                " | Equipa 2: " + teamTwo;
        }
    }

    public void ShowWinner(int teamOne, int teamTwo)
    {
        if (messageText == null)
            return;

        if (teamOne > teamTwo)
            messageText.text = "A equipa 1 venceu!";
        else if (teamTwo > teamOne)
            messageText.text = "A equipa 2 venceu!";
        else
            messageText.text = "Empate!";
    }
}