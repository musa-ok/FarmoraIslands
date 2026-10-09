using UnityEngine;

/// <summary>
/// Lifetime counters (how much was harvested, sold, earned ...). They only listen to GameEvents; daily quests
/// and achievements are both measured against them, so neither needs its own bookkeeping.
/// </summary>
public static class Stats
{
    public static int Get(Stat s)
    {
        switch (s)
        {
            case Stat.Sold: return Save.D.sold;                     // counted by the market since the first version
            case Stat.Lands: return Save.D.unlocked.Count;
            case Stat.Level: return Save.D.level;
            default: return Save.D.stats[(int)s];
        }
    }

    static void Add(Stat s, int n)
    {
        if (n <= 0) return;
        if (s != Stat.Sold && s != Stat.Lands && s != Stat.Level)
        {
            long v = (long)Save.D.stats[(int)s] + n;
            Save.D.stats[(int)s] = (int)Mathf.Min(v, int.MaxValue);
            Save.Dirty();
        }
        GameEvents.StatUp(s);
    }

    public static void Init()
    {
        GameEvents.CropHarvested += (crop, n, byPlayer) => Add(Stat.Harvested, n);
        GameEvents.ItemSold += (it, coins) => { Add(Stat.Sold, 1); Add(Stat.Earned, coins); };
        GameEvents.ItemProduced += it => Add(Stat.Produced, 1);
        GameEvents.FishCaught += it => Add(Stat.Fish, 1);
        GameEvents.TreeHarvested += (it, n) => Add(Stat.Fruit, n);
        GameEvents.OrderDone += (it, n, coins) => { Add(Stat.Orders, 1); Add(Stat.Earned, coins); };
        GameEvents.UpgradeBought += (node, level) => Add(Stat.Purchases, 1);
        GameEvents.Purchased += (kind, what) => Add(Stat.Purchases, 1);
        GameEvents.Unlocked += (id, newLand) => Add(Stat.Lands, 1);
        GameEvents.LevelUp += level => Add(Stat.Level, 1);
    }
}
