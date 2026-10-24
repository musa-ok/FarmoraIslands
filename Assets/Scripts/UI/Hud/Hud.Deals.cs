using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The special offers' windows (the rules are in Deals): the harvest offer, the harvest ladder, the farm king's board,
/// one plus six, the two endless chains, "no ads + offline", the piggy bank and the unicorn; the "offers" button on the
/// left that lists them all; and the pop-ups at a quiet moment: all the offers one after the other when the game opens,
/// then one at random every few minutes, and the piggy bank on a clock of its own. They share the showy look of Hud.Show. The offers that
/// run out carry a red countdown that says how pressing it is (only today / last hours / last minutes), always true to
/// the time really left.
/// </summary>
public partial class Hud
{
    RectTransform dealsDot, noAdsBtn;
    Text dealTimerT;
    bool dealFromHub, kingBusy;
    readonly List<string> dealChain = new List<string>();
    float dealStartT, dealRandomT, dealPiggyT;
    bool dealStartDone;
    string dealLast;
    static readonly Color Gilt = new Color32(0xFF, 0xC8, 0x3A, 255), GiltDark = new Color32(0xC2, 0x76, 0x00, 255), Plum = new Color32(0x1E, 0x0A, 0x45, 255);

    // ================================================================== on the screen
    void BuildDealsButton()
    {
        RectTransform face;
        UIKit.Button("deals", main, TL, TL, new Vector2(26, -1414), new Vector2(98, 98), new Color32(0xFF, 0x5F, 0xB0, 255), new Color32(0xC8, 0x2E, 0x7A, 255), 24, OpenDealsHub, out face);
        UIKit.Icon("i", face, Icons.Get("gift"), Vector2.zero, 84);
        dealsDot = UIKit.Icon("dot", face, UIKit.Dot, new Vector2(42, 40), 30, new Color(1f, 0.22f, 0.28f)).rectTransform;
        // top right (beside the carried items' list), while "no ads + offline" is not owned: the word ADS crossed out in red, opening that offer
        noAdsBtn = (RectTransform)UIKit.Button("noads", main, TR, TR, new Vector2(-205, -30), new Vector2(100, 100), Color.white, new Color32(0xB8, 0x18, 0x30, 255), 50, () => { dealChain.Clear(); dealFromHub = false; OpenDeal("noads"); }, out face).transform;
        Chunky("ads", face, "ADS", 32, new Color32(0x3A, 0x2A, 0x5A, 255), Color.white, new Vector2(0, 2), new Vector2(92, 46));
        UIKit.Icon("ring", face, UIKit.RingSp, Vector2.zero, 94, new Color32(0xF0, 0x2E, 0x46, 255));
        var slash = UIKit.Panel("slash", face, MC, MC, Vector2.zero, new Vector2(88, 10), new Color32(0xF0, 0x2E, 0x46, 255), 5).rectTransform;
        slash.localRotation = Quaternion.Euler(0, 0, -45f);
        noAdsBtn.gameObject.SetActive(Deals.NoAdsOn);
    }

    /// <summary>Once a second: the dot on the button, the countdown of an open offer, and whether the offers should come up now.</summary>
    void TickDeals()
    {
        if (noAdsBtn != null && noAdsBtn.gameObject.activeSelf != Deals.NoAdsOn) noAdsBtn.gameObject.SetActive(Deals.NoAdsOn);
        if (dealsDot != null) dealsDot.gameObject.SetActive(Deals.HarvestOn || Deals.LadderFreeNow || Deals.KingFree || (Deals.One6Bought && Deals.One6Claimed < 6));
        if (dealTimerT != null && popup != null)
        {
            int left = popupKind == "deal_harvest" ? Deals.HarvestSeconds : popupKind == "ladder" ? Deals.LadderSeconds : popupKind == "king" ? Deals.KingSeconds : popupKind == "endless0" ? Deals.End0Seconds : -1;
            if (left >= 0) dealTimerT.text = UrgentText(left);
        }
        var g = Game.I;
        // soon after the game opens all the offers that are on come up one after the other; after that one at random every
        // few minutes, and the piggy bank (while it can be opened) on a clock of its own
        bool calm = g.state == Game.State.Playing && !PopupOpen && !AdShowing && !g.rig.Peeking && Offline.PendingCoins <= 0 && !Tutorial.Guided;
        bool hush = Deals.Quiet(1f);
        if (g.state != Game.State.Playing || Tutorial.Guided) return;
        dealStartT += 1f;
        if (!dealStartDone) { if (calm && !hush && dealStartT >= Balance.DealChainFirst) StartDealChain(); return; }
        dealRandomT += 1f;
        if (Deals.PiggyOn) dealPiggyT += 1f;
        if (!calm || hush) return;
        if (dealPiggyT >= Balance.DealPiggyEvery)
        {
            dealPiggyT = 0f; dealRandomT = Mathf.Min(dealRandomT, Balance.DealRandomEvery - 60f);       // (never two pop-ups in a row)
            dealChain.Clear(); dealFromHub = false; OpenDeal("piggy");
        }
        else if (dealRandomT >= Balance.DealRandomEvery)
        {
            dealRandomT = 0f; dealPiggyT = Mathf.Min(dealPiggyT, Balance.DealPiggyEvery - 60f);
            var pool = Deals.RandomPool();
            if (pool.Count > 1) pool.Remove(dealLast);
            if (pool.Count == 0) return;
            dealChain.Clear(); dealFromHub = false; OpenDeal(pool[UnityEngine.Random.Range(0, pool.Count)]);
        }
    }

    /// <summary>Puts up the first of the offers that are on; closing it brings the next.</summary>
    public void StartDealChain()
    {
        dealStartDone = true; dealRandomT = 0f; dealPiggyT = 0f;
        dealChain.Clear(); dealChain.AddRange(Deals.Active());
        if (dealChain.Count == 0) return;
        dealFromHub = false;
        string first = dealChain[0]; dealChain.RemoveAt(0);
        OpenDeal(first);
    }
    /// <summary>For the test bot: how many offers are still to come in the chain.</summary>
    public int DealChainLeft => dealChain.Count;
    /// <summary>For the test bot: moves the offers' clocks on, as if that many seconds had been played.</summary>
    public void DealClock(float seconds) { dealStartT += seconds; dealRandomT += seconds; if (Deals.PiggyOn) dealPiggyT += seconds; }
    /// <summary>For the store screenshots: the offers do not come up by themselves.</summary>
    public void HoldDeals() { dealStartDone = true; dealRandomT = dealPiggyT = -1e9f; dealChain.Clear(); }

    static string DayClock(int s) { return s >= 86400 ? (s / 86400) + Loc.T("day_short") + " " + LongClock(s % 86400) : LongClock(s); }

    /// <summary>The countdown of an offer that runs out, with a word on how pressing it is.</summary>
    static string UrgentText(int seconds)
    {
        string key = seconds <= 3600 ? "deal_urgent3" : seconds <= 6 * 3600 ? "deal_urgent2" : "deal_urgent1";
        return string.Format(Loc.T(key), DayClock(seconds));
    }

    /// <summary>A red, gently beating pill with that countdown (it takes the place of the plain one).</summary>
    static Text UrgentNote(Transform win, Vector2 pos, Vector2 size, int seconds, int textSize)
    {
        var r = UIKit.Rect("left", win, MC, MC, pos, size);
        UIKit.Panel("lip", r, MC, MC, new Vector2(0, -6), size, new Color32(0x8A, 0x0E, 0x22, 255), size.y * 0.5f);
        UIKit.Panel("face", r, MC, MC, Vector2.zero, size, new Color32(0xF0, 0x2E, 0x46, 255), size.y * 0.5f);
        var sh = UIKit.Panel("shine", r, MC, MC, new Vector2(0, size.y * 0.2f), new Vector2(size.x - 30, size.y * 0.36f), new Color(1, 1, 1, 0.22f), size.y * 0.18f); sh.sprite = UIKit.Grad; sh.type = Image.Type.Simple;
        UIKit.Icon("clock", r, UIKit.Clock, new Vector2(-size.x * 0.5f + size.y * 0.55f, 0), size.y * 0.7f, Color.white);
        var t = Chunky("t", r, UrgentText(seconds), textSize, Color.white, new Color32(0x7A, 0x08, 0x1C, 255), new Vector2(size.y * 0.3f, 2), size);
        Fit(t, size.x - size.y * 1.4f);
        Loop(r, k => r.localScale = Vector3.one * (1f + (seconds <= 3600 ? 0.06f : 0.03f) * Mathf.Sin(k * (seconds <= 3600 ? 7f : 4f))));
        return t;
    }

    public void OpenDeal(string kind)
    {
        dealTimerT = null; dealLast = kind;
        switch (kind)
        {
            case "harvest": Deals.StartHarvest(); BuildHarvestDeal(); break;
            case "ladder": BuildLadder(); break;
            case "king": kingBusy = false; BuildKing(); break;
            case "one6": BuildOne6(); break;
            case "noads": Deals.ShownNoAds(); BuildNoAdsDeal(); break;
            case "piggy": Deals.ShownPiggy(); BuildPiggyDeal(); break;
            case "unicorn": BuildUnicornDeal(); break;
            case "endless1": BuildEndless(1); break;
            default: BuildEndless(0); break;
        }
    }

    /// <summary>Closing an offer brings the next one of the chain, or goes back to the list it was opened from, or to the game.</summary>
    void CloseDeal()
    {
        if (dealChain.Count > 0) { string next = dealChain[0]; dealChain.RemoveAt(0); OpenDeal(next); return; }
        if (dealFromHub) OpenDealsHub(); else Close();
    }

    void BuyDeal(Pack p, Action after)
    {
        Store.Buy(p, ok =>
        {
            if (!ok) { StoreFailed(); return; }
            Sfx.Unlock(); Haptics.Success();
            Fx.Confetti(Game.I.player.Chest + Vector3.up, 60);
            if (popup != null) StarBurst(popup.transform, Vector2.zero, 22);
            after();
        });
    }

    /// <summary>A free reward was taken: a little celebration and a word on what came.</summary>
    void Took(Pack p)
    {
        Sfx.Unlock(); Haptics.Success();
        var parts = new List<string>();
        foreach (var l in LootOf(p)) parts.Add(l.text);
        Toast("+ " + string.Join("  ", parts.ToArray()));
    }

    /// <summary>Rows of loot pictures, centred, from left to right.</summary>
    void LootRow(Transform parent, Pack p, Vector2 at, float size, int text, float gap)
    {
        var l = LootOf(p);
        for (int i = 0; i < l.Count; i++) Loot(parent, at + new Vector2((i - (l.Count - 1) * 0.5f) * gap, 0), size, l[i].sp, l[i].text, text, i * 0.06f, l[i].tint);
    }

    // ================================================================== the list of all offers
    public void OpenDealsHub()
    {
        dealFromHub = false; dealTimerT = null; dealChain.Clear();
        var rows = new List<string>();
        if (Deals.PiggyOn) rows.Add("piggy");
        if (Deals.NoAdsOn) rows.Add("noads");
        if (Deals.HarvestToday) rows.Add("harvest");
        if (Deals.KingLeft > 0) rows.Add("king");
        if (!Deals.LadderDone) rows.Add("ladder");
        if (Deals.One6On) rows.Add("one6");
        if (Deals.UnicornOn) rows.Add("unicorn");
        if (!Deals.End0Done) rows.Add("endless0");
        rows.Add("endless1");
        var win = Open("deals", Loc.T("deals"), 220 + rows.Count * 206);
        for (int i = 0; i < rows.Count; i++)
        {
            string kind = rows[i];
            Color c0 = kind == "piggy" ? new Color32(0xFF, 0x7A, 0xB4, 255) : kind == "noads" ? new Color32(0xF0, 0x3A, 0x4E, 255) : kind == "harvest" ? new Color32(0x56, 0xC8, 0x4E, 255) : kind == "king" ? new Color32(0xA8, 0x46, 0xE0, 255) : kind == "ladder" ? new Color32(0xFF, 0x8A, 0x1F, 255) : kind == "one6" ? new Color32(0xFF, 0x5F, 0xB0, 255) : kind == "unicorn" ? new Color32(0xB4, 0x8C, 0xF5, 255) : kind == "endless0" ? new Color32(0x3A, 0xA8, 0xF0, 255) : new Color32(0x2E, 0xC4, 0xA8, 255);
            var row = UIKit.Panel("row_" + kind, win, TC, TC, new Vector2(0, -116 - i * 206), new Vector2(830, 188), Shade(c0, 0.7f), 34).transform;
            var face = UIKit.Panel("face", row, MC, MC, new Vector2(0, 5), new Vector2(830, 178), c0, 32);
            var sh = UIKit.Panel("shine", row, TC, TC, new Vector2(0, -8), new Vector2(800, 70), new Color(1, 1, 1, 0.2f), 26); sh.sprite = UIKit.Grad; sh.type = Image.Type.Simple;
            Sprite pic = kind == "piggy" ? Icons.Get("piggy") : kind == "noads" ? Icons.Get("block") : kind == "harvest" ? Icons.Get("big_gift") : kind == "king" ? (Icons.Get("big_costume5") ?? Icons.Get("costume5")) : kind == "ladder" ? Icons.Get("big_chest") : kind == "one6" ? Icons.Get("big_gift") : kind == "unicorn" ? Icons.Get("pet7") : kind == "endless0" ? Icons.Get("big_coins") : Icons.Get("big_gems");
            UIKit.Icon("pic", row, pic, new Vector2(-322, 6), 170);
            Bold(UIKit.Label("t", row, kind == "piggy" ? Loc.T("piggy") : kind == "noads" ? Loc.T("pack_noads") : kind == "unicorn" ? Loc.T("pet7") : Loc.T("deal_" + kind), 42, Color.white, TextAnchor.MiddleLeft, new Vector2(-30, 34), new Vector2(380, 56)), Shade(c0, 0.45f), 3f);
            string sub = kind == "piggy" ? string.Format(Loc.T("piggy_card"), Loc.Num(Save.D.piggy), Loc.Num(Store.PiggyMax)) : kind == "noads" ? Loc.T("noads_info") : kind == "harvest" ? (Deals.HarvestOn ? string.Format(Loc.T("deal_left"), LongClock(Deals.HarvestSeconds)) : Loc.T("deal_new")) : kind == "king" ? Deals.KingLeft + " / " + Deals.KingTiles + "   •   " + DayClock(Deals.KingSeconds)
                : kind == "ladder" ? Deals.LadderStep + " / 6   •   " + DayClock(Deals.LadderSeconds) : kind == "one6" ? (Deals.One6Bought ? Deals.One6Claimed + " / 6" : Loc.T("deal_one6_sub")) : kind == "unicorn" ? Loc.T("unicorn_deal_sub")
                : kind == "endless0" ? Deals.EndStep(0) + " / " + Balance.DealEndless0Cards + "   •   " + DayClock(Deals.End0Seconds) : Loc.T("deal_endless_sub");
            UIKit.Label("s", row, sub, 30, new Color(1, 1, 1, 0.92f), TextAnchor.MiddleLeft, new Vector2(-30, -26), new Vector2(380, 44));
            RectTransform f;
            UIKit.Button("open_" + kind, row, MC, MC, new Vector2(300, 0), new Vector2(190, 100), UIKit.Green, UIKit.GreenDark, 50, () => { dealChain.Clear(); dealFromHub = true; OpenDeal(kind); }, out f);
            Bold(UIKit.Label("t", f, Loc.T("deal_open"), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 3), new Vector2(180, 60)), UIKit.GreenDark);
        }
    }

    // ================================================================== the harvest offer
    void BuildHarvestDeal()
    {
        Pack p = Store.Find("deal_harvest");
        float w = 920, h = 1400, top = h * 0.5f, bot = -h * 0.5f;
        RectTransform scene;
        var win = OpenShow("deal_harvest", w, h, new Color32(0x86, 0xDC, 0xFF, 255), new Color32(0x2B, 0xA2, 0x4A, 255), new Color32(0xFF, 0xF4, 0xCC, 255), out scene, CloseDeal);
        Rays(scene, new Vector2(-130, 330), 12, 640f, new Color(1, 1, 1, 0.24f), 9f);
        System.Action<string, Vector2, Vector2, Color> oval = (n, at, s, c) => { var im = UIKit.Icon(n, scene, UIKit.Dot, at, 10, c); im.preserveAspect = false; im.rectTransform.sizeDelta = s; };
        Cloud(scene, new Vector2(-290, 570), 230); Cloud(scene, new Vector2(300, 470), 170, 0.7f);
        oval("hill2", new Vector2(260, -40), new Vector2(1300, 620), new Color32(0x3D, 0xB8, 0x52, 255));
        oval("hill", new Vector2(-120, -90), new Vector2(1500, 640), new Color32(0x56, 0xCC, 0x4E, 255));
        oval("shade", new Vector2(-150, 28), new Vector2(330, 70), new Color(0, 0, 0, 0.18f));
        var mascot = UIKit.Icon("mascot", scene, Icons.Get("big_farmer"), new Vector2(-150, 306), 590).rectTransform;
        Loop(mascot, t => { mascot.anchoredPosition = new Vector2(-150, 306 + Mathf.Abs(Mathf.Sin(t * 3.2f)) * 14f); mascot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.6f) * 2.5f); });
        Floater(scene, Icons.Get("big_gift"), new Vector2(214, 196), 300, 6);
        Floater(scene, Icons.Get("big_coin"), new Vector2(-392, 450), 96, -20); Floater(scene, Icons.Get("big_coin"), new Vector2(352, 392), 82, 18);
        Floater(scene, Icons.Get("big_gem"), new Vector2(-380, 150), 84, 10);
        Sparkles(scene, new Vector2(0, 300), new Vector2(820, 560), 8, new Color(1, 1, 1, 0.9f));
        var loot = LootOf(p);
        if (loot.Count > 0) Loot(win, new Vector2(0, -84), 210, loot[0].sp, loot[0].text, 96, 0f, loot[0].tint);
        for (int i = 1; i < loot.Count; i++) Loot(win, new Vector2((i - 1 - (loot.Count - 2) * 0.5f) * 230, -318), 130, loot[i].sp, loot[i].text, 56, i * 0.09f, loot[i].tint);
        int more = Deals.BonusPercent(p);
        if (more >= 20) Burst(win, new Vector2(316, 22), 270, more);
        ShowTitle(win, Loc.T("deal_harvest"), top);
        dealTimerT = UrgentNote(win, new Vector2(0, bot + 66), new Vector2(620, 76), Deals.HarvestSeconds, 38);
        var buy = Pill("buy", win, new Vector2(0, bot + 190), new Vector2(640, 156), Store.PriceText(p), () => BuyDeal(p, () => { if (popupKind == "deal_harvest") CloseDeal(); }));
        var brt = (RectTransform)buy.transform; Loop(brt, t => brt.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(t * 4f)));
        FrontX(win);
    }

    /// <summary>The close button over everything drawn after it.</summary>
    static void FrontX(Transform win) { var xr = win.Find("xRim"); var x = win.Find("x"); if (xr != null) xr.SetAsLastSibling(); if (x != null) x.SetAsLastSibling(); }

    // ================================================================== the harvest ladder
    void BuildLadder()
    {
        float w = 940, h = 1680, top = h * 0.5f, bot = -h * 0.5f;
        RectTransform scene;
        var win = OpenShow("ladder", w, h, new Color32(0x74, 0x3C, 0xE0, 255), new Color32(0x28, 0x10, 0x6C, 255), new Color32(0xE0, 0x3A, 0x6A, 255), out scene, CloseDeal, 30);
        int done = Deals.LadderStep;
        Sparkles(scene, Vector2.zero, new Vector2(860, 1500), 12, new Color(1, 1, 1, 0.5f));
        // the farmer looks over an awning that carries the name
        var mascot = UIKit.Icon("mascot", win, Icons.Get("big_farmer"), new Vector2(-316, top + 56), 340).rectTransform;
        Loop(mascot, t => mascot.anchoredPosition = new Vector2(-316, top + 56 + Mathf.Sin(t * 2.4f) * 9f));
        for (int i = 0; i < 9; i++) UIKit.Icon("scallop", win, UIKit.Dot, new Vector2((i - 4) * 112, top - 136), 124, i % 2 == 0 ? new Color32(0xFF, 0x8A, 0x1F, 255) : new Color32(0xFF, 0xB6, 0x4A, 255));
        UIKit.Panel("awning2", win, MC, MC, new Vector2(0, top - 62), new Vector2(1008, 184), new Color32(0xC2, 0x50, 0x0A, 255), 54);
        UIKit.Panel("awning", win, MC, MC, new Vector2(0, top - 50), new Vector2(1008, 180), new Color32(0xFF, 0x8A, 0x1F, 255), 54);
        UIKit.Panel("awning1", win, MC, MC, new Vector2(0, top + 8), new Vector2(950, 40), new Color(1, 1, 1, 0.25f), 20);
        Fit(Chunky("title", win, Upper(Loc.T("deal_ladder")), 100, new Color32(0xFF, 0xF0, 0x6A, 255), new Color32(0x86, 0x1C, 0x10, 255), new Vector2(0, top - 48), new Vector2(900, 130), new Color32(0xFF, 0xB8, 0x1C, 255)), 660f);
        dealTimerT = UrgentNote(win, new Vector2(0, top - 200), new Vector2(620, 68), Deals.LadderSeconds, 34);
        UIKit.Label("sub", win, Loc.T("deal_ladder_sub"), 30, new Color32(0xFF, 0xE8, 0x9A, 255), TextAnchor.MiddleCenter, new Vector2(0, top - 258), new Vector2(860, 44));
        float y0 = top - 380, pitch = 186;
        Color32[] shelf = { new Color32(0x3A, 0xE0, 0xC8, 255), new Color32(0x4A, 0xA8, 0xFF, 255), new Color32(0xB0, 0x6A, 0xFF, 255), new Color32(0xFF, 0x6A, 0xC8, 255), new Color32(0xFF, 0x8A, 0x3A, 255), new Color32(0xFF, 0xD2, 0x3A, 255) };
        UIKit.Panel("rail2", win, MC, MC, new Vector2(-392, y0 - pitch * 2.5f), new Vector2(30, pitch * 5f + 110), new Color32(0x5A, 0x28, 0x0C, 255), 15);
        UIKit.Panel("rail", win, MC, MC, new Vector2(-392, y0 - pitch * 2.5f), new Vector2(18, pitch * 5f + 100), new Color32(0xB8, 0x62, 0x24, 255), 9);
        for (int step = 6; step >= 1; step--)
        {
            Pack p = Deals.LadderPack(step);
            bool bought = step <= done, now = step == done + 1, free = Deals.LadderFree(step);
            var row = UIKit.Rect("step" + step, win, MC, MC, new Vector2(0, y0 - (6 - step) * pitch), new Vector2(880, 180));
            Color col = shelf[step - 1];
            if (now) { var hl = UIKit.Panel("now", row, MC, MC, new Vector2(20, -4), new Vector2(790, 178), new Color(1f, 0.9f, 0.3f, 0.16f), 40); Loop(hl, t => hl.color = new Color(1f, 0.9f, 0.3f, 0.12f + 0.08f * Mathf.Sin(t * 4f))); }
            UIKit.Panel("glow", row, MC, MC, new Vector2(-30, -74), new Vector2(660, 56), new Color(col.r / 255f, col.g / 255f, col.b / 255f, 0.22f), 28);
            UIKit.Panel("plank2", row, MC, MC, new Vector2(-30, -66), new Vector2(660, 24), Shade(col, 0.6f), 12);
            UIKit.Panel("plank", row, MC, MC, new Vector2(-30, -58), new Vector2(660, 22), col, 11);
            var dia = UIKit.Panel("dia", row, MC, MC, new Vector2(-392, 0), new Vector2(80, 80), now ? Gilt : bought ? new Color32(0x45, 0xCC, 0x30, 255) : new Color32(0xA0, 0x96, 0xC8, 255), 18).rectTransform;
            dia.localRotation = Quaternion.Euler(0, 0, 45f);
            UIKit.Panel("in", dia, MC, MC, Vector2.zero, new Vector2(62, 62), Night, 12);
            Chunky("n", row, step.ToString(), 42, Color.white, Night, new Vector2(-392, 2), new Vector2(80, 60));
            var loot = LootOf(p);
            for (int i = 0; i < loot.Count && i < 4; i++)
            {
                float x = -282 + i * 132;
                UIKit.Icon("i", row, loot[i].sp, new Vector2(x, 6), 104, loot[i].tint);
                Fit(Chunky("t", row, loot[i].text, 36, Color.white, Navy, new Vector2(x, -38), new Vector2(150, 46)), 128f);
            }
            if (bought) { UIKit.Icon("ok0", row, UIKit.Dot, new Vector2(326, 0), 100, new Color32(0x45, 0xCC, 0x30, 255)); UIKit.Icon("ok", row, UIKit.Check, new Vector2(326, 0), 66, Color.white); }
            else if (now)
            {
                int st = step;
                Button b = free ? Pill("buy", row, new Vector2(322, 0), new Vector2(240, 104), Loc.T("deal_free"), () => { if (Deals.ClaimLadderFree()) { Took(Deals.LadderPack(st)); Reopen(BuildLadder); } }, true)
                                : Pill("buy", row, new Vector2(322, 0), new Vector2(240, 104), Store.PriceText(p), () => BuyDeal(p, () => { if (popupKind == "ladder") Reopen(BuildLadder); }));
                var brt = (RectTransform)b.transform; Loop(brt, t => brt.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 4.5f)));
            }
            else
            {
                UIKit.Panel("lock2", row, MC, MC, new Vector2(322, -6), new Vector2(240, 98), new Color32(0x22, 0x12, 0x50, 255), 49);
                UIKit.Panel("lock1", row, MC, MC, new Vector2(322, 0), new Vector2(240, 94), free ? new Color32(0x2E, 0x8A, 0x46, 255) : new Color32(0x5A, 0x46, 0x9A, 255), 47);
                Fit(Chunky("p", row, free ? Loc.T("deal_free") : Store.PriceText(p), 36, new Color(1, 1, 1, 0.8f), new Color32(0x22, 0x12, 0x50, 255), new Vector2(322, 2), new Vector2(230, 50)), 200f);
                UIKit.Icon("lock", row, Icons.Get("lock"), new Vector2(322 + 104, -34), 66);
            }
        }
        // all six at once, while none is bought
        if (done == 0)
        {
            Pack all = Store.Find("ladder_all");
            var b = Pill("all", win, new Vector2(-40, bot + 110), new Vector2(560, 140), Store.PriceText(all), () => BuyDeal(all, () => { if (popupKind == "ladder") Reopen(BuildLadder); }));
            var tag = UIKit.Panel("off", win, MC, MC, new Vector2(300, bot + 120), new Vector2(190, 96), new Color32(0xFF, 0x5F, 0xB0, 255), 30).rectTransform;
            tag.localRotation = Quaternion.Euler(0, 0, -16f);
            Chunky("t", tag, Loc.T("deal_off15"), 38, Color.white, new Color32(0x8A, 0x14, 0x5A, 255), new Vector2(0, 2), new Vector2(180, 80));
            UIKit.Label("allt", win, Loc.T("deal_all"), 28, new Color(1f, 0.92f, 0.8f, 1f), TextAnchor.MiddleCenter, new Vector2(-40, bot + 200), new Vector2(600, 40));
        }
        else if (done >= 6) Fit(Chunky("done", win, Loc.T("deal_ladder_done"), 40, new Color32(0xB6, 0xFF, 0xC0, 255), Night, new Vector2(0, bot + 110), new Vector2(860, 56)), 820f);
        FrontX(win);
    }

    // ================================================================== the farm king's board
    static readonly int[] KingRing = { 0, 1, 2, 3, 5, 7, 11, 10, 9, 8, 6, 4 };       // the tiles in order round the board (for the running light)

    Vector2 KingTileAt(int i, float topY)
    {
        // twelve tiles: four along the top, two down each side, four along the bottom; the king in the middle
        int row, col;
        if (i < 4) { row = 0; col = i; } else if (i < 8) { row = 1 + (i - 4) / 2; col = (i - 4) % 2 == 0 ? 0 : 3; } else { row = 3; col = i - 8; }
        return new Vector2(-315 + col * 210, topY - row * 215);
    }

    void BuildKing()
    {
        float w = 940, h = 1560, top = h * 0.5f, bot = -h * 0.5f;
        RectTransform scene;
        var win = OpenShow("king", w, h, new Color32(0xC0, 0x4A, 0xE6, 255), new Color32(0x44, 0x16, 0x8E, 255), Gilt, out scene, CloseDeal, 20);
        // curtains at the sides and a stage light
        for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 4; k++) { var fold = UIKit.Panel("curtain", scene, MC, MC, new Vector2(s * (430 - k * 34), 200), new Vector2(60, 1300), k % 2 == 0 ? new Color32(0xB8, 0x1E, 0x5A, 255) : new Color32(0x96, 0x14, 0x48, 255), 30); }
        Rays(scene, new Vector2(0, 40), 14, 900f, new Color(1, 1, 1, 0.1f), 6f);
        Sparkles(scene, new Vector2(0, 0), new Vector2(860, 1300), 14, new Color(1, 1, 1, 0.8f));
        // the crown with the name
        var crown = UIKit.Rect("crown", win, MC, MC, new Vector2(0, top - 40), new Vector2(10, 10));
        for (int k = -2; k <= 2; k++)
        {
            // the crown's points: gold on a dark edge, a jewel on each tip
            float sx = k * 140, sy = 96 - Mathf.Abs(k) * 18;
            var back = UIKit.Icon("spike2", crown, UIKit.Pointer, new Vector2(sx, sy), 190, new Color32(0x8A, 0x46, 0x00, 255)).rectTransform; back.localRotation = Quaternion.Euler(0, 0, 180f);
            var spike = UIKit.Icon("spike", crown, UIKit.Pointer, new Vector2(sx, sy - 6), 160, Gilt).rectTransform; spike.localRotation = Quaternion.Euler(0, 0, 180f);
            UIKit.Icon("gem", crown, UIKit.Dot, new Vector2(sx, sy + 66), 44, k == 0 ? new Color32(0xF0, 0x3A, 0x4E, 255) : new Color32(0x6E, 0xC6, 0xF5, 255));
        }
        UIKit.Panel("band2", crown, MC, MC, new Vector2(0, -8), new Vector2(720, 120), GiltDark, 40);
        UIKit.Panel("band", crown, MC, MC, Vector2.zero, new Vector2(720, 112), Gilt, 40);
        Fit(Chunky("title", crown, Upper(Loc.T("deal_king")), 80, Color.white, new Color32(0xA0, 0x1E, 0x6A, 255), new Vector2(0, 4), new Vector2(700, 100), new Color32(0xFF, 0xD6, 0xF0, 255)), 660f);
        dealTimerT = UrgentNote(win, new Vector2(0, top - 140), new Vector2(560, 64), Deals.KingSeconds, 32);
        // the bar: every fourth draw pays a bonus
        int picks = Deals.KingPicks, into = picks % Balance.DealKingBonusEvery;
        UIKit.Panel("bar2", win, MC, MC, new Vector2(20, top - 222), new Vector2(620, 54), GiltDark, 27);
        UIKit.Panel("bar", win, MC, MC, new Vector2(20, top - 222), new Vector2(606, 42), Plum, 21);
        if (into > 0) UIKit.Panel("fill", win, MC, new Vector2(0f, 0.5f), new Vector2(20 - 300, top - 222), new Vector2(600f * into / Balance.DealKingBonusEvery, 36), new Color32(0x3A, 0xC8, 0xF0, 255), 18);
        Chunky("n", win, into + "/" + Balance.DealKingBonusEvery, 34, Color.white, Night, new Vector2(20, top - 220), new Vector2(200, 46));
        UIKit.Icon("crownI", win, UIKit.Star, new Vector2(-300, top - 222), 96, Gilt);
        LootRow(win, Deals.KingBonus, new Vector2(370, top - 222), 70, 28, 64);
        // the tiles round the king
        float topY = top - 360;
        var mascot = UIKit.Icon("king", win, Icons.Get("big_costume5") ?? Icons.Get("costume5"), new Vector2(0, topY - 322), 430).rectTransform;
        Loop(mascot, t => { mascot.anchoredPosition = new Vector2(0, topY - 322 + Mathf.Abs(Mathf.Sin(t * 2.8f)) * 10f); mascot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.4f) * 3f); });
        for (int i = 0; i < Deals.KingTiles; i++)
        {
            bool taken = Deals.KingTaken(i);
            var tile = UIKit.Rect("tile" + i, win, MC, MC, KingTileAt(i, topY), new Vector2(196, 196));
            UIKit.Panel("rim", tile, MC, MC, Vector2.zero, new Vector2(196, 196), taken ? new Color32(0x3A, 0x30, 0x58, 255) : new Color32(0xB8, 0xF0, 0x6A, 255), 30);
            UIKit.Panel("face", tile, MC, MC, Vector2.zero, new Vector2(180, 180), taken ? new Color32(0x2A, 0x22, 0x44, 255) : new Color32(0xFF, 0xE6, 0xF6, 255), 24);
            var p = Deals.KingTile(i);
            if (i == 1 && p.costume < 0) p.gems = 300;
            var l = LootOf(p);
            if (l.Count > 0)
            {
                var ic = UIKit.Icon("i", tile, l[0].sp, new Vector2(0, 16), 132, l[0].tint);
                var tt = Chunky("t", tile, i == 1 && p.costume >= 0 ? Loc.T("deal_new") : l[0].text, 36, Color.white, Navy, new Vector2(0, -58), new Vector2(190, 46)); Fit(tt, 176f);
                if (taken) { ic.color = new Color(1, 1, 1, 0.35f); tt.color = new Color(1, 1, 1, 0.35f); }
            }
            if (taken) { UIKit.Icon("ok0", tile, UIKit.Dot, Vector2.zero, 96, new Color32(0x45, 0xCC, 0x30, 255)); UIKit.Icon("ok", tile, UIKit.Check, Vector2.zero, 64, Color.white); }
            var glow = UIKit.Panel("glow", tile, MC, MC, Vector2.zero, new Vector2(212, 212), new Color(1f, 1f, 0.6f, 0f), 34);
        }
        // the draw
        Pack draw = Store.Find("king");
        bool any = Deals.KingLeft > 0;
        Note("odds", win, new Vector2(0, bot + 230), new Vector2(760, 54), string.Format(Loc.T("deal_king_odds"), Deals.KingLeft), 28);
        bool freeDraw = Deals.KingFree;
        var b = Pill("draw", win, new Vector2(0, bot + 120), new Vector2(620, 150), !any ? Loc.T("deal_king_done") : freeDraw ? Loc.T("deal_king_free") : Loc.T("deal_king_draw") + "  " + Store.PriceText(draw), () =>
        {
            if (kingBusy || Deals.KingLeft <= 0) return;
            if (Deals.KingFree) { Deals.UseKingFree(); Sfx.Unlock(); KingSpin(win, true); return; }
            BuyDeal(draw, () => KingSpin(win, false));
        }, freeDraw);
        if (!any) b.interactable = false;
        FrontX(win);
    }

    /// <summary>A light runs round the board, slows down and stops on the prize that was drawn.</summary>
    void KingSpin(RectTransform win, bool free)
    {
        bool bonus; int pick = Deals.KingDraw(out bonus, free);
        if (pick < 0 || win == null) return;
        kingBusy = true;
        var order = new List<int>(); foreach (int i in KingRing) if (i == pick || !Deals.KingTaken(i)) order.Add(i);
        int at = order.IndexOf(pick), steps = order.Count * 3 + at, last = -1;
        Tw.Run(2.6f, k =>
        {
            if (win == null) return;
            int s = Mathf.Min(steps, Mathf.FloorToInt(Tw.OutCubic(k) * (steps + 0.99f)));
            if (s == last) return;
            last = s; Sfx.Tap();
            for (int n = 0; n < order.Count; n++) { var g = win.Find("tile" + order[n] + "/glow"); if (g != null) g.GetComponent<Image>().color = new Color(1f, 1f, 0.6f, n == s % order.Count ? 0.85f : 0f); }
        }, () =>
        {
            kingBusy = false;
            if (win == null) return;
            Sfx.Chest(); Haptics.Success();
            var t = win.Find("tile" + pick) as RectTransform;
            if (t != null) { Tw.Punch(t, 0.3f, 0.4f); StarBurst(win, t.anchoredPosition, 16); }
            var p = Deals.KingTile(pick); Took(free ? Deals.Quarter(p) : p);
            if (bonus) Tw.After(0.6f, () => { Banner(Loc.T("deal_king_bonus"), "", Gilt, UIKit.OrangeDark, false, null); }, win);
            Tw.After(1.2f, () => { if (popupKind == "king") Reopen(BuildKing); }, win);
        }, 0.2f, null, win);
    }

    // ================================================================== one plus six
    void BuildOne6()
    {
        float w = 940, h = 1560, top = h * 0.5f, bot = -h * 0.5f;
        RectTransform scene;
        var win = OpenShow("one6", w, h, new Color32(0xFF, 0x9A, 0xDA, 255), new Color32(0x9A, 0x3E, 0xD8, 255), new Color32(0xFF, 0xD6, 0xF0, 255), out scene, CloseDeal, 20);
        Sparkles(scene, Vector2.zero, new Vector2(860, 1400), 12, new Color(1, 1, 1, 0.8f));
        // balloons behind the name
        Color32[] bal = { new Color32(0xF0, 0x3A, 0x4E, 255), new Color32(0x3A, 0xA8, 0xF0, 255), new Color32(0x45, 0xCC, 0x30, 255), new Color32(0xFF, 0xC8, 0x3A, 255), new Color32(0xB4, 0x8C, 0xF5, 255), new Color32(0xFF, 0x7F, 0xB6, 255) };
        for (int i = 0; i < 9; i++)
        {
            float x = (i - 4) * 104 + (i % 2) * 20, y = top + 40 - (i % 3) * 40;
            var bl = UIKit.Icon("balloon", win, UIKit.Dot, new Vector2(x, y), 150, bal[i % bal.Length]).rectTransform; bl.sizeDelta = new Vector2(140, 160);
            UIKit.Icon("hi", bl, UIKit.Dot, new Vector2(-30, 34), 36, new Color(1, 1, 1, 0.45f));
            float ph = i * 0.9f; Vector2 a0 = bl.anchoredPosition;
            Loop(bl, t => bl.anchoredPosition = a0 + new Vector2(0, Mathf.Sin(t * 1.8f + ph) * 10f));
        }
        Fit(Chunky("big", win, "1+6", 170, new Color32(0xFF, 0xF0, 0x6A, 255), new Color32(0xB8, 0x4A, 0x00, 255), new Vector2(0, top - 40), new Vector2(700, 190), new Color32(0xFF, 0xA8, 0x12, 255)), 560f);
        Chunky("paket", win, Upper(Loc.T("deal_pack")), 64, Color.white, new Color32(0xB8, 0x4A, 0x00, 255), new Vector2(0, top - 150), new Vector2(600, 80));
        Note("sub", win, new Vector2(0, top - 232), new Vector2(720, 62), Upper(Loc.T("deal_one6_sub")), 32);
        // the paid pack, in a tall column on the left
        Pack paid = Store.Find("one6");
        bool bought = Deals.One6Bought;
        UIKit.Panel("col2", win, MC, MC, new Vector2(-276, -96), new Vector2(300, 1020), new Color32(0xE8, 0x8A, 0x10, 255), 36);
        UIKit.Panel("col", win, MC, MC, new Vector2(-276, -90), new Vector2(286, 1006), new Color32(0xFF, 0xE6, 0xA0, 255), 32);
        var pl = LootOf(paid);
        for (int i = 0; i < pl.Count; i++) Loot(win, new Vector2(-276, 280 - i * 240), 150, pl[i].sp, pl[i].text, 54, i * 0.08f, pl[i].tint);
        if (!bought) Pill("buy", win, new Vector2(-276, -520), new Vector2(260, 116), Store.PriceText(paid), () => BuyDeal(paid, () => { if (popupKind == "one6") Reopen(BuildOne6); }));
        else { UIKit.Icon("ok0", win, UIKit.Dot, new Vector2(-276, -520), 110, new Color32(0x45, 0xCC, 0x30, 255)); UIKit.Icon("ok", win, UIKit.Check, new Vector2(-276, -520), 72, Color.white); }
        // the six free ones, in a snake: right, down, left, down, right
        Vector2[] cell = { new Vector2(30, 260), new Vector2(300, 260), new Vector2(300, -120), new Vector2(30, -120), new Vector2(30, -500), new Vector2(300, -500) };
        for (int i = 0; i < 6; i++)
        {
            if (i < 5)
            {
                Vector2 a = cell[i], c = cell[i + 1], mid = (a + c) * 0.5f;
                var arrow = UIKit.Icon("arrow", win, UIKit.Pointer, mid + new Vector2(0, 60) * (a.y == c.y ? 0f : 0f), 52, Gilt).rectTransform;
                arrow.localRotation = Quaternion.Euler(0, 0, a.y == c.y ? (c.x > a.x ? 90f : -90f) : 0f);
            }
            var p = Deals.One6Free(i);
            bool claimed = bought && i < Deals.One6Claimed, next = bought && i == Deals.One6Claimed;
            var tile = UIKit.Rect("free" + i, win, MC, MC, cell[i], new Vector2(250, 340));
            UIKit.Panel("rim", tile, MC, MC, Vector2.zero, new Vector2(250, 340), new Color32(0xE0, 0x40, 0xB0, 255), 32);
            UIKit.Panel("face", tile, MC, MC, new Vector2(0, 50), new Vector2(226, 210), new Color32(0xFF, 0xE6, 0xF6, 255), 24);
            var l = LootOf(p);
            if (l.Count > 0) { UIKit.Icon("i", tile, l[0].sp, new Vector2(0, 66), 140, l[0].tint); Fit(Chunky("t", tile, l[0].text, 38, Color.white, Navy, new Vector2(0, -18), new Vector2(220, 50)), 210f); }
            if (claimed) { UIKit.Icon("ok0", tile, UIKit.Dot, new Vector2(0, -110), 86, new Color32(0x45, 0xCC, 0x30, 255)); UIKit.Icon("ok", tile, UIKit.Check, new Vector2(0, -110), 58, Color.white); }
            else if (next) { int idx = i; var b = Pill("claim" + i, tile, new Vector2(0, -110), new Vector2(226, 92), Loc.T("deal_free"), () => { if (Deals.ClaimOne6()) { Took(Deals.One6Free(idx)); Reopen(BuildOne6); } }, true); var brt = (RectTransform)b.transform; Loop(brt, t => brt.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 4.5f))); }
            else
            {
                UIKit.Panel("lock2", tile, MC, MC, new Vector2(0, -116), new Vector2(226, 88), new Color32(0x14, 0x60, 0x2A, 255), 44);
                UIKit.Panel("lock1", tile, MC, MC, new Vector2(0, -110), new Vector2(226, 84), new Color32(0x45, 0xCC, 0x30, 255), 42);
                Fit(Chunky("p", tile, Loc.T("deal_free"), 34, Color.white, new Color32(0x14, 0x5E, 0x14, 255), new Vector2(-14, -108), new Vector2(200, 50)), 160f);
                UIKit.Icon("lock", tile, Icons.Get("lock"), new Vector2(86, -128), 58);
            }
        }
        FrontX(win);
    }

    // ================================================================== no ads + offline, as an offer
    void BuildNoAdsDeal()
    {
        Pack p = Store.Find("noads");
        float w = 920, h = 1320, top = h * 0.5f, bot = -h * 0.5f;
        RectTransform scene;
        var win = OpenShow("deal_noads", w, h, new Color32(0xFF, 0x8A, 0x9A, 255), new Color32(0x8A, 0x16, 0x3A, 255), new Color32(0xFF, 0xD6, 0xDE, 255), out scene, CloseDeal);
        Rays(scene, new Vector2(0, 300), 12, 700f, new Color(1, 1, 1, 0.18f), 8f);
        Sparkles(scene, new Vector2(0, 200), new Vector2(820, 700), 10, new Color(1, 1, 1, 0.85f));
        // a screen that says AD, crossed out in red
        var sign = UIKit.Rect("sign", win, MC, MC, new Vector2(0, 250), new Vector2(10, 10));
        UIKit.Panel("tv2", sign, MC, MC, new Vector2(0, -10), new Vector2(380, 260), new Color32(0x2A, 0x1A, 0x40, 255), 40);
        UIKit.Panel("tv", sign, MC, MC, Vector2.zero, new Vector2(380, 260), new Color32(0x4A, 0x3A, 0x70, 255), 40);
        UIKit.Panel("screen", sign, MC, MC, new Vector2(0, 4), new Vector2(320, 200), new Color32(0xFF, 0xF4, 0xD6, 255), 26);
        Chunky("ad", sign, "AD", 130, new Color32(0xFF, 0xB8, 0x1C, 255), new Color32(0x8A, 0x46, 0x00, 255), new Vector2(0, 6), new Vector2(320, 160));
        UIKit.Icon("ring", sign, UIKit.RingSp, Vector2.zero, 470, new Color32(0xF0, 0x2E, 0x46, 255));
        var slash = UIKit.Panel("slash", sign, MC, MC, Vector2.zero, new Vector2(460, 44), new Color32(0xF0, 0x2E, 0x46, 255), 22).rectTransform;
        slash.localRotation = Quaternion.Euler(0, 0, -45f);
        Loop(sign, t => sign.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(t * 3f)));
        ShowTitle(win, Loc.T("pack_noads"), top);
        // what it gives, each with a tick
        string[] lines = { Loc.T("noads_a"), Loc.T("noads_b"), Loc.T("noads_c") };
        for (int i = 0; i < lines.Length; i++)
        {
            float y = -60 - i * 92;
            UIKit.Icon("ok0", win, UIKit.Dot, new Vector2(-300, y), 70, new Color32(0x45, 0xCC, 0x30, 255));
            UIKit.Icon("ok", win, UIKit.Check, new Vector2(-300, y), 46, Color.white);
            Fit(Chunky("l" + i, win, lines[i], 44, Color.white, new Color32(0x6A, 0x0E, 0x2A, 255), new Vector2(50, y + 2), new Vector2(620, 70)), 600f);
        }
        Note("once", win, new Vector2(0, bot + 250), new Vector2(720, 60), Loc.T("noads_once"), 30);
        var buy = Pill("buy", win, new Vector2(0, bot + 130), new Vector2(640, 150), Store.PriceText(p), () => BuyDeal(p, () => { Toast(Loc.T("pack_noads") + "!"); if (popupKind == "deal_noads") CloseDeal(); }));
        var brt = (RectTransform)buy.transform; Loop(brt, t => brt.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(t * 4f)));
        FrontX(win);
    }

    // ================================================================== the unicorn, as an offer
    void BuildUnicornDeal()
    {
        Pack p = Store.Find("unicorn");
        float w = 920, h = 1320, top = h * 0.5f, bot = -h * 0.5f;
        RectTransform scene;
        var win = OpenShow("deal_unicorn", w, h, new Color32(0xD8, 0xC4, 0xFF, 255), new Color32(0x6A, 0x3E, 0xC8, 255), new Color32(0xFF, 0xE6, 0xFA, 255), out scene, CloseDeal);
        Rays(scene, new Vector2(0, 260), 12, 700f, new Color(1, 1, 1, 0.22f), 9f);
        Sparkles(scene, new Vector2(0, 200), new Vector2(820, 700), 12, new Color(1, 1, 1, 0.9f));
        Cloud(scene, new Vector2(-280, 520), 200); Cloud(scene, new Vector2(300, 440), 160, 0.7f);
        var pet = UIKit.Icon("pet", win, Icons.Get("pet7"), new Vector2(0, 230), 420).rectTransform;
        Loop(pet, t => { pet.anchoredPosition = new Vector2(0, 230 + Mathf.Abs(Mathf.Sin(t * 3f)) * 14f); pet.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.6f) * 3f); });
        ShowTitle(win, Loc.T("pet7"), top);
        string[] lines = { Loc.T("unicorn_a"), Loc.T("unicorn_b"), Loc.T("unicorn_c") };
        for (int i = 0; i < lines.Length; i++)
        {
            float y = -60 - i * 92;
            UIKit.Icon("ok0", win, UIKit.Dot, new Vector2(-300, y), 70, new Color32(0x45, 0xCC, 0x30, 255));
            UIKit.Icon("ok", win, UIKit.Check, new Vector2(-300, y), 46, Color.white);
            Fit(Chunky("l" + i, win, lines[i], 44, Color.white, new Color32(0x3A, 0x1A, 0x7A, 255), new Vector2(50, y + 2), new Vector2(620, 70)), 600f);
        }
        var buy = Pill("buy", win, new Vector2(0, bot + 130), new Vector2(640, 150), Store.PriceText(p), () => BuyDeal(p, () => { Toast(Loc.T("pet7") + "!"); if (popupKind == "deal_unicorn") CloseDeal(); }));
        var brt = (RectTransform)buy.transform; Loop(brt, t => brt.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(t * 4f)));
        FrontX(win);
    }

    // ================================================================== the piggy bank, as an offer
    void BuildPiggyDeal()
    {
        Pack p = Store.Find("piggy");
        float w = 920, h = 1320, top = h * 0.5f, bot = -h * 0.5f;
        bool full = Save.D.piggy >= Store.PiggyMax;
        RectTransform scene;
        var win = OpenShow("deal_piggy", w, h, new Color32(0xFF, 0xC4, 0xE0, 255), new Color32(0xC8, 0x3A, 0x8A, 255), Gilt, out scene, CloseDeal);
        Rays(scene, new Vector2(0, 260), 12, 700f, new Color(1, 1, 1, 0.22f), 9f);
        Sparkles(scene, new Vector2(0, 200), new Vector2(820, 700), 10, new Color(1, 1, 1, 0.9f));
        var pig = UIKit.Icon("pig", win, Icons.Get("piggy"), new Vector2(0, 240), 400).rectTransform;
        Loop(pig, t => { pig.anchoredPosition = new Vector2(0, 240 + Mathf.Abs(Mathf.Sin(t * 3f)) * 12f); pig.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.7f) * 3f); });
        Floater(scene, Icons.Get("big_gem"), new Vector2(-300, 360), 96, 12); Floater(scene, Icons.Get("big_gem"), new Vector2(310, 300), 84, -14);
        ShowTitle(win, Loc.T("piggy"), top);
        // how full it is
        float k = Mathf.Clamp01(Save.D.piggy / (float)Store.PiggyMax);
        UIKit.Panel("bar2", win, MC, MC, new Vector2(0, -6), new Vector2(700, 64), GiltDark, 32);
        UIKit.Panel("bar", win, MC, MC, new Vector2(0, -6), new Vector2(684, 50), Plum, 25);
        if (k > 0.02f) UIKit.Panel("fill", win, MC, new Vector2(0f, 0.5f), new Vector2(-340, -6), new Vector2(680 * k, 44), full ? new Color32(0xF0, 0x2E, 0x46, 255) : new Color32(0x3A, 0xD8, 0xF0, 255), 22);
        UIKit.Icon("gem", win, Icons.Get("gem"), new Vector2(-330, -6), 82);
        Chunky("n", win, Loc.Num(Save.D.piggy) + " / " + Loc.Num(Store.PiggyMax), 40, Color.white, Night, new Vector2(20, -4), new Vector2(400, 56));
        Fit(Chunky("say", win, full ? Loc.T("piggy_deal_full") : string.Format(Loc.T("piggy_deal"), Loc.Num(Save.D.piggy)), 46, full ? new Color32(0xFF, 0xF0, 0x6A, 255) : Color.white, new Color32(0x7A, 0x0E, 0x4A, 255), new Vector2(0, -120), new Vector2(860, 70)), 820f);
        Note("info", win, new Vector2(0, -210), new Vector2(760, 58), full ? Loc.T("piggy_full") : string.Format(Loc.T("piggy_info"), Store.PiggyPerGem), 28);
        int profit = Deals.PiggyProfitPercent();
        if (profit > 0)
        {
            Burst(win, new Vector2(300, 330), 250, profit);
            Fit(Chunky("profit", win, string.Format(Loc.T("piggy_profit"), profit), 40, new Color32(0xFF, 0xF0, 0x6A, 255), new Color32(0x7A, 0x0E, 0x4A, 255), new Vector2(0, -290), new Vector2(860, 60)), 820f);
        }
        var buy = Pill("buy", win, new Vector2(0, bot + 140), new Vector2(660, 150), Loc.T("break_it") + "  " + Store.PriceText(p), () => BuyDeal(p, () =>
        {
            Toast("+" + Loc.Num(Store.LastPiggy) + " " + Loc.T("gems_word"));
            PiggyChanged();
            if (popupKind == "deal_piggy") CloseDeal();
        }));
        var brt = (RectTransform)buy.transform; Loop(brt, t => brt.localScale = Vector3.one * (1f + (full ? 0.05f : 0.025f) * Mathf.Sin(t * (full ? 6f : 4f))));
        FrontX(win);
    }

    // ================================================================== the endless chains
    void BuildEndless(int chain)
    {
        float w = 940, h = 1600, top = h * 0.5f, bot = -h * 0.5f;
        RectTransform scene;
        string kind = "endless" + chain;
        var win = OpenShow(kind, w, h, chain == 0 ? new Color32(0x6E, 0xC6, 0xF5, 255) : new Color32(0x3A, 0xD8, 0xC0, 255), chain == 0 ? new Color32(0x1E, 0x4A, 0xA8, 255) : new Color32(0x14, 0x6A, 0x7A, 255), chain == 0 ? new Color32(0x9A, 0xE0, 0xFF, 255) : new Color32(0xA8, 0xF0, 0xD8, 255), out scene, CloseDeal, 20);
        Sparkles(scene, Vector2.zero, new Vector2(860, 1400), 12, new Color(1, 1, 1, 0.7f));
        // a little island on top: sand, a palm-like tree, the farmer and a chest
        System.Action<string, Vector2, Vector2, Color> oval = (n, at, s, c) => { var im = UIKit.Icon(n, win, UIKit.Dot, at, 10, c); im.preserveAspect = false; im.rectTransform.sizeDelta = s; };
        oval("water", new Vector2(0, top - 200), new Vector2(760, 170), new Color(0.3f, 0.75f, 1f, 0.6f));
        oval("sand2", new Vector2(0, top - 196), new Vector2(640, 130), new Color32(0xD9, 0xA8, 0x5A, 255));
        oval("sand", new Vector2(0, top - 186), new Vector2(620, 120), new Color32(0xFF, 0xDC, 0x8E, 255));
        UIKit.Icon("tree", win, Icons.Get("tree"), new Vector2(-230, top - 70), 220);
        var far = UIKit.Icon("farmer", win, Icons.Get("big_farmer"), new Vector2(-40, top - 90), 230).rectTransform;
        Loop(far, t => far.anchoredPosition = new Vector2(-40, top - 90 + Mathf.Abs(Mathf.Sin(t * 3f)) * 8f));
        UIKit.Icon("chest", win, Icons.Get(chain == 0 ? "big_chest" : "chest2"), new Vector2(200, top - 110), 200);
        Fit(Chunky("title", win, Upper(Loc.T("deal_" + kind)), 92, chain == 0 ? new Color32(0x7A, 0xF0, 0xFF, 255) : new Color32(0xB6, 0xFF, 0x8A, 255), new Color32(0x0E, 0x2A, 0x6A, 255), new Vector2(0, top - 300), new Vector2(880, 120), chain == 0 ? new Color32(0xFF, 0xD2, 0x3A, 255) : new Color32(0xFF, 0xD2, 0x3A, 255)), 760f);
        // the bar, with its bonus at the end
        int pts = Deals.EndPoints(chain), goal = Balance.DealEndlessGoal[chain];
        Sprite ptsIcon = Icons.Get(chain == 0 ? "basket" : "seed");
        UIKit.Panel("bar2", win, MC, MC, new Vector2(0, top - 400), new Vector2(620, 54), GiltDark, 27);
        UIKit.Panel("bar", win, MC, MC, new Vector2(0, top - 400), new Vector2(606, 42), Plum, 21);
        if (pts > 0) UIKit.Panel("fill", win, MC, new Vector2(0f, 0.5f), new Vector2(-300, top - 400), new Vector2(600f * Mathf.Min(1f, pts / (float)goal), 36), new Color32(0xFF, 0xB8, 0x2E, 255), 18);
        Chunky("n", win, pts + "/" + goal, 34, Color.white, Night, new Vector2(0, top - 398), new Vector2(200, 46));
        UIKit.Icon("pts", win, ptsIcon, new Vector2(-330, top - 400), 110);
        UIKit.Icon("bonus", win, Icons.Get("chestopen2"), new Vector2(340, top - 396), 110);
        // the cards: the current one and what follows
        int k0 = Deals.EndStep(chain);
        if (chain == 0)
        {
            // today's cards only (a free one and a paid one); the rest come back at midnight
            for (int n = 0; k0 + n < Balance.DealEndless0Cards; n++) EndlessCard(win, chain, k0 + n, n == 0, new Vector2(0, top - 590 - n * 310), new Vector2(860, 290));
            if (Deals.End0Done) Fit(Chunky("done", win, Loc.T("deal_endless0_done"), 48, Color.white, Navy, new Vector2(0, top - 620), new Vector2(860, 80)), 820f);
            if (!Deals.End0Done) dealTimerT = UrgentNote(win, new Vector2(0, bot + 150), new Vector2(620, 76), Deals.End0Seconds, 38);
        }
        else
        {
            Vector2[] cell = { new Vector2(-218, top - 600), new Vector2(218, top - 600), new Vector2(218, top - 920), new Vector2(-218, top - 920), new Vector2(-218, top - 1240), new Vector2(218, top - 1240) };
            for (int n = 0; n < 6; n++)
            {
                if (n < 5)
                {
                    Vector2 a = cell[n], c = cell[n + 1];
                    var arrow = UIKit.Icon("arrow", win, UIKit.Pointer, (a + c) * 0.5f, 54, Gilt).rectTransform;
                    arrow.localRotation = Quaternion.Euler(0, 0, a.y == c.y ? (c.x > a.x ? 90f : -90f) : 0f);
                }
                EndlessCard(win, chain, k0 + n, n == 0, cell[n], new Vector2(410, 300));
            }
        }
        if (chain == 1) UIKit.Label("more", win, Loc.T("deal_endless_more"), 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0, bot + 60), new Vector2(880, 46));
        FrontX(win);
    }

    void EndlessCard(RectTransform win, int chain, int k, bool current, Vector2 at, Vector2 size)
    {
        var p = Deals.EndCard(chain, k);
        bool paid = Deals.EndPaid(chain, k);
        Color frame = paid ? new Color32(0x2E, 0x7A, 0xE0, 255) : k % 2 == 0 ? new Color32(0x3E, 0xB8, 0x4A, 255) : new Color32(0xFF, 0xA8, 0x1F, 255);
        var card = UIKit.Rect("card" + (k - Deals.EndStep(chain)), win, MC, MC, at, size);
        UIKit.Panel("lip", card, MC, MC, new Vector2(0, -8), size, Shade(frame, 0.65f), 40);
        UIKit.Panel("rim", card, MC, MC, Vector2.zero, size, frame, 40);
        UIKit.Panel("face", card, TC, TC, new Vector2(0, -14), new Vector2(size.x - 28, size.y * 0.58f), new Color32(0xFF, 0xF6, 0xE0, 255), 30);
        var l = LootOf(p);
        float gap = Mathf.Min(170f, (size.x - 60f) / Mathf.Max(1, l.Count));
        for (int i = 0; i < l.Count; i++)
        {
            float x = (i - (l.Count - 1) * 0.5f) * gap, y = size.y * 0.5f - 14 - size.y * 0.29f + 10;
            UIKit.Icon("i", card, l[i].sp, new Vector2(x, y + 8), Mathf.Min(120f, gap - 10f), l[i].tint);
            Fit(Chunky("t", card, l[i].text, 34, Color.white, Navy, new Vector2(x, y - 46), new Vector2(gap, 44)), gap - 8f);
        }
        // its points, at the corner
        var badge = UIKit.Panel("pts", card, MC, MC, new Vector2(size.x * 0.5f - 46, -size.y * 0.5f + 46), new Vector2(96, 86), Gilt, 22).transform;
        UIKit.Icon("i", badge, Icons.Get(chain == 0 ? "basket" : "seed"), new Vector2(0, 10), 60);
        Chunky("n", badge, Deals.EndPointsOf(chain, k).ToString(), 30, Color.white, GiltDark, new Vector2(0, -26), new Vector2(90, 40));
        Vector2 btnAt = new Vector2(-30, -size.y * 0.5f + 60); Vector2 btn = new Vector2(Mathf.Min(320f, size.x - 160f), 92);
        Pack buy = Store.Find("endless" + chain);
        if (current)
        {
            Button b = paid ? Pill("go", card, btnAt, btn, Store.PriceText(buy), () => BuyDeal(buy, () => { bool full = Deals.EndTake(chain); Took(Deals.EndCard(chain, k)); if (full) Banner(Loc.T("deal_bar_full"), "", Gilt, UIKit.OrangeDark, false, null); if (popupKind == "endless" + chain) Reopen(() => BuildEndless(chain)); }))
                            : Pill("go", card, btnAt, btn, Loc.T("deal_free"), () => { bool full = Deals.EndTake(chain); Took(Deals.EndCard(chain, k)); if (full) Banner(Loc.T("deal_bar_full"), "", Gilt, UIKit.OrangeDark, false, null); Reopen(() => BuildEndless(chain)); }, true);
            var brt = (RectTransform)b.transform; Loop(brt, t => brt.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 4.5f)));
        }
        else
        {
            UIKit.Panel("lock2", card, MC, MC, btnAt + new Vector2(0, -6), btn, new Color32(0x14, 0x40, 0x1E, 255), 46);
            UIKit.Panel("lock1", card, MC, MC, btnAt, btn - new Vector2(0, 4), paid ? new Color32(0x3A, 0x8E, 0x4A, 255) : new Color32(0x45, 0xCC, 0x30, 255), 44);
            Fit(Chunky("p", card, paid ? Store.PriceText(buy) : Loc.T("deal_free"), 34, new Color(1, 1, 1, 0.85f), new Color32(0x14, 0x5E, 0x14, 255), btnAt + new Vector2(-16, 2), new Vector2(btn.x - 40, 50)), btn.x - 70f);
            UIKit.Icon("lock", card, Icons.Get("lock"), btnAt + new Vector2(btn.x * 0.5f - 24, -10), 62);
            foreach (var g in card.GetComponentsInChildren<Graphic>()) if (g.name != "lock") g.color = new Color(g.color.r * 0.85f, g.color.g * 0.85f, g.color.b * 0.85f, g.color.a);
        }
    }
}
