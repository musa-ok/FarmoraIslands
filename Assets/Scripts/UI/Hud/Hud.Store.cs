using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ================================================================== packs (real money)
    public void OpenPacks() { storeScroll = 0f; storeJump = null; BuildPacks(); }
    /// <summary>Opens the store at one of its sections ("coins": the coin packs).</summary>
    public void OpenStore(string section) { storeScroll = 0f; storeJump = section; BuildPacks(); }
    string storeJump;

    static string PackInfo(Pack p)
    {
        var parts = new List<string>();
        if (p.gems > 0) parts.Add(Loc.Num(p.gems) + " " + Loc.T("gems_word"));
        if (p.coins > 0) parts.Add(Loc.Num(Store.CoinsOf(p)) + " " + Loc.T("coins_word"));
        if (p.costume >= 0) parts.Add(Character.NameOf(Character.Costumes[p.costume]));
        if (p.noAds) parts.Add(Loc.T("noads_info"));
        return string.Join(" + ", parts.ToArray());
    }

    float storeScroll;          // how far down the store was scrolled: kept when it is drawn again after a purchase

    /// <summary>
    /// The store: everything that is bought with real money, in one window that scrolls. Each thing is a card with its
    /// picture, what is in it and its price button under it. First the free emeralds for an ad, then the bundles
    /// (the starter pack and three packs of emeralds + coins + boosts), the emerald packs, the coin packs, and the
    /// special ones: no ads, the season pass, the unicorn, the piggy bank. The discounted starter offer is not listed:
    /// it is the starter pack itself at a lower price, and comes up by itself for a limited time.
    /// </summary>
    void BuildPacks()
    {
        var win = Open("packs", Loc.T("packs"), 1560);
        const float viewW = 868f, viewH = 1420f, cardW = 414f, gap = 16f;
        var view = UIKit.Rect("view", win, TC, TC, new Vector2(0, -92), new Vector2(viewW, viewH));
        UIKit.Img(view, null, new Color(0, 0, 0, 0), true);
        view.gameObject.AddComponent<RectMask2D>();
        var content = UIKit.Rect("content", view, TC, TC, Vector2.zero, new Vector2(viewW, viewH));
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view; scroll.content = content; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic; scroll.elasticity = 0.08f; scroll.scrollSensitivity = 60; scroll.decelerationRate = 0.12f;
        scroll.onValueChanged.AddListener(v => storeScroll = content.anchoredPosition.y);
        float y = -6f;

        // ---- free emeralds for watching an ad
        {
            int left = Daily.FreeGemsLeft;
            var row = UIKit.Panel("free", content, TC, TC, new Vector2(0, y), new Vector2(cardW * 2 + gap, 130), new Color32(0xBF, 0xE8, 0xFF, 255), 32).transform;
            UIKit.Panel("face", row, MC, MC, new Vector2(0, 4), new Vector2(cardW * 2 + gap - 8, 118), new Color32(0xE4, 0xF6, 0xFF, 255), 28);
            UIKit.Icon("i", row, Icons.Get("gem"), new Vector2(-350, 2), 100);
            UIKit.Label("t", row, Loc.T("free_gems") + "  +" + Daily.FreeGemAmount, 40, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-40, 20), new Vector2(480, 50));
            UIKit.Label("s", row, left > 0 ? left + " / " + Daily.MaxFreeGems : Loc.T("come_back"), 28, Soil, TextAnchor.MiddleLeft, new Vector2(-40, -26), new Vector2(480, 40));
            if (left > 0)
            {
                RectTransform f;
                UIKit.Button("watch", row, MC, MC, new Vector2(294, 0), new Vector2(210, 92), UIKit.Blue, UIKit.BlueDark, 26, () =>
                    Ads.ShowRewarded("gems", () => { Daily.UseFreeGem(); Reward(0, Daily.FreeGemAmount); if (popupKind == "packs") Reopen(BuildPacks); }), out f);
                UIKit.Icon("ad", f, UIKit.Play, new Vector2(-66, 0), 38);
                UIKit.Label("t", f, Loc.T("watch"), 38, Color.white, TextAnchor.MiddleCenter, new Vector2(20, 2), new Vector2(150, 56));
            }
            y -= 130 + gap;
        }

        // ---- the sections
        var bundles = new List<Pack>(); var gems = new List<Pack>(); var coins = new List<Pack>(); var special = new List<Pack>(); var tickets = new List<Pack>();
        foreach (var p in Store.Packs)
        {
            if (p.id == "starter_offer" || p.deal) continue;
            if (p.paradise) { if (Paradise.Sold || Store.Owned(p)) special.Insert(0, p); continue; }      // (only where the store sells it)
            if (p.tickets > 0) tickets.Add(p);
            else if (p.id == "starter" || p.boosts > 0) bundles.Add(p);
            else if (p.noAds || p.season || p.pet >= 0 || p.piggy || p.vehicle >= 0) special.Add(p);
            else if (p.gems > 0) gems.Add(p);
            else if (p.coins > 0) coins.Add(p);
        }
        y = StoreSection(content, y, Loc.T("store_bundles"), bundles, 500f, cardW, gap, new Color32(0xFF, 0xC6, 0xD9, 255));
        y = StoreSection(content, y, Loc.T("store_tickets"), tickets, 392f, cardW, gap, new Color32(0xE2, 0xD2, 0xFF, 255));
        y = StoreSection(content, y, Loc.T("pack_gems"), gems, 392f, cardW, gap, new Color32(0xBF, 0xF0, 0xD2, 255));
        float coinsAt = -y;
        y = StoreSection(content, y, Loc.T("pack_coins"), coins, 392f, cardW, gap, new Color32(0xFF, 0xE2, 0x8A, 255));
        y = StoreSection(content, y, Loc.T("store_special"), special, 430f, cardW, gap, new Color32(0xD9, 0xCB, 0xFF, 255));
        content.sizeDelta = new Vector2(viewW, -y + 10f);
        if (storeJump == "coins") { storeScroll = coinsAt; storeJump = null; }
        Vector2 at = new Vector2(0, Mathf.Clamp(storeScroll, 0f, Mathf.Max(0f, -y + 10f - viewH)));
        content.anchoredPosition = at;
        if (!quiet)
        {
            // while the window pops in (it grows from nothing) the list must not be pushed about: scrolling starts once it stands
            scroll.enabled = false;
            Tw.After(0.34f, () => { if (content != null) { content.anchoredPosition = at; scroll.velocity = Vector2.zero; scroll.enabled = true; } }, content);
        }
    }

    /// <summary>A heading and its cards, two to a row. Returns where the next thing goes.</summary>
    float StoreSection(RectTransform content, float y, string title, List<Pack> packs, float cardH, float cardW, float gap, Color band)
    {
        if (packs.Count == 0) return y;
        y -= 8f;
        var head = UIKit.Rect("head", content, TC, TC, new Vector2(0, y), new Vector2(cardW * 2 + gap, 64));
        UIKit.Panel("line", head, MC, MC, new Vector2(0, -2), new Vector2(cardW * 2 + gap, 6), new Color32(0xE6, 0xCF, 0xA6, 255), 3);
        var tag = UIKit.Panel("tag", head, MC, MC, Vector2.zero, new Vector2(40, 58), new Color32(0x8A, 0x55, 0x24, 255), 29);
        var tl = UIKit.Label("t", tag.transform, title, 36, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(600, 58));
        tag.rectTransform.sizeDelta = new Vector2(tl.preferredWidth + 70f, 58);
        y -= 64 + gap;
        for (int i = 0; i < packs.Count; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * (cardW + gap) * 0.5f;
            if (packs.Count % 2 == 1 && i == packs.Count - 1) x = 0;            // an odd one out sits in the middle
            StoreCard(content, new Vector2(x, y), cardW, cardH, packs[i], band);
            if (i % 2 == 1 || i == packs.Count - 1) y -= cardH + gap;
        }
        return y;
    }

    /// <summary>One thing for sale: a coloured top with its picture, its name, what is in it, and its price button under it.</summary>
    void StoreCard(RectTransform content, Vector2 pos, float w, float h, Pack p, Color band)
    {
        var g = Game.I;
        bool owned = Store.Owned(p), bundle = p.boosts > 0 || p.id == "starter";
        bool ready = !p.piggy || Store.PiggyReady;
        var card = UIKit.Panel("card", content, TC, TC, pos, new Vector2(w, h), new Color32(0xE6, 0xCF, 0xA6, 255), 34).transform;
        card.gameObject.name = "card_" + p.id;
        UIKit.Panel("face", card, MC, MC, new Vector2(0, 4), new Vector2(w - 8, h - 12), owned ? new Color32(0xEE, 0xEA, 0xE2, 255) : new Color32(0xFF, 0xF6, 0xE4, 255), 30);
        float topH = bundle ? 190f : 170f;
        UIKit.Panel("band", card, TC, TC, new Vector2(0, -10), new Vector2(w - 22, topH), owned ? new Color32(0xDD, 0xD8, 0xCE, 255) : band, 26);
        var shine = UIKit.Panel("shine", card, TC, TC, new Vector2(0, -16), new Vector2(w - 40, topH * 0.45f), new Color(1f, 1f, 1f, 0.45f), 20);
        shine.sprite = UIKit.Grad; shine.type = Image.Type.Simple;
        // the picture
        Vector2 picAt = new Vector2(0, h * 0.5f - 10f - topH * 0.5f);
        if (bundle)
        {
            UIKit.Icon("coin", card, Icons.Get("coin"), picAt + new Vector2(-92, -16), 118);
            UIKit.Icon("gem", card, Icons.Get("gem"), picAt + new Vector2(88, -10), 128);
            UIKit.Icon("gift", card, Icons.Get("gift"), picAt + new Vector2(0, 6), 168);
        }
        else if (p.paradise)
        {
            UIKit.Icon("coin", card, Icons.Get("coin"), picAt + new Vector2(-92, -16), 118);
            UIKit.Icon("gem", card, Icons.Get("gem"), picAt + new Vector2(88, -10), 128);
            UIKit.Icon("gift", card, Icons.Get("gift"), picAt + new Vector2(0, 6), 168);
            var inf = UIKit.Label("inf", card, "∞", 96, Color.white, TextAnchor.MiddleCenter, picAt + new Vector2(0, -52), new Vector2(160, 110));
            inf.gameObject.AddComponent<Outline>().effectColor = new Color32(0x8A, 0x55, 0x24, 255);
        }
        else if (p.noAds) { UIKit.Icon("pic", card, UIKit.Dot, picAt, 138, UIKit.Pink); UIKit.Icon("x", card, UIKit.Cross, picAt, 84, Color.white); }
        else if (p.season) PassEmblem(card, picAt, 150);
        else if (p.pet >= 0) UIKit.Icon("pic", card, Icons.Get("pet" + p.pet), picAt, 160);
        else if (p.vehicle >= 0) UIKit.Icon("pic", card, Icons.Get("veh" + p.vehicle), picAt, 168);
        else if (p.piggy) UIKit.Icon("pic", card, Icons.Get("piggy"), picAt, 156);
        else if (p.tickets > 0)
        {
            int n = p.tickets >= 100 ? 4 : p.tickets >= 25 ? 3 : p.tickets >= 5 ? 2 : 1;
            for (int k = 0; k < n; k++) { var tk = UIKit.Icon("pic" + k, card, UIKit.Ticket, picAt + new Vector2((k - (n - 1) * 0.5f) * 34f, (k % 2) * 10f - 4f), 150); tk.rectTransform.localRotation = Quaternion.Euler(0, 0, (k - (n - 1) * 0.5f) * -10f); }
        }
        else
        {
            // more of them in the picture as the pack grows
            int n = p.gems > 0 ? (p.gems >= 2000 ? 4 : p.gems >= 1000 ? 3 : p.gems >= 500 ? 2 : 1) : (p.coins >= 100000 ? 3 : 1);
            Sprite sp = Icons.Get(p.gems > 0 ? "gem" : "coin");
            Vector2[] at = n == 1 ? new[] { Vector2.zero } : n == 2 ? new[] { new Vector2(-44, -6), new Vector2(44, 6) } : n == 3 ? new[] { new Vector2(-66, -10), new Vector2(66, -10), new Vector2(0, 14) } : new[] { new Vector2(-88, -12), new Vector2(88, -12), new Vector2(-30, 16), new Vector2(34, 2) };
            for (int k = 0; k < n; k++) UIKit.Icon("pic" + k, card, sp, picAt + at[k], n == 1 ? 132 : 112);
        }
        // its name, and what is in it
        string title = p.tickets > 0 ? string.Format(Loc.T("pack_ticket"), p.tickets) : p.gems > 0 && !bundle ? Loc.Num(p.gems) : p.coins > 0 && !bundle ? Loc.Num(Store.CoinsOf(p)) : Loc.T(p.title);
        var lines = new List<string>();
        if (bundle)
        {
            if (p.gems > 0) lines.Add(Loc.Num(p.gems) + " " + Loc.T("gems_word"));
            if (p.coins > 0) lines.Add(Loc.Num(Store.CoinsOf(p)) + " " + Loc.T("coins_word"));
            if (p.boosts > 0) lines.Add(string.Format(Loc.T("boosts_each"), p.boosts));
            if (p.costume >= 0) lines.Add(string.Format(Loc.T("costume_card"), Character.NameOf(Character.Costumes[p.costume])));
        }
        else if (p.paradise) { lines.Add(Loc.T("paradise_card")); lines.Add(Loc.T("paradise_card2")); }
        else if (p.tickets > 0) lines.Add(Loc.T("cards"));
        else if (p.gems > 0) lines.Add(Loc.T("gems_word"));
        else if (p.coins > 0) lines.Add(Loc.T("coins_word"));
        else if (p.noAds) lines.Add(Loc.T("noads_info"));
        else if (p.season) { lines.Add(Loc.T("season_card")); if (p.sub) lines.Add(Loc.T("sub_card")); }
        else if (p.pet >= 0) lines.Add(Loc.T("pet_card"));
        else if (p.vehicle >= 0) lines.Add(Loc.T("fast") + " +" + Mathf.RoundToInt((Player.VehicleSpeed(p.vehicle) - 1f) * 100f) + "%");
        else if (p.piggy) lines.Add(string.Format(Loc.T("piggy_card"), Loc.Num(Save.D.piggy), Loc.Num(Store.PiggyMax)));
        float ty = h * 0.5f - 10f - topH - 34f;
        var tt = UIKit.Label("t", card, title, bundle || title.Length > 14 ? 34 : 46, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, ty), new Vector2(w - 24, 50));
        if (tt.preferredWidth > w - 30f) tt.fontSize = Mathf.FloorToInt(tt.fontSize * (w - 30f) / tt.preferredWidth);
        ty -= bundle ? 40f : 44f;
        foreach (string line in lines)
        {
            var lt = UIKit.Label("l", card, line, 27, Soil, TextAnchor.MiddleCenter, new Vector2(0, ty), new Vector2(w - 24, 36));
            if (lt.preferredWidth > w - 34f) lt.fontSize = Mathf.FloorToInt(27f * (w - 34f) / lt.preferredWidth);
            ty -= 35f;
        }
        // a ribbon across its corner
        string badge = p.badge != null ? Loc.T(p.badge) : p.once && !owned && bundle ? Loc.T("badge_once") : null;
        if (badge != null && !owned)
        {
            var rb = UIKit.Panel("badge", card, TC, MC, new Vector2(0, -12), new Vector2(40, 44), p.badge == "badge_best" ? UIKit.Orange : UIKit.Pink, 22);
            var bt = UIKit.Label("t", rb.transform, badge, 24, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(360, 44));
            rb.rectTransform.sizeDelta = new Vector2(bt.preferredWidth + 44f, 44);
        }
        // the price button under it
        if (owned)
        {
            var done = UIKit.Panel("owned", card, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(w - 60, 88), new Color32(0xCF, 0xCA, 0xC0, 255), 28);
            UIKit.Icon("ok", done.transform, UIKit.Check, new Vector2(-(w - 60) * 0.5f + 54, 0), 46, Color.white);
            UIKit.Label("t", done.transform, Loc.T("owned"), 38, Color.white, TextAnchor.MiddleCenter, new Vector2(16, 2), new Vector2(w - 120, 56));
            return;
        }
        RectTransform f;
        UIKit.Button("buy", card, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(w - 60, 92), ready ? UIKit.Green : UIKit.Grey, ready ? UIKit.GreenDark : UIKit.GreyDark, 28, () =>
        {
            if (!ready) { Sfx.Error(); Toast(string.Format(Loc.T("piggy_wait"), Loc.Num(Store.PiggyMin))); return; }
            Store.Buy(p, ok =>
            {
                if (!ok) { StoreFailed(); return; }
                Sfx.Unlock(); Haptics.Success();
                Fx.Confetti(g.player.Chest + Vector3.up, 40);
                Toast(p.piggy ? "+" + Loc.Num(Store.LastPiggy) + " " + Loc.T("gems_word") : Loc.T(p.title) + "!");
                if (popupKind == "packs") { if (content != null) storeScroll = content.anchoredPosition.y; Reopen(BuildPacks); }
            });
        }, out f);
        string price = ready ? Store.PriceText(p) : string.Format(Loc.T("piggy_wait"), Loc.Num(Store.PiggyMin));
        var pt = UIKit.Label("t", f, price, 42, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(w - 80, 60));
        if (pt.preferredWidth > w - 96f) pt.fontSize = Mathf.FloorToInt(42f * (w - 96f) / pt.preferredWidth);
    }

    /// <summary>A purchase did not go through: nothing is said if the player cancelled it, otherwise why.</summary>
    void StoreFailed()
    {
        var why = Store.LastFail;
        if (why == Store.Fail.Cancelled) { Sfx.Tap(); return; }
        Sfx.Error();
        Toast(Loc.T(why == Store.Fail.Deferred ? "store_wait" : why == Store.Fail.Failed ? "store_fail" : "store_soon"));
    }

    // ================================================================== piggy bank (emeralds, opened with real money)
    public void OpenPiggy()
    {
        var g = Game.I;
        var win = Open("piggy", Loc.T("piggy"), 860);
        UIKit.Icon("pig", win, Icons.Get("piggy"), new Vector2(0, 170), 320);
        bool full = Save.D.piggy >= Store.PiggyMax, can = Store.PiggyReady;
        UIKit.Icon("c", win, Icons.Get("gem"), new Vector2(-190, -40), 90);
        UIKit.Label("n", win, Save.D.piggy.ToString("N0", Loc.Culture) + " / " + Store.PiggyMax.ToString("N0", Loc.Culture), 62, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(130, -38), new Vector2(520, 90));
        // how full it is
        var bar = UIKit.Panel("bar", win, MC, MC, new Vector2(0, -112), new Vector2(700, 30), new Color32(0xEA, 0xD9, 0xBC, 255), 15);
        float k = Mathf.Clamp01(Save.D.piggy / (float)Store.PiggyMax);
        if (k > 0.02f) UIKit.Panel("f", bar.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(700 * k, 30), full ? UIKit.Pink : UIKit.Orange, 15);
        UIKit.Label("info", win, full ? Loc.T("piggy_full") : can ? string.Format(Loc.T("piggy_info"), Store.PiggyPerGem) : string.Format(Loc.T("piggy_min"), Store.PiggyMin.ToString("N0", Loc.Culture)), 34, new Color32(0x6A, 0x5A, 0x4A, 255), TextAnchor.MiddleCenter, new Vector2(0, -180), new Vector2(900, 60));
        Pack pack = Store.Find("piggy");
        RectTransform f;
        UIKit.Button("break", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(520, 124), can ? UIKit.Green : UIKit.Grey, can ? UIKit.GreenDark : UIKit.GreyDark, 30, () =>
        {
            if (!Store.PiggyReady) { Sfx.Error(); return; }
            Store.Buy(pack, ok =>
            {
                if (!ok) { StoreFailed(); return; }
                if (popupKind == "piggy") Close();
                Sfx.Unlock();
                Fx.Confetti(g.player.Chest + Vector3.up, 40);
                Toast("+" + Store.LastPiggy.ToString("N0", Loc.Culture) + " " + Loc.T("gems_word"));
            });
        }, out f);
        UIKit.Label("t", f, Loc.T("break_it") + "  " + Store.PriceText(pack), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(500, 64));
    }
}
