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

    /// <summary>The same, with the units written out ("29 dakika", "1 saat 5 dakika").</summary>
    static string DurationLong(float secs)
    {
        int m = Mathf.Max(1, Mathf.RoundToInt(secs / 60f)), h = m / 60; m %= 60;
        return (h > 0 ? h + " " + Loc.T("hour_l") + (m > 0 ? " " : "") : "") + (m > 0 || h == 0 ? m + " " + Loc.T("min_l") : "");
    }

    /// <summary>
    /// "Welcome back": over the darkened farm, the game's name and a wooden sign wound with vines, the farmer waving in a
    /// golden light, how long the player was away, a chest brimming with coins among confetti and the coins it holds in
    /// big golden figures; collect, or twice as much for an ad. However the window is closed, the coins are paid.
    /// </summary>
    public void OpenOffline()
    {
        int coins = Offline.PendingCoins; float secs = Offline.PendingSeconds;
        Offline.PendingCoins = 0; Offline.PendingSeconds = 0;
        if (coins <= 0) return;
        Shut();
        popupKind = "offline"; popupModal = true;
        var root = UIKit.Fill("popup_offline", popupLayer);
        popup = root.gameObject;
        UIKit.Img(UIKit.Fill("dim", root), null, new Color(0.02f, 0.05f, 0.06f, 0.975f), true);       // (blended in linear light: it has to be strong to darken)
        InputCtl.Locked = true;
        pendingGrant = () => GrantOffline(coins);       // however the window is closed, the coins are paid
        var win = UIKit.Rect("win", root, MC, MC, Vector2.zero, new Vector2(1080, 1800));
        Color gold = new Color32(0xFF, 0xF0, 0x6A, 255), gold2 = new Color32(0xFF, 0xA8, 0x12, 255), brown = new Color32(0x6A, 0x36, 0x12, 255);
        // soft light behind the farmer and behind the chest (first: everything else is drawn over it)
        Rays(win, new Vector2(0, 290), 14, 360f, new Color(0.55f, 0.42f, 0.12f, 0.08f), 9f);
        UIKit.Icon("glow", win, UIKit.Dot, new Vector2(0, 290), 420, new Color(0.6f, 0.45f, 0.12f, 0.14f));
        UIKit.Icon("glow2", win, UIKit.Dot, new Vector2(0, 290), 240, new Color(0.75f, 0.62f, 0.3f, 0.16f));
        UIKit.Icon("cglow", win, UIKit.Dot, new Vector2(0, -250), 380, new Color(0.6f, 0.42f, 0.1f, 0.16f));
        // leaves drifting and twinkles all over
        Sparkles(win, Vector2.zero, new Vector2(1000, 1700), 18, new Color(1f, 0.96f, 0.7f, 0.95f));
        for (int i = 0; i < 9; i++)
        {
            Vector2 at = new Vector2((i % 2 == 0 ? -1 : 1) * UnityEngine.Random.Range(300f, 500f), UnityEngine.Random.Range(-800f, 800f));
            var lf = UIKit.Icon("leaf", win, UIKit.Dot, at, 10, i % 3 == 0 ? LeafDark : Leaf); lf.preserveAspect = false; lf.rectTransform.sizeDelta = new Vector2(54, 28);
            var lr = lf.rectTransform; float ph = i * 0.9f;
            Loop(lr, t => { lr.anchoredPosition = at + new Vector2(Mathf.Sin(t * 0.8f + ph) * 30f, Mathf.Sin(t * 0.5f + ph) * 24f); lr.localRotation = Quaternion.Euler(0, 0, 30f + Mathf.Sin(t * 1.3f + ph) * 40f); });
        }
        // the game's name, and the wooden sign
        Chunky("name", win, "FARMORA", 86, gold, brown, new Vector2(0, 790), new Vector2(700, 110), gold2);
        for (int sx = -1; sx <= 1; sx += 2) { var lf = UIKit.Icon("nameLeaf", win, UIKit.Dot, new Vector2(sx * 34, 860), 10, Leaf); lf.preserveAspect = false; lf.rectTransform.sizeDelta = new Vector2(40, 22); lf.rectTransform.localRotation = Quaternion.Euler(0, 0, sx * -35f); }
        var sign = UIKit.Rect("sign", win, MC, MC, new Vector2(0, 610), new Vector2(980, 190));
        UIKit.Panel("lip", sign, MC, MC, new Vector2(0, -10), new Vector2(980, 186), new Color32(0x4E, 0x28, 0x0E, 255), 44);
        UIKit.Panel("face", sign, MC, MC, Vector2.zero, new Vector2(980, 180), new Color32(0x8A, 0x4E, 0x22, 255), 44);
        UIKit.Panel("inner", sign, MC, MC, new Vector2(0, -2), new Vector2(930, 138), new Color32(0x9E, 0x5C, 0x2A, 255), 34);
        UIKit.Panel("grain", sign, MC, MC, new Vector2(-60, 50), new Vector2(700, 7), new Color(1f, 0.85f, 0.6f, 0.25f), 3);
        UIKit.Panel("grain2", sign, MC, MC, new Vector2(80, -52), new Vector2(560, 6), new Color(0.3f, 0.14f, 0.04f, 0.3f), 3);
        Fit(Chunky("t", sign, Upper(Loc.T("offline")), 78, new Color32(0xFF, 0xF6, 0xDC, 255), new Color32(0x4E, 0x28, 0x0E, 255), new Vector2(0, 2), new Vector2(980, 110), new Color32(0xFF, 0xD2, 0x5A, 255)), 880f);
        Vine(sign, new Vector2(-470, 80), -1, 1); Vine(sign, new Vector2(-400, 92), 1, 1); Vine(sign, new Vector2(470, 80), 1, 1); Vine(sign, new Vector2(400, 92), -1, 1);
        Vine(sign, new Vector2(-470, -80), -1, -1); Vine(sign, new Vector2(470, -80), 1, -1); Vine(sign, new Vector2(330, -92), 1, -1);
        UIKit.Icon("veg1", sign, Icons.Of(Item.Carrot), new Vector2(-330, 120), 86);
        UIKit.Icon("veg2", sign, Icons.Of(Item.Strawberry), new Vector2(-250, 112), 70);
        UIKit.Icon("flower", sign, UIKit.Dot, new Vector2(300, 112), 34, new Color32(0xFF, 0x8C, 0x2E, 255)); UIKit.Icon("flower2", sign, UIKit.Dot, new Vector2(360, 120), 30, new Color32(0xC6, 0x8C, 0xFF, 255));
        // the farmer, waving in a golden light
        var sh = UIKit.Icon("shadow", win, UIKit.Dot, new Vector2(0, 100), 10, new Color(0, 0, 0, 0.28f)); sh.preserveAspect = false; sh.rectTransform.sizeDelta = new Vector2(240, 50);
        var farmer = UIKit.Icon("farmer", win, Icons.Get("big_farmer"), Vector2.zero, 420).rectTransform;
        farmer.pivot = new Vector2(0.5f, 0f); farmer.anchoredPosition = new Vector2(0, 92);
        Loop(farmer, t => { farmer.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2.4f) * 3f); farmer.localScale = new Vector3(1f, 1f + 0.02f * Mathf.Sin(t * 4.8f), 1f); });
        // how long the player was away
        var info = UIKit.Label("info", win, Loc.T("offline_info") + "!", 42, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 40), new Vector2(1000, 60));
        var io = info.gameObject.AddComponent<Outline>(); io.effectColor = brown; io.effectDistance = new Vector2(3, -3);
        Fit(info, 960f);
        Fit(Chunky("time", win, string.Format(Loc.T("offline_time"), DurationLong(secs)) + (secs >= Offline.MaxSeconds - 1f ? "  (" + Loc.T("max") + ")" : ""), 70, Color.white, brown, new Vector2(0, -44), new Vector2(1000, 90)), 960f);
        // the chest full of coins, confetti and coins flying round it
        Color[] conf = { new Color32(0xFF, 0x5F, 0xB0, 255), new Color32(0x3A, 0xA8, 0xF0, 255), new Color32(0xFF, 0xC8, 0x3A, 255), new Color32(0x9B, 0x5F, 0xE8, 255), new Color32(0x45, 0xCC, 0x30, 255) };
        for (int i = 0; i < 14; i++)
        {
            Vector2 at = new Vector2(UnityEngine.Random.Range(-440f, 440f), UnityEngine.Random.Range(-420f, -80f));
            if (Mathf.Abs(at.x) < 180f) at.x = Mathf.Sign(at.x + 0.01f) * (180f + Mathf.Abs(at.x));
            var cf = UIKit.Panel("conf", win, MC, MC, at, new Vector2(22, 12), conf[i % conf.Length], 3).rectTransform;
            float ph = i * 1.7f, spin = UnityEngine.Random.Range(-200f, 200f);
            Loop(cf, t => { cf.anchoredPosition = at + new Vector2(Mathf.Sin(t + ph) * 14f, Mathf.Sin(t * 1.4f + ph) * 18f); cf.localRotation = Quaternion.Euler(0, 0, t * spin); });
        }
        Floater(win, Icons.Get("coin"), new Vector2(-300, -170), 84, -20); Floater(win, Icons.Get("coin"), new Vector2(290, -190), 76, 18);
        Floater(win, Icons.Get("coin"), new Vector2(-230, -330), 64, 12); Floater(win, Icons.Get("coin"), new Vector2(250, -320), 70, -14);
        var chest = UIKit.Icon("chest", win, Icons.Get("chestopen2"), new Vector2(0, -230), 380).rectTransform;
        UIKit.Icon("pile", win, Icons.Get("big_coins"), new Vector2(0, -260), 250);
        Loop(chest, t => chest.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(t * 3f)));
        // the coins, big and golden
        Fit(Chunky("n", win, "+" + coins.ToString("N0", Loc.Culture) + " " + Upper(Loc.T("coins_word")), 128, gold, brown, new Vector2(0, -440), new Vector2(1060, 150), gold2), 980f);
        var cap = UIKit.Label("cap", win, string.Format(Loc.T("offline_cap"), Mathf.RoundToInt(Offline.MaxSeconds / 3600f)) + ".", 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0, -548), new Vector2(1000, 48));
        var co = cap.gameObject.AddComponent<Outline>(); co.effectColor = brown; co.effectDistance = new Vector2(2, -2);
        Fit(cap, 960f);
        // collect, or twice as much for an ad
        RectTransform f;
        float by = -710;
        UIKit.Panel("alRim", win, MC, MC, new Vector2(-240, by - 4), new Vector2(464, 196), new Color32(0xFF, 0xF4, 0xDC, 255), 56);
        UIKit.Button("claim", win, MC, MC, new Vector2(-240, by), new Vector2(440, 172), new Color32(0x4C, 0xD0, 0x30, 255), new Color32(0x1E, 0x84, 0x1A, 255), 48, Close, out f);
        Chunky("t", f, Upper(Loc.T("claim")), 84, Color.white, new Color32(0x1A, 0x6A, 0x14, 255), new Vector2(0, 4), new Vector2(420, 120));
        UIKit.Panel("adRim", win, MC, MC, new Vector2(240, by - 4), new Vector2(464, 196), new Color32(0xFF, 0xC2, 0x22, 255), 56);
        UIKit.Button("claim2", win, MC, MC, new Vector2(240, by), new Vector2(440, 172), new Color32(0x2E, 0x9C, 0xFF, 255), new Color32(0x14, 0x5C, 0xC0, 255), 48, () =>
            Ads.ShowRewarded("offline", () => { if (popupKind == "offline") pendingGrant = () => GrantOffline(coins * 2); Close(); }), out f);
        Fit(Chunky("t", f, Loc.T("claim2") + "!", 60, Color.white, new Color32(0x0E, 0x40, 0x8A, 255), new Vector2(0, -6), new Vector2(420, 90)), 380f);
        var tab = UIKit.Panel("adTab", win, MC, MC, new Vector2(200, by + 98), new Vector2(250, 62), new Color32(0x16, 0x4C, 0x9A, 255), 26).transform;
        UIKit.Label("t", tab, Loc.T("ad_play"), 34, Color.white, TextAnchor.MiddleCenter, new Vector2(-24, 1), new Vector2(180, 50));
        UIKit.Icon("ad", tab, UIKit.Play, new Vector2(88, 0), 36);
        UIKit.Icon("x2rim", win, UIKit.Dot, new Vector2(410, by + 98), 96, new Color32(0xC2, 0x76, 0x00, 255));
        UIKit.Icon("x2", win, UIKit.Dot, new Vector2(410, by + 100), 86, new Color32(0xFF, 0xD2, 0x3A, 255));
        Chunky("x2t", win, "2x", 40, Color.white, new Color32(0x8A, 0x4A, 0x00, 255), new Vector2(410, by + 100), new Vector2(100, 60));
        if (!quiet) Tw.Pop(win, 1f, 0.34f);
    }

    void GrantOffline(int coins)
    {
        Reward(coins, 0);
        // today's login reward waits its turn behind this window
        if (!Save.Disabled && Daily.Available && !Tutorial.Guided) Tw.After(0.9f, () => { if (Game.I.state == Game.State.Playing && !PopupOpen) OpenDaily(); }, this);
    }
}
