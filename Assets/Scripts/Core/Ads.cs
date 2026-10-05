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
    public const float AutoGap = Balance.AdAutoGap, MinGap = Balance.AdMinGap, Warn = Balance.AdWarn;
    /// <summary>No automatic ads until this many things were bought (the test bot lowers it).</summary>
    public static int FirstAfter = Balance.AdFirstAfter;
    /// <summary>Seconds of play since the last ad of any kind.</summary>
    public static float SinceAd;
    static bool warned;
    public static bool Removed => Save.D.noAds;

    public static void Init()
    {
        SinceAd = 0; warned = false;
        // a natural break: new land was just opened (after its little celebration)
        GameEvents.Unlocked += (id, newLand) => { if (newLand) Tw.After(2.6f, () => MaybeInterstitial("new_land"), Game.I); };
    }

    /// <summary>Rewarded video: onReward runs only if the ad was watched to the end.</summary>
    public static void ShowRewarded(string placement, Action onReward)
    {
        if (Game.I == null) return;
        SinceAd = 0; warned = false;            // someone who just chose to watch an ad is not interrupted by another one
        // >>> REAL SDK HOOK: show the rewarded ad for `placement` and call onReward from its "completed" callback.
        Game.I.hud.ShowTestAd(true, () => { GameEvents.AdWatched(placement); if (onReward != null) onReward(); });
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
        if (!warned && SinceAd >= AutoGap - Warn) { warned = true; GameEvents.Toast(Loc.T("ad_soon")); }
        if (SinceAd >= AutoGap) ShowInterstitial("auto");
    }
}
