using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ================================================================== packs (real money)
    public void OpenPacks() { BuildPacks(); }

    static string PackInfo(Pack p)
    {
        var parts = new List<string>();
        if (p.gems > 0) parts.Add(Loc.Num(p.gems) + " " + Loc.T("gems_word"));
        if (p.coins > 0) parts.Add(Loc.Num(p.coins) + " " + Loc.T("coins_word"));
        if (p.costume >= 0) parts.Add(Loc.Lang == 0 ? Character.Costumes[p.costume].tr : Character.Costumes[p.costume].en);
        if (p.noAds) parts.Add(Loc.T("noads_info"));
        return string.Join(" + ", parts.ToArray());
    }

    void BuildPacks()
    {
        var g = Game.I;
        int n = Store.Packs.Length + 1;
        var win = Open("packs", Loc.T("packs"), 150 + n * 132);
        // free emeralds for watching an ad
        int left = Daily.FreeGemsLeft;
        if (left > 0)
            Row(win, 0, Icons.Get("gem"), Loc.T("free_gems"), "+" + Daily.FreeGemAmount + "   (" + left + "/" + Daily.MaxFreeGems + ")", null, Loc.T("watch"), null, UIKit.Blue, UIKit.BlueDark, true, () =>
                Ads.ShowRewarded("gems", () => { Daily.UseFreeGem(); Reward(0, Daily.FreeGemAmount); if (popupKind == "packs") Reopen(BuildPacks); }));
        else Row(win, 0, Icons.Get("gem"), Loc.T("free_gems"), Loc.T("come_back"), null, null, null, Color.white, Color.white, false, null);
        foreach (var pack in Store.Packs)
        {
            Pack p = pack;
            Sprite icon = p.noAds ? UIKit.Cross : Icons.Get(p.icon);
            string title = Loc.T(p.title) + (p.title == "pack_gems" ? "  " + Loc.Num(p.gems) : p.title == "pack_coins" ? "  " + Loc.Num(p.coins) : "");
            if (Store.Owned(p)) { Row(win, 0, icon, title, Loc.T("owned"), null, null, null, Color.white, Color.white, true, null, p.noAds ? (Color?)UIKit.Pink : null); continue; }
            Row(win, 0, icon, title, PackInfo(p), null, p.price, null, UIKit.Green, UIKit.GreenDark, true, () =>
                Store.Buy(p, ok =>
                {
                    if (!ok) { Sfx.Error(); Toast(Loc.T("store_soon")); return; }
                    Sfx.Unlock();
                    Fx.Confetti(g.player.Chest + Vector3.up, 40);
                    Toast(Loc.T(p.title) + "!");
                    if (popupKind == "packs") Reopen(BuildPacks);
                }), p.noAds ? (Color?)UIKit.Pink : null);
        }
        int k = 0;
        foreach (Transform ch in win)
        {
            if (ch.name != "row") continue;
            ch.localScale = Vector3.one * 0.86f;
            ((RectTransform)ch).anchoredPosition = new Vector2(0, -100 - k * 132);
            var st = ch.Find("s");
            if (st != null) st.GetComponent<Text>().fontSize = 26;      // the pack contents are long: keep them clear of the price button
            k++;
        }
    }

    // ================================================================== piggy bank (coins, opened with emeralds)
    public void OpenPiggy()
    {
        var g = Game.I;
        var win = Open("piggy", Loc.T("piggy"), 860);
        UIKit.Icon("pig", win, Icons.Get("piggy"), new Vector2(0, 170), 320);
        bool full = Save.D.piggy >= Store.PiggyMax, can = Save.D.piggy >= Store.PiggyMin;
        UIKit.Icon("c", win, Icons.Get("coin"), new Vector2(-250, -40), 90);
        UIKit.Label("n", win, Save.D.piggy.ToString("N0", Loc.Culture) + " / " + Store.PiggyMax.ToString("N0", Loc.Culture), 62, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(70, -38), new Vector2(520, 90));
        // how full it is
        var bar = UIKit.Panel("bar", win, MC, MC, new Vector2(0, -112), new Vector2(700, 30), new Color32(0xEA, 0xD9, 0xBC, 255), 15);
        float k = Mathf.Clamp01(Save.D.piggy / (float)Store.PiggyMax);
        if (k > 0.02f) UIKit.Panel("f", bar.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(700 * k, 30), full ? UIKit.Pink : UIKit.Orange, 15);
        UIKit.Label("info", win, full ? Loc.T("piggy_full") : can ? Loc.T("piggy_info") : string.Format(Loc.T("piggy_min"), Store.PiggyMin.ToString("N0", Loc.Culture)), 36, new Color32(0x6A, 0x5A, 0x4A, 255), TextAnchor.MiddleCenter, new Vector2(0, -180), new Vector2(880, 60));
        RectTransform f;
        UIKit.Button("break", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(520, 124), can ? UIKit.Green : UIKit.Grey, can ? UIKit.GreenDark : UIKit.GreyDark, 30, () =>
        {
            if (Save.D.piggy < Store.PiggyMin) { Sfx.Error(); return; }
            if (Save.D.gems < Store.PiggyOpenGems) { Sfx.Error(); OpenPacks(); Toast(Loc.T("no_gems")); return; }
            int amount = Store.OpenPiggy();
            if (amount <= 0) return;
            Close();
            Sfx.Unlock();
            Fx.Confetti(g.player.Chest + Vector3.up, 40);
            Toast("+" + amount.ToString("N0", Loc.Culture) + " " + Loc.T("coins_word"));
        }, out f);
        UIKit.Label("t", f, Loc.T("break_it"), 50, Color.white, TextAnchor.MiddleRight, new Vector2(-150, 2), new Vector2(200, 60));
        UIKit.Icon("g", f, Icons.Get("gem"), new Vector2(20, 2), 76);
        UIKit.Label("p", f, Store.PiggyOpenGems.ToString(), 50, Color.white, TextAnchor.MiddleLeft, new Vector2(140, 2), new Vector2(160, 60));
    }
}
