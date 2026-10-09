using UnityEngine;

/// <summary>
/// The game needs an internet connection to be played (its income is the ads). The exception is whoever bought the
/// "no ads + offline" pack: they may play anywhere. While there is no connection the HUD covers the screen with a
/// notice and nothing can be touched; the farm goes on as soon as the connection is back.
/// </summary>
public static class Net
{
    /// <summary>The test bot sets this to pretend the connection is there (true) or gone (false); null asks the device.</summary>
    public static bool? Forced;
    public static bool Online => Forced ?? Application.internetReachability != NetworkReachability.NotReachable;
    /// <summary>Whether the game may be played right now.</summary>
    public static bool MayPlay => Online || Save.D.noAds;
}
