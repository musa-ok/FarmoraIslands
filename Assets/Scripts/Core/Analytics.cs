using System.Collections.Generic;
using UnityEngine;

/// <summary>The names of the analytics events, in one place.</summary>
public static class Ev
{
    public const string SessionStart = "session_start", SessionEnd = "session_end";
    public const string TutorialStep = "tutorial_step", TutorialDone = "tutorial_completed";
    public const string LevelUp = "player_level_up";
    public const string AreaUnlocked = "island_unlocked", FactoryUnlocked = "factory_unlocked";
    public const string Upgrade = "upgrade_purchased", WorkerHired = "worker_unlocked", Purchase = "coin_purchase";
    public const string Order = "order_delivered", Goal = "quest_completed";
    public const string Rewarded = "rewarded_ad_watched", Interstitial = "interstitial_shown";
    public const string Iap = "purchase_completed";
    public const string Minute = "economy_minute";
}

/// <summary>
/// Analytics: listens to what happens in the game and reports it through Services.Analytics.
/// Things that happen many times a second (harvesting, selling) are added up and sent once a minute.
/// </summary>
public static class Analytics
{
    static float sessionStart, minuteT;
    static int harvested, sold, earned, produced;

    public static void Init()
    {
        sessionStart = Time.realtimeSinceStartup; minuteT = 0; harvested = sold = earned = produced = 0;
        GameEvents.CropHarvested += (crop, n, byPlayer) => harvested += n;
        GameEvents.ItemSold += (it, coins) => { sold++; earned += coins; };
        GameEvents.ItemProduced += it => produced++;
        GameEvents.TutorialStep += step => { if (step >= Tutorial.Steps) Log(Ev.TutorialDone); else Log(Ev.TutorialStep, "step", step); };
        GameEvents.LevelUp += level => Log(Ev.LevelUp, "level", level);
        GameEvents.Unlocked += (id, land) => Log(id.EndsWith("_fac") ? Ev.FactoryUnlocked : Ev.AreaUnlocked, "id", id, "owned", Save.D.unlocked.Count);
        GameEvents.UpgradeBought += (node, level) => Log(Ev.Upgrade, "node", node.ToString(), "level", level);
        GameEvents.Purchased += (kind, what) => Log(kind == "hire" ? Ev.WorkerHired : Ev.Purchase, "kind", kind);
        GameEvents.OrderDone += (it, n, coins) => Log(Ev.Order, "item", it.ToString(), "count", n, "coins", coins);
        GameEvents.GoalReady += (kind, text) => Log(Ev.Goal, "kind", kind);
        GameEvents.AdRewarded += placement => Log(Ev.Rewarded, "placement", placement);
        GameEvents.AdShown += placement => Log(Ev.Interstitial, "placement", placement);
        GameEvents.PackBought += id => Log(Ev.Iap, "product", id);
        Log(Ev.SessionStart, "level", Save.D.level, "owned", Save.D.unlocked.Count);
    }

    public static void Tick(float dt)
    {
        minuteT += dt;
        if (minuteT < 60f) return;
        minuteT = 0;
        if (harvested + sold + produced == 0) return;
        Log(Ev.Minute, "harvested", harvested, "sold", sold, "coins", earned, "produced", produced);
        harvested = sold = earned = produced = 0;
    }

    /// <summary>The app goes to the background or quits.</summary>
    public static void SessionEnd() { Log(Ev.SessionEnd, "seconds", Mathf.RoundToInt(Time.realtimeSinceStartup - sessionStart), "level", Save.D.level); }

    public static void Log(string name, params object[] keysAndValues)
    {
        if (Services.Analytics == null) return;
        Dictionary<string, object> data = null;
        if (keysAndValues != null && keysAndValues.Length >= 2)
        {
            data = new Dictionary<string, object>();
            for (int i = 0; i + 1 < keysAndValues.Length; i += 2) data[keysAndValues[i].ToString()] = keysAndValues[i + 1];
        }
        Services.Analytics.Log(name, data);
    }
}
