using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ================================================================== welcome back (offline earnings)
    static string Duration(float secs)
    {
        int m = Mathf.Max(1, Mathf.RoundToInt(secs / 60f)), h = m / 60; m %= 60;
        return (h > 0 ? h + " " + Loc.T("hour_s") + (m > 0 ? " " : "") : "") + (m > 0 || h == 0 ? m + " " + Loc.T("min_s") : "");
    }

    public void OpenOffline()
    {
        int coins = Offline.PendingCoins; float secs = Offline.PendingSeconds;
        Offline.PendingCoins = 0; Offline.PendingSeconds = 0;
        if (coins <= 0) return;
        var win = Open("offline", Loc.T("offline"), 940);
        pendingGrant = () => GrantOffline(coins);       // however the window is closed, the coins are paid
        UIKit.Icon("w", win, Icons.Get(Save.D.workers.Count > 0 ? "worker" + Save.D.workers[0] : "farmhand0"), new Vector2(0, 215), 250);
        UIKit.Label("info", win, Loc.T("offline_info"), 42, new Color32(0x6A, 0x5A, 0x4A, 255), TextAnchor.MiddleCenter, new Vector2(0, 50), new Vector2(860, 60));
        UIKit.Label("time", win, Duration(secs) + (secs >= Offline.MaxSeconds - 1f ? "  (" + Loc.T("max") + ")" : ""), 40, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -6), new Vector2(860, 56));
        string amount = "+" + coins.ToString("N0", Loc.Culture);
        float tw = amount.Length * 44f;
        UIKit.Icon("c", win, Icons.Get("coin"), new Vector2(-tw * 0.5f - 20f, -112), 120);
        UIKit.Label("n", win, amount, 92, UIKit.Orange, TextAnchor.MiddleCenter, new Vector2(50, -108), new Vector2(tw + 80, 110)).gameObject.AddComponent<Outline>().effectColor = UIKit.OrangeDark;
        UIKit.Label("cap", win, string.Format(Loc.T("offline_cap"), Mathf.RoundToInt(Offline.MaxSeconds / 3600f)), 30, new Color32(0x9A, 0x8A, 0x78, 255), TextAnchor.MiddleCenter, new Vector2(0, -200), new Vector2(860, 44));
        RectTransform f;
        UIKit.Button("claim", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-212, 56), new Vector2(400, 124), UIKit.Green, UIKit.GreenDark, 30, Close, out f);
        UIKit.Label("t", f, Loc.T("claim"), 52, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(390, 60));
        UIKit.Button("claim2", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(212, 56), new Vector2(400, 124), UIKit.Blue, UIKit.BlueDark, 30, () =>
            Ads.ShowRewarded("offline", () => { if (popupKind == "offline") pendingGrant = () => GrantOffline(coins * 2); Close(); }), out f);
        UIKit.Icon("ad", f, UIKit.Play, new Vector2(-140, 0), 44);
        UIKit.Label("t", f, Loc.T("claim2"), 48, Color.white, TextAnchor.MiddleCenter, new Vector2(24, 2), new Vector2(300, 60));
    }

    void GrantOffline(int coins)
    {
        Reward(coins, 0);
        // today's login reward waits its turn behind this window
        if (!Save.Disabled && Daily.Available && !Tutorial.Guided) Tw.After(0.9f, () => { if (Game.I.state == Game.State.Playing && !PopupOpen) OpenDaily(); }, this);
    }
}
