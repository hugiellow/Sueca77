using System;

// suit:  0 = Copas, 1 = Espadas, 2 = Ouros, 3 = Paus
// value: 0..9 = 2, 3, 4, 5, 6, Dama, Valete, Rei, 7, Ás (ordem de força)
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

    private static readonly string[] ValueNames =
        { "2", "3", "4", "5", "6", "Dama", "Valete", "Rei", "7", "Ás" };

    private static readonly string[] SuitNames =
        { "Copas", "Espadas", "Ouros", "Paus" };

    private static readonly int[] PointTable =
        { 0, 0, 0, 0, 0, 2, 3, 4, 10, 11 };

    public int Strength => value;
    public int Points => PointTable[value];

    public static string SuitName(int suit) =>
        suit >= 0 && suit < 4 ? SuitNames[suit] : "?";

    public override string ToString() =>
        ValueNames[value] + " de " + SuitName(suit);
}
