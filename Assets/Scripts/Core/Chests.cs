using System.Collections.Generic;
using UnityEngine;

/// <summary>What came out of a chest.</summary>
public class Loot
{
    public int coins, gems, tickets;
    public readonly List<Boost> boosts = new List<Boost>();
}

/// <summary>
/// Reward chests (wood, silver, gold). They are earned by playing: the login calendar, finishing the day's quests,
/// every fifth level, the tutorial, the top steps of achievements, and a wooden one for an ad every few hours.
/// They cannot be bought, and the window shows what each kind can hold before it is opened.
/// </summary>
public static class Chests
{
    public static int Owned(ChestKind k) { return Save.D.chests[(int)k]; }
    public static int Total { get { int n = 0; foreach (int c in Save.D.chests) n += c; return n; } }
    public static void Give(ChestKind k, int n) { if (n > 0) { Save.D.chests[(int)k] += n; Save.Dirty(); } }

    public static int CoinsMin(ChestKind k) { return Balance.ChestLoot[(int)k][0] * Daily.CoinUnit / 10; }
    public static int CoinsMax(ChestKind k) { return Balance.ChestLoot[(int)k][1] * Daily.CoinUnit / 10; }
    public static int GemsMin(ChestKind k) { return Balance.ChestLoot[(int)k][2]; }
    public static int GemsMax(ChestKind k) { return Balance.ChestLoot[(int)k][3]; }
    public static int BoostChance(ChestKind k) { return Balance.ChestLoot[(int)k][4]; }
    public static int BoostMax(ChestKind k) { return Balance.ChestLoot[(int)k][5]; }
    public static int TicketChance(ChestKind k) { return Balance.ChestTicketChance[(int)k]; }

    /// <summary>Opens one chest of the kind and hands over what was inside. Null if there is none.</summary>
    public static Loot Open(ChestKind k)
    {
        if (Owned(k) <= 0) return null;
        Save.D.chests[(int)k]--;
        int[] t = Balance.ChestLoot[(int)k];
        var loot = new Loot();
        loot.coins = Mathf.RoundToInt(Random.Range((float)t[0], t[1]) * Daily.CoinUnit / 100f) * 10;      // (t[0], t[1] are tenths of CoinUnit)
        loot.gems = Random.Range(t[2], t[3] + 1);
        for (int i = 0; i < t[5]; i++)
            if (Random.Range(0, 100) < (i == 0 ? t[4] : t[4] / 2)) loot.boosts.Add((Boost)Random.Range(0, Balance.BoostSeconds.Length));
        var g = Game.I;
        g.AddCoins(loot.coins);
        if (loot.gems > 0) g.AddGems(loot.gems);
        foreach (var b in loot.boosts) Boosts.Give(b, 1);
        if (Random.Range(0, 100) < Balance.ChestTicketChance[(int)k]) { loot.tickets = 1; Cards.GiveTickets(1); }
        Save.Dirty();
        return loot;
    }

    // a wooden chest for a rewarded ad, every few hours
    public static bool FreeReady => Offline.Now >= Save.D.freeChestAt;
    public static int SecondsToFree => (int)Mathf.Max(0, Save.D.freeChestAt - Offline.Now);
    public static void ClaimFree()
    {
        if (!FreeReady) return;
        Save.D.freeChestAt = Offline.Now + (long)(Balance.FreeChestHours * 3600f);
        Give(ChestKind.Wood, 1);
    }
}
