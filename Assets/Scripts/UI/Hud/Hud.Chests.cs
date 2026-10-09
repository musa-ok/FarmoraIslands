using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Chests: the tab that lists them (with what each kind can hold) and the window that shows what came out.</summary>
public partial class Hud
{
    Text chestFreeT;

    void BuildChests(RectTransform win)
    {
        for (int i = 0; i < 3; i++)
        {
            ChestKind k = (ChestKind)i;
            int owned = Chests.Owned(k);
            var card = UIKit.Panel("chest", win, TC, TC, new Vector2(0, -214 - i * 214), new Vector2(820, 198), owned > 0 ? CardOn : CardOff, 32).transform;
            UIKit.Icon("i", card, Icons.Get("chest" + i), new Vector2(-316, 0), 176);
            UIKit.Label("n", card, ChestName(k), 42, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-10, 56), new Vector2(380, 54));
            var cnt = UIKit.Panel("cnt", card, MC, MC, new Vector2(-316, -76), new Vector2(84, 42), UIKit.Ink, 21);
            UIKit.Label("t", cnt.transform, "× " + owned, 28, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(84, 42));
            // what it can hold, shown before opening
            UIKit.Icon("c", card, Icons.Get("coin"), new Vector2(-180, 4), 40);
            UIKit.Label("cp", card, Loc.Num(Chests.CoinsMin(k)) + " – " + Loc.Num(Chests.CoinsMax(k)), 28, Soil, TextAnchor.MiddleLeft, new Vector2(-40, 5), new Vector2(230, 40));
            UIKit.Icon("g", card, Icons.Get("gem"), new Vector2(64, 4), 38);
            UIKit.Label("gp", card, Chests.GemsMin(k) + " – " + Chests.GemsMax(k), 28, Soil, TextAnchor.MiddleLeft, new Vector2(140, 5), new Vector2(100, 40));
            UIKit.Label("bp", card, Loc.T("chest_boost") + " %" + Chests.BoostChance(k) + (Chests.BoostMax(k) > 1 ? ", " + Loc.T("chest_upto") + " " + Chests.BoostMax(k) : ""), 26, Soil, TextAnchor.MiddleLeft, new Vector2(-10, -42), new Vector2(380, 40));
            if (owned <= 0) continue;
            RectTransform f;
            UIKit.Button("open", card, MC, MC, new Vector2(292, 0), new Vector2(200, 110), UIKit.Green, UIKit.GreenDark, 28, () => OpenChest(k), out f);
            UIKit.Label("t", f, Loc.T("break_it"), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(190, 60));
        }
        // a wooden chest for an ad, every few hours
        var free = UIKit.Panel("free", win, TC, TC, new Vector2(0, -214 - 3 * 214), new Vector2(820, 150), new Color32(0xFF, 0xD9, 0x5A, 255), 32).transform;
        UIKit.Icon("i", free, Icons.Get("chest0"), new Vector2(-326, 0), 120);
        UIKit.Label("n", free, Loc.T("chest_free"), 38, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-10, 0), new Vector2(480, 50));
        if (Chests.FreeReady)
        {
            RectTransform f;
            UIKit.Button("watch", free, MC, MC, new Vector2(292, 0), new Vector2(200, 100), UIKit.Blue, UIKit.BlueDark, 26, () =>
                Ads.ShowRewarded("chest", () => { Chests.ClaimFree(); Cheer(); if (popupKind == "daily") Reopen(BuildRewards); }), out f);
            UIKit.Icon("ad", f, UIKit.Play, new Vector2(-62, 0), 40);
            UIKit.Label("t", f, Loc.T("watch"), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(22, 2), new Vector2(150, 60));
        }
        else chestFreeT = UIKit.Label("t", free, Duration(Chests.SecondsToFree), 40, Soil, TextAnchor.MiddleCenter, new Vector2(292, 0), new Vector2(220, 60));
    }

    void TickChests()
    {
        if (popupKind != "daily" || rewardTab != 1 || chestFreeT == null) return;
        if (Chests.FreeReady) Reopen(BuildRewards);
        else chestFreeT.text = Duration(Chests.SecondsToFree);
    }

    /// <summary>Opens one chest and shows what was inside.</summary>
    public void OpenChest(ChestKind k)
    {
        Loot loot = Chests.Open(k);
        if (loot == null) { Sfx.Error(); return; }
        int lines = 1 + (loot.gems > 0 ? 1 : 0) + loot.boosts.Count;
        var win = Open("chestopen", ChestName(k), 660 + lines * 120);
        var chest = UIKit.Icon("i", win, Icons.Get("chest" + (int)k), Vector2.zero, 300);
        Top(chest.rectTransform, 0, -230);
        Tw.Pop(chest.transform, 1f, 0.5f);
        Sfx.Chest(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 50);
        int n = 0;
        LootLine(win, n++, Icons.Get("coin"), "+" + loot.coins.ToString("N0", Loc.Culture) + " " + Loc.T("coins_word"), false);
        if (loot.gems > 0) LootLine(win, n++, Icons.Get("gem"), "+" + loot.gems + " " + Loc.T("gems_word"), false);
        foreach (var b in loot.boosts) LootLine(win, n++, BoostIcon(b), BoostName(b) + "  " + Minutes(Boosts.Seconds(b)), true);
        RectTransform f;
        UIKit.Button("ok", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(420, 124), UIKit.Green, UIKit.GreenDark, 30, () => { rewardTab = 1; BuildRewards(); }, out f);
        UIKit.Label("t", f, Loc.T("ok"), 52, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(400, 60));
    }

    void LootLine(RectTransform win, int index, Sprite icon, string text, bool boost)
    {
        var row = UIKit.Panel("loot", win, TC, TC, new Vector2(0, -410 - index * 120), new Vector2(680, 106), CardOn, 30).transform;
        UIKit.Icon("i", row, icon, new Vector2(-270, 0), 86);
        if (boost) Badge2x(row, new Vector2(-232, 28));
        UIKit.Label("t", row, text, 44, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(60, 1), new Vector2(520, 60));
        row.localScale = Vector3.zero;
        Tw.Run(0.3f, k => row.localScale = Vector3.one * k, () => Sfx.Pop(1f + index * 0.12f), 0.35f + index * 0.22f, Tw.OutBack, row);
    }
}
