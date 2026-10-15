using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Ad network ids, filled in Assets/Resources/services.json (never in code).</summary>
[Serializable]
public class AdIds
{
    public string androidAppId = "", iosAppId = "", rewardedAndroid = "", rewardedIos = "", interstitialAndroid = "", interstitialIos = "";
    /// <summary>On: on a phone the real ad network (AdMob) is used instead of the built-in test card.</summary>
    public bool live;
    /// <summary>On: Google's own sample ad units are shown, whatever ids are filled in (for development: never tap real ads of your own).
    /// A unit whose id is empty also falls back to the sample one.</summary>
    public bool testUnits = true;
}

/// <summary>Everything that differs between a test build and the store build, and every key and link the services need.</summary>
[Serializable]
public class ServiceConfig
{
    /// <summary>On: where the real store is not used (editor, desktop) purchases are granted for free, ads are the built-in test card,
    /// Settings shows device details and no rating is asked for. Must be off in the store.</summary>
    public bool testMode = true;
    public string privacyUrl = "", termsUrl = "", supportEmail = "", analyticsKey = "";
    /// <summary>The number in the game's App Store link (apps.apple.com/app/id...), for the "rate" button on iOS.</summary>
    public string appStoreId = "";
    public AdIds ads = new AdIds();
}

/// <summary>An ad network. The game only ever talks to this; the SDK lives behind it.</summary>
public interface IAdBackend
{
    bool RewardedReady(string placement);
    /// <summary>done(true) only if the ad was watched to the end.</summary>
    void ShowRewarded(string placement, Action<bool> done);
    bool InterstitialReady(string placement);
    void ShowInterstitial(string placement, Action closed);
}

/// <summary>A store (App Store / Google Play billing).</summary>
public interface IStoreBackend
{
    bool Ready { get; }
    /// <summary>The price as the store shows it to this player ("₺49,99", "$1.99"), or null if it is not known yet.</summary>
    string PriceOf(string productId);
    void Purchase(string productId, Action<bool> done);
    /// <summary>Asks the store which one-time products this account already owns.</summary>
    void Restore(Action<string[]> owned);
}

/// <summary>An analytics service.</summary>
public interface IAnalyticsBackend { void Log(string name, Dictionary<string, object> data); }

/// <summary>
/// The outside services the game uses (ads, store, analytics), each behind an interface, and their configuration.
/// Until real SDKs are plugged in, the built-in stand-ins below are used: they work only in test mode.
/// To connect a real service, write a class for its interface and assign it here before the game starts
/// (for example from a [RuntimeInitializeOnLoadMethod] in the SDK's own file); nothing else in the game changes.
/// </summary>
public static class Services
{
    static ServiceConfig config;
    public static ServiceConfig C { get { if (config == null) Load(); return config; } }

    public static IAdBackend Ads = new TestAds();
    public static IStoreBackend Store = new TestStore();
    public static IAnalyticsBackend Analytics = new DebugAnalytics();

    public static void Load()
    {
        config = new ServiceConfig();
        var text = Resources.Load<TextAsset>("services");
        if (text == null) return;
        try { JsonUtility.FromJsonOverwrite(text.text, config); }
        catch (Exception e) { Debug.LogWarning("services.json could not be read: " + e.Message); }
        if (config.ads == null) config.ads = new AdIds();
    }

    /// <summary>The ad unit for this platform, straight from the configuration.</summary>
    public static string RewardedId => Application.platform == RuntimePlatform.IPhonePlayer ? C.ads.rewardedIos : C.ads.rewardedAndroid;
    public static string InterstitialId => Application.platform == RuntimePlatform.IPhonePlayer ? C.ads.interstitialIos : C.ads.interstitialAndroid;
}

/// <summary>Stand-in ad network: the full-screen test card with a countdown. Has nothing to show outside test mode.</summary>
public class TestAds : IAdBackend
{
    public bool RewardedReady(string placement) { return Services.C.testMode && Game.I != null; }
    public void ShowRewarded(string placement, Action<bool> done) { Game.I.hud.ShowTestAd(true, () => done(true)); }
    public bool InterstitialReady(string placement) { return Services.C.testMode && Game.I != null; }
    public void ShowInterstitial(string placement, Action closed) { Game.I.hud.ShowTestAd(false, closed); }
}

/// <summary>Stand-in store: in test mode every purchase succeeds at once and costs nothing.</summary>
public class TestStore : IStoreBackend
{
    public bool Ready => Services.C.testMode;
    public string PriceOf(string productId) { return null; }
    public void Purchase(string productId, Action<bool> done) { done(Ready); }
    public void Restore(Action<string[]> owned) { owned(new string[0]); }
}

/// <summary>Stand-in analytics: remembers what was sent (for the tests) and can print it.</summary>
public class DebugAnalytics : IAnalyticsBackend
{
    public static bool Print;
    public static int Count;
    public static readonly List<string> Names = new List<string>();
    public void Log(string name, Dictionary<string, object> data)
    {
        Count++;
        if (Names.Count < 400) Names.Add(name);
        if (!Print) return;
        string s = "";
        if (data != null) foreach (var kv in data) s += " " + kv.Key + "=" + kv.Value;
        Debug.Log("[Analytics] " + name + s);
    }
}
