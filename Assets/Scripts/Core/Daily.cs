using System;
using UnityEngine;

/// <summary>Things that reset once a day: the login calendar, the free wheel spin and the ad-supported extras.</summary>
public static class Daily
{
    /// <summary>Coin prizes grow with the farm so they stay worth having.</summary>
    public static int CoinUnit => Balance.CoinUnit(Save.D.unlocked.Count);
    /// <summary>The calendar day's reward: kind (0 coins, 1 emeralds, 2 boost, 3 chest) and the amount or which one.</summary>
    public static int Kind(int day) { return Balance.DailyReward[day][0]; }
    public static int Amount(int day) { int[] r = Balance.DailyReward[day]; return r[0] == 0 ? r[1] * CoinUnit : r[1]; }

    /// <summary>Hands over a calendar day's reward, "times" times (2 after the ad).</summary>
    public static void Grant(int day, int times)
    {
        int kind = Kind(day), amount = Amount(day);
        var g = Game.I;
        if (kind == 0) g.AddCoins(amount * times);
        else if (kind == 1) g.AddGems(amount * times);
        else if (kind == 2) Boosts.Give((Boost)amount, times);
        else Chests.Give((ChestKind)amount, times);
    }
    public const int MaxAdSpins = Balance.MaxAdSpins, MaxFreeGems = Balance.MaxFreeGems, FreeGemAmount = Balance.FreeGemAmount;

    public static int Today => (int)(DateTime.Now.Date - new DateTime(2024, 1, 1)).TotalDays;

    public static bool Available => Save.D.dailyDay < Today;
    /// <summary>Which of the seven days is next. A missed day costs nothing: the calendar simply waits where it was.</summary>
    public static int Index => Save.D.dailyStreak % 7;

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
