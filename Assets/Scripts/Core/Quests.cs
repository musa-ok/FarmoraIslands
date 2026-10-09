using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Daily quests: three goals that change every day, each measured as "this much more of a counter than when the
/// day's quests were made". Collecting all three pays a bonus.
/// </summary>
public static class Quests
{
    public static List<QuestSave> List => Save.D.quests;

    public static void Init()
    {
        GameEvents.StatChanged += s =>
        {
            foreach (var q in List)
                if (q.stat == (int)s && !q.told && !q.claimed && Done(q)) { q.told = true; Save.Dirty(); GameEvents.Goal("quest", Text(q)); }
        };
    }

    /// <summary>Makes today's quests if the day has changed (also right after the first purchases unlock more kinds).</summary>
    public static void Refresh()
    {
        if (Game.I == null || Game.I.world == null) return;
        bool today = Save.D.questDay == Daily.Today;
        if (today && List.Count >= Balance.QuestCount) return;
        var w = Game.I.world;
        var pool = new List<Stat> { Stat.Harvested };
        if (w.markets.Count > 0) { pool.Add(Stat.Sold); pool.Add(Stat.Earned); pool.Add(Stat.Orders); pool.Add(Stat.Purchases); }
        if (w.producers.Count > 0) pool.Add(Stat.Produced);
        if (w.fishing != null) pool.Add(Stat.Fish);
        if (w.trees.Count > 0) pool.Add(Stat.Fruit);
        // a new day starts clean; later the same day the list is only topped up (a young farm cannot do everything yet)
        if (!today) { List.Clear(); Save.D.questBonus = false; }
        foreach (var q in List) pool.Remove((Stat)q.stat);
        if (pool.Count == 0 && today) return;
        var rnd = new System.Random(Daily.Today * 31 + 7 + List.Count);
        while (List.Count < Balance.QuestCount && pool.Count > 0)
        {
            int k = rnd.Next(pool.Count);
            Stat s = pool[k]; pool.RemoveAt(k);
            List.Add(new QuestSave { stat = (int)s, target = Balance.QuestTarget(s, Save.D.unlocked.Count, Save.D.level), start = Stats.Get(s) });
        }
        Save.D.questDay = Daily.Today;
        Save.Dirty();
    }

    public static int Progress(QuestSave q) { return Mathf.Clamp(Stats.Get((Stat)q.stat) - q.start, 0, q.target); }
    public static bool Done(QuestSave q) { return Progress(q) >= q.target; }
    public static string Text(QuestSave q) { return string.Format(Loc.T("q_" + (Stat)q.stat), q.target.ToString("N0", Loc.Culture)); }

    public static int RewardCoins => Balance.QuestCoins(Save.D.unlocked.Count);

    public static bool Claim(int i)
    {
        if (i < 0 || i >= List.Count) return false;
        var q = List[i];
        if (q.claimed || !Done(q)) return false;
        q.claimed = true;
        Game.I.AddCoins(RewardCoins);
        Game.I.AddGems(Balance.QuestGems);
        Progress_(Balance.QuestXp);
        Save.Dirty();
        return true;
    }

    public static bool AllClaimed { get { if (List.Count < Balance.QuestCount) return false; foreach (var q in List) if (!q.claimed) return false; return true; } }
    public static bool BonusReady => AllClaimed && !Save.D.questBonus;

    public static bool ClaimBonus()
    {
        if (!BonusReady) return false;
        Save.D.questBonus = true;
        Game.I.AddGems(Balance.QuestBonusGems);
        Chests.Give(ChestKind.Wood, 1);
        Progress_(Balance.QuestBonusXp);
        Save.Dirty();
        return true;
    }

    /// <summary>Something waits to be collected.</summary>
    public static bool AnyReady { get { foreach (var q in List) if (!q.claimed && Done(q)) return true; return BonusReady; } }

    /// <summary>Seconds until the quests change (local midnight).</summary>
    public static int SecondsToReset => (int)(System.DateTime.Now.Date.AddDays(1) - System.DateTime.Now).TotalSeconds;

    static void Progress_(int xp) { global::Progress.Add(xp); }
}

/// <summary>Achievements: long-term goals on the lifetime counters, each with four steps that pay emeralds.</summary>
public static class Achievements
{
    static bool[] wasReady;

    public static void Init()
    {
        wasReady = new bool[Balance.Achievements.Length];
        for (int i = 0; i < wasReady.Length; i++) wasReady[i] = CanClaim(i);
        GameEvents.StatChanged += s =>
        {
            for (int i = 0; i < Balance.Achievements.Length; i++)
            {
                if (Balance.Achievements[i].stat != s) continue;
                bool ready = CanClaim(i);
                if (ready && !wasReady[i]) GameEvents.Goal("achievement", Loc.T(Balance.Achievements[i].name));
                wasReady[i] = ready;
            }
        };
    }

    public static int Tier(int i) { return Save.D.achTier[i]; }
    public static bool Finished(int i) { return Tier(i) >= Balance.Achievements[i].tiers.Length; }
    public static int Value(int i) { return Stats.Get(Balance.Achievements[i].stat); }
    /// <summary>The step being worked on (the last one once everything is collected).</summary>
    public static int Target(int i) { var t = Balance.Achievements[i].tiers; return t[Mathf.Min(Tier(i), t.Length - 1)]; }
    public static bool CanClaim(int i) { return !Finished(i) && Value(i) >= Target(i); }
    public static int Gems(int i) { return Balance.AchievementGems[Mathf.Min(Tier(i), Balance.AchievementGems.Length - 1)]; }
    public static string Text(int i) { return string.Format(Loc.T("q_" + Balance.Achievements[i].stat), Target(i).ToString("N0", Loc.Culture)); }

    public static bool Claim(int i)
    {
        if (i < 0 || i >= Balance.Achievements.Length || !CanClaim(i)) return false;
        int tier = Tier(i);
        Game.I.AddGems(Balance.AchievementGems[tier]);
        if (tier == Balance.AchievementGems.Length - 1) Chests.Give(ChestKind.Gold, 1);       // the last step
        else if (tier == Balance.AchievementGems.Length - 2) Chests.Give(ChestKind.Silver, 1);
        Save.D.achTier[i] = tier + 1;
        Save.Dirty();
        Progress.Add(Balance.AchievementXp(tier));
        if (wasReady != null) wasReady[i] = CanClaim(i);
        return true;
    }

    public static bool AnyReady { get { for (int i = 0; i < Balance.Achievements.Length; i++) if (CanClaim(i)) return true; return false; } }
}
