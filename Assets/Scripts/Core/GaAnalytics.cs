using System.Collections.Generic;
using GameAnalyticsSDK;
using UnityEngine;

/// <summary>
/// The real analytics service (GameAnalytics) behind the game's IAnalyticsBackend. It is used on phones once the build
/// carries the keys (Assets/Resources/GameAnalytics/Settings.asset, filled by BuildTools from
/// ~/Keys/FarmoraIslands/gameanalytics.txt); without them the debug stand-in stays and nothing is sent.
/// GameAnalytics counts sessions, retention and play time by itself. The game's events go in as:
///  - tutorial steps and player levels: progression events (where players stop);
///  - rewarded ads and interstitials: ad events;
///  - purchases: business events with the price and currency the store charged (free rewards granted through the same
///    path are not purchases and are left out);
///  - everything else: design events, with the event's details as custom fields.
/// </summary>
public class GaAnalytics : IAnalyticsBackend
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        if (!Application.isMobilePlatform) return;
        var settings = Resources.Load<GameAnalyticsSDK.Setup.Settings>("GameAnalytics/Settings");
        if (settings == null || settings.Platforms.Count == 0) return;
        var go = new GameObject("GameAnalytics");
        go.AddComponent<GameAnalytics>();          // (it keeps itself across scenes)
        GameAnalytics.Initialize();
        Services.Analytics = new GaAnalytics();
    }

    public void Log(string name, Dictionary<string, object> data)
    {
        switch (name)
        {
            case Ev.SessionStart: case Ev.SessionEnd: return;      // (GameAnalytics measures sessions itself)
            case Ev.TutorialStep: GameAnalytics.NewProgressionEvent(GAProgressionStatus.Complete, "tutorial", "step" + Int(data, "step").ToString("00")); return;
            case Ev.TutorialDone: GameAnalytics.NewProgressionEvent(GAProgressionStatus.Complete, "tutorial", "done"); return;
            case Ev.LevelUp: GameAnalytics.NewProgressionEvent(GAProgressionStatus.Complete, "level", "level" + Int(data, "level").ToString("000")); return;
            case Ev.Rewarded: GameAnalytics.NewAdEvent(GAAdAction.RewardReceived, GAAdType.RewardedVideo, "admob", Str(data, "placement")); return;
            case Ev.Interstitial: GameAnalytics.NewAdEvent(GAAdAction.Show, GAAdType.Interstitial, "admob", Str(data, "placement")); return;
            case Ev.Iap:
            {
                string pack = Str(data, "product");
                decimal price; string currency;
                var iap = Services.Store as IapStore;
                if (iap == null || !iap.PriceInfo(pack, out price, out currency)) return;
                GameAnalytics.NewBusinessEvent(currency, (int)System.Math.Round(price * 100m), "pack", pack, "store");
                return;
            }
        }
        if (data != null) GameAnalytics.NewDesignEvent(name, data); else GameAnalytics.NewDesignEvent(name);
    }

    static string Str(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) && v != null ? v.ToString() : "none"; }
    static int Int(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) && v is int ? (int)v : 0; }
}
