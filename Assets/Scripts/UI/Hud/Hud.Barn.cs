using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ---- workers
    public void ShowHire(bool on)
    {
        if (!on) { if (popupKind == "hire") Close(); return; }
        if (popup != null && popupKind != "hire") return;
        BuildHire();
    }

    /// <summary>The barn hires the workers of fields that stand alone: not those of factory islands, nor of crops that are no longer grown.</summary>
    static bool Listed(int crop) { return Balance.CropGrown(crop) && Factory.IndexFor(Barn.Crops[crop]) < 0; }

    void BuildHire()
    {
        var g = Game.I;
        // workers of factory islands are hired at their factory, not here
        int listed = 2;         // the storage and its "sell" row
        for (int i = 0; i < Barn.Crops.Length; i++) if (Listed(i)) listed++;
        var win = Open("hire", Loc.T("barn"), 170 + listed * 166, false, -30);

        // storage bin
        {
            bool maxed = Save.D.storeLvl >= Barn.MaxStoreLvl;
            string title = Loc.T("storage") + "  " + Loc.T("lvl") + (Save.D.storeLvl + 1);
            string sub = Loc.T("capacity_word") + " " + Barn.Cap + (maxed ? "  " + Loc.T("max") : " → " + Barn.CapAt(Save.D.storeLvl + 1));
            if (maxed) Row(win, -110, Icons.Get("crate"), title, sub, null, null, null, Color.white, Color.white, true, null);
            else
            {
                Row(win, -110, Icons.Get("crate"), title, sub, null, Loc.T("upgrade"), Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
                {
                    if (!Upgrades.Buy(Up.Storage)) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                    Reopen(BuildHire);
                });
                Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.StoreUpgradeCost));
            }
        }

        // everything the workers brought in can be sold right here
        {
            int n = Barn.Count, value = Barn.StoreValue;
            Row(win, -276, Icons.Get("coin"), Loc.T("barn_sell") + "  " + n, n > 0 ? "+" + value.ToString("N0", Loc.Culture) + " " + Loc.T("coins_word") : Loc.T("barn_empty"), null, Loc.T("sell"), null, n > 0 ? UIKit.Orange : UIKit.Grey, n > 0 ? UIKit.OrangeDark : UIKit.GreyDark, true, () =>
            {
                int paid = g.world.barn.SellAll();
                if (paid <= 0) { Sfx.Error(); Toast(Loc.T("barn_empty")); return; }
                Sfx.Cash(); Fx.Confetti(g.player.Chest + Vector3.up, 24);
                Toast("+" + paid.ToString("N0", Loc.Culture) + " " + Loc.T("coins_word"));
                Reopen(BuildHire);
            });
        }

        int row = 1;
        for (int i = 0; i < Barn.Crops.Length; i++)
        {
            if (!Listed(i)) continue;
            row++;
            int idx = i;
            bool hired = Save.D.workers.Contains(i), unlocked = g.world.WorkerUnlocked(i);
            int lvl = Save.D.workerLvl[i];
            string name = Barn.TraitName(i);
            Sprite crop = Icons.Of(Barn.Crops[i]);
            float y = -110 - row * 166;
            if (hired)
            {
                bool maxed = lvl >= Barn.MaxWorkerLvl;
                string title = name + "  " + Loc.T("lvl") + (lvl + 1);
                string sub = Loc.T("fast") + " +" + (lvl * 18) + "%" + (maxed ? "  " + Loc.T("max") : " → +" + ((lvl + 1) * 18) + "%");
                if (maxed) Row(win, y, Icons.Get("worker" + i), title, sub, crop, null, null, Color.white, Color.white, true, null);
                else
                {
                    Row(win, y, Icons.Get("worker" + i), title, sub, crop, Loc.T("upgrade"), Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
                    {
                        if (!g.Spend(Cur.Coin, Barn.WorkerUpgradeCost(idx))) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                        Save.D.workerLvl[idx]++; Save.Dirty();
                        Sfx.Hire();
                        GameEvents.Purchase("upgrade", name + "  " + Loc.T("lvl") + (Save.D.workerLvl[idx] + 1));
                        Reopen(BuildHire);
                    });
                    Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.WorkerUpgradeCost(i)));
                }
                TraitLine(win.GetChild(win.childCount - 1), i);
            }
            else if (!unlocked) { Row(win, y, Icons.Get("worker" + i), name, Loc.T("need_field"), crop, null, null, Color.white, Color.white, false, null); TraitLine(win.GetChild(win.childCount - 1), i); }
            else
            {
                Row(win, y, Icons.Get("worker" + i), name, "★ " + Barn.TraitText(i), crop, Loc.T("hire"), Icons.Get("coin"), UIKit.Orange, UIKit.OrangeDark, true, () =>
                {
                    if (!g.Spend(Cur.Coin, Barn.Costs[idx])) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                    Save.D.workers.Add(idx); Save.Dirty();
                    g.world.SpawnWorker(idx, true);
                    GameEvents.Purchase("hire", name);
                    Reopen(BuildHire);
                });
                Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.Costs[i]));
                // the worker lesson points at the cheapest one, when it can be paid
                if (!Tutorial.Done && Tutorial.Step == Tutorial.Worker && Barn.Costs[i] == Tutorial.FirstWorkerCost() && Save.D.coins >= Barn.Costs[i] && win.Find(TutTarget) == null)
                {
                    var b = win.GetChild(win.childCount - 1).Find("b");
                    if (b != null && !HasTutTarget(win)) b.name = TutTarget;
                }
            }
        }
        // ten rows: shrink them a little so the list fits on one screen
        int k = 0;
        foreach (Transform ch in win)
        {
            if (ch.name != "row") continue;
            ch.localScale = Vector3.one * 0.86f;
            ((RectTransform)ch).anchoredPosition = new Vector2(0, -100 - k * 132);
            k++;
        }
    }
}
