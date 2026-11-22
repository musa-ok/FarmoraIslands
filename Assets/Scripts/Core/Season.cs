using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The season pass. A season lasts Balance.SeasonDays; every XP the player earns is also a season point, and every
/// Balance.SeasonXpPerTier points open a tier with a free reward and one for holders of the pass. When a season is
/// over the next one starts from nothing (what was not collected is lost). The pass is a monthly subscription (FarmPass):
/// it counts while the store says it is running, through every season.
/// Each week also has a "thing of the week": one product the farm makes sells for more.
/// </summary>
public static class Season
{
    public static int Now => (int)(Offline.Now / 86400L / Balance.SeasonDays);
    public static int Number => Mathf.Max(1, Now - Balance.SeasonFirst + 1);      // the number to show: 1 for the season the game came out in
    public static int DaysLeft => Balance.SeasonDays - (int)(Offline.Now / 86400L % Balance.SeasonDays);
    public static bool HasPass => (Save.D.seasonId == Now && Save.D.seasonPass) || Subscribed || Paradise.On;
    /// <summary>The FarmPass subscription is running (as far as the store last said).</summary>
    public static bool Subscribed => Save.D.passSubUntil > Offline.Now;
    /// <summary>Tiers opened so far.</summary>
    public static int Tier => Mathf.Min(Balance.SeasonTiers, Save.D.seasonXp / Balance.SeasonXpPerTier);
    public static float TierFraction => Tier >= Balance.SeasonTiers ? 1f : (Save.D.seasonXp % Balance.SeasonXpPerTier) / (float)Balance.SeasonXpPerTier;
    /// <summary>How many rewards can be collected right now.</summary>
    public static int Ready => Mathf.Max(0, Tier - Save.D.seasonFree) + (HasPass ? Mathf.Max(0, Tier - Save.D.seasonPaid) : 0);

    public static void Init()
    {
        weekAt = -1;
        Refresh();
        GameEvents.XpGained += n => { Refresh(); if (Tier >= Balance.SeasonTiers) return; int before = Tier; Save.D.seasonXp += n; Save.Dirty(); if (Tier > before) GameEvents.Goal("season", string.Format(Loc.T("season_tier"), Tier)); };
    }

    /// <summary>Starts the new season when the old one is over.</summary>
    public static void Refresh()
    {
        var d = Save.D;
        if (d.seasonId == Now) return;
        d.seasonId = Now; d.seasonXp = 0; d.seasonFree = 0; d.seasonPaid = 0; d.seasonPass = false;
        Save.Dirty();
    }

    /// <summary>The FarmPass was bought (or the store says the subscription is running): it counts for PassSubHold from now.</summary>
    public static void GivePass() { Refresh(); Save.D.passSubUntil = System.Math.Max(Save.D.passSubUntil, Offline.Now + Balance.PassSubHold); Save.Dirty(); }
    /// <summary>The store said the subscription has ended (cancelled and its last month over, or refunded).</summary>
    public static void SubEnded() { if (Save.D.passSubUntil == 0) return; Save.D.passSubUntil = 0; Save.Dirty(); }

    static void Give(int[] r)
    {
        var g = Game.I;
        if (r[0] == 0) g.AddCoins(r[1] * Daily.CoinUnit);
        else if (r[0] == 1) g.AddGems(r[1]);
        else if (r[0] == 2) Boosts.Give((Boost)r[1], 1);
        else Chests.Give((ChestKind)r[1], 1);
    }

    /// <summary>Collects every reward that is open, on both tracks. Returns how many.</summary>
    public static int ClaimAll()
    {
        Refresh();
        var d = Save.D; int n = 0;
        while (d.seasonFree < Tier) { Give(Balance.SeasonFree(d.seasonFree)); d.seasonFree++; n++; }
        if (HasPass) while (d.seasonPaid < Tier) { Give(Balance.SeasonPaid(d.seasonPaid)); d.seasonPaid++; n++; }
        if (n > 0) Save.Dirty();
        return n;
    }

    // ---------------------------------------------------------------- the thing of the week
    static int weekAt = -1; static float weekChecked; static Item weekItem; static bool weekAny;

    /// <summary>What sells for more this week: one of the things the farm can make right now (the same all week for the same farm).</summary>
    public static bool WeekItem(out Item it)
    {
        int week = (int)(Offline.Now / 86400L / 7L);
        if (week != weekAt || Time.unscaledTime - weekChecked > 5f)
        {
            weekAt = week; weekChecked = Time.unscaledTime; weekAny = false;
            if (Game.I != null && Game.I.world != null)
            {
                List<Item> can = Orders.Available();
                can.Sort((a, b) => ((int)a).CompareTo((int)b));
                if (can.Count > 0) { weekItem = can[week % can.Count]; weekAny = true; }
            }
        }
        it = weekItem;
        return weekAny;
    }

    public static float PriceMul(Item it) { Item w; return WeekItem(out w) && w == it ? 1f + Balance.WeekItemBonus : 1f; }
}
