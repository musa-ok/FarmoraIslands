using UnityEngine;

/// <summary>
/// Temporary doublers. A boost is first owned (from chests, the calendar, quests) and then used, which starts its
/// clock; using another of the same kind adds time. The clock only runs while the game is being played.
/// </summary>
public static class Boosts
{
    /// <summary>Set while the offline estimate is worked out: boosts must not count there.</summary>
    public static bool Ignore;
    static float dirtyT;

    public static int Owned(Boost b) { return Save.D.boostOwned[(int)b]; }
    public static float Left(Boost b) { return Save.D.boostLeft[(int)b]; }
    public static bool Active(Boost b) { return !Ignore && Save.D.boostLeft[(int)b] > 0f; }
    public static float Seconds(Boost b) { return Balance.BoostSeconds[(int)b]; }

    public static void Give(Boost b, int n) { if (n > 0) { Save.D.boostOwned[(int)b] += n; Save.Dirty(); } }

    /// <summary>Uses one owned boost. False if there is none.</summary>
    public static bool Use(Boost b)
    {
        if (Owned(b) <= 0) return false;
        if (!Paradise.On) Save.D.boostOwned[(int)b]--;
        AddTime(b, Seconds(b));
        return true;
    }

    /// <summary>Starts the boost or makes it last longer (also used by the rewarded ad for a short coin boost).</summary>
    public static void AddTime(Boost b, float seconds)
    {
        bool was = Left(b) > 0f;
        Save.D.boostLeft[(int)b] += seconds;
        Save.Dirty();
        if (!was) GameEvents.BoostChange(b);
    }

    public static void Tick(float dt)
    {
        var left = Save.D.boostLeft;
        bool any = false;
        for (int i = 0; i < left.Count; i++)
        {
            if (left[i] <= 0f) continue;
            any = true;
            left[i] -= dt;
            if (left[i] <= 0f) { left[i] = 0f; Save.Dirty(); GameEvents.BoostChange((Boost)i); }
        }
        if (!any) return;
        dirtyT += dt;
        if (dirtyT > 5f) { dirtyT = 0; Save.Dirty(); }       // the remaining time is saved now and then, not every frame
    }

    public static float CoinMul => Active(Boost.Coins) ? Balance.IncomeBoostMul : 1f;
    /// <summary>How much faster things are produced: the upgrade tree's node times the boost.</summary>
    public static float ProductionMul => Balance.ProductionMul(Save.D.prodLvl) * (Active(Boost.Production) ? Balance.ProductionBoostMul : 1f);
    public static float WorkerMul => Active(Boost.Workers) ? Balance.WorkerBoostMul : 1f;
}
