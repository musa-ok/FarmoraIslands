using System;
using UnityEngine;

/// <summary>
/// Advertising. Every ad in the game goes through here, and through Services.Ads behind it.
///
/// Rewarded ads are always the player's choice. Interstitials are only shown at a natural break
/// (a window was just closed, a sale just finished, new land was just opened), never in the middle of play,
/// never during the first lessons of the tutorial, never right after a purchase, and never more often than
/// Balance.AdGap seconds of play. They stop for good once "remove ads" is owned.
/// </summary>
public static class Ads
{
    /// <summary>Interstitials are switched off while the test bot runs.</summary>
    public static bool Enabled = true;
    /// <summary>No interstitials until this many things were bought (the test bot lowers it).</summary>
    public static int FirstAfter = Balance.AdFirstAfter;
    /// <summary>Optional old behaviour: also show one after this many seconds of play without a break (0 = off). See Balance.AdTimedFallback.</summary>
    public static float TimedFallback = Balance.AdTimedFallback;
    /// <summary>Seconds of play since the last ad of any kind.</summary>
    public static float SinceAd;
    static bool warned;
    static float quiet;         // no interstitial for a while after a purchase
    public static bool Removed => Save.D.noAds;

    public static void Init()
    {
        SinceAd = 0; warned = false; quiet = 0;
        // natural breaks announced by the game itself
        GameEvents.Unlocked += (id, newLand) => { if (newLand) Tw.After(2.6f, () => Break("new_land"), Game.I); };
        // somebody who is spending is left alone
        GameEvents.Purchased += (kind, what) => quiet = Balance.AdQuietAfterPurchase;
        GameEvents.UpgradeBought += (node, level) => quiet = Balance.AdQuietAfterPurchase;
        GameEvents.PackBought += id => quiet = Balance.AdQuietAfterPurchase;
    }

    /// <summary>Is there a rewarded ad to offer right now?</summary>
    public static bool RewardedReady(string placement) { return Services.Ads != null && Services.Ads.RewardedReady(placement); }

    /// <summary>Rewarded video: onReward runs only if the ad was watched to the end. Says so when no ad is available.</summary>
    public static void ShowRewarded(string placement, Action onReward)
    {
        if (Game.I == null) return;
        if (!RewardedReady(placement)) { Sfx.Error(); GameEvents.Toast(Loc.T("ad_none")); return; }
        SinceAd = 0; warned = false;            // someone who just chose to watch an ad is not interrupted by another one
        Services.Ads.ShowRewarded(placement, watched =>
        {
            if (!watched) return;
            GameEvents.AdWatched(placement);
            if (onReward != null) onReward();
        });
    }

    /// <summary>The game has reached a natural break: show an interstitial if one is due.</summary>
    public static void Break(string placement)
    {
        var g = Game.I;
        if (!Enabled || Removed || g == null || Services.Ads == null) return;
        if (SinceAd < Balance.AdGap || quiet > 0f) return;
        if (Save.D.unlocked.Count < FirstAfter || Tutorial.Step < Tutorial.Factory) return;          // the first four lessons stay ad-free
        if (g.state != Game.State.Playing || g.hud.PopupOpen || g.hud.AdShowing || g.rig.Peeking) return;
        if (!Services.Ads.InterstitialReady(placement)) return;
        Show(placement);
    }

    static void Show(string placement)
    {
        SinceAd = 0; warned = false;
        GameEvents.Ad(placement);
        Services.Ads.ShowInterstitial(placement, null);
    }

    /// <summary>Counts play time (not windows, mini-games, the map or the intro).</summary>
    public static void Tick(float dt)
    {
        var g = Game.I;
        if (g == null) return;
        if (quiet > 0f) quiet -= dt;
        if (g.state != Game.State.Playing || g.hud.PopupOpen || g.hud.AdShowing || g.rig.Peeking) return;
        SinceAd += dt;
        // the optional timed interstitial, with a short notice so it never cuts in without warning
        if (TimedFallback <= 0f || !Enabled || Removed || quiet > 0f || Save.D.unlocked.Count < FirstAfter || Tutorial.Step < Tutorial.Factory) return;
        if (Services.Ads == null || !Services.Ads.InterstitialReady("timed")) return;
        if (!warned && SinceAd >= TimedFallback - Balance.AdWarn) { warned = true; GameEvents.Toast(Loc.T("ad_soon")); }
        if (SinceAd >= TimedFallback) Show("timed");
    }
}
