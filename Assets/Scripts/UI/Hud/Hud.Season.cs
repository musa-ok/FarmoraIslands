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
        if (offerWinT != null && popupKind == "offer") offerWinT.text = left;
        var g = Game.I;
        if (!Save.D.offerSeen && g.state == Game.State.Playing && !PopupOpen && !AdShowing && !g.rig.Peeking && Offline.PendingCoins <= 0 && Tutorial.Step >= 2) OpenOffer();
    }

    public void OpenOffer()
    {
        if (!OfferActive) return;
        Save.D.offerSeen = true; Save.Dirty();
        Pack offer = Store.Find("starter_offer"), full = Store.Find("starter");
        var win = Open("offer", Loc.T("offer_title"), 900);
        UIKit.Icon("gift", win, Icons.Get("gift"), new Vector2(0, 230), 250);
        var tag = UIKit.Panel("tag", win, MC, MC, new Vector2(250, 300), new Vector2(190, 84), UIKit.Pink, 30);
        tag.transform.localRotation = Quaternion.Euler(0, 0, -12);
        UIKit.Label("t", tag.transform, "-%50", 46, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(180, 60));
        UIKit.Label("c", win, PackInfo(offer), 38, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, 50), new Vector2(820, 100));
        UIKit.Label("o", win, Store.PriceText(full), 44, new Color32(0x9A, 0x8A, 0x78, 255), TextAnchor.MiddleCenter, new Vector2(-150, -50), new Vector2(300, 60));
        UIKit.Panel("strike", win, MC, MC, new Vector2(-150, -50), new Vector2(190, 6), UIKit.Pink, 3);
        UIKit.Label("n", win, Store.PriceText(offer), 72, UIKit.Orange, TextAnchor.MiddleCenter, new Vector2(130, -48), new Vector2(360, 90)).gameObject.AddComponent<Outline>().effectColor = UIKit.OrangeDark;
        var strip = UIKit.Panel("left", win, MC, MC, new Vector2(0, -160), new Vector2(520, 76), new Color32(0xFF, 0xE9, 0xC4, 255), 30).transform;
        UIKit.Icon("i", strip, UIKit.Clock, new Vector2(-200, 0), 48, UIKit.Pink);
        UIKit.Label("t", strip, Loc.T("offer_left"), 30, Soil, TextAnchor.MiddleLeft, new Vector2(-40, 1), new Vector2(260, 44));
        offerWinT = UIKit.Label("c", strip, LongClock(OfferSeconds), 40, UIKit.Ink, TextAnchor.MiddleRight, new Vector2(150, 1), new Vector2(200, 50));
        RectTransform f;
        UIKit.Button("buy", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(520, 130), UIKit.Green, UIKit.GreenDark, 32, () =>
            Store.Buy(offer, ok =>
            {
                if (!ok) { Sfx.Error(); Toast(Loc.T("store_soon")); return; }
                Sfx.Unlock(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 40);
                Toast(Loc.T("pack_starter") + "!");
                Close();
            }), out f);
        UIKit.Label("t", f, Loc.T("buy") + "  " + Store.PriceText(offer), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(500, 64));
    }

    // ================================================================== season pass
    RectTransform seasonDot;

    void BuildSeasonButton()
    {
        RectTransform face;
        UIKit.Button("season", main, TL, TL, new Vector2(26, -1186), new Vector2(98, 98), UIKit.Orange, UIKit.OrangeDark, 24, OpenSeason, out face);
        UIKit.Icon("i", face, UIKit.Star, Vector2.zero, 74);
        seasonDot = UIKit.Icon("dot", face, UIKit.Dot, new Vector2(42, 40), 30, new Color(1f, 0.22f, 0.28f)).rectTransform;
        seasonDot.gameObject.SetActive(false);
    }

    void TickSeason()
    {
        if (seasonDot == null) return;
        bool ready = Season.Ready > 0;
        if (seasonDot.gameObject.activeSelf != ready) seasonDot.gameObject.SetActive(ready);
    }

    static Sprite RewardIcon(int[] r) { return r[0] == 0 ? Icons.Get("coin") : r[0] == 1 ? Icons.Get("gem") : r[0] == 2 ? UIKit.Bolt : Icons.Get("chest" + r[1]); }
    static string RewardText(int[] r) { return r[0] == 0 ? Loc.Num(r[1] * Daily.CoinUnit) : r[0] == 1 ? r[1].ToString() : r[0] == 2 ? BoostName((Boost)r[1]) : ""; }

    /// <summary>One reward cell of a tier: what it is and whether it was collected, can be, or is still closed.</summary>
    void SeasonCell(Transform row, float x, int[] r, bool taken, bool open, bool locked)
    {
        var cell = UIKit.Panel("cell", row, MC, MC, new Vector2(x, 0), new Vector2(300, 104), taken ? CardDone : open ? new Color32(0xFF, 0xF3, 0xB0, 255) : new Color32(0xF2, 0xEC, 0xE0, 255), 26).transform;
        var ic = UIKit.Icon("i", cell, RewardIcon(r), new Vector2(-92, 0), 74);
        if (r[0] == 2) ic.color = UIKit.Orange;
        string text = RewardText(r);
        if (text != "") UIKit.Label("t", cell, text, text.Length > 7 ? 26 : 36, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(40, 1), new Vector2(190, 50));
        if (taken) UIKit.Icon("ok", cell, UIKit.Check, new Vector2(112, 0), 52, UIKit.Green);
        else if (locked) { ic.color = new Color(ic.color.r, ic.color.g, ic.color.b, 0.45f); UIKit.Icon("lock", cell, Icons.Get("lock"), new Vector2(112, 0), 56); }
    }

    public void OpenSeason() { BuildSeason(); }

    void BuildSeason()
    {
        Season.Refresh();
        var d = Save.D;
        var win = Open("season", Loc.T("season") + " " + Season.Number, 1340);
        // the days left and how far the next tier is
        Top(UIKit.Label("left", win, string.Format(Loc.T("season_left"), Season.DaysLeft), 32, Soil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(820, 44)).rectTransform, 0, -96);
        int tier = Season.Tier;
        var bar = UIKit.Panel("bar", win, TC, TC, new Vector2(0, -150), new Vector2(700, 40), new Color32(0xE4, 0xDC, 0xCC, 255), 20).transform;
        var fill = UIKit.Panel("fill", bar, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(Mathf.Max(32, 692 * Season.TierFraction), 32), UIKit.Orange, 16);
        UIKit.Label("t", bar, tier >= Balance.SeasonTiers ? Loc.T("max") : (d.seasonXp % Balance.SeasonXpPerTier) + " / " + Balance.SeasonXpPerTier, 26, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(680, 40));
        // the thing of the week
        Item week;
        if (Season.WeekItem(out week))
        {
            var wk = UIKit.Panel("week", win, TC, TC, new Vector2(0, -218), new Vector2(820, 70), new Color32(0xD8, 0xF0, 0xF6, 255), 30).transform;
            UIKit.Icon("i", wk, Icons.Of(week), new Vector2(-350, 0), 64);
            UIKit.Label("t", wk, Loc.T("week_item") + "  +%" + Mathf.RoundToInt(Balance.WeekItemBonus * 100f), 32, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(40, 1), new Vector2(680, 50));
        }
        // column heads
        Top(UIKit.Label("hf", win, Loc.T("season_free"), 30, Soil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(300, 40)).rectTransform, -66, -296);
        Top(UIKit.Label("hp", win, Loc.T("season_pass"), 30, UIKit.Orange, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(300, 40)).rectTransform, 252, -296);
        // six tiers: from the first one with something left to collect
        bool pass = Season.HasPass;
        int first = Mathf.Clamp(Mathf.Min(d.seasonFree, pass ? d.seasonPaid : d.seasonFree), 0, Balance.SeasonTiers - 6);
        for (int k = 0; k < 6; k++)
        {
            int i = first + k;
            var row = UIKit.Panel("tier", win, TC, TC, new Vector2(0, -386 - k * 118), new Vector2(820, 110), i < tier ? CardOn : CardOff, 28).transform;
            var badge = UIKit.Icon("b", row, UIKit.Dot, new Vector2(-350, 0), 84, i < tier ? UIKit.Orange : (Color)new Color32(0xB8, 0xB0, 0xA4, 255));
            UIKit.Label("n", badge.transform, (i + 1).ToString(), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(84, 60));
            SeasonCell(row, -66, Balance.SeasonFree(i), i < d.seasonFree, i < tier, false);
            SeasonCell(row, 252, Balance.SeasonPaid(i), pass && i < d.seasonPaid, pass && i < tier, !pass);
        }
        RectTransform f;
        int ready = Season.Ready;
        UIKit.Button("claim", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(pass ? 0 : -212, 56), new Vector2(pass ? 560 : 400, 124), ready > 0 ? UIKit.Green : UIKit.Grey, ready > 0 ? UIKit.GreenDark : UIKit.GreyDark, 30, () =>
        {
            int n = Season.ClaimAll();
            if (n <= 0) { Sfx.Error(); Toast(Loc.T("season_none")); return; }
            Sfx.Unlock(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 40);
            Toast(string.Format(Loc.T("season_got"), n));
            Reopen(BuildSeason);
        }, out f);
        UIKit.Label("t", f, Loc.T("claim") + (ready > 0 ? "  (" + ready + ")" : ""), 46, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(380, 60));
        if (!pass)
        {
            Pack p = Store.Find("season");
            UIKit.Button("pass", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(212, 56), new Vector2(400, 124), UIKit.Orange, UIKit.OrangeDark, 30, () =>
                Store.Buy(p, ok =>
                {
                    if (!ok) { Sfx.Error(); Toast(Loc.T("store_soon")); return; }
                    Sfx.Unlock(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 40);
                    Toast(Loc.T("pack_season") + "!");
                    if (popupKind == "season") Reopen(BuildSeason);
                }), out f);
            UIKit.Label("t", f, Loc.T("pack_season"), 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 24), new Vector2(390, 44));
            UIKit.Label("p", f, Store.PriceText(p), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0, -22), new Vector2(390, 50));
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
