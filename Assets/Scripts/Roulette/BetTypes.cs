public enum BetType
{
    Straight,
    Red,
    Black,
    Odd,
    Even,
    Low,
    High,
    Dozen1,
    Dozen2,
    Dozen3,
    Col1,
    Col2,
    Col3
}

[System.Serializable]
public struct BetSelection
{
    public BetType Type;
    public int Number; // only meaningful when Type == Straight

    public BetSelection(BetType type, int number = -1)
    {
        Type = type;
        Number = number;
    }

    public static double PayoutMultiplier(BetType type)
    {
        switch (type)
        {
            case BetType.Straight: return 35.0;
            case BetType.Dozen1:
            case BetType.Dozen2:
            case BetType.Dozen3:
            case BetType.Col1:
            case BetType.Col2:
            case BetType.Col3:
                return 2.0;
            default: return 1.0; // Red/Black/Odd/Even/Low/High
        }
    }

    public bool Wins(int result)
    {
        switch (Type)
        {
            case BetType.Straight: return result == Number;
            case BetType.Red: return RouletteData.IsRed(result);
            case BetType.Black: return RouletteData.IsBlack(result);
            case BetType.Odd: return RouletteData.IsOdd(result);
            case BetType.Even: return RouletteData.IsEven(result);
            case BetType.Low: return RouletteData.IsLow(result);
            case BetType.High: return RouletteData.IsHigh(result);
            case BetType.Dozen1: return RouletteData.DozenOf(result) == 1;
            case BetType.Dozen2: return RouletteData.DozenOf(result) == 2;
            case BetType.Dozen3: return RouletteData.DozenOf(result) == 3;
            case BetType.Col1: return RouletteData.ColumnOf(result) == 1;
            case BetType.Col2: return RouletteData.ColumnOf(result) == 2;
            case BetType.Col3: return RouletteData.ColumnOf(result) == 3;
        }
        return false;
    }
}
