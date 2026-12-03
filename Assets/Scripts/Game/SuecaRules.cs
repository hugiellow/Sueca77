using System.Collections.Generic;

public static class SuecaRules
{
    public static int GetTrickWinner(
        List<CardData> playedCards,
        List<int> playerSeats,
        int trumpSuit)
    {
        if (playedCards == null || playedCards.Count == 0)
            return -1;

        int leadSuit = playedCards[0].suit;

        int winningIndex = 0;
        int highestTrumpIndex = -1;
        int highestLeadIndex = 0;

        for (int i = 0; i < playedCards.Count; i++)
        {
            CardData card = playedCards[i];

            if (card.suit == trumpSuit)
            {
                if (highestTrumpIndex == -1 ||
                    card.Strength > playedCards[highestTrumpIndex].Strength)
                {
                    highestTrumpIndex = i;
                }
            }

            if (card.suit == leadSuit)
            {
                if (card.Strength > playedCards[highestLeadIndex].Strength)
                    highestLeadIndex = i;
            }
        }

        winningIndex = highestTrumpIndex >= 0
            ? highestTrumpIndex
            : highestLeadIndex;

        return playerSeats[winningIndex];
    }

    public static bool CanPlayCard(
        CardData card,
        List<CardData> hand,
        int leadSuit)
    {
        if (leadSuit == -1)
            return true;

        if (card.suit == leadSuit)
            return true;

        foreach (CardData handCard in hand)
        {
            if (handCard.suit == leadSuit)
                return false;
        }

        return true;
    }
}