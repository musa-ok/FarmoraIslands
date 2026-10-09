using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ---- harbour: the ship's cargo list
    Text shipTimer;

    static string LongClock(int s) { return (s / 3600) + ":" + (s / 60 % 60).ToString("00") + ":" + (s % 60).ToString("00"); }

    public bool ShowHarbor(bool on)
    {
        if (!on) { if (popupKind == "harbor") Close(); return true; }
        if (popup != null && popupKind != "harbor") return false;
        BuildHarbor();
        return true;
    }

    /// <summary>Once a second: the countdown, and a fresh list when a new ship has come in.</summary>
    void TickHarbor()
    {
        TickMine();
        if (popupKind != "harbor" || popup == null) { shipTimer = null; return; }
        if (shipTimer != null) shipTimer.text = LongClock(Shipping.SecondsLeft);
        if (shownShipAt != Save.D.shipAt) Reopen(BuildHarbor);
    }
    long shownShipAt;

    void BuildHarbor()
    {
        Shipping.Tick();
        shownShipAt = Save.D.shipAt;
        var win = Open("harbor", Loc.T("harbor"), 1300, false, -20);
        var strip = UIKit.Panel("strip", win, TC, TC, new Vector2(0, -112), new Vector2(820, 84), new Color32(0xD8, 0xF0, 0xF6, 255), 30).transform;
        UIKit.Icon("i", strip, UIKit.Clock, new Vector2(-360, 0), 52, UIKit.Blue);
        UIKit.Label("t", strip, Loc.T(Shipping.Docked ? "ship_leaves" : "ship_comes"), 34, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-60, 1), new Vector2(520, 50));
        shipTimer = UIKit.Label("c", strip, LongClock(Shipping.SecondsLeft), 44, UIKit.Ink, TextAnchor.MiddleRight, new Vector2(270, 1), new Vector2(240, 56));
        if (!Shipping.Docked)
        {
            // the ship has sailed: what it paid, and a way to bring the next one in at once
            UIKit.Icon("ship", win, Icons.Get("ship"), new Vector2(0, 130), 360);
            UIKit.Label("t", win, Loc.T("ship_away"), 52, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -110), new Vector2(820, 70));
            UIKit.Label("s", win, Loc.T("ship_away_info"), 34, Soil, TextAnchor.MiddleCenter, new Vector2(0, -180), new Vector2(820, 50));
            RectTransform f;
            UIKit.Button("now", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(520, 124), UIKit.Blue, UIKit.BlueDark, 30, () =>
                Ads.ShowRewarded("ship", () => { Shipping.CallNow(); if (popupKind == "harbor") Reopen(BuildHarbor); }), out f);
            UIKit.Icon("ad", f, UIKit.Play, new Vector2(-196, 0), 44);
            UIKit.Label("t", f, Loc.T("ship_now"), 46, Color.white, TextAnchor.MiddleCenter, new Vector2(24, 2), new Vector2(400, 60));
            return;
        }
        for (int i = 0; i < Shipping.Crates.Count; i++)
        {
            int slot = i;
            var c = Shipping.Crates[i];
            Item it = (Item)c.item;
            float y = -246 - i * 166;
            if (c.done) { Row(win, y, Icons.Of(it), "× " + c.count, Loc.T("ship_loaded"), null, null, null, Color.white, Color.white, true, null, new Color32(0xBF, 0xF0, 0xD2, 255)); continue; }
            int have = Mathf.Min(Orders.Have(it), c.count);
            bool can = have >= c.count;
            Row(win, y, Icons.Of(it), "× " + c.count, Loc.T("you_have") + " " + have + "/" + c.count, null, Loc.T("ship_load"), null, can ? UIKit.Green : UIKit.Grey, can ? UIKit.GreenDark : UIKit.GreyDark, true, () =>
            {
                if (!Shipping.Load(slot)) { Sfx.Error(); Toast(Loc.T("ship_missing")); return; }
                Sfx.Pop(0.9f);
                if (popupKind == "harbor") Reopen(BuildHarbor);
            });
        }
        // nothing is paid while loading: the reward comes when the full ship is sent
        var foot = UIKit.Rect("reward", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 214), new Vector2(820, 70));
        UIKit.Label("t", foot, Loc.T("ship_reward"), 34, Soil, TextAnchor.MiddleLeft, new Vector2(-230, 0), new Vector2(340, 50));
        UIKit.Icon("c", foot, Icons.Get("coin"), new Vector2(-40, 0), 52); UIKit.Label("cn", foot, "+" + Loc.Num(Shipping.CratesValue + Shipping.Bonus), 38, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(75, 0), new Vector2(170, 50));
        UIKit.Icon("g", foot, Icons.Get("gem"), new Vector2(200, 0), 52); UIKit.Label("gn", foot, "+" + Balance.ShipGems, 38, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(270, 0), new Vector2(80, 50));
        UIKit.Icon("ch", foot, Icons.Get("chest0"), new Vector2(350, 0), 60);
        bool full = Shipping.AllLoaded;
        RectTransform sf;
        UIKit.Button("send", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(560, 120), full ? UIKit.Orange : UIKit.Grey, full ? UIKit.OrangeDark : UIKit.GreyDark, 30, () =>
        {
            if (!Shipping.Send()) { Sfx.Error(); Toast(string.Format(Loc.T("ship_fill"), Shipping.Filled, Shipping.Crates.Count)); return; }
            Fx.Confetti(Game.I.player.Chest + Vector3.up, 40);
            if (popupKind == "harbor") Reopen(BuildHarbor);
        }, out sf);
        UIKit.Icon("i", sf, Icons.Get("ship"), new Vector2(-200, 2), 96);
        UIKit.Label("t", sf, Loc.T("ship_send"), 48, Color.white, TextAnchor.MiddleCenter, new Vector2(40, 2), new Vector2(400, 60));
    }

    // ---- kennel: pets
    public bool ShowPets(bool on)
    {
        if (!on) { if (popupKind == "pets") Close(); return true; }
        if (popup != null && popupKind != "pets") return false;
        BuildPets();
        return true;
    }

    int petTab = -1, petSel = -1;       // which page of the pets window is open (-1 all) and which pet is picked

    /// <summary>What a pet does, in a line: how much it carries, and its bonuses.</summary>
    static string PetInfo(int kind)
    {
        var parts = new List<string> { string.Format(Loc.T("pet_carry"), Balance.PetCarry[kind]) };
        if (Balance.PetFlies(kind)) parts.Add(Loc.T("pet_flies"));
        if (Balance.PetWalkBonus[kind] > 0) parts.Add(string.Format(Loc.T("pet_walk"), Mathf.RoundToInt(Balance.PetWalkBonus[kind] * 100)));
        if (Balance.PetPriceBonus[kind] > 0) parts.Add(string.Format(Loc.T("pet_price"), Mathf.RoundToInt(Balance.PetPriceBonus[kind] * 100)));
        if (Balance.PetFindsGems(kind)) parts.Add(Loc.T("pet_gems"));
        // two to a line, so that a line never breaks in the middle of one of them
        string t = "";
        for (int k = 0; k < parts.Count; k++) t += (k == 0 ? "" : k % 2 == 0 ? "\n" : "  •  ") + parts[k];
        return t;
    }

    /// <summary>The little landscape behind a pet's picture: sky, ground and a few shapes, by where the pet is from
    /// (0 farm, 1 forest, 2 sea, 3 special).</summary>
    static void PetScene(Transform card, int group, float w, float h)
    {
        Color32[] sky = { new Color32(0x8F, 0xD6, 0xFA, 255), new Color32(0xA8, 0xE3, 0xD0, 255), new Color32(0x7F, 0xCB, 0xF7, 255), new Color32(0xE9, 0xBF, 0xF5, 255) };
        Color32[] far = { new Color32(0x7C, 0xCF, 0x62, 255), new Color32(0x3F, 0xA3, 0x5E, 255), new Color32(0x4A, 0xB6, 0xEA, 255), new Color32(0xC9, 0xB6, 0xFF, 255) };
        Color32[] ground = { new Color32(0x9B, 0xE2, 0x5C, 255), new Color32(0x6C, 0xC8, 0x5A, 255), new Color32(0xF3, 0xFA, 0xFF, 255), new Color32(0xB6, 0xF0, 0xCF, 255) };
        UIKit.Panel("sky", card, MC, MC, Vector2.zero, new Vector2(w, h), sky[group], 34);
        var glow = UIKit.Icon("glow", card, UIKit.Grad, new Vector2(0, 0), w, new Color(1, 1, 1, 0.5f)); glow.rectTransform.sizeDelta = new Vector2(w, h);      // lighter towards the horizon
        UIKit.Icon("sun", card, UIKit.Dot, new Vector2(w * 0.3f, h * 0.31f), 58, new Color(1f, 0.96f, 0.7f, 0.95f));
        var white = new Color(1, 1, 1, 0.9f);
        UIKit.Icon("c1", card, UIKit.Dot, new Vector2(-w * 0.27f, h * 0.3f), 54, white); UIKit.Icon("c2", card, UIKit.Dot, new Vector2(-w * 0.15f, h * 0.33f), 42, white); UIKit.Icon("c3", card, UIKit.Dot, new Vector2(-w * 0.37f, h * 0.31f), 36, white);
        // the far shore: hills, firs, the sea or drifting stars
        UIKit.Panel("hill1", card, MC, MC, new Vector2(-w * 0.3f, -h * 0.14f), new Vector2(w * 0.95f, h * 0.42f), far[group], 80);
        UIKit.Panel("hill2", card, MC, MC, new Vector2(w * 0.36f, -h * 0.17f), new Vector2(w * 0.85f, h * 0.36f), Color32.Lerp(far[group], new Color32(255, 255, 255, 255), 0.14f), 70);
        if (group == 1) for (int k = 0; k < 5; k++) UIKit.Icon("fir" + k, card, UIKit.TreeSp, new Vector2((k - 2) * w * 0.23f, h * 0.05f + (k % 2) * 12f), 104 + (k % 2) * 18, new Color32(0x2F, 0x86, 0x4E, 255));
        if (group == 2) { UIKit.Panel("sea", card, MC, MC, new Vector2(0, -h * 0.1f), new Vector2(w, h * 0.34f), new Color32(0x4A, 0xB6, 0xEA, 255), 0); for (int k = 0; k < 3; k++) UIKit.Panel("crest" + k, card, MC, MC, new Vector2((k - 1) * w * 0.3f + 10, -h * 0.03f - k * 12f), new Vector2(44, 6), new Color(1, 1, 1, 0.8f), 3); }
        if (group == 3) for (int k = 0; k < 6; k++) UIKit.Icon("star" + k, card, UIKit.Star, new Vector2((k - 2.5f) * w * 0.17f, h * 0.12f + (k % 2) * 34f), 26 + (k % 3) * 10, new Color(1f, 1f, 1f, 0.9f));
        if (group == 0)
        {
            for (int k = 0; k < 5; k++) UIKit.Panel("post" + k, card, MC, MC, new Vector2((k - 2) * w * 0.24f, -h * 0.07f), new Vector2(13, 64), new Color32(0xC9, 0x8A, 0x4A, 255), 6);
            UIKit.Panel("rail1", card, MC, MC, new Vector2(0, -h * 0.03f), new Vector2(w, 10), new Color32(0xD9, 0xA0, 0x62, 255), 4); UIKit.Panel("rail2", card, MC, MC, new Vector2(0, -h * 0.11f), new Vector2(w, 10), new Color32(0xD9, 0xA0, 0x62, 255), 4);
        }
        UIKit.Panel("ground", card, MC, MC, new Vector2(0, -h * 0.4f), new Vector2(w * 1.6f, h * 0.5f), ground[group], 120);
        // flowers (or snow, or sparkles) in the grass, and the pet's shadow
        Color32[] dots = { new Color32(0xFF, 0xE0, 0x5A, 255), new Color32(0xFF, 0x9E, 0xC0, 255), new Color32(0xBF, 0xE4, 0xFF, 255), new Color32(0xFF, 0xFF, 0xFF, 255) };
        for (int k = 0; k < 6; k++) UIKit.Icon("dot" + k, card, UIKit.Dot, new Vector2((k - 2.5f) * w * 0.17f + (k % 2) * 9f, -h * 0.3f - (k % 3) * 9f), 11 + (k % 2) * 4, k % 2 == 0 ? (Color)dots[group] : Color.white);
        var sh = UIKit.Icon("shadow", card, UIKit.Dot, new Vector2(0, -h * 0.24f), 150, new Color(0, 0.1f, 0.05f, 0.2f)); sh.rectTransform.sizeDelta = new Vector2(150, 34);
    }

    /// <summary>Picks a pet's card in the pets window (the test bot looks at its details this way).</summary>
    public void PetPick(int kind) { petTab = -1; petSel = kind; Reopen(BuildPets); }

    void BuildPets()
    {
        var order = Balance.PetOrder;
        if (petSel < 0 || petSel >= Balance.PetCost.Length) petSel = Save.D.pet >= 0 ? Save.D.pet : order[0];
        if (petTab >= 0 && Balance.PetGroup[petSel] != petTab) { petSel = -1; foreach (int k in order) if (Balance.PetGroup[k] == petTab) { petSel = k; break; } }
        var shown = new System.Collections.Generic.List<int>();
        foreach (int k in order) if (petTab < 0 || Balance.PetGroup[k] == petTab) shown.Add(k);
        const float cw = 230f, ch = 262f, gap = 12f, left = 152f;
        int rows = Mathf.Max(3, (shown.Count + 2) / 3);
        float gridH = rows * (ch + gap);
        var win = Open("pets", Loc.T("pets_title"), 140 + gridH + 196);

        // the pages, down the left side
        string[] tabName = { "pet_all", "pet_farm", "pet_forest", "pet_sea", "pet_special" };
        Sprite[] tabIcon = { UIKit.Paw, UIKit.Barn, UIKit.TreeSp, UIKit.Wave, UIKit.Star };
        Color32[] tabTint = { new Color32(0xFF, 0xFF, 0xFF, 255), new Color32(0xB5, 0x65, 0x3F, 255), new Color32(0x4F, 0xA3, 0x5A, 255), new Color32(0x3B, 0xA7, 0xE8, 255), new Color32(0xE8, 0xA2, 0x1C, 255) };
        for (int t = 0; t < 5; t++)
        {
            int tab = t - 1; bool on = petTab == tab;
            RectTransform f;
            var tb = UIKit.Button("tab" + t, win, TC, TC, new Vector2(-win.rect.width * 0.5f + 84f, -118 - t * 150f), new Vector2(132, 138), on ? UIKit.Blue : (Color)new Color32(0xEF, 0xE4, 0xCE, 255), on ? UIKit.BlueDark : (Color)new Color32(0xD9, 0xCB, 0xAE, 255), 30,
                () => { petTab = tab; Reopen(BuildPets); }, out f);
            UIKit.Icon("i", f, tabIcon[t], new Vector2(0, 20), 66, on ? Color.white : (Color)tabTint[t == 0 ? 1 : t]);
            UIKit.Label("t", f, Loc.T(tabName[t]), 28, on ? Color.white : UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -40), new Vector2(128, 38));
        }

        // the cards
        for (int n = 0; n < shown.Count; n++)
        {
            int kind = shown[n];
            bool owned = Pet.Owned(kind), along = Save.D.pet == kind, sel = petSel == kind;
            float x = -win.rect.width * 0.5f + left + gap + (n % 3) * (cw + gap) + cw * 0.5f, y = -118 - (n / 3) * (ch + gap);
            var rim = UIKit.Panel("card" + kind, win, TC, TC, new Vector2(x, y), new Vector2(cw, ch), sel ? UIKit.Blue : (Color)new Color32(0xF6, 0xDD, 0xA8, 255), 40, true);
            var cb = rim.gameObject.AddComponent<Button>(); cb.transition = Selectable.Transition.None;
            cb.onClick.AddListener(() => { Sfx.Tap(); petSel = kind; Reopen(BuildPets); });
            var pic = UIKit.Panel("pic", rim.transform, MC, MC, Vector2.zero, new Vector2(cw - 14, ch - 14), Color.white, 34);
            pic.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            PetScene(pic.transform, Balance.PetGroup[kind], cw - 14, ch - 14);
            var portrait = UIKit.Icon("pet", pic.transform, Icons.Get("pet" + kind), new Vector2(0, 10), 196);
            if (!owned) portrait.color = new Color(1, 1, 1, 0.96f);
            var plate = UIKit.Panel("name", rim.transform, MC, MC, new Vector2(0, -ch * 0.5f + 40), new Vector2(cw - 50, 48), UIKit.Cream, 24);
            UIKit.Label("t", plate.transform, Loc.T("pet" + kind), 30, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(cw - 60, 50));
            if (along)
            {
                var badge = UIKit.Panel("along", rim.transform, MC, MC, new Vector2(cw * 0.5f - 44, ch * 0.5f - 44), new Vector2(60, 60), UIKit.Green, 30);
                UIKit.Icon("i", badge.transform, UIKit.Check, Vector2.zero, 40, Color.white);
            }
            else if (!owned)
            {
                var price = UIKit.Panel("price", rim.transform, MC, MC, new Vector2(cw * 0.5f - 66, ch * 0.5f - 36), new Vector2(112, 46), new Color(0.1f, 0.14f, 0.3f, 0.78f), 25);
                string pack = Balance.PetPack(kind);
                if (pack != null) UIKit.Label("t", price.transform, Store.PriceText(Store.Find(pack)), 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(108, 40));
                else
                {
                    UIKit.Icon("g", price.transform, Icons.Get(Balance.PetCostsCoins(kind) ? "coin" : "gem"), new Vector2(-32, 0), 36);
                    UIKit.Label("t", price.transform, Balance.PetCostsCoins(kind) ? Loc.Num(Balance.PetCost[kind]) : Balance.PetCost[kind].ToString(), 30, Color.white, TextAnchor.MiddleLeft, new Vector2(22, 1), new Vector2(80, 40));
                }
            }
        }

        // the picked pet: what it does, and the button
        if (petSel < 0) return;
        int pk = petSel;
        var bar = UIKit.Panel("bar", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(win.rect.width - 60, 156), new Color32(0xFF, 0xF3, 0xD6, 255), 34).transform;
        UIKit.Icon("i", bar, Icons.Get("pet" + pk), new Vector2(-(win.rect.width - 60) * 0.5f + 84, 0), 132);
        UIKit.Label("n", bar, Loc.T("pet" + pk), 42, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-72, 40), new Vector2(384, 54));
        var infoT = UIKit.Label("s", bar, PetInfo(pk), 25, new Color32(0x6A, 0x5A, 0x4A, 255), TextAnchor.UpperLeft, new Vector2(-72, -32), new Vector2(384, 76));
        infoT.horizontalOverflow = HorizontalWrapMode.Wrap; infoT.verticalOverflow = VerticalWrapMode.Overflow; infoT.lineSpacing = 0.95f;      // long lists of what it does go on a second line, clear of the button
        RectTransform bf;
        bool has = Pet.Owned(pk), out_ = Save.D.pet == pk;
        UIKit.Button("act", bar, MC, MC, new Vector2((win.rect.width - 60) * 0.5f - 128, 0), new Vector2(224, 112), !has ? UIKit.Green : out_ ? UIKit.Grey : UIKit.Blue, !has ? UIKit.GreenDark : out_ ? UIKit.GreyDark : UIKit.BlueDark, 28, () =>
        {
            string pack = Balance.PetPack(pk);
            if (!Pet.Owned(pk) && pack != null)
            {
                Store.Buy(Store.Find(pack), ok =>
                {
                    if (!ok) { Sfx.Error(); Toast(Loc.T("store_soon")); return; }
                    Sfx.Unlock(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 40);
                    if (popupKind == "pets") Reopen(BuildPets);
                });
                return;
            }
            if (!Pet.Owned(pk))
            {
                if (!Pet.Buy(pk)) { Sfx.Error(); Toast(Loc.T(Balance.PetCostsCoins(pk) ? "no_coins" : "no_gems")); return; }
                GameEvents.Purchase("buy", Loc.T("pet" + pk)); Sfx.Unlock();
            }
            else Pet.Choose(Save.D.pet == pk ? -1 : pk);
            Reopen(BuildPets);
        }, out bf);
        if (!has)
        {
            UIKit.Label("t", bf, Loc.T("buy"), 36, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 22), new Vector2(210, 44));
            if (Balance.PetPack(pk) != null) UIKit.Label("p", bf, Store.PriceText(Store.Find(Balance.PetPack(pk))), 38, Color.white, TextAnchor.MiddleCenter, new Vector2(0, -22), new Vector2(210, 44));
            else
            {
                UIKit.Icon("g", bf, Icons.Get(Balance.PetCostsCoins(pk) ? "coin" : "gem"), new Vector2(-50, -22), 46);
                UIKit.Label("p", bf, Balance.PetCostsCoins(pk) ? Loc.Num(Balance.PetCost[pk]) : Balance.PetCost[pk].ToString(), 38, Color.white, TextAnchor.MiddleLeft, new Vector2(30, -22), new Vector2(130, 44));
            }
        }
        else UIKit.Label("t", bf, Loc.T(out_ ? "pet_home" : "pet_take"), 38, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(214, 60));
    }

    // ---- mines
    Mine shownMine; Text mineStockT; int shownMineStock = -1;

    public bool ShowMine(Mine m, bool on)
    {
        string kind = "mine" + m.kind;
        if (!on) { if (popupKind == kind) Close(); return true; }
        if (popup != null && popupKind != kind) return false;
        BuildMine(m);
        return true;
    }

    /// <summary>Once a second while a mine's panel is open: what is waiting and how long until it is full.</summary>
    void TickMine()
    {
        if (shownMine == null || popup == null || popupKind != "mine" + shownMine.kind) { shownMine = null; mineStockT = null; return; }
        if (shownMine.Stock != shownMineStock) { Reopen(() => BuildMine(shownMine)); return; }
        if (mineStockT != null) mineStockT.text = MineWaiting(shownMine);
    }

    static string MineWaiting(Mine m)
    {
        int left = m.SecondsToFull;
        return Loc.T("mine_store") + " " + Loc.Num(m.Stock) + "/" + Loc.Num(m.Cap) + (left > 0 ? "  •  " + LongClock(left) : "  •  " + Loc.T("mine_full"));
    }

    void BuildMine(Mine m)
    {
        shownMine = m; shownMineStock = m.Stock;
        var win = Open("mine" + m.kind, Loc.T("mine" + m.kind), 500, false, -400);
        Sprite what = Icons.Get(m.Gems ? "gem" : "coin");
        // what it makes and what is waiting, with a button that collects like a tap on the mine does
        bool any = m.Stock > 0;
        Row(win, -110, what, Loc.Num(m.PerHour) + " " + Loc.T("per_hour") + "  •  " + Loc.T("lvl") + (m.Lvl + 1), MineWaiting(m), null, Loc.T("collect"), null, any ? UIKit.Green : UIKit.Grey, any ? UIKit.GreenDark : UIKit.GreyDark, true, () =>
        {
            if (m.Collect() <= 0) { Sfx.Error(); Toast(Loc.T("mine_empty")); return; }
            Reopen(() => BuildMine(m));
        });
        mineStockT = win.GetChild(win.childCount - 1).Find("s").GetComponent<Text>();
        if (m.Maxed) Row(win, -276, Icons.Get("pickaxe"), Loc.T("upgrade") + "  " + Loc.T("max"), Loc.Num(m.PerHour) + " " + Loc.T("per_hour") + ",  " + Loc.T("mine_store").ToLower() + " " + Loc.Num(m.Cap), null, null, null, Color.white, Color.white, true, null);
        else
        {
            string next = Loc.Num(Balance.MinePerHour(m.kind, m.Lvl + 1)) + " " + Loc.T("per_hour") + ",  " + Loc.T("mine_store").ToLower() + " " + Loc.Num(Balance.MineStore(m.kind, m.Lvl + 1));
            Row(win, -276, Icons.Get("pickaxe"), Loc.T("lvl") + (m.Lvl + 1) + " → " + Loc.T("lvl") + (m.Lvl + 2), next, null, Loc.T("upgrade"), Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
            {
                if (!m.Upgrade()) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                GameEvents.Purchase("upgrade", Loc.T("mine" + m.kind) + "  " + Loc.T("lvl") + (m.Lvl + 1));
                Reopen(() => BuildMine(m));
            });
            Price(win.GetChild(win.childCount - 1), Loc.Num(m.UpgradeCost));
        }
    }
}
