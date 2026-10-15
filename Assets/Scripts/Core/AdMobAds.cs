using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

/// <summary>
/// The real ad network (Google AdMob) behind the game's IAdBackend. It is used on phones when services.json says
/// ads.live; everywhere else the built-in test card stays. One rewarded ad and one interstitial are kept loaded;
/// after each is shown the next is fetched. Before the first ad, Google's consent form is shown where the law asks for it,
/// then (iOS) the system's tracking question (Tracking).
/// </summary>
public class AdMobAds : IAdBackend
{
    // Google's sample units: they always fill, and tapping them is allowed
    const string SampleRewardedAndroid = "ca-app-pub-3940256099942544/5224354917", SampleInterstitialAndroid = "ca-app-pub-3940256099942544/1033173712",
                 SampleRewardedIos = "ca-app-pub-3940256099942544/1712485313", SampleInterstitialIos = "ca-app-pub-3940256099942544/4411468910";

    RewardedAd rewarded; InterstitialAd inter;
    bool started, loadingR, loadingI;
    string rewardedId, interId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        var c = Services.C;
        if (c == null || c.ads == null || !c.ads.live || !Application.isMobilePlatform) return;
        var a = new AdMobAds();
        Services.Ads = a;
        // (not during the opening: the ad library's start-up is heavy, and on Android it can take the sound away for a moment)
        var go = new GameObject("AdStarter");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<AdStarter>().begin = () => a.Begin(c.ads);
    }

    static string Pick(bool sample, string own, string fallback) { return sample || string.IsNullOrEmpty(own) ? fallback : own; }

    void Begin(AdIds ids)
    {
        bool ios = Application.platform == RuntimePlatform.IPhonePlayer;
        rewardedId = ios ? Pick(ids.testUnits, ids.rewardedIos, SampleRewardedIos) : Pick(ids.testUnits, ids.rewardedAndroid, SampleRewardedAndroid);
        interId = ios ? Pick(ids.testUnits, ids.interstitialIos, SampleInterstitialIos) : Pick(ids.testUnits, ids.interstitialAndroid, SampleInterstitialAndroid);
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        try
        {
            // consent first (it asks only where it must); ads start as soon as they may be requested
            ConsentInformation.Update(new ConsentRequestParameters(), (FormError e) =>
            {
                if (e != null) Debug.LogWarning("[Ads] consent: " + e.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired((FormError fe) =>
                {
                    if (fe != null) Debug.LogWarning("[Ads] consent form: " + fe.Message);
                    if (ConsentInformation.CanRequestAds()) Tracking.Ask(Init);
                });
            });
            if (ConsentInformation.CanRequestAds()) Tracking.Ask(Init);
        }
        catch (Exception x) { Debug.LogWarning("[Ads] consent failed: " + x.Message); Tracking.Ask(Init); }
    }

    void Init()
    {
        if (started) return;
        started = true;
        MobileAds.Initialize(status => { LoadRewarded(); LoadInterstitial(); });
    }

    void Later(Action what, float seconds) { if (Game.I != null) Tw.After(seconds, what, Game.I); }

    void LoadRewarded()
    {
        if (!started || loadingR || rewarded != null) return;
        loadingR = true;
        RewardedAd.Load(rewardedId, new AdRequest(), (RewardedAd ad, LoadAdError err) =>
        {
            loadingR = false;
            if (err != null || ad == null) { Debug.LogWarning("[Ads] no rewarded ad: " + (err != null ? err.GetMessage() : "?")); Later(LoadRewarded, 30f); return; }
            rewarded = ad;
        });
    }

    void LoadInterstitial()
    {
        if (!started || loadingI || inter != null) return;
        loadingI = true;
        InterstitialAd.Load(interId, new AdRequest(), (InterstitialAd ad, LoadAdError err) =>
        {
            loadingI = false;
            if (err != null || ad == null) { Debug.LogWarning("[Ads] no interstitial: " + (err != null ? err.GetMessage() : "?")); Later(LoadInterstitial, 45f); return; }
            inter = ad;
        });
    }

    public bool RewardedReady(string placement) { if (rewarded == null) LoadRewarded(); return rewarded != null && rewarded.CanShowAd(); }
    public bool InterstitialReady(string placement) { if (inter == null) LoadInterstitial(); return inter != null && inter.CanShowAd(); }

    public void ShowRewarded(string placement, Action<bool> done)
    {
        var ad = rewarded;
        if (ad == null || !ad.CanShowAd()) { done(false); LoadRewarded(); return; }
        rewarded = null;
        bool earned = false, over = false;
        Action end = () =>
        {
            if (over) return; over = true;
            AudioListener.pause = false;
            // the "earned" call can come a moment after the "closed" one: wait for it before answering
            Later(() => { ad.Destroy(); done(earned); LoadRewarded(); }, 0.35f);
        };
        ad.OnAdFullScreenContentClosed += () => end();
        ad.OnAdFullScreenContentFailed += (AdError e) => end();
        AudioListener.pause = true;
        ad.Show((Reward r) => { earned = true; });
    }

    public void ShowInterstitial(string placement, Action closed)
    {
        var ad = inter;
        if (ad == null || !ad.CanShowAd()) { if (closed != null) closed(); LoadInterstitial(); return; }
        inter = null;
        bool over = false;
        Action end = () =>
        {
            if (over) return; over = true;
            AudioListener.pause = false;
            ad.Destroy();
            if (closed != null) closed();
            LoadInterstitial();
        };
        ad.OnAdFullScreenContentClosed += () => end();
        ad.OnAdFullScreenContentFailed += (AdError e) => end();
        AudioListener.pause = true;
        ad.Show();
    }
}

/// <summary>Waits until the opening is over and the game is being played (or twenty seconds at most), then starts the ads.</summary>
public class AdStarter : MonoBehaviour
{
    public Action begin;
    float waited;
    void Update()
    {
        waited += Time.unscaledDeltaTime;
        var g = Game.I;
        bool playing = g != null && g.hud != null && !g.hud.StudioShowing && g.state != Game.State.Intro;
        if (!playing && waited < 20f) return;
        if (begin != null) begin();
        Destroy(gameObject);
    }
}
