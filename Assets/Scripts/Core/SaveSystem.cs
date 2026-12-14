using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public double currency;
    public int currentStreak;
    public int bestStreak;
    public int zeroOddsLevel;
    public int multiplierLevel;
    public int chipCountLevel;
    public int spinSpeedLevel;
    public bool hasWon;
    public int totalSpins;
    public double totalCurrencyEarned;
    public bool highRiskUnlocked;
    public bool autoSpinUnlocked;
    public int hiLoLevel;
    public bool hasSeenTutorial;
    public bool hasSeenCredits;
    public List<int> recentResults = new List<int>();
    public int[] chipTokenLevels;
}

public static class SaveSystem
{
    static string Path => Application.persistentDataPath + "/roulette_save.json";

    public static void Save(SaveData data)
    {
        try
        {
            File.WriteAllText(Path, JsonUtility.ToJson(data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Roulette save failed: {e.Message}");
        }
    }

    public static SaveData Load()
    {
        if (!File.Exists(Path)) return null;
        try
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(Path));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Roulette save load failed: {e.Message}");
            return null;
        }
    }

    public static void DeleteSave()
    {
        if (File.Exists(Path)) File.Delete(Path);
    }
}
