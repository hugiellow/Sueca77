using System.Collections.Generic;
using UnityEngine;

public class Deck : MonoBehaviour
{
    public List<CardData> cards = new List<CardData>();

    public void CreateDeck()
    {
        cards.Clear();

        for (int suit = 0; suit < 4; suit++)
        {
            for (int value = 2; value <= 14; value++)
            {
                if (value == 8 || value == 9 || value == 10)
                    continue;

                cards.Add(new CardData(suit, value));
            }
        }
    }

    public void Shuffle()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            int randomIndex = Random.Range(i, cards.Count);

            CardData temp = cards[i];
            cards[i] = cards[randomIndex];
            cards[randomIndex] = temp;
        }
    }

    public CardData DrawCard()
    {
        if (cards.Count == 0)
            return new CardData(-1, -1);

        CardData card = cards[0];
        cards.RemoveAt(0);

        return card;
    }
}