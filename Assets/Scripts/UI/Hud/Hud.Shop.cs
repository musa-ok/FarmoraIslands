using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ---- shop
    public void OpenShop() { BuildShop(); }

    void BuildShop()
    {
        var g = Game.I;
        bool rod = g.world.fishing != null;        // the rod only matters once the lake is open
        int count = rod ? 4 : 3;
        var win = Open("shop", Loc.T("shop"), 136 + count * 166);
        string[] keys = { "capacity", "speed", "income", "rod" };
        Sprite[] icons = { Icons.Get("basket"), Icons.Get("scooter"), Icons.Get("coin"), Icons.Get("rod") };
        string[] desc =
        {
            (20 + Save.D.capLvl * 10) + " → " + (30 + Save.D.capLvl * 10),
            "+" + (Save.D.speedLvl * 7) + "% → +" + ((Save.D.speedLvl + 1) * 7) + "%",
            "+" + (Save.D.priceLvl * 15) + "% → +" + ((Save.D.priceLvl + 1) * 15) + "%",
            Loc.T("lvl") + (Save.D.rodLvl + 1) + " → " + Loc.T("lvl") + (Save.D.rodLvl + 2),
        };
        for (int i = 0; i < count; i++)
        {
            int idx = i;
            int lvl = g.UpgradeLevel(i), cost = g.UpgradeCost(i);
            bool maxed = lvl >= g.UpgradeMax(i);
            string title = Loc.T(keys[i]) + "  " + Loc.T("lvl") + (lvl + 1);
            float y = -110 - i * 166;
            if (maxed) Row(win, y, icons[i], title, Loc.T("max"), null, null, null, Color.white, Color.white, true, null);
            else
            {
                Row(win, y, icons[i], title, desc[i], null, Loc.T("upgrade"), Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
                {
                    if (!g.BuyUpgrade(idx)) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                    Sfx.Hire();
                    Reopen(BuildShop);
                });
                Price(win.GetChild(win.childCount - 1), Loc.Num(cost));
            }
        }
    }

    // ---- costumes
    public void OpenCostumes() { BuildCostumes(); }
    public void ShowWorkerTab() { workerTab = true; BuildCostumes(); }

    void BuildCostumes()
    {
        var g = Game.I;
        // the player's costumes and the workers' outfits are two separate collections
        Look[] set = workerTab ? Character.WorkerOutfits : Character.Costumes;
        List<int> ownedList = workerTab ? Save.D.workerOutfits : Save.D.costumes;
        string icon = workerTab ? "outfit" : "costume";
        int price = workerTab ? Balance.OutfitCost : Balance.CostumeCost;
        int n = set.Length, rows = (n + 3) / 4;
        var win = Open("costumes", Loc.T("costumes"), 430 + rows * 222);
        for (int t = 0; t < 2; t++)
        {
            bool tab = t == 1, on = tab == workerTab;
            RectTransform tf;
            UIKit.Button("tab" + t, win, TC, TC, new Vector2(-205 + t * 410, -96), new Vector2(390, 96), on ? UIKit.Orange : UIKit.Grey, on ? UIKit.OrangeDark : UIKit.GreyDark, 28, () => { workerTab = tab; Reopen(BuildCostumes); }, out tf);
            UIKit.Label("t", tf, Loc.T(tab ? "workers" : "me"), 42, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(380, 60));
        }
        int current = workerTab ? Save.D.workerCostume : Save.D.costume;
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            bool owned = ownedList.Contains(i), worn = current == i;
            var tile = UIKit.Panel("c" + i, win, TC, TC, new Vector2(-306 + (i % 4) * 204, -216 - (i / 4) * 222), new Vector2(190, 208), worn ? new Color32(0xBF, 0xF0, 0xD2, 255) : new Color32(0xFF, 0xE9, 0xC4, 255), 30, true);
            var ic = UIKit.Icon("i", tile.transform, Icons.Get(icon + i), new Vector2(0, 18), 158);
            if (!owned) ic.color = new Color(0.12f, 0.1f, 0.15f, 0.45f);
            UIKit.Label("n", tile.transform, owned ? (Loc.Lang == 0 ? set[i].tr : set[i].en) : "?", 28, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -82), new Vector2(186, 36));
            if (worn) UIKit.Icon("ok", tile.transform, UIKit.Check, new Vector2(66, 72), 44, UIKit.GreenDark);
            var btn = tile.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (!ownedList.Contains(idx)) { Sfx.Error(); return; }
                Sfx.Tap();
                if (workerTab) { Save.D.workerCostume = Save.D.workerCostume == idx ? -1 : idx; foreach (var w in g.world.workers) w.Redress(); }
                else { Save.D.costume = idx; g.player.ch.Dress(Character.Costumes[idx]); }
                Save.Dirty();
                Reopen(BuildCostumes);
            });
        }
        bool all = ownedList.Count >= n;
        RectTransform f;
        UIKit.Button("unlock", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 44), new Vector2(620, 120), all ? UIKit.Grey : UIKit.Green, all ? UIKit.GreyDark : UIKit.GreenDark, 30, () =>
        {
            if (ownedList.Count >= n) return;
            if (!g.SpendGems(price)) { Sfx.Error(); Toast(Loc.T("no_gems")); return; }
            var locked = new List<int>();
            for (int i = 0; i < n; i++) if (!ownedList.Contains(i)) locked.Add(i);
            int pick = locked[UnityEngine.Random.Range(0, locked.Count)];
            ownedList.Add(pick); Save.Dirty();
            Sfx.Unlock();
            Toast(Loc.Lang == 0 ? set[pick].tr : set[pick].en);
            Reopen(BuildCostumes);
        }, out f);
        if (all) UIKit.Label("t", f, Loc.T("all_unlocked"), 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(600, 60));
        else
        {
            UIKit.Label("t", f, Loc.T("random_unlock"), 44, Color.white, TextAnchor.MiddleCenter, new Vector2(-70, 2), new Vector2(420, 60));
            UIKit.Icon("g", f, Icons.Get("gem"), new Vector2(170, 0), 62);
            UIKit.Label("n", f, price.ToString(), 46, Color.white, TextAnchor.MiddleLeft, new Vector2(262, 2), new Vector2(110, 60));
        }
    }
}
