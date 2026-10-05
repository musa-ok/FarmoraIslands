using System;
using UnityEngine;

/// <summary>
/// Advertising entry points. Every ad in the game goes through these two calls.
/// No ad network is connected yet: both show the built-in test overlay (Hud.ShowTestAd).
/// To go live, replace the two marked bodies with the ad SDK's calls; nothing else has to change.
/// </summary>
public static class Ads
{
    /// <summary>Interstitials are switched off while the test bot runs.</summary>
    public static bool Enabled = true;
    public const float AutoGap = 150f;         // an interstitial comes by itself after this much play without any ad
    public const float MinGap = 90f;           // an interstitial tied to an event (new land) waits at least this long after the last ad
    public const float Warn = 3f;              // heads-up before an automatic ad
    public static int FirstAfter = 4;          // no automatic ads until this many things were bought (the tutorial stays clean)
    /// <summary>Seconds of play since the last ad of any kind.</summary>
    public static float SinceAd;
    static bool warned;
    public static bool Removed => Save.D.noAds;

    /// <summary>Rewarded video: onReward runs only if the ad was watched to the end.</summary>
    public static void ShowRewarded(string placement, Action onReward)
    {
        if (Game.I == null) return;
        SinceAd = 0; warned = false;            // someone who just chose to watch an ad is not interrupted by another one
        // >>> REAL SDK HOOK: show the rewarded ad for `placement` and call onReward from its "completed" callback.
        Game.I.hud.ShowTestAd(true, onReward);
    }

    /// <summary>Full-screen ad at a natural break; rate limited, and never shown once "remove ads" is owned.</summary>
    public static void MaybeInterstitial(string placement)
    {
        if (!Enabled || Removed || Game.I == null) return;
        if (SinceAd < MinGap || Save.D.unlocked.Count < FirstAfter) return;
        ShowInterstitial(placement);
    }

    static void ShowInterstitial(string placement)
    {
        SinceAd = 0; warned = false;
        // >>> REAL SDK HOOK: show the interstitial for `placement`.
        Game.I.hud.ShowTestAd(false, null);
    }

    /// <summary>
    /// Automatic interstitials: only time actually spent playing counts (not windows, mini-games, the map or the intro),
    /// and a short "ad coming" notice is shown first so it never cuts in without warning.
    /// </summary>
    public static void Tick(float dt)
    {
        var g = Game.I;
        if (!Enabled || Removed || g == null) return;
        if (g.state != Game.State.Playing || g.hud.PopupOpen || g.hud.AdShowing || g.rig.Peeking) return;
        SinceAd += dt;
        if (Save.D.unlocked.Count < FirstAfter) return;
        if (!warned && SinceAd >= AutoGap - Warn) { warned = true; g.hud.Toast(Loc.T("ad_soon")); }
        if (SinceAd >= AutoGap) ShowInterstitial("auto");
    }
}

public class Pack
{
    public string id, title, price, icon;
    public int gems, coins, costume = -1;
    public bool noAds, once;
}

/// <summary>
/// Real-money products. No billing is connected yet: while Game.TestTools is on, "buying" simply grants
/// the pack so the flow can be tested; with TestTools off the buttons answer "store coming soon".
/// The prices are placeholders: the real ones come from App Store Connect / Play Console.
///
/// How the three currencies relate (keep this in step when changing a price):
///   1 emerald is about ₺0,30 in the smallest pack and ₺0,18 in the largest; bigger packs are always cheaper per emerald.
///   A full piggy bank turns 200 emeralds into 25.000 coins (125 coins an emerald), so coin packs sit a little
///   above that per lira: the piggy bank is the better deal, but it has to be filled by playing first.
///   Free emeralds (daily reward, wheel, ad button, pickups) come to roughly 15 a day without ads and 65 with them;
///   everything emeralds buy once (15 costumes, 8 work outfits, 4 vehicles) adds up to about 925.
/// </summary>
public static class Store
{
    public static readonly Pack[] Packs =
    {
        new Pack { id = "starter", title = "pack_starter", price = "₺49,99", icon = "gift", gems = 300, coins = 5000, costume = 5, once = true },
        new Pack { id = "noads", title = "pack_noads", price = "₺79,99", icon = "", noAds = true, once = true },
        new Pack { id = "gems1", title = "pack_gems", price = "₺29,99", icon = "gem", gems = 100 },
        new Pack { id = "gems2", title = "pack_gems", price = "₺129,99", icon = "gem", gems = 550 },
        new Pack { id = "gems3", title = "pack_gems", price = "₺249,99", icon = "gem", gems = 1200 },
        new Pack { id = "gems4", title = "pack_gems", price = "₺449,99", icon = "gem", gems = 2500 },
        new Pack { id = "coins1", title = "pack_coins", price = "₺19,99", icon = "coin", coins = 6000 },
        new Pack { id = "coins2", title = "pack_coins", price = "₺79,99", icon = "coin", coins = 30000 },
    };
    // piggy bank: a share of every sale is put aside as coins and it is opened with emeralds
    public const int PiggyOpenGems = 200, PiggyMin = 2500, PiggyMax = 25000;
    public const float PiggyShare = 0.25f;

    /// <summary>Opens the piggy bank: pays the emeralds and hands over the saved coins. Returns the coins, or 0 if it could not be opened.</summary>
    public static int OpenPiggy()
    {
        var g = Game.I;
        int amount = Save.D.piggy;
        if (amount < PiggyMin || !g.SpendGems(PiggyOpenGems)) return 0;
        Save.D.piggy = 0;
        g.AddCoins(amount);
        g.hud.PiggyChanged();
        Save.Dirty();
        return amount;
    }

    public static bool Connected => Game.TestTools;
    public static bool Owned(Pack p) { return p.once && Save.D.packs.Contains(p.id); }

    public static void Buy(Pack p, Action<bool> done)
    {
        // >>> REAL STORE HOOK: start the purchase of product `p.id` and call Grant + done(true) when the store confirms it.
        if (!Connected) { done(false); return; }
        Grant(p);
        done(true);
    }

    public static void Grant(Pack p)
    {
        var g = Game.I;
        if (p.gems > 0) g.AddGems(p.gems);
        if (p.coins > 0) g.AddCoins(p.coins);
        if (p.costume >= 0 && !Save.D.costumes.Contains(p.costume)) Save.D.costumes.Add(p.costume);
        if (p.noAds) Save.D.noAds = true;
        if (p.once && !Save.D.packs.Contains(p.id)) Save.D.packs.Add(p.id);
        Save.Dirty();
    }
}

/// <summary>Things that reset once a day: the login calendar, the free wheel spin and the ad-supported extras.</summary>
public static class Daily
{
    static readonly int[] CoinUnits = { 2, 0, 6, 0, 12, 0, 20 };
    /// <summary>Coin prizes grow with the farm so they stay worth having: 50 at the start, +25 for everything bought.</summary>
    public static int CoinUnit => 50 + 25 * Save.D.unlocked.Count;
    public static int Coins(int day) { return CoinUnits[day] * CoinUnit; }
    public static readonly int[] Gems = { 0, 5, 0, 10, 0, 15, 50 };
    public const int MaxAdSpins = 5, MaxFreeGems = 5, FreeGemAmount = 5;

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
