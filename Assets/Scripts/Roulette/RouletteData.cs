using System;
using System.Collections.Generic;

public static class RouletteData
{
    // Standard European single-zero wheel order, clockwise from 0.
    public static readonly int[] WheelOrder =
    {
        0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23,
        10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26
    };

    public static readonly HashSet<int> RedNumbers = new HashSet<int>
    {
        1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36
    };

    public enum PocketColor { Red, Black, Green }

    public static PocketColor GetColor(int number)
    {
        if (number == 0) return PocketColor.Green;
        return RedNumbers.Contains(number) ? PocketColor.Red : PocketColor.Black;
    }

    public static int IndexOf(int number) => Array.IndexOf(WheelOrder, number);

    public static bool IsRed(int n) => GetColor(n) == PocketColor.Red;
    public static bool IsBlack(int n) => GetColor(n) == PocketColor.Black;
    public static bool IsOdd(int n) => n != 0 && n % 2 == 1;
    public static bool IsEven(int n) => n != 0 && n % 2 == 0;
    public static bool IsLow(int n) => n >= 1 && n <= 18;
    public static bool IsHigh(int n) => n >= 19 && n <= 36;

    // 1 = numbers 1,4,7...34 (bottom row on the table), 2 = 2,5,8...35, 3 = 3,6,9...36
    public static int DozenOf(int n)
    {
        if (n == 0) return 0;
        return ((n - 1) / 12) + 1;
    }

    public static int ColumnOf(int n)
    {
        if (n == 0) return 0;
        int m = n % 3;
        return m == 0 ? 3 : m;
    }
}
