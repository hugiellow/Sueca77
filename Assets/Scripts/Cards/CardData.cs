using System;

[Serializable]
public struct CardData
{
    public int suit;
    public int value;

    public CardData(int suit, int value)
    {
        this.suit = suit;
        this.value = value;
    }

    public int Points
    {
        get
        {
            switch (value)
            {
                case 14: return 11; // Ás
                case 7: return 10;
                case 13: return 4;  // Rei
                case 11: return 3;  // Valete
                case 12: return 2;  // Dama
                default: return 0;
            }
        }
    }

    public int Strength
    {
        get
        {
            switch (value)
            {
                case 14: return 10;
                case 7: return 9;
                case 13: return 8;
                case 11: return 7;
                case 12: return 6;
                case 6: return 5;
                case 5: return 4;
                case 4: return 3;
                case 3: return 2;
                case 2: return 1;
                default: return 0;
            }
        }
    }

    public string GetCardName()
    {
        string[] suits =
        {
            "Paus", "Ouros", "Copas", "Espadas"
        };

        string rank;

        switch (value)
        {
            case 14: rank = "Ás"; break;
            case 13: rank = "Rei"; break;
            case 12: rank = "Dama"; break;
            case 11: rank = "Valete"; break;
            default: rank = value.ToString(); break;
        }

        return rank + " de " + suits[suit];
    }
}