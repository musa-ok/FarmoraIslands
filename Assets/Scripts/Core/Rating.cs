using UnityEngine;

/// <summary>
/// Asking for a store rating, at a happy moment and rarely: on reaching a level in Balance.RateLevels, never twice
/// for the same level and never in test mode.
/// On iOS the system's own review sheet is requested (Apple decides whether it is shown, and does not allow a
/// home-made one). On Android the HUD shows a small window whose button opens the game's Play Store page;
/// Google's in-app review sheet needs the Play Core library, which can replace this later without touching the rest.
/// Settings also has a "rate" button that opens the HUD window (store page, or an e-mail to us).
/// </summary>
public static class Rating
{
    /// <summary>Set when the Android window should be shown; the HUD shows it once nothing else is on screen.</summary>
    public static bool Pending;
    static float readyAt;
    /// <summary>The level-up banner has had its moment.</summary>
    public static bool Due => Pending && Time.time >= readyAt;
    /// <summary>How many times a rating was asked for since start-up (for the test bot).</summary>
    public static int Asked;

    public static void Init()
    {
        Pending = false;
        GameEvents.LevelUp += OnLevel;
    }

    static void OnLevel(int level)
    {
        if (Save.D.rated || Services.C.testMode && !Force) return;
        int step = System.Array.IndexOf(Balance.RateLevels, level);
        if (step < 0 || step < Save.D.rateAsked) return;
        Save.D.rateAsked = step + 1; Save.Dirty();
        Ask();
    }

    /// <summary>The test bot sets this to try the flow although test mode is on.</summary>
    public static bool Force;

    static void Ask()
    {
        Asked++;
#if UNITY_IOS && !UNITY_EDITOR
        UnityEngine.iOS.Device.RequestStoreReview();
#else
        Pending = true; readyAt = Time.time + 5f;
#endif
    }

    /// <summary>The game's page in the store of this device.</summary>
    public static string StoreUrl
    {
        get
        {
#if UNITY_IOS
            string id = Services.C.appStoreId;
            return string.IsNullOrEmpty(id) ? "" : "https://apps.apple.com/app/id" + id + "?action=write-review";
#else
            return "https://play.google.com/store/apps/details?id=" + Application.identifier;
#endif
        }
    }

    /// <summary>Opens the store page; from then on the game stops asking.</summary>
    public static void Open()
    {
        Save.D.rated = true; Save.Dirty();
        Pending = false;
        string url = StoreUrl;
        if (!string.IsNullOrEmpty(url)) Application.OpenURL(url);
    }
}
