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
        // the same on the coin pill: it opens the store at its coin packs
        UIKit.Button("plus", coinT.transform.parent, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(68, 68), UIKit.Green, UIKit.GreenDark, 34, () => OpenStore("coins"), out face);
        UIKit.Label("t", face, "+", 56, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 4), new Vector2(60, 60));
        BuildGoalsButton();
        BuildSeasonButton();
        BuildCardsButton();
        BuildDealsButton();
        BuildOfferChip();
        dotT = 0;
    }

    void TickExtra(Game g, float dt)
    {
        dotT -= dt;
        if (dotT <= 0)
        {
            dotT = 1f;
            wheelDot.gameObject.SetActive(Daily.FreeSpin);
            dailyDot.gameObject.SetActive(Daily.Available || Chests.Total > 0);
            TickBoosts();
            TickChests();
            TickGoals();
            TickTutorial();
        }
    }

    /// <summary>Pays coins and emeralds and celebrates; shownCoins / shownGems are for rewards that were already paid elsewhere.</summary>
    static void Reward(int coins, int gems, int shownCoins = 0, int shownGems = 0)
    {
        var g = Game.I;
        if (coins > 0) g.AddCoins(coins);
        if (gems > 0) g.AddGems(gems);
        coins += shownCoins; gems += shownGems;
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

    // ================================================================== rewards window: login calendar | chests
    int rewardTab;
    /// <summary>The calendar's days still to come, each in a light colour of its own.</summary>
    static readonly Color[] DayTint = { new Color32(0xFF, 0xE4, 0xB8, 255), new Color32(0xFF, 0xD6, 0xE8, 255), new Color32(0xD6, 0xF2, 0xFF, 255), new Color32(0xE4, 0xDA, 0xFF, 255), new Color32(0xD8, 0xF6, 0xD6, 255), new Color32(0xFF, 0xE0, 0xCC, 255), new Color32(0xFF, 0xF2, 0xB8, 255) };
    public void OpenDaily() { rewardTab = 0; BuildRewards(); }
    public void OpenChests() { rewardTab = 1; BuildRewards(); }

    static Sprite BoostIcon(Boost b) { return Icons.Get(b == Boost.Coins ? "coin" : b == Boost.Production ? "fac0" : "worker0"); }
    static string BoostName(Boost b) { return Loc.T("boost" + (int)b); }
    static string ChestName(ChestKind k) { return Loc.T("chest" + (int)k); }
    static string Minutes(float seconds) { return Mathf.RoundToInt(seconds / 60f) + " " + Loc.T("min_s"); }

    void BuildRewards()
    {
        chestFreeT = null;
        var win = Open("daily", Loc.T("rewards"), rewardTab == 0 ? 1120 : 1090);
        for (int t = 0; t < 2; t++)
        {
            int tab = t; bool on = t == rewardTab;
            RectTransform tf;
            UIKit.Button("tab" + t, win, TC, TC, new Vector2(-205 + t * 410, -96), new Vector2(390, 92), on ? UIKit.Orange : UIKit.Grey, on ? UIKit.OrangeDark : UIKit.GreyDark, 28, () => { rewardTab = tab; Reopen(BuildRewards); }, out tf);
            UIKit.Label("t", tf, Loc.T(t == 0 ? "daily" : "chests"), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(380, 60));
            if (t == 0 ? Daily.Available : Chests.Total > 0) UIKit.Icon("dot", tf, UIKit.Dot, new Vector2(176, 30), 26, new Color(1f, 0.22f, 0.28f));
        }
        if (rewardTab == 0) BuildDaily(win); else BuildChests(win);
    }

    void BuildDaily(RectTransform win)
    {
        bool can = Daily.Available;
        int idx = Daily.Index;
        if (!can && idx == 0 && Save.D.dailyStreak > 0) idx = 7;        // the whole week is done
        for (int i = 0; i < 7; i++)
        {
            int row = i / 4, col = i % 4;
            float x = row == 0 ? -306 + col * 204 : -204 + col * 204;
            bool claimed = i < idx, today = can && i == idx;
            var tile = UIKit.Panel("d" + i, win, TC, TC, new Vector2(x, -216 - row * 250), new Vector2(190, 230),
                claimed ? new Color32(0xBF, 0xF0, 0xD2, 255) : today ? new Color32(0xFF, 0xD9, 0x5A, 255) : DayTint[i % DayTint.Length], 30);
            UIKit.Label("n", tile.transform, Loc.T("day") + " " + (i + 1), 34, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, 84), new Vector2(186, 40));
            int kind = Daily.Kind(i), amount = Daily.Amount(i);
            Sprite sp = kind == 0 ? Icons.Get("coin") : kind == 1 ? Icons.Get("gem") : kind == 2 ? BoostIcon((Boost)amount) : Icons.Get("chest" + amount);
            string text = kind == 0 ? Loc.Num(amount) : kind == 1 ? amount.ToString() : kind == 2 ? Minutes(Boosts.Seconds((Boost)amount)) : Loc.T("chest_short" + amount);
            var ic = UIKit.Icon("i", tile.transform, sp, new Vector2(0, 8), kind == 3 ? 124 : 104);
            if (kind == 2) Badge2x(tile.transform, new Vector2(46, 44));
            if (claimed) ic.color = new Color(1, 1, 1, 0.45f);
            UIKit.Label("a", tile.transform, text, kind >= 2 ? 34 : 44, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -78), new Vector2(186, 50));
            if (claimed) UIKit.Icon("ok", tile.transform, UIKit.Check, new Vector2(0, 8), 84, UIKit.GreenDark);
            if (today) Tw.Run(0.5f, k => tile.transform.localScale = Vector3.one * (1f + Mathf.Sin(k * Mathf.PI) * 0.08f), null, 0.2f, null, tile);
        }
        Top(UIKit.Label("note", win, Loc.T("daily_note"), 30, Soil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(820, 40)).rectTransform, 0, -752);
        RectTransform f;
        if (can)
        {
            UIKit.Button("claim", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-212, 56), new Vector2(400, 124), UIKit.Green, UIKit.GreenDark, 30, () => ClaimDaily(1), out f);
            UIKit.Label("t", f, Loc.T("claim"), 52, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(390, 60));
            UIKit.Button("claim2", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(212, 56), new Vector2(400, 124), UIKit.Blue, UIKit.BlueDark, 30, () => ClaimDaily(2), out f);
            UIKit.Icon("ad", f, UIKit.Play, new Vector2(-140, 0), 44);
            UIKit.Label("t", f, Loc.T("claim2"), 48, Color.white, TextAnchor.MiddleCenter, new Vector2(24, 2), new Vector2(300, 60));
        }
        else Top(UIKit.Label("t", win, Loc.T("come_back"), 48, UIKit.Ink, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(800, 70)).rectTransform, 0, -870);
    }

    static void Badge2x(Transform parent, Vector2 pos)
    {
        var b = UIKit.Panel("x2", parent, MC, MC, pos, new Vector2(70, 40), UIKit.Pink, 20);
        UIKit.Label("t", b.transform, "x2", 30, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(70, 40));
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
        int kind = Daily.Kind(i), amount = Daily.Amount(i);
        Daily.Grant(i, mult);
        if (kind <= 1) Reward(0, 0, kind == 0 ? amount * mult : 0, kind == 1 ? amount * mult : 0);
        else
        {
            Cheer();
            Toast("+" + mult + "  " + (kind == 2 ? BoostName((Boost)amount) : ChestName((ChestKind)amount)));
        }
        dotT = 0;
        if (popupKind == "daily") { if (kind == 3) rewardTab = 1; Reopen(BuildRewards); }
    }

    // ================================================================== boosts
    readonly List<Text> boostTimers = new List<Text>();
    readonly List<Boost> boostTimerOf = new List<Boost>();

    public void OpenBoost() { BuildBoosts(); }

    void BuildBoosts()
    {
        boostTimers.Clear(); boostTimerOf.Clear();
        var win = Open("boosts", Loc.T("boosts"), 150 + 4 * 166);
        for (int i = 0; i < 3; i++)
        {
            Boost b = (Boost)i;
            int owned = Boosts.Owned(b);
            bool active = Boosts.Left(b) > 0f;
            string sub = active ? Loc.T("boost_left") + " " + Clock(Mathf.CeilToInt(Boosts.Left(b))) + (owned > 0 ? "   •   " + Loc.T("boost_owned") + " " + owned : "")
                : owned > 0 ? Loc.T("boost_owned") + " " + owned : Loc.T("boost_none");
            float y = -110 - i * 166;
            if (owned > 0)
                Row(win, y, BoostIcon(b), BoostName(b) + "  " + Minutes(Boosts.Seconds(b)), sub, null, Loc.T("use"), null, UIKit.Green, UIKit.GreenDark, true, () =>
                {
                    if (!Boosts.Use(b)) { Sfx.Error(); return; }
                    Sfx.Unlock(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 30);
                    if (popupKind == "boosts") Reopen(BuildBoosts);
                }, active ? (Color?)new Color32(0xBF, 0xF0, 0xD2, 255) : null);
            else Row(win, y, BoostIcon(b), BoostName(b) + "  " + Minutes(Boosts.Seconds(b)), sub, null, null, null, Color.white, Color.white, active, null, active ? (Color?)new Color32(0xBF, 0xF0, 0xD2, 255) : null);
            var row = win.GetChild(win.childCount - 1);
            Badge2x(row, new Vector2(-282, 42));
            if (active) { var st = row.Find("s"); if (st != null) { boostTimers.Add(st.GetComponent<Text>()); boostTimerOf.Add(b); } }
        }
        // a short coin boost for watching an ad
        Row(win, -110 - 3 * 166, Icons.Get("coin"), Loc.T("income2"), "+" + Minutes(Balance.IncomeBoostSeconds), null, Loc.T("watch"), null, UIKit.Blue, UIKit.BlueDark, true, () =>
            Ads.ShowRewarded("income", () => { Boosts.AddTime(Boost.Coins, Balance.IncomeBoostSeconds); Sfx.Unlock(); if (popupKind == "boosts") Reopen(BuildBoosts); }));
        Badge2x(win.GetChild(win.childCount - 1), new Vector2(-282, 42));
    }

    /// <summary>Once a second: the badge on the x2 button and the countdowns in the open window.</summary>
    void TickBoosts()
    {
        float left = 0f;
        for (int i = 0; i < 3; i++) left = Mathf.Max(left, Boosts.Left((Boost)i));
        bool on = left > 0f;
        if (incomeBadge.gameObject.activeSelf != on) incomeBadge.gameObject.SetActive(on);
        if (on) incomeT.text = Clock(Mathf.CeilToInt(left));
        if (popupKind != "boosts") return;
        for (int i = 0; i < boostTimers.Count; i++)
        {
            if (boostTimers[i] == null) continue;
            Boost b = boostTimerOf[i];
            if (Boosts.Left(b) <= 0f) { Reopen(BuildBoosts); return; }
            boostTimers[i].text = Loc.T("boost_left") + " " + Clock(Mathf.CeilToInt(Boosts.Left(b))) + (Boosts.Owned(b) > 0 ? "   •   " + Loc.T("boost_owned") + " " + Boosts.Owned(b) : "");
        }
    }
}
