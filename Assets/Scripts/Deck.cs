using System.Collections.Generic;
using UnityEngine;

public class Deck : MonoBehaviour
{
    private readonly List<CardData> cards = new List<CardData>();

    public void CreateDeck()
    {
        cards.Clear();

        for (int suit = 0; suit < 4; suit++)
            for (int value = 0; value < 10; value++)
                cards.Add(new CardData(suit, value));
    }

    public void Shuffle()
    {
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
    }

    public CardData DrawCard()
    {
        CardData card = cards[cards.Count - 1];
        cards.RemoveAt(cards.Count - 1);
        return card;
    }
}
