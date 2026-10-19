using UnityEngine;
#if UNITY_IOS
using UnityEngine.SocialPlatforms.GameCenter;
#endif

/// <summary>
/// The Game Center leaderboard of player levels (iOS only; elsewhere it does nothing and its button is not shown).
/// The player is signed in to Game Center at the first level-up of a session, or when the leaderboard button in Settings
/// is tapped, and the level is reported then and at every level-up after. Game Center keeps each player's best.
/// The leaderboard itself is made in App Store Connect (Game Center > Leaderboards) with the id below.
/// </summary>
public static class Leaderboard
{
    public const string LevelId = "farmora_level";

    public static bool Available => Application.platform == RuntimePlatform.IPhonePlayer;
    static bool signingIn;

    public static void Init()
    {
        if (!Available) return;
        GameEvents.LevelUp += level => SignIn(false);
    }

    static void SignIn(bool show)
    {
        if (Social.localUser.authenticated) { Report(); if (show) Open(); return; }
        if (signingIn) return;
        signingIn = true;
        Social.localUser.Authenticate(ok =>
        {
            signingIn = false;
            if (!ok) { Debug.Log("[GameCenter] not signed in"); return; }
            Report();
            if (show) Open();
        });
    }

    static void Report()
    {
        Social.ReportScore(Save.D.level, LevelId, ok => { if (!ok) Debug.Log("[GameCenter] level not reported"); });
    }

    static void Open()
    {
#if UNITY_IOS
        GameCenterPlatform.ShowLeaderboardUI(LevelId, UnityEngine.SocialPlatforms.TimeScope.AllTime);
#endif
    }

    /// <summary>The Settings button: signs in if needed, then opens the leaderboard.</summary>
    public static void Show() { if (Available) SignIn(true); }
}
