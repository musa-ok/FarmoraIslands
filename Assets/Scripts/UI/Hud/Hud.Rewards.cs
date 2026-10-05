using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Lucky wheel, daily login calendar, 2x income boost, real-money packs, piggy bank, offline earnings and the test ad overlay.</summary>
public partial class Hud
{
    RectTransform wheelDot, dailyDot, incomeBadge, wheelRt;
    Text incomeT;
    bool spinning; float wheelAngle, dotT;
    Action pendingGrant;
    GameObject adOverlay; Action adDone; bool adLockedBefore;
    public bool AdShowing => adOverlay != null;

    static int[] WheelGems => Balance.WheelGems;
    static int[] WheelCoinMul => Balance.WheelCoinMul;
    static int[] WheelWeight => Balance.WheelWeight;
    static int WheelCoins(int i) { return WheelCoinMul[i] * Daily.CoinUnit; }

    void BuildExtraButtons()
    {
        RectTransform face;
        UIKit.Button("wheel", main, TL, TL, new Vector2(26, -730), new Vector2(98, 98), UIKit.Pink, UIKit.PinkDark, 24, OpenWheel, out face);
        UIKit.Icon("i", face, UIKit.WheelSp, Vector2.zero, 82);
        wheelDot = UIKit.Icon("dot", face, UIKit.Dot, new Vector2(42, 40), 30, new Color(1f, 0.22f, 0.28f)).rectTransform;
        UIKit.Button("daily", main, TL, TL, new Vector2(26, -844), new Vector2(98, 98), UIKit.Green, UIKit.GreenDark, 24, OpenDaily, out face);
        UIKit.Icon("i", face, Icons.Get("gift"), Vector2.zero, 84);
        dailyDot = UIKit.Icon("dot", face, UIKit.Dot, new Vector2(42, 40), 30, new Color(1f, 0.22f, 0.28f)).rectTransform;
        UIKit.Button("income", main, TL, TL, new Vector2(26, -958), new Vector2(98, 98), UIKit.Blue, UIKit.BlueDark, 24, OpenBoost, out face);
        UIKit.Label("x2", face, "x2", 48, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 12), new Vector2(98, 60));
        UIKit.Icon("ad", face, UIKit.Play, new Vector2(0, -26), 28);
        var bb = UIKit.Panel("badge", face, new Vector2(0.5f, 0), MC, new Vector2(0, -8), new Vector2(104, 36), new Color(0.1f, 0.1f, 0.2f, 0.85f), 18);
        incomeBadge = (RectTransform)bb.transform;
        incomeT = UIKit.Label("t", bb.transform, "", 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(104, 36));
        incomeBadge.gameObject.SetActive(false);
        // "+" on the emerald pill opens the packs
        UIKit.Button("plus", gemT.transform.parent, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(68, 68), UIKit.Green, UIKit.GreenDark, 34, OpenPacks, out face);
        UIKit.Label("t", face, "+", 56, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 4), new Vector2(60, 60));
        dotT = 0;
    }

    void TickExtra(Game g, float dt)
    {
        dotT -= dt;
        if (dotT <= 0)
        {
            dotT = 1f;
            wheelDot.gameObject.SetActive(Daily.FreeSpin);
            dailyDot.gameObject.SetActive(Daily.Available);
        }
        bool on = g.incomeBoostT > 0;
        if (incomeBadge.gameObject.activeSelf != on) incomeBadge.gameObject.SetActive(on);
        if (on) { int s = Mathf.CeilToInt(g.incomeBoostT); incomeT.text = (s / 60) + ":" + (s % 60).ToString("00"); }
    }

    static void Reward(int coins, int gems)
    {
        var g = Game.I;
        if (coins > 0) g.AddCoins(coins);
        if (gems > 0) g.AddGems(gems);
        Sfx.Unlock();
        Fx.Confetti(g.player.Chest + Vector3.up, 36);
        g.hud.Toast((coins > 0 ? "+" + Loc.Num(coins) + " " + Loc.T("coins_word") : "") + (coins > 0 && gems > 0 ? "  " : "") + (gems > 0 ? "+" + gems + " " + Loc.T("gems_word") : ""));
    }

    // ================================================================== lucky wheel
    public void OpenWheel() { wheelAngle = 0; BuildWheel(); }

    void BuildWheel()
    {
        var win = Open("wheel", Loc.T("wheel"), 1230);
        var wheel = UIKit.Icon("wheel", win, UIKit.WheelSp, new Vector2(0, 130), 700);
        wheelRt = wheel.rectTransform;
        wheelRt.localRotation = Quaternion.Euler(0, 0, wheelAngle);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f * Mathf.Deg2Rad;      // clockwise from the top
            var holder = UIKit.Rect("s" + i, wheelRt, MC, MC, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 222f, new Vector2(130, 150));
            holder.localRotation = Quaternion.Euler(0, 0, -i * 45f);
            bool gem = WheelGems[i] > 0;
            UIKit.Icon("i", holder, Icons.Get(gem ? "gem" : "coin"), new Vector2(0, 32), 80);
            var t = UIKit.Label("t", holder, gem ? WheelGems[i].ToString() : Loc.Num(WheelCoins(i)), 46, Color.white, TextAnchor.MiddleCenter, new Vector2(0, -36), new Vector2(160, 56));
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.1f, 0.08f, 0.2f, 0.7f); ol.effectDistance = new Vector2(3, -3);
        }
        UIKit.Icon("hub", win, UIKit.Dot, new Vector2(0, 130), 130, new Color32(0xFF, 0xC9, 0x28, 255));
        UIKit.Icon("hub2", win, UIKit.Dot, new Vector2(0, 130), 84, Color.white);
        UIKit.Icon("ptr", win, UIKit.Pointer, new Vector2(0, 130 + 344), 96, UIKit.Pink);

        RectTransform f;
        bool free = Daily.FreeSpin;
        UIKit.Button("spin", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-212, 56), new Vector2(400, 124), free ? UIKit.Green : UIKit.Grey, free ? UIKit.GreenDark : UIKit.GreyDark, 30, () => SpinWheel(false), out f);
        UIKit.Label("t", f, Loc.T(free ? "spin" : "spin_tomorrow"), free ? 50 : 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(390, 60));
        int left = Daily.AdSpinsLeft;
        UIKit.Button("spinad", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(212, 56), new Vector2(400, 124), left > 0 ? UIKit.Blue : UIKit.Grey, left > 0 ? UIKit.BlueDark : UIKit.GreyDark, 30, () => SpinWheel(true), out f);
        UIKit.Icon("ad", f, UIKit.Play, new Vector2(-150, 0), 44);
        UIKit.Label("t", f, Loc.T("spin") + "  " + left + "/" + Daily.MaxAdSpins, 44, Color.white, TextAnchor.MiddleCenter, new Vector2(24, 2), new Vector2(320, 60));
    }

    public void SpinWheel(bool viaAd)
    {
        if (spinning || wheelRt == null) return;
        if (viaAd)
        {
            if (Daily.AdSpinsLeft <= 0) { Sfx.Error(); return; }
            Ads.ShowRewarded("wheel", () => { Daily.UseAdSpin(); StartSpin(); });
            return;
        }
        if (!Daily.FreeSpin) { Sfx.Error(); return; }
        Save.D.wheelDay = Daily.Today; Save.Dirty();
        StartSpin();
    }

    void StartSpin()
    {
        if (wheelRt == null) { BuildWheel(); }
        int total = 0, idx = 0;
        foreach (int w in WheelWeight) total += w;
        int roll = UnityEngine.Random.Range(0, total);
        for (int i = 0; i < 8; i++) { roll -= WheelWeight[i]; if (roll < 0) { idx = i; break; } }
        int coins = WheelCoins(idx), gems = WheelGems[idx];
        spinning = true;
        // if the window is closed mid-spin the prize is still paid out (see Close)
        pendingGrant = () => Reward(coins, gems);
        float from = wheelAngle % 360f, to = 360f * 5 + idx * 45f + UnityEngine.Random.Range(-15f, 15f);
        int lastTick = -1;
        Tw.Run(3.6f, k =>
        {
            wheelAngle = Mathf.Lerp(from, to, k);
            wheelRt.localRotation = Quaternion.Euler(0, 0, wheelAngle);
            int tick = Mathf.FloorToInt((wheelAngle + 22.5f) / 45f);
            if (tick != lastTick) { lastTick = tick; Sfx.Tap(); }
        }, () =>
        {
            spinning = false;
            var p = pendingGrant; pendingGrant = null;
            if (p != null) p();
            Tw.After(1.1f, () => { if (popupKind == "wheel" && !spinning) Reopen(BuildWheel); }, this);
        }, 0, Tw.OutCubic, wheelRt);
    }

    // ================================================================== daily login
    public void OpenDaily() { BuildDaily(); }

    void BuildDaily()
    {
        var win = Open("daily", Loc.T("daily"), 1010);
        bool can = Daily.Available;
        int idx = Daily.Index;
        if (!can && idx == 0 && Save.D.dailyStreak > 0) idx = 7;        // the whole week is done
        for (int i = 0; i < 7; i++)
        {
            int row = i / 4, col = i % 4;
            float x = row == 0 ? -306 + col * 204 : -204 + col * 204;
            bool claimed = i < idx, today = can && i == idx;
            var tile = UIKit.Panel("d" + i, win, TC, TC, new Vector2(x, -110 - row * 250), new Vector2(190, 230),
                claimed ? new Color32(0xBF, 0xF0, 0xD2, 255) : today ? new Color32(0xFF, 0xD9, 0x5A, 255) : new Color32(0xFF, 0xE9, 0xC4, 255), 30);
            UIKit.Label("n", tile.transform, Loc.T("day") + " " + (i + 1), 34, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, 84), new Vector2(186, 40));
            bool gem = Daily.Gems[i] > 0;
            var ic = UIKit.Icon("i", tile.transform, Icons.Get(gem ? "gem" : "coin"), new Vector2(0, 8), 104);
            if (claimed) ic.color = new Color(1, 1, 1, 0.45f);
            UIKit.Label("a", tile.transform, gem ? Daily.Gems[i].ToString() : Loc.Num(Daily.Coins(i)), 44, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -78), new Vector2(186, 50));
            if (claimed) UIKit.Icon("ok", tile.transform, UIKit.Check, new Vector2(0, 8), 84, UIKit.GreenDark);
            if (today) Tw.Run(0.5f, k => tile.transform.localScale = Vector3.one * (1f + Mathf.Sin(k * Mathf.PI) * 0.08f), null, 0.2f, null, tile);
        }
        RectTransform f;
        if (can)
        {
            UIKit.Button("claim", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-212, 56), new Vector2(400, 124), UIKit.Green, UIKit.GreenDark, 30, () => ClaimDaily(1), out f);
            UIKit.Label("t", f, Loc.T("claim"), 52, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(390, 60));
            UIKit.Button("claim2", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(212, 56), new Vector2(400, 124), UIKit.Blue, UIKit.BlueDark, 30, () => ClaimDaily(2), out f);
            UIKit.Icon("ad", f, UIKit.Play, new Vector2(-140, 0), 44);
            UIKit.Label("t", f, Loc.T("claim2"), 48, Color.white, TextAnchor.MiddleCenter, new Vector2(24, 2), new Vector2(300, 60));
        }
        else UIKit.Label("t", win, Loc.T("come_back"), 48, UIKit.Ink, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(800, 70)).rectTransform.anchoredPosition = new Vector2(0, -390);
    }

    public void ClaimDaily(int mult)
    {
        if (!Daily.Available) { Sfx.Error(); return; }
        if (mult > 1) { Ads.ShowRewarded("daily", () => DoClaimDaily(mult)); return; }
        DoClaimDaily(1);
    }

    void DoClaimDaily(int mult)
    {
        if (!Daily.Available) return;
        int i = Daily.Index;
        Save.D.dailyStreak = i + 1;
        Save.D.dailyDay = Daily.Today;
        Save.Dirty();
        Reward(Daily.Coins(i) * mult, Daily.Gems[i] * mult);
        dotT = 0;
        if (popupKind == "daily") Reopen(BuildDaily);
    }

    // ================================================================== 2x income (rewarded ad)
    public void OpenBoost()
    {
        var g = Game.I;
        var win = Open("income", Loc.T("income2"), 620);
        UIKit.Icon("c", win, Icons.Get("coin"), new Vector2(-110, 90), 200);
        var x2 = UIKit.Label("x2", win, "x2", 170, UIKit.Orange, TextAnchor.MiddleCenter, new Vector2(120, 96), new Vector2(300, 200));
        var ol = x2.gameObject.AddComponent<Outline>(); ol.effectColor = UIKit.OrangeDark; ol.effectDistance = new Vector2(5, -5);
        UIKit.Label("info", win, Loc.T("income2_info"), 38, new Color32(0x6A, 0x5A, 0x4A, 255), TextAnchor.MiddleCenter, new Vector2(0, -70), new Vector2(840, 60));
        RectTransform f;
        UIKit.Button("watch", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(520, 124), UIKit.Blue, UIKit.BlueDark, 30, () =>
        {
            Ads.ShowRewarded("income", () => { g.incomeBoostT = Balance.IncomeBoostSeconds; Sfx.Unlock(); Close(); Toast(Loc.T("income2") + "!"); });
        }, out f);
        UIKit.Icon("ad", f, UIKit.Play, new Vector2(-190, 0), 46);
        UIKit.Label("t", f, Loc.T("watch_ad"), 46, Color.white, TextAnchor.MiddleCenter, new Vector2(24, 2), new Vector2(400, 60));
    }
}
