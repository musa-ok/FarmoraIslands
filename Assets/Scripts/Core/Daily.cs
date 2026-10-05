using System;
using UnityEngine;

/// <summary>Things that reset once a day: the login calendar, the free wheel spin and the ad-supported extras.</summary>
public static class Daily
{
    /// <summary>Coin prizes grow with the farm so they stay worth having.</summary>
    public static int CoinUnit => Balance.CoinUnit(Save.D.unlocked.Count);
    public static int Coins(int day) { return Balance.DailyCoinUnits[day] * CoinUnit; }
    public static int[] Gems => Balance.DailyGems;
    public const int MaxAdSpins = Balance.MaxAdSpins, MaxFreeGems = Balance.MaxFreeGems, FreeGemAmount = Balance.FreeGemAmount;

    public static int Today => (int)(DateTime.Now.Date - new DateTime(2024, 1, 1)).TotalDays;

    public static bool Available => Save.D.dailyDay < Today;
    /// <summary>Which of the seven days is next; a missed day starts the week over.</summary>
    public static int Index => (Save.D.dailyDay >= 0 && Today - Save.D.dailyDay > 1 ? 0 : Save.D.dailyStreak) % 7;

    public static bool FreeSpin => Save.D.wheelDay < Today;
    public static int AdSpinsLeft => Save.D.wheelAdDay < Today ? MaxAdSpins : Mathf.Max(0, MaxAdSpins - Save.D.wheelAdSpins);
    public static void UseAdSpin()
    {
        if (Save.D.wheelAdDay < Today) { Save.D.wheelAdDay = Today; Save.D.wheelAdSpins = 0; }
        Save.D.wheelAdSpins++; Save.Dirty();
    }

    public static int FreeGemsLeft => Save.D.freeGemDay < Today ? MaxFreeGems : Mathf.Max(0, MaxFreeGems - Save.D.freeGems);
    public static void UseFreeGem()
    {
        if (Save.D.freeGemDay < Today) { Save.D.freeGemDay = Today; Save.D.freeGems = 0; }
        Save.D.freeGems++; Save.Dirty();
    }
}
