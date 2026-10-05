using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Earnings while the game is closed or in the background: the hired staff "keep working" and the coins
/// they would have brought in are handed over, with a welcome-back window, the next time the game is opened.
/// Nothing is simulated: the amount comes from an estimate of what each hired hand produces per minute.
/// </summary>
public static class Offline
{
    public const float MinSeconds = 120f;           // shorter breaks are not worth a window
    public const float MaxSeconds = 2 * 3600f;      // nothing more piles up after this long away
    public const float Share = 0.1f;                // away, the staff earn this part of what they produce while you play

    /// <summary>Waiting to be shown; the HUD opens the window as soon as nothing else is on screen.</summary>
    public static int PendingCoins;
    public static float PendingSeconds;
    static long awaySince;                          // set while the app is in the background

    public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    /// <summary>Called once at start-up, after the world is built.</summary>
    public static void Boot()
    {
        PendingCoins = 0; PendingSeconds = 0; awaySince = 0;
        if (Save.Disabled) return;
        if (Save.D.lastSeen > 0) Credit(Now - Save.D.lastSeen);
        Stamp();
    }

    /// <summary>Remembers "the game was running now"; called regularly and whenever the save is written.</summary>
    public static void Stamp() { Save.D.lastSeen = Now; }

    /// <summary>The app went to the background (true) or came back (false).</summary>
    public static void Away(bool away)
    {
        if (Save.Disabled) return;
        if (away) { if (awaySince == 0) awaySince = Now; Stamp(); return; }
        if (awaySince == 0) return;
        long gone = Now - awaySince;
        awaySince = 0;
        Credit(gone);
        Stamp();
    }

    /// <summary>Test bot: pretends the game was closed for this long.</summary>
    public static void Simulate(long seconds) { Credit(seconds); }

    static void Credit(long seconds)
    {
        if (seconds < MinSeconds) return;               // also covers a clock that was set back
        float secs = Mathf.Min(seconds, MaxSeconds);
        int coins = Mathf.RoundToInt(RatePerMinute() * Share * secs / 60f);
        if (coins <= 0) return;
        PendingCoins += coins;
        PendingSeconds = Mathf.Min(PendingSeconds + secs, MaxSeconds);
    }

    static float Value(Item it) { return Models.Price[(int)it] * (1f + 0.15f * Save.D.priceLvl) * (1f + 0.15f * Game.CropLevel(it)); }

    /// <summary>Coins a minute the hired staff produce while the game is being played.</summary>
    public static float RatePerMinute()
    {
        var w = Game.I.world;
        float total = 0;
        // field workers: three passes over a cell (plant, water, cut) plus the walk to the barn or the factory
        foreach (int i in Save.D.workers)
        {
            if (i < 0 || i >= Barn.Crops.Length) continue;
            Item crop = Barn.Crops[i];
            Field field = null;
            foreach (var f in w.fields) if (f.crop == crop) { field = f; break; }
            if (field == null) continue;
            Factory fac = w.FactoryFor(crop);
            if (fac == null && w.barn == null) continue;
            float speed = Barn.WorkerSpeed(i);
            float perCell = 3f * (0.3f / (1f + 0.12f * Save.D.workerLvl[i]) + field.cell / speed + 0.05f);
            float trip = 2f * Distance(w, field.center, fac != null ? fac.dropPos : w.barn.dropPos) / speed / Barn.WorkerCap(i);
            float items = 60f / (perCell + trip + 0.07f);
            if (fac != null) total += Mathf.Min(items / Factory.Need, 60f / fac.MakeTime) * Value(Factory.Outputs[fac.index]);
            else total += items * Value(crop);
        }
        // animals and hives that have somebody looking after them
        if (Save.D.henWorker) foreach (var p in w.pens) if (p.kind == 0) total += PerMinute(p.nest);
        foreach (var farm in w.farms) if (farm.Hired) foreach (var src in farm.sources) total += PerMinute(src);
        if (Save.D.milker && CowPen.HasMachine && w.cowPen != null) total += Save.D.cows * 60f / (CowPen.Refill + CowPen.MilkTime) * CowPen.Yield * Value(Item.Milk);
        if (Save.D.beekeeper && w.apiary != null) total += w.apiary.hives.Count * 60f / Hive.FillTime * Hive.Yield * Value(Item.Honey);
        return total;
    }

    static float PerMinute(Producer p) { return p == null || p.interval <= 0 ? 0 : 60f / p.interval * Value(p.item); }

    static readonly List<Vector3> path = new List<Vector3>();
    static float Distance(World w, Vector3 a, Vector3 b)
    {
        if (!w.island.FindPath(a, b, path) || path.Count == 0) return Vector3.Distance(a, b) * 1.4f;
        float d = Vector3.Distance(a, path[0]);
        for (int i = 1; i < path.Count; i++) d += Vector3.Distance(path[i - 1], path[i]);
        return d;
    }
}
