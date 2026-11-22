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
    // A game-show wheel on a farm: a sky with clouds and turning light over a green hill, the wheel on a red stand,
    // sixteen slices with what each pays, light bulbs blinking on the gold rim and a pointer that flicks at every slice.
    public void OpenWheel() { wheelAngle = 0; BuildWheel(); }

    const float WheelY = 100f, WheelSize = 840f;
    static int[][] WheelSlices => Balance.WheelSlices;
    RectTransform wheelPtr; float ptrKick;

    /// <summary>The picture and the words of a slice.</summary>
    static Sprite SliceIcon(int[] s) { return s[0] == 0 ? Icons.Get("coin") : s[0] == 1 ? Icons.Get("gem") : s[0] == 2 ? UIKit.Bolt : s[0] == 3 ? Icons.Get("chest" + s[1]) : UIKit.Ticket; }
    static string SliceText(int[] s) { return s[0] == 0 ? Loc.Num(s[1] * Daily.CoinUnit) : s[0] == 1 ? s[1].ToString() : s[0] == 2 ? BoostName((Boost)s[1]) : s[0] == 3 ? Loc.T("chest_short" + s[1]) : "+" + s[1]; }

    void BuildWheel()
    {
        float w = 940, h = 1500, top = h * 0.5f, bot = -h * 0.5f;
        Color gold = new Color32(0xFF, 0xD2, 0x3A, 255), goldDark = new Color32(0xB8, 0x72, 0x0C, 255), red = new Color32(0xE8, 0x2E, 0x46, 255), redDark = new Color32(0x9A, 0x12, 0x2A, 255);
        RectTransform scene;
        var win = OpenShow("wheel", w, h, new Color32(0x9C, 0xE2, 0xFF, 255), new Color32(0x3C, 0xA6, 0xF2, 255), new Color32(0xFF, 0xC2, 0x22, 255), out scene);
        // the sky: turning light behind the wheel, clouds, twinkles; a green hill at the foot
        Rays(scene, new Vector2(0, WheelY), 18, 1000f, new Color(1f, 1f, 1f, 0.2f), 8f);
        Cloud(scene, new Vector2(-330, 600), 170); Cloud(scene, new Vector2(340, 520), 140, 0.75f); Cloud(scene, new Vector2(-380, -150), 120, 0.6f);
        Sparkles(scene, new Vector2(0, WheelY), new Vector2(880, 900), 12, new Color(1f, 1f, 0.85f, 0.9f));
        var hill2 = UIKit.Icon("hill2", scene, UIKit.Dot, new Vector2(260, bot + 40), 10, new Color32(0x3E, 0xB0, 0x3C, 255)); hill2.preserveAspect = false; hill2.rectTransform.sizeDelta = new Vector2(1100, 560);
        var hill = UIKit.Icon("hill", scene, UIKit.Dot, new Vector2(-180, bot - 10), 10, new Color32(0x5C, 0xCC, 0x48, 255)); hill.preserveAspect = false; hill.rectTransform.sizeDelta = new Vector2(1300, 600);
        // the stand: a gold pole and a red stage with a row of lights
        float sy = WheelY - WheelSize * 0.5f - 50f;
        UIKit.Panel("pole", win, MC, MC, new Vector2(0, sy + 80), new Vector2(90, 200), goldDark, 20);
        UIKit.Panel("pole2", win, MC, MC, new Vector2(-8, sy + 80), new Vector2(50, 200), gold, 16);
        UIKit.Panel("standLip", win, MC, MC, new Vector2(0, sy - 10), new Vector2(600, 120), redDark, 40);
        UIKit.Panel("standRim", win, MC, MC, new Vector2(0, sy), new Vector2(600, 112), gold, 40);
        UIKit.Panel("stand", win, MC, MC, new Vector2(0, sy), new Vector2(570, 84), red, 32);
        for (int i = 0; i < 9; i++)
        {
            var b = UIKit.Icon("light", win, UIKit.Dot, new Vector2(-240 + i * 60, sy), 26, Color.white).rectTransform;
            int k = i; var img = b.GetComponent<Image>();
            Loop(b, t => img.color = ((int)(t * 3f) + k) % 2 == 0 ? new Color(1f, 0.97f, 0.75f) : new Color(1f, 0.62f, 0.2f));
        }
        // the wheel, with what every slice pays and the bulbs on its rim
        var wheel = UIKit.Icon("wheel", win, UIKit.WheelSp, new Vector2(0, WheelY), WheelSize);
        wheelRt = wheel.rectTransform;
        wheelRt.localRotation = Quaternion.Euler(0, 0, wheelAngle);
        float R = WheelSize * 0.5f, step = 360f / UIKit.WheelSlices;
        for (int i = 0; i < WheelSlices.Length; i++)
        {
            int[] sl = WheelSlices[i];
            var holder = UIKit.Rect("s" + i, wheelRt, MC, MC, Vector2.zero, new Vector2(10, 10));
            holder.localRotation = Quaternion.Euler(0, 0, -i * step);         // its "up" points out of the wheel
            if (i == 0) UIKit.Icon("glow", holder, UIKit.Star, new Vector2(0, R * 0.71f), 108, new Color(1f, 0.95f, 0.5f, 0.9f));
            UIKit.Icon("i", holder, SliceIcon(sl), new Vector2(0, R * 0.71f), sl[0] == 3 ? 84 : 72, sl[0] == 2 ? (Color?)UIKit.Orange : null);
            // the words run along the slice, from the middle out (clear of the picture)
            var t = UIKit.Label("t", holder, SliceText(sl), sl[0] >= 2 ? 32 : 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0, R * 0.4f), new Vector2(170, 54));
            t.rectTransform.localRotation = Quaternion.Euler(0, 0, 90f);
            Fit(t, 150f);
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.18f, 0.06f, 0.12f, 0.85f); ol.effectDistance = new Vector2(3, -3);
        }
        for (int i = 0; i < UIKit.WheelSlices * 2; i++)
        {
            float a = (i * step * 0.5f + step * 0.25f) * Mathf.Deg2Rad;
            Vector2 at = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * R * (1f + UIKit.WheelRim) * 0.5f;
            UIKit.Icon("halo", wheelRt, UIKit.Dot, at, 34, new Color(1f, 0.95f, 0.6f, 0.35f));
            var bulb = UIKit.Icon("bulb", wheelRt, UIKit.Dot, at, 20, Color.white);
            int k = i;
            Loop(bulb, tt => bulb.color = ((int)(tt * (spinning ? 9f : 2.5f)) + k) % 2 == 0 ? Color.white : new Color(1f, 0.7f, 0.15f));
        }
        // the hub
        UIKit.Icon("hub0", win, UIKit.Dot, new Vector2(0, WheelY - 6), 178, new Color(0.3f, 0.12f, 0.02f, 0.35f));
        UIKit.Icon("hub", win, UIKit.Dot, new Vector2(0, WheelY), 172, gold);
        UIKit.Icon("hub2", win, UIKit.Dot, new Vector2(0, WheelY), 140, goldDark);
        UIKit.Icon("hub3", win, UIKit.Dot, new Vector2(0, WheelY), 128, red);
        var hs = UIKit.Icon("hubStar", win, UIKit.Star, new Vector2(0, WheelY + 2), 84, Color.white).rectTransform;
        Loop(hs, t => hs.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 4f)));
        var gl = UIKit.Icon("hubGloss", win, UIKit.Dot, new Vector2(-18, WheelY + 26), 10, new Color(1, 1, 1, 0.3f)); gl.preserveAspect = false; gl.rectTransform.sizeDelta = new Vector2(70, 34); gl.rectTransform.localRotation = Quaternion.Euler(0, 0, 24f);
        // the pointer at the top: it flicks as every slice goes by
        wheelPtr = UIKit.Rect("ptr", win, MC, new Vector2(0.5f, 1f), new Vector2(0, WheelY + R + 46), new Vector2(120, 150));
        UIKit.Icon("p0", wheelPtr, UIKit.Pointer, new Vector2(0, -24), 132, goldDark);
        UIKit.Icon("p1", wheelPtr, UIKit.Pointer, new Vector2(0, -18), 118, gold);
        UIKit.Icon("p2", wheelPtr, UIKit.Pointer, new Vector2(0, -14), 84, red);
        UIKit.Icon("knob", wheelPtr, UIKit.Dot, new Vector2(0, 40), 54, goldDark);
        UIKit.Icon("knob2", wheelPtr, UIKit.Dot, new Vector2(0, 42), 40, gold);
        ptrKick = 0f;
        var ptr = wheelPtr;
        Loop(ptr, t => { ptrKick = Mathf.Max(0f, ptrKick - Game.RealDt * 7f); ptr.localRotation = Quaternion.Euler(0, 0, 24f * ptrKick); });
        // the name, with a star on each side
        ShowTitle(win, Loc.T("wheel"), top);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            var st = Floater(win, UIKit.Star, new Vector2(sx * 380, top - 40), 96, sx * 14f);
            st.GetComponent<Image>().color = gold;
        }
        // spin free once a day, or for an ad (a few times a day)
        bool free = Daily.FreeSpin;
        int left = Daily.AdSpinsLeft;
        float by = bot + 120;
        RectTransform f;
        if (free) Pill("spin", win, new Vector2(-218, by), new Vector2(400, 140), Upper(Loc.T("spin")), () => SpinWheel(false));
        else
        {
            UIKit.Button("spin", win, MC, MC, new Vector2(-218, by), new Vector2(400, 140), UIKit.Grey, UIKit.GreyDark, 70, () => SpinWheel(false), out f);
            UIKit.Label("t", f, Loc.T("spin_tomorrow"), 36, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(380, 60));
        }
        if (left > 0)
        {
            var ad = Pill("spinad", win, new Vector2(218, by), new Vector2(400, 140), "   " + Upper(Loc.T("spin")) + " " + left + "/" + Daily.MaxAdSpins, () => SpinWheel(true), true);
            UIKit.Icon("ad", ad.transform.Find("face"), UIKit.Play, new Vector2(-142, 2), 48);
        }
        else
        {
            UIKit.Button("spinad", win, MC, MC, new Vector2(218, by), new Vector2(400, 140), UIKit.Grey, UIKit.GreyDark, 70, () => SpinWheel(true), out f);
            UIKit.Icon("ad", f, UIKit.Play, new Vector2(-142, 0), 44);
            UIKit.Label("t", f, Loc.T("spin") + "  0/" + Daily.MaxAdSpins, 40, Color.white, TextAnchor.MiddleCenter, new Vector2(24, 2), new Vector2(320, 60));
        }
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
        foreach (var sl in WheelSlices) total += sl[2];
        int roll = UnityEngine.Random.Range(0, total);
        for (int i = 0; i < WheelSlices.Length; i++) { roll -= WheelSlices[i][2]; if (roll < 0) { idx = i; break; } }
        int[] won = WheelSlices[idx];
        spinning = true;
        // if the window is closed mid-spin the prize is still paid out (see Close)
        pendingGrant = () => WheelPrize(won);
        float step = 360f / UIKit.WheelSlices;
        float from = wheelAngle % 360f, to = 360f * 6 + idx * step + UnityEngine.Random.Range(-step * 0.35f, step * 0.35f);
        int lastTick = -1;
        var wrt = wheelRt;
        Tw.Run(4.6f, k =>
        {
            wheelAngle = Mathf.Lerp(from, to, k);
            wrt.localRotation = Quaternion.Euler(0, 0, wheelAngle);
            int tick = Mathf.FloorToInt((wheelAngle + step * 0.5f) / step);
            if (tick != lastTick) { lastTick = tick; Sfx.Tap(); ptrKick = 1f; }
        }, () =>
        {
            spinning = false;
            // the slice that won swells, stars burst from the pointer and its prize rains down
            var hold = wrt.Find("s" + idx);
            if (hold != null) { var hr = (RectTransform)hold; Tw.Run(0.9f, q => { if (hr != null) hr.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(q * Mathf.PI * 3f) * (1f - q)); }, null, 0, null, hr); }
            if (wheelPtr != null) { var wp = (RectTransform)wheelPtr.parent; StarBurst(wp, wheelPtr.anchoredPosition, 14); Rain(wp, SliceIcon(won), 16, 800f, 600f, 1300f); }
            var p = pendingGrant; pendingGrant = null;
            if (p != null) p();
            Tw.After(1.6f, () => { if (popupKind == "wheel" && !spinning) Reopen(BuildWheel); }, this);
        }, 0, Tw.OutCubic, wrt);
    }

    /// <summary>Pays out a slice of the wheel.</summary>
    void WheelPrize(int[] s)
    {
        int kind = s[0], amount = s[1];
        if (kind == 0) { Reward(amount * Daily.CoinUnit, 0); return; }
        if (kind == 1) { Reward(0, amount); return; }
        if (kind == 2) Boosts.Give((Boost)amount, 1);
        else if (kind == 3) Chests.Give((ChestKind)amount, 1);
        else Cards.GiveTickets(amount);
        Cheer();
        Toast("+" + (kind == 2 ? BoostName((Boost)amount) : kind == 3 ? ChestName((ChestKind)amount) : amount + " " + Loc.T("ticket_word")));
    }

    // ================================================================== rewards window: login calendar | chests
    int rewardTab;
    public void OpenDaily() { rewardTab = 0; BuildRewards(); }
    public void OpenChests() { rewardTab = 1; BuildRewards(); }

    static Sprite BoostIcon(Boost b) { return Icons.Get(b == Boost.Coins ? "coin" : b == Boost.Production ? "fac0" : "worker0"); }
    static string BoostName(Boost b) { return Loc.T("boost" + (int)b); }
    static string ChestName(ChestKind k) { return Loc.T("chest" + (int)k); }
    static string Minutes(float seconds) { return Mathf.RoundToInt(seconds / 60f) + " " + Loc.T("min_s"); }

    void BuildRewards()
    {
        chestFreeT = null;
        float h = rewardTab == 0 ? 1150 : 1090;
        var win = Open("daily", null, h);
        RewardsSign(win, h);
        for (int t = 0; t < 2; t++)
        {
            int tab = t; bool on = t == rewardTab;
            RectTransform tf;
            UIKit.Button("tab" + t, win, TC, TC, new Vector2(-205 + t * 410, -96), new Vector2(390, 92), on ? UIKit.Orange : (Color)new Color32(0x70, 0x7C, 0xE8, 255), on ? UIKit.OrangeDark : (Color)new Color32(0x48, 0x50, 0xB4, 255), 30, () => { rewardTab = tab; Reopen(BuildRewards); }, out tf);
            Chunky("t", tf, Loc.T(t == 0 ? "daily" : "chests"), 40, Color.white, on ? (Color)new Color32(0xB0, 0x4E, 0x08, 255) : new Color32(0x30, 0x34, 0x86, 255), new Vector2(0, 2), new Vector2(380, 60));
            if (t == 0 ? Daily.Available : Chests.Total > 0) UIKit.Icon("dot", tf, UIKit.Dot, new Vector2(176, 30), 26, new Color(1f, 0.22f, 0.28f));
        }
        if (rewardTab == 0) BuildDaily(win, h); else BuildChests(win);
    }

    // ---- the rewards window: a wooden sign with stars over it, vines with flowers down the sides, bright day cards
    static readonly Color Bark = new Color32(0x5E, 0x32, 0x14, 255);

    /// <summary>A few leaves and a flower (sx, sy: which way they lean, ±1).</summary>
    static void Vine(Transform parent, Vector2 at, float sx, float sy)
    {
        for (int k = 0; k < 3; k++)
        {
            var lf = UIKit.Icon("leaf", parent, UIKit.Dot, at + new Vector2(-sx * k * 18f, -sy * (14f - k * 16f)), 10, k == 1 ? LeafDark : Leaf);
            lf.preserveAspect = false; lf.rectTransform.sizeDelta = new Vector2(40, 22); lf.rectTransform.localRotation = Quaternion.Euler(0, 0, sx * sy * (30f + k * 35f));
        }
        UIKit.Icon("petals", parent, UIKit.Dot, at + new Vector2(sx * 4f, sy * 6f), 26, new Color32(0xFF, 0x9C, 0xC8, 255));
        UIKit.Icon("bud", parent, UIKit.Dot, at + new Vector2(sx * 4f, sy * 6f), 11, new Color32(0xFF, 0xF0, 0x9A, 255));
    }

    /// <summary>The rewards window's name on a wooden sign over its top edge: three gold stars above it, a star at each end,
    /// vines with flowers from its ends down the window's sides.</summary>
    void RewardsSign(RectTransform win, float h)
    {
        Color gold = new Color32(0xFF, 0xD2, 0x3A, 255);
        // the vines, hanging down both sides of the window
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int k = 0; k < 5; k++) Vine(win, new Vector2(sx * (446 - (k % 2) * 8), h * 0.5f - 150 - k * 82), sx, k % 2 == 0 ? 1 : -1);
            var stem = UIKit.Panel("stem", win, MC, MC, new Vector2(sx * 448, h * 0.5f - 310), new Vector2(8, 360), LeafDark, 4);
            stem.transform.SetSiblingIndex(4);
        }
        var sign = UIKit.Rect("sign", win, TC, MC, new Vector2(0, 40), new Vector2(620, 124));
        UIKit.Panel("lip", sign, MC, MC, new Vector2(0, -8), new Vector2(600, 118), new Color32(0x4E, 0x28, 0x0E, 255), 34);
        UIKit.Panel("face", sign, MC, MC, Vector2.zero, new Vector2(600, 114), new Color32(0x8E, 0x50, 0x22, 255), 34);
        UIKit.Panel("inner", sign, MC, MC, new Vector2(0, -2), new Vector2(560, 84), new Color32(0xA4, 0x60, 0x2C, 255), 26);
        UIKit.Panel("grain", sign, MC, MC, new Vector2(-40, 36), new Vector2(440, 6), new Color(1f, 0.85f, 0.6f, 0.3f), 3);
        Fit(Chunky("t", sign, Loc.T("daily_rewards"), 58, new Color32(0xFF, 0xF6, 0xDC, 255), new Color32(0x4E, 0x28, 0x0E, 255), new Vector2(0, 2), new Vector2(600, 90), new Color32(0xFF, 0xDC, 0x8A, 255)), 520f);
        Vine(sign, new Vector2(-290, -44), -1, -1); Vine(sign, new Vector2(290, -44), 1, -1); Vine(sign, new Vector2(-250, -56), 1, -1); Vine(sign, new Vector2(250, -56), -1, -1);
        for (int i = -1; i <= 1; i++)
        {
            var st = UIKit.Icon("star", sign, UIKit.Star, new Vector2(i * 74, 80 - Mathf.Abs(i) * 12), i == 0 ? 96 : 72, gold).rectTransform;
            float ph = i;
            Loop(st, t => st.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(t * 3f + ph)));
        }
        for (int sx = -1; sx <= 1; sx += 2) UIKit.Icon("endStar", sign, UIKit.Star, new Vector2(sx * 300, 44), 66, gold);
        Sparkles(sign, new Vector2(0, 60), new Vector2(700, 160), 5, Color.white);
    }

    /// <summary>The colour of each day's card, top and bottom (the seventh, the big prize, is red).</summary>
    static readonly Color32[][] DayColors =
    {
        new[] { new Color32(0x7C, 0xE0, 0x6A, 255), new Color32(0x2E, 0xA8, 0x46, 255) },
        new[] { new Color32(0x5C, 0xB8, 0xFF, 255), new Color32(0x1E, 0x6C, 0xD8, 255) },
        new[] { new Color32(0x66, 0xE6, 0xFF, 255), new Color32(0xD0, 0x6C, 0xF0, 255) },
        new[] { new Color32(0xFF, 0xE0, 0x6A, 255), new Color32(0xFF, 0x96, 0x1E, 255) },
        new[] { new Color32(0xFF, 0x9C, 0xD0, 255), new Color32(0xF0, 0x4C, 0x9A, 255) },
        new[] { new Color32(0x4C, 0xD6, 0xB4, 255), new Color32(0x16, 0x96, 0x86, 255) },
        new[] { new Color32(0xE8, 0x44, 0x52, 255), new Color32(0x9A, 0x16, 0x2C, 255) },
    };

    /// <summary>What a day of the calendar gives, in words ("+50 Altın", "Tahta Sandık").</summary>
    static string DayWords(int kind, int amount)
    {
        string Cap(string w) => w.Length > 0 ? char.ToUpper(w[0], Loc.Culture) + w.Substring(1) : w;
        return kind == 0 ? "+" + Loc.Num(amount) + " " + Cap(Loc.T("coins_word")) : kind == 1 ? "+" + amount + " " + Cap(Loc.T("gems_word")) : kind == 2 ? BoostName((Boost)amount) : ChestName((ChestKind)amount);
    }

    /// <summary>The login calendar: seven bright cards in a gold rim, each with its day on a wooden tag over its top, its
    /// prize among twinkles and what it is in white at its foot; collected ones get a big green tick, today's glows and beats.
    /// The seventh, the big prize, is a tall red card with its chest.</summary>
    void BuildDaily(RectTransform win, float h)
    {
        bool can = Daily.Available;
        int idx = Daily.Index;
        if (!can && idx == 0 && Save.D.dailyStreak > 0) idx = 7;        // the whole week is done
        Color rimGold = new Color32(0xFF, 0xC8, 0x3A, 255), rimDark = new Color32(0xB8, 0x6E, 0x10, 255);
        for (int i = 0; i < 7; i++)
        {
            bool big = i == 6, claimed = i < idx, today = can && i == idx;
            Vector2 size = big ? new Vector2(250, 340) : new Vector2(190, 250);
            float x = i < 4 ? -306 + i * 204 : i == 4 ? -168 : i == 5 ? 36 : 276;
            float y = i < 4 ? -350 : -640 - (big ? 45 : 0);
            var card = UIKit.Rect("d" + i, win, TC, MC, new Vector2(x, y), size);
            if (today)
            {
                var halo = UIKit.Panel("halo", card, MC, MC, Vector2.zero, size + new Vector2(34, 34), new Color(1f, 0.9f, 0.3f, 0.7f), 34);
                Loop(halo, t => halo.color = new Color(1f, 0.9f, 0.3f, 0.4f + 0.35f * Mathf.Sin(t * 5f)));
            }
            Color32[] cc = DayColors[i];
            UIKit.Panel("lip", card, MC, MC, new Vector2(0, -8), size, rimDark, 26);
            UIKit.Panel("rim", card, MC, MC, Vector2.zero, size, rimGold, 26);
            UIKit.Panel("body", card, MC, MC, Vector2.zero, size - new Vector2(16, 16), cc[1], 20);
            var top = UIKit.Panel("top", card, MC, MC, new Vector2(0, size.y * 0.16f), new Vector2(size.x - 16, size.y * 0.68f - 8), cc[0], 20);
            top.sprite = UIKit.Grad; top.type = Image.Type.Simple;      // (the top colour fades into the bottom one)
            var sheen = UIKit.Panel("sheen", card, MC, MC, new Vector2(0, size.y * 0.5f - 40), new Vector2(size.x - 30, 50), new Color(1, 1, 1, 0.22f), 18);
            sheen.sprite = UIKit.Grad; sheen.type = Image.Type.Simple;
            int kind = Daily.Kind(i), amount = Daily.Amount(i);
            Sprite sp = kind == 0 ? Icons.Get("big_coins") ?? Icons.Get("coin") : kind == 1 ? Icons.Get("big_gems") ?? Icons.Get("gem") : kind == 2 ? BoostIcon((Boost)amount) : Icons.Get("chest" + amount);
            Vector2 iat = new Vector2(0, big ? 20 : 12);
            UIKit.Icon("glow", card, UIKit.Dot, iat, big ? 200 : 130, new Color(1f, 1f, 0.9f, 0.1f));
            var ic = UIKit.Icon("i", card, sp, iat, big ? 210 : kind == 3 ? 130 : 124);
            if (big && !claimed) { var icr = ic.rectTransform; Loop(icr, t => { icr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2.2f) * 5f); icr.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 3.1f)); }); }
            Sparkles(card, iat, new Vector2(size.x - 40, size.y * 0.55f), big ? 6 : 3, Color.white);
            if (kind == 2) Badge2x(card, new Vector2(size.x * 0.5f - 46, size.y * 0.5f - 52));
            string words = big ? Upper(Loc.T("day") + " 7 - " + Loc.T("daily_big")) : DayWords(kind, amount);
            Fit(Chunky("a", card, words, big ? 26 : 30, Color.white, Shade(cc[1], 0.45f), new Vector2(0, -size.y * 0.5f + 34), new Vector2(size.x - 16, 44)), size.x - 26);
            if (claimed)
            {
                var ok = UIKit.Icon("okShadow", card, UIKit.Check, iat + new Vector2(4, -6), 110, new Color(0.05f, 0.3f, 0.05f, 0.45f));
                UIKit.Icon("ok", card, UIKit.Check, iat, 110, new Color32(0x4C, 0xE0, 0x3C, 255));
            }
            // the day, on a wooden tag over the card's top
            var tag = UIKit.Panel("tag", card, MC, MC, new Vector2(0, size.y * 0.5f + 4), new Vector2(136, 50), new Color32(0x4E, 0x28, 0x0E, 255), 16).transform;
            UIKit.Panel("face", tag, MC, MC, new Vector2(0, 3), new Vector2(136, 44), new Color32(0x9A, 0x58, 0x26, 255), 14);
            Fit(Chunky("t", tag, Loc.T("day") + " " + (i + 1), 30, Color.white, new Color32(0x4E, 0x28, 0x0E, 255), new Vector2(0, 3), new Vector2(136, 44)), 120f);
            if (today) Loop(card, t => card.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 5f)));
        }
        Top(UIKit.Label("note", win, Loc.T("daily_note"), 30, Bark, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(820, 40)).rectTransform, 0, -h + 230);
        RectTransform f;
        if (can)
        {
            UIKit.Button("claim", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-212, 56), new Vector2(400, 128), new Color32(0x4C, 0xD0, 0x30, 255), new Color32(0x1E, 0x84, 0x1A, 255), 40, () => ClaimDaily(1), out f);
            Chunky("t", f, Upper(Loc.T("claim")), 58, Color.white, new Color32(0x1A, 0x6A, 0x14, 255), new Vector2(0, 2), new Vector2(390, 80));
            UIKit.Button("claim2", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(212, 56), new Vector2(400, 128), new Color32(0x2E, 0x9C, 0xFF, 255), new Color32(0x14, 0x5C, 0xC0, 255), 40, () => ClaimDaily(2), out f);
            // a little film clapper: a white board with a play mark
            UIKit.Panel("clap", f, MC, MC, new Vector2(-128, 0), new Vector2(66, 54), Color.white, 10);
            UIKit.Panel("clapTop", f, MC, MC, new Vector2(-128, 32), new Vector2(66, 14), new Color32(0x1E, 0x2A, 0x5A, 255), 4).rectTransform.localRotation = Quaternion.Euler(0, 0, 8f);
            UIKit.Icon("play", f, UIKit.Play, new Vector2(-126, -2), 34, new Color32(0x2E, 0x9C, 0xFF, 255));
            Fit(Chunky("t", f, Loc.T("claim2") + "!", 46, Color.white, new Color32(0x0E, 0x40, 0x8A, 255), new Vector2(40, 2), new Vector2(300, 70)), 280f);
            UIKit.Icon("spark", win, UIKit.Star, new Vector2(400, -h * 0.5f + 196), 56, new Color32(0xFF, 0xE8, 0x6A, 255));
        }
        else Top(Chunky("t", win, Loc.T("come_back"), 56, Color.white, Bark, Vector2.zero, new Vector2(800, 80)).rectTransform, 0, -h + 120);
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
