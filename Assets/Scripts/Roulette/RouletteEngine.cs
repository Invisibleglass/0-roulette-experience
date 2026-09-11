using UnityEngine;

public static class RouletteEngine
{
    public static int ResolveSpin(float zeroProbability)
    {
        if (Random.value < zeroProbability) return 0;
        return Random.Range(1, 37); // 1..36 inclusive
    }

    public static double ComputeWinnings(BetSelection bet, int result, double tokenValue, double multiplier)
    {
        if (!bet.Wins(result)) return 0.0;
        return tokenValue * BetSelection.PayoutMultiplier(bet.Type) * multiplier;
    }
}
