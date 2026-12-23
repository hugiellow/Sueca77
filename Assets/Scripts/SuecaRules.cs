using System.Collections.Generic;

public static class SuecaRules
{
    public static int GetTrickWinner(List<CardData> playedCards, List<int> playerSeats, int trumpSuit)
    {
        if (playedCards == null || playedCards.Count == 0)
            return -1;

        int best = 0;

        for (int i = 1; i < playedCards.Count; i++)
        {
            CardData card = playedCards[i];
            CardData winner = playedCards[best];

            bool sameSuitHigher = card.suit == winner.suit && card.Strength > winner.Strength;
            bool cuts = card.suit == trumpSuit && winner.suit != trumpSuit;

            if (sameSuitHigher || cuts)
                best = i;
        }

        return playerSeats[best];
    }

    public static bool CanPlayCard(CardData card, List<CardData> hand, int leadSuit)
    {
        if (leadSuit == -1 || card.suit == leadSuit)
            return true;

        return !hand.Exists(c => c.suit == leadSuit);
    }
}
