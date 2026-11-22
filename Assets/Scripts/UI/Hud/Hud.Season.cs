using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ================================================================== new player offer
    RectTransform offerChip; Text offerT, offerWinT;

    public static bool OfferActive => OfferSeconds > 0 && !Save.D.packs.Contains("starter") && !Save.D.packs.Contains("starter_offer");
    public static int OfferSeconds => Save.D.firstSeen <= 0 ? 0 : (int)Math.Max(0, Save.D.firstSeen + (long)(Balance.OfferHours * 3600f) - Offline.Now);

    void BuildOfferChip()
    {
        RectTransform face;
        var btn = UIKit.Button("offer", main, TL, TL, new Vector2(146, -378), new Vector2(250, 80), UIKit.Pink, UIKit.PinkDark, 40, OpenOffer, out face);
        offerChip = (RectTransform)btn.transform;
        UIKit.Icon("i", face, Icons.Get("gift"), new Vector2(-88, 0), 62);
        offerT = UIKit.Label("t", face, "", 34, Color.white, TextAnchor.MiddleLeft, new Vector2(34, 1), new Vector2(170, 50));
        offerChip.gameObject.SetActive(false);
    }

    /// <summary>Once a second: the chip under the counters while the offer runs, and the first showing of its window.</summary>
    void TickOffer()
    {
        if (offerChip == null) return;
        bool on = OfferActive && Save.D.level >= Balance.OfferFromLevel;
        if (offerChip.gameObject.activeSelf != on) offerChip.gameObject.SetActive(on);
        if (!on) return;
        string left = LongClock(OfferSeconds);
        offerT.text = left;
        if (offerWinT != null && popupKind == "offer") offerWinT.text = UrgentText(OfferSeconds);
        var g = Game.I;
        if (!Save.D.offerSeen && g.state == Game.State.Playing && !PopupOpen && !AdShowing && !g.rig.Peeking && Offline.PendingCoins <= 0 && Tutorial.Step >= 2 && !Tutorial.Guided) OpenOffer();
    }

    /// <summary>The new player offer in a show window: "new players only" on a red ribbon, the gift under turning light,
    /// what is in it, half off (the old price struck through) and a red countdown of the first day.</summary>
    public void OpenOffer()
    {
        if (!OfferActive) return;
        Save.D.offerSeen = true; Save.Dirty();
        Pack offer = Store.Find("starter_offer"), full = Store.Find("starter");
        float w = 920, h = 1460, top = h * 0.5f, bot = -h * 0.5f;
        RectTransform scene;
        var win = OpenShow("offer", w, h, new Color32(0xFF, 0xE2, 0x7A, 255), new Color32(0xFF, 0x5A, 0x9E, 255), new Color32(0xFF, 0xD2, 0x3A, 255), out scene);
        Rays(scene, new Vector2(0, 330), 14, 760f, new Color(1, 1, 1, 0.3f), 9f);
        Sparkles(scene, new Vector2(0, 250), new Vector2(840, 760), 14, new Color(1, 1, 1, 0.95f));
        // "new players only": a red ribbon across the top
        var rib = UIKit.Rect("ribbon", win, MC, MC, new Vector2(0, top - 230), new Vector2(10, 10));
        for (int sx = -1; sx <= 1; sx += 2) { var tail = UIKit.Panel("tail", rib, MC, MC, new Vector2(sx * 380, -16), new Vector2(120, 76), new Color32(0x9A, 0x0E, 0x24, 255), 12).rectTransform; tail.localRotation = Quaternion.Euler(0, 0, sx * 10); }
        UIKit.Panel("lip", rib, MC, MC, new Vector2(0, -6), new Vector2(760, 96), new Color32(0xA8, 0x10, 0x2A, 255), 30);
        UIKit.Panel("face", rib, MC, MC, Vector2.zero, new Vector2(760, 92), new Color32(0xF0, 0x2E, 0x46, 255), 30);
        Fit(Chunky("t", rib, Upper(Loc.T("offer_new")), 52, Color.white, new Color32(0x7A, 0x08, 0x1C, 255), new Vector2(0, 2), new Vector2(740, 90)), 700f);
        Loop(rib, t => rib.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(t * 3.5f)));
        // the gift, with coins and emeralds floating round it
        var gift = UIKit.Icon("gift", win, Icons.Get("big_gift") ?? Icons.Get("gift"), new Vector2(-40, top - 470), 330).rectTransform;
        float gy = top - 470;
        Loop(gift, t => { gift.anchoredPosition = new Vector2(-40, gy + Mathf.Abs(Mathf.Sin(t * 2.8f)) * 16f); gift.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.5f) * 4f); });
        Floater(scene, Icons.Get("big_coin"), new Vector2(-350, 300), 96, -18); Floater(scene, Icons.Get("big_gem"), new Vector2(-300, 120), 86, 12);
        Floater(scene, Icons.Get("big_gem"), new Vector2(330, 360), 80, -10);
        // half off
        var off = Burst(win, new Vector2(270, top - 430), 270, 50);
        var pt = off.Find("p"); if (pt != null) pt.GetComponent<Text>().text = Loc.Lang == 0 ? "-%50" : "-50%";
        var mt = off.Find("m"); if (mt != null) mt.GetComponent<Text>().text = Upper(Loc.T("offer_off"));
        ShowTitle(win, Loc.T("pack_starter"), top);
        // what is in it
        LootRow(win, offer, new Vector2(0, -90), 170, 46, 250);
        // the price: the full one struck through, the offer's big
        var old = Chunky("old", win, Store.PriceText(full), 52, new Color(1, 1, 1, 0.85f), new Color32(0x8A, 0x14, 0x4A, 255), new Vector2(-190, -290), new Vector2(300, 70));
        UIKit.Panel("strike", win, MC, MC, new Vector2(-190, -290), new Vector2(Mathf.Min(260f, old.preferredWidth + 20f), 8), new Color32(0xF0, 0x2E, 0x46, 255), 4).rectTransform.localRotation = Quaternion.Euler(0, 0, -8);
        Chunky("new", win, Store.PriceText(offer), 86, new Color32(0xFF, 0xF0, 0x6A, 255), new Color32(0x86, 0x1C, 0x10, 255), new Vector2(150, -288), new Vector2(380, 110), new Color32(0xFF, 0xA8, 0x12, 255));
        Note("once", win, new Vector2(0, -380), new Vector2(720, 58), Loc.T("offer_once"), 30);
        offerWinT = UrgentNote(win, new Vector2(0, bot + 250), new Vector2(620, 76), OfferSeconds, 38);
        var buy = Pill("buy", win, new Vector2(0, bot + 120), new Vector2(660, 156), Store.PriceText(offer), () =>
            Store.Buy(offer, ok =>
            {
                if (!ok) { StoreFailed(); return; }
                Sfx.Unlock(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 40);
                Toast(Loc.T("pack_starter") + "!");
                Close();
            }));
        var brt = (RectTransform)buy.transform; Loop(brt, t => brt.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(t * 4.5f)));
        FrontX(win);
    }

    // ================================================================== season pass
    RectTransform seasonDot;

    void BuildSeasonButton()
    {
        RectTransform face;
        UIKit.Button("season", main, TL, TL, new Vector2(26, -1186), new Vector2(98, 98), UIKit.Blue, UIKit.BlueDark, 24, OpenSeason, out face);
        PassEmblem(face, new Vector2(0, -2), 88);
        seasonDot = UIKit.Icon("dot", face, UIKit.Dot, new Vector2(42, 40), 30, new Color(1f, 0.22f, 0.28f)).rectTransform;
        seasonDot.gameObject.SetActive(false);
    }

    void TickSeason()
    {
        if (seasonDot == null) return;
        bool ready = Season.Ready > 0;
        if (seasonDot.gameObject.activeSelf != ready) seasonDot.gameObject.SetActive(ready);
    }

    static Sprite RewardIcon(int[] r) { return r[0] == 0 ? Icons.Get("big_coins") ?? Icons.Get("coin") : r[0] == 1 ? Icons.Get("big_gems") ?? Icons.Get("gem") : r[0] == 2 ? UIKit.Bolt : Icons.Get("chest" + r[1]); }
    /// <summary>What a tier gives, in words ("50 Altın", "6 Zümrüt", "2x Üretim", "Tahta Sandık").</summary>
    static string RewardWords(int[] r)
    {
        string Cap(string w) => w.Length > 0 ? char.ToUpper(w[0], Loc.Culture) + w.Substring(1) : w;
        return r[0] == 0 ? Loc.Num(r[1] * Daily.CoinUnit) + " " + Cap(Loc.T("coins_word")) : r[0] == 1 ? r[1] + " " + Cap(Loc.T("gems_word")) : r[0] == 2 ? BoostName((Boost)r[1]) : ChestName((ChestKind)r[1]);
    }

    /// <summary>One reward card of a tier: the free one cool blue, the FarmPass one warm gold; its picture over its words.
    /// Collected: a green tick. Ready to collect: it glows. Not the player's yet (no FarmPass): a chain and a padlock.</summary>
    void PassCard(Transform row, float x, int[] r, bool paid, bool taken, bool open, bool locked)
    {
        Vector2 size = new Vector2(280, 132);
        var c = UIKit.Rect(paid ? "paid" : "free", row, MC, MC, new Vector2(x, 0), size);
        Color top = paid ? new Color32(0xFF, 0xDE, 0x7A, 255) : new Color32(0xEE, 0xF4, 0xFC, 255), bot = paid ? new Color32(0xF2, 0x96, 0x2A, 255) : new Color32(0xA6, 0xC2, 0xE8, 255);
        Color edge = paid ? new Color32(0xB8, 0x5A, 0x10, 255) : new Color32(0x4A, 0x6C, 0xA8, 255);
        if (open && !taken) { var glow = UIKit.Panel("glow", c, MC, MC, Vector2.zero, size + new Vector2(22, 22), new Color(1f, 0.95f, 0.5f, 0.8f), 30); Loop(glow, t => glow.color = new Color(1f, 0.95f, 0.5f, 0.45f + 0.35f * Mathf.Sin(t * 5f))); }
        UIKit.Panel("lip", c, MC, MC, new Vector2(0, -6), size, Shade(edge, 0.8f), 24);
        UIKit.Panel("rim", c, MC, MC, Vector2.zero, size, edge, 24);
        UIKit.Panel("body", c, MC, MC, Vector2.zero, size - new Vector2(10, 10), bot, 20);
        var tp = UIKit.Panel("top", c, MC, MC, new Vector2(0, 14), new Vector2(size.x - 10, size.y - 38), top, 20); tp.sprite = UIKit.Grad; tp.type = Image.Type.Simple;
        var ic = UIKit.Icon("i", c, RewardIcon(r), new Vector2(0, 16), r[0] == 3 ? 84 : r[0] == 2 ? 66 : 96);
        if (r[0] == 2) ic.color = UIKit.Orange;
        if (locked) ic.color = new Color(ic.color.r, ic.color.g, ic.color.b, 0.75f);
        Fit(Chunky("t", c, RewardWords(r), 28, Color.white, Shade(edge, 0.6f), new Vector2(0, -44), new Vector2(size.x - 16, 40)), size.x - 30);
        if (taken)
        {
            UIKit.Icon("okShadow", c, UIKit.Check, new Vector2(84, 10), 70, new Color(0.05f, 0.3f, 0.05f, 0.45f));
            UIKit.Icon("ok", c, UIKit.Check, new Vector2(80, 16), 70, new Color32(0x4C, 0xE0, 0x3C, 255));
        }
        else if (locked) UIKit.Icon("lock", c, Icons.Get("lock"), new Vector2(size.x * 0.5f - 18, size.y * 0.5f - 14), 58);
    }

    /// <summary>The FarmPass emblem: a gold-rimmed orange medal with a white star, two leaves over it and, when it is
    /// large enough to read, a red ribbon with "PASS" across its foot. Drawn from the kit's shapes, at any size.</summary>
    public static RectTransform PassEmblem(Transform parent, Vector2 pos, float size, bool dim = false)
    {
        var root = UIKit.Rect("emblem", parent, MC, MC, pos, new Vector2(size, size));
        Color rim = dim ? new Color32(0xC8, 0xC2, 0xB6, 255) : new Color32(0xFF, 0xD2, 0x3F, 255), body = dim ? new Color32(0xA9, 0xA2, 0x96, 255) : new Color32(0xFF, 0x8A, 0x1E, 255);
        UIKit.Icon("shadow", root, UIKit.Dot, new Vector2(0, -size * 0.05f), size * 0.98f, new Color(0.2f, 0.1f, 0.02f, 0.28f));
        for (int sx = -1; sx <= 1; sx += 2)
        {
            var leaf = UIKit.Icon("leaf", root, UIKit.Dot, new Vector2(sx * size * 0.2f, size * 0.42f), size, dim ? (Color)new Color32(0x9A, 0xA8, 0x94, 255) : (Color)new Color32(0x5C, 0xC6, 0x4E, 255));
            leaf.preserveAspect = false; leaf.rectTransform.sizeDelta = new Vector2(size * 0.42f, size * 0.22f); leaf.rectTransform.localRotation = Quaternion.Euler(0, 0, sx * -32f);
        }
        UIKit.Icon("rim", root, UIKit.Dot, Vector2.zero, size * 0.92f, rim);
        UIKit.Icon("body", root, UIKit.Dot, Vector2.zero, size * 0.76f, body);
        var gloss = UIKit.Icon("gloss", root, UIKit.Dot, new Vector2(-size * 0.1f, size * 0.15f), size, new Color(1f, 1f, 1f, 0.28f));
        gloss.preserveAspect = false; gloss.rectTransform.sizeDelta = new Vector2(size * 0.42f, size * 0.22f); gloss.rectTransform.localRotation = Quaternion.Euler(0, 0, 24f);
        UIKit.Icon("star", root, UIKit.Star, new Vector2(0, size * 0.03f), size * 0.5f, Color.white);
        if (size >= 110f)
        {
            var rb = UIKit.Panel("ribbon", root, MC, MC, new Vector2(0, -size * 0.36f), new Vector2(size * 0.92f, size * 0.25f), dim ? (Color)new Color32(0x8E, 0x88, 0x7E, 255) : (Color)new Color32(0xE8, 0x42, 0x5A, 255), size * 0.09f);
            UIKit.Panel("ribbonHi", rb.transform, MC, MC, new Vector2(0, size * 0.02f), new Vector2(size * 0.86f, size * 0.17f), dim ? (Color)new Color32(0xA4, 0x9E, 0x94, 255) : (Color)new Color32(0xFF, 0x5F, 0x76, 255), size * 0.07f);
            UIKit.Label("t", rb.transform, "PASS", Mathf.RoundToInt(size * 0.17f), Color.white, TextAnchor.MiddleCenter, new Vector2(0, size * 0.01f), new Vector2(size * 0.9f, size * 0.25f));
        }
        return root;
    }

    public void OpenSeason() { BuildSeason(); }

    const float PassPitch = 146f;

    /// <summary>
    /// The FarmPass window: a wooden "FARM PASS" sign, the season and the days left, a bar to the next tier with a star,
    /// the thing of the week on a rainbow-edged strip, then the board: free rewards on a blue side, FarmPass rewards on an
    /// orange side and the tiers down the middle on gold medals ("Seviye 1"), chained to the FarmPass reward while the pass
    /// is not the player's. The list scrolls; under it the subscription's terms, then "collect" and the pass's price.
    /// </summary>
    void BuildSeason()
    {
        Season.Refresh();
        var d = Save.D;
        float h = 1560;
        var win = Open("season", null, h);
        Color brown = new Color32(0x5E, 0x32, 0x14, 255), gold = new Color32(0xFF, 0xD2, 0x3A, 255);
        // the sign
        var sign = UIKit.Rect("sign", win, TC, MC, new Vector2(0, 40), new Vector2(620, 124));
        UIKit.Panel("lip", sign, MC, MC, new Vector2(0, -8), new Vector2(600, 118), new Color32(0x4E, 0x28, 0x0E, 255), 34);
        UIKit.Panel("face", sign, MC, MC, Vector2.zero, new Vector2(600, 114), new Color32(0x8E, 0x50, 0x22, 255), 34);
        UIKit.Panel("inner", sign, MC, MC, new Vector2(0, -2), new Vector2(560, 84), new Color32(0xA4, 0x60, 0x2C, 255), 26);
        UIKit.Panel("grain", sign, MC, MC, new Vector2(-40, 36), new Vector2(440, 6), new Color(1f, 0.85f, 0.6f, 0.3f), 3);
        Fit(Chunky("t", sign, "FARM PASS", 66, new Color32(0xFF, 0xF0, 0x6A, 255), new Color32(0x4E, 0x28, 0x0E, 255), new Vector2(0, 2), new Vector2(600, 90), new Color32(0xFF, 0xA8, 0x12, 255)), 520f);
        Vine(sign, new Vector2(-290, 44), -1, 1); Vine(sign, new Vector2(290, 44), 1, 1); Vine(sign, new Vector2(-290, -44), -1, -1); Vine(sign, new Vector2(290, -44), 1, -1);
        // the season, the days left, the bar to the next tier
        Top(Chunky("season", win, Upper(Loc.T("season") + " " + Season.Number), 44, brown, new Color32(0xFF, 0xF4, 0xDC, 255), Vector2.zero, new Vector2(820, 56)).rectTransform, 0, -116);
        Top(UIKit.Label("left", win, string.Format(Loc.T("season_left"), Season.DaysLeft), 30, brown, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(820, 40)).rectTransform, 0, -160);
        int tier = Season.Tier;
        var bar = UIKit.Panel("bar", win, TC, TC, new Vector2(20, -190), new Vector2(680, 46), new Color32(0x4E, 0x28, 0x0E, 255), 23).transform;
        UIKit.Panel("in", bar, MC, MC, Vector2.zero, new Vector2(670, 36), new Color32(0x7A, 0x4A, 0x2A, 255), 18);
        var fill = UIKit.Panel("fill", bar, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(5, 0), new Vector2(Mathf.Max(36, 670 * Season.TierFraction), 36), gold, 18);
        var fg = UIKit.Panel("fillHi", fill.transform, TC, TC, new Vector2(0, -3), new Vector2(Mathf.Max(26, 670 * Season.TierFraction - 10), 12), new Color(1, 1, 1, 0.35f), 6); fg.rectTransform.anchorMin = new Vector2(0, 1); fg.rectTransform.anchorMax = new Vector2(1, 1); fg.rectTransform.sizeDelta = new Vector2(-10, 12);
        Chunky("t", bar, tier >= Balance.SeasonTiers ? Loc.T("max") : (d.seasonXp % Balance.SeasonXpPerTier) + "/" + Balance.SeasonXpPerTier, 30, Color.white, brown, new Vector2(0, 1), new Vector2(660, 44));
        var star = UIKit.Icon("star", bar, UIKit.Star, new Vector2(-350, 2), 86, gold).rectTransform;
        Loop(star, t => star.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2f) * 8f));
        // the thing of the week, on a strip with rainbow ends
        Item week;
        if (Season.WeekItem(out week))
        {
            var wk = UIKit.Panel("week", win, TC, TC, new Vector2(0, -248), new Vector2(820, 58), new Color32(0xEE, 0xE6, 0xF8, 255), 16).transform;
            Color[] bow = { new Color32(0xB0, 0x5C, 0xF0, 255), new Color32(0xFF, 0x6F, 0xA8, 255), new Color32(0xFF, 0xB2, 0x1E, 255), new Color32(0x4C, 0xD0, 0x5A, 255), new Color32(0x3A, 0xA8, 0xF0, 255) };
            for (int i = 0; i < 5; i++)
            {
                UIKit.Panel("bowL", wk, MC, MC, new Vector2(-400 + i * 12, 0), new Vector2(14, 58), bow[i], 4);
                UIKit.Panel("bowR", wk, MC, MC, new Vector2(400 - i * 12, 0), new Vector2(14, 58), bow[4 - i], 4);
            }
            UIKit.Icon("i", wk, Icons.Of(week), new Vector2(-300, 0), 54);
            UIKit.Label("t", wk, Loc.T("week_item") + "  +%" + Mathf.RoundToInt(Balance.WeekItemBonus * 100f), 30, new Color32(0x3A, 0x2A, 0x5A, 255), TextAnchor.MiddleCenter, new Vector2(30, 1), new Vector2(600, 50));
        }
        // the board: blue for the free rewards, orange for the FarmPass ones
        bool pass = Season.HasPass;
        const float boardTop = -318f, headH = 70f, viewH = 6 * PassPitch;
        float boardH = headH + viewH + 16;
        UIKit.Panel("boardRim", win, TC, TC, new Vector2(0, boardTop + 6), new Vector2(852, boardH + 12), new Color32(0x6A, 0x4A, 0x2A, 255), 30);
        UIKit.Panel("boardL", win, TC, TC, new Vector2(-210, boardTop), new Vector2(420, boardH), new Color32(0x5C, 0x8C, 0xD2, 255), 26);
        UIKit.Panel("boardR", win, TC, TC, new Vector2(210, boardTop), new Vector2(420, boardH), new Color32(0xEC, 0x82, 0x34, 255), 26);
        var shL = UIKit.Panel("boardLHi", win, TC, TC, new Vector2(-210, boardTop), new Vector2(420, 160), new Color(1, 1, 1, 0.18f), 26); shL.sprite = UIKit.Grad; shL.type = Image.Type.Simple;
        var shR = UIKit.Panel("boardRHi", win, TC, TC, new Vector2(210, boardTop), new Vector2(420, 160), new Color(1, 1, 1, 0.18f), 26); shR.sprite = UIKit.Grad; shR.type = Image.Type.Simple;
        Top(Chunky("hf", win, Upper(Loc.T("season_free")), 40, Color.white, new Color32(0x2A, 0x4A, 0x8A, 255), Vector2.zero, new Vector2(400, 56)).rectTransform, -210, boardTop - 36);
        Top(Chunky("hp", win, Loc.T("season_pass"), 40, new Color32(0xFF, 0xF4, 0xB0, 255), new Color32(0x8A, 0x3A, 0x08, 255), Vector2.zero, new Vector2(400, 56)).rectTransform, 210, boardTop - 36);
        // every tier, in a list that scrolls: it opens at the first one with something left to collect, and the ones
        // before it (already collected) are a pull away
        var view = UIKit.Rect("view", win, TC, TC, new Vector2(0, boardTop - headH), new Vector2(840, viewH));
        UIKit.Img(view, null, new Color(0, 0, 0, 0), true);
        view.gameObject.AddComponent<RectMask2D>();
        var list = UIKit.Rect("list", view, TC, TC, Vector2.zero, new Vector2(840, Balance.SeasonTiers * PassPitch));
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view; scroll.content = list; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic; scroll.elasticity = 0.08f; scroll.scrollSensitivity = 60; scroll.decelerationRate = 0.12f;
        int first = Mathf.Clamp(Mathf.Min(d.seasonFree, pass ? d.seasonPaid : d.seasonFree), 0, Balance.SeasonTiers - 6);
        Vector2 at = new Vector2(0, first * PassPitch);
        list.anchoredPosition = at;
        if (!quiet)
        {
            // (not while the window pops in: the list would be pushed about)
            scroll.enabled = false;
            Tw.After(0.34f, () => { if (list != null) { list.anchoredPosition = at; scroll.velocity = Vector2.zero; scroll.enabled = true; } }, list);
        }
        // the track down the middle: a blue and an orange stripe
        UIKit.Panel("trackL", list, TC, TC, new Vector2(-9, 0), new Vector2(16, Balance.SeasonTiers * PassPitch), new Color32(0x3A, 0x9A, 0xF0, 255), 6);
        UIKit.Panel("trackR", list, TC, TC, new Vector2(9, 0), new Vector2(16, Balance.SeasonTiers * PassPitch), new Color32(0xFF, 0x9A, 0x2A, 255), 6);
        UIKit.Panel("trackMid", list, TC, TC, Vector2.zero, new Vector2(6, Balance.SeasonTiers * PassPitch), new Color32(0xFF, 0xF0, 0xA0, 255), 3);
        for (int i = 0; i < Balance.SeasonTiers; i++)
        {
            var row = UIKit.Rect("tier", list, TC, MC, new Vector2(0, -PassPitch * 0.5f - i * PassPitch), new Vector2(840, PassPitch));
            bool reached = i < tier;
            // a chain from the medal to a FarmPass reward that is not the player's
            PassCard(row, -212, Balance.SeasonFree(i), false, i < d.seasonFree, reached, false);
            PassCard(row, 212, Balance.SeasonPaid(i), true, pass && i < d.seasonPaid, pass && reached, !pass);
            if (!pass) for (int k = 0; k < 5; k++) UIKit.Icon("link", row, UIKit.RingSp, new Vector2(44 + k * 17, (k % 2) * 3f), 24, new Color32(0x9A, 0x9E, 0xAA, 255));
            // the medal: "Seviye" over the tier's number
            Color mc = reached ? gold : (Color)new Color32(0xC8, 0xC2, 0xB6, 255);
            UIKit.Icon("mRim", row, UIKit.Dot, Vector2.zero, 96, reached ? (Color)new Color32(0xC0, 0x7A, 0x08, 255) : new Color32(0x8E, 0x88, 0x7E, 255));
            UIKit.Icon("m", row, UIKit.Dot, new Vector2(0, 2), 84, mc);
            UIKit.Label("lv", row, Loc.T("tier_word"), 17, brown, TextAnchor.MiddleCenter, new Vector2(0, 22), new Vector2(84, 24));
            Chunky("n", row, (i + 1).ToString(), 38, Color.white, reached ? (Color)new Color32(0xA0, 0x5A, 0x08, 255) : new Color32(0x6E, 0x68, 0x5E, 255), new Vector2(0, -8), new Vector2(84, 48));
        }
        // the subscription's terms (or, for a subscriber, the way to cancel it)
        float noteY = boardTop - boardH - 46;
        bool subbed = Season.Subscribed && !Paradise.On;
        if (subbed && Application.platform == RuntimePlatform.Android)
        {
            RectTransform mf;
            UIKit.Button("manage", win, TC, TC, new Vector2(0, noteY + 30), new Vector2(460, 70), UIKit.Grey, UIKit.GreyDark, 24, () =>
                Application.OpenURL("https://play.google.com/store/account/subscriptions?sku=farmpass&package=" + Application.identifier), out mf);
            UIKit.Label("t", mf, Loc.T("sub_manage"), 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(440, 50));
        }
        else if (!pass)
        {
            var sub = UIKit.Label("sub", win, Loc.T("sub_note"), 25, brown, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(820, 70));
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;
            Top(sub.rectTransform, 0, noteY);
        }
        // collect, and the pass's price
        int ready = Season.Ready;
        float by = -h * 0.5f + 110;
        Button cb = ready > 0 ? Pill("claim", win, new Vector2(pass ? 0 : -212, by), new Vector2(pass ? 560 : 400, 136), Upper(Loc.T("claim")) + "  (" + ready + ")", null) : null;
        if (cb == null)
        {
            RectTransform gf;
            cb = UIKit.Button("claim", win, MC, MC, new Vector2(pass ? 0 : -212, by), new Vector2(pass ? 560 : 400, 136), UIKit.Grey, UIKit.GreyDark, 68, null, out gf);
            Chunky("t", gf, Upper(Loc.T("claim")), 56, Color.white, UIKit.GreyDark, new Vector2(0, 2), new Vector2(380, 80));
        }
        cb.onClick.AddListener(() =>
        {
            int n = Season.ClaimAll();
            if (n <= 0) { Sfx.Error(); Toast(Loc.T("season_none")); return; }
            Sfx.Unlock(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 40);
            Toast(string.Format(Loc.T("season_got"), n));
            Reopen(BuildSeason);
        });
        for (int sx = -1; sx <= 1; sx += 2) { var lf = UIKit.Icon("leaf", cb.transform, UIKit.Dot, new Vector2(sx * ((pass ? 280 : 200) + 6), -10), 10, Leaf); lf.preserveAspect = false; lf.rectTransform.sizeDelta = new Vector2(56, 30); lf.rectTransform.localRotation = Quaternion.Euler(0, 0, sx * -30f); lf.transform.SetAsFirstSibling(); }
        if (!pass)
        {
            Pack p = Store.Find("farmpass");
            var pb = Pill("pass", win, new Vector2(212, by), new Vector2(400, 136), "", () =>
                Store.Buy(p, ok =>
                {
                    if (!ok) { StoreFailed(); return; }
                    Sfx.Unlock(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 40);
                    Toast(Loc.T("pack_season") + "!");
                    if (popupKind == "season") Reopen(BuildSeason);
                }), true);
            var face = pb.transform.Find("face");
            Fit(Chunky("p", face, Store.PriceText(p), 40, Color.white, new Color32(0x8A, 0x4A, 0x00, 255), new Vector2(0, 20), new Vector2(380, 54)), 350f);
            Chunky("n", face, Loc.T("pack_season"), 36, Color.white, new Color32(0x8A, 0x4A, 0x00, 255), new Vector2(0, -24), new Vector2(380, 50));
            UIKit.Icon("star", pb.transform, UIKit.Star, new Vector2(180, 54), 60, gold);
            for (int sx = -1; sx <= 1; sx += 2) { var lf = UIKit.Icon("leaf", pb.transform, UIKit.Dot, new Vector2(sx * 206, -10), 10, Leaf); lf.preserveAspect = false; lf.rectTransform.sizeDelta = new Vector2(56, 30); lf.rectTransform.localRotation = Quaternion.Euler(0, 0, sx * -30f); lf.transform.SetAsFirstSibling(); }
        }
    }

    // ================================================================== rebirth
    /// <summary>Opens the question before a rebirth (the test bot calls it; in the game it is a row in Settings).</summary>
    public void AskPrestige() { ConfirmPrestige(); }

    void ConfirmPrestige()
    {
        var win = Open("confirm", Loc.T("prestige"), 900);
        Top(UIKit.Label("q", win, string.Format(Loc.T("prestige_q"), Mathf.RoundToInt(Balance.PrestigeBonus * 100f), Balance.PrestigeGems), 34, UIKit.Ink, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(820, 520)).rectTransform, 0, -380);
        RectTransform f;
        UIKit.Button("no", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-212, 56), new Vector2(400, 124), UIKit.Grey, UIKit.GreyDark, 30, BuildSettings, out f);
        UIKit.Label("t", f, Loc.T("cancel"), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(390, 60));
        UIKit.Button("yes", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(212, 56), new Vector2(400, 124), UIKit.Orange, UIKit.OrangeDark, 30, () => { if (!Prestige.Do()) { Sfx.Error(); BuildSettings(); } }, out f);
        UIKit.Label("t", f, Loc.T("prestige_btn"), 46, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(390, 60));
    }
}
